#if LONG_LEVELS
using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Kommunisty.Games1;

namespace Kommunisty.Games1
{
    // Test assembly only. Fixed baseline for --pace, explicit variations for --journey.
    public sealed partial class SliceGame
    {
        static void StreetChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("Street "+part);}
            SliceGame Street(string id){
                var g=new SliceGame(data);
                Expect(g.Flow.RestoreCheckpoint(id,"maxim",false,false),id);
                g.ResetStage();
                g.WorldX=LastStart(id);
                if(id=="10.01")g.StartRoad();else g.EnterDialogue();
                return g;
            }
            foreach(int fps in new[]{15,30,60}){
                foreach(string action in new[]{"stand","slide","jump"}){
                    var g=Street("10.01");
                    float life=g.Life;
                    bool fired=false,evaded=false;
                    for(int i=0;i<fps*1.25;i++){
                        if(!evaded&&g.Hazards.Any(h=>h.hoodSeed&&h.x-g.WorldX<(action=="jump"?200:104))){
                            if(action!="stand")Expect(g.Input(action),action);
                            evaded=true;
                        }
                        g.Tick(1f/fps,0);
                        fired|=g.Hazards.Any(h=>h.hoodSeed&&h.dx<0);
                    }
                    Expect(fired&&evaded&&(action=="stand"?g.Life<life:g.Life==life),action+" "+fps);
                }
                var behind=Street("10.01");
                behind.WorldX=behind.Enemies[0].World+220;
                for(int i=0;i<fps*.5;i++)behind.Tick(1f/fps,0);
                Expect(behind.Hazards.Any(h=>h.hoodSeed&&h.dx>0),"reverse "+fps);
            }
            foreach(var id in new[]{"09.02","10.02","10.03","11.06"}){
                var g=Street(id);
                var e=g.Talker;
                Expect(g.OnRoad&&g.Talking&&e!=null,"entry "+id);
                float origin=g.WorldX;
                g.Tick(.2f,1);
                Expect(g.WorldX>origin,"control "+id);
                var first=g.CurrentLine;
                Expect(!g.Input("next")&&first==g.CurrentLine,"no tap "+id);
                Expect(!SliceStage.Compose(g).Any(m=>m.action=="next"||m.action=="skip"),"passive caption "+id);
                g.Damage(e,1);
                Expect(e.Health<e.MaxHealth&&e.Health>0,"instant damage "+id);
                // Exercise the last-point dialogue guard separately from sustained-fire armour.
                e.Health=2;
                g.Damage(e,999);
                int chain=g.HitChain;
                var lines=new HashSet<string>();
                for(int tick=0;tick<450&&g.Talking;tick++){
                    lines.Add(g.CurrentLine.text);
                    g.Damage(e,999);
                    Expect(e.Health==1&&g.WaitingForLastLine(e)&&g.Defeated==0&&g.HitChain<=chain,"last point "+id);
                    if(id=="10.02"&&tick==0){
                        var other=g.Enemies[1];
                        g.Damage(other,1);
                        Expect(other.Health<other.MaxHealth,"bystander");
                    }
                    g.Tick(1f/60,0);
                }
                Expect(!g.Talking&&!g.Lost&&lines.Count==(id=="09.02"?2:id=="11.06"?3:1),"automatic lines "+id);
                g.Damage(e,1);
                Expect(g.OnRoad&&g.Id==id&&e.Health==0&&g.Defeated==1,"release "+id);
            }
            foreach(string item in new[]{"maxim","pistol","mosin","obrez","special","conductor","gas"}){
                var g=new SliceGame(data);
                Expect(g.Flow.RestoreCheckpoint("12.06",item,false,false),"mirror load");
                g.ResetStage();g.WorldX=LastStart("12.06");g.StartRoad();
                var enemy=g.Enemies.Single();
                var restored=new SliceGame(data);
                Expect(restored.RestoreCheckpoint(g.Checkpoint())&&restored.Flow.Selected==item,"duel gear save "+item);
                g.Streaming=true;
                int phases=0;
                for(int n=0;n<60*48&&enemy.Health>0&&!g.Lost;n++){
                    phases|=1<<FightPhase(enemy.Health,enemy.MaxHealth);
                    if(g.MirrorThreat&&g.MirrorLead<.24f&&g.Grounded&&!g.Sliding)
                        g.Input(g.MirrorPattern==1?"slide":"jump");
                    if(!g.Flash)g.Input("fire");
                    g.Tick(1/60f,1,true,false);
                }
                Console.WriteLine($"Mirror {item}: {g.Time:F1}s / strikes {g.MirrorStrikes} / hp {g.Life:F0} / enemy {enemy.Health}");
                Expect(!g.Lost&&enemy.Health==0&&(phases&14)==14&&g.MirrorStrikes>=3,"full fight "+item);
            }
            var spam=new SliceGame(data);
            spam.Flow.RestoreCheckpoint("12.06","maxim",false,false);
            spam.ResetStage();spam.WorldX=LastStart("12.06");spam.StartRoad();spam.Streaming=true;
            var target=spam.Enemies.Single();
            for(int i=0;i<60*20&&target.Health>0&&!spam.Lost;i++)spam.Tick(1/60f,0,true,false);
            Expect(spam.Lost&&target.Health>0,"holding Maxim alone must not win the duel: "+target.Health);
            Console.WriteLine($"Mirror passive Maxim: loss at {spam.Time:F1}s / enemy {target.Health}");
            var idle=new SliceGame(data);
            idle.Flow.RestoreCheckpoint("12.06","obrez",false,false);
            idle.ResetStage();idle.WorldX=LastStart("12.06");idle.StartRoad();
            for(int i=0;i<60*7;i++)idle.Tick(1/60f,0);
            Expect(idle.Life<SliceGame.DuelHealth&&idle.MirrorStrikes>=2,"rival attacks idle player");
            var s=new GameSession(data);
            void K(string key=null)=>s.Advance(.05f,0,key,null,0,0,false);
            K("new");K("skip");
            for(int i=0;i<24;i++)K();
            Expect(s.Game.Flow.Campaign.NeedsIntroChoice,"intro");
            K("skip");
            Expect(s.Game.Flow.Campaign.NeedsIntroChoice,"no automatic choice");
            s=new GameSession(data);K("chapter10");K("skip");
            var game=s.Game;
            Expect(game.OnRoad,"skip to street");
            game.WorldX=game.goal;K();
            Expect(game.Id=="10.02"&&game.Talking,"transition");
            var talker=game.Talker;
            float left=game.LineLeft;
            K("pause");K();K("resume");
            Expect(game.LineLeft==left&&game.Talker==talker,"pause");
            K("next");K("skip");
            s.Frame(.02f,0,null,null,0,0,false,1<<12,0,0,0,0);
            Expect(game.Talking&&game.LineLeft>left-.2f,"keyboard and pad cannot skip speech");
            s.Frame(.02f,0,null,"aim",640,141,true,0,0,0,0,0);
            Expect(game.Flash&&game.Talking&&game.OnRoad,"shot through caption");
            for(int i=0;i<60;i++)K();
            Expect(!game.Talking&&game.OnRoad&&game.Id=="10.02","automatic end");
            Console.WriteLine("PASS 50-52: two-way seeds, hit/slide/jump at 15/30/60, four exchanges, pause, choice and skip");
        }

        internal static void PracticeChecks(CampaignData data){
            StreetChecks(data);
            void Expect(bool ok,string part){if(!ok)throw new Exception("Practice "+part);}
            var s=new GameSession(data);
            void K(string key=null,int dir=0,string tap=null)=>s.Advance(.01f,dir,key,tap,0,0,false);
            K("chapters");K("chapter2");var g=s.Game;
            for(int i=0;i<32&&!g.Training;i++){
                if(g.Id=="02.01"&&g.Beat==3)s.Advance(.25f,0,"next",null,0,0,false);else K("next");
            }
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
                for(int i=0;i<32&&!g.Training;i++){
                    if(g.Id=="02.01"&&g.Beat==3)g.Tick(.25f,0);else g.Input("next");
                }
                g.checkpointLife=g.Life=35;
                for(int i=0;i<3;i++)g.Input("retry");
                Expect(g.Life==35,"manual repeat");
                for(int i=0;i<2;i++){g.Life=0;g.Input("retry");}
                Expect(g.Life==35,"retry restores checkpoint health without extra healing");
            }
            var fragile=new SliceGame(data);
            Expect(fragile.Flow.Campaign.JumpToScene("03.12"),"low health rush scene");
            fragile.WorldX=9900;fragile.Life=.5f;fragile.StartRoad();
            for(int i=0;i<60*6&&fragile.Id=="03.12"&&!fragile.Lost;i++)fragile.Tick(1f/60,1);
            Expect(!fragile.Lost&&fragile.Id!="03.12"&&fragile.Life>0&&fragile.Life<=.5f,"low health rush remains passable without healing");
            var full=new SliceGame(data);
            Expect(full.Flow.Campaign.JumpToScene("03.05"),"full bag supply scene");
            full.drinks=WaterLimit;
            var supplyMarks=SliceStage.Compose(full);
            var ammoButton=supplyMarks.SingleOrDefault(m=>m.action=="two");
            Expect(ammoButton!=null&&!supplyMarks.Any(m=>m.action=="ammo"||m.action=="one"),"full bag exposes ammo UI action two, not ammo or water");
            Expect(full.Input(ammoButton.action)&&full.Supply=="ammo"&&full.Ammo==6&&full.Id=="03.06","full bag still allows ammo and progression");
            var range=new GameSession(data);
            range.Advance(0,0,"chapter9",null,0,0,false);
            var shooter=range.Game;
            for(int i=0;i<8&&!shooter.OnRoad;i++)range.Advance(.02f,0,"next",null,0,0,false);
            for(int i=0;i<8&&shooter.Flow.Selected!="maxim";i++)range.Advance(.17f,0,"switch",null,0,0,false);
            Expect(shooter.OnRoad&&shooter.MagazineCapacity==24,"Maxim range");
            shooter.Enemies=Array.Empty<Foe>();
            shooter.Streaming=false;
            for(int i=0;i<8;i++){
                Expect(shooter.Input("fire"),"burst "+i);
                shooter.Tick(.24f,0);shooter.Tick(.24f,0);
                Expect(shooter.MagazineRounds==21-3*i,"count burst "+i);
            }
            Expect(shooter.Reloading&&shooter.burst==0&&!shooter.Input("fire"),"empty belt");
            range.Advance(.02f,0,"pause",null,0,0,false);
            float progress=shooter.ReloadProgress;
            for(int i=0;i<20;i++)range.Advance(.2f,1,null,null,0,0,false);
            Expect(shooter.Reloading&&shooter.ReloadProgress==progress,"pause froze reload");
            range.Advance(.02f,0,"resume",null,0,0,false);
            for(int i=0;i<12;i++)range.Advance(.2f,0,null,null,0,0,false);
            Expect(!shooter.Reloading&&shooter.MagazineRounds==24,"resume reload");
            Console.WriteLine("PASS 105: 8 Maxim bursts, last shot, pause and automatic belt replacement");
            var st=new GameSession(data);
            st.Advance(0,0,"chapter9",null,0,0,false);
            Expect(st.Game.Flow.Campaign.JumpToScene("09.04"),"cameo");
            var cues=new HashSet<string>();
            var bossRun=st.Game;
            bossRun.WorldX=LastStart(SliceFlow.Shawarma);
            st.Advance(.02f,0,null,null,0,0,false);
            void VerifyOldGate(string scene){
                var current=bossRun.Checkpoint();
                string body=current.Substring(0,current.LastIndexOf('|')).Replace("|"+LastStart(scene)+"|","|6860|");
                var old=new SliceGame(data);
                Expect(body.Contains("|6860|")&&old.RestoreCheckpoint(body+"|"+CheckpointChecksum(body).ToString("X8"))
                    &&old.Id==scene&&old.Checkpoint()==current,"legacy gate "+scene);
                old.Tick(.03f,0);
                Expect(old.ShawarmaFight==(scene==SliceFlow.Shawarma)&&old.Id==scene,"legacy resume "+scene);
            }
            VerifyOldGate(SliceFlow.Shawarma);
            // A queued bullet and an incoming wave can resolve in the same physics step.
            var lastShot=new SliceGame(data);
            Expect(lastShot.Flow.RestoreCheckpoint(SliceFlow.Shawarma,"maxim",false,false),"feast fixture");
            lastShot.ResetStage();lastShot.WorldX=LastStart(SliceFlow.Shawarma);lastShot.StartRoad();
            lastShot.EndDialogue();lastShot.Life=1;
            var lastBoss=lastShot.Enemies.Single();
            lastBoss.World=lastShot.WorldX+110;lastBoss.Health=1;lastBoss.Cooldown=.001f;
            lastShot.burst=1;lastShot.burstGap=.001f;
            lastShot.HazardAt(ShawarmaWave,lastShot.WorldX+1,583,-600);
            lastShot.Tick(.02f,0);
            Expect(lastShot.ShawarmaWon&&!lastShot.Lost&&lastShot.Life==1&&lastBoss.Volley==0&&lastShot.Hazards.Count==0,"last shot precedes wave and contact");
            var bossSave=bossRun.Checkpoint();
            var resumed=new SliceGame(data);
            Expect(resumed.RestoreCheckpoint(bossSave)&&resumed.ShawarmaFight&&
                resumed.Enemies.Length==1&&!resumed.Input("next"),"boss resume");
            for(int i=0;i<2400&&!bossRun.Lost;i++)st.Advance(.05f,0,null,null,0,0,false);
            Expect(bossRun.Lost&&bossRun.Input("retry")&&bossRun.Time==0,"death and retry");
            int phases=0;
            for(int i=0;i<3600&&!bossRun.Lost;i++){
                string action=null;
                int axis=0;
                if(bossRun.ShawarmaFight){
                    var e=bossRun.Enemies.Single();
                    if(e.LockedPhase>0)phases|=1<<e.LockedPhase;
                    if(ShawarmaColumnAttack(e)&&Math.Abs(bossRun.WorldX-e.DropOrigin)<126)
                        axis=e.DropOrigin<bossRun.CameraX+400?1:-1;
                    if(bossRun.Grounded&&bossRun.Hazards.Any(h=>h.kind==ShawarmaWave&&h.x>bossRun.WorldX&&h.x-bossRun.WorldX<165))action="jump";
                    else if(bossRun.Flow.Selected!="maxim"&&bossRun.CanSwitch)action="switch";
                    else action="fire";
                }
                st.Advance(1f/30,axis,action,null,0,0,false,true);
                if(st.Audio!=null)foreach(var name in st.Audio.Split(','))cues.Add(name);
                if(bossRun.ShawarmaFight&&!bossRun.ShawarmaWon&&!bossRun.Lost)Expect(st.Music=="g1_rock","music");
                else Expect(st.Music==null,"cut");
                if(bossRun.Id==SliceFlow.ShawarmaMeal&&bossRun.Time>1.5f)break;
            }
            Expect(phases==14&&bossRun.Id==SliceFlow.ShawarmaMeal&&bossRun.ShawarmaBattleTime>15,
                $"victory {phases} {bossRun.Id} {bossRun.Time} {bossRun.Life}");
            VerifyOldGate(SliceFlow.ShawarmaMeal);
            Expect(cues.Contains("g1_plate_hit")&&cues.Contains("g1_crunch")&&cues.Contains("g1_stamp"),"foley");
            Console.WriteLine("PASS 25-30: tutorial, jump buffer, timer, checkpoint retry and cameo cue sequence");
        }

        internal float PaceTraceVoiceHold=>voiceHold;

        internal void PaceSeed(bool reset,int seed){
            if(reset)rushAttempts=seed;
            if(Training)run.seed=seed;
        }
    }

    internal static class PaceChecks
    {
        sealed class Split
        {
            internal int road,dialogue,retries,gains,waterUsed,waterPicked,earned,spent,level,coins,water,wins,xp;
            internal float low=float.PositiveInfinity,lowFraction=1;
        }

        internal static void Run(CampaignData data,int fps,int difficulty,string supply,int seed=0,string stats="defense"){
            if(seed<0||seed>65535)throw new ArgumentOutOfRangeException(nameof(seed));
            bool travel=seed!=0;
            int roll=travel?seed:251;
            var random=new Random(roll);
            var restores=new HashSet<string>();
            var retried=new HashSet<string>();
            var shopped=new HashSet<string>();
            int missed=0,stops=0;
            var session=new GameSession(data);
            void Step(string key)=>session.Advance(0,0,key,null,0,0,false);
            if(fps<15||fps>240||difficulty<0||difficulty>2||
                (supply!="ammo"&&supply!="drink"))throw new ArgumentException("fps 15..240, difficulty 0..2, drink|ammo");
            // Optional test-only logging. Strip before interpreting the original strategy.
            const string traceSuffix="+trace-medusa";
            bool traceMedusa=stats.EndsWith(traceSuffix,StringComparison.Ordinal);
            if(traceMedusa)stats=stats.Substring(0,stats.Length-traceSuffix.Length);
            bool mixedHealing=stats.EndsWith("+moon",StringComparison.Ordinal);
            if(mixedHealing)stats=stats.Substring(0,stats.Length-5);
            int moonUses=0, moonBought=0;
            RoadLog244 rhythm=null;
            if(stats.EndsWith("+rhythm",StringComparison.Ordinal)){rhythm=new RoadLog244();stats=stats.Substring(0,stats.Length-7);}
            bool wallet=stats.EndsWith("+wallet",StringComparison.Ordinal);
            if(wallet)stats=stats.Substring(0,stats.Length-7);
            var visits=new HashSet<string>();
            bool roadNine=stats.EndsWith("+road9",StringComparison.Ordinal);
            if(roadNine)stats=stats.Substring(0,stats.Length-6);
            bool cartRoute=stats.EndsWith("+cart",StringComparison.Ordinal);
            if(cartRoute)stats=stats.Substring(0,stats.Length-5);
            bool arenaWater=stats.EndsWith("+arena",StringComparison.Ordinal);
            if(arenaWater)stats=stats.Substring(0,stats.Length-6);
            // Default legacy behavior unchanged; explicit gate route compares movement separately from purchasing.
            bool gateRoute=stats.EndsWith("+gate",StringComparison.Ordinal);
            if(gateRoute)stats=stats.Substring(0,stats.Length-5);
            // Explicit no-shop separates difficulty from purchasing.
            bool noShop=stats.EndsWith("+noshop",StringComparison.Ordinal);
            if(noShop)stats=stats.Substring(0,stats.Length-7);
            bool shop=!noShop&&(stats.EndsWith("+shop",StringComparison.Ordinal)||difficulty==2);
            if(stats.EndsWith("+shop",StringComparison.Ordinal))stats=stats.Substring(0,stats.Length-5);
            string[] priority=stats switch{
                "defense"=>new[]{"defense","vitality","speed"},
                "vitality"=>new[]{"vitality","defense","speed"},
                "speed"=>new[]{"speed","defense","vitality"},
                "none"=>Array.Empty<string>(),
                _=>throw new ArgumentException("stats: defense|vitality|speed|none")
            };
            if(difficulty!=1){
                Step("settings");while(session.Difficulty!=difficulty)Step("difficulty");
                Step("close");
            }
            Step("new");
            var g=session.Game;
            g.PaceSeed(true,roll);
            var splits=Enumerable.Range(0,12).Select(_=>new Split()).ToArray();
            var visited=new HashSet<string>();
            var archive=new HashSet<string>();
            var scores=new HashSet<string>();
            var voices=new HashSet<string>();
            bool moonLine=false,luggageReturn=false;
            var barks=new HashSet<string>();
            var emptyFrame=new List<StageMark>();
            void TraceMedusa(string edge,int tick,string action,string click){
                var state=session.Game;
                var boss=state.Enemies.FirstOrDefault(e=>e.Kind==LastKind.Medusa);
                string cue=session.VoiceFor(emptyFrame)??"-";
                Console.Error.WriteLine(FormattableString.Invariant($"MEDUSA_TRACE,{edge},{tick},{state.Id},{state.Attempt},{state.Time:F3},{state.OnRoad},{state.Talking},{boss?.Health??-1},{boss?.MaxHealth??-1},{state.ShowPhase},{state.VoicePhase},{state.PaceTraceVoiceHold:F3},{cue},{action??"-"},{click??"-"}"));
            }
            if(traceMedusa)Console.Error.WriteLine("MEDUSA_TRACE,edge,tick,scene,attempt,time,on_road,talking,boss_hp,boss_max_hp,show_phase,voice_phase,voice_hold,cue,action,click");
            var effects=new HashSet<string>();
            int ticks=0,local=0;
            string segment=null;
            bool retreat=false;
            while(!g.Flow.Done&&ticks<fps*1800){
                string id=g.Id;
                visited.Add(id);
                rhythm?.Observe(g,fps);
                string kiosk=wallet&&g.StoreAvailable?id+"/"+g.StoreWorld+"/"+g.Attempt:null;
                if(kiosk!=null&&!g.PanelOpen&&visits.Add(kiosk))g.Wallet234(kiosk);
                if(session.Archive!=null)archive.Add(id+"/"+session.Archive);
                if(session.Music!=null)scores.Add(session.Music);
                if(session.Audio!=null){
                    var heard=session.Audio.Split(',');
                    if(heard.Length>4||new HashSet<string>(heard).Count!=heard.Length)
                        throw new Exception($"Invalid mix {id} {session.Audio}");
                }
                if(session.Audio!=null)foreach(var fx in session.Audio.Split(','))
                    if(fx.StartsWith("g1_fx_"))effects.Add(fx.Substring(6));
                if(g.ShowPhase>0){
                    string bark=session.VoiceFor(emptyFrame);
                    if(bark!=null&&bark.StartsWith("g1_bark_"))barks.Add(bark.Substring(8));
                }
                if((!g.OnRoad&&!g.Arena||g.Talking) && ticks%Math.Max(1,fps/8)==0){
                    var frame=session.Draw();
                    var line=session.VoiceFor(frame);
                    if(id=="07.08")luggageReturn|=frame.Any(m=>m.spokenText=="Ваш багаж, гражданин."||m.spokenText=="А моральный ущерб?"||m.spokenText=="Не был задекларирован.")&&line!="g1_line_63";
                    if(id=="03.07")moonLine|=frame.Any(m=>m.spokenText=="Самогонка, но это не точно. Ну, за жизнь!")&&line!="g1_line_11";
                    if(line!=null&&line.StartsWith("g1_line_"))voices.Add(line.Substring(8));
                    if(!g.OnRoad&&(id=="01.07"||id=="04.03"||id=="09.02")){
                        var actor=frame.First(m=>m.art=="poses");
                        if(Math.Abs(actor.h-224*SliceGame.StreetScale)>.1f || Math.Abs(actor.y+actor.h-612)>2)
                            throw new Exception($"Scale {id} {actor.h} foot {actor.y+actor.h}");
                    }
                }
                var row=splits[g.Chapter-1];
                bool field=g.Active;
                if(id!=segment){local=0;segment=id;retreat=false;}
                if(local>fps*(g.ShawarmaFight?130:95)||g.Attempt>9||session.Screen!=null)
                    throw new Exception($"Stalled in {id} x={g.WorldX} hp={g.Life} road={g.OnRoad} skill={g.Flow.Pending} item={g.Flow.Selected} tries={g.Attempt} screen={session.Screen} facing={g.Facing} shots={g.ShotNumber} foes={string.Join(",",g.Enemies.Where(e=>e.Health>0).Select(e=>e.Health))}");
                string action=null,click=null;
                float x=0,y=0;
                int axis=g.OnRoad||g.Arena?1:0;
                if(g.Lost){
                    Console.WriteLine($"retry {id} at {g.WorldX} after {local} ticks: water={g.Drinks}, moon={g.Medkits}, defeated={g.Defeated}, contact={g.ContactLoss}, thirst={g.Flow.Campaign.ThirstActive}");
                    action="retry";row.retries++;local=0;
                }
                else if(g.Flow.Campaign.NeedsIntroChoice)action="wake";
                else if(g.Id=="03.05")action=supply=="drink"&&g.CanAddWater?"drink":"ammo";
                else if(g.Id=="03.10")action="turbo";
                else if(g.Id=="03.04"&&!g.OnRoad)action="fire";
                else if(g.Arena){
                    action=g.Shield?"turbo":DuelChecks.Oil(g)?"jump":"fire";
                    // The station duel exposes the same water slot as the road. Compare using it without buying supplies.
                    if(arenaWater&&g.BagAvailable&&g.Drinks>0&&g.Life<=g.MaxLife-SliceGame.WaterHealing&&!g.Mushroom&&!(g.Shield&&g.CanTransform)){
                        action="quickWater";axis=0;
                    }
                }else if(g.OnRoad){
                    // A normal run uses the supplies it collects and spends earned skill points.
                    // These are the same inputs available to a player in the shipped interface.
                    if(g.StatsOpen){
                        action=g.Points==0?"close":priority.FirstOrDefault(stat=>(stat switch{
                            "defense"=>g.Defense,"vitality"=>g.Vitality,_=>g.Speed
                        })<SliceGame.StatCap)??"close";axis=0;
                    }else if(g.StoreOpen){
                        axis=0;
                        var rare=SliceGame.MarketRares.FirstOrDefault(r=>r.Bit!=SliceGame.RareTag&&
                            g.MerchantStocks(r.Bit)&&!g.HasRare(r.Bit)&&g.Coins>=g.RarePrice(r));
                        if(wallet)shopped.Add(kiosk);
                        int pick=wallet?g.Pick234(stats):-1;
                        if(wallet&&g.KitPage)action=pick<0?"kitPage":"orderKit:"+pick;
                        else if(pick>=0)action="kitPage";
                        else if(mixedHealing&&g.MoonshineUnlocked&&g.Medkits==0&&g.Coins>=g.MoonshinePrice)action="buyMoon";
                        else if(g.Drinks<2&&g.Coins>=g.WaterPrice)action="buyWater";
                        else if(!g.HasPrint(SliceGame.GuardPrint)&&g.Coins>=g.Price(SliceGame.GuardPrint)+g.WaterPrice)action="buyGuard";
                        else if(!g.HasPrint(SliceGame.PowerPrint)&&g.Coins>=g.Price(SliceGame.PowerPrint)+g.WaterPrice)action="buyPower";
                        else if(rare.Bit!=0&&g.Coins>=g.RarePrice(rare)+g.WaterPrice)action=rare.Key;
                        else if(!g.Mastered&&g.MasterBit!=0&&g.Coins>=g.MasterPrice+2*g.WaterPrice)action="master";
                        else action="close";
                    }else if(shop&&g.StoreAvailable&&!g.PanelOpen&&(wallet?!shopped.Contains(kiosk):shopped.Add(id+"/"+g.Attempt))){
                        action="store";axis=0;
                    }else if(g.Height<0&&g.Grounded){
                        action="jump";
                    }else if(mixedHealing&&g.CanDrinkMoon&&g.Life<=g.MaxLife-(g.Drinks==0?16:24)){
                        action="quickMoon";axis=0;
                    }else if(g.BagAvailable&&g.Drinks>0&&g.Life<=g.MaxLife-SliceGame.WaterHealing&&
                        (!mixedHealing||!g.CanDrinkMoon)){
                        action="quickWater";axis=0;
                    }else if(priority.Length>0&&g.CanInspect&&g.Points>0&&!g.PanelOpen&&!g.Training){
                        action="stats";axis=0;
                    }else
                    if(g.Training){
                        g.PaceSeed(false,roll);
                        if(local==fps/2)action="jump";
                        if(local==fps*2)action="dash";
                        if(local==fps*3)action="slide";
                    }else if(id=="05.02"&&!g.Bounced)action="turbo";
                    else if(id=="05.03"&&g.EngineAlive){
                        if(g.EngineJumpCue)action="jump";
                        if(g.EngineTime>0){click="aim";x=g.EngineWorld-g.CameraX;y=542;}
                    }else if(g.Chapter<6){
                        var threat=g.Nearest;
                        if(g.Grounded&&threat!=null&&Math.Abs(threat.World-g.WorldX)<140&&g.CanJump)
                            action="jump";
                        else if(g.CanHit&&!g.Flash){
                            var e=g.Nearest;
                            click="aim";x=e.World-g.CameraX;y=e.Foot-99*e.Scale+g.CameraLift;
                        }
                    }else{
                        if(g.Baggage&&!g.Stamp&&g.WorldX>=SliceGame.Luggage-40)axis=0;
                        if(g.ShawarmaFight){
                            axis=0;
                            if(g.Flow.Selected!="maxim"&&g.CanSwitch)action="switch";
                            else{
                                var boss=g.Enemies.Single();
                                if(SliceGame.ShawarmaColumnAttack(boss)&&Math.Abs(g.WorldX-boss.DropOrigin)<114)
                                    axis=boss.DropOrigin<g.CameraX+400?1:-1;
                                if(g.Grounded&&g.Hazards.Any(h=>h.kind==SliceGame.ShawarmaWave&&h.x>g.WorldX&&h.x-g.WorldX<154))
                                    action="jump";
                                else if(!g.Flash){
                                    click="aim";x=boss.World-g.CameraX;y=boss.Foot-SliceGame.ShawarmaHeight*.5f;
                                }
                            }
                        }else if(id=="07.03"&&g.Grounded&&g.Enemies.Any(e=>e.Health>0&&Math.Abs(e.World-g.WorldX)<160))action="jump";
                        else if(id=="09.02"&&g.Grounded&&g.Hazards.Any(h=>h.kind==0&&h.x>g.WorldX&&h.x-g.WorldX<145))action="jump";
                        else if(g.MirrorThreat&&g.MirrorLead<.23f&&g.Grounded&&!g.Sliding)action=g.MirrorPattern==1?"slide":"jump";
                        else if(g.Chapter==10&&g.CanSlide&&g.Hazards.Any(h=>h.kind==2&&
                            Math.Abs(g.WorldX-h.x)<143&&(g.WorldX-h.x)*h.dx>0&&Math.Abs(h.y-(612-g.Height-90))<100))action="slide";
                        else if(g.Chapter==10&&!g.Flash&&g.Nearest!=null){
                            var hood=g.Nearest;
                            click="aim";x=hood.World-g.CameraX;y=hood.Foot-92*hood.Scale+g.CameraLift;
                        }
                        else if(g.WhiteMarch&&g.Flow.Selected!="gas")action="secret";
                        else if(!g.Flash&&g.Enemies.Any(e=>e.Health>0&&e.World-g.WorldX<786))action="fire";
                    }
                }
                // Compare an ordinary aimed and evasive route on 09.03.
                if(roadNine&&id=="09.03"&&g.OnRoad&&!g.Lost&&!g.PanelOpen&&action!="quickWater"&&action!="stats"&&action!="store"){
                    var foe=g.Nearest;
                    if(foe!=null){
                        if(g.Grounded&&g.CanJump&&Math.Abs(foe.World-g.WorldX)<160){action="jump";click=null;}
                        else if(g.CanHit&&!g.Flash){action=null;click="aim";x=foe.World-g.CameraX;y=foe.Foot-92*foe.Scale+g.CameraLift;}
                    }
                }
                // On the cart, Fire is ram; aim uses the player's selected ranged attack.
                if(cartRoute&&id=="11.06"&&g.OnRoad&&g.Mounted&&!g.Lost&&!g.PanelOpen&&action!="quickWater"&&action!="stats"&&action!="store"){
                    var boss=g.Enemies.FirstOrDefault(e=>e.Health>0&&e.Kind==LastKind.Medusa);
                    if(boss!=null){
                        if(g.Grounded&&g.CanJump&&g.Hazards.Any(h=>h.kind==SliceGame.CartSkid&&h.x>=g.WorldX&&h.x-g.WorldX<180)){action="jump";click=null;}
                        else if(g.MedusaInReach&&g.Ram<=0){action="fire";click=null;}
                        else {action=null;click="aim";x=boss.World-g.CameraX;y=359+g.CameraLift;}
                    }
                }
                // In the timed 10.02 encounter, walking into the end gate cannot exit while the timer is active.
                // Exercise a different ordinary movement path, without changing game mechanics or using the shop.
                if(gateRoute&&id=="10.02"&&g.OnRoad&&g.RushActive&&!g.Lost&&!g.PanelOpen&&action!="quickWater"&&action!="stats"&&action!="store"){
                    if(g.WorldX>=g.Goal-180)retreat=true;
                    if(g.WorldX<=g.Goal-1500)retreat=false;
                    axis=retreat?-1:1;
                    if(g.Grounded&&g.CanJump&&g.Nearest!=null&&Math.Abs(g.Nearest.World-g.WorldX)<110){action="jump";click=null;}
                }
                float life=g.Life;
                int water=g.Drinks,coins=g.Coins;
                if(traceMedusa&&id=="11.06")TraceMedusa("before",ticks,action,click);
                if(travel){
                    // Pause on the road, leave the slot and restore the actual host save once per boundary.
                    var snapshot=session.TakeSave();
                    string boundary=id+(g.OnRoad?"/road":"/scene");
                    if(snapshot!=null&&restores.Add(boundary)){
                        session=new GameSession(data,snapshot);
                        if(session.SavedScene!=id||session.Difficulty!=difficulty)
                            throw new Exception($"Unreadable profile {boundary} {session.SavedScene}");
                        if(g.OnRoad){
                            Step("slots");Step("slot3");
                            if(session.Saved)throw new Exception("Leaked into slot 3");
                            Step("slots");Step("slot1");
                            session=new GameSession(data,session.TakeSave());
                        }
                        Step("continue");
                        g=session.Game;
                        if(session.Screen!=null||g.Id!=id||g.OnRoad!=boundary.EndsWith("/road"))
                            throw new Exception($"Wrong checkpoint {boundary} {g.Id}");
                        local=0;continue;
                    }
                    if(g.OnRoad&&!g.Lost&&local==fps){
                        Step("pause");float at=g.WorldX,hp=g.Life;
                        session.Frame(.2f,1,"jump",null,0,0,false,0,0,0,0,0);
                        if(g.WorldX!=at||g.Life!=hp||session.Screen!="pause")throw new Exception("Pause leaked "+id);
                        Step("resume");stops++;
                    }
                    if(g.OnRoad&&!g.Lost&&local==fps*2&&
                        (id=="02.03"||id=="04.01"||id=="08.01"||id=="11.01")&&retried.Add(id)){
                        Step("retry");local=0;continue;
                    }
                    if(click=="aim"&&random.Next(5)==0){y=110;missed++;}
                    if(g.OnRoad&&!g.Training&&local%fps<fps/12&&g.Chapter!=11)axis=-1;
                    session.Frame(1f/fps,axis,action,click,x,y,click=="aim",0,0,0,0,0);
                }else session.Advance(1f/fps,axis,action,click,x,y,click=="aim");
                if(action=="quickMoon"&&g.Life>life)moonUses++;
                if(action=="buyMoon"&&g.Coins<coins)moonBought++;
                if(wallet&&kiosk!=null&&((action=="close"&&shopped.Contains(kiosk))||coins>g.Coins))
                    Console.WriteLine($"SHOP {kiosk} {action} {coins}->{g.Coins} water={g.Drinks}");
                if(traceMedusa&&id=="11.06")TraceMedusa("after",ticks,action,click);
                if(g.Life>life&&g.OnRoad&&action!="retry")row.gains++;
                if(field)row.road++;else row.dialogue++;
                row.low=Math.Min(row.low,g.Life);
                row.lowFraction=Math.Min(row.lowFraction,g.Life/Math.Max(1f,g.MaxLife));
                if(g.Id==id&&action!="retry"){
                    if(action=="quickWater"&&g.Drinks<water)row.waterUsed+=water-g.Drinks;
                    if(g.Drinks>water)row.waterPicked+=g.Drinks-water;
                    if(g.Coins>coins)row.earned+=g.Coins-coins;
                    if(g.Coins<coins)row.spent+=coins-g.Coins;
                }
                row.level=g.Level;row.coins=g.Coins;row.water=g.Drinks;row.wins=g.Wins;row.xp=g.LevelXP;
                ticks++;local++;
            }
            rhythm?.Print(fps);
            if(mixedHealing){
                if(moonUses==0)throw new Exception("Mixed healing route never drank moonshine");
                Console.WriteLine($"PASS mixed healing: moonshine uses {moonUses}, purchases {moonBought}, doses at end {g.GreenDoses}");
            }
            visited.Add(g.Id);
            foreach(string role in new[]{"station","king","chief","medusa"})
                for(int phase=1;phase<=3;phase++)
                    if(!barks.Contains(role+phase))throw new Exception("Missing boss line "+role+phase);
            Console.WriteLine("Barks "+string.Join(",",barks));
            if(!luggageReturn)throw new Exception("Missing baggage dialogue");
            if(!moonLine||!voices.IsSupersetOf(new[]{"01","02","05","09","10","21","26","27","31","35","38","39","41","51","52","54","57","59","60","61","62","64","65","66","67","68","69","70"}) ||
               !effects.IsSupersetOf(new[]{"clock","brakes","splat","howl","snore","paper","door","train","shatter","bell","whistle","gasp","relief","laugh"}))
                throw new Exception("Missing dialogue or sound effects: "+string.Join(",",voices)+" / "+string.Join(",",effects));
            Console.WriteLine("Spoken "+voices.Count+" "+string.Join(",",voices.OrderBy(n=>n))+" effects "+string.Join(",",effects));
            if(!archive.SetEquals(new[]{"02.03/g1_archive_question","04.01/g1_archive_comrades",
                    "04.07/g1_archive_victory","05.01/g1_archive_rail"}) ||
               !scores.IsSupersetOf(new[]{"g1_metal_furnace","g1_metal_fault","g1_metal_run1","g1_metal_run2","g1_metal_boss1","g1_metal_boss2","g1_metal_pressure","g1_rock","g1_fight12"}))
                throw new Exception("Incomplete soundtrack: "+string.Join(",",archive)+" / "+string.Join(",",scores));
            Console.WriteLine("PASS soundtrack: four archive scenes, seven route metal tracks, cameo and finale");
            if(!session.AtEnding||visited.Count!=102||!g.Flow.Campaign.Blackout)throw new Exception($"incomplete {g.Id} {visited.Count}");
            if(travel){
                var end=new GameSession(data,session.TakeSave());
                end.Advance(0,0,"continue",null,0,0,false);
                if(!end.AtEnding||restores.Count<100||stops<12||missed==0||retried.Count!=4)throw new Exception(
                    $"Journey incomplete end={end.AtEnding} restored={restores.Count} pauses={stops} misses={missed} manual={retried.Count}");
                Console.WriteLine($"PASS journey seed {seed}: {restores.Count} reloads, {stops} pauses, {missed} off-target inputs, {retried.Count} manual retries, end restored");
            }
            string S(int frames)=>(frames/(double)fps).ToString("F1",CultureInfo.InvariantCulture);
            Console.WriteLine("chapter,field_s,story_s,total_s,min_hp,retries,life_gains,min_hp_pct,water_used,water_picked,coins_earned,coins_spent,end_level,end_coins,end_water,end_wins,end_level_xp");
            for(int i=0;i<12;i++){
                var r=splits[i];
                Console.WriteLine($"{i+1},{S(r.road)},{S(r.dialogue)},{S(r.road+r.dialogue)},{(int)r.low},{r.retries},{r.gains},{(int)(100*r.lowFraction)},{r.waterUsed},{r.waterPicked},{r.earned},{r.spent},{r.level},{r.coins},{r.water},{r.wins},{r.xp}");
            }
            Console.WriteLine($"PASS pace: {visited.Count} scenes {fps} fps mode {difficulty} {supply}, {S(ticks)} s, {splits.Sum(r=>r.retries)} retries");
        }
    }
}
#endif
