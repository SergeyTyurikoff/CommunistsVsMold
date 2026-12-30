#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void ChapterAudit306(CampaignData data)
        {
            var samples=new[]{
                ("01.05","",220),("02.03","obrez",Kettle),("03.03","pistol",3200),
                ("04.02","mosin",3380),("05.02","mosin",RoofSchool),("06.01","maxim",220),
                ("07.03","special",220),("08.03","gas",Formation),("09.03","maxim",4660),
                ("10.03","mosin",MurinoEast),("11.03","maxim",2840),("12.06","obrez",MirrorStart)
            };
            for(int i=0;i<samples.Length;i++){
                var (scene,item,entry)=samples[i];
                int chapter=i+1;
                void Check(bool ok,string part){
                    if(!ok)throw new InvalidOperationException($"Chapter {chapter} {scene}: {part}");
                }
                var session=new GameSession(data);
                session.Advance(0,0,"chapters",null,0,0,false);
                session.Advance(0,0,"chapter"+chapter,null,0,0,false);
                var game=session.Game;
                Check(game.Chapter==chapter&&session.Screen==null,"chapter menu");
                Check(game.Flow.RestoreCheckpoint(scene,item,false,false),"story route");
                game.ResetStage();game.WorldX=entry;game.StartRoad();game.EnterDialogue();
                Check(game.OnRoad&&game.Destination>entry&&game.MaxLife>=game.Life,"playable route and life");
                Check(game.Enemies.All(e=>e.MaxHealth>0&&e.Health<=e.MaxHealth&&float.IsFinite(e.World)),
                    "combat stats");
                Check(game.ActiveCanopies.All(deck=>float.IsFinite(deck.Height)&&deck.Half>0),
                    "platform geometry");
                var deck=game.ActiveCanopies.FirstOrDefault();
                Check(deck!=null,"chapter platform");
                bool hitPit=false;
                game.DamageEarlySupports(deck.Center,612-deck.Height,6,1,EarlyDeckLimit,null,ref hitPit);
                Check(!deck.Solid&&!deck.Contains(deck.Center),"destruction clears landing");
                Check(game.Input("retry")&&game.ActiveCanopies[0].Solid,"destruction resets");
                string checkpoint=game.Checkpoint();
                var resumed=new SliceGame(data);
                Check(resumed.RestoreCheckpoint(checkpoint)&&resumed.Id==scene&&resumed.WorldX==entry&&
                    resumed.Checkpoint()==checkpoint,"checkpoint round trip");
                var frame=session.Draw();
                Check(frame.Any(mark=>mark.art!=null)&&frame.Any(mark=>!string.IsNullOrEmpty(mark.text))&&
                    frame.All(mark=>float.IsFinite(mark.x)&&float.IsFinite(mark.y)&&float.IsFinite(mark.w)&&
                        float.IsFinite(mark.h)),"art and HUD");
                for(int step=0;step<18;step++)session.Frame(1f/60,1,null,null,0,0,false,0,0,0,0,0);
                Check(game.WorldX>=entry&&game.WorldX<game.Destination&&game.Life>0,"normal movement at entry");
                Check(session.Audio==null||session.Audio.Split(',').Length<=4,"mix limit");
                Check(game.Input("retry")&&game.Attempt==3&&game.WorldX==entry,"retry");
                Console.WriteLine($"PASS {295+i} chapter {chapter}: {scene}, checkpoint, HUD, art, input, audio routing, destructible terrain; {game.Enemies.Length} actors, {game.ActiveCanopies.Length} platforms");
            }
            QuarryChecks306(data);
        }

        static void QuarryChecks306(CampaignData data)
        {
            foreach(int fps in new[]{15,30,60}){
                void Check(bool ok,string part){
                    if(!ok)throw new InvalidOperationException($"Quarry {fps} fps: {part}");
                }
                var game=new SliceGame(data);
                Check(game.Flow.RestoreCheckpoint("12.06","obrez",false,false),"enter");
                game.ResetStage();game.WorldX=MirrorStart;game.StartRoad();game.EndDialogue();
                var rival=game.Enemies.Single();
                var old=game.Checkpoint().Split('|');
                old[4]="84";
                string oldBody=string.Join("|",old.Take(old.Length-1));
                var resumed=new SliceGame(data);
                Check(resumed.RestoreCheckpoint(oldBody+"|"+CheckpointChecksum(oldBody).ToString("X8"))&&
                    resumed.Life==DuelHealth,"old campaign checkpoint starts a fresh duel");
                Check(game.Life==DuelHealth&&rival.Health==DuelHealth,"two 1000 HP meters");
                game.WorldX=MirrorStart+370;
                float dt=1f/fps;
                void Hop(float tier){
                    Check(game.Input("jump"),"jump from tier");
                    for(int i=0;i<fps*3;i++){
                        game.Tick(dt,0);
                        if(game.Grounded&&game.Height==tier)return;
                    }
                    Check(false,"landing "+tier+" got "+game.Height);
                }
                Hop(MirrorLowerTier);
                Hop(MirrorUpperTier);
                bool sameTier=false,warning=false,falling=false;
                for(int i=0;i<fps*14&&!game.Lost;i++){
                    if(game.Grounded&&game.MirrorThreat&&game.MirrorLead<.24f&&!game.Sliding)
                        game.Input(game.MirrorPattern==1?"slide":"jump");
                    if(game.Height<MirrorLowerTier&&game.Grounded&&!game.MirrorThreat)
                        game.Input("jump");
                    game.Tick(dt,0);
                    sameTier|=rival.Rise>=MirrorUpperTier;
                    warning|=game.QuarryQuakePhase==QuarryPhase.Warning;
                    falling|=game.QuarryLedgeLost>0;
                    if(sameTier&&warning&&falling)break;
                }
                Check(sameTier&&warning&&falling&&!game.Lost,"rival follows tiers and rock collapses");
                Check(game.ActiveCanopies.Count(deck=>deck.Solid)==2,"optional tier piece falls");
                var upper=game.ActiveCanopies.First(deck=>deck.Height==MirrorUpperTier);
                bool hit=false;
                game.DamageEarlySupports(upper.Center,612-upper.Height,5,1,EarlyDeckLimit,null,ref hit);
                Check(!upper.Solid,"upper shelf accepts impact");
                Check(game.Input("retry")&&game.Life==1000&&game.QuarryLedgeLost==0&&
                    game.ActiveCanopies.All(deck=>deck.Solid),"retry restores arena");
                Console.WriteLine($"PASS quarry 285–294 at {fps} fps: shared health, both tiers, pursuit, warning, collapse, retry");
            }
        }
    }
}
#endif
