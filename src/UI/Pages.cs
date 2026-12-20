public sealed partial class Nightshift
{
    void Map(Draw d){
        int cols=span>=1230?4:3;
        float w=(span-(cols-1)*10)/cols,step=Math.Clamp((H-318)/(12/cols),62,110);
        for(int i=0;i<destinations.Length;i++){
            int j=i;var place=destinations[j];float x=left+(w+10)*(i%cols),y=100+step*(i/cols);
            bool over=HitAt(x,y,w,step-10,place.title,()=>Warp(place.pos,place.title));
            d.Box(x,y,w,step-10,11,over?hot:tile,over?"537875":line);
            float mid=y+step/2-5;
            d.T(place.title,x+17,mid-10,15,white,true);d.T(place.subtitle,x+17,mid+11,13,low);
            d.Icon("\uE709",x+w-30,mid,18,over?white:mint);
        }
        float top=100+(12/cols)*step+12,bw=(span-20)/3;
        Button(d,left,top,bw,40,"F5   Сохранить метку",SaveMark,true);
        if(mark!=null)Button(d,left+bw+10,top,bw,40,"F6   К метке",()=>Warp(mark,"Метка"));
        else d.T("Метка не задана",left+bw+10,top+20,13,muted,true,bw,1);
        if(back!=null)Button(d,end-bw,top,bw,40,"Вернуться назад",()=>Warp(back,"Назад"));
        else d.T("Нет переходов",end-bw,top+20,13,muted,true,bw,1);
        if(H-top>240){
            V v=p.transform.position;
            d.Banner(left,top+65,span,132);
            d.T("Текущая позиция",left+25,top+105,18,white,true);d.T($"X   {v.x:0.00}       Y   {v.y:0.00}       Z   {v.z:0.00}",left+26,top+146,15,mint,true);
        }
        Strip(d,"Возврат сработает, если место свободно и под ногами есть пол.");
    }
    Item[] Chosen()=>loot.Where(i=>Exists(i) && (group==0 || i.category==group)).ToArray();
    int itemRows=>Math.Max(1,(int)((H-310)/40));
    int itemCols=>Math.Clamp((int)(span/407),2,5);
    int itemCount=>itemRows*itemCols;
    void ChangeItems(int dir){itemPage=Math.Clamp(itemPage+dir,0,Math.Max(0,(Chosen().Length-1)/itemCount));dirty=true;}
    void Items(Draw d){
        float xx=left;
        int[] widths={64,90,134,76,97,96};
        for(int i=0;i<groups.Length;i++){
            int j=i;Button(d,xx,98,widths[i],32,groups[i],()=>{group=j;itemPage=0;},group==i);xx+=widths[i]+7;
        }
        Button(d,end-176,98,176,32,"ESP для этой группы",()=>{espGroup=group;Set(Opt.Esp,true);Toast("Фильтр ESP   /   "+groups[espGroup]);},On(Opt.Esp)&&espGroup==group);
        var arr=Chosen();int total=Math.Max(1,(arr.Length+itemCount-1)/itemCount);
        itemPage=Math.Clamp(itemPage,0,total-1);
        int cols=itemCols,count=Math.Min(arr.Length-itemPage*itemCount,itemCount),nr=Math.Max(1,(count+cols-1)/cols);
        float w=(span-12*(cols-1))/cols;
        if(arr.Length==0)d.T("В этой категории пока нет предметов",left,300,16,low,true,span,1);
        for(int i=0;i<count;i++){
            var item=arr[i+itemPage*itemCount];float x=left+(i/nr)*(w+12),y=169+40*(i%nr);bool selected=tracked?.obj==item.obj;
            if(i%nr==0){d.Label("ПРЕДМЕТ",x+12,150);d.Label("МЕТРЫ",x+w-212,150);}
            d.Box(x,y,w,36,7,selected?"203836":tile);
            d.Dot(x+12,y+18,3.2f,item.category==1?orange:mint);
            d.T(item.title,x+23,y+17,13.5f,white,true,w-241);
            d.T($"{Distance(item):0.0}",x+w-212,y+17,12.5f,low);
            Button(d,x+w-161,y+4,62,28,selected?"Снять":"Метка",()=>Track(item),selected);
            Button(d,x+w-93,y+4,88,28,"Подтянуть",()=>Bring(item));
        }
        float bottom=H-140;
        if(itemPage>0)Button(d,left,bottom,40,31,"←",()=>ChangeItems(-1));
        d.T($"{itemPage+1}  /  {total}",left+40,bottom+15,13,low,true,74,1);
        if(itemPage<total-1)Button(d,left+114,bottom,40,31,"→",()=>ChangeItems(1));
        d.T("Найдено   "+arr.Length,left+181,bottom+15,13,low);
        if(dropUndo!=null && Exists(dropUndo.item))Button(d,end-203,bottom,203,31,"Вернуть предмет",UndoBring);
        Strip(d,"Колесо мыши листает список. После переноса опусти взгляд и нажми E.");
    }
    void Overlay(Draw d){
        Toggle(d,0,0,"Чамсы Granny","Цветная заливка сквозь стены",Opt.Chams,null,G);
        Toggle(d,1,0,"Обводка Granny","Подвижный контур модели",Opt.Outline,null,G);
        Step(d,0,1,"Плотность заливки","Непрозрачность",chamsAlpha,15,95,10,v=>{chamsAlpha=(int)v;if(G)Set(Opt.Chams,true);},"%",G);
        Step(d,1,1,"Толщина контура","В пикселях",edge,1,5,1,v=>{edge=(int)v;if(G)Set(Opt.Outline,true);}," px",G);
        Toggle(d,0,2,"ESP предметов","Подписи и расстояние",Opt.Esp);
        Toggle(d,1,2,"Линии к предметам","От края экрана к цели",Opt.Lines);
        Step(d,0,3,"Дальность ESP","Радиус поиска",range,10,120,10,v=>range=v," м");
        Step(d,1,3,"Цели ESP","Лимит ближайших вещей",limit,4,48,4,v=>limit=(int)v,"");
        Toggle(d,0,4,"Метки врагов","Granny и пауки",Opt.Enemy);
        Toggle(d,1,4,"Прицел","Контрастная точка с рисками",Opt.Cross);
        Toggle(d,0,5,"Счётчик FPS","Частота кадров и время",Opt.Fps);
        Toggle(d,1,5,"Координаты","Положение игрока по XYZ",Opt.Stats);
        float sy=rowY+6*rowHeight+2;
        float w=(workSpan-35)/6;
        for(int i=0;i<groups.Length;i++){int j=i;Button(d,left+(w+7)*i,sy,w,30,groups[i],()=>{espGroup=j;Set(Opt.Esp,true);},espGroup==i);}
        float cy=sy+39;
        d.T("Цвет Granny",left,cy+13,13,low,true);
        for(int i=0;i<palette.Length;i++){
            int j=i;float x=left+107+i*32;
            bool hover=HitAt(x-12,cy,26,26,"Цвет "+j,()=>tint=j);
            if(j==tint || hover){d.Dot(x,cy+13,12,white);d.Dot(x,cy+13,10,dark);}d.Dot(x,cy+13,8,palette[i]);
        }
        Button(d,left+workSpan-340,cy,157,28,"Поиск ключей",()=>Flip(Opt.Keys),On(Opt.Keys));
        Button(d,left+workSpan-175,cy,175,28,"Поиск предметов",()=>Flip(Opt.Loot),On(Opt.Loot));
        Strip(d,Exists(tracked)?"Цель   /   "+tracked.title:"Фильтр применяется к ESP и линиям. Поиск показывает пять ближайших вещей.",Exists(tracked)?"Убрать метку":"К предметам",()=>{if(Exists(tracked))tracked=null;else SwitchPage(4);});
    }
    void Vision(Draw d){
        Toggle(d,0,0,"Фонарь","Тёплый свет от камеры",Opt.Lamp,"F2");
        Step(d,1,0,"Яркость","Мощность фонаря",light,.2f,6.2f,.4f,v=>{light=v;Set(Opt.Lamp,true);},"");
        Step(d,0,1,"Поле зрения","Основная камера",fov,45,105,5,v=>{fov=v;Set(Opt.Zoom,false);cam.fieldOfView=v;},"°");
        Toggle(d,1,1,"Приближение","Поле зрения 32°",Opt.Zoom);
        Toggle(d,0,2,"Туман","Холодная дымка в доме",Opt.Dark);
        Toggle(d,1,2,"Без звука","Выключить звук игры",Opt.Mute);
        Toggle(d,0,3,"Красный свет","Подсветка в красных тонах",Opt.Red);
        Toggle(d,1,3,"Диско","Плавная смена цветов",Opt.Disco);
        Toggle(d,0,4,"Прицел","Метка в центре кадра",Opt.Cross);
        Toggle(d,1,4,"Тихие шаги","Убрать звук шагов",Opt.Steps,null,feet);
        Toggle(d,0,5,"Фуллбрайт","Равномерное освещение",Opt.Bright);
        Step(d,1,5,"Свет в доме","Интенсивность фуллбрайта",bright,.5f,2,.25f,v=>{bright=v;Set(Opt.Bright,true);Brighten();});
        Strip(d,"Диско меняет цвет света, даже если включена красная подсветка.");
    }
    void Chaos(Draw d){
        Step(d,0,0,"Темп игры","Замедление и ускорение",tempo,.25f,2,.25f,SetTempo);
        Step(d,1,0,"Гравитация","Физика свободных вещей",grav,.25f,2,.25f,v=>{grav=v;Physics.gravity=baseGravity*v;});
        Step(d,0,1,"Размер Granny","Масштаб модели",gSize,.4f,2,.2f,ChangeGSize,"×",G && model);
        Step(d,1,1,"Темп Granny","Ходьба и погоня",gSpeed,.25f,3,.25f,ChangeGSpeed,"×",G);
        Toggle(d,0,2,"Диско","Радужное освещение",Opt.Disco);
        Toggle(d,1,2,"Мягкое падение","Сбрасывать время падения",Opt.Safe);
        float bw=colWidth;
        Button(d,left,rowY+3*rowHeight,bw,rowHeight-10,"Подбросить вещи",()=>Pulse(true),true,"\uE74A");
        Button(d,left+bw+10,rowY+3*rowHeight,bw,rowHeight-10,"Ударная волна",()=>Pulse(false),false,"\uE945");
        Button(d,left,rowY+4*rowHeight,bw,rowHeight-10,"Буллет-тайм   ×0.25",()=>SetTempo(.25f),tempo==.25f);
        Button(d,left+bw+10,rowY+4*rowHeight,bw,rowHeight-10,"Обычное время",()=>SetTempo(1),tempo==1);
        Toggle(d,0,5,"Радужный туман","Цвет меняется плавно",Opt.Rainbow);
        Button(d,left+bw+10,rowY+5*rowHeight,bw,rowHeight-10,"Музыка и свет",()=>SwitchPage(8));
        Strip(d,"Импульс действует на свободную мебель и коробки после снятия паузы.");
    }
}
