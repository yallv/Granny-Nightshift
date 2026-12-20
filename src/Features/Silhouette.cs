using System.Runtime.InteropServices;
public sealed partial class Nightshift
{
    readonly string[] palette={"FF6D82","82E6C7","FFBE75","80BDFF","CC92FF","FFFFFF"};
    int tint,edge=2,chamsAlpha=55,limit=16,espGroup;
    float range=60;
    SkinnedMeshRenderer skin;
    Mesh baked;
    int[] elements;
    Surface silhouette;
    int[] colors;
    byte[] mask2;
    (float x,float y)[] projected;
    int rasterPixels;
    bool warned;
    float meshUpdate;
    readonly List<Surface> rays=new();
    int rayCount,prevRays;
    void ClearESP(){
        HideESP();
        silhouette?.Dispose();silhouette=null;
        if(baked)O.Destroy(baked);baked=null;skin=null;elements=null;
        foreach(var s in rays)s.Dispose();rays.Clear();warned=false;
    }
    void HideESP(){
        silhouette?.Show(false);
        foreach(var s in rays)s.Show(false);
        rayCount=prevRays=0;
    }
    void Silhouette(){
        if((!On(Opt.Chams)&&!On(Opt.Outline)) || !G || !model || !Walking){
            silhouette?.Show(false);return;
        }
        if(Now<meshUpdate)return;
        meshUpdate=Now+.015f;
        try{
            if(!skin){
                skin=O.FindObjectsOfType<SkinnedMeshRenderer>(true).FirstOrDefault(s=>s && s.transform.IsChildOf(model) && s.gameObject.name=="Granny");
                if(!skin)return;
            }
            if(!skin.enabled || !skin.gameObject.activeInHierarchy){silhouette?.Show(false);return;}
            var center=cam.WorldToScreenPoint(granny.transform.position+V.up*(2.5f*gSize));
            if(center.z<-.4f){silhouette?.Show(false);return;}
            if(!baked)baked=new Mesh();
            // Return vertices in the mesh's own units. Each local axis has a different scale.
            skin.BakeMesh(baked,true);
            var vertices=baked.vertices;
            if(elements==null)elements=baked.triangles;
            if(vertices.Length==0 || elements.Length==0){silhouette?.Show(false);return;}
            if(projected==null || projected.Length!=vertices.Length)projected=new (float,float)[vertices.Length];
            var m=cam.projectionMatrix*cam.worldToCameraMatrix*skin.transform.localToWorldMatrix;
            float sw=Screen.width*.5f,sh=Screen.height*.5f;
            float x0=sw*2,y0=sh*2,x1=0,y1=0;
            for(int i=0;i<vertices.Length;i++){
                var a=vertices[i];
                float z=m.m30*a.x+m.m31*a.y+m.m32*a.z+m.m33;
                if(z<=.025f){projected[i]=(float.NaN,float.NaN);continue;}
                float x=sw+sw*(m.m00*a.x+m.m01*a.y+m.m02*a.z+m.m03)/z;
                float y=sh-sh*(m.m10*a.x+m.m11*a.y+m.m12*a.z+m.m13)/z;
                projected[i]=(x,y);
                x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);
            }
            if(x1<=0 || x0>=sw*2 || y1<=0 || y0>=sh*2){silhouette?.Show(false);return;}
            x0=(int)Math.Max(-8,x0-7);y0=(int)Math.Max(-8,y0-7);
            x1=(int)Math.Min(sw*2+8,x1+8);y1=(int)Math.Min(sh*2+8,y1+8);
            float screenW=x1-x0,screenH=y1-y0;
            float factor=Math.Min(1,Math.Min(496/screenW,608/screenH));
            int w=Math.Clamp(((int)(screenW*factor)+63)/64*64,64,512);
            int h=Math.Clamp(((int)(screenH*factor)+63)/64*64,64,640);
            if(silhouette==null || silhouette.w!=w || silhouette.h!=h){
                silhouette?.Dispose();silhouette=new Surface(Root(),"Granny silhouette",w,h);
                colors=new int[w*h];mask2=new byte[w*h];
            }else Array.Clear(mask2,0,mask2.Length);
            for(int i=0;i<projected.Length;i++){
                var q=projected[i];projected[i]=((q.x-x0)*w/screenW,(q.y-y0)*h/screenH);
            }
            for(int i=0;i+2<elements.Length;i+=3){
                var a=projected[elements[i]];var b=projected[elements[i+1]];var c=projected[elements[i+2]];
                if(!float.IsFinite(a.x+b.x+c.x))continue;
                if(a.y>b.y)(a,b)=(b,a);
                if(a.y>c.y)(a,c)=(c,a);
                if(b.y>c.y)(b,c)=(c,b);
                float rise=c.y-a.y;if(rise<.00001f)continue;
                int top=Math.Max(0,(int)Math.Ceiling(a.y-.5f)),bottom=Math.Min(h,(int)Math.Ceiling(c.y-.5f));
                for(int row=top;row<bottom;row++){
                    float y=row+.5f;
                    float left=a.x+(c.x-a.x)*(y-a.y)/rise;
                    float right=y<b.y?a.x+(b.x-a.x)*(y-a.y)/(b.y-a.y):b.x+(c.x-b.x)*(y-b.y)/(c.y-b.y);
                    if(right<left)(left,right)=(right,left);
                    int start=Math.Max(0,(int)Math.Ceiling(left-.51f)),stop=Math.Min(w,(int)Math.Ceiling(right-.49f));
                    if(stop>start)Array.Fill(mask2,(byte)1,row*w+start,stop-start);
                }
            }
            int rgb=Convert.ToInt32(palette[tint],16);
            int fill=On(Opt.Chams)?(rgb|((chamsAlpha*255/100)<<24)):0;
            int border=rgb|unchecked((int)0xFF000000);
            bool outline=On(Opt.Outline);
            int thick=Math.Clamp((int)Math.Round(edge*w/screenW),1,7);
            rasterPixels=0;
            for(int i=0;i<mask2.Length;i++){
                if(mask2[i]!=0){colors[i]=fill;rasterPixels++;continue;}
                colors[i]=0;
                if(!outline)continue;
                int x=i%w;
                for(int d=1;d<=thick;d++){
                    int dy=d*w;
                    if((x>=d && mask2[i-d]>0)||(x+d<w && mask2[i+d]>0)||(i>=dy && mask2[i-dy]>0)||(i+dy<mask2.Length && mask2[i+dy]>0)){colors[i]=border;break;}
                }
            }
            var pin=GCHandle.Alloc(colors,GCHandleType.Pinned);
            try{silhouette.texture.LoadRawTextureData(pin.AddrOfPinnedObject(),colors.Length*4);}
            finally{pin.Free();}
            silhouette.texture.Apply(false,false);
            silhouette.At(x0+screenW/2-sw,sh-y0-screenH/2,screenW,screenH);
            silhouette.Show(rasterPixels>0);
        }catch(Exception e){
            silhouette?.Show(false);flags.Remove(Opt.Chams);flags.Remove(Opt.Outline);
            if(!warned){warned=true;LoggerInstance.Warning(e.ToString());}
            Toast("Не удалось прочитать модель Granny");
        }
    }
    void Ray(float x,float y,string color){
        if(rayCount>=rays.Count)rays.Add(new Surface(Root(),"ESP trace",2,2));
        var s=rays[rayCount++];
        if(s.text!=color){s.text=color;s.Paint(d=>d.g.Clear(Draw.C(color,167)));}
        float y0=38-Screen.height*.5f;
        float len=MathF.Sqrt(x*x+(y-y0)*(y-y0));
        s.At(x/2,(y0+y)/2,len,1.55f);
        s.img.rectTransform.localEulerAngles=new V(0,0,MathF.Atan2(y-y0,x)*57.29578f);s.Show(true);
    }
    void ItemESP(){
        rayCount=0;
        if(On(Opt.Esp)||On(Opt.Lines)){
            int shown=0;float halfW=Screen.width*.5f,halfH=Screen.height*.5f;
            foreach(var item in loot){
                if(!Exists(item) || (espGroup!=0 && item.category!=espGroup) || Distance(item)>range)continue;
                var pos=item.obj.transform.position;
                var pt=cam.WorldToScreenPoint(pos);
                if(pt.z<.05f || pt.x<0 || pt.y<0 || pt.x>2*halfW || pt.y>2*halfH)continue;
                string color=item.category switch{1=>"FFCC78",2=>"8CDEFF",3=>"C6B2FF",4=>"FF9388",_=>mint};
                if(On(Opt.Lines))Ray(pt.x-halfW,pt.y-halfH,color);
                if(On(Opt.Esp) && item.obj!=tracked?.obj)LabelAt(pos,item.title,color,true);
                if(++shown>=limit)break;
            }
        }
        for(int i=rayCount;i<prevRays;i++)rays[i].Show(false);
        prevRays=rayCount;
    }
}
