using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    // One draw list for OnGUI and offline review. Source rectangles start at the top left.
    public sealed class StageMark
    {
        public string art, paper, ink, text, action;
        public float x,y,w,h;
        public int l,t,r,b,size;
        public bool flip;
    }

    public sealed class SliceStage
    {
        const string Black="211D19", Red="AD3023", Cream="F6E7C4", Gold="E5AC4A";
        readonly List<StageMark> marks=new List<StageMark>();
        public static List<StageMark> Compose(SliceGame game){
            var stage=new SliceStage();stage.Paint(game);return stage.marks;
        }
        void Box(float x,float y,float w,float h,string paper,string text="",int size=22,string ink=Cream,string key=null)
            =>marks.Add(new StageMark{x=x,y=y,w=w,h=h,paper=paper,text=text,size=size,ink=ink,action=key});
        void Art(string art,float cx,float foot,float height,int l=0,int t=0,int r=0,int b=0,bool flip=false,float width=0){
            float w=width>0?width:height*(r-l)/(b-t);
            marks.Add(new StageMark{art=art,l=l,t=t,r=r,b=b,x=cx-w/2,y=foot-height,w=w,h=height,flip=flip});
        }
        void Talk(string who,string line){
            Box(282,105,716,90,Black);
            Box(282,105,8,90,Red);
            Box(295,109,688,28,null,who,17,Gold);
            Box(295,136,688,51,null,line,21);
        }
        void Button(int x,int w,string caption,string key,string color=Red)
            =>Box(x,646,w,52,color,caption,20,Cream,key);
        void Pose(float x,int pose,bool flip=false){
            switch(pose){
                case 0:Art("poses",x,612,224,44,15,432,499,flip);break;
                case 1:Art("poses",x,612,224,548,16,938,499,flip);break;
                case 2:Art("poses",x,612,224,1059,16,1444,499,flip);break;
                case 3:Art("poses",x,612,224,544,529,941,1011,flip);break;
                case 4:Art("action",x,612,224,33,662,545,1220,flip);break;
                case 5:Art("action",x,612,224,658,663,1215,1220,flip);break;
            }
        }
        void Player(SliceGame g){
            float x=g.X;bool f=g.Facing<0;
            if(g.Switching){Pose(x,3,f);return;}
            if(g.Flash){Pose(x,g.Flow.Selected=="pistol"?5:4,f);return;}
            if(g.Sliding){Art("action",x,612,146,30,189,598,569,f);return;}
            if(g.Height>0){Art("action",x,612-g.Height,188,672,66,1095,493,f);return;}
            if(!g.Running){Pose(x,g.Flow.Selected=="pistol"?1:2,f);return;}
            float d=f?-1:1;
            switch((int)(g.Time*10)%4){
                case 0:Art("carry",x-18*d,591,200,82,65,627,517,f);break;
                case 1:Art("carry",x-32*d,612,220,688,65,1076,574,f);break;
                case 2:Art("carry",x-26*d,574,178,59,670,623,1075,f);break;
                case 3:Art("carry",x-24*d,612,224,701,668,1099,1196,f);break;
            }
        }
        void Paint(SliceGame g){
            string id=g.Id;int n=g.Beat;
            bool hall=id.StartsWith("01",StringComparison.Ordinal);
            Art(hall?"hall":"square",640,720,720,width:1280);
            Box(0,626,1280,94,Black);Box(0,622,1280,4,Gold);
            Box(0,20,105,44,Red,id,22);
            Box(105,20,287,44,Black,hall?"I   /   МАВЗОЛЕЙ":"II   /   КРАСНАЯ ПЛОЩАДЬ",18);
            if(hall)Hall(g,id,n);else Square(g,id,n);
            if(g.Lost){
                Talk("ОБЕЗВОЖИВАНИЕ","Всё поплыло. Пора за кипятком.");
                Button(477,326,"R   /   Ещё раз","retry");return;
            }
            if(g.Flow.Done){
                if(hall)Talk("ПОБЕДА","Вы выиграли. Можете скачать другую игру.");
                else Talk("ДАЛЬШЕ   /   ГЛАВА III","К проектам сталинских высоток");
                Button(465,350,hall?"Покинуть этот мир":"Вернуться в Мавзолей","restart");return;
            }
            if(id=="01.03"){
                Button(240,360,"1    /    Проснуться","wake");
                Button(680,360,"2    /    Остаться спать","sleep","2E5577");return;
            }
            if(g.Active){
                string hint=g.Flow.Pending switch{
                    "move"=>"A / D    Пройти несколько шагов",
                    "jump"=>"ПРОБЕЛ    Прыгнуть", "dash"=>"SHIFT    Сделать рывок",
                    "slide"=>"S    Подкат", "water"=>"A / D    Добраться до кружки",
                    _=>"A / D    Повернуться      F    Атака       "+Math.Min(3,g.Defeated)+" / 3"
                };
                Box(18,640,650,64,null,hint,23);
                Box(685,640,350,64,null,"Пробел   ·   Shift   ·   S",19,Gold);
                Button(1075,175,"R   /   Снова","retry","483D34");return;
            }
            if(id=="02.09"){
                if(g.IbrahimVisible&&!g.Flow.FoundSecret)Button(30,242,"E    /    Окликнуть","secret","584131");
                Button(295,228,"Q    /    Смена","switch","584131");
                Button(545,226,"F    /    Атака","fire","584131");
            }else{
                Box(20,636,600,72,null,id switch{
                    "01.06" when n==2=>"ПОЛУЧЕНО    /    ОБРЕЗ",
                    "01.11" when n==1=>"ГЛАВА  II    /    КРАСНАЯ ПЛОЩАДЬ",
                    "02.06"=>"ПОЛУЧЕНО    /    ПАРАБЕЛЛУМ",
                    "02.08"=>"НОВАЯ ЦЕЛЬ    /    СПАСТИ ВСЕХ!",
                    _=>"КОММУНИСТЫ ПРОТИВ… ПЛЕСЕНИ"
                },17,Gold);
            }
            Button(956,285,id=="02.09"?"Enter   /   К высоткам":"Enter   /   Дальше","next");
        }
        void Hall(SliceGame g,string id,int n){
            if(id=="01.01"||id=="01.02"||id=="01.03"||id=="01.04")Art("sleep",135,555,49,81,156,1454,426);
            if(id=="01.02"||id=="01.03")Art("officer",350,612,235,170,13,598,712);
            switch(id){
                case "01.01":
                    Box(351,161,578,5,Gold);
                    Box(351,166,578,79,Black,"Москва. Мавзолей Ленина.",35);
                    Box(351,245,578,50,Black,"1928 годъ от Рождества Христова",24,Gold);break;
                case "01.02":
                    Talk(n==2?"ЛЕНИН":"ВОЕННЫЙ",n==0?"Екарный бабай, страшно.":n==1?"Вставайте!":"Поднимите мне веки.");break;
                case "01.03":
                    Box(411,147,458,353,Gold);Box(415,151,450,345,Black);
                    Box(430,164,420,65,null,"Бутер спрашивает у вас",26);
                    Art("props",640,458,210,48,764,608,1166);break;
                case "01.05":
                    if(n==0)Art("sleep",135,555,85,90,517,1453,988);else Pose(316,0);
                    Art("officer",n==0?507:667,612,237,767,10,1295,714,n==2);
                    Talk(n==1?"ЛЕНИН":"ВОЕННЫЙ",n==0?"Ааай, черт, получилось!":n==1?"Нахрен меня разбудили, я же норм спал.":"Лучше один раз увидеть, чем сто, сука, раз услышать. Идём.");break;
                case "01.06":
                    Pose(366,n==2?2:0);
                    if(n==0)Art("props",793,484-340*Math.Max(0,1-g.Time*2),166,27,259,620,465);
                    else Art("props",795,600,n==1?426:111,665,45,1225,582);
                    break;
                case "01.07":case "01.08":case "01.09":case "01.10":
                    Pose(400,2);
                    if(id=="01.07"||id=="01.08")Art("officer",id=="01.07"?775:940,612,233,767,10,1295,714,id=="01.08");
                    else Art("officer",907,612,230,1518,83,2081,708);
                    if(id=="01.07")Talk(n==0?"ЛЕНИН":"ВОЕННЫЙ",n==0?"Ах ты, бродяга, смертный прыщ!":"А-а-а-а, сыкотно!");
                    if(id=="01.08")Talk("ЛЕНИН","Что за мазафака тут происходит? Что ты хотел показать?");
                    if(id=="01.10")Talk(n==0?"ПЛЕСНЕВЫЙ ВОЕННЫЙ":"ЛЕНИН",n==0?"Я хотел показать, как ты сдохнешь!":"Сильное заявление. Проверять я его, конечно, не буду.");
                    break;
                case "01.11":
                    if(n==0){Pose(400,4);Art("officer",907,612,230,1518,83,2081,708);}
                    else{
                        Box(0,0,1280,622,"881E18","КОММУНИСТЫ ПРОТИВ…",52);
                        if(g.Time>.46f)Box(0,351,1280,103,null,"ПЛЕСЕНИ",79,Gold);
                    }break;
            }
        }
        void Square(SliceGame g,string id,int n){
            if(id=="02.01"){
                Pose(255,2);
                if(n==0)Talk("РАЗОБРАТЬСЯ, ЧТО ПРОИСХОДИТ   /   ВЫЖИТЬ   /   НЕ ПЛАКАТЬ","Ленин долго лежал. У него чудовищное похмелье и обезвоживание.");
                else Talk("ЛЕНИН",n==1?"Сколько я проспал?":"Ядрёная же эта самогонка.");
                return;
            }
            if(g.Training||id=="02.03"){
                Box(905,20,375,44,Black,"ЖИЗНЬ     "+(int)Math.Ceiling(g.Life)+" / 100",18);
                Box(905,64,3.75f*g.Life,9,Red);
                if(g.Training)Art("props",SliceGame.Kettle,603,80,715,649,1189,1198);
                else if(g.Defeated<3){
                    Art("props",SliceGame.Kettle,605,63,715,649,1189,1198);
                    bool flip=g.Rival<g.X;
                    if(g.Defeated==1)Art("squarecast",g.Rival,610,204,659,72,1218,586,flip);
                    else Art("squarecast",g.Rival,610,217,50,34,521,600,flip);
                    Talk("ЗАРАЖЁННЫЙ",g.Defeated==0?"Владимир Ильич, кипяточку не дадите?":g.Defeated==1?"Лысая башка, дай пирожка!":"Поворачивайся задом.");
                }
                Player(g);return;
            }
            if(id=="02.09"){
                if(g.IbrahimVisible)Art("ibrahim",929,605,168,width:163);
                if(g.Flow.FoundSecret)Talk("ЛЕНИН","Ибрагим!");
                Player(g);return;
            }
            Art("squarecast",1040,597,411,68,642,532,1230);
            Art("squarecast",750,609,182,605,800,1236,1148);
            Player(g);
            if(id=="02.04")Talk("ИЗ-ЗА КИОСКА","Хр-р-р…");
            if(id=="02.05")Talk("СО СКАМЬИ","Я дам вам парабеллум.");
            if((id=="02.06"&&n==0)||id=="02.07"){
                Box(345,117,512,247,Cream);
                Box(358,141,486,38,null,"ВЧЕРАШНЯЯ ГАЗЕТА",21,Black);
                Box(370,188,462,4,Black);
                Box(358,201,486,76,null,id=="02.07"?"ПРОДАЛ":"Ленин продал нас американцам",25,Red);
                Box(358,280,486,54,null,"МОСКВА   —   ПЕТЕРБУРГ   —   ×  КАРЬЕР",18,Black);
            }
            if(id=="02.06"&&n==1)Talk("ЛЕНИН","А деньги где, мазафака?");
            if(id=="02.08")Talk("СПАСТИ ВСЕХ!","Пора остановить это мазафака.");
        }
    }
}
