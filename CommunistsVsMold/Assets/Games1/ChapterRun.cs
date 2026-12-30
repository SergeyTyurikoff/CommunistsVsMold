using System;

namespace Kommunisty.Games1
{
    // One chapter uses its own world and sound state. The live campaign can be midway
    // through a jump, so returning must not reconstruct it from a checkpoint.
    public sealed partial class GameSession
    {
        static readonly string[] RunPause={"resume","journal","runAgain","route"};
        static readonly string[] RunResults={"runAgain","route"};
        sealed class ReturnPoint
        {
            internal SliceGame World;
            internal Soundscape Sounds;
            internal string Cue, SaveNotice;
            internal float Cut;
            internal int Cursor, Tab, Folio;
            internal string BookOrigin;
        }
        ReturnPoint campaignReturn;
        readonly int[] runBest=new int[36];
        double runSeconds;
        internal bool InPractice=>campaignReturn!=null;
        internal bool PracticeMode {get;private set;}
        internal int RoutePage {get;private set;}=1;
        internal int RouteOrders {get;private set;}
        internal int RunKills,RunDeaths,RunChain,RunPrior;
        internal int RunMs=>(int)Math.Min(int.MaxValue,Math.Round(runSeconds*1000));
        internal bool SleepRoute=>Game.Id=="01.04"&&Game.Flow.Done;
        internal int RouteCount(int chapter){
            int count=0;
            foreach(var scene in data.scenes)if(SliceGame.ChapterOf(scene.id)==chapter)count++;
            return count;
        }
        void SetFocus(string key){
            focus=key;
            if(Screen!="chapters")return;
            int index=Array.IndexOf(Chapters,key);
            if(index>=0&&index<12)RoutePage=index+1;
        }
        void OpenRoute(){
            back=Screen;
            PracticeMode=Saved||back=="pause";
            RoutePage=Saved?SliceGame.ChapterOf(SavedScene):1;
            RouteOrders=0;
            if(back=="pause")RouteOrders=Game.OrderMask;
            else if(Saved){
                var saved=new SliceGame(data){Difficulty=Difficulty};
                if(saved.RestoreCheckpoint(checkpoint))RouteOrders=saved.OrderMask;
            }
            Show("chapters",Chapters[RoutePage-1]);
        }
        void StartRun(){
            var next=CreateGame(Chapters[RoutePage-1]);
            if(next==null||next.Chapter!=RoutePage)return;
            campaignReturn??=new ReturnPoint{World=Game,Sounds=sounds,Cue=lastCue,Cut=CutLeft,SaveNotice=ManualSaveNotice,
                Cursor=padIndex,Tab=tab,Folio=folio,BookOrigin=returnTo};
            Game=next;
            // Do not initialise a road or grant an item from the following chapter.
            Game.Flow.LastPracticeScene=Array.FindLast(data.scenes,scene=>SliceGame.ChapterOf(scene.id)==RoutePage).id;
            lastCue=null;CutLeft=0;padIndex=0;
            sounds=new Soundscape();sounds.Sample(Game);
            runSeconds=0;RunKills=RunDeaths=RunChain=0;
            RunPrior=runBest[Difficulty*12+RoutePage-1];
            Show(null);
        }
        void ReturnToRoute(){
            var p=campaignReturn;
            Game=p.World;sounds=p.Sounds;lastCue=p.Cue;CutLeft=p.Cut;
            ManualSaveNotice=p.SaveNotice;
            tab=p.Tab;folio=p.Folio;returnTo=p.BookOrigin;padIndex=p.Cursor;
            campaignReturn=null;
            Show("chapters",Chapters[RoutePage-1]);
        }
        void RunMenu(string key){
            if(key=="route"||key=="close"&&Screen=="chapterResult"){ReturnToRoute();return;}
            if(key=="runAgain"){StartRun();return;}
            if(Screen!="chapterPause")return;
            if(key=="resume"||key=="close")Show(null);
            if(key=="journal")OpenBook();
        }
        static bool IsJump(string key)=>key=="restart"||key!=null&&key.StartsWith("chapter",StringComparison.Ordinal);
        void RunStep(float dt,int before,bool dead,bool panel){
            if(!panel&&!Game.PanelOpen&&!dead&&dt>0&&dt<1)runSeconds+=Math.Min(.25f,dt);
            RunKills+=Math.Max(0,Game.Defeated-before);
            RunChain=Math.Max(RunChain,Game.Chain);
            if(!dead&&Game.Lost)RunDeaths++;
            // Let the sleep joke and the final blackout play until the player dismisses them.
            if(Game.Flow.Done&&!SleepRoute&&!AtEnding)FinishRun();
        }
        void FinishRun(){
            if(!SleepRoute&&RunMs>0&&(RunPrior==0||RunMs<RunPrior))
                runBest[Difficulty*12+RoutePage-1]=RunMs;
            Show("chapterResult","route");
        }
    }

    // Two independent chapter-practice worlds advance from one shared frame.
    // This is a local race, not a shared-world co-op or a hotseat mode.
    internal struct CompetitiveInput
    {
        internal int Axis { get; set; }
        internal int Buttons { get; set; }
        internal string Key { get; set; }
        internal float Lx { get; set; }
        internal float Ly { get; set; }
        internal float Rx { get; set; }
        internal float Ry { get; set; }
        internal bool Run { get; set; }
        internal bool Fire { get; set; }
    }

    internal sealed class CompetitiveMatch
    {
        internal const int Chapter=6;
        internal const float Limit=240;
        internal static bool TryLaunch(string[] args,bool manual,out bool launch){
            const string flag="-games1-competitive";launch=false;
            for(int i=1;i<args.Length;i++){
                string arg=args[i], normalized=arg.StartsWith("--",StringComparison.Ordinal)?arg.Substring(1):arg;
                if(!normalized.Equals(flag,StringComparison.OrdinalIgnoreCase)&&!normalized.StartsWith(flag+"=",StringComparison.OrdinalIgnoreCase))continue;
                if(arg!=flag||launch)return false;
                launch=true;
            }
            return !launch||!manual&&Array.IndexOf(args,"-games1-check")<0;
        }
        internal sealed class Side
        {
            internal readonly GameSession Session;
            internal int Points;
            internal float? FinishedAt;
            internal Side(CampaignData data){
                Session=new GameSession(data);
                void Choose(string key)=>Session.Advance(0,0,key,null,0,0,false);
                Choose("chapters");Choose("mode");Choose("chapter6");
                if(!Session.InPractice||Session.Game.Chapter!=Chapter||Session.Screen!=null)
                    throw new InvalidOperationException("Competitive chapter setup failed");
            }
        }
        internal readonly Side Left,Right;
        readonly int sceneCount;
        internal float Elapsed {get;private set;}
        internal bool Paused {get;set;}
        internal bool Ended=>Elapsed>=Limit||Left.FinishedAt.HasValue&&Right.FinishedAt.HasValue;
        // -1 left, +1 right, 0 tie. Finish order, then furthest progress, kills, fewer deaths.
        internal int Leader=>Compare(Left,Right);
        internal CompetitiveMatch(CampaignData data){
            Left=new Side(data);Right=new Side(data);
            foreach(var scene in data.scenes)if(SliceGame.ChapterOf(scene.id)==Chapter)sceneCount++;
            if(sceneCount==0)throw new InvalidOperationException("Competitive chapter missing");
        }
        internal void Step(float dt,CompetitiveInput left,CompetitiveInput right){
            if(Paused||Ended||float.IsNaN(dt)||float.IsInfinity(dt)||dt<0)return;
            float tick=Math.Min(Math.Min(.25f,dt),Limit-Elapsed);
            Elapsed+=tick;
            Advance(Left,left,tick);Advance(Right,right,tick);
        }
        void Advance(Side side,CompetitiveInput input,float tick){
            if(side.FinishedAt.HasValue)return;
            var s=side.Session;
            s.Frame(tick,input.Axis,input.Key,null,0,0,false,input.Buttons,
                input.Lx,input.Ly,input.Rx,input.Ry,input.Run,input.Fire);
            // Deliberately discard any in-memory snapshot; there is no persistence host.
            s.TakeSave();
            var g=s.Game;
            if(g.Flow.Done||s.Screen=="chapterResult"){
                side.FinishedAt=Elapsed;side.Points=1000;return;
            }
            int line=int.Parse(g.Id.Substring(3,2));
            float fraction=g.OnRoad&&g.Goal>220?Math.Max(0,Math.Min(.999f,(g.WorldX-220)/(g.Goal-220))):0;
            int points=(int)(1000*(line-1+fraction)/sceneCount);
            side.Points=Math.Max(side.Points,Math.Min(999,points));
        }
        static int Compare(Side a,Side b){
            if(a.FinishedAt.HasValue!=b.FinishedAt.HasValue)return a.FinishedAt.HasValue?-1:1;
            if(a.FinishedAt.HasValue&&a.FinishedAt.Value!=b.FinishedAt.Value)
                return a.FinishedAt.Value.CompareTo(b.FinishedAt.Value);
            if(a.Points!=b.Points)return b.Points.CompareTo(a.Points);
            if(a.Session.RunKills!=b.Session.RunKills)return b.Session.RunKills.CompareTo(a.Session.RunKills);
            return a.Session.RunDeaths.CompareTo(b.Session.RunDeaths);
        }
    }

    public sealed partial class SliceStage
    {
        void RunOverlay(GameSession s){
            if(s.Game.AtIntro)marks.RemoveAll(m=>m.action!=null&&m.action.StartsWith("chapter",StringComparison.Ordinal));
            if(s.SleepRoute){
                foreach(var m in marks)if(m.action=="restart"||m.action=="home"){m.action="restart";m.text="К итогам главы";}
                return;
            }
            if(s.Game.TwinScene||s.Game.PanelOpen||s.Game.Lost)return;
            // Keep the action ribbon, speech and boss timers clear.
            if(s.Game.AtIntro)Box(28,85,54,38,Black,"II",19,Gold,"pause");
            Box(28,120,54,4,"76C8A4");
        }

        void RunPrint(GameSession s){
            int n=s.RoutePage,bit=1<<(n-1);
            bool paused=s.Screen=="chapterPause",sleep=s.SleepRoute;
            bool order=(s.Game.OrderMask&bit)!=0;
            var chapter=JournalChapters[n-1];
            Box(0,0,1280,720,RoutePrintInk);
            Box(53,45,1174,630,RoutePrintPaper);
            Box(63,55,1154,610,RoutePrintRule);
            Box(65,57,1150,606,RoutePrintLight);
            Box(80,72,1120,82,RoutePrintRed);
            Box(88,80,252,66,RoutePrintLight,"ГЛАВА  "+JournalNumbers[n-1],30,RoutePrintRed);
            Box(348,78,568,68,null,paused?"ПАУЗА":sleep?"ОСТАЛИСЬ СПАТЬ":"ГЛАВА ПРОЙДЕНА",37,RoutePrintLight);
            Box(922,81,270,64,null,"БЕЗ СОХРАНЕНИЯ",20,RoutePrintGold);
            JournalLandscape(chapter,n,80,172,476,271);
            Box(80,443,476,74,RoutePrintGreen,chapter.Title,27,RoutePrintLight);
            Box(80,517,476,48,RoutePrintPaper,s.DifficultyName+" сложность",21,RoutePrintInk);

            void Stat(int x,int y,string caption,string value,bool accent=false){
                Box(x,y,308,90,accent?RoutePrintGold:RoutePrintPaper);
                Box(x+3,y+6,302,26,null,caption,17,RoutePrintRed);
                Box(x+3,y+32,302,52,null,value,33,RoutePrintInk);
            }
            bool best=!paused&&!sleep&&s.RunMs>0&&(s.RunPrior==0||s.RunMs<s.RunPrior);
            Stat(576,172,"ВРЕМЯ В ИГРЕ",GameSession.ClockText(s.RunMs),best);
            Stat(892,172,sleep?"АЛЬТЕРНАТИВА":best?"РЕКОРД ЗА ЗАПУСК":"ЛУЧШЕЕ ЗА ЗАПУСК",
                sleep?"Ветка сна":GameSession.ClockText(best?s.RunMs:s.RunPrior));
            Stat(576,270,"ПРОТИВНИКОВ ПОБЕЖДЕНО",s.RunKills.ToString());
            Stat(892,270,"ЛУЧШАЯ СЕРИЯ ПОБЕД","×"+s.RunChain);
            Box(576,368,624,42,RoutePrintGreen,
                "Поражения   "+s.RunDeaths+"      /      Газета   "+((s.Game.NewsMask&bit)!=0?"есть":"—")+
                "      /      Тайник   "+((s.Game.CacheMask&bit)!=0?"открыт":"—"),19,RoutePrintLight);
            Box(576,420,624,42,order?RoutePrintGreen:RoutePrintRed,
                (order?"ПЕЧАТЬ ПОЛУЧЕНА":"ПОРУЧЕНИЕ")+"   /   "+SliceGame.OrderName(n),20,RoutePrintLight);
            Box(576,462,624,103,RoutePrintPaper,
                sleep?"Чтобы продолжить путь, выберите «Проснуться».":SliceGame.OrderNote(n),22,RoutePrintInk);
            void Ticket(int x,int width,string key,string text){
                bool hot=s.Selection==key;
                Box(x,583,width,65,RoutePrintInk);
                Box(x+3,586,width-6,59,hot?RoutePrintGold:RoutePrintGreen,text,22,hot?RoutePrintInk:RoutePrintLight,key);
            }
            if(paused){
                Ticket(80,267,"resume","Продолжить");
                Ticket(358,200,"journal","Журнал");
            }
            Ticket(paused?576:80,paused?308:478,"runAgain","Главу заново");
            Ticket(paused?892:576,paused?308:624,"route","К выбору главы");
        }
    }
}
