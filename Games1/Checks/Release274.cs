#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Release274(CampaignData data)
        {
            void Require(bool ok,string context){
                if(!ok)throw new InvalidOperationException("274 "+context);
            }

            foreach(var (id, start, x, height) in new[]{
                ("02.08",9900f,12420f,330f),("04.03",8290f,10750f,320f),("10.03",LastStart("10.03"),333f,154f)
            }){
                var route=Wave234Road(data,id,"obrez",start);
                float center=id=="10.03"?route.origin+x:x;
                Require(route.ActiveCanopies.Any(deck=>deck.Home==center&&deck.Height==height),
                    id+" clear intermediate deck near "+center+" / "+string.Join(" ",route.ActiveCanopies
                        .Where(d=>Math.Abs(d.Home-center)<440).Select(d=>$"{d.Home}/{d.Height}±{d.Half+d.Sweep}")));
            }
            var introduction=Wave234Road(data,"10.02","mosin",LastStart("10.02"));
            var first=introduction.Enemies.Single(introduction.IsParasiteHost);
            Require(first.World<introduction.rushStart &&
                introduction.Enemies.All(e=>e==first||Math.Abs(e.World-first.World)>200),"first parasite before the rush");

            var hunt=Wave234Road(data,"10.03","mosin",MurinoEast);
            hunt.WorldX=MurinoEast+760;
            Require(hunt.Input("turbo"),"mold activation for the wave check");
            hunt.MushroomPack(hunt.WorldX,.2f);
            hunt.MushroomPack(hunt.WorldX,.2f);
            var firstWave=hunt.Enemies.Where(e=>e.MoldWave==1).ToArray();
            Require(firstWave.Length>=3&&firstWave.Any(e=>e.World<hunt.WorldX)&&
                firstWave.Any(e=>e.World>hunt.WorldX),"wave starts from both sides");
            foreach(var e in firstWave)e.Health=0;
            hunt.MushroomPack(hunt.WorldX,.8f);
            Require(hunt.fungusPacks==1,"pause after rapidly clearing a pack");
            hunt.MushroomPack(hunt.WorldX,.2f);
            Require(hunt.fungusPacks==2&&hunt.Enemies.Any(e=>e.MoldWave==2&&e.Health>0),
                "next wave starts after breathing room");

            foreach(int fps in new[]{15,30,60}){
                foreach(string id in new[]{"09.03","10.03"}){
                    var pit=Terrain237Road(data,id,LastStart(id));
                    float center=(pit.PitLeft+pit.PitRight)*.5f;
                    pit.WorldX=pit.PitLeft-146;
                    pit.spoilsDrops.Add(new SpoilsDrop(center,SpoilsKind.Water,null));
                    Terrain237OpenPit(pit,1);
                    for(int i=0;i<fps;i++)pit.SpoilsStep(pit.WorldX,1f/fps);
                    Require(pit.SpoilsDrops.Single().Height==pit.PitBottom,id+" water follows collapsing floor at "+fps);
                    pit.WorldX=center;pit.Height=pit.PitBottom;
                    pit.SpoilsStep(center,1f/fps);
                    Require(pit.Drinks==1&&pit.SpoilsDrops.Count==0,id+" collect the water below");
                }
            }

            foreach(string id in new[]{"02.03","06.01","10.01"}){
                var road=Wave234Road(data,id,"obrez",220);
                road.Enemies=Array.Empty<Foe>();
                var npc=road.RoadMusician.Value;
                road.WorldX=npc.World-420;
                road.StepRoadMusician(road.WorldX,.03f);
                Require(!road.MusicianSpeaking,id+" no speech before approach");
                road.WorldX=npc.World-150;
                road.StepRoadMusician(road.WorldX,.03f);
                var frame=SliceStage.Compose(road,false);
                var text=frame.Single(m=>m.text==npc.Line);
                Require(road.MusicianSpeaking&&text.action==null&&text.y>=130&&text.y+text.h<600,
                    id+" noninteractive caption within gameplay area");
                Require(frame.Any(m=>m.art=="iskriapeople"),id+" musician stays in scene");
                road.StepRoadMusician(road.WorldX,3.2f);
                road.StepRoadMusician(road.WorldX,.03f);
                Require(!road.MusicianSpeaking,id+" passing the same spot does not replay");
                road.Input("retry");
                road.Enemies=Array.Empty<Foe>();
                road.WorldX=npc.World;
                road.StepRoadMusician(road.WorldX,.03f);
                Require(road.MusicianSpeaking,id+" retry resets the encounter");
            }

            var shop=Wave234Road(data,"02.03","obrez",3750);
            shop.EndDialogue();shop.Enemies=Array.Empty<Foe>();
            shop.WorldX=shop.StoreWorld;
            Require(SliceStage.Compose(shop,false).Any(m=>m.action=="store"&&m.text=="E  /  ЛАВКА"),"compact store prompt");
            shop.Enemies=new[]{new Foe((int)shop.WorldX+150,Foe.Courier){PounceWindup=true}};
            shop.Life=shop.MaxLife*.2f;
            var combat=SliceStage.Compose(shop,false);
            Require(shop.CombatTelegraph&&combat.All(m=>m.text!="E  /  ЛАВКА")&&
                combat.Any(m=>m.text=="МАЛО ОЗ")&&combat.Any(m=>m.action=="store"),"combat removes repetitive prompt, retains healing and shop actions");

            var cart=Wave234Road(data,"11.06","mosin",LastStart("11.06"));
            cart.EndDialogue();
            var medusa=cart.Enemies.Single();
            medusa.Health=medusa.MaxHealth/2;
            cart.WorldX=cart.CartLimit;
            cart.Life=cart.MaxLife*.44f;
            cart.medkits=1;
            cart.BossAid(cart.WorldX);cart.BossAid(cart.WorldX);
            var aid=cart.SpoilsDrops.Single();
            Require(aid.World<=cart.CartLimit&&aid.Kind==SpoilsKind.Water,"one reachable cart aid and existing bottle is respected");

            var chief=Wave234Road(data,"10.08","obrez",LastStart("10.08"));
            chief.EndDialogue();
            chief.Enemies[0].World=chief.origin+30;
            Require(chief.LastStep(chief.origin+35,1f/60)>=chief.origin,"close boss keeps player inside the arena bounds");

            var session=new GameSession(data);
            session.Advance(0,0,"chapter9",null,0,0,false);
            var fight=session.Game;
            Require(fight.Flow.RestoreCheckpoint("09.04","obrez",false,false),"shawarma mix fixture");
            fight.ResetStage();fight.WorldX=LastStart("09.04");fight.StartRoad();fight.EndDialogue();
            var cook=fight.Enemies.Single();
            cook.LockedPhase=0;cook.Cooldown=1.2f;
            float clear=session.ScoreGain;
            cook.LockedPhase=2;cook.Cooldown=.2f;
            Require(session.Music=="g1_rock"&&fight.CombatTelegraph&&session.ScoreGain<clear*.8f&&
                session.EffectGain("g1_caution",true)>session.EffectGain("g1_obrez",true),
                "boss track keeps playing while the warning gets space");
            Console.WriteLine("PASS 274: upper decks, first parasite, spaced mold waves, pit loot, captions, shop, boss aid and warning mix");
        }
    }
}
#endif
