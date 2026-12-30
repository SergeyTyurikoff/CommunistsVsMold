#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Release264(CampaignData data)
        {
            void Require(bool ok,string context){
                if(!ok)throw new InvalidOperationException("264 "+context);
            }

            string[] stretchScenes={"01.08","02.08","03.13","04.03","05.03","06.01","07.06","08.03","09.03","10.03","11.03","12.03"};
            foreach(string id in stretchScenes){
                var route=Wave234Road(data,id,id.StartsWith("01")?"obrez":"pistol",220);
                var (oldEnd,label)=FinalStretch(id);
                Require(label!=null&&route.Destination-oldEnd>=500,id+" longer playable route");
            }

            foreach(int fps in new[]{15,30,60}){
                foreach(string id in new[]{"09.03","10.03"}){
                    var pit=Terrain237Road(data,id,LastStart(id));
                    float center=(pit.PitLeft+pit.PitRight)*.5f;
                    pit.WorldX=center;
                    Require(pit.HasDeepPit&&pit.Grounded,id+" intact path");
                    Terrain237OpenPit(pit,1);
                    Require(pit.DeepPitWarning&&pit.DeepPitSteps.Length>=4&&
                        pit.DeepPitSteps.All(s=>!pit.ActiveCanopies.Contains(s)),id+" stable ledges and warning");
                    for(int i=0;i<fps;i++)pit.Tick(1f/fps,0);
                    Require(pit.Height==pit.PitBottom&&pit.Grounded&&pit.Enemies.Length==2,id+" drop and one wave at "+fps+" player="+pit.WorldX+","+pit.Height+" bottom="+pit.PitBottom+" foes="+pit.Enemies.Length+" grounded="+pit.Grounded);
                    for(int i=0;i<fps;i++)pit.Tick(1f/fps,0);
                    Require(pit.Enemies.Length==2,id+" group spawned only once");
                    Require(pit.Input("jump"),id+" jump from bottom");
                    for(int i=0;i<fps*4&&pit.Height<0;i++){
                        if(pit.Grounded)pit.Input("jump");
                        pit.Tick(1f/fps,pit.WorldX>pit.PitRight+44?0:1);
                    }
                    Require(pit.WorldX>pit.PitRight&&pit.Height>=0,id+" jump back to road");
                    Require(pit.Input("retry")&&!pit.StationPitOpen&&pit.DeepPitSteps.Length==0,id+" retry restores road");
                }

                var game=Wave234Road(data,"10.02","mosin",LastStart("10.02"));
                game.Time=2;
                var host=game.Enemies.Single(game.IsParasiteHost);
                game.WorldX=host.World-185;
                game.Damage(host,10,true,true);
                Require(host.ParasiteHatchAt>game.Time&&game.Enemies.All(e=>e.Strain!=FoeStrain.Parasite),"hatch delay");
                game.Time+=ParasiteHatchDelay+.01f;
                game.HatchParasite(game.WorldX);
                game.HatchParasite(game.WorldX);
                var parasite=game.Enemies.Single(e=>e.Strain==FoeStrain.Parasite);
                Require(parasite.NoReward&&parasite.Health==2&&parasite.PounceEnabled,"one parasite, runnable combat");
                Require(SliceStage.Compose(game).Any(m=>m.art=="parasite264"),"parasite has its own art");
                int coins=game.Coins;
                game.Damage(parasite,3);
                Require(game.Coins==coins,"no second coin reward");
            }

            var kit=Wave234Road(data,"10.02","mosin",LastStart("10.02"));
            kit.Coins=200;
            Require(kit.Input("store")&&kit.Input("charms")&&kit.Input("buyCharm:0")&&
                kit.Input("buyCharm:1")&&kit.Input("buyCharm:2"),"open shop and buy three amulets");
            Require(kit.Input("wearCharm:0")&&kit.Input("wearCharm:1")&&!kit.Input("wearCharm:2"),"wear two amulets");
            kit.SaveBag();
            var resume=new SliceGame(data);
            Require(resume.RestoreCheckpoint(kit.Checkpoint())&&resume.EquippedCharms==2&&resume.ActiveCharm(0)&&resume.ActiveCharm(1),
                "restore two amulets");
            Require(!ValidCharms(127)&&ValidCharms(63),"reject a third equipped amulet");
            var target=new Foe((int)kit.WorldX+200,Foe.Brute){Health=8,MaxHealth=8};
            kit.Enemies=new[]{target};
            kit.Damage(target,1,true,true);
            Require(target.VenomTicks==2&&target.Health==7,"bullet applies poison");
            kit.TickCharms(.8f);
            kit.TickCharms(.8f);
            Require(target.VenomTicks==0&&target.Health==5,"two poison ticks");
            Require(kit.CharmGuard(20)==15&&kit.CharmGuard(20)==20,"guard cooldown");

            var rival=Wave234Road(data,"10.08","mosin",LastStart("10.08"));
            var chief=rival.Enemies.Single();
            chief.Health=chief.MaxHealth/2;
            rival.Life=rival.MaxLife*.44f;
            float before=rival.Life;
            rival.BossAid(rival.WorldX);
            rival.BossAid(rival.WorldX);
            Require(rival.SpoilsDrops.Count==1&&rival.Life==before,"one aid drop, pickup needed");
            Console.WriteLine("PASS 264: 12 longer roads, two pits, one parasite per host, amulet save/effects and boss aid");
        }
    }
}
#endif
