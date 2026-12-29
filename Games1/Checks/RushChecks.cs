using Kommunisty.Games1;
using System;
using System.Linq;

internal static class RushChecks
{
    static void Check(bool test, string label){
        if(!test)throw new Exception("Tempo: "+label);
    }
    static void Ride(CampaignData data,int fps){
        var g=new SliceGame(data);
        g.Input("chapter4");g.Input("next");g.Input("next");
        void Step(int axis=0)=>g.Tick(1f/fps,axis);
        void Walk(float x){
            for(int i=0;i<fps*6&&g.WorldX<x;i++)Step(1);
            Check(g.WorldX>=x,"walk to "+x);
        }
        var deck=g.ActiveCanopies.Single(p=>p.Home==1119);
        Check(deck.Sweep>0&&g.FirstSceneryX==1440,"station fixtures");
        Check(g.CanRam&&g.Input("turbo")&&g.RoadRam&&!g.Input("turbo"),"station ram activates once");
        Check(g.Input("fire")&&g.DoubleEnabled&&g.ArmedMold,"armed ram and movement");
        var restored=new SliceGame(data);
        Check(restored.RestoreCheckpoint(g.Checkpoint())&&restored.CanRam&&!restored.Mushroom,"no spent or active ram in save");
        Walk(1630);
        Check(g.Scattered>0&&g.Defeated>=g.Scattered&&!g.Lost,"ram contact counts");
        for(int i=0;i<fps;i++)Step();
        Check(!g.Mushroom&&g.Charge<1&&!g.Input("turbo"),"ram expires before recharge");
        Check(g.Input("retry")&&g.CanRam&&g.Scattered==0,"restore station charge");
        Check(g.CanRam&&!g.Mushroom&&g.Enemies.All(e=>e.Health==e.MaxHealth),"no lingering contact damage");
        deck=g.ActiveCanopies.Single(p=>p.Home==1119);
        Walk(668);
        Check(g.Input("jump"),"jump up");
        for(int i=0;i<fps/3;i++)Step(1);
        Check(g.Input("jump"),"air jump up");
        Walk(1080);
        for(int i=0;i<fps&&!g.Grounded;i++)Step();
        Check(g.Grounded&&g.Height==deck.Height,$"trolley landing {g.WorldX} {g.Height} {deck.Center}");
        float offset=g.WorldX-deck.Center;
        Check(g.Input("bag"),"stop");
        float still=deck.Center;
        Step();Check(g.Input("close")&&deck.Center==still,"platform paused");
        var rider=g.Enemies[0]=new SliceGame.Foe((int)deck.Center,0){Rise=deck.Height,Stagger=10,Scale=.72f};
        float relative=rider.World-deck.Center;
        for(int i=0;i<fps*4;i++){
            Step();
            Check(!g.Running&&g.Grounded&&Math.Abs(g.WorldX-deck.Center-offset)<.05f,"ride without walking");
            Check(Math.Abs(rider.World-deck.Center-relative)<.05f,"enemy follows deck");
        }
        Check(g.Input("slide"),"drop from moving deck");
        for(int i=0;i<fps;i++)Step();
        Check(g.Grounded&&g.Height==0,"reached ground");
        Check(g.Input("retry")&&g.ActiveCanopies.Single(p=>p.Home==1119).Center==1119,"restore phase");
        Walk(1320);
        Check(g.BrokenScenery==0,"tutorial hydrant reserved");
        var foe=g.Enemies[0]=new SliceGame.Foe(1460,0){Health=3};
        Check(g.Input("dash"),"dash");
        for(int i=0;i<fps*.17f;i++)Step(1);
        Check(g.BrokenScenery==1&&foe.Stagger>.25f&&foe.Health==3,$"dash stun {g.BrokenScenery} {foe.Stagger} {foe.Health}");
        Check(g.Input("retry")&&g.BrokenScenery==0&&g.Chain==0&&!g.ComboBoost,"rebuild scenery");
        Console.WriteLine($"PASS {fps} fps ride, drop, dash and stun");
    }

    internal static void ScreamChecks(CampaignData data){
        foreach(int chapter in new[]{3,4,6}){
            var session=new GameSession(data);
            void Step(string key=null)=>session.Advance(.02f,0,key,null,0,0,false);
            Step("chapters");Step("chapter"+chapter);
            var game=session.Game;
            for(int i=0;i<1800&&!game.OnRoad;i++)Step(i%30==0?"next":null);
            Check(game.OnRoad,"scream scene "+chapter);
            for(int n=0;n<2;n++){
                int heard=0;
                for(int i=0;i<140;i++){
                    if(i==1||i==46||i==100){
                        foreach(var p in game.Fixtures.Where(t=>t.Kind==SliceGame.MaterialPrint.Drum).Take(2).ToArray())
                            game.SmashAt(p.World,555,20,1);
                    }
                    Step();
                    if(session.Audio?.Contains("g1_fx_wilhelm")==true)heard++;
                }
                Check(game.Crashes>=(chapter==4?1:2)&&heard==0,"no Wilhelm on scenery "+game.Id);
                var targets=game.Enemies.Where(e=>e.Health>0&&!e.NoReward).Take(2).ToArray();
                Check(targets.Length==2,"two targets "+game.Id);
                foreach(var target in targets){
                    target.Health=2;
                    game.TestHit188(target,1);
                    Step();
                    Check(session.Audio?.Contains("g1_fx_wilhelm")!=true,"no Wilhelm on wound");
                    game.TestHit188(target,10);
                    Step();
                    if(session.Audio?.Contains("g1_fx_wilhelm")==true)heard++;
                    Check(game.Defeated>0&&heard==(chapter==3?0:1),"first kill only "+game.Id+" count "+heard);
                    for(int i=0;i<30;i++){
                        Step();
                        Check(session.Audio?.Contains("g1_fx_wilhelm")!=true,"repeat after kill");
                    }
                }
                Check(game.Defeated==2,"two credited kills "+game.Id);
                Console.WriteLine($"PASS 188 Wilhelm {game.Id} attempt {n+1}: scenery 0, wounds 0, two kills {heard}");
                Step("retry");
            }
        }
    }

    static void Demolition(CampaignData data){
        var s=new GameSession(data);
        void Key(string key=null)=>s.Advance(.02f,0,key,null,0,0,false);
        Key("chapters");Key("chapter6");
        var g=s.Game;
        for(int i=0;i<8&&!g.OnRoad;i++)Key("next");
        var drum=g.Fixtures.First(p=>p.Kind==SliceGame.MaterialPrint.Drum);
        var box=g.Fixtures.First(p=>p.Kind==SliceGame.MaterialPrint.Freight);
        Check(Math.Abs(drum.World-box.World)<200,"paired cargo");
        int cash=g.Coins;
        g.SmashAt(drum.World,210,12,1);
        Check(!drum.Spent,"high miss");
        g.SmashAt(drum.World,555,12,1);
        Check(drum.Spent&&!box.Spent&&box.Delay>0,"delayed cascade");
        g.SmashAt(drum.World,555,12,1);
        int cries=0;
        for(int i=0;i<70;i++){
            Key();
            if(s.Audio?.Contains("g1_fx_wilhelm")==true)cries++;
        }
        Check(box.Spent&&g.Crashes==2&&g.Coins==cash&&cries==0,"no cry, no repeated explosion or money "+g.Crashes+"/"+cries);
        Key("retry");
        Check(g.Defeated==0&&g.Crashes==0&&g.Fixtures.All(p=>!p.Spent),"level reset");
        var e=g.Enemies[0]=new SliceGame.Foe(901,SliceGame.Foe.Spitter){
            Health=3,OrbTime=.5f,OrbX=drum.World+17,OrbY=563,OrbSpeed=-430};
        Key();
        Check(g.Crashes==1&&e.OrbTime>0&&g.Coins==cash,"enemy spore breaks scenery without absorbing attack");
        Console.WriteLine("PASS 43: directional impacts, fuse, spore, no scenery scream, reset, no extra reward");
    }
    public static void Run(CampaignData data){
        Demolition(data);
        foreach(int fps in new[]{15,30,60}){
            Ride(data,fps);
            var g=new SliceGame(data);
            void Wait(int ticks,int axis=0){for(int i=0;i<ticks;i++)g.Tick(1f/fps,axis);}
            g.Input("chapter4");g.Input("next");g.Input("next");
            Check(g.DoubleEnabled&&g.ActiveCanopies.Any(r=>r.Height>400),"top tier");
            Check(g.Input("jump"),"jump");Wait(fps/3);
            Check(g.Input("jump")&&!g.AirReady,"launch");
            Wait(fps/3);
            Check(g.CameraLift>40&&!g.Input("jump"),"no third jump");
            var list=SliceStage.Compose(g);
            Check(list.Any(m=>m.action=="retry"&&m.y==16),"stable HUD");
            Wait(fps);
            Check(g.Grounded&&g.AirReady&&g.CameraLift<1,"touchdown");
            Wait(fps*3/2,1);
            Check(g.RushActive&&g.RushAlive>0,"timed entrance");
            var left=g.RushLeft;
            Check(g.Input("bag"),"open bag");Wait(fps);
            Check(left==g.RushLeft&&g.Input("close"),"frozen timer");
            Check(g.Input("retry")&&g.WillRush&&g.RushAlive==0&&!g.RushActive,"rollback");
            // Jump on the actual station steps and verify that the pursuer follows up and down.
            var runner=g.Enemies.First(e=>e.Pursuer);
            int runnerIndex=Array.IndexOf(g.Enemies,runner);
            for(int i=0;i<g.Enemies.Length;i++)g.Enemies[i]=new SliceGame.Foe(2950,0);
            g.Enemies[runnerIndex]=runner=new SliceGame.Foe(680,0){Pursuer=true,Scale=g.FigureScale};
            Check(g.Input("jump"),"first stair");
            for(int i=0;i<fps&&g.WorldX<443;i++)Wait(1,1);
            Wait(fps);
            Check(g.Grounded&&g.Height==96,"step 1 "+g.Height);
            Wait(fps);
            Check(runner.Rise==96,"enemy climbed "+runner.Rise);
            Check(g.Input("slide"),"drop");
            Wait(2*fps);
            Check(runner.Rise==0&&g.Height==0,"pursuit descends");
            Check(g.Input("retry"),"retry stair");
            Wait(fps*3/2,1);
            bool bonus=false,leader=false,warning=false,boost=false;
            int rushKills=0;
            for(int i=0;i<fps*14&&!g.Lost;i++){
                if(g.CanHit&&!g.Flash){
                    var e=g.Nearest;
                    g.AimFire(e.World-g.CameraX,e.Foot-90*e.Scale+g.CameraLift);
                }
                g.Tick(1f/fps,0);
                Check(g.RushAlive<=g.RushCap,"reinforcements capped");
                warning|=g.CrossWarning>0;
                boost|=g.ComboBoost;
                // The eight-kill pulse is tested without incoming hits in StyleChecks.
                leader|=g.Enemies.Any(e=>e.PackLeader&&e.MaxHealth>3);
                if(g.RushResult>0){bonus=g.RushBonus>0; rushKills=g.RushKills;}
            }
            Check(!g.Lost&&!g.RushActive&&leader&&bonus&&rushKills>=g.RushQuota,"wave payout "+rushKills);
            Check(warning&&g.Formations==2&&boost,"pincer and combo "+g.Formations+" boost="+boost+" kills="+rushKills+" HP="+g.Life);
            Console.WriteLine($"PASS {fps} fps, rush kills {rushKills}, life {g.Life:F0}");
        }
        var defendedMs=new int[6];
        foreach(int difficulty in new[]{0,1,2}){
            var s=new GameSession(data);
            void K(string key)=>s.Advance(.02f,0,key,null,0,0,false);
            K("settings");
            for(int i=0;i<3&&s.Difficulty!=difficulty;i++)K("difficulty");
            Check(s.Difficulty==difficulty,"difficulty");
            K("close");K("bill");K("marathon");
            for(int ix=1;ix<=5;ix++){
                K("fight");
                var g=s.Game;
                DuelChecks.Play(s,ix,30);
                if(difficulty==1)defendedMs[ix]=s.RoundMs;
                Console.WriteLine($"Mode {difficulty}, bout {ix}, ms {s.RoundMs}, life {g.Life:F0}");
                Check(s.Screen=="score"&&s.RoundWon,"bout "+ix);
                if(ix<5)K("following");
            }
        }
        foreach(int fps in new[]{15,60}){
            var session=new GameSession(data);
            void Key(string k)=>session.Advance(.02f,0,k,null,0,0,false);
            Key("bill");Key("marathon");
            for(int i=1;i<=5;i++){
                Key("fight");
                DuelChecks.Play(session,i,fps);
                Check(session.Screen=="score"&&session.RoundWon,"normal "+fps+" bout "+i);
                if(i<5)Key("following");
            }
        }
        for(int i=1;i<=5;i++){
            var session=new GameSession(data);
            foreach(string k in new[]{"bill","bout"+i,"fight"})session.Advance(.02f,0,k,null,0,0,false);
            DuelChecks.Play(session,i,30,false);
            if(i==3||i==4)Check(!session.RoundWon||defendedMs[i]<session.RoundMs,"dodging faster than standing still in bout "+i);
            Console.WriteLine($"Old inputs, bout {i}, ms {session.RoundMs}, won {session.RoundWon}, life {session.Game.Life:F0}");
        }
    }
}

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal void TestHit188(Foe foe,int damage)=>Damage(foe,damage,true);
    }
}
