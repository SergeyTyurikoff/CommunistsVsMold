using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        private enum SupplyPanel { Closed, Bag, Store, Stats }

        private const int StartingCoins = 14, CoinLimit = 999;
        internal const int WaterPrice = 8, WaterLimit = 3, WaterHealing = 18;
        internal const int MedkitPrice = 14, MedkitLimit = 2, MedkitHealing = 36;

        private SupplyPanel supplyPanel;
        private int drinks, medkits;
        private (int Coins, int Drinks, int Medkits) bagCheckpoint;

        public int Coins { get; private set; }
        public int Drinks => drinks;
        public bool PanelOpen => StreetOpen || CellarOpen || BagOpen || StoreOpen || StatsOpen;

        internal int Medkits => medkits;
        internal bool BagAvailable => !Exhibition&&Chapter!=11&&!TwinScene&&!Flow.Campaign.ItemsConfiscated && !Lost && !Flow.Done && Id != "03.12" && Id != "03.05"
            && (OnRoad || Arena);
        internal bool StoreAvailable => BagAvailable && OnRoad && !Arena;
        internal bool StoreOpen => supplyPanel == SupplyPanel.Store && StoreAvailable;
        private bool BagOpen => supplyPanel == SupplyPanel.Bag && BagAvailable;

        private void ResetBag()
        {
            run=default;growth=default;ArchiveOpen=false;ClearReport();
            Upgrades=0;CellarOpen=TeaTaken=false;
            Coins = StartingCoins;
            drinks = medkits = 0;
            SaveBag();
        }

        private void SaveBag()
        {
            savedRun=run;savedGrowth=growth;
            savedPrints=Upgrades;
            bagCheckpoint = (Coins, drinks, medkits);
            supplyPanel = SupplyPanel.Closed;
        }

        private void RestoreBag()
        {
            run=savedRun;growth=savedGrowth;
            Upgrades=savedPrints;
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
                case "stats" when CanInspect:
                    ArchiveOpen=false;
                    supplyPanel = StatsOpen ? SupplyPanel.Closed : SupplyPanel.Stats;
                    return true;
                case "vitality": case "speed": case "defense": return Raise(key);
                case "bag" when BagAvailable:
                    supplyPanel = BagOpen ? SupplyPanel.Closed : SupplyPanel.Bag;
                    return true;
                case "store" when StoreAvailable:
                    Guest=0;
                    supplyPanel = StoreOpen ? SupplyPanel.Closed : SupplyPanel.Store;
                    return true;
                case "close" when PanelOpen:
                    supplyPanel = SupplyPanel.Closed;
                    return true;
                case "buyPower":return BuyPrint(PowerPrint);
                case "buyDash":return BuyPrint(LongDash);
                case "buyGuard":return BuyPrint(GuardPrint);
                case "buyWater" when StoreOpen:
                    return BuySupply(ref drinks, WaterPrice, WaterLimit);
                case "buyMedkit" when StoreOpen:
                    return BuySupply(ref medkits, MedkitPrice, MedkitLimit);
                case "useWater" when BagOpen:
                case "quickWater" when BagAvailable && !PanelOpen:
                    return UseSupply(ref drinks, WaterHealing);
                case "useMedkit" when BagOpen:
                case "quickMedkit" when BagAvailable && !PanelOpen:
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
            if (stock <= 0 || Life >= MaxLife)
                return false;

            stock--;
            Life = Math.Min(MaxLife, Life + healing + HealBonus);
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
            if (g.StatsOpen) { StatsPanel(g); return; }
            if (g.PanelOpen && !g.StreetOpen) Market(g);
        }
    }
}
