public sealed partial class Nightshift
{
    int used,prevUsed,frameCount,measured;
    float sample,nextHud;
    readonly List<(float x,float y)> occupied=new();
    Surface Badge(string t,string color,float x,float y,bool cross=false){
        if(hud.Count<=used)hud.Add(new Surface(Root(),"HUD",232,38));
        var s=hud[used++];
        if(s.text!=t+color){
            s.text=t+color;
            s.Paint(d=>{
                if(cross){
                    d.Dot(116,19,3,"000000");d.Dot(116,19,2,mint);
                    for(int i=-1;i<=1;i+=2){
                        d.L(116+i*6,19,116+i*11,19,"0B1017",4);d.L(116,19+i*6,116,19+i*11,"0B1017",4);
                        d.L(116+i*6,19,116+i*11,19,mint,2);d.L(116,19+i*6,116,19+i*11,mint,2);
                    }
                }else{d.Box(1,2,230,34,10,"0D1119",null,217);d.Dot(16,19,3.8f,color);d.T(t,28,18,14,white,true,198);}
            });
        }
        float k=Scale();s.At(x,y,232*k,38*k);s.Show(true);return s;
    }
    void HideHud(){HideESP();foreach(var s in hud)s.Show(false);prevUsed=used=0;}
    void LabelAt(V pos,string title,string color,bool compact=false){
        var pixel=cam.WorldToScreenPoint(pos);
        float k=Scale(),limX=Screen.width*.5f-124*k,limY=Screen.height*.5f-27*k;
        float x=pixel.x-Screen.width*.5f,y=pixel.y-Screen.height*.5f;
        bool behind=pixel.z<0;
        if(behind){x=-x;y=-y;if(Math.Abs(x)<.01f)x=1;}
        string arrow="";
        if(behind || Math.Abs(x)>limX || Math.Abs(y)>limY){
            float v=1/Math.Max(.0001f,Math.Max(Math.Abs(x)/limX,Math.Abs(y)/limY));
            x*=v;y*=v;arrow=Math.Abs(x)>limX-.01f?(x>0?"→ ":"← "):(y>0?"↑ ":"↓ ");
        }
        if(behind)arrow+="↶ ";
        if(compact){x=Mathf.Clamp(x,-limX,limX);y=Mathf.Clamp(y,-limY,limY);}
        float dir=y>0?-1:1;
        for(int i=0;i<12 && occupied.Any(q=>Math.Abs(x-q.x)<234*k && Math.Abs(y-q.y)<37*k);i++)y+=dir*38*k;
        if(compact && (Math.Abs(y)>limY || occupied.Any(q=>Math.Abs(x-q.x)<234*k && Math.Abs(y-q.y)<37*k)))return;
        y=Mathf.Clamp(y,-limY,limY);occupied.Add((x,y));
        int distance=Mathf.RoundToInt(V.Distance(cam.transform.position,pos));
        Badge(arrow+title+"  ·  "+distance+" м",color,x,y);
    }
    void UpdateHud(){
        frameCount++;
        if(Now>sample+.5f){measured=Mathf.RoundToInt(frameCount/(Now-sample));frameCount=0;sample=Now;}
        if(!Walking){if(prevUsed>0 || prevRays>0 || silhouette!=null)HideHud();return;}
        Silhouette();
        if(Now<nextHud)return;
        nextHud=Now+.024f;used=0;occupied.Clear();
        float k=Scale(),x=-Screen.width*.5f+135*k,y=Screen.height*.5f-38*k;
        if(On(Opt.Cross))Badge("+",mint,0,0,true);
        if(On(Opt.Fps)){Badge($"FPS   {measured}     /     ×{Time.timeScale:0.##}",mint,x,y);y-=39*k;}
        if(On(Opt.Stats)){
            V v=p.transform.position;Badge($"X  {v.x:0.0}    Y  {v.y:0.0}    Z  {v.z:0.0}",mint,x,y);y-=39*k;
        }
        if(flying)Badge("ПОЛЁТ   /   F4 выйти",orange,x,y);
        if(On(Opt.Enemy)){
            if(G)LabelAt(granny.transform.position+V.up*4,"Granny","FF897F");
            if(Active(mother) && mother.agent && mother.agent.isOnNavMesh)LabelAt(mother.transform.position+V.up*2,"Мать-паук","EEA6FF");
            if(Active(spider) && !spider.spiderDead)LabelAt(spider.transform.position,"Паук",orange);
        }
        if(Exists(tracked))LabelAt(tracked.obj.transform.position,tracked.title,mint);
        ItemESP();
        if(On(Opt.Keys)||On(Opt.Loot)){
            int n=0;
            foreach(var item in loot){
                if(!Exists(item) || item.obj==tracked?.obj || (!On(Opt.Loot) && item.category!=1))continue;
                if(On(Opt.Esp) && (espGroup==0 || item.category==espGroup) && Distance(item)<=range){
                    var q=cam.WorldToViewportPoint(item.obj.transform.position);
                    if(q.z>0 && q.x>0 && q.x<1 && q.y>0 && q.y<1)continue;
                }
                LabelAt(item.obj.transform.position,item.title,item.category==1?"FFE18F":"96C3FF");
                if(++n>=5)break;
            }
        }
        for(int i=used;i<prevUsed;i++)hud[i].Show(false);
        prevUsed=used;
    }
}
