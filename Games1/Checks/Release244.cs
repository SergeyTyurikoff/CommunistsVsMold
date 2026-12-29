#if LONG_LEVELS
using System;
using System.IO;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void First255(CampaignData data)
        {
            void Require(bool ok,string step){
                if(!ok)throw new InvalidOperationException("255 "+step);
            }
            Require(StrikeTouches(250,142,335,0,295,375,12,105),
                "contact spans a whole foe in one falling step");
            Require(!StrikeTouches(250,80,335,181,295,375,12,105),
                "rising past an enemy isn't a landing");
            Require(!StrikeTouches(250,142,270,0,300,375,12,105),
                "sweep misses separated target");
            foreach (int fps in new[]{15,30,60}){
                var g=Wave234Road(data,"10.03","mosin",MurinoEast);
                g.Enemies=new[]{new Foe((int)g.WorldX+155,0){Rise=161,Health=1,MaxHealth=1}};
                Require(g.Input("pounce"),"pounce selects above ground");
                for(int i=0;i<fps&&!g.Lost&&g.PounceHistory==0;i++)g.Tick(1f/fps,0);
                Require(g.PounceHistory>0&&g.Enemies[0].Health==0,"pounce connects "+fps);
            }
            Console.WriteLine("PASS 255: swept pounce on upper targets and separation");
        }

        public static void Release254(CampaignData data)
        {
            void Require(bool ok,string step){
                if(!ok)throw new InvalidOperationException("254 "+step);
            }
            var road=Wave234Road(data,"10.03","mosin",MurinoEast);
            Require(road.Goal==MurinoEnd&&road.Goal-road.WorldX==2600,"extended courtyard");
            Require(road.ActiveCanopies.Any(deck=>deck.Height>=380)&&road.Giant!=null,"high route and giant");
            Require(road.Enemies.Any(e=>e.Strain==FoeStrain.Sniper&&e.Rise>0)&&
                road.Enemies.Any(e=>e.Strain==FoeStrain.Commander),"group roles");

            road.medkits=0;
            road.drinks=1;
            road.Life=road.MaxLife-46;
            var target=road.Enemies.First(e=>e.Kind==LastKind.Plain&&!e.Reinforcement);
            road.WorldX=target.World;
            target.Health=0;
            road.DropSpoils(target);
            int bottles=road.SpoilsDrops.Count(drop=>drop.Kind==SpoilsKind.Medkit);
            Require(bottles==1,"scarcity bottle");
            float life=road.Life;
            road.SpoilsStep(road.WorldX,.02f);
            Require(road.Medkits==1&&road.Life==life&&road.GreenDoses==0&&road.PreferMoon,"pick up without auto-use");
            Require(road.Input("quickMoon")&&road.Life==life+MoonshineHealing&&road.Drinks==1&&
                road.Medkits==0&&road.GreenDoses==1,"moonshine beside water");
            Require(!road.Input("quickMoon")&&road.GreenDoses==1,"one bottle once");
            var second=road.Enemies.First(e=>e!=target&&e.Kind==LastKind.Plain&&!e.Reinforcement);
            second.Health=0;
            road.DropSpoils(second);
            Require(!road.SpoilsDrops.Any(drop=>drop.Kind==SpoilsKind.Medkit),"one bottle per road");

            road.PounceHistory=11;
            road.SaveBag();
            string[] oldBoundary=road.Checkpoint().Split('|');
            oldBoundary[3]="3830";
            string body=string.Join("|",oldBoundary,0,oldBoundary.Length-1);
            var restored=new SliceGame(data);
            Require(restored.RestoreCheckpoint(body+"|"+CheckpointChecksum(body).ToString("X8"))&&
                restored.WorldX==MurinoEast&&restored.PounceHistory==11,"244 Murino position migration and pounce history");
            road.growth.xp=3380;
            road.EarnVictory();road.EarnVictory();
            Require(road.Level==9,"last rank reserved for approach");
            var finale=Wave234Road(data,"11.01","mosin",220);
            finale.growth.xp=3390;
            finale.EarnVictory();
            Require(finale.Level==10,"rank opens in XI");

            var ceiling=road.ActiveCanopies.Single(road.MoonshineLanding);
            int balance=road.Coins;
            road.CollectCanopyCoin(ceiling);road.CollectCanopyCoin(ceiling);
            Require(ceiling.CoinTaken&&ceiling.BottleTaken&&road.Medkits==1&&road.Coins==balance,"marked high route bottle once");

            var hunt=Wave234Road(data,"10.03","mosin",MurinoEast);
            hunt.WorldX=MurinoEast+760;
            Require(hunt.CanMutate&&hunt.Input("turbo"),"mold activation");
            hunt.MushroomPack(hunt.WorldX,.2f);
            hunt.MushroomPack(hunt.WorldX,.2f);
            Require(hunt.MoldHunt&&hunt.Enemies.Any(e=>e.Wave&&e.HopFromY>120&&e.World<hunt.WorldX)&&
                hunt.Enemies.Any(e=>e.Wave&&e.HopFromY>120&&e.World>hunt.WorldX),"hunt above and both sides");
            float baseTime=hunt.Mutation;
            var hunter=hunt.Enemies.First(e=>e.Wave&&e.Reinforcement);
            for(int i=0;i<20;i++)hunt.ExtendMutation(hunter);
            Require(Math.Abs(hunt.Mutation-baseTime-2.4f)<.002f,"bounded hunt extension");
            Console.WriteLine("PASS 254: moonshine pickup and use, Murino layers and migration, late rank, bounded hunt");
        }

        public static void Release244(CampaignData data)
        {
            void Require(bool ok,string step){
                if(!ok)throw new InvalidOperationException("244 "+step);
            }
            var beds=new[]{4,5,8,10,12}.Select(n=>GameSession.LocationAir(n,false)).ToArray();
            Require(beds.Distinct().Count()==5&&beds.All(s=>s!=null),"distinct soundscapes");
            Require(GameSession.LocationAir(2,true)=="g1_air_gallery","underground priority");
            var lesson=Wave234Road(data,"02.02","obrez",220);
            Require(lesson.FieldLesson?.Contains("12 с")==true&&!lesson.ThirstDraining,"grace before thirst");
            lesson.Time=14;
            Require(lesson.ThirstDraining&&lesson.FieldLesson.Contains("убывает"),"real drain");
            lesson.Life-=21;
            float life=lesson.Life;
            lesson.EncounterStep(.01f,780);
            Require(lesson.Life==life&&lesson.Drinks==1&&lesson.FieldLesson.Contains("выпить"),"pickup without healing");
            lesson.Time=1;
            Require(!lesson.ThirstDraining&&lesson.FieldLesson.Contains("выпить")&&!lesson.FieldLesson.Contains("убывает"),"cup during grace");
            lesson.Time=14;
            Require(lesson.FieldLesson.Contains("убывает"),"cup after grace");
            Require(lesson.Input("quickWater")&&lesson.Drinks==0&&lesson.Life>life,"use hot water");
            Require(!lesson.Input("quickWater"),"no double drink");
            var street=Wave234Road(data,"02.03","obrez",3750);
            street.magazineRounds["obrez"]=1;
            Require(street.CanReload&&street.FieldLesson?.Contains("Tab")==true,"manual reload hint");
            street.StartReload();
            Require(street.FieldLesson.Contains("перезарядка"),"reload feedback");
            var roof=Wave234Road(data,"05.01","mosin",425);
            roof.StreetAnnounce("ГАЗЕТА В ПОДШИВКЕ");
            roof.ArmLineLeft=1;
            roof.ArmWorld=roof.CameraX+780;
            roof.ArmHeight=150;
            var frame=SliceStage.Compose(roof);
            var cry=frame.Single(m=>m.spokenText==LostArmLine);
            var newspaper=frame.Single(m=>m.text==roof.StreetNotice);
            var prompt=frame.Single(m=>m.text?.Contains("Читать газету")==true);
            Require(cry.y>newspaper.y+newspaper.h&&cry.y>prompt.y+prompt.h,"train banter leaves both newspaper lines visible");
            var session=new GameSession(data);
            session.Advance(0,0,"next",null,0,0,false);
            string p=session.TakeSave();
            Require(p!=null&&p.StartsWith("G5|"),"G5 fixture");
            string q="G6|"+p.Substring(3)+"|43|57|81";
            string path=Path.Combine(Path.GetTempPath(),"games1-backup-"+Guid.NewGuid().ToString("N"));
            try{
                GameSession.MirrorProfile(path,p);
                GameSession.MirrorProfile(path,q);
                string interrupted=q.Substring(0,q.Length-4);
                File.WriteAllText(path+".writing",interrupted);
                var restored=new GameSession(data,GameSession.RecoverProfile(interrupted,path));
                Require(restored.Saved&&restored.MusicVolume==43&&restored.VoiceVolume==57&&restored.EffectsVolume==81,"slot and channel recovery");
                Require(GameSession.RecoverProfile("",path)==q,"lost preferences");
                Require(GameSession.RecoverProfile(p,path)==p,"valid primary takes precedence");
                File.AppendAllText(path,"0");
                Require(GameSession.RecoverProfile(interrupted,path)==interrupted,"reject damaged mirror");
            }finally{
                File.Delete(path);File.Delete(path+".writing");
            }
            Console.WriteLine("PASS 244: air beds, thirst, pickup, use, reload, G5/G6 slot and mixer, interrupted write and damaged mirror");
        }
    }
}
#endif
