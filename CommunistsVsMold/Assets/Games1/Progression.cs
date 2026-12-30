using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const int StatCap = 3, LevelCap = 1 + 3 * StatCap;
        internal const int LifePerPoint = 10, SpeedPercentPerPoint = 8;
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
            internal int Health => 100 + LifePerPoint * vitality;
            internal int Level => LevelFor(xp);
            internal int Free => Level - 1 - vitality - speed - defense;
        }
        Growth growth, savedGrowth;
        public int Level => growth.Level;
        internal const int DuelHealth=1000;
        internal const int DuelIncomingScale=7;
        int CampaignMaxLife=>growth.Health-(HasCard(Cuts)?10:0);
        public int MaxLife=>Duel?DuelHealth:CampaignMaxLife;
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
            // Keep the last point for the approach to the quarry. Preserve older high-rank saves.
            int ceiling = Chapter < 11 ? FloorXP(LevelCap) - 10 : FloorXP(LevelCap);
            if (growth.xp >= ceiling) return;
            if (Chapter < 10 && Level >= 9 && run.wins % 3 != 0) return;
            growth.xp = Math.Min(ceiling, growth.xp + 10);
            if(Level>1&&run.seed==0)run.seed=1+(int)(CheckpointChecksum(Id+"."+CycleNumber+"."+savedRun.wins)%65535);
        }

        internal bool CanRaiseStat(int rank) => StatsOpen && CanInspect && Points > 0 && rank < StatCap;

        bool Raise(string key)
        {
            switch (key)
            {
                case "vitality" when CanRaiseStat(Vitality):
                    growth.vitality++;
                    return true;
                case "speed" when CanRaiseStat(Speed):
                    growth.speed++;
                    return true;
                case "defense" when CanRaiseStat(Defense):
                    growth.defense++;
                    return true;
                default:
                    return false;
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
            Box(0, 0, 1280, 720, "100D098A", key: "close");
            if (g.DraftOpen)
            {
                DecreePanel(g);
                return;
            }
            Branches(g);

            Box(328, 374, 624, 245, Brass, key: "panel");
            Box(331, 377, 618, 239, Soot);
            Box(341, 385, 110, 40, SupplyRed, $"Уровень {g.Level}", 17);
            Box(457, 385, 170, 40, Black);
            float progress = g.XPNeeded == 0 ? 1f : (float)g.LevelXP / g.XPNeeded;
            Box(457, 420, 170 * progress, 5, "498F6C");
            Box(457, 385, 170, 35, null, g.XPNeeded == 0 ? "Макс. уровень" : $"Опыт {g.LevelXP} / {g.XPNeeded}", 16);
            Box(633, 385, 172, 40, Black, $"Свободные очки  {g.Points}", 16, g.Points > 0 ? Gold : Cream);
            Box(811, 385, 128, 40, Black, "Esc / Закрыть", 16, Gold, "close");
            Stroke(519,425,519,606,2,DarkBrass);

            void Stat(int y, string title, int rank, string current, string benefit, string action)
            {
                bool available = g.CanRaiseStat(rank);
                Box(341, y, 598, 50, "372D25");
                Box(345, y, 160, 50, null, title, 20, Cream);
                Blot(519,y+25,4,available?Gold:DarkBrass);
                Box(527, y, 54, 50, null, $"{rank}/{SliceGame.StatCap}", 16, Gold);
                Box(585, y, 99, 50, null, current, 18, Cream);
                Box(688, y, 189, 50, null, rank == SliceGame.StatCap ? "Максимум" : benefit, 16, Gold);
                Box(886, y + 4, 49, 42, available ? Gold : DarkBrass, "+", 29,
                    available ? Black : Ivory, available ? action : "panel");
            }

            Stat(435, "Здоровье", g.Vitality, $"{g.MaxLife} ОЗ", $"+{SliceGame.LifePerPoint} макс. ОЗ", "vitality");
            Stat(493, "Скорость бега", g.Speed, $"{100 + g.Speed * SliceGame.SpeedPercentPerPoint}%",
                $"+{SliceGame.SpeedPercentPerPoint}% к базе", "speed");
            const int defensePerPoint = 8; // Matches the defense term in Incoming.
            Stat(551, "Защита", g.Defense, $"−{g.Defense * defensePerPoint}%", $"−{defensePerPoint}% урона", "defense");
        }
    }
}
