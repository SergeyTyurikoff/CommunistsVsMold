using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        static string LinePlace(SliceGame g)=>g.Chapter==6?"БРОНЕПОЕЗД / ВАГОН "+(1+(int)g.WorldX/1200)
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

        void Inspector(float x,float h=264,bool right=false,float lean=0){
            ContactShadow(x,h*.48f);
            Art("inspector",x,612,h,flip:right,width:h*2/3);
            if(lean!=0)TiltPrint(lean,.5f,.95f);
        }

        void LauncherPrint(SliceGame g,float x,float y){
            float kick=g.WrapAir>0?Unit((g.WrapAir-g.WrapSpan+.21f)/.21f):0;
            Art("shaurmator",0,0,85,0,200,1536,850,g.Facing<0,201);
            Anchor(.28f,.66f,x,y,-g.Facing*(9+kick*16));
            Tip(.94f,.42f);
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
            // The front handle is the pickup point. Leave room for the actor there.
            x+=73;
            ContactShadow(x,222);
            Art("props366",x,615,197,2,63,626,617,width:228);
            Art("maxim",x+13,459,76,450,162,1530,708,width:151);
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
            if(g.Baggage)lift=Math.Min(lift,181f/scale);
            float t=1-Unit(g.Swing/.38f);
            float strike=Unit(Math.Min(t*5,(1-t)*2.1f));
            // Bend away from the face before the vertical section. Keep the end at the hit range.
            float bend=23*(1-strike);
            float restingReach=Math.Max(139,lift*.71f);
            float dx=restingReach+(length-restingReach)*strike-bend,dy=-lift+(lift-24)*strike;
            // Lift the mounted sweep above the runners, leaving its horizontal reach intact.
            if(g.Mounted&&d>0)dy-=76*strike;
            float total=(float)Math.Sqrt(dx*dx+dy*dy);
            float tilt=(float)Math.Atan2(dy,dx)*57.29578f;
            float root=y+87;
            if(strike>.18f&&strike<.99f){
                for(int i=1;i<=3;i++)
                    Stroke(x+d*dx*.80f,root+dy-23*i,x+d*dx*.94f,root+dy-14*i,3,"F8E398A3");
            }
            if(bend>0){
                Box(x+(d<0?-bend:0),root-19,bend+1,39,palette[0]);
                Box(x+(d<0?-bend:0),root-16,bend+1,27,palette[1]);
                x+=d*bend;
            }
            // Keep each band aligned around the same hinge, even when facing left.
            float shaft=Math.Max(34,total-(g.AutoMold?145:34));
            void Band(float offset,float width,float depth,string ink){
                Box(0,0,depth,width,ink);
                Anchor(d<0?1:0,.5f,x+d*dx*offset/total,root+dy*offset/total,d*tilt);
            }
            Band(-6,85,shaft+11,"432C23");
            Band(-5,78,shaft+10,palette[0]);
            for(float i=-4;i<shaft;i+=23){
                Band(i,60,Math.Min(24,shaft-i+1),palette[1]);
                Band(i,28,Math.Min(24,shaft-i+1),palette[2+(int)(i/23)%2]);
            }
            if(g.AutoMold){
                float snap=Unit(1-Math.Abs(t-.26f)*6);
                Art("snapjaw",0,0,94+snap*15,flip:d<0,width:197+snap*9);
                Anchor(.13f,.5f,x+d*dx*shaft/total,root+dy*shaft/total,d*tilt);
            }else{
                Band(shaft-13,95,24,"6E392D");
                Band(shaft-9,88,24,"AA5045");
                Band(shaft+9,77,18,"C3635B");
                Band(shaft+24,56,11,"D87568");
                Band(shaft+32,32,6,"EA9381");
            }
        }

        // Locate the leading fist in each unarmed cell, in source pixels.
        static readonly (int x,int y)[] carryGrip={
            (427,181),(411,195),(420,158),(419,205),(412,166),(440,181)
        };
        const float MaximTipU=.966f,MaximTipV=.24f;
        void MaximPrint(float x,float y,float width,float height,bool flip,double aim){
            const float gripU=.11f,gripV=.30f;
            double barrel=Math.Atan2((MaximTipV-gripV)*height,(MaximTipU-gripU)*width);
            float angle=(float)((flip?-1:1)*(aim-barrel)*180/Math.PI);
            Art("maxim",0,0,height,450,162,1530,708,flip,width);
            Anchor(gripU,gripV,x,y,angle);
        }
        void GasWeapon(float x,float y,bool flip,float width,float height){
            Art("bellows",0,0,height,flip:flip,width:width);
            Anchor(.29f,.08f,x,y,0);
            Tip(.98f,.54f);
        }
        bool LinePose(SliceGame g){
            int d=g.Facing;
            float x=g.X,bob=g.Running?Math.Abs((float)Math.Sin(g.Time*11))*7:0;
            if(g.Chapter==7&&g.Flow.Selected is "" or "special"){Mosaic(g,x,612-bob,true);return true;}
            string item=g.Flow.Selected;
            if(item is not ("maxim" or "special" or "conductor" or "gas"))return false;
            float handX=x+43*d,handY=521;
            if(g.Running||!g.Grounded){
                int beat=g.Grounded?(int)(g.Stride*6/320)%6:2;
                if(g.Grounded&&g.MovingBackwards)beat=5-beat;
                int u=beat%3*512,v=beat/3*512;
                Art("run",x,612,236,u,v,u+512,v+512,d<0);
                (handX,handY)=Socket(marks[marks.Count-1],carryGrip[beat].x/512f,carryGrip[beat].y/512f);
            }else Pose(x,0,d<0);
            if(item=="maxim"){
                double aim=GripTilt(g,d<0,handX,handY-g.Height,612-g.Height,g.FigureScale);
                MaximPrint(handX,handY,220,111,d<0,Math.Max(-1.16,Math.Min(1.02,aim)));
                Tip(MaximTipU,MaximTipV);
            }
            if(item=="conductor")LauncherPrint(g,handX,handY);
            if(item=="gas")GasWeapon(handX,handY,d<0,116,108);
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
        static readonly string[] MistEdge={"DCF38332","DCF38357","DCF38378","DCF3839B","DCF383C6"};
        void InkEffect(int cell,float x,float foot,float w,float h,float opacity,bool flip=false){
            if(w<=0||h<=0||opacity<=0)return;
            var (l,t,r,b)=cell switch{
                0=>(0,131,768,454),1=>(768,163,1536,444),
                2=>(90,512,670,1009),_=>(899,512,1475,1024)
            };
            Art("inkfx",x,foot,h,l,t,r,b,flip,w);
            marks[marks.Count-1].transparency=1-Unit(opacity);
        }
        void Vapor(float x,float y,float w,float h,int tone,bool curlRight){
            InkEffect(tone>=3?0:1,x,y+h,w*2,h*2,.18f+.13f*tone,!curlRight);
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
            // Layer three translucent prints. They drift and expand together without
            // creating a separate polygon cloud for every particle.
            // The first puff starts beyond the barrel. Keep its tail off the shooter's face.
            float x=source+(center-source)*spread+d*91*(1-spread);
            float foot=g.FogY+(586-g.FogY)*spread-age*32+29*(1-spread);
            float span=240+760*spread;
            float height=72+120*spread;
            if(!g.LightEffects)for(int i=0;i<5;i++){
                float roll=age*3.1f+i*1.78f;
                InkEffect(1,x+(i-2)*span*.15f+d*age*15,foot-24-18*(float)Math.Sin(roll),
                    span*.26f,height*(.64f+.12f*(float)Math.Cos(roll)),power*.47f,i%2==0);
            }
            InkEffect(1,x+d*45*spread,foot-16,span*1.02f,height*1.13f,power*.64f,d<0);
            marks[marks.Count-1].artTint="183849";
            InkEffect(1,x+d*45*spread,foot-24,span,height*1.12f,power*.89f,d<0);
            marks[marks.Count-1].artTint="D8FF77";
            InkEffect(0,x-d*145*spread,foot,span*.68f,height,power*.58f,d<0);
            InkEffect(1,x+d*240*spread,foot-8,span*.53f,height*.73f,power*.75f,d<0);
        }
        void LineFight(SliceGame g){
            if(g.Chapter>=8&&g.Chapter!=11&&g.Flow.Selected=="special"){
                float foot=612-g.Height+87*(1-g.FigureScale);
                SpecialPrint(g,g.X,foot,g.AutoMold?GreenPrint:WarmPrint,false);
            }
            if(g.AutoMold&&g.Id=="07.03"){
                float x=850-150*(5-g.Croc);
                float y=339+13*(float)Math.Sin(g.Time*3);
                Art("cloudpants",x+46,y,119,flip:true,width:117);
            }
            if(g.Baggage){
                float x=SliceGame.Luggage-g.CameraX;
                if(!g.Cover&&x> -230&&x<1510)LuggageCart(x,0);
                float guard=g.InspectorWorld-g.CameraX;
                if(guard> -125&&guard<1405){
                    const float height=244;
                    float foot=612-g.InspectorHeight;
                    float load=g.InspectorLead>0?Unit(1-g.InspectorLead/g.InspectorWarningSpan):0;
                    float tilt=g.Stamp?16*Unit(g.Reversal):g.InspectorRelease>0?-15:
                        15*load+g.InspectorHeight*.055f;
                    ContactShadow(guard,height*.48f-g.InspectorHeight*.27f);
                    Art("inspector",guard,foot,height,width:height*2/3);
                    if(tilt!=0)TiltPrint(tilt,.5f,.95f);
                    if(g.InspectorHeight>16)
                        for(int i=0;i<3;i++)
                            Stroke(guard+45+i*13,foot-24-i*15,guard+91+i*23,foot-31-i*15,3,"FFF7DA96");
                }
                float sign=g.Stamp?guard-75-(guard-75-x)*Unit((g.Reversal-.55f)/.7f):x;
                if(sign> -115&&sign<1395)Box(sign-113,283,226,40,g.Stamp?Red:Black,"ВЫДАЧА БАГАЖА",19);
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
