using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const int RareHerbs = 1 << 0, RareTag = 1 << 1, RareInsoles = 1 << 2, RareCharm = 1 << 3;
        private const int HerbHealing = 8, TagIncome = 2, InsoleSpeedPercent = 12, CharmGuardPercent = 14;

        internal enum MarketMerchant { Kiosk, Quartermaster, Attendant, Salvager }

        internal readonly struct MarketRare
        {
            internal readonly int Bit, Cost, ForgeShift;
            internal readonly string Name, Effect, Key;

            internal MarketRare(int bit, int cost, string name, string effect, string key, int forgeShift)
            {
                Bit = bit;
                Cost = cost;
                Name = name;
                Effect = effect;
                Key = key;
                ForgeShift = forgeShift;
            }

            internal string ForgeAction(int level) => "forge" + level + Key.Substring(3);
        }

        private static readonly MarketRare[] marketRares =
        {
            new MarketRare(RareHerbs, 20, "Травяной сбор", $"+{HerbHealing} ОЗ от кипятка", "buyRareHerbs", HerbsForgeShift),
            new MarketRare(RareTag, 24, "Счётная бирка", $"+{TagIncome} монеты за победу", "buyRareTag", TagForgeShift),
            new MarketRare(RareInsoles, 26, "Лёгкие стельки", $"+{InsoleSpeedPercent}% к скорости бега", "buyRareInsoles", InsolesForgeShift),
            new MarketRare(RareCharm, 30, "Медный оберег", $"−{CharmGuardPercent}% входящего урона", "buyRareCharm", CharmForgeShift)
        };

        internal static IReadOnlyList<MarketRare> MarketRares => marketRares;

        internal MarketMerchant CurrentMerchant => Chapter switch
        {
            <= 2 => MarketMerchant.Kiosk,
            <= 5 => MarketMerchant.Quartermaster,
            <= 8 => MarketMerchant.Attendant,
            _ => MarketMerchant.Salvager
        };

        internal int WaterPrice => CurrentMerchant switch
        {
            MarketMerchant.Kiosk => 8,
            MarketMerchant.Quartermaster => 10,
            MarketMerchant.Attendant => 14,
            _ => 18
        };

        internal int RarePrice(MarketRare rare) => rare.Cost + (Chapter >= 9 ? 8 : Chapter >= 6 ? 4 : 0);

        private int MarketStock => CurrentMerchant switch
        {
            MarketMerchant.Kiosk => RareHerbs | RareTag,
            MarketMerchant.Quartermaster => RareTag | RareInsoles,
            MarketMerchant.Attendant => RareInsoles | RareCharm,
            _ => RareCharm | RareHerbs
        };

        internal bool HasRare(int bit) => (RareMask & bit) != 0;
        internal bool MerchantStocks(int bit) => Guest switch {
            1 => bit==RareHerbs||bit==RareCharm,
            2 => bit==RareInsoles||bit==RareTag,
            _ => (MarketStock & bit) != 0
        };

        internal int RareHealing => HasRare(RareHerbs) ? HerbHealing : 0;
        internal int RareIncome => HasRare(RareTag) ? TagIncome : 0;
        internal float RareSpeed => HasRare(RareInsoles) ? 1f + InsoleSpeedPercent / 100f : 1f;
        internal float RareDamageScale => HasRare(RareCharm) ? 1f - CharmGuardPercent / 100f : 1f;

        // All existing actions, including "master", continue down the caller's input path.
        internal bool MarketInput(string key)
        {
            if (!StoreOpen || CellarOpen)
                return false;
            if (BazaarInput(key))
                return true;

            foreach (var rare in marketRares)
            {
                if (rare.Key != key)
                    continue;
                int price = RarePrice(rare);
                if (!MerchantStocks(rare.Bit) || HasRare(rare.Bit) || Coins < price)
                    return false;

                Coins -= price;
                RareMask |= rare.Bit;
                return true;
            }
            return false;
        }
    }

    public sealed partial class SliceStage
    {
        private const string MarketInk = "251D19", MarketPaper = "F3DEAE", MarketIvory = "FFECC6";
        private const string MarketBrick = "813527", MarketPine = "234C43", MarketGold = "E6AE57";
        private const string MarketFaded = "DDD0AB", MarketMuted = "514336", MarketCut = "C9A677";
        private const int MarketCenter = 334, MarketRight = 794, MarketWidth = 442;

        void Market(SliceGame g)
        {
            if (!g.PanelOpen || !g.BagAvailable || g.StatsOpen || g.CellarOpen)
                return;

            bool shop = g.StoreOpen;
            string accent = shop ? MarketPine : MarketBrick;
            Box(0, 0, 1280, 720, "15110ED9", key: "close");
            Box(24, 24, 1232, 672, MarketInk, key: "panel");
            Box(28, 28, 1224, 664, MarketCut);
            Box(34, 34, 1212, 652, MarketPaper);
            Box(40, 40, 1200, 84, accent);
            Box(40, 120, 1200, 4, MarketGold);
            Box(48, 42, 270, 76, null, shop ? "ЛАВКА" : "РЮКЗАК", 44, MarketIvory);

            MarketButton(334, 57, 162, "I  /  Рюкзак", shop ? "bag" : null, active: !shop);
            MarketButton(506, 57, 162, g.StoreAvailable ? "B  /  Лавка" : "Лавка закрыта",
                g.StoreAvailable && !shop ? "store" : null, active: shop);
            Box(684, 57, 154, 48, MarketInk, $"Монеты  {g.Coins}", 20, MarketGold);
            Box(848, 57, 191, 48, MarketInk, $"ОЗ  {(int)Math.Ceiling(g.Life)} / {g.MaxLife}", 20, MarketIvory);
            MarketButton(1055, 57, 173, "Esc  /  Закрыть", "close");

            MarketPoster(g, shop, accent);
            MarketHeading(MarketCenter, 142, "РАСХОДНИКИ", accent);
            MarketWater(g);

            MarketHeading(MarketCenter, 360, "ПЕЧАТИ", accent);
            MarketPrint(g, 400, SliceGame.PowerPrint, "Печать силы", "+1 к урону оружия", "buyPower");
            MarketPrint(g, 480, SliceGame.LongDash, "Длинный рывок", "+33% к длине рывка", "buyDash");
            MarketPrint(g, 560, SliceGame.GuardPrint, "Печать защиты", "−25% урона от врагов", "buyGuard");

            MarketHeading(MarketRight, 142, "РЕДКОСТИ", accent);
            int y = 182;
            int rareCount = 0;
            foreach (var rare in SliceGame.MarketRares)
            {
                MarketRareSlot(g, y, rare);
                if (g.HasRare(rare.Bit))
                    rareCount++;
                y += 86;
            }
            MarketMaster(g);

            BazaarFooter(g, shop, rareCount);
        }

        private void MarketButton(int x, int y, int width, string label, string key, bool active = false)
        {
            string paper = active ? MarketGold : MarketInk;
            Box(x, y, width, 48, paper, label, 19, active ? MarketInk : MarketIvory, key ?? "panel");
        }

        private void MarketHeading(int x, int y, string title, string accent)
        {
            Box(x, y, MarketWidth, 32, accent, title, 19, MarketIvory);
            Cutout(x + 9, y + 10, 30, 12, MarketGold, 0, 6, 30, 0, 24, 12);
            Cutout(x + MarketWidth - 39, y + 10, 30, 12, MarketGold, 0, 0, 30, 6, 6, 12);
        }

        private void MarketPoster(SliceGame g, bool shop, string accent)
        {
            string title = "НА ПРИВАЛЕ", place = null;
            if (shop)
            {
                (title, place, accent) = g.CurrentMerchant switch
                {
                    SliceGame.MarketMerchant.Kiosk => ("КИОСКЁР", "Киоск у дороги", MarketBrick),
                    SliceGame.MarketMerchant.Quartermaster => ("ИНТЕНДАНТ", "Походный склад", "5A4329"),
                    SliceGame.MarketMerchant.Attendant => ("ПРОВОДНИЦА", "Лавка в пути", MarketPine),
                    _ => ("СТАРЬЁВЩИК", "Рынок на обочине", "59374B")
                };
            }

            if(shop&&g.Guest==1)(title,place,accent)=("ТРАВНИЦА","Тайная аптека","295244");
            if(shop&&g.Guest==2)(title,place,accent)=("ЧАСОВЩИК","Мастерская","473458");
            Box(44, 142, 272, 486, MarketInk);
            Box(48, 146, 264, 478, accent);
            Box(55, 153, 250, 464, MarketGold);
            Box(58, 156, 244, 458, accent);
            Box(58, 160, 244, 56, null, title, 29, MarketIvory);
            Box(72, 218, 216, 2, MarketGold);

            // Carved rays leave an uninterrupted centre for the existing portraits and icon.
            for (int i = 0; i < 9; i++)
            {
                int y = 240 + 24 * i;
                int skew = 3 * (4 - i);
                Cutout(62, y, 92, 26, MarketGold, 0, 12, 92, 12 + skew, 0, 17);
                Cutout(206, y, 92, 26, MarketGold, 0, 12 + skew, 92, 12, 92, 17);
            }
            Cutout(112, 248, 136, 176, MarketGold, 68, 0, 136, 62, 125, 127, 68, 176, 12, 130, 0, 63);
            Cutout(132, 266, 96, 142, MarketPaper, 48, 0, 96, 48, 88, 104, 48, 142, 9, 107, 0, 49);

            if(shop&&g.Guest!=0)GuestBadge(g.Guest);
            else if (shop)
                MarketMerchantPortrait(g.CurrentMerchant);
            else
                HudIcon(6, 180, 453, 196);

            Cutout(58, 455, 244, 41, MarketInk, 0, 15, 244, 0, 244, 41, 0, 41);
            for (int i = 0; i < 12; i++)
            {
                int x = 68 + 19 * i;
                Cutout(x, 476, 12, 9, MarketCut, 0, 8, 8, 0, 12, 0, 4, 9);
            }

            Box(58, 496, 244, 118, MarketInk);
            if (shop)
            {
                Box(62, 505, 236, 42, null, place, 23, MarketIvory);
                Box(62, 550, 236, 29, null, $"Глава {g.Chapter}", 18, MarketGold);
                if(g.Guest==0)Box(62, 581, 236, 25, null, "Улучшайте купленные редкости", 15, MarketIvory);
                else Box(65,577,230,31,MarketGold,"Вернуться в лавку",16,Black,"guest0");
            }
            else
            {
                int count = g.Drinks;
                string status = count == 0 ? "Расходников нет" : g.Life < g.MaxLife ? "Можно лечиться" : "Здоровье полное";
                Box(62, 505, 236, 42, null, $"Кипяток   {count} / {SliceGame.WaterLimit}", 23, MarketIvory);
                Box(62, 550, 236, 29, null, status, 18, MarketGold);
            }
        }

        private void MarketMerchantPortrait(SliceGame.MarketMerchant merchant)
        {
            switch (merchant)
            {
                case SliceGame.MarketMerchant.Kiosk:
                    Art("squarecast", 180, 472, 243, 68, 642, 532, 1230);
                    break;
                case SliceGame.MarketMerchant.Quartermaster:
                    Art("officer", 178, 471, 241, 170, 13, 598, 712, flip: true);
                    break;
                case SliceGame.MarketMerchant.Attendant:
                    Art("inspector", 180, 469, 235, flip:true, width:157);
                    break;
                case SliceGame.MarketMerchant.Salvager:
                    Art("stationcast",180,470,235,74,0,493,626);
                    break;
            }
        }

        private void MarketWater(SliceGame g)
        {
            const int y = 182;
            bool shop = g.StoreOpen;
            int count = g.Drinks, limit = SliceGame.WaterLimit, price = g.WaterPrice;
            string unavailable;
            if (shop)
                unavailable = count >= limit ? "Рюкзак полон" : MarketShortfall(g, price);
            else
                unavailable = count == 0 ? "Нет запаса" : g.Life >= g.MaxLife ? "Здоровье полное" : null;

            string label = shop ? MarketBuyLabel(price) : "Выпить";
            string key = unavailable == null ? (shop ? "buyWater" : "useWater") : null;
            int heal = SliceGame.WaterHealing + g.HealBonus;
            int restored = Math.Min(heal, Math.Max(0, g.MaxLife-(int)Math.Ceiling(g.Life)));
            string detail = shop ? $"{count} / {limit}   ·   до +{heal} ОЗ" :
                $"{count} / {limit}   ·   сейчас +{(count>0?restored:0)} ОЗ";
            MarketSlot(MarketCenter, y, 76, "Кипяток", detail, unavailable ?? label, key, shop ? MarketPine : MarketBrick);
            HudIcon(4, MarketCenter + 36, y + 68, 60);
        }

        private void MarketPrint(SliceGame g, int y, int print, string name, string effect, string buyKey)
        {
            bool owned = g.HasPrint(print);
            int price = SliceGame.Price(print);
            string status = owned ? "Действует" : g.StoreOpen ? MarketShortfall(g, price) : "Нет печати";
            MarketSlot(MarketCenter, y, 68, name, effect, status ?? MarketBuyLabel(price),
                status == null ? buyKey : null, MarketBrick);

            int x = MarketCenter + 36;
            if (print == SliceGame.LongDash)
                HudIcon(1, x, y + 60, 53);
            else if (print == SliceGame.GuardPrint)
                MarketShield(x, y + 34);
            else
            {
                Cutout(x - 20, y + 14, 40, 40, MarketGold, 20, 0, 27, 20, 20, 40, 13, 20);
                Cutout(x - 20, y + 14, 40, 40, MarketGold, 0, 20, 20, 13, 40, 20, 20, 27);
            }
        }

        private void MarketMaster(SliceGame g)
        {
            const int y = 530;
            int bit = g.MasterBit;
            bool hasOffer = bit != 0;
            bool owned = hasOffer && (g.MasterMask & bit) != 0;
            int price = hasOffer ? g.MasterPrice : 0;
            string status = owned ? "Действует" : !hasOffer ? "Нет улучшения"
                : g.StoreOpen ? MarketShortfall(g, price) : "В лавке";

            Box(MarketRight, y, MarketWidth, 98, MarketInk);
            Box(MarketRight + 2, y + 2, MarketWidth - 4, 94, MarketIvory);
            Box(MarketRight + 4, y + 4, 5, 90, MarketBrick);
            Box(MarketRight + 14, y + 5, 268, 22, null, "СПЕЦИАЛИЗАЦИЯ", 16, MarketBrick);
            string name = hasOffer ? g.MasterName ?? "Предмет в руках" : "Предмет в руках";
            string effect = hasOffer ? g.MasterEffect : "Для выбранного предмета нет улучшения";
            Box(MarketRight + 14, y + 27, 268, 24, null, name, MarketTextSize(name, 268, 21), MarketInk);
            MarketAction(MarketRight + MarketWidth - 152, y + 7, status ?? MarketBuyLabel(price),
                status == null ? "master" : null, MarketBrick);

            const int effectWidth = MarketWidth - 30;
            string copy = effect ?? "";
            if (copy.Length > 42 && copy.IndexOf('\n') < 0)
            {
                int middle = copy.Length / 2;
                int left = copy.LastIndexOf(' ', middle);
                int right = copy.IndexOf(' ', middle);
                int split = left <= 0 || (right >= 0 && right - middle < middle - left) ? right : left;
                if (split > 0)
                    copy = copy.Substring(0, split) + "\n" + copy.Substring(split + 1);
            }
            Box(MarketRight + 14, y + 51, effectWidth, 40, null, copy, MarketTextSize(copy, effectWidth, 18), MarketMuted);
        }

        private static int MarketTextSize(string value, int width, int preferred)
        {
            int longest = 1;
            foreach (string line in (value ?? "").Split('\n'))
                longest = Math.Max(longest, line.Length);
            return Math.Max(14, Math.Min(preferred, (width - 10) / longest));
        }

        private static string MarketBuyLabel(int price) => $"Купить · {price}";
        private static string MarketShortfall(SliceGame g, int price) => g.Coins < price ? $"Нужно {price} мон." : null;

        private void MarketSlot(int x, int y, int height, string name, string effect, string status, string key, string accent)
        {
            Box(x, y, MarketWidth, height, MarketInk);
            Box(x + 2, y + 2, MarketWidth - 4, height - 4, MarketIvory);
            Box(x + 5, y + 5, 62, height - 10, accent);
            Box(x + 71, y + 5, 214, (height - 10) / 2, null, name, 22, MarketInk);
            Box(x + 71, y + height / 2, 214, (height - 8) / 2, null, effect, 16, MarketMuted);
            MarketAction(x + MarketWidth - 152, y + (height - 44) / 2, status, key, accent);
        }

        private void MarketAction(int x, int y, string label, string key, string accent)
        {
            Box(x, y, 142, 44, key == null ? MarketFaded : accent, label, 16,
                key == null ? MarketMuted : MarketIvory, key ?? "panel");
        }

        private void MarketRareSeal(int x, int y, int bit)
        {
            switch (bit)
            {
                case SliceGame.RareHerbs:
                    Cutout(x - 19, y - 20, 38, 40, MarketGold, 0, 9, 20, 0, 38, 14, 27, 34, 10, 40);
                    Cutout(x - 9, y - 12, 19, 26, MarketPine, 0, 24, 17, 0, 19, 3, 3, 26);
                    Cutout(x - 10, y - 5, 29, 13, MarketPine, 0, 0, 29, 6, 28, 9, 0, 3);
                    break;
                case SliceGame.RareTag:
                    Cutout(x - 18, y - 21, 36, 42, MarketGold, 0, 11, 12, 0, 35, 3, 36, 42, 0, 39);
                    Box(x - 4, y - 13, 8, 6, MarketPine);
                    Box(x - 10, y + 2, 21, 3, MarketPine);
                    Box(x - 10, y + 10, 16, 3, MarketPine);
                    break;
                case SliceGame.RareInsoles:
                    Cutout(x - 18, y - 19, 35, 38, MarketGold, 0, 24, 12, 6, 24, 0, 34, 4, 35, 13, 16, 38, 2, 36);
                    Cutout(x - 10, y - 11, 21, 24, MarketPine, 0, 21, 18, 0, 21, 2, 3, 24);
                    break;
                case SliceGame.RareCharm:
                    MarketShield(x, y);
                    break;
            }
        }

        private void MarketShield(int x, int y)
        {
            Cutout(x - 19, y - 21, 38, 42, MarketGold, 0, 7, 19, 0, 38, 7, 33, 29, 19, 42, 5, 29);
            Cutout(x - 7, y - 12, 14, 24, MarketInk, 7, 0, 14, 11, 7, 24, 0, 11);
        }
    }
}
