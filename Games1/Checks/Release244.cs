#if LONG_LEVELS
using System;
using System.IO;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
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
