#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Boss234(CampaignData data)
        {
            foreach(int fps in new[]{15,30,60}){
                float dt=1f/fps;
                void Expect(bool ok,string part){
                    if(!ok)throw new Exception($"231–233 at {fps} fps: {part}");
                }
                SliceGame Start(string scene,string item="obrez",int[] usage=null){
                    var game=new SliceGame(data);
                    Expect(game.Flow.RestoreCheckpoint(scene,item,false,false),"checkpoint "+scene);
                    game.ResetStage();
                    if(scene=="04.06")game.BeginBattle(false);
                    else{
                        Expect(game.ImportWeaponUsage(usage),"weapon usage");
                        game.WorldX=LastStart(scene);
                        game.StartRoad();
                        game.EndDialogue();
                    }
                    return game;
                }
                void Until(SliceGame game,Func<bool> done,string reason,int limit=2){
                    for(int i=0;i<fps*limit&&!done()&&!game.Lost;i++)game.Tick(dt,0);
                    Expect(done(),reason);
                }
                bool HasInk(SliceGame game,string ink)
                    =>SliceStage.Compose(game,false).Any(mark=>mark.paper==ink);

                foreach(string scene in new[]{"04.06","09.02","10.08"}){
                    bool station=scene=="04.06";
                    foreach(bool dodge in new[]{false,true}){
                        var game=Start(scene);
                        if(station){
                            game.WorldX=game.CameraX+800;
                            game.openingOil=false;
                            game.nextOil=1.9f;
                        }else{
                            var foe=game.Enemies.Single();
                            foe.Active=true;
                            game.WorldX=foe.World-(scene=="09.02"?165:140);
                            foe.LastVolleyPhase=foe.Volley=1;
                            foe.Cooldown=2.65f;
                        }
                        BossStrike Strike()=>station?game.StationStrike:game.Enemies[0].CloseStrike;
                        Until(game,()=>Strike().Lead>0,"close warning "+scene);
                        float life=game.Life,tip=Strike().Tip;
                        Expect(Strike().Covers(station?game.X:game.WorldX)&&HasInk(game,"D69D3838"),
                            "warning covers the actual strike lane "+scene);
                        Until(game,()=>Strike().Lead<=.23f,"dodge timing "+scene);
                        Expect(game.Life==life&&Strike().Tip==tip,"warning locks the lane without damage "+scene);
                        if(dodge)Expect(game.Input(scene=="10.08"?"slide":"jump"),"dodge input "+scene);
                        Until(game,()=>Strike().Recover>0,"close release "+scene);
                        Expect(HasInk(game,"B52F36A0"),"impact print "+scene);
                        Expect(dodge?game.Life==life&&game.CounterReady&&game.Riposte<=BossStrike.Recovery:
                            game.Life<life&&!game.CounterReady,"damage or short counter "+scene);
                        float after=game.Life;
                        Until(game,()=>Strike().Recover<=0,"close recovery "+scene);
                        Expect(game.Life==after&&!game.CounterReady,"one hit and expired counter "+scene);
                        Expect(game.Input("retry")&&Strike().Lead==0&&Strike().Recover==0,"retry clears attack "+scene);
                    }
                }

                var shawarma=Start(SliceFlow.Shawarma,"maxim");
                var meal=shawarma.Enemies.Single();
                meal.Cooldown=.3f;
                shawarma.Tick(dt,0);
                Expect(meal.LockedPhase==1&&shawarma.LastMusic=="g1_rock","first volley and fight music");
                meal.Health=meal.MaxHealth/4;
                Until(shawarma,()=>meal.Volley==1,"first volley releases");
                Expect(meal.LastVolleyPhase==1&&!shawarma.ShawarmaColumns&&
                    shawarma.Hazards.Count(h=>h.kind==ShawarmaWave)==2,"locked wave survives a phase change");
                Until(shawarma,()=>shawarma.ShawarmaImpact<=0,"first impact clears");
                Expect(meal.LockedPhase==0&&ShawarmaNextColumns(meal)&&HasInk(shawarma,"EB795F"),
                    "next pattern is previewed before its target locks");
                Until(shawarma,()=>ShawarmaColumnAttack(meal),"next pattern locks",4);
                Expect(meal.LockedPhase==3&&HasInk(shawarma,"B52F3640")&&shawarma.LastMusic=="g1_rock",
                    "three danger lanes and music in phase three");
                meal.Health=0;
                shawarma.DefeatShawarma();
                Expect(shawarma.ShawarmaWon&&shawarma.Closing>0&&shawarma.Hazards.Count==0,
                    "victory settles before meal");
                Until(shawarma,()=>shawarma.Id==SliceFlow.ShawarmaMeal,"victory reaches the meal");
                Expect(shawarma.LastMusic==null,"meal uses its own audio cues");

                var cart=Start("11.06","mosin");
                var medusa=cart.Enemies.Single();
                medusa.Active=true;
                medusa.LockedPhase=1;
                medusa.Cooldown=.36f;
                cart.Time=.55f;
                medusa.World=cart.WorldX+CartOrbit(1,cart.Time);
                Expect(cart.MedusaClosing(medusa)&&HasInk(cart,"FF8055")&&HasInk(cart,"F19EB7"),
                    "cart approach and low throw have independent cues");
                cart.Time=0;
                medusa.World=cart.WorldX+CartOrbit(1,cart.Time);
                Expect(!HasInk(cart,"FF8055")&&HasInk(cart,"F19EB7"),"throw does not signal a ram");

                var mirror=Start("12.06","mosin",new[]{0,0,0,9,0,0,3});
                var twin=mirror.Enemies.Single();
                mirror.BoostForCheck();
                for(int i=0;i<fps*32&&!mirror.MirrorFavoriteWarning&&!mirror.Lost;i++){
                    if(mirror.MirrorThreat&&mirror.MirrorLead<MirrorDodgeLead&&mirror.Grounded&&!mirror.Sliding)
                        mirror.Input(mirror.MirrorPattern==1?"slide":"jump");
                    mirror.Tick(dt,1);
                }
                Expect(mirror.MirrorFavoriteWarning&&mirror.MirrorItem==MirrorWeapon.Mosin&&
                    SliceStage.Compose(mirror,false).Any(m=>m.y==73&&m.x==628&&m.paper=="FFD28C"),
                    "favorite weapon is echoed with its own pictorial warning");
                twin.Health=0;
                twin.Fall=.82f;
                Expect(!SliceStage.Compose(mirror,false).Any(m=>!string.IsNullOrEmpty(m.text)&&m.y>=65&&m.y<622),
                    "victory print has no captions");
                Console.WriteLine($"PASS 231–233 at {fps} fps: close hits, counters, shawarma, Medusa and favorite echo");
            }
        }
    }
}
#endif
