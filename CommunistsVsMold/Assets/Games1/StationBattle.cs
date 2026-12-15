using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public const int StationEnd=11580, MaxBoss=12;
        public const float ShotDuration=.23f, BossX=1030;
        public bool Arena => Id=="04.06";
        public int Boss { get; private set; }
        public bool Shield => Arena&&Boss==4;
        public float WarningX { get; private set; }
        public float WarningHeight { get; private set; }
        public float OilFlight { get; private set; }
        public float Hurt => Math.Max(0,hitDelay-.63f);
        public float TrainOffset { get; private set; }
        public readonly float[] SlickX=new float[3], SlickTime=new float[3];
        public readonly float[] SlickHeight = new float[3];
        public float ShotLeft { get; private set; }
        public float ShotX { get; private set; }
        public float ShotY { get; private set; }
        public float ImpactX { get; private set; }
        public string ShotItem { get; private set; }="";
        public int ShotDir { get; private set; }
        public bool HitTarget { get; private set; }
        float attackWait, nextOil;
        int spill, startAmmo;
        string startItem;
        private Canopy[] arenaCanopies = Array.Empty<Canopy>();

        void Emit(float x,float target,bool hit)
        {
            ShotItem=Flow.Selected;
            ShotLeft=ShotDuration;
            ShotDir=Facing;
            ShotX=x+Facing*(Flow.Selected=="pistol"?99:Flow.Selected=="mosin"?98:91);
            ShotY=LaunchY;
            ImpactX=target;
            ImpactY=ShotY;
            if(aimed){
                float dx=aimX-X, dy=aimY-ShotY;
                float length=(float)Math.Sqrt(dx*dx+dy*dy);
                if(length<.1f){dx=Facing;dy=0;length=1;}
                float reach=Math.Min(1300f/length,Math.Abs(dy)<.01f?float.PositiveInfinity:
                    ((dy>0?614:80)-ShotY)/dy);
                if(hit){
                    if(Math.Abs(dx)>.01f)reach=Math.Min(reach,Math.Max(0,(target-X)/dx));
                    ImpactY=Math.Max(Arena?285:80,Math.Min(604,ShotY+dy*reach));
                }else{ ImpactX=X+dx*reach; ImpactY=ShotY+dy*reach; }
                float distance=(float)Math.Sqrt((ImpactX-X)*(ImpactX-X)+(ImpactY-ShotY)*(ImpactY-ShotY));
                float start=Tracking?Math.Min(.91f,Reach/Math.Max(1,distance)):
                    Math.Min(.45f,Math.Abs(ShotX-X)/Math.Max(1,Math.Abs(ImpactX-X)));
                ShotX=X+(ImpactX-X)*start;
                ShotY+=(ImpactY-ShotY)*start;
            }
            HitTarget=hit;
            flash=ShotDuration;
        }

        void ResetArena()
        {
            Boss=MaxBoss;
            WarningX=WarningHeight=OilFlight=attackWait=TrainOffset=0;
            spill=0;
            nextOil=.65f;
            Array.Clear(SlickX,0,SlickX.Length);
            Array.Clear(SlickTime,0,SlickTime.Length);
            Array.Clear(SlickHeight,0,SlickHeight.Length);
            arenaCanopies = Arena ? new[] {
                new Canopy(StationEnd - 360 + 215, 190, 96),
                new Canopy(StationEnd - 360 + 615, 220, 126)
            } : Array.Empty<Canopy>();
        }

        void BeginBattle(bool retry)
        {
            if(!retry){
                checkpointLife=Life; SaveBag();
                startAmmo=Ammo;
                startItem=Flow.Selected;
            }else{
                Life=Math.Max(48,checkpointLife);
                Ammo=startAmmo; RestoreBag();
                Flow.RestoreSelection(startItem);
            }
            Settle();
            ResetArena();
            WorldX=StationEnd;
            Charge=1;
            TurboTime=0;
        }

        bool BattleShot()
        {
            if(attackWait>0)return false;
            bool hit=!Shield&&(InLine(BossX,119,276)||(Flow.Selected=="obrez"&&
                (InLine(BossX,119,276,Spread)||InLine(BossX,119,276,-Spread))));
            Emit(X,Facing>0?BossX:X-1200,hit);
            if(hit){
                Boss=Math.Max(4,Boss-(Ammo>0?2:1));
                if(Ammo>0)Ammo--;
            }
            attackWait=Flow.Selected=="pistol"?.3f:Flow.Selected=="mosin"?.58f:.47f;
            flash=ShotHold;
            return true;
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
            if(TurboTime>0){
                Life=Math.Max(0,Life-4*Math.Min(TurboTime,dt));
                if(Lost){Running=false;return;}
            }
            TurboTime=Math.Max(0,TurboTime-dt);
            if(TurboTime<=0)Charge=Math.Min(1,Charge+dt/4);
            TrainOffset+=dt*(Shield?176:54);
            if(!Sliding&&!Flash){
                if(Tracking)Facing=CursorX<X?-1:1;
                else if(axis!=0)Facing=axis;
            }
            float dx=Sliding?Facing*500:dash>0?Facing*760:axis*(Mushroom?660:370);
            float old=X;
            float pos=Math.Max(94,Math.Min(Mushroom?905:Math.Max(778,old-420*dt),X+dx*dt));
            float next=CameraX+pos;
            PlatformStep(next,dt);
            WorldX=next;
            if(Mushroom&&old<875&&pos>=875){
                Boss=0;OilFlight=0;
                TurboTime=0;
                Flow.Signal("battle");
                Settle();
                return;
            }
            nextOil-=dt;
            if(nextOil<=0){
                WarningX=pos;
                WarningHeight=Grounded?Height:0f;
                OilFlight=.95f;
                nextOil=Shield?1.45f:1.9f;
            }
            if(OilFlight>0){
                OilFlight=Math.Max(0,OilFlight-dt);
                if(OilFlight==0){
                    SlickX[spill]=WarningX;
                    SlickHeight[spill]=WarningHeight;
                    SlickTime[spill]=4.6f;
                    spill=(spill+1)%SlickTime.Length;
                }
            }
            for(int i=0;i<SlickTime.Length;i++){
                SlickTime[i]=Math.Max(0,SlickTime[i]-dt);
                float above=Height-SlickHeight[i];
                if(SlickTime[i]>0&&!Mushroom&&above>=0&&above<32&&Math.Abs(pos-SlickX[i])<91&&hitDelay<=0){
                    Life=Math.Max(0,Life-12);
                    hitDelay=1;
                    if(Lost)Running=false;
                }
            }
        }
    }
}
