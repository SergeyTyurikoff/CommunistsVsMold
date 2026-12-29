using System;
using System.Linq;

namespace Kommunisty.Games1
{
    // Test-only partial. Exercise the same contact and save boundaries with controlled initial conditions.
    public sealed partial class SliceGame
    {
        internal static void MomentumChecks(CampaignData data){
            void Expect(bool ok,string message){
                if(!ok)throw new Exception("13–15: "+message);
            }
            SliceGame Station(){
                var x=new SliceGame(data);
                x.Input("chapter4");x.Input("next");x.Input("next");
                return x;
            }
            foreach(int fps in new[]{15,30,60}){
                var x=Station();
                var lead=new Foe(650,0){TacticRole=TacticRank.Regular,TacticHome=650,Cooldown=0};
                var support=new Foe(675,0){TacticRole=TacticRank.Regular,TacticHome=675,Cooldown=0};
                x.Enemies=new[]{lead,support};
                x.StepTactics(lead,600,.01f);x.StepTactics(support,600,.01f);
                Expect(lead.Tactic==TacticPhase.Windup&&support.Tactic==TacticPhase.Pursue&&
                    support.World>675,"support holds back during lunge");
                x=Station();
                x.Enemies=new[]{new Foe(420,0),new Foe(560,0)};
                Expect(x.Input("turbo")&&x.Input("fire")&&x.Flow.Selected=="mosin"&&
                    x.Enemies.All(e=>e.Health==1),"ram rifle wounds both bodies");
                x=Station();
                Expect(x.Input("switch"),"change weapon before ram");
                x.Tick(.25f,0);
                x.Enemies=new[]{new Foe(420,0),new Foe(560,0)};
                Expect(x.Flow.Selected!="mosin"&&x.Input("turbo")&&x.Input("fire")&&x.Defeated==2,"ram fire pierces the line");
                x=Station();
                Expect(x.Input("jump"),"jump");
                x.Tick(1f/fps,0);
                Expect(x.Input("dash")&&!x.CanBurst,"one burst");
                x.HurtPlayer(9,true);
                Expect(x.PerfectCount==1&&x.SlowLeft>0&&x.Life==84,"perfect timing");
                float clock=x.Time;
                x.Tick(1f/fps,0);
                Expect((x.Time-clock)*fps<.5f,"slow motion");
                x.Input("retry");
                x.Enemies=new[]{new Foe(220,0){Scale=.72f}};
                x.Height=612-x.Enemies[0].Top+1;x.velocity=-355;
                x.Tick(1f/fps,0);
                Expect(x.Stomps==1&&x.velocity>0&&x.Enemies[0].Health==1,"rebound");
                Expect(x.Enemies[0].HopToX>350,"light stomp knocks enemy away");
                x=Station();
                x.Enemies=new[]{new Foe(220,0){Scale=.72f}};
                x.Height=612-x.Enemies[0].Top+1;x.velocity=-580;
                x.Tick(1f/fps,0);
                Expect(x.Stomps==1&&x.Enemies[0].Health==0&&x.Defeated==1,"hard stomp clears one");
                x.HeavyContact();clock=x.Time;x.Tick(.02f,0);
                Expect(x.Time==clock&&x.Tremor>0,"hit stop");
                x=Station();
                x.WorldX=x.goal;
                x.Arrive();
                while(!x.OnRoad&&x.Id=="04.02")x.Input("next");
                Expect(x.OnRoad&&x.Id=="04.02","second platform route");
                var lift=x.ActiveCanopies.Single(p=>p.LiftRange>0);
                var shelf=x.ActiveCanopies.Single(p=>p.Fragile);
                x.WorldX=lift.Center;x.Height=lift.Height;
                for(int i=0;i<fps;i++)x.Tick(1f/fps,0);
                Expect(x.Grounded&&x.Height==lift.Height&&x.Height>lift.HomeHeight+10,"lift contact");
                x.WorldX=shelf.Center;x.Height=shelf.Height;x.velocity=0;
                for(int i=0;i<fps;i++)x.Tick(1f/fps,0);
                Expect(!shelf.Solid&&x.Height<shelf.Height,"collapse");
                x.WorldX=lift.Center;
                for(int i=0;i<fps*3;i++)x.Tick(1f/fps,0);
                Expect(shelf.Solid,"repair");
                FieldImpactChecks(data,fps,Expect);
                PlayerImpactChecks(Station,fps,Expect);
            }

            var shop=Station();shop.Input("store");
            Expect(!shop.Input("guest1")&&!shop.Input("guest2"),"traders locked");
            shop.TalkMask=1;shop.Coins=150;
            Expect(shop.Input("guest1")&&shop.Guest==1&&shop.Input("buyRareHerbs")&&shop.Input("buyRareCharm"),"herbalist");
            Expect(shop.Input("forge2RareHerbs")&&shop.Input("forge2RareCharm")&&shop.HerbalSynergy,"pair");
            Expect(shop.Input("guest0")&&!shop.MerchantStocks(RareHerbs),"back to regular merchant");
            var kiosk=Station();
            Expect(kiosk.StoreAvailable&&kiosk.Input("secret")&&kiosk.StoreOpen,"action opens nearby shop");
            kiosk.Input("close");kiosk.WorldX=kiosk.StoreWorld+250;
            Expect(!kiosk.StoreAvailable&&!kiosk.Input("store")&&!kiosk.StoreOpen,"shop unavailable away from kiosk");
            kiosk.Input("secret");Expect(!kiosk.StoreOpen,"action elsewhere cannot open shop");
            var watch=new SliceGame(data);watch.Input("chapter6");
            for(int i=0;i<6&&!watch.OnRoad;i++)watch.Input("next");
            watch.run.wins=8;
            Expect(watch.Input("store")&&watch.Input("guest2")&&watch.MerchantStocks(RareTag),"watchmaker");
            foreach(bool payday in new[]{true,false}){
                var wave=Station();wave.RushLeft=6;wave.PlanIncursions(112);wave.Payday=payday;
                wave.CrowdStep(220,.02f);
                Expect(wave.RushGift>0,"event trigger");
                wave.PayVictory(new Foe(0,0));
                Expect(wave.Life==84&&wave.Coins==(payday?16:14),"rush reward does not heal");
            }
            var g=Station();g.growth.xp=FloorXP(10);g.Coins=68;g.run.seed=421;g.SaveBag();
            string before=g.Checkpoint();
            var legacyRank=before.Split('|');legacyRank[0]="6";legacyRank[13]="630";
            string legacyBody=string.Join("|",legacyRank.Take(legacyRank.Length-1));
            var migratedRank=new SliceGame(data);
            Expect(migratedRank.RestoreCheckpoint(legacyBody+"|"+CheckpointChecksum(legacyBody).ToString("X8"))&&
                migratedRank.Level==10&&migratedRank.Points==9&&migratedRank.Coins==68&&migratedRank.run.seed==421,"legacy G6 rank, treasury and seed migrate");
            Expect(before.StartsWith("7|")&&g.Input("stats")&&g.Input("gift3")&&g.Input("gift4"),"branch");
            Expect(g.Input("decrees")&&g.Input("major0")&&!g.Input("major1"),"check parents");
            int first=g.Offer(0);
            for(int n=0;n<9;n++){
                int[] options={g.Offer(0),g.Offer(1),g.Offer(2)};
                Expect(options.Distinct().Count()==3&&!options.Any(g.HasCard),"distinct draw");
                int slot=Array.FindIndex(options,ForProfit);
                float infection=g.Infection;
                Expect(g.Input("pick"+Math.Max(0,slot)),"accept");
                if(slot>=0)Expect(g.Infection>infection,"corruption");
            }
            Expect(g.Unclaimed==0&&!g.Input("pick2")&&g.Points==9,"independent budget");
            g.Input("close");g.Input("store");
            Expect(g.Input("buyRareTag")&&g.Coins==34&&g.Input("forge2RareTag")&&g.Coins==0,"exact price");
            Expect(!g.Input("forge2RareTag")&&!g.Input("forge3RareTag")&&g.Coins==0&&g.ForgeIncome>0,"unaffordable or stale");
            g.Input("close");g.AwardRelic(0);
            Expect(g.Checkpoint()==before,"no leak before boundary");
            g.WorldX=g.goal;g.Arrive();
            var restored=new SliceGame(data);
            string after=g.Checkpoint();
            Expect(restored.RestoreCheckpoint(after)&&restored.Checkpoint()==after&&restored.Relic(0)&&restored.Cards==g.Cards&&restored.Major(0)&&restored.ForgeIncome==g.ForgeIncome,"v6 after transition");
            Expect(restored.RestoreCheckpoint(before)&&restored.Offer(0)==first&&restored.Cards==0&&restored.Coins==68,"stable draft after rollback");
            Expect(!ValidForge(1,0)&&!ValidForge(3,1)&&!ValidPath(1,5,7),"invalid upgrade");
            var log=new RunLog{seed=1,spent=1};
            Expect(!RunLog.Read(log.Pack(),2,true,true,out _),"no resurrection without card");
            log.cards=1<<Reserve;
            Expect(!RunLog.Read(log.Pack(),1,true,true,out _),"level budget");
            var cup=Station();cup.Life=30;cup.Water=new[]{(int)cup.WorldX};
            cup.EncounterStep(.01f,cup.WorldX);
            Expect(cup.drinks==1&&cup.Life==30&&cup.Water[0]==0,"pickup stores kettle without healing");
            Expect(cup.Input("quickWater")&&cup.Life==48&&cup.drinks==0,"only explicit use heals");
            cup.drinks=WaterLimit;cup.Water=new[]{(int)cup.WorldX};cup.EncounterStep(.01f,cup.WorldX);
            Expect(cup.drinks==WaterLimit&&cup.Water[0]!=0&&cup.Life==48,"full bag leaves kettle in place");
            g=Station();g.run.cards=1<<Reserve;g.Life=10;g.drinks=1;
            Expect(g.Input("quickWater")&&g.Life==36&&g.drinks==0,"reserve improves the kettle");
            g.Life=0;g.Tick(.02f,0);Expect(g.Lost&&g.Life==0,"no automatic revival");
            Expect(Grade(6,0,2,10,12)=="S"&&Grade(0,5,0,99,10)=="D","rank bounds");
            for(int i=1;i<=5;i++){
                var fight=new SliceGame(data);fight.EnterBout(i);
                fight.Tick(.02f,0);
                Expect(fight.FightMusic=="g1_fight"+new[]{4,5,9,10,11}[i-1],"music "+i);
                if(i==2)continue;
                Expect(fight.ShowPhase==1&&fight.ShowIntro>0,"opening "+i);
                if(i==1)fight.Boss=5;else fight.Enemies[0].Health=2;
                fight.Tick(.02f,0);
                Expect(fight.ShowPhase>=2&&fight.ShowCue>0&&(i==1?fight.ShowBreakLeft[0]>0:fight.ShowBreakLeft[0]==0),"arena "+i);
                fight.AwardRelic(i-1);Expect(fight.RelicMask==0,"no trophies from rematches");
            }
            Console.WriteLine("PASS 13–15: lift, collapse, kettle, perfect dodge, bounce, stop, draft, v6 rollback, shop, rank and boss phases");
        }

        static void PlayerImpactChecks(Func<SliceGame> station,int fps,Action<bool,string> expect){
            float dt=1f/fps;
            SliceGame Road(int side){
                var g=station();
                g.WorldX=g.origin+640;
                g.roadCanopies=Array.Empty<Canopy>();
                g.Facing=side;
                return g;
            }
            Foe Dummy(float world)=>new Foe((int)world,0){Health=8,MaxHealth=8,Active=true,Scale=.72f,Stagger=2};

            foreach(int side in new[]{1,-1}){
                var g=Road(side);
                var first=Dummy(g.WorldX+side*35);
                var second=Dummy(g.WorldX+side*52);
                var later=Dummy(g.WorldX+side*170);
                var rear=Dummy(g.WorldX-side*100);
                var airborne=Dummy(g.WorldX+side*60);airborne.Rise=165;
                g.roadCanopies=new[]{new Canopy((int)airborne.World,44,165)};
                g.Enemies=new[]{second,first,later,rear,airborne};
                expect(g.Input("slide"),"slide input");
                g.Tick(dt,0);
                expect(first.Hop>0&&second.Hop>0&&first.Health==8&&second.Health==8&&
                    (first.World-first.HopFromX)*side>0&&(second.World-second.HopFromX)*side>0,
                    "one slide pushes both initial contacts forward");
                float firstLaunch=first.HopFromX, firstHop=first.Hop;
                for(int i=1;i<fps*.3f;i++)g.Tick(dt,0);
                expect(later.Hop>0&&rear.Hop==0&&airborne.Hop==0&&
                    first.Hop<firstHop&&first.HopFromX==firstLaunch,"slide hits later foes once and respects height");
                for(int i=0;i<fps&&g.Sliding;i++)g.Tick(dt,0);
                var nextSlide=Dummy(g.WorldX+side*40);
                g.Enemies=new[]{nextSlide};
                expect(g.Input("slide"),"second slide input");
                g.Tick(dt,0);
                expect(nextSlide.Hop>0,"new slide hits without waiting for a shared cooldown");

                g=Road(side);
                var target=Dummy(g.WorldX+side*225);
                var near=Dummy(target.World+side*100);
                var fragile=Dummy(target.World-side*100);fragile.Health=2;
                var above=Dummy(target.World+side*135);above.Rise=250;
                var boss=Dummy(target.World+side*25);boss.Kind=LastKind.King;
                var speaker=Dummy(target.World+side*40);g.Talker=speaker;g.LineLeft=5;
                g.roadCanopies=new[]{new Canopy((int)above.World,70,250)};
                g.Enemies=new[]{target};
                expect(g.Input("pounce"),"directional pounce input");
                g.Tick(dt,0);
                expect(target.Health==8&&g.velocity>0,"pounce does not hit on ascent");
                g.Enemies=new[]{near,fragile,boss,speaker,above,target};
                for(int i=0;i<fps&&g.Pouncing;i++)g.Tick(dt,0);
                expect(g.Stomps==1&&g.StrikeCount==3&&g.Defeated==2&&target.Health==0&&target.Knock==side&&
                    target.DeathForce>1.1f&&fragile.Health==0&&fragile.Knock==-side&&fragile.DeathForce>1.1f,
                    "direct pounce kills an ordinary foe and both deaths have a directional impulse");
                expect(near.Health==6&&(near.HopToX-near.HopFromX)*side>0&&above.Health==8&&
                    boss.Health==8&&speaker.Health==8&&boss.Hop==0&&speaker.Hop==0,
                    "pounce splash damages and pushes nearby foes on the same tier");
            }

            var x=Road(1);
            var below=Dummy(x.WorldX+150);below.Scale=.4f;
            x.roadCanopies=new[]{new Canopy((int)x.WorldX+100,500,130)};
            x.Height=130;x.Enemies=new[]{below};
            expect(x.Input("pounce"),"pounce can aim from a deck");
            for(int i=0;i<fps&&x.Pouncing;i++)x.Tick(dt,0);
            expect(!x.Pouncing&&x.Height==130&&below.Health==8&&x.StrikeCount==0,
                "deck above the target blocks direct contact");

            x=Road(1);
            var stomped=Dummy(x.WorldX+12);
            x.Enemies=new[]{stomped};
            x.Height=612-stomped.Top+1;x.velocity=-580;
            x.Tick(dt,0);
            expect(x.Stomps==1&&x.velocity>0&&stomped.Health==0&&stomped.Knock==1&&stomped.DeathForce>1.1f,
                "hard falling stomp kills a healthy ordinary foe with a visible impulse");

            x=Road(1);
            var protectedFoe=Dummy(x.WorldX);
            x.Enemies=new[]{protectedFoe};x.Talker=protectedFoe;x.LineLeft=5;
            x.Height=612-protectedFoe.Top+1;x.velocity=-580;
            x.Tick(dt,0);
            expect(x.Stomps==0&&protectedFoe.Health==8&&protectedFoe.Hop==0,"stomp leaves the active speaker safe");
            Console.WriteLine($"PASS player impact at {fps} fps: multi-target slide, pounce, splash, deck, stomp and protected targets");
        }

        static void FieldImpactChecks(CampaignData data,int fps,Action<bool,string> expect){
            SliceGame Road(string id){
                var g=new SliceGame(data);
                expect(g.Flow.Campaign.JumpToScene(id),"impact scene "+id);
                g.StartRoad();
                return g;
            }
            float dt=1f/fps;
            var x=Road("06.01");
            x.Flow.RestoreSelection("maxim");
            var courier=x.Enemies.Single(e=>e.World==7900&&e.PounceEnabled);
            x.WorldX=x.origin+240;
            courier.World=x.WorldX+250;
            x.Enemies=new[]{courier};
            float life=x.Life;
            x.EnemyStep(courier,x.WorldX,dt);
            expect(courier.PounceWindup,"late courier warning");
            float mark=courier.PounceX;
            for(int i=0;i<fps*2&&courier.PounceImpact==0;i++)x.EnemyStep(courier,mark,dt);
            expect(courier.PounceImpact>0&&x.Life==life-x.Incoming(12+courier.AttackBonus)&&
                x.kickTime>0&&x.StunLeft==0,"warned late impact and first-hit knockback");

            x.Enemies=Array.Empty<Foe>();
            float position=x.WorldX;
            for(int i=0;i<fps*5/4;i++)x.Tick(dt,0);
            expect(position-x.WorldX>55,"late knockback travels away from source");
            var deck=x.ActiveCanopies.First(p=>p.Solid&&p.LiftRange==0&&p.Right<x.goal-180);
            x.WorldX=deck.Right-2;x.Height=deck.Height;
            expect(x.Input("fire")&&x.burst>0,"Maxim queues rounds before stun");
            x.HurtPlayer(16,false,0,x.WorldX-80);
            int rounds=x.MagazineRounds;
            life=x.Life;
            expect(x.StunLeft>0&&x.burst==0&&!x.CanPounce&&!x.Input("jump")&&!x.Input("fire"),"stun cancels queued rounds and locks actions");
            x.HurtPlayer(16,false);
            expect(x.Life==life,"stun invulnerability");
            for(int i=0;i<fps/2;i++)x.Tick(dt,1,true,false);
            expect(x.StunLeft>0&&x.MagazineRounds==rounds&&x.WorldX==deck.Right&&x.Grounded,"held trigger and safe deck edge");
            for(int i=0;i<fps/2;i++)x.Tick(dt,0,true,false);
            expect(x.StunLeft==0&&x.moveTime>0&&x.MoveText=="СНОВА В СТРОЮ"&&x.MagazineRounds<rounds,
                "recovery cue and held trigger resume");
            expect(x.Input("reload")&&x.Input("jump"),"reload and jump return after stun");
            position=x.WorldX;
            x.Tick(dt,1);
            expect(x.WorldX>position&&x.Height>deck.Height&&x.Reloading,"movement and jump during reload");

            x=Road("04.01");
            x.Enemies=Array.Empty<Foe>();x.StationPitOpen=true;
            x.WorldX=x.PitLeft-2;
            x.HurtPlayer(16,false,0,x.WorldX-80);
            for(int i=0;i<fps/2;i++)x.Tick(dt,0);
            expect(x.WorldX<x.PitLeft&&x.WorldX>x.PitLeft-1&&x.Grounded,"knockback stops at an open pit");

            x=Road("09.01");
            courier=x.Enemies.Single(e=>e.PounceEnabled);
            x.WorldX=x.origin+215;
            courier.World=x.WorldX+240;courier.Cooldown=0;
            var support=new Foe((int)x.WorldX+68,0){TacticRole=TacticRank.Regular,TacticHome=x.WorldX+68};
            x.Enemies=new[]{courier,support};
            expect(x.TryStartPounce(courier,x.WorldX,240),"late ground foe can pounce");
            x.StepTactics(support,x.WorldX,dt);
            expect(support.Tactic==TacticPhase.Pursue&&support.World>support.TacticHome,"group holds the landing lane");
            mark=courier.PounceX;
            for(int i=0;i<fps&&courier.Rise<20;i++)x.EnemyStep(courier,mark+125,dt);
            expect(courier.PounceFlight&&courier.PounceX==mark,"landing mark stays fixed after movement");
            float rise=courier.Rise;
            x.Damage(courier,1);
            expect(courier.Health>0&&!courier.PounceFlight&&courier.Rise==rise&&courier.Hop>0,"shot cancels airborne hit without snapping to floor");

            x.Enemies=new[]{new Foe((int)x.WorldX-180,0)};
            x.Facing=1;
            expect(x.Input("pounce")&&x.Facing==1&&x.strikeTarget==null,"free pounce ignores a rear target");
            x.freeStrikeLeft=x.StrikeCooldown=x.velocity=0;
            x.Facing=-1;
            expect(x.Input("pounce")&&x.Pouncing,"player pounce uses facing");
            x.HurtPlayer(16,false);
            expect(!x.Pouncing&&x.StrikeWave==0,"heavy impact cancels player pounce");

            x=Road("09.02");
            x.HurtPlayer(16,false);
            expect(x.kickTime==0&&x.StunLeft==0,"story boss unaffected by route stagger");
            Console.WriteLine($"PASS 104/107: {fps} fps, late impact, held fire, recovery, edges, group warning and pounce cancellation");
        }
    }
}
