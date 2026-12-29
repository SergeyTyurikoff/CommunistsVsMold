using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public const int StationEnd=12300;
        public const float ShotDuration=.23f, BossX=1030;
        internal const float SingleOilWindup=.95f, PairedOilWindup=1.08f;
        internal const float SingleOilRadius=91, PairedOilRadius=64;
        internal const float WaveWindup=1.15f, WaveStart=905, WaveEnd=56, WaveHalfWidth=38, WaveHeight=42;
        internal const float StationValveX=472, StationValveY=478, ValveRadius=24;
        internal const float SteamCenter=741, SteamRadius=137, SteamDuration=1.85f, ValveCycle=3.25f;
        internal float StationSteam {get;private set;}
        internal float ValveCooldown {get;private set;}
        internal bool SteamIntercepted {get;private set;}
        internal bool ValveBaited=>OilFlight>0&&
            (UnderSteam(WarningX,WarningHeight)||PairedOil&&UnderSteam(SecondOilX,0));
        static bool UnderSteam(float x,float height)=>height<32&&Math.Abs(x-SteamCenter)<=SteamRadius;
        public bool Arena => Id=="04.06";
        public int Boss { get; private set; }
        public bool Shield => Arena&&Boss==StationCapacity/3;
        internal int BossPhase => !Arena||Boss==0?0:FightPhase(Boss,StationCapacity);
        public float WarningX { get; private set; }
        public float WarningHeight { get; private set; }
        public float OilFlight { get; private set; }
        internal bool PairedOil { get; private set; }
        internal float SecondOilX { get; private set; }
        internal float WaveWarning { get; private set; }
        internal float WaveX { get; private set; }
        public float Hurt => Math.Max(0,hitDelay-.63f);
        public float TrainOffset { get; private set; }
        public readonly float[] SlickX=new float[3], SlickTime=new float[3];
        public readonly float[] SlickHeight = new float[3];
        internal readonly float[] SlickRadius = new float[3];
        public float ShotLeft { get; private set; }
        public float ShotX { get; private set; }
        public float ShotY { get; private set; }
        public float ImpactX { get; private set; }
        public string ShotItem { get; private set; }="";
        public int ShotDir { get; private set; }
        public bool HitTarget { get; private set; }
        float attackWait, nextOil, oilDodgeGrace;
        internal BossStrike StationStrike;
        float stationStrikeWait;
        const float StationStrikeReach=196, StationStrikeHeight=68;
        bool openingOil;
        int spill, startAmmo;
        string startItem;
        private Canopy[] arenaCanopies = Array.Empty<Canopy>();

        internal int ShotNumber { get; private set; }
        void Emit(float x,float target,bool hit)
        {
            ShotNumber++;ShotItem=Flow.Selected;
            ShotLeft=ShotDuration;
            ShotDir=Facing;
            ShotX=x+Facing*FigureScale*(Flow.Selected=="pistol"?99:Flow.Selected=="mosin"?98:91);
            ShotY=LaunchY;
            ImpactX=target;
            ImpactY=ShotY;
            if(aimed){
                float dx=aimX-X, dy=aimY-ShotY;
                float length=(float)Math.Sqrt(dx*dx+dy*dy);
                if(length<.1f){dx=Facing;dy=0;length=1;}
                float reach=Math.Min((EarlyControls&&OnRoad?RoadReach:1300f)/length,Math.Abs(dy)<.01f?float.PositiveInfinity:
                    ((dy>0?614:80-CameraLift)-ShotY)/dy);
                if(hit){
                    if(Math.Abs(dx)>.01f)reach=Math.Min(reach,Math.Max(0,(target-X)/dx));
                    ImpactY=Math.Max(Arena?285:80-CameraLift,Math.Min(604,ShotY+dy*reach));
                }else{ ImpactX=X+dx*reach; ImpactY=ShotY+dy*reach; }
                float distance=(float)Math.Sqrt((ImpactX-X)*(ImpactX-X)+(ImpactY-ShotY)*(ImpactY-ShotY));
                float start=Tracking?Math.Min(.91f,FigureScale*Reach/Math.Max(1,distance)):
                    Math.Min(.45f,Math.Abs(ShotX-X)/Math.Max(1,Math.Abs(ImpactX-X)));
                ShotX=X+(ImpactX-X)*start;
                ShotY+=(ImpactY-ShotY)*start;
            }
            HitTarget=hit;
            flash=ShotDuration;
        }

        internal float StationBossX { get; private set; }=BossX;
        void ResetArena()
        {
            StationBossX=BossX;Boss=StationCapacity;
            attackWait=TrainOffset=0;
            StationSteam=ValveCooldown=0;SteamIntercepted=false;
            ClearOil();
            openingOil=true;
            nextOil=.65f;
            arenaCanopies = Arena ? new[] {
                new Canopy(StationEnd - 360 + 215, 190, 96),
                new Canopy(StationEnd - 360 + 615, 220, 126)
            } : Array.Empty<Canopy>();
        }

        void ClearOil()
        {
            WarningX=WarningHeight=OilFlight=SecondOilX=WaveWarning=WaveX=nextOil=0;
            openingOil=PairedOil=false;
            oilDodgeGrace=0;
            StationStrike=default;
            stationStrikeWait=0;
            spill=0;
            Array.Clear(SlickX,0,SlickX.Length);
            Array.Clear(SlickTime,0,SlickTime.Length);
            Array.Clear(SlickHeight,0,SlickHeight.Length);
            Array.Clear(SlickRadius,0,SlickRadius.Length);
        }

        void BeginBattle(bool retry)
        {
            HeldWorld=null;
            if(!retry){
                Attempt=1;
                checkpointLife=Life; SaveBag();
                startAmmo=Ammo;
                startItem=Flow.Selected;
            }else{
                Life=checkpointLife;
                Ammo=startAmmo; RestoreBag();
                Flow.RestoreSelection(startItem);
            }
            Settle();
            ResetSpoils();
            ResetArena();
            WorldX=StationEnd;
            Charge=1;
            TurboTime=0;
        }

        bool BattleShot()
        {
            if(attackWait>0)return false;
            bool valve=aimed&&Math.Abs(aimX-StationValveX)<=ValveRadius&&Math.Abs(aimY-StationValveY)<=ValveRadius;
            bool hit=!valve&&!Shield&&(InLine(StationBossX,65,420)||(Flow.Selected=="obrez"&&
                (InLine(StationBossX,65,420,Spread)||InLine(StationBossX,65,420,-Spread))));
            Emit(X,valve?StationValveX:Facing>0?StationBossX:X-1200,valve||hit);
            if(valve){
                ImpactX=StationValveX;ImpactY=StationValveY;
                if(ValveCooldown<=0)OpenStationValve();
            }
            if(hit){
                int power=Flow.Selected=="pistol"?1:2;
                power+=PowerBonus+(Mastered&&Flow.Selected=="mosin"?1:0)+(Ammo>0?1:0);
                if(ArmedMold)power*=3;
                Boss=Math.Max(StationCapacity/3,Boss-ReplyDamage(power,Boss-StationCapacity/3,StationCapacity*2/3,CameraX+StationBossX,505));
                if(Ammo>0)Ammo--;
                if(Shield){
                    ClearOil();
                    nextOil=.2f;
                }
            }
            attackWait=(Flow.Selected=="pistol"?(Mastered?.21f:.3f):Flow.Selected=="mosin"?.58f:.47f)*(ArmedMold?.62f:1f);
            flash=ShotHold;
            return true;
        }

        void OpenStationValve()
        {
            StationSteam=SteamDuration;
            ValveCooldown=ValveCycle;
            SteamIntercepted=false;
            for(int i=0;i<SlickTime.Length;i++){
                if(SlickTime[i]<=0||!UnderSteam(SlickX[i],SlickHeight[i]))continue;
                SlickTime[i]=0;
                CatchOilWithSteam();
            }
        }

        void CatchOilWithSteam()
        {
            if(SteamIntercepted)return;
            SteamIntercepted=true;
            DodgeReply();
        }

        bool Transform()
        {
            if(!CanTransform)return false;
            Charge=0;
            Running=false; Stride=0;
            TurboTime=3;
            return true;
        }

        void BattleStep(float dt,int axis)
        {
            attackWait-=dt;
            StationSteam=Math.Max(0,StationSteam-dt);
            ValveCooldown=Math.Max(0,ValveCooldown-dt);
            if(TurboTime>0){
                Life=Math.Max(Math.Min(1,Life),Life-4*Math.Min(TurboTime,dt));
                if(Lost){Running=false;return;}
            }
            TurboTime=Math.Max(0,TurboTime-dt);
            if(TurboTime<=0)Charge=Math.Min(1,Charge+dt/4);
            TrainOffset+=dt*(Shield?176:54);
            if(!Sliding&&!Flash){
                if(Tracking)Facing=CursorX<X?-1:1;
                else if(axis!=0)Facing=axis;
            }
            bool steamRam=Mushroom&&StationSteam>0&&UnderSteam(X,Height);
            float dx=Sliding?Facing*500:dash>0?DashDirection*760:axis*(Mushroom?(steamRam?900:660):RunSpeed*RunFactor);
            float desired=Shield?BossX:Math.Min(BossX,Math.Max(768,X+163));
            if(StationStrike.Lead<=0&&StationStrike.Recover<=0)
                StationBossX+=Math.Max(-145*dt,Math.Min(368*dt,desired-StationBossX));
            float edge=Math.Min(Shield&&!Mushroom?778:905,StationBossX-(Mushroom?106:143));
            float pos=Math.Max(94,Math.Min(Math.Max(edge,X-420*dt),X+dx*dt));
            float next=CameraX+pos;
            float priorVelocity=velocity;
            PlatformStep(next,dt);
            FollowHeight(dt,priorVelocity,next);
            WorldX=next;
            BossAid(next);
            SpoilsStep(next,dt);
            if(Mushroom&&pos>=875&&Height<145){
                HeldWorld=SliceStage.Hold(this);
                AwardRelic(0);FileReport();
                Boss=0;
                ClearOil();
                StationSteam=ValveCooldown=0;SteamIntercepted=false;
                TurboTime=0;
                Flow.Signal("battle");
                int replies=CounterHits, taken=wounds;
                Settle(keepScore:true);
                CounterHits=replies;
                wounds=taken;
                if(Id=="04.07"){StationFinish=.48f;EndShowdown();}
                return;
            }
            if(Shield)WaveStep(dt,pos);
            else{
                OilStep(dt,pos);
                StationStrikeStep(dt,pos);
            }
        }

        void StationStrikeStep(float dt,float pos)
        {
            stationStrikeWait=Math.Max(0,stationStrikeWait-dt);
            if(StationStrike.Step(dt)){
                if(Mushroom)return;
                if(!StationStrike.Covers(pos)||Height>=StationStrikeHeight||Dashing)
                    DodgeReply(BossStrike.Recovery);
                else OilHit(8);
                return;
            }
            if(stationStrikeWait>0||StationStrike.Lead>0||openingOil||OilFlight>0||
               nextOil<=BossStrike.Windup+dt||Mushroom||Height>=StationStrikeHeight||
               StationBossX-pos>StationStrikeReach)return;
            StationStrike.Begin(StationBossX,-1,StationStrikeReach);
            stationStrikeWait=2.8f;
        }

        void OilStep(float dt,float pos)
        {
            oilDodgeGrace=Math.Max(0,oilDodgeGrace-dt);
            nextOil-=dt;
            if(nextOil<=0){
                PairedOil=!openingOil&&BossPhase==2;
                openingOil=false;
                int inward=pos<440?1:-1;
                bool flank=PairedOil&&Boss*2<=StationCapacity;
                WarningX=flank?Math.Max(68,Math.Min(909,pos-68*inward)):pos;
                WarningHeight=!flank&&Grounded?Height:0f;
                SecondOilX=PairedOil?Math.Max(68,Math.Min(909,pos+172*inward)):0;
                OilFlight=PairedOil?PairedOilWindup:SingleOilWindup;
                nextOil=(PairedOil?2.45f:1.9f)+.17f*(1-arenaMode);
            }
            if(OilFlight>0){
                OilFlight=Math.Max(0,OilFlight-dt);
                if(OilFlight==0){
                    if(Math.Abs(WarningX-pos)<148&&Height-WarningHeight>44){
                        DodgeReply();
                        if(arenaMode==2&&!Grounded)oilDodgeGrace=.60f;
                    }
                    SpillOil(WarningX,WarningHeight);
                    if(PairedOil)SpillOil(SecondOilX,0);
                }
            }
            for(int i=0;i<SlickTime.Length;i++){
                SlickTime[i]=Math.Max(0,SlickTime[i]-dt);
                float above=Height-SlickHeight[i];
                if(SlickTime[i]>0&&above>=0&&above<32&&Math.Abs(pos-SlickX[i])<SlickRadius[i])
                    OilHit(8,slick:true);
            }
        }

        void SpillOil(float x,float height)
        {
            if(StationSteam>0&&UnderSteam(x,height)){
                CatchOilWithSteam();
                return;
            }
            SmashStationSupports(CameraX+x,612-height,67,1);
            SlickX[spill]=x;
            SlickHeight[spill]=height;
            SlickRadius[spill]=PairedOil?PairedOilRadius:SingleOilRadius;
            SlickTime[spill]=PairedOil?1.95f:2.55f;
            spill=(spill+1)%SlickTime.Length;
        }

        void WaveStep(float dt,float pos)
        {
            nextOil-=dt;
            if(nextOil<=0){
                WaveWarning=WaveWindup;
                nextOil=2.85f;
            }
            if(WaveWarning>0){
                WaveWarning=Math.Max(0,WaveWarning-dt);
                if(WaveWarning==0)WaveX=WaveStart;
                return;
            }
            if(WaveX<=0)return;
            float previous=WaveX;
            WaveX=Math.Max(WaveEnd,WaveX-960*dt);
            if(StationSteam>0&&previous+WaveHalfWidth>=SteamCenter-SteamRadius&&
                WaveX-WaveHalfWidth<=SteamCenter+SteamRadius){
                WaveX=0;
                CatchOilWithSteam();
                return;
            }
            if(Height<WaveHeight&&pos>=WaveX-WaveHalfWidth&&pos<=previous+WaveHalfWidth)
                OilHit(8);
            if(WaveX==WaveEnd)WaveX=0;
        }

        void OilHit(int damage,bool slick=false)
        {
            if(Mushroom||hitDelay>0)return;
            if(Dashing){
                DodgeReply();
                if(slick&&arenaMode==2)oilDodgeGrace=Math.Max(oilDodgeGrace,.24f);
                return;
            }
            if(slick&&oilDodgeGrace>0)return;
            DropStyle();BreakChain();wounds++;Life=Math.Max(0,Life-Incoming(damage));
            hitDelay=1;
            if(Lost)Running=false;
        }
    }
}
