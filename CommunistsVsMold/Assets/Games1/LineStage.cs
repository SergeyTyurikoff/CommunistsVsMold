using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        static string LinePlace(SliceGame g)=>g.Chapter==6?"БРОНЕПОЕЗД   /   ВАГОН "+(1+(int)g.WorldX/1200)
            :g.Chapter==7?(g.Baggage?"ВЫДАЧА БАГАЖА":"ПЛОЩАДЬ ВОССТАНИЯ"):"НОВАЯ ГОЛЛАНДИЯ";

        void LineView(SliceGame g){
            if(g.Chapter==6){
                float shift=g.OnRoad?(g.CameraX*.48f)%1280:0;
                Art("wagon",640-shift,720,720,width:1280);
                if(shift>0)Art("wagon",1920-shift,720,720,width:1280);
            }else{
                float pan=Unit(g.CameraX/(g.Length-360));
                Art(g.Chapter==7?"vosstanie":"holland",805-330*pan,720,720,width:1610);
            }
            if(!g.OnRoad)return;
            BeginField(g);
            foreach(var roof in g.ActiveCanopies)
                if(roof.Right>g.CameraX-60&&roof.Left<g.CameraX+1340)DrawCanopy(g,roof);
        }

        void Inspector(float x,float h=264,bool right=false){
            ContactShadow(x,h*.48f);
            Art("inspector",x,612,h,flip:right,width:h*2/3);
        }

        void ClubPrint(SliceGame g,float x,float y){
            int d=g.Facing;
            float t=Unit(1-g.Gust/.72f);
            float tilt=t<.18f?22-54*t/.18f:t<.42f?-32+155*(t-.18f)/.24f:
                22+101*(float)Math.Pow((1-t)/.58f,2);
            Art("inspector",0,0,236,flip:d>0,width:157);
            Anchor(.49f,.88f,x,y,d*tilt);
            if(t>.31f&&t<.53f&&g.ClubContact)Burst(x+d*192,y-8,34,d<0);
        }

        void Wheels(float x,float y,float phase,float dir,float radius){
            for(int i=0;i<5;i++){
                double a=i*Math.PI/5+phase*dir;
                float dx=radius*(float)Math.Cos(a),dy=radius*(float)Math.Sin(a);
                Stroke(x-dx,y-dy,x+dx,y+dy,2.4f,Gold);
            }
            Box(x-4,y-4,8,8,Black);
        }

        void Porter(float x,float foot,float time,int dir){
            if(time>=0)x=LockedX(x);
            Art("maxim",x,foot,224,flip:dir<0,width:336);
            // The print already includes both wheels. Keep extra spokes in the full-size story shot only.
            if(time>=0){
                Wheels(x-dir*46,foot-96,time*5,dir,18);
                Wheels(x+dir*50,foot-100,time*5,dir,18);
            }
        }

        void LuggageCart(float x,float time){
            ContactShadow(x,264);
            foreach(float w in new[]{x-87,x+87}){
                Box(w-18,576,36,36,Black);Wheels(w,594,time,1,14);
            }
            Box(x-127,556,254,26,Black);Box(x-122,561,244,10,Brass);
            Stroke(x-116,559,x-146,446,11,Black);
            Stroke(x-146,446,x-178,446,12,Brass);
            for(int i=0;i<3;i++){
                float sx=x-110+i*71,sy=486-i%2*38;
                Box(sx,sy,78,558-sy,Black);Box(sx+4,sy+4,70,550-sy,i==1?Red:"785239");
                Box(sx+13,sy+5,6,548-sy,Gold);Box(sx+60,sy+5,6,548-sy,Gold);
                Box(sx+28,sy+21,22,14,Cream);
            }
            Art("maxim",x+17,470,104,450,162,1530,708,width:206);
        }

        // A stepped silhouette keeps the censorship mosaic attached to the figure.
        void Mosaic(SliceGame g,float x,float foot,bool armed){
            int d=g.Facing;
            if(g.Chapter==7)x=LockedX(x);
            float walk=g.Running?(float)Math.Sin(13*g.Time):0;
            float y=foot-174;
            Art("poses",x+d*8,y+7,53,253,9,341,98,d<0);
            string[] palette=g.AutoMold?new[]{"3F6650","8EAF65","CADD97","779954"}:
                new[]{"AA603E","E79D67","F4C68B","D18552"};
            void Pixel(int col,int row,int seed){
                Box(x+col*13-6,y+row*13,14,14,palette[(seed+row*17+col*31+50)&3]);
            }
            for(int i=0;i<7;i++){
                int edge=i==0||i==4?1:2;
                for(int j=-edge;j<=edge;j++)Pixel(j,i,j*i);
                if(i>0&&i<6){Pixel(-3,i,1);Pixel(3,i,2);}
            }
            for(int j=-1;j<=1;j+=2){
                for(int i=7;i<=12;i++){
                    int col=j*(1+(int)Math.Round(walk*(i-7)*.43));
                    Pixel(col,i,1);Pixel(col+j,i,3);
                    if(i==12)Pixel(col+d,i,2);
                }
            }
            if(!armed){
                Box(x+31*d-9,y+52,18,14,Cream);Box(x+31*d-4,y+55,8,8,Red);return;
            }
            float swing=(float)Math.Sin(g.Swing/.38f*Math.PI);
            if(g.AutoMold){
                float reach=192+43*swing;
                Art("snapjaw",0,0,reach*.50f,flip:d<0,width:reach);
                Anchor(.04f,.68f,x+d*16,y+85,d*(6-42*swing));
            }else{
                for(int i=0;i<11;i++){
                    float cx=x+d*(29+i*13),cy=y+74-i*(3+11*swing);
                    for(int j=0;j<2;j++)Box(cx-8,cy+13*j,16,16,palette[(i+j*3)&3]);
                }
            }
        }

        bool LinePose(SliceGame g){
            int d=g.Facing;
            float x=g.X,bob=g.Running?Math.Abs((float)Math.Sin(g.Time*11))*7:0;
            if(g.Chapter==7){Mosaic(g,x,612-bob,true);return true;}
            switch(g.Flow.Selected){
                case "maxim":Porter(x-d*(g.Flash?9:0),612-bob,-1,d);Tip(.966f,.284f);break;
                case "conductor":
                    Pose(x,0,d<0);
                    ClubPrint(g,x+d*43,521);break;
                case "gas":
                    Pose(x,0,d<0);Art("bellows",x+68*d,552-bob,110,flip:d<0,width:118);break;
                default:return false;
            }
            return true;
        }

        void WindLines(float x,float y,int d,float t){
            for(int i=0;i<21;i++){
                float a=x+d*((t*1350+i*187)%802),b=y+(i*47%146);
                Stroke(a,b,a+(75+i%5*35)*d,b-11,3+i%3,"FFF7DACE");
            }
        }

        void LineFight(SliceGame g){
            if(g.AutoMold){
                float x=850-150*(5-g.Croc);
                Cutout(x,177,93,110,"263540",0,0,93,0,87,108,58,108,48,41,26,108,0,108);
                for(int i=0;i<5;i++)Box(x-28+i*26,120+Math.Abs(i-2)*14,51,60,"FFF6DF");
            }
            if(g.Baggage){
                float x=SliceGame.Luggage-g.CameraX;
                if(!g.Stamp){
                    Box(x-115,601,230,12,g.Cover?Leaf:Gold);
                    Box(x-116,226,232,42,Black,g.Cover?"ЗА УКРЫТИЕМ":"ЗА ТЕЛЕЖКУ",19,g.Cover?Lime:Gold);
                    Box(x-116,268,232*Unit(g.InspectorCycle/2.55f),6,Red);
                }
                if(!g.Cover)LuggageCart(x,0);
                float guard=SliceGame.SquareExit-102-g.CameraX;
                Inspector(guard);
                float sign=g.Stamp?guard-75-(guard-75-x)*Unit((g.Reversal-.55f)/.7f):x;
                Box(sign-113,297,226,40,g.Stamp?Red:Black,"ВЫДАЧА БАГАЖА",19);
                if(g.Recoil>0||g.Reversal>.5f)WindLines(guard-61,362,-1,g.Time);
            }
            if(g.Mist>0){
                float center=g.FogX-g.CameraX,spread=Unit((1.33f-g.Mist)*3);
                for(int i=0;i<26;i++){
                    float cx=center+(i*79%901-450)*spread,y=364+i*37%195-g.Time%1*11;
                    float h=137*Unit(g.Mist*3);
                    Cutout(cx-68,y,158,h,"BDDE96DB",0,h*.4f,33,0,115,0,158,h*.6f,124,h,14,h);
                }
                if(g.UsedFog&&g.Mist<.78f)Box(436,155,408,61,Black,"БЕЛЫЕ ХОДОКИ",32,Cream);
            }
            if(g.WhiteMarch){
                float x=g.Goal-68-g.CameraX;
                if(x<1510){
                    Box(x,474,33,138,Black);Box(x+3,480,27,41,Red);
                    double a=g.GateLift*1.52;
                    for(int i=0;i<11;i++){
                        float X(int n)=>x+14-(float)Math.Cos(a)*n*22;
                        float Y(int n)=>489-(float)Math.Sin(a)*n*22;
                        Stroke(X(i),Y(i),X(i+1),Y(i+1),18,i%2==0?Red:Cream);
                    }
                }
            }
        }
    }
}
