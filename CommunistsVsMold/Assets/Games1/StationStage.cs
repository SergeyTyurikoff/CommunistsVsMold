using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const string Ink="12141B", Sun="FFE484";
        static float Unit(float x)=>Math.Max(0,Math.Min(1,x));

        void Stroke(float x,float y,float endX,float endY,float width,string ink)
        {
            float dx=endX-x,dy=endY-y;
            Box(x,y,(float)Math.Sqrt(dx*dx+dy*dy),width,ink);
            marks[marks.Count-1].angle=(float)(Math.Atan2(dy,dx)*180/Math.PI);
        }
        void Burst(float x,float y,float radius,bool flip=false)
        {
            Art("stationfx",x,y+radius,2*radius,6,6,590,588,flip);
        }
        void Shot(SliceGame g)
        {
            float p=1-g.ShotLeft/SliceGame.ShotDuration;
            float x=g.ShotX,y=g.ShotY;
            float end=x+(g.ImpactX-x)*Unit(.37f+p*3.2f);
            float start=x+(end-x)*Unit(p*1.35f-.35f);
            float endY=y+(g.ImpactY-y)*Unit(.37f+p*3.2f);
            float startY=y+(endY-y)*Unit(p*1.35f-.35f);
            bool fan=g.ShotItem=="obrez", pierce=g.ShotItem=="mosin";
            if(fan){
                float sy=(endY-y)*SliceGame.Spread, sx=(end-x)*SliceGame.Spread;
                for(int i=-1;i<=1;i+=2)
                    Stroke(start,startY,end-i*sy,endY+i*sx,3,Gold);
            }
            if(pierce&&g.HitTarget&&g.OnRoad){
                float dx=end-x,dy=endY-y;
                float ratio=880/Math.Max(1,(float)Math.Sqrt(dx*dx+dy*dy));
                Stroke(end,endY,end+dx*ratio,endY+dy*ratio,3,"C9F5FFE0");
            }
            Stroke(start,startY-3,end,endY-3,pierce?10:fan?7:5,pierce?"2D90AC":"DF5717");
            Stroke(start,startY-1,end,endY-1,pierce?5:3,pierce?"F2FDFF":"FFFAC6");
            if(p<.74f)Burst(x,y,58*(1-.72f*p),g.ShotDir<0);
            if(g.HitTarget&&p>.16f)Burst(g.ImpactX,g.ImpactY,26+43*p,g.ShotDir>0);
            for(int j=0;j<5;j++){
                float sx=x+g.ShotDir*(14+110*p+j*8);
                float sy=y+(j-2)*28*p;
                Stroke(sx,sy,sx+g.ShotDir*14,sy+(j-2)*2,3,Sun);
            }
        }

        void Guard(float x)=>Cell(5,0,x,608,231,false);
        void Carriage(float x)=>Art("stationcast",x,615,490,658,627,1215,1250);
        void Tycoon(float x,bool angry,float size=321,float floor=610)
        {
            if(angry)Art("stationcast",x-size*.17f,floor,size,520,0,1254,625);
            else Art("stationcast",x,floor,size,74,0,493,626);
        }
        void Station(SliceGame g)
        {
            Box(105,20,317,44,Black,"IV   /   МОСКОВСКИЙ ВОКЗАЛ",17);
            if(g.Arena){Battle(g);return;}
            int n=g.Beat;
            float p=Unit(g.Time/g.BeatDuration);
            switch(g.Id){
                case "04.01":
                    Player(g);
                    Box(636,107,542,233,Black);
                    Box(648,119,518,45,Red,"МОСКВА     →     ПЕТЕРБУРГ",22);
                    for(int i=0;i<3;i++){
                        Box(655,169+i*52,260,48,null,new[]{"08:15    СКОРЫЙ","09:40    ПОЧТОВЫЙ","10:30    ЭКСПРЕСС"}[i],18);
                        if(n>0||p>.13f+i*.29f)Box(942,175+i*52,206,35,Red,"ОТМЕНЁН",18);
                    }
                    if(n>0){
                        Box(304,452,259,92,Cream);
                        Box(310,456,244,36,null,"ВЫРЕЗКА ИЗ ГАЗЕТЫ",15,Black);
                        Box(309,489,248,44,null,"ПЕТЕРБУРГ   →",20,Red);
                        Box(835,388,342,58,"174848","ПУТЬ  4    /    ТОВАРНЫЙ",20);
                    }break;
                case "04.02":
                    Player(g);Guard(971);
                    Art("landmarks",768,607,161,590,147,945,477);
                    for(int i=0;i<3;i++)Art("fungus",726+42*i,458,58,145,648,483,1242);
                    if(n==0){
                        for(int i=0;i<14*p;i++)Box(759+8*(float)Math.Sin(i*.55f),407-i*5,7,9,Lime);
                        Talk("ПУТЬ 4","На цистернах и ящиках одна и та же чёрная капля.");
                    }else{
                        Box(749,390,58,28,Red,"ПЛОМБА",11);
                        Talk("КАРАУЛ","Груз принят. Претензий нет.");
                    }break;
                case "04.03":
                    Box(531,238,358,213,Cream);
                    Box(542,249,336,191,Red);
                    Box(548,257,324,170,null,"ЛЕНИН ПРОДАЛ НАС\nАМЕРИКАНЦАМ",26);
                    Guard(962);Pose(395+54*p,0);
                    Talk("ЛЕНИН","Заграница нам поможет!");break;
                case "04.04":
                    Carriage(1070);
                    Tycoon(852,false,343+55*Unit(n-1+p));
                    Pose(350,n==1?3:0);
                    if(n==1)Box(423,395,208,69,Cream,"ВЧЕРАШНЯЯ ГАЗЕТА",16,Black);
                    Talk(n==1?"ЛЕНИН":"РОТШИЛЬД",n==0?"Нефть наша. Плесень ваша.":n==1?"А газета?":"А это наш тираж.");break;
                case "04.05":
                    Tycoon(936,false,362);Pose(362,n==0?0:3);
                    float plate=n==0?1490-807*Unit(p*1.75f):683-970*Unit(p*1.75f);
                    if(n==0){
                        Art("stationfx",plate+145,533,121,631,786,1254,1146);
                    }else if(plate>220)Art("stationfx",plate-116,515,95,631,786,1254,1146,true);
                    Art("plate",plate,490,126,width:252);
                    Stroke(830,412,743,375,6,Cream);
                    for(int i=0;i<3;i++)Stroke(747,370+i*5,716,359+i*5,3,Cream);
                    if(n==1)Talk("ЛЕНИН","Кто не работает, тот не ест.");
                    else Talk("ОБЕД","К столу РОТшильда подают горячее.");break;
                case "04.07":
                    Carriage(906);
                    if(n==0){
                        float t=Unit(p*1.7f);
                        Box(876,255+270*t*t,44,20,"226ED1");
                        Box(883,260+270*t*t,25,4,Cream);
                        Pose(598+88*p,0);
                        Talk("НАХОДКА","На ступеньку что-то упало.");
                    }else if(n==1){
                        Pose(689,3);Box(751,436,37,17,"226ED1");
                        Talk("ЛЕНИН","Виагра?.. В карман.");
                    }else{
                        Art("poses",766+285*Unit(2*p),604-146*Unit(p*2-1),211,1050,525,1490,1017);
                        Talk("МОСКВА    →    ПЕТЕРБУРГ","Дверь захлопнулась. Поезд тронулся!");
                    }break;
            }
            Box(28,647,557,48,null,"ПУТЬ  4      /      МОСКВА  —  ПЕТЕРБУРГ",18,Gold);
            Button(956,285,"Авто    /    Enter — дальше","next");
        }

        void OilArc(float x,float height,float p,bool paired,bool flip=false)
        {
            float span=paired?SliceGame.PairedOilRadius:SliceGame.SingleOilRadius+1;
            Box(x-span,613-height,2*span,8,paired?Ink:Red);
            for(int i=0;i<6;i++){
                float cut=x-span+9+i*(2*span-4)/6;
                Stroke(cut,609-height,cut+10,596-height,paired?3:5,Gold);
            }
            for(int i=0;i<5;i++){
                float t=Unit(p-.046f*i);
                float a=841+(x-841)*t,b=368+(233-height)*t-540*t*(1-t);
                Art("stationfx",a,b+15,(61-i*9)*(paired?.8f:1),786,6,1100,588,flip);
            }
        }

        void OilWave(SliceGame g)
        {
            const float floor=614, width=2*SliceGame.WaveHalfWidth;
            if(g.WaveWarning>0){
                float progress=1-g.WaveWarning/SliceGame.WaveWindup;
                Box(SliceGame.WaveEnd,floor,SliceGame.WaveStart-SliceGame.WaveEnd,5,Ink);
                for(float x=SliceGame.WaveStart-14;x>SliceGame.WaveEnd+22;x-=48){
                    Stroke(x,floor-22,x-18,floor-11,4,Gold);
                    Stroke(x-18,floor-11,x,floor,4,Gold);
                }
                float cut=(SliceGame.WaveStart-SliceGame.WaveEnd)*progress;
                Box(SliceGame.WaveStart-cut,floor+2,cut,3,Red);
            }
            if(g.WaveX<=0)return;
            float left=g.WaveX-SliceGame.WaveHalfWidth, top=floor-SliceGame.WaveHeight;
            Cutout(left,top,width,SliceGame.WaveHeight,Ink,
                0,42, 12,24, 27,11, 48,0, 68,16, 76,42);
            for(int i=0;i<4;i++)
                Stroke(left+9+i*12,floor-3,left+28+i*10,top+18+i*4,3,Gold);
            Box(left,floor,width,5,Red);
        }

        void Battle(SliceGame g)
        {
            Carriage(1065);
            foreach(var roof in g.ActiveCanopies)DrawCanopy(g,roof);
            for(int i=0;i<g.SlickTime.Length;i++){
                if(g.SlickTime[i]<=0)continue;
                float x=g.SlickX[i],r=Unit(g.SlickTime[i]*2);
                float size=64*r*g.SlickRadius[i]/SliceGame.SingleOilRadius;
                Art("stationfx",x,620-g.SlickHeight[i],size,4,858,603,1093,(i&1)!=0);
            }
            Cell(4,g.BossPose,SliceGame.BossX+(g.HitTarget?g.ShotLeft*62:0),610,342,false);
            if(g.OilFlight>0){
                float windup=g.PairedOil?SliceGame.PairedOilWindup:SliceGame.SingleOilWindup;
                float p=Unit(1-g.OilFlight/windup);
                OilArc(g.WarningX,g.WarningHeight,p,g.PairedOil);
                if(g.PairedOil)OilArc(g.SecondOilX,0,p,true,true);
            }
            OilWave(g);
            if(g.Hurt>0)Box(0,0,1280,622,"CB25102B");
            if(g.Mushroom)Fungus(g);else Player(g);
            Box(422,20,498,44,Ink);
            Box(422,20,245,44,null,"РОТШИЛЬД     "+g.Boss+" / "+SliceGame.MaxBoss,20,Sun);
            Box(667,28,2,28,Red);
            string phase=g.BossPhase switch {
                1=>"I   /   НЕФТЯНЫЕ ЗАЛПЫ",
                2=>"II   /   ДВОЙНОЙ РАЗЛИВ",
                _=>"III   /   НЕФТЯНОЙ ВАЛ"
            };
            Box(670,20,250,44,null,phase,17,Gold);
            Box(423,64,496,9,Black);
            Box(423,64,496f*g.Boss/SliceGame.MaxBoss,9,Red);
            if(g.Lost)Talk("ПЕРРОН ЗАЛИТ НЕФТЬЮ","R    /    Повторить бой");
            else if(g.Shield)Talk("ПОСЛЕДНЯЯ СТУПЕНЬКА",g.Mushroom?"D    /    Вперёд, на РОТшильда!":
                g.Charge>=1?"T    /    Турбо расходует жизнь. Бегите вправо!":"Перепрыгивайте вал, пока восстанавливается турбо.");
        }
    }
}
