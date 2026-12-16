using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal bool MovingBackwards {get;set;}
        internal bool Tracking {get;private set;}
        internal float CursorX {get;private set;}
        internal float CursorY {get;private set;}
        internal float Reach => Flow.Selected=="mosin"?143:Flow.Selected=="pistol"?88:112;
        internal int BossPose => OilFlight>.72f?3:nextOil<.22f?2:nextOil<.49f?1:0;
        internal void Point(bool enabled,float x,float y){
            Tracking=enabled; CursorX=x;CursorY=y-CameraLift;
            if(enabled&&!Sliding&&!Mushroom&&!Dashing)Facing=x<X?-1:1;
        }
    }

    public sealed partial class SliceStage
    {
        static readonly int[] poseCycle={1,4,2,5,3,4,5,2};
        static readonly int[] shoulders={227,267,237,251,264,251};
        void PointerPose(SliceGame g){
            bool flip=g.Facing<0;
            int frame=0;
            if(!g.Grounded)frame=2;
            else if(g.Running){
                int beat=(int)(g.Stride/40)%8;
                if(g.MovingBackwards)beat=7-beat;
                frame=poseCycle[beat];
            }
            int u=frame%3*512,v=frame/3*512;
            int shoulder=shoulders[frame];
            float offset=(256-shoulder)*.45f;
            // Keep the pivot on the shoulder seam even on the widest stride.
            Art("torso",g.X+(flip?-offset:offset),617,230,u,v,u+512,v+512,flip);
            // Register the shoulder and the forward end of each printed overlay independently.
            var (top,bottom,right,endY)=g.Flow.Selected switch{
                "mosin"=>(1062,1512,1004,1266),
                "pistol"=>(584,954,790,741),
                _=>(100,452,991,292)
            };
            float px=132,py=top+104;
            float dx=g.CursorX-g.X,dy=g.CursorY-g.LaunchY;
            float sign=flip?-1:1;
            double angle=Math.Atan2(dy,Math.Max(1,dx*sign))-Math.Atan2(endY-py,right-px);
            angle*=sign;
            float scale=g.Reach/(right-px);
            float ax=(flip?right-px:px-35)*scale,ay=(py-top)*scale;
            float c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
            Art("arms",0,0,(bottom-top)*scale,35,top,right,bottom,flip);
            var arm=marks[marks.Count-1];
            arm.x=g.X-c*ax+s*ay;
            arm.y=446-s*ax-c*ay;
            arm.angle=(float)(angle*180/Math.PI);
        }

        // Hand-cut cells, measured from the ink rather than an assumed uniform grid.
        static readonly int[][] edges={
            new[]{25,480,870,1340,1774}, new[]{25,468,850,1340,1774},
            new[]{15,445,845,1277,1774}, new[]{15,443,859,1330,1774},
            new[]{15,431,851,1245,1774}, new[]{10,440,873,1305,1774}
        };
        static readonly string[] sheets={"enemywalk","enemycast","stationwalk"};
        void Cell(int row,int frame,float x,float foot,float h,bool flip){
            var bounds=edges[row];
            int top=row%2==0?0:441;
            int bottom=top==0?440:887;
            Art(sheets[row/2],x,foot+3,h,bounds[frame],top,bounds[frame+1],bottom,flip);
        }
        void EnemyFrame(SliceGame.Foe e,float x,bool flip,float h){
            int row=e.Style switch{2=>5,SliceGame.Foe.Spitter=>2,SliceGame.Foe.Brute=>3,_=>e.Style};
            int frame=(int)(e.Travel/34)%4;
            if(row==2||row==3){
                float length=row==2?.64f:.73f;
                frame=e.Windup>0?Math.Min(3,1+(int)((1-e.Windup/length)*3)):
                    e.Slam>0?0:row==2&&e.Cooldown>2?3:frame%2;
            }
            if(e.Hop>0)frame=3;
            if(e.Stagger>0)frame=1;
            Cell(row,frame,x,e.Foot,h,flip);
        }
        void Ledge(int chapter,float center,float y,float width){
            var (t,b)=chapter switch {1=>(169,339),2=>(431,612),3=>(707,897),_=>(982,1157)};
            float h=Math.Min(45,(width+8)*.16f);
            Art("ledges",center,y-2+h,h,0,t,1254,b,width:width+8);
        }
        void Banner(float x,float time){
            const float scale=292f/504;
            float foot=RoadFloor+8*scale;
            float left=x-198*scale;
            ContactShadow(left+101*scale,39);
            Art("landmarks",left+122*scale,foot,292,1110,512,1354,1016);
            // Only the free fabric moves. Keep the pole and its foot fixed.
            for(int u=1354;u<1506;u+=8){
                float wave=(u-1354)/152f;
                float shift=wave*7*(float)Math.Sin(4.8*time-4*wave);
                Art("landmarks",left+(u-1110+4)*scale,foot+shift,292,u,512,u+8,1016,width:8*scale+.55f);
            }
        }

        void Lens(SliceGame g){
            if(!g.Cinematic||g.PanelOpen||g.Flow.Done||g.OnRoad||g.Arena)return;
            var (focus,power)=g.Id switch{
                "01.02"=>(310,.15f),"01.05"=>(430,.16f),"01.06"=>(775,.12f),
                "01.07"=>(g.Beat==0?400:790,.23f),"01.08"=>(450,.14f),
                "01.09"=>(900,.23f),"01.10"=>(g.Beat==0?915:395,.26f),
                "01.11" when g.Beat==0=>(895,.16f),
                "02.01"=>(520,.09f),"04.04"=>(845,.17f),"04.05"=>(680,.13f),
                _=>(0,0f)
            };
            if(power==0)return;
            float p=Unit(g.Time/g.BeatDuration);
            float delta=power*(.26f+.74f*p*p*(3-2*p));
            float zoom=1+delta,tx=-focus*delta,ty=-517*delta;
            bool panorama=true;
            foreach(var m in marks){
                if(m.y==626&&m.w==1280&&m.paper==Black)panorama=false;
                if(!panorama&&m.art==null&&(!string.IsNullOrEmpty(m.text)||m.action!=null||m.y<200||m.y>=622))continue;
                m.x=m.x*zoom+tx;m.y=m.y*zoom+ty;
                m.w*=zoom;m.h*=zoom;m.blendLeft*=zoom;
                if(m.polygon!=null)for(int i=0;i<m.polygon.Length;i++)m.polygon[i]*=zoom;
            }
            headX=headX*zoom+tx;headY=headY*zoom+ty;
        }
    }
}
