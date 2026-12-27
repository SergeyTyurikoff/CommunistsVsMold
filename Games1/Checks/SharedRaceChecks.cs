#if LONG_LEVELS
using System;
using System.Linq;
using Kommunisty.Games1;

internal static class SharedRaceChecks
{
    static void Check(bool ok,string msg){if(!ok)throw new Exception("Shared race: "+msg);}
    internal static void Run(CampaignData data){
        string flag=SharedRaceWorld.Flag;
        Check(SharedRaceWorld.TryLaunch(new[]{"Games1.exe"},false,false,out var ordinary)&&!ordinary,"normal launch unchanged");
        Check(SharedRaceWorld.TryLaunch(new[]{"Games1.exe",flag},false,false,out var start)&&start,"explicit new flag");
        foreach(var args in new[]{new[]{"Games1.exe",flag,flag},new[]{"Games1.exe",flag+"=1"},new[]{"Games1.exe","-"+flag},
            new[]{"Games1.exe",flag,"-games1-check"},new[]{"Games1.exe",flag,"--GAMES1-CHECK=bad"}})
            Check(!SharedRaceWorld.TryLaunch(args,false,false,out _),"bad flags fail closed");
        Check(!SharedRaceWorld.TryLaunch(new[]{"Games1.exe",flag},true,false,out _)&&
            !SharedRaceWorld.TryLaunch(new[]{"Games1.exe",flag},false,true,out _),"profile/split conflict");
        var s=GameSession.StartSharedRace(data);var w=s.SharedRace;
        Check(s.Game==null&&s.TakeSave()==null&&!s.Saved&&w.Left.Id!=w.Right.Id,"one session, no solo world or save");
        Check(w.Enemies.Count==21&&w.Enemies.All(e=>e.Body.Health>e.BaseHp&&e.Contact>e.BaseContact),"real raised enemy HP and contact");
        float l=w.Left.World,r=w.Right.World;w.Step(.1f,new SharedRaceInput{Axis=-1,Jump=true},new SharedRaceInput{Axis=1});
        Check(w.Left.World<l&&w.Right.World>r&&w.Left.Height>0&&w.Right.Height==0,"separate movement and jump");
        float clock=w.Elapsed;w.Paused=true;w.Step(.25f,new SharedRaceInput{Axis=1},default);
        Check(w.Elapsed==clock,"shared clock paused");w.Paused=false;
        var leash=new SharedRaceWorld();
        foreach(var e in leash.Enemies)e.Body.Health=0;
        float stationary=leash.Left.World;
        for(int i=0;i<30;i++)leash.Step(.25f,default,new SharedRaceInput{Axis=1,Run=true});
        Check(Math.Abs(leash.Left.World-stationary)<.01f&&Math.Abs(leash.Right.World-leash.Left.World)<=SharedRaceWorld.Leash+.01f,"leash prevents leaving partner, no dragging");
        Check(leash.Camera>=0&&leash.Camera<=SharedRaceWorld.Length+SharedRaceWorld.FinishMargin-1280,"common camera bound");

        var joint=new SharedRaceWorld();var foe=joint.Enemies[0].Body;
        joint.Left.World=400;joint.Right.World=440;foe.World=600;foe.Active=true;foe.Health=3;
        var hit=new SharedRaceInput{Strike=true};
        joint.Step(.04f,hit,hit);
        Check(foe.Health==0&&joint.Defeated==1&&joint.Left.Damage+joint.Right.Damage==3&&
            joint.Left.JointKills==1&&joint.Right.JointKills==1&&joint.Left.Kills==0&&joint.Right.Kills==0,
            "single enemy death, actual health damage allocated, simultaneous shared credit");
        joint.Step(.04f,hit,hit);
        Check(joint.Defeated==1,"dead target never credited twice");

        var single=new SharedRaceWorld();foe=single.Enemies[0].Body;
        single.Left.World=430;single.Right.World=100;foe.World=600;foe.Active=true;foe.Health=1;
        single.Step(.04f,hit,default);
        Check(single.Left.Damage==1&&single.Left.Kills==1&&single.Right.Damage==0&&single.Right.Kills==0&&single.Leader==-1,"actual attacker gets points");

        var hurt=new SharedRaceWorld();var enemy=hurt.Enemies[0];
        enemy.Body.World=hurt.Left.World+35;enemy.Body.Active=true;enemy.Body.Windup=.001f;
        hurt.Step(.02f,default,default);
        Check(hurt.Left.Life==100-enemy.Contact&&hurt.Right.Life==100,"contact uses increased damage and nearest target only");
        hurt.Left.Hit=0;hurt.Left.Life=1;enemy.Guard=0;enemy.Body.Windup=.001f;
        hurt.Step(.02f,default,default);
        Check(!hurt.Left.Alive&&hurt.Left.Deaths==1&&hurt.Right.Alive&&hurt.Right.Deaths==0,"independent death");
        for(int i=0;i<12;i++)hurt.Step(.25f,default,default);
        Check(hurt.Left.Alive&&hurt.Left.Deaths==1,"individual respawn");

        var finish=new SharedRaceWorld();
        foreach(var e in finish.Enemies)e.Body.Health=0;
        finish.Step(.1f,default,default);
        Check(finish.Wave==4,"gates clear only after enemies removed");
        finish.Left.World=SharedRaceWorld.Length;finish.Right.World=SharedRaceWorld.Length-200;
        finish.Step(.02f,default,default);
        Check(finish.Left.FinishedAt.HasValue&&!finish.Right.FinishedAt.HasValue&&finish.Left.FinishBonus==100&&!finish.Ended,"first finish still waits for partner");
        finish.Right.World=SharedRaceWorld.Length;finish.Step(.02f,default,default);
        Check(finish.Ended&&finish.Right.FinishBonus==0&&finish.Leader==-1,"winner and final report");
        var marks=SliceStage.SharedRaceFrame(finish);
        Check(marks.Count(m=>m.artTint!=null)==2&&marks.Any(m=>m.text!=null&&m.text.StartsWith("ИТОГ:"))&&
            marks.All(m=>m.w>=0&&m.h>0&&float.IsFinite(m.x+m.y+m.w+m.h)),"two hero marks and final banner, finite geometry");
        var timed=new SharedRaceWorld();
        for(int i=0;i<1100&&!timed.Ended;i++)timed.Step(.25f,default,default);
        Check(timed.Ended&&timed.Elapsed==SharedRaceWorld.Limit,"time limit terminates even without clear");
        Check(s.TakeSave()==null&&!s.Saved,"no save at end");
        Console.WriteLine("PASS shared wagon: independent controls, one roster, actual damage, contact, difficulty, camera/tether, gates, finish/timeout, no save");
    }
}
#endif
