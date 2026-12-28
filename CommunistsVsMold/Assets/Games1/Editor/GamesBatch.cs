using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Kommunisty.Games1;
using Debug=UnityEngine.Debug;

[InitializeOnLoad]
public static class GamesBatch
{
    const string Flag="G1.Batch";
    static string Dir => SessionState.GetString("G1.CaptureDir","Captures/Games1/");
    static Keyboard keyboard;
    static SliceGame g;
    static GameSession session;
    static int last=-1, seq, ticks;
    static double deadline;
    static IEnumerator<Key[]> route;
    static InputSettings original;
    static Camera cam;
    static Mouse pointer;
    static RenderTexture rt;
    static Texture2D buffer;
    static string snap;
    static bool record, attached, saveFrames;
    static int originalRate;
    static InputSettings overrides;
    static void UseVirtualInput(){
        if(keyboard!=null && keyboard.added)keyboard.MakeCurrent();
        if(pointer!=null && pointer.added)pointer.MakeCurrent();
    }
    static int height=720;
    static readonly HashSet<string> visited=new HashSet<string>();
    static GamesBatch(){
        if (Application.isBatchMode && Environment.GetCommandLineArgs().Any(a=>a=="GamesBatch.Run"||a=="GamesBatch.Check"))
        // An old, local one-time installer rewrites Sandbox on Editor load.
        // Skip it only for the isolated chapter run.
            SessionState.SetBool("CommunistsVsMold.InstallMoscowParallaxTemp.Done.v1",true);
        EditorApplication.playModeStateChanged+=Changed;
        if(SessionState.GetBool(Flag,false)) Watch();
    }
    public static void Run()=>StartRun(true);
    public static void Check()=>StartRun(false);
    static void StartRun(bool capture){
        if (EditorApplication.isPlayingOrWillChangePlaymode || (!Application.isBatchMode &&
            (SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().path!=SliceSceneMenu.ScenePath || SceneManager.GetActiveScene().isDirty)))
            throw new InvalidOperationException("Open a saved Games1 scene outside Play Mode.");
        SessionState.SetInt("G1.Exit",7);
        last=-1; seq=ticks=0; height=720; visited.Clear(); g=null; route=null; record=false; snap=null;
        SessionState.SetString("G1.CaptureDir", "Captures/Games1/" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "/");
        SessionState.SetBool("G1.SaveFrames",capture);
        Directory.CreateDirectory(capture?Dir+"frames":Dir);
        Debug.Log("G1 OUTPUT "+Dir);
        SliceSceneMenu.Open();
        SliceSceneMenu.Open(); // reopening must not create another scene
        Require(SceneManager.GetActiveScene().path==SliceSceneMenu.ScenePath,"scene path");
        Require(SceneManager.sceneCount==1&&SceneManager.GetActiveScene().rootCount==2,"isolation");
        var art=Resources.LoadAll<Texture2D>("Games1Art");
        Require(art.Length>=28&&art.Single(t=>t.name=="officer").width==2172,"art");
        Require(JsonUtility.FromJson<CampaignData>(Resources.Load<TextAsset>("Games1Campaign").text).scenes.Length==103,"campaign");
        SessionState.SetBool(Flag,true);
        Watch();
        EditorApplication.EnterPlaymode();
    }
    static void Watch(){
        deadline=EditorApplication.timeSinceStartup+600;
        EditorApplication.update-=Step;
        EditorApplication.update+=Step;
    }
    static void Changed(PlayModeStateChange change){
        if(!SessionState.GetBool(Flag,false))return;
        Debug.Log("G1 MODE "+change);
        if(change==PlayModeStateChange.EnteredPlayMode){
            originalRate=Time.captureFramerate;
            // Keep the temporary input settings alive until Cleanup restores the originals.
            // A domain reload here would discard the device references and strand the runner.
            EditorApplication.LockReloadAssemblies();
            attached=true;
            saveFrames=SessionState.GetBool("G1.SaveFrames",true);
            Time.captureFramerate=30;
            original=InputSystem.settings;
            var settings=overrides=UnityEngine.Object.Instantiate(original);
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=settings;
            keyboard=InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            pointer=InputSystem.AddDevice<Mouse>();
            InputSystem.onAfterUpdate+=UseVirtualInput;
            route=Play().GetEnumerator();
            Watch();
        }
        if(change==PlayModeStateChange.ExitingPlayMode)Cleanup();
        if(change==PlayModeStateChange.EnteredEditMode){
            SessionState.SetBool(Flag,false);
            EditorApplication.update-=Step;
            if(Application.isBatchMode)EditorApplication.Exit(SessionState.GetInt("G1.Exit",7));
        }
    }
    static void Require(bool ok,string label){
        if(!ok)throw new Exception("G1 FAIL "+label+" id="+g?.Id+" beat="+g?.Beat+" time="+g?.Time+" X="+g?.X+" pending="+g?.Flow.Pending+" count="+g?.Defeated);
        Debug.Log("G1 PASS "+label);
    }
    static void Cleanup(){
        if(!attached)return;
        try { RestoreDevices(); }
        finally { attached=false; EditorApplication.UnlockReloadAssemblies(); }
    }
    static void RestoreDevices(){
        // An update may already have been scheduled for this editor tick.
        route=null;
        InputSystem.onAfterUpdate-=UseVirtualInput;
        EditorApplication.update-=Step;
        if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
        if(pointer!=null&&pointer.added)InputSystem.RemoveDevice(pointer);
        if(original)InputSystem.settings=original;
        if(cam)cam.targetTexture=null;
        if(rt){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
        if(buffer)UnityEngine.Object.DestroyImmediate(buffer);
        if(overrides)UnityEngine.Object.DestroyImmediate(overrides);
        Time.captureFramerate=originalRate;
        Debug.Log("G1 PASS cleanup "+(InputSystem.settings==original && Time.captureFramerate==originalRate && (keyboard==null||!keyboard.added) && (pointer==null||!pointer.added)));
    }
    static void Stop(int code){
        SessionState.SetInt("G1.Exit",code);
        Cleanup();
        if(EditorApplication.isPlaying)EditorApplication.ExitPlaymode();
        else if(Application.isBatchMode) EditorApplication.Exit(code);
    }
    static void Step(){
        try{
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("G1 timed out");
            if(!attached||route==null||!EditorApplication.isPlaying||last==Time.frameCount)return;
            last=Time.frameCount;
            // Chapters VI–XII alone allow 22000 ticks, after the first five and the sleep ending.
            if(++ticks>37000)throw new Exception("frame limit");
            if(!route.MoveNext()){Debug.Log("G1 DONE frames="+seq+" visited="+visited.Count);Stop(0);return;}
            var keys=route.Current??Array.Empty<Key>();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            if(g==null)return;
            if(visited.Add(g.Id)) Debug.Log("G1 SCENE "+g.Id+" frame "+ticks+" world "+g.WorldX);
            if(ticks%120==0)Debug.Log("G1 TRACE "+g.Id+" frame "+ticks+" world "+g.WorldX+" camera "+g.CameraX);
            bool capture=record&&saveFrames;
            if(capture)File.AppendAllText(Dir+"frames.csv", $"{seq};{last};{g.Id};{g.WorldX};{g.CameraX};{g.Height};{g.Beat};{g.ShotLeft};{g.Boss};{g.OilFlight}\n");
            if(snap!=null||capture||ticks<12||rt==null||rt.height!=height){
                Draw();
                if(snap!=null){Write(Dir+snap+".png",true);snap=null;}
                if(capture)Write(Dir+"frames/"+(seq++).ToString("D5")+".jpg",false);
            }
        }catch(Exception e){Debug.LogException(e);Stop(5);}
    }
    static void Draw(){
        if(!rt||rt.height!=height){
            if(rt){cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
            if(buffer)UnityEngine.Object.DestroyImmediate(buffer);
            rt=new RenderTexture(1280,height,24,RenderTextureFormat.ARGB32);
            rt.Create();
            buffer=new Texture2D(1280,height,TextureFormat.RGB24,false);
            cam=UnityEngine.Object.FindAnyObjectByType<Camera>();
            cam.targetTexture=rt;
        }
        var active=RenderTexture.active;
        try{
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active=rt;
            buffer.ReadPixels(new Rect(0,0,1280,height),0,0,false);
            buffer.Apply(false);
        }finally{RenderTexture.active=active;}
    }
    static void Write(string file,bool png){
        if(png)Debug.Log("G1 SNAP "+file+" "+cam.pixelWidth+"x"+cam.pixelHeight+" "+buffer.GetPixel(64,buffer.height-42));
        File.WriteAllBytes(file,png?buffer.EncodeToPNG():buffer.EncodeToJPG(90));
    }
    static IEnumerable<Key[]> ClickAction(string action){
        // The pause and home menus are owned by the session, outside the story scene.
        var target=session.Draw().LastOrDefault(m=>m.action==action);
        Require(target!=null,"visible action "+action+" on "+session.Screen);
        return Click((int)(target.x+target.w/2),(int)(target.y+target.h/2)+(height-720)/2);
    }
    static IEnumerable<Key[]> Click(int x,int y){
        var state=new MouseState{position=new Vector2(x,height-y)};
        InputSystem.QueueStateEvent(pointer,state.WithButton(MouseButton.Left));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(pointer,state.WithButton(MouseButton.Left,false));
        yield return null;
        yield return null;
    }
    static Key[] K(params Key[] keys)=>keys;
    static IEnumerable<Key[]> Pulse(Key k,int n=3){
        yield return K(k);
        for(int i=1;i<n;i++)yield return null;
    }
    static IEnumerable<Key[]> Until(string id,int pace=3){
        for(int i=0;g.Id!=id&&i<50;i++){
            int delay=g.Id=="01.11"&&g.Beat==1?27:pace;
            for(int j=0;j<delay;j++)yield return null;
            yield return K(Key.Enter);yield return null;
        }
        Require(g.Id==id,"reached "+id);
    }
    static IEnumerable<Key[]> Auto(string id,bool road=false)
    {
        for(int i=0;i<850&&(g.Id!=id||g.OnRoad!=road);i++){
            if(g.Id=="04.01"&&g.Beat==0&&g.Time>3&&g.Time<3.034f)snap="timetable";
            if(g.Id=="04.03"&&g.Time>1&&g.Time<1.035f)snap="poster";
            if(g.Id=="04.04"&&g.Beat==1&&g.Time>.7f&&g.Time<.735f)snap="boss-intro";
            if(g.Id=="04.05"&&g.Beat==0&&g.Time>2&&g.Time<2.035f)snap="dinner";
            if(g.Id=="04.07"&&g.Beat==0&&g.Time>1.6f&&g.Time<1.635f)snap="tablet";
            yield return null;
        }
        Require(g.Id==id&&g.OnRoad==road,"auto "+id);
    }

    static IEnumerable<Key[]> Travel(bool film=false)
    {
        string id=g.Id;
        float start=g.WorldX;
        float target=g.Goal;
        Require(g.OnRoad,"start route "+id);
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(g.OnRoad&&g.Id==id,"Enter blocked "+id);
        if(g.Training){
            for(int i=0;i<13;i++)yield return K(Key.D);
            Require(g.Flow.Pending=="jump","walk");
            yield return K(Key.W);
            for(int i=0;i<28;i++)yield return K(Key.D);
            Require(g.Flow.Pending=="dash"&&g.Height==0,"jump and land");
            for(int n=0;n<9;n++)yield return K(Key.D,Key.LeftShift);
            foreach(var k in Pulse(Key.S,13))yield return k;
            Require(g.Flow.Pending=="water","dash and slide");
        }
        bool snapped=false;
        if(film)record=true;
        for(int i=0;i<1250&&g.Id==id&&!g.Lost;i++){
            if(!g.Training&&!snapped && (g.WorldX-start>1160 || (id=="03.12"&&g.Height>135))){
                snap="route-"+id;snapped=true;
            }
            if(g.Grounded&&g.Height<0){yield return K(Key.W,Key.D);continue;}
            if(g.Life<45&&g.Drinks>0&&i%9==0){yield return K(Key.Digit1);continue;}
            if(g.CanHit&&g.Reloading){yield return null;continue;}
            if(g.CanHit&&!g.Flash&&!g.Sliding&&!g.Switching){
                var foe=g.Nearest;
                int hp=foe.Health,damage=g.RoadPowerAt(foe);
                int x=(int)(foe.World-g.CameraX), y=(int)((foe.Top+foe.Foot)/2+g.CameraLift);
                foreach(var k in Click(x,y))yield return k;
                Require(g.HitTarget&&foe.Health==Math.Max(0,hp-damage),
                    $"aim and damage at {x},{y} hp={hp}->{foe.Health} hit={g.HitTarget} flash={g.Flash}");
                if(g.Defeated==0)snap="battle";
                // A pistol shot may already have ended during the four-frame mouse click.
                if(g.Flash){
                    yield return K(Key.S);yield return null;
                    Require(!g.Sliding,"input lock");
                }
                continue;
            }
            if(g.Training&&g.WorldX>=2410&&g.WorldX<2440&&g.Grounded)yield return K(Key.W,Key.D);
            if(g.Training&&g.Grounded&&g.Height>0&&g.WorldX>=2660&&!snapped){snap="platform";snapped=true;}
            yield return K(Key.D);
        }
        Require(!g.Lost&&g.Id!=id&&Math.Abs(g.WorldX-target)<1,"arrived "+id+" at "+g.WorldX);
        if(!g.OnRoad){
            float camera=g.CameraX;
            for(int i=0;i<(film?22:4);i++)yield return K(Key.D);
            Require(camera==g.CameraX,"fixed camera "+id);
        }
        record=false;
    }

    static IEnumerable<Key[]> SpendPoints(){
        foreach(var k in Pulse(Key.C))yield return k;
        while(g.PanelOpen&&g.Points>0){
            var menu=session.Draw();
            var stat=new[]{"defense","vitality","speed"}.FirstOrDefault(key=>menu.Any(m=>m.action==key));
            if(stat==null)break;
            int before=g.Points;
            foreach(var k in ClickAction(stat))yield return k;
            Require(g.Points<before,"purchased "+stat);
        }
        if(g.PanelOpen)foreach(var k in Pulse(Key.Escape))yield return k;
    }

    static IEnumerable<Key[]> Play(){
        for(int i=0;i<5;i++)yield return null;
        var p=UnityEngine.Object.FindAnyObjectByType<SlicePlayer>();
        session=(GameSession)typeof(SlicePlayer).GetField("session",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);
        session.Advance(0,0,null,"new",0,0,false);
        if(session.Screen=="confirm")session.Advance(0,0,null,"fresh",0,0,false);
        yield return null;
        g=(SliceGame)typeof(SlicePlayer).GetField("game",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);
        Require(g.Id=="01.01"&&SceneManager.GetActiveScene().path==SliceSceneMenu.ScenePath,"Play Mode start");
        for(int i=0;i<7;i++)yield return null;
        snap="hall";yield return null;
        Time.captureFramerate=10;
        foreach(var k in Auto("01.03"))yield return k;
        for(int i=0;i<55;i++)yield return null;
        Time.captureFramerate=30;
        Require(g.Id=="01.03","choice holds");
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(g.Id=="01.03","Enter blocked at choice");
        snap="choice";yield return null;
        foreach(var k in Pulse(Key.Digit2))yield return k;
        Require(g.Id=="01.04"&&g.Flow.Done,"sleep");snap="sleep";yield return null;
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(session.Screen=="home","chapter I sleep returns to actual menu");
        foreach(var k in ClickAction("continue"))yield return k;
        g=(SliceGame)typeof(SlicePlayer).GetField("game",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);
        Require(g.Id=="01.03"&&session.Screen==null,"continue restores the pre-choice checkpoint");
        foreach(var k in ClickAction("wake"))yield return k;
        Require(g.Id=="01.05","wake");
        Time.captureFramerate=10;
        foreach(var k in Auto("01.05",true))yield return k;
        Time.captureFramerate=30;
        foreach(var k in Travel())yield return k;
        foreach(var k in Auto("01.06",true))yield return k;
        foreach(var k in Travel())yield return k;
        foreach(var k in Auto("01.08",true))yield return k;
        foreach(var k in Travel())yield return k;
        Require(g.WorldX-220==6*1280,"shortened Mausoleum");
        snap="colonnade";yield return null;
        foreach(var k in Auto("01.11"))yield return k;
        Require(g.ShotLeft>0,"cinematic shot");
        yield return null;yield return null;snap="intro-shot";yield return null;
        foreach(var k in Until("02.02"))yield return k;
        Time.captureFramerate=5;
        for(int i=0;i<590&&!g.Lost;i++)yield return null;
        Time.captureFramerate=30;
        Require(g.Lost&&!g.ContactLoss,"thirst");snap="thirst";yield return null;
        foreach(var k in Pulse(Key.R))yield return k;
        Require(g.Training&&g.Life>83,"retry after thirst");
        int cash=g.Coins;
        foreach(var k in Pulse(Key.B))yield return k;
        foreach(var k in ClickAction("buyWater"))yield return k;
        Require(g.PanelOpen&&g.Drinks==1&&g.Coins==cash-8&&!g.Flash,"buy water");
        snap="store";yield return null;
        foreach(var k in Pulse(Key.I))yield return k;
        snap="bag";yield return null;
        foreach(var k in ClickAction("useWater"))yield return k;
        Require(!g.PanelOpen&&g.Drinks==0&&g.Life>95&&!g.Flash,"drink water");
        foreach(var k in Pulse(Key.R))yield return k;
        Require(g.Coins==cash&&g.Drinks==0,"rollback");
        foreach(var k in Travel())yield return k;
        Time.captureFramerate=5;
        for(int i=0;i<155&&!g.Lost;i++)yield return null;
        Time.captureFramerate=30;
        Require(g.Lost&&g.ContactLoss,"contact");snap="contact";yield return null;
        foreach(var k in Pulse(Key.R))yield return k;
        Require(g.Id=="02.03"&&g.WorldX==SliceGame.Kettle&&g.Defeated==0,"local checkpoint");
        foreach(var k in Travel())yield return k;
        snap="kiosk";yield return null;
        foreach(var k in Until("02.08"))yield return k;
        foreach(var k in Pulse(Key.Enter))yield return k;
        foreach(var k in Travel())yield return k;
        Require(g.Id=="02.09"&&g.WorldX>=13400,"long square");
        foreach(var k in Pulse(Key.E))yield return k;
        Require(g.Flow.FoundSecret,"Ibrahim");
        yield return K(Key.F);yield return null;snap="pistol-shot";yield return null;
        Require(g.ShotLeft>0&&g.ShotItem=="pistol","pistol via F");
        for(int i=0;i<8;i++)yield return null;
        foreach(var k in Pulse(Key.Q,8))yield return k;
        Require(g.Flow.Selected=="obrez","switch back");
        foreach(var k in Pulse(Key.Q,8))yield return k;
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(g.Id=="03.01"&&g.Flow.FoundSecret&&g.Flow.Selected=="pistol","continuation");
        snap="future";yield return null;
        foreach(var k in Pulse(Key.Enter))yield return k;
        foreach(var k in Travel())yield return k;
        foreach(var k in Until("03.03"))yield return k;
        foreach(var k in Pulse(Key.Enter))yield return k;
        foreach(var k in Travel())yield return k;
        Require(g.Flow.Selected=="mosin","equipment");
        foreach(var k in Pulse(Key.Q,8))yield return k;
        foreach(var k in Pulse(Key.F,12))yield return k;
        Require(!g.OnRoad,"equipment gate");
        foreach(var k in Pulse(Key.Q,8))yield return k;
        foreach(var k in Pulse(Key.Q,8))yield return k;
        yield return K(Key.F);yield return null;
        Require(g.HitTarget&&g.ShotLeft>0,"shot at exhibition");snap="trial-shot";yield return null;
        for(int i=0;i<12;i++)yield return null;
        foreach(var k in Travel())yield return k;
        snap="shop";yield return null;
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(g.Id=="03.05","shop choice");
        foreach(var k in ClickAction("two"))yield return k;
        Require(g.Supply=="ammo"&&g.Id=="03.06","ammo click");
        snap="bottle";yield return null;
        foreach(var k in Until("03.07"))yield return k;
        foreach(var k in Pulse(Key.Enter))yield return k;
        foreach(var k in Travel())yield return k;
        Require(!g.Flow.Campaign.ThirstActive,"thirst cured");
        foreach(var k in Until("03.10"))yield return k;
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(g.Id=="03.10","manual turbo");
        for(int i=0;i<25;i++)yield return null;
        foreach(var k in Pulse(Key.T,31))yield return k;
        Require(g.Mushroom,"turbo form");snap="mushroom";yield return null;
        foreach(var k in Pulse(Key.Enter))yield return k;
        float life=g.Life;
        foreach(var k in Travel())yield return k;
        Require(g.Scattered==SliceGame.RushPoints.Length&&(life>1?g.Life<life:g.Life==life)&&!g.Mushroom&&g.Height==0,"landing");
        foreach(var k in Pulse(Key.Enter))yield return k;
        foreach(var k in Travel())yield return k;
        Require(g.Id=="03.14"&&g.WorldX>=14200,"long exhibition");
        foreach(var k in Auto("04.01"))yield return k;
        Require(g.Supply=="ammo"&&g.Flow.FoundSecret&&!g.Flow.Campaign.ThirstActive,"station continuation");
        record=true;
        foreach(var k in Auto("04.01",true))yield return k;
        for(int i=0;i<77;i++)yield return K(Key.D);
        record=false;
        foreach(var k in Travel())yield return k;
        foreach(var k in Auto("04.02",true))yield return k;
        foreach(var k in Travel())yield return k;
        foreach(var k in Auto("04.03",true))yield return k;
        foreach(var k in Travel())yield return k;
        Require(g.WorldX==SliceGame.StationEnd,"station route");
        record=true;
        foreach(var k in Auto("04.06"))yield return k;
        record=false;
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(g.Arena&&g.Boss==g.StationCapacity&&!g.Flow.Campaign.Items.Contains("tablet"),"boss gate");
        Time.captureFramerate=5;
        for(int i=0;i<190&&!g.Lost;i++)yield return null;
        Time.captureFramerate=30;
        Require(g.Lost,"oil loss");
        snap="oil-loss";yield return null;
        foreach(var k in Pulse(Key.R))yield return k;
        Require(!g.Lost&&g.Boss==g.StationCapacity&&g.SlickTime.All(t=>t==0),"arena retry");
        record=true;
        for(int i=0;i<16;i++)yield return null;
        for(int i=0;i<52&&!g.Shield;i++){
            int old=g.Boss;
            yield return K(Key.F);yield return null;
            Require(g.HitTarget&&g.ShotLeft>0&&g.Boss<old,"boss hit "+i);
            if(i==1)snap="boss-shot";
            for(int j=0;j<17||j<90&&g.Reloading;j++){
                if(g.OilFlight>0&&g.OilFlight<.34f&&g.Height==0)yield return K(Key.Space);
                else yield return j>=12&&i<5?K(Key.D):null;
                if(i==2&&j==9)snap="dodge";
            }
        }
        Require(g.Shield&&!g.Lost,"last phase");
        for(int i=0;i<26;i++)yield return null;
        foreach(var k in Pulse(Key.T,9))yield return k;
        Require(g.Mushroom&&g.Arena,"battle turbo");snap="rush";yield return null;
        for(int i=0;i<70&&g.Arena;i++)yield return K(Key.D);
        Require(g.Id=="04.07"&&g.Flow.Campaign.Items.Count(x=>x=="tablet")==1,"one reward");
        for(int i=0;i<285&&g.Id=="04.07";i++){
            if(i==48)snap="tablet";
            if(i==211)snap="ladder";
            yield return null;
        }
        Require(g.Id=="05.01","board moving train");
        Time.captureFramerate=20;
        for(int i=0;i<3600&&g.Chapter==5&&!g.Lost;i++){
            if(!g.OnRoad){yield return null;continue;}
            if(g.Life<=g.MaxLife-20&&g.Drinks>0&&i%3==1){yield return K(Key.Digit1);continue;}
            if(g.Points>0&&i%13==0&&!g.Mushroom){
                foreach(var k in SpendPoints())yield return k;
                continue;
            }
            if(g.Id=="05.02"&&!g.Bounced){yield return K(Key.T);continue;}
            if(g.EngineAlive){
                float x=g.EngineWorld-g.CameraX;
                if(Math.Abs(g.EngineWorld-g.WorldX)<166&&g.Grounded){yield return K(Key.W);continue;}
                if(!g.Flash&&x>0&&x<1280){
                    foreach(var k in Click((int)x,542))yield return k;
                }else yield return K(Key.D);
                continue;
            }
            if(g.Grounded&&g.Nearest!=null&&Math.Abs(g.Nearest.World-g.WorldX)<145){
                yield return K(Key.W,Key.D);continue;
            }
            if(g.CanHit&&!g.Flash&&!g.Reloading){
                var foe=g.Nearest;
                foreach(var k in Click((int)(foe.World-g.CameraX),(int)((foe.Top+foe.Foot)/2+g.CameraLift)))yield return k;
            }else yield return K(Key.D);
        }
        record=false;
        Require(g.Id=="06.01"&&!g.Flow.Done,"enter carriage");
        for(int i=0;i<22000&&!g.Flow.Done&&!g.Lost;i++){
            if(!g.OnRoad){yield return null;continue;}
            if(g.Grounded&&g.Height<0){yield return K(Key.W,Key.D);continue;}
            if(g.Life<=g.MaxLife-20&&g.Drinks>0&&i%6==1){yield return K(Key.Digit1);continue;}
            if(g.Points>0&&i%29==0&&!g.Mushroom){
                foreach(var k in SpendPoints())yield return k;
                continue;
            }
            if(g.Id=="09.02"||g.Id=="09.04"||g.Id=="10.08"||g.Id=="12.06"){
                var keys=new List<Key>();
                var (direction,jump,slide)=g.BatchDodge();
                if(direction!=0)keys.Add(direction>0?Key.D:Key.A);
                if(jump)keys.Add(Key.W);
                if(slide)keys.Add(Key.S);
                if(g.Flow.Selected!="maxim"&&g.Flow.Selected!="mosin"&&i%9==0)keys.Add(Key.Q);
                else if(g.Enemies.Any(e=>e.Health>0))keys.Add(Key.F);
                yield return keys.ToArray();
                continue;
            }
            bool cover=g.Id=="07.06"&&g.Cover&&!g.Stamp;
            if(cover){yield return null;continue;}
            if((g.Id=="08.02"||g.Id=="08.03")&&g.NeedFog!=(g.Flow.Selected=="gas")&&!g.Flash&&!g.Switching)yield return K(Key.D,Key.E);
            else if(g.Enemies.Any(e=>e.Health>0&&Math.Abs(e.World-g.WorldX)<790))yield return K(Key.D,Key.F);
            else yield return K(Key.D);
        }
        Require(g.Flow.Done&&g.Id=="12.08","end of chapter XII");
        // Step records the scene once this iterator yields the final frame.
        snap="end";yield return null;
        Require(visited.Count==103,"103 scenes including sleep and finale");
        foreach(var k in Pulse(Key.Enter))yield return k;
        Require(g.Id=="01.01"&&g.Supply==""&&!g.Flow.FoundSecret,"clean restart");
        foreach(int h in new[]{720,800}){
            height=h;
            foreach(var k in Until("01.03"))yield return k;
            snap="layout"+h;yield return null;
            foreach(var k in Click(870,h-6))yield return k;
            Require(g.Id=="01.03","outside "+h);
            foreach(var k in ClickAction("sleep"))yield return k;
            Require(g.Id=="01.04","mouse sleep "+h);
            foreach(var k in Pulse(Key.Enter))yield return k;
            Require(session.Screen=="home","sleep menu "+h);
            foreach(var k in ClickAction("continue"))yield return k;
            g=session.Game;
            Require(g.Id=="01.03"&&session.Screen==null,"continued choice "+h);
        }
        if(height!=720){height=720;yield return null;}
        foreach(var k in Pulse(Key.Digit4))yield return k;
        Require(g.Id=="04.01"&&g.Charge==1&&!g.Flow.Campaign.ThirstActive,"chapter IV select");

    }
}
