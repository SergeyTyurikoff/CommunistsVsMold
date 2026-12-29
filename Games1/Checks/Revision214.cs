#if LONG_LEVELS
using System;
using System.Linq;
namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void Revision214(CampaignData data){
            void Check(bool ok,string part){if(!ok)throw new Exception("214 "+part);}
            SliceGame Road(int chapter){
                var g=new SliceGame(data);
                Check(g.Input("chapter"+chapter),"chapter "+chapter);
                for(int i=0;i<32&&!g.OnRoad;i++)g.Input("next");
                Check(g.OnRoad,"road "+g.Id);return g;
            }
            var early=new SliceGame(data);Check(early.Input("chapter2"),"intro");
            var g=Road(4);
            var train=Road(6);
            Check(early.RushCap<g.RushCap&&g.RushCap<train.RushCap,"growing crowd capacity");
            g.drinks=1;g.medkits=2;g.Life=g.MaxLife;
            Check(!g.Input("quickMoon")&&g.GreenDoses==0&&g.medkits==2,"no wasted dose");
            g.Life-=60;
            float exposure=g.Infection;
            Check(g.Input("quickWater")&&g.Infection==exposure,"water is safe");
            Check(g.Input("quickMoon")&&g.GreenDoses==1&&g.Infection>exposure+.07f,"first dose");
            g.Life-=45;
            Check(g.Input("quickMoon")&&g.GreenDoses==2&&g.Infection>exposure+.15f,"second dose");
            Check(g.Input("retry")&&g.GreenDoses==0,"retry restores dose count");
            g.run.doses=3;g.squareRoute=3;g.RecordWeaponUse("mosin");g.Pack.SetPair(1,2);
            g.SaveBag();
            var resumed=new SliceGame(data);
            Check(resumed.RestoreCheckpoint(g.Checkpoint())&&resumed.GreenDoses==3&&
                resumed.SquareRoute==3&&resumed.Pack.Reserve==1&&resumed.ExportWeaponUsage()[3]==1,"restore optional fields");
            Check(resumed.Input("restart")&&resumed.GreenDoses==0&&resumed.SquareRoute==0&&
                resumed.ExportWeaponUsage().Sum()==0&&resumed.Pack.Reserve==-1,"clear per-run data");
            Check(resumed.FavoriteMirrorOrder()==null,"empty history");
            resumed.RecordWeaponUse("maxim");
            resumed.mirrorOrder=resumed.FavoriteMirrorOrder();
            Check(resumed.mirrorOrder.Distinct().Count()==7,"whole arsenal");
            for(int i=0;i<12;i++){
                resumed.MirrorStrikes=i;
                Check(resumed.EchoingPlayer==(i>=6)&&(i<6||resumed.NextMirrorMove()==4),"one favorite "+i);
            }
            resumed.RecordWeaponUse("mosin");
            resumed.mirrorOrder=resumed.FavoriteMirrorOrder();resumed.MirrorStrikes=5;
            Check(resumed.EchoingPlayer&&resumed.NextMirrorMove()==3,"first copied warning and stable tie");
            resumed.MirrorStrikes=6;Check(resumed.NextMirrorMove()==4,"second favorite");
            g.TurboTime=2;
            int first=g.Enemies.Length;
            g.MushroomPack(g.WorldX,.02f);g.MushroomPack(g.WorldX,.11f);
            Check(g.Enemies.Length>=first+5&&g.RushAlive<=g.RushCap,"fungus pack");
            Check(train.Enemies.Any(e=>e.PounceEnabled&&e.Rise>0),"upper platform ambush");
            foreach(int fps in new[]{15,30,60}){
                foreach(bool click in new[]{false,true}){
                    var arch=Road(8);
                    Check(arch.Id=="08.01"&&arch.Flow.Selected=="conductor","arch gear");
                    for(int i=0;i<8*fps&&!arch.UsedGust;i++){
                        if(!arch.Flash){
                            if(click)arch.AimFire(arch.X+105,545);
                            else arch.Input("fire");
                        }
                        arch.Tick(1f/fps,1);
                    }
                    Check(arch.UsedGust,"arch swing "+fps+" click="+click);
                }
                var a=Road(4);
                var e=new Foe((int)a.WorldX+307,Foe.Courier){Rise=205,PounceEnabled=true,Active=true};
                a.Enemies=new[]{e};
                Check(a.TryStartPounce(e,a.WorldX,307),"high dive "+fps);
                float life=a.Life;
                for(int i=0;i<2*fps&&e.PounceImpact==0;i++)a.StepPounce(e,a.WorldX,1f/fps);
                Check(e.Rise==0&&e.PounceImpact>0&&a.Life<life,"landing "+fps);
            }
            var cart=new SliceGame(data);
            cart.Flow.RestoreCheckpoint("11.03","mosin",false,false);
            cart.ResetStage();cart.WorldX=LastStart("11.03");cart.StartRoad();
            Check(cart.Mounted&&cart.Stones.Length==5&&cart.Stones[4]>cart.Stones[3],"extended cart road");
            float stone=cart.Stones[0]-cart.CameraX;
            Check(cart.AimFire(stone,572)&&cart.Stones[0]==0&&cart.Stones[1]>0&&cart.Ram<=0,"blast stone without ram");
            Console.WriteLine("PASS 214 arch club keyboard/mouse, cart stones, medicine, save/retry/reset, arsenal, crowd capacity and aerial landings 15/30/60");
        }
    }
}
#endif
