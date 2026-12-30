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
        static void RouteExpansionChecks(CampaignData data,int fps){
            void Expect(bool ok,string part){if(!ok)throw new Exception($"Route check at {fps} fps: {part}");}
            var g=new SliceGame(data);
            g.Input("chapter4");g.Input("next");g.Input("next");
            g.Enemies=Array.Empty<Foe>();
            g.WorldX=g.origin+310;
            float initial=g.WorldX;
            g.HurtPlayer(16,false);
            for(int i=0;i<fps*3/2;i++)g.Tick(1f/fps,0);
            Expect(g.WorldX<initial-48&&g.StunLeft==0,"first impact");
            g.HurtPlayer(16,false);
            Expect(g.StunLeft>1&&!g.Input("jump")&&!g.Input("fire"),"heavy stun");
            for(int i=0;i<fps*2;i++)g.Tick(1f/fps,0);
            Expect(g.StunLeft==0&&g.Input("slide")&&g.Input("fire"),"slide fire");
            for(int i=0;i<fps;i++)g.Tick(1f/fps,0);
            string gun=g.Flow.Selected;
            int left=g.MagazineRounds;
            var reloadAudio=new Soundscape();reloadAudio.Sample(g);
            Expect(left==g.MagazineCapacity-1&&g.Input("reload")&&g.Input("jump"),"manual reload");
            Expect(reloadAudio.Sample(g)?.Contains("g1_reload_"+gun)==true,"mechanical reload onset");
            Expect(reloadAudio.Sample(g)?.Contains("g1_reload_"+gun)!=true,"reload onset is not repeated");
            initial=g.WorldX;
            g.Tick(.10f,1);
            Expect(g.Reloading&&g.WorldX>initial&&g.Height>0&&!g.Input("fire"),"move during reload");
            Expect(g.Input("switch")&&!g.Reloading,"cancel on switch");
            for(int i=0;i<7&&g.Flow.Selected!=gun;i++){g.Tick(.2f,0);g.Input("switch");}
            g.Tick(.2f,0);
            Expect(g.Flow.Selected==gun&&g.MagazineRounds==left,"saved partial magazine");
            reloadAudio.Sample(g);
            Expect(g.Input("reload"),"second reload");reloadAudio.Sample(g);
            bool ready=false;
            for(int i=0;i<fps*3&&g.Reloading;i++){
                g.Tick(1f/fps,0);
                ready|=reloadAudio.Sample(g)?.Contains("g1_reload_ready")==true;
            }
            Expect(ready&&!g.Reloading&&g.MagazineRounds==g.MagazineCapacity,"reload completion sound");
            Expect(g.Input("retry")&&!g.Reloading&&g.MagazineRounds==g.MagazineCapacity,"retry magazine");
            foreach(string id in new[]{"01.06","02.03","02.08","03.07","04.01","04.02","04.03","06.01","07.03","08.03","09.03"}){
                foreach(int dir in new[]{-1,1}){
                    g=new SliceGame(data);
                    Expect(g.Flow.Campaign.JumpToScene(id),"scene "+id);
                    g.WorldX=id switch {"01.06"=>2820,"02.03"=>3750,"02.08"=>9900,"03.07"=>8250,"04.02"=>3380,"04.03"=>7360,"08.03"=>Formation,"09.03"=>4660,_=>220};
                    g.StartRoad();g.Enemies=Array.Empty<Foe>();
                    if(id=="07.03")g.FirstHit=true;
                    Expect(g.HasStationPit,"supports "+id);
                    g.WorldX=(g.PitLeft+g.PitRight)*.5f;
                    if(g.EarlyControls){
                        g.rushStart=0;g.RushLeft=0; // geometry fixture only; no reinforcement during six impacts
                        // Chapter I–II earth now deliberately needs six ordinary
                        // 4-unit world impacts, not one. Repeated samples during
                        // the same impact window must not accumulate damage.
                        for(int hit=1;hit<=6;hit++){
                            g.SmashStationSupports(g.WorldX,612,105,dir);
                            g.SmashStationSupports(g.WorldX,612,105,dir);
                            Expect(g.EarlyPitDamage==hit*4&&g.StationPitOpen==(hit==6),"early soil impact count "+id);
                            if(hit<6){
                                Expect(g.Height==0,"solid early soil before opening "+id);
                                for(int i=0;i<(fps+1)/2;i++)g.Tick(1f/fps,0);
                                Expect(g.Height==0&&!g.StationPitOpen,"no premature early pit fall "+id);
                            }
                        }
                    }else g.SmashStationSupports(g.WorldX,612,105,dir);
                    for(int i=0;i<fps;i++)g.Tick(1f/fps,0);
                    if(id=="02.08"){
                        Expect(g.InDrain&&g.Grounded,"broken grate leads underground");
                        if(dir>0)g.WorldX=VaultEnd;
                        Expect(g.Input("jump"),"shaft jump");
                        for(int i=0;i<fps/3;i++)g.Tick(1f/fps,0);
                        Expect(g.Input("jump"),"shaft double jump");
                        for(int i=0;i<fps&&g.InVault;i++)g.Tick(1f/fps,0);
                        Expect(!g.InVault&&g.WorldX==(dir>0?11960:g.PitLeft-95),"surface return "+dir);
                        Expect(g.Input("retry")&&!g.StationPitOpen&&g.Height==0,"grate reset");
                        continue;
                    }
                    Expect(g.Height==g.PitBottom&&g.Input("jump"),"pit fall "+id);
                    for(int i=0;i<fps*4&&g.Height<0;i++){
                        if(g.Grounded)g.Input("jump");
                        g.Tick(1f/fps,(g.WorldX-(dir>0?g.PitRight:g.PitLeft))*dir>46?0:dir);
                    }
                    Expect((dir<0?g.WorldX<g.PitLeft:g.WorldX>g.PitRight)&&g.Height>=0,$"pit exit {id} dir={dir} x={g.WorldX} y={g.Height} left={g.PitLeft} panel={g.PanelOpen} time={g.Time} life={g.Life}");
                    Expect(g.Input("retry")&&!g.StationPitOpen&&g.Height==0,"pit reset "+id);
                }
            }
            // A real jump from a lower span to the high breakable crossing, then a
            // blast underneath the soles. The neighbouring span must remain solid.
            g=new SliceGame(data);
            Expect(g.Flow.Campaign.JumpToScene("03.01"),"upper route");
            g.WorldX=220;g.StartRoad();g.Enemies=Array.Empty<Foe>();
            var bridge=g.ActiveCanopies.FirstOrDefault(c=>c.StationBreakable&&c.HomeHeight>540);
            Expect(bridge!=null,"high breakable crossing exists");
            var lower=g.ActiveCanopies.Single(c=>c.Right+52==bridge.Left&&c.HomeHeight+90==bridge.HomeHeight);
            g.WorldX=lower.Right-15;g.Height=lower.Height;g.velocity=0;
            Expect(g.Input("jump"),"launch onto high crossing");
            for(int i=0;i<fps*2&&!(g.Grounded&&g.Height==bridge.Height);i++)
                g.Tick(1f/fps,g.WorldX<bridge.Center?1:0);
            Expect(g.Grounded&&g.Height==bridge.Height&&g.CameraLift>250,"reachable high crossing and camera");
            g.SmashStationSupports(g.WorldX,612-bridge.Height,75,1);
            Expect(!bridge.Solid&&lower.Solid,"isolated platform destruction");
            for(int i=0;i<fps/2;i++)g.Tick(1f/fps,0);
            Expect(g.Height<bridge.Height,"fall through broken crossing");
            foreach(var (scene,start,lowerX,bridgeX,nextX) in new[]{
                ("06.01",220,14580,WagonBreakDeck,15145),("08.03",Formation,13000,HollandBreakDeck,13550)}){
                g=new SliceGame(data);
                Expect(g.Flow.Campaign.JumpToScene(scene),"new route "+scene);
                g.WorldX=start;g.StartRoad();g.Enemies=Array.Empty<Foe>();
                lower=g.ActiveCanopies.Single(c=>c.Home==lowerX);
                bridge=g.ActiveCanopies.Single(c=>c.Home==bridgeX&&c.StationBreakable);
                var exit=g.ActiveCanopies.Single(c=>c.Home==nextX);
                g.WorldX=lower.Right-15;g.Height=lower.Height;g.velocity=0;
                Expect(g.Input("jump"),"jump onto new crossing "+scene);
                for(int i=0;i<fps*2&&!(g.Grounded&&g.Height==bridge.Height);i++)
                    g.Tick(1f/fps,g.WorldX<bridge.Center?1:0);
                Expect(g.Grounded&&g.Height==bridge.Height&&g.CameraLift>115,"new crossing and camera "+scene);
                g.SmashStationSupports(g.WorldX,612-bridge.Height,55,1);
                Expect(!bridge.Solid&&lower.Solid&&exit.Solid,"only the middle deck collapses "+scene);
            }
            g=new SliceGame(data);
            Expect(g.Flow.Campaign.JumpToScene("08.03"),"holland pit");
            g.WorldX=Formation;g.StartRoad();
            float center=(g.PitLeft+g.PitRight)*.5f;
            g.SmashStationSupports(center,612,105,1);
            g.WorldX=center;
            var walker=new Foe((int)center,1){Walker=true,Active=true};
            g.Enemies=new[]{walker};
            for(int i=0;i<fps*2&&walker.Rise!=StationPitBottom;i++)g.Tick(1f/fps,0);
            Expect(walker.Rise==StationPitBottom,"walker falls to the floor of Holland pit");
            g.WorldX=g.PitLeft-210;g.Height=g.velocity=0;
            for(int i=0;i<fps*5&&walker.World>=g.PitLeft;i++){
                g.Tick(1f/fps,0);
            }
            Expect(walker.World<g.PitLeft&&walker.Rise>=0,
                $"walker climbs out of Holland pit: x={walker.World} rise={walker.Rise}");
            Console.WriteLine($"PASS {fps} fps: impact, stun, slide, magazine, 22 pit exits, new crossings, camera and collapse");
        }

        static void StrikeChecks(CampaignData data,int fps){
            var g=new SliceGame(data);
            g.Input("chapter4");g.Input("next");g.Input("next");
            g.WorldX=g.goal;g.Arrive();
            while(!g.OnRoad&&g.Id=="04.02")g.Input("next");
            g.Enemies=Array.Empty<Foe>();
            float start=g.WorldX;
            if(!g.Input("pounce")||!g.Pouncing||g.Input("pounce"))throw new Exception("free strike input");
            for(int i=0;i<fps;i++)g.Tick(1f/fps,0);
            if(g.WorldX<=start+150||g.Pouncing||g.StrikeCooldown<=0)throw new Exception("free strike motion");
            if(!g.Input("retry"))throw new Exception("restart strike test");
            var heavy=new Foe((int)g.WorldX+254,Foe.Brute){Active=true,Health=15,Stagger=2};
            g.Enemies=new[]{heavy};
            if(!g.Input("pounce")||g.Input("pounce"))throw new Exception("strike input");
            for(int i=0;i<fps;i++)g.Tick(1f/fps,0);
            if(g.Stomps!=1||heavy.Health>=15||heavy.World<g.origin+380||g.Input("pounce"))
                throw new Exception($"strike {fps} stomps={g.Stomps} foe={heavy.World-g.origin} hp={heavy.Health}");
            if(!g.StationPitOpen||g.RoadSupport(StationPitLeft+100)!=StationPitBottom)
                throw new Exception("pounce did not open station pit");
            g.Enemies=Array.Empty<Foe>();g.WorldX=StationPitRight-35;g.Height=StationPitBottom;g.velocity=0;
            if(!g.Input("jump"))throw new Exception("cannot jump from pit");
            for(int i=0;i<fps*4&&g.Height<0;i++){
                if(g.Grounded)g.Input("jump");
                g.Tick(1f/fps,g.WorldX>StationPitRight+50?0:1);
            }
            if(g.WorldX<=StationPitRight||g.Height<0)throw new Exception($"cannot leave pit at {fps} fps");
            g.WorldX=StationPitLeft-200;g.Height=0;g.velocity=0;
            var trapped=new Foe((int)(StationPitLeft+StationPitRight)/2,Foe.Courier){Active=true};
            g.Enemies=new[]{trapped};
            bool touchedBottom=false;
            for(int i=0;i<fps*5&&trapped.World>=StationPitLeft;i++){
                g.EnemyStep(trapped,g.WorldX,1f/fps);
                touchedBottom|=trapped.Rise==StationPitBottom;
            }
            if(!touchedBottom||trapped.World>=StationPitLeft)
                throw new Exception($"foe cannot leave pit at {fps} fps: bottom={touchedBottom} x={trapped.World} y={trapped.Rise}");
            // Test attack arbitration on intact ground; a pounce can open the station pit.
            g.WorldX=g.origin+50;
            var lob=new Foe((int)g.WorldX+355,Foe.Spitter){Active=true,Lob=true};
            var slam=new Foe((int)g.WorldX+118,Foe.Brute){Active=true};
            g.Enemies=new[]{lob,slam};
            g.EnemyStep(lob,g.WorldX,1f/fps);g.EnemyStep(slam,g.WorldX,1f/fps);
            if(lob.Windup<=0||slam.Windup>0)throw new Exception("tier start");
            lob.Health=0;g.EnemyStep(slam,g.WorldX,1f/fps);
            if(slam.Windup<=0)throw new Exception("tier cancellation");
            // Repeated contested launches. The old owner can die mid-flight.
            lob.Health=3;lob.Windup=0;
            for(int i=0;i<50;i++){
                var winner=i%2==0?slam:lob;
                var held=i%2==0?lob:slam;
                if(winner.Windup<=0||held.Windup>0)throw new Exception("turn "+i);
                winner.Windup=.001f;
                g.EnemyStep(winner,g.WorldX,1f/fps);
                g.EnemyStep(held,g.WorldX,1f/fps);
                if(held.Windup>0)throw new Exception("handoff "+i);
                g.Time+=.25f;
                if(winner==lob){
                    lob.Health=0;
                    g.EnemyStep(slam,g.WorldX,1f/fps);
                    if(slam.Windup>0)throw new Exception("live shot lost after death");
                    lob.Health=3;lob.OrbTime=0;
                }
                winner.Cooldown=winner.Slam=0;
                g.EnemyStep(held,g.WorldX,1f/fps);
            }
        }
        static void PounceChecks(CampaignData data,int fps){
            float dt=1f/fps;
            SliceGame Station(){
                var road=new SliceGame(data);
                road.Input("chapter4");road.Input("next");road.Input("next");
                return road;
            }
            var g=Station();
            int start=(int)g.WorldX;
            Foe Dummy(int dx)=>new Foe(start+dx,0){Health=8,MaxHealth=8,Active=true,Stagger=2};
            foreach(int dir in new[]{1,-1}){
                g=Station();
                start=(int)(g.WorldX+=640);
                g.Facing=dir;
                var target=Dummy(dir*260);
                var left=Dummy(dir*260-95);var right=Dummy(dir*260+95);
                var remote=Dummy(dir*260+178);
                var above=Dummy(dir*260+19);above.Rise=240;
                // The elevated dummy must stand on a real floor now that unsupported enemies fall.
                g.roadCanopies=new[]{new Canopy((int)above.World,120,240)};
                var overlap=Dummy(dir*260);overlap.Kind=LastKind.Hood;
                var dead=Dummy(dir*260-60);dead.Health=2;
                g.Enemies=new[]{target};
                if(!g.Input("pounce"))throw new Exception("no primary");
                g.Enemies=new[]{left,target,right,overlap,remote,above,dead};
                // Place additional enemies after takeoff so the centre cannot change.
                target.World+=dir*2;
                for(int i=0;i<fps&&g.Pouncing;i++)g.Tick(dt,0);
                if(g.StrikeCount!=5||g.Stomps!=1||target.Health!=0||left.Health!=6||right.Health!=6||
                   overlap.Health!=6||dead.Health!=0||dead.Knock!=-1||above.Health!=8||remote.Health!=8||
                   target.Knock!=dir||target.DeathForce<1.6f||left.HopToX>=left.HopFromX||right.HopToX<=right.HopFromX)
                    throw new Exception($"radial {dir} fps={fps} count={g.StrikeCount} target={target.Health} left={left.Health} right={right.Health} overlap={overlap.Health} above={above.Health} remote={remote.Health}");
            }
            g=Station();start=(int)g.WorldX;
            var gone=Dummy(200);var near=Dummy(286);
            g.Enemies=new[]{gone,near};
            g.Input("pounce");gone.Health=0;g.Tick(dt,0);
            if(g.Pouncing||near.Health!=8||g.StrikeWave>0)throw new Exception("retargeted dead victim");
            for(int mode=0;mode<5;mode++){
                g=Station();
                var runner=g.Enemies.Single(e=>e.PounceEnabled&&e.World==1820);
                g.Enemies=new[]{runner};
                runner.World=g.WorldX+291;runner.Cooldown=0;
                float hp=g.Life;
                g.EnemyStep(runner,g.WorldX,dt);
                if(!runner.PounceWindup)throw new Exception("courier failed to lock");
                float locked=runner.PounceX;
                if(mode==3)g.Damage(runner,1);
                int hits=0;
                bool wasFlying=false,defended=false;
                for(int i=0;i<fps*1.35f;i++){
                    if(mode==2&&runner.PounceFlight)g.Height=125;
                    if(mode==4&&runner.PounceFlight&&!defended){
                        g.KickAway(runner,g.WorldX,230);
                        defended=true;
                    }
                    g.EnemyStep(runner,g.WorldX+(mode==1?130:0),dt);
                    if(runner.PounceFlight&&locked!=runner.PounceX)throw new Exception("homing");
                    if(wasFlying&&runner.PounceImpact>0)hits++;
                    wasFlying=runner.PounceFlight;
                }
                if((mode==0?hp-g.Life!=g.Incoming(8):hp!=g.Life)||hits!=(mode>=3?0:1)||runner.PounceFlight||runner.PounceWindup)
                    throw new Exception($"courier mode={mode} hp={hp-g.Life} hits={hits} fps={fps}");
            }
            Console.WriteLine($"PASS 74-75: {fps} fps, both directions, five hits, dodge, interrupt and recovery");
        }
        static void MedusaPhaseHandoffChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("Medusa phase handoff: "+part);}
            foreach(int fps in new[]{15,30,60}){
                float dt=1f/fps;
                var g=new SliceGame(data);
                Expect(g.Flow.RestoreCheckpoint("11.06","mosin",false,false),"enter race");
                g.ResetStage();g.WorldX=LastStart("11.06");g.StartRoad();
                var boss=g.Enemies.Single();
                boss.World=g.WorldX+400;
                boss.Volley=1;boss.LastVolleyPhase=1;
                boss.Health=boss.MaxHealth/2;boss.Cooldown=1.6f;
                g.LastEnemy(boss,g.WorldX,dt);
                Expect(boss.LockedPhase==0&&Math.Abs(boss.Cooldown-MedusaPhaseHandoff)<.001f,"phase 2 rearm");
                while(boss.LockedPhase==0&&boss.Cooldown>0)g.LastEnemy(boss,g.WorldX,dt);
                Expect(boss.LockedPhase==2&&boss.Cooldown>=LastBossWindup-dt-.001f,"phase 2 full warning");
                boss.Health=boss.MaxHealth/4;
                g.LastEnemy(boss,g.WorldX,dt);
                Expect(boss.LockedPhase==2,"damage must not replace the warned phase");
                while(boss.Volley==1&&boss.Cooldown>0)g.LastEnemy(boss,g.WorldX,dt);
                Expect(boss.Volley==2&&boss.LastVolleyPhase==2&&g.Hazards.Any(h=>h.kind==4&&h.dx==-515f),"warned arc launches");
                g.LastEnemy(boss,g.WorldX,dt);
                Expect(boss.LockedPhase==0&&Math.Abs(boss.Cooldown-MedusaPhaseHandoff)<.001f,"phase 3 rearm");
                while(boss.LockedPhase==0&&boss.Cooldown>0)g.LastEnemy(boss,g.WorldX,dt);
                Expect(boss.LockedPhase==3&&boss.Cooldown>=LastBossWindup-dt-.001f,"phase 3 full warning");
                while(boss.Volley==2&&boss.Cooldown>0)g.LastEnemy(boss,g.WorldX,dt);
                Expect(boss.Volley==3&&boss.LastVolleyPhase==3&&g.Hazards.Any(h=>h.kind==CartSkid&&h.gravity==0),"ground attack follows arc");
                float cooldown=boss.Cooldown;
                g.LastEnemy(boss,g.WorldX,dt);
                Expect(Math.Abs(boss.Cooldown-(cooldown-dt))<.001f,"ordinary cooldown unchanged");
            }
        }
        static void CartArsenal(CampaignData data){
            GameSession Bout(){
                var s=new GameSession(data);
                foreach(string k in new[]{"bill","bout5","fight"})s.Advance(.02f,0,k,null,0,0,false);
                return s;
            }
            var s=Bout();var g=s.Game;
            var seen=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<7;i++){
                seen.Add(g.Flow.Selected);
                if(!g.Input("switch"))throw new Exception("cart Q "+g.Flow.Selected);
                g.Tick(.14f,0);
            }
            if(!seen.SetEquals(MasterIds))throw new Exception("cart inventory "+string.Join(",",seen));
            foreach(string item in MasterIds){
                var p=new SliceGame(data);
                p.Flow.RestoreCheckpoint("11.06",item,false,false);
                p.ResetStage();p.WorldX=LastStart("11.06");p.StartRoad();
                var boss=p.Enemies.Single();
                boss.World=p.WorldX+232;
                p.CartOpening=1;p.DodgeReply();
                bool fired=p.AimFire(p.X+232,359);
                if(item=="conductor")p.WrapStep(.5f);
                if(!fired||boss.Health==boss.MaxHealth||p.Ram!=0||!p.CounterReady||p.CartOpening!=1)
                    throw new Exception("cart weapon or stolen reply "+item);
                var art=item switch{"maxim"=>"maxim","conductor"=>"shaurmator","gas"=>"bellows","special"=>"snapjaw",_=>"arms"};
                if(!SliceStage.Compose(p).Any(m=>m.art==art))throw new Exception("missing cart print "+item);
                int before=boss.Health;
                if(!p.Input("fire")||before-boss.Health!=13||p.CounterReady||p.CartOpening>0)throw new Exception("cart combo "+item);
                var resume=new SliceGame(data);
                if(!resume.RestoreCheckpoint(p.Checkpoint())||resume.Flow.Selected!=item||!resume.Mounted||resume.Ram!=0||resume.ShotLeft>0)
                    throw new Exception("restore cart "+item);
                if(!p.Input("retry")||p.Flow.Selected!=item||p.Ram!=0||p.ShotLeft>0)throw new Exception("cart retry "+item);
            }
            foreach(int fps in new[]{15,30,60}){
                s=Bout();g=s.Game;
                var e=g.Enemies.Single();
                for(int i=0;i<fps*3;i++)s.Frame(1f/fps,0,null,null,e.World-g.CameraX,350,true,0,0,0,0,0,false,false,true);
                if(g.ShotNumber!=g.MagazineCapacity||!g.Reloading||g.MagazineRounds!=0||e.MaxHealth-e.Health<10||g.Ram>0)
                    throw new Exception($"maxim {fps} fps shots={g.ShotNumber} damage={e.MaxHealth-e.Health}");
                int n=g.ShotNumber;
                for(int i=0;i<fps*3;i++)s.Frame(1f/fps,0,null,null,0,0,false,0,0,0,0,0);
                if(g.Reloading||g.MagazineRounds!=g.MagazineCapacity)throw new Exception("cart belt did not reload");
                if(g.ShotNumber!=n)throw new Exception("release belt");
            }
            s=Bout();g=s.Game;
            void Pad(int bits)=>s.Frame(.04f,0,null,null,0,0,false,bits,0,0,0,0);
            Pad(1<<7);
            if(g.Ram!=0||g.ShotNumber!=1)throw new Exception("RT fires gun only");
            Pad((1<<7)|(1<<5));
            if(g.Ram<=0)throw new Exception("RB ram during RT");
            Pad((1<<7)|(1<<5)|1);
            if(g.Grounded)throw new Exception("A jump while holding RB and RT");
            Pad(1<<3);
            if(g.Flow.Selected!="conductor")throw new Exception("Y cycle");
            s=Bout();g=s.Game;
            if(!g.AimFire(g.X+80,92)||g.HitTarget)throw new Exception("high miss");
            foreach(string stage in new[]{"11.01","11.03"}){
                var p=new SliceGame(data);
                p.Flow.RestoreCheckpoint(stage,"mosin",false,false);
                p.ResetStage();p.WorldX=LastStart(stage);p.StartRoad();
                var bandit=p.Enemies.First();
                if(!p.AimFire(bandit.World-p.CameraX,485)||bandit.Health==bandit.MaxHealth||p.Ram>0)
                    throw new Exception("roadside target "+stage);
                if(!p.Input("jump"))throw new Exception("jump after shot "+stage);
                p.Tick(.2f,1);p.Tick(.15f,1);
                if(p.Height<=0||!p.AimFire(p.X-130,380)||p.ShotDir!=-1||p.ShotY>=400)
                    throw new Exception("aerial reverse aim "+stage);
            }
            s=Bout();g=s.Game;
            for(int i=0;i<60;i++)s.Frame(1/60f,0,null,null,0,0,false,0,0,0,0,0,false,true,false);
            if(g.ShotNumber!=0||g.Ram<=0)throw new Exception("F accidentally fired the gun");
            s.Frame(.03f,0,"pause",null,0,0,false,0,0,0,0,0,false,true,false);
            s.Advance(.02f,0,"resume",null,0,0,false);
            for(int i=0;i<60;i++)s.Frame(1/60f,0,null,null,0,0,false,0,0,0,0,0,false,true,false);
            if(s.Screen!=null||g.Ram>0||g.ShotNumber!=0)throw new Exception("held trigger after pause");
            Console.WriteLine("PASS 80-82: seven weapons, checkpoint, repeat, ram bonus, pad, 15/30/60 fps");
        }

        static void StationWarnings(CampaignData data){
            var s=new GameSession(data);
            foreach(string k in new[]{"chapters","chapter4"})s.Advance(.02f,0,k,null,0,0,false);
            var g=s.Game;
            for(int i=0;i<8&&!g.OnRoad;i++)g.Input("next");
            if(g.Id!="04.01"||!g.OnRoad)throw new Exception("station warning entry");
            g.Enemies=new[]{
                new Foe(540,Foe.Spitter){Windup=.45f,MarkX=350,MarkY=495},
                new Foe(625,Foe.Spitter){Windup=.45f,MarkX=400,MarkY=500},
                new Foe(723,Foe.Spitter){Windup=.45f,MarkX=430,MarkY=490,Lob=true}
            };
            var marks=SliceStage.Compose(g);
            if(marks.Count(m=>m.text=="СПОРА  ×2")!=1||marks.Count(m=>m.text=="НАВЕС")!=1||
                marks.Count(m=>m.paper=="AD3023"&&m.text=="!")<2)
                throw new Exception("station spore grouping or target cues");
        }
        static void CartChecks(CampaignData data){
            var s=new GameSession(data);
            foreach(string k in new[]{"bill","bout5","fight"})s.Advance(.02f,0,k,null,0,0,false);
            var g=s.Game;
            g.Tick(.05f,0);
            if(!s.Draw().Any(m=>m.text=="Догони. Поговорим на повороте."&&m.y+m.h<242))
                throw new Exception("cart entrance hides rider");
            var boss=g.Enemies.Single();
            var frames=new System.Collections.Generic.HashSet<(int,int)>();
            for(int i=0;i<32;i++){
                var poses=s.Draw().Where(m=>m.art=="workers_run").ToArray();
                if(poses.Length!=2||poses[0].l==poses[1].l||poses[0].t==poses[1].t)
                    throw new Exception("race cast or stride lost");
                foreach(var pose in poses){
                    if(pose.l<0||pose.r>1774||pose.t<0||pose.b>887)throw new Exception("dress crop");
                    frames.Add((pose.l,pose.t));
                }
                g.Tick(.025f,0);
            }
            if(frames.Count!=8)throw new Exception("incomplete race cycle");
            if(s.Draw().Any(m=>m.paper=="CF719D"&&m.polygon!=null&&m.w==42&&m.h==27))
                throw new Exception("decorative flags over the race");
            var fog=new SliceGame(data);
            fog.Flow.RestoreCheckpoint("11.06","gas",false,false);
            fog.ResetStage();fog.WorldX=LastStart("11.06");fog.StartRoad();
            if(!fog.AimFire(fog.X+300,410))throw new Exception("gas trigger");
            fog.Tick(.2f,0);fog.Facing=-1;
            var ink=SliceStage.Compose(fog);
            if(fog.FogDirection!=1||!ink.Any(m=>m.art=="inkfx"&&m.t<512&&m.transparency>0&&m.transparency<1)||
               ink.Any(m=>m.paper=="BDDE96DB"))throw new Exception("gas print or reversal");
            for(int i=0;i<30;i++)fog.Tick(.05f,0);
            if(fog.Mist>0||SliceStage.Compose(fog).Any(m=>m.art=="inkfx"&&m.t<512))
                throw new Exception("gas did not dissipate");
            g.Height=90;
            g.Hazards.Add(new Hazard{kind=CartSkid,x=g.WorldX+5,y=587,dx=-615});
            g.LastStep(g.WorldX,.01f);
            if(g.CartOpening<=1||!g.CounterReady)throw new Exception("skid did not open ram");
            string RamLabel()=>s.Draw().First(m=>m.action=="fire").text;
            foreach(int dir in new[]{-1,1}){
                boss.World=g.WorldX+dir*568;
                if(!g.MedusaInReach||!RamLabel().Contains("В БОРТ!"))throw new Exception("ram range edge");
                boss.World+=dir;
                if(g.MedusaInReach||!RamLabel().Contains("ДАЛЕКО"))throw new Exception("ram false opening");
            }
            int hp=boss.Health;
            if(!g.LastAction()||boss.Health!=hp||g.CartOpening<=0||!RamLabel().Contains("ОТКАТ"))
                throw new Exception("ram outside range should only guard");
            g.Ram=0;
            boss.World=g.WorldX+330;
            if(!g.LastAction()||hp-boss.Health!=13||g.CartOpening!=0||g.LastAction())
                throw new Exception("single ram bonus");
            g.CartOpening=1;
            for(int i=0;i<13;i++)g.LastStep(g.WorldX,.1f);
            if(g.CartOpening>0)throw new Exception("opening never expired");
        }
        static void MixChecks(CampaignData data){
            var s=new GameSession(data);
            void K(string key)=>s.Advance(.02f,0,key,null,0,0,false);
            K("settings");K("quieter");
            var old=s.TakeSave();
            s=new GameSession(data,old);
            if(s.Volume!=50||s.VoiceVolume!=100||s.MusicVolume!=100||s.EffectsVolume!=100)throw new Exception("legacy mixer");
            K("settings");K("audio");
            for(int i=0;i<11;i++)K("voiceQuieter");
            K("musicQuieter");K("effectsQuieter");K("effectsQuieter");
            var profile=s.TakeSave();
            K("close");if(s.Screen!="settings")throw new Exception("audio back");
            s=new GameSession(data,profile);
            if(s.Volume!=50||s.MusicVolume!=90||s.VoiceVolume!=0||s.EffectsVolume!=80)throw new Exception("mix persistence");
            s=new GameSession(data,profile.Replace("|90|0|80","|-1|101|abc"));
            if(s.Volume!=50||s.MusicVolume!=100||s.VoiceVolume!=100||s.EffectsVolume!=100)throw new Exception("bad volumes");
        }
        static void NewFoeAndEconomyChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("93-102: "+part);}
            SliceGame Road(string scene,float start,string weapon="obrez"){
                var g=new SliceGame(data);
                Expect(g.Flow.RestoreCheckpoint(scene,weapon,false,false),"restore "+scene);
                g.ResetStage();g.WorldX=start;g.StartRoad();return g;
            }
            var g=Road("03.01",220);
            var explosive=g.Enemies.Single(e=>e.Strain==FoeStrain.Explosive);
            g.WorldX=explosive.World-100;
            float hp=g.Life;
            Expect(g.StepBlast(explosive,g.WorldX,-100,100,.02f),"blast warning");
            g.StepBlast(explosive,g.WorldX,-100,100,BlastFuse+.01f);
            Expect(explosive.Health==0&&g.Life<hp,"single fatal explosion");
            g=Road("07.03",220,"special");
            var sapper=g.Enemies.Single(e=>e.Strain==FoeStrain.Sapper);
            float charge=sapper.World;
            g.WorldX=charge-100;hp=g.Life;
            Expect(g.StepBlast(sapper,g.WorldX,-100,100,.02f),"sapper warning");
            g.StepBlast(sapper,g.WorldX,g.WorldX-sapper.World,100,SapperFuse+.01f);
            Expect(sapper.Health>0&&sapper.World>charge&&g.Life<hp,"fixed charge, escaping sapper");
            g=Road("04.03",7360);
            var poster=g.Enemies.Single(e=>e.Strain==FoeStrain.Summoner);
            g.WorldX=poster.World-240;
            Expect(g.StepSummon(poster,g.WorldX,240,.02f)&&g.StepSummon(poster,g.WorldX,240,.7f),"poster placement");
            var print=g.Fixtures.Single(p=>p.Kind==MaterialPrint.Poster);
            Expect(!print.Spent&&SliceStage.Compose(g).Any(m=>m.text=="ЛЕНИН — ВРАГ?"),"poster appears");
            g.SmashAt(print.World,print.Floor-60,8,1);
            Expect(print.Spent&&!SliceStage.Compose(g).Any(m=>m.text=="ЛЕНИН — ВРАГ?"),"poster can be destroyed");
            g=Road("08.03",3960,"gas");
            Expect(g.Enemies.All(e=>e.Walker&&e.MaxHealth>=5),"durable walkers");
            var walker=g.Enemies[0];g.WorldX=walker.World-245;
            Expect(g.Input("fire")&&walker.Rising>0,"gas awakens walkers");
            g.LineEnemy(walker,g.WorldX,1.1f);
            int wounded=walker.Health;float before=walker.World;
            g.LineEnemy(walker,g.WorldX,.2f);
            Expect(walker.World<before&&walker.Rising==0,"walker pursues");
            g.flash=0;Expect(g.Input("fire")&&walker.Health<wounded,"gas damages active walker");
            g=Road("06.01",220,"maxim");
            Expect(g.Enemies.Any(e=>e.Strain==FoeStrain.Climber&&e.PounceEnabled),"climber pounce");
            g=Road("02.08",9900,"obrez");
            Expect(g.Enemies.Any(e=>e.Strain==FoeStrain.Medic),"medic placed");
            var baseline=Road("04.02",3380);baseline.growth.xp=FloorXP(7);baseline.PrepareFoeLevels();
            var trained=Road("04.02",3380);trained.growth.xp=FloorXP(7);trained.PrepareFoeLevels();
            Expect(trained.Input("stats"),"level menu");
            for(int i=0;i<3;i++)Expect(trained.Input("defense"),"spend point");
            trained.Input("close");
            baseline.HurtPlayer(baseline.Enemies[0],16,false);trained.HurtPlayer(trained.Enemies[0],16,false);
            Expect(baseline.Points>trained.Points&&trained.Life>baseline.Life&&baseline.Enemies[0].Level>=6,"skill investment reduces scaled damage");
            Console.WriteLine("PASS 93–102: new strains, destructible poster, gas, level and defense");
        }
        static void CharacterAndArsenalChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("101 characters: "+part);}
            SliceGame Scene(string id,float start,bool road){
                var g=new SliceGame(data);
                Expect(g.Flow.Campaign.JumpToScene(id),"scene "+id);
                g.ResetStage();g.WorldX=start;
                if(road)g.StartRoad();return g;
            }
            foreach(string id in new[]{"02.04","02.05"})
                Expect(SliceStage.Compose(Scene(id,220,false)).Any(m=>m.art=="bender"),"Bender "+id);
            foreach(var (id,start,where) in new[]{("02.03",3750,6700),("02.08",9900,12200),
                ("03.07",8250,9250),("06.01",220,8250),("07.03",220,10380),("10.05",5330,6230)}){
                var g=Scene(id,start,true);g.WorldX=where;
                Expect(SliceStage.Compose(g).Count(m=>m.art=="cloudpants")==1,"cloudpants "+id);
            }
            foreach(string id in new[]{"06.01","07.03"}){
                var g=Scene(id,220,true);
                var cloud=g.Enemies.Single(e=>e.Cloudpants);
                g.WorldX=cloud.World-300;g.Enemies=new[]{cloud};
                g.StepFloatingSpore(cloud,g.WorldX,-300,300,.03f);
                Expect(SliceStage.Compose(g).Any(m=>m.text=="ЗАЛП СВЕРХУ!"),"cloud warning "+id);
                g.StepFloatingSpore(cloud,g.WorldX,-300,300,.85f);
                Expect(cloud.OrbTime>0&&cloud.Gravity>0,"cloud fires an arcing shot "+id);
            }
            var wagon=Scene("06.01",220,true);
            wagon.Flow.RestoreSelection("maxim");
            foreach(float lift in new[]{0f,260f}){
                wagon.CameraLift=lift;
                var frame=SliceStage.Compose(wagon,false);
                var veil=frame.Single(m=>m.paper=="87602F66");
                int veilIndex=frame.IndexOf(veil);
                Expect(veil.x==0&&veil.y==0&&veil.w==1280&&veil.h==720&&veil.action==null,
                    "wagon veil stays screen-fixed without capturing input");
                Expect(frame.FindLastIndex(m=>m.art=="wagon")<veilIndex&&frame.FindLastIndex(m=>m.art=="maxim")>veilIndex,
                    "wagon backdrop below veil, player above it");
            }
            Expect(!SliceStage.Compose(Scene("07.03",220,true),false).Any(m=>m.paper=="87602F66"),
                "contrast veil limited to the wagon");

            foreach(int number in new[]{1,10,13}){
                wagon.WorldX=(number-1)*1200+220;
                string title="БРОНЕПОЕЗД / ВАГОН "+number;
                var caption=SliceStage.Compose(wagon,false).Single(m=>m.x==34&&m.y==17&&m.w==271);
                Expect(caption.text==title&&caption.size>=14&&caption.text.Length*.8f*caption.size<=caption.w-18,
                    "full wagon caption "+number);
            }
            Expect(wagon.Enemies.Any(e=>e.World==14650&&e.Strain==FoeStrain.Climber&&e.PounceEnabled)&&
                wagon.Enemies.Any(e=>e.World==WagonBreakDeck&&e.Lob&&e.Rise>400)&&
                wagon.Enemies.Any(e=>e.World==15145&&e.TacticRole==TacticRank.Ring),
                "climber, upper spitter and ring captain in the final wagon group");
            foreach(var (id,start,where,cell) in new[]{("02.03",3750,5420,0),("06.01",220,6600,1),("10.01",220,1270,2)}){
                var g=Scene(id,start,true);g.WorldX=where;
                var musician=SliceStage.Compose(g).SingleOrDefault(m=>m.art=="iskriapeople");
                Expect(musician!=null&&musician.l==512*cell&&musician.r==512*(cell+1),"musician "+id);
            }
            Expect(SliceStage.Compose(Scene("10.06",6930,false)).Count(m=>m.art=="workers")==2,"mine workers");
            foreach(var (id,start,role,cell) in new[]{("03.01",220,FoeStrain.Explosive,0),("07.03",220,FoeStrain.Sapper,1),
                ("02.08",9900,FoeStrain.Medic,2),("06.01",220,FoeStrain.Climber,3),
                ("04.01",220,FoeStrain.Guarded,4),("04.03",7360,FoeStrain.Summoner,5)}){
                var g=Scene(id,start,true);var e=g.Enemies.First(f=>f.Strain==role);g.WorldX=e.World-110;e.Active=true;
                for(int i=0;i<8&&(g.Hidden(e)||g.ArrivalWarning(e));i++)g.Tick(.2f,0);
                e.StrainTime=e.Stagger=0;e.PounceFlight=e.PounceWindup=false;e.Travel=0;
                Expect(SliceStage.Compose(g).Any(m=>m.art=="newfoes"&&m.l==512*(cell%3)&&m.t==512*(cell/3)),"distinct sprite "+role);
                foreach(var (stride,atlas) in new[]{(40,"newfoes_pass"),(80,"newfoes_step")}){
                    e.Travel=stride;
                    Expect(SliceStage.Compose(g).Any(m=>m.art==atlas&&m.l==512*(cell%3)&&m.t==512*(cell/3)),"locomotion phase "+role);
                }
                if(role==FoeStrain.Climber)e.PounceFlight=true;else e.StrainTime=.45f;
                Expect(SliceStage.Compose(g).Any(m=>m.art=="newfoes_attack"&&m.l==512*(cell%3)&&
                    m.t==(cell==3?510:512*(cell/3))),"attack pose "+role);
            }
            foreach(int fps in new[]{15,30,60}){
                var g=new SliceGame(data);
                Expect(g.Flow.RestoreCheckpoint("12.06","maxim",false,false),"twin checkpoint");
                g.ResetStage();g.WorldX=LastStart("12.06");g.StartRoad();g.BoostForCheck();g.Streaming=true;
                var foe=g.Enemies.Single();int arsenal=0;
                var duelFrame=SliceStage.Compose(g);
                Expect(duelFrame.Any(m=>m.text=="ПРОТИВ СВОЕГО ОТРАЖЕНИЯ")&&
                    duelFrame.Any(m=>m.art=="hudfaces")&&duelFrame.Any(m=>m.x==873&&m.y==676&&m.text?.Contains(" / ")==true)&&
                    duelFrame.Count(m=>m.y==29&&m.text?.Contains(" / ")==true)==2,"twin meters and protagonist HUD");
                for(int i=0;i<fps*48&&foe.Health>0&&!g.Lost;i++){
                    if(g.MirrorThreat){
                        Expect((int)g.MirrorItem==g.MirrorStrikes%7,"attack order");
                        arsenal|=1<<(int)g.MirrorItem;
                        if(g.MirrorLead<.24f&&g.Grounded&&!g.Sliding)g.Input(g.MirrorPattern==1?"slide":"jump");
                    }
                    g.Tick(1f/fps,1,true,false);
                }
                Expect(arsenal==127&&g.MirrorStrikes>=9&&!g.Lost&&foe.Health==0,"seven weapons, renewed attacks and victory at "+fps);
            }
            Console.WriteLine("PASS 101: Bender, cloudpants, musicians, workers, six new silhouettes, seven twin weapons at 15/30/60");
        }

        static void LineAssaultChecks(CampaignData data,int fps){
            void Expect(bool ok,string part){if(!ok)throw new Exception($"155 at {fps} fps: {part}");}
            var g=new SliceGame(data);
            Expect(g.Flow.RestoreCheckpoint("08.03","gas",false,false),"gas checkpoint");
            g.ResetStage();g.WorldX=Formation;g.StartRoad();
            var wave=g.Enemies.Where(e=>e.WalkerAssault).ToArray();
            Expect(wave.Length==3&&wave.All(e=>e.Dormant),"three sleeping assault walkers");
            g.Enemies=wave;g.WorldX=12900;
            Expect(g.Input("fire")&&wave[0].Rising>0&&wave[0].Rising<wave[1].Rising&&
                wave[1].Rising<wave[2].Rising,"one cloud wakes the three in order");
            foreach(var e in wave){
                e.Rising=0;e.World=g.WorldX+54;
            }
            g.LineEnemy(wave[0],g.WorldX,1f/fps);
            g.LineEnemy(wave[1],g.WorldX,1f/fps);
            Expect(wave[0].Windup>0&&wave[1].Windup==0&&
                SliceStage.Compose(g).Any(m=>m.text=="ХВАТКА!  /  S"),"one telegraphed grab at a time");
            float hp=g.Life;
            float before=g.WorldX;
            g.WorldX-=160;
            for(int i=0;i<fps&&wave[0].Windup>0;i++)g.LineEnemy(wave[0],g.WorldX,1f/fps);
            Expect(wave[0].Windup==0&&g.Life==hp,"moving out avoids the grab");
            g.WorldX=before;
            g.LineEnemy(wave[1],g.WorldX,1f/fps);
            Expect(wave[1].Windup==0,"grab recovery leaves a reply window");
            g.WorldX-=160;
            for(int i=0;i<fps&&g.Time<=wave[0].FieldFollowUpAt;i++)g.Tick(1f/fps,0);
            g.WorldX=before;
            wave[1].World=before+54;
            g.LineEnemy(wave[1],g.WorldX,1f/fps);
            Expect(wave[1].Windup>0,$"second attacker can take its turn, time={g.Time} cooldown end={wave[0].FieldFollowUpAt}");
            Console.WriteLine($"PASS 155 at {fps} fps: staggered wakes, grab warning, dodge and follow-up");
        }
        static void EconomyBalanceChecks(CampaignData data){
            foreach(var (id,start,level,price,rareKey,rareCost) in new[]{
                ("02.03",3750,1,8,"buyRareHerbs",28), ("04.02",3380,4,10,"buyRareInsoles",38),
                ("06.01",220,7,14,"buyRareCharm",51), ("10.01",220,10,18,"buyRareHerbs",40)}){
                void Expect(bool ok,string part){if(!ok)throw new Exception($"105 balance {id}: {part}");}
                SliceGame Road(int rank){
                    var game=new SliceGame(data);
                    Expect(game.Flow.RestoreCheckpoint(id,"obrez",false,false),"scene");
                    game.ResetStage();
                    game.WorldX=start;
                    game.growth.xp=FloorXP(rank);
                    game.StartRoad();
                    return game;
                }

                var g=Road(level);
                var fresh=Road(1);
                var ranked=g.Enemies.Where(e=>e.Level>0).ToArray();
                Expect(ranked.Length>0&&ranked.All(e=>Math.Abs(e.Level-level)<=1),"ranks near entry level");
                int bonusHp=g.Enemies.Zip(fresh.Enemies,(a,b)=>a.MaxHealth-b.MaxHealth).Max();
                Expect(bonusHp==(level>=7?1:0),"limited health growth");
                int damage=16+ranked.Max(e=>e.AttackBonus);
                var damageByMode=new int[3];
                for(int mode=0;mode<damageByMode.Length;mode++){
                    g.Difficulty=mode;
                    damageByMode[mode]=g.Incoming(damage);
                }
                g.Difficulty=1;
                Expect(damageByMode[0]<damageByMode[1]&&damageByMode[1]<damageByMode[2],"difficulty damage");
                int normal=g.Incoming(damage);
                if(level>1){
                    Expect(g.Input("stats"),"open stats");
                    for(int i=0;i<3;i++)Expect(g.Input("defense"),"buy defense rank");
                    Expect(normal-g.Incoming(damage)>=4,"defense exceeds the rank surcharge");
                    if(level>=7){
                        float speed=g.RunSpeed;
                        for(int i=0;i<3;i++)Expect(g.Input("speed"),"buy speed rank");
                        Expect(Math.Abs(g.RunSpeed/speed-1.24f)<.001f,"run speed increases by 24%");
                    }
                    Expect(g.Input("close"),"close stats");
                }
                int defended=g.Incoming(damage);

                int cash=g.Coins, waterDrops=0, coinDrops=0, bottleDrops=0;
                for(int i=0;i<12;i++){
                    var foe=new Foe(start+250,i%2==0?Foe.Courier:1);
                    g.Damage(foe,9);
                    waterDrops+=g.SpoilsDrops.Count(d=>d.Kind==SpoilsKind.Water);
                    coinDrops+=g.SpoilsDrops.Count(d=>d.Kind==SpoilsKind.Coin);
                    bottleDrops+=g.SpoilsDrops.Count(d=>d.Kind==SpoilsKind.Medkit);
                    g.SpoilsStep(foe.World,0);
                    int paid=g.Coins;
                    g.Damage(foe,9);
                    Expect(g.Coins==paid&&g.DropCount==0,"duplicate defeat and pickup");
                }
                int earned=g.Coins-cash;
                bool first=id=="02.03";
                int orderReward=g.OrderDone?OrderCoins(g.Chapter):0;
                Expect(bottleDrops==(first?0:1)&&waterDrops+bottleDrops==(g.Chapter<=4?3:1)&&
                    coinDrops==(first?6:2)&&earned==(first?24:g.Chapter>=8?6:7)+orderReward,
                    $"twelve defeats and collected spoils: water={waterDrops}, bottles={bottleDrops}, coins={coinDrops}, reward={earned}, order={orderReward}");
                if(first)Expect(new[]{3950,4680,5650,7120,8740,9660}.All(g.Water.Contains)&&g.Water.Length<=8,
                    "opening water points and limited supply");
                else if(g.Chapter>4)Expect(g.Water.Zip(g.Water.Skip(1),(a,b)=>b-a).All(gap=>gap>=(g.Chapter>=9?1650:1450)),"spaced road water");
                Expect(g.Input("retry")&&g.Coins==cash&&g.Drinks==0&&g.Chain==0,"retry restores bag and chain");

                g.Coins=80;
                g.drinks=2;
                g.medkits=1;
                g.SaveBag();
                string save=g.Checkpoint();
                var loaded=new SliceGame(data);
                Expect(loaded.RestoreCheckpoint(save)&&loaded.Checkpoint()==save&&loaded.Medkits==1&&loaded.Drinks==2,"saved stock and ranks");
                float life=loaded.Life;
                loaded.WorldX=loaded.StoreWorld+161;
                Expect(!loaded.Input("store")&&!loaded.Input("buyWater")&&!loaded.Input(rareKey),"distant store denied");
                loaded.WorldX=loaded.StoreWorld+160;
                if(id=="04.02"||id=="10.01"){
                    Expect(!loaded.StorePresent&&!loaded.Input("store"),"no duplicate road kiosk");
                    continue;
                }
                Expect(loaded.Input("store")&&loaded.WaterPrice==price&&
                    SliceStage.Compose(loaded).Any(m=>m.action=="buyWater"&&m.text==$"Купить · {price}"),"nearby shop and displayed price");
                Expect(loaded.Input("buyWater")&&loaded.Coins==80-price&&loaded.Drinks==3&&loaded.Life==life,"buy without consuming");
                var bulk=Road(level);
                bulk.WorldX=bulk.StoreWorld;bulk.Coins=200;
                Expect(bulk.Input("store"),"reenter store");
                for(int d=0;d<6;d++)Expect(bulk.Input("buyWater"),"six purchases in one visit");
                Expect(!bulk.Input("buyWater")&&bulk.Drinks==6&&bulk.Coins==200-price*6,"capacity and price");
                Expect(loaded.Input(rareKey)&&loaded.Coins==80-price-rareCost,"merchant upgrade cost");
                int heal=18+loaded.HealBonus;
                loaded.Life=45;
                Expect(loaded.Input("close")&&!loaded.Input("quickMedkit")&&loaded.Life==45&&
                    loaded.Input("quickWater")&&loaded.Life==45+heal&&loaded.Drinks==2,"water heals only when used");
                Console.WriteLine($"PASS 105 balance {id}: rank {level}/{ranked.Min(e=>e.Level)}–{ranked.Max(e=>e.Level)}, +{bonusHp} HP, " +
                    $"hit easy/normal/hard {string.Join("/",damageByMode)}, defense {normal}->{defended}, " +
                    $"12 defeats +{earned} coins, drops {coinDrops} coin/{waterDrops} water, {g.Water.Length} road water, " +
                    $"water {price}, rare {rareCost}, heal {heal}");
            }
        }
        static void BetaRouteChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("113–122: "+part);}
            var old=new SliceGame(data);
            Expect(old.Flow.RestoreCheckpoint("07.07","special",false,false),"luggage scene");
            old.ResetStage();old.WorldX=SquareExit;
            string[] fields=old.Checkpoint().Split('|');
            fields[3]="10080";
            string body=string.Join("|",fields.Take(fields.Length-1));
            var resumed=new SliceGame(data);
            Expect(resumed.RestoreCheckpoint(body+"|"+CheckpointChecksum(body).ToString("X8"))&&
                resumed.WorldX==SquareExit,"legacy luggage checkpoint");
            foreach(var (scene,item,oldBoundary,boundary) in new[]{
                ("06.02","maxim",10360,WagonExit),("07.04","special",7880,SquareBags),
                ("07.07","special",11340,SquareExit),("08.04","gas",9920,HollandExit),
                ("06.02","maxim",Beta152WagonExit,WagonExit),("08.04","gas",Beta152HollandExit,HollandExit)}){
                var prior=new SliceGame(data);
                Expect(prior.Flow.RestoreCheckpoint(scene,item,false,false),"legacy boundary scene "+scene);
                prior.ResetStage();prior.WorldX=boundary;
                string[] record=prior.Checkpoint().Split('|');
                if(oldBoundary!=Beta152WagonExit&&oldBoundary!=Beta152HollandExit)record[0]="3";
                record[3]=oldBoundary.ToString();
                string legacyBody=string.Join("|",record.Take(record.Length-1));
                var upgraded=new SliceGame(data);
                Expect(upgraded.RestoreCheckpoint(legacyBody+"|"+CheckpointChecksum(legacyBody).ToString("X8"))&&
                    upgraded.WorldX==boundary&&upgraded.Flow.Selected==item,"beta142/152 boundary migration "+scene);
            }
            foreach(var (scene,start,item,oldEnd,newEnd) in new[]{
                ("06.01",220,"maxim",10360,WagonExit),("07.03",220,"special",7880,SquareBags),
                ("08.03",Formation,"gas",9920,HollandExit)}){
                var extended=new SliceGame(data);
                Expect(extended.Flow.RestoreCheckpoint(scene,item,false,false),"extended scene "+scene);
                extended.ResetStage();extended.WorldX=start;extended.StartRoad();
                Expect(extended.Goal==newEnd&&extended.Enemies.Count(e=>e.World>oldEnd)>=6&&
                    extended.ActiveCanopies.Any(c=>c.Center>oldEnd&&c.Height>=400),"new authored groups and upper route "+scene);
                if(scene=="08.03")Expect(extended.Enemies.Where(e=>e.World>oldEnd).All(e=>e.Walker&&e.Rising<0),"new white walkers remain dormant");
            }
            var approach=new SliceGame(data);
            Expect(approach.Flow.RestoreCheckpoint("07.06","special",false,false),"controller approach");
            approach.ResetStage();approach.WorldX=SquareBags;approach.StartRoad();
            Expect(approach.Goal-SquareBags>=3400&&approach.ActiveCanopies.Any(p=>p.Height>=400),"long approach with high platforms");
            float hp=approach.Life;
            for(int i=0;i<180;i++)approach.Tick(1f/60,0);
            Expect(approach.Life==hp&&!approach.Stamp,"no damage outside gust reach");
            var street=new SliceGame(data);
            Expect(street.Flow.RestoreCheckpoint("09.03","maxim",false,false),"pre-boss street");
            street.ResetStage();street.WorldX=LastStart("09.03");street.StartRoad();
            Expect(street.StoreAvailable,"entry kiosk");
            street.WorldX=(street.origin+street.goal)*.5f;
            Expect(!street.StoreAvailable,"no kiosk on the road");
            street.WorldX=street.goal-360;
            Expect(street.StoreAvailable&&street.Input("secret")&&street.StoreOpen,"last stop kiosk");
            var fight=new SliceGame(data);
            Expect(fight.Flow.RestoreCheckpoint(SliceFlow.Shawarma,"maxim",false,false),"shawarma scene");
            fight.ResetStage();fight.WorldX=LastStart(SliceFlow.Shawarma);fight.StartRoad();
            Expect(!fight.StorePresent&&!fight.Input("store")&&!fight.Tempted&&fight.LastObjective.Length>0,"focused arena");
            Console.WriteLine("PASS beta: legacy luggage save, long approach, gust reach, pre-boss kiosks and arena");
        }
        static void ReleaseRouteChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("123–132: "+part);}
            var square=new SliceGame(data);
            Expect(square.Flow.RestoreCheckpoint("02.03","obrez",false,false),"square checkpoint");
            square.ResetStage();square.WorldX=3750;square.StartRoad();
            Expect(square.Water.Any(x=>x>square.origin&&x-square.origin<=260),"kettle before first rush");
            square.Life=35;square.drinks=1;
            Expect(SliceStage.Compose(square).Any(m=>m.text=="1  /  КИПЯТОК"&&m.action=="quickWater"),"urgent water prompt");
            Expect(square.Input("quickWater")&&square.Life==53&&square.Drinks==0,"explicit kettle use");
            foreach(int fps in new[]{15,30,60}){
                var murino=new SliceGame(data);
                Expect(murino.Flow.RestoreCheckpoint("10.02","maxim",false,false),"Murino checkpoint");
                murino.ResetStage();murino.WorldX=LastStart("10.02");murino.StartRoad();
                Expect(murino.ActiveCanopies.Any(p=>p.Height>=530),"upper Murino crossing");
                // The parasite approach in 10.02 is quiet. The pursuing gopnik tests the next yard.
                Expect(murino.Flow.RestoreCheckpoint("10.03","maxim",false,false),"Murino yard checkpoint");
                murino.ResetStage();murino.WorldX=LastStart("10.03");murino.StartRoad();
                var hood=murino.Enemies.First(e=>e.Kind==LastKind.Hood&&e.Pursuer);
                var roof=murino.ActiveCanopies.Where(p=>p.Height>=90&&p.Height<=130).OrderBy(p=>p.Center).First();
                murino.WorldX=roof.Center;murino.Height=roof.Height;hood.World=roof.Center-145;
                hood.Active=true;hood.Cooldown=0;murino.Enemies=new[]{hood};
                bool hop=false,pose=false;
                for(int i=0;i<fps*3;i++){
                    murino.Tick(1f/fps,0);
                    if(hood.Hop<=0)continue;
                    hop=true;
                    pose|=SliceStage.Compose(murino).Any(m=>m.art=="hoodmove"&&m.t==514);
                }
                Expect(hop&&pose,"gopnik follows player and shows airborne pose at "+fps);
            }
            Console.WriteLine("PASS 123–132: first rush supplies, explicit healing prompt, upper Murino crossing and gopnik hop");
        }
        static void PrintReleaseChecks(CampaignData data){
            var g=new SliceGame(data);
            if(!g.Flow.RestoreCheckpoint("04.01","mosin",false,false))throw new Exception("142 facade scene");
            g.ResetStage();g.WorldX=220;g.StartRoad();
            g.HitSkyline(g.WorldX+240,1);
            var marks=SliceStage.Compose(g);
            if(g.Ruins.Count==0||!marks.Any(m=>m.art=="ruinprint"&&m.r>m.l&&m.b>m.t))
                throw new Exception("142 textured facade missing after impact");
            if(!g.Input("retry")||g.Ruins.Count!=0||SliceStage.Compose(g).Any(m=>m.art=="ruinprint"))
                throw new Exception("142 facade damage survived checkpoint retry");
            Console.WriteLine("PASS 139: textured architectural breach, rubble and checkpoint reset");
        }
        static void MoldReverseGripChecks(CampaignData data){
            void Expect(bool ok,string part){if(!ok)throw new Exception("Mold reverse grip: "+part);}
            var g=new SliceGame(data);
            Expect(g.Flow.RestoreCheckpoint("12.06","mosin",false,false),"enter duel");
            g.ResetStage();g.WorldX=LastStart("12.06");g.StartRoad();
            Expect(g.Grounded&&g.ArmedMold&&g.Flow.Selected=="mosin","armed ground pose");
            g.Running=true;
            static (string,int,int,int,int,bool,float,float,float,float,float) Ink(StageMark m)
                =>(m.art,m.l,m.t,m.r,m.b,m.flip,m.x,m.y,m.w,m.h,m.angle);
            (StageMark body,StageMark arm) Frame(int beat,bool reverse){
                g.Stride=60*beat;
                g.MovingBackwards=reverse;
                var frame=SliceStage.Compose(g,false);
                return (frame.Single(m=>m.art=="moldrun"||m.art=="moldswing"||m.art=="moldrest"),
                    frame.Single(m=>m.art=="arms"&&!m.equipmentIcon));
            }
            foreach(int direction in new[]{-1,1}){
                g.Facing=direction;
                for(int beat=0;beat<8;beat++){
                    var forward=Frame(beat,false);
                    var mirroredBeat=Frame(7-beat,false);
                    var backward=Frame(beat,true);
                    Expect(Ink(forward.body)!=Ink(backward.body),"different atlas cell");
                    Expect(Ink(backward.body)==Ink(mirroredBeat.body)&&Ink(backward.arm)==Ink(mirroredBeat.arm),
                        $"body and grip share the reversed beat {beat}, facing {direction}");
                    Expect(backward.body.flip==(direction<0)&&backward.arm.flip==(direction<0),"aim direction preserved");
                }
            }
        }
        static void CampaignMechanicChecks(CampaignData data,int fps){
            void Expect(bool ok,string part){if(!ok)throw new Exception($"196/197/204 at {fps} fps: {part}");}
            void Wait(SliceGame game,float seconds,int axis=0){
                for(int i=0;i<Math.Ceiling(seconds*fps);i++)game.Tick(1f/fps,axis);
            }
            SliceGame Station(float x){
                var game=new SliceGame(data);
                Expect(game.Flow.RestoreCheckpoint("04.06","obrez",false,false),"valve entry");
                game.ResetStage();game.BeginBattle(false);
                game.WorldX=game.CameraX+x;
                return game;
            }
            bool Valve(SliceGame game)=>game.AimFire(StationValveX,StationValveY);
            var g=Station(SteamCenter-SteamRadius);
            Wait(g,.7f);
            Expect(g.ValveBaited&&SliceStage.Compose(g).Any(m=>m.text=="ВЫСТРЕЛИТЕ В ВЕНТИЛЬ"),"ground mark on steam boundary");
            int hp=g.Boss;
            Expect(Valve(g)&&g.StationSteam>0&&g.Boss==hp,"aimed valve hit");
            float life=g.Life;
            Wait(g,1.05f);
            Expect(g.SteamIntercepted&&g.SlickTime.All(t=>t==0)&&g.Life==life,"steam intercepts the baited salvo");
            float cooldown=g.ValveCooldown;
            Expect(Valve(g)&&g.ValveCooldown==cooldown,"valve cannot be reopened while charging");
            Expect(g.Input("retry")&&g.StationSteam==0&&g.ValveCooldown==0&&!g.SteamIntercepted,"valve retry reset");

            g=Station(SteamCenter-SteamRadius-1);
            Wait(g,.7f);
            Expect(!g.ValveBaited&&Valve(g),"lob just outside the corridor");
            life=g.Life;
            Wait(g,1.05f);
            Expect(!g.SteamIntercepted&&g.SlickTime.Any(t=>t>0)&&g.Life<life,"outside lob still hits");

            g=Station(SteamCenter);
            Wait(g,1.7f);
            Expect(g.SlickTime.Any(t=>t>0)&&Valve(g)&&g.SlickTime.All(t=>t==0),"steam clears an existing slick");

            SliceGame ShieldStation(){
                var game=Station(SteamCenter);
                game.BoostForCheck();
                for(int i=0;i<fps*25&&!game.Shield&&!game.Lost;i++){
                    if(DuelChecks.Oil(game))game.Input("jump");
                    game.Tick(1f/fps,0,true,false);
                }
                Expect(game.Shield&&!game.Lost,"regular shots reach shield");
                for(int i=0;i<fps*4;i++){
                    if(!game.Flash&&game.attackWait<=0&&game.RoundReady&&game.Grounded&&game.WaveWarning>.25f)return game;
                    game.Tick(1f/fps,0);
                }
                throw new Exception("shield cue");
            }
            g=ShieldStation();
            var normal=ShieldStation();
            Expect(Valve(g)&&g.Shield,"valve does not bypass shield");
            life=g.Life;
            for(int i=0;i<fps*2&&!g.SteamIntercepted;i++){
                g.Tick(1f/fps,0);normal.Tick(1f/fps,0);
            }
            Expect(g.SteamIntercepted&&g.WaveX==0&&g.Life==life,"steam catches the shield wave");
            Expect(g.Input("turbo")&&normal.Input("turbo"),"both routes still need transformation");
            for(int i=0;i<fps*.75f&&g.Arena;i++){
                g.Tick(1f/fps,1);normal.Tick(1f/fps,1);
            }
            Expect(g.Id=="04.07"&&g.Relic(0)&&g.StationSteam==0&&normal.Arena,"steam makes the ram faster");
            Wait(normal,.75f,1);
            Expect(normal.Id=="04.07"&&normal.Relic(0),"old ram still exits with the tablet");

            SliceGame Roof(float x,float height){
                var game=new SliceGame(data);
                Expect(game.Flow.RestoreCheckpoint("05.03","obrez",false,false),"roof entry");
                game.ResetStage();game.WorldX=RoofPatrol;game.BoostForCheck();game.StartRoad();
                // Isolate the live gun crew for the cover comparison.
                game.Enemies=new[]{game.Enemies.Single(e=>e.Crew)};
                game.WorldX=x;game.Height=height;
                return game;
            }
            g=Roof(5530,0);
            Expect(SliceStage.Compose(g).Any(m=>m.text=="НИЗ →  ЗАПРЫГНИТЕ НА НАСТИЛ С УКРЫТИЕМ"),"roof fork cue");
            Expect(g.Input("jump"),"jump onto lower walkway");
            for(int i=0;i<fps*2&&(!g.Grounded||g.Height!=RoofCoverHeight);i++)g.Tick(1f/fps,1);
            Expect(g.Grounded&&g.Height==RoofCoverHeight,"landed on lower cover");
            var exposed=Roof(g.WorldX,0);
            life=g.Life;
            Wait(g,2.4f);Wait(exposed,2.4f);
            Expect(g.Life==life&&exposed.Life<life&&!g.RoofPrizeTaken,"live burst hits the exposed lane only");
            for(int i=0;i<fps*4&&!g.EngineAlive;i++)g.Tick(1f/fps,1);
            Expect(g.EngineAlive,"lower branch reaches train");

            g=Roof(6060,RoofHighHeight);
            int coins=g.Coins;
            Wait(g,.95f);
            Expect(!g.RoofHighEntry.Solid&&g.Height<RoofHighHeight&&!g.RoofPrizeTaken,"waiting collapses the brittle panel");
            Expect(g.Input("retry")&&g.RoofHighEntry.Solid&&g.Coins==coins&&!g.RoofPrizeTaken,"fragile roof resets");

            g=Roof(5725,RoofCoverHeight);
            Expect(g.Input("turbo"),"use the learned bounce from the lower walkway");
            for(int i=0;i<fps*2&&!g.Grounded;i++)g.Tick(1f/fps,g.WorldX<5780?1:0);
            Expect(g.Height==270&&g.Input("jump"),"climb from the upper step");
            for(int i=0;i<fps*2&&!g.Grounded;i++)g.Tick(1f/fps,1);
            Expect(g.Height==RoofHighHeight&&g.RoofHighEntry.Contains(g.WorldX),"land on the first brittle panel");
            int beforePrize=g.Coins;
            for(int i=0;i<fps&&g.WorldX<6110;i++)g.Tick(1f/fps,1);
            Expect(g.RoofHighEntry.WarningLeft>0&&g.Input("jump"),"take off from the warned panel");
            for(int i=0;i<fps*2&&!g.Grounded;i++)g.Tick(1f/fps,g.WorldX<6355?1:0);
            Expect(g.Height==RoofHighHeight&&g.WorldX>RoofCrewX&&g.Input("jump"),"jump over the second seam");
            for(int i=0;i<fps*2&&g.WorldX<g.RoofHighExit.Left+24;i++)g.Tick(1f/fps,1);
            Wait(g,.8f);
            Expect(g.RoofPrizeTaken&&g.Coins==beforePrize+RoofRiskPrize,
                $"upper landing x={g.WorldX:F0} height={g.Height:F0} prize={g.RoofPrizeTaken} coins={g.Coins-beforePrize}");
            Wait(g,.25f);
            Expect(g.Coins==beforePrize+RoofRiskPrize,"roof prize only once");
            for(int i=0;i<fps*4&&!g.EngineAlive;i++)g.Tick(1f/fps,1);
            Expect(g.EngineAlive,"upper branch reaches train");
            for(int i=0;i<fps*30&&g.Id=="05.03"&&!g.Lost;i++){
                if(g.EngineJumpCue)g.Input("jump");
                if(g.EngineAlive)g.AimFire(g.EngineWorld-g.CameraX,542);
                g.Tick(1f/fps,1);
            }
            Expect(g.Id=="05.04"&&g.Relic(1),"train victory at the shared exit");

            var source=new SliceGame(data);
            Expect(source.RecordWeaponUse("mosin")&&source.RecordWeaponUse("mosin")&&source.RecordWeaponUse("gas")&&
                !source.RecordWeaponUse("tablet"),"only supported weapons count");
            int[] counts=source.ExportWeaponUsage();
            counts[1]=int.MaxValue;
            Expect(source.ExportWeaponUsage()[1]==0&&!source.ImportWeaponUsage(new[]{-1})&&
                !source.ImportWeaponUsage(new[]{0,0,0,0,0,0,-1}),"validate and copy the exported counts");
            g=new SliceGame(data);
            Expect(g.ImportWeaponUsage(source.ExportWeaponUsage()),"transfer usage to the restored run");
            Expect(g.Flow.RestoreCheckpoint("12.06","maxim",false,false),"adaptive duel entry");
            g.ResetStage();g.WorldX=LastStart("12.06");g.StartRoad();g.BoostForCheck();g.Streaming=true;
            Expect(!g.RecordWeaponUse("maxim"),"duel cannot change the run favorites");
            var foe=g.Enemies.Single();
            int seen=0;
            bool preciseCounter=false, favoriteOpening=false;
            var order=new[]{MirrorWeapon.Special,MirrorWeapon.Obrez,MirrorWeapon.Pistol,MirrorWeapon.Maxim,
                MirrorWeapon.Conductor,MirrorWeapon.Mosin,MirrorWeapon.Gas};
            for(int i=0;i<fps*40&&!g.Lost&&foe.Health>0;i++){
                if(g.MirrorThreat){
                    int move=g.MirrorStrikes<MirrorLessons?g.MirrorStrikes:MirrorLessons+(g.MirrorStrikes-MirrorLessons)%2;
                    Expect(g.MirrorItem==order[move],"personalized warning sequence");
                    seen|=1<<(int)g.MirrorItem;
                    if(g.MirrorLead<.24f&&g.Grounded&&!g.Sliding)g.Input(g.MirrorPattern==1?"slide":"jump");
                }
                bool favorite=g.MirrorStrikes>=MirrorLessons;
                if(g.MirrorPreciseCounter){
                    favoriteOpening=true;
                    g.AimFire(foe.World-g.CameraX,foe.Foot-82);
                }
                g.Tick(1f/fps,1,!favorite||!g.MirrorThreat&&!g.MirrorPreciseCounter,false);
                preciseCounter|=g.mirrorPreciseLanded;
                if(g.mirrorPreciseLanded)Expect(!g.MirrorPreciseCounter,"one precise hit per opening");
                if(g.MirrorStrikes<order.Length)Expect(foe.Health>0,"all seven demonstrations are mandatory");
            }
            Expect(!g.Lost&&foe.Health==0&&seen==127&&favoriteOpening&&preciseCounter&&g.MirrorStrikes<9,
                $"favorite counters lost={g.Lost} foe={foe.Health} arsenal={seen} opening={favoriteOpening} precise={preciseCounter} strikes={g.MirrorStrikes}");
            Wait(g,3f,1);
            Expect(g.Id=="12.07","duel still exits to the authored ending");
            Console.WriteLine($"PASS 196/197/204 at {fps} fps: valve and shield ram, both roof branches, seven weapons and favorite counters");
        }

        internal static void PressureChecks(CampaignData data){
            foreach(int fps in new[]{15,30,60})CampaignMechanicChecks(data,fps);
            MixChecks(data);CartChecks(data);MedusaPhaseHandoffChecks(data);CartArsenal(data);MoldReverseGripChecks(data);StationWarnings(data);NewFoeAndEconomyChecks(data);CharacterAndArsenalChecks(data);
            foreach(int fps in new[]{15,30,60})LineAssaultChecks(data,fps);
            BetaRouteChecks(data);
            ReleaseRouteChecks(data);
            PrintReleaseChecks(data);
            EconomyBalanceChecks(data);
            foreach(int fps in new[]{15,30,60}){RouteExpansionChecks(data,fps);StrikeChecks(data,fps);PounceChecks(data,fps);}
            Console.WriteLine("PASS 71-73: tier cancellation, strike and independent channels");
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
                        if(ix==1&&DuelChecks.Oil(g)||ix==2&&g.EngineJumpCue||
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
                for(int i=0;i<60*56&&boss.Health>0&&!g.Lost;i++){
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
