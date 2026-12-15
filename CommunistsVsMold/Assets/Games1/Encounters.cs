using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public sealed class Foe
        {
            public float World;
            public readonly int Style, MaxHealth;
            public int Health;
            public float Stagger, Fall;
            public bool Active;
            public Foe(int x,int style) {
                World=x; Style=style; Health=MaxHealth=style==1?3:2;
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
                "02.03"=>new[]{4350,5100,6020,6930,7750,9320},
                "02.08"=>new[]{10750,11500,11900,13100},
                "03.01"=>new[]{1150,2230},
                "03.03"=>new[]{4040,5070,5490},
                "03.04"=>new[]{6790,7570},
                "03.07"=>new[]{9100},
                "03.13"=>new[]{13440,13950},
                "04.01"=>new[]{1200,2100,2830},
                "04.02"=>new[]{4130,5100,5500,6950},
                "04.03"=>new[]{8200,8650,9820,10600},
                _=>Array.Empty<int>()
            };
            Enemies=new Foe[positions.Length];
            for(int i=0;i<positions.Length;i++)Enemies[i]=new Foe(positions[i],Chapter==4?2:i%2);
            Water=Id switch{
                "02.02"=>new[]{780,1660,3120},
                "02.03"=>new[]{4680,5650,7420,8740,9660},
                "02.08"=>new[]{10430,12150,13370},
                "03.01"=>new[]{690,1860,2940},
                "03.03"=>new[]{3660,4380,5690},
                "03.04"=>new[]{6530,7740},
                "03.07"=>new[]{8570,9620},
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
            foreach(var e in Enemies){
                e.Fall=Math.Max(0,e.Fall-dt);
                if(e.Health==0)continue;
                e.Stagger=Math.Max(0,e.Stagger-dt);
                float d=next-e.World;
                e.Active |= Math.Abs(d)<840;
                if(!e.Active||e.Stagger>0)continue;
                if(Math.Abs(d)>53)e.World+=Math.Sign(d)*(Math.Abs(d)>640?242:85+e.Style*12)*dt;
                if(Math.Abs(d)<68 && hitDelay<=0 && Height<62 && !Sliding && dash<=0){
                    Life=Math.Max(0,Life-10);ContactLoss=Lost;hitDelay=1;
                    if((int)e.World%3==0 || Life<=35)Splatter=.44f;
                }
            }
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
        bool InLine(float center,float halfWidth,float top)
        {
            if(!aimed)return (center-X)*Facing>=-18;
            float dx=aimX-X,dy=aimY-LaunchY;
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
        void RoadShot()
        {
            Foe best=null;
            foreach(var e in Enemies)
                if(e.Health>0&&Visible(e)&&InLine(e.World-CameraX,58,391)
                    &&(best==null||Math.Abs(e.World-WorldX)<Math.Abs(best.World-WorldX)))best=e;
            Emit(X,best==null?X+Facing*1300:best.World-CameraX,best!=null);
            if(best==null)return;
            best.Stagger=.18f;
            if(--best.Health>0)return;
            best.Fall=.58f;
            Defeated++; Reward(2);
            if((Defeated+Chapter)%3==0)Splatter=.38f;
        }
    }
}
