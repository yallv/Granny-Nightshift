using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
public sealed partial class Nightshift
{
    const string defaultTrack="ENZRO - Ты не бойся ночи.mp3";
    string MusicPath=>Path.Combine(musicRoot,"Music");
    string musicRoot;
    readonly List<string> tracks=new();
    string TrackTitle=>song>=0 && song<tracks.Count?Path.GetFileNameWithoutExtension(tracks[song]):"Нет треков";
    int volume=25,song;
    bool playing,paused,repeat,opened;
    float nextMusic;
    const string alias="ns_local_track";
    [DllImport("winmm.dll",CharSet=CharSet.Unicode,EntryPoint="mciSendStringW")]
    static extern uint SendMusic(string command,StringBuilder output,int size,IntPtr callback);
    static uint Music(string cmd)=>SendMusic(cmd,null,0,IntPtr.Zero);
    static string MusicStatus(string property){
        var b=new StringBuilder(160);return SendMusic("status "+alias+" "+property,b,b.Capacity,IntPtr.Zero)==0?b.ToString():"";
    }
    void RefreshTracks(){
        try{
            var old=song>=0 && song<tracks.Count?tracks[song]:"";
            var files=Directory.EnumerateFiles(MusicPath).Where(f=>Path.GetExtension(f).ToLowerInvariant() is ".mp3" or ".wav").OrderByDescending(x=>string.Equals(Path.GetFileName(x),defaultTrack,StringComparison.OrdinalIgnoreCase)).ThenBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
            tracks.Clear();tracks.AddRange(files);int match=tracks.IndexOf(old);
            if(match<0 && opened)StopMusic();
            song=Math.Max(0,match);
        }catch(Exception e){LoggerInstance.Warning(e.Message);Toast("Папка Music недоступна");}
        dirty=true;
    }
    void Volume(int dir){
        int next=Math.Clamp(volume+dir,0,100);
        if(opened && Music($"setaudio {alias} volume to {next*10}")!=0){Toast("Регулятор громкости недоступен для файла");return;}
        volume=next;dirty=true;
    }
    void Play(int n){
        if(tracks.Count==0){Toast("Сначала добавь MP3 или WAV");return;}
        StopMusic();
        song=(n%tracks.Count+tracks.Count)%tracks.Count;
        var path=tracks[song];
        if(!File.Exists(path)){Toast("Файл перемещён. Обнови список");return;}
        uint code=Music($"open \"{path}\" type mpegvideo alias {alias}");
        if(code!=0){Toast("Не получилось открыть трек. Выбери другой MP3 или WAV");return;}
        opened=true;
        if(Music($"setaudio {alias} volume to {volume*10}")!=0 || Music($"play {alias} from 0")!=0){
            StopMusic();Toast("Этот файл не воспроизводится. Попробуй другой MP3 или WAV");return;
        }
        playing=true;paused=false;nextMusic=Now+.5f;dirty=true;
    }
    void Skip(int step){Play(song+step);}
    void PlayPause(){
        if(!opened){Play(song);return;}
        if(playing){
            if(Music("pause "+alias)==0){playing=false;paused=true;}
        }else if(paused){
            if(Music("resume "+alias)!=0 && Music("play "+alias)!=0){Play(song);return;}
            playing=true;paused=false;
        }
        dirty=true;
    }
    void StopMusic(){
        if(opened){Music("stop "+alias);Music("close "+alias);}
        playing=paused=opened=false;dirty=true;
    }
    public override void OnApplicationQuit(){StopMusic();}
    void CheckMusic(){
        if(playing && Now>nextMusic){
            nextMusic=Now+.4f;
            if(MusicStatus("mode")=="stopped")Play(repeat?song:song+1);
        }
        if(pickerDone){
            pickerDone=false;picking=false;dirty=true;
            if(importError!=null)Toast(importError);
            else if(imported!=null){RefreshTracks();song=Math.Max(0,tracks.IndexOf(imported));playlistPage=song/playlistSize;Toast("Трек добавлен   /   "+TrackTitle);}
        }
    }
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    sealed class Dialog{
        public int size;
        public IntPtr owner,instance;
        public string filter;
        public IntPtr custom;
        public int maxCustom,index;
        public IntPtr file;
        public int maxFile;
        public IntPtr titleBuffer;
        public int maxTitle;
        public string dir,title;
        public int flags;
        public ushort fileOffset,extOffset;
        public string ext;
        public IntPtr user,hook,template,reserved;
        public int reserved2,flagsEx;
    }
    [DllImport("comdlg32.dll",CharSet=CharSet.Unicode,EntryPoint="GetOpenFileNameW")]
    static extern bool PickFile([In,Out] Dialog dialog);
    [DllImport("user32.dll")]static extern IntPtr GetActiveWindow();
    volatile bool picking,pickerDone;
    string imported,importError;
    void SelectMusic(){
        if(picking)return;
        StopMusic();picking=true;imported=importError=null;
        var owner=GetActiveWindow();
        var thread=new Thread(()=>{
            IntPtr buf=Marshal.AllocHGlobal(65536);
            try{
                Marshal.WriteInt16(buf,0);
                var dlg=new Dialog{size=Marshal.SizeOf<Dialog>(),owner=owner,filter="Музыка (*.mp3, *.wav)\0*.mp3;*.wav\0\0",index=1,
                    file=buf,maxFile=32768,dir=Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                    title="Nightshift • Добавить трек",flags=0x80000|0x1000|0x800|8|4};
                if(!PickFile(dlg))return;
                string path=Marshal.PtrToStringUni(buf);
                if(Path.GetExtension(path).ToLowerInvariant() is not (".wav" or ".mp3")){importError="Выбери MP3 или WAV";return;}
                string to=Path.Combine(MusicPath,Path.GetFileName(path));
                if(!string.Equals(path,to,StringComparison.OrdinalIgnoreCase)){
                    for(int i=2;File.Exists(to);i++)to=Path.Combine(MusicPath,Path.GetFileNameWithoutExtension(path)+" ("+i+")"+Path.GetExtension(path));
                    File.Copy(path,to,false);
                }
                imported=to;
            }catch{importError="Не удалось добавить файл. Скопируй его в папку Music";}
            finally{Marshal.FreeHGlobal(buf);pickerDone=true;}
        });
        thread.IsBackground=true;thread.SetApartmentState(ApartmentState.STA);thread.Start();
    }
}
