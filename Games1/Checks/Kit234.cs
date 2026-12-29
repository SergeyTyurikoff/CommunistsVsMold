#if LONG_LEVELS
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        // Prices for one unowned unit per offer. Mutually exclusive alternatives
        // are listed separately, never counted twice in the basket.
        internal void Wallet234(string stop){
            SyncPack();
            var offers=new List<string>();
            int basket=0;
            void Offer(string name,int cost,bool fits=true,bool count=true){
                offers.Add($"{name}={cost}"+(!fits?"X":cost>Coins?"!":""));
                if(fits&&count)basket+=cost;
            }
            if(Drinks<WaterLimit)Offer("water",WaterPrice);
            if(MoonshineUnlocked&&Medkits<MedkitLimit)Offer("moon",MoonshinePrice);
            foreach(int print in new[]{GuardPrint,PowerPrint,LongDash})
                if(!HasPrint(print))Offer("print"+print,Price(print));
            foreach(var rare in MarketRares)
                if(MerchantStocks(rare.Bit)&&!HasRare(rare.Bit))Offer(rare.Key,RarePrice(rare));
            for(int i=KitStart;i<=FlareId;i++)
                if(Chapter>=Kits[i-KitStart].chapter&&(i==FlareId?Flares<2:!OwnKit(i)))
                    Offer("kit"+i,Kits[i-KitStart].cost,Pack.CanAdd(i));
            for(int i=0;i<GunCount;i++)
                if(OwnsGear(i)&&!HasMastery(Equipment[i])&&!OwnsMagazineKit(i)){
                    Offer("master"+i,MasterPriceFor(Equipment[i]),true,false);
                    Offer("clip"+i,WorkshopPrice(i));
                }
            Console.WriteLine($"WALLET {stop} {Coins} {basket} water={Drinks} {string.Join(" ",offers)}");
        }

        internal int Pick234(string style){
            SyncPack();
            foreach(int id in style=="defense"?new[]{PouchId,ShockId,ScopeId,FlareId}:new[]{ShockId,PouchId,FlareId})
                if(KitBlock(id)==null&&Coins>=Kits[id-KitStart].cost+2*WaterPrice)return id;
            return -1;
        }

        internal static void Kit234(CampaignData data){
            void Check(bool ok,string part){if(!ok)throw new Exception("234 "+part);}
            SliceGame Road(int chapter){
                var g=new SliceGame(data);
                Check(g.Input("chapter"+chapter),"chapter "+chapter);
                for(int i=0;i<32&&!g.OnRoad;i++)g.Input("next");
                Check(g.StoreAvailable,"kiosk "+g.Id);
                return g;
            }
            var grid=new PackGrid();
            grid.Sync((1<<PackGrid.LegacyCount)-1);
            string legacy=grid.Save().Substring(0,11);
            foreach(string old in new[]{legacy,legacy+"01"}){
                var copy=new PackGrid();
                Check(copy.Restore(old),"accept old layout");
                copy.Sync((1<<11)-1);
                Check(copy.Save().StartsWith(legacy,StringComparison.Ordinal),"keep old positions");
            }
            int complete=(1<<PackGrid.Count)-1;
            for(int mask=0;mask<=complete;mask++){
                grid.Sync(mask);
                for(int id=0;id<PackGrid.Count;id++){
                    int cell=grid.Cell(id);
                    Check((cell>=0)==((mask&(1<<id))!=0),"ownership bit");
                    if(cell<0)continue;
                    for(int dx=0;dx<PackGrid.Width(id);dx++)
                    for(int dy=0;dy<PackGrid.Height(id);dy++)
                        Check(grid.At(cell+dx+dy*PackGrid.Cols)==id,"footprint");
                }
            }
            var tight=new PackGrid();
            const string split="Z0ALR6H9I541F-8";
            Check(tight.Restore(split),"fragmented layout");
            tight.Sync(complete^(1<<ScopeId));
            Check(!tight.CanAdd(ScopeId)&&tight.Save()==split+"--","no adjacent cells, no repack");
            for(int i=0;i<PackGrid.Count;i++)Check(grid.Cell(i)>=0,"full equipment "+i);
            string all=grid.Save();
            Check(!grid.Move(11,39)&&grid.Save()==all,"cancel outside grid");
            var early=Road(4);
            early.Coins=31;
            Check(early.Input("store")&&early.Input("kitPage"),"open");
            Check(SliceStage.Compose(early).Any(m=>m.action=="kitPage"&&m.w>=250),"shelf return action");
            early.Input("orderKit:11");Check(!early.OwnKit(11)&&early.Coins==31,"insufficient funds");
            early.Coins=60;early.Input("orderKit:13");
            Check(!early.OwnKit(13)&&early.Coins==60,"too early");
            early.Input("orderKit:11");
            Check(early.KitActive(11)&&early.Coins==28,"buy pouch");
            Check(early.Input("close")&&early.Input("retry"),"close and retry");
            Check(!early.OwnKit(11),"rollback purchase");
            var g=Road(8);g.Coins=150;
            Check(g.Input("store")&&g.Input("kitPage"),"late shop");
            foreach(int item in new[]{11,12,13,14,14})Check(g.Input("orderKit:"+item),"purchase "+item);
            g.Input("orderKit:14");g.Input("orderKit:12");
            Check(g.Coins==12&&g.Flares==2&&g.ActiveKitCount==2,"no duplicate");
            g.Input("pack:13");g.Input("fitKit");
            Check(!g.KitActive(13),"two slots");
            g.Input("pack:12");Check(g.Input("fitKit")&&!g.KitActive(12),"remove");
            g.Input("pack:13");Check(g.Input("fitKit")&&g.KitActive(13),"replace");
            g.SaveBag();
            var resumed=new SliceGame(data);
            Check(resumed.RestoreCheckpoint(g.Checkpoint())&&resumed.Coins==12&&resumed.KitActive(11)&&
                resumed.OwnKit(12)&&resumed.KitActive(13)&&resumed.Flares==2,"restore purchases");
            Check(!KitState.TryDecode(255,out _)&&!KitState.TryDecode(8,out _)&&!KitState.TryDecode(63,out _),"reject broken equipment");
            g.Flow.RestoreSelection("pistol");Check(g.MagazineCapacity>=3,"pistol");g.HitTarget=true;
            g.SpendRound();g.SpendRound();g.SpendRound();
            Check(g.pouchHits==3,"three hits");
            g.StartReload();
            Check(Math.Abs(g.reloadLeft-g.ReloadTime*.8f)<.001f&&g.pouchHits==0,"pouch duration");
            g.AdvanceReload(g.reloadLeft);
            var boss=new Foe(0,0){World=g.WorldX+150,Health=5,Kind=LastKind.Chief};
            var enemy=new Foe(0,0){World=g.WorldX+100,Health=3,Windup=1};
            g.Enemies=new[]{enemy};
            g.Point(true,enemy.World-g.CameraX,enemy.Top+18+g.CameraLift);
            g.StepKit(.02f);
            Check(g.scopeTarget==enemy&&g.scopeLeft>0,"point at weak spot");
            g.StepKit(.8f);Check(g.scopeLeft==0,"scope does not stick");
            g.Point(false,0,0);
            g.Enemies=new[]{boss};
            g.Input("bag");g.Input("pack:14");g.Input("launchKit");
            Check(g.Flares==2,"boss immunity");
            g.Enemies=new[]{boss,enemy};
            Check(g.Input("launchKit")&&g.Flares==1&&!g.PanelOpen,"launch");
            Check(g.Distract(enemy,.1f)&&enemy.Windup==0&&!g.Distract(boss,.1f),"crowd only");
            g.RestoreBag();Check(g.Flares==2&&g.FlareLeft==0,"reset temporary effects");
            g.medkits=1;g.drinks=1;g.Life-=65;
            var forecast=g.InfectionAfterDose;
            Check(g.Input("quickWater")&&forecast==g.InfectionAfterDose&&g.Input("quickMoon")&&
                Math.Round(g.Infection*100)==forecast&&g.DoseLineLeft>0,"dose forecast");
            var damped=Road(8);damped.Coins=40;
            Check(damped.Input("store")&&damped.Input("kitPage")&&damped.Input("orderKit:12")&&damped.Input("close"),"springs");
            var plain=Road(8);
            foreach(var test in new[]{damped,plain}){
                test.ReactToHeavyHit(test.WorldX-10);test.ReactToHeavyHit(test.WorldX-10);
            }
            Check(plain.StunLeft>0&&Math.Abs(damped.StunLeft-.65f*plain.StunLeft)<.001f&&
                damped.kickTime==plain.kickTime,"stun only");
            Console.WriteLine("PASS 234 kit: 32768 layouts, fragmented grid, shop, slots, rollback, restore, reload, flare, exposure");
        }
    }
}
#endif
