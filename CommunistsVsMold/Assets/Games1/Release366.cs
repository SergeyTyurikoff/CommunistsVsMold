using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        // Mid-ground: keep the playing plane, warning lanes and names unobstructed.
        void ChapterInk(SliceGame g)
        {
            float t=g.Time, drift=g.CameraX*.46f;
            float sky=145+Math.Clamp(g.CameraLift,-120,160)*.24f;
            float Wave(float n)=>(float)Math.Sin(n);
            float Loop(float n,float span)=>n-span*(float)Math.Floor(n/span);
            int budget=g.LightEffects?2:5;
            void Sparks(float x,float y,float p,string ink){
                for(int n=0;n<budget;n++){
                    float a=x+(n-2)*28*p,b=y-(95+n*12)*p+144*p*p;
                    Stroke(a,b,a+(2-n)*3,b+6-13*p,2,ink);
                }
            }
            switch(g.Chapter){
            case 1:
                // Ember clusters over the wall sconces.
                for(int i=0;i<budget;i++){
                    float p=Loop(t*.68f+i*.41f,1);
                    float x=Loop(390*i+93-drift,1420)-70+Wave(t*4+i)*7;
                    Stroke(x,sky+227-p*108,x+3,sky+221-p*108,3,"F2A438BD");
                }
                break;
            case 2:
            case 5:
                // Pigeons circle over the square, then race the roof of the train.
                for(int i=0;i<budget;i++){
                    float x=Loop(320+i*43-drift*.33f-t*(g.Chapter==5?186:42),1620)-140;
                    float y=sky+Wave(t*1.6f+i)*11+Math.Abs(i-2)*10;
                    float tip=y-8*Wave(t*9+i*.9f);
                    Stroke(x-11,tip,x,y,3,"2B2726CF");
                    Stroke(x,y,x+12,tip-1,3,"2B2726CF");
                }
                if(g.Chapter==5)InkEffect(3,Loop(1330-t*243,1640)-150,sky+160,292,142,.31f);
                break;
            case 3:
                float phase=Loop(t*1.1f,3.8f);
                if(phase<.66f){
                    float x=Loop(900-drift,1380);
                    Stroke(x-16,sky+30,x+9,sky+15,4,"B7F5FF");
                    Sparks(x,sky+18,phase,"C2FAFF");
                }
                break;
            case 4:
                // Suppress station clutter on approach; denser oil smoke only by the pumps.
                if(g.Id=="04.01")Box(0,sky-53,1280,356,"27343325");
                if(g.Arena||g.Id=="04.03"){
                    for(int i=0;i<budget;i++){
                        float p=Loop(.32f*t+i*.2f,1);
                        InkEffect(3,897+124*p,418-203*p,130+67*p,92+80*p,.68f*(1-p));
                        marks[marks.Count-1].artTint="332924";
                    }
                    Sparks(916,440,Loop(t*1.7f,1),Gold);
                }
                break;
            case 6:
                // The shadows of trackside poles cross the windows only.
                for(int i=0;i<2;i++){
                    float x=Loop(300+i*730-drift-506*t,1460)-75;
                    Stroke(x,sky+39,x-42,sky+235,29,"221B2038");
                    Stroke(x+25,sky+39,x-17,sky+235,5,"FFD88A55");
                }
                break;
            case 7:
                for(int i=0;i<budget;i++){
                    float x=Loop(390*i-212*t-drift,1530)-92;
                    float y=sky+54+i*39+Wave(t*3+i)*31;
                    Cutout(x,y,21,12,"F9E8BFA8",0,2,14,0,21,9,7,12);
                    Stroke(x+22,y+6,x+55,y+4,2,"FFF2E363");
                }
                break;
            case 8:
                for(int i=0;i<(g.LightEffects?1:3);i++){
                    float x=Loop(i*541-drift*.57f+19*t,1670)-183;
                    InkEffect(1,x,483+19*Wave(t+i),485,97,.27f,i%2==0);
                }
                break;
            case 9:
                if(!g.ShawarmaFight)
                    for(int i=0;i<2;i++)
                        InkEffect(3,Loop(378+i*719-drift,1450)-66,395+11*Wave(t+i),87,127,.23f);
                break;
            case 10:
                bool mine=string.CompareOrdinal(g.Id,"10.05")>=0;
                for(int i=0;i<budget;i++){
                    float x=Loop(609*i-drift-61*t,1350)-20;
                    float y=sky+Loop(263*i+t*(mine?57:234),314);
                    if(mine)Blot(x+Wave(t+i)*11,y,3,"B1CD79AB");
                    else Stroke(x,y,x+4,y-15,2,"CCE3F399");
                }
                break;
            case 11:
                for(int i=0;i<budget;i++){
                    float p=Loop(t*.86f+i*.31f,1);
                    InkEffect(3,Loop(1631+i*377-g.CartScroll*.86f,1600)-149,595-49*p,
                        128+133*p,55+45*p,.29f*(1-p));
                }
                break;
            case 12:
                for(int i=0;i<budget;i++){
                    float p=Loop(.42f*t+i*.29f,1);
                    float x=Loop(273*i+148-drift,1370)-28;
                    float y=sky-63+422*p*p;
                    Cutout(x,y,11,13,"391F25C8",1,2,8,0,11,6,6,13,0,10);
                    Stroke(x+1,y+2,x+7,y,2,"E49B54D2");
                }
                break;
            }
        }

        void SauceSplash(float x,float age){
            for(int i=0;i<7;i++){
                float sx=x+(i-3)*36*age;
                float sy=594-(37+i%3*26)*4*age*(1-age);
                Blot(sx,sy,8*(1-age)+2,"9A241A");
                Blot(sx-2,sy-2,4*(1-age)+1,"FC7642");
                if(i%3==0){
                    Art("food366",0,0,32-18*age,512,0,1024,512);
                    Anchor(.5f,.5f,sx,sy-22,i*55+age*224);
                }
            }
        }

        void MomentumInk(SliceGame g){
            if(!g.OnRoad||g.Mounted||g.Sliding||g.Flying||g.InVault)return;
            bool fast=g.Pouncing||g.Dashing||g.RoadRam&&g.Running;
            if(!fast&&g.Grounded)return;
            int side=g.Facing;
            float y=612-g.Height;
            if(fast){
                for(int i=0;i<4;i++){
                    float x=g.X-side*(32+i*4);
                    float distance=38+17*i+9*(float)Math.Sin(g.Time*37+i);
                    Stroke(x,y-20-i*18,x-side*distance,y-18-i*18,3,g.Pouncing?"FFC250BB":g.Mushroom?"CBEC76C7":"FFF1CC96");
                }
            }else if(g.Height>50&&g.DoubleEnabled&&g.CanKick){
                for(int i=-1;i<=1;i+=2)
                    Stroke(g.X+i*14,y+3,g.X+i*21,y+12,2,"FDECC5A1");
            }
        }
    }
}
