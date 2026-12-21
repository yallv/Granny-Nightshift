using System.Buffers.Binary;
using System.IO.Compression;

internal static class TexturePackArchive
{
    internal const long MaxArchive = 64L * 1024 * 1024;
    internal static Dictionary<string, byte[]> Read(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > MaxArchive) throw new InvalidDataException("ZIP больше 64 МБ.");
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        if (zip.Entries.Count > 1024) throw new InvalidDataException("В ZIP слишком много файлов.");
        var images = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        long bytes = 0, pixels = 0;
        foreach (var entry in zip.Entries)
        {
            // ZIP entries are read into memory only. Their paths never reach the filesystem.
            var name = entry.FullName.Replace('\\','/').Split('/').Last();
            if (!name.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || name.StartsWith("._")) continue;
            var key = name[..^4];
            if (string.IsNullOrWhiteSpace(key) || images.ContainsKey(key))
                throw new InvalidDataException("Имена PNG должны быть непустыми и уникальными.");
            if (images.Count >= 128 || entry.Length < 33 || entry.Length > 16L * 1024 * 1024 ||
                (bytes += entry.Length) > MaxArchive)
                throw new InvalidDataException("Текстурпак превышает лимит размера или числа PNG.");
            using var input = entry.Open();
            var header = new byte[24];
            Fill(input, header, 0);
            var signature = new byte[] {137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82};
            if (!header.AsSpan(0,16).SequenceEqual(signature))
                throw new InvalidDataException("Неверный формат PNG: " + name);
            uint width = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(16,4));
            uint height = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(20,4));
            if (width == 0 || height == 0 || width > 4096 || height > 4096 ||
                (pixels += (long)width * height) > 24L * 1024 * 1024)
                throw new InvalidDataException("Слишком большие текстуры: " + name);
            var buffer = new byte[(int)entry.Length];
            header.CopyTo(buffer,0);
            Fill(input,buffer,header.Length);
            if (input.ReadByte() != -1) throw new InvalidDataException("Неверный размер PNG: " + name);
            images.Add(key,buffer);
        }
        if (images.Count == 0) throw new InvalidDataException("В ZIP нет PNG.");
        return images;
    }
    static void Fill(Stream stream, byte[] buffer, int offset)
    {
        while (offset < buffer.Length)
        {
            int read = stream.Read(buffer,offset,buffer.Length-offset);
            if (read == 0) throw new InvalidDataException("PNG в архиве обрезан.");
            offset += read;
        }
    }
}
