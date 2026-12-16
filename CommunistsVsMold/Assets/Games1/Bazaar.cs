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
            RareTag => $"+{IncomePerForge} мон./ур.",
            RareInsoles => $"+{SpeedPerForge}% бег/ур.",
            _ => $"−{GuardPerForge}% урона/ур."
        };

        internal int ForgePrice(MarketRare rare, int nextLevel)
        {
            bool discount = (rare.Bit & (RareHerbs | RareCharm)) != 0 ? BazaarHerbalist : BazaarWatchmaker;
            return rare.Cost / 2 + (nextLevel == MaxForgeLevel ? 7 : 0) - (discount ? BazaarDiscount : 0);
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

    public sealed partial class SliceStage
    {
        private void MarketRareSlot(SliceGame g, int y, SliceGame.MarketRare rare)
        {
            int level = g.ForgeLevel(rare);
            string key = null;
            string label;
            if (level == 0)
            {
                string status = !g.StoreOpen ? "Нет в рюкзаке"
                    : !g.MerchantStocks(rare.Bit) ? "В другой лавке" : MarketShortfall(g, rare.Cost);
                label = status ?? MarketBuyLabel(rare.Cost);
                if (status == null)
                    key = rare.Key;
            }
            else if (level == SliceGame.MaxForgeLevel)
                label = "Макс. уровень";
            else if (!g.StoreOpen)
                label = "Улучшить в лавке";
            else
            {
                int nextLevel = level + 1;
                int price = g.ForgePrice(rare, nextLevel);
                string status = MarketShortfall(g, price);
                label = status ?? $"Ур. {nextLevel} · {price} мон.";
                if (status == null)
                    key = rare.ForgeAction(nextLevel);
            }

            string rarity = level switch { 3 => "Реликвия · 3", 2 => "Особый · 2", 1 => "Редкий · 1", _ => "Редкий" };
            string color = level switch { 3 => "623957", 2 => "34556C", _ => MarketPine };
            const int x = MarketRight, height = 76;
            Box(x, y, MarketWidth, height, MarketInk);
            Box(x + 2, y + 2, MarketWidth - 4, height - 4, MarketIvory);
            Box(x + 5, y + 5, 62, height - 10, color);
            MarketRareSeal(x + 36, y + 38, rare.Bit);
            Box(x + 71, y + 4, 214, 25, null, rare.Name, 22, MarketInk);
            Box(x + 71, y + 29, 214, 21, null, rare.Effect, 16, MarketMuted);
            Box(x + 77, y + 51, 101, 19, color, rarity, 14, MarketIvory);
            if (level > 0)
                Box(x + 181, y + 51, 105, 19, null, SliceGame.ForgeStepLabel(rare.Bit), 14, MarketMuted);
            MarketAction(x + MarketWidth - 152, y + 16, label, key, color);
        }

        private void BazaarFooter(SliceGame g, bool shop, int rareCount)
        {
            Box(44, 638, 1192, 40, MarketInk);
            if (shop)
            {
                BazaarRumor(52, g.BazaarHerbalist, "Травница", "Сбор и оберег",
                    $"С гл. {SliceGame.HerbalistChapter} · разговор с прохожим (E)");
                BazaarRumor(421, g.BazaarWatchmaker, "Часовщик", "Бирка и стельки",
                    $"С гл. {SliceGame.WatchmakerChapter} · победы {Math.Min(g.Wins, SliceGame.WatchmakerWins)}/{SliceGame.WatchmakerWins}");
            }
            else
            {
                Box(52, 638, 484, 40, null, "1  /  Кипяток     ·     2  /  Аптечка   при закрытом рюкзаке", 17, MarketIvory);
                Box(538, 638, 241, 40, null, $"Редкости в рюкзаке   {rareCount} / {SliceGame.MarketRares.Count}", 15, MarketGold);
            }

            Box(786, 643, 2, 30, MarketCut);
            Box(794, 639, 442, 19, null, $"Сбор + оберег · оба ур. 2+ · +{SliceGame.HerbalSynergyHeal} ОЗ к лечению",
                16, g.HerbalSynergy ? MarketGold : MarketIvory);
            Box(794, 658, 442, 19, null, $"Бирка + стельки · оба ур. 2+ · +{SliceGame.TravelSynergySpeed}% к бегу",
                16, g.TravelSynergy ? MarketGold : MarketIvory);
        }

        private void GuestBadge(int guest){
            if(guest==1){
                Stroke(179,419,179,287,8,MarketPine);
                for(int i=0;i<3;i++){
                    float y=290+39*i;
                    Cutout(134,y,45,36,MarketPine,0,0,31,7,45,36,14,28);
                    Cutout(179,y,45,36,MarketPine,45,0,14,7,0,36,31,28);
                }
            }else{
                for(int i=0;i<12;i++){
                    double a=i*Math.PI/6;
                    Box(176+58*(float)Math.Cos(a),337+58*(float)Math.Sin(a),8,8,MarketInk);
                }
                Stroke(180,341,180,302,6,MarketBrick);
                Stroke(180,341,207,355,6,MarketInk);
                Box(174,335,12,12,MarketGold);
            }
        }
        private void BazaarRumor(int x, bool open, string merchant, string goods, string hint)
        {
            if(open)Box(x,639,349,38,MarketPine,key:x==52?"guest1":"guest2");
            Box(x, 639, 349, 19, null, open ? $"→  {merchant} · скидка {SliceGame.BazaarDiscount} мон." : $"Слух · {merchant}",
                16, open ? MarketGold : MarketIvory);
            Box(x, 658, 349, 19, null, open ? goods : hint, 15, MarketIvory);
        }
    }
}
