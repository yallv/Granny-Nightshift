using System.Drawing.Imaging;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading;

public sealed partial class Nightshift
{
    string PackRoot => Path.Combine(folder, "TexturePacks");
    string PackSetting => Path.Combine(folder, "selected-pack.txt");
    string PackIndex => Path.Combine(PackRoot, "TextureNames.txt");
    readonly List<string> packs = new();
    string activePack, packReport = "Оригинальные текстуры";
    int packPage, rowsPerPage = 5;
    bool importingPack;
    volatile bool packPicked;
    string pickedPack, pickError;

    sealed class Slot(Material material, string property, Texture original, string key)
    {
        public readonly Material Material = material;
        public readonly string Property = property, Key = key;
        public readonly Texture Original = original;
    }
    readonly List<Slot> replaced = new();
    readonly Dictionary<string, Texture2D> replacements = new(StringComparer.OrdinalIgnoreCase);

    static bool IsPicture(string path) => Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png";
    static string TextureKey(string name)
    {
        if (IsPicture(name)) name = Path.GetFileNameWithoutExtension(name);
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name.Trim().TrimEnd('.');
    }

    List<Slot> TextureSlots()
    {
        var seen = new HashSet<int>();
        var result = new List<Slot>();
        var old = replaced.Where(s => s.Material && s.Original)
            .ToDictionary(s => s.Material.GetInstanceID());
        foreach (var renderer in O.FindObjectsOfType<Renderer>(true))
        {
            if (!renderer || (!renderer.TryCast<MeshRenderer>() && !renderer.TryCast<SkinnedMeshRenderer>())) continue;
            foreach (var m in renderer.sharedMaterials)
            {
                if (!m || !seen.Add(m.GetInstanceID())) continue;
                if (old.TryGetValue(m.GetInstanceID(), out var existing) &&
                    m.GetTexture(existing.Property) == replacements[existing.Key])
                {
                    result.Add(existing);
                    continue;
                }
                string property = m.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                if (!m.HasProperty(property)) continue;
                var tex = m.GetTexture(property);
                if (!tex || !tex.TryCast<Texture2D>() || string.IsNullOrWhiteSpace(tex.name)) continue;
                string key = TextureKey(tex.name);
                if (key.Length > 0) result.Add(new Slot(m, property, tex, key));
            }
        }
        return result;
    }

    void WriteTextureIndex()
    {
        try
        {
            Directory.CreateDirectory(PackRoot);
            var lines = TextureSlots().Select(s => $"{s.Key}.png\t{s.Original.width} × {s.Original.height}")
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToArray();
            File.WriteAllLines(PackIndex, lines, new System.Text.UTF8Encoding(true));
            Report($"TextureNames.txt   /   {lines.Length} имён в папке паков");
        }
        catch (Exception e) { PackError(e); }
    }

    void Report(string message) { packReport = message; dirty = true; }
    void PackError(Exception e)
    {
        LoggerInstance.Warning("Texture pack: " + e.Message);
        Report(e is InvalidDataException ? e.Message : "Не удалось прочитать пак. Проверь файлы и доступ к папке.");
    }

    static readonly EnumerationOptions LocalOnly = new() {
        AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Hidden | FileAttributes.System,
        IgnoreInaccessible = true
    };
    void RefreshPacks()
    {
        dirty = true;
        try
        {
            Directory.CreateDirectory(PackRoot);
            packs.Clear();
            packs.AddRange(Directory.EnumerateFileSystemEntries(PackRoot, "*", LocalOnly)
                .Where(f => Directory.Exists(f) || f.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
            MovePackPage(0);
        }
        catch (Exception e) { PackError(e); }
    }

    void LoadSavedPack()
    {
        try
        {
            if (!File.Exists(PackSetting)) return;
            string saved = File.ReadAllText(PackSetting);
            if (string.IsNullOrEmpty(saved)) return;
            RefreshPacks();
            string selected = packs.FirstOrDefault(f => Path.GetFileName(f).Equals(saved, StringComparison.OrdinalIgnoreCase));
            if (selected != null) ApplyPack(selected);
            else Report("Сохранённый пак не найден. Используются оригиналы.");
        }
        catch (Exception e) { PackError(e); }
    }

    void SavePackChoice()
    {
        try { File.WriteAllText(PackSetting, activePack == null ? "" : Path.GetFileName(activePack)); }
        catch { Report("Выбор изменён только до выхода из игры"); }
    }

    const int MaxFile = 16 * 1024 * 1024;
    const int MaxZip = 256 * 1024 * 1024;
    static Texture2D DecodeTexture(Stream input, long bytes, Texture original, ref long pixels)
    {
        if (bytes <= 0 || bytes > MaxFile) throw new InvalidDataException("Картинка пустая или больше 16 МБ");
        using var buffer = new MemoryStream((int)bytes);
        byte[] chunk = new byte[65536];
        int n;
        while ((n = input.Read(chunk, 0, chunk.Length)) > 0)
        {
            if (buffer.Length + n > bytes) throw new InvalidDataException("Повреждённый архив");
            buffer.Write(chunk, 0, n);
        }
        if (buffer.Length != bytes) throw new InvalidDataException("Неполный файл изображения");
        buffer.Position = 0;
        var raw = buffer.GetBuffer();
        if (bytes < 10 || !(raw[0] == 137 && raw[1] == 80 && raw[2] == 78 && raw[3] == 71 ||
            raw[0] == 255 && raw[1] == 216 && raw[2] == 255))
            throw new InvalidDataException("Нужны настоящие PNG или JPG");
        using var image = System.Drawing.Image.FromStream(buffer, false, false);
        int w = image.Width, h = image.Height;
        pixels += (long)w * h;
        if (w > 4096 || h > 4096 || pixels > 32L * 1024 * 1024)
            throw new InvalidDataException("Лимит 4096 × 4096 на файл и 32 Мп на пак");
        using var bmp = new System.Drawing.Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var graphics = System.Drawing.Graphics.FromImage(bmp))
        {
            graphics.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            graphics.DrawImageUnscaled(image, 0, 0);
        }
        bmp.RotateFlip(System.Drawing.RotateFlipType.RotateNoneFlipY);
        var texture = new Texture2D(w, h, TextureFormat.BGRA32, false);
        try
        {
            texture.name = original.name;
            texture.filterMode = original.filterMode;
            texture.wrapMode = original.wrapMode;
            texture.anisoLevel = original.anisoLevel;
            var data = bmp.LockBits(new System.Drawing.Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                texture.LoadRawTextureData(data.Scan0, w * h * 4);
            }
            finally { bmp.UnlockBits(data); }
            texture.Apply(false, true);
            return texture;
        }
        catch { O.Destroy(texture); throw; }
    }

    void ApplyPack(string path)
    {
        var next = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        var changed = new List<Slot>();
        try
        {
            var slots = TextureSlots();
            var sources = new Dictionary<string, Texture>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in slots) sources.TryAdd(s.Key, s.Original);
            int files = 0;
            long total = 0, pixels = 0;
            void Read(string file, long size, Func<Stream> open)
            {
                if (!IsPicture(file)) return;
                if (++files > 256 || size > MaxFile || (total += size) > MaxZip)
                    throw new InvalidDataException("Лимит 256 картинок, 16 МБ на файл, 256 МБ на пак");
                string key = Path.GetFileNameWithoutExtension(file);
                if (!sources.TryGetValue(key, out var source)) return;
                if (next.ContainsKey(key)) throw new InvalidDataException("Повтор имени в паке — " + key);
                using var stream = open();
                next.Add(key, DecodeTexture(stream, size, source, ref pixels));
            }

            if (Directory.Exists(path))
            {
                var options = new EnumerationOptions {
                    RecurseSubdirectories = true, MaxRecursionDepth = 8, AttributesToSkip = LocalOnly.AttributesToSkip
                };
                foreach (string file in Directory.EnumerateFiles(path, "*", options))
                    Read(file, new FileInfo(file).Length, () => File.OpenRead(file));
            }
            else
            {
                if (new FileInfo(path).Length > MaxZip) throw new InvalidDataException("ZIP больше 256 МБ");
                using var zip = ZipFile.OpenRead(path);
                if (zip.Entries.Count > 4096) throw new InvalidDataException("Слишком много записей в ZIP");
                // No entry names are used as destination paths. Nothing is extracted.
                foreach (var entry in zip.Entries)
                    if (!entry.FullName.StartsWith("__MACOSX/")) Read(entry.Name, entry.Length, entry.Open);
            }
            if (next.Count == 0) throw new InvalidDataException(files == 0 ?
                "В паке нет PNG или JPG" : "Нет совпадений. Сверь имена со списком TextureNames.txt");
            // Keep the previous pack live until all images have decoded successfully.
            var previous = replaced.Where(s => s.Material && s.Original &&
                s.Material.GetTexture(s.Property) == replacements[s.Key]).ToArray();
            try
            {
                foreach (var s in previous) s.Material.SetTexture(s.Property, s.Original);
                foreach (var s in slots)
                {
                    if (!next.TryGetValue(s.Key, out var tex)) continue;
                    s.Material.SetTexture(s.Property, tex);
                    changed.Add(s);
                }
            }
            catch
            {
                foreach (var s in changed) if (s.Material) s.Material.SetTexture(s.Property, s.Original);
                foreach (var s in previous) if (s.Material) s.Material.SetTexture(s.Property, replacements[s.Key]);
                throw;
            }
            foreach (var t in replacements.Values) if (t) O.Destroy(t);
            replacements.Clear();
            foreach (var pair in next) replacements.Add(pair.Key, pair.Value);
            next.Clear();
            replaced.Clear();
            replaced.AddRange(changed);
            activePack = path;
            Report($"Совпало {replacements.Count} из {files}   /   Материалов изменено {changed.Count}");
            SavePackChoice();
        }
        catch (Exception e) { PackError(e); }
        finally { foreach (var t in next.Values) if (t) O.Destroy(t); }
    }

    void ReleaseTextures()
    {
        foreach (var s in replaced)
        {
            if (s.Material && s.Original && s.Material.GetTexture(s.Property) == replacements[s.Key])
                s.Material.SetTexture(s.Property, s.Original);
        }
        foreach (var t in replacements.Values) if (t) O.Destroy(t);
        replaced.Clear();
        replacements.Clear();
        activePack = null;
        Report("Оригинальные текстуры");
    }

    void ClearPack()
    {
        ReleaseTextures();
        SavePackChoice();
    }

    void ResetAll()
    {
        ResetFeatures();
        if (activePack != null) ClearPack();
        Toast("Эффекты сброшены. Позиции сохранены");
    }

    void PickPack()
    {
        if (importingPack || picking) return;
        importingPack = true;
        dirty = true;
        pickedPack = pickError = null;
        IntPtr owner = GetActiveWindow();
        string dir = PackRoot;
        var worker = new Thread(() =>
        {
            IntPtr buf = Marshal.AllocHGlobal(65536);
            try
            {
                Marshal.WriteInt16(buf, 0);
                var dlg = new Dialog {
                    size = Marshal.SizeOf<Dialog>(), owner = owner, filter = "Паки текстур (*.zip)\0*.zip\0\0", index = 1,
                    file = buf, maxFile = 32768, dir = dir, title = "Nightshift • Импорт ZIP",
                    flags = 0x80000 | 0x1000 | 0x800 | 8 | 4
                };
                if (PickFile(dlg)) pickedPack = Marshal.PtrToStringUni(buf);
            }
            catch { pickError = "Не удалось открыть диалог. Положи ZIP в TexturePacks"; }
            finally { Marshal.FreeHGlobal(buf); packPicked = true; }
        });
        worker.IsBackground = true;
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
    }

    void FinishPackImport()
    {
        if (!packPicked) return;
        packPicked = false;
        importingPack = false;
        dirty = true;
        if (pickError != null) { Report(pickError); return; }
        if (pickedPack == null) return;
        try
        {
            var src = new FileInfo(pickedPack);
            if (!src.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase) || src.Length > MaxZip)
                throw new InvalidDataException("Выбери ZIP до 256 МБ");
            Directory.CreateDirectory(PackRoot);
            string target = Path.Combine(PackRoot, src.Name);
            if (!src.FullName.Equals(target, StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 2; File.Exists(target); i++)
                    target = Path.Combine(PackRoot, Path.GetFileNameWithoutExtension(src.Name) + " (" + i + ").zip");
                File.Copy(src.FullName, target, false);
            }
            RefreshPacks();
            int index = packs.FindIndex(f => f.Equals(target, StringComparison.OrdinalIgnoreCase));
            if (index < 0) throw new InvalidDataException("Файл недоступен. Выбери обычный ZIP.");
            packPage = index / rowsPerPage;
            ApplyPack(packs[index]);
        }
        catch (Exception e) { PackError(e); }
    }

    void MovePackPage(int step)
    {
        packPage = Math.Clamp(packPage + step, 0, Math.Max(0, (packs.Count - 1) / rowsPerPage));
        dirty = true;
    }

    void PackPage(Draw d)
    {
        float y = rowY;
        d.Box(left, y, span, 77, 11, "1B302F", "305A51");
        d.Icon("\uE91B", left + 30, y + 37, 22, mint);
        d.T(activePack == null ? "Оригинал" : Path.GetFileName(activePack), left + 57, y + 25, 16, white, true, span - 266);
        d.T(packReport, left + 57, y + 51, 13, low, false, span - 260);
        Button(d, end - 187, y + 19, 170, 39, "Вернуть оригинал", ClearPack);
        y += 92;
        Button(d, left, y, 155, 38, importingPack ? "Выбор файла…" : "Импорт ZIP", PickPack, true, "\uE898");
        Button(d, left + 166, y, 124, 38, "Обновить", RefreshPacks);
        Button(d, left + 301, y, 157, 38, "Список имён", WriteTextureIndex);
        Button(d, left + 469, y, 170, 38, "Открыть папку", () =>
        {
            try
            {
                Directory.CreateDirectory(PackRoot);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(PackRoot) { UseShellExecute = true });
            }
            catch { Report("Открой UserData / Nightshift / TexturePacks вручную"); }
        });
        y += 73;
        d.Label("МОИ ПАКИ   /   " + packs.Count, left, y);
        rowsPerPage = Math.Max(1, (int)((H - 128 - y) / 55));
        packPage = Math.Clamp(packPage, 0, Math.Max(0, (packs.Count - 1) / rowsPerPage));
        int pages = (packs.Count + rowsPerPage - 1) / rowsPerPage;
        if (pages > 1)
        {
            Button(d, end - 133, y - 12, 36, 26, "←", () => MovePackPage(-1));
            d.T($"{packPage + 1} / {pages}", end - 96, y, 12, low, true, 60, 1);
            Button(d, end - 36, y - 12, 36, 26, "→", () => MovePackPage(1));
        }
        y += 23;
        if (packs.Count == 0)
        {
            d.Box(left, y, span, 146, 10, tile, line);
            d.T("Добавь первый текстурпак", left + 22, y + 29, 17, white, true);
            d.T("Выбери ZIP или помести папку с картинками в TexturePacks и нажми «Обновить».", left + 22, y + 65, 14, low);
            d.T("Для своего пака сохрани список имён и назови картинки так же, как в нём.", left + 22, y + 92, 14, low);
            d.T("До 256 картинок   ·   PNG / JPG   ·   до 4096 × 4096", left + 22, y + 120, 13, mint);
        }
        for (int i = 0; i < rowsPerPage && i + packPage * rowsPerPage < packs.Count; i++, y += 55)
        {
            string path = packs[i + packPage * rowsPerPage];
            bool current = activePack == path;
            d.Box(left, y, span, 48, 9, current ? "1B302F" : tile, line);
            d.T(Directory.Exists(path) ? "ПАПКА" : "ZIP", left + 16, y + 24, 12, mint, true, 68);
            d.T(Path.GetFileName(path), left + 95, y + 24, 14, white, true, span - 275);
            Button(d, end - 147, y + 7, 136, 34, current ? "Перечитать" : "Применить", () => ApplyPack(path), current);
        }
        Strip(d, "UserData  /  Nightshift  /  TexturePacks     ·     F8 возвращает оригиналы");
    }
}
