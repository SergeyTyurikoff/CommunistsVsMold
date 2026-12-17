using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void LastStory(SliceGame g){
            if(g.Chapter==9)PalaceStory(g);
            else if(g.Chapter==10)MineStory(g);
            else if(g.Chapter==11)RaceStory(g);
            else MirrorStory(g);
        }
        void PalaceStory(SliceGame g){
            float t=g.Time;
            switch(g.Id){
                case "09.01":
                    Pose(202,0);
                    for(int i=0;i<5;i++){
                        if(t<i*.57f)break;
                        NorthActor(0,464+i*156,607-135*Math.Abs((float)Math.Sin((t-i*.57f)*4)),106);
                    }
                    break;
                case "09.02":
                    Pose(266,0);
                    NorthActor(2,929,612,345);
                    if(g.Beat==0)StoryLine("09.02",0);
                    else StoryLine("09.02",1);
                    break;
                case "09.03":
                    Pose(253,0);
                    for(int i=0;i<4;i++)NorthActor(i%2,653+151*i,610,i%2==0?94:202);
                    break;
                case "09.04":
                    Pose(276,0);
                    Box(278,452,21,18,Red);
                    Box(806,123,338,411,Black);
                    Box(813,130,324,397,"F9E8BF");
                    Box(819,142,312,80,null,"ИСКРИЯ",55,"862E1C");
                    Art("iskria",975,518,303,width:303);
                    // The lacquered seal breaks into rays on the first guitar accent.
                    float reveal=Unit((t-.53f)/.5f);
                    if(reveal>0){
                        for(int j=0;j<20;j++){
                            double a=j*Math.PI/10+.065*Math.Sin(4*t);
                            float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
                            float r=137+reveal*(j%2==0?83:57)+7*(float)Math.Sin(7*t+j);
                            Stroke(757+dx*139,416+dy*139,757+dx*r,416+dy*r,6,j%2==0?Gold:Cream);
                        }
                    }
                    float enter=Unit(t/1.12f);
                    float bob=54*(1-enter)+18*(float)Math.Sin(enter*Math.PI);
                    ContactShadow(757,166*enter);
                    Art("shawarma",757+240*(1-enter)*(1-enter),593-bob,322,width:352);
                    if(t>1.12f&&t<1.43f){
                        float pulse=(t-1.12f)/.31f;
                        for(int side=-1;side<=1;side+=2)
                            Stroke(757+side*(135+pulse*100),561,757+side*(161+pulse*119),539,5,Gold);
                    }
                    Art("plate",737,620,148,width:296);
                    Box(370,46,540,65,Black);Box(380,49,520,36,null,"БОЛЬШАЯ ШАУРМА",22,Gold);
                    Box(380,88,520*Unit(t/2.1f),15,Red);
                    if(t>1.12f){
                        float stamp=Unit((t-1.12f)/.22f);
                        Box(493,103,294,34,Black);
                        Box(496,106,288,28,Gold,"БОСС   /   ВТОРАЯ ПОДАЧА",17,Black);
                        if(stamp<1)Box(496+288*stamp,106,288*(1-stamp),28,Red);
                    }
                    if(t>4.22f){Head(300,373);Talk("ЛЕНИН","О, красный соус!");}
                    break;
                case "09.05":
                    float f=g.Beat==0?Unit(t/.74f):1;
                    Pose(288+235*f,3);
                    if(f<1){
                        Art("shawarma",745-157*f,586-124*f,322*(1-f),width:352*(1-f));
                        Box(370,52,540,35,Black);Box(380,60,520,19,Red);
                    }
                    Art("plate",743,620,148,width:296);
                    if(g.Beat==0&&t>.68f){
                        float bite=Unit((t-.68f)/.56f);
                        if(bite<1)for(int j=0;j<12;j++){
                            float dx=(j-5.5f)*26,px=586+dx*bite;
                            float py=367-(130+21*(j%4))*bite+320*bite*bite;
                            Stroke(px,py,px+dx*.045f,py+5,5-j%3,j%3==0?Red:Gold);
                        }
                        float paid=Unit((t-.68f)/.13f);
                        Box(370,52,540,35,Black);
                        Box(380,60,520*(1-paid),19,Red);
                        if(t>1.05f){
                            Box(809,195,330,96,Black);
                            Box(814,200,320,86,Cream);
                            Box(820,204,308,46,Red,"СЪЕДЕНО",28,Cream);
                            Box(820,251,308,32,null,"ВРЕМЯ БОЯ    0,00 С",17,Black);
                        }
                    }
                    if(g.Beat==0&&f>=1){Head(743,491);Talk("ЛЕНИН","Спасибо.");}
                    if(g.Beat==1){
                        float scale=.4f+.6f*Unit(t/.82f);
                        Box(274-224*scale,154,448*scale,109,Cream);
                        if(scale>=1){
                            MinePlate(50,152,435,126,"D4B779");
                            Box(66,165,403,54,null,"Жильё в двух шагах от метро.",24,Black);
                            Box(64,214,407,52,null,"Мурино",38,Red);
                        }
                    }
                    break;
            }
        }
        void RaceStory(SliceGame g){
            float t=g.Time;
            if(g.Id=="11.07"){
                float cart=stopX??270;
                float walk=g.Beat==0?0:Unit((t+3.25f*(g.Beat-1))/5);
                Art("caravan",stopX??278,612,155,1,683,626,1248);
                float travel=961*walk;
                int rear=RaceFrame(travel,0,false),front=RaceFrame(travel,1,false);
                if(g.Beat==0){
                    var backHand=RacerHand(rear,506,611);
                    var frontHand=RacerHand(front,667,611);
                    Stroke(backHand.x,backHand.y,frontHand.x,frontHand.y,5,Cream);
                }
                Racer(0,rear,506+travel,611);
                Racer(1,front,667+travel,611);
                if(g.Beat==0){
                    MoldAt(cart,544,216);
                }else if(g.Beat==1){
                    MoldAt(cart,544,216);
                    Stroke(cart+12,421,375,340,6,Black);
                    Stroke(375,340,486,453,4,Black);
                }else MoldStride(410+156*t,611,false,(int)(t*8)%8);
                return;
            }
            float x=stopX??(g.Id=="11.01"?146:244);
            Chariot(x,612,false,t*9,t*279,true,g.Id=="11.03");
            Head(x-12,341);
            switch(g.Id){
                case "11.01":
                    for(int i=0;i<7;i++)Stroke(679+86*i,604,731+86*i,597,5,"6F421F");
                    break;
                case "11.02":Talk("ЛЕНИН","Бегите, вы свободны! Вперёд, в светлое будущее!");break;
                case "11.03":
                    if(t%.9f<.53f)Box(498,322,135,58,Black,"+ 25 %",29,Lime);
                    break;
                case "11.04":
                    float pole=1013-t*288;Stroke(pole,168,pole,608,11,Black);
                    Box(pole-26,130,52,62,Gold);
                    Head(t>2.11f&&t<2.96f?x-12:x+199,331);Talk("ЛЕНИН","Ещё!");break;
                case "11.05":
                    Chariot(1102-285*Unit(t),579,true,t*8,-285*Unit(t),false);
                    Box(522,190,224,255,Black);Box(531,199,206,237,Gold);
                    Art("hudfaces",634,391,178,889,3,1770,884);
                    Box(533,394,202,36,Red,"ХОЗЯИН",23);
                    break;
                case "11.06":
                    Chariot(904,578,true,t*9,0,false);
                    if(g.Beat==0)StoryLine("11.06",0);
                    else if(t<2.05f)StoryLine("11.06",1);
                    else StoryLine("11.06",2);
                    break;
            }
        }
        static readonly string[] MirrorLines={
            "Кто ты? Что ты?",
            "Я — Ленин.",
            "Ты что-то перепутал. Я — настоящий Ленин, мазафака.",
            "А ты уверен, что настоящий? Ты продукт капиталистической пропаганды, симулякр — копия без оригинала. Ты превратил людей в рабов, сам стал буржуа.",
            "А ты думаешь, ты настоящий? Ты продукт коммунистической пропаганды, спаситель человечества, идеал без минусов.",
            "Но если нас не существует, то где настоящий Ленин?",
            "В любом случае останется только один."
        };
        void MirrorStory(SliceGame g){
            float t=g.Time;
            if(g.Id=="12.07"&&g.Beat==1){
                float f=Unit(t/1.35f);
                f=f*(.58f+.42f*f);
                float start=stopX??244,opposite=stopX.HasValue?start+410:1036;
                float hero=start+(640-42-start)*f,other=opposite+(640+42-opposite)*f;
                for(int sign=-1;sign<=1;sign+=2){
                    float cx=sign<0?hero:other;
                    ContactShadow(cx,128);
                    for(int i=0;i<5;i++){
                        float trail=(t*2.7f+i*.2f)%1;
                        Stroke(cx+sign*(58+trail*106),598-i*5,cx+sign*(93+trail*106),597-i*6,3,i%2==0?Cream:Brass);
                    }
                }
                MoldStride(hero,612,false,(int)(t*11)%8);
                int frame=(int)(t*10)%6,u=frame%3*512,v=frame/3*512;
                Art("run",other,612,237,u,v,u+512,v+512,true);
                return;
            }
            MoldAt(stopX??267,612,stopX.HasValue?238:241);
            if(!g.TwinScene){
                Head(277,371);
                if(g.Id=="12.02")Talk("ЛЕНИН","Это што, что-то про жрачку?");
                return;
            }
            if(g.Id=="12.07"){
                float f=Unit((t-.97f)/1.44f);
                float other=stopX.HasValue?stopX.Value+410:955;
                Art("poses",other,613-f,124+100*f,44,15,432,499,true,182-f);
                if(t>2.38f){Head(other-15,380);Talk("ЛЕНИН","Ты не можешь победить меня.");}
                return;
            }
            Pose(998,0,true);
            if(g.Id=="12.04"){
                float y=392+9*(float)Math.Sin(t*3);
                Stroke(984,y+43,994,y+65,8,"7A271A");
            }
            if(g.Id=="12.05"){
                bool left=g.Beat%2==0;
                Box(115,106,1050,158,"151312EF");
                Box(left?115:1157,106,8,158,left?Lime:Red);
                string line=MirrorLines[g.Beat];
                marks[marks.Count-1].spokenText=line;
                int words=0,row=0,start=0;
                foreach(string word in line.Split(' ')){
                    if(words+word.Length>65){
                        Box(136,128+37*row,1008,37,null,line.Substring(start,words-1),25);
                        start+=words;words=0;row++;
                    }
                    words+=word.Length+1;
                }
                Box(136,128+37*row,1008,37,null,line.Substring(start),25);
                float point=left?271:988;
                Cutout(point-20,264,40,47,"151312EF",0,0,40,0,20,47);
            }
            if(g.Id=="12.06"){
                Box(343,637,594,52,"181714DD","A / D    Сблизиться       ЛКМ / F    Удар",20);
            }
        }
    }
}
