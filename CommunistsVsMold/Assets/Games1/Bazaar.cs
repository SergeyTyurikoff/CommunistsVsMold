using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        // Each nibble stores upgrades above the purchased level, in market order.
        private const int HerbsForgeShift = 0, TagForgeShift = 4, InsolesForgeShift = 8, CharmForgeShift = 12;
        internal const int MaxForgeLevel = 3;
        private const int HealingPerForge = 3, IncomePerForge = 1, SpeedPerForge = 2, GuardPerForge = 3;
        internal const int HerbalistChapter = 3, WatchmakerChapter = 6, WatchmakerWins = 8, BazaarDiscount = 3;
        internal const int HerbalSynergyHeal = 2, TravelSynergySpeed = 1;

        internal static bool ValidForge(int forge, int rare)
        {
            if (forge < 0 || forge > ushort.MaxValue || (rare & ~(RareHerbs | RareTag | RareInsoles | RareCharm)) != 0)
                return false;

            foreach (var item in marketRares)
            {
                int rank = ForgeRankAt(forge, item.ForgeShift);
                if (rank >= MaxForgeLevel || (rank > 0 && (rare & item.Bit) == 0))
                    return false;
            }
            return true;
        }

        private static int ForgeRankAt(int forge, int shift) => (forge >> shift) & 15;
        private int ForgeRank(int bit, int shift) => HasRare(bit) ? ForgeRankAt(run.forge, shift) : 0;
        internal int ForgeLevel(MarketRare rare) => HasRare(rare.Bit) ? 1 + ForgeRankAt(run.forge, rare.ForgeShift) : 0;

        internal bool BazaarHerbalist => Chapter >= HerbalistChapter && TalkMask != 0;
        internal bool BazaarWatchmaker => Chapter >= WatchmakerChapter && Wins >= WatchmakerWins;

        internal bool HerbalSynergy => ForgeRank(RareHerbs, HerbsForgeShift) > 0 && ForgeRank(RareCharm, CharmForgeShift) > 0;
        internal bool TravelSynergy => ForgeRank(RareTag, TagForgeShift) > 0 && ForgeRank(RareInsoles, InsolesForgeShift) > 0;

        internal float ForgeSpeed => 1f + (SpeedPerForge * ForgeRank(RareInsoles, InsolesForgeShift)
            + (TravelSynergy ? TravelSynergySpeed : 0)) / 100f;
        internal int ForgeHeal => HealingPerForge * ForgeRank(RareHerbs, HerbsForgeShift) + (HerbalSynergy ? HerbalSynergyHeal : 0);
        internal float ForgeGuard => 1f - GuardPerForge * ForgeRank(RareCharm, CharmForgeShift) / 100f;
        internal int ForgeIncome => IncomePerForge * ForgeRank(RareTag, TagForgeShift);

        internal static string ForgeStepLabel(int bit) => bit switch
        {
            RareHerbs => $"+{HealingPerForge} ОЗ/ур.",
            RareTag => $"+{IncomePerForge} мон./3 победы",
            RareInsoles => $"+{SpeedPerForge}% бег/ур.",
            _ => $"−{GuardPerForge}% урона/ур."
        };

        internal int ForgePrice(MarketRare rare, int nextLevel)
        {
            bool discount = (rare.Bit & (RareHerbs | RareCharm)) != 0 ? BazaarHerbalist : BazaarWatchmaker;
            return rare.Cost + (nextLevel == MaxForgeLevel ? 12 : 0) - (discount ? BazaarDiscount : 0);
        }

        internal int Guest {get; private set;}
        internal bool BazaarInput(string key)
        {
            if(StoreOpen){
                if(key=="guest0"){Guest=0;return true;}
                if(key=="guest1"&&BazaarHerbalist){Guest=1;return true;}
                if(key=="guest2"&&BazaarWatchmaker){Guest=2;return true;}
            }
            if (key == null || !key.StartsWith("forge", StringComparison.Ordinal) || !StoreOpen || CellarOpen || StreetOpen)
                return false;

            foreach (var rare in marketRares)
            {
                int level = ForgeLevel(rare);
                // A stale click for level 2 cannot buy level 3.
                if (level == 0 || level >= MaxForgeLevel || key != rare.ForgeAction(level + 1))
                    continue;

                int price = ForgePrice(rare, level + 1);
                if (Coins < price)
                    return false;

                Coins -= price;
                run.forge = (run.forge & ~(15 << rare.ForgeShift)) | (level << rare.ForgeShift);
                return true;
            }
            return false;
        }
    }
}
