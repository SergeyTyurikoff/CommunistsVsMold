using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal float SlowLeft, ImpactStop, Tremor, moveTime, prizeTime;
        internal string MoveText, prize, Report;
        internal int PerfectCount, Stomps;
        int wounds, startWins;
        bool usedBurst;
        const float KnockbackTime=.23f;
        float kickTime,kickSign;
        int heavyHits;
        internal float StunLeft { get; private set; }
        float dodgeWindow, bounceWait, reportTime;
        const float SweepRecovery=.90f, SweepStun=.42f, SweepReach=34f;
        float sweepReadyAt;
        internal bool CanBurst=>!DoubleEnabled||Grounded||!usedBurst;
        internal string Debrief=>reportTime>0?Report:null;

        void ClearReport(){Report=prize=null;reportTime=prizeTime=0;}
        void ResetMoves(){
            strikeTarget=null;StrikeCount=0;StrikeCooldown=StrikeWave=freeStrikeLeft=sweepReadyAt=0;
            PerfectCount=Stomps=wounds=0;startWins=Wins;usedBurst=false;
            SlowLeft=ImpactStop=Tremor=moveTime=dodgeWindow=bounceWait=creedSeconds=0;
            StunLeft=kickTime=0;heavyHits=0;
        }
        void MarkMove(string text,float seconds){MoveText=text;moveTime=seconds;}
        void ReactToHeavyHit(float source){
            kickTime=KnockbackTime;
            kickSign=float.IsNaN(source)?-Facing:source<WorldX?1:-1;
            dash=slide=jumpBuffer=dodgeWindow=0;
            strikeTarget=null;
            freeStrikeLeft=0;
            if(++heavyHits%2!=0)return;

            StunLeft=Chapter<=4?1.6f:.85f;
            hitDelay=StunLeft+.55f;
            burst=0;burstGap=0;
            flash=0;
        }
        float HitReactionStep(float dx,float dt){
            if(StunLeft>0){
                dx*=1-Math.Min(dt,StunLeft)/dt;
                StunLeft=Math.Max(0,StunLeft-dt);
                if(StunLeft==0)MarkMove("СНОВА В СТРОЮ",.55f);
            }
            if(kickTime<=0)return dx;
            float elapsed=Math.Min(dt,kickTime);
            dx=kickSign*640*(kickTime-.5f*elapsed)*elapsed/(KnockbackTime*dt);
            kickTime-=elapsed;
            return dx;
        }
        float LimitKnockback(float next){
            if(TryStationPitExit(next,WorldX,out float lip))return WorldX<lip?lip-.01f:lip+.01f;
            if(Height<=0||!Grounded)return next;
            foreach(var deck in ActiveCanopies)
                if(Height==deck.Height&&deck.Contains(WorldX))
                    return Math.Max(deck.Left,Math.Min(deck.Right,next));
            return next;
        }
        void Burst(){
            bool air=DoubleEnabled&&!Grounded;
            dash=HasPrint(LongDash)?.28f:.21f;
            if(air){
                usedBurst=true;
                dash*=HasCard(Overtime)?1.25f:1;
                // Check the fall, but keep gravity and one-way deck contact active.
                velocity=Math.Max(velocity,130);
                MarkMove("ВОЗДУШНЫЙ РЫВОК",.42f);
            }
            dodgeWindow=.108f;
        }
        bool Evaded(bool low){
            if(dash<=0&&!(low&&Sliding))return false;
            if(RivalActive)DodgeReply();
            if(DoubleEnabled&&dodgeWindow>0&&SlowLeft<=0){
                dodgeWindow=0;SlowLeft=HasCard(Strike)?.53f:.39f;PerfectCount++;
                MarkMove("В ПОСЛЕДНИЙ МИГ",.75f);
            }
            return true;
        }
        void SlideSweep(float next){
            if(!Sliding||Time<sweepReadyAt||!HumanRoadCombat||Height!=0||!GroundedAt(next))return;
            Foe target=null;
            float furthest=Math.Max(0,(next-WorldX)*Facing)+SweepReach;
            float closest=float.PositiveInfinity;
            foreach(var e in Enemies){
                if(!OrdinaryRoadFoe(e)||!StrikeEligible(e)||e.Rise!=0||e.Hover!=0||e.Hop>0||e.PounceFlight||
                    RoadSupport(e.World)!=0)continue;
                float ahead=(e.World-WorldX)*Facing;
                float distance=Math.Abs(ahead);
                if(ahead< -e.Width*.35f||ahead>furthest+e.Width||distance>=closest)continue;
                target=e;closest=distance;
            }
            if(target==null)return;
            target.CancelPounce();
            target.Windup=target.Sprint=target.Slam=0;
            target.CrossTierStrike=TierStrike.None;
            target.WindingWave=false;
            target.Tactic=TacticPhase.Pursue;target.TacticTime=0;
            target.Stagger=Math.Max(target.Stagger,SweepStun);
            target.Cooldown=Math.Max(target.Cooldown,SweepStun);
            target.Active=true;
            sweepReadyAt=Time+SweepRecovery;
            MarkMove("ПОДСЕЧКА",SweepStun);
        }
        void MoveClock(float dt){
            StrikeCooldown=Math.Max(0,StrikeCooldown-dt);
            StrikeWave=Math.Max(0,StrikeWave-dt);
            if(freeStrikeLeft>0&&(!OnRoad||Arena||Flying||InVault))freeStrikeLeft=0;
            moveTime=Math.Max(0,moveTime-dt);dodgeWindow=Math.Max(0,dodgeWindow-dt);
            bounceWait=Math.Max(0,bounceWait-dt);Tremor=Math.Max(0,Tremor-dt);
            if(!OnRoad&&!Arena){
                prizeTime=Math.Max(0,prizeTime-dt);reportTime=Math.Max(0,reportTime-dt);return;
            }
            creedSeconds=Math.Max(0,creedSeconds-dt);prizeTime=Math.Max(0,prizeTime-dt);
            reportTime=Math.Max(0,reportTime-dt);
        }
        float CombatDelta(float dt){
            float hold=Math.Min(dt,ImpactStop);
            ImpactStop-=hold;dt-=hold;
            float slow=Math.Min(dt,SlowLeft);SlowLeft-=slow;
            return dt-.62f*slow;
        }
        // Use the ordinary leap integrator so a displaced enemy cannot snap back to an old jump.
        static bool MobileFoe(Foe e)=>!e.Crew&&!e.Ceiling&&!e.Dormant&&
            e.Kind is LastKind.Plain or LastKind.Lizard or LastKind.Hood or LastKind.Dumpling;
        void KickAway(Foe e,float from,float distance){
            if(e.Health<=0||!MobileFoe(e))return;
            ThrowFoe(e,e.World==from?Facing:Math.Sign(e.World-from),distance);
        }
        void ThrowFoe(Foe e,int side,float distance){
            if(e.Health<=0){e.Knock=side;return;}
            float target=Math.Max(origin,Math.Min(goal-24,e.World+side*distance));
            float floor=0;
            foreach(var roof in ActiveCanopies)
                if(e.Kind==LastKind.Plain&&roof.Solid&&roof.Contains(target)&&roof.Height<=e.Rise+24)floor=Math.Max(floor,roof.Height);
            e.Tactic=TacticPhase.Pursue;e.TacticTime=0;
            e.WindingWave=false;e.Direction=-side;
            e.Windup=e.Sprint=0;e.Cooldown=.78f;e.Stagger=.39f;
            e.Hop=HopDuration;e.HopArc=372f;e.HopFromX=e.World;e.HopFromY=e.Rise;
            e.HopToX=target;e.HopToY=floor;e.Active=true;
            e.CancelPounce();
            SmashAt(target,568-floor,76,side);
        }
        Foe strikeTarget;
        int strikeFacing;
        float strikeAge,freeStrikeLeft;
        const float FreeStrikeTime=.32f, FreeStrikeSpeed=940f;
        internal const float StrikeRadius=174f;
        internal float StrikeWave,PounceHitX,PounceHitY;
        internal int StrikeCount;
        internal float StrikeCooldown;
        internal bool Pouncing=>strikeTarget!=null||freeStrikeLeft>0;
        internal bool StrikeUnlocked=>(DoubleEnabled||EarlyControls&&OnRoad)&&!Mushroom&&!RivalActive&&!Exhibition;
        bool StrikeEligible(Foe e)=>e.Health>0&&MobileFoe(e)&&(Id!="08.01"||UsedGust)&&
            !e.Dormant&&!Hidden(e)&&!Entering(e)&&!WaitingForLastLine(e)&&Visible(e)&&
            !(Id=="05.02"&&e==Enemies[0]&&(!Bounced||Echo>0));
        internal bool CanPounce=>StrikeUnlocked&&Grounded&&!Dashing&&!Sliding&&!Lost&&!PanelOpen&&StunLeft<=0&&
            !Switching&&!Pouncing&&StrikeCooldown<=0&&!Flying&&!InVault&&kickTime<=0;
        bool StartPounce(){
            if(!CanPounce)return false;
            int direction=Tracking&&Math.Abs(CursorX-X)>8?Math.Sign(CursorX-X):Facing;
            float best=float.MaxValue;
            foreach(var e in Enemies){
                float dx=e.World-WorldX;
                if(dx*direction< -e.Width||Math.Abs(dx)>445||Math.Abs(e.Rise-Height)>150||!StrikeEligible(e))continue;
                float cost=Tracking?Math.Abs(e.World-CameraX-CursorX)+Math.Abs((e.Top+e.Foot)*.5f-CursorY)
                    :Math.Abs(dx);
                if(cost>=best)continue;
                best=cost;strikeTarget=e;
            }
            if(strikeTarget==null){
                if(!OnRoad||Arena){MarkMove("НЕТ ЦЕЛИ РЯДОМ",.45f);return false;}
                freeStrikeLeft=FreeStrikeTime;
                airUsed=false;
            }
            strikeAge=jumpBuffer=0;StrikeCount=0;
            strikeFacing=Facing=direction;
            velocity=620+(strikeTarget==null?0:Math.Max(0,strikeTarget.Rise-Height)*1.25f);
            StrikeCooldown=1.55f;AirKick=.32f;Touchdown=airTime=0;
            return true;
        }
        float ChaseStrike(float dt,float normal){
            if(freeStrikeLeft>0){
                if(!StrikeUnlocked||Dashing||airUsed){
                    freeStrikeLeft=0;
                    return normal;
                }
                float active=Math.Min(dt,freeStrikeLeft);
                freeStrikeLeft-=active;
                Facing=strikeFacing;
                return (strikeFacing*FreeStrikeSpeed*active+normal*(dt-active))/dt;
            }
            if(strikeTarget==null)return normal;
            strikeAge+=dt;
            // Keep normal gravity and collision with moving platforms. Double jump cancels.
            if(!StrikeUnlocked||Array.IndexOf(Enemies,strikeTarget)<0||!StrikeEligible(strikeTarget)||Dashing||strikeAge>1.05f){
                strikeTarget=null;return normal;
            }
            Facing=strikeFacing;
            return strikeFacing*Math.Max(0,Math.Min(1040,(strikeTarget.World-WorldX)*strikeFacing/Math.Max(.0001f,dt)));
        }
        void StrikeLanding(float next){
            if(velocity>0)return;
            var target=strikeTarget;
            if(target==null){
                if(freeStrikeLeft>0&&GroundedAt(next))freeStrikeLeft=0;
                return;
            }
            float dx=Math.Abs(next-target.World),dy=Height-target.Rise;
            // Do not turn a blocked landing into a remote hit on another floor.
            if(dx>88||dy>120||dy< -104){
                if(GroundedAt(next))strikeTarget=null;
                return;
            }
            strikeTarget=null;
            // The centre is the victim, even when the attacker is still closing the last gap.
            PounceHitX=target.World;PounceHitY=target.Rise;StrikeCount=1;
            Damage(target,2);
            ThrowFoe(target,strikeFacing,340);
            foreach(var e in Enemies){
                if(e==target||!StrikeEligible(e))continue;
                float offset=e.World-PounceHitX,lift=e.Rise-PounceHitY;
                if(Math.Abs(lift)>100||offset*offset+lift*lift>StrikeRadius*StrikeRadius)continue;
                int side=offset==0?-strikeFacing:Math.Sign(offset);
                Damage(e,2);
                ThrowFoe(e,side,260-.52f*Math.Abs(offset));
                StrikeCount++;
            }
            StrikeWave=.28f;
            Stomps++;bounceWait=.22f;Tremor=.115f;ImpactStop=.04f;
            AirKick=.23f;velocity=420;usedBurst=airUsed=false;
            SmashAt(PounceHitX,600-PounceHitY,StrikeRadius,strikeFacing);
            MarkMove(StrikeCount>1?"НАСКОК   × "+StrikeCount:"НАСКОК",.48f);
        }
        void LandOnEnemy(float prior,float speed,float next){
            if(!DoubleEnabled)return;
            if(GroundedAt(next))usedBurst=false;
            if(StunLeft>0||Pouncing||RoadRam||speed>=-80||bounceWait>0||Dashing||Sliding||Height>=prior)return;
            foreach(var e in Enemies){
                if(e.Health<=0||e.Dormant||e.Crew||e.Kind!=LastKind.Plain||e.Ceiling||e.Walker||
                    Math.Abs(next-e.World)>e.Width*.74f||Hidden(e)||Entering(e)||WaitingForLastLine(e)||
                    Id=="05.02"&&e==Enemies[0]&&(!Bounced||Echo>0))continue;
                float crown=612-e.Top;
                if(crown>410||prior<crown||Height>crown)continue;
                Height=crown;velocity=560*(HasCard(Spring)?1.2f:1)*(Relic(1)?1.1f:1)*(HasCard(Solidarity)?1.1f:1);
                usedBurst=airUsed=false;bounceWait=.22f;AirKick=.23f;Stomps++;
                bool crush=speed<=-470||ArmedMold;
                Damage(e,crush?3:1);
                KickAway(e,next,crush?278:184);
                MarkMove(e.Health==0?"РАЗДАВЛЕН":"ОТСКОК",.46f);return;
            }
        }
        void HeavyContact(){
            if(!DoubleEnabled||Exhibition)return;
            Tremor=.115f;ImpactStop=.037f;
        }
        internal static string Grade(int kills,int misses,int tricks,int seconds,int par){
            int score=2+Math.Min(kills,4)+Math.Min(2,tricks)-2*misses+(seconds<=par?1:0);
            return score>=8?"S":score>=6?"A":score>=4?"B":score>=2?"C":"D";
        }
        void FileReport(){
            if(Exhibition||Training||Chapter<2||TwinScene||Id=="03.12")return;
            int seconds=(int)Math.Ceiling(Time);
            int par=Arena?18:(int)((goal-origin)/295)+5+(int)RushTotal;
            int kills=Arena?4:Math.Max(0,Wins-startWins);
            if(kills==0&&Enemies.Length==0&&Id!="05.03")return;
            Report=Id+"   /   "+(Arena||sealedScore?"Стиль "+StyleRank:Grade(kills,wounds,Stomps+PerfectCount,seconds,par))+
                "     "+seconds+" с   ·   Ранений "+wounds+"   ·   Трюков "+(Stomps+PerfectCount);
            reportTime=2.25f;
        }
        internal string FightMusic=>Arena?"g1_fight4":EngineAlive?"g1_fight5":!OnRoad?null:
            Id switch{"09.02"=>"g1_fight9","10.08"=>"g1_fight10","11.06"=>"g1_fight11","12.06"=>"g1_fight12",_=>null};
    }
    public sealed partial class SliceStage
    {
        void KickCamera(SliceGame g){
            if(g.Tremor<=0||g.PanelOpen)return;
            float t=g.Tremor/.115f, dx=5*t*(float)Math.Sin(22*t),dy=3*t*(float)Math.Sin(15*t);
            foreach(var m in marks){
                if(m.action!=null||m.y>=622||m.w>=1280||m.y<70&&m.art==null)continue;
                m.x+=dx;m.y+=dy;
            }
            headX+=dx;headY+=dy;
        }
        void MovePrint(SliceGame g){
            if(g.TwinScene||g.Lost||g.PanelOpen)return;
            if(g.OnRoad&&g.moveTime>0&&(!g.Mounted||g.MoveText!="ТАРАН В БОРТ")){
                float x=Math.Max(15,Math.Min(997,g.X-127));
                Box(x,Math.Max(146,404-g.Height+g.CameraLift),254,30,Black,g.MoveText,16,Gold);
            }
            if(g.SlowLeft>0){
                Box(0,74,6,548,Gold);Box(1274,74,6,548,Gold);
                for(int side=0;side<=1;side++)for(int i=0;i<6;i++){
                    int x=side*1280,y=126+i*88;
                    Stroke(x,y,x+(1-2*side)*(60+i*9),y+(3-i)*16,3,"F0BE75BC");
                }
            }
            if(!g.Talking&&g.Debrief!=null&&(g.OnRoad||g.Cinematic)&&g.Chapter!=11){
                int y=g.Cinematic?67:151;
                Box(374,y,532,35,Black,g.Debrief,17,Gold,literal:true);
                Box(374,y,6,35,Red);
            }
            if(g.prizeTime>0&&g.prize!=null)
                Box(395,191,490,37,Leaf,"Трофей    /    "+g.prize,17,Cream);
            if(g.EngineAlive&&g.EnginePhase==3&&g.EngineFlash>0)
                Box(430,170,420,39,Red,"ПОЛНЫЙ ХОД",20,Cream);
        }
    }
}
