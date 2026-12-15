using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        private enum SupplyPanel { Closed, Bag, Store }

        private const int StartingCoins = 14, CoinLimit = 999;
        internal const int WaterPrice = 8, WaterLimit = 3, WaterHealing = 18;
        internal const int MedkitPrice = 14, MedkitLimit = 2, MedkitHealing = 36;

        private SupplyPanel supplyPanel;
        private int drinks, medkits;
        private (int Coins, int Drinks, int Medkits) bagCheckpoint;

        public int Coins { get; private set; }
        public int Drinks => drinks;
        public bool PanelOpen => BagOpen || StoreOpen;

        internal int Medkits => medkits;
        internal bool BagAvailable => !Lost && !Flow.Done && Id != "03.12" && Id != "03.05"
            && (OnRoad || Arena);
        internal bool StoreAvailable => BagAvailable && OnRoad && !Arena;
        internal bool StoreOpen => supplyPanel == SupplyPanel.Store && StoreAvailable;
        private bool BagOpen => supplyPanel == SupplyPanel.Bag && BagAvailable;

        private void ResetBag()
        {
            Coins = StartingCoins;
            drinks = medkits = 0;
            SaveBag();
        }

        private void SaveBag()
        {
            bagCheckpoint = (Coins, drinks, medkits);
            supplyPanel = SupplyPanel.Closed;
        }

        private void RestoreBag()
        {
            (Coins, drinks, medkits) = bagCheckpoint;
            supplyPanel = SupplyPanel.Closed;
        }

        private void Reward(int coins)
        {
            if (coins > 0)
                Coins += Math.Min(coins, CoinLimit - Coins);
        }

        private bool BagInput(string key)
        {
            switch (key)
            {
                case "bag" when BagAvailable:
                    supplyPanel = BagOpen ? SupplyPanel.Closed : SupplyPanel.Bag;
                    return true;
                case "store" when StoreAvailable:
                    supplyPanel = StoreOpen ? SupplyPanel.Closed : SupplyPanel.Store;
                    return true;
                case "close" when PanelOpen:
                    supplyPanel = SupplyPanel.Closed;
                    return true;
                case "buyWater" when StoreOpen:
                    return BuySupply(ref drinks, WaterPrice, WaterLimit);
                case "buyMedkit" when StoreOpen:
                    return BuySupply(ref medkits, MedkitPrice, MedkitLimit);
                case "useWater" when BagOpen:
                    return UseSupply(ref drinks, WaterHealing);
                case "useMedkit" when BagOpen:
                    return UseSupply(ref medkits, MedkitHealing);
                default:
                    return false;
            }
        }

        private bool BuySupply(ref int stock, int price, int limit)
        {
            if (Coins < price || stock >= limit)
                return false;

            Coins -= price;
            stock++;
            return true;
        }

        private bool UseSupply(ref int stock, int healing)
        {
            if (stock <= 0 || Life >= 100)
                return false;

            stock--;
            Life = Math.Min(100, Life + healing);
            // Close after a dose so a repeated click cannot spend the next item.
            supplyPanel = SupplyPanel.Closed;
            return true;
        }
    }

    public sealed partial class SliceStage
    {
        private const string SupplyRed = "852F27", SupplyPaper = "EAD8B0", SupplyMuted = "514638";

        void BagOverlay(SliceGame g)
        {
            if (!g.BagAvailable)
                return;

            if (!g.PanelOpen)
            {
                if (g.Arena)
                    SupplyButton(1040, 84, 216, "I   /   Рюкзак", "bag");
                else
                {
                    SupplyButton(432, 20, 214, "I   /   Рюкзак", "bag");
                    SupplyButton(658, 20, 242, $"B   /   Лавка    ·    {g.Coins} мон.", "store");
                }
                return;
            }

            bool shop = g.StoreOpen;
            Box(0, 0, 1280, 720, "18130DB5", key: "close");
            Box(344, 178, 592, 364, Gold, key: "panel");
            Box(347, 181, 586, 358, Black);
            Box(347, 181, 586, 75, SupplyRed);
            Box(347, 254, 586, 2, Gold);

            Box(368, 197, 138, 42, shop ? Black : Gold, "РЮКЗАК", 18, shop ? Cream : Black, shop ? "bag" : "panel");
            if (g.StoreAvailable)
                Box(514, 197, 138, 42, shop ? Gold : Black, "ЛАВКА", 18, shop ? Black : Cream, shop ? "panel" : "store");
            Box(743, 197, 169, 42, Black, "Esc   /   Закрыть", 17, Gold, "close");
            Box(368, 264, 258, 33, null, $"МОНЕТЫ   {g.Coins}", 17, Gold);
            Box(654, 264, 258, 33, null, $"ЖИЗНЬ   {(int)Math.Ceiling(g.Life)} / 100", 17, Cream);

            SupplyRow(g, 307, "Кипяток", g.Drinks, SliceGame.WaterLimit, SliceGame.WaterHealing,
                SliceGame.WaterPrice, "buyWater", "Выпить", "useWater");
            SupplyRow(g, 417, "Аптечка", g.Medkits, SliceGame.MedkitLimit, SliceGame.MedkitHealing,
                SliceGame.MedkitPrice, "buyMedkit", "Применить", "useMedkit");
        }

        private void SupplyButton(int x, int y, int width, string label, string key)
        {
            Box(x, y, width, 44, SupplyRed, label, 19, Cream, key);
            Box(x, y + 42, width, 2, Gold);
        }

        private void SupplyRow(SliceGame g, int y, string name, int stock, int limit, int healing,
            int price, string buyKey, string useLabel, string useKey)
        {
            bool shop = g.StoreOpen;
            string label = shop ? $"Купить за {price}" : useLabel;
            string key = shop ? buyKey : useKey;
            string unavailable = shop ? (stock >= limit ? "Рюкзак полон" : g.Coins < price ? $"Нужно монет · {price}" : "")
                : (stock == 0 ? "Нет в рюкзаке" : g.Life >= 100 ? "Здоровье полное" : "");
            bool enabled = unavailable.Length == 0;

            Box(368, y, 544, 100, SupplyPaper);
            Box(368, y, 6, 100, SupplyRed);
            if(buyKey=="buyWater")
                Art("props",418,y+81,66,695,634,1214,1210);
            else{
                Box(389,y+27,58,47,Black);
                Box(392,y+30,52,41,SupplyRed);
                Box(412,y+36,12,29,Cream);
                Box(403,y+45,30,11,Cream);
                Box(405,y+20,26,8,Black);
                Box(409,y+23,18,4,SupplyPaper);
            }
            Box(456, y + 11, 204, 33, null, name, 25, Black);
            Box(456, y + 49, 204, 30, null, $"+{healing} ОЗ   ·   {stock} / {limit}", 17, SupplyMuted);
            Box(669, y + 25, 225, 50, enabled ? SupplyRed : SupplyMuted,
                enabled ? label : unavailable, 18, Cream, enabled ? key : null);
        }
    }
}
