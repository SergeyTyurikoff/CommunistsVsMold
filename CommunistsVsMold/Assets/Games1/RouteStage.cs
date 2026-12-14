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

        void Panorama(SliceGame g)
        {
            float offset=g.CameraX*Scroll+g.TrainOffset;
            int first=(int)(offset/Tile);
            var row=scenery[g.Chapter-1];
            for(int i=first;i<=first+2;i++){
                string name=row[Math.Min(i,row.Length-1)];
                float left=i*Tile-offset;
                // The next vista overlaps the previous one. Blend in image space,
                // then place a pillar or a lamp at the centre of the join.
                float overlap=i==0?0:g.Chapter==1?96:160;
                if(left-overlap>=Tile)break;
                float seam=left-overlap/2;
                Art(name,seam+640,720,720,flip:(i&1)!=0,width:Tile+overlap+1);
                marks[marks.Count-1].blendLeft=overlap;
                if(i==0)continue;
                if(g.Chapter==1)Art("landmarks",seam-14,580,615,156,3,378,502);
                else Art("landmarks",seam-11,546,495,1078,3,1468,502);
            }
            if(g.WorldX<=225&&!g.OnRoad || g.Chapter==4&&!g.OnRoad)return;
            int start=Math.Max(1,(int)(g.CameraX/960));
            for(int i=start;i<=start+2;i++){
                float x=i*960-g.CameraX;
                if(x < -200 || x>1450)continue;
                if(g.Chapter==1 && i%3!=0)
                    Art("landmarks",x,554,383,156,3,378,502);
                else if(i%3==0)
                    Art("landmarks",x,551,327,1110,512,1506,1016);
                else
                    Art("landmarks",x,552,310,1078,3,1468,502);
            }
            foreach(int gate in g.Gates){
                float x=gate-g.CameraX;
                if(x< -180||x>1460)continue;
                if(gate<g.NextGate){
                    Art("landmarks",x,592,300,91,525,410,1012);
                    Box(x-64,350,128,209,"181816");
                    Box(x-64,348,128,5,Lime);
                }else{
                    Art("landmarks",x,592,300,91,525,410,1012);
                    Box(x-88,245,176,48,Black,"E   /   Открыть",20,Gold,"secret");
                }
            }
            foreach(int obstacle in g.Obstacles){
                float x=obstacle-g.CameraX;
                if(x< -120||x>1400)continue;
                if(g.Chapter==1)
                    Art("landmarks",x,615,92,590,147,945,477);
                else Art("landmarks",x,615,88,522,644,998,998);
            }
        }

        void Route(SliceGame g)
        {
            float left=g.Goal-g.WorldX;
            float target=g.X+left;
            int area=Math.Min(places[g.Chapter-1].Length-1,(int)((g.CameraX*Scroll+640)/Tile));
            string hint="A / D    Идти      Пробел    Прыгнуть      Shift    Рывок";
            string objective=g.Id switch{
                "01.05"=>"Следуйте за военным","01.06"=>"Догоните военного","01.08"=>"Пройдите к выходу",
                "02.02"=>"Найдите кипяток","02.03" when g.Defeated<3=>"Заражённые   "+g.Defeated+" / 3",
                "02.03"=>"Найдите киоск","02.08"=>"К выставке проектов",
                "03.01"=>"В подземный переход","03.03"=>"Выйдите из тоннеля","03.04"=>"К лавке",
                "03.07"=>"Пройдите стройку","03.12"=>"Преодолейте стройку","03.13"=>"К вокзалу",
                "04.01"=>"К товарному поезду","04.02"=>"Вдоль цистерн","04.03"=>"Догоните состав",_=>"Вперёд"
            };
            if(g.Chapter==1){
                // The guide sprints out of view, then reappears beyond each checkpoint.
                float start=g.Id=="01.05"?220:g.Id=="01.06"?SliceGame.GalleryEnd:SliceGame.BoilerEnd;
                foreach(int door in g.Gates)
                    if(door>start&&door<g.Goal&&door<g.NextGate)start=door;
                float run=Math.Max(0,g.WorldX-start);
                float guideX=start+355+run*1.48f;
                float foot=603-10*Math.Abs((float)Math.Sin(run*.025f));
                if(guideX-g.CameraX<1400)
                    Art("officer",guideX-g.CameraX,foot,230,170,13,598,712,true);
                else if(g.NextGate<=g.Goal&&g.NextGate-g.CameraX<1110)
                    Art("officer",g.NextGate-g.CameraX+355,603,230,170,13,598,712);
                else if(left<620&&g.Id!="01.05")
                    Art("officer",target+451,607,230,767,10,1295,714);
            }
            if(g.Chapter==4){
                foreach(int point in new[]{2100,4130,6950,8650,10600}){
                    float x=point-g.CameraX;
                    if(x> -140&&x<1420)Guard(x);
                }
                if(g.Id=="04.03"&&target<840)Carriage(target+620);
                hint="A / D    Идти    Пробел    Прыжок    F    Выстрел";
            }
            if(g.Training){
                hint=g.Flow.Pending switch{
                    "move"=>"A / D    Пройти несколько шагов","jump"=>"ПРОБЕЛ    Прыгнуть",
                    "dash"=>"SHIFT    Сделать рывок","slide"=>"S    Подкат",
                    _=>"A / D    Добраться до кружки      Пробел    Прыгнуть"
                };
                if(target<1400)Art("props",target,603,80,715,649,1189,1198);
            }
            if(g.Id=="02.03"){
                if(g.HitTarget&&g.ShotLeft>0){
                    float knock=g.ImpactX+g.ShotDir*21*(1-g.ShotLeft/SliceGame.ShotDuration);
                    if(g.Defeated==2)Art("squarecast",knock,610,204,659,72,1218,586,g.ShotDir<0);
                    else Art("squarecast",knock,610,217,50,34,521,600,g.ShotDir<0);
                }
                if(g.RivalVisible){
                    bool flip=g.Rival<g.X;
                    if(g.Defeated==1)Art("squarecast",g.Rival,610,204,659,72,1218,586,flip);
                    else Art("squarecast",g.Rival,610,217,50,34,521,600,flip);
                    Talk("ЗАРАЖЁННЫЙ",g.Defeated==0?"Владимир Ильич, кипяточку не дадите?":g.Defeated==1?"Лысая башка, дай пирожка!":"Поворачивайся задом.");
                    hint=g.CanHit?"A / D    Повернуться      F    Атака":"A / D    Подойти ближе";
                }
                if(target<1140)Art("squarecast",target+680,597,411,68,642,532,1230);
            }
            if(g.Id=="03.04"&&target<1160)Shop(target+535);
            if(g.Id=="03.12"){
                for(int i=g.Scattered;i<3;i++){
                    float x=g.Obstacles[5+i]-g.CameraX;
                    if(x<1370)Art("squarecast",x,609,182,50,34,521,600);
                }
                hint="D    Бег      Пробел    Перепрыгнуть   "+g.Scattered+" / 3";
                Box(464,92,352,40,Black,"ТУРБО     "+g.TurboTime.ToString("0.0")+" c",20,Lime);
                Box(464,132,352*g.TurboTime/6,7,Lime);
            }
            foreach(var wall in g.Obstacles)
                if(wall-g.WorldX>=52&&wall-g.WorldX<330&&g.Height<15)
                    hint="ПРОБЕЛ    Перепрыгнуть препятствие";
            if(g.AtGate)hint="E    Открыть дверь";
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

        void Health(SliceGame g)
        {
            Box(920,20,360,44,Black,"ЖИЗНЬ     "+(int)Math.Ceiling(g.Life)+" / 100",18);
            Box(920,64,3.6f*g.Life,8,g.Flow.Campaign.ThirstActive?Red:Lime);
        }
        void Shop(float x)=>Art("fungus",x,608,389,640,638,1244,1238);
        void Fungus(SliceGame g)
        {
            float bottom=612-g.Height;
            if(g.Height>0)Art("fungus",g.X,bottom,238,640,30,1248,531,g.Facing<0);
            else Art("fungus",g.X,bottom,235,20,123,608,602,g.Facing<0);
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
                    if(g.Flow.Selected=="mosin")Button(372,360,"F   /   Проверить","fire");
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
                    Talk("НОВАЯ СПОСОБНОСТЬ","Турбо расходует здоровье. Перепрыгните три ограждения.");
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
                Art("fungus",956,124,36,20,123,608,602);
                Box(920,132,255*(id=="03.13"||id=="03.14"?g.Charge:1),5,Lime);
            }
            Box(12,640,650,64,null,footer,18,Gold);
            Button(931,310,"Авто    /    Enter — дальше","next");
        }
    }
}
