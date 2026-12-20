public sealed partial class Nightshift
{
    const int mask=~((1<<8)|(1<<2));
    readonly (string title,string subtitle,V pos)[] destinations={
        ("Спальня","Старт",new(13.75f,21.03f,-7.16f)),("Холл","Входная дверь",new(-.81f,13.90f,6.36f)),
        ("Кухня","Первый этаж",new(15.26f,13.96f,3.02f)),("Гостиная","Первый этаж",new(-16.97f,13.87f,-8.01f)),
        ("Второй этаж","Западное крыло",new(-10.82f,20.65f,-5.32f)),("Чердак","Верхний этаж",new(5.28f,27.21f,8.15f)),
        ("Подвал","У лестницы",new(-3.75f,7.82f,-16.46f)),("Гараж","У машины",new(7.16f,2.18f,-3.71f)),
        ("Задний двор","У домика",new(16.46f,12.04f,-19.65f)),("Сарай","На улице",new(30.99f,12.04f,-8.39f)),
        ("Старый дом","Верхний уровень",new(-1.99f,17.65f,-22.75f)),("Задняя дверь","Выход во двор",new(17.58f,13.90f,-7.37f))
    };
    V? mark,back;
    bool flying;
    V safe;
    float pitch;
    void SaveMark(){
        if(flying || !p.character.isGrounded){Toast("Для метки встань на пол");return;}
        mark=p.transform.position;Toast("Метка сохранена   /   F6 для возврата");
    }
    bool Ground(V v,out V dest,float depth=4.5f){
        dest=v;
        if(!Physics.Raycast(v+V.up*1.35f,V.down,out var h,depth,mask,QueryTriggerInteraction.Ignore) || h.normal.y<.65f)return false;
        dest=h.point+V.up*.99f;
        return !Physics.CheckCapsule(h.point+V.up*.44f,h.point+V.up*3.44f,.30f,mask,QueryTriggerInteraction.Ignore);
    }
    void Warp(V? pos,string name){
        if(!pos.HasValue){Toast("Сначала сохрани метку клавишей F5");return;}
        bool free=Ground(pos.Value,out var dest);
        for(int ring=1;!free && ring<=4;ring++){
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                var test=pos.Value+new V(Mathf.Cos(a),0,Mathf.Sin(a))*(ring*.65f);
                if(Ground(test,out var candidate) && Mathf.Abs(candidate.y-pos.Value.y)<1.1f){
                    dest=candidate;free=true;break;
                }
            }
        }
        if(!free){Toast("Место занято. Выбери другую точку");return;}
        if(flying)EndFlight(true);
        var previous=p.transform.position;
        MoveTo(dest);
        back=previous;
        Toast("Переход   /   "+name);
    }
    void MoveTo(V dest){
        var c=p.character;c.enabled=false;p.transform.position=dest;
        p.m_MoveDir=V.zero;p.velocity=V.zero;p.timeInAir=0;p.fallTimerStarted=false;
        c.enabled=true;
    }
    void Jump(){
        p.character.Move(V.up*.19f);
        var velocity=p.m_MoveDir;velocity.y=jump;p.m_MoveDir=velocity;
    }
    void ToggleFlight(){
        if(flying){EndFlight(false);return;}
        if(!p.character.enabled || !p.character.isGrounded || p.playerCrouch){Toast("Для взлёта встань в полный рост на пол");return;}
        safe=p.transform.position;flying=true;pitch=Mathf.DeltaAngle(0,p.m_Camera.localEulerAngles.x);
        p.enabled=false;p.character.enabled=false;
        Toast("Полёт   /   WASD   ·   Пробел вверх   ·   Ctrl вниз   ·   F4 выйти",4);
    }
    void Fly(Keyboard k){
        var t=p.transform;var pivot=p.m_Camera;
        if(Mouse.current!=null){
            var d=Mouse.current.delta.ReadValue()*(.085f*sens);
            pitch=Mathf.Clamp(pitch-d.y,-85,85);
            t.localRotation=Quaternion.Euler(0,t.localEulerAngles.y+d.x,0);pivot.localRotation=Quaternion.Euler(pitch,0,0);
        }
        float x=(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),z=(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0);
        float y=(k.spaceKey.isPressed?1:0)-(k.leftCtrlKey.isPressed?1:0);
        V dir=t.right*x+t.forward*z+V.up*y;
        t.position+=dir.normalized*(k.leftShiftKey.isPressed?18:8)*Math.Min(.06f,Time.unscaledDeltaTime);
    }
    void EndFlight(bool abort){
        flying=false;
        if(!p || !p.character)return;
        var dest=safe;bool landing=!abort && Ground(p.transform.position,out dest,9);
        if(!landing)dest=safe;
        MoveTo(dest);
        if(p.m_MouseLook!=null){p.m_MouseLook.m_CameraTargetRot=p.m_Camera.localRotation;p.m_MouseLook.m_CharacterTargetRot=p.transform.localRotation;}
        if(open){if(!suspended.Contains(p))suspended.Add(p);}else p.enabled=true;
        if(!abort)Toast(landing?"Приземление":"Нет места для посадки. Возврат на старт полёта");
    }
    sealed class Item(GameObject o,string name,int n){public GameObject obj=o;public string title=name;public int category=n;}
    readonly List<Item> loot=new();
    readonly Dictionary<string,(string title,int category)> names=new(){
        ["exitkey"]=("Главный ключ",1),["hanglockkey"]=("Ключ от замка",1),["safekey"]=("Ключ от сейфа",1),
        ["carkey"]=("Ключ от машины",1),["weaponkey"]=("Оружейный ключ",1),["specialkey"]=("Особый ключ",1),
        ["playhousekey"]=("Ключ от домика",1),["rustypadlockkey"]=("Ржавый ключ",1),["spiderkey"]=("Паучий ключ",1),["dpadlockCode"]=("Код замка",1),
        ["hammer"]=("Молоток",2),["avbitare"]=("Кусачки",2),["screwdriver"]=("Отвёртка",2),["chaincutter"]=("Болторез",2),
        ["wrench"]=("Гаечный ключ",2),["woodenstick"]=("Деревянная палка",2),["wheelcrank"]=("Маховик",2),["brunnsvevpickup"]=("Ручка колодца",2),
        ["remotecontrol"]=("Пульт",2),["battery"]=("Батарейка",2),["kugg1"]=("Шестерёнка I",2),["kugg2"]=("Шестерёнка II",2),
        ["topplock"]=("Деталь двигателя",3),["carbattery"]=("Аккумулятор",3),["sparkplug"]=("Свеча зажигания",3),["gascan"]=("Бензин",3),
        ["armborst"]=("Арбалет",4),["arrow"]=("Дротик",4),["shotgun"]=("Ружьё",4),["ammo"]=("Патрон",4),["shotgunp1"]=("Часть ружья I",4),
        ["shotgunp2"]=("Часть ружья II",4),["shotgunp3"]=("Часть ружья III",4),["pepperspray"]=("Перцовый спрей",4),["freezetrap"]=("Ледяная ловушка",4),
        ["teddy"]=("Мишка",5),["melon"]=("Арбуз",5),["meat"]=("Мясо",5),["book"]=("Книга",5),["birdseed"]=("Корм для птиц",5),
        ["tb1"]=("Картина I",5),["tb2"]=("Картина II",5),["tb3"]=("Картина III",5),["tb4"]=("Картина IV",5),
        ["message"]=("Записка",5),["vas"]=("Ваза I",5),["vas2"]=("Ваза II",5),["deadrat"]=("Крыса",5)
    };
    Item tracked;
    sealed class Previous(Item i,V v,Quaternion r){public Item item=i;public V localPos=v;public Quaternion rotation=r;}
    Previous dropUndo;
    bool Exists(Item i)=>i!=null && i.obj && i.obj.activeInHierarchy;
    float Distance(Item i)=>V.Distance(cam.transform.position,i.obj.transform.position);
    void ScanLoot(){
        loot.Clear();
        var seen=new HashSet<int>();
        foreach(var c in O.FindObjectsOfType<Collider>()){
            if(!c.enabled || c.isTrigger || c.gameObject.layer!=0 || !names.TryGetValue(c.gameObject.tag,out var n))continue;
            var obj=c.gameObject;
            if(!seen.Add(obj.GetInstanceID()) || obj.transform.IsChildOf(p.transform) || !obj.GetComponent<Renderer>())continue;
            loot.Add(new Item(obj,n.title,n.category));
        }
        loot.Sort((a,b)=>Distance(a).CompareTo(Distance(b)));
        if(!Exists(tracked))tracked=null;
        if(dropUndo!=null && !Exists(dropUndo.item))dropUndo=null;
    }
    void Track(Item item){
        tracked=tracked?.obj==item.obj?null:item;
        Toast(tracked==null?"Метка предмета снята":"Цель   /   "+item.title);
    }
    void Place(Item item,V target){
        var t=item.obj.transform;
        var rb=item.obj.GetComponent<Rigidbody>();
        if(rb){
            if(!rb.isKinematic){rb.linearVelocity=V.zero;rb.angularVelocity=V.zero;}
            rb.position=target;
        }
        t.position=target;
    }
    void Bring(Item item){
        if(!Exists(item)){ScanLoot();return;}
        var t=item.obj.transform;
        var origin=cam.transform.position;
        var dir=(p.transform.forward-V.up*.48f).normalized;
        float dist=2.35f;
        if(Physics.Raycast(origin,dir,out var h,dist,mask,QueryTriggerInteraction.Ignore))dist=h.distance-.36f;
        if(dist<1.05f){Toast("Отойди от стены и попробуй снова");return;}
        if(dropUndo==null || dropUndo.item.obj!=item.obj)dropUndo=new(item,t.localPosition,t.localRotation);
        Place(item,origin+dir*dist);tracked=item;
        Toast(item.title+"    /    Перед тобой, подбери клавишей E");
    }
    void UndoBring(){
        if(dropUndo!=null && Exists(dropUndo.item)){
            var o=dropUndo.item.obj.transform;
            Place(dropUndo.item,o.parent?o.parent.TransformPoint(dropUndo.localPos):dropUndo.localPos);
            o.localRotation=dropUndo.rotation;
            tracked=null;Toast("Предмет возвращён");
        }
        dropUndo=null;
    }
}
