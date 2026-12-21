public sealed partial class Nightshift
{
    enum Opt {Lamp,Freeze,Guard,Blind,Quiet,Traps,Mother,Spider,Jump,Safe,Haste,Steps,Wide,Dark,Disco,Mute,Enemy,Keys,Loot,Cross,Fps,Stats,Red,Zoom,Chams,Outline,Esp,Lines,Bright,Rainbow,Spin,Confetti,Ring,Spot,BigHead,Bounce}
    readonly HashSet<Opt> flags=new();
    bool On(Opt f)=>flags.Contains(f);
    float walk,sense,hurt,dead,reach,footVol,dropForce,see,walkG,runG,attack,baseFov,baseVol;
    float speed=1.75f,sens=1,jump=10,tempo=1,fov,light=2.2f,gSpeed=1,gSize=1,grav=1,throwPower=1;
    float baseTime,baseDensity,baseFogStart,baseFogEnd;
    bool baseFog,baseHit;
    FogMode baseMode;
    Color baseFogColor;
    V baseGravity,baseScale;
    Transform model;
    Light lamp;
    readonly List<Collider> quietTiles=new(),heldTrap=new();
    readonly List<Rigidbody> bodies=new();
    float nextPulse;
    void Snapshot(){
        walk=p.m_WalkSpeed;sense=p.mouseSens;hurt=p.fallHurtBad;dead=p.fallDead;
        baseFov=fov=cam.fieldOfView; baseTime=Time.timeScale;
        baseVol=AudioListener.volume;baseGravity=Physics.gravity;
        baseFog=RenderSettings.fog;baseMode=RenderSettings.fogMode;baseDensity=RenderSettings.fogDensity;
        baseFogColor=RenderSettings.fogColor;baseFogStart=RenderSettings.fogStartDistance;baseFogEnd=RenderSettings.fogEndDistance;
        if(feet)footVol=feet.volume;
        if(inv)dropForce=inv.dropForce;
        if(pick)reach=pick.rayThick;
        if(eye)see=eye.seeRange;
        if(granny){
            walkG=granny.walkSpeed;runG=granny.grannysFollowSpeed;attack=granny.attackDistance;baseHit=granny.dontHitPlayer;
            model=granny.animationHolder ? granny.animationHolder.transform : null;
            if(model)baseScale=model.localScale;
        }
        foreach(var b in O.FindObjectsOfType<Rigidbody>()){
            if(!b.isKinematic && b.gameObject.layer==0 && b.gameObject.tag=="Untagged" && b.transform.parent!=p.transform
              && new[]{"Kartong","LitetBord","ChairSR","Lampa","Burk","WoodenBox","ManikinDoll","Pedistal","RumBVLampa"}.Any(prefix=>b.name.StartsWith(prefix,StringComparison.Ordinal)))bodies.Add(b);
        }
    }
    void Flip(Opt f)=>Set(f,!On(f));
    void Set(Opt f,bool enabled){
        if(enabled==On(f))return;
        if(enabled)flags.Add(f);else flags.Remove(f);
        dirty=true;
        switch(f){
            case Opt.Freeze: if(dancer==null)PauseAgent(granny,enabled,0);break;
            case Opt.Mother: PauseAgent(mother,enabled,1);break;
            case Opt.Spider: if(spider)spider.enabled=!enabled;break;
            case Opt.Guard: if(granny){granny.dontHitPlayer=enabled||baseHit;granny.attackDistance=enabled?-100:attack;}break;
            case Opt.Blind: if(eye)eye.seeRange=enabled?0:see;break;
            case Opt.Haste: if(p)p.m_WalkSpeed=enabled?walk*speed:walk;break;
            case Opt.Steps: if(feet)feet.volume=enabled?0:footVol;break;
            case Opt.Safe: if(p){p.fallHurtBad=enabled?300:hurt;p.fallDead=enabled?600:dead;}break;
            case Opt.Wide: if(pick)pick.rayThick=enabled?Math.Max(reach*2.5f,.32f):reach;break;
            case Opt.Traps: if(enabled)Disarm();else Restore(heldTrap);break;
            case Opt.Quiet:
                if(enabled){
                    foreach(var h in O.FindObjectsOfType<GrannyHear>(true))foreach(var c in h.GetComponents<Collider>())Hold(c,quietTiles);
                }else Restore(quietTiles);
                break;
            case Opt.Lamp: case Opt.Disco: case Opt.Red: Lighting();break;
            case Opt.Rainbow:case Opt.Dark: UpdateFog();break;
            case Opt.Bright: Brighten();break;
            case Opt.Spin: PartyLights();break;
            case Opt.Mute: if(enabled)baseVol=AudioListener.volume;AudioListener.volume=enabled?0:baseVol;break;
            case Opt.Esp:case Opt.Lines:case Opt.Loot: case Opt.Keys: if(enabled)ScanLoot();break;
            case Opt.Zoom:if(cam)cam.fieldOfView=enabled?32:fov;break;
        }
        if(!open){
            string label=f switch{Opt.Freeze=>"Стоп Granny",Opt.Lamp=>"Фонарь",Opt.Haste=>"Ускорение",_=>""};
            if(label.Length>0)Toast(label+(enabled?"    /    ВКЛ":"    /    ВЫКЛ"));
        }
    }
    static void Hold(Collider c,List<Collider> list){if(c && c.enabled && c.isTrigger){list.Add(c);c.enabled=false;}}
    static void Restore(List<Collider> list){foreach(var c in list)if(c)c.enabled=true;list.Clear();}
    void Disarm(){foreach(var t in O.FindObjectsOfType<BearTrap>())foreach(var c in t.GetComponents<Collider>())Hold(c,heldTrap);}
    bool[] wasStopped=new bool[2],wasEnabled=new bool[2];
    void PauseAgent(Behaviour ai,bool pause,int index){
        if(!ai)return;
        var agent=ai.GetComponent<NavMeshAgent>();
        if(pause)wasEnabled[index]=ai.enabled;
        ai.enabled=!pause && wasEnabled[index];
        if(agent && agent.isActiveAndEnabled && agent.isOnNavMesh){
            if(pause)wasStopped[index]=agent.isStopped;
            agent.isStopped=pause||wasStopped[index];
        }
    }
    void Apply(){
        if(On(Opt.Haste))p.m_WalkSpeed=walk*speed;
        if(sens!=1)p.mouseSens=sense*sens;
        if(On(Opt.Safe)){p.fallDead=600;p.fallHurtBad=300;p.timeInAir=0;}
        if(On(Opt.Steps) && feet)feet.volume=0;
        if(On(Opt.Guard) && G){granny.dontHitPlayer=true;granny.attackDistance=-100;}
        if(On(Opt.Blind) && eye){
            eye.seeRange=0;eye.seePlayer=eye.seePlayerL=eye.seePlayerR=false;
            if(granny)granny.seePlayer=false;
        }
        if(gSpeed!=1 && G){granny.walkSpeed=walkG*gSpeed;granny.grannysFollowSpeed=runG*gSpeed;}
        if(On(Opt.Mute))AudioListener.volume=0;
        if(On(Opt.Zoom) || fov!=baseFov)cam.fieldOfView=On(Opt.Zoom)?32:fov;
        if(On(Opt.Lamp)||On(Opt.Disco)||On(Opt.Red))Lighting();
        if(On(Opt.Rainbow))UpdateFog();
        if(On(Opt.Spin))PartyLights();
    }
    void Lighting(){
        bool lit=On(Opt.Lamp)||On(Opt.Disco)||On(Opt.Red);
        if(!lit || !cam){if(lamp)lamp.enabled=false;return;}
        if(!lamp){
            var obj=new GameObject("Nightshift light");
            obj.transform.SetParent(cam.transform,false);obj.transform.localPosition=new V(0,.15f,.12f);
            lamp=obj.AddComponent<Light>();lamp.type=LightType.Point;lamp.shadows=LightShadows.None;lamp.range=22;
            lamp.renderMode=LightRenderMode.ForcePixel;
        }
        lamp.enabled=true;lamp.intensity=light;
        lamp.color=On(Opt.Disco)?Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime*.19f*cycle,1),.87f,1):On(Opt.Red)?new Color(1,.095f,.035f):new Color(1,.91f,.74f);
    }
    void Fog(bool enabled){
        RenderSettings.fogColor=enabled?new Color(.095f,.115f,.165f):baseFogColor;
        RenderSettings.fogDensity=enabled?.112f:baseDensity;
        RenderSettings.fogMode=enabled?FogMode.ExponentialSquared:baseMode;
        RenderSettings.fogStartDistance=enabled?1:baseFogStart;RenderSettings.fogEndDistance=enabled?15:baseFogEnd;
        RenderSettings.fog=enabled||baseFog;
    }
    void Pulse(bool up){
        if(Now<nextPulse){Toast("Подожди секунду");return;}
        int count=0;
        foreach(var b in bodies){
            if(!b || b.isKinematic || !b.gameObject.activeInHierarchy)continue;
            var direction=b.position-p.transform.position;
            if(!up && direction.magnitude>25)continue;
            b.AddForce(up?V.up*5.8f:(direction.normalized+V.up*.65f)*8,ForceMode.VelocityChange);count++;
        }
        nextPulse=Now+1;
        Toast(count>0?$"Импульс получат предметы рядом  ·  {count}":"Нет свободных предметов в радиусе");
    }
    void SetTempo(float v){
        tempo=v;
        if(open)oldTime=baseTime*v;else Time.timeScale=baseTime*v;
    }
    void ChangeGSpeed(float v){
        gSpeed=v;
        if(granny){granny.walkSpeed=walkG*v;granny.grannysFollowSpeed=runG*v;}
    }
    void ChangeGSize(float v){gSize=v;if(model)model.localScale=baseScale*v;}
    void ResetFeatures(){
        ResetDances();
        danceFault=false;
        StopMusic();
        if(flying)EndFlight(true);
        foreach(var f in flags.ToArray())Set(f,false);
        if(tempo!=1)SetTempo(1);
        if(grav!=1){Physics.gravity=baseGravity;grav=1;}
        if(gSize!=1)ChangeGSize(1);
        if(gSpeed!=1)ChangeGSpeed(1);
        if(cam && fov!=baseFov)cam.fieldOfView=baseFov;
        if(p && sens!=1)p.mouseSens=sense;
        if(inv && throwPower!=1)inv.dropForce=dropForce;
        tracked=null;fov=baseFov;speed=1.75f;sens=throwPower=1;jump=10;light=2.2f;
        cycle=bright=1;fogStrength=.07f;range=60;limit=16;espGroup=tint=0;edge=2;chamsAlpha=55;
        dirty=true;
    }
    void Preset(int i){
        ResetFeatures();
        switch(i){
            case 0:
                Set(Opt.Lamp,true);Set(Opt.Keys,true);Set(Opt.Enemy,true);Set(Opt.Safe,true);Set(Opt.Quiet,true);break;
            case 1:
                if(G)Set(Opt.Freeze,true);if(mother)Set(Opt.Mother,true);if(spider)Set(Opt.Spider,true);
                Set(Opt.Lamp,true);Set(Opt.Traps,true);Set(Opt.Jump,true);Set(Opt.Haste,true);Set(Opt.Safe,true);break;
            case 2:
                SetTempo(1.25f);Set(Opt.Disco,true);Set(Opt.Jump,true);Set(Opt.Safe,true);jump=13;
                if(G){ChangeGSpeed(1.5f);if(model)ChangeGSize(.55f);}break;
        }
        Toast("Применён режим «"+presets[i]+"»");
    }
}
