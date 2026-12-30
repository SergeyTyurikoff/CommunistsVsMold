#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Release326(CampaignData data)
        {
            void Check(bool ok,string part){
                if(!ok)throw new InvalidOperationException("326 "+part);
            }
            var hall=Wave234Road(data,"01.05","",220);
            Check(!hall.PounceLearned&&!hall.Input("pounce")&&!hall.Input("slide"),"early actions locked");
            var school=Wave234Road(data,"02.02","obrez",220);
            Check(!school.PounceLearned&&!school.Input("pounce"),"training has no strike");
            var square=Wave234Road(data,"02.03","obrez",Kettle);
            Check(square.Enemies.Any(e=>e.World==4350&&e.Rise>0),"enemy on first cornice");
            square.EndDialogue();
            square.Tick(.25f,1);
            var card=SliceStage.Compose(square).Single(m=>m.lessonKey);
            Check(card.action==null&&card.text=="X"&&square.WorldX>Kettle,"nonblocking pounce card");
            Check(square.PounceLearned&&square.Input("pounce"),"strike through hint");
            var session=new GameSession(data);
            session.Advance(0,0,"chapter6",null,0,0,false);
            session.Advance(0,0,"journal",null,0,0,false);
            session.Advance(0,0,"journalGuide",null,0,0,false);
            var journal=session.Draw();
            Check(journal.Any(m=>m.text=="Максим")&&!journal.Any(m=>m.text=="Газомёт"),"guide follows progress");
            var low=Wave234Road(data,"09.03","obrez",LastStart("09.03"));
            low.drinks=low.medkits=0;low.Life=13;low.StartRoad();
            int regular=low.Water.Length;
            low.Life=0;
            Check(low.Input("retry")&&low.Water.Length==regular,"first retry");
            low.Life=0;
            Check(low.Input("retry")&&low.Water.Length==regular+1&&low.Life==13&&low.Drinks==0,"relief pickup only");
            low.EndDialogue();
            for(int i=0;i<60&&low.Drinks==0;i++)low.Tick(1/60f,1);
            Check(low.Drinks==1&&low.Life<=13&&low.Input("quickWater")&&low.Life>13,"drink reserve manually");
            Check(low.Input("retry")&&low.Water.Length==regular&&low.Drinks==0,"no reserve farming");
            var lunch=new SliceGame(data);
            Check(lunch.Flow.Campaign.JumpToScene("04.05"),"lunch");
            lunch.ResetStage();
            var tray=SliceStage.Compose(lunch);
            Check(tray.Any(m=>m.art=="dinner326")&&!tray.Any(m=>m.art=="plate"),"station dinner");
            var meal=new SliceGame(data);
            Check(meal.Flow.Campaign.JumpToScene("09.05"),"meal");
            meal.ResetStage();meal.Time=1.2f;meal.ShawarmaBattleTime=39.17f;
            var receipt=SliceStage.Compose(meal).Single(m=>m.text=="СЪЕДЕНО");
            Check(receipt.x+receipt.w+11<=1098,"receipt must clear album frame");
            foreach(string scene in new[]{"03.08","09.05"}){
                var gift=new SliceGame(data);
                Check(gift.Flow.Campaign.JumpToScene(scene),"gift "+scene);
                gift.ResetStage();
                if(scene=="09.05")gift.Beat=1;
                gift.Tick(.23f,0);
                Check(gift.NoticeVisible&&Manual[gift.NoticeIndex].Scene==scene,"gift tip "+scene);
            }
            var feast=Wave234Road(data,"09.04","maxim",LastStart("09.04"));
            feast.EndDialogue();
            var poses=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<150&&!feast.Lost;i++){
                feast.Tick(1/60f,0);
                var frame=SliceStage.Compose(feast);
                var sprite=frame.Single(m=>m.art=="feast326");
                poses.Add(sprite.l/512+sprite.t/512*3);
                Check(frame.Any(m=>m.art=="plate"),"band stays at feast");
            }
            Check(poses.IsSupersetOf(new[]{0,1,2,3,4}),"feast gait and kick "+string.Join(",",poses));
            foreach(int fps in new[]{15,30,60}){
                var g=Wave234Road(data,"10.03","mosin",MurinoEast);
                g.EndDialogue();g.Enemies=Array.Empty<Foe>();g.Life=g.MaxLife;
                g.WorldX=g.goal-40;g.Facing=1;g.Height=240;
                Check(g.Input("turbo"),"activate fungus");
                int coins=g.Coins;
                g.Defeated=5;
                for(int i=0;i<fps*3;i++){
                    g.Time+=1f/fps;
                    g.CrowdStep(g.WorldX,1f/fps);
                }
                Check(g.Enemies.Length>2&&g.Enemies.All(e=>e.World<g.WorldX&&e.World>=g.origin&&e.Reinforcement),"ledge and reverse entry "+g.Enemies.Length);
                int initial=g.Enemies.Length;
                g.Collapses++;
                for(int i=0;i<fps;i++){
                    g.Time+=1f/fps;
                    g.CrowdStep(g.WorldX,1f/fps);
                }
                Check(g.Enemies.Length==initial,"collapse grace");
                for(int i=0;i<50;i++){
                    var foe=g.AddFighter(g.WorldX+12,0,true);
                    foe.Health=0;g.PayVictory(foe);g.DropSpoils(foe);
                }
                Check(g.HonorName=="МИРОВАЯ РЕВОЛЮЦИЯ"&&g.Coins==coins,"chain honor without farm");
                Console.WriteLine($"PASS 326 at {fps} fps: high reverse entry {initial}, collapse respite, 50 summoned defeats, no cash");
            }
            Console.WriteLine("PASS 326: staggered training, live hint, journal, dinner, five feast poses");
        }
    }
}
#endif
