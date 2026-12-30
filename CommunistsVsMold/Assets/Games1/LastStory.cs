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
                case SliceFlow.Shawarma:
                    Pose(276,0);
                    FeastPose(0,880,612,SliceGame.ShawarmaHeight);
                    Art("plate",1084,621,87,width:222);
                    break;
                case SliceFlow.ShawarmaMeal:
                    float approach=g.Beat==0?Unit(t/.55f):1;
                    float f=g.Beat==0?Unit((t-.57f)/.26f):1;
                    Pose(288+235*approach,3);
                    Art("plate",743,624,103,width:331);
                    if(f<1){
                        FeastPose(5,745-201*f,577-170*f,278*(1-f));
                    }
                    if(g.Beat==0&&t>.68f){
                        float bite=Unit((t-.68f)/.56f);
                        if(bite<1)for(int j=0;j<12;j++){
                            float dx=(j-5.5f)*26,px=544+dx*bite;
                            float py=367-(130+21*(j%4))*bite+320*bite*bite;
                            Stroke(px,py,px+dx*.045f,py+5,5-j%3,j%3==0?Red:Gold);
                        }
                        if(t>1.05f){
                            bool timed=g.ShawarmaBattleTime>0;
                            // Leave the right-hand album frame (x=1098) intact.
                            const int receipt=752;
                            Box(receipt,195,330,timed?96:62,Black);
                            Box(receipt+5,200,320,timed?86:52,Cream);
                            Box(receipt+11,204,308,46,Red,"СЪЕДЕНО",28,Cream);
                            if(timed){
                                string duration=g.ShawarmaBattleTime.ToString("0.00",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
                                Box(receipt+11,251,308,32,null,"ВРЕМЯ БОЯ    "+duration+" С",17,Black);
                            }
                        }
                    }
                    if(g.Beat==0&&f>=1){Head(743,540);speech="Спасибо.";}
                    if(g.Beat==1){
                        Art("shaurmator",738,550,142,0,200,1536,850,width:335);
                        speech="А вот это я оставлю на потом.";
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
            float floor=612+(stopX.HasValue?stopLift:0);
            float actorScale=stopX.HasValue?SliceGame.StreetScale:1f;
            if(g.Id=="12.07"&&g.Beat==1){
                float f=Unit(t/1.35f);
                f=f*(.58f+.42f*f);
                float start=stopX??244,opposite=stopX.HasValue?start+410:1036;
                float hero=start+(640-42-start)*f,other=opposite+(640+42-opposite)*f;
                for(int sign=-1;sign<=1;sign+=2){
                    float cx=sign<0?hero:other;
                    ContactShadow(cx,128*actorScale,floor);
                    for(int i=0;i<5;i++){
                        float trail=(t*2.7f+i*.2f)%1;
                        Stroke(cx+sign*(58+trail*106),floor-14-i*5,cx+sign*(93+trail*106),floor-15-i*6,3,i%2==0?Cream:Brass);
                    }
                }
                int heroStart=marks.Count;
                MoldStride(hero,floor,false,(int)(t*11)%8);
                ScaleArt(heroStart,hero,floor,actorScale,true);
                int frame=(int)(t*10)%6,u=frame%3*512,v=frame/3*512;
                Art("run",other,floor,237*actorScale,u,v,u+512,v+512,true);
                return;
            }
            MoldAt(stopX??267,floor,stopX.HasValue?238*actorScale:241);
            if(!g.TwinScene){
                Head(277,371);
                if(g.Id=="12.02")Talk("ЛЕНИН","Это што, что-то про жрачку?");
                return;
            }
            if(g.Id=="12.07"){
                float f=Unit((t-.97f)/1.44f);
                float other=stopX.HasValue?stopX.Value+410:955;
                Art("poses",other,floor+1-f,(124+100*f)*actorScale,44,15,432,499,true,(182-f)*actorScale);
                if(t>2.38f){Head(other-15,floor-224*actorScale);Talk("ЛЕНИН","Ты не можешь победить меня.");}
                return;
            }
            Pose(998,0,true);
            if(g.Id=="12.04"){
                float y=392+9*(float)Math.Sin(t*3);
                Stroke(984,y+43,994,y+65,8,"7A271A");
                // Echo the optional doses on the other man's side of the quarry.
                for(int i=0;i<System.Math.Min(5,g.GreenDoses);i++){
                    float a=Unit((t-.18f*i)/1.6f);
                    if(a>0&&a<1)Blot(987-138*a,454-64*a+11*(float)Math.Sin(i+a*6),5*(1-a),Lime);
                }
            }
            if(g.Id=="12.05"){
                bool left=g.Beat%2==0;
                string line=MirrorLines[g.Beat];
                var rows=new System.Collections.Generic.List<string>();
                string text="";
                foreach(string word in line.Split(' ')){
                    if(text.Length>0&&text.Length+word.Length+1>47){rows.Add(text);text="";}
                    text+=text.Length==0?word:" "+word;
                }
                if(text.Length>0)rows.Add(text);
                const float width=800,top=113;
                float x=left?66:414,height=28+34*rows.Count;
                Box(x,top,width,height,"151312EF");
                Box(left?x:x+width-7,top,7,height,left?Lime:Red);
                marks[marks.Count-1].spokenText=line;
                for(int row=0;row<rows.Count;row++)
                    Box(x+16,top+13+34*row,width-32,34,null,rows[row],24);
                float point=left?271:988;
                Cutout(point-20,top+height,40,45,"151312EF",0,0,40,0,20,45);
            }
            if(g.Id=="12.06"){
                Box(343,637,594,52,"181714DD","A / D    Сблизиться       ЛКМ / F    Удар",20);
            }
        }
    }
}
