#if LONG_LEVELS
using System;
using System.Linq;
namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void DeepChecks(CampaignData data)
        {
            void Require(bool ok,string part){if(!ok)throw new Exception("184 "+part);}
            SliceGame Street(){
                var g=new SliceGame(data);
                Require(g.Flow.Campaign.JumpToScene("02.08"),"square");
                g.Flow.RestoreSelection("pistol");g.WorldX=9900;g.Life=100;g.StartRoad();
                g.Enemies=Array.Empty<Foe>();
                return g;
            }
            foreach(string stage in new[]{"02.03","02.08"}){
                var session=new GameSession(data);
                session.Advance(.02f,0,"new",null,0,0,false);
                var game=session.Game;
                Require(game.Flow.Campaign.JumpToScene(stage),"score scene");
                game.WorldX=stage=="02.03"?3750:9900;
                game.StartRoad();
                Require(session.Music==(stage=="02.03"?"g1_metal_furnace":"g1_metal_fault"),"new metal on "+stage);
            }
            foreach(int fps in new[]{15,30,60}){
                float dt=1f/fps;
                foreach(bool up in new[]{false,true}){
                    var g=Street();
                    if(up){
                        g.WorldX=Hatch;Require(g.Input("secret")&&g.InVault,"grate");
                        for(int i=0;i<2*fps;i++)g.Tick(dt,0);
                    }
                    g.WorldX=g.Giant.At-136;
                    var mix=new Soundscape();mix.Sample(g);
                    float start=g.WorldX;
                    for(int i=0;i<fps&&!g.Flying;i++)g.Tick(dt,0);
                    Require(g.Flying&&g.Slams==1&&g.Time>=.5f,"windup "+up+" "+g.WorldX+" "+g.Height);
                    Require(mix.Sample(g)?.Contains("g1_fx_fist")==true,"impact sound");
                    float t=g.Time,peak=0,life=g.Life;
                    g.Tick(0,1);
                    Require(t==g.Time&&!g.Input("jump"),"flight lock");
                    for(int i=0;i<fps*3&&g.Flying;i++){
                        g.Tick(dt,0);
                        peak=Math.Max(peak,g.Height);
                        Require(g.Height-g.CameraLift<=300,"tracking");
                    }
                    Require(!g.Flying&&g.Grounded&&Math.Abs(g.Life-life)<.1f&&g.Slams==1,$"one contact {g.Flying} {g.Height} {g.Grounded} {g.Life} {life} {g.Slams}");
                    Require(up?Math.Abs(peak-1440)<1:Math.Abs(start-g.WorldX-2560)<.1f,"range "+peak+" "+g.WorldX);
                    Require(g.Input("jump"),"control after landing");
                    Console.WriteLine($"PASS 184 {fps} fps: dx={start-g.WorldX} peak={peak}");
                }
                foreach(bool up in new[]{false,true}){
                    var duel=Street();
                    if(up){
                        duel.WorldX=Hatch;
                        Require(duel.Input("secret"),"vault duel");
                        for(int i=0;i<fps;i++)duel.Tick(dt,0);
                    }
                    duel.WorldX=duel.Giant.At-690;
                    Require(SliceStage.Compose(duel).Any(m=>m.art==(up?"g1miner":"g1bruiser")&&m.h>440),"224 titan wall silhouette");
                    int coins=duel.Coins;
                    int shots=0;
                    while(duel.Giant.Hp>0&&shots<16){
                        bool fired=duel.AimFire(duel.Giant.At-duel.CameraX,shots==0?184:366);
                        Require(fired,$"weak spot up={up}, shot={shots}, life={duel.Life}, x={duel.WorldX}, height={duel.Height}, rounds={duel.MagazineRounds}, flash={duel.Flash}, reload={duel.Reloading}, scene={duel.Id}");
                        shots++;
                        if(shots==1)Require(duel.Giant.Hp>0&&duel.Giant.Hp<duel.Giant.MaxHp,"sturdy giant reacts to hit");
                        for(int j=0;j<fps*3/2;j++)duel.Tick(dt,0);
                    }
                    Require(duel.Giant.Hp==0&&shots>3&&duel.Coins==coins+6,"giant drops");
                    duel.Input("fire");
                    Require(duel.Coins==coins+6,"no second payout");
                }
                var slideTest=Street();
                slideTest.WorldX=slideTest.Giant.At-230;
                for(int i=0;i<fps&&slideTest.Giant.Wind<.76f;i++)slideTest.Tick(dt,0);
                Require(slideTest.Input("slide"),"slide");
                for(int i=0;i<fps/2;i++)slideTest.Tick(dt,0);
                Require(!slideTest.Flying&&slideTest.Slams==1,"duck");
                var route=Street();
                route.WorldX=11500;
                for(int i=0;i<8;i++){
                    bool pit=false;
                    route.DamageEarlySupports(route.WorldX,612,12,1,3,new System.Collections.Generic.HashSet<Canopy>(),ref pit);
                }
                for(int i=0;i<fps;i++)route.Tick(dt,0);
                Require(route.InVault&&route.InDrain&&route.Giant==null,"automatic fall through broken ground");
                Require(route.PitSteps.Length==0,"drain grate leaves the shaft clear");
                var branch=Street();
                branch.WorldX=Hatch;
                Require(branch.Input("secret")&&!branch.InDrain,"main tunnel via hatch");
                branch.WorldX=PumpX;branch.Height=branch.velocity=0;
                Require(branch.Input("secret")&&branch.InDrain,"down via pump");
                var lower=branch.ActiveCanopies;
                branch.WorldX=1120;branch.Height=249;branch.velocity=0;
                int cache=branch.Coins;
                branch.Tick(dt,0);
                Require(branch.DrainPrize&&branch.Coins==cache+18,"drain bonus");
                branch.WorldX=PumpX;branch.Height=branch.velocity=0;
                Require(branch.Input("secret")&&!branch.InDrain&&branch.Giant!=null,"pump returns");
                branch.WorldX=PumpX;branch.Height=branch.velocity=0;
                Require(branch.Input("secret")&&branch.ActiveCanopies==lower,"same drain");
                branch.WorldX=1120;branch.Height=249;branch.velocity=0;
                branch.Tick(dt,0);
                Require(branch.Coins==cache+18,"no duplicate bonus");
                branch.WorldX=VaultEnd;branch.Height=branch.velocity=0;branch.Ammo=0;
                foreach(var deck in lower)deck.StationBrokenAt=branch.Time;
                Require(branch.Input("jump"),"drain exit jump");
                for(int n=0;n<fps/3;n++)branch.Tick(dt,0);
                Require(branch.Input("jump"),"drain exit second jump");
                for(int n=0;n<fps&&branch.InVault;n++)branch.Tick(dt,0);
                Require(!branch.InDrain&&!branch.InVault&&branch.WorldX==11960,"right exit");
                var wreck=Street();
                wreck.WorldX=Hatch;
                Require(wreck.Input("secret"),"vault for death");
                wreck.Life=0;
                Require(wreck.Lost&&wreck.Input("retry")&&!wreck.InVault&&wreck.WorldX==9900,"death underground");
                Console.WriteLine($"PASS 187 {fps} fps: fall, two galleries, pump, cache, death, right shaft without platforms");
                var saved=new SliceGame(data);
                Require(saved.RestoreCheckpoint(route.Checkpoint())&&!saved.InVault&&saved.WorldX==9900,"surface checkpoint");
                for(int i=0;i<fps;i++)route.Tick(dt,0);
                route.Ammo=0;
                Require(route.InDrain&&route.Grounded,"drain landing");
                var sound=new Soundscape();sound.Sample(route);
                foreach(var deck in route.ActiveCanopies)
                    route.SmashAt(deck.Center,612-deck.Height,35,1);
                for(int i=0;i<2;i++){
                    for(int j=0;j<fps;j++)route.Tick(dt,0);
                    foreach(var deck in route.ActiveCanopies)
                        route.SmashAt(deck.Center,612-deck.Height,35,1);
                }
                Require(route.ActiveCanopies.All(d=>!d.Solid)&&sound.Sample(route)?.Contains("g1_fx_crush")==true,"collapse");
                void Exit(bool forward){
                    Require(route.Input("jump"),"start jump");
                    for(int i=0;i<fps/3;i++)route.Tick(dt,0);
                    Require(route.Input("jump"),"air jump");
                    for(int i=0;i<fps&&route.InVault;i++)route.Tick(dt,0);
                    Require(!route.InVault&&route.WorldX==(forward?11960:route.PitLeft-95),"exit");
                }
                Exit(false);
                route.WorldX=Hatch;route.Height=0;route.velocity=0;
                Require(route.Input("secret")&&route.InVault,"re-enter");
                route.WorldX=2520;route.Height=266;
                int before=route.Coins;
                route.Tick(dt,0);
                Require(route.VaultPrize&&route.Coins==before+12,"high route cache");
                route.Tick(dt,0);
                Require(route.Coins==before+12,"cache once");
                route.WorldX=VaultEnd;
                for(int i=0;i<fps;i++)route.Tick(dt,0);
                Exit(true);
                Require(route.Input("retry")&&!route.InVault&&!route.Flying&&route.WorldX==9900,"retry");
                Console.WriteLine($"PASS 184 {fps} fps: cue, evade, pit, collapse, double jump, both exits, retry, save");
                VerticalCombatChecks(data,fps);
                PitTierChecks(data,fps);
            }
            EncounterRoleChecks(data);
        }

        static SliceGame DeepRoad(CampaignData data,string id,int start)
        {
            var g=new SliceGame(data);
            if(!g.Flow.RestoreCheckpoint(id,"pistol",false,false))throw new Exception("road "+id);
            g.WorldX=start;
            g.Life=100;
            g.StartRoad();
            return g;
        }

        static void PitTierChecks(CampaignData data,int fps)
        {
            float dt=1f/fps;
            foreach(var (id,start) in new[]{("01.06",GalleryEnd),("04.02",3380),
                ("06.01",220),("09.03",LastStart("09.03")),("10.03",LastStart("10.03"))})
            foreach(int side in new[]{-1,1})
            {
                void Require(bool ok,string part){
                    if(!ok)throw new Exception($"pit {id}, {fps} fps, direction {side}: {part}");
                }
                var g=DeepRoad(data,id,start);
                g.rushStart=g.RushLeft=0;
                g.roadPacks=3;
                float middle=(g.PitLeft+g.PitRight)*.5f;
                float edge=side<0?g.PitLeft:g.PitRight;
                var courier=new Foe((int)middle-12,Foe.Courier){Active=true,Stagger=5f};
                var brute=new Foe((int)middle+12,Foe.Brute){Active=true,Stagger=5f};
                g.Enemies=new[]{courier,brute};
                g.WorldX=edge-side*24f;
                Require(g.HasStationPit&&g.Grounded&&g.Height==0f&&g.PitSteps.Length==0,"intact road");
                bool hit=false;
                g.DamageEarlySupports(middle,612f,9f,side,EarlyPitLimit,null,ref hit);
                Require(hit&&g.StationPitOpen&&g.PitSteps.Length>=4&&g.PitSteps.Select(p=>p.Height).Distinct().Count()==2&&
                    g.PitSteps.All(step=>step.Solid&&step.Height>g.PitBottom&&step.Height<0f&&!step.Contains(middle)),
                    "collapse exposes two tiers of ledges and an open shaft");
                if(g.HasDeepPit)
                    Require(g.PitBottom<=StationPitBottom-30f&&g.DeepPitWarning,"deeper shaft with warning");
                var ledge=g.PitSteps.First(step=>step.Contains(g.WorldX));
                for(int i=0;i<fps*3/4;i++)g.Tick(dt,0);
                Require(g.Grounded&&g.Height==ledge.Height&&courier.Rise==g.PitBottom&&brute.Rise==g.PitBottom,
                    "player lands on the ledge while foes fall in the center");
                Require(courier.Health==courier.MaxHealth&&brute.Health==brute.MaxHealth&&
                    g.CameraLift<0f&&612f-g.Height+g.CameraLift<=620.01f,"fall is safe and stays in frame");

                var marks=SliceStage.Compose(g,false);
                Require(marks.Any(m=>m.paper=="C69C73"&&Math.Abs(m.x-(ledge.Left-g.CameraX))<.01f&&
                    Math.Abs(m.y-(612f-ledge.Height+g.CameraLift))<.01f),"drawn ledge matches the collision surface");
                int collapses=g.Collapses, coins=g.Coins;
                for(int i=0;i<6;i++)g.SmashAt(ledge.Center,612f-ledge.Height,9f,side);
                Require(g.PitSteps.All(step=>step.Solid)&&g.Collapses==collapses&&g.Coins==coins,
                    "support damage leaves both ledges intact");

                if(g.HasDeepPit){
                    for(int i=0;i<fps&&g.DeepPitWarning;i++)g.Tick(dt,0);
                    Require(!g.DeepPitWarning&&g.Enemies.Length==4,"original cave group arrives once after the warning");
                }
                g.Enemies=Array.Empty<Foe>();
                Require(g.Input("jump"),"jump from the ledge");
                for(int i=0;i<fps&&((g.WorldX-edge)*side<50f||g.Height<0);i++)g.Tick(dt,side);
                Require((g.WorldX-edge)*side>=50f&&g.Height>=0f,"ledge is a usable step to the road");

                g.WorldX=middle;
                g.Height=g.velocity=0f;
                for(int i=0;i<fps;i++)g.Tick(dt,0);
                Require(g.Enemies.Length==0&&g.Grounded&&g.Height==g.PitBottom&&
                    Math.Abs(g.CameraLift-g.PitBottom)<1f,"fall to the floor, stable camera, no repeated group");
                if(g.EarlyControls){
                    Require(g.EarlyPitCollected&&g.Coins==coins+8,"floor cache is reachable");
                    g.Tick(dt,0);
                    Require(g.Coins==coins+8,"floor cache pays once");
                }
                for(int i=0;i<fps*4&&((g.WorldX-edge)*side<55f||g.Height<0);i++){
                    if(g.Grounded&&g.Height<0f)Require(g.Input("jump"),"jump from a grounded lower tier");
                    float before=g.WorldX;
                    g.Tick(dt,(g.WorldX-edge)*side>65?0:side);
                    Require(Math.Abs(g.WorldX-before)<=850f*dt+.05f&&
                        (g.InCellar(g.WorldX)||g.Height>=0f),"swept movement through the lip");
                }
                Require((g.WorldX-edge)*side>=50f&&g.Height>=0f&&!g.Lost,"grounded-jump autopilot gets back to the road");

                g.WorldX=edge+side*300f;
                g.Enemies=new[]{courier,brute};
                courier.Stagger=brute.Stagger=0f;
                bool Escaped(Foe foe)=>(foe.World-edge)*side>40f&&foe.Rise==0f&&foe.Hop==0f;
                for(int i=0;i<fps*4&&(!Escaped(courier)||!Escaped(brute));i++){
                    g.Tick(dt,0);
                    Require(g.Enemies.All(foe=>g.WithinStationPit(foe.World)||foe.Rise>=0f),
                        "foe exits respect both walls");
                }
                Require(Escaped(courier)&&Escaped(brute),"regular foes can follow the player back up");
                Require(g.Input("retry")&&!g.StationPitOpen&&g.PitSteps.Length==0&&g.CameraLift==0f,
                    "retry restores the road and camera");
            }
            Console.WriteLine($"PASS pit tiers at {fps} fps: ledges, falls, camera, cache, both exits and retry");
        }

        static void VerticalCombatChecks(CampaignData data,int fps)
        {
            void Require(bool ok,string part){if(!ok)throw new Exception($"193–202 {fps} fps: {part}");}
            float dt=1f/fps;
            void Until(SliceGame g,Func<bool> done,int seconds,int axis=0){
                for(int i=0;i<fps*seconds&&!done();i++)g.Tick(dt,axis);
            }

            var g=DeepRoad(data,"02.03",3750);
            Require(g.MustClear&&g.ClearGoal>0&&g.Enemies.Take(3).Select(e=>e.World)
                .SequenceEqual(new[]{4350f,4890f,5100f}),"opening three and mandatory clear");
            var deck=g.ActiveCanopies.Single(d=>d.Home==8050&&d.Height>=400);
            var guard=g.Enemies.Single(e=>e.SkywayGuard);
            Require(deck.StationBreakable&&guard.Rise==deck.Height&&g.ActiveCanopies.Any(d=>d.Home==8050&&d.Height==240),
                "bridge, lower span and guard");
            g.Enemies=new[]{guard};
            g.rushStart=0;
            g.WorldX=deck.Right+2f;
            Until(g,()=>guard.SkywayTell>0f,1);
            Require(guard.SkywayTell>0f&&guard.SkywayLanding==0f,"drop warning and ground target");
            float life=g.Life;
            Until(g,()=>guard.Slam>0f,2);
            Require(guard.Rise==0&&guard.Slam>0f&&g.Life<life,
                $"plunge hits the marked tier ({guard.World}, {guard.Rise}; {g.WorldX}, {g.Height}; life {life} → {g.Life})");

            g=DeepRoad(data,"02.03",3750);
            guard=g.Enemies.Single(e=>e.SkywayGuard);
            deck=g.ActiveCanopies.Single(d=>d.Home==8050&&d.Height>=400);
            g.Enemies=new[]{guard};
            g.rushStart=0;
            g.WorldX=deck.Left-104f;
            life=g.Life;
            Until(g,()=>g.WorldX>deck.Right+190f,2,1);
            Require(g.WorldX>deck.Right+190f&&g.Height==0f&&g.Life>life-3f,"lower bypass at running pace");

            g=DeepRoad(data,"02.03",3750);
            guard=g.Enemies.Single(e=>e.SkywayGuard);
            deck=g.ActiveCanopies.Single(d=>d.Home==8050&&d.Height>=400);
            g.Enemies=new[]{guard};
            g.rushStart=0;
            g.WorldX=deck.Right+2f;
            Until(g,()=>guard.SkywayTell>0f,1);
            bool pit=false;
            g.DamageEarlySupports(deck.Home,612f-deck.Height,9f,1,EarlyDeckLimit,null,ref pit);
            Until(g,()=>guard.Rise<deck.Height,1);
            Require(!deck.Solid&&guard.Rise<deck.Height&&guard.SkywayTell==0f&&!guard.SkywayStrike,
                "support collapse cancels the plunge and drops the guard");

            g=DeepRoad(data,"02.03",3750);
            var lower=g.ActiveCanopies.Single(d=>d.Home==8050&&d.Height==240f);
            deck=g.ActiveCanopies.Single(d=>d.Home==8050&&d.Height>=400f);
            var target=new Foe((int)lower.Home,1){Rise=lower.Height,Scale=StreetScale,Stagger=10f};
            g.Enemies=new[]{target};
            g.rushStart=0;
            g.WorldX=deck.Home;g.Height=deck.Height;
            Require(g.Input("slide"),"use the normal drop from the bridge");
            Until(g,()=>g.Stomps>0,1);
            Require(g.Stomps==1&&target.Health<target.MaxHealth,"player can attack from the upper tier");

            var square=DeepRoad(data,"02.08",9900);
            var sniper=square.Enemies.Single(e=>e.Strain==FoeStrain.Sniper);
            Require(sniper.SkywayGuard&&sniper.Rise>=400f&&square.ActiveCanopies.Any(d=>d.Home==11045&&d.Height==258),
                $"square's high firing position and reversible lower span ({sniper.World}, {sniper.Rise}; "+
                string.Join(", ",square.ActiveCanopies.Where(d=>Math.Abs(d.Home-11045)<250).Select(d=>$"{d.Home}/{d.Height}/{d.Link}"))+")");
            square.Enemies=new[]{sniper};
            square.WorldX=sniper.World-465f;
            Until(square,()=>sniper.Windup>0f,1);
            float mark=sniper.MarkX;
            Require(sniper.Windup>0f&&SliceStage.Compose(square).Any(m=>m.text=="УЙДИТЕ С ЛИНИИ"),"sniper warning");
            life=square.Life;
            Until(square,()=>sniper.OrbTime>0f,2,-1);
            Require(sniper.OrbTime>0f&&sniper.MarkX==mark,"telegraphed shot keeps its aim");
            for(int i=0;i<fps;i++)square.Tick(dt,-1);
            Require(square.Life>life-3f,"moving under the bridge evades the shot");

            var titan=DeepRoad(data,"02.08",9900);
            titan.Enemies=Array.Empty<Foe>();
            titan.WorldX=titan.Giant.Home-540f;
            float bait=titan.PitRight-60f;
            for(int i=0;i<fps*12&&titan.Giant.Wind==0f;i++)
                titan.Tick(dt,titan.WorldX>bait&&titan.Giant.At-titan.WorldX<620f?-1:0);
            Require(titan.Giant.Wind>0f&&titan.TitanAimsAtGrate&&!titan.StationPitOpen&&
                SliceStage.Compose(titan).Any(m=>m.text=="УЙДИТЕ ИЗ-ПОД УДАРА"),"lure from the usual spawn to the grate");
            var within=new Foe((int)titan.PitRight+35,1){Stagger=10f};
            var outside=new Foe((int)titan.PitLeft-90,1){Stagger=10f};
            titan.Enemies=new[]{within,outside};
            Until(titan,()=>titan.Giant.Wind>=.48f,1);
            Require(titan.Input("slide"),"slide out of the committed swing");
            Until(titan,()=>titan.StationPitOpen,1);
            Require(titan.StationPitOpen&&!titan.Flying&&within.Health==0&&outside.Health==outside.MaxHealth&&titan.Slams==1,
                "grate breaks, ally in lane is hit, ally outside is safe");
            Until(titan,()=>titan.InVault,2,1);
            Require(titan.InVault&&titan.InDrain,"broken grate falls into the original waterway");

            titan.WorldX=VaultCrack-85f;
            titan.Height=titan.velocity=0f;
            Until(titan,()=>titan.WorldX>VaultCrack+47f,1,1);
            Require(!titan.InVaultAlcove,"walking past the crack keeps the old route");
            titan.WorldX=VaultCrack-85f;
            titan.Facing=1;
            Require(titan.Input("slide"),"discover the alcove with the normal slide");
            Until(titan,()=>titan.InVaultAlcove,1);
            Require(titan.InVaultAlcove&&titan.Enemies.Single()==titan.VaultMimic,"optional mimic");
            var mimic=titan.VaultMimic;
            int coins=titan.Coins;
            Until(titan,()=>!titan.InVaultAlcove,2,-1);
            Require(titan.InDrain&&!titan.InVaultAlcove&&mimic.Health==mimic.MaxHealth&&titan.Coins==coins,
                "leave without fighting");
            titan.WorldX=VaultCrack-85f;
            titan.Facing=1;
            Require(titan.Input("slide"),"return for the mimic");
            Until(titan,()=>titan.InVaultAlcove,1);
            bool AimAtMimic()=>titan.AimFire(mimic.World-titan.CameraX,515f);
            Require(AimAtMimic()&&mimic.Health==mimic.MaxHealth&&titan.Coins==coins,"closed shell denies damage");
            titan.Life=55f;
            Until(titan,()=>titan.WorldX>=mimic.World-235f,1,1);
            life=titan.Life;
            Until(titan,()=>titan.VaultMimicExposed,2);
            Require(titan.VaultMimicExposed&&titan.Life==life&&
                SliceStage.Compose(titan).Any(m=>m.text=="ПАСТЬ ОТКРЫТА"),"bait the attack just beyond its range");
            for(int i=0;i<fps*2&&mimic.Health>0;i++){
                if(!titan.Flash)AimAtMimic();
                titan.Tick(dt,0);
            }
            Require(titan.VaultSeal&&mimic.Health==0&&titan.Coins==coins+24&&titan.Life==Math.Min(titan.MaxLife,life+24f),
                "vulnerability and unique payout");
            Until(titan,()=>!titan.InVaultAlcove,3,-1);
            Require(titan.InVault&&titan.InDrain&&!titan.InVaultAlcove&&titan.Enemies.Length==0,"alcove exit back into the drain");
            titan.WorldX=VaultCrack-85f;
            titan.Facing=1;
            Require(titan.Input("slide"),"re-enter the alcove");
            Until(titan,()=>titan.InVaultAlcove,1);
            Require(titan.InVaultAlcove&&titan.VaultMimic==mimic&&mimic.Health==0&&titan.Coins==coins+24,
                "no respawn or duplicate payout");
            Require(titan.Input("retry")&&!titan.InVault&&!titan.VaultSeal&&!titan.StationPitOpen,"retry restores prior run stock");
            Console.WriteLine($"PASS 193–202 {fps} fps: bridge, lower bypass, collapse, sniper, lure, friendly fire, grate, mimic and payout");
        }

        static void EncounterRoleChecks(CampaignData data)
        {
            void Require(bool ok,string part){if(!ok)throw new Exception("193–202 roles: "+part);}
            var g=DeepRoad(data,"02.08",9900);
            var chief=g.Enemies.Single(e=>e.Strain==FoeStrain.Commander);
            var shield=g.Enemies.Single(e=>e.Strain==FoeStrain.Guarded);
            shield.World=chief.World-340;
            g.WorldX=shield.World-110;
            float life=g.Life;
            g.HurtPlayer(shield,8,false);
            float boosted=life-g.Life;
            chief.World++;
            g.hitDelay=0;
            life=g.Life;
            g.HurtPlayer(shield,8,false);
            Require(g.CommanderFor(shield)==null&&boosted>life-g.Life,"commander boosts an ally only in range");
            shield.Direction=-1;
            shield.StrainTime=1.1f;
            int health=shield.Health;
            g.RoadHit(shield,null);
            Require(shield.Health==health&&shield.StrainFlash>0,"shield blocks frontal shot");
            g.WorldX=shield.World+110;
            g.RoadHit(shield,null);
            Require(shield.Health<health,"shield can be flanked");

            g=DeepRoad(data,"03.01",220);
            var bomber=g.Enemies.Single(e=>e.Strain==FoeStrain.Explosive);
            var support=g.ActiveCanopies.First(d=>d.Solid&&d.Height<BlastRadius);
            bomber.World=support.Home;
            g.WorldX=bomber.World-230f;
            var inBlast=new Foe((int)bomber.World+(int)BlastRadius,1);
            var clear=new Foe((int)inBlast.World+1,1);
            g.Enemies=new[]{bomber,inBlast,clear};
            life=g.Life;
            g.Damage(bomber,bomber.Health,weapon:true);
            Require(!support.Solid&&bomber.StrainFlash>0f&&inBlast.Health==0&&clear.Health==clear.MaxHealth&&g.Life==life,
                "death blast takes down supports and foes at its boundary");

            g=DeepRoad(data,"04.03",7360);
            var absorber=g.Enemies.Single(e=>e.Strain==FoeStrain.Absorber);
            var matron=g.Enemies.Single(e=>e.Strain==FoeStrain.Summoner);
            health=absorber.Health;
            g.Damage(absorber,1,weapon:true);
            Require(absorber.Health==health-1,"absorber remains vulnerable to regular fire");
            g.WorldX=absorber.World-BlastRadius-1f;
            var fallen=new Foe((int)absorber.World+70,1);
            g.Enemies=new[]{absorber,matron,fallen};
            g.Damage(fallen,fallen.Health);
            g.StepStrain(absorber,g.WorldX,-BlastRadius-1f,BlastRadius+1f,.02f);
            Require(fallen.Absorbed&&absorber.StrainTime>0f,"nearby corpse fuels a warned discharge");
            life=g.Life;
            g.StepStrain(absorber,g.WorldX,-BlastRadius-1f,BlastRadius+1f,AbsorbLead+.02f);
            Require(absorber.StrainFlash>0f&&g.Life==life,"outside the discharge radius");
            absorber.Cooldown=0f;
            Require(!g.StepStrain(absorber,g.WorldX,-BlastRadius-1f,BlastRadius+1f,.02f),"no repeat from the same corpse");
            g.WorldX=matron.World-240f;
            Require(g.StepSummon(matron,g.WorldX,240f,.02f)&&g.StepSummon(matron,g.WorldX,240f,.7f)&&
                matron.CompanionTime>0f,"matron spawns companions with a breakable anchor");
            var poster=matron.BroodPoster;
            g.SmashAt(poster.World,poster.Floor-60f,8f,1);
            g.StepSummon(matron,g.WorldX,240f,.02f);
            Require(poster.Spent&&matron.CompanionTime==0f,"destroying the anchor stops the companions");
            Console.WriteLine("PASS 193–202 roles: commander, shield flank, bomber boundary, absorber, matron");
        }
    }
}
#endif
