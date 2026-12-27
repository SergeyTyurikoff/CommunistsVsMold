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
            var late=Road(8);
            foreach(string item in new[]{"maxim","conductor","special"}){
                Expect(late.Input("quick:"+item),"available "+item);
                late.Tick(.2f,1);
                var draw=SliceStage.Compose(late);
                if(item=="special")continue;
                Expect(draw.Any(m=>m.art==(item=="maxim"?"maxim":"inspector")&&!m.equipmentIcon),"late item "+item);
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
            Console.WriteLine("PASS 190 direct weapons, panel, sale, checkpoint, pistol grip and late weapons");
        }
    }
}
#endif
