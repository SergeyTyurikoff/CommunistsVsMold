using System;
using System.Linq;
using Kommunisty.Games1;

internal static class DuelChecks
{
    internal static bool Oil(SliceGame g)=>g.Grounded&&g.OilFlight>0&&g.OilFlight<.32f;
    internal static bool Seeds(SliceGame g)=>g.Grounded&&!g.Sliding&&g.Hazards.Any(p=>p.dx<0&&p.x>=g.WorldX&&p.x-g.WorldX<116);
    internal static void Play(GameSession s,int ix,int fps,bool defend=true){
        var g=s.Game;
        int phases=0, stop=-1;
        string cues="";
        for(int i=0;i<fps*42&&s.Screen==null;i++){
            if(i%fps==0)s.Draw();
            string move=null;
            if(defend&&g.Grounded){
                if(ix==1&&Oil(g))move="jump";
                if(ix==2&&(g.CycleTime>2.96f&&g.CycleTime<3.12f||g.CycleTime>1.3f&&g.CycleTime<1.46f))move="jump";
                if(ix==3&&g.Hazards.Any(p=>p.dx<0&&p.x>=g.WorldX&&p.x-g.WorldX<152))move="jump";
                if(ix==4&&Seeds(g))move="slide";
                if(ix==5&&g.Hazards.Any(p=>p.kind==SliceGame.CartSkid&&p.x>=g.WorldX&&p.x-g.WorldX<180))move="jump";
            }
            if(ix==2)s.Advance(1f/fps,0,move,"aim",g.EngineWorld-g.CameraX,542,true);
            else s.Advance(1f/fps,ix==1?1:0,move??(ix==1&&g.Shield?"turbo":"fire"),null,0,0,false);
            if((ix==3||ix==4)&&g.Enemies[0].Health>0&&g.Enemies[0].World-g.WorldX<SliceGame.BossGap(g.Enemies[0])-.05f)
                throw new Exception("overlapping silhouettes "+ix);
            phases|=1<<g.RivalPhase;
            if(s.Audio!=null)cues+=","+s.Audio;
            if(g.Closing>0&&stop<0)stop=s.RoundMs;
        }
        if(!defend)return;
        string report=$"mode {s.Difficulty} bout {ix} frames {fps} phases {phases} replies {g.CounterHits} ms {s.RoundMs} life {g.Life:F0} style {g.StyleRank}/{g.StylePoints} peak {g.LongestChain} star {g.StarTaken}";
        Console.WriteLine(report);
        if(g.LongestChain<2||g.StylePoints<1||g.StylePoints>100||g.StyleCoins!=0||g.RelicMask!=0||
           g.RiskReplies>6||!s.Draw().Any(m=>m.text=="РАНГ  "+g.StyleRank)||
           (phases&14)!=14||stop!=s.RoundMs||s.RoundMs<9500||s.RoundMs>(s.Drill?46000:34000)||
           g.CounterHits==0||!cues.Contains("g1_reply")||!cues.Contains("g1_caution")||!cues.Contains("g1_fanfare")||!cues.Contains("g1_turn")||!cues.Contains("g1_coda"))
            throw new Exception(report+" stop "+stop+" cues "+string.Join(",",cues.Split(',').Distinct()));
    }
}
