public sealed partial class Nightshift
{
    Light[] beams=new Light[3],sun=new Light[3];
    float cycle=1,bright=1,fogStrength=.07f;
    Color oldAmbient;
    float oldIntensity;
    UnityEngine.Rendering.AmbientMode oldMode;
    bool hadBright;
    Light AddLamp(string title,LightType type){
        var obj=new GameObject(title);obj.transform.SetParent(cam.transform,false);
        var l=obj.AddComponent<Light>();l.type=type;l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;
        return l;
    }
    void Brighten(){
        if(!On(Opt.Bright)){
            foreach(var l in sun)if(l)l.enabled=false;
            if(hadBright && !resetting){
                RenderSettings.ambientMode=oldMode;RenderSettings.ambientLight=oldAmbient;RenderSettings.ambientIntensity=oldIntensity;
            }
            hadBright=false;return;
        }
        if(!cam)return;
        if(!hadBright){oldMode=RenderSettings.ambientMode;oldAmbient=RenderSettings.ambientLight;oldIntensity=RenderSettings.ambientIntensity;hadBright=true;}
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.91f,.95f,1f)*bright;
        RenderSettings.ambientIntensity=bright;
        for(int i=0;i<sun.Length;i++){
            if(!sun[i])sun[i]=AddLamp("Nightshift · Fill",LightType.Directional);
            sun[i].transform.localRotation=Quaternion.Euler(i==0?8:i==1?50:-45,i==0?0:i==1?74:-74,0);
            sun[i].color=new Color(.98f,.99f,1f);
            sun[i].intensity=bright*(i==0?.93f:.62f);sun[i].enabled=true;
        }
    }
    void PartyLights(){
        for(int i=0;i<beams.Length;i++){
            if(!On(Opt.Spin) || !cam){if(beams[i])beams[i].enabled=false;continue;}
            if(!beams[i])beams[i]=AddLamp("Nightshift · Dance",LightType.Point);
            var b=beams[i];float t=Now*cycle*1.65f+i*2.0944f;
            b.transform.localPosition=new V(MathF.Cos(t)*3.3f,MathF.Sin(t*1.47f)*1.8f,3.8f+MathF.Sin(t)*3f);
            b.color=Color.HSVToRGB(Mathf.Repeat(Now*cycle*.165f+i/3f,1),.98f,1);
            b.intensity=2.6f+.65f*MathF.Sin(t*2.8f);b.range=10;b.enabled=true;
        }
    }
    void UpdateFog(){
        if(resetting)return;
        if(!On(Opt.Rainbow)){Fog(On(Opt.Dark));return;}
        RenderSettings.fog=true;
        RenderSettings.fogMode=FogMode.ExponentialSquared;
        RenderSettings.fogDensity=fogStrength;
        RenderSettings.fogColor=Color.HSVToRGB(Mathf.Repeat(Now*.115f*cycle,1),.82f,.66f);
    }
    void ClearParty(){
        ResetDances();
        StopMusic();
        foreach(var b in sun.Concat(beams))if(b)O.Destroy(b.gameObject);
        hadBright=false;
    }
    void MiniPlayer(Draw d,float x,float y,float w){
        d.Box(x,y,w,54,10,"1C2732",line);
        d.Icon("\uE8D6",x+24,y+27,18,mint);
        d.T(TrackTitle,x+45,y+26,14,white,true,w-442);
        Button(d,x+w-380,y+10,47,34,"◀",()=>Skip(-1));
        Button(d,x+w-325,y+10,107,34,playing?"Пауза":"Играть",PlayPause,true);
        Button(d,x+w-210,y+10,47,34,"▶",()=>Skip(1));
        Button(d,x+w-155,y+10,143,34,"К плейлисту",ShowPlayer);
    }
    void ToggleDisco()
    {
        discoRunning = !discoRunning;
        Set(Opt.Rainbow, discoRunning);
        Set(Opt.Spin, discoRunning);
        Set(Opt.Disco, discoRunning);
        EnableDance(discoRunning);
        if (!discoRunning) StopMusic();
        else if (!playing && tracks.Count > 0) PlayPause();
    }

    void ShowPlayer()
    {
        playerTab = true;
        SwitchPage(8);
    }

    void Party(Draw d)
    {
        Button(d, left, 98, 212, 37, discoRunning ? "Выключить дискотеку" : "Начать дискотеку",
            ToggleDisco, !discoRunning, "\uE945");
        Button(d, left + 228, 98, 158, 37, "Танцы и эффекты", () => { playerTab = false; dirty = true; }, !playerTab);
        Button(d, left + 394, 98, 154, 37, "Свет и плеер", ShowPlayer, playerTab);
        d.T(!danceEnabled ? "Танцы выключены" : !G ? "Granny недоступна" :
            (dancePaused ? "Пауза  /  " : "Сейчас  /  ") + DanceName, left + 562, 116, 14,
            danceEnabled ? mint : low, true, span - 562, 2);
        if (!playerTab) { DancePage(d); return; }
        rowY = 148;
        colWidth=(span-10)/2;
        float start=rowY;
        Toggle(d,0,0,"Диско","Цветная подсветка камеры",Opt.Disco);
        Toggle(d,1,0,"Радужный туман","Плавная смена цвета по всему дому",Opt.Rainbow);
        Toggle(d,0,1,"Вращение огней","Три движущихся источника света",Opt.Spin);
        Step(d,1,1,"Плотность тумана","Включает радужный туман",fogStrength*100,2,18,1,v=>{fogStrength=v/100;Set(Opt.Rainbow,true);UpdateFog();},"");
        Step(d,0,2,"Темп цветов","Скорость смены оттенков",cycle,.25f,3,.25f,v=>cycle=v);
        Toggle(d,1,2,"Фуллбрайт","Равномерное освещение",Opt.Bright);
        float y=start+rowHeight*3+4;
        Button(d, left, y, 212, 37, danceEnabled ? "Остановить танец" : "Начать танец",
            () => EnableDance(!danceEnabled));
        if (danceEnabled)
            Button(d,left+224,y,Math.Min(272,span-540),37,"F9  ·  "+DanceName+"  →",NextMove);
        else d.T("Свет, туман и выбранный трек",left+229,y+18,13,low);
        Button(d,end-303,y,166,37,picking?"Выбор файла…":"Добавить трек",SelectMusic,false,"\uE710");
        Button(d,end-126,y,126,37,"Обновить",()=>{RefreshTracks();Toast("В плейлисте   /   "+tracks.Count);});
        y+=49;
        d.Box(left,y,span,64,10,"1B302F","305A51");
        d.Icon("\uE8D6",left+24,y+32,19,mint);
        d.T(TrackTitle,left+46,y+22,14,white,true,span-592);
        d.T(playing?"Воспроизведение":paused?"Пауза":"Локальные MP3 и WAV",left+46,y+43,12,low);
        Button(d,end-529,y+15,44,34,"◀",()=>Skip(-1));
        Button(d,end-478,y+15,104,34,playing?"Пауза":"Играть",PlayPause,true);
        Button(d,end-367,y+15,44,34,"▶",()=>Skip(1));
        Button(d,end-316,y+15,73,34,"Стоп",StopMusic);
        Button(d,end-235,y+15,85,34,"Повтор",()=>repeat=!repeat,repeat);
        Button(d,end-132,y+15,33,34,"−",()=>Volume(-5));
        d.T(volume+"%",end-98,y+32,13,mint,true,54,1);
        Button(d,end-42,y+15,33,34,"+",()=>Volume(5));
        y+=83;
        int nr=Math.Max(1,(int)((H-y-140)/39)),cols=span>=1230?3:2;
        int cap=nr*cols,total=Math.Max(1,(tracks.Count+cap-1)/cap);
        playlistPage=Math.Clamp(playlistPage,0,total-1);playlistSize=cap;
        float w=(span-10*(cols-1))/cols;
        d.Label("ПЛЕЙЛИСТ   /   "+tracks.Count,left,y);
        if(total>1){Button(d,end-133,y-12,36,26,"←",()=>PlaylistMove(-1));d.T($"{playlistPage+1} / {total}",end-96,y,12,low,true,60,1);Button(d,end-36,y-12,36,26,"→",()=>PlaylistMove(1));}
        y+=21;
        if(tracks.Count==0)d.T("Добавь музыку с компьютера или помести файлы в папку Music.",left,y+18,14,low);
        for(int i=0;i<cap && i+playlistPage*cap<tracks.Count;i++){
            int n=i+playlistPage*cap;
            float xx=left+(i%cols)*(w+10),yy=y+(i/cols)*39;
            bool over=HitAt(xx,yy,w,33,"Трек "+n,()=>Play(n));
            d.Box(xx,yy,w,33,7,n==song?"223D39":over?hot:tile);
            d.T((n+1).ToString("00"),xx+12,yy+16,12,n==song?mint:muted,true);
            d.T(Path.GetFileNameWithoutExtension(tracks[n]),xx+43,yy+16,13,n==song?mint:white,true,w-87);
            d.Icon("\uE768",xx+w-20,yy+16,12,n==song?mint:muted);
        }
        Strip(d,"Добавленные файлы копируются в Granny.v1.3.5  /  UserData  /  Nightshift  /  Music.");
    }
    int playlistPage,playlistSize=1;
    void PlaylistMove(int dir){playlistPage=Math.Clamp(playlistPage+dir,0,Math.Max(0,(tracks.Count-1)/playlistSize));dirty=true;}
}
