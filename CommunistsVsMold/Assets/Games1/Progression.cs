using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const int StatCap = 3, LevelCap = 1 + 3 * StatCap;
        internal const int SpeedPercentPerPoint = 8;
        // The whole story has about 270 ordinary victories before route expansion.
        // Rank 2 is still part of the tutorial; the remaining steps follow the campaign.
        static readonly int[] rankXP={0,30,190,500,1080,1800,2250,2700,3100,3400};
        static int FloorXP(int level) => rankXP[level-1];
        static int LegacyFloorXP(int level) => (level - 1) * (level + 4) * 5;
        static int LevelFor(int total)
        {
            int rank = 1;
            while (rank < LevelCap && total >= FloorXP(rank + 1)) rank++;
            return rank;
        }

        struct Growth
        {
            internal int xp, vitality, speed, defense;
            internal int Health => 100 + 10 * vitality;
            internal int Level => LevelFor(xp);
            internal int Free => Level - 1 - vitality - speed - defense;
        }
        Growth growth, savedGrowth;
        public int Level => growth.Level;
        public int MaxLife => growth.Health-(HasCard(Cuts)?10:0);
        public int Points => growth.Free;
        internal int Vitality => growth.vitality;
        internal int Speed => growth.speed;
        internal int Defense => growth.defense;
        internal int LevelXP => growth.xp - FloorXP(Level);
        internal int XPNeeded => Level == LevelCap ? 0 : FloorXP(Level+1)-FloorXP(Level);
        internal float RunSpeed => 370 * (1 + Speed * SpeedPercentPerPoint / 100f)*RareSpeed*ForgeSpeed*(Mutant?(Capital?.8f:1.2f):1);
        internal bool CanInspect => BagAvailable && !Mushroom;
        internal bool StatsOpen => supplyPanel == SupplyPanel.Stats;

        void PrepareFoeLevels()
        {
            int entryLevel = Level;
            float length = Math.Max(1, goal - origin);
            foreach (var foe in Enemies)
            {
                float progress = (foe.World - origin) / length;
                int offset = Id == "02.03" ? 0 : progress < .33f ? -1 : progress >= .67f ? 1 : 0;
                SetFoeLevel(foe, entryLevel + offset);
            }
        }

        void SetFoeLevel(Foe foe, int level)
        {
            if (foe.Kind is not (LastKind.Plain or LastKind.Dumpling or LastKind.Lizard or LastKind.Hood)) return;

            foe.Level = Training || Exhibition ? 1 : Math.Max(1, Math.Min(LevelCap, level));
            // The first mandatory clear is balanced around the starting weapons and rush quota.
            bool firstClear = Id == "02.03";
            // Later ranks have a stronger attack progression. Defense and movement upgrades
            // offset the increased pressure without inflating the opening encounters.
            foe.AttackBonus = firstClear ? Math.Min(1, foe.Level / 4) :
                (foe.Level - 1) / (Chapter >= 4 ? 2 : 3);
            // Give ranks a modest health step so a weapon upgrade still changes hit counts.
            int extraHealth = firstClear ? 0 : foe.Level / (foe.Wave ? 8 : 6);
            foe.MaxHealth += extraHealth;
            if (foe.Health > 0) foe.Health += extraHealth;
        }

        void EarnVictory(){
            // High-rank farming still pays, but a long campaign retains room for the last rank.
            if(Chapter<11&&Level>=9&&run.wins%3!=0)return;
            growth.xp = Math.Min(FloorXP(LevelCap), growth.xp + 10);
            if(Level>1&&run.seed==0)run.seed=1+(int)(CheckpointChecksum(Id+"."+CycleNumber+"."+savedRun.wins)%65535);
        }

        bool Raise(string key)
        {
            if (!StatsOpen || Points <= 0) return false;
            switch (key)
            {
                case "vitality" when Vitality < StatCap:
                    growth.vitality++;
                    return true;
                case "speed" when Speed < StatCap: growth.speed++; return true;
                case "defense" when Defense < StatCap: growth.defense++; return true;
                default: return false;
            }
        }

        static bool ReadGrowth(string[] f, bool oldCurve, out Growth value)
        {
            value = default;
            if(f.Length!=17||!TryCheckpointInt(f[13],oldCurve?LegacyFloorXP(LevelCap):FloorXP(LevelCap),out value.xp)||
                value.xp%10!=0||!TryCheckpointInt(f[14],StatCap,out value.vitality)||
                !TryCheckpointInt(f[15],StatCap,out value.speed)||!TryCheckpointInt(f[16],StatCap,out value.defense))return false;
            if(oldCurve){
                // Preserve both rank and progress within it, including already spent points.
                int level=1;
                while(level<LevelCap&&value.xp>=LegacyFloorXP(level+1))level++;
                if(level==LevelCap)value.xp=FloorXP(level);
                else{
                    int earned=value.xp-LegacyFloorXP(level);
                    int span=LegacyFloorXP(level+1)-LegacyFloorXP(level);
                    int nextSpan=FloorXP(level+1)-FloorXP(level);
                    value.xp=FloorXP(level)+earned*nextSpan/span/10*10;
                }
            }
            return value.Free>=0;
        }
    }

    public sealed partial class SliceStage
    {
        void RankBar(SliceGame g, string accent)
        {
            bool claim = g.CanInspect && (g.Points > 0||g.Unclaimed>0);
            Box(141,627,232,54,Soot,key:g.CanInspect?"stats":"panel");
            Box(141,628,70,23,claim?Gold:DarkBrass,"УР. "+g.Level,16,claim?Black:Cream);
            Box(214,627,159,25,null,g.Stains>=2?"СОБСТВЕННИК":"В. И. ЛЕНИН",17,accent);
            float progress = g.XPNeeded == 0 ? 1 : (float)g.LevelXP / g.XPNeeded;
            Box(141,654,182,26,"372D25");
            Box(141,654,182*progress,26,"206858");
            Box(141,654,182*progress,2,"8FC595");
            Box(141,654,182,26,null,g.XPNeeded==0?"МАКС. УРОВЕНЬ":"Опыт    "+g.LevelXP+" / "+g.XPNeeded,16);
            Box(327,654,46,26,claim?Gold:DarkBrass,claim?"+"+Math.Max(g.Points,g.Unclaimed):g.CanInspect?"C":"—",17,claim?Black:Cream);
        }

        void StatsPanel(SliceGame g)
        {
            Box(0,0,1280,720,"100D098A",key:"close");
            if(g.DraftOpen){DecreePanel(g);return;}
            Branches(g);
            Box(10,374,1260,240,Brass,key:"panel");
            Box(13,377,1254,234,Soot);
            Box(13,377,1254,55,SupplyRed);
            Box(26,385,250,39,null,"ХАРАКТЕРИСТИКИ",22);
            Box(282,385,169,39,Black,"Уровень   "+g.Level,19,Gold);
            Box(456,385,235,39,Black,g.XPNeeded==0?"МАКС. УРОВЕНЬ":"Опыт   "+g.LevelXP+" / "+g.XPNeeded,19);
            Box(696,385,350,39,Black,"Очки характеристик   "+g.Points,19,g.Points>0?Gold:Cream);
            Box(1055,385,198,39,Black,"Esc   /   Закрыть",18,Gold,"close");

            void Stat(int x, string title, int rank, string effect, string action)
            {
                bool full = rank == SliceGame.StatCap;
                bool available = !full && g.Points > 0;
                Box(x,445,398,151,SupplyPaper);
                Box(x,445,7,151,SupplyRed);
                Box(x+12,454,242,35,null,title,23,Black);
                for (int i=0;i<SliceGame.StatCap;i++)
                    Box(x+266+35*i,465,29,12,i<rank?SupplyRed:"B9A681");
                Box(x+12,490,374,37,null,effect,18,SupplyMuted);
                Box(x+22,539,354,44,available?SupplyRed:"594B3C",
                    full?"МАКСИМУМ":available?"Повысить · 1 очко":"Нет очков характеристик",18,available?Cream:Ivory,available?action:"panel");
            }
            Stat(29,"Здоровье",g.Vitality,g.Vitality==3?g.MaxLife+" ОЗ":g.MaxLife+"  →  "+(g.MaxLife+10)+" ОЗ", "vitality");
            int speedPercent = 100 + g.Speed * SliceGame.SpeedPercentPerPoint;
            Stat(441,"Скорость бега",g.Speed,g.Speed==SliceGame.StatCap?$"{speedPercent}%":$"{speedPercent}%  →  {speedPercent+SliceGame.SpeedPercentPerPoint}%", "speed");
            Stat(853,"Защита",g.Defense,g.Defense==3?"Снижение урона   24%":"Снижение урона   "+(8*g.Defense)+"%  →  "+(8*g.Defense+8)+"%", "defense");
        }
    }
}
