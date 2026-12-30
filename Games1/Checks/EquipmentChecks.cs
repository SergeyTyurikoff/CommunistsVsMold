#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void EquipmentChecks190(CampaignData data){
            void Expect(bool ok,string name){if(!ok)throw new Exception("Pack 190: "+name);}
            var grid=new PackGrid();
            for(int mask=0;mask<2048;mask++){
                grid.Sync(mask);
                for(int id=0;id<PackGrid.Count;id++){
                    bool owned=(mask&(1<<id))!=0;
                    Expect((grid.Cell(id)>=0)==owned,"ownership");
                    if(!owned)continue;
                    for(int dx=0;dx<PackGrid.Width(id);dx++)
                    for(int dy=0;dy<PackGrid.Height(id);dy++)
                        Expect(grid.At(grid.Cell(id)+dx+10*dy)==id,"footprint");
                }
            }
            var restored=new PackGrid();
            Expect(restored.Restore(grid.Save()),"load layout");
            restored.Sync(2047);
            Expect(restored.Save()==grid.Save(),"exact round trip");
            string legacyLayout=grid.Save().Substring(0,PackGrid.Count);
            var oldGrid=new PackGrid();
            Expect(oldGrid.Restore(legacyLayout),"old eleven-cell layout");
            oldGrid.Sync(2047);
            Expect(oldGrid.Save()==legacyLayout+"--"&&oldGrid.Reserve==-1,"legacy layout migration");
            Expect(!restored.Restore("00000000000")&&!restored.Restore("xxxxxxxxxxx")&&!restored.Restore("abc"),"bad data");
            for(int id=0;id<11;id++)
            for(int to=-1;to<=40;to++){
                var before=grid.Save();
                bool legal=grid.CanMove(id,to);
                Expect(before==grid.Save()&&grid.Move(id,to)==legal,"preview matches move");
                if(!legal)Expect(before==grid.Save(),"failed move unchanged");
                else Expect(grid.Cell(id)==to&&restored.Restore(grid.Save()),"valid moves");
            }
            restored.Sync(3);
            int gun=restored.Cell(1);
            Expect(restored.Move(0,38)&&!restored.Move(0,39),"right edge");
            Expect(restored.Move(1,38)&&restored.Cell(0)==gun,"swap with one item");
            Expect(SliceGame.GridCell(681,384)==-1&&SliceGame.GridCell(682,384)==0&&SliceGame.GridCell(1231,575)==39&&SliceGame.GridCell(1232,575)==-1,"edge hit");
            Console.WriteLine("PASS 190 grid: 2048 ownership masks, 462 drop previews, invalid saves, edges and swaps");
            SliceGame Road(int chapter){
                var g=new SliceGame(data);
                Expect(g.Input("chapter"+chapter),"chapter "+chapter);
                for(int i=0;i<32&&!g.OnRoad;i++)g.Input("next");
                Expect(g.OnRoad,"road "+g.Id);
                return g;
            }
            var emptyPair=Road(4);
            Expect(emptyPair.Input("quick:reserve")&&emptyPair.InventoryOpen&&emptyPair.PickingReserve&&
                emptyPair.Input("pack:1")&&emptyPair.ReserveGear==1,"assign from battle panel");
            var game=Road(4);
            var shot=game.ShotNumber;
            Expect(game.WheelGear(1)=="quick:obrez"&&game.WheelGear(-1)=="quick:pistol","wheel wraps");
            Expect(!game.Input("quick:gas")&&!game.Input("quick:special")&&!game.Input("quick:bogus"),"locked items");
            Expect(game.Input("quick:pistol")&&game.Flow.Selected=="pistol"&&!game.Input("quick:pistol")&&game.ShotNumber==shot,"pistol not fire");
            game.Tick(.15f,0);
            Expect(game.Input("bag")&&game.InventoryOpen&&!game.StoreOpen&&!game.Input("quick:mosin"),"panel guards");
            var marks=SliceStage.Compose(game);
            Expect(marks.Any(m=>m.action=="pack:1"&&m.x>640)&&!marks.Any(m=>m.action=="buyWater"),"right bag only");
            Expect(game.Input("pack:2")&&game.Flow.Selected=="mosin","equip");
            int coins=game.Coins;
            Expect(game.Pack.Move(0,38)&&!game.Pack.Move(0,39)&&game.Flow.Selected=="mosin"&&coins==game.Coins,"move, no trade");
            Expect(game.Input("store")&&game.StoreOpen,"open store from pack");
            marks=SliceStage.Compose(game);
            Expect(marks.Single(m=>m.action=="buyWater").x<640&&marks.Single(m=>m.action=="pack:0").x>=640,"split layout");
            Expect(game.Input("buyWater")&&game.Input("sellWater")&&game.Input("close"),"trade");
            var copy=new SliceGame(data);
            Expect(copy.RestoreCheckpoint(game.Checkpoint())&&copy.Flow.Selected=="mosin","selection persistence");
            foreach(string item in new[]{"pistol","mosin","obrez"}){
                game.Flow.RestoreSelection(item);
                foreach(int dir in new[]{1,-1}){
                    game.Tick(.1f,dir);
                    var draw=SliceStage.Compose(game);
                    Expect(draw.Count(m=>m.action=="quick:"+item)==0,"equipped slot");
                    if(item=="pistol")Expect(draw.Any(m=>m.art=="arms"&&!m.equipmentIcon&&m.flip==(dir<0)),"pistol in hand");
                }
            }
            var late=Road(10);
            foreach(string item in new[]{"maxim","conductor","special"}){
                Expect(late.Input("quick:"+item),"available "+item);
                late.Tick(.2f,1);
                var draw=SliceStage.Compose(late);
                if(item=="special")continue;
                Expect(draw.Any(m=>m.art==(item=="maxim"?"maxim":"shaurmator")&&!m.equipmentIcon),"late item "+item);
            }
            var gas=new SliceGame(data);
            Expect(gas.Flow.RestoreCheckpoint("08.03","gas",false,false),"gas");
            gas.WorldX=SliceGame.LineStart("08.03");gas.StartRoad();
            foreach(int dir in new[]{1,-1}){
                gas.Tick(.15f,dir);
                var draw=SliceStage.Compose(gas);
                Expect(draw.Any(m=>m.art=="bellows"&&!m.equipmentIcon&&m.flip==(dir<0)),"gas facing");
                Expect(draw.Any(m=>m.art=="run"&&m.flip==(dir<0)),"gas stride");
            }
            var lateRack=SliceStage.Compose(late).Where(m=>m.action?.StartsWith("quick:")==true&&m.action!="quick:reserve").OrderBy(m=>m.x).ToArray();
            Expect(lateRack.Length==6&&lateRack.All(m=>m.y>=622&&m.x>=1046&&m.x+m.w<=1266)&&
                lateRack.Zip(lateRack.Skip(1),(a,b)=>a.x+a.w<=b.x).All(clear=>clear),"seven-weapon rack fits the rail");
            Console.WriteLine("PASS 190 direct weapons, panel, sale, checkpoint, pistol grip and late weapons");

            var pair=Road(4);
            Expect(!pair.Input("quick:swap")&&!pair.TryAssignReserve(1),"pair unavailable with no assignment");
            Expect(pair.Input("bag")&&SliceStage.Compose(pair).Any(m=>m.action=="reserve:pick"),"reserve slot");
            Expect(pair.Input("reserve:pick")&&pair.PickingReserve&&!pair.Input("pack:2")&&
                !pair.Input("pack:7")&&!pair.TryAssignReserve(7),"invalid reserve leaves assignment mode open");
            Expect(pair.Input("pack:1")&&pair.Flow.Selected=="mosin"&&pair.Pack.Reserve==1&&
                pair.Pack.Partner==2&&!pair.PickingReserve,"manual assignment keeps active rifle");
            Expect(ReserveSlot(1110,107)&&ReserveSlot(1223,191)&&!ReserveSlot(1224,191)&&!ReserveSlot(1223,192),"reserve drop edges");
            string layout=pair.Pack.Save();
            Expect(!pair.Pack.Restore(legacyLayout+"11")&&!pair.Pack.Restore(legacyLayout+"-0")&&
                !pair.Pack.Restore(legacyLayout+"70")&&pair.Pack.Save()==layout,"invalid pair is atomic");
            var loadedPack=new PackGrid();
            Expect(loadedPack.Restore(layout)&&loadedPack.Save()==layout,"pending layout and pair round trip");
            Expect(pair.Input("close")&&pair.ReserveGear==1,"close assignment");
            marks=SliceStage.Compose(pair);
            var quick=marks.Where(m=>m.action!=null&&m.action.StartsWith("quick:",StringComparison.Ordinal)).ToArray();
            Expect(quick.Length==3&&quick.Any(m=>m.action=="quick:swap"&&m.text.Contains("Пистолет"))&&
                quick.All(m=>m.x>=1046&&m.x+m.w<=1266&&m.y>=622&&m.y+m.h<=720),"rack actions inside weapon HUD");
            Expect(marks.Any(m=>m.equipmentIcon&&m.art=="g1inventory"&&m.w>0&&m.h>0)&&
                !marks.Any(m=>m.equipmentIcon&&m.art=="arms"),"icons use hand-free prints");
            Expect(pair.ItemDetail(0).Contains("3 луча")&&pair.ItemDetail(0).Contains("380")&&
                pair.ItemDetail(2).Contains("Навылет")&&pair.ItemDetail(2).Contains("1100")&&
                pair.ItemDetail(1).Contains("Одна цель"),"comparison reflects fan, reach and shot type");
            shot=pair.ShotNumber;
            Expect(pair.Input("quick:swap")&&pair.Flow.Selected=="pistol"&&pair.ReserveGear==2&&
                pair.ShotNumber==shot&&!pair.Input("quick:swap"),"pair switches without firing or skipping lock");
            pair.Tick(.15f,0);
            Expect(pair.Input("quick:swap")&&pair.Flow.Selected=="mosin","pair swaps back");
            pair.Tick(.15f,0);
            Expect(pair.Input("switch")&&pair.Flow.Selected=="obrez"&&pair.Pack.Save()==layout,"Q keeps the assigned pair");
            pair.Tick(.15f,0);
            Expect(pair.Input(pair.WheelGear(1))&&pair.Flow.Selected=="pistol"&&pair.Pack.Save()==layout,"wheel keeps the assigned pair");
            pair.Tick(.15f,0);
            Expect(pair.Input("quick:obrez")&&pair.Flow.Selected=="obrez"&&pair.Pack.Save()==layout,"direct click keeps pair");
            pair.Tick(.15f,0);
            Expect(pair.Input("quick:swap")&&pair.Flow.Selected=="pistol"&&pair.Pack.Partner==0,"explicit swap pairs with current gear");
            pair.Tick(.15f,0);
            Expect(pair.Input("fire")&&pair.MagazineRounds==7,"active rounds spent");
            var reload=SliceStage.Compose(pair).Single(m=>m.action=="reload");
            Expect(reload.x>=1046&&reload.y>=622&&pair.Input(reload.action)&&pair.Reloading,"reload button in rack");
            pair.Tick(.15f,0);
            Expect(SliceStage.Compose(pair).Any(m=>m.text=="Перезарядка"&&m.y>=690),"reload feedback");

            var resume=new SliceGame(data);
            Expect(resume.RestoreCheckpoint(pair.Checkpoint())&&resume.Pack.Reserve==1&&resume.Pack.Partner==0&&
                resume.ReserveGear==0,"checkpoint restores assigned pair");
            string checkpoint=pair.Checkpoint();
            string brokenPair=checkpoint.Substring(0,checkpoint.LastIndexOf("|r:",StringComparison.Ordinal))+"|r:11";
            Expect(!resume.RestoreCheckpoint(brokenPair+"|"+CheckpointChecksum(brokenPair).ToString("X8"))&&
                resume.Pack.Partner==0,"invalid checkpoint pair leaves game unchanged");
            Expect(resume.Pack.Restore(legacyLayout)&&resume.Pack.Reserve==1,"old layout preserves checkpoint pair");
            var plus=new SliceGame(data);
            plus.Inherit(resume);
            Expect(plus.Plus&&plus.Pack.Reserve==1&&plus.Pack.Partner==0&&plus.ReserveGear==-1,"new cycle remembers unavailable pair");
            Expect(resume.Flow.RestoreCheckpoint("06.06","",false,false),"confiscation scene");
            resume.ResetStage();
            resume.WorldX=LineStart(resume.Id);
            resume.SyncPack();
            Expect(resume.Flow.Campaign.ItemsConfiscated&&resume.ReserveGear==-1&&!resume.Input("quick:swap")&&
                resume.Pack.Reserve==1,"confiscation suspends pair");
            var captive=new SliceGame(data);
            Expect(captive.RestoreCheckpoint(resume.Checkpoint())&&captive.Pack.Partner==0&&captive.ReserveGear==-1,"confiscation checkpoint");
            Expect(captive.Flow.RestoreCheckpoint("07.08","conductor",false,false)&&!captive.Flow.Campaign.ItemsConfiscated&&
                captive.ReserveGear==1,"returned inventory restores choice");
            Expect(resume.Pack.Restore(legacyLayout+"--")&&resume.Pack.Reserve==-1,"explicit clear is retained");
            Console.WriteLine("PASS 204 reserve: legacy layout, click and drop bounds, pair, Q, wheel, HUD, reload, confiscation and recovery");

            var workshop=Road(4);
            int cost=workshop.WorkshopPrice(2);
            workshop.Coins=cost-1;
            workshop.SaveBag();
            Expect(!workshop.Input("kit:mosin")&&workshop.Input("store")&&!workshop.Input("kit:mosin")&&
                workshop.Input("workshop"),"workshop requires shop and menu");
            Expect(!workshop.Input("kit:mosin")&&!workshop.Input("kit:maxim")&&workshop.Coins==cost-1,"price and ownership");
            workshop.Coins=cost;
            marks=SliceStage.Compose(workshop);
            Expect(marks.Any(m=>m.action=="tune:mosin")&&marks.Any(m=>m.action=="kit:mosin")&&
                marks.Any(m=>m.text?.Contains("5 → 7")==true),"workshop presents a choice");
            Expect(workshop.Input("kit:mosin")&&workshop.Coins==0&&workshop.OwnsMagazineKit(2)&&
                workshop.MagazineCapacity==7&&workshop.MagazineRounds==5&&workshop.RoadPower==2&&
                workshop.ItemName(2).Contains("Семёрка"),"unique rifle trades power upgrade for capacity");
            Expect(!workshop.Input("kit:mosin")&&!workshop.Input("tune:mosin")&&!workshop.Input("master"),"no duplicate or conflicting upgrade");
            Expect(workshop.Input("close")&&workshop.Input("reload")&&workshop.Reloading,"unique rifle reloads");
            for(int i=0;i<80;i++)workshop.Tick(1f/60,0);
            Expect(workshop.MagazineRounds==7&&!workshop.Reloading,"combat magazine reaches seven");
            workshop.Arrive();
            var crafted=new SliceGame(data);
            Expect(workshop.Id=="04.02"&&crafted.RestoreCheckpoint(workshop.Checkpoint())&&
                crafted.Id=="04.02"&&crafted.Coins==0&&crafted.WeaponClip("mosin")==7,"unique and expense saved on route exit");
            plus.Inherit(crafted);
            Expect(plus.WeaponClip("mosin")==7,"unique transferred to next cycle");
            var invalid=new RunLog{weaponKits=1<<2,masters=1<<2};
            Expect(!RunLog.Read(invalid.Pack(),1,true,true,out _),"reject conflicting saved loadout");

            var shop=Road(4);
            shop.Coins=300;shop.TalkMask=1;shop.SaveBag();
            Expect(shop.Input("store")&&shop.Input("workshop")&&shop.Input("tune:mosin")&&
                shop.RoadPower==3&&shop.MagazineCapacity==5&&!shop.Input("kit:mosin"),"alternative mastery and base magazine");
            Expect(shop.Input("workshop")&&shop.Input("guest1")&&shop.Input("buyRareHerbs")&&
                shop.Input("buyRareCharm"),"herbalist stock");
            int healing=shop.HealBonus,damage=shop.Incoming(100);
            Expect(shop.Input("forge2RareHerbs")&&shop.Input("forge2RareCharm")&&
                shop.HerbalSynergy&&shop.HealBonus==healing+HealingPerForge+HerbalSynergyHeal&&
                shop.Incoming(100)<damage,"equipped set affects healing and protection");
            var herbs=marketRares[0];
            int beforeSale=shop.Coins;
            int refund=herbs.SalvageRefund(2);
            shop.Coins=CoinLimit-refund+1;
            Expect(!shop.Input(herbs.SalvageAction(2))&&shop.HerbalSynergy,"sale rejects coin overflow");
            shop.Coins=beforeSale;
            Expect(!shop.Input(herbs.SellAction)&&!shop.Input(herbs.SalvageAction(3))&&
                shop.Input(herbs.SalvageAction(2))&&shop.Coins==beforeSale+refund&&
                !shop.HerbalSynergy&&shop.ForgeLevel(herbs)==0&&shop.Pack.Cell(7)<0&&
                !shop.Input(herbs.SalvageAction(2)),"salvage pays once and removes item, level and set");
            Expect(shop.Input(herbs.Key)&&shop.ForgeLevel(herbs)==1&&shop.Input(herbs.SellAction)&&
                !shop.Input(herbs.SellAction)&&shop.Coins<beforeSale+refund,"repurchase has base level and trade loses coins");
            Expect(shop.Input("close")&&shop.Input("retry")&&shop.Coins==300&&shop.MasterMask==0&&shop.RareMask==0,
                "retry rolls back goods and coins together");
            var travel=Road(6);
            travel.Coins=300;travel.run.wins=WatchmakerWins;
            Expect(travel.Input("store")&&travel.Input("guest2")&&travel.Input("buyRareTag")&&
                travel.Input("buyRareInsoles"),"watchmaker stock");
            float speed=travel.RunSpeed;
            Expect(travel.Input("forge2RareTag")&&travel.Input("forge2RareInsoles")&&travel.TravelSynergy&&
                travel.ForgeIncome==IncomePerForge&&
                Math.Abs(travel.RunSpeed-speed*(1+(SpeedPerForge+TravelSynergySpeed)/100f))<.01f,"travel set affects speed and income");
            Console.WriteLine("PASS 204 workshop: stock, prices, exclusive upgrades, magazine, set effects, sale, salvage and rollback");
        }
    }
}
#endif
