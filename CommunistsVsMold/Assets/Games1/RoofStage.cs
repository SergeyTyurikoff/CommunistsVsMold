using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void RoofView(SliceGame g){
            float scroll=g.TrainOffset+g.CameraX*.22f;
            const int overlap=132;
            int start=(int)(scroll/1280);
            for(int i=start;i<=start+1;i++){
                float left=i*1280-scroll;
                Art("rail",left+640-overlap*.5f,720,720,width:1280+overlap);
                if(i!=start)marks[marks.Count-1].blendLeft=overlap;
            }
            if(g.EngineAlive)RailArena(g);
            BeginField(g);
            RoofDeck(g);
            foreach(var roof in g.ActiveCanopies)
                if(roof.Right>g.CameraX-60&&roof.Left<g.CameraX+1340)DrawCanopy(g,roof);
        }

        // Rotate about the printed figure's centre. Both renderers pivot at the upper left.
        void Passenger(float x,float foot,float h,float angle,int frame=0){
            Cell(4,frame,x,foot,h,false);
            var m=marks[marks.Count-1];
            float a=angle*(float)Math.PI/180;
            m.x+=.5f*(m.w*(1-(float)Math.Cos(a))+m.h*(float)Math.Sin(a));
            m.y+=.5f*(m.h*(1-(float)Math.Cos(a))-m.w*(float)Math.Sin(a));
            m.angle=angle;
        }
        void Engine(float x,float y,float h,float t){
            Art("minitrain",x,y,h,width:h*1.5f);
            for(int i=0;i<5;i++){
                float f=(t*1.12f+.2f*i)%1;
                float px=x-.47f*h+f*f*138,py=y-h-8-91*f;
                float r=7+22*f;
                Cutout(px-r,py-r,r*2,r*2,f>.74f?"FAEFDB66":"FFF8E4DA",
                    0,r,r*.35f,0,r*1.6f,0,r*2,r,r*1.4f,2*r,r*.5f,2*r);
            }
        }
        const float EngineHornStart=1.53f,EngineRamStart=2.4f,EngineTurn=3.6f,EngineReturnEnd=4.8f;
        const float EngineTrack=870,EngineCycle=5.8f;

        static float EngineTravelAt(float cycle)
            =>Unit((cycle-EngineRamStart)/(EngineTurn-EngineRamStart))
                -Unit((cycle-EngineTurn)/(EngineReturnEnd-EngineTurn));

        void EngineSteam(float x,float y,float t,float cycle,int phase)
        {
            int count=phase+4;
            float distance=EngineTravelAt(cycle);
            for(int i=count-1;i>=0;i--){
                float p=(t*1.35f+i/7f)%1;
                float emitted=cycle-p/1.35f;
                if(emitted<0)emitted+=EngineCycle;
                float wake=EngineTrack*(distance-EngineTravelAt(emitted));
                float pressure=Unit((emitted-EngineHornStart)*9)*Unit((EngineRamStart-emitted)*9);
                float px=x+.58f*wake+102*p*p+12*p*(float)Math.Sin(7*p+i);
                float py=y-(86+30*pressure)*p;
                float r=7+(20+5*pressure)*p;
                Cutout(px-r,py-r,2*r,2*r,p<.65f?"9D6554D9":"694F5F79",
                    0,r, r*.4f,r*.18f, r*1.5f,0, r*2,r*.76f, r*1.5f,2*r, r*.55f,r*1.77f);
                Cutout(px-r,py-r,2*r,2*r,p<.62f?"FFF0CADF":"FBD6A277",
                    r*.15f,r*.83f, r*.5f,r*.21f, r*1.4f,0, r*1.85f,r*.62f, r*1.15f,r*1.31f);
                if(i%2==0&&p<.72f)Stroke(px-r*.2f,py+r*.16f,px+r*.61f,py-r*.18f,2,Cream);
            }
        }

        void ArmoredEngine(SliceGame g,float x,int direction,float thrust,bool ramming)
        {
            const float floor=613,height=157;
            float t=g.EngineTime;
            float hit=Unit(g.EngineFlash/.14f);
            float kick=hit*hit*(float)Math.Cos((1-hit)*9);
            float recoilDir=g.ShotLeft>0&&g.HitTarget?g.ShotDir:-direction;
            float roll=(float)Math.Sin(t*27);
            float cx=x+13*kick*recoilDir;
            float foot=floor-(1+2*thrust)*Math.Abs(roll)-6*kick;
            EngineSteam(cx-.47f*height,foot-height-3,t,g.CycleTime,g.EnginePhase);
            Art("minitrain",cx,foot,height,width:height*1.5f);
            TiltPrint(thrust*direction*2.8f+roll*(.55f+thrust)+3*kick*recoilDir,.5f,.94f);
            if(ramming)
                for(int i=0;i<5;i++){
                    float p=(t*3.1f+i*.2f)%1;
                    float sx=cx-direction*(28+78*p+i*8),sy=floor-3-60*p*(1-p);
                    Stroke(sx,sy,sx-direction*(9+14*p),sy-3,3-i%2,i%2==0?Sun:HazardRed);
                }
            if(hit<=0)return;
            float impact=cx-75,impactY=530,pHit=1-hit;
            Burst(impact,impactY,22+28*pHit,direction>0);
            for(int i=0;i<6;i++){
                float sx=impact+recoilDir*(12+10*i)*pHit;
                float sy=impactY+(i-3)*27*pHit+37*pHit*pHit;
                Stroke(sx,sy,sx+recoilDir*(10+i*2),sy+(i-3)*4,2+2*hit,i%2==0?Sun:HazardRed);
            }
        }

        void Shock(float x,float p){
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<6;i++){
                    float a=x+side*(p*450-i*15);
                    Stroke(a,610,a+side*22,574+i*6,7-i,i%2==0?Gold:Cream);
                }
        }
        void RoofFight(SliceGame g){
            if(g.Pulse>0)Shock(g.PulseX,1-g.Pulse/.6f);
            if(g.Echo>0){
                if(g.Echo>.3f)Box(g.CounterX-96,Math.Max(147,300-g.Enemies[0].Rise),192,32,Red,"А Я ТОЖЕ МОГУ!",16);
                else Shock(g.CounterX,1-g.Echo/.3f);
            }
            if(g.Id!="05.03")return;
            if(g.EngineHP==0){
                Art("minitrain",SliceGame.RoofEnd-g.CameraX+100,612,94,width:220);return;
            }
            if(!g.EngineAlive){
                if(g.WorldX>6150){
                    float chimney=7580-g.CameraX;
                    for(int i=0;i<4;i++){
                        float f=(g.Time*.9f+i*.25f)%1;
                        Box(chimney-f*64,524-125*f,12+f*20,13+f*11,"FDF6DAD7");
                    }
                    Engine(chimney+115,612,156,g.Time);
                }
                return;
            }
            const float ramRadius=96;
            float x=g.EngineWorld-g.CameraX,t=g.CycleTime;
            bool horn=t>=EngineHornStart&&t<EngineRamStart;
            bool rollingBack=t>=EngineTurn&&t<EngineReturnEnd;
            bool returnRam=g.EnginePhase==3&&rollingBack;
            bool ramming=g.Ramming||returnRam;
            int direction=t<EngineRamStart?(horn?-1:0):t<EngineTurn?-1:rollingBack?1:0;
            float run=Unit((t-EngineRamStart)/(EngineTurn-EngineRamStart));
            float back=Unit((t-EngineTurn)/(EngineReturnEnd-EngineTurn));
            float thrust=rollingBack?Unit(back*12)*Unit((1-back)*12):Unit(run*12)*Unit((1-run)*12);
            if(horn||ramming){
                float dock=x+EngineTrack*EngineTravelAt(t);
                float destination=returnRam?dock:dock-EngineTrack;
                DangerLane(Math.Min(x,destination)-ramRadius,Math.Max(x,destination)+ramRadius,
                    613,returnRam?1:-1,horn?(t-EngineHornStart)/(EngineRamStart-EngineHornStart):1,ramming);
            }
            ContactShadow(x,203);
            ArmoredEngine(g,x,direction,thrust,ramming);
            if(ramming){
                Box(x-ramRadius,614,2*ramRadius,6,HazardGold);
                Box(x-ramRadius,598,4,16,Sun);
                Box(x+ramRadius-4,598,4,16,Sun);
                if(g.EnginePhase==3&&!rollingBack&&t>=EngineTurn-.28f){
                    float turnX=x-EngineTrack*(1-run)+ramRadius;
                    DangerLane(turnX,turnX+82,586,1,1-(EngineTurn-t)/.28f,false);
                }
            }
            if(g.PassengerTime>=0){
                float p=Unit(g.PassengerTime/1.26f);
                Passenger(g.PassengerX-g.CameraX,610-g.PassengerRise,142,720*p);
            }
            int warningStart=marks.Count;
            Box(436,77,408,52,Black);
            string warning=t<.55f?"ЧЕЛОВЕК ЗА БОРТОМ!":horn?"ТАРАН!     W   /   ПРЫГАЙ":
                returnRam?"ОБРАТНЫЙ ХОД!    W   /   ПРЫГАЙ":
                ramming&&g.EnginePhase==3?"ВЕРНЁТСЯ!    ГОТОВЬ ПРЫЖОК":ramming?"ТАРАН!":"МИНИ-ПОЕЗД";
            Box(440,80,400,27,horn||ramming?Red:Black,warning,17,Cream);
            if(horn||ramming&&g.EnginePhase==3&&!returnRam){
                float fill=horn?Unit((t-EngineHornStart)/(EngineRamStart-EngineHornStart)):run;
                Box(436,129,408,6,Black);
                Box(436,129,408*fill,6,HazardGold);
            }
            Box(451,109,378,11,"644536");
            float health=Unit(g.EngineHP/(float)Math.Max(1,g.EngineCapacity));
            Box(451,109,378*health,11,g.EnginePhase==3?HazardGold:Gold);
            PhaseTicks(451,109,378,11);
            for(int i=warningStart;i<marks.Count;i++)marks[i].y-=g.CameraLift;
        }
        void Breach(float x,float w){
            Cutout(x-w/2,541,w,81,Ink,0,45,w*.22f,6,w*.79f,0,w,38,w*.83f,80,w*.14f,80);
            for(int i=0;i<8;i++){
                float r=x-w*.36f+i*w*.1f;
                Stroke(r,555-(i%3)*6,r+w*.08f,544+i%2*17,4,i%2==0?Gold:Cream);
            }
        }
        void RoofStory(SliceGame g){
            float p=Unit(g.Time/g.BeatDuration);
            Box(105,20,280,44,Black,"V    /    КРЫША ЕДЕТ",18);
            if(g.Flow.Done){
                Breach(622,365);Passenger(903,609,206,-9);
                Box(303,196,674,146,Black);Box(303,196,674,6,Gold);
                Box(330,214,620,58,null,"ГЛАВА V ПРОЙДЕНА",37,Gold);
                Box(330,275,620,43,null,"Дальше    /    Предъявите билет",23);
                Button(446,388,"Enter    /    Вернуться в Мавзолей","restart");return;
            }
            switch(g.Id){
                case "05.01":
                    Breach(205,294);
                    Art("poses",218,612+210*(1-Unit(p*2)),224,44,15,432,499);
                    break;
                case "05.02":
                    Pose(333,3);Cell(0,0,595,612,210,false);Cell(1,1,809,612,205,false);
                    Talk("ЛЕНИН","А если подпрыгнуть?");break;
                case "05.03":
                    Pose(333,0);Guard(728);Guard(936);
                    Talk("ЛЕНИН","Вы тоже до Ленинграда?");break;
                case "05.04":
                    if(g.Beat==0){
                        Engine(706-96*Unit(p*2),610,151-67*p,p);
                        float k=Unit((p-.4f)*1.66f);
                        Art("poses",376+294*k,612-111*4*k*(1-k),224,44,15,432,499);
                        if(p<.44f)Box(651,377,185,43,Black,"Фью-у-у…",20,Gold);
                    }else{
                        float f=Unit(p*1.55f);
                        Breach(632,104+324*f);
                        if(f<1){
                            Art("minitrain",584,610+211*f*f,96,width:202);
                            Art("poses",684,612+295*f*f,224,1059,16,1444,499);
                        }
                        if(p>.67f)Box(0,0,1280,622,Ink);
                    }
                    break;
                case "05.05":
                    Breach(632,428);
                    float fall=Unit((g.Time-.45f)/.67f);
                    if(fall>0)Passenger(936,612-643*(1-fall*fall),208,360*fall-11*Unit((g.Time-1.6f)*3),g.Time>1.17f&&g.Time<1.66f?1:0);
                    if(g.Time>=2.1f&&g.Time<2.65f)Box(742,357,146,46,Black,"Тук-тук.",23);
                    if(g.Time>=3.3f)Box(532,495,158,46,Ink,"Тук-тук.",23,Gold);
                    break;
            }
            Box(0,622,1280,98,Black);Box(0,622,1280,4,Gold);
            Box(23,648,470,45,null,"ПУТЬ  5     /     МОСКВА  —  ПЕТЕРБУРГ",18,Gold);
            Button(956,285,"Авто    /    Enter — дальше","next");
        }
    }
}
