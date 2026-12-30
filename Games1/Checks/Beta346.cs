#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void Beta346(CampaignData data)
        {
            void Require(bool ok,string context){
                if(!ok)throw new InvalidOperationException("346 "+context);
            }
            var legacy=Wave234Road(data,"08.01","conductor",220);
            Require(legacy.Flow.Selected=="maxim"&&!legacy.Input("quick:conductor"),"early migration");
            var boss=Wave234Road(data,"09.04","maxim",PalaceExit);
            Require(!boss.Flow.Campaign.Items.Contains("conductor"),"premature gift");
            var load=Wave234Road(data,"10.02","conductor",LastStart("10.02"));
            load.Coins=240;
            Require(load.Input("store")&&load.Input("charms")&&load.Input("charmNext")&&load.Input("charmNext"),"charm pages");
            Require(SliceStage.Compose(load).Any(m=>m.text=="Острая шаурма"),"new charm visible");
            Require(load.Input("buyCharm:10")&&load.Input("buyCharm:6")&&load.Input("buyCharm:9")&&
                load.Input("wearCharm:10")&&load.Input("wearCharm:6")&&!load.Input("wearCharm:9"),"two slots");
            load.SaveBag();
            var restored=new SliceGame(data);
            Require(restored.RestoreCheckpoint(load.Checkpoint())&&restored.ActiveCharm(10)&&restored.ActiveCharm(6)&&restored.HasCharm(9)&&
                restored.Flow.Selected=="conductor","extended charm and weapon save");
            Require(!ValidCharms((1<<22)|7|(7<<11))&&!ValidCharms((1<<22)|1|(2<<11)),"reject invalid sets");
            foreach(int fps in new[]{15,30,60}){
                var g=Wave234Road(data,"10.03","conductor",MurinoEast);
                var a=new Foe(MurinoEast+286,Foe.Brute){Health=20,MaxHealth=20};
                var b=new Foe(MurinoEast+432,Foe.Brute){Health=20,MaxHealth=20};
                var far=new Foe(MurinoEast+812,Foe.Brute);
                g.Enemies=new[]{a,b,far};
                Require(g.AimFire(g.X+360,556)&&g.WrapAir>0&&g.MagazineRounds==2&&a.Health==20,"arc before impact");
                float start=g.WrapY;
                g.WrapStep(g.WrapSpan*.45f);
                Require(g.WrapY<start&&g.WrapBeat>0,"arc and music");
                for(int n=0;n<fps&&g.WrapAir>0;n++)g.WrapStep(1f/fps);
                Require(g.WrapBurst>0&&a.Health<20&&b.Health<20&&far.Health==far.MaxHealth&&
                    a.HopToX<a.World&&b.HopToX>b.World,"radial damage and opposite knockback "+fps);
                Require(g.Input("retry")&&g.WrapAir==0&&g.WrapBeat==0&&g.MagazineRounds==3,"reset on retry");
                var duel=Wave234Road(data,"10.03","conductor",MurinoEnd-810);
                var titan=duel.Giant;
                Require(titan!=null&&duel.AimFire(titan.At-duel.CameraX,405),"target titan");
                duel.WrapStep(.6f);
                Require(titan.Hp<titan.MaxHp&&titan.Wound>0,"titan blast "+fps);
                var inspector=Wave234Road(data,"07.06","special",SquareBags);
                inspector.WorldX=Luggage;
                int phases=0,attacks=0;
                bool flew=false;
                for(int n=0;n<fps*39&&!inspector.Stamp;n++){
                    inspector.Tick(1f/fps,0);
                    flew|=inspector.InspectorHeight>120;
                    phases|=1<<inspector.InspectorPhase;
                    if(inspector.InspectorLead>0)attacks|=1<<(int)inspector.InspectorMove;
                }
                Require(flew&&phases==14&&attacks==7&&inspector.Stamp,"all phases and attacks "+fps);
            }
            var wings=new[]{Wave234Road(data,"03.04","mosin",3200),Wave234Road(data,"06.01","maxim",220),
                Wave234Road(data,"09.03","maxim",4660),Wave234Road(data,"07.03","special",220)}
                .SelectMany(g=>g.Enemies).Where(e=>e.Winged).ToArray();
            Require(wings.Any(e=>e.Diving)&&wings.Any(e=>!e.Diving),"both air roles");
            Console.WriteLine("PASS 346 unlock, migration, charms, explosive arc, radial knockback, flying inspector and winged foes at 15/30/60");
        }
    }
}
#endif
