using System;
using System.Globalization;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal bool Exhibition {get;private set;}
        internal bool Sparring {get;set;}
        internal int Wounds=>wounds;
        internal int Knockdowns {get;private set;}
        internal bool WonBout => Exhibition && (Id=="04.07" || (Chapter==5?EngineHP==0:
            Chapter>=9&&Enemies.Length==1&&Enemies[0].Health==0));

        // Construct a fresh combat encounter without replaying cutscenes or issuing campaign rewards.
        internal void EnterBout(int index)
        {
            string id=index switch{1=>"04.06",2=>"05.03",3=>"09.02",4=>"10.08",5=>"11.06",_=>throw new ArgumentOutOfRangeException(nameof(index))};
            if(!Flow.RestoreCheckpoint(id,index<=2?"mosin":"maxim",false,false))
                throw new InvalidOperationException("Сцена реванша недоступна: "+id);
            Exhibition=true;
            ResetStage();
            Life=MaxLife;
            if(index==1){BeginBattle(false);return;}
            WorldX=index==2?TrackStart:LastStart(id);
            StartRoad();
            if(index==2){
                Enemies=Array.Empty<Foe>();
                EngineTime=.001f;
            }
        }
    }

    public sealed partial class GameSession
    {
        static readonly string[] BillOptions={"bout1","bout2","bout3","bout4","bout5","marathon","close"};
        static readonly string[] ReadyOptions={"fight","drill","bill"};
        static readonly string[] SeriesReady={"fight","bill"};
        static readonly string[] MatchPause={"resume","replay","bill"};
        static readonly string[] Scores={"replay","bill"};
        static readonly string[] SeriesScores={"following","replay","bill"};
        const int TimeLimit=3600000;
        readonly int[] best=new int[18], classic=new int[18];
        internal int ClassicMs(int index)=>classic[Difficulty*6+index-1];
        SliceGame parked;
        double roundSeconds;
        readonly int[] splits=new int[5];
        int previousMs;
        internal int SplitMs(int bout)=>splits[bout-1];
        internal int PriorBestMs {get;private set;}
        internal bool Drill=>InMatch&&Game.Sparring;
        internal int RoundHits=>Game.Wounds;
        internal string FightKey(int index)=>padActive ? index switch{
            0=>"←",1=>"→",2=>"A",3=>"B",4=>"RB",5=>Bout==5?"RB":"RT",7=>"Y",8=>"LT",_=>""
        } : KeyName(Bindings[index]);
        internal bool InMatch=>parked!=null;
        internal int Bout {get;private set;}
        internal bool Series {get;private set;}
        internal bool RoundWon {get;private set;}
        internal bool NewBest {get;private set;}
        internal int RoundMs=>Math.Min(TimeLimit,(int)Math.Round(roundSeconds*1000));
        internal int TotalMs=>previousMs+RoundMs;
        internal int BestMs(int index)=>best[Difficulty*6+index-1];
        internal static string ClockText(int milliseconds)=>milliseconds<=0?"—":
            FormattableString.Invariant($"{milliseconds/60000:00}:{milliseconds/1000%60:00}.{milliseconds/100%10}");

        void LoadTimes(string field){
            // Pre-16 records belong to the shorter fights. Preserve them without setting an impossible target.
            var seasons=field.Split('~');
            ReadTimes(seasons[0],classic);
            if(seasons.Length==2)ReadTimes(seasons[1],best);
        }
        static void ReadTimes(string field,int[] records){
            var times=field.Split(',');
            if(times.Length!=records.Length)return;
            for(int i=0;i<times.Length;i++)
                if(int.TryParse(times[i],NumberStyles.None,CultureInfo.InvariantCulture,out int ms)&&ms>0&&ms<=TimeLimit*(i%6==5?5:1))
                    records[i]=ms;
        }
        void ReadyBout(int index,bool series,int bank=0){
            var next=new SliceGame(data){Difficulty=Difficulty};
            next.EnterBout(index);
            if(!InMatch)parked=Game;
            Game=next;
            Bout=index; Series=series;
            if(!series||index==1)Array.Clear(splits,0,splits.Length);
            PriorBestMs=BestMs(series?6:index);
            previousMs=bank;roundSeconds=0;
            RoundWon=NewBest=false;
            lastCue=null;sounds=new Soundscape();sounds.Sample(next);
            Show("ready","fight");
        }
        void LeaveBout(){
            Game=parked;parked=null;
            Show("bill",Series?"marathon":"bout"+Bout);
        }
        void RestartBout(){
            bool repeat=Drill;
            ReadyBout(Series?1:Bout,Series);
            if(repeat){Game.Sparring=true;Show(null);}
        }
        void MatchStep(float dt){
            if(dt>0&&!float.IsInfinity(dt))roundSeconds+=Math.Min(.25f,dt);
            bool timedOut=RoundMs>=TimeLimit;
            RoundWon=!Game.Lost&&!timedOut&&Game.WonBout;
            if(RoundWon&&Game.Closing>0)return;
            if(!RoundWon&&!Game.Lost&&!timedOut)return;
            bool next=Series&&RoundWon&&Bout<5;
            splits[Bout-1]=RoundMs;
            if(RoundWon&&!next&&!Drill){
                int index=Series?6:Bout;
                int ms=Math.Max(1,TotalMs);
                if(BestMs(index)==0||ms<BestMs(index)){
                    best[Difficulty*6+index-1]=ms;
                    NewBest=true; Store();
                }
            }
            Show("score",next?"following":"replay");
            Audio=RoundWon?"g1_coin":null;
        }

        bool BoutMenu(string k){
            if(Screen=="home"&&k=="bill"){Show("bill","bout1");return true;}
            if(Screen=="bill"){
                int ix=Array.IndexOf(BillOptions,k);
                if(ix>=0&&ix<5)ReadyBout(ix+1,false);
                else if(k=="marathon")ReadyBout(1,true);
                else if(k=="close")Show("home","bill");
                return true;
            }
            if(!InMatch)return false;
            if(k=="bill"||k=="close"&&Screen!="matchPause"){LeaveBout();return true;}
            if(Screen=="ready"&&k=="drill"&&!Series){Game.Sparring=true;Show(null);}
            else if(Screen=="ready"&&k=="fight"||Screen=="matchPause"&&(k=="resume"||k=="close"))Show(null);
            else if(k=="replay"&&(Screen=="score"||Screen=="matchPause"))RestartBout();
            else if(Screen=="score"&&k=="following"&&Series&&RoundWon&&Bout<5)ReadyBout(Bout+1,true,TotalMs);
            return true;
        }
    }

    public sealed partial class SliceStage
    {
        static readonly string[] BoutAdvice={
            "Когда появится щит, включите турбо\nи бегите вправо до столкновения.",
            "Следите за свистком. Перепрыгните поезд\nили используйте подскок на сближении.",
            "Перепрыгните волну от хвоста.\nСмотрите, куда падают обломки.",
            "Пропустите семечки над головой.\nДля этого вовремя уйдите в подкат.",
            "Стреляйте на ходу и меняйте оружие.\nНа сближении добавьте таран."
        };

        void BoutOverlay(GameSession s){
            if(s.Screen=="bill"){Playbill(s);return;}
            if(s.Screen=="score"){Scorecard(s);return;}
            bool pause=s.Screen=="matchPause";
            Box(0,0,1280,720,"170F0AC2");
            Box(111,128,1058,464,BillInk);
            Box(116,133,1048,454,BillPaper);
            Box(129,146,1022,428,BillInk);
            BillPortrait(s.Bout,138,155,410,410);
            Box(559,155,582,61,BillRed,pause?"ПАУЗА    /    "+GameSession.ClockText(s.RoundMs):
                s.Series?"СЕРИЯ   /   БОЙ  "+s.Bout+"  ИЗ  5":"ОДИНОЧНЫЙ БОЙ",23,BillIvory);
            Box(561,226,579,67,null,BillNames[s.Bout-1].ToUpperInvariant(),39,BillGold);
            Box(566,296,569,83,null,BoutAdvice[s.Bout-1],22,BillIvory);
            string Key(int i)=>s.FightKey(i);
            string tip=s.Bout switch{
                1=>Key(8)+"   Турбо       "+Key(1)+"   Вправо",2=>Key(8)+"   Подскок       "+Key(2)+"   Прыжок",
                3=>Key(2)+"   Прыжок",4=>Key(3)+"   Подкат",_=>Key(2)+"   Прыжок"};
            string controls=s.Bout==5?(Key(5)=="RB"?"RT":"ЛКМ")+"  Огонь     "+Key(7)+"  Смена     "+Key(5)+"  Таран     "+tip
                :Key(5)+"   Атака      "+tip;
            Box(575,394,550,48,BillTeal,controls,19,BillIvory);
            void Control(int x,int w,string action,string label){
                bool hot=s.Selection==action;
                Box(x,474,w,67,hot?BillGold:"564335",label,20,hot?BillInk:BillIvory,action);
            }
            if(!pause&&!s.Series){
                Control(576,166,"fight","Начать бой");
                Control(752,187,"drill","Тренировка");
                Control(949,175,"bill","К афише");
                Box(559,542,582,30,null,"Тренировка   /   Темп 75 %   ·   Автолечение   ·   Вне зачёта",16,BillIvory);
                return;
            }
            Control(576,pause?166:311,pause?"resume":"fight",pause?"Продолжить":"Начать бой");
            if(pause)Control(752,187,"replay",s.Series?"Серия заново":"Сначала");
            Control(pause?949:897,pause?175:227,"bill","К афише");
        }
        static float TrainLead(float gap,float cycle,float starts,float ends,float rate){
            if(gap<=0)return 0;
            // RoofStep covers 870 units in 1.2 seconds of the engine cycle.
            float contact=Math.Max(cycle,starts)+gap/725f;
            return contact<ends?(contact-cycle)/rate:0;
        }

        static float HazardLead(float gap,float hazardSpeed,float cartSpeed,float cartTravel){
            float moving=gap/(hazardSpeed+cartSpeed);
            return moving*cartSpeed<=cartTravel?moving:(gap-cartTravel)/hazardSpeed;
        }

        // Time to contact is measured in simulation seconds, so the warning slows with the drill.
        internal static (string prompt,int key,float lead) Lesson(GameSession s)=>Lesson(s.Game,s.Bout);
        static (string prompt,int key,float lead) Lesson(SliceGame g,int bout){
            const int jump=2, slide=3, attack=5;
            if(bout==1){
                if(g.Mushroom)return ("Таран вправо",1,0);
                if(g.CanTransform)return ("Щит! Включай турбо",8,0);
                if(g.OilFlight>0&&g.Grounded&&
                   (Math.Abs(g.WarningX-g.X)<148||g.PairedOil&&Math.Abs(g.SecondOilX-g.X)<148))
                    return ("Нефть · прыжок",jump,g.OilFlight);
                if(g.Shield){
                    float waveX=g.WaveWarning>0?SliceGame.WaveStart:g.WaveX;
                    float gap=waveX-SliceGame.WaveHalfWidth-g.X;
                    float wave=g.WaveWarning+gap/960f;
                    if(gap>=0&&wave>0&&g.Grounded)return ("Волна · прыжок",jump,wave);
                    return ("Жди заряда турбо",-1,0);
                }
            }
            if(bout==2&&g.EngineAlive&&g.Grounded){
                float t=g.CycleTime;
                float rate=g.EngineRate;
                const float turn=3.6f;
                if(t>=1.53f&&t<turn){
                    float lead=TrainLead(g.EngineWorld-g.WorldX-96,t,2.4f,turn,rate);
                    if(lead>0)return ("Поезд · прыжок",jump,lead);
                }
                if(g.ReturnArmed&&t>=3.02f&&t<4.8f){
                    float returnX=t<turn?SliceGame.TrackStart-100:g.EngineWorld;
                    float lead=TrainLead(g.WorldX-returnX-96,t,turn,4.8f,rate);
                    if(lead>0)return ("Назад! Прыжок",jump,lead);
                }
                if(g.PassengerTime>.1f&&g.PassengerTime<1.26f&&g.CanSlide)
                    return ("Пассажир · подкат",slide,(1.26f-g.PassengerTime)/rate);
            }
            if(bout>=3){
                float eta=float.MaxValue;
                int kind=-1;
                float cartSpeed=bout==5?154+329*g.CartSpeed:0;
                float cartTravel=bout==5?Math.Max(0,g.CartLimit-g.WorldX):0;
                foreach(var h in g.Hazards){
                    if(h.cleared||h.dx==0||h.dx>0&&bout!=4)continue;
                    float gap=(h.x-g.WorldX)*(h.dx<0?1:-1)-(h.kind==3?77:49);
                    if(gap<0)continue;
                    float lead=HazardLead(gap,Math.Abs(h.dx),cartSpeed,cartTravel);
                    if(lead<eta){eta=lead;kind=h.kind;}
                }
                if(eta<1.25f){
                    if(kind==0&&g.Grounded)return ("Хвост · прыжок",jump,eta);
                    if((kind==2||kind==3)&&g.CanSlide)return ("Семечки · подкат",slide,eta);
                    if(kind==SliceGame.CartSkid&&g.Grounded)return ("Занос · прыжок",jump,eta);
                    if(kind==4&&g.Ram<=0)return ("Сбей тараном",attack,eta);
                }
                if(bout==3)foreach(var h in g.Hazards)
                    if(h.kind==1&&Math.Abs(h.x-g.WorldX)<65&&h.y<560)
                        return ("Обвал · в сторону",g.WorldX>h.x?1:0,0);
                if(bout==5){
                    if(g.Ram>0)return ("Разгоняйся",1,0);
                    if(!g.MedusaInReach)return ("Догони колесницу",1,0);
                    return (g.CounterReady?"Ответный таран":"Таран",attack,0);
                }
            }
            return (g.CounterReady?"Контрудар!":"Атакуй",attack,0);
        }

        static float DefenseWindow(int key)=>key==3?.22f:.34f;
        void DrillPanel(GameSession s){
            var g=s.Game;
            var (prompt,key,lead)=Lesson(s);
            float window=DefenseWindow(key);
            bool waiting=lead>window;
            Box(92,85,220,38,BillTeal,"ТРЕНИРОВКА    75 %",17,BillIvory);
            Box(28,127,284,28,BillInk,"Попадания по тебе   "+s.RoundHits+"     /     Ответы   "+s.Game.CounterHits,15,BillIvory);
            string hue=waiting?BillGold:lead>0?BillRed:BillTeal;
            Box(28,155,284,44,BillInk);
            if(key>=0)Box(31,158,56,38,hue,s.FightKey(key),19,waiting?BillInk:BillIvory,literal:true);
            Box(key<0?28:88,155,key<0?284:224,44,null,prompt,19,BillIvory);
            if(lead>0)Box(28,199,284*Math.Max(.03f,1-lead/1.5f),5,hue);
            if(s.Bout==4&&key==3||s.Bout==1&&g.Shield){
                string help=s.Bout==4?(waiting?"Красная метка — жми "+s.FightKey(3):"Сейчас! Подкат под залп"):
                    g.Mushroom?"Держи "+s.FightKey(1)+" до столкновения":
                    g.CanTransform?"Турбо, затем держи "+s.FightKey(1):g.Charge>=1?"Отпусти огонь перед тараном":"Перепрыгивай нефтяной вал";
                Box(28,206,284,30,BillInk,help,16,BillGold,literal:true);
            }
        }
        void MatchWatch(GameSession s){
            if(s.Drill){
                if(!s.Game.PanelOpen&&!s.Game.WonBout)DrillPanel(s);
                return;
            }
            Box(92,85,220,38,BillInk,s.Series?"БОЙ "+s.Bout+" / 5    "+GameSession.ClockText(s.TotalMs):
                "ВРЕМЯ    "+GameSession.ClockText(s.RoundMs),18,BillGold);
            if(s.Series)Box(28,130,284,32,BillInk,"Сначала   /   вся серия",16,BillIvory);
        }
    }
}
