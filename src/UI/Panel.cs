public sealed partial class Nightshift
{
    int page,group,itemPage;
    readonly string[] tabs={"Обзор","Игрок","Противники","Телепорт","Предметы","ESP и HUD","Камера и звук","Хаос","Угар","Текстуры"};
    readonly string[] icons={"\uE80F","\uE77B","\uE7BA","\uE707","\uE8B7","\uE7C4","\uE714","\uE945","\uE8D6","\uE91B"};
    readonly string[] presets={"Разведка","Песочница","Переполох"};
    readonly string[] groups={"Все","Ключи","Инструменты","Авто","Оружие","Разное"};
    readonly string[] subtitles={
        "Режимы и быстрые действия","Перемещение и взаимодействие","Поведение обитателей дома","12 мест и своя точка возврата",
        "Вещи в доме по расстоянию от игрока","Силуэт Granny и метки сквозь стены","Обзор, освещение и звук игры","Время, масштаб и физика предметов","Своя музыка, свет и цветной туман","Импорт ZIP и восстановление текстур"
    };
    float left=>224;
    float span=>W-left-22;
    float end=>W-22;
    float workSpan=>span>=1160?span*.68f:span;
    float colWidth=0;
    float rowY=98;
    float rowHeight=>Math.Clamp((H-(page==5?284:214))/6,61,81);
    int ActiveCount=>flags.Count+(flying?1:0)+(tempo!=1?1:0)+(grav!=1?1:0)+(gSpeed!=1?1:0)+(gSize!=1?1:0)+(fov!=baseFov?1:0)+(sens!=1?1:0)+(throwPower!=1?1:0);
    void SwitchPage(int n){
        page=n;hovered=-1;dirty=true;notice="";
        if(n==4)ScanLoot();
        if(n==8 || n==0)RefreshTracks();
    }
    bool HitAt(float x,float y,float w,float h,string label,Action a){
        hits.Add(new Hit(new(x,y,w,h),a,label));return hovered==hits.Count-1;
    }
    void Button(Draw d,float x,float y,float w,float h,string text,Action a,bool active=false,string glyph=null){
        bool over=HitAt(x,y,w,h,text,a);
        d.Box(x,y,w,h,7,over?(active?"A2F3D9":hot):active?mint:"222A37",active?null:over?"60798A":"343F4E");
        if(glyph!=null)d.Icon(glyph,x+17,y+h/2,14,active?ink:mint);
        d.T(text,x+(glyph==null?1:20),y+h/2,13,active?ink:white,true,w-(glyph==null?2:24),1);
    }
    void Tile(Draw d,float x,float y,float w,float h,string title,string hint,bool enabled,Action action,string key=null,bool available=true){
        bool over=available && HitAt(x,y,w,h,title,action);
        d.Box(x,y,w,h,10,over?hot:enabled?"1B302F":tile,over?"526579":enabled?"305A51":line);
        float mid=y+h/2,tx=x+14;
        bool sub=h>=50;
        d.T(title,tx,mid-(sub?9:0),14,available?white:muted,true,w-(key==null?72:115));
        if(sub)d.T(available?hint:"Недоступно в этой сцене",tx,mid+11,12.5f,enabled?"A4C5C0":low,false,w-76);
        if(available){
            if(key!=null)d.Key(key,x+w-92,mid,32);
            d.Box(x+w-46,mid-9,33,18,9,enabled?mint:"424F63");
            d.Dot(x+w-(enabled?22:37),mid,6.35f,enabled?ink:"E2E9F1");
        }else d.T("—",x+w-34,mid,14,muted);
    }
    void Row(Draw d,int col,int row,string title,string hint,bool enabled,Action action,string key=null,bool available=true)
        =>Tile(d,left+col*(colWidth+10),rowY+row*rowHeight,colWidth,rowHeight-9,title,hint,enabled,action,key,available);
    void Toggle(Draw d,int col,int row,string text,string sub,Opt f,string key=null,bool ok=true)
        =>Row(d,col,row,text,sub,On(f),()=>Flip(f),key,ok);
    void Step(Draw d,int col,int row,string title,string hint,float current,float min,float max,float step,Action<float> apply,string suffix="×",bool ok=true){
        float x=left+col*(colWidth+10),y=rowY+row*rowHeight,w=colWidth,h=rowHeight-9,mid=y+h/2;
        d.Box(x,y,w,h,10,tile,line);
        d.T(title,x+14,mid-9,14,ok?white:muted,true,w-146);d.T(ok?hint:"Недоступно в этой сцене",x+14,mid+11,12.5f,low,false,w-145);
        if(!ok)return;
        void Mod(int dir){
            var n=Mathf.Clamp((float)Math.Round(current+step*dir,2),min,max);
            apply(n);dirty=true;
        }
        Button(d,x+w-121,mid-14,28,28,"−",()=>Mod(-1));
        d.T(current.ToString("0.##")+suffix,x+w-93,mid,13,mint,true,55,1);
        Button(d,x+w-38,mid-14,28,28,"+",()=>Mod(1));
    }
    void Strip(Draw d,string text,string title=null,Action action=null){
        d.Box(left,H-94,span,43,9,"19212B");
        d.Icon("\uE946",left+21,H-72,15,mint);d.T(text,left+41,H-73,13,low,false,span-(title==null?60:230));
        if(title!=null)Button(d,end-171,H-88,164,31,title,action);
    }
    void Panel(Draw d){
        colWidth=(workSpan-10)/2;rowY=98;
        d.Box(1,1,W-2,H-2,17,dark,"3A4352");
        d.Box(2,2,200,H-4,17,"161B25");d.Box(127,2,75,H-4,0,"161B25");d.L(202,2,202,H-2,line);
        var st=d.g.Save();d.g.ScaleTransform(.88f,.88f);d.Logo();d.g.Restore(st);d.L(17,82,185,82,line);
        d.Label("РАЗДЕЛЫ",23,108);
        for(int i=0;i<tabs.Length;i++){
            int n=i;float y=126+i*42;
            bool over=HitAt(12,y,178,37,tabs[n],()=>SwitchPage(n));
            if(page==i || over)d.Box(12,y,178,37,8,page==i?"213B39":hot);
            string c=page==i?mint:over?white:"B0BACD";
            d.Icon(icons[i],35,y+18,16,i==8 && page!=8?orange:c);d.T(tabs[i],56,y+18,14,c,true);
            if(page==i)d.Dot(174,y+18,3,mint);
        }
        d.L(19,H-106,184,H-106,line);
        bool panic=HitAt(12,H-99,178,46,"Сбросить",()=>{ResetFeatures();Toast("Эффекты сброшены. Позиции сохранены");});
        if(panic)d.Box(12,H-99,178,46,9,"37282E");
        d.Icon("\uE777",34,H-76,16,orange);d.T("Сбросить",55,H-76,14,orange,true);d.Key("F8",145,H-76,32);
        d.Dot(27,H-24,3.5f,mint);d.T("Игра на паузе",41,H-25,12.5f,low,true);
        d.T(tabs[page],left,31,23,white,true);d.T(subtitles[page],left+1,60,13,low);
        float sx=end-389;
        d.T("Масштаб",sx,41,13,low,true);
        Button(d,sx+74,27,29,29,"−",()=>ZoomBy(-1));
        bool zh=HitAt(sx+104,26,53,31,"Масштаб 1",()=>ZoomBy(0));
        d.T(scale.ToString("0.##"),sx+104,41,14,zh?white:mint,true,53,1);
        Button(d,sx+158,27,29,29,"+",()=>ZoomBy(1));
        d.Box(end-162,24,106,35,10,"1B2330",line);d.Icon("\uE823",end-143,41,15,mint);
        d.T("День "+(day?day.daysCounter.ToString("0"):"–"),end-127,41,13,white,true);
        bool close=HitAt(end-36,24,36,35,"Закрыть",Close);
        d.Box(end-36,24,36,35,10,close?hot:tile,line);d.Icon("\uE711",end-18,41,14,close?mint:white);
        d.L(left,82,end,82,line);
        switch(page){
            case 0:Overview(d);break;
            case 1:PlayerPage(d);break;
            case 2:Enemies(d);break;
            case 3:Map(d);break;
            case 4:Items(d);break;
            case 5:Overlay(d);break;
            case 6:Vision(d);break;
            case 7:Chaos(d);break;
            case 8:Party(d);break;
            case 9:TexturePackPage(d);break;
        }
        if(page is 1 or 2 or 5 or 6 or 7){
            if(span>workSpan)Shortcuts(d);
            float freeY=rowY+6*rowHeight+(page==5?98:24);
            if(H-freeY>235)QuickLocations(d,freeY);
        }
        d.L(left,H-42,end,H-42,line);
        if(notice!=""){d.Dot(left+9,H-21,4,mint);d.T(notice,left+23,H-22,13,mint,true,span-30);}
        else{
            d.Key("F1",left,H-21,30);d.T("Закрыть",left+39,H-22,12.5f,low);
            d.Key("TAB",left+117,H-21);d.T("Дальше",left+162,H-22,12.5f,low);
            d.T("Нажми на число масштаба для сброса",left+273,H-22,12.5f,muted);
            d.T("Активно   "+ActiveCount,end-170,H-22,13,mint,true,170,2);
        }
    }
    void QuickLocations(Draw d,float y){
        d.Label("БЫСТРЫЙ ПЕРЕХОД",left,y);
        float w=(span-5*9)/6;
        for(int i=0;i<12;i++){
            int n=i;var item=destinations[n];
            Button(d,left+i%6*(w+9),y+18+i/6*43,w,35,item.title,()=>Warp(item.pos,item.title));
        }
    }
    void Shortcuts(Draw d){
        float x=left+workSpan+18,w=end-x;
        d.Banner(x,98,w,124);
        d.T("Nightshift",x+18,125,17,white,true);
        d.T("Быстрые режимы",x+18,149,12,white);
        for(int i=0;i<3;i++){int j=i;Button(d,x+(w+6)/3*i,232,(w-12)/3,33,presets[i],()=>Preset(j));}
        d.Label("БЫСТРЫЙ ДОСТУП",x,289);
        (string title,Opt flag)[] entries=page==5?new[]{("Фонарь",Opt.Lamp),("Мягкое падение",Opt.Safe),("Прыжки",Opt.Jump),("Ускорение",Opt.Haste),("Тихие шаги",Opt.Steps)}:new[]{("Чамсы Granny",Opt.Chams),("Обводка Granny",Opt.Outline),("ESP предметов",Opt.Esp),("Линии к предметам",Opt.Lines),("Радужный туман",Opt.Rainbow)};
        for(int i=0;i<entries.Length;i++){
            var item=entries[i];Tile(d,x,307+i*46,w,39,item.title,"",On(item.flag),()=>Flip(item.flag),null,item.flag!=Opt.Chams && item.flag!=Opt.Outline || G);
        }
    }
    void Overview(Draw d){
        bool large=span>=1230 && H>=810;
        float bh=large?155:121;
        d.Banner(left,97,span,bh);
        d.T("Быстрые режимы",left+21,97+bh*.245f,20,white,true);
        d.T("Режим заменит текущие эффекты",left+22,97+bh*.45f,13,"C1D9D5");
        for(int i=0;i<3;i++){int j=i;Button(d,left+22+j*126,97+bh-49,116,33,presets[i],()=>Preset(j),i==0);}
        (string title,Opt flag,string hint,string key)[][] list={
            new[]{("Ускорение",Opt.Haste,"Скорость ходьбы","F7"),("Прыжки",Opt.Jump,"Пробел на земле",""),("Мягкое падение",Opt.Safe,"Без травм при падении",""),("Полёт сквозь стены",Opt.Jump,"Пробел вверх, Ctrl вниз","F4"),("Тихие шаги",Opt.Steps,"Отключить звук шагов",""),("Дальний подбор",Opt.Wide,"Увеличить радиус","")},
            new[]{("Стоп Granny",Opt.Freeze,"Остановить движение и ИИ","F3"),("Без удара Granny",Opt.Guard,"Защита от биты",""),("Слепая Granny",Opt.Blind,"Отключить зрение",""),("Тихие доски",Opt.Quiet,"Убрать скрип половиц",""),("Обход капканов",Opt.Traps,"Предотвратить захват",""),("Метки врагов",Opt.Enemy,"Местоположение и расстояние","")},
            new[]{("Чамсы Granny",Opt.Chams,"Цветной силуэт сквозь стены",""),("Обводка Granny",Opt.Outline,"Контур по краю модели",""),("ESP предметов",Opt.Esp,"Название и расстояние",""),("Линии к предметам",Opt.Lines,"Луч к каждой цели",""),("Поиск ключей",Opt.Keys,"Ближайшие ключи",""),("Прицел",Opt.Cross,"Точка в центре экрана","")},
            new[]{("Фуллбрайт",Opt.Bright,"Осветить весь дом",""),("Фонарь",Opt.Lamp,"Тёплый свет от камеры","F2"),("Диско",Opt.Disco,"Переливы света",""),("Радужный туман",Opt.Rainbow,"Цветная дымка в доме",""),("Приближение",Opt.Zoom,"Поле зрения 32°",""),("Без звука",Opt.Mute,"Весь игровой звук","")}
        };
        int cols=large?4:3;
        float y=97+bh+35,w=(span-(cols-1)*12)/cols;
        float pitch=Math.Min(70,(H-106-y)/6);
        for(int i=0;i<cols;i++){
            float x=left+i*(w+12);
            int target=new[]{1,2,5,6}[i];
            bool hover=HitAt(x,y-32,w,30,tabs[target]+" →",()=>SwitchPage(target));
            d.T(tabs[target].ToUpperInvariant(),x,y-17,12,hover?white:mint,true);
            d.Icon("\uE76C",x+w-11,y-17,12,mint);
            for(int r=0;r<6;r++){
                var opt=list[i][r];
                if(!large && i==0 && r==5)opt=list[3][0];
                if(!large && i==1 && r==4)opt=list[3][1];
                bool fly=i==0 && r==3;
                bool ok=opt.flag is not (Opt.Freeze or Opt.Guard or Opt.Blind or Opt.Chams or Opt.Outline) || G;
                Tile(d,x,y+pitch*r,w,pitch-7,opt.title,opt.hint,fly?flying:On(opt.flag),()=>{if(fly)ToggleFlight();else Flip(opt.flag);},opt.key==""?null:opt.key,ok);
            }
        }
        float bottom=y+pitch*6;
        if(H-bottom>246)QuickLocations(d,bottom+24);
        if(H-bottom>326){
            d.Label("ПЛЕЕР",left,bottom+161);
            MiniPlayer(d,left,bottom+181,span);
        }
        Strip(d,"F5 сохранит позицию. Вернуться к ней можно по F6.","Музыка и диско",()=>SwitchPage(8));
    }
    void PlayerPage(Draw d){
        Toggle(d,0,0,"Ускорение","Меняет скорость ходьбы",Opt.Haste,"F7");
        Step(d,1,0,"Скорость ходьбы","Включает ускорение",speed,1,3,.25f,v=>{speed=v;Set(Opt.Haste,v!=1);p.m_WalkSpeed=walk*v;});
        Toggle(d,0,1,"Прыжки","Пробел на земле",Opt.Jump);
        Step(d,1,1,"Сила прыжка","Начальная скорость",jump,6,16,1,v=>{jump=v;Set(Opt.Jump,true);},"");
        Toggle(d,0,2,"Мягкое падение","Сбрасывать время падения",Opt.Safe);
        Row(d,1,2,"Полёт сквозь стены","Shift ускоряет полёт",flying,ToggleFlight,"F4");
        Toggle(d,0,3,"Тихие шаги","Убрать звук шагов",Opt.Steps,null,feet);
        Toggle(d,1,3,"Дальний подбор","Увеличить радиус подбора",Opt.Wide,null,pick);
        Step(d,0,4,"Чувствительность","Поворот камеры",sens,.5f,2,.25f,v=>{sens=v;p.mouseSens=sense*v;});
        Step(d,1,4,"Сила броска","Когда бросаешь предмет",throwPower,.5f,4,.5f,v=>{throwPower=v;inv.dropForce=dropForce*v;},"×",inv && dropForce>0);
        Toggle(d,0,5,"Фуллбрайт","Осветить весь дом",Opt.Bright);
        Toggle(d,1,5,"Прицел","Центр экрана",Opt.Cross);
        Strip(d,"Полёт   /   WASD — движение, Пробел — вверх, Ctrl — вниз, F4 — посадка.");
    }
    void Enemies(Draw d){
        Toggle(d,0,0,"Стоп Granny","Остановить маршрут и ИИ",Opt.Freeze,"F3",G);
        Toggle(d,1,0,"Без удара Granny","Блокировать удар битой",Opt.Guard,null,G);
        Toggle(d,0,1,"Слепая Granny","Обнулить дальность зрения",Opt.Blind,null,G && eye);
        Step(d,1,1,"Темп Granny","Ходьба и погоня",gSpeed,.25f,3,.25f,ChangeGSpeed,"×",G);
        Toggle(d,0,2,"Тихие доски","Отключить скрип пола",Opt.Quiet);
        Toggle(d,1,2,"Обход капканов","Блокировать срабатывание",Opt.Traps);
        Toggle(d,0,3,"Стоп паук","Паук на чердаке",Opt.Spider,null,Active(spider));
        Toggle(d,1,3,"Стоп мать-паук","Паучий подвал",Opt.Mother,null,mother);
        Toggle(d,0,4,"Метки врагов","Показывать сквозь стены",Opt.Enemy);
        Step(d,1,4,"Размер Granny","Масштаб модели",gSize,.4f,2,.2f,ChangeGSize,"×",G && model);
        Toggle(d,0,5,"Чамсы Granny","Цветной силуэт",Opt.Chams,null,G);
        Toggle(d,1,5,"Обводка Granny","Подвижный контур",Opt.Outline,null,G);
        Strip(d,"Защита от удара не спасает от других врагов и ловушек.");
    }
}
