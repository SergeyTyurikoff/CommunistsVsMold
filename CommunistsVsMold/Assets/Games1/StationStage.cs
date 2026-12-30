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
            if(g.OnRoad&&(g.Flow.Selected!=g.ShotItem||g.Facing!=g.ShotDir||muzzle==null))return;
            var (x,y)=muzzle!=null?Socket(muzzle,tipU,tipV):(g.ShotX,g.ShotY);
            if(g.Id=="01.11"&&stopX.HasValue)x+=LockedX(400)-400;
            float end=x+(g.ImpactX-x)*Unit(.37f+p*3.2f);
            float endY=y+(g.ImpactY-y)*Unit(.37f+p*3.2f);
            bool fan=g.ShotItem=="obrez", pierce=g.ShotItem=="mosin";
            bool belt=g.ShotItem=="maxim";
            float dx=end-x,dy=endY-y;
            float distance=Math.Max(1,(float)Math.Sqrt(dx*dx+dy*dy));
            float ux=dx/distance,uy=dy/distance;
            float tail=Math.Min(distance,(pierce?222:fan?63:belt?91:110)*(1-p));
            if(!g.LightEffects&&p<.51f&&distance>25&&g.OnRoad){
                float heat=1-p/.51f;
                string ink=pierce?"B1E3F695":fan?"F6964591":belt?"FFCF6665":"FFF6C37E";
                Stroke(x+ux*7,y+uy*7,x+ux*23,y+uy*23,(fan?17:belt?10:7)*heat,ink);
            }
            if(p<.71f){
                // Short, broken brass tracers. The shot and the spread share a muzzle and direction.
                for(int i=fan?-1:0;i<=(fan?1:0);i++){
                    float a=ux-i*uy*SliceGame.Spread,b=uy+i*ux*SliceGame.Spread;
                    float tx=x+a*distance,ty=y+b*distance;
                    Stroke(tx-tail*a,ty-tail*b,tx,ty,pierce?4:2,"FFE3A5D4");
                    Stroke(tx-tail*.32f*a,ty-tail*.32f*b,tx,ty,2,"FFFAD8");
                }
            }
            if(g.TwinScene&&g.OnRoad){
                // Local flash at the muzzle, narrow contact strokes on the opponent.
                if(p<.31f){
                    float flare=(fan?33:pierce?29:belt?24:19)*(1-p);
                    for(int i=-1;i<=1;i++){
                        float spread=i*.42f;
                        Stroke(x,y,x+flare*(ux-uy*spread),y+flare*(uy+ux*spread),
                            i==0?4:2,i==0?Cream:Gold);
                    }
                }
                if(g.HitTarget&&p>.10f&&p<.76f){
                    float fade=Unit((.76f-p)/.66f);
                    for(int i=-2;i<=2;i++){
                        float k=i*.27f;
                        float xx=g.ImpactX+i*3*uy,yy=g.ImpactY-i*3*ux;
                        float reach=(21-Math.Abs(i)*3)*fade;
                        Stroke(xx,yy,xx-reach*(ux+uy*k),yy-reach*(uy-ux*k),
                            1+2*fade,i%2==0?Cream:"C16D44B7");
                    }
                }
            }else{
                if(p<.45f){
                    float heat=1-p/.45f;
                    float length=(fan?46:pierce?58:belt?34:26)*(g.ArmedMold?1.18f:1)*heat;
                    float width=(fan?16:pierce?6:belt?9:7)*heat;
                    // Project the flare along the shot. Leave the gun hand visible.
                    Burst(x+ux*length*.38f,y+uy*length*.38f,(fan?37:pierce?35:30)*(.85f+.15f*heat),g.ShotDir<0);
                    Stroke(x,y,x+ux*length,y+uy*length,width,fan?"FF781CDE":"FFAD30CD");
                    Stroke(x,y,x+ux*length*.77f,y+uy*length*.77f,Math.Max(1,width*.46f),Cream);
                    for(int i=-1;i<=1;i+=2){
                        float spread=fan?.52f:belt?.34f:.19f;
                        Stroke(x,y,x+length*.58f*(ux+i*spread*uy),y+length*.58f*(uy-i*spread*ux),
                            Math.Max(1,width*.3f),g.ArmedMold?Lime:Gold);
                    }
                }
                if(pierce&&p<.72f){
                    float fade=Unit(1-p/.72f);
                    for(int i=1;i<=3;i++){
                        float spark=Math.Min(distance,38+i*16+115*p);
                        float side=(i%2==0?1:-1)*10*p;
                        float xx=x+ux*spark-uy*side,yy=y+uy*spark+ux*side;
                        Stroke(xx,yy,xx+9*ux*fade,yy+9*uy*fade,1.8f,"FFE4A9D0");
                    }
                }
                if(g.HitTarget&&p>.16f&&p<.76f)Burst(g.ImpactX,g.ImpactY,(fan?41:26)*(1.3f-p),g.ShotDir>0);
            }
            if(belt||g.ShotItem=="pistol"||pierce){
                float bx=x-ux*49-g.ShotDir*p*67,by=y-uy*49-42*p+91*p*p;
                Stroke(bx,by,bx+8*(float)Math.Cos(p*10),by+8*(float)Math.Sin(p*10),4,"F5BE53");
            }
            if(p>.12f&&p<1f){
                float fade=Unit((1-p)/.72f);
                float reach=14+53*p;
                float smoke=fan?35:pierce?25:belt?20:17;
                InkEffect(3,x+ux*reach,y+uy*reach+7-p*21,
                    smoke*(.65f+p),smoke*(.48f+p),fade*.50f,g.ShotDir<0);
            }
        }

        static bool StationPickup(SliceGame game)=>game.Id=="04.07"&&game.Beat==0&&!game.OnRoad&&!game.Arena;

        void FoundItem(float x,float y)
        {
            Box(x-8,y-7,60,37,Sun);
            Box(x-5,y-4,54,31,Ink);
            Box(x,y,44,21,"226ED1");
            Box(x+5,y+5,31,4,Cream);
            Box(x+5,y+12,21,3,Cream);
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
                    Art("dinner326",plate,484,88,width:273);
                    Stroke(830,412,743,375,6,Cream);
                    for(int i=0;i<3;i++)Stroke(747,370+i*5,716,359+i*5,3,Cream);
                    if(n==1)Talk("ЛЕНИН","Кто не работает, тот не ест.");
                    else Talk("ОБЕД","К столу РОТшильда подают горячее.");break;
                case "04.07":
                    Carriage(906);
                    if(n==0){
                        float t=Unit(p*1.7f);
                        FoundItem(876,255+270*t*t);
                        Pose(598+88*p,0);
                        Talk("НАХОДКА","На ступеньку что-то упало.");
                    }else if(n==1){
                        Pose(689,3);FoundItem(751,436);
                        Talk("ЛЕНИН","Виагра?.. В карман.");
                    }else{
                        Art("poses",766+285*Unit(2*p),604-146*Unit(p*2-1),211,1050,525,1490,1017);
                        Talk("МОСКВА    →    ПЕТЕРБУРГ","Дверь захлопнулась. Поезд тронулся!");
                    }break;
            }
            Box(28,647,557,48,null,"ПУТЬ  4      /      МОСКВА  —  ПЕТЕРБУРГ",18,Gold);
        }

        const string HazardGold="FFD45E", HazardRed="E45A30";

        void TiltPrint(float angle,float pivotX,float pivotY)
        {
            var mark=marks[marks.Count-1];
            float a=angle*(float)Math.PI/180;
            float sin=(float)Math.Sin(a),cos=(float)Math.Cos(a);
            float x=mark.w*pivotX,y=mark.h*pivotY;
            mark.x+=x*(1-cos)+y*sin;
            mark.y+=y*(1-cos)-x*sin;
            mark.angle=angle;
        }

        void DangerLane(float left,float right,float floor,int direction,float progress,bool live)
        {
            left=Math.Max(0,left);
            right=Math.Min(1280,right);
            if(right<=left)return;
            float width=right-left;
            Box(left,floor-7,width,16,Ink);
            Box(left,floor-5,width,3,live?HazardGold:HazardRed);
            float fill=width*Unit(progress);
            Box(direction<0?right-fill:left,floor+3,fill,3,HazardGold);
            float tail=direction>0?0:22,tip=22-tail;
            int count=Math.Min(9,(int)(width/44)+1);
            for(int i=0;i<count;i++){
                float x=left+(i+.5f)*width/count-11;
                if(x<left||x+22>right)continue;
                Cutout(x,floor-24,22,17,live?Sun:HazardGold,
                    tail,0, tail+direction*7,0, tip,8, tail+direction*7,17, tail,17, tail+direction*13,8);
            }
        }

        void PhaseTicks(float left,float top,float width,float height)
        {
            for(int i=1;i<3;i++){
                float x=left+width*i/3;
                Box(x-2,top,4,height,Ink);
                Box(x-1,top,2,height,Sun);
            }
        }

        static float OilArcY(float height,float p)=>471+(130-height)*p-590*p*(1-p);

        void OilArc(float source,float x,float height,float p,bool paired,bool flip=false)
        {
            float span=paired?SliceGame.PairedOilRadius:SliceGame.SingleOilRadius;
            float floor=614-height;
            Box(x-span,floor-7,2*span,14,Ink);
            Box(x-span,floor-4,2*span,4,HazardRed);
            Box(x-span,floor+2,2*span*p,3,HazardGold);
            Box(x-span,floor-17,4,17,Sun);
            Box(x+span-4,floor-17,4,17,Sun);
            for(int i=0;i<8;i++){
                float a=i/8f,b=a+.081f;
                float ax=source+(x-source)*a,bx=source+(x-source)*b;
                float ay=OilArcY(height,a),by=OilArcY(height,b);
                Stroke(ax,ay,bx,by,7,Ink);
                Stroke(ax,ay,bx,by,3,b<p?HazardGold:Sun);
            }
            for(int i=2;i>=0;i--){
                float t=Unit(p-.07f*i);
                float y=OilArcY(height,t);
                Art("stationfx",source+(x-source)*t,y+15,(61-i*12)*(paired?.84f:1),786,6,1100,588,flip);
                TiltPrint((float)(Math.Atan2(233-height-540*(1-2*t),Math.Abs(x-source))*180/Math.PI)*.23f,
                    .5f,.5f);
            }
        }

        void OilWave(SliceGame g)
        {
            const float floor=614, width=2*SliceGame.WaveHalfWidth, height=SliceGame.WaveHeight;
            if(g.WaveWarning>0){
                float p=Unit(1-g.WaveWarning/SliceGame.WaveWindup);
                DangerLane(SliceGame.WaveEnd-SliceGame.WaveHalfWidth,SliceGame.WaveStart+SliceGame.WaveHalfWidth,
                    floor,-1,p,false);
                float x=SliceGame.WaveStart-SliceGame.WaveHalfWidth;
                float lift=Math.Max(1,height*p);
                Cutout(x,floor-lift,width,lift,"5F3024",
                    0,lift, 15,lift*.42f, 35,0, 57,lift*.24f, width,lift);
                Stroke(x+15,floor-lift*.58f,x+35,floor-lift,4,Sun);
            }
            if(g.WaveX<=0)return;
            float left=g.WaveX-SliceGame.WaveHalfWidth,top=floor-height;
            float surge=4*(float)Math.Sin(g.WaveX*.078f);
            Cutout(left,top,width,height,Ink,
                0,height, 10,20, 26+surge,5, 42+surge,0, 62,14, width,height);
            Cutout(left,top,width,height,"753A28",
                4,height, 21,23, 40+surge,12, 57,21, 70,height);
            Stroke(left+10,top+20,left+26+surge,top+5,4,HazardGold);
            Stroke(left+26+surge,top+5,left+42+surge,top,3,Sun);
            for(int i=0;i<4;i++){
                float x=left+12+i*13;
                Stroke(x,floor-4,x+11+surge,top+19+i*4,2,i%2==0?HazardRed:Gold);
            }
            Box(left,floor,width,5,HazardGold);
        }

        void Rothschild(SliceGame g)
        {
            float x=g.StationBossX;
            float breath=(float)Math.Sin(g.TrainOffset*.085f);
            float windup=g.PairedOil?SliceGame.PairedOilWindup:SliceGame.SingleOilWindup;
            float cast=g.OilFlight>0?Unit(1-g.OilFlight/windup):0;
            float throwWeight=g.OilFlight>0?(float)Math.Sin(Math.PI*cast):0;
            float brace=g.WaveWarning>0?Unit(1-g.WaveWarning/SliceGame.WaveWindup):0;
            if(g.WaveX>0)brace=Unit(1-(SliceGame.WaveStart-g.WaveX)/180);
            float shot=Unit(g.ShotLeft/SliceGame.ShotDuration);
            float hit=g.HitTarget?shot:0;
            float spring=hit*hit*(float)Math.Cos((1-hit)*10);
            var strike=g.StationStrike;
            float load=strike.Lead>0?PrintFightEase(1-strike.Lead/BossStrike.Windup):0;
            float lunge=strike.Recover/BossStrike.Recovery;
            float foot=610-2*breath+4*brace;
            float body=x+22*spring-9*throwWeight+14*load-21*lunge;
            Cell(4,g.BossPose,body,foot,189-6*brace-8*load,false);
            TiltPrint(5*spring-4*throwWeight+3*brace+.6f*breath+12*load-15*lunge,.5f,1);
            CloseStrikeLimb(strike,0,body-18,foot-105,614,false,"976044");
            if(hit>0){
                float p=1-hit;
                for(int i=0;i<5;i++){
                    float dx=g.ShotDir*(8+i*5),dy=(i-2)*9;
                    float sx=g.ImpactX+dx*p,sy=g.ImpactY+dy*p+20*p*p;
                    Stroke(sx,sy,sx+dx*.5f,sy+dy*.48f,1+2*hit,i%2==0?Sun:HazardRed);
                }
            }
            if(!g.Shield)return;
            float guard=x-70-5*brace,top=415+6*brace;
            Cutout(guard,top,33,185,"251B21",
                0,24, 21,0, 33,18, 30,152, 15,185, 0,151);
            Stroke(guard+3,top+26,guard+21,top+4,4,HazardGold);
            Stroke(guard+3,top+26,guard+3,top+150,4,HazardGold);
            Stroke(guard+3,top+150,guard+15,top+179,4,HazardGold);
            for(int i=0;i<4;i++)
                Stroke(guard+8,top+54+i*25,guard+24,top+39+i*25,2,i%2==0?Sun:HazardRed);
            if(shot<=0||g.HitTarget||g.ShotX>=guard||g.ImpactX<guard)return;
            float contact=(guard-g.ShotX)/(g.ImpactX-g.ShotX);
            float impactY=g.ShotY+(g.ImpactY-g.ShotY)*contact;
            if(impactY<top+24||impactY>top+151)return;
            float rebound=Unit((1-shot)*3.2f-.63f*contact);
            if(rebound<=0)return;
            for(int i=0;i<4;i++){
                float sx=guard-(12+i*11)*rebound;
                float sy=impactY+(i-2)*18*rebound+24*rebound*rebound;
                Stroke(sx,sy,sx-12,sy+(i-2)*5,1+2*shot,i%2==0?Sun:HazardRed);
            }
        }

        void StationValve(SliceGame g)
        {
            const float x=SliceGame.StationValveX,y=SliceGame.StationValveY;
            const float nozzle=SliceGame.SteamCenter,left=nozzle-SliceGame.SteamRadius;
            string brass=g.ValveCooldown<=0?Sun:"A89773";
            Stroke(x,604,x,y,19,Ink);
            Stroke(x,604,x,y,10,"9A7047");
            Stroke(x,y+47,nozzle,y+47,15,Ink);
            Stroke(x,y+47,nozzle,y+47,7,"9A7047");
            Box(nozzle-20,y+48,40,12,Ink);
            Box(nozzle-16,y+56,32,8,brass);
            Art("props366",x,y+31,62,18,638,606,1247,width:62);
            if(g.StationSteam>0)Anchor(.5f,.5f,x,y,g.StationSteam*145);
            else if(g.ValveCooldown>0)marks[marks.Count-1].artTint="99897B";
            bool venting=g.StationSteam>0;
            for(int i=0;i<11;i++)
                Box(left+i*25,615,17,3,venting?"BEEAE5":g.ValveBaited?Sun:"AF8958");
            if(!venting)return;
            float fade=Unit(g.StationSteam*3);
            for(int i=0;i<9;i++){
                float p=(g.Time*3+i/9f)%1;
                float sx=nozzle+(i-4)*9+(i-4)*22*p,sy=y+63+70*p;
                InkEffect(3,sx,sy,(25+36*p)*fade,16+18*p,.65f*(1-p)*fade,i%2==0);
                Stroke(nozzle+(i-4)*3,y+63,sx,sy,1+2*fade,"DBFFEF87");
            }
        }

        void StationValveHint(SliceGame g)
        {
            string hint=g.StationSteam>0?
                g.Shield?"ПАР ОТКРЫЛ ПУТЬ ДЛЯ ТАРАНА":
                g.SteamIntercepted?"ПАР РАССЕЯЛ НЕФТЬ":"ПАР СМЫВАЕТ НЕФТЬ ПОД ТРУБОЙ":
                g.ValveCooldown>0?"ВЕНТИЛЬ НАБИРАЕТ ДАВЛЕНИЕ":
                g.Shield||g.ValveBaited?"ВЫСТРЕЛИТЕ В ВЕНТИЛЬ":"ПОДСТАВЬТЕ ТРУБУ ПОД ЗАЛП";
            Box(36,119,380,54,Ink);
            Box(36,119,4,54,g.ValveBaited?Sun:"BEEAE5");
            Box(42,121,370,23,null,hint,15,Cream);
            Box(42,145,370,22,null,g.Shield?"ПАР ПЕРЕХВАТИТ ВАЛ":"СТРЕЛЯЙТЕ В КОЛЕСО, УХОДИТЕ ИЗ-ПОД ЗАЛПА",13,Sun);
        }

        void Battle(SliceGame g)
        {
            Spoils(g);
            RailArena(g);
            foreach(var roof in g.ActiveCanopies)DrawCanopy(g,roof);
            worldEnd=marks.Count;
            Carriage(1065);
            StationValve(g);
            for(int i=0;i<g.SlickTime.Length;i++){
                if(g.SlickTime[i]<=0)continue;
                float x=g.SlickX[i],floor=614-g.SlickHeight[i],span=g.SlickRadius[i];
                float size=(.65f+.35f*Unit(g.SlickTime[i]*2))*64*span/SliceGame.SingleOilRadius;
                Art("stationfx",x,floor+6,size,4,858,603,1093,(i&1)!=0);
                Box(x-span,floor,2*span,5,Ink);
                Box(x-span,floor,2*span,2,g.SlickTime[i]<.5f?Gold:HazardGold);
            }
            CloseStrikeLane(g.StationStrike,0,614);
            Rothschild(g);
            if(g.OilFlight>0){
                float windup=g.PairedOil?SliceGame.PairedOilWindup:SliceGame.SingleOilWindup;
                float p=Unit(1-g.OilFlight/windup);
                float source=g.StationBossX-66;
                OilArc(source,g.WarningX,g.WarningHeight,p,g.PairedOil);
                if(g.PairedOil)OilArc(source,g.SecondOilX,0,p,true,true);
            }
            OilWave(g);
            if(g.Hurt>0)Box(0,0,1280,622,"CB25102B");
            if(g.Mushroom)Fungus(g);else Player(g);
            Box(422,20,498,44,Ink);
            Box(422,20,245,44,null,"РОТШИЛЬД     "+g.Boss+" / "+g.StationCapacity,20,Sun);
            Box(667,28,2,28,Red);
            string phase=g.BossPhase switch {
                1=>"I   /   НЕФТЯНЫЕ ЗАЛПЫ",
                2=>"II   /   ДВОЙНОЙ РАЗЛИВ",
                _=>"III   /   НЕФТЯНОЙ ВАЛ"
            };
            Box(670,20,250,44,null,phase,17,Gold);
            Box(423,64,496,9,Black);
            float health=Unit(g.Boss/(float)Math.Max(1,g.StationCapacity));
            Box(423,64,496*health,9,g.BossPhase==3?"A86837":Red);
            if(g.BossPhase==3){
                float shieldWidth=Math.Min(496/3f,496*health);
                Box(423,64,shieldWidth,2,Sun);
                for(float x=429;x+5<423+shieldWidth;x+=15)Stroke(x,71,x+5,66,2,HazardGold);
            }
            PhaseTicks(423,64,496,9);
            if(g.Lost)Talk("ПЕРРОН ЗАЛИТ НЕФТЬЮ","R    /    Повторить бой");
            else StationValveHint(g);
            // The live prompt supplies the current keyboard or controller binding.
            if(!g.Lost&&g.Shield&&!g.Mushroom&&g.Charge<1)
                Box(435,81,472,32,Black,"Перепрыгивайте вал до зарядки Гриба",17,Gold);
        }
    }
}
