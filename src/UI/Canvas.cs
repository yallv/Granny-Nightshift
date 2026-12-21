using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using UnityEngine.UI;
using DColor=System.Drawing.Color;
using RectF=System.Drawing.RectangleF;
using Graf=System.Drawing.Graphics;
using Font=System.Drawing.Font;
using Pen=System.Drawing.Pen;
using Brush=System.Drawing.SolidBrush;
using FontStyle=System.Drawing.FontStyle;
using Point=System.Drawing.PointF;

public sealed partial class Nightshift
{
    float W,H;
    int zoomLevel=1;
    readonly float[] scales={.87f,1f,1.15f,1.3f,1.5f};
    string ZoomPath=>Path.Combine(folder,"scale.txt");
    string folder;
    void Preferences(){
        try{
            folder=Path.Combine(Path.GetDirectoryName(Application.dataPath),"UserData","Nightshift");
            musicRoot=folder;
            Directory.CreateDirectory(MusicPath);
            if(File.Exists(ZoomPath)&&int.TryParse(File.ReadAllText(ZoomPath),out int saved))zoomLevel=Math.Clamp(saved,0,scales.Length-1);
        }catch(Exception e){LoggerInstance.Warning(e.Message);}
    }
    void ZoomBy(int dir){
        zoomLevel=Math.Clamp(dir==0?1:zoomLevel+dir,0,scales.Length-1);
        try{File.WriteAllText(ZoomPath,zoomLevel.ToString());}catch{Toast("Не удалось сохранить масштаб");}
        hovered=-1;dirty=true;
    }
    const string mint="82E6C7",orange="FFBA8D",white="F1F4F7",low="A2ABBC",muted="8793A8",line="2B3240",dark="12161F",tile="1C222E",hot="283241",ink="0B2622";
    int width,height;
    float scale,noticeEnd,toastEnd;
    bool dirty;
    string notice="";
    int hovered=-1;
    sealed class Hit(RectF bounds,Action act,string title){ public RectF rect=bounds;public Action action=act;public string name=title; }
    List<Hit> hits=new();
    Canvas canvas;
    Surface menu,shade,toast;
    List<Surface> hud=new();
    Canvas Root(){
        if(!canvas){
            var obj=new GameObject("Nightshift");
            canvas=obj.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
        }
        return canvas;
    }
    sealed class Surface{
        public Texture2D texture;
        public RawImage img;
        public string text;
        public int w,h;
        public Surface(Canvas root,string name,int w,int h){
            this.w=w;this.h=h;
            var obj=new GameObject(name);obj.transform.SetParent(root.transform,false);
            img=obj.AddComponent<RawImage>();img.raycastTarget=false;
            texture=new Texture2D(w,h,TextureFormat.BGRA32,false);
            texture.wrapMode=TextureWrapMode.Clamp;texture.filterMode=FilterMode.Bilinear;
            img.texture=texture;img.uvRect=new Rect(0,1,1,-1);
        }
        public void At(float x,float y,float a,float b){
            var r=img.rectTransform;
            r.sizeDelta=new Vector2(a,b);r.anchoredPosition=new Vector2(x,y);
        }
        public void Paint(Action<Draw> paint){
            using var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb);
            using(var g=Graf.FromImage(bmp)){
                g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                paint(new Draw(g));
            }
            var data=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{texture.LoadRawTextureData(data.Scan0,w*h*4);}finally{bmp.UnlockBits(data);}
            texture.Apply(false,false);
        }
        public void Show(bool value){if(img && img.enabled!=value)img.enabled=value;}
        public void Dispose(){if(texture)O.Destroy(texture);if(img)O.Destroy(img.gameObject);}
    }
    sealed class Draw{
        public readonly Graf g;
        public Draw(Graf g){this.g=g;}
        public static DColor C(string color,int alpha=255)=>DColor.FromArgb(alpha,DColor.FromArgb(Convert.ToInt32(color,16)));
        public static GraphicsPath Path(float x,float y,float w,float h,float r){
            var p=new GraphicsPath();
            if(r<=0){p.AddRectangle(new RectF(x,y,w,h));return p;}
            float d=Math.Min(Math.Min(w,h),r*2);
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
        }
        public void Box(float x,float y,float w,float h,float r,string color,string border=null,int alpha=255){
            using var path=Path(x,y,w,h,r);using var b=new Brush(C(color,alpha));g.FillPath(b,path);
            if(border!=null){using var pen=new Pen(C(border));g.DrawPath(pen,path);}
        }
        public void Dot(float x,float y,float r,string c,int alpha=255){
            using var b=new Brush(C(c,alpha));g.FillEllipse(b,x-r,y-r,2*r,2*r);
        }
        public void Poly(string c,params float[] pts){
            using var b=new Brush(C(c));var a=new Point[pts.Length/2];for(int i=0;i<a.Length;i++)a[i]=new(pts[2*i],pts[2*i+1]);g.FillPolygon(b,a);
        }
        public void L(float x,float y,float a,float b,string c,float s=1){
            using var p=new Pen(C(c),s);p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,x,y,a,b);
        }
        public void T(string t,float x,float y,float size=16,string c=white,bool bold=false,float w=0,int align=0,string font="Segoe UI"){
            using var f=new Font(bold && font=="Segoe UI"?"Segoe UI Semibold":font,size,FontStyle.Regular,GraphicsUnit.Pixel);
            using var b=new Brush(C(c));using var sf=new StringFormat(StringFormat.GenericTypographic);
            sf.LineAlignment=StringAlignment.Center;sf.Alignment=(StringAlignment)align;sf.Trimming=StringTrimming.EllipsisCharacter;sf.FormatFlags=StringFormatFlags.NoWrap;
            g.DrawString(t,f,b,new RectF(x,y-size,w==0?900:w,size*2),sf);
        }
        public void Icon(string glyph,float x,float y,float size=20,string c=white)=>T(glyph,x-size,y,size,c,false,size*2,1,"Segoe MDL2 Assets");
        public void Key(string key,float x,float y,int w=36){
            Box(x,y-12,w,24,6,"242C39","394252");T(key,x,y,12,"C3CBDA",true,w,1);
        }
        public void Label(string t,float x,float y)=>T(t,x,y,12,muted,true);
        public void Logo(){
            Dot(43,48,20,mint);Dot(50,41,17,"161B25");Dot(52,44,3,mint);
            L(51,34,51,25,mint,1.6f);L(47,30,55,30,mint,1.6f);
            T("NIGHTSHIFT",77,42,19,white,true);T("G R A N N Y   /   1.3.5",78,64,10,muted,true);
        }
        public void Banner(float x,float y,float w,float h){
            var state=g.Save();
            using var path=Path(x,y,w,h,16);
            g.SetClip(path);
            using var bg=new LinearGradientBrush(new RectF(x,y,w,h),C("1D3738"),C("466669"),4f);
            g.FillPath(bg,path);
            var rng=new System.Random(101);
            for(int i=0;i<w/9;i++)Dot(x+260+rng.Next((int)w-260),y+rng.Next((int)h-15),i%7==0?1.2f:.65f,"F5F4DC",155);
            float mx=x+w-126,my=y+h*.43f;
            for(int i=1;i<=5;i++)Dot(mx,my,41+9*i,"FFFFD6",10);
            Dot(mx,my,42,"F6E5B8");
            for(int k=0;k<3;k++){
                var c=k switch{0=>"36565B",1=>"294449",_=>"182F36"};
                for(int i=0;i<(w-280)/8;i++){
                    float a=x+292+i*8+rng.Next(8),b=y+h-7+12*k;
                    float z=22+rng.Next(42)+18*Mathf.Sin(.026f*i*8+k)+k*5;
                    if(a>x+w-100)z+=10;
                    for(int j=0;j<4;j++){
                        float s=z*(.06f+j*.029f),yy=b-z+.18f*j*z;
                        Poly(c,a,yy,a-s,yy+z*.44f,a+s,yy+z*.44f);
                    }
                }
            }
            float X=x+w-245,Y=y+h-27;
            Poly("11232B",X-80,Y+7,X-40,Y-5,X+57,Y-2,X+125,Y+15,x+w,Y,x+w,y+h,x+w-460,y+h);
            Box(X-25,Y-46,75,47,0,"101F27");Box(X+28,Y-69,9,24,0,"101F27");
            Poly("101F27",X-36,Y-42,X-7,Y-73,X+25,Y-73,X+59,Y-42);
            Poly("1A3338",X-27,Y-42,X-7,Y-68,X+13,Y-42,X+13,Y,X-27,Y);
            Box(X-11,Y-20,9,20,0,"101F27");
            for(int i=0;i<3;i++){float a=X-13+i*19;Box(a,Y-37,6,9,0,orange);L(a+3,Y-37,a+3,Y-28,"15242D");}
            Box(X+32,Y-18,8,11,0,orange);
            for(int i=0;i<5;i++){
                float a=x+w-i*21,b=y+h+10,z=60+rng.Next(77);for(int j=0;j<5;j++){
                    float u=4+j*4,v=b-z+j*z*.15f;Poly("10232B",a,v,a-u,v+z*.42f,a+u,v+z*.42f);
                }
            }
            using var fade=new LinearGradientBrush(new RectF(x,y,480,h),C("1D3738"),C("1D3738",0),0f);
            g.FillRectangle(fade,x,y,478,h);
            g.Restore(state);
        }
    }
    void CleanupUI(){
        ReleaseTextures();
        ClearESP();ClearParty();menu?.Dispose();shade?.Dispose();toast?.Dispose();
        foreach(var a in hud)a.Dispose();hud.Clear();
        menu=shade=toast=null;hits.Clear();
        if(canvas)O.Destroy(canvas.gameObject);canvas=null;
        if(lamp)O.Destroy(lamp.gameObject);lamp=null;
    }
    float Scale()=>Math.Clamp(Math.Min(Screen.width/1650f,Screen.height/980f),.78f,1.2f);
    void Render(){
        width=Screen.width;height=Screen.height;
        if(width<32 || height<32)return;
        int pad=width<1300?6:14;
        int px=width-pad*2,py=height-pad*2;
        scale=Math.Min(scales[zoomLevel],Math.Min(px/1120f,py/655f));
        W=px/scale;H=py/scale;
        if(shade==null){
            shade=new Surface(Root(),"Shade",2,2);
            shade.Paint(d=>d.g.Clear(Draw.C("040810",168)));
        }
        if(menu==null || menu.w!=px || menu.h!=py){
            menu?.Dispose();
            menu=new Surface(Root(),"Panel",px,py);
            menu.texture.filterMode=FilterMode.Point;
        }
        shade.At(0,0,width,height);shade.Show(true);
        menu.At(0,0,px,py);menu.Show(true);
        if(Now>noticeEnd)notice="";
        hits.Clear();menu.Paint(d=>{d.g.ScaleTransform(scale,scale);Panel(d);});dirty=false;
    }
    void Toast(string t,float duration=2.35f){
        if(resetting)return;
        if(toast!=null && !toast.img){toast.Dispose();toast=null;}
        if(open){notice=t;noticeEnd=Now+duration;dirty=true;return;}
        toast??=new Surface(Root(),"Info",616,54);float s=Scale();
        toast.At(0,Screen.height*.405f,616*s,54*s);
        toast.Paint(d=>{
            d.Box(0,2,616,49,15,"101720","415159",246);d.Dot(25,26,4,mint);d.T(t,45,26,16,white,true,562);
        });
        toast.Show(true);toastEnd=Now+duration;
    }
    void HideExpired(){if(toast!=null && Now>=toastEnd)toast.Show(false);}
}
