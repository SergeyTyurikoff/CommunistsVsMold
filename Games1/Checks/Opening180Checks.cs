#if LONG_LEVELS
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void Opening180Checks(CampaignData data){
            void Expect(bool ok,string message){if(!ok)throw new InvalidOperationException("Opening 180: "+message);}
            SliceGame Road(string scene,float start,string weapon){
                var g=new SliceGame(data);
                Expect(g.Flow.Campaign.JumpToScene(scene),"route "+scene);
                g.Flow.RestoreSelection(weapon);g.WorldX=start;g.Life=100;g.StartRoad();return g;
            }
            foreach(var weapon in new[]{"pistol","obrez","mosin","body"}){
                var test=Road("02.03",3750,weapon=="body"?"mosin":weapon);
                Foe Target(int distance)=>new Foe(3750+distance,0){Health=10,MaxHealth=10,Active=true,Scale=test.FigureScale};
                var first=Target(135);var second=Target(195);var far=Target(415);
                test.Enemies=new[]{second,far,first};
                Expect(test.AimFire(first.World-test.CameraX,weapon=="mosin"?first.Top+10:first.Top+48),weapon+" aimed");
                Expect(first.Health<10&&(first.Health<=0)==(weapon=="mosin"),weapon+" head / body");
                if(weapon=="obrez")Expect(second.Health<10&&far.Health==10,"close fan hits two");
                if(weapon=="pistol")Expect(second.Health==10&&far.Health==10,"pistol stops on first");
            }
            var near=Road("04.02",7360,"mosin");
            var pointBlank=new Foe(7330,Foe.Spitter){Health=8,MaxHealth=8,Active=true,Scale=near.FigureScale,Rise=-37};
            near.Enemies=new[]{pointBlank};
            Expect(near.AimFire(pointBlank.World-near.CameraX,pointBlank.Foot-99*pointBlank.Scale)&&pointBlank.Health==6,"close body aim");
            var sweep=Road("02.03",3750,"pistol");
            var close=new Foe(3790,0){Health=6,Active=true,Scale=sweep.FigureScale};
            sweep.Enemies=new[]{close};
            Expect(sweep.Input("slide"),"slide input");
            for(int i=0;i<5;i++)sweep.Tick(1f/60,1);
            Expect(close.Stagger>0,"slide staggers target");
            var fungus=Road("04.01",220,"pistol");
            fungus.Charge=1;
            Expect(fungus.Input("mutation")&&fungus.Mushroom&&fungus.Mutant&&!fungus.Input("turbo"),"V and T share one activation");
            Console.WriteLine("PASS 189 rifle head/body, pistol, close fan, sweep and shared fungus");
            Foe RifleTarget(SliceGame game,int offset,int hp=10)=>new Foe((int)game.WorldX+offset,0){
                Health=hp,MaxHealth=hp,Active=true,Scale=game.FigureScale
            };
            bool AimAt(SliceGame game,Foe foe,float y)=>game.AimFire(foe.World-game.CameraX,y+game.CameraLift);
            foreach(int side in new[]{-1,1}){
                var rifle=Road("02.03",3750,"mosin");
                var first=RifleTarget(rifle,side*120);
                var upper=RifleTarget(rifle,side*240);
                var body=RifleTarget(rifle,side*300);
                var behind=RifleTarget(rifle,-side*160);
                float y=first.Top+10;
                upper.Rise=rifle.LaunchY-y;
                body.Rise=1.5f*upper.Rise+70;
                rifle.Enemies=new[]{body,upper,behind,first};
                int rounds=rifle.MagazineRounds;
                Expect(AimAt(rifle,first,y)&&first.Health==0&&upper.Health==0&&body.Health==8&&behind.Health==10,
                    "Mosin pierces two heads and a body only in the shot direction "+side);
                Expect(rifle.MagazineRounds==rounds-1&&rifle.ShotNumber==1,"one round for the penetrating shot");
                Expect(SliceStage.Compose(rifle).Count(m=>m.text!=null&&m.text.StartsWith("ХЕДШОТ",StringComparison.Ordinal))==1&&
                    rifle.MoveText=="ХЕДШОТ ×2","one headshot notice with both kills");
                rifle.Enemies=Array.Empty<Foe>();rifle.rushStart=0;rifle.RushLeft=0;
                Expect(rifle.Input("reload")&&rifle.Reloading,"Mosin reload starts after penetrating shot");
                for(int i=0;i<45;i++)rifle.Tick(1f/60,0);
                Expect(rifle.moveTime==0&&rifle.Reloading&&rifle.MagazineRounds==rounds-1,"short notice and unrefilled magazine during reload");
                for(int i=0;i<20;i++)rifle.Tick(1f/60,0);
                Expect(!rifle.Reloading&&rifle.MagazineRounds==rounds,"Mosin reload refills the magazine");
            }
            foreach(bool down in new[]{false,true}){
                var rifle=Road("04.02",7360,"mosin");
                var target=RifleTarget(rifle,0);
                rifle.Height=240;rifle.Enemies=new[]{target};
                float y=down?target.Top+10:rifle.LaunchY-45;
                Expect(AimAt(rifle,target,y)&&target.Health==(down?0:10)&&rifle.HitTarget==down,
                    "vertical Mosin shot down hits, up misses "+down);
                Expect(down?rifle.MoveText=="ХЕДШОТ":rifle.MoveText==null,"single headshot notice only on a kill");
            }
            foreach(bool head in new[]{false,true}){
                var rifle=Road("06.01",900,"mosin");
                var ceiling=rifle.Enemies.First(e=>e.Ceiling);
                ceiling.Health=ceiling.MaxHealth=10;
                rifle.Enemies=new[]{ceiling};
                Expect(AimAt(rifle,ceiling,ceiling.Foot-(head?12:120))&&ceiling.Health==(head?0:8),
                    "inverted ceiling target head and body "+head);
            }
            var hoodRoad=Road("10.01",LastStart("10.01"),"mosin");
            var hood=hoodRoad.Enemies.First(e=>e.Kind==LastKind.Hood);
            hoodRoad.Enemies=new[]{hood}; // One silhouette here. Piercing and the multiplier are checked above.
            bool hoodShot=AimAt(hoodRoad,hood,hood.Foot-155*hood.Scale);
            Expect(hoodShot&&hood.Health==0&&hoodRoad.MoveText=="ХЕДШОТ",
                $"late roadside foe uses its shorter head silhouette: shot={hoodShot}, hp={hood.Health}, text={hoodRoad.MoveText}, rival={hoodRoad.RivalActive}, protected={hoodRoad.Protected(hood)}");
            foreach(bool head in new[]{false,true}){
                var rifle=Road("04.01",220,"mosin");
                rifle.Charge=1;
                Expect(rifle.Input("mutation")&&rifle.ArmedMold,"activate Mushroom with Mosin");
                var first=RifleTarget(rifle,170,head?12:2);
                var second=RifleTarget(rifle,330,head?12:2);
                rifle.Enemies=new[]{second,first};
                if(head)second.Rise=(rifle.LaunchY-first.Top-10)*(second.World-first.World)/(first.World-rifle.WorldX);
                else second.Health=1;
                Expect(AimAt(rifle,first,head?first.Top+10:rifle.LaunchY)&&first.Health==(head?0:1)&&second.Health==0,
                    "Mushroom Mosin pierces heads or wounds a full target and finishes a wounded one "+head);
                Expect(head?rifle.MoveText=="ХЕДШОТ ×2":rifle.MoveText==null,"Mushroom notice counts only headshots");
            }
            foreach(bool early in new[]{false,true})
            foreach(bool mastered in new[]{false,true})
            foreach(bool cursor in new[]{false,true}){
                var pistol=Road(early?"02.03":"04.02",early?3750:3380,"pistol");
                if(mastered)pistol.run.masters|=pistol.MasterBit;
                var target=RifleTarget(pistol,180,30);
                pistol.Enemies=new[]{target};pistol.rushStart=0;pistol.RushLeft=0;
                float y=target.Foot-90*target.Scale;
                if(cursor)pistol.Point(true,target.World-pistol.CameraX,y);
                bool Fire()=>cursor?AimAt(pistol,target,y):pistol.Input("fire");
                int rounds=pistol.MagazineRounds;
                Expect(Fire()&&!Fire(),"pistol fires once and rejects an immediate press");
                for(int i=0;i<60;i++)pistol.Tick(1f/60,0,true,cursor);
                int shots=early?(mastered?4:3):(mastered?7:6);
                Expect(pistol.ShotNumber==shots&&pistol.MagazineRounds==rounds-shots&&target.Health==30-shots,
                    $"slower held pistol early={early} mastered={mastered} cursor={cursor} shots={pistol.ShotNumber}, hp={target.Health}");
            }
            Console.WriteLine("PASS Mosin penetration, vertical and ceiling hits, Mushroom, reload and held pistol");
            var after=Road("03.13",12500,"mosin");
            after.Charge=1;after.StartRoad(); // 03.12 exit grants a full charge before saving.
            var reload=new SliceGame(data);
            Expect(reload.RestoreCheckpoint(after.Checkpoint())&&reload.OnRoad&&reload.Id=="03.13"&&
                reload.HasFungus&&reload.CanRam&&!reload.Mushroom,"checkpoint after tutorial");
            Expect(reload.Input("turbo")&&reload.Mushroom&&!reload.Input("mutation"),"reloaded T and V share charge");
            var style=Road("03.13",12500,"mosin");
            style.squareRoute=3;style.RecordWeaponUse("obrez");style.RecordWeaponUse("mosin");
            style.RecordWeaponUse("mosin");style.Pack.SetPair(1,2);style.StartRoad();
            string frozen=style.Checkpoint();
            Expect(style.Input("fire")&&style.Checkpoint()==frozen,"usage rolls back with current attempt");
            var memory=new SliceGame(data);
            Expect(memory.RestoreCheckpoint(frozen)&&memory.SquareRoute==3&&memory.Pack.Reserve==1&&
                memory.ExportWeaponUsage().SequenceEqual(new[]{0,1,0,2,0,0,0})&&memory.Checkpoint()==frozen,"history, underground route and pair round trip");
            Expect(reload.Enemies.Length>=7,"two formations behind tutorial");
            for(int step=0;step<100&&reload.OnRoad;step++)reload.Tick(1f/60,1);
            Expect(reload.Scattered>=3&&!reload.Lost,"break a formation with the tutorial charge");
            Console.WriteLine("PASS 195/203/204 charge, two formations, checkpoint, weapon history and newspaper");
            var stairs=Road("02.03",3750,"obrez");
            var tower=stairs.ActiveCanopies.First(r=>r.Home==8050&&r.Height>=260);
            foreach(bool broken in new[]{false,true}){
                if(broken)for(int hit=0;hit<3;hit++){
                    stairs.Time+=.5f;
                    stairs.SmashAt(tower.Center,612-tower.Height,10,1);
                }
                Expect(tower.Solid!=broken,"guard support state");
                var guard=new Foe((int)tower.Center,0){Active=true,Rise=tower.Height};
                for(int i=0;i<60*6&&guard.Rise>0;i++)
                    stairs.StepEarlySkywayFoe(guard,tower.Center-430,1f/60);
                Expect(guard.Rise==0,"guard descends to street, broken="+broken);
            }
            var facade=Road("02.03",3750,"obrez");
            facade.HitSkyline(4140,1);
            StageMark Scar()=>SliceStage.Compose(facade).First(m=>m.art=="ruinprint");
            var scar=Scar();
            facade.CameraLift=380;
            var highScar=Scar();
            Expect(Math.Abs(highScar.y-scar.y-380*.115f)<.01f,"ruin and facade share the same lift");
            facade.CameraLift=0;
            facade.WorldX+=160;
            Expect(Math.Abs(Scar().x-scar.x+160*.675f)<.01f,"scar follows printed building");
            facade.WorldX-=160;
            Expect(Math.Abs(Scar().x-scar.x)<.01f,"scar returns with panorama");
            foreach(var item in new[]{("01.05",220),("01.06",2820),("02.02",220),("02.03",3750),("02.08",9900)}){
                var supports=Road(item.Item1,item.Item2,"pistol");
                foreach(var platform in supports.ActiveCanopies){
                    for(int i=0;i<3;i++){
                        supports.Time+=.5f;
                        supports.SmashAt(platform.Center,612-platform.Height,6,1);
                    }
                    Expect(!platform.Solid&&!platform.Contains(platform.Center),"hostile hit removes support "+item.Item1);
                }
            }
            Console.WriteLine("PASS 187 facade lift and backtrack, hostile breakage I-II");
            foreach(string weapon in new[]{"pistol","obrez","mosin"})
            foreach(int side in new[]{-1,1}){
                var pose=Road("02.03",3750,weapon);
                pose.Point(true,pose.X+side*300,410);
                for(int beat=0;beat<=8;beat++){
                    pose.Running=beat>0;
                    pose.Stride=Math.Max(0,beat-1)*40;
                    var layers=SliceStage.Compose(pose);
                    var support=layers.Single(m=>m.art=="run"&&m.l==1336&&m.artTint=="B4A39A");
                    var torso=layers.Single(m=>m.art=="torso");
                    var firingArm=layers.Single(m=>m.art=="arms"&&!m.equipmentIcon);
                    Expect(support.flip==(side<0)&&torso.flip==support.flip&&firingArm.flip==support.flip
                        &&Math.Abs(support.angle-firingArm.angle)>5
                        &&Math.Abs(support.h-49*pose.FigureScale)<.01f
                        &&layers.IndexOf(support)<layers.IndexOf(torso)&&layers.IndexOf(torso)<layers.IndexOf(firingArm),
                        weapon+" separate shoulders, stride "+beat+" direction "+side);
                }
            }
            Console.WriteLine("PASS 188 armed poses: 3 weapons, 2 directions, idle and 8 strides");
            var leap=Road("02.03",3750,"obrez");
            var bindings=new GameSession(data);
            var victim=new Foe(3950,Foe.Courier){Active=true};
            leap.Enemies=new[]{victim};
            int hp=victim.Health;
            Expect(leap.Input(bindings.Physical('X'))&&leap.Pouncing,"X pounce");
            for(int i=0;i<60&&leap.Pouncing;i++)leap.Tick(1f/60,0);
            Expect(victim.Health<hp&&leap.StrikeCount>0,"X hit");
            Expect(leap.Input(bindings.Physical('F'))&&leap.ShotNumber>0,"F shot");
            var aim=Road("02.02",100,"obrez");
            Expect(aim.Input("fire")&&!aim.LessonHit,"distant shot misses lesson target");
            aim=Road("02.02",LessonTargetX-220,"obrez");
            Expect(aim.Input("fire")&&aim.LessonHit,"near shot hits lesson target");
            var legacyBindings=new GameSession(data,"G5|90|1|0|0||ADWS!XEQTRIBCMVH||||~");
            Expect(legacyBindings.Bindings.StartsWith("ADWS!XEQTRIBCMVH")&&legacyBindings.Physical('X')=="fire"&&
                legacyBindings.Physical(legacyBindings.StrikeKey)=="pounce"&&legacyBindings.StrikeKey!='X',"preserve custom 190 bindings");
            var input=new GameSession(data);
            Expect(input.Physical('F')=="fire"&&input.Physical('X')=="pounce"&&input.Physical('!')==null&&input.FireKey=='F',"first chapters separate F, X, Shift");
            Expect(input.Game.Input("chapter6"),"later chapter");
            Expect(input.Physical('F')=="fire"&&input.Physical('X')=="pounce"&&input.Physical('!')=="dash"&&input.FireKey=='F',"late bindings unchanged");
            var g=Road("01.05",220,"");
            Expect(g.EarlyInstruction&&SliceStage.Compose(g).Any(m=>m.action=="closeControls"),"instruction has actual close action");
            Expect(g.Input("closeControls")&&!g.EarlyInstruction,"close instruction");
            float x=g.WorldX;g.SprintHeld=false;g.Tick(.1f,1);float walk=g.WorldX-x;
            x=g.WorldX;g.SprintHeld=true;g.Tick(.1f,1);float run=g.WorldX-x;
            x=g.WorldX;g.SprintHeld=false;g.Tick(.1f,1);float walkAgain=g.WorldX-x;
            Expect(run>walk*1.35f&&Math.Abs(walkAgain-walk)<1,"held run and release, no dash");
            Expect(g.Input("jump"),"ordinary jump");g.Tick(.1f,-1);
            Expect(g.Height>0&&g.Facing<0&&SliceStage.Compose(g).Any(m=>m.art=="run"&&m.l==1024&&m.t==0&&m.flip),"complete unarmed left pose");
            g.Tick(.10f,1);
            var unarmed=SliceStage.Compose(g);
            Expect(g.Height>0&&unarmed.Any(m=>m.art=="run"&&m.l==1024&&m.t==0&&!m.flip)
                &&!unarmed.Any(m=>m.art=="torso"||m.art=="arms"),"complete right pose, no premature weapon");

            g=Road("02.03",3750,"obrez");
            float reach=g.RoadReach;Expect(reach==380,"short obrez range");
            g.Flow.RestoreSelection("pistol");Expect(g.RoadReach==880&&g.ShotHold>=.20f,"pistol cadence and range");
            g.Flow.RestoreSelection("obrez");
            Expect(g.Input("jump"),"armed jump");g.Tick(.1f,-1);
            var airborne=SliceStage.Compose(g);
            Expect(airborne.Any(m=>m.art=="run"&&m.l==1336&&m.artTint=="B4A39A"&&m.flip)&&airborne.Any(m=>m.art=="torso"&&m.flip)&&airborne.Any(m=>m.art=="arms"&&m.flip),"armed left airborne body and weapon separate");

            void ShotSupport(SliceGame game,Canopy deck,bool soil=false){
                var visited=new HashSet<Canopy>();bool pit=false;
                float px=soil?(game.PitLeft+game.PitRight)*.5f:deck.Center;
                float py=soil?612:612-deck.Height;
                // Eight overlapping samples, representing one accepted shot,
                // must never be treated as eight distinct impacts.
                for(int i=0;i<8;i++)game.DamageEarlySupports(px,py,9,1,game.EarlyShotDamage,visited,ref pit);
            }
            foreach(string weapon in new[]{"obrez","pistol"}){
                g=Road("02.03",3750,weapon);
                var deck=g.ActiveCanopies.First(d=>d.StationBreakable);
                int hits=weapon=="obrez"?3:4;
                for(int i=1;i<hits;i++){
                    ShotSupport(g,deck);
                    Expect(deck.Solid&&deck.EarlySupportDamage==i*g.EarlyShotDamage,weapon+" one hit despite eight samples");
                }
                ShotSupport(g,deck);
                Expect(!deck.Solid&&deck.EarlySupportDamage==EarlyDeckLimit,weapon+" exact platform threshold");
                for(int i=1;i<hits*2;i++){
                    ShotSupport(g,deck,true);
                    Expect(!g.StationPitOpen&&g.EarlyPitDamage==i*g.EarlyShotDamage,weapon+" stronger soil");
                }
                ShotSupport(g,deck,true);
                Expect(g.StationPitOpen&&g.EarlyPitDamage==EarlyPitLimit,"soil opens at larger threshold");
                float px=(g.PitLeft+g.PitRight)*.5f;g.Height=StationPitBottom;int before=g.Coins;
                g.StepFixtures(px,.01f);g.StepFixtures(px,.01f);
                Expect(g.EarlyPitCollected&&g.Coins==before+8,"one accessible cache reward");
            }
            // Exercise the real accepted click-to-fire route, including the
            // actual magazine/reload state and ray sampling, not just the helper.
            foreach(string weapon in new[]{"obrez","pistol"}){
                g=Road("02.03",3750,weapon);g.Enemies=Array.Empty<Foe>();g.rushStart=0;g.RushLeft=0;
                var deck=g.ActiveCanopies.First(d=>d.StationBreakable);
                g.WorldX=deck.Center-180;
                int hits=weapon=="obrez"?3:4;
                for(int shot=1;shot<=hits;shot++){
                    int before=g.ShotNumber;
                    int magazine=g.MagazineRounds;
                    Expect(g.AimFire(deck.Center-g.CameraX,612-deck.Height+g.CameraLift),"actual aimed platform shot "+weapon);
                    Expect(g.MagazineRounds==magazine-1,"one round per deck shot "+weapon);
                    Expect(g.ShotNumber==before+1&&deck.EarlySupportDamage==shot*g.EarlyShotDamage&&deck.Solid==(shot<hits),"actual platform shot count "+weapon);
                    for(int i=0;i<120&&(g.Flash||g.Reloading||g.Switching);i++)g.Tick(.05f,0);
                }
                g=Road("02.03",3750,weapon);g.Enemies=Array.Empty<Foe>();
                // This is a geometry fixture, not a rush encounter. Otherwise
                // the active reinforcement scheduler repopulates Enemies during
                // reload and a legitimate foe interception masks the soil hit.
                g.rushStart=0;g.RushLeft=0;
                g.WorldX=g.PitLeft-120;
                for(int shot=1;shot<=hits*2;shot++){
                    int before=g.ShotNumber;
                    Expect(g.AimFire((g.PitLeft+g.PitRight)*.5f-g.CameraX,612+g.CameraLift),"actual aimed soil shot "+weapon);
                    Expect(g.ShotNumber==before+1&&g.EarlyPitDamage==shot*g.EarlyShotDamage&&g.StationPitOpen==(shot==hits*2),$"actual soil shot count {weapon} shot={shot} damage={g.EarlyPitDamage} open={g.StationPitOpen} shotnum={g.ShotNumber}/{before} impact={g.ImpactX+g.CameraX},{g.ImpactY} launch={g.LaunchY} x={g.WorldX} y={g.Height} pit={g.PitLeft}/{g.PitRight}");
                    for(int i=0;i<120&&(g.Flash||g.Reloading||g.Switching);i++)g.Tick(.05f,0);
                }
            }

            g=Road("02.03",3750,"obrez");
            var enemyDeck=g.ActiveCanopies.First(d=>d.StationBreakable);
            for(int i=0;i<3;i++){
                g.Time=i*.5f;
                g.SmashAt(enemyDeck.Center,612-enemyDeck.Height,10,1);
                g.SmashAt(enemyDeck.Center,612-enemyDeck.Height,10,1);
                Expect(enemyDeck.EarlySupportDamage==(i+1)*4,"generic enemy/world impact not every sample");
            }
            Expect(!enemyDeck.Solid,"enemy/world destruction shared path");

            foreach(int side in new[]{-1,1}){
                g=Road("02.03",3750,"pistol");g.Enemies=Array.Empty<Foe>();g.rushStart=0;g.RushLeft=0;
                g.WorldX=(g.PitLeft+g.PitRight)*.5f;g.StationPitOpen=true;g.Height=StationPitBottom;
                g.OpenPitSteps();
                float edge=side<0?g.PitLeft:g.PitRight;
                int landings=0;
                for(int n=0;n<220&&g.Height<0;n++){
                    if(g.Grounded){landings|=1<<g.DepthIndex;Expect(g.Input("jump"),"pit jump");}
                    g.Tick(1f/60,(g.WorldX-edge)*side<67?side:0);
                }
                Expect(landings==14,"square pit landings "+side);
                Expect(g.Height>=0&&!g.WithinStationPit(g.WorldX)&&(side<0?g.WorldX<g.PitLeft:g.WorldX>g.PitRight),"pit exit "+side);
            }

            g=Road("02.03",3750,"obrez");g.WorldX=g.StoreWorld;g.Coins=100;g.drinks=1;
            Expect(g.Input("secret")&&g.StoreOpen,"open E");
            Expect(g.Input("sellWater")&&g.Drinks==0&&g.Coins==104&&!g.Input("sellWater"),"one actual water sale");
            Expect(g.Input("buyRareHerbs"),"buy rare");int balance=g.Coins;
            Expect(g.Input("sellRareHerbs")&&!g.HasRare(RareHerbs)&&g.Coins==balance+14&&!g.Input("sellRareHerbs"),"one owned rare sale");
            g.Coins=CoinLimit;g.drinks=1;
            Expect(!g.Input("sellWater")&&g.Drinks==1&&g.Coins==CoinLimit,"coin cap prevents item loss");
            Expect(g.Input("secret")&&!g.StoreOpen,"E closes store");

            g=new SliceGame(data);Expect(g.Flow.Campaign.JumpToScene("01.06"),"car scene");
            g.Time=1f;float high=SliceStage.Compose(g).First(m=>m.art=="opening181"&&m.l==412).x;
            g.Time=.15f;float entering=SliceStage.Compose(g).First(m=>m.art=="opening181"&&m.l==412).x;
            Expect(entering>high,"car enters diagonally");g.Time=1f;
            Expect(SliceStage.Compose(g).Any(m=>m.spokenText=="Ага, попался! Держи пулю!"),"Doc line");
            Expect(!g.Input("next"),"car beat cannot skip needed cue");
            g.Time=3.2f;Expect(g.Input("next"),"explosion beat");
            g.Time=1.7f;Expect(SliceStage.Compose(g).Any(m=>m.spokenText=="Чиво??"||m.text=="Чиво??"),"reaction");
            g.Time=2.3f;Expect(g.Input("next"),"pickup beat");
            Expect(!g.Input("next"),"pickup before proceeding");
            g.Time=2f;Expect(SliceStage.Compose(g).Any(m=>m.art=="poses"&&m.l==1059),"held after pickup");

            g=new SliceGame(data);Expect(g.Flow.Campaign.JumpToScene("01.09"),"morph");
            g.Time=.5f;Expect(SliceStage.Compose(g).Any(m=>m.art=="officer"&&m.l==767),"normal before morph");
            g.Time=1.5f;Expect(SliceStage.Compose(g).Any(m=>m.art=="officer"&&m.l==1518),"mold after morph");
            g=new SliceGame(data);Expect(g.Flow.Campaign.JumpToScene("01.11"),"title scene");g.Beat=1;g.Time=4.9f;
            Expect(g.BeatDuration==5&&!g.Input("next")&&SliceStage.Compose(g).Any(m=>m.art=="cover"),"five seconds menu cover");
            foreach(var (time,remaining) in new[]{(.01f,3),(.72f,2),(1.2f,1),(2f,0)}){
                g.Time=time;
                Expect(SliceStage.Compose(g).Count(m=>m.paper=="190E0B"&&m.polygon!=null)==remaining,
                    "opening title reveals one row at a time");
            }
            g=new SliceGame(data);Expect(g.Flow.Campaign.JumpToScene("02.01"),"chapter 2 goals");
            Expect(SliceStage.Compose(g).Any(m=>m.spokenText!=null&&m.spokenText.Contains("похмелье")),"hangover first");
            g.Beat=3;
            foreach(var pair in new[]{(.1f,1),(1.2f,2),(2.2f,3)}){
                g.Time=pair.Item1;
                Expect(SliceStage.Compose(g).Count(m=>m.text!=null&&new[]{"1. ","2. ","3. "}.Any(p=>m.text.StartsWith(p)))==pair.Item2,"gradual separate goals");
            }
            Console.WriteLine("PASS opening 180: controls, separate art, one shot per support, exact 3/4, soil/cache, sale, staged car, title, goals");
        }
    }
}
#endif
