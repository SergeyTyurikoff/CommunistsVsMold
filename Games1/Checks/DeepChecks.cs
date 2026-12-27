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
                    duel.WorldX=duel.Giant.At-430;
                    int coins=duel.Coins;
                    for(int i=0;i<3;i++){
                        Require(duel.AimFire(duel.Giant.At-duel.CameraX,366),"weak spot");
                        for(int j=0;j<fps/2;j++)duel.Tick(dt,0);
                    }
                    Require(duel.Giant.Hp==0&&duel.Coins==coins+6,"giant drops");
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
            }
        }
    }
}
#endif
