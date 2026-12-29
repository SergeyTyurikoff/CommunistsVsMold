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
        internal const int GunCount = 4;
        private static readonly int[] KitRounds = { 1, 2, 2, 6 };

        internal bool WorkshopOpen { get; private set; }
        internal bool OwnsMagazineKit(int id)=>id>=0&&id<GunCount&&(run.weaponKits&(1<<id))!=0;
        internal int MagazineKitBonus(int id)=>OwnsMagazineKit(id)?KitRounds[id]:0;
        internal int WorkshopPrice(int id)=>MasterPriceFor(Equipment[id])+6;
        internal string WorkshopKitLabel(int id){
            int capacity=BaseWeaponClip(Equipment[id]);
            return (id==2?"«Семёрка» · магазин":"Магазин")+$" {capacity} → {capacity+KitRounds[id]}";
        }
        internal string WorkshopMasteryLabel(int id)=>id switch{
            0=>"Оглушение · 0,15 → 0,33 с",
            1=>EarlyControls?"Пауза · 0,28 → 0,21 с":"Пауза · 0,125 → 0,09 с",
            2=>"+1 к урону каждого попадания",
            _=>"Очередь · 3 → 4 выстрела"
        };

        internal string SetStatus(bool travel){
            bool active=travel?TravelSynergy:HerbalSynergy;
            string bonus=travel?$"+{TravelSynergySpeed}% бег":$"+{HerbalSynergyHeal} ОЗ от кипятка";
            string pieces=travel?"бирка и стельки":"сбор и оберег";
            return active?$"Комплект: {pieces} · {bonus}":$"{pieces} · оба ур. 2 → {bonus}";
        }

        // The first four mastery bits follow the same firearm order.
        internal static bool ValidWeaponKits(int kits,int masters)=>
            kits>=0&&kits<(1<<GunCount)&&(kits&masters)==0;

        internal bool CanTuneWeapon(string item){
            int id=Array.IndexOf(Equipment,item);
            return InventoryOpen&&StoreOpen&&Chapter!=11&&OwnsGear(id)&&!HasMastery(item)&&!OwnsMagazineKit(id);
        }

        private bool BuyWeaponMastery(string item){
            if(!CanTuneWeapon(item))return false;
            int price=MasterPriceFor(item);
            if(Coins<price)return false;
            Coins-=price;
            run.masters|=1<<Array.IndexOf(MasterIds,item);
            return true;
        }

        private bool WorkshopInput(string key){
            if(key=="workshop"){
                WorkshopOpen=!WorkshopOpen;
                return true;
            }
            if(!WorkshopOpen)return false;
            for(int id=0;id<GunCount;id++){
                string item=Equipment[id];
                if(key=="tune:"+item)return BuyWeaponMastery(item);
                if(key!="kit:"+item)continue;
                int price=WorkshopPrice(id);
                if(!CanTuneWeapon(item)||Coins<price)return false;
                int rounds=RoundsFor(item);
                Coins-=price;
                run.weaponKits|=1<<id;
                magazineRounds[item]=rounds;
                return true;
            }
            return false;
        }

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
            // Upgrading an owned rare should compete with buying a second rare
            // once the later shops offer both sets of equipment.
            int labor = Chapter >= WatchmakerChapter ? rare.Cost * 3 / 4 : rare.Cost;
            return labor + (nextLevel == MaxForgeLevel ? 12 : 0) - (discount ? BazaarDiscount : 0);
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
