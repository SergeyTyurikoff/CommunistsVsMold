using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static readonly (string Name,string Effect,int Price,int Chapter)[] Charms={
            ("Споровый патронташ","Яд на пулях. Два коротких тика без накопления.",36,5),
            ("Медный щиток","Сильный удар слабее на 25%. Перерыв 7 секунд.",44,6),
            ("Метка контрудара","После точного уклонения следующая пуля сильнее.",46,8),
            ("Полевая фляга","В критическом состоянии кипяток лечит на 8 ОЗ больше.",42,8),
            ("Красный билет","Серия из пяти убийств усиливает выстрелы на 1.",36,4),
            ("Золотой зуб","Каждый седьмой враг приносит лишнюю монету.",27,4),
            ("Завет Ильича","Раз за бой смертельный удар оставляет 1 ОЗ.",64,7),
            ("Диалектика","Чередуй оружие для +1 к урону при смене.",43,6),
            ("Железный Феликс","Оглушение и отдача от тяжёлых ударов короче.",37,5),
            ("Споры революции","Зарази выстрелом ещё одного врага рядом.",54,8),
            ("Острая шаурма","Каждая граната поджигает выживших на два тика.",48,10)
        };
        internal bool CharmPage { get; private set; }
        internal bool HasCharm(int index)=>(run.charmOwned&(1<<index))!=0;
        internal bool ActiveCharm(int index)=>(run.charmActive&(1<<index))!=0;
        internal int EquippedCharms=>CountBits(run.charmActive);
        internal int CharmWaterBonus=>ActiveCharm(3)&&Life<=MaxLife*.35f?8:0;
        float charmWard, charmCounter;
        bool bossAidUsed,charmRescue;
        string lastCharmWeapon;
        internal int CharmSheet;
        internal bool CharmExtras=>run.charmActive>=16;
        // Flag bit 22 distinguishes two 11-bit fields from the two legacy nibbles.
        internal static int PackCharms(int have,int worn)=>have<16?have|(worn<<4):(1<<22)|have|(worn<<11);
        static int CharmOwned(int n)=>n<256?n&15:n&2047;
        static int CharmWorn(int n)=>n<256?n>>4:(n>>11)&2047;

        internal static bool ValidCharms(int code)=>code>0&&(code<256||code>=1<<22&&code<1<<23)&&CharmOwned(code)!=0&&
            (CharmWorn(code)&CharmOwned(code))==CharmWorn(code)&&CountBits(CharmWorn(code))<=2;

        bool CharmInput(string key)
        {
            if(!InventoryOpen||PickingReserve)return false;
            if(key is "charms" or "marketGoods" or "marketWeapons"){
                if(key!="charms"&&!StoreOpen)return false;
                CharmPage=key=="charms"&&!CharmPage;
                KitPage=false;
                WorkshopOpen=key=="marketWeapons";
                return true;
            }
            if(!CharmPage||key==null)return false;
            if(key=="charmNext"){CharmSheet=(CharmSheet+1)%3;return true;}
            int sep=key.IndexOf(':');
            if(sep<0||!int.TryParse(key.Substring(sep+1),out int id)||id<0||id>=Charms.Length)
                return false;
            int bit=1<<id;
            if(key.StartsWith("buyCharm:",StringComparison.Ordinal)&&StoreOpen&&
                !HasCharm(id)&&Chapter>=Charms[id].Chapter&&Coins>=Charms[id].Price){
                Coins-=Charms[id].Price;
                run.charmOwned|=bit;
                return true;
            }
            if(key.StartsWith("wearCharm:",StringComparison.Ordinal)&&HasCharm(id)&&
                (ActiveCharm(id)||EquippedCharms<2)){
                run.charmActive^=bit;
                return true;
            }
            return false;
        }

        public sealed partial class Foe
        {
            internal float VenomTimer, VenomWait;
            internal int VenomTicks;
        }

        void CharmReset()
        {
            charmWard=charmCounter=0;charmRescue=false;lastCharmWeapon=null;
            bossAidUsed=false;
        }

        void CharmShot(Foe foe,string item=null)
        {
            item??=Flow.Selected;
            if(ActiveCharm(9)&&!TwinScene&&!foe.NoReward&&foe.VenomWait<=0){
                foreach(var e in Enemies){
                    if(e==foe||e.Health<2||e.Dormant||e.NoReward||e.Kind!=LastKind.Plain||
                        e.VenomWait>0||Math.Abs(e.World-foe.World)>195||Math.Abs(e.Foot-foe.Foot)>155)continue;
                    e.VenomTimer=.42f;e.VenomWait=2;e.VenomTicks=1;break;
                }
            }
            if(!ActiveCharm(0)||foe.Health<=1||foe.VenomWait>0||foe.NoReward||TwinScene||
                item is not ("obrez" or "pistol" or "mosin" or "maxim"))return;
            foe.VenomTimer=.54f;
            foe.VenomWait=2.15f;
            foe.VenomTicks=foe.Kind==LastKind.Plain?2:1;
        }

        int CharmStrike(int damage,bool weapon,string item=null)
        {
            item??=Flow.Selected;
            if(weapon){
                if(ActiveCharm(4)&&Chain>=5)damage++;
                if(ActiveCharm(7)&&lastCharmWeapon!=null&&item!=lastCharmWeapon)damage++;
                lastCharmWeapon=item;
            }
            if(!weapon||charmCounter<=0||item is not ("obrez" or "pistol" or "mosin" or "maxim"))
                return damage;
            charmCounter=0;
            return damage+1;
        }

        int CharmGuard(int damage)
        {
            if(damage<15||charmWard>0||!ActiveCharm(1))return damage;
            charmWard=7;
            MarkMove("МЕДНЫЙ ЩИТОК",.65f);
            return Math.Max(1,(int)Math.Round(damage*.75f));
        }

        void TickCharms(float dt)
        {
            charmWard=Math.Max(0,charmWard-dt);
            charmCounter=Math.Max(0,charmCounter-dt);
            foreach(var e in Enemies){
                e.VenomWait=Math.Max(0,e.VenomWait-dt);
                if(e.Health<=1||e.VenomTicks<=0||Protected(e))continue;
                e.VenomTimer-=dt;
                if(e.VenomTimer>0)continue;
                e.VenomTimer+=.54f;
                e.VenomTicks--;
                // Ticks leave at least one HP and use the same warning/fight
                // phases. No auto-kill, repeat drop or scripted phase skip.
                e.Health--;
                e.StrainFlash=.2f;
            }
        }

        void BossAid(float next)
        {
            if(bossAidUsed||Lost||Talking||!BagAvailable||Life>MaxLife*.52f||Drinks>=2)return;
            bool danger=Arena?BossPhase is 2 or 3:
                (ShawarmaFight||RivalActive)&&Enemies.Length==1&&FightPhase(Enemies[0].Health,Enemies[0].MaxHealth) is 2 or 3;
            if(!danger)return;
            bool bottle=Drinks==0&&Medkits==0&&CanAddMoonshine;
            if(!bottle&&!CanAddWater)return;
            float spot=Arena?next-42:Mounted?next+72:next+105;
            float left=Arena?CameraX+100:origin+25;
            float right=Arena?CameraX+845:goal-48;
            if(!Arena&&Chapter>=9){
                left=origin;
                right=LastFightRight(Enemies[0]);
                // Keep it ahead of the cart or on the player's side of the boss.
                if(!Mounted&&(!ShawarmaFight||next<=Enemies[0].World))spot=next-42;
            }
            spot=Math.Max(left,Math.Min(right,spot));
            spoilsDrops.Add(new SpoilsDrop(spot,bottle?SpoilsKind.Medkit:SpoilsKind.Water,null));
            bossAidUsed=true;
            MarkMove(bottle?"САМОГОНКА НА ЗЕМЛЕ":"КИПЯТОК НА ЗЕМЛЕ",1.25f);
        }
    }

    public sealed partial class SliceStage
    {
        void CharmShop(SliceGame g)
        {
            MarketFrame(15,g.StoreOpen?"ЛАВКА":"АМУЛЕТЫ",g.Coins+" мон.");
            int start=g.CharmSheet*4;
            for(int i=start;i<Math.Min(start+4,SliceGame.Charms.Length);i++){
                var item=SliceGame.Charms[i];
                int x=38+293*(i%2),y=118+168*((i-start)/2);
                bool has=g.HasCharm(i), active=g.ActiveCharm(i);
                Box(x,y,282,150,MarketCut);
                Box(x+2,y+2,278,146,MarketInk);
                Box(x+6,y+7,270,28,active?MarketPine:MarketSlate,item.Name,17,MarketIvory);
                Box(x+8,y+42,266,48,null,item.Effect,15,MarketIvory);
                string key=null, label;
                if(has){
                    label=active?"Снять":g.EquippedCharms<2?"Надеть":"Слоты заняты";
                    if(active||g.EquippedCharms<2)key="wearCharm:"+i;
                }else{
                    label=g.Chapter<item.Chapter?"С главы "+item.Chapter:g.Coins<item.Price?"Нужно "+item.Price+" мон.":"Купить · "+item.Price;
                    if(g.StoreOpen&&g.Chapter>=item.Chapter&&g.Coins>=item.Price)key="buyCharm:"+i;
                }
                Box(x+8,y+104,266,32,key!=null?MarketPine:MarketSlate,label,16,MarketIvory,key);
            }
            int slot=0;
            for(int i=0;i<SliceGame.Charms.Length;i++)if(g.ActiveCharm(i))SlotLabel(slot++,SliceGame.Charms[i].Name);
            while(slot<2)SlotLabel(slot++,"Пусто");
            string pair=g.EquippedCharms<2?"Два места. Эффекты надетых амулетов складываются.":
                (g.ActiveCharm(0),g.ActiveCharm(1),g.ActiveCharm(2)) switch{
                    (true,true,_)=>"Яд продолжает действовать, пока щит смягчает удар.",
                    (true,_,true)=>"Уклонись и стреляй. Первая пуля усилена и отравлена.",
                    (true,_,_)=>"Отрави цель и отступи, чтобы выпить кипяток.",
                    (_,true,true)=>"Уклоняйся для контратаки. Щит подстрахует при ошибке.",
                    (_,true,_)=>"Щит снижает сильный урон. Фляга усиливает кипяток при 35% ОЗ.",
                    _=>"Контратакуй после уклонения. Береги кипяток до 35% ОЗ."
                };
            if(g.EquippedCharms==2&&g.CharmExtras)pair="Оба амулета активны. Сними один, чтобы заменить его.";
            Box(38,540,576,53,MarketCut,pair,16,MarketIvory);
            Box(38,598,576,48,MarketPine,"Ещё амулеты     "+(g.CharmSheet+1)+" / 3    →",18,MarketIvory,"charmNext");
            Box(38,660,576,29,MarketPine,"←    К рюкзаку и припасам",16,MarketIvory,"charms");

            void SlotLabel(int i,string value)
            {
                Box(38+i*293,476,283,55,MarketSlate,(i+1)+"   /   "+value,16,MarketGold);
            }
        }
    }
}
