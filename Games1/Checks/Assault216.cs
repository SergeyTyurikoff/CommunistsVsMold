#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Assault216(CampaignData data)
        {
            foreach(int fps in new[]{15,30,60}){
                float dt=1f/fps;
                void Check(bool ok,string part){
                    if(!ok)throw new Exception($"216 at {fps} fps: {part}");
                }
                SliceGame Start(float life=84){
                    var game=new SliceGame(data);
                    Check(game.Flow.Campaign.JumpToScene("03.12"),"scene entry");
                    game.WorldX=9900;
                    game.Life=life;
                    game.StartRoad();
                    return game;
                }
                void Finish(SliceGame game){
                    for(int i=0;i<6*fps&&game.Id=="03.12"&&!game.Lost;i++)game.Tick(dt,1);
                    Check(game.Id=="03.13"&&!game.Lost&&game.Charge==1&&!game.Mushroom,"exit with full charge");
                    Check(game.Scattered==30&&game.RushHits.All(hit=>hit>0),"all thirty contacts");
                }

                var still=Start();
                for(int i=0;i<fps/6;i++)still.Tick(dt,0);
                Check(still.RushFighters[0].World<RushPoints[0]&&still.RushFighters[9].World==RushPoints[9]&&
                    still.RushFighters[10].World==RushPoints[10],"staggered advance");
                bool warned=false, lunged=false;
                int woundsBefore=still.wounds;
                int lastWounds=woundsBefore;
                float lastWoundTime=-1;
                for(int i=0;i<6*fps&&still.Time<5.8f&&!still.Lost;i++){
                    still.Tick(dt,0);
                    warned|=still.RushFighters.Any(fighter=>fighter.Phase==RushPhase.Windup);
                    lunged|=still.RushFighters.Any(fighter=>fighter.Phase==RushPhase.Lunge);
                    if(still.wounds==lastWounds)continue;
                    Check(warned&&lunged&&still.RushFighters.Any(fighter=>fighter.Spent),"damage follows a telegraphed lunge");
                    Check(still.wounds==lastWounds+1&&still.Time-lastWoundTime>=1-dt,"shared damage cooldown");
                    lastWounds=still.wounds;
                    lastWoundTime=still.Time;
                }
                Check(still.wounds>=woundsBefore+2&&still.Life>0&&still.Scattered==0,"stationary player can be hit");
                for(int i=0;i<fps&&!still.Lost;i++)still.Tick(dt,0);
                Check(still.TimedOut&&still.Input("retry"),"timeout and retry");
                Check(still.Scattered==0&&still.RushHits.All(hit=>hit==0)&&
                    still.RushFighters.Select(fighter=>fighter.World).SequenceEqual(RushPoints.Select(point=>(float)point)),
                    "retry restores the entire wave");
                Finish(still);

                var airborne=Start();
                for(int i=0;i<fps&&airborne.WorldX<10220;i++)airborne.Tick(dt,1);
                Check(airborne.Input("jump"),"jump over the front rank");
                for(int i=0;i<fps&&airborne.WorldX<10690;i++)airborne.Tick(dt,1);
                Check(airborne.Scattered==0&&airborne.RushHits[0]==0,"no ram above the crowd");
                for(int i=0;i<fps&&airborne.WorldX>10595;i++)airborne.Tick(dt,-1);
                for(int i=0;i<fps&&!airborne.Grounded;i++)airborne.Tick(dt,0);
                Check(airborne.RushHits[0]>0,"return and descend onto the front rank");
                Check(airborne.Input("retry"),"retry after partial contact");
                Finish(airborne);

                var shot=Start();
                shot.Flow.RestoreSelection("mosin");
                Check(shot.AimFire(shot.X+200,100)&&!shot.HitTarget&&shot.Scattered==0,"aim above the silhouettes");
                for(int i=0;i<fps;i++)shot.Tick(dt,0);
                var target=shot.RushFighters.OrderBy(fighter=>fighter.World-fighter.HalfWidth).First();
                int targetIndex=Array.IndexOf(shot.RushFighters,target);
                float screenX=target.World-shot.CameraX;
                Check(target.World<RushPoints[targetIndex]-40&&SliceStage.Compose(shot).Any(mark=>
                    (mark.art=="enemywalk"||mark.art=="enemycast")&&Math.Abs(mark.x+mark.w*.5f-screenX)<.01f&&
                    Math.Abs(mark.y-target.Top)<.01f&&Math.Abs(mark.y+mark.h-target.Foot)<.01f&&
                    Math.Abs(mark.w-target.HalfWidth*2)<.01f&&!mark.flip&&target.World>shot.WorldX),"left-facing sprites attack from the right with matching bounds");
                Check(shot.AimFire(screenX,(target.Top+target.Foot)*.5f+shot.CameraLift)&&shot.HitTarget&&
                    shot.RushHits[targetIndex]>0,"aim at the displaced silhouette");
                Check(Math.Abs(shot.ImpactX-screenX)<=target.HalfWidth+.01f&&
                    shot.ImpactY>=target.Top-.01f&&shot.ImpactY<=target.Foot+.01f,"impact inside the drawn target");
                float impactWorld=shot.ImpactX+shot.CameraX;
                shot.Tick(dt,1);
                Check(Math.Abs(shot.ImpactX+shot.CameraX-impactWorld)<.01f,"impact stays at the contact point as the camera moves");

                var fragile=Start(.5f);
                for(int i=0;i<4*fps;i++)fragile.Tick(dt,0);
                Check(!fragile.Lost&&fragile.Life==.5f&&fragile.wounds>0,"contact preserves low health");
                Check(fragile.Input("retry"),"fragile retry");
                Finish(fragile);
                Check(fragile.Life==.5f,"fragile run stays passable without healing");
                Console.WriteLine($"PASS 216 crowd advance, attack, aim, ram, retry and exit at {fps} fps");
            }
        }
    }
}
#endif
