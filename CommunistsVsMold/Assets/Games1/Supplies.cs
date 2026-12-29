using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        private enum SupplyPanel { Closed, Bag, Store, Stats }

        private const int StartingCoins = 14, CoinLimit = 999;
        internal const int WaterLimit = 6, WaterHealing = 18;
        // The legacy medkits field now holds bottles of moonshine.
        internal const int MedkitLimit = 2, MoonshineHealing = 42;

        private SupplyPanel supplyPanel;
        private int drinks, medkits;
        private (int Coins, int Drinks, int Medkits) bagCheckpoint;

        public int Coins { get; private set; }
        public int Drinks => drinks;
        public bool PanelOpen => StreetOpen || CellarOpen || BagOpen || StoreOpen || StatsOpen;

        internal int Medkits => medkits;
        internal bool CanAddWater => !Flow.Campaign.ItemsConfiscated && drinks < WaterLimit;
        internal bool MoonshineUnlocked => Flow.Campaign.Skills.Contains("turbo");
        internal int MoonshinePrice => WaterPrice + WaterPrice / 2;
        internal bool CanAddMoonshine => MoonshineUnlocked && !Flow.Campaign.ItemsConfiscated && medkits < MedkitLimit;
        internal bool CanDrinkMoon => BagAvailable && MoonshineUnlocked && medkits > 0 && Life < MaxLife;
        internal int WaterRecovery => WaterHealing + HealBonus;
        internal bool PreferMoon => CanDrinkMoon && (drinks == 0 || MaxLife - Life >= Math.Min(WaterRecovery + 12, MoonshineHealing));
        internal bool BagAvailable => !Exhibition&&!TwinScene&&!Flow.Campaign.ItemsConfiscated && !Lost && !Flow.Done && Id != "03.12"
            && (OnRoad || Arena || Id == "03.05" || Id == "02.09" && !CellarOpen);
        // Keep the first kiosk, stops before major fights, and the two kiosks on the Shawarma approach.
        internal float StoreWorld => Id=="09.03"&&WorldX>(origin+goal)*.5f
            ? goal-360f : origin + Math.Min(100f, Math.Max(0, goal-origin)*.15f);
        internal bool StorePresent => OnRoad && !Arena && !Mounted && !Exhibition && !TwinScene && !ShawarmaFight &&
            !Flow.Campaign.ItemsConfiscated &&
            Id is "02.02" or "02.03" or "03.01" or "03.07" or "03.13" or "04.01" or "05.01" or
                "06.01" or "07.06" or "08.01" or "09.03" or "10.02" or "12.01";
        internal bool StoreAvailable => BagAvailable && StorePresent && Math.Abs(WorldX-StoreWorld)<=160f;
        internal bool StoreOpen => supplyPanel == SupplyPanel.Store && StoreAvailable;
        private bool BagOpen => supplyPanel == SupplyPanel.Bag && BagAvailable;

        private void SetSupplyPanel(SupplyPanel panel)
        {
            supplyPanel = panel;
            PickingReserve = WorkshopOpen = KitPage = CharmPage = false;
        }

        private void ResetBag()
        {
            run=default;growth=default;ArchiveOpen=false;ClearReport();
            Upgrades=0;PounceHistory=0;CellarOpen=TeaTaken=false;
            Coins = StartingCoins;
            drinks = medkits = 0;
            SaveBag();
        }

        private void SaveBag()
        {
            ResetKitTimers();
            savedRun=run;savedGrowth=growth;
            Array.Copy(weaponUsage,savedUsage,7);savedSquareRoute=squareRoute;savedPounces=PounceHistory;
            savedPrints=Upgrades;
            bagCheckpoint = (Coins, drinks, medkits);
            SetSupplyPanel(SupplyPanel.Closed);
        }

        private void RestoreBag()
        {
            ResetKitTimers();
            run=savedRun;growth=savedGrowth;
            ImportWeaponUsage(savedUsage);squareRoute=savedSquareRoute;PounceHistory=savedPounces;
            Upgrades=savedPrints;
            (Coins, drinks, medkits) = bagCheckpoint;
            SetSupplyPanel(SupplyPanel.Closed);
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
            if(KitPage&&key is "buyWater" or "buyMoon" or "sellWater" or "sellMoon")return false;
            switch (key)
            {
                case "stats" when CanInspect:
                    ArchiveOpen=false;
                    SetSupplyPanel(StatsOpen ? SupplyPanel.Closed : SupplyPanel.Stats);
                    return true;
                case "vitality": case "speed": case "defense": return Raise(key);
                case "bag" when BagAvailable:
                    SetSupplyPanel(BagOpen ? SupplyPanel.Closed : SupplyPanel.Bag);
                    return true;
                case "store" when StoreAvailable:
                    Guest=0;
                    SetSupplyPanel(StoreOpen ? SupplyPanel.Closed : SupplyPanel.Store);
                    return true;
                case "close" when PanelOpen:
                    SetSupplyPanel(SupplyPanel.Closed);
                    return true;
                case "buyPower":return BuyPrint(PowerPrint);
                case "buyDash":return BuyPrint(LongDash);
                case "buyGuard":return BuyPrint(GuardPrint);
                case "buyWater" when StoreOpen:
                    return BuyDose(ref drinks, WaterLimit, WaterPrice);
                case "sellWater" when StoreOpen:
                    return SellDose(ref drinks, WaterPrice / 2);
                case "buyMoon" when StoreOpen && MoonshineUnlocked:
                    return BuyDose(ref medkits, MedkitLimit, MoonshinePrice);
                case "sellMoon" when StoreOpen && MoonshineUnlocked:
                    return SellDose(ref medkits, MoonshinePrice / 2);
                case "useWater" when BagOpen || StoreOpen:
                case "quickWater" when BagAvailable && !PanelOpen:
                    return UseDose(ref drinks, WaterHealing + HealBonus);
                case "useMoon" when MoonshineUnlocked && (BagOpen || StoreOpen):
                case "quickMoon" when CanDrinkMoon && !PanelOpen:
                    if(!UseDose(ref medkits, MoonshineHealing))return false;
                    // Buying, selling, cancelling or drinking at full health must not infect.
                    run.doses=Math.Min(99,run.doses+1);
                    DoseLineLeft=2.2f;
                    MarkMove("ПЛЕСЕНЬ   "+(int)Math.Round(Infection*100)+" %",1.3f);
                    return true;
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

        bool TryAddMoonshine()
        {
            if (!CanAddMoonshine) return false;
            medkits++;
            MarkMove("САМОГОНКА В РЮКЗАКЕ   /   2",1.25f);
            return true;
        }

        // Call from the one-time story award after learning turbo.
        internal void GrantMoonshine()
        {
            if (MoonshineUnlocked && !Flow.Campaign.ItemsConfiscated && medkits == 0)
                medkits = 1;
        }

        private bool BuyDose(ref int count, int limit, int price)
        {
            if (count >= limit || Coins < price)
                return false;

            Coins -= price;
            count++;
            return true;
        }

        internal bool CanReceiveSale(int refund) => Coins <= CoinLimit - refund;

        private bool SellDose(ref int count, int refund)
        {
            if (count <= 0 || !CanReceiveSale(refund))
                return false;

            count--;
            Coins += refund;
            return true;
        }

        private bool UseDose(ref int count, int healing)
        {
            if (count <= 0 || Life >= MaxLife)
                return false;

            count--;
            Life = Math.Min(MaxLife, Life + healing);
            // Close after a dose so a repeated click cannot spend the next item.
            SetSupplyPanel(SupplyPanel.Closed);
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
