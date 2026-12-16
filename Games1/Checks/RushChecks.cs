using Kommunisty.Games1;
using System;
using System.Linq;

internal static class RushChecks
{
    static void Check(bool test, string label){
        if(!test)throw new Exception("Tempo: "+label);
    }
    public static void Run(CampaignData data){
        foreach(int fps in new[]{15,30,60}){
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
            bool bonus=false,leader=false;
            int rushKills=0;
            for(int i=0;i<fps*14&&!g.Lost;i++){
                if(g.CanHit&&!g.Flash){
                    var e=g.Nearest;
                    g.AimFire(e.World-g.CameraX,e.Foot-90*e.Scale+g.CameraLift);
                }
                g.Tick(1f/fps,0);
                leader|=g.Enemies.Any(e=>e.PackLeader&&e.MaxHealth>3);
                if(g.RushResult>0){bonus=g.RushBonus>0; rushKills=g.RushKills;}
            }
            Check(!g.Lost&&!g.RushActive&&leader&&bonus&&rushKills>=g.RushQuota,"wave payout "+rushKills);
            Console.WriteLine($"PASS {fps} fps, rush kills {rushKills}, life {g.Life:F0}");
        }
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
                for(int i=0;i<1200&&s.Screen==null;i++){
                    if(ix==2)s.Advance(1f/30,0,null,"aim",g.EngineWorld-g.CameraX,542,true);
                    else s.Advance(1f/30,ix==1?1:0,ix==1&&g.Shield?"turbo":"fire",null,0,0,false);
                }
                Console.WriteLine($"Mode {difficulty}, bout {ix}, ms {s.RoundMs}, life {g.Life:F0}");
                Check(s.Screen=="score"&&s.RoundWon,"bout "+ix);
                if(ix<5)K("following");
            }
        }
    }
}
