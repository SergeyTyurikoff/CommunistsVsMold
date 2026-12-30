using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    // Statistics cover all attempts in this local profile, independently of checkpoint rollback.
    public sealed partial class GameSession
    {
        internal int Victories, Deaths, BestChain, BestLevel=1, Achievements;
        internal string Record => $"{Victories},{Deaths},{BestChain},{BestLevel},{Achievements}";
        void LoadRecord(string value)
        {
            var fields=value.Split(',');
            var n=new int[5];
            if(fields.Length!=5)return;
            for(int i=0;i<5;i++)
                if(!int.TryParse(fields[i],out n[i])||n[i]<0||n[i]>999999)return;
            if(n[3]<1||n[3]>SliceGame.LevelCap||n[4]>1023)return;
            (Victories,Deaths,BestChain,BestLevel,Achievements)=(n[0],n[1],n[2],n[3],n[4]);
        }
        void Tally(int previous,bool dead,bool arena)
        {
            var g=Game;
            int kills=Math.Max(0,g.Defeated-previous);
            int flags=Achievements;
            if(kills>0)flags|=1;
            if(g.Chain>=3)flags|=2;
            if(g.TeaTaken)flags|=4;
            if(g.Level>=3)flags|=8;
            if(arena&&g.Id=="04.07"&&g.Boss==0)flags|=16;
            if(g.NewsMask!=0)flags|=32;
            if(g.CacheMask!=0)flags|=64;
            if(g.MasterMask!=0)flags|=128;
            if(AtEnding)flags|=256;
            if(g.Plus)flags|=512;
            if(kills==0&&(dead||!g.Lost)&&flags==Achievements&&g.Level<=BestLevel)return;
            Victories=Math.Min(999999,Victories+kills);
            if(!dead&&g.Lost)Deaths=Math.Min(999999,Deaths+1);
            BestChain=Math.Max(BestChain,g.Chain);
            BestLevel=Math.Max(BestLevel,g.Level);
            Achievements=flags;
            Store();
        }

        // A cue stays latched through pause. Both players consume each reel only once.
        SliceGame reel;
        string reelScene;
        bool reelInterrupted;
        public string Archive {get; private set;}
        public bool AudioPaused => Screen!=null || Game.PanelOpen&&!Game.CellarOpen;
        void SyncArchive()
        {
            var g=Game;
            if(reel!=g || reelScene!=g.Id){
                reel=g;
                reelScene=g.Id;
                Archive=null;
                reelInterrupted=false;
            }
            if(g.Lost || g.Flow.Done || g.Attempt>1 || g.Flow.Campaign.Blackout){
                Archive=null;
                return;
            }
            if(g.Time<.18f || InMatch || AudioPaused)return;
            if(g.Talking){
                if(Archive!=null)reelInterrupted=true;
                Archive=null;
                return;
            }
            if(reelInterrupted)return;
            Archive=g.Id switch{
                "02.03" when g.OnRoad=>"g1_archive_question",
                "04.01" when g.OnRoad=>"g1_archive_comrades",
                "04.07" when g.Boss==0=>"g1_archive_victory",
                "05.01" when g.OnRoad=>"g1_archive_rail",
                _=>null
            };
        }

        internal static string LocationAir(int chapter,bool underground) => underground?"g1_air_gallery":chapter switch {
            4=>"g1_air_station",5=>"g1_air_rails",8=>"g1_air_canal",10=>"g1_air_mine",12=>"g1_air_quarry",
            2 or 6 or 9=>"g1_air_street",_=>null
        };
        internal float AirLevel(bool speaking){
            if(speaking)return .05f;
            if(Game.Life<=Game.MaxLife*.32f||Game.RushActive||Game.CrossWarning>0||Game.Reloading||Game.Splatter>0)return .08f;
            return Game.Chapter switch{5=>.17f,8=>.23f,10=>.18f,12=>.14f,_=>.21f};
        }
        public string AmbientBed {
            get {
                var g=Game;
                if(AudioPaused||g.Lost||g.Flow.Done||g.Flow.Campaign.Blackout||!g.OnRoad||
                    g.ShawarmaFight||g.FightMusic!=null||g.TwinScene||g.Talking)return null;
                return LocationAir(g.Chapter,g.InDrain||g.InVault||g.Id is "03.07" or "03.12" or "03.13");
            }
        }
        public string Music {
            get {
                var g=Game;
                if(AudioPaused || g.Lost || g.Flow.Done || g.Flow.Campaign.Blackout)return null;
                if(g.WrapBeat>0&&g.OnRoad)return "g1_rock";
                if(g.Id=="01.11")return g.Beat==0?null:"g1_title_rock";
                if(g.FightMusic!=null)return g.FightMusic switch{
                    "g1_fight4" or "g1_fight10"=>"g1_metal_boss1",
                    "g1_fight5" or "g1_fight11"=>"g1_metal_boss2",
                    _=>g.FightMusic
                };
                if(g.Id=="06.07"||g.Id=="06.08"||g.Id=="06.02"||g.Id=="05.05"||g.Id=="05.01"&&!g.OnRoad)return null;
                if(g.OnRoad){
                    if(g.MoldHunt||g.Id is "03.12" or "03.13" or "07.03" or "08.03")return "g1_metal_pressure";
                    if(g.Giant is { Hp: >0 } titan && titan.At-g.WorldX<1040)return "g1_metal_giant";
                    if(g.Id=="02.03")return "g1_metal_furnace";
                    if(g.Id=="02.08")return "g1_metal_fault";
                    if(g.Chapter==4 || g.Chapter==7 || g.Chapter==10)return "g1_metal_run1";
                    if(g.Chapter==3 || g.Chapter==5 || g.Chapter==6 || g.Chapter==8 || g.Chapter==11)return "g1_metal_run2";
                }
                return g.Chapter>=9?g.LastMusic:"g1_music"+g.Chapter;
            }
        }
        // Match the exact unsplit dialogue. A rewritten line stays silent until its take is updated.
        public string VoiceFor(List<StageMark> frame){
            if(Game.Lost||Game.Flow.Done||Game.Flow.Campaign.Blackout)return null;
            if(!Game.Talking&&Game.VoicePhase>0&&Game.ShowPhase<=3){
                // Keep the take selected even after its title card has cleared.
                string role=Game.FightShow switch{
                    ShowFight.Station=>"station",ShowFight.Chief=>"chief",
                    ShowFight.King=>"king",ShowFight.Medusa=>"medusa",_=>null
                };
                if(role!=null)return "g1_bark_"+role+Game.VoicePhase;
            }
            for(int i=frame.Count-1;i>=0;i--){
                var line=frame[i].spokenText;
                if(line==null)continue;
                return line switch{
                "Товарищ, погоди!"=>"g1_line_00",
                "Поднимите мне веки."=>"g1_line_01",
                "Нахрен меня разбудили, я же норм спал."=>"g1_line_02",
                "Ах ты, бродяга, смертный прыщ!"=>"g1_line_03",
                "Что за мазафака тут происходит? Что ты хотел показать?"=>"g1_line_04",
                "Сильное заявление. Проверять я его, конечно, не буду."=>"g1_line_05",
                "Сколько я проспал?"=>"g1_line_06",
                "Ядрёная же эта самогонка."=>"g1_line_07",
                "А деньги где, мазафака?"=>"g1_line_08",
                "Пора остановить это мазафака."=>"g1_line_09",
                "Ну и вонь."=>"g1_line_10",
                "Что это? Ну ладно. Зато вода."=>"g1_line_11",
                "А что это за кнопка выросла?"=>"g1_line_12",
                "Ох, сейчас бы поугнетать!"=>"g1_line_13",
                "Вот это вштырило."=>"g1_line_14",
                "Заграница нам поможет!"=>"g1_line_15",
                "А газета?"=>"g1_line_16",
                "Кто не работает, тот не ест."=>"g1_line_17",
                "Виагра?.. В карман."=>"g1_line_18",
                "А если подпрыгнуть?"=>"g1_line_19",
                "Вы тоже до Ленинграда?"=>"g1_line_20",
                "Это уже не портрет. Это симулякр какой-то, мазафака."=>"g1_line_21",
                "Я этот поезд взял."=>"g1_line_22",
                "И что теперь делать? Опа, у меня остались только эти таблетки."=>"g1_line_23",
                "Мне нужны мои шмотки и пукалки."=>"g1_line_24",
                "Я овладею тобой."=>"g1_line_25",
                "А покороче? У меня уже двадцать восьмой."=>"g1_line_26",
                "О, красный соус!"=>"g1_line_27",
                "Спасибо."=>"g1_line_28",
                "Бегите, вы свободны! Вперёд, в светлое будущее!"=>"g1_line_29",
                "Вы не купили билет."=>"g1_line_59",
                "А билет?"=>"g1_line_60",
                "Одежда конфискована."=>"g1_line_61",
                "Повторный проезд — повторная оплата."=>"g1_line_62",
                "Ручная кладь."=>"g1_line_63",
                "Освободите проход!"=>"g1_line_64",
                "Мы добываем. Они считают"=>"g1_line_65",
                "Ключ у него"=>"g1_line_66",
                "Ты только хозяина сменил"=>"g1_line_67",
                "Ты понимаешь, кем ты стал?"=>"g1_line_68",
                "Да."=>"g1_line_69",
                "Ещё!" when Game.Id=="10.15"=>"g1_line_70",
                "Ещё!"=>"g1_line_30",
                "Я теперь гопник?"=>"g1_line_31",
                "Это што, что-то про жрачку?"=>"g1_line_32",
                "Ты не можешь победить меня."=>"g1_line_33",
                "А чай-то с грибом."=>"g1_line_34",
                "Кто ты? Что ты?"=>"g1_line_35",
                "Я — Ленин."=>"g1_line_36",
                "Ты что-то перепутал. Я — настоящий Ленин, мазафака."=>"g1_line_37",
                "А ты уверен, что настоящий? Ты продукт капиталистической пропаганды, симулякр — копия без оригинала. Ты превратил людей в рабов, сам стал буржуа."=>"g1_line_38",
                "А ты думаешь, ты настоящий? Ты продукт коммунистической пропаганды, спаситель человечества, идеал без минусов."=>"g1_line_39",
                "Но если нас не существует, то где настоящий Ленин?"=>"g1_line_40",
                "В любом случае останется только один."=>"g1_line_41",
                "Вы свободны"=>"g1_line_42",
                "Она под кожей"=>"g1_line_43",
                "Вперёд. Это временно"=>"g1_line_44",
                "Сначала доберёмся. А там уж…"=>"g1_line_45",
                "Вперёд, в светлое будущее!"=>"g1_line_46",
                "Свободный труд — самый дешёвый"=>"g1_line_47",
                "Ничего личного. Для общего дела."=>"g1_line_48",
                "Общего? Я сказал — моего."=>"g1_line_49",
                "Рабочих много. Я один."=>"g1_line_50",
                "Деньги есть? А если найду?"=>"g1_line_51",
                "Гоп-стоп"=>"g1_line_52",
                "Абырвалг"=>"g1_line_53",
                "Русы! Мы ждали вас тысячу лет!"=>"g1_line_54",
                "Нефть наша. Плесень ваша."=>"g1_line_55",
                "А это наш тираж."=>"g1_line_56",
                "Я хотел показать, как ты сдохнешь!"=>"g1_line_57",
                "А-а-а-а, сыкотно!"=>"g1_line_58",
                    _=>null
                };
            }
            return Archive!=null&&(Game.Id!="04.07"||Game.Beat==0)?Archive:null;
        }
        bool Metal => Music?.StartsWith("g1_metal_",StringComparison.Ordinal)==true;
        bool SustainedFire=>Game.Streaming&&Game.ShotLeft>0;
        public float ScoreGain {
            get {
                // A wave lifts the metal mix, while a nearly fatal hit leaves space for its warning.
                float gain=Music=="g1_title_rock"?.76f:Music=="g1_rock"?.58f:Metal?(Game.RushActive||Game.RivalActive||Game.MoldHunt?.65f:.56f):.40f;
                if(Metal&&!Game.RivalActive&&!Game.Talking&&!Game.CombatTelegraph&&Game.Life>Game.MaxLife*.4f)
                    gain=Math.Min(.76f,gain+(Game.Chain>=10?.087f:Game.Chain>=5?.045f:0));
                if(Game.Active&&Game.Life<=Game.MaxLife*.32f)gain*=.84f;
                if(Game.CombatTelegraph)gain*=.70f;
                return gain*(SustainedFire?.82f:1f);
            }
        }
        public float EffectGain(string cue,bool speaking) => cue switch{
            "g1_fx_train" or "g1_fx_clock" => speaking ? .12f : .32f,
            "g1_fx_wilhelm" => speaking ? .19f : .51f,
            "g1_fx_crash" => speaking ? .19f : Game.CombatTelegraph ? .34f : Game.ArmedMold ? .59f : .49f,
            "g1_fx_roll0" or "g1_fx_roll1" => speaking ? .135f : Game.CombatTelegraph ? .25f : SustainedFire ? .37f : .48f,
            "g1_pistol" => speaking ? .19f : Game.CombatTelegraph ? .39f : SustainedFire ? .42f : .61f,
            "g1_mosin" or "g1_obrez" => speaking ? .21f : Game.CombatTelegraph ? .43f : SustainedFire ? .48f : .68f,
            "g1_reload_obrez" or "g1_reload_pistol" or "g1_reload_mosin" or "g1_reload_maxim" or "g1_reload_ready" => speaking ? .16f : .46f,
            "g1_fx_swarmL" or "g1_fx_swarmR" => speaking ? .16f : .47f,
            "g1_fx_pile" => speaking ? .18f : .46f,
            "g1_fx_fist" => speaking ? .39f : .84f,
            "g1_fx_crush" => speaking ? .25f : .56f,
            "g1_fx_pulse" => speaking ? .44f : .89f,
            "g1_fx_grunt" or "g1_fx_hurt" or "g1_fx_yell" or "g1_fx_effort" => speaking ? .10f : .39f,
            "g1_fx_shatter" or "g1_fx_whistle" => speaking ? .18f : .46f,
            "g1_coin" => speaking ? .055f : .18f,
            "g1_fx_bell" => speaking ? .09f : .28f,
            "g1_foe_hit" or "g1_foe_down" => speaking ? .10f : SustainedFire ? .24f : .39f,
            "g1_fx_hiss" or "g1_fx_howl" or "g1_fx_snarl" => speaking ? .27f : .54f,
            "g1_fx_splat" => speaking ? .16f : Game.ArmedMold?.53f:.43f,
            // The drum transients overlap the start of the King's lines. Keep them ahead of the guns.
            "g1_caution" or "g1_turn" => speaking ? .65f : 1,
            "g1_player_hit" or "g1_boss_oil" => 1,
            _ when speaking => .32f,
            _ when Metal => .54f,
            _ => 1
        };
        int padLast,padIndex;
        bool padActive;
        public void MouseMoved()=>padActive=false;
        internal StageMark PadSelection(List<StageMark> marks,int offset=0)
        {
            if(Game.StreetOpen||!padActive||Screen!=null||!(Game.PanelOpen||Game.Flow.Campaign.NeedsIntroChoice||Game.Id=="03.05"))return null;
            int start=marks.FindIndex(m=>m.action=="close"&&m.w==1280);
            var choices=new List<StageMark>();
            for(int i=Math.Max(0,start);i<marks.Count;i++){
                var m=marks[i];
                if(string.IsNullOrEmpty(m.action)||m.action=="panel"||m.action=="close"||m.action.StartsWith("chapter"))continue;
                choices.Add(m);
            }
            if(choices.Count==0)return null;
            padIndex=(Math.Min(padIndex,choices.Count-1)+offset+choices.Count)%choices.Count;
            return choices[padIndex];
        }

        bool blockHeldFire;
        // Standard gamepad layout. Each host maps its physical device to the same button order.
        public void Frame(float dt,int axis,string key,string click,float x,float y,bool pointer,
            int buttons,float lx,float ly,float rx,float ry,
            bool runHeld=false,bool fireHeld=false,bool mouseHeld=false)
        {
            // A diagonal run must not spend health on a deal or trigger a slide.
            bool menu=Screen!=null||Game.PanelOpen||Game.Flow.Campaign.NeedsIntroChoice||Game.Id=="03.05";
            bool vertical=Math.Abs(ly)>Math.Abs(lx);
            if(lx<-.45f)buttons|=1<<14;
            if(lx>.45f)buttons|=1<<15;
            if(menu&&ly<-.45f)buttons|=1<<12;
            if(ly>.45f&&(menu||vertical&&ly>.7f))buttons|=1<<13;
            int edge=buttons&~padLast;
            padLast=buttons;
            bool stick=rx*rx+ry*ry>.12f;
            bool Press(int n)=>(edge&(1<<n))!=0;
            bool Held(int n)=>(buttons&(1<<n))!=0;
            bool riding=Game.Mounted;
            bool trigger=fireHeld||mouseHeld||Held(7)||Held(2)||riding&&Held(5);
            if(!trigger)blockHeldFire=false;
            else if(!CanAim||key=="pause"||click=="pause"||key=="close"||key=="bag"||key=="store")blockHeldFire=true;
            bool sprint=CanAim&&(runHeld||Held(5))&&Game.Chapter!=11;
            if(!sprint||axis!=0)Game.TravelDirection=axis;
            else if(Game.TravelDirection==0)Game.TravelDirection=Game.Facing;
            Game.SprintHeld=sprint;
            bool repeat=CanAim&&trigger&&!blockHeldFire;
            bool ram=false;
            if(riding&&CanAim){
                // A third input lane keeps F/RB independent of jump, switch and trigger.
                ram=!blockHeldFire&&(fireHeld||Held(5)||key=="fire"||click=="fire");
                if(key=="fire")key=null;
                if(click=="fire")click=null;
                repeat=repeat&&(mouseHeld||Held(7)||Held(2));
                if(repeat&&mouseHeld&&pointer&&click==null)click="aim";
            }
            Game.Streaming=repeat;
            if(repeat&&click==null&&key!="fire"){
                if(mouseHeld&&pointer)click="aim";
                else if(fireHeld&&!riding){click="fire";pointer=false;}
            }
            if(Screen==null&&Game.PanelOpen&&!Game.StreetOpen&&!Game.CellarOpen&&
                (key=="up"||key=="down"||key=="left"||key=="right"||key=="next")){
                padActive=true;
                var pick=PadSelection(SliceStage.Compose(Game),key=="next"?0:key=="up"||key=="left"?-1:1);
                if(key=="next"&&pick!=null)Advance(dt,0,pick.action,null,0,0,false);
                return;
            }
            if(key!=null||click!=null||axis!=0)padActive=false;
            else if(stick||buttons!=0)padActive=true;
            if(!padActive){
                if(sprint&&axis==0)axis=Game.TravelDirection;
                Advance(dt,axis,key,click,x,y,pointer,repeat,ram);return;
            }
            var g=Game;
            int move=(Held(15)?1:0)-(Held(14)?1:0);
            string direction=Press(12)?"up":Press(13)?"down":Press(14)?"left":Press(15)?"right":null;
            bool confirm=Press(0),cancel=Press(1);
            string cmd=null;
            if(Screen!=null){
                cmd=cancel||Press(9)?"close":confirm?"next":direction;
            }else if(g.Lost||g.Flow.Done){
                if(confirm)cmd=g.Lost?"retry":"restart";
                else if(Press(9))cmd="pause";
            }else if(g.PanelOpen||g.Flow.Campaign.NeedsIntroChoice||g.Id=="03.05"){
                if(cancel||Press(9))cmd="close";
                else if(g.StreetOpen&&confirm)cmd="next";
                else if(direction!=null||confirm){
                    var target=PadSelection(SliceStage.Compose(g),direction==null?0:direction=="up"||direction=="left"?-1:1);
                    if(confirm)cmd=target?.action;
                }
            }else{
                padIndex=0;
                pointer=stick;
                if(stick){
                    float length=(float)Math.Sqrt(rx*rx+ry*ry);
                    x=Math.Max(1,Math.Min(1279,g.X+rx/length*280));
                    y=Math.Max(78,Math.Min(620,g.StickAimY+ry/length*280));
                }
                if(Press(9))cmd="pause";
                else if(Press(3)&&g.CanSkip)cmd="skip";
                else if(Press(2)&&g.StreetHere!=null&&g.StreetNearby(g.StreetHere)!=SliceGame.StreetSpot.None)cmd="secret";
                else if(Press(12)&&g.Tempted)cmd="deal";
                else if(Press(12)&&g.DoubleEnabled)cmd="pounce";
                else if(Press(11))cmd="mutation";
                else if(Press(8))cmd="stats";
                else if(Press(4))cmd="bag";
                else if(Press(10))cmd="store";
                else if(Press(6)||g.Id=="03.10"&&confirm)cmd="turbo";
                else if(Press(3))cmd="switch";
                else if(!riding&&Press(5))cmd="dash";
                else if(cancel||Press(13))cmd="slide";
                else if(confirm)cmd=g.OnRoad||g.Arena?"jump":"next";
                else if(Press(2)&&(g.Id=="02.09"||g.WhiteMarch))cmd="secret";
                if(!blockHeldFire&&cmd!="secret"&&(Held(7)||Held(2)&&g.Id!="02.09"&&!g.WhiteMarch)&&cmd!="pause")click=stick?"aim":riding?"weapon":"fire";
                if(sprint){
                    if(move!=0)g.TravelDirection=move;
                    else move=g.TravelDirection;
                }
                Advance(dt,move,cmd,click,x,y,stick,repeat,ram);
                return;
            }
            Advance(dt,0,cmd,null,0,0,false);
        }
    }

    public sealed partial class SliceStage
    {
        void Records(GameSession s)
        {
            Box(0,0,1280,720,"100D0ADD");
            Box(208,79,864,562,Gold);
            Box(211,82,858,556,Soot);
            Box(211,82,858,79,SupplyRed,"ДОСЬЕ   /   ДОСТИЖЕНИЯ",29);
            Box(235,168,810,55,null,"Победы   "+s.Victories+"     •     Поражения   "+s.Deaths+
                "     •     Лучшая серия   ×"+s.BestChain+"     •     Уровень   "+s.BestLevel,19,Gold);
            string[] names={"Первый отпор","Тройной удар","Чай с грибом","Ударник","Конец монополии","Собкор","Подпольщик","Мастер","Два росчерка","Второй круг"};
            string[] tasks={"Победить первого заражённого","Победить троих в одной серии","Выпить чай у Ибрагима","Достичь третьего уровня","Победить РОТшильда","Подобрать газету","Открыть тайник","Освоить специализацию","Дойти до финала","Начать новую игру +"};
            for(int i=0;i<10;i++){
                int y=221+i*34;
                bool won=(s.Achievements&(1<<i))!=0;
                Box(241,y,798,31,won?SupplyPaper:"372D25");
                Box(241,y,56,31,won?SupplyRed:DarkBrass,won?"★":"·",27,Gold);
                Box(300,y,275,31,null,names[i],17,won?Black:Ivory);
                Box(574,y,458,31,null,tasks[i],16,won?SupplyMuted:Cream);
            }
            Box(409,563,462,51,Gold,"Esc    /    Назад",21,Black,"close");
        }
        void PadCursor(GameSession s)
        {
            var m=s.PadSelection(marks);
            if(m==null)return;
            Box(m.x,m.y,m.w,4,Gold);Box(m.x,m.y+m.h-4,m.w,4,Gold);
            Box(m.x,m.y,4,m.h,Gold);Box(m.x+m.w-4,m.y,4,m.h,Gold);
        }
    }
}
