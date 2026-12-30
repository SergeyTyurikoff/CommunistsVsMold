using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum SpoilsKind { Water, Medkit, Coin }

        internal struct SpoilsDrop
        {
            float anchor, height, fallSpeed;
            Canopy support;
            internal float World => anchor + (support?.Center ?? 0);
            internal float Height => support?.Height ?? height;
            internal readonly SpoilsKind Kind;

            internal SpoilsDrop(float world, SpoilsKind kind, Canopy deck)
            {
                support = deck;
                anchor = world - (deck?.Center ?? 0);
                height = fallSpeed = 0f;
                Kind = kind;
            }

            internal void FollowDeck(Canopy[] decks, float dt, float floor)
            {
                if (support != null)
                {
                    if (support.Solid) return;
                    anchor = World;
                    height = Height;
                    support = null;
                }
                if (height <= floor) return;
                support = StepDeckFall(decks, anchor, dt, ref height, ref fallSpeed, floor);
                if (support != null) anchor -= support.Center;
            }
        }

        private const float ChainWindow = 4f;
        private const int ComboPulseInterval = 8;
        private readonly List<SpoilsDrop> spoilsDrops = new List<SpoilsDrop>();
        private readonly HashSet<Foe> spoilsDefeated = new HashSet<Foe>();
        private float chainTime;
        private int kettleCandidates, coinCandidates, cashChain;
        private bool bottledThisRoad;

        internal int Chain { get; private set; }
        internal float HonorTime;
        internal string HonorName;
        int honorsPaid;
        void AwardSeries(){
            var (rank,title)=Chain switch {
                5=>(1,"УДАРНИК ТРУДА"),10=>(2,"ПЯТИЛЕТКА ЗА ТРИ ГОДА"),
                20=>(4,"СТАХАНОВЕЦ"),30=>(8,"ГЕРОЙ СОЦИАЛИСТИЧЕСКОГО ТРУДА"),
                50=>(16,"МИРОВАЯ РЕВОЛЮЦИЯ"),_=>(0,null)
            };
            if(rank==0||Exhibition||Training)return;
            HonorName=title;HonorTime=1.65f;
            // Each tier pays experience once per road. Never pay coins for summoned packs.
            if(Chapter>=6&&(honorsPaid&rank)==0){
                honorsPaid|=rank;
                EarnVictory();
            }
        }
        private bool TutorialSpoils => Training || Id == "02.03";
        private int ChainCoinInterval => TutorialSpoils ? 3 : Chapter<=3?6:10;
        internal bool ComboBoost => DoubleEnabled && !Exhibition && Chain>=4;
        internal bool ChainCoinPaid {get;private set;}
        internal int ChainPrize {get;private set;}
        internal float PrizeLeft {get;private set;}
        internal float ComboPulse {get;private set;}
        float AttackInterval => (ComboBoost ? 1f/1.16f : 1f)*(ArmedMold?.62f:1f);
        internal float ComboX, ComboY;
        internal int DropCount => spoilsDrops.Count;
        internal float ChainFraction => chainTime / ChainWindow;
        internal IReadOnlyList<SpoilsDrop> SpoilsDrops => spoilsDrops;

        void ResetSpoils()
        {
            spoilsDrops.Clear();
            CharmReset();
            ComboPulse=HonorTime=0;honorsPaid=0;
            spoilsDefeated.Clear();
            kettleCandidates=coinCandidates=0;
            bottledThisRoad=false;
            roadCashVictories=0;
            BreakChain();
        }

        void BreakChain()
        {
            ChainPrize=0;
            ChainCoinPaid=false;
            PrizeLeft=ComboPulse=0;
            Chain = cashChain = 0;
            chainTime = 0;
        }

        void DropSpoils(Foe e)
        {
            if (e.Health > 0 || !spoilsDefeated.Add(e))
                return;

            // Reinforcements contribute to combat chains and wave rewards.
            bool bottle = !Lost && !bottledThisRoad && OnRoad && Chapter >= 4 &&
                BagAvailable && CanAddMoonshine && !e.Reinforcement && e.Kind == LastKind.Plain &&
                (Drinks <= 1 || Life < MaxLife * .55f);
            if (!e.Reinforcement)
            {
                bool water = e.Style is Foe.Courier or 0;
                // The long early road must still provision the RОТшильд encounter;
                // after chapter IV, water is much scarcer and stock management matters.
                bool drops = water
                    ? (Chapter<=4 ? kettleCandidates++ % 2 == 0 : kettleCandidates++ == 0)
                    : TutorialSpoils || coinCandidates++ % 3 == 0;
                if (drops || bottle)
                {
                    Canopy deck = null;
                    foreach (var roof in ActiveCanopies)
                        if (roof.Height > (deck?.Height ?? 0) && roof.Height <= e.Rise && roof.Contains(e.World))
                            deck = roof;
                    spoilsDrops.Add(new SpoilsDrop(e.World, bottle ? SpoilsKind.Medkit : water ? SpoilsKind.Water : SpoilsKind.Coin, deck));
                    if (bottle) bottledThisRoad = true;
                }
            }

            if (Lost)
                return;

            chainTime = ChainWindow;
            Chain++;
            AwardSeries();
            bool early=Chapter<=3;
            bool cashKill=early||!e.Reinforcement;
            if(cashKill)cashChain++;
            // Later streaks keep their combat pulses, with one payment at each
            // of the two coin milestones for the entire uninterrupted streak.
            ChainCoinPaid=cashKill&&(early?cashChain%ChainCoinInterval==0:cashChain==ChainCoinInterval);
            if (ChainCoinPaid) Reward(1);
            bool pulse=ComboBoost&&Chain%ComboPulseInterval==0;
            bool comboPaid=ComboBoost&&(early?pulse:cashKill&&cashChain==ComboPulseInterval);
            if (comboPaid||!early&&ComboBoost&&ChainCoinPaid){
                ChainPrize=early?Math.Min(4,2*(Chain/ComboPulseInterval)):1;
                if(comboPaid)Reward(ChainPrize);
                PrizeLeft=1.35f;
            }
            if (!pulse) return;
            ComboPulse=.34f; ComboX=WorldX; ComboY=Height;
            foreach(var other in Enemies){
                if(!other.Reinforcement || other.PackLeader || other.Health<=0 ||
                   Math.Abs(other.World-WorldX)>390 || Math.Abs(other.Rise-Height)>180)continue;
                other.Stagger=Math.Max(other.Stagger,.63f);
                other.Windup=other.Sprint=0;
                other.Cooldown=Math.Max(other.Cooldown,.52f);
                other.HitPulse=.14f;
            }
        }

        void SpoilsStep(float next, float dt)
        {
            HonorTime=Math.Max(0,HonorTime-dt);
            PrizeLeft=Math.Max(0,PrizeLeft-dt);
            ComboPulse=Math.Max(0,ComboPulse-dt);
            if (Chain > 0)
            {
                chainTime -= dt;
                if (chainTime <= 0)
                    BreakChain();
            }

            var decks = PlayerCanopies;
            for (int i = spoilsDrops.Count - 1; i >= 0; i--)
            {
                var drop = spoilsDrops[i];
                drop.FollowDeck(decks, dt, RoadSupport(drop.World));
                if (Math.Abs(next - drop.World) > 48 || Math.Abs(Height - drop.Height) > 36 ||
                    (drop.Kind == SpoilsKind.Water && !CanAddWater) ||
                    (drop.Kind == SpoilsKind.Medkit && !CanAddMoonshine))
                {
                    spoilsDrops[i] = drop;
                    continue;
                }

                spoilsDrops.RemoveAt(i);
                switch (drop.Kind)
                {
                    case SpoilsKind.Water:
                        TryAddWater();
                        break;
                    case SpoilsKind.Medkit:
                        TryAddMoonshine();
                        break;
                    case SpoilsKind.Coin:
                        Reward(1);
                        break;
                }
            }
        }
    }

    public sealed partial class SliceStage
    {
        void Spoils(SliceGame g)
        {
            foreach (var drop in g.SpoilsDrops)
            {
                float x = drop.World - g.CameraX;
                if (x < -24 || x > 1304)
                    continue;

                float foot = 612 - drop.Height;
                Box(x - 15, foot - 4, 30, 4, Soot);
                if (drop.Kind == SliceGame.SpoilsKind.Coin)
                    SpoilsCoin(x, foot - 24, 34);
                else
                {
                    Box(x - 22, foot - 47, 44, 44, Soot);
                    Box(x - 20, foot - 45, 40, 40, Brass);
                    HudIcon(drop.Kind == SliceGame.SpoilsKind.Water ? 4 : 5, x, foot - 7, 36);
                }
            }

            if(g.ComboPulse>0){
                float phase=1-g.ComboPulse/.34f;
                for(int d=-1;d<=1;d+=2){
                    for(int i=0;i<7;i++){
                        float px=g.ComboX-g.CameraX+d*(36+phase*350-4*i);
                        float py=603-g.ComboY-i*34;
                        Stroke(px,py,px-23*d,py-16,6*(1-phase)+1,i%2==0?Gold:Cream);
                    }
                }
            }
        }

        void ChainBadge(SliceGame g){
            if (g.Chain < 2 || g.Lost || g.PanelOpen) return;
            if(g.NoticeVisible||g.CombatTelegraph||g.Talking)return;
            if(g.HonorTime>0){
                Box(390,104,500,40,Gold);
                Box(392,106,496,36,Red,g.HonorName+"    ×"+g.Chain,19,Cream,literal:true);
                Box(390,144,500*g.ChainFraction,3,Gold);
                return;
            }
            if(g.ComboBoost){
                Box(423, 105, 212, 43, Black);
                Box(426,108,58,33,Red,"×"+g.Chain,22,Cream);
                Box(485,108,145,33,null,g.PrizeLeft>0?"СЕРИЯ   +"+g.ChainPrize+" МОН.":"ТЕМП  +16%",16,Gold);
                Box(426,142,206*g.ChainFraction,4,Gold);
                return;
            }
            bool paid = g.ChainCoinPaid;
            int width = paid ? 108 : 58;
            Box(470, 113, width, 34, Black);
            Box(474, 140, width - 8, 4, DarkBrass);
            Box(474, 140, (width - 8) * g.ChainFraction, 4, Gold);
            Box(474, 114, 43, 25, null, $"×{g.Chain}", 18, Cream);
            if (paid)
            {
                SpoilsCoin(530, 126, 20);
                Box(543, 114, 31, 25, null, "+1", 17, Gold);
            }
        }

        void SpoilsCoin(float x, float y, float size)
        {
            float edge = size / 4;
            Cutout(x - size / 2, y - size / 2, size, size, Soot,
                edge, 0, size - edge, 0, size, edge, size, size - edge,
                size - edge, size, edge, size, 0, size - edge, 0, edge);
            float face = size * .8f;
            float corner = face / 4;
            Cutout(x - face / 2, y - face / 2, face, face, Gold,
                corner, 0, face - corner, 0, face, corner, face, face - corner,
                face - corner, face, corner, face, 0, face - corner, 0, corner);
            Box(x - corner, y - face * .32f, 2 * corner, face * .1f, Ivory);
            Box(x - face * .08f, y - corner, face * .16f, 2 * corner, DarkBrass);
        }
    }
}
