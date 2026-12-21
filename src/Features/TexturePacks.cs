using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine.SceneManagement;

public sealed partial class Nightshift
{
    string TexturePackFolder => Path.Combine(folder,"TexturePacks");
    volatile bool texturePickerDone;
    bool texturePicking;
    string textureError, textureZip, activeTexturePack;
    Dictionary<string,byte[]> pendingTextures;
    readonly List<(Material material,Texture original,Texture2D replacement)> textureChanges=new();
    readonly List<Texture2D> loadedPackTextures=new();

    void SelectTexturePack()
    {
        if(texturePicking || picking)return;
        string folder;
        try{folder=Directory.CreateDirectory(TexturePackFolder).FullName;}
        catch(Exception e){LoggerInstance.Warning(e.Message);Toast("Не удалось открыть папку текстурпаков");return;}
        textureError=textureZip=null;
        pendingTextures=null;
        texturePicking=true;dirty=true;
        var owner=GetActiveWindow();
        var thread=new Thread(()=>{
            IntPtr buf=IntPtr.Zero;
            try{
                buf=Marshal.AllocHGlobal(65536);
                Marshal.WriteInt16(buf,0);
                var dlg=new Dialog{size=Marshal.SizeOf<Dialog>(),owner=owner,filter="Текстурпак ZIP (*.zip)\0*.zip\0\0",
                    index=1,file=buf,maxFile=32768,dir=folder,title="Nightshift: выбрать текстурпак",
                    flags=0x80000|0x1000|0x800|8|4};
                if(!PickFile(dlg))return;
                var path=Marshal.PtrToStringUni(buf);
                if(!string.Equals(Path.GetExtension(path),".zip",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Выберите архив ZIP.");
                pendingTextures=TexturePackArchive.Read(path);
                textureZip=Path.GetFileName(path);
            }catch(InvalidDataException e){textureError=e.Message;}
            catch{textureError="Не удалось прочитать ZIP.";}
            finally{if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);texturePickerDone=true;}
        });
        try{thread.IsBackground=true;thread.SetApartmentState(ApartmentState.STA);thread.Start();}
        catch(Exception e){texturePicking=false;LoggerInstance.Warning(e.Message);Toast("Не удалось открыть выбор ZIP");}
    }
    void CheckTexturePack()
    {
        if(!texturePickerDone)return;
        texturePickerDone=false;texturePicking=false;dirty=true;
        var images=pendingTextures;pendingTextures=null;
        if(textureError!=null){Toast(textureError);return;}
        if(images!=null)ApplyTexturePack(images,textureZip);
    }

    List<(Material material,Texture original)> SceneTextures()
    {
        var originals=new Dictionary<int,Texture>();
        foreach(var change in textureChanges)
            if(change.material && change.material.mainTexture==change.replacement)
                originals[change.material.GetInstanceID()]=change.original;
        var list=new List<(Material,Texture)>();
        var seen=new HashSet<int>();
        var active=SceneManager.GetActiveScene();
        foreach(var renderer in O.FindObjectsOfType<Renderer>(true))
        {
            if(!renderer || renderer.gameObject.scene.handle!=active.handle)continue;
            foreach(var material in renderer.sharedMaterials)
            {
                if(!material || !seen.Add(material.GetInstanceID()))continue;
                var tex=originals.TryGetValue(material.GetInstanceID(),out var original)?original:material.mainTexture;
                if(tex && tex.TryCast<Texture2D>()!=null && !string.IsNullOrWhiteSpace(tex.name))list.Add((material,tex));
            }
        }
        return list;
    }
    void ApplyTexturePack(Dictionary<string,byte[]> images,string title)
    {
        var decoded=new Dictionary<string,Texture2D>(StringComparer.OrdinalIgnoreCase);
        var planned=new List<(Material material,Texture original,Texture2D replacement)>();
        var touched=new List<(Material material,Texture previous)>();
        try{
            foreach(var (material,original) in SceneTextures()){
                string name=original.name;
                if(!images.TryGetValue(name,out var png))continue;
                if(!decoded.TryGetValue(name,out var replacement)){
                    replacement=new Texture2D(2,2,TextureFormat.RGBA32,true);
                    decoded.Add(name,replacement);
                    if(!ImageConversion.LoadImage(replacement,png,true))
                        throw new InvalidDataException("Не удалось загрузить PNG: "+name);
                    replacement.name=name;
                    replacement.filterMode=original.filterMode;
                    replacement.wrapMode=original.wrapMode;
                    replacement.anisoLevel=original.anisoLevel;
                }
                planned.Add((material,original,replacement));
            }
            if(planned.Count==0){Toast("Нет совпадений. Сверьте имена PNG со списком текстур.");return;}
            var nextMaterials=new HashSet<int>(planned.Select(c=>c.material.GetInstanceID()));
            foreach(var old in textureChanges)
                if(old.material && !nextMaterials.Contains(old.material.GetInstanceID()) && old.material.mainTexture==old.replacement){
                    touched.Add((old.material,old.material.mainTexture));old.material.mainTexture=old.original;
                }
            foreach(var change in planned){
                touched.Add((change.material,change.material.mainTexture));
                change.material.mainTexture=change.replacement;
            }
        }catch(Exception e){
            for(int i=touched.Count-1;i>=0;i--)
                if(touched[i].material)try{touched[i].material.mainTexture=touched[i].previous;}catch{}
            foreach(var tex in decoded.Values)if(tex)O.Destroy(tex);
            LoggerInstance.Warning(e.Message);
            Toast(e is InvalidDataException?e.Message:"Не удалось применить текстурпак");
            return;
        }
        foreach(var old in loadedPackTextures)if(old)O.Destroy(old);
        loadedPackTextures.Clear();loadedPackTextures.AddRange(decoded.Values);
        textureChanges.Clear();textureChanges.AddRange(planned);
        activeTexturePack=title;dirty=true;
        Toast("Текстурпак применён: PNG "+decoded.Count);
    }
    void RestoreTextures()
    {
        foreach(var change in textureChanges)
            if(change.material)try{
                if(change.material.mainTexture==change.replacement)change.material.mainTexture=change.original;
            }catch(Exception e){LoggerInstance.Warning(e.Message);}
        textureChanges.Clear();
        foreach(var texture in loadedPackTextures)if(texture)O.Destroy(texture);
        loadedPackTextures.Clear();
        activeTexturePack=null;dirty=true;
    }
    void ExportTextureNames()
    {
        try{
            var folder=Directory.CreateDirectory(TexturePackFolder).FullName;
            var names=SceneTextures().Select(c=>c.original.name).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n=>n,StringComparer.OrdinalIgnoreCase);
            File.WriteAllLines(Path.Combine(folder,"texture-names.txt"),names);
            Toast("Список сохранён в TexturePacks/texture-names.txt");
        }catch(Exception e){LoggerInstance.Warning(e.Message);Toast("Не удалось сохранить список текстур");}
    }
    void TexturePackPage(Draw d)
    {
        d.T("Текстурпак: "+(activeTexturePack??"оригинальные текстуры"),left,rowY+10,16,white,true,span-20);
        Button(d,left,rowY+36,200,40,texturePicking?"Открывается ZIP…":"Импорт ZIP",SelectTexturePack,true);
        Button(d,left+212,rowY+36,200,40,"Вернуть оригиналы",()=>{RestoreTextures();Toast("Оригинальные текстуры восстановлены");});
        Button(d,left,rowY+93,240,40,"Сохранить список имён",ExportTextureNames);
        d.T("Добавьте в ZIP PNG с именами из списка. Папки внутри ZIP допустимы.",left,rowY+157,14,low,false,span-20);
        d.T("Замена действует в текущей сцене и не меняет файлы игры.",left,rowY+183,14,low,false,span-20);
        d.T("Список: UserData/Nightshift/TexturePacks/texture-names.txt рядом с игрой.",left,rowY+209,14,low,false,span-20);
    }
}
