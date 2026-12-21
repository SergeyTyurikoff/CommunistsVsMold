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
            DrawRoadCharacters(g);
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
            string[] palette=g.AutoMold?GreenPrint:WarmPrint;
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
            SpecialPrint(g,x,foot,palette,true);
        }

        void SpecialPrint(SliceGame g,float x,float foot,string[] palette,bool local){
            int d=g.Facing;
            float y=foot-174;
            // Later chapters draw the same attachment independently of the clothed body.
            float scale=local?g.FigureScale:1, length=g.SpecialReach/scale;
            float lift=Math.Max(36,(foot-(local?g.Height:0)+g.CameraLift-108)/scale-88);
            float t=1-Unit(g.Swing/.38f);
            float strike=Unit(Math.Min(t*5,(1-t)*2.1f));
            // Bend away from the face before the vertical section. Keep the end at the hit range.
            float bend=52*(1-strike);
            float dx=107+(length-107)*strike-bend,dy=-lift+(lift-24)*strike;
            // Lift the mounted sweep above the runners, leaving its horizontal reach intact.
            if(g.Mounted&&d>0)dy-=76*strike;
            float total=(float)Math.Sqrt(dx*dx+dy*dy);
            float tilt=(float)Math.Atan2(dy,dx)*57.29578f;
            float root=y+87;
            if(bend>0){
                Box(x+(d<0?-bend:0),root-19,bend+1,39,palette[0]);
                Box(x+(d<0?-bend:0),root-16,bend+1,27,palette[1]);
                x+=d*bend;
            }
            // Keep each band aligned around the same hinge, even when facing left.
            float shaft=total-(g.AutoMold?81:20);
            void Band(float offset,float width,float depth,string ink){
                Box(0,0,depth,width,ink);
                Anchor(d<0?1:0,.5f,x+d*dx*offset/total,root+dy*offset/total,d*tilt);
            }
            Band(-6,55,shaft+11,"432C23");
            Band(-5,48,shaft+10,palette[0]);
            for(float i=-4;i<shaft;i+=23){
                Band(i,38,Math.Min(24,shaft-i+1),palette[1]);
                Band(i,16,Math.Min(24,shaft-i+1),palette[2+(int)(i/23)%2]);
            }
            if(g.AutoMold){
                Art("snapjaw",0,0,55,flip:d<0,width:116);
                Anchor(.13f,.5f,x+d*dx*shaft/total,root+dy*shaft/total,d*tilt);
            }else{
                Band(shaft-9,62,20,"873D38");
                Band(shaft-5,54,20,"D87568");
                Band(shaft+12,36,9,"EA9381");
            }
        }

        bool LinePose(SliceGame g){
            int d=g.Facing;
            float x=g.X,bob=g.Running?Math.Abs((float)Math.Sin(g.Time*11))*7:0;
            if(g.Chapter==7){Mosaic(g,x,612-bob,true);return true;}
            switch(g.Flow.Selected){
                case "special":Pose(x,0,d<0);break;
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

        static readonly string[] WarmPrint={"AA603E","E79D67","F4C68B","D18552"};
        static readonly string[] GreenPrint={"3F6650","8EAF65","CADD97","779954"};
        // Keep the discharge in world space even if the rider jumps, turns or changes gear.
        // Tapered lines leave the middle of each curl open for silhouettes and warnings.
        static readonly string[] MistInk={"A4CA6520","A4CA6536","A4CA654A","A4CA6560","A4CA6578"};
        static readonly string[] MistEdge={"DCF38332","DCF38357","DCF38378","DCF3839B","DCF383C6"};
        static readonly string[] MistWash={"749F540C","749F541C","749F5430","749F5448","749F5464"};
        void Vapor(float x,float y,float w,float h,int tone,bool curlRight){
            // A translucent wash under a broken outline, like two successive ink passes.
            Cutout(x-w,y-h,2*w,2*h,MistWash[tone],
                w,h, 0,h, w*.12f,h*.58f,w*.4f,h*.46f,w*.58f,h*.17f,w*.91f,0,
                1.31f*w,h*.08f,1.52f*w,h*.42f,1.84f*w,h*.5f,2*w,h,
                1.9f*w,h*1.41f,1.48f*w,h*1.52f,1.12f*w,h*1.87f,w*.7f,h*1.76f,
                w*.5f,h*1.55f,w*.16f,h*1.53f,0,h);
            float dx=curlRight?w:-w;
            Cutout(x,y,w,h,MistInk[tone],0,-.8f*h,
                -.74f*dx,-.31f*h,-.49f*dx,-.82f*h,-.12f*dx,-h,.29f*dx,-.95f*h,
                .52f*dx,-.59f*h,.47f*dx,-.25f*h,.29f*dx,-.61f*h,0,-.8f*h);
            Cutout(x,y,w,h,MistEdge[tone],.76f*dx,-.09f*h,.36f*dx,.16f*h,
                .42f*dx,-.13f*h,.66f*dx,-.29f*h,.89f*dx,-.06f*h,.97f*dx,.24f*h,
                .8f*dx,.5f*h,.87f*dx,.19f*h);
            Stroke(x+.36f*dx,y+.16f*h,x+.58f*dx,y+.36f*h,1.8f,MistInk[tone]);
            Stroke(x-.71f*dx,y+.19f*h,x-.34f*dx,y-.05f*h,2,MistInk[tone]);
            Stroke(x-.61f*dx,y+.29f*h,x-.22f*dx,y+.04f*h,1.5f,MistEdge[tone]);
        }
        void GasPrint(SliceGame g){
            float age=SliceGame.MistDuration-g.Mist;
            float power=Unit(g.Mist/.55f);
            int tone=(int)(4*power), d=g.FogDirection;
            float center=g.FogX-g.CameraX, source=center-d*(g.Mounted?208:194);
            float spread=1-(float)Math.Pow(1-Unit(age/.43f),2);
            if(age<.32f){
                float jet=Unit(age*12+.14f)*(1-Unit((age-.17f)/.15f));
                for(int i=-1;i<=1;i++)
                    Stroke(source,g.FogY+3*i,source+d*140*jet,g.FogY+(24*i-4)*jet,3,MistEdge[tone]);
            }
            // Overlapping lobes form one rolling cloud, with distinct back and front ink passes.
            for(int i=0;i<7;i++){
                float u=(i-3)/3f;
                float x=source+(center+401*u*d-source)*spread;
                if(x< -180||x>1460)continue;
                float y=g.FogY+(495-g.FogY)*spread-age*(29+i%3*13);
                float w=(92+i%3*15)*(.26f+.74f*spread)*power;
                Vapor(x,y,w,w*.69f,tone,i%2==0);
            }
            for(int i=0;i<9;i++){
                float u=(i-4)*.25f;
                float x=source+(center+446*u*d-source)*spread;
                if(x< -91||x>1371)continue;
                float y=g.FogY+(520-g.FogY)*spread+(i*53%79-42)*spread-age*(29+i%3*13);
                float w=(67+i%4*12)*(.26f+.74f*spread)*power;
                float h=w*(.58f+.16f*(float)Math.Sin(age*5+i*3));
                Vapor(x,y,w,h,tone,i%3!=1);
                if(i%2==0)Vapor(x-30*d*spread,y-h*1.1f,w*.48f,h*.64f,tone/2,i%3==1);
                Box(x+.18f*w,y-h*1.41f,4*power,5*power,MistEdge[tone]);
            }
        }
        void LineFight(SliceGame g){
            if(g.Chapter>=8&&g.Chapter!=11&&g.Flow.Selected=="special"){
                float foot=612-g.Height+87*(1-g.FigureScale);
                SpecialPrint(g,g.X,foot,g.AutoMold?GreenPrint:WarmPrint,false);
            }
            if(g.AutoMold&&g.Id=="07.03"){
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
                float guard=SliceGame.InspectorStand-g.CameraX;
                Inspector(guard);
                float sign=g.Stamp?guard-75-(guard-75-x)*Unit((g.Reversal-.55f)/.7f):x;
                Box(sign-113,297,226,40,g.Stamp?Red:Black,"ВЫДАЧА БАГАЖА",19);
                if(g.Recoil>0||g.Reversal>.5f)WindLines(guard-61,362,-1,g.Time);
            }
            if(g.Mist>0){
                GasPrint(g);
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
