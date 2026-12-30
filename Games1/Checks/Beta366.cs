#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void Beta366(CampaignData data)
        {
            void Require(bool ok,string context){
                if(!ok)throw new InvalidOperationException("366 "+context);
            }
            foreach(int fps in new[]{15,30,60}){
                float dt=1f/fps;
                foreach(int gear in new[]{1,2,3}){
                    var g=Wave234Road(data,"10.03","conductor",MurinoEast);
                    var e=g.Enemies.Single(f=>f.SeedGear==gear);
                    g.Enemies=new[]{e};e.World=g.WorldX+314;
                    e.Direction=-1;e.Windup=.01f;e.Rise=0;
                    g.hoodShotDelay=0;
                    for(int i=0;i<fps;i++)g.LastHood(e,-314,314,dt);
                    Require(g.Hazards.Count==(gear==1?10:1),"burst rate "+gear+" at "+fps);
                    Require(g.Hazards.All(p=>p.dx<0&&p.hoodSeed&&p.load==gear&&(p.gravity>0)==(gear==2)),"attack trajectory");
                    Require(SliceStage.Compose(g).Any(m=>m.art=="hood366"),"seed specialist missing");
                    if(gear==1){
                        e.SeedsLeft=7;e.Stagger=.3f;g.LastHood(e,-314,314,dt);
                        Require(e.SeedsLeft==0,"interrupted burst");
                    }
                }
                var cache=Terrain237Road(data,"04.02",3380);
                Terrain237OpenPit(cache,1);
                cache.WorldX=(cache.PitLeft+cache.PitRight)*.5f;
                cache.drinks=0;
                cache.Water=new[]{(int)cache.PitRight+43};
                for(int n=0;n<fps;n++)cache.Tick(dt,0);
                foreach(int direction in new[]{1,-1}){
                    int before=cache.Drinks;
                    for(int n=0;n<fps*7&&!cache.NicheTaken(direction);n++)cache.Tick(dt,direction);
                    Require(cache.NicheTaken(direction)&&cache.Drinks==before+1,"side alcove "+direction+" "+fps+" pos "+cache.WorldX+" y "+cache.Height+" limit "+cache.NicheX(direction)+" drinks "+cache.Drinks+" before "+before+" taken "+cache.NicheTaken(direction)+" lost "+cache.Lost);
                    for(int n=0;n<5;n++)cache.Tick(dt,0);
                    Require(cache.Drinks==before+1&&cache.Water[0]!=0,"duplicate or through-ceiling pickup");
                }
                var weapon=Wave234Road(data,"10.03","conductor",MurinoEast);
                weapon.WrapCount=6;
                weapon.run.charmActive=1<<10;
                Require(weapon.AimFire(weapon.X+340,530)&&weapon.WrapCount==7&&weapon.WrapRadius>=255,"double meat and hot charm");
                weapon.WrapStep(.52f);
                Require(SliceStage.Compose(weapon).Count(m=>m.art=="food366")>=10,"ingredient prints");
                var play=Wave234Road(data,"02.03","obrez",3750);
                play.Enemies=Array.Empty<Foe>();
                Require(play.Input("slide"),"slide entry");
                int poses=0;
                for(int i=0;i<fps&&play.Sliding;i++){
                    var art=SliceStage.Compose(play).Single(m=>m.art=="slide366");
                    poses|=art.l switch{50=>1,750=>2,27=>4,850=>8,_=>0};
                    play.Tick(dt,0);
                }
                Require(poses==15&&!play.Sliding,"four printed slide poses "+fps);
                Console.WriteLine("PASS 366 at "+fps+" fps: slide, ten seeds, interruption, grenade, sniper");
            }
        }
    }
}
#endif
