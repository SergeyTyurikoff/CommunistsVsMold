using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static readonly (string Name,string Effect,int Price,int Chapter)[] Charms={
            ("Споровый патронташ","Яд на пулях. Два коротких тика без накопления.",36,5),
            ("Медный щиток","Сильный удар слабее на 25%. Перерыв 7 секунд.",44,6),
            ("Метка контрудара","После точного уклонения следующая пуля сильнее.",46,8),
            ("Полевая фляга","В критическом состоянии кипяток лечит на 8 ОЗ больше.",42,8)
        };
        internal bool CharmPage { get; private set; }
        internal bool HasCharm(int index)=>(run.charmOwned&(1<<index))!=0;
        internal bool ActiveCharm(int index)=>(run.charmActive&(1<<index))!=0;
        internal int EquippedCharms=>CountBits(run.charmActive);
        internal int CharmWaterBonus=>ActiveCharm(3)&&Life<=MaxLife*.35f?8:0;
        float charmWard, charmCounter;
        bool bossAidUsed;

        internal static bool ValidCharms(int code)=>(code&15)!=0&&
            ((code>>4)&(code&15))==(code>>4)&&CountBits(code>>4)<=2;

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
            charmWard=charmCounter=0;
            bossAidUsed=false;
        }

        void CharmShot(Foe foe)
        {
            if(!ActiveCharm(0)||foe.Health<=1||foe.VenomWait>0||foe.NoReward||TwinScene||
                Flow.Selected is not ("obrez" or "pistol" or "mosin" or "maxim"))return;
            foe.VenomTimer=.54f;
            foe.VenomWait=2.15f;
            foe.VenomTicks=foe.Kind==LastKind.Plain?2:1;
        }

        int CharmStrike(int damage,bool weapon)
        {
            if(!weapon||charmCounter<=0||Flow.Selected is not ("obrez" or "pistol" or "mosin" or "maxim"))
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
            for(int i=0;i<4;i++){
                var item=SliceGame.Charms[i];
                int x=38+293*(i%2),y=118+168*(i/2);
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
            for(int i=0;i<4;i++)if(g.ActiveCharm(i))SlotLabel(slot++,SliceGame.Charms[i].Name);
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
            Box(38,546,576,74,MarketCut,pair,17,MarketIvory);
            Box(38,660,576,29,MarketPine,"←    К рюкзаку и припасам",16,MarketIvory,"charms");

            void SlotLabel(int i,string value)
            {
                Box(38+i*293,476,283,55,MarketSlate,(i+1)+"   /   "+value,16,MarketGold);
            }
        }
    }
}
