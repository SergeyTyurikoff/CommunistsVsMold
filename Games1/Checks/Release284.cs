#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Release284(CampaignData data)
        {
            void Require(bool ok,string context){
                if(!ok)throw new InvalidOperationException("284 "+context);
            }

            var arch=Wave234Road(data,"08.01","maxim",220);
            var unarmed=SliceStage.Compose(arch,false);
            Require(unarmed.Any(m=>m.text=="Расчистите проход под арку")&&
                unarmed.Any(m=>m.text=="Возьмите бортпроводницу из панели оружия"),
                "first encounter displays the goal and its tool separately");
            Require(arch.Input("quick:conductor"),"arm the companion");
            Require(SliceStage.Compose(arch,false).Any(m=>m.text=="Подойдите к врагу и ударьте бортпроводницей"),
                "equipped companion gives the close-range hint");
            arch.UsedGust=true;
            Require(SliceStage.Compose(arch,false).Any(m=>m.text=="Пройдите под аркой"),"advance after the first hit");

            var square=Wave234Road(data,"02.03","obrez",3750);
            square.EndDialogue();
            square.RushLeft=6f;
            Require(SliceStage.Compose(square,false).Any(m=>m.text=="ПЕРЕЖИВИТЕ РАШ"),
                "first timed encounter names the survival objective");

            var murino=Wave234Road(data,"10.02","mosin",LastStart("10.02"));
            murino.EndDialogue();
            var host=murino.Enemies.Single(murino.IsParasiteHost);
            murino.WorldX=host.World-100f;
            murino.Time=2;
            murino.Damage(host,10,true,true);
            Require(SliceStage.Compose(murino,false).Any(m=>m.text=="Из носителя выйдет паразит. Отойдите"),
                "warning appears during the first hatch");
            murino.Time+=ParasiteHatchDelay+.01f;
            murino.HatchParasite(murino.WorldX);
            var parasite=murino.Enemies.Single(e=>e.Strain==FoeStrain.Parasite);
            Require(SliceStage.Compose(murino,false).Any(m=>m.art=="parasite264"),"base parasite remains visible");
            parasite.PounceWindup=true;
            Require(SliceStage.Compose(murino,false).Any(m=>m.art=="parasite284"&&m.l==117),"bent legs before the jump");
            parasite.PounceWindup=false;parasite.PounceFlight=true;
            Require(SliceStage.Compose(murino,false).Any(m=>m.art=="parasite284"&&m.l==897),"extended legs in flight");

            var session=new GameSession(data);
            session.Advance(0,0,"chapter9",null,0,0,false);
            var fight=session.Game;
            Require(fight.Flow.RestoreCheckpoint("09.04","obrez",false,false),"shawarma mix fixture");
            fight.ResetStage();fight.WorldX=LastStart("09.04");fight.StartRoad();fight.EndDialogue();
            var cook=fight.Enemies.Single();
            cook.LockedPhase=0;cook.Cooldown=1.2f;
            float clear=session.EffectGain("g1_obrez",false);
            cook.LockedPhase=2;cook.Cooldown=.2f;
            Require(session.Music=="g1_rock"&&fight.CombatTelegraph&&session.EffectGain("g1_obrez",false)<clear&&
                session.EffectGain("g1_caution",false)>session.EffectGain("g1_fx_crash",false),
                "gunfire and debris recede while the attack cue keeps its level");
            Console.WriteLine("PASS 284: first rush and companion guidance, parasite hatch and poses, attack mix");
        }
    }
}
#endif
