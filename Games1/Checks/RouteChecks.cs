#if LONG_LEVELS
using System;
using System.Linq;
using System.Collections.Generic;
using Kommunisty.Games1;

internal static class RouteChecks
{
    internal static void Run(CampaignData data)
    {
        var intro=new SliceGame(data);intro.EnterFromMenu();
        var opening=SliceStage.Compose(intro,false);
        if(!opening.Any(m=>m.art=="sleep")||!opening.Any(m=>m.text=="Москва. Мавзолей Ленина.")||
            !opening.Any(m=>m.text=="1928 годъ от Рождества Христова"))throw new Exception("opening hall");
        foreach(string action in new[]{"chapter2","chapter3","chapter4"}){
            var shortcut=opening.Single(m=>m.action==action);
            if(shortcut.ink!="D6BC93"||shortcut.paper!="29231F")throw new Exception("opening shortcut hierarchy");
        }
        MenuChecks.Run(data);
        ArcadeChecks.Run(data);
        ProfileChecks.Run(data);
        RematchChecks.Run(data);
        OrderChecks.Run(data);
        RushChecks.Run(data);
        SliceGame.StyleChecks(data);
        foreach (var run in new[] { (30,"drink"), (60,"drink"), (15,"ammo") })
        {
            Session(data,run.Item1);
            CheckActions(data,run.Item1);
            SliceGame.CheckInspector(data,run.Item1);
            Play(data, run.Item1, run.Item2);
        }
    }

    internal static void RunRoute(CampaignData data,int fps,string supply)
    {
        Session(data,fps);
        CheckActions(data,fps);
        SliceGame.CheckInspector(data,fps);
        Play(data,fps,supply);
    }

    static void Session(CampaignData data,int fps)
    {
        void Require(bool ok,string error){if(!ok)throw new Exception("session "+error);}
        var session=new GameSession(data,"G1|60|1|!!!");
        void Step(string key=null,string click=null,int axis=0)=>
            session.Advance(1f/fps,axis,key,click,980,240,click=="aim");
        Require(!session.Saved&&session.Screen=="home","bad data");
        Step(null,"settings"); Step(null,"camera"); Step(null,"quieter"); Step("close");
        Step(null,"chapters");Step(null,"chapter4");Step("next");Step("next");
        var save=session.TakeSave();
        var g=session.Game;
        Require(save!=null&&g.OnRoad&&g.Id=="04.01","route entry");
        float origin=g.WorldX;
        Step("jump","aim",1);
        Require(g.Height>0&&g.WorldX>origin&&g.Flash&&session.Audio.Contains("g1_mosin"),"three inputs");
        Require(session.Draw().Any(m=>m.art=="arms"&&m.angle<0),"point up");
        Step("close");float at=g.Time;Step(null,"aim",1);
        Require(g.Time==at&&session.Screen=="pause"&&session.Audio==null,"pause");
        Step("close");Step(null,null,1);Require(g.Time>at,"unpause");
        session.Advance(1f/fps,1,null,null,52,530,true);
        Require(session.Draw().Any(m=>m.art=="arms"&&m.flip&&m.angle<0),"point left");
        for(int i=0;i<fps;i++)Step();
        foreach(string cue in new[]{"g1_obrez","g1_pistol","g1_mosin"}){
            Step("switch");
            for(int i=0;i<fps/3;i++)Step();
            Step(null,"aim");
            Require(session.Audio!=null&&session.Audio.Contains(cue),"missing sound "+cue);
            for(int i=0;i<fps;i++)Step();
        }
        session=new GameSession(data,save);Step("next");
        Require(session.Screen==null&&session.Game.OnRoad&&session.Game.WorldX==origin,"continue");
        Require(!session.Camera&&session.Volume==50,"settings");
        Require(session.Game.AimFire(800,440)&&session.Game.Input("jump"),"jump after fire");
        Step("close");Step(null,"home");Step(null,"new");Step("close");
        Require(session.Saved&&session.Screen=="home","cancel reset");
        Step(null,"new");Step(null,"fresh");Require(session.Game.Id=="01.01","reset");
        for(int i=0;i<4;i++)Step("next");
        Step("two");Require(session.Game.Flow.Done,"sleep");
        session=new GameSession(data,session.TakeSave());Step("next");
        Require(!session.Game.Flow.Done&&session.Game.Id=="01.03","continue retains choice checkpoint after sleep ending");
    }

    // Isolate each behaviour using the real station route, without carrying damage into campaign QA.
    static void CheckActions(CampaignData data,int fps)
    {
        void Assert(bool ok,string what){
            if(!ok)throw new Exception($"{fps} fps: {what}");
        }
        var g=new SliceGame(data);
        g.Input("chapter4");g.Input("next");g.Input("next");
        Assert(g.OnRoad&&g.Id=="04.01","station access");
        void Step(int axis=0)=>g.Tick(1f/fps,axis);
        void Wait(float t){for(int i=0;i<fps*t;i++)Step();}
        void Setup(int kind,int dx){
            g.Input("retry");
            for(int i=0;i<g.Enemies.Length;i++)
                g.Enemies[i]=new SliceGame.Foe(i==0?(int)g.WorldX+dx:3200,i==0?kind:0);
        }
        StageMark Face()=>SliceStage.Compose(g).Single(m=>m.art=="hudfaces"||m.art=="hudimpact");
        foreach(var kit in new[]{"rushlong","rushshort","rushside"}){
            var cells=new HashSet<(int,int)>();
            for(int i=0;i<fps;i++){
                Step(1);
                var pose=SliceStage.Compose(g).Single(m=>m.art==kit);
                Assert(!pose.flip&&pose.r<=1774&&pose.b<=887&&pose.y+pose.h<=613,"sprite bounds");
                cells.Add((pose.l,pose.t));
            }
            Assert(cells.Count==8,kit+" cycle");
            Step(-1);Assert(SliceStage.Compose(g).Any(m=>m.art==kit&&m.flip),"left");
            for(int i=0;i<fps;i++)Step(-1);
            Assert(!g.Running,"boundary idle");
            g.Enemies[0]=new SliceGame.Foe(480,SliceGame.Foe.Brute);
            g.Enemies[1]=new SliceGame.Foe(880,SliceGame.Foe.Brute);
            Assert(g.AimFire(860,485)&&!g.Input("fire"),"recovery");
            Assert(g.Enemies[0].Health==(kit=="rushlong"?3:4),"front hit");
            Assert(g.Enemies[1].Health==(kit=="rushlong"?3:5),"only the rifle reaches the second distant target");
            Wait(.13f);Assert(g.Flash,"pistol no longer fires every 0.13s");
            Wait(.09f);Assert(g.Flash==(kit=="rushlong"),"slow rifle");
            Wait(.15f);
            g.Enemies[0]=new SliceGame.Foe(2900,0);
            g.Enemies[1]=new SliceGame.Foe(3000,0);
            Assert(g.Input("switch"),"change");Wait(.2f);
        }
        Setup(SliceGame.Foe.Spitter,470);
        Wait(.8f);
        Assert(g.Enemies[0].OrbTime>0,"spore launched");
        float pos=g.Enemies[0].OrbX;
        g.Input("bag");Wait(.3f);
        Assert(g.Enemies[0].OrbX==pos,"menu freezes spores");
        g.Input("close");
        for(int i=0;i<fps*2&&g.Hurt<=0;i++)Step();
        Assert(g.Life==76&&Face().art=="hudimpact"&&Face().l<887,"pain");
        Wait(.15f);Assert(Face().art=="hudimpact"&&Face().l>887,"anger");
        Wait(.28f);Assert(Face().art=="hudfaces","recovery");
        Setup(SliceGame.Foe.Spitter,470);
        Wait(1.13f);g.Input("jump");Wait(.85f);
        Assert(g.Life==84,"jump over spore");
        Setup(SliceGame.Foe.Spitter,470);
        var spitter=g.Enemies[0];
        while(spitter.OrbTime==0)Step();
        while(spitter.OrbX>g.WorldX+155)Step();
        Assert(g.Input("dash"),"dash parry");
        Wait(.2f);Assert(spitter.Returning&&spitter.ReturnFlash>0,"spore reflected");
        Wait(.75f);Assert(spitter.Health==1&&g.Life==84,"return hit");
        Setup(SliceGame.Foe.Courier,805);
        var courier=g.Enemies[0];
        Wait(.17f);Assert(courier.Hop>0&&courier.Rise>0,"courier takeoff");
        Wait(.56f);Assert(courier.Hop==0&&courier.Rise==106,"courier landed");
        Assert(g.Input("retry")&&g.Enemies[0].Rise==100,"perched spitter restored");
        while(g.WorldX<535)Step(1);
        Assert(g.Input("jump"),"climb toward spitter");
        while(g.WorldX<764)Step(1);
        for(int i=0;i<fps&&!g.Grounded;i++)Step();
        var high=g.Enemies[0];
        Assert(g.Grounded&&g.CanDrop&&high.MarkY<510,$"hero locked above floor {g.Height} {g.WorldX} mark={high.MarkY}");
        float target=high.MarkY;
        Assert(g.Input("slide")&&!g.Sliding&&!g.Input("slide"),"single descent");
        Wait(.45f);Assert(g.Grounded&&g.Height==0&&high.MarkY==target,"drop avoids fixed aim");
        Wait(2.2f);Assert(g.Life==84,$"overhead spore evaded health={g.Life} target={target} x={g.WorldX} enemy={high.World} rush={g.RushActive} damage={g.Hurt}");
        Setup(SliceGame.Foe.Spitter,470);
        g.Enemies[0].Rise=180;
        Assert(g.AimFire(690,590)&&!g.HitTarget,"under platform miss");
        Wait(.45f);
        Assert(g.AimFire(690,395)&&g.HitTarget&&g.ImpactY<=432&&g.Enemies[0].Health>0,"elevated body hit");
        Wait(.45f);
        Assert(g.Input("fire")&&g.Enemies[0].Health==0,"keyboard assist");
        Wait(.24f);
        Assert(SliceStage.Compose(g).Count(m=>m.art=="enemycast"&&m.angle!=0)>=8,"sprite fragments");
        Setup(SliceGame.Foe.Spitter,470);
        var arc=g.Enemies[0];arc.Lob=true;
        Wait(1.31f);
        Assert(arc.Gravity>0&&arc.OrbY<arc.MarkY-90,"arc rises above direct line");
        Wait(.7f);Assert(g.Life==76,"arc returns to target");
        Setup(SliceGame.Foe.Spitter,470);
        arc=g.Enemies[0];arc.Lob=true;
        Wait(1.55f);
        Assert(g.Input("slide"),"slide under lob");
        Wait(.5f);Assert(g.Life==84,"slide avoids lob");
        Setup(SliceGame.Foe.Spitter,470);
        arc=g.Enemies[0];arc.Lob=true;
        Wait(1.60f);
        Assert(g.Input("dash"),"dash toward falling lob");
        Wait(.25f);Assert(arc.Returning&&arc.Gravity==0,"reflected lob returns straight");
        Wait(.85f);Assert(g.Life==84&&arc.Health==1,"reflected lob hits owner");
        Setup(SliceGame.Foe.Brute,420);
        var breaker=g.Enemies[0];breaker.Breaker=true;
        Wait(.45f);
        Assert(breaker.WindingWave&&breaker.Windup>0&&breaker.WaveLeft==0,"wave warning");
        var freight=new SliceGame.Fixture {World=breaker.World-190,Kind=SliceGame.MaterialPrint.Freight,Height=97,Width=102};
        g.Fixtures.Add(freight);
        Wait(.59f);Assert(breaker.WaveLeft>0,"rolling wave");
        Wait(.8f);Assert(g.Life==74&&breaker.WaveLeft==0&&freight.Spent,"one wave hit and broken cargo");
        Setup(SliceGame.Foe.Brute,420);
        g.Enemies[0].Breaker=true;
        Wait(1.27f);Assert(g.Input("jump"),"jump over wave");
        Wait(.66f);Assert(g.Life==84,"clear wave");
        Setup(SliceGame.Foe.Brute,145);
        Wait(.37f);Assert(g.Enemies[0].Windup>0,"slam warning");
        g.Input("jump");Wait(.54f);Assert(g.Life==84,"evade slam");
        Setup(SliceGame.Foe.Brute,145);Wait(.86f);
        Assert(g.Life==68,"ground impact");
        Setup(SliceGame.Foe.Courier,253);Wait(.5f);
        Assert(g.Enemies[0].Sprint>0,"charge");
        Wait(.36f);Assert(g.Life==72,"sprint contact");
        Assert(g.Input("retry")&&g.Hurt==0&&Face().art=="hudfaces","portrait restored");
        Console.WriteLine($"{fps} fps: loadouts, movement, melee, projectiles, dodges, portraits OK");
    }


    static void Play(CampaignData data, int fps, string supply)
    {
        var g = new SliceGame(data);
        var visited = new HashSet<string>();
        var platformRoutes = new HashSet<string>();
        var rushes = new HashSet<string>();
        int platforms=0, links=0, moving=0, debris=0;
        var spoken = new HashSet<string>();
        var art = new HashSet<string>();
        var distances = new float[13];
        var cameraMax = new float[13];
        var areas = Enumerable.Range(0,13).Select(_=>new HashSet<string>()).ToArray();
        void Check(bool ok,string msg) {
            if(!ok) throw new Exception($"{msg}: {g.Id} beat={g.Beat} x={g.WorldX} y={g.Height} {g.Flow.Pending} life={g.Life} t={g.Time}");
        }
        var restored=new HashSet<string>();
        void RoundTrip(){
            if(!restored.Add(g.Id+g.OnRoad+g.Flow.Done))return;
            string payload=g.Checkpoint();
            var copy=new SliceGame(data);
            Check(!copy.RestoreCheckpoint(payload+"!"),"accepted corrupt checkpoint");
            Check(copy.RestoreCheckpoint(payload),"restore "+payload);
            Check(copy.Id==g.Id && copy.OnRoad==g.OnRoad && copy.Flow.Done==g.Flow.Done &&
                copy.Checkpoint()==payload,"mismatched "+payload+" -> "+copy.Checkpoint());
        }
        void Frame(int axis=0){
            RoundTrip();
            int chapter=g.Chapter;
            float x=g.WorldX;
            bool walking=g.OnRoad, arena=g.Arena, flying=g.Flying;
            bool approach=!walking&&g.Id=="01.06"&&g.Beat==2;
            float camera=g.CameraX;
            g.Tick(1f/fps,axis);
            if(g.RushActive)rushes.Add(g.Id);
            if(chapter==g.Chapter&&!arena){
                float delta=g.WorldX-x;
                // The collector's horizontal throw covers 2560 units with a peak speed of 3200.
                if(flying)Check(delta<=(g.Flying?0:761f/fps)&&-delta<=3201f/fps,"throw speed");
                else Check(Math.Abs(delta)<=761f/fps,"teleport");
                if(approach||!walking&&g.Id=="01.06"&&g.Beat==2){
                    Check(delta>=0&&delta<=150f/fps+.002f&&Math.Abs(delta-(g.CameraX-camera))<.002f,"pickup tracking");
                    if(g.OnRoad)Check(g.WorldX==SliceGame.GalleryEnd+208,"pickup position lost");
                }else if(!walking)Check(delta==0,"dialogue drift");
                distances[chapter]+=delta;
            }
            visited.Add(g.Id);
            Check(g.X>=90&&g.X<=1135,"player offscreen");
            cameraMax[g.Chapter]=Math.Max(cameraMax[g.Chapter],g.CameraX);
            if(g.Chapter<11&&(g.OnRoad||g.Arena)&&platformRoutes.Add(g.Id)){
                var roofs=g.ActiveCanopies;
                Check(g.ShawarmaFight?roofs.Length==0:roofs.Length>=2,"platform layout");
                Check(roofs.All(r=>r.Height<=0||SliceStage.DeckDepth(r.Height)<r.Height),"platform bottom below ground");
                platforms+=roofs.Length;
                foreach(var link in roofs.Where(r=>r.Link)){
                    links++;
                    Check(roofs.Any(r=>!r.Link&&r.Sweep==0&&r.LiftRange==0&&!r.Fragile&&
                        Math.Abs(r.Home-link.Home)<=205&&link.Height-r.Height==110),"missing launch step");
                    Check(roofs.All(r=>r==link||Math.Abs(r.Home-link.Home)>r.Half+r.Sweep+link.Half||
                        link.Height>=r.HomeHeight+r.LiftRange+92||link.Height<=r.HomeHeight-92),"crossing deck paths");
                }
                moving+=roofs.Count(r=>r.Sweep>0);
                if(g.RushTotal>0)debris+=g.StreetScenery.Count;
                Check(g.Arena||roofs.All(r=>r.Right<g.Goal),"platform obstructs exit");
            }
            var frame=SliceStage.Compose(g);
            if(walking&&!g.OnRoad&&chapter==g.Chapter&&!g.Lost&&!g.Flow.Done){
                Check(frame.Any(m=>m.sceneryPrint&&m.art!=null),"world lost at cut");
                if(g.Id=="04.02"||g.Id=="01.07"){
                    var actor=frame.First(m=>!m.sceneryPrint&&m.art=="poses");
                    Check(Math.Abs(actor.x+actor.w*.5f-g.X)<1,"hero drift at cut");
                }
                if(g.Id=="12.07"){
                    var rival=frame.Single(m=>m.art=="poses");
                    Check(Math.Abs(rival.x+rival.w*.5f-g.X-410)<1,"rival teleport at cut");
                }
            }
            if(!g.TwinScene&&(g.OnRoad||g.Arena)&&!g.PanelOpen&&!g.Lost){
                var hp=frame.Single(m=>m.w==76&&m.h==22&&m.text==Math.Ceiling(g.Life).ToString());
                Check(hp.y>=70&&hp.y<500&&Math.Abs(hp.x+38-g.X)<125&&hp.action==null,"health anchor");
                Check(!frame.Any(m=>m.balloon&&m.y<hp.y+hp.h&&m.y+m.h>hp.y&&m.x<hp.x+hp.w&&m.x+m.w>hp.x),"health vs speech");
            }
            if(frame.Any(m=>m.balloon)){
                Check(!frame.Any(m=>!m.sceneryPrint&&m.text=="ЛЕНИН"),"duplicate narration");
                spoken.Add(g.Id);
                foreach(var m in frame.Where(m=>m.balloon))
                    Check(m.action==null&&m.x>=0&&m.x+m.w<=1280&&m.y>69&&m.y+m.h<612,"bubble bounds");
            }
            foreach(var m in frame){
                if(g.OnRoad&&m.art!=null&&m.art!="cave366"&&m.w>=1280&&m.x<=640&&m.x+m.w>=640)
                    areas[g.Chapter].Add(m.art);
                Check(float.IsFinite(m.x+m.y+m.w+m.h)&&m.w>=0&&m.h>0,$"layout {m.art} {m.text} {m.paper} {m.x},{m.y} {m.w}x{m.h}");
                if(m.art!=null)art.Add(m.art);
            }
        }
        void Wait(float seconds) {for(int i=0;i<fps*seconds;i++)Frame();}
        void Press(string k){Check(g.Input(k),"rejected "+k);visited.Add(g.Id);RoundTrip();}
        void CheckMold(bool air) {
            var draw=SliceStage.Compose(g);
            var body=draw.Single(m=>m.art==(air?"moldlenin":"moldrest")&&m.h>100);
            Check(air?body.l==1232:body.l>887,"mold pose");
            Check(body.flip==(g.Facing<0)&&Math.Abs(body.y+body.h+g.Height-612)<.1f,"mold anchor");
            if(g.OnRoad||g.Arena||g.TurboCue)Check(draw.Single(m=>m.art=="hudfaces").l>887,"mold portrait");
        }
        bool auto=fps==30;
        void Next(){
            if(!auto){
                if(g.Id==SliceFlow.ShawarmaMeal&&g.Beat==0)Wait(1.34f);
                // New early narrative holds are intentional. Advance the game's
                // clock instead of treating a rejected instantaneous skip as a bug.
                float hold=g.Id switch{
                    "01.06"=>g.Beat==0?2.84f:g.Beat==1?1.6f:1.4f,
                    "01.11" when g.Beat==1=>5f,
                    "02.01" when g.Beat==3=>2.8f,
                    _=>0
                };
                if(g.Time<hold){
                    string sceneHold=g.Id;int beatHold=g.Beat;
                    Wait(hold-g.Time+2f/fps);
                    if(sceneHold!=g.Id||beatHold!=g.Beat||g.OnRoad||g.Flow.Done)return;
                }
                Press("next");return;
            }
            string scene=g.Id;
            int beat=g.Beat;
            for(int i=0;i<fps*8&&scene==g.Id&&beat==g.Beat&&!g.OnRoad&&!g.Flow.Done;i++)Frame();
            Check(scene!=g.Id||beat!=g.Beat||g.OnRoad||g.Flow.Done,"stuck cutscene");
        }
        void Until(string id){
            for(int i=0;i<48&&g.Id!=id;i++){if(!auto)Wait(.85f);Next();}
            Check(g.Id==id,"expected "+id);
        }
        void Walk(){
            Check(g.OnRoad&&!g.Input("next"),"route gate");
            string id=g.Id;
            if(g.Training){
                for(int i=0;i<fps/3;i++)Frame(1);
                Press("jump");Check(!g.Input("jump"),"double jump");Wait(.9f);
                Press("dash");Wait(.3f);Press("slide");Wait(.4f);
            }
            if(id=="01.05"){
                for(int i=0;i<fps*5;i++)Frame(1);
                Check(g.WorldX>1900&&g.Height==0,"unobstructed ground");
                var x=g.WorldX; Frame(-1);Check(g.WorldX<x,"backtracking");
            }
            for(int i=0;i<fps*32&&g.Id==id&&!g.Lost;i++){
                int axis=1;
                if(g.Height<0&&g.Grounded)g.Input("jump");
                if(g.Life<45&&g.Drinks>0&&g.BagAvailable&&!g.PanelOpen)g.Input("quickWater");
                if(g.CanHit&&!g.Flash&&!g.Reloading&&!g.Flying){
                    var e=g.Nearest;
                    int hp=e.Health;
                    var aim=e.World-g.CameraX;
                    float aimY=(e.Braced?e.Foot-15:e.Foot-99*e.Scale)+g.CameraLift;
                    var health=g.Enemies.Select(t=>t.Health).ToArray();
                    Check(g.AimFire(aim,aimY),$"mouse shot {g.Flow.Selected} {aim}/{aimY} guard={e.Braced} dash={g.Dashing} rounds={g.MagazineRounds} switching={g.Switching}");
                    bool shieldBlocked=e.Braced&&e.StrainFlash>0&&e.Health==hp;
                    var hit=g.Enemies.Where((t,n)=>t.Health<health[n]).ToArray();
                    bool intercepted=false;
                    if(g.Flow.Selected=="pistol"&&g.Chapter<=4){
                        Check(hit.Length<=1,"pistol never hits a group");
                        intercepted=hit.Length==1&&Math.Abs(hit[0].World-g.WorldX)-hit[0].Width<=Math.Abs(e.World-g.WorldX)&&
                            hit[0].Health==Math.Max(0,health[Array.IndexOf(g.Enemies,hit[0])]-g.RoadPowerAt(hit[0]));
                    }
                    int minimum=g.Flow.Selected=="mosin"&&hp==e.MaxHealth&&hp>1?1:0;
                    Check(g.HitTarget&&(shieldBlocked||intercepted||e.Health==Math.Max(minimum,hp-g.RoadPowerAt(e))),$"individual health or shield block {g.Flow.Selected} aim={aim}/{aimY} dx={e.World-g.WorldX} hp={hp}->{e.Health} dmg={g.RoadPowerAt(e)} scale={e.Scale} hit={g.HitTarget} kind={e.Style} strain={e.Strain}");
                    Check(!g.Input("slide"),"slide lock");
                }
                Frame(axis);
            }
            Check(g.Id!=id&&!g.Lost,"route failed");
        }
        Press("chapter2");Until("02.02");
        var cash=g.Coins;
        string Hit(int x,int y) => SliceStage.Compose(g).Last(m=>m.action!=null&&
            x>=m.x&&x<m.x+m.w&&y>=m.y&&y<m.y+m.h).action;
        Check(Hit(433,675)=="panel"&&!g.Input("one")&&!g.Input("two"),"empty shortcuts");
        Check(Hit(588,675)=="bag"&&Hit(660,675)=="store"&&Hit(750,675)=="jump","field controls");
        Check(SliceStage.Compose(g).Single(m=>m.art=="hudfaces").l<887,"normal portrait");
        Press("store");Check(!g.Input("buyMedkit")&&!g.Input("two")&&Hit(1140,78)=="panel"&&Hit(510,668)=="bag"&&Hit(1140,670)=="close"&&Hit(10,10)=="close","modal guard and no medkits");
        Press("close");Check(Hit(510,668)!="quickMedkit"&&!g.Input("quickMedkit"),"no medkit slot");
        Press("retry");Press("store");Press("buyWater");Press("close");
        Check(Hit(433,675)=="quickWater","cup slot");Press("one");
        Check(g.Drinks==0&&!g.PanelOpen&&g.Life==100,"quick drink");Press("retry");
        Press("store");Press("buyWater");
        float frozen=g.Life;
        Wait(2);Check(g.Life==frozen&&g.Drinks==1&&g.Coins==cash-8&&!g.Input("buyMedkit"),"shop funds and pause");
        Check(!g.AimFire(880,445)&&!g.Input("jump"),"modal input");
        Press("bag");Press("useWater");
        Check(!g.PanelOpen&&g.Life>frozen&&g.Drinks==0&&!g.Input("useWater"),"one dose");
        Press("retry");Check(g.Coins==cash&&g.Drinks==0,"inventory rollback");
        float lifeBeforePickup=g.Life;
        while(g.WorldX<2420&&g.Training&&!g.Lost)Frame(1);
        Check(g.Water.Count(p=>p==0)==2&&g.Drinks==2&&g.Life==lifeBeforePickup,"two cups collected without healing");
        Press("jump");
        for(int i=0;i<fps&&g.WorldX<2670;i++)Frame(1);
        Check(g.Grounded&&g.Height>90&&g.Coins==cash+3,"upper route");
        Press("jump");Wait(1);Check(g.Grounded&&g.Height>90&&g.Coins==cash+3,"no duplicate reward");
        float startRoof=g.WorldX;
        Press("jump");while(g.WorldX<startRoof+263)Frame(1);
        Wait(.18f);Check(g.Grounded&&g.Height==148&&g.Coins==cash+6,"chained platform");
        Press("retry");while(g.WorldX<2420)Frame(1);
        Press("jump");
        while(g.WorldX<3050&&g.Training&&!g.Lost)Frame(1);
        Check(g.Grounded&&g.Height==0,"walk off canopy");
        Press("retry");
        for(int i=0;i<fps*11&&g.Training;i++)Frame(1);
        Check(g.Id=="02.03"&&g.WorldX==SliceGame.Kettle&&g.Defeated==0&&g.Enemies.Length>3&&g.Coins==cash,"optional tutorial");
        var first=g.Nearest;
        Check(g.Hidden(g.Enemies[1]),"waiting ambush");
        // The revised early obrez is deliberately short-ranged. First prove
        // the former distant hit is a miss, reset, then approach for the old
        // two-shell/reload/one reward sequence.
        Check(Math.Abs(first.World-g.WorldX)>g.RoadReach&&g.AimFire(first.World-g.CameraX,515)&&!g.HitTarget&&first.Health==first.MaxHealth,"short obrez range miss");
        Press("retry");first=g.Nearest;
        for(int i=0;i<fps*3&&Math.Abs(first.World-g.WorldX)>g.RoadReach-60;i++)Frame(1);
        Check(Math.Abs(first.World-g.WorldX)<=g.RoadReach-60,"approach into obrez reach");
        Check(g.AimFire(g.X+80,95)&&!g.HitTarget&&g.ImpactY<g.ShotY,"angled miss");
        Wait(.3f);
        Check(g.AimFire(first.World-g.CameraX,515)&&first.Health>0&&first.Health<first.MaxHealth,"first hit");
        Wait(.3f);
        Check(g.Reloading&&!g.Input("fire"),"both shells spent");
        Wait(.65f);
        Check(!g.Reloading&&g.AimFire(first.World-g.CameraX,515)&&first.Health==0&&g.Coins==cash+1,"reward");
        Press("retry");Check(g.Coins==cash&&g.Nearest.Health==2,"no farming");
        Press("restart");
        Frame();Until("01.03");Wait(7);Check(!g.Input("next"),"decision");Press("sleep");Frame();
        Check(g.Flow.Done,"sleep");Press("restart");Until("01.03");Press("wake");
        Until("01.05");Next();Next();Next();
        float SpeechTop() => SliceStage.Compose(g).Single(m=>m.text=="Товарищ, погоди!").y;
        while(g.WorldX<510)Frame(1);
        float standing=SpeechTop();
        Press("jump");while(g.WorldX<750)Frame(1);
        Check(g.Height==100 && g.Grounded && SpeechTop()<standing-70,"speech follows first jump");
        Press("jump");while(g.WorldX<1030)Frame(1);
        Check(g.Height==150 && g.Grounded,"second gallery ledge");
        Wait(.9f);Check(!g.CallingGuide,"ambient speech expires");
        Check(Hit(902,681)=="slide","drop button");
        Press("bag");Check(!g.Input("slide")&&!g.CanDrop,"pause blocks descent");Press("close");
        Press(Hit(902,681));Wait(.55f);Check(g.Grounded&&g.Height==0,"drop landed");
        while(g.WorldX>220)Frame(-1);
        Walk();
        Next();Next();Next();Walk();
        Until("01.08");Next();
        Check(g.Beat==1&&SliceStage.Compose(g).Any(m=>m.text=="Пойдём, пойдём..."||m.spokenText=="Пойдём, пойдём..."),"officer replies");
        Next();Walk();
        Until("02.02");float entering=g.Life;Wait(8);Check(g.Life==entering,"time to read training");Wait(106);Check(g.Lost&&!g.ContactLoss,"thirst");Press("retry");
        Walk();Wait(22);Check(g.Lost&&g.ContactLoss,"contact");Press("retry");Walk();
        Until("02.08");Next();Walk();
        if(supply!="ammo")Press("secret");
        if(supply=="drink"){
            if(g.Drinks>=SliceGame.WaterLimit)Press("quickWater");
            Press("secret");
            Check(g.CellarOpen&&SliceStage.Compose(g).Any(m=>m.art=="cellar"),"hidden tea room");
            int stash=g.Coins;
            Press("secret");
            Check(g.TeaTaken&&g.Coins==stash+8&&!g.Input("secret"),"one tea only");
            var visitor=new SliceGame(data);
            Check(visitor.RestoreCheckpoint(g.Checkpoint())&&visitor.TeaTaken&&visitor.Input("secret")
                &&visitor.CellarOpen&&!visitor.Input("secret")&&visitor.Coins==g.Coins,"saved tea room");
            Press("close");Check(!g.CellarOpen,"return to kiosk");
        }
        Next();Check(g.Id=="03.01"&&g.Flow.FoundSecret==(supply!="ammo"),"chapter link");
        Next();Walk();Until("03.03");Next();Walk();
        Check(!g.Input("next"),"target gate");
        Press("switch");Wait(.2f);Check(!g.Input("fire")&&!g.OnRoad,"equipment gate");
        Press("switch");Wait(.2f);Press("switch");Wait(.2f);Press("fire");Wait(.4f);Walk();
        var life=g.Life;Wait(3);Check(g.Life==life&&!g.Input("next"),"safe shop");
        if(supply=="drink"&&g.Drinks>=SliceGame.WaterLimit){Press("quickWater");life=g.Life;}
        int stock=g.Drinks;
        Press(supply);Check(!g.Input(supply)&&g.Supply=="ammo","collect once");
        Check(g.Ammo==6&&g.Life==life&&g.Drinks==Math.Min(stock+1,SliceGame.WaterLimit),"supply is collected, not consumed");
        Until("03.07");Next();Walk();
        life=g.Life;Wait(4);Check(!g.Flow.Campaign.ThirstActive&&life==g.Life,"cure");
        Until("03.10");Check(!g.Input("next"),"turbo gate");Wait(6);
        Check(Hit(980,673)=="turbo"&&Hit(751,673)=="panel","tutorial controls");
        Press(Hit(980,673));Wait(.9f);
        Check(g.Mushroom&&life==g.Life,"read while transformed");CheckMold(false);Next();
        Check(Hit(588,675)=="panel"&&Hit(660,675)=="panel"&&Hit(822,675)=="panel","rush locks");
        var poses=new HashSet<(string,int,int)>();
        for(int i=0;i<fps;i++){
            Frame(1);
            var sprite=SliceStage.Compose(g).Single(m=>m.art=="moldrun"||m.art=="moldswing"||m.art=="moldrest");
            Check(!sprite.flip&&sprite.r<=1774&&sprite.b<=887&&sprite.y+sprite.h<=613,"running bounds");
            poses.Add((sprite.art,sprite.l,sprite.t));
        }
        Check(poses.Count==8,"eight gait phases");Frame(-1);
        Check(SliceStage.Compose(g).Any(m=>m.art!=null&&m.art.StartsWith("mold")&&m.flip),"left-facing run");
        Frame();CheckMold(false);
        Press("jump");Frame(-1);CheckMold(true);
        Wait(6.5f);Check(g.TimedOut&&g.Lost,"timeout");Press("retry");
        for(int i=0;i<fps&&g.WorldX<10220;i++)Frame(1);
        Press("jump");
        for(int i=0;i<fps&&g.WorldX<10690;i++)Frame(1);
        Check(g.WorldX>10668&&g.Scattered==0&&g.RushHits[0]==0,"no ram when jumping over a target");
        for(int i=0;i<fps&&g.WorldX>10595;i++)Frame(-1);
        for(int i=0;i<fps&&!g.Grounded;i++)Frame();
        Check(g.Scattered>=1&&g.RushHits[0]>0,"contact after turning back");
        Press("retry");Walk();
        Check(!g.Mushroom&&g.Height==0&&g.Scattered==30&&g.Life<life,"landing");
        Check(Hit(1150,680)!="next"&&SliceStage.Compose(g).Single(m=>m.art=="hudfaces").l<887,"portrait restored without a continue button");
        Next();Walk();Next();
        Check(g.Id=="04.01"&&!g.Flow.Campaign.ThirstActive&&g.Supply=="ammo","station entry");
        Next();Next();
        foreach(string item in new[]{"mosin","obrez","pistol"}){
            Check(g.Flow.Selected==item,"station item");
            foreach(int dir in new[]{-1,1}){
                Frame(dir);Press("fire");Frame(-dir);
                Check(g.Flash&&g.ShotDir==dir&&g.Facing==dir&&g.ShotLeft>0,"stable shot");
                Check(SliceStage.Compose(g).Any(m=>m.art=="stationfx"&&m.h>50),"visible flash");
                Wait(.41f);
            }
            Press("switch");Wait(.2f);
        }
        Walk();Next();Next();
        if(g.Points>0&&g.Input("stats")){
            while(g.Input("defense")){}
            g.Input("close");
        }
        if(g.Drinks<2&&g.Input("store")){
            while(g.Drinks<2&&g.Input("buyWater")){}
            g.Input("close");
        }
        Walk();Next();Walk();
        Until("04.06");
        Check(!g.Input("next")&&!g.Input("turbo")&&!g.Flow.Campaign.Items.Contains("tablet"),"battle gate");
        int ammo=g.Ammo;
        int battleCoins=g.Coins;
        Console.WriteLine($"Station entry {fps} fps / {supply}: life={g.Life:F1}, tea={g.Drinks}, coins={g.Coins}, defense={g.Defense}");
        var phases=new SliceGame(data);
        Check(phases.RestoreCheckpoint(g.Checkpoint())&&phases.BossPhase==1,"phase one");
        for(int i=0;i<20&&phases.BossPhase==1;i++){
            Check(phases.Input("fire"),"phase transition hit");
            for(int j=0;j<39||j<140&&phases.Reloading;j++){
                if(DuelChecks.Oil(phases))phases.Input("jump");
                phases.Tick(1f/60,0);
            }
        }
        Check(phases.BossPhase==2,"phase two");
        for(int j=0;j<240&&!(phases.PairedOil&&phases.OilFlight>0);j++)phases.Tick(1f/60,0);
        Check(phases.PairedOil&&phases.OilFlight>0&&phases.SecondOilX!=phases.WarningX,"paired markers");
        Check(phases.HitChain>0||phases.LongestChain>0,"score begins on hits");
        Check(phases.Input("retry")&&!phases.PairedOil&&phases.BossPhase==1,"reset phase");
        Check(phases.StylePoints==0&&phases.LongestChain==0&&!phases.StarTaken,"fresh rating after retry");
        Press("jump");
        while(g.X<604)Frame(1);
        Wait(.2f);
        Check(g.Grounded&&g.Height>0&&g.WarningHeight==g.Height&&g.Coins==battleCoins+3,"oil targets ledge");
        float beforeOil=g.Life;
        Wait(1);
        Check(g.Life<beforeOil&&g.SlickHeight[0]==g.Height,"upper slick hits");
        Press("retry");
        Check(g.Coins==battleCoins&&g.SlickHeight.All(h=>h==0)&&g.ActiveCanopies.All(c=>!c.CoinTaken),"arena rollback");
        Press("fire");Wait(36);
        Check(g.Lost&&g.Boss>0,"oil death");
        Press("retry");Check(!g.Lost&&g.Boss==g.StationCapacity&&g.Ammo==ammo&&g.SlickTime.All(t=>t==0),"battle reset");
        Frame(-1);Press("fire");Wait(.65f);Check(g.Boss==g.StationCapacity,"shot away");
        Frame(1);
        for(int tick=0;tick<fps*32&&!g.Shield&&!g.Lost;tick++){
            if(g.Height<0&&g.Grounded)g.Input("jump");
                if(g.Life<=g.MaxLife-SliceGame.WaterHealing&&g.Drinks>0&&g.BagAvailable&&!g.PanelOpen)g.Input("quickWater");
            if(DuelChecks.Oil(g))g.Input("jump");
            g.Input("fire");
            Frame(1);
        }
        Wait(.38f);
        Check(g.Shield&&!g.Lost&&g.Ammo==0,$"last phase hp={g.Boss} life={g.Life} ammo={g.Ammo} drinks={g.Drinks}");
        Check(g.BossPhase==3&&(g.WaveWarning>0||g.WaveX>0),"wave warning");
        float beforeTurbo=g.Life;
        Console.WriteLine($"Station shield {fps} fps / {supply}: life={beforeTurbo:F1}, tea={g.Drinks}");
        Check(Hit(981,675)=="turbo"&&Hit(660,675)=="panel","boss unlock");
        Press("turbo");CheckMold(!g.Grounded);
        Wait(.26f);Check(g.Input("fire")&&g.Mushroom&&g.Shield,"turbo shot respects shield");
        Wait(.1f);Check(g.Arena&&g.Life<beforeTurbo,"must dash, turbo costs life");
        if(supply=="ammo"){
            Wait(2.16f);
            Press("jump");for(int i=0;i<fps*.55f;i++)Frame(-1);
            Check(g.Arena&&!g.Mushroom&&!g.Input("turbo"),"cooldown");
            for(int i=0;i<fps*4.2;i++){
                if(g.Height==0)g.Input("jump");
                Frame((i/fps)%2==0?-1:1);
            }
            Check(!g.Lost&&g.Charge==1,"recharged");Press("turbo");
        }
        for(int i=0;i<fps*2&&g.Arena;i++)Frame(1);
        Check(g.Id=="04.07"&&g.Flow.Campaign.Items.Count(x=>x=="tablet")==1,"reward");
        Check(g.Relic(0)&&g.LongestChain>0&&g.StylePoints>=20&&g.StyleCoins>=0,"station keeps result");
        // Migrate the original completed 04.07 save, including its checksum and inventory.
        string[] old=g.Checkpoint().Split('|');
        old[2]=(int.Parse(old[2])|2).ToString();
        string body=string.Join("|",old.Take(old.Length-1));
        uint hash=2166136261;
        foreach(char c in body)hash=unchecked((hash^c)*16777619u);
        var resumed=new SliceGame(data);
        Check(resumed.RestoreCheckpoint(body+"|"+hash.ToString("X8"))&&resumed.Id=="05.01"&&!resumed.Flow.Done&&
            resumed.Coins==g.Coins&&resumed.Level==g.Level&&resumed.Flow.Campaign.Items.Contains("tablet"),"legacy station finish");
        Next();Next();Next();
        Check(g.Id=="05.01"&&g.Flow.Campaign.Items.Contains("tablet"),"board roof");
        Next();Check(!g.BounceKnown&&!g.CanBounce&&g.CanFungus,"fungus available before roof bounce unlock");Walk();
        Check(g.Id=="05.02","reach bounce school");Next();
        for(int i=0;i<fps;i++)Frame(1);
        Check(!g.Bounced&&g.WorldX<=SliceGame.RoofSchool+180,"school guard");
        Press("turbo");Check(!g.Mushroom&&g.Bounced&&!g.Input("turbo"),"bounce cooldown");
        Wait(1.76f);Check(g.Height>0&&g.Echo>0,"imitator returned pulse");
        Wait(.6f);Walk();Check(g.Id=="05.03","reach train");Next();
        // Buy supplies and allocate earned defense points before a long boss encounter.
        if(g.Points>0&&g.Input("stats")){
            while(g.Input("defense")){}
            while(g.Input("vitality")){}
            g.Input("close");
        }
        if(g.Drinks<2&&g.Input("store")){
            while(g.Drinks<2&&g.Input("buyWater")){}
            g.Input("close");
        }
        for(int i=0;i<fps*48&&g.Id=="05.03"&&!g.Lost;i++){
            if(g.Height<0&&g.Grounded)g.Input("jump");
                if(g.Life<=g.MaxLife-SliceGame.WaterHealing&&g.Drinks>0&&g.BagAvailable&&!g.PanelOpen)g.Input("quickWater");
            if(!g.EngineAlive&&g.EngineHP>0&&g.CanHit&&!g.Flash)g.AimFire(g.Nearest.World-g.CameraX,g.Nearest.Foot-90);
            if(g.EngineAlive&&g.EngineTime>3.7f&&!g.Flash)
                g.AimFire(g.EngineWorld-g.CameraX,542);
            Frame(1);
        }
        Check(g.Id=="05.04"&&g.EngineHP==0&&g.EngineTime>3.7f,"engine battle");
        Next();Next();Check(g.Id=="05.05","last passenger");
        old=g.Checkpoint().Split('|');
        old[2]=(int.Parse(old[2])|2).ToString();
        body=string.Join("|",old.Take(old.Length-1));
        hash=2166136261;
        foreach(char c in body)hash=unchecked((hash^c)*16777619u);
        resumed=new SliceGame(data);
        Check(resumed.RestoreCheckpoint(body+"|"+hash.ToString("X8"))&&resumed.Id=="06.01"&&!resumed.Flow.Done&&
            resumed.Coins==g.Coins&&resumed.Level==g.Level&&resumed.Flow.Selected=="maxim","legacy roof finish");
        Next();
        Check(g.Id=="06.01"&&g.Flow.Selected=="maxim","inside the train");
        bool sawBite=false, sawGust=false, sawGas=false, sawStamp=false;
        for(int scene=0;scene<42&&g.Chapter<=8&&!g.Flow.Done;scene++){
            if(!g.OnRoad){
                if(g.Id=="08.04"){
                    old=g.Checkpoint().Split('|');old[2]=(int.Parse(old[2])|2).ToString();
                    body=string.Join("|",old.Take(old.Length-1));hash=2166136261;
                    foreach(char c in body)hash=unchecked((hash^c)*16777619u);
                    resumed=new SliceGame(data);
                    Check(resumed.RestoreCheckpoint(body+"|"+hash.ToString("X8"))&&resumed.Id=="09.01"&&!resumed.Flow.Done&&
                        resumed.Coins==g.Coins&&resumed.Level==g.Level,"legacy holland finish");
                }
                Next();continue;
            }
            string road=g.Id;
            bool foughtInspector=false;
            var inspectorMoves=new HashSet<SliceGame.InspectorAttack>();
            if(road=="07.06"){
                float hp=g.Life;
                Wait(2.81f);
                Check(!g.Stamp&&g.Life==hp,"distant gust does not hit");
                for(int i=0;i<fps*20&&g.WorldX<SliceGame.Luggage-300&&!g.Lost;i++)Frame(1);
                Wait(3.25f);
                Check(!g.Stamp&&g.Life<hp,"unprotected gust");
                Press("retry");
                Check(!g.Stamp&&g.Life==hp&&!g.BagAvailable&&!g.InspectorActive&&
                    g.InspectorHP==SliceGame.InspectorMaxHP,"restore luggage retry");
            }
            if(road=="08.02"){
                Press("fire");Wait(1.3f);
                Check(g.UsedFog&&!g.NeedFog,"first rank");
                Press("retry");Check(!g.UsedFog&&g.NeedFog&&g.Flow.Selected=="gas","reset fog");
            }
            if(road=="07.03")Check(!g.BagAvailable&&!g.Input("switch"),"seized equipment");
            for(int tick=0;tick<fps*(road=="08.03"?56:45)&&g.Id==road&&g.OnRoad&&!g.Lost;tick++){
                if(g.Height<0&&g.Grounded)g.Input("jump");
                if(g.Life<=g.MaxLife-SliceGame.WaterHealing&&g.Drinks>0&&g.BagAvailable&&!g.PanelOpen)g.Input("quickWater");
                if(road=="06.01"&&g.WorldX>g.Goal-800&&g.Life<=g.MaxLife-18&&g.Drinks>0&&g.BagAvailable)g.Input("quickWater");
                if(road=="07.03"&&g.Grounded&&g.Enemies.Any(e=>e.Health>0&&Math.Abs(e.World-g.WorldX)<160))g.Input("jump");
                bool stay=g.Baggage&&!g.Stamp&&g.WorldX>=SliceGame.Luggage-40;
                if(!g.Flash&&!g.Switching&&g.Enemies.Any(e=>e.Health>0&&e.World-g.WorldX<800)){
                    if(g.WhiteMarch&&g.Flow.Selected!="gas")Press(auto?"secret":"switch");
                    else g.Input("fire");
                }
                sawGust|=g.UsedGust;sawGas|=g.UsedFog;sawStamp|=g.Stamp;sawBite|=g.AutoMold;
                Frame(stay?0:1);
                if(road=="07.06"&&g.OnRoad){
                    if(g.InspectorLead>0)inspectorMoves.Add(g.InspectorMove);
                    if(g.Stamp){
                        Check(g.InspectorHP==0&&inspectorMoves.Count==3,"all three attacks before the baggage stamp");
                        foughtInspector=true;
                    }
                }
            }
            if(road=="07.06")Check(foughtInspector&&g.Id=="07.07","cover-only victory followed by baggage dialogue");
            Check(!g.Lost&&!g.OnRoad&&g.Id!=road,"line road "+road+" "+g.Flow.Selected+" "+g.LineObjective);
        }
        Check(sawBite&&sawGust&&sawGas&&sawStamp,"missing special action");
        Check(g.Id=="09.01","exit arch");
        foreach(int chapter in new[]{9,10,11,12}){
            var menu=new GameSession(data,null);
            menu.Advance(.02f,0,"chapter"+chapter,null,0,0,false);
            Check(menu.Game.Chapter==chapter&&menu.Screen==null,"chapter menu "+chapter);
            Check(menu.Game.LockedFace==(chapter>10),"chapter form "+chapter);
        }
        for(int scene=0;scene<86&&!g.Flow.Done;scene++){
            Check(!g.Lost,"late loss");
            if(g.Id=="10.10"||g.Id=="10.16")Check(g.LockedFace,"marked");
            if(g.Id=="10.12")Check(!g.LockedFace,"brief return");
            if(!g.OnRoad){Frame();Next();continue;}
            string road=g.Id;
            if(road=="12.06"){
                var twin=g.Enemies.Single();
                var frame=SliceStage.Compose(g,false);
                Check(frame.Any(m=>m.text==$"{twin.Health} / {twin.MaxHealth}")&&
                      frame.Any(m=>m.text==$"{(int)Math.Ceiling(g.Life)} / {g.MaxLife}"),"both duel meters");
                var items=new HashSet<string>();
                string original=g.Flow.Selected;
                for(int i=0;i<7;i++){
                    Check(g.ArmedMold&&g.Input("switch"),"mold switch");
                    items.Add(g.Flow.Selected);
                    Wait(.16f);
                }
                Check(items.SetEquals(new[]{"obrez","pistol","mosin","maxim","conductor","gas","special"})&&g.Flow.Selected==original,"full mold gear");
                for(int i=0;i<7&&g.Flow.Selected!="mosin";i++){Press("switch");Wait(.16f);}
                Check(g.Flow.Selected=="mosin"&&g.Input("fire"),"duel firing");
                var shot=SliceStage.Compose(g,false);
                var arm=shot.Single(m=>m.art=="arms"&&!m.equipmentIcon);
                double angle=arm.angle*Math.PI/180,up=arm.h*(1266-arm.t)/(arm.b-arm.t);
                double tipX=arm.x+arm.w*Math.Cos(angle)-up*Math.Sin(angle);
                double tipY=arm.y+arm.w*Math.Sin(angle)+up*Math.Cos(angle);
                Check(shot.Any(m=>m.paper=="F6E7C4"&&m.h==4&&m.w>16&&Math.Abs(m.x-tipX)<1&&
                    Math.Abs(m.y-tipY)<1),"duel muzzle off print");
                Press("retry");
            }
            // The new progression earns later stat points; take them through the ordinary menu.
            if(g.Points>0&&g.CanInspect&&g.Input("stats")){
                while(g.Input("defense")){}
                while(g.Input("vitality")){}
                while(g.Input("speed")){}
                g.Input("close");
            }
            if(road=="09.04"||road=="10.08"||road=="11.06"||road=="12.06"){
                Press("fire");Frame(1);Press("retry");
                Check(g.Enemies.Length==1&&g.Enemies[0].Health==g.Enemies[0].MaxHealth&&g.Ram==0&&g.Swing==0,"boss retry");
            }
            bool backFromGate=false;
            for(int tick=0;tick<fps*(road=="09.04"?110:90)&&g.Id==road&&g.OnRoad&&!g.Lost;tick++){
                if(g.Height<0&&g.Grounded)g.Input("jump");
                if(g.Life<=g.MaxLife-SliceGame.WaterHealing&&g.Drinks>0&&g.BagAvailable&&!g.PanelOpen)g.Input("quickWater");
                if(road=="09.04"){
                    var boss=g.Enemies.Single();
                    if(g.Flow.Selected!="obrez"&&g.Flow.Selected!="maxim"&&g.CanSwitch){
                        g.Input("switch");Frame();continue;
                    }
                    if(g.Grounded&&g.Hazards.Any(h=>h.kind==SliceGame.ShawarmaWave&&h.x>g.WorldX&&h.x-g.WorldX<154))g.Input("jump");
                    if(!g.Flash)g.Input("fire");
                    int side=0;
                    if(SliceGame.ShawarmaColumnAttack(boss)&&Math.Abs(g.WorldX-boss.DropOrigin)<114)
                        side=boss.DropOrigin<g.CameraX+400?1:-1;
                    Frame(side);
                    continue;
                }
                if(g.Chapter==10&&g.CanSlide&&g.Hazards.Any(h=>h.kind==2&&Math.Abs(h.x-g.WorldX)<143&&
                    (g.WorldX-h.x)*h.dx>0&&Math.Abs(h.y-(612-g.Height-90))<100))g.Input("slide");
                if(g.MirrorThreat&&g.MirrorLead<.23f&&g.Grounded&&!g.Sliding)
                    g.Input(g.MirrorPattern==1?"slide":"jump");
                if(road=="09.02"&&g.Grounded&&g.Hazards.Any(h=>h.kind==0&&h.x>g.WorldX&&h.x-g.WorldX<145))g.Input("jump");
                if(!g.Flash&&g.Chapter==10&&g.CanHit){
                    var target=g.Nearest;
                    g.AimFire(target.World-g.CameraX,target.Foot-92*target.Scale+g.CameraLift);
                }else if(!g.Flash&&g.Enemies.Any(e=>e.Health>0&&e.World-g.WorldX<786))g.Input("fire");
                if(road=="10.02"&&g.RushActive){
                    if(g.WorldX>=g.Goal-180)backFromGate=true;
                    if(g.WorldX<=g.Goal-1500)backFromGate=false;
                    var threat=g.Nearest;
                    if(g.Grounded&&g.CanJump&&threat!=null&&Math.Abs(threat.World-g.WorldX)<110)g.Input("jump");
                    Frame(backFromGate?-1:1);
                }else Frame(1);
            }
            if(road=="09.04")Console.WriteLine($"Shawarma {fps} fps {g.ShawarmaBattleTime:F1}s hp={g.Life:F1} {g.Id}");
            Check((!g.OnRoad||g.Id!=road)&&!g.Lost,"unfinished "+road+" "+g.Flow.Selected+" "+string.Join(",",g.Enemies.Select(e=>e.Health+"@"+e.World)));
        }
        Check(g.Id=="12.08"&&g.Flow.Done&&!g.Input("next")&&g.Flow.Campaign.Blackout,"ending");
        var endFrame=SliceStage.Compose(g);
        Check(endFrame.Count==2&&endFrame[1].text.Contains("ПЛЕСЕНИ")&&endFrame.All(m=>m.action==null),"blackout");
        var finale=new GameSession(data,null);
        finale.Advance(.02f,0,"chapter12",null,0,0,false);
        Check(finale.Game.RestoreCheckpoint(g.Checkpoint())&&finale.Draw().Count==2&&finale.Music==null,"final save");
        finale.Advance(.02f,0,"next",null,0,0,false);
        Check(finale.AtEnding&&finale.Screen==null,"protect the closing title");
        for(int i=0;i<180;i++)finale.Advance(.02f,0,null,null,0,0,false);
        Check(finale.Draw().Any(mark=>mark.action=="endReport"),"show report on the closing title");
        finale.Advance(.02f,0,null,"endReport",0,0,false);
        Check(finale.Screen=="epilogue"&&finale.Game.Id=="12.08","report keeps ending progress");
        ProfileChecks.Finish(data,g);
        Check(cameraMax[1]>=5.8f*1280&&cameraMax[4]>8*1280&&cameraMax[2]>=10*1280&&cameraMax[3]>=11*1280,"short pan");
        Check(areas[5].SetEquals(new[]{"rail"})&&areas[4].SetEquals(new[]{"station","freight"})&&areas[1].SetEquals(new[]{"hall","gallery","service","colonnade"})&&
              areas[2].SetEquals(new[]{"square","gates"})&&areas[3].SetEquals(new[]{"future","tunnel"}),"missing background");
        RoundTrip();Console.WriteLine($"{fps} fps: {restored.Count} checkpoint round trips OK");
        Check(platformRoutes.Count==34&&platformRoutes.Contains("09.04")&&platforms>270,"missing route coverage");
        Check(rushes.SetEquals(new[]{"02.03","03.03","04.01","04.02","04.03","05.02","06.01","07.03","08.03","09.03","10.02"}),
              "timed rush coverage "+string.Join(",",rushes));
        if(auto)Check(new[]{"01.02","01.05","01.07","01.08","01.10","02.01","02.06","02.08",
            "03.03","03.07","03.09","03.11","03.13","04.03","04.04","04.05","04.07"}.All(spoken.Contains),"missing speech");
        Check(!spoken.Contains("02.09"),"silent Ibrahim cameo");
        Check(moving>=20&&debris>=8,"moving surfaces and props");
        Console.WriteLine($"{fps} fps: {moving} moving, {debris} breakables, {platforms} platforms ({links} links) on {platformRoutes.Count} routes, {spoken.Count} speaking scenes");
        Check(visited.Count==103,"missing scenes "+visited.Count);
        Check(distances[1]==SliceGame.HallEnd-220&&distances[4]>=8*1280&&distances[2]>=10*1280&&distances[3]>=11*1280,"short route");
        Press("restart");Check(g.WorldX==220&&g.Supply==""&&!g.Flow.FoundSecret&&g.Flow.Campaign.Items.Count==0,"reset");
        Press("chapter4");Check(g.Id=="04.01"&&g.Charge==1&&!g.Flow.Campaign.ThirstActive&&g.Flow.Campaign.Skills.Contains("turbo"),"station select");
        Press("restart");Wait(3.9f);Press("next");Frame();
        Check(g.Id=="01.02"&&g.Beat==0,"skip near timer");
        Press("chapter3");Check(g.Id=="03.01"&&g.Flow.Campaign.ThirstActive,"chapter select");
        Console.WriteLine($"{fps} fps / {supply}: {visited.Count} scenes, {art.Count} art sheets, net distance {string.Join(", ",distances.Skip(1))}");
    }
}
namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void CheckInspector(CampaignData data,int fps)
        {
            var g=Wave234Road(data,"07.06","special",Luggage+165);
            void Expect(bool condition,string context){
                if(!condition)throw new Exception($"07.06 at {fps} fps: {context}");
            }
            void Until(Func<bool> ready,string context,int seconds=4,int axis=0){
                for(int i=0;i<fps*seconds&&!g.Lost&&!ready();i++)g.Tick(1f/fps,axis);
                Expect(ready()&&!g.Lost,context);
            }
            bool Shows(string text)=>SliceStage.Compose(g,false).Any(m=>m.text==text);

            float life=g.Life;
            Until(()=>g.InspectorHeight>0,"takes flight");
            Expect(SliceStage.Compose(g,false).Any(m=>m.art=="inspector"&&m.angle!=0),"flight is drawn");
            Until(()=>g.InspectorLead>0,"lands before the first warning");
            Expect(g.InspectorHeight==0&&Shows("ПОРЫВ КОНТРОЛЁРА")&&
                Shows("БОРТПРОВОДНИЦА    9 / 9    ФАЗА 1"),"gust and HP are drawn");
            Until(()=>g.InspectorOpen,"first gust recovery");
            Expect(g.Life<life&&g.Input("fire")&&g.InspectorHP==7&&!g.InspectorOpen,
                "uncovered gust and close counter during recovery");
            Until(()=>g.InspectorOpen,"second gust recovery");
            Expect(g.Input("fire")&&g.InspectorHP==6&&g.InspectorPhase==2,"melee respects the phase boundary");
            Until(()=>g.InspectorMove==InspectorAttack.Suitcase&&g.InspectorLead>0,"suitcase warning");
            Expect(Shows("ЧЕМОДАН"),"suitcase warning is drawn");
            Until(()=>g.InspectorCase>0,"suitcase is thrown");
            life=g.Life;
            Expect(g.Input("fire")&&g.InspectorCase==0&&g.InspectorReturn>0&&g.InspectorHP==4&&g.Life==life,
                "deflect the live suitcase with a close attack");
            Expect(g.Input("retry")&&g.InspectorHP==InspectorMaxHP&&g.InspectorPhase==1&&
                !g.InspectorActive&&g.InspectorCase==0&&g.InspectorReturn==0&&!g.Stamp,
                "retry clears damage, attacks and reflected luggage");

            g=Wave234Road(data,"07.06","special",SquareBags);
            life=g.Life;
            Until(()=>g.InspectorMove==InspectorAttack.Conveyor&&g.InspectorLead>0,"conveyor warning behind the rack",30,1);
            Expect(g.Cover&&Shows("ТЕЛЕЖКА-КОНВЕЙЕР"),"conveyor and cover are drawn");
            Until(()=>g.Stamp,"walking into the rack offers a cover-only win",20,1);
            Expect(g.InspectorHP==0&&g.Life==life,"cover counters every attack without damage");
            Until(()=>g.Id=="07.07","victory opens the remaining road",10,1);
        }
    }
}
#endif
