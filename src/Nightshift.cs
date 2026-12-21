global using System;
global using System.IO;
global using System.Linq;
global using System.Collections.Generic;
global using UnityEngine;
global using UnityEngine.InputSystem;
global using UnityEngine.AI;
global using MelonLoader;
global using Il2Cpp;
global using FP=UnityStandardAssets.Characters.FirstPerson.FirstPersonController_Egen;
global using O=UnityEngine.Object;
global using V=UnityEngine.Vector3;
using System.Reflection;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
[assembly: MelonInfo(typeof(Nightshift), "Nightshift", "1.3.0", "Nightshift")]
[assembly: MelonGame("DVloper","Granny")]
[assembly: MelonOptionalDependencies("System.Drawing.Common")]
public sealed partial class Nightshift : MelonMod
{
    bool ready, open, faulted, loaded,resetting;
    int scene=-1;
    float nextScan, nextMessage;
    FP p;
    Camera cam;
    EnemyAIGranny granny;
    EnemyEye eye;
    MomSpiderHead mother;
    spiderControll spider;
    startNewDay day;
    Footsteps feet;
    PickUp pick;
    InventoryController inv;
    static float Now => Time.realtimeSinceStartup;
    static T One<T>() where T:O => O.FindObjectOfType<T>();
    static bool Active(Behaviour b)=>b && b.gameObject.activeInHierarchy;
    bool InHouse=>ready && Active(p) && cam && cam.isActiveAndEnabled && !p.playerCaught && !p.playerEscape;
    bool Walking=>InHouse && (flying || (p.enabled && p.character && p.character.enabled)) && !p.menuEnabled;
    bool G=>Active(granny);
    public override void OnInitializeMelon(){
        try{
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"dotnet","shared","Microsoft.WindowsDesktop.App");
            var drawing=Directory.GetDirectories(path,"6.*").OrderByDescending(x=>Version.Parse(Path.GetFileName(x))).Select(x=>Path.Combine(x,"System.Drawing.Common.dll")).First(File.Exists);
            Assembly.LoadFrom(drawing);
            Preferences();loaded=true;
            LoggerInstance.Msg("F1 / Insert   |   Nightshift ready");
        }catch(Exception e){LoggerInstance.Error("Windows Desktop Runtime 6: "+e.Message);}
    }
    void ResetScene(int index){
        resetting=true;
        try{
        if(open)Close();
        if(ready)ResetFeatures();
        }finally{
        flags.Clear();
        CleanupUI();
        scene=index; ready=false; faulted=false; nextScan=0; nextMessage=0;
        p=null; granny=null; mother=null; spider=null; eye=null; cam=null; day=null; pick=null; feet=null; inv=null;
        mark=null; back=null; tracked=null; dropUndo=null;
        page=group=itemPage=0; loot.Clear(); bodies.Clear(); suspended.Clear(); heldTrap.Clear(); quietTiles.Clear();
        resetting=false;
        }
    }
    public override void OnSceneWasUnloaded(int index,string name){
        if(loaded && scene==index)try{ResetScene(-1);}catch(Exception e){LoggerInstance.Warning(e.Message);}
    }
    void Bind(){
        p=One<FP>();
        if(!p || !p.enabled || !p.character || !p.mainCam)return;
        cam=p.GetComponentsInChildren<Camera>().FirstOrDefault(c=>c.isActiveAndEnabled);
        if(!cam)return;
        day=One<startNewDay>();granny=One<EnemyAIGranny>();eye=One<EnemyEye>();
        mother=O.FindObjectsOfType<MomSpiderHead>(true).FirstOrDefault();spider=One<spiderControll>();feet=One<Footsteps>();
        pick=One<PickUp>();inv=One<InventoryController>();
        Snapshot();
        ready=true;
        LoadSavedPack();
        LoggerInstance.Msg($"House ready. Camera {cam.name}, day {day?.daysCounter}, Granny {G}");
        Toast("F1   /   INSERT     ·     NIGHTSHIFT",5);
    }
    public override void OnUpdate(){
        if(!loaded)return;
        try{
            int s=SceneManager.GetActiveScene().buildIndex;
            if(scene!=s)ResetScene(s);
            if(faulted)return;
            if(s!=3 && s!=1)return;
            var k=Keyboard.current;
            if(s==1){
                if(nextMessage==0 || (k!=null && k.f1Key.wasPressedThisFrame)){
                    nextMessage=1;Toast("NIGHTSHIFT     /     F1 в доме после пробуждения",5);
                }
                HideExpired();return;
            }
            if(!ready && Now>nextScan){nextScan=Now+.35f;Bind();}
            if(!ready)return;
            CheckMusic();
            FinishPackImport();
            if(!p){ResetScene(3);return;}
            if((!InHouse || p.menuEnabled) && open)Close();
            if(!InHouse && flying)EndFlight(true);
            if(k!=null && Application.isFocused){
                if(k.f9Key.wasPressedThisFrame && danceEnabled) NextMove();
                if(k.f1Key.wasPressedThisFrame || k.insertKey.wasPressedThisFrame){
                    if(open)Close();
                    else if(Walking && Time.timeScale>0)Open();
                    else Toast("Меню доступно при управлении персонажем");
                    return;
                }
                if(open){
                    if(k.f8Key.wasPressedThisFrame)ResetAll();
                    if(k.escapeKey.wasPressedThisFrame){Close();return;}
                    if(k.tabKey.wasPressedThisFrame)SwitchPage((page+1)%tabs.Length);
                    HandleMouse();
                } else if(Walking && Time.timeScale>0){
                    if(k.f2Key.wasPressedThisFrame)Flip(Opt.Lamp);
                    if(k.f3Key.wasPressedThisFrame && G)Flip(Opt.Freeze);
                    if(k.f4Key.wasPressedThisFrame)ToggleFlight();
                    if(k.f5Key.wasPressedThisFrame)SaveMark();
                    if(k.f6Key.wasPressedThisFrame)Warp(mark,"Метка");
                    if(k.f7Key.wasPressedThisFrame)Flip(Opt.Haste);
                    if(k.f8Key.wasPressedThisFrame)ResetAll();
                    if(!flying && On(Opt.Jump) && k.spaceKey.wasPressedThisFrame && p.character.isGrounded){
                        Jump();
                    }
                }
            }
            if(open){Time.timeScale=0;return;}
            if(Walking && flying && k!=null && Application.isFocused)Fly(k);
            if(ready && Now>nextScan){
                nextScan=Now+.55f;
                if(On(Opt.Traps))Disarm();
                if(On(Opt.Loot) || On(Opt.Keys) || On(Opt.Esp) || On(Opt.Lines))ScanLoot();
            }
        }catch(Exception e){Fail(e);}
    }
    public override void OnLateUpdate(){
        if(!ready || faulted)return;
        try{
            DanceTick();
            if(open){
                if(Cursor.lockState!=CursorLockMode.None)Cursor.lockState=CursorLockMode.None;
                if(!Cursor.visible)Cursor.visible=true;
                if(dirty || Screen.width!=width || Screen.height!=height || (notice!="" && Now>noticeEnd))Render();
            }else{
                HideExpired();
                if(InHouse)Apply();
                UpdateHud();
            }
        }catch(Exception e){Fail(e);}
    }
    public override void OnDeinitializeMelon(){
        if(loaded)ResetScene(-1);
    }
    void Fail(Exception e){
        if(faulted)return;
        faulted=true; LoggerInstance.Error(e.ToString());
        try{if(open)Close();}catch{}
        try{ResetFeatures();}catch{}
        try{CleanupUI();}catch{}
    }
    CursorLockMode oldLock;
    bool oldCursor;
    float oldTime;
    List<Behaviour> suspended=new();
    void Suspend(Behaviour b){
        if(b && b.enabled){suspended.Add(b);b.enabled=false;}
    }
    void Open(){
        oldTime=Time.timeScale;oldCursor=Cursor.visible;oldLock=Cursor.lockState;
        open=true;Time.timeScale=0;
        Suspend(p);Suspend(pick);Suspend(One<openDoors>());Suspend(inv);
        Suspend(One<shootGun>());Suspend(One<ShootArrow>());Suspend(EventSystem.current);
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        HideHud();if(toast!=null)toast.Show(false);
        hovered=-1;notice="";dirty=true;
        if(page==4)ScanLoot();
        if(page==8 || page==0)RefreshTracks(); if(page==9)RefreshPacks();
        Render();
    }
    void Close(){
        if(!open)return;
        open=false;Time.timeScale=oldTime;
        Cursor.lockState=oldLock;Cursor.visible=oldCursor;
        foreach(var b in suspended)if(b && (b!=p || !flying))b.enabled=true;
        suspended.Clear();
        if(menu!=null)menu.Show(false);
        if(shade!=null)shade.Show(false);
        if(!resetting && ready && p && cam)Apply();
    }
    void HandleMouse(){
        var m=Mouse.current;if(m==null)return;
        var pos=m.position.ReadValue();
        PointAt((pos.x-Screen.width*.5f)/scale+W*.5f,(Screen.height*.5f-pos.y)/scale+H*.5f,m.leftButton.wasPressedThisFrame);
        if((page==4 || (page==8 && playerTab) || page==9) && open){
            var wheel=m.scroll.ReadValue().y;
            if(Math.Abs(wheel)>0){if(page==4)ChangeItems(wheel>0?-1:1);else if(page==9)MovePackPage(wheel>0?-1:1);else PlaylistMove(wheel>0?-1:1);}
        }
    }
    void PointAt(float x,float y,bool click){
        int i=hits.FindIndex(h=>h.rect.Contains(x,y));
        if(i!=hovered){hovered=i;dirty=true;}
        if(click && i>=0){var hit=hits[i];dirty=true;hit.action();}
    }
}
