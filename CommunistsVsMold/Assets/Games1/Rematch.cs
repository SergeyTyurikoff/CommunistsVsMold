using System;
using System.Globalization;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal bool Exhibition {get;private set;}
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
        static readonly string[] ReadyOptions={"fight","bill"};
        static readonly string[] MatchPause={"resume","replay","bill"};
        static readonly string[] Scores={"replay","bill"};
        static readonly string[] SeriesScores={"following","replay","bill"};
        const int TimeLimit=3600000;
        readonly int[] best=new int[18], classic=new int[18];
        internal int ClassicMs(int index)=>classic[Difficulty*6+index-1];
        SliceGame parked;
        double roundSeconds;
        int previousMs;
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
            previousMs=bank;roundSeconds=0;
            RoundWon=NewBest=false;
            lastCue=null;sounds=new Soundscape();sounds.Sample(next);
            Show("ready","fight");
        }
        void LeaveBout(){
            Game=parked;parked=null;
            Show("bill",Series?"marathon":"bout"+Bout);
        }
        void RestartBout()=>ReadyBout(Series?1:Bout,Series);
        void MatchStep(float dt){
            if(dt>0&&!float.IsInfinity(dt))roundSeconds+=Math.Min(.25f,dt);
            bool timedOut=RoundMs>=TimeLimit;
            RoundWon=!Game.Lost&&!timedOut&&Game.WonBout;
            if(RoundWon&&Game.Closing>0)return;
            if(!RoundWon&&!Game.Lost&&!timedOut)return;
            bool next=Series&&RoundWon&&Bout<5;
            if(RoundWon&&!next){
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
            if(Screen=="ready"&&k=="fight"||Screen=="matchPause"&&(k=="resume"||k=="close"))Show(null);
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
            "Колесница разгоняется сама.\nТаран сработает, когда Медуза приблизится."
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
            string Key(int i)=>GameSession.KeyName(s.Bindings[i]);
            string tip=s.Bout switch{
                1=>Key(8)+"   Турбо       "+Key(1)+"   Вправо",2=>Key(8)+"   Подскок       "+Key(2)+"   Прыжок",
                3=>Key(2)+"   Прыжок",4=>Key(3)+"   Подкат",_=>Key(2)+"   Прыжок"};
            Box(575,394,550,48,BillTeal,Key(5)+"   "+(s.Bout==5?"Таран":"Атака")+"      "+tip,19,BillIvory);
            void Control(int x,int w,string action,string label){
                bool hot=s.Selection==action;
                Box(x,474,w,67,hot?BillGold:"564335",label,20,hot?BillInk:BillIvory,action);
            }
            Control(576,pause?166:311,pause?"resume":"fight",pause?"Продолжить":"Начать бой");
            if(pause)Control(752,187,"replay",s.Series?"Серия заново":"Сначала");
            Control(pause?949:897,pause?175:227,"bill","К афише");
        }
        void MatchWatch(GameSession s){
            Box(92,85,220,38,BillInk,s.Series?"БОЙ "+s.Bout+" / 5    "+GameSession.ClockText(s.TotalMs):
                "ВРЕМЯ    "+GameSession.ClockText(s.RoundMs),18,BillGold);
            if(s.Series)Box(28,130,284,32,BillInk,"Сначала   /   вся серия",16,BillIvory);
        }
    }
}
