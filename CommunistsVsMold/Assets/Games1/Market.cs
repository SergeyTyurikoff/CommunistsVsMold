using System;
using System.Collections.Generic;
using System.Linq;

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
            internal string SellAction => "sell" + Key.Substring(3);
            internal string SalvageAction(int level) => "strip" + level + Key.Substring(3);
            internal int Refund => Cost / 2;
            internal int SalvageRefund(int level) => Refund + (level - 1) * (Cost / 4);
        }

        private static readonly MarketRare[] marketRares =
        {
            new MarketRare(RareHerbs, 28, "Травяной сбор", $"+{HerbHealing} ОЗ от кипятка", "buyRareHerbs", HerbsForgeShift),
            new MarketRare(RareTag, 34, "Счётная бирка", $"+{TagIncome} монеты за 3 победы", "buyRareTag", TagForgeShift),
            new MarketRare(RareInsoles, 38, "Лёгкие стельки", $"+{InsoleSpeedPercent}% к скорости бега", "buyRareInsoles", InsolesForgeShift),
            new MarketRare(RareCharm, 45, "Медный оберег", $"−{CharmGuardPercent}% входящего урона", "buyRareCharm", CharmForgeShift)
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

        internal int RarePrice(MarketRare rare) => rare.Cost + (Chapter >= 9 ? 12 : Chapter >= 6 ? 6 : 0);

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

        internal string RareEffect(MarketRare rare){
            int rank=ForgeLevel(rare)-1;
            if(rank<=0)return rare.Effect;
            return rare.Bit switch{
                RareHerbs=>$"+{HerbHealing+HealingPerForge*rank} ОЗ от кипятка",
                RareTag=>$"+{TagIncome+IncomePerForge*rank} мон. за 3 · до выплаты {3-(Chapter<=3?run.wins:roadCashVictories)%3}",
                RareInsoles=>$"Бег ×{RareSpeed*(1f+SpeedPerForge*rank/100f):0.00}",
                _=>$"Входящий урон ×{RareDamageScale*ForgeGuard:0.00}"
            };
        }

        internal bool CanEquipFromBag(string item) =>
            (BagOpen || StoreOpen) && !CellarOpen && !StreetOpen && CanSwitch &&
            Id is not ("03.05" or "03.11" or "03.14") && (Id != "02.06" || Beat > 0) &&
            item != Flow.Selected && OwnsGear(Array.IndexOf(Equipment,item));

        // All existing actions, including "master", continue down the caller's input path.
        internal bool MarketInput(string key)
        {
            if(CharmInput(key))return true;
            if(CharmPage)return false;
            if(KitInput(key))return true;
            if(ReserveInput(key))return true;
            if(InventoryOpen&&key!=null&&key.StartsWith("pack:",StringComparison.Ordinal)){
                SyncPack();
                if(!int.TryParse(key.Substring(5),out int id)||Pack.Cell(id)<0)return false;
                if(PickingReserve)return TryAssignReserve(id);
                if(id>=PackGrid.WeaponCount){ PackPin=id;return true; }
                key="equip:"+Equipment[id];
            }
            const string equipPrefix = "equip:";
            if (key != null && key.StartsWith(equipPrefix, StringComparison.Ordinal))
            {
                string item = key.Substring(equipPrefix.Length);
                if (!CanEquipFromBag(item))
                    return false;

                Flow.RestoreSelection(item);
                if (Flow.Selected != item)
                    return false;
                CancelReload();
                burst = 0;
                return true;
            }

            if (!StoreOpen || !InventoryOpen)
                return false;
            if(KitPage)return false;
            if(WorkshopOpen||key=="workshop")return WorkshopInput(key);
            if (BazaarInput(key))
                return true;

            foreach (var rare in marketRares)
            {
                int level=ForgeLevel(rare);
                if (level>0&&key==(level==1?rare.SellAction:rare.SalvageAction(level)))
                {
                    int refund=rare.SalvageRefund(level);
                    if (!CanReceiveSale(refund))
                        return false;

                    RareMask &= ~rare.Bit;
                    run.forge &= ~(15 << rare.ForgeShift);
                    Coins += refund;
                    SyncPack();
                    return true;
                }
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
        private const string MarketSlate = "382E25", MoonGreen = "80C66C";
        const int GoodsX=37, GoodsWidth=578, GoodsCell=284;
        void MarketFrame(int x,string title,string subtitle){
            Box(x,6,622,708,"0F0C0B",key:"panel");
            Art("pillframe",x+311,713,706,width:620);
            Box(x+19,24,584,671,"1C120FB8");
            Box(x+23,28,576,43,MarketBrick);
            Box(x+23,71,576,2,MarketGold);
            Box(x+31,28,285,43,null,title,25,MarketIvory);
            Box(x+326,33,265,32,"301C15",subtitle,16,MarketGold);
            for(int i=0;i<2;i++){
                int r=x+(i==0?25:597);
                Box(r-3,46,6,6,MarketGold);
                Box(r-3,676,6,6,MarketGold);
            }
        }

        void Market(SliceGame g){
            if(!g.InventoryOpen)return;
            g.SyncPack();
            Box(0,0,1280,720,g.StoreOpen?"100B09BB":"100B0948",key:"close");
            if(g.CharmPage)CharmShop(g);
            else if(g.StoreOpen&&g.KitPage)KitShop(g);
            else if(g.StoreOpen&&g.WorkshopOpen)MarketWorkshop(g);
            else if(g.StoreOpen){
                string merchant=(g.Guest,g.CurrentMerchant) switch{
                    (1,_)=>"ТРАВНИЦА",(2,_)=>"ЧАСОВЩИК",
                    (_,SliceGame.MarketMerchant.Kiosk)=>"КИОСК У ДОРОГИ",
                    (_,SliceGame.MarketMerchant.Quartermaster)=>"ПОХОДНЫЙ СКЛАД",
                    (_,SliceGame.MarketMerchant.Attendant)=>"ЛАВКА В ПУТИ",_=>"РЫНОК НА ОБОЧИНЕ"
                };
                MarketFrame(15,merchant,$"В кошельке   {g.Coins} мон.");
                int right=GoodsX+GoodsWidth-GoodsCell;
                MarketSupply(g,GoodsX,112,false);
                MarketSupply(g,right,112,true);
                MarketPrint(g,GoodsX,210,SliceGame.PowerPrint,"Печать силы","+1 к урону оружия","buyPower");
                MarketPrint(g,right,210,SliceGame.LongDash,"Длинный рывок","+33% к длине рывка","buyDash");
                MarketPrint(g,GoodsX,308,SliceGame.GuardPrint,"Печать защиты","−25% урона от врагов","buyGuard");
                MarketMaster(g,right,308);
                for(int i=0;i<4;i++)MarketRareOffer(g,i%2==0?GoodsX:right,402+88*(i/2),SliceGame.MarketRares[i]);
                Box(38,574,576,20,MarketInk,g.SetStatus(false),14,g.HerbalSynergy?MarketGold:MarketCut);
                Box(38,597,576,20,MarketInk,g.SetStatus(true),14,g.TravelSynergy?MarketGold:MarketCut);
                Box(38,621,283,33,g.BazaarHerbalist?MarketPine:MarketSlate,g.BazaarHerbalist?"Травница  ·  сбор и оберег":$"Травница  ·  с гл. {SliceGame.HerbalistChapter}, разговор E",15,MarketIvory,g.BazaarHerbalist?"guest1":"panel");
                Box(331,621,283,33,g.BazaarWatchmaker?MarketPine:MarketSlate,g.BazaarWatchmaker?"Часовщик  ·  бирка и стельки":$"Часовщик  ·  победы {g.Wins}/{SliceGame.WatchmakerWins}",15,MarketIvory,g.BazaarWatchmaker?"guest2":"panel");
                Box(38,660,283,29,MarketPine,"Снаряжение   →",16,MarketIvory,"kitPage");
                Box(331,660,283,29,MarketInk,g.Guest==0?"I    /    Оставить только рюкзак":"←    К лавочнику",16,MarketGold,g.Guest==0?"bag":"guest0");
            }
            MarketBag(g);
            if(g.StoreOpen){
                ShelfTab(38,"ПРИПАСЫ","marketGoods",!g.CharmPage&&!g.WorkshopOpen&&!g.KitPage);
                ShelfTab(232,"АМУЛЕТЫ  "+g.EquippedCharms+" / 2","charms",g.CharmPage);
                ShelfTab(426,"ОРУЖИЕ","marketWeapons",g.WorkshopOpen);
            }else Box(1036,73,170,28,MarketPine,"АМУЛЕТЫ  "+g.EquippedCharms+" / 2",15,MarketIvory,"charms");

            void ShelfTab(int x,string label,string key,bool active){
                Box(x,77,187,27,active?MarketGold:MarketSlate,label,15,active?MarketInk:MarketIvory,active?"panel":key);
            }
        }

        void PaperSlot(SliceGame g,int x,int y,string caption,int id,bool reserve=false){
            bool drag=reserve&&g.CanAssignReserve(g.PackDrag)&&SliceGame.ReserveSlot(g.PackX,g.PackY);
            string key=reserve?"reserve:pick":id<0?"panel":id<PackGrid.WeaponCount?"equip:"+SliceGame.Equipment[id]:"pack:"+id;
            Box(x,y,114,85,drag?"80C9AB":id>=0?MarketGold:"846641",key:key);
            Box(x+2,y+2,110,81,"16130FEF");
            Box(x+3,y+3,108,22,id>=0||reserve?MarketPine:MarketSlate,caption,14,MarketIvory);
            if(id<0){
                string empty=reserve?(g.Pack.Reserve>=0?"Недоступен":"Назначить"):"—";
                Box(x+4,y+29,106,47,null,empty,reserve?15:24,MarketCut);return;
            }
            ItemIcon(id,x+57,y+47,92,39);
            Box(x+3,y+65,108,18,null,id switch{5=>"Проводница",9=>"Стельки",10=>"Оберег",
                _ when id<PackGrid.WeaponCount=>g.ShortItemName(id),_=>g.ItemName(id)},13,MarketGold);
        }

        private void MarketBag(SliceGame g){
            MarketFrame(646,"РЮКЗАК",$"ОЗ   {(int)Math.Ceiling(g.Life)} / {g.MaxLife}     ·     {g.Coins} мон.");
            int equipped=g.Equipped;
            int reserve=g.ReserveGear;
            // Cut the standing figure directly from the player's existing pose sheet.
            Box(829,82,256,207,"20161495");
            for(int i=0;i<12;i++){
                double a=i*Math.PI/6;
                Stroke(957,181,957+99*(float)Math.Cos(a),181+95*(float)Math.Sin(a),1,"B88D493D");
            }
            Art("poses",957,293,214,44,15,432,499);
            void CharmSlot(int x,int y,int id,string hint){
                bool owned=g.Pack.Cell(id)>=0;
                Box(x,y,48,48,owned?MarketGold:"926B3D",key:owned?"pack:"+id:"panel");
                Box(x+2,y+2,44,44,owned?MarketPine:"231C16D8");
                if(owned)ItemIcon(id,x+24,y+24,40,40);
                else Box(x+2,y+2,44,44,null,hint,13,MarketCut);
            }
            Stroke(804,148,912,165,1,MarketCut);
            Stroke(1114,148,995,166,1,MarketCut);
            Stroke(804,236,927,238,1,MarketCut);
            Stroke(1114,236,983,232,1,MarketCut);
            int slots=0;
            for(int id=SliceGame.KitStart;id<SliceGame.FlareId;id++)
                if(g.KitActive(id))CharmSlot(819+222*slots++,100,id,"");
            for(;slots<2;slots++)Box(819+222*slots,100,48,48,MarketSlate,"+"+(slots+1),14,MarketCut);
            CharmSlot(886,144,7,"Сбор");
            CharmSlot(987,199,8,"Бирка");
            PaperSlot(g,692,107,"В РУКЕ",equipped);
            PaperSlot(g,1110,107,g.PickingReserve?"ВЫБЕРИТЕ":"ЗАПАС",reserve,true);
            PaperSlot(g,692,198,"ОБЕРЕГ",g.Pack.Cell(10)>=0?10:-1);
            PaperSlot(g,1110,198,"ОБУВЬ",g.Pack.Cell(9)>=0?9:-1);
            Box(820,264,274,24,"211814EC","В. И. ЛЕНИН   ·   УР. "+g.Level,15,MarketGold);
            Box(682,298,550,24,"52341C",$"1   КИПЯТОК   {g.Drinks}/{SliceGame.WaterLimit}                         2   САМОГОН   {g.Medkits}/{SliceGame.MedkitLimit}    {Math.Round(g.Infection*100)} → {g.InfectionAfterDose}%",15,MarketIvory);
            for(int i=0;i<8;i++)MarketBeltCell(g,682+69*i,i>=6,i>=6?i-6<g.Medkits:i<g.Drinks);
            Box(682,370,550,2,MarketCut);
            for(int c=0;c<40;c++){
                int x=SliceGame.GridX+c%10*SliceGame.CellW,y=SliceGame.GridY+c/10*SliceGame.CellH;
                Box(x,y,54,47,"76583A");
                Box(x+1,y+1,52,45,"161411");
                Box(x+3,y+3,48,41,"221F19");
            }
            for(int i=0;i<PackGrid.Count;i++){
                int c=g.Pack.Cell(i);
                if(c<0)continue;
                int x=682+c%10*55,y=384+c/10*48,w=PackGrid.Width(i)*55-1,h=PackGrid.Height(i)*48-1;
                bool selected=i==equipped||i==g.PackPin;
                bool spare=i==reserve, eligible=g.PickingReserve&&g.CanAssignReserve(i);
                Box(x,y,w,h,i==g.PackHover?MarketIvory:selected?MarketGold:spare||eligible?"80C9AB":"90744B",key:"pack:"+i);
                Box(x+2,y+2,w-4,h-4,selected?"513A20":spare||i>=PackGrid.WeaponCount?"193B33":"2E2921");
                ItemIcon(i,x+w/2,y+h/2,w-8,h-5);
                if(g.KitActive(i))Box(x+4,y+h-5,w-8,3,Lime);
                if(i==SliceGame.FlareId)Box(x+w-18,y+2,16,16,MarketInk,g.Flares.ToString(),13,Gold);
                if(selected)Box(x+4,y+4,7,7,MarketGold);
            }
            int first=g.PackPin>=0?g.PackPin:equipped;
            int second=g.PackHover>=0&&g.PackHover!=first?g.PackHover:first!=equipped?equipped:reserve;
            Comparison(g,682,first,g.PackPin>=0?"ВЫБРАНО":"В РУКЕ");
            if(g.PackPin>=SliceGame.KitStart&&!g.PickingReserve)KitAction(g);
            else Comparison(g,962,second,"СРАВНИТЬ");
            if(g.PickingReserve){
                Box(682,638,390,20,MarketPine,"Выберите оружие в сетке рюкзака",14,MarketIvory);
                if(g.Pack.Reserve>=0)Box(1080,638,152,20,MarketBrick,"Снять запас",14,MarketIvory,"reserve:clear");
            }else{
#if UNITY_ANDROID && !UNITY_EDITOR
                Box(682,638,550,20,null,"Касание — взять   ·   Два пальца — сравнить   ·   Тяни в запас",14,MarketIvory);
#else
                Box(682,638,550,20,null,"ЛКМ  ·  взять или перетащить      ПКМ  ·  закрепить для сравнения",14,MarketIvory);
#endif
            }
            Box(682,661,265,29,g.StoreAvailable?MarketPine:MarketSlate,g.StoreOpen?"I   /   Только рюкзак":g.StoreAvailable?"B   /   Открыть лавку":"Лавка далеко",16,MarketIvory,g.StoreOpen?"bag":g.StoreAvailable?"store":"panel");
            Box(963,661,269,29,MarketBrick,"Esc   /   Закрыть",16,MarketIvory,"close");
            if(g.PackDrag>=0){
                int drag=g.PackDrag,cell=g.PackTarget;
                int w=PackGrid.Width(drag)*55,h=PackGrid.Height(drag)*48;
                if(cell>=0&&cell%10+PackGrid.Width(drag)<=10&&cell/10+PackGrid.Height(drag)<=4)
                    Box(682+cell%10*55,384+cell/10*48,w-1,h-1,g.Pack.CanMove(drag,cell)?"65DB8180":"DD443788");
                float px=Math.Max(w/2,Math.Min(1280-w/2,g.PackX)),py=Math.Max(h/2,Math.Min(720-h/2,g.PackY));
                Box(px-w/2,py-h/2,w,h,"0F0C0DBB");
                ItemIcon(drag,px,py,w-6,h-6);
            }
        }
        void Comparison(SliceGame g,int x,int id,string role){
            Box(x,581,270,54,"181511");
            if(id<0){Box(x,581,270,54,null,"Пусто",15,MarketCut);return;}
            string title=role+" · "+g.ItemName(id);
            Box(x,581,270,21,null,title,MarketTextSize(title,270,15),MarketGold);
            Box(x,602,270,31,null,g.ItemDetail(id),14,MarketIvory);
        }

        private void MarketBeltCell(SliceGame g, int x, bool moon, bool filled)
        {
            const int y = 323;
            bool available = filled && (!moon || g.MoonshineUnlocked);
            string key = available && g.Life < g.MaxLife ? (moon ? "useMoon" : "useWater") : "panel";
            Box(x, y, 66, 48, available ? MarketGold : MarketCut, key: key);
            Box(x + 2, y + 2, 62, 44, MarketInk);
            if (filled && !moon)
                HudIcon(4, x + 33, y + 45, 42);
            if (moon)
                MarketBottle(x + 33, y + 5, available ? MoonGreen : "46604A");
        }

        private void MarketBottle(int cx, int y, string color)
        {
            SupplyStamp(7,cx,y+18,38,38);
            if(color!=MoonGreen){
                var empty=marks[marks.Count-1];
                empty.artTint=color;
                empty.transparency=.45f;
            }
        }

        private void MarketSupply(SliceGame g, int x, int y, bool moon)
        {
            string name = moon ? "Самогонка" : "Кипяток";
            int count = moon ? g.Medkits : g.Drinks;
            int limit = moon ? SliceGame.MedkitLimit : SliceGame.WaterLimit;
            int price = moon ? g.MoonshinePrice : g.WaterPrice;
            int heal = moon ? SliceGame.MoonshineHealing : g.WaterRecovery;
            bool unlocked = !moon || g.MoonshineUnlocked;
            int refund = price / 2;
            string detail = unlocked ? $"{count} / {limit}   ·   до +{heal} ОЗ" : "Откроется в главе III";
            if(unlocked){
                int gain=Math.Min(heal,Math.Max(0,(int)Math.Ceiling(g.MaxLife-g.Life)));
                int lostHeal=heal-gain;
                detail=moon?$"{count}/{limit}  +{gain} ОЗ  ·  плесень {Math.Round(g.Infection*100)} → {g.InfectionAfterDose}%":
                    lostHeal==0?$"{count}/{limit}  +{gain} ОЗ":$"{count}/{limit}  сейчас +{gain} из {heal} ОЗ";
            }
            string buyStatus = !unlocked ? "Закрыто" : count >= limit ? $"Полный запас · {price}" : MarketShortfall(g, price);
            bool hasStock = unlocked && count > 0;
            bool canSell = hasStock && g.CanReceiveSale(refund);
            string sellStatus = hasStock && !canSell ? "Лимит монет" : $"Продать · {refund}";
            MarketOffer(x, y, name, detail, buyStatus ?? MarketBuyLabel(price),
                buyStatus == null ? (moon ? "buyMoon" : "buyWater") : null,
                sellStatus, canSell ? (moon ? "sellMoon" : "sellWater") : null, moon ? MoonGreen : MarketPaper);
        }

        private void MarketPrint(SliceGame g, int x, int y, int print, string name, string effect, string key)
        {
            int price = g.Price(print);
            string status = g.HasPrint(print) ? "Действует" : !g.StoreOpen ? $"В лавке · {price}" : MarketShortfall(g, price);
            MarketOffer(x, y, name, effect, status ?? MarketBuyLabel(price), status == null ? key : null);
        }

        private void MarketMaster(SliceGame g, int x, int y)
        {
            bool skill=g.Equipped>=SliceGame.GunCount&&g.MasterBit!=0;
            string status=g.Mastered?"Действует":MarketShortfall(g,g.MasterPrice);
            MarketOffer(x,y,"Мастерская",skill?g.MasterEffect:"Мастерство или магазин",
                "Открыть","workshop",skill?status??MarketBuyLabel(g.MasterPrice):null,
                skill&&status==null&&g.CanTuneWeapon(g.Flow.Selected)?"master":null);
        }

        private void MarketWorkshop(SliceGame g){
            MarketFrame(15,"МАСТЕРСКАЯ",$"В кошельке   {g.Coins} мон.");
            Box(38,106,576,20,MarketInk,"На оружие устанавливается одно улучшение.",14,MarketIvory);
            for(int id=0;id<SliceGame.GunCount;id++){
                int y=129+id*123;
                string item=SliceGame.Equipment[id];
                int mastery=g.MasterPriceFor(item),kit=g.WorkshopPrice(id);
                bool can=g.CanTuneWeapon(item);
                Box(38,y,576,116,MarketCut);
                Box(40,y+2,572,112,MarketInk);
                Box(42,y+4,568,28,MarketPaper,g.ItemName(id)+" · "+
                    (g.OwnsGear(id)?g.ItemGrade(id):"Нет в рюкзаке"),17,MarketInk);
                WeaponSeal(id,81,y+66,64,33);
                Box(123,y+40,228,35,MarketSlate,g.WorkshopMasteryLabel(id),14,MarketIvory);
                Box(358,y+40,250,35,MarketSlate,g.WorkshopKitLabel(id),16,MarketIvory);
                MarketTradeButton(123,y+80,228,g.HasMastery(item)?"Освоено":$"Мастерство · {mastery}",
                    can&&g.Coins>=mastery?"tune:"+item:null);
                MarketTradeButton(358,y+80,250,g.OwnsMagazineKit(id)?"Установлено":$"Установить · {kit}",
                    can&&g.Coins>=kit?"kit:"+item:null);
            }
            Box(38,660,576,29,MarketPine,"К товарам",16,MarketIvory,"workshop");
        }

        private void MarketRareOffer(SliceGame g, int x, int y, SliceGame.MarketRare rare)
        {
            int level = g.ForgeLevel(rare);
            int price = g.RarePrice(rare);
            string status = level > 0 ? $"Редкость · ур. {level}" :
                !g.MerchantStocks(rare.Bit) ? "В другой лавке" : MarketShortfall(g, price);
            string effect=g.RareEffect(rare);
            string detail = level > 0 && level < SliceGame.MaxForgeLevel
                ? $"{effect}\n{SliceGame.ForgeStepLabel(rare.Bit)}" : effect;
            int refund=rare.SalvageRefund(Math.Max(1,level));
            bool canSell = level > 0 && g.CanReceiveSale(refund);
            string primary=status??MarketBuyLabel(price);
            string buy=status==null?rare.Key:null;
            if(level>0&&level<SliceGame.MaxForgeLevel){
                int cost=g.ForgePrice(rare,level+1);
                primary=$"Ур. {level+1} · {cost} мон.";
                if(g.Coins>=cost)buy=rare.ForgeAction(level+1);
            }
            string sell=level==0?null:!canSell?"Лимит монет":level==1?$"Продать · {refund}":$"Разобрать · {refund}";
            MarketOffer(x, y, "Редкость · "+rare.Name, detail, primary, buy,
                sell, canSell ? (level==1?rare.SellAction:rare.SalvageAction(level)) : null);
        }

        private void MarketOffer(int x, int y, string title, string detail, string label, string key,
            string secondary = null, string secondaryKey = null, string titlePaper = MarketPaper)
        {
            Box(x, y, GoodsCell, 88, MarketCut);
            Box(x + 2, y + 2, GoodsCell - 4, 84, MarketInk);
            // All stock remains visible in one panel, with a matching icon on each card.
            int kind=(y>=402?6+(y-402)/88*2:(y-112)/98*2)+(x==GoodsX?0:1);
            int inset=kind>=6?48:4;
            Box(x+inset,y+4,GoodsCell-inset-4,23,titlePaper,title,kind>=6?15:17,MarketInk);
            if(kind==0)HudIcon(4,x+24,y+55,28);
            else if(kind==1)MarketBottle(x+24,y+14,MoonGreen);
            else if(kind>=6)MarketRareSeal(x+27,y+30,SliceGame.MarketRares[kind-6].Bit);
            else HudIcon(kind switch{2=>2,3=>1,4=>6,_=>3},x+24,y+55,28);
            Box(x + 44, y + 27, GoodsCell - 49, 30, null, detail, MarketTextSize(detail, GoodsCell - 49, 14), MarketIvory);
            int actionWidth = secondary == null ? GoodsCell - 8 : (GoodsCell-12)/2;
            MarketTradeButton(x + 4, y + 57, actionWidth, label, key);
            if (secondary != null)
                MarketTradeButton(x + 8 + actionWidth, y + 57, actionWidth, secondary, secondaryKey);
        }

        private void MarketTradeButton(int x, int y, int width, string label, string key)
        {
            Box(x, y, width, 27, key == null ? MarketSlate : MarketPine, label,
                MarketTextSize(label, width, 16), key == null ? MarketCut : MarketIvory, key ?? "panel");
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
