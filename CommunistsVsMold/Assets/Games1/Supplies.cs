using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        private enum SupplyPanel { Closed, Bag, Store, Stats }

        private const int StartingCoins = 14, CoinLimit = 999;
        internal const int WaterLimit = 3, WaterHealing = 18;
        // Legacy checkpoint limit. Keep the saved stock readable without exposing medkits in play.
        internal const int MedkitLimit = 2;

        private SupplyPanel supplyPanel;
        private int drinks, medkits;
        private (int Coins, int Drinks, int Medkits) bagCheckpoint;

        public int Coins { get; private set; }
        public int Drinks => drinks;
        public bool PanelOpen => StreetOpen || CellarOpen || BagOpen || StoreOpen || StatsOpen;

        internal int Medkits => medkits;
        internal bool CanAddWater => !Flow.Campaign.ItemsConfiscated && drinks < WaterLimit;
        internal bool BagAvailable => !Exhibition&&!TwinScene&&!Flow.Campaign.ItemsConfiscated && !Lost && !Flow.Done && Id != "03.12"
            && (OnRoad || Arena || Id == "03.05" || Id == "02.09" && !CellarOpen);
        // The last stop before Shawarma also has a kiosk. Both shops are at fixed world positions.
        internal float StoreWorld => Id=="09.03"&&WorldX>(origin+goal)*.5f
            ? goal-360f : origin + Math.Min(100f, Math.Max(0, goal-origin)*.15f);
        internal bool StorePresent => OnRoad && !Arena && !Mounted && !Exhibition && !TwinScene && !ShawarmaFight &&
            Chapter>=2 && !Flow.Campaign.ItemsConfiscated;
        internal bool StoreAvailable => BagAvailable && StorePresent && Math.Abs(WorldX-StoreWorld)<=160f;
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

        private void SpaceRoadWater()
        {
            if (Chapter <= 4 || Water.Length < 2) return;

            int minSpacing = Chapter >= 9 ? 1650 : 1450;
            Array.Sort(Water);
            int kept = 1;
            for (int i = 1; i < Water.Length; i++)
                if (Water[i] - Water[kept - 1] >= minSpacing)
                    Water[kept++] = Water[i];
            var spaced = new int[kept];
            Array.Copy(Water, spaced, kept);
            Water = spaced;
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
                    if (Coins < WaterPrice || !TryAddWater())
                        return false;
                    Coins -= WaterPrice;
                    return true;
                case "useWater" when BagOpen:
                case "quickWater" when BagAvailable && !PanelOpen:
                    return UseWater();
                default:
                    return false;
            }
        }

        private bool TryAddWater()
        {
            if (!CanAddWater)
                return false;

            drinks++;
            return true;
        }

        private bool UseWater()
        {
            if (drinks <= 0 || Life >= MaxLife)
                return false;

            drinks--;
            Life = Math.Min(MaxLife, Life + WaterHealing + HealBonus);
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
