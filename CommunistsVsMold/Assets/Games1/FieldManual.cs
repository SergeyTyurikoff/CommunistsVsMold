using System;

namespace Kommunisty.Games1
{
    // One source of truth for live announcements and the journal. Keep the queue
    // out of simulation snapshots: restoring a later chapter never replays old cards.
    public sealed partial class SliceGame
    {
        internal readonly struct Lesson
        {
            internal readonly string Scene,Name,Tip,Touch;
            internal readonly int Key,Icon;
            internal Lesson(string scene,string name,string tip,int key,string touch,int icon)
            {Scene=scene;Name=name;Tip=tip;Key=key;Touch=touch;Icon=icon;}
        }
        internal static readonly Lesson[] Manual={
            new Lesson("01.06","Обрез","Подпусти ближе. Два выстрела, затем перезарядка.",5,"ОГОНЬ",0),
            new Lesson("02.02","Бег","Удерживай на ходу, чтобы набрать скорость.",4,"БЕГ",-1),
            new Lesson("02.02","Подкат","Сбей группу с ног. На уступе спустись вниз.",3,"ПОДКАТ",-2),
            new Lesson("02.02","Кипяток","Подбери кружку. Выпей, когда потеряешь здоровье.",-1,"КИПЯТОК",-4),
            new Lesson("02.03","Наскок","Выбери врага на уступе. Удар отбросит и соседей.",16,"НАСКОК",-6),
            new Lesson("02.03","Двойной прыжок","Нажми ещё раз в воздухе, чтобы достать верхний уступ.",2,"ПРЫЖОК",-6),
            new Lesson("02.06","Пистолет","Целься в голову. Сменить оружие можно в рюкзаке.",5,"ОГОНЬ",1),
            new Lesson("03.04","Винтовка Мосина","Пробивает строй. Целься в голову первой мишени.",5,"ОГОНЬ",2),
            new Lesson("03.08","Зелёный самогон","Лечит, но с каждой дозой плесень растёт.",-2,"САМОГОНКА",-5),
            new Lesson("03.10","Гриб","Превратись и сметай толпу. Оружие станет сильнее.",8,"ГРИБ",-3),
            new Lesson("05.02","Плесневый подскок","Оттолкнись от цели, чтобы перелететь на крышу.",8,"ПОДСКОК",-6),
            new Lesson("06.01","Максим","Держи огонь. Перезаряди пулемёт перед волной.",5,"ОГОНЬ",3),
            new Lesson("07.03","Достоинство","Бей по толпе и ломай опоры над собой.",5,"ОГОНЬ",6),
            new Lesson("07.03","Крокодил","Первый удар меняет форму. Повтори после зарядки.",8,"КРОКОДИЛ",-3),

            new Lesson("08.02","Газомёт","Выпусти облако перед строем белых ходоков.",5,"ОГОНЬ",4),
            new Lesson("09.05","Шаурматор","Стреляй по дуге. Взрыв разбрасывает толпу.",5,"ОГОНЬ",5)
        };
        internal bool PounceLearned=>Chapter>2||Chapter==2&&string.CompareOrdinal(Id,"02.03")>=0;
        internal int NoticeIndex=-1;
        internal float NoticeLeft;
        int announced;
        string lessonScene;
        internal bool NoticeVisible=>NoticeIndex>=0&&!Lost&&!PanelOpen&&!Talking&&!CombatTelegraph&&
            !EarlyInstruction&&!Flow.Done&&!Duel&&!RivalActive&&!ShawarmaFight&&
            (OnRoad||TurboCue||Id is "03.04" or "02.06" or "03.08" or "03.09"||Id=="09.05"&&Beat>0)&&Life>MaxLife*.4f;
        internal bool NewControl(string key)=>NoticeVisible&&(Manual[NoticeIndex].Key switch{
            2=>key=="jump",16=>key=="pounce",5=>key=="fire",8=>key=="turbo",3=>key=="slide",4=>key=="run",
            -1=>key=="quickWater",-2=>key=="quickMoon",_=>false});
        void LessonClock(float dt){
            if(lessonScene!=Id){
                lessonScene=Id;
                // Expire stale hints and skip everything already earned through chapter select.
                if(NoticeIndex>=0&&string.CompareOrdinal(Manual[NoticeIndex].Scene,Id)>0)NoticeIndex=-1;
                for(int i=0;i<Manual.Length;i++){
                    if(string.CompareOrdinal(Manual[i].Scene,Id)<0)announced|=1<<i;
                }
                if(NoticeIndex>=0)foreach(var entry in Manual)if(entry.Scene==Id){NoticeIndex=-1;break;}
            }
            if(NoticeIndex<0){
                for(int i=0;i<Manual.Length;i++){
                    if((announced&(1<<i))!=0||Manual[i].Scene!=Id)continue;
                    if(Id=="01.06"&&!OnRoad)continue;
                    if(Id=="07.03"&&Manual[i].Key==8&&!FirstHit)continue;
                    if(Training&&(i==1&&LessonStep<2||i==2&&LessonStep<3||i==3&&LessonStep<4))continue;
                    NoticeIndex=i;NoticeLeft=4.5f;announced|=1<<i;break;
                }
            }
            if(NoticeVisible&&(NoticeLeft-=dt)<=0)NoticeIndex=-1;
        }
    }

    public sealed partial class SliceStage
    {
        static string ManualKey(SliceGame.Lesson l,string bindings,bool pad){
#if UNITY_ANDROID && !UNITY_EDITOR
            return l.Touch;
#else
            if(l.Key<0)return pad?l.Touch:(-l.Key).ToString();
            if(pad)return l.Key switch{2=>"A",16=>"↑",5=>"RT",3=>"B",4=>"Бег",_=>l.Touch};
            return (l.Key==5?"ЛКМ / ":"")+GameSession.KeyName(bindings[l.Key]);
#endif
        }
        void LessonSeal(SliceGame.Lesson l,float x,float y){
            if(l.Icon>=0)WeaponSeal(l.Icon,x,y,69,44);
            else if(l.Icon==-5)MarketBottle((int)x,(int)y-20,MoonGreen);
            else HudIcon(l.Icon==-6?0:-l.Icon,x,y+19,40);
        }
        void Notice(SliceGame g){
            if(!g.NoticeVisible)return;
            var l=SliceGame.Manual[g.NoticeIndex];
            float edge=Unit(Math.Min(4.5f-g.NoticeLeft,g.NoticeLeft)/.22f);
            float y=(g.OnRoad?90:211)-172*(1-edge)*(1-edge);
            Box(332,y,616,76,Black);
            Box(335,y+3,610,70,Cream);
            Box(335,y+3,78,70,"D1AF70");
            LessonSeal(l,374,y+38);
            Box(413,y+3,407,31,Red,l.Name.ToUpperInvariant(),20,Cream);
            // GameSession replaces this keycap with the active binding or pad symbol.
            Box(820,y+3,125,31,Black,ManualKey(l,GameSession.Defaults,false),17,Gold,literal:true);
            marks[marks.Count-1].lessonKey=true;
            Box(417,y+35,526,34,null,l.Tip,17,Black,literal:true);
            Box(335,y+71,610*g.NoticeLeft/4.5f,3,Red);
        }
        internal static string CurrentKey(SliceGame g,string keys,bool pad)=>
            ManualKey(SliceGame.Manual[g.NoticeIndex],keys,pad);
        void GuidePage(GameSession s){
            int n=0;
            foreach(var l in SliceGame.Manual){
                if(string.CompareOrdinal(s.Game.Id,l.Scene)<0)break;
                if(s.Game.Id=="07.03"&&l.Key==8&&!s.Game.FirstHit)continue;
                int x=54+n%2*590,y=157+n/2*59;
                Box(x,y,580,56,JournalPale);
                LessonSeal(l,x+38,y+29);
                Box(x+76,y+2,304,25,JournalInk,l.Name,18,Cream);
                Box(x+380,y+2,196,25,JournalRed,ManualKey(l,s.Bindings,s.UsingPad),16,Cream);
                Box(x+75,y+28,501,28,null,l.Tip,16,JournalInk);
                n++;
            }
            if(n==0)Box(90,323,1100,51,null,"Здесь появятся найденное оружие и изученные приёмы.",23,JournalInk);

        }
    }
}
