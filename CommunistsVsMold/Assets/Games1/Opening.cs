using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void SandwichChoice()
        {
            Box(0,0,1280,720,"10081287");
            Box(245,93,800,540,"130910AB");
            Art("choice",640,618,534,width:800);
            Box(325,150,630,44,null,"Бутер спрашивает у вас",31,"FFD774");
            Box(331,193,618,36,null,"Проснуться или остаться спать?",23,"FFECCA");
            Art("props",640,424,183,48,764,608,1166);
            Decision(340,"1","Проснуться","wake","9E291C","DD7443");
            Decision(656,"2","Остаться спать","sleep","20436C","659CB3");
        }

        void Decision(int x,string number,string title,string key,string fill,string shine)
        {
            Box(x-4,463,292,76,"1F1009",key:key);
            Box(x,465,284,68,"BE8036");
            Box(x+2,467,280,64,"FFDD8D");
            Box(x+4,470,277,61,"552813");
            Box(x+7,472,270,54,shine);
            Box(x+8,476,268,50,fill);
            Box(x+19,483,35,34,"33190D",number,21,Sun);
            Box(x+56,472,210,55,null,title,22,"FFF1BB");
        }

        // The car drops in, fires first, then explodes. Keep the driver's identity hidden.
        void CarEntrance(int beat,float time)
        {
            if(beat==0){
                float p=Unit(time/.53f);
                float y=493-515*(1-p)*(1-p);
                float x=800+46*(1-p);
                float shot=time-1.08f;
                Art("props",x,y,166,27,259,620,465);
                if(time>.54f){
                    float extend=Unit((time-.54f)/.34f);
                    float tip=x-69-119*extend;
                    float line=y-119;
                    Box(x-69,y-140,94,37,Black);
                    Stroke(tip,line+6,x-27,line+6,15,Black);
                    Stroke(tip,line+8,x-35,line+8,3,"C4C1AD");
                    Stroke(tip+19,line+18,x-55,line+18,5,"743920");
                    if(shot>=0&&shot<.36f){
                        float t=Unit(shot/.28f);
                        for(int j=-3;j<=3;j++){
                            float a=Unit(t*1.6f-.37f),b=Unit(t*1.6f);
                            Stroke(tip-266*a,line+12+(67+j*14)*a,tip-266*b,line+12+(67+j*14)*b,3,Sun);
                        }
                        if(t<.75f)Burst(tip-18,line+11,80*(1-t));
                        else Burst(345,451,32*(1-t)+12);
                        if(shot<.14f)Box(470,251,146,56,Black,"БАХ!",36,Sun);
                    }
                }
            }else{
                float p=beat==1?Unit(time/.24f):1;
                float size=beat==1?230+222*p-35*Unit(time-.7f):149;
                Art("props",799,607,size,665,45,1225,582);
                if(beat==1){
                    if(time<.11f)Box(0,0,1280,622,"FFDF7355");
                    float t=Unit(time/1.26f);
                    float x=786-322*t, y=406+175*t-816*t*(1-t);
                    Art("poses",x,y,37,1272,191,1444,255,true);
                    for(int i=0;i<15;i++){
                        float v=time*(225+i%5*61);
                        float px=791+v*(float)Math.Cos(i*2.39f);
                        float py=419-v*(float)Math.Sin(i*2.39f)+277*time*time;
                        if(py<594)Stroke(px,py,px+14,py+6,5,i%2==0?Sun:Black);
                    }
                }
            }
            Pose(366,beat==2?2:0);
        }
    }
}
