#if LONG_LEVELS
using System;
using System.Linq;
using System.Collections.Generic;
using Kommunisty.Games1;

internal static class RouteChecks
{
    internal static void Run(CampaignData data)
    {
        foreach (var run in new[] { (30,"drink"), (60,"medkit"), (15,"ammo") })
            Play(data, run.Item1, run.Item2);
    }

    static void Play(CampaignData data, int fps, string supply)
    {
        var g = new SliceGame(data);
        var visited = new HashSet<string>();
        var art = new HashSet<string>();
        var distances = new float[5];
        var cameraMax = new float[5];
        var areas = Enumerable.Range(0,5).Select(_=>new HashSet<string>()).ToArray();
        void Check(bool ok,string msg) {
            if(!ok) throw new Exception($"{msg}: {g.Id} beat={g.Beat} x={g.WorldX} y={g.Height} {g.Flow.Pending} life={g.Life} t={g.Time}");
        }
        void Frame(int axis=0){
            int chapter=g.Chapter;
            float x=g.WorldX;
            bool walking=g.OnRoad, arena=g.Arena;
            g.Tick(1f/fps,axis);
            if(chapter==g.Chapter&&!arena){
                float delta=g.WorldX-x;
                Check(Math.Abs(delta)<=761f/fps,"teleport");
                if(!walking)Check(delta==0,"dialogue drift");
                distances[chapter]+=delta;
            }
            visited.Add(g.Id);
            Check(g.X>=90&&g.X<=1135,"player offscreen");
            cameraMax[g.Chapter]=Math.Max(cameraMax[g.Chapter],g.CameraX);
            foreach(var m in SliceStage.Compose(g)){
                if(g.OnRoad&&m.art!=null&&m.w>=1280&&m.x<=640&&m.x+m.w>=640)
                    areas[g.Chapter].Add(m.art);
                Check(float.IsFinite(m.x+m.y+m.w+m.h)&&m.w>=0&&m.h>0,"layout");
                if(m.art!=null)art.Add(m.art);
            }
        }
        void Wait(float seconds) {for(int i=0;i<fps*seconds;i++)Frame();}
        void Press(string k){Check(g.Input(k),"rejected "+k);visited.Add(g.Id);}
        void CheckMold(bool air) {
            var body=SliceStage.Compose(g).Single(m=>m.art=="moldlenin"&&m.h>100);
            Check(body.l==(air?1232:149)&&body.r<=2172&&body.b<=724,"mold atlas cell");
            Check(body.flip==(g.Facing<0)&&Math.Abs(body.y+body.h+g.Height-612)<.1f,"mold anchor");
        }
        bool auto=fps==30;
        void Next(){
            if(!auto){Press("next");return;}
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
                if(g.CanHit&&!g.Flash){
                    var e=g.Nearest;
                    int hp=e.Health;
                    var aim=e.World-g.CameraX;
                    Check(g.AimFire(aim,513),"mouse shot");
                    Check(g.HitTarget&&e.Health==hp-1,"individual health");
                    Check(!g.Input("slide")&&!g.Input("jump"),"attack lock");
                }
                Frame(axis);
            }
            Check(g.Id!=id&&!g.Lost,"route failed");
        }
        Press("chapter2");Until("02.02");
        var cash=g.Coins;
        Press("store");Press("buyWater");
        float frozen=g.Life;
        Wait(2);Check(g.Life==frozen&&g.Drinks==1&&g.Coins==cash-8&&!g.Input("buyMedkit"),"shop funds and pause");
        Check(!g.AimFire(880,445)&&!g.Input("jump"),"modal input");
        Press("bag");Press("useWater");
        Check(!g.PanelOpen&&g.Life>frozen&&g.Drinks==0&&!g.Input("useWater"),"one dose");
        Press("retry");Check(g.Coins==cash&&g.Drinks==0,"inventory rollback");
        while(g.WorldX<2420&&g.Training&&!g.Lost)Frame(1);
        Check(g.Water.Count(p=>p==0)==2&&g.Life>90,"two extra cups");
        Press("jump");
        for(int i=0;i<fps&&g.WorldX<2670;i++)Frame(1);
        Check(g.Grounded&&g.Height>90&&g.Coins==cash+3,"upper route");
        Press("jump");Wait(1);Check(g.Grounded&&g.Height>90&&g.Coins==cash+3,"no duplicate reward");
        while(g.WorldX<3050&&g.Training&&!g.Lost)Frame(1);
        Check(g.Grounded&&g.Height==0,"walk off canopy");
        Press("retry");
        for(int i=0;i<fps*11&&g.Training;i++)Frame(1);
        Check(g.Id=="02.03"&&g.WorldX==SliceGame.Kettle&&g.Defeated==0&&g.Enemies.Length>3&&g.Coins==cash,"optional tutorial");
        var first=g.Nearest;
        Check(g.AimFire(g.X+80,95)&&!g.HitTarget&&g.ImpactY<g.ShotY,"angled miss");
        Wait(.3f);
        Check(g.AimFire(first.World-g.CameraX,515)&&first.Health>0&&first.Health<first.MaxHealth,"first hit");
        Wait(.3f);
        Check(g.AimFire(first.World-g.CameraX,515)&&first.Health==0&&g.Coins==cash+2,"reward");
        Press("retry");Check(g.Coins==cash&&g.Nearest.Health==2,"no farming");
        Press("restart");
        Frame();Until("01.03");Wait(7);Check(!g.Input("next"),"decision");Press("sleep");Frame();
        Check(g.Flow.Done,"sleep");Press("restart");Until("01.03");Press("wake");
        Until("01.05");Next();Next();Next();Walk();
        Next();Next();Next();Walk();
        Until("01.08");Next();Walk();
        Until("02.02");Wait(101);Check(g.Lost&&!g.ContactLoss,"thirst");Press("retry");
        Walk();Wait(22);Check(g.Lost&&g.ContactLoss,"contact");Press("retry");Walk();
        Until("02.08");Next();Walk();
        if(supply!="ammo")Press("secret");
        Next();Check(g.Id=="03.01"&&g.Flow.FoundSecret==(supply!="ammo"),"chapter link");
        Next();Walk();Until("03.03");Next();Walk();
        Check(!g.Input("next"),"target gate");
        Press("switch");Wait(.2f);Check(!g.Input("fire")&&!g.OnRoad,"equipment gate");
        Press("switch");Wait(.2f);Press("switch");Wait(.2f);Press("fire");Wait(.4f);Walk();
        var life=g.Life;Wait(3);Check(g.Life==life&&!g.Input("next"),"safe shop");
        Press(supply);Check(!g.Input(supply)&&g.Supply==supply,"one choice");
        Check(supply=="ammo"?g.Ammo==6:g.Life==Math.Min(100,life+(supply=="drink"?16:32)),"supply effect");
        Until("03.07");Next();Walk();
        life=g.Life;Wait(4);Check(!g.Flow.Campaign.ThirstActive&&life==g.Life,"cure");
        Until("03.10");Check(!g.Input("next"),"turbo gate");Wait(6);Press("turbo");Wait(.9f);
        Check(g.Mushroom&&life==g.Life,"read while transformed");CheckMold(false);Next();
        Press("jump");Frame(-1);CheckMold(true);
        Wait(6.5f);Check(g.TimedOut&&g.Lost,"timeout");Press("retry");Walk();
        Check(!g.Mushroom&&g.Height==0&&g.Scattered==3&&g.Life<life,"landing");
        Next();Walk();Next();
        Check(g.Id=="04.01"&&!g.Flow.Campaign.ThirstActive&&g.Supply==supply,"station entry");
        Next();Next();
        foreach(string item in new[]{"mosin","obrez","pistol"}){
            Check(g.Flow.Selected==item,"station item");
            foreach(int dir in new[]{-1,1}){
                Frame(dir);Press("fire");Frame(-dir);
                Check(g.Flash&&g.ShotDir==dir&&g.Facing==dir&&g.ShotLeft>0,"stable shot");
                Check(SliceStage.Compose(g).Any(m=>m.art=="stationfx"&&m.h>50),"visible flash");
                Wait(.3f);
            }
            Press("switch");Wait(.2f);
        }
        Walk();Next();Next();Walk();Next();Walk();
        Until("04.06");
        Check(!g.Input("next")&&!g.Input("turbo")&&!g.Flow.Campaign.Items.Contains("tablet"),"battle gate");
        int ammo=g.Ammo;
        Press("fire");Wait(16);
        Check(g.Lost&&g.Boss>0,"oil death");
        Press("retry");Check(!g.Lost&&g.Boss==12&&g.Ammo==ammo&&g.SlickTime.All(t=>t==0),"battle reset");
        Frame(-1);Press("fire");Wait(.65f);Check(g.Boss==12,"shot away");
        Frame(1);
        for(int i=0;i<8&&!g.Shield;i++){
            Press("fire");for(int k=0;k<fps*.61f;k++)Frame(1);
            if(i==2){Press("jump");Wait(.86f);}
        }
        Check(g.Shield&&!g.Lost&&g.Ammo==(ammo==0?0:2),"last phase");
        float beforeTurbo=g.Life;
        Press("turbo");Check(!g.Input("fire")&&g.Mushroom,"turbo");CheckMold(false);
        Wait(.1f);Check(g.Arena&&g.Life<beforeTurbo,"must dash, turbo costs life");
        if(supply=="ammo"){
            Wait(2.42f);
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
        Next();Next();Next();Check(g.Flow.Done&&!g.Input("next"),"end");
        Check(cameraMax[1]>=5.8f*1280&&cameraMax[4]>8*1280&&cameraMax[2]>=10*1280&&cameraMax[3]>=11*1280,"short pan");
        Check(areas[4].SetEquals(new[]{"station","freight"})&&areas[1].SetEquals(new[]{"hall","gallery","service","colonnade"})&&
              areas[2].SetEquals(new[]{"square","gates"})&&areas[3].SetEquals(new[]{"future","tunnel"}),"missing background");
        Check(visited.Count==41,"missing scenes "+visited.Count);
        Check(distances[1]==6*1280&&distances[4]>=8*1280&&distances[2]>=10*1280&&distances[3]>=11*1280,"short route");
        Press("restart");Check(g.WorldX==220&&g.Supply==""&&!g.Flow.FoundSecret&&g.Flow.Campaign.Items.Count==0,"reset");
        Press("chapter4");Check(g.Id=="04.01"&&g.Charge==1&&!g.Flow.Campaign.ThirstActive&&g.Flow.Campaign.Skills.Contains("turbo"),"station select");
        Press("restart");Wait(3.9f);Press("next");Frame();
        Check(g.Id=="01.02"&&g.Beat==0,"skip near timer");
        Press("chapter3");Check(g.Id=="03.01"&&g.Flow.Campaign.ThirstActive,"chapter select");
        Console.WriteLine($"{fps} fps / {supply}: {visited.Count} scenes, {art.Count} art sheets, net distance {string.Join(", ",distances.Skip(1))}");
    }
}
#endif
