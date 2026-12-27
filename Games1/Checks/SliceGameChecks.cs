using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Kommunisty.Games1;

public static class SliceGameChecks
{
    static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
    public static void Run(CampaignData data,string[] args){
#if LONG_LEVELS
        RouteChecks.Run(data);
        ChapterRunChecks.Run(data);
        SharedRaceChecks.Run(data);
        SliceGame.Opening180Checks(data);
        SliceGame.PracticeChecks(data);
        SliceGame.MomentumChecks(data);
        if(args.Length>0)throw new ArgumentException("Для старой HTML-записи укажите -p:GameRoot=../Unity/Assets/Games1");
#else
        var g=new SliceGame(data);
        var frames=new List<object>();
        var scenes=new HashSet<string>();
        var sheets=new HashSet<string>();
        void Frame(int ms=1100){
            scenes.Add(g.Id);
            var draw=SliceStage.Compose(g);
            Check(draw.Count>4,g.Id);
            foreach(var m in draw){
                Check(m.w>=0 && m.h>0 && float.IsFinite(m.x+m.y+m.w+m.h),"rect");
                if(m.art!=null)sheets.Add(m.art);
                Check(m.text==null||!m.text.Contains("https:"),"script leaked");
            }
            frames.Add(new {id=g.Id,ms,draw});
        }
        void Press(string k){Check(g.Input(k),g.Id+" key "+k+" beat "+g.Beat);}
        void Wait(int ticks,int axis=0,int sample=0){
            for(int i=1;i<=ticks;i++){
                g.Tick(.01f,axis);if(sample>0&&i%sample==0)Frame(sample*10);
            }
        }
        void To(string target,bool record=false){
            for(int j=0;g.Id!=target && j<60;j++){
                if(record){
                    if(g.Id=="01.06"&&g.Beat==0)Wait(50,0,5);
                    if(g.Id=="01.11"&&g.Beat==1){
                        Check(!g.Input("next"),"partial title");Frame(470);Wait(80);
                    }
                    Frame(g.Id=="01.11"&&g.Beat==0?220:1280);
                }
                Press("next");
            }
            Check(g.Id==target,"unreachable "+target);
        }
        To("01.03");Check(!g.Input("next"),"choice");
        Press("sleep");Check(g.Flow.Done && !g.Input("wake"),"sleep");Frame();
        Press("restart");To("01.03",true);Frame(1500);Press("wake");
        Check(!g.Input("wake") && !g.Input("sleep"),"double choice");
        To("02.02",true);Check(!g.Input("next")&&!g.Input("switch"),"skip");
        Wait(5400);Check(g.Lost && !g.Input("fire") && SliceStage.Compose(g).Any(m=>m.action=="retry"),"loss");
        Press("retry");Check(!g.Lost && g.Flow.Pending=="move","retry");
        void Train(bool show){
            int stride=show?5:0;
            if(show)Frame(660);
            Wait(45,1,stride);Press("jump");Check(!g.Input("jump"),"double jump");
            Wait(85,1,stride);Press("dash");Wait(25,1,stride);Press("slide");Wait(42,0,stride);
            Check(g.Id=="02.03"&&g.Life>95,"kettle "+g.X+" "+g.Flow.Pending);
        }
        Train(false);Wait(2300);Check(g.Lost,"contact loss");Press("retry");
        Train(true);Check(g.Defeated==0,"reset");
        for(int i=0;i<3;i++){
            Wait(45);Frame(805);
            if(i==2){
                Press("fire");Wait(21);Check(g.Defeated==2,"turn first");Wait(5,-1);Wait(1);Frame(250);
            }
            Press("fire");Check(!g.Input("fire"),"repeat");Frame(180);Wait(21);
        }
        Check(g.Id=="02.04","checkpoint");
        To("02.06",true);Check(!g.Input("switch"),"unopened");
        To("02.09",true);Frame(950);
        foreach(var item in new[]{"obrez","pistol"}){
            Press("switch");Check(!g.Input("switch") && !g.Input("fire"),"switch gate");Frame(120);Wait(13);
            Check(g.Flow.Selected==item,"selection");Frame(600);Press("fire");Frame(180);Wait(20);
        }
        Wait(120);Check(!g.IbrahimVisible && !g.Input("secret"),"absent secret");Frame(460);Wait(220);
        Press("secret");Check(!g.Input("secret"),"one secret");Frame(1370);
        Press("next");Check(g.Flow.Done&&!g.Input("next"),"exit");Frame(900);
        Press("restart");Check(g.Id=="01.01"&&!g.Flow.FoundSecret && g.Flow.Selected=="","restart");
        Check(scenes.Count==20,"scene coverage");
        // Keep the alternate ending out of the continuous wake route.
        frames.Add(frames[0]);frames.RemoveAt(0);
        if(args.Length==1)File.WriteAllText(args[0],"const frames="+JsonSerializer.Serialize(frames,new JsonSerializerOptions{IncludeFields=true,DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault})+";");
        Console.WriteLine($"Slice passed: {scenes.Count} scenes, {frames.Count} review frames, {sheets.Count} sheets. Input, gates, retries, hit direction, two switches and finale.");
#endif
    }
}
