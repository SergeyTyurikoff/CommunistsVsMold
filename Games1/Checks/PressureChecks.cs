#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        void BoostForCheck(){
            // Offensive stack from the shop, the capitalist path and weapon mastery.
            Coins=90;Upgrades|=PowerPrint;
            run.talents=(1<<3)|(1<<5);run.branch=2;
            run.masters|=MasterBit;
            if(PowerBonus!=3||Chapter!=11&&!Mastered)throw new Exception("incomplete loadout");
        }
        static void HazardChecks(CampaignData data,int fps){
            var g=new SliceGame(data);
            g.Input("chapter4");g.Input("next");g.Input("next");
            g.WorldX=g.goal;g.Arrive();
            while(!g.OnRoad&&g.Id=="04.02")g.Input("next");
            var deck=g.ActiveCanopies.Single(p=>p.LiftRange>0);
            g.WorldX=deck.Center;g.Height=deck.Height;
            var arc=new Foe((int)g.WorldX+466,Foe.Spitter){Active=true,Lob=true,Windup=.72f,MarkX=g.WorldX,MarkY=511-g.Height};
            var slam=new Foe((int)g.WorldX+340,Foe.Brute){Active=true,Breaker=true,WindingWave=true,Windup=.65f,Direction=-1};
            g.Enemies=new[]{arc,slam};
            float mark=arc.MarkY;
            g.CameraLift=90;
            for(int i=0;i<fps*.36f;i++){
                var frame=SliceStage.Compose(g);
                bool target=frame.Any(m=>m.polygon!=null&&m.w==30&&m.h==30&&Math.Abs(m.x+15-g.X)<1&&
                    Math.Abs(m.y+15-Math.Min(mark+g.CameraLift,551))<1);
                if(frame.Any(m=>m.text=="!"&&Math.Abs(m.x+12-g.X)<24&&Math.Abs(m.y+12-(mark+g.CameraLift))<25))
                    throw new Exception("old spore alert masks the diamond");
                if(!target||!frame.Any(m=>m.w==40&&m.h==12&&Math.Abs(m.y-584)<1))
                    throw new Exception($"layered warning {fps} fps target={target} lift={g.CameraLift}");
                if(i==1&&!g.Input("slide"))throw new Exception("drop from lift");
                g.Tick(1f/fps,0);
            }
            if(arc.MarkY!=mark||g.Height>=deck.Height)throw new Exception("locked point");
            for(int i=0;i<fps*.45f;i++)g.Tick(1f/fps,0);
            if(slam.WaveLeft<=0||arc.Gravity<=0)throw new Exception("both threats must launch");
            g.CameraLift=95;slam.Health=0;
            if(!SliceStage.Compose(g).Any(m=>m.polygon!=null&&m.w==40&&m.h==30&&Math.Abs(m.y-571)<1))
                throw new Exception("wave hidden after source death");
        }
        static void CheckRewards(CampaignData data){
            var g=new SliceGame(data);
            g.Input("chapter4");g.Input("next");g.Input("next");
            var mix=new Soundscape();
            mix.Sample(g);
            g.Tick(.05f,0);g.Coins+=3;g.Defeated++;
            if(mix.Sample(g)?.Contains("g1_coin")==true)throw new Exception("kill played pickup");
            g.Tick(.05f,0);g.Coins++;
            if(mix.Sample(g)?.Contains("g1_coin")!=true)throw new Exception("missing pickup");
            g.Tick(.06f,0);g.Coins++;
            if(mix.Sample(g)?.Contains("g1_coin")==true)throw new Exception("duplicate pickup");
            g.Input("retry");
            if(mix.Sample(g)?.Contains("g1_coin")==true)throw new Exception("retry played pickup");
        }
        internal static void PressureChecks(CampaignData data){
            CheckRewards(data);
            foreach(int fps in new[]{15,30,60})HazardChecks(data,fps);
            Console.WriteLine("PASS 68+70: lift, simultaneous lob/wave, surviving crest and reward mix");
            for(int mode=0;mode<3;mode++)
            for(int ix=1;ix<=5;ix++){
                var s=new GameSession(data);
                void K(string key)=>s.Advance(.02f,0,key,null,0,0,false);
                K("settings");
                for(int n=0;n<3&&s.Difficulty!=mode;n++)K("difficulty");
                K("close");K("bill");K("bout"+ix);K("fight");
                var g=s.Game;
                g.BoostForCheck();
                int seen=0,attacks=0;
                for(int i=0;i<60*40&&s.Screen==null;i++){
                    var foe=ix>=3?g.Enemies[0]:null;
                    int locked=foe?.LockedPhase??0, volley=foe?.Volley??0;
                    seen|=1<<g.RivalPhase;
                    string dodge=null;
                    if(g.Grounded){
                        if(ix==1&&DuelChecks.Oil(g)||ix==2&&(g.CycleTime>2.96f&&g.CycleTime<3.12f||g.CycleTime>1.3f&&g.CycleTime<1.46f)||
                           ix==3&&g.Hazards.Any(p=>p.dx<0&&p.x>=g.WorldX&&p.x-g.WorldX<152)||
                           ix==5&&g.Hazards.Any(p=>p.kind==CartSkid&&p.x>=g.WorldX&&p.x-g.WorldX<180))dodge="jump";
                        if(ix==4&&DuelChecks.Seeds(g))dodge="slide";
                    }
                    g.Streaming=true;
                    bool ram=ix==1&&g.Shield;
                    s.Advance(1f/60,ix==1?1:0,ram?"turbo":dodge,ram?null:ix==2?"aim":"fire",
                        ix==2?g.EngineWorld-g.CameraX:0,542,ix==2,true);
                    if(foe!=null&&foe.Volley>volley)attacks|=1<<locked;
                }
                if(!s.RoundWon||(seen&14)!=14||s.RoundMs<5500||s.RoundMs>34000||ix>=3&&(attacks&14)!=14)
                    throw new Exception($"upgraded boss {ix} mode={mode} ms={s.RoundMs} phases={seen} attacks={attacks}");
                Console.WriteLine($"upgraded mode={mode} boss={ix} ms={s.RoundMs} phases={seen&14} attacks={attacks} win={s.RoundWon}");
            }
            foreach(string gun in new[]{"maxim","pistol"}){
                var idle=new SliceGame(data);
                idle.Flow.RestoreCheckpoint("12.06",gun,false,false);
                idle.ResetStage();idle.WorldX=LastStart("12.06");idle.StartRoad();idle.BoostForCheck();
                idle.Streaming=true;
                var foe=idle.Enemies.Single();
                for(int i=0;i<60*20&&foe.Health>0&&!idle.Lost;i++)idle.Tick(1/60f,0,true,false);
                if(!idle.Lost||foe.Health<=0)throw new Exception("passive fire bypassed duel "+gun);
                Console.WriteLine($"passive {gun} lost={idle.Lost} hp={foe.Health}");
            }
            foreach(int mode in new[]{0,1,2})
            foreach(string item in MasterIds){
                var g=new SliceGame(data){Difficulty=mode};
                if(!g.Flow.RestoreCheckpoint("12.06",item,false,false))throw new Exception(item);
                g.ResetStage();g.WorldX=LastStart("12.06");g.StartRoad();g.BoostForCheck();
                var boss=g.Enemies.Single();
                g.Streaming=true;
                int patterns=0;
                for(int i=0;i<60*42&&boss.Health>0&&!g.Lost;i++){
                    if(g.MirrorThreat){
                        patterns|=1<<g.MirrorPattern;
                        if(g.MirrorLead<.24f&&g.Grounded&&!g.Sliding)
                            g.Input(g.MirrorPattern==1?"slide":"jump");
                    }
                    g.Tick(1/60f,1,true,false);
                }
                if(g.Lost||boss.Health!=0||patterns!=3||g.MirrorStrikes<2)
                    throw new Exception($"mirror {mode} {item} patterns={patterns} hp={boss.Health}");
                Console.WriteLine($"mirror mode={mode} {item} t={g.Time:F1} strikes={g.MirrorStrikes} patterns={patterns} hp={boss.Health}");
            }
        }
    }
}
#endif
