using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public sealed class Foe
        {
            public const int Courier=3, Spitter=4, Brute=5;
            public const float Radius=211;
            public float World;
            public float Windup, Cooldown, Sprint, Slam, Travel;
            public float OrbTime, OrbX, OrbSpeed;
            public int Direction=-1;
            public float Width=>Style==Brute?96:58;
            public float Top=>Style==Brute?351:Style==Courier?422:391;
            public readonly int Style, MaxHealth;
            public int Health;
            public float Stagger, Fall;
            public bool Active;
            public Foe(int x,int style) {
                World=x; Style=style; Health=MaxHealth=style switch{Brute=>5,Spitter or 1 or 2=>3,_=>2};
            }
        }

        public Foe[] Enemies { get; private set; }=Array.Empty<Foe>();
        public int[] Water { get; private set; }=Array.Empty<int>();
        public float WaterFlash { get; private set; }
        public float Splatter { get; private set; }
        public float ImpactY { get; private set; }
        public static readonly int[] RushPoints={10600,11400,12100};
        public bool MustClear => Id=="02.03" && Defeated<Enemies.Length;
        bool aimed;
        float aimX,aimY;

        void PrepareEncounters()
        {
            Defeated=0; Splatter=WaterFlash=0;
            int[] positions=Id switch {
                "02.02"=>new[]{1420},
                "02.03"=>new[]{4350,5100,5540,6430,7140,7700,8610,9320},
                "02.08"=>new[]{10750,11500,11900,13100},
                "03.01"=>new[]{1150,1540,2230},
                "03.03"=>new[]{4040,5070,5490},
                "03.04"=>new[]{6790,7570},
                "03.07"=>new[]{9100},
                "03.13"=>new[]{13440,13950},
                "04.01"=>new[]{1200,1700,2100,2830},
                "04.02"=>new[]{4130,5100,5500,6950},
                "04.03"=>new[]{8200,8650,9820,10600},
                _=>Array.Empty<int>()
            };
            Enemies=new Foe[positions.Length];
            for(int i=0;i<positions.Length;i++){
                int x=positions[i];
                int style=(Id,x) switch{
                    ("02.02",_)=>Foe.Courier,
                    ("02.03",5100 or 7700)=>Foe.Spitter,
                    ("02.03",5540 or 7140 or 9320)=>Foe.Courier,
                    ("02.03",6430)=>Foe.Brute,
                    ("02.08",10750 or 11900) or ("03.01",1540) or ("03.03",5070)=>Foe.Spitter,
                    ("02.08",11500) or ("03.01",1150) or ("03.03",5490)=>Foe.Courier,
                    ("02.08",13100) or ("03.01",2230) or ("03.03",4040)=>Foe.Brute,
                    ("03.04",6790) or ("03.13",13950)=>Foe.Brute,
                    ("03.04",7570) or ("03.07",_) or ("03.13",13440)=>Foe.Spitter,
                    ("04.01",1200) or ("04.02",5100) or ("04.03",8650)=>Foe.Spitter,
                    ("04.01",1700) or ("04.02",5500) or ("04.03",9820)=>Foe.Courier,
                    ("04.01",2100) or ("04.02",6950) or ("04.03",10600)=>Foe.Brute,
                    _=>Chapter==4?2:i%2
                };
                Enemies[i]=new Foe(x,style);
            }
            Water=Id switch{
                "02.02"=>new[]{780,1660,3120},
                "02.03"=>new[]{4680,5650,7420,8740,9660},
                "02.08"=>new[]{10430,12150,13370},
                "03.01"=>new[]{690,1860,2940},
                "03.03"=>new[]{3660,4380,5690},
                "03.04"=>new[]{6530,7740},
                "03.07"=>new[]{8570,9620},
                "03.13"=>new[]{13200},
                "04.01"=>new[]{1050,2620},
                "04.02"=>new[]{4550,6510},
                "04.03"=>new[]{8850,10950},
                _=>Array.Empty<int>()
            };
        }

        void EncounterStep(float dt,float next)
        {
            WaterFlash=Math.Max(0,WaterFlash-dt);
            Splatter=Math.Max(0,Splatter-dt);
            for(int i=0;i<Water.Length;i++){
                if(Water[i]==0||Math.Abs(next-Water[i])>50||Height>135)continue;
                Life=Math.Min(100,Life+22);
                Water[i]=0; WaterFlash=.9f;
            }
            foreach(var e in Enemies)EnemyStep(e,next,dt);
        }

        // Each live attack belongs to a route enemy. Retrying creates fresh enemies and clears the lane.
        void HurtPlayer(int amount,bool canSlide)
        {
            if(hitDelay>0||dash>0||(canSlide&&Sliding)||Lost)return;
            Life=Math.Max(0,Life-amount);
            ContactLoss=Lost;
            hitDelay=1;
            if(Life<=35||amount>=12)Splatter=.44f;
        }

        void EnemyStep(Foe e,float player,float dt)
        {
            e.Fall=Math.Max(0,e.Fall-dt);
            if(e.OrbTime>0){
                e.OrbTime=Math.Max(0,e.OrbTime-dt);
                e.OrbX+=dt*e.OrbSpeed;
                if(Math.Abs(player-e.OrbX)<42 && Height<102 && !Sliding){
                    e.OrbTime=0;
                    HurtPlayer(8,true);
                }
            }
            if(e.Health==0)return;
            float d=player-e.World, distance=Math.Abs(d);
            e.Active |= distance<825;
            if(!e.Active)return;
            e.Stagger=Math.Max(0,e.Stagger-dt);
            e.Cooldown=Math.Max(0,e.Cooldown-dt);
            if(e.Stagger>0)return;

            if(e.Windup>0){
                e.Windup=Math.Max(0,e.Windup-dt);
                if(e.Windup>0)return;
                if(e.Style==Foe.Spitter){
                    e.OrbTime=2.2f;
                    e.OrbX=e.World+e.Direction*71;
                    e.OrbSpeed=e.Direction*435;
                    e.Cooldown=2.25f;
                }else if(e.Style==Foe.Brute){
                    e.Slam=.29f;
                    if(distance<=Foe.Radius&&Height<49)HurtPlayer(16,false);
                    e.Cooldown=1.6f;
                }else{
                    e.Sprint=.46f;
                    e.Cooldown=1.55f;
                }
            }
            e.Slam=Math.Max(0,e.Slam-dt);
            if(e.Slam>0)return;
            if(e.Sprint>0){
                e.Sprint=Math.Max(0,e.Sprint-dt);
                e.World=Math.Max(origin,Math.Min(goal,e.World+e.Direction*610*dt));
                e.Travel+=610*dt;
                if(Math.Abs(player-e.World)<63&&Height<67)HurtPlayer(12,true);
                return;
            }
            e.Direction=d>0?1:-1;
            bool shooter=e.Style==Foe.Spitter, heavy=e.Style==Foe.Brute, fast=e.Style==Foe.Courier;
            // Keep ranged enemies on screen when passed, including on the mandatory clear route.
            float range=d>0?240:655;
            if(e.Cooldown<=0 && ((shooter&&distance<=range)||(heavy&&distance<177)||(fast&&distance<355))){
                e.Windup=shooter?.64f:heavy?.73f:.33f;
                return;
            }
            float stop=shooter?range-50:heavy?93:53;
            if(distance>stop){
                float speed=fast?276:distance>640||d>357?242:heavy?82:shooter?137:85+e.Style*12;
                e.World+=e.Direction*speed*dt;
                e.Travel+=speed*dt;
            }
            if(!heavy&&!shooter&&distance<68&&Height<62)HurtPlayer(fast?8:10,true);
        }

        public bool AimFire(float x,float y)
        {
            if(PanelOpen||x<0||x>=1280||y<76||y>=622||float.IsNaN(x+y))return false;
            aimX=x; aimY=y; aimed=true;
            try{return Input("fire");}
            finally{aimed=false;}
        }

        float LaunchY => (Flow.Selected=="pistol"?414:Flow.Selected=="mosin"?450:455)-Height;
        // Intersect the cursor ray with a character's on-screen silhouette.
        bool InLine(float center,float halfWidth,float top,float slope=0)
        {
            if(!aimed&&slope==0)return (center-X)*Facing>=-18;
            float dx=aimed?aimX-X:Facing,dy=aimed?aimY-LaunchY:0;
            if(slope!=0)(dx,dy)=(dx-dy*slope,dy+dx*slope);
            if(Math.Abs(dx)<.1f)return Math.Abs(center-X)<=halfWidth && (dy>=0||LaunchY>=top);
            float a=(center-halfWidth-X)/dx,b=(center+halfWidth-X)/dx;
            float near=Math.Max(0,Math.Min(a,b)),far=Math.Max(a,b);
            if(far<near)return false;
            float y1=LaunchY+dy*near,y2=LaunchY+dy*far;
            return Math.Max(y1,y2)>=top&&Math.Min(y1,y2)<=612;
        }
        public bool Visible(Foe e)=>e.World-CameraX>=-70 && e.World-CameraX<=1350;
        public Foe Nearest {
            get {
                Foe pick=null;
                foreach(var e in Enemies)
                    if(e.Health>0&&Visible(e)&&(pick==null||Math.Abs(e.World-WorldX)<Math.Abs(pick.World-WorldX)))pick=e;
                return pick;
            }
        }
        public bool CanHit=>OnRoad&&Nearest!=null&&Math.Abs(Nearest.World-WorldX)<800;
        // One damage event per victim, even where two outer rays overlap.
        public int RoadPower => Flow.Selected=="mosin"?2:1;
        public float ShotHold => Flow.Selected=="pistol"?.16f:Flow.Selected=="mosin"?.39f:.27f;
        public const float Spread=.14f;

        void RoadShot()
        {
            Foe primary=null;
            bool fan=Flow.Selected=="obrez", pierce=Flow.Selected=="mosin";
            foreach(var e in Enemies){
                if(e.Health<=0||!Visible(e))continue;
                float center=e.World-CameraX;
                if(!InLine(center,e.Width,e.Top) && !(fan&&(InLine(center,e.Width,e.Top,Spread)||InLine(center,e.Width,e.Top,-Spread))))continue;
                if(primary==null||Math.Abs(e.World-WorldX)<Math.Abs(primary.World-WorldX))primary=e;
                if(fan||pierce)Damage(e);
            }
            if(primary!=null&&!fan&&!pierce)Damage(primary);
            Emit(X,primary==null?X+Facing*1300:primary.World-CameraX,primary!=null);
            flash=ShotHold;
        }

        void Damage(Foe e)
        {
            e.Stagger=e.Style==Foe.Brute?.04f:.15f;
            e.Health=Math.Max(0,e.Health-RoadPower);
            if(e.Health>0)return;
            e.Fall=.58f;
            e.Sprint=e.Windup=0;
            Defeated++; Reward(2);
            if((Defeated+Chapter)%3==0)Splatter=.38f;
        }
    }
}
