#if LONG_LEVELS
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Kommunisty.Games1;

namespace Kommunisty.Games1
{
    // Test assembly only. Keep the two sources of procedural variation identical across samples.
    public sealed partial class SliceGame
    {
        internal static void PracticeChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("Practice "+part);}
            var s=new GameSession(data);
            void K(string key=null,int dir=0,string tap=null)=>s.Advance(.01f,dir,key,tap,0,0,false);
            K("chapters");K("chapter2");var g=s.Game;
            for(int i=0;i<8&&!g.Training;i++)K("next");
            Expect(g.Training&&g.OnRoad,"entry");
            K("turbo",0,"jump");
            Expect(g.LessonMask==2&&g.Flow.Pending=="move","mouse jump despite unavailable key");
            for(int i=0;i<130&&!(g.Height<30&&g.velocity<0);i++)K();
            Expect(g.velocity<0&&g.Height>0,"descent");
            K("jump");for(int i=0;i<10;i++)K();
            Expect(g.velocity>0&&g.Height>0,"buffered press");
            for(int i=0;i<120;i++)K(null,1);
            Expect(g.Grounded&&g.LessonStep==2&&g.LessonMask==3,"prior jump counted");
            K("slide");for(int i=0;i<50;i++)K();
            K("dash");Expect(g.LessonMask==15&&g.LessonStep==4,"all marks");
            K("pause");string clock=s.PlayingTime;
            for(int i=0;i<50;i++)K();
            Expect(s.PlayingTime==clock,"pause clock");K("resume");K("retry");
            Expect(g.LessonMask==0&&g.LessonStep==0,"lesson reset");
            for(int mode=0;mode<=2;mode++){
                g=new SliceGame(data){Difficulty=mode};g.Input("chapter2");
                for(int i=0;i<8&&!g.Training;i++)g.Input("next");
                g.checkpointLife=g.Life=35;
                for(int i=0;i<3;i++)g.Input("retry");
                Expect(g.Life==35,"manual repeat");
                for(int i=0;i<2;i++){g.Life=0;g.Input("retry");}
                Expect(g.Life==(mode==0?80:mode==1?60:35),"floor by difficulty");
            }
            var st=new GameSession(data);
            st.Advance(0,0,"chapter9",null,0,0,false);
            Expect(st.Game.Flow.Campaign.JumpToScene("09.04"),"cameo");
            var cues=new HashSet<string>();
            for(int i=0;i<90;i++){
                st.Advance(1f/10,0,null,null,0,0,false);
                if(st.Audio!=null)foreach(var name in st.Audio.Split(','))cues.Add(name);
                if(st.Game.Id=="09.04")Expect(st.Music=="g1_rock","music");
                else Expect(st.Music==null,"cut");
            }
            Expect(cues.Contains("g1_plate_hit")&&cues.Contains("g1_crunch")&&cues.Contains("g1_stamp"),"foley");
            Console.WriteLine("PASS 25-30: tutorial, jump buffer, timer, three retry floors and cameo cue sequence");
        }

        internal void PaceSeed(bool reset){
            if(reset)rushAttempts=251;
            if(Training)run.seed=251;
        }
    }

    internal static class PaceChecks
    {
        sealed class Split
        {
            internal int road,dialogue,retries,gains;
            internal float low=100;
        }

        internal static void Run(CampaignData data,int fps,int difficulty,string supply){
            var session=new GameSession(data);
            void Step(string key)=>session.Advance(0,0,key,null,0,0,false);
            if(fps<15||fps>240||difficulty<0||difficulty>2||
                (supply!="ammo"&&supply!="drink"&&supply!="medkit"))throw new ArgumentException("fps 15..240, difficulty 0..2, drink|medkit|ammo");
            if(difficulty!=1){
                Step("settings");while(session.Difficulty!=difficulty)Step("difficulty");
                Step("close");
            }
            Step("new");
            var g=session.Game;
            g.PaceSeed(true);
            var splits=Enumerable.Range(0,12).Select(_=>new Split()).ToArray();
            var visited=new HashSet<string>();
            int ticks=0,local=0;
            string segment=null;
            while(!g.Flow.Done&&ticks<fps*1800){
                string id=g.Id;
                visited.Add(id);
                var row=splits[g.Chapter-1];
                bool field=g.Active;
                if(id!=segment){local=0;segment=id;}
                if(local>fps*95||g.Attempt>4||session.Screen!=null)
                    throw new Exception($"Stalled in {id} x={g.WorldX} hp={g.Life} road={g.OnRoad} skill={g.Flow.Pending} item={g.Flow.Selected} tries={g.Attempt} screen={session.Screen}");
                string action=null,click=null;
                float x=0,y=0;
                int axis=g.OnRoad||g.Arena?1:0;
                if(g.Lost){Console.WriteLine($"retry {id} at {g.WorldX} after {local} ticks");action="retry";row.retries++;local=0;}
                else if(g.Flow.Campaign.NeedsIntroChoice)action="wake";
                else if(g.Id=="03.05")action=supply;
                else if(g.Id=="03.10")action="turbo";
                else if(g.Id=="03.04"&&!g.OnRoad)action="fire";
                else if(g.Arena){
                    action=g.Shield?"turbo":DuelChecks.Oil(g)?"jump":"fire";
                }else if(g.OnRoad){
                    if(g.Training){
                        g.PaceSeed(false);
                        if(local==fps/2)action="jump";
                        if(local==fps*2)action="dash";
                        if(local==fps*3)action="slide";
                    }else if(id=="05.02"&&!g.Bounced)action="turbo";
                    else if(id=="05.03"&&g.EngineAlive){
                        if(g.Grounded&&(Math.Abs(g.CycleTime-1.42f)<.08f||Math.Abs(g.CycleTime-2.25f)<.08f))action="jump";
                        if(g.EngineTime>3.7f){click="aim";x=g.EngineWorld-g.CameraX;y=542;}
                    }else if(g.Chapter<6){
                        if(g.CanHit&&!g.Flash){
                            var e=g.Nearest;
                            click="aim";x=e.World-g.CameraX;y=e.Foot-99*e.Scale+g.CameraLift;
                        }
                    }else{
                        if(g.Baggage&&!g.Stamp&&g.WorldX>=SliceGame.Luggage-40)axis=0;
                        if(id=="10.08"&&DuelChecks.Seeds(g))action="slide";
                        else if(g.WhiteMarch&&g.NeedFog!=(g.Flow.Selected=="gas"))action="secret";
                        else if(!g.Flash&&g.Enemies.Any(e=>e.Health>0&&e.World-g.WorldX<786))action="fire";
                    }
                }
                float life=g.Life;
                session.Advance(1f/fps,axis,action,click,x,y,click=="aim");
                if(g.Life>life&&g.OnRoad&&action!="retry")row.gains++;
                if(field)row.road++;else row.dialogue++;
                row.low=Math.Min(row.low,g.Life);
                ticks++;local++;
            }
            visited.Add(g.Id);
            if(!session.AtEnding||visited.Count!=102||!g.Flow.Campaign.Blackout)throw new Exception($"incomplete {g.Id} {visited.Count}");
            string S(int frames)=>(frames/(double)fps).ToString("F1",CultureInfo.InvariantCulture);
            Console.WriteLine("chapter,field_s,story_s,total_s,min_hp,retries,life_gains");
            for(int i=0;i<12;i++){
                var r=splits[i];
                Console.WriteLine($"{i+1},{S(r.road)},{S(r.dialogue)},{S(r.road+r.dialogue)},{(int)r.low},{r.retries},{r.gains}");
            }
            Console.WriteLine($"PASS pace: {visited.Count} scenes {fps} fps mode {difficulty} {supply}, {S(ticks)} s, {splits.Sum(r=>r.retries)} retries");
        }
    }
}
#endif
