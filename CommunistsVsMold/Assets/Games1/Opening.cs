using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void EarlyControlsPrint(){
            Box(348,216,584,269,Black);Box(354,222,572,257,Cream);
            Box(368,236,498,40,Red,"УПРАВЛЕНИЕ",25,Cream);
            Box(874,236,36,40,Black,"×",27,Cream,"closeControls");
#if UNITY_ANDROID && !UNITY_EDITOR
            Box(370,284,540,164,null,"Левый стик — движение   ·   Бег — удерживай\nСтик вверх или «Прыжок» — прыгнуть\nПравый стик — прицел и стрельба\n«Огонь» — стрелять вперёд\n«Действие» — открыть лавку рядом",21,Black);
#else
            Box(370,284,540,164,null,"A / D  —  влево / вправо\nShift (держать)  —  бег\nПробел / W  —  прыжок\nЛКМ / F  —  атака    ·    E — действие",22,Black);
#endif
            Box(370,451,540,22,null,"Нажмите × или начните движение",15,Red);
        }
        void SandwichChoice()
        {
            Box(0,0,1280,720,"10081287");
            Art("pillframe",640,683,646,width:706);
            const string line="Астрологи объявили\nнеделю воскрешения.";
            Box(341,117,602,87,null,line,32,"291207");
            Box(339,115,602,87,null,line,32,"FFE9A7");
            Box(340,216,600,42,null,"Бутер спрашивает у вас",27,"FFE9A7");
            Art("opening181",640,454,194,392,592,1536,1004);
            Decision(340,"1","Проснуться","wake","9E291C","DD7443");
            Decision(656,"2","Остаться спать","sleep","20436C","659CB3");
        }

        void PillShape(float x,float y,float w,float h,string color)
        {
            float r0=h*.5f,q=h*.14f,t=h*.32f;
            Cutout(x,y,w,h,color,r0,0,w-r0,0,w-t,q,w-q,t,w,r0,w-q,h-t,w-t,h-q,w-r0,h,r0,h,t,h-q,q,h-t,0,r0,q,t,t,q);
        }
        void Decision(int x,string number,string title,string key,string fill,string shine)
        {
            PillShape(x-3,462,290,72,"170D0A");
            PillShape(x,465,284,66,"BE8036");
            PillShape(x+3,468,278,60,shine);
            PillShape(x+6,471,272,54,fill);
            Stroke(x+25,478,x+257,478,3,shine);
            Box(x+1,466,282,64,null,number+"    "+title,22,"FFF1BB",key);
        }

        void WatchmanPrint(float x,float foot,float h) =>
            Art("opening181",x,foot,h,0,0,392,1024);

        void StoryObrez(float x,float y,float tilt){
            Art("g1inventory",0,0,94,28,43,614,310,true,226);
            Anchor(.5f,.5f,x,y,tilt);
        }
        void CarEntrance(int beat,float time,float pan)
        {
            const float hero=360, landing=hero+208f/SliceGame.StreetScale;
            float scroll=pan/SliceGame.StreetScale;
            if(beat==0){
                float p=Unit(time/.74f);
                float y=493-515*(1-p)*(1-p);
                float x=1120+330*(1-p)*(1-p);
                Art("opening181",x,y,338,412,12,1536,552);
                if(time>.64f){
                    float kick=time>=2.50f?Unit(1-(time-2.5f)/.22f):0;
                    StoryObrez(x+76+11*kick,y-205-6*kick,-14+7*kick);
                    if(time<2.5f)Talk("ДОК","Ага, попался! Держи пулю!");
                    if(time>=2.50f&&time<2.84f){Burst(x-41,y-199,90*(1-Unit((time-2.5f)/.34f))+10);Box(470,251,146,56,Black,"БАХ!",36,Sun);}
                }
                Pose(hero,0);
            }else{
                float p=beat==1?Unit(time/.24f):1;
                float size=beat==1?230+222*p-35*Unit(time-.7f):149;
                Art("props",1120-scroll,607,size,665,45,1225,582);
                if(beat==1){
                    if(time<.11f)Box(0,0,1280,622,"FFDF7355");
                    float t=Unit(time/1.26f);
                    float hop=Unit((time-1.26f)/.34f);
                    float gx=1196+(landing-1196)*t;
                    float gy=288+273*t-1030*t*(1-t)-152*hop*(1-hop);
                    ContactShadow(landing,171);
                    StoryObrez(gx,gy,346*(1-t)-9*hop);
                    for(int i=0;i<15;i++){
                        float v=time*(225+i%5*61);
                        float px=1120+v*(float)Math.Cos(i*2.39f);
                        float py=419-v*(float)Math.Sin(i*2.39f)+277*time*time;
                        if(py<594)Stroke(px,py,px+14,py+6,5,i%2==0?Sun:Black);
                    }
                    Pose(hero,0);
                    if(time>=1.3f)Talk("ЛЕНИН","Чиво??");
                }else{
                    float t=Unit(time/1.4f);
                    bool picked=time>=1.40f;
                    if(!picked){ContactShadow(landing-scroll,171);StoryObrez(landing-scroll,561,-9);}
                    float player=hero;
                    if(!picked&&t>0&&t<1){
                        int frame=(int)(time*9)%6,col=frame%3*512,row=frame/3*512;
                        Art("run",player,612,224,col,row,col+512,row+512);
                    }else Pose(player,picked?2:0);
                }
            }
        }
    }
}
