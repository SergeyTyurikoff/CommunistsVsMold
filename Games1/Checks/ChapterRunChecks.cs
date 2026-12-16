#if LONG_LEVELS
using System;
using System.Linq;
using Kommunisty.Games1;

internal static class ChapterRunChecks
{
    static void Check(bool ok,string why){
        if(!ok)throw new InvalidOperationException("Chapter run: "+why);
    }

    internal static void Run(CampaignData data){
        var s=new GameSession(data);
        void Key(string key,float dt=.04f,int direction=0)=>s.Advance(dt,direction,key,null,0,0,false);
        void Click(string action){
            var m=s.Draw().Single(x=>x.action==action);
            s.Advance(.02f,0,null,action,m.x+m.w/2,m.y+m.h/2,true);
        }
        Key("chapters");Check(!s.PracticeMode,"empty slot allows regular campaign");
        Key("up");Key("left");Key("next");
        Check(s.PracticeMode,"mode reachable from I");Click("chapter1");
        Key("chapter4");Check(s.Game.Chapter==1&&!s.Draw().Any(m=>m.action=="chapter2"),"skip blocked");
        for(int i=0;i<12&&s.Game.Id!="01.03";i++)Key("next");
        Key("sleep");Check(s.SleepRoute&&s.Screen==null,"sleep joke preserved");
        Key("restart");Check(s.Screen=="chapterResult","sleep report");
        Key("runAgain");Check(s.RunPrior==0&&!s.SleepRoute,"sleep does not set time record");
        Key("pause");Key("route");Key("close");
        Check(!s.Saved&&s.TakeSave()==null,"empty profile untouched");

        for(int slot=1;slot<=3;slot++){
            Key("slots");Key("slot"+slot);Key("chapters");Key("chapter"+(slot+1));Key("pause");Key("home");
        }
        var original=s.Game;
        string records=s.Record;
        Key("chapters");
        Check(s.PracticeMode&&s.RoutePage==4&&s.RouteCount(12)==8,"safe default");
        Key("chapter9");
        string profile=s.TakeSave();
        Check(profile!=null&&profile.Split('|').Skip(7).Take(3).All(t=>t.Length>0),"pending profile retained");
        Key("pause");Key("settings");Key("slot1");Key("bill");Key("home");
        Check(s.Screen=="chapterPause"&&s.Slot==2,"no nested session");
        Key("journal");Key("close");Key("route");
        Check(ReferenceEquals(original,s.Game),"home game restored");

        for(int n=1;n<=12;n++){
            Click("chapter"+n);
            var g=s.Game;
            Check(s.InPractice&&g.Chapter==n&&g.Id.EndsWith(".01"),"entry "+n);
            Key("pause");int elapsed=s.RunMs;
            Key(null,.2f);Check(s.RunMs==elapsed,"paused clock");
            Key("resume");
            // Exercise the real Next boundary without replaying the roads already covered in RouteChecks.
            string last=data.scenes.Last(v=>SliceGame.ChapterOf(v.id)==n).id;
            Check(g.Flow.Campaign.JumpToScene(last),"jump "+last);
            for(int i=0;i<60&&s.Screen==null&&!g.Flow.Done;i++)Key("next",.12f);
            if(n==12){
                Check(s.AtEnding&&s.Screen==null&&s.Draw().Count==2,"unmarked blackout");
                Key("restart");
            }
            Check(s.Screen=="chapterResult"&&s.Game.Id==last,"exit before next chapter "+last+" actual "+g.Id+" "+s.Screen);
            Check(s.Draw().Count(m=>m.action!=null)==2,"result actions");
            int time=s.RunMs;
            Key(null,.2f);Check(s.RunMs==time,"frozen result");
            Click("runAgain");
            Check(s.Game.Id.EndsWith(".01")&&s.RunPrior==time&&s.RunMs==0,"repeat "+n);
            Key("pause");Click("route");
            Check(s.Screen=="chapters"&&s.RoutePage==n&&s.TakeSave()==null,"return "+n);
        }
        Key("mode");Key("chapter7");Check(s.Screen=="confirm","explicit campaign confirmation");
        Key("next");Check(s.PracticeMode&&s.Screen=="chapters","cancel to safety");
        Key("close");Key("continue");
        for(int i=0;i<10&&!s.Game.OnRoad;i++)Key("next");
        Key(null,.2f,1);var world=s.Game;float pos=world.WorldX;
        Check(s.Record==records,"no statistics leak on boundaries");
        profile=s.TakeSave()??profile;records=s.Record;
        Key("pause");Key("chapters");Key("chapter11");
        for(int t=0;t<24*85&&s.Screen==null&&!s.Game.Lost;t++){
            bool road=s.Game.OnRoad;
            Key(road?(t%2==0?"fire":null):t%14==0?"next":null,1f/24,road?1:0);
        }
        Check(s.Screen=="chapterResult"&&s.Game.Id=="11.07","cart run "+s.Game.Id+" hp "+s.Game.Life);
        Console.WriteLine("Chapter XI complete at 24 fps: "+s.RunMs+" ms, life "+s.Game.Life);
        Key("close");Key("close");Key("resume");
        Check(s.Screen==null&&ReferenceEquals(world,s.Game)&&pos==s.Game.WorldX,"live position restored");
        Check(s.TakeSave()==null&&s.Record==records,"no statistics leak");
        Key("pause");Key("settings");Key("quieter");Key("louder");
        Check(s.TakeSave()==profile,"profile byte equality across later save");
        Key("close");Key("chapters");Key("mode");Key("chapter7");Key("fresh");
        Check(s.Game.Chapter==7&&s.SavedScene=="07.01"&&!s.InPractice,"ordinary chapter replacement");
        Console.WriteLine("PASS 22-24: 12 entries/exits, pending G5, three slots, pause, report, repeat, sleep, blackout, campaign");
    }
}
#endif
