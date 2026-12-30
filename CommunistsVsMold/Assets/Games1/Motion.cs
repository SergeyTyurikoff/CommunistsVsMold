using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal bool MovingBackwards {get;set;}
        internal bool Tracking {get;private set;}
        internal float CursorX {get;private set;}
        internal float CursorY {get;private set;}
        internal float Reach => FirearmReach(Flow.Selected);
        internal static float FirearmReach(string item)=>item=="mosin"?143:item=="pistol"?88:112;
        internal int BossPose => OilFlight>.72f?3:nextOil<.22f?2:nextOil<.49f?1:0;
        internal void Point(bool enabled,float x,float y){
            Tracking=enabled; CursorX=x;CursorY=y-CameraLift;
            if(enabled&&!Sliding&&(!Mushroom||ArmedMold)&&!Dashing)Facing=x<X?-1:1;
        }
    }

    public sealed partial class SliceStage
    {
        static readonly int[] poseCycle={1,4,2,5,3,4,5,2};
        static readonly int[] shoulders={227,267,237,251,264,251};
        static readonly int[] shoulderRows={131,139,135,142,143,143};
        // Register against the actual printed rectangle, after reflection, stride and jump.
        StageMark muzzle;
        float tipU,tipV;
        void Tip(float u,float v){
            muzzle=marks[marks.Count-1];tipU=u;tipV=v;
        }
        static (float x,float y) Socket(StageMark m,float u,float v){
            float dx=(m.flip?1-u:u)*m.w,dy=v*m.h;
            double a=m.angle*Math.PI/180;
            float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
            return (m.x+c*dx-s*dy,m.y+s*dx+c*dy);
        }
        void Anchor(float u,float v,float x,float y,float tilt){
            Anchor(marks[marks.Count-1],u,v,x,y,tilt);
        }
        static void Anchor(StageMark m,float u,float v,float x,float y,float tilt){
            m.angle=tilt;
            var pivot=Socket(m,u,v);
            m.x+=x-pivot.x;m.y+=y-pivot.y;
        }
        static int FirearmFrame(bool airborne,bool running,float stride,bool backwards){
            if(airborne)return 2;
            if(!running)return 0;
            int beat=(int)(stride/40)%poseCycle.Length;
            return poseCycle[backwards?poseCycle.Length-1-beat:beat];
        }

        (float x,float y) FirearmBody(string item,int frame,bool flip,float x,float foot,
            float lean,float dip,float strideBob){
            int side=flip?-1:1;
            int u=frame%3*512,v=frame/3*512;
            if(item=="maxim"){
                // This print already carries both arms. Register the gun at its forward fist.
                Art("run",x,foot,236-dip,u,v,u+512,v+512,flip);
                var body=marks[marks.Count-1];
                TiltPrint(lean,.5f,.94f);
                return Socket(body,carryGrip[frame].x/512f,carryGrip[frame].y/512f);
            }
            // The armless torso covers the rear sleeve root. The front sleeve
            // is part of the weapon print and shares the torso's shoulder socket.
            Art("run",0,0,49,1336,113,1440,224,flip);
            var rear=marks[marks.Count-1];
            rear.artTint="B4A39A";
            float height=230-dip;
            float offset=(256-shoulders[frame])*height/512;
            Art("torso",x+side*offset,foot+5,height,u,v,u+512,v+512,flip);
            var torso=marks[marks.Count-1];
            TiltPrint(lean,.5f,.94f);
            var shoulder=Socket(torso,shoulders[frame]/512f,shoulderRows[frame]/512f);
            var rearRoot=Socket(torso,shoulders[frame]/512f+25/height,
                shoulderRows[frame]/512f+(17+strideBob)/height);
            Anchor(rear,.12f,.60f,rearRoot.x,rearRoot.y,lean+side*(item=="pistol"?45:24));
            return shoulder;
        }
        void PointerPose(SliceGame g){
            bool flip=g.Facing<0;
            int frame=FirearmFrame(!g.Grounded,g.Running,g.Stride,g.MovingBackwards);
            float strideBob=g.Running&&g.Grounded?2*(frame%3-1):0;
            var shoulder=FirearmBody(g.Flow.Selected,frame,flip,g.X,612,0,0,strideBob);
            double aim=GripTilt(g,flip,shoulder.x,shoulder.y-g.Height,612-g.Height,g.FigureScale);
            var tip=FirearmPrint(g.Flow.Selected,flip,shoulder.x,shoulder.y,aim);
            Tip(tip.u,tip.v);
        }
        // Fist locations measured on each existing print, in local pixels from the feet.
        static readonly (int dx,int up)[] fists={
            (84,145),(53,118),(79,175),(71,179),(72,173),(69,167),(66,144),(87,176)
        };
        static double ReloadTilt(SliceGame g)=>Math.Sin(Math.PI*g.ReloadProgress)*(g.Flow.Selected switch{
            "obrez"=>.62,"mosin"=>.38,"pistol"=>.48,"maxim"=>.21,_=>0
        });
        static double FirearmKick(string item,float strength)=>Math.Pow(strength,3)*
            (item switch{"obrez"=>.12,"mosin"=>.09,"pistol"=>.07,"maxim"=>.035,_=>0});
        static double AimFrom(int side,float x,float y,float targetX,float targetY)
            =>Math.Atan2(targetY-y,Math.Max(1,(targetX-x)*side));
        static double GripTilt(SliceGame g,bool flip,float x,float y,float foot,float scale){
            int side=flip?-1:1;
            bool shooting=g.ShotLeft>0&&g.ShotDir==side&&g.ShotItem==g.Flow.Selected;
            double kick=shooting?FirearmKick(g.ShotItem,Unit(g.ShotLeft/SliceGame.ShotDuration)):0;
            if(g.Reloading)return ReloadTilt(g)-kick;
            if(!g.Tracking&&!shooting)return 0;
            float gripX=g.X+(x-g.X)*scale;
            float gripY=foot+(y-foot)*scale;
            float targetX=shooting?g.ImpactX:g.CursorX;
            float targetY=shooting?g.ImpactY:g.CursorY;
            return AimFrom(side,gripX,gripY,targetX,targetY)-kick;
        }

        void HeldPrint(SliceGame g,bool flip,float bottom,(float x,float y)? socket=null,float? figureScale=null){
            var (dx,up)=!g.Grounded?(128,191):!g.Running?(38,103):fists[(int)(g.Stride/60)%8];
            int side=flip?-1:1;
            var (left,top,right,low,px,py,tip)=g.Flow.Selected switch{
                "mosin"=>(358,1211,1004,1428,412,1345,1266),
                "pistol"=>(446,692,790,920,525,828,741),
                _=>(429,233,991,444,508,350,292)
            };
            // Only the hand and item are overprinted. The original pose supplies the sleeve.
            float scale=socket.HasValue?(g.Flow.Selected=="pistol"?.222f:g.Flow.Selected=="mosin"?.276f:.248f):.155f;
            var (handX,handY)=socket??(g.X+dx*side,bottom-up);
            double aim=GripTilt(g,flip,handX,handY,bottom,figureScale??g.FigureScale);
            double angle=side*(aim-Math.Atan2(tip-py,right-px));
            Art("arms",0,0,(low-top)*scale,left,top,right,low,flip);
            Anchor((px-left)/(float)(right-left),(py-top)/(float)(low-top),handX,handY,(float)(angle*180/Math.PI));
            Tip(1,(tip-top)/(float)(low-top));
        }
        static double FirearmAim(string item,double aim)
            =>item=="maxim"?Math.Max(-1.16,Math.Min(1.02,aim)):aim;
        (float u,float v) FirearmPrint(string item,bool flip,float x,float y,double aim){
            if(item=="maxim"){
                MaximPrint(x,y,220,111,flip,aim);
                return (MaximTipU,MaximTipV);
            }
            return (1,ArmsPrint(item,flip,x,y,SliceGame.FirearmReach(item),aim));
        }
        float ArmsPrint(string item,bool flip,float x,float y,float reach,double aim){
            // Register the shoulder and the forward end of each printed overlay independently.
            var (top,bottom,right,endY)=item switch{
                "mosin"=>(1062,1512,1004,1266),
                "pistol"=>(584,954,790,741),
                _=>(100,452,991,292)
            };
            const int left=35,px=132,gripRow=104;
            int height=bottom-top;
            double angle=(flip?-1:1)*(aim-Math.Atan2(endY-top-gripRow,right-px));
            Art("arms",0,0,height*reach/(right-px),left,top,right,bottom,flip);
            Anchor((px-left)/(float)(right-left),gripRow/(float)height,x,y,(float)(angle*180/Math.PI));
            return (endY-top)/(float)height;
        }

        // Hand-cut cells, measured from the ink rather than an assumed uniform grid.
        static readonly int[][] edges={
            new[]{25,480,870,1340,1774}, new[]{25,468,850,1340,1774},
            new[]{15,445,845,1277,1774}, new[]{15,443,859,1330,1774},
            new[]{15,431,851,1245,1774}, new[]{10,440,873,1305,1774}
        };
        static readonly string[] sheets={"enemywalk","enemycast","stationwalk"};
        // Last opaque boot pixel in each cell. Anchor the ink, not the transparent padding.
        static readonly int[,] boots={
            {432,425,432,435},{431,429,429,430},{429,426,428,424},
            {434,434,434,434},{433,431,432,430},{429,429,429,427}
        };
        void Cell(int row,int frame,float x,float foot,float h,bool flip){
            var bounds=edges[row];
            int top=row%2==0?0:441;
            int bottom=top==0?440:887;
            Art(sheets[row/2],x,foot+h*(bottom-top-boots[row,frame])/(bottom-top),h,bounds[frame],top,bounds[frame+1],bottom,flip);
        }
        void EnemyFrame(SliceGame.Foe e,float x,bool flip,float h){
            int row=e.Style switch{2=>5,SliceGame.Foe.Spitter=>2,SliceGame.Foe.Brute=>3,_=>e.Style};
            int frame=(int)(e.Travel/34)%4;
            if(row==2||row==3){
                frame=e.Windup>0?Math.Min(3,1+(int)(e.ChargeUp*3)):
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

        // A single stage transform keeps hands, props, floor shadows, sparks and speech together.
        // Leave the panorama and all screen-space controls at the canvas resolution.
        int castStart=-1,castEnd=-1;
        float castAnchor=640;
        float CastX(float x)=>castAnchor+(x-castAnchor)*SliceGame.StreetScale;
        float CastY(float y)=>612+(y-612)*SliceGame.StreetScale+stopLift;
        static float AnchorFor(SliceGame g)=>g.Id switch{
                "01.06"=>360,
                "01.01" or "01.02" or "01.03" or "01.05" or "04.01"=>220,
                "04.03"=>340,
                _=>640
            };
        void FrameCast(SliceGame g){
            if(castStart<0)return;
            if(hasHead){headX=CastX(headX);headY=CastY(headY);}
            int end=castEnd<0?marks.Count:castEnd;
            const float k=SliceGame.StreetScale;
            for(int i=castStart;i<end;i++){
                var m=marks[i];
                if(m.fixedSize||m.action!=null||m.art=="vosstanie"||m.art=="iskria")continue;
                if(m.art=="sleep"){
                    // The stone slab is painted into the background at this height.
                    m.w*=k;m.h*=k;m.x=135-m.w/2;m.y=555-m.h;
                    if(g.Id=="01.02" && speaker==null)Head(135-m.w*.39f,m.y);
                    continue;
                }
                if(m.art==null){
                    if(m.w>=1279 || (m.y>=622 && m.h>=35) || g.Id=="06.09"&&m.h>=622)continue;
                    if(m.y==105 && m.h==90)continue;
                    if(g.Chapter==10){
                        if(m.y<=200 && m.h<=60 || m.w>=400 && m.y<300)continue;
                        if(!string.IsNullOrEmpty(m.text))m.size=(int)Math.Max(11,m.size*k);
                    }else{
                        if(!string.IsNullOrEmpty(m.text))continue;
                        if(m.polygon==null){
                            if(g.Id=="01.01" || g.Id=="04.01" || g.Id=="04.03" ||
                               g.Id=="02.06" || g.Id=="02.07" || g.Id=="06.08")continue;
                            if(m.w>=150 && m.y<378 && g.Id!="01.06" && g.Id!="06.03" && g.Id!="06.02")continue;
                            if(g.Id=="09.04"&&m.y<150)continue;
                        }
                    }
                }
                m.x=CastX(m.x);m.y=CastY(m.y);m.w*=k;m.h*=k;m.blendLeft*=k;
                if(m.polygon!=null)for(int j=0;j<m.polygon.Length;j++)m.polygon[j]*=k;
            }
        }
    }
}
