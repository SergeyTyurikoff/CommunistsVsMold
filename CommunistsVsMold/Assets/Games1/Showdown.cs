using System;

namespace Kommunisty.Games1
{
    internal struct BossStrike
    {
        internal const float Windup=.58f, Recovery=.52f, Flash=.18f;
        internal float Lead, Recover, Source;
        internal int Direction;
        float reach;
        internal float Tip=>Source+Direction*reach;
        internal bool Covers(float x)=>x>=Math.Min(Source,Tip)&&x<=Math.Max(Source,Tip);

        internal void Begin(float source,int direction,float range){
            Source=source;Direction=direction;reach=range;Lead=Windup;
        }

        // A release can be resolved only once, even if a frame crosses zero.
        internal bool Step(float dt){
            Recover=Math.Max(0,Recover-dt);
            if(Lead<=0)return false;
            Lead=Math.Max(0,Lead-dt);
            if(Lead>0)return false;
            Recover=Recovery;
            return true;
        }
    }

    public sealed partial class SliceGame
    {
        // Snapshot difficulty at the encounter boundary. Opening Settings must not resize a live bar.
        int arenaMode;
        public int StationCapacity=>66+18*arenaMode;
        internal int EngineCapacity=>84+21*arenaMode;
        internal int EnginePhase=>FightPhase(EngineHP,EngineCapacity);
        internal int RivalPhase=>Arena?BossPhase:EngineAlive?EnginePhase:FightShow!=ShowFight.None?ShowPhase:0;
        internal bool RivalActive=>Arena||EngineAlive||FightShow!=ShowFight.None;

        bool RivalTelegraph => Duel ? MirrorThreat :
            Arena ? WaveWarning>0 || OilFlight>0 || StationStrike.Lead>0 :
            EngineAlive ? EngineWarning || ReturnWarning :
            RivalActive && Enemies.Length==1 && Enemies[0] is { Health: >0 } rival &&
                !WaitingForLastLine(rival) &&
                (rival.CloseStrike.Lead>0 || LastBossPreparing(rival) ||
                 rival.Kind==LastKind.Medusa && MedusaClosing(rival));

        internal bool CombatTelegraph {
            get {
                if((!OnRoad&&!Arena)||Lost||PanelOpen)return false;
                if(RivalTelegraph||CrossWarning>0||DeepPitWarning||
                    Giant is { Hp: >0 } titan && (titan.Wind>0||titan.Swing>0))return true;
                foreach(var e in Enemies){
                    if(e.Health<=0||Math.Abs(e.World-WorldX)>470f||Hidden(e))continue;
                    if(e.PounceWindup||e.Windup>0||e.SkywayTell>0)return true;
                }
                return false;
            }
        }
        internal const float FinishTime=.72f, OpeningTime=1.48f;
        internal float WhistleCard {get;private set;}
        internal float Closing {get;private set;}
        internal float Riposte {get;private set;}
        internal float RiposteSpan {get;private set;}
        internal float RiposteHit {get;private set;}
        internal bool CounterReady=>Riposte>0;
        internal string Stinger {get;private set;}
        int lastBeat;
        float burstBudget, lastImpact;
        // Limit sustained damage, not the opening shot. A pause banks one clean hit.
        // Counters still bypass the armour, even during a continuous burst.
        int Armour(int power){
            if(!ShawarmaFight&&(!LiveScore||Chapter==11))return power;
            float rate=ShawarmaFight?7f:Arena?6.6f:EngineAlive?11f:13.6f;
            float reserve=Arena?5:7;
            burstBudget=Math.Min(reserve,burstBudget+Math.Max(0,Time-lastImpact)*rate);
            lastImpact=Time;
            int dealt=Math.Max(ShawarmaFight?0:1,Math.Min(power,(int)burstBudget));
            burstBudget=Math.Max(0,burstBudget-dealt);
            return dealt;
        }
        float cueDelay;
        bool warned;
        internal int CounterHits {get;private set;}

        void ClearShowdown(){
            arenaMode=Difficulty;
            burstBudget=7;lastImpact=0;
            WhistleCard=Closing=Riposte=RiposteSpan=RiposteHit=cueDelay=0;
            lastBeat=CounterHits=0;
            warned=false;
            Stinger=null;
        }

        // A successful evasive move earns one strong reply. It never gates normal damage.
        void DodgeReply(float duration=1.25f){
            if(ActiveCharm(2))charmCounter=2.2f;
            if(!RivalActive||Duel||Shield||Riposte>0||RiposteHit>.12f||Lost)return;
            Riposte=RiposteSpan=duration;
            SoundMark("g1_reply");
        }
        // A slide interrupts several attacks during the long seed volley.
        // Price the reply for the whole dodge, not for each individual seed.
        internal int ReplyBonus=>Id=="10.08"?8:ShawarmaFight?8:Id=="09.02"?6:4;
        int ReplyDamage(int power,int before,int capacity,float x,float y,int floor=0){
            power=Armour(power);
            if(power==0&&!CounterReady)return 0;
            StyleHit(Math.Min(before-floor,power+(CounterReady?ReplyBonus:0)),before,capacity,x,y);
            if(!CounterReady)return power;
            Riposte=0;RiposteHit=.33f;CounterHits++;
            Tremor=.12f;
            return power+ReplyBonus;
        }
        void SoundMark(string cue){
            if(Stinger==null||cue=="g1_coda"||cue=="g1_turn")Stinger=cue;
        }
        internal string TakeStinger(){
            string sound=Stinger;Stinger=null;return sound;
        }
        void EndShowdown(){
            if(sealedScore)return;
            sealedScore=true;
            Closing=FinishTime;Riposte=0;
            SoundMark("g1_coda");
        }
        void ScoreBeat(float dt){
            Closing=Math.Max(0,Closing-dt);
            Riposte=Math.Max(0,Riposte-dt);RiposteHit=Math.Max(0,RiposteHit-dt);
            cueDelay=Math.Max(0,cueDelay-dt);
            WhistleCard=Math.Max(0,WhistleCard-dt);
            if(!LiveScore)return;
            StyleTick(dt);
            int beat=RivalPhase;
            if(beat>lastBeat&&beat<=3){
                SoundMark(lastBeat==0?"g1_fanfare":"g1_turn");
                if(lastBeat!=0){
                    Tremor=.12f;
                    if(EngineAlive)WhistleCard=1.25f;
                }
                lastBeat=beat;PhaseAge=0;phaseReplies=0;
            }
            bool warning=RivalTelegraph;
            if(warning&&!warned&&cueDelay<=0){
                SoundMark("g1_caution");cueDelay=.85f;
            }
            warned=warning;
        }

        // Only let the finishing print run on the results frame. The stopwatch is already stopped.
        internal void RollPrint(float dt){
            if(dt<=0||float.IsInfinity(dt))return;
            Closing=Math.Max(0,Closing-Math.Min(.25f,dt));
        }
    }

    public sealed partial class SliceStage
    {
        void DrawShowdown(SliceGame g){
            if(g.TwinScene||g.Lost||g.PanelOpen)return;
            string color=g.Chapter switch{9=>"E6A93C",10=>"6FCDB6",11=>"EF9DB7",_=>Gold};
            if(g.Closing>0){
                if(!StationPickup(g))PrintFinish(g,color,1-g.Closing/SliceGame.FinishTime);
                return;
            }
            if(g.EngineAlive&&g.EngineTime<SliceGame.OpeningTime)
                PrintEntrance(g,"БРОНЕПОЕЗД","Билеты проверим на ходу.",Gold,g.EngineTime/SliceGame.OpeningTime);
            else if(g.EngineAlive&&g.WhistleCard>0)
                PrintBeat(g,g.EnginePhase,g.EnginePhase==2?"Прибавим ходу!":"Берегись обратного хода!",Gold,1-g.WhistleCard/1.25f);
            if(!g.RivalActive)return;
            if(g.Mounted&&g.Id=="11.06"){
                bool ramHit=g.moveTime>0&&g.MoveText=="ТАРАН В БОРТ";
                if(ramHit||g.CounterReady||g.RiposteHit>0){
                    const int x=955, y=156;
                    string caption=ramHit?"ТАРАН В БОРТ!":g.CounterReady?
                        "КОНТРУДАР   /   +"+(g.ReplyBonus+(g.CartOpening>0?5:0)):"КОНТРУДАР!";
                    Box(x,y,300,30,Black,caption,16,Gold);
                    if(g.CounterReady)Box(x,y+30,300*Unit(g.Riposte/g.RiposteSpan),3,Gold);
                }
            }else if(g.CounterReady||g.RiposteHit>0){
                float x=Math.Max(32,Math.Min(992,g.X-110));
                float y=Math.Max(231,340-g.Height+g.CameraLift);
                Box(x,y,224,33,Black,g.CounterReady?"КОНТРУДАР   /   +"+(g.ReplyBonus+(g.CartOpening>0?5:0)):"КОНТРУДАР!",18,Gold);
                Box(x,y+33,224*(g.CounterReady?g.Riposte/g.RiposteSpan:g.RiposteHit/.33f),4,Red);
            }
        }
    }
}
