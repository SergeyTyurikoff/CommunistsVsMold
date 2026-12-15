using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const string Leaf="526A2A", Lime="BDD66D";
        // Slower panorama behind world-space landmarks.
        static readonly string[][] scenery = {
            new[]{"hall","gallery","service","service","colonnade"},
            new[]{"square","gates","square","gates","gates","square","gates","square"},
            new[]{"future","tunnel","tunnel","future","future","tunnel","future","future"},
            new[]{"station","station","freight","freight","station","freight","freight"}
        };
        static readonly string[][] places = {
            new[]{"Траурный зал","Караульная галерея","Котельная","Машинный зал","Колоннада"},
            new[]{"Красная площадь","Воскресенские ворота","Кремлёвская стена","Торговые ряды","Газетный киоск","Вдоль стены","Переход","Выставка"},
            new[]{"Выставка проектов","Строительный тоннель","Подземный склад","Павильон","Дворец Советов","Подземный переход","Стройка","К вокзалу"},
            new[]{"Московский вокзал","Перрон № 1","Товарный путь","Цистерны","Грузовая станция","Состав","Последний вагон"}
        };
        const float Scroll=.675f;
        const int Tile=1280;

        void Route(SliceGame g)
        {
            float left=g.Goal-g.WorldX;
            float target=g.X+left;
            int area=Math.Min(places[g.Chapter-1].Length-1,(int)((g.CameraX*Scroll+640)/Tile));
            string hint="A / D    Идти      W    Прыгнуть      Shift    Рывок";
            string objective=g.Id switch{
                "01.05"=>"Следуйте за военным","01.06"=>"Догоните военного","01.08"=>"Пройдите к выходу",
                "02.02"=>"Найдите кипяток","02.03" when g.MustClear=>"Заражённые    "+g.Defeated+" / "+g.Enemies.Length,
                "02.03"=>"Найдите киоск","02.08"=>"К выставке проектов",
                "03.01"=>"В подземный переход","03.03"=>"Выйдите из тоннеля","03.04"=>"К лавке",
                "03.07"=>"Пройдите стройку","03.12"=>"Преодолейте стройку","03.13"=>"К вокзалу",
                "04.01"=>"К товарному поезду","04.02"=>"Вдоль цистерн","04.03"=>"Догоните состав",_=>"Вперёд"
            };
            if(g.Chapter==1){
                // The guide sprints out of view, then reappears beyond each checkpoint.
                float start=g.Id=="01.05"?220:g.Id=="01.06"?SliceGame.GalleryEnd:SliceGame.BoilerEnd;
                float run=Math.Max(0,g.WorldX-start);
                float guideX=start+355+run*1.48f;
                float foot=603-10*Math.Abs((float)Math.Sin(run*.025f));
                if(guideX-g.CameraX<1400)
                    Art("officer",guideX-g.CameraX,foot,230,170,13,598,712,true);
                else if(left<620&&g.Id!="01.05")
                    Art("officer",target+451,607,230,767,10,1295,714);
            }
            if(g.Chapter==4){
                if(g.Id=="04.03"&&target<840)Carriage(target+620);
                hint="A / D    Идти    W    Прыжок    ЛКМ    Выстрел";
            }
            if(g.Training){
                hint=g.Flow.Pending switch{
                    "move"=>"A / D    Пройти несколько шагов","jump"=>"W    Прыгнуть",
                    "dash"=>"SHIFT    Сделать рывок","slide"=>"S    Подкат",
                    _=>"A / D    Добраться до кружки      W    Прыгнуть"
                };
                if(target<1400)Art("props",target,612,80,695,634,1214,1210);
            }
            if(g.Id=="02.03"&&target<1140)Art("squarecast",target+680,612,411,68,642,532,1230);
            Encounters(g,ref hint);
            if(g.Id=="03.04"&&target<1160)Shop(target+535);
            if(g.Id=="03.12"){
                for(int i=g.Scattered;i<3;i++){
                    float x=SliceGame.RushPoints[i]-g.CameraX;
                    if(x<1370)Art("squarecast",x,609,182,50,34,521,600);
                }
                hint="D    Бег      Турбо    Заражённые   "+g.Scattered+" / 3";
                Box(464,92,352,40,Black,"ТУРБО     "+g.TurboTime.ToString("0.0")+" c",20,Lime);
                Box(464,132,352*g.TurboTime/6,7,Lime);
            }
            if(g.Mushroom)Fungus(g);else Player(g);
            Box(105,20,317,44,Black,places[g.Chapter-1][area].ToUpperInvariant(),17);
            Box(22,647,612,48,null,hint,19);
            Box(650,639,397,39,null,objective,19,Gold);
            Box(662,684,373,6,"584131");
            Box(662,684,373*g.WorldX/g.Length,6,Gold);
            Button(1075,175,"R   /   Снова","retry","483D34");
            if(g.Chapter!=1)Health(g);
            if(g.Lost){
                string reason=g.TimedOut?"ВРЕМЯ ВЫШЛО":g.ContactLoss?"ПОРАЖЕНИЕ":
                    g.Id=="03.12"?"СИЛЫ НА ИСХОДЕ":"ОБЕЗВОЖИВАНИЕ";
                Talk(reason,"Повторите с начала участка.");
            }
        }

        void Encounters(SliceGame g,ref string hint)
        {
            foreach(int point in g.Water){
                float x=point-g.CameraX;
                if(point==0||x< -65||x>1340)continue;
                ContactShadow(x,52);
                Art("props",x,612,80,695,634,1214,1210);
                Box(x-44,501,88,26,Black,"+22",17,Lime);
            }
            if(g.WaterFlash>0)Box(933,84,334,36,Leaf,"КИПЯТОК   /   "+(int)Math.Ceiling(g.Life)+" ОЗ",17);
            foreach(var e in g.Enemies){
                if(!g.Visible(e)||(e.Health==0&&e.Fall<=0))continue;
                float x=e.World-g.CameraX;
                bool left=x<g.X;
                float sign=left?-1:1;
                float fall=e.Health==0?1-e.Fall/.58f:0;
                x+=sign*e.Stagger*83;
                ContactShadow(x,84);
                if(e.Style==2)Art("stationcast",x,612,231,15,632,490,1250,left);
                else if(e.Style==1)Art("squarecast",x,612,204,659,72,1247,609,left);
                else Art("squarecast",x,612,217,27,15,530,613,left);
                if(e.Health==0){
                    var m=marks[marks.Count-1];
                    float angle=sign*1.52f*Unit(fall*1.65f);
                    float c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
                    m.angle=angle*180/(float)Math.PI;
                    m.x=x-c*m.w/2+s*m.h;
                    m.y=612-s*m.w/2-c*m.h-Math.Abs(s)*m.w*.47f;
                    Box(x-36,337-42*fall,72,30,Black,"+2",18,Gold);
                    continue;
                }
                Box(x-52,352,104,14,Black);
                for(int j=0;j<e.MaxHealth;j++)
                    Box(x-48+j*96/e.MaxHealth,355,96/e.MaxHealth-2,8,j<e.Health?(e.Stagger>0?Cream:Red):"534237");
            }
            if(g.Nearest!=null||g.MustClear){
                hint=g.Nearest!=null&&g.Nearest.World<g.WorldX?"←    Враг позади      ЛКМ    Прицелиться и стрелять":"A / D    Идти      W    Прыжок      ЛКМ    Стрелять";
                if(g.Id=="02.03"&&g.Nearest!=null&&g.Defeated<3&&!g.Lost)
                    Talk("ЗАРАЖЁННЫЙ",g.Defeated==0?"Владимир Ильич, кипяточку не дадите?":g.Defeated==1?"Лысая башка, дай пирожка!":"Поворачивайся задом.");
            }
        }

        void BloodEdges(SliceGame g)
        {
            float strength=Unit(g.Splatter/.44f);
            for(int i=0;i<18;i++){
                float sign=i%2==0?1:-1;
                float x=(sign>0?0:1280)+sign*(9+(i*47)%99)*strength;
                float y=122+(i*79)%412;
                float r=(5+i%6)*strength;
                Stroke(x,y,x-sign*r*3,y+r*(1+i%3),r,"871A19AE");
                Box(x-r/2,y-r/2,r,r,"A02720C8");
            }
        }

        void Health(SliceGame g)
        {
            Box(920,20,360,44,Black,"ЖИЗНЬ     "+(int)Math.Ceiling(g.Life)+" / 100",18);
            Box(920,64,3.6f*g.Life,8,g.Flow.Campaign.ThirstActive?Red:Lime);
        }
        void Shop(float x)=>Art("fungus",x,608,389,640,638,1244,1238);
        void Fungus(SliceGame g)
        {
            float bottom=612-g.Height;
            if(g.Height>0)Art("moldlenin",g.X,bottom,228,1232,12,2069,682,g.Facing<0);
            else Art("moldlenin",g.X,bottom,228,149,38,974,708,g.Facing<0);
            for(int i=0;i<10;i++){
                float phase=(g.Time*.85f+i*.17f)%1;
                float x=g.X+155*(float)Math.Cos(i*4.25f+phase);
                Box(x,bottom-10-235*phase,4+i%4,5+i%3,Lime);
            }
        }
        void Exhibition(SliceGame g)
        {
            string id=g.Id;
            Box(105,20,317,44,Black,"III   /   ГРИБ БУДУЩЕГО",18);
            Health(g);
            string footer="ВЫСТАВКА ПРОЕКТОВ    /    МОСКВА";
            if(g.Mushroom)Fungus(g);else Player(g);
            switch(id){
                case "03.01":
                    Box(778,421,213,50,Cream,"М А К Е Т",22,Black);
                    Talk("МОСКВА   /   ВЫСТАВКА","Проекты будущей Москвы");break;
                case "03.02":
                    Box(330,102,620,85,Red,"ДЫШИТЕ БУДУЩИМ",35);break;
                case "03.03":Talk("ЛЕНИН","Ну и вонь.");break;
                case "03.04":
                    if(!g.Flash||g.ShotLeft>0)
                        Art("squarecast",927+(g.Flash?24*(1-g.ShotLeft/SliceGame.ShotDuration):0),610,214,50,34,521,600);
                    Talk("НАХОДКА","Винтовка Мосина и последние капли кипятка.");
                    if(g.Flow.Selected=="mosin")Button(372,360,"ЛКМ   /   Проверить","fire");
                    else Box(222,646,516,52,null,"Выберите находку клавишей Q",19,Gold);
                    Button(758,212,"Q   /   Смена","switch","584131");return;
                case "03.05":
                    Shop(896);
                    Talk("СО СВОЕЙ КРУЖКОЙ","Возьмите один предмет.");
                    Button(42,380,"1    /    Кипяток   +16","drink","325D6D");
                    Button(450,380,"2    /    Аптечка   +32","medkit",Leaf);
                    Button(859,380,"3    /    В запас   +6 патронов","ammo");return;
                case "03.06":case "03.07":
                    Art("fungus",726,562,306,145,648,483,1242);
                    Box(800,302,395,118,Cream);
                    Box(805,315,385,40,null,"ДЛЯ УВЕЛИЧЕНИЯ ЧЛЕНА",22,Black);
                    Box(805,358,385,44,null,"на водной основе",id=="03.06"?15:24,Leaf);
                    if(id=="03.07")Talk("ЛЕНИН","Что это? Ну ладно. Зато вода.");
                    footer=g.Supply=="medkit"?"АПТЕЧКА    /    +32":g.Supply=="drink"?"КИПЯТОК    /    +16":"ПАТРОНЫ    /    +6 В ЗАПАС";
                    break;
                case "03.08":Talk("ЖАЖДА ПРОШЛА","Здоровье больше не убывает.");break;
                case "03.09":Talk("ЛЕНИН","А что это за кнопка выросла?");break;
                case "03.10":
                    Talk("НОВАЯ СПОСОБНОСТЬ","Турбо расходует здоровье. Разгоните троих заражённых.");
                    Button(442,395,"T   /   Включить турбо","turbo",Leaf);return;
                case "03.11":
                    if(g.Time>.38f)Talk("ЛЕНИН","Ох, сейчас бы поугнетать!");
                    footer="ТУРБО    /    ГОТОВО К СТАРТУ";break;
                case "03.13":Talk("ЛЕНИН","Вот это вштырило.");break;
                case "03.14":
                    Box(705,228,425,76,"244D46","МОСКОВСКИЙ ВОКЗАЛ    →",24);
                    Art("fungus",g.X+81,520,55,145,648,483,1242);
                    footer="ПУЗЫРЁК ОСТАЁТСЯ В КАРМАНЕ";break;
            }
            if(!g.Flow.Campaign.ThirstActive && (id!="03.08"||g.Time>.32f)){
                Box(920,84,255,48,Leaf,"ТУРБО",18);
                Art("moldlenin",956,124,36,594,38,874,306);
                Box(920,132,255*(id=="03.13"||id=="03.14"?g.Charge:1),5,Lime);
            }
            Box(12,640,650,64,null,footer,18,Gold);
            Button(931,310,"Авто    /    Enter — дальше","next");
        }
    }
}
