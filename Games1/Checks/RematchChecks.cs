using System;
using System.Linq;
using Kommunisty.Games1;

internal static class RematchChecks
{
    static void Check(bool ok,string name){if(!ok)throw new Exception("iteration 4/5: "+name);}
    internal static void Run(CampaignData data){
        var s=new GameSession(data);
        void K(string key)=>s.Advance(.02f,0,key,null,0,0,false);
        void Walk(int x){
            for(int i=0;i<500&&s.Game.WorldX<x;i++)s.Advance(.02f,1,null,null,0,0,false);
            Check(s.Game.WorldX>=x,"walk "+x);
        }
        Check(s.Draw().Any(m=>m.art=="cover"),"original poster");
        K("up");K("right");K("next");Check(s.Screen=="bill","keyboard rematch");
        K("close");K("chapter3");K("next");
        var g=s.Game;
        int coins=g.Coins;
        void Earn(){
            Walk(940);K("secret");Check(g.OrderProgress==1,"poster");
            Walk(1240);int stash=g.Coins;K("secret");
            Check(g.OrderMask==4&&g.Coins>=stash+7&&g.StreetOpen,"room");
            K("close");int paid=g.Coins;K("secret");K("close");
            Check(g.Coins==paid,"paid once");
            K("orders");
            Check(s.Draw().Any(m=>m.text=="ВЫПОЛНЕНО"),"stamp");
            K("closeJournal");
        }
        Earn();K("retry");
        Check(g.Coins==coins&&g.OrderMask==0&&g.OrderProgress==0,"rollback");
        Earn();
        for(int i=0;i<700&&g.OnRoad&&!g.Lost;i++)
            s.Advance(.025f,1,g.CanHit&&!g.Flash?"fire":null,null,0,0,false);
        var copy=new SliceGame(data);
        Check(g.Id!="03.01"&&!g.Lost&&copy.RestoreCheckpoint(g.Checkpoint())&&copy.OrderMask==4,"seal survives");
        K("close");K("home");K("slots");K("slot2");K("chapter4");
        K("close");K("home");K("slots");K("slot3");K("chapter9");K("close");K("home");
        var before=s.TakeSave();
        Check(s.Labels.All(v=>v!=null),"three populated slots");
        var legacy=before.Split('|').Take(10).ToArray();legacy[0]="G4";
        Check(new GameSession(data,string.Join("|",legacy)).Labels.SequenceEqual(s.Labels),"G4");
        var original=s.Game;
        K("bill");Check(s.Draw().Count(m=>m.art=="boutprints")==6,"sheet");
        K("bout3");K("fight");K("close");
        int paused=s.RoundMs;
        K(null);Check(s.Screen=="matchPause"&&s.RoundMs==paused,"pause");
        K("resume");K("retry");Check(s.Screen=="ready"&&s.RoundMs==0,"retry");
        K("bill");K("close");
        Check(s.Game==original&&s.TakeSave()==null,"exit");
        K("bill");K("bout3");K("fight");
        for(int i=0;i<1200&&s.Screen==null;i++)s.Advance(.1f,0,null,null,0,0,false);
        Check(s.Screen=="score"&&!s.RoundWon&&s.BestMs(3)==0&&s.TakeSave()==null,"loss");
        K("bill");K("marathon");
        Check(!s.Draw().Any(m=>m.action=="drill"),"no series training");
        K("drill");Check(!s.Drill&&s.Screen=="ready","no hidden series training");
        void Fight(int ix){
            Check(s.Screen=="ready"&&s.Bout==ix,"ready "+ix);
            K("fight");g=s.Game;
            DuelChecks.Play(s,ix,30);
            Check(s.Screen=="score"&&s.RoundWon,"bout "+ix+" "+g.Id+" "+g.Life+" boss="+g.Boss+" X="+g.WorldX+" hp="+g.EngineHP);
            s.Draw();
        }
        for(int ix=1;ix<=5;ix++){
            Fight(ix);
            Check(s.SplitMs(ix)==s.RoundMs&&Enumerable.Range(1,5).Sum(s.SplitMs)==s.TotalMs,"individual splits");
            Check(Enumerable.Range(1,5).All(i=>s.Draw().Any(m=>m.text==GameSession.ClockText(s.SplitMs(i)))),"split strip");
            if(ix<5){Check(s.TakeSave()==null,"partial series");K("following");}
        }
        Check(s.NewBest&&s.BestMs(6)==s.TotalMs&&s.BestMs(3)==0,"series record");
        K("bill");K("bout3");Fight(3);
        Check(s.SplitMs(1)==0&&s.SplitMs(2)==0,"splits not carried into singles");
        var after=s.TakeSave();
        Check(s.NewBest&&after.Split('|').Take(10).SequenceEqual(before.Split('|').Take(10)),"all slots and statistics");
        var restored=new GameSession(data,after);
        Check(restored.BestMs(6)>0&&restored.BestMs(3)==s.RoundMs,"record reload");
        DrillChecks(data,after);
        WarningChecks(data);
        CoachChecks(data);
        var seasonOne=new GameSession(data,string.Join("|",after.Split('|').Take(10))+"|"+after.Split('~').Last());
        Check(seasonOne.ClassicMs(3)==s.RoundMs&&seasonOne.BestMs(3)==0,"earlier times are separate");
        seasonOne.Advance(.02f,0,"settings",null,0,0,false);
        seasonOne.Advance(.02f,0,"camera",null,0,0,false);
        Check(new GameSession(data,seasonOne.TakeSave()).ClassicMs(3)==s.RoundMs,"archive persists");
        s=restored;
        K("settings");K("difficulty");K("close");Check(s.BestMs(3)==0,"difficulty record");
        K("continue");Check(s.Game.Id=="09.01","resume campaign");
        Console.WriteLine("PASS original poster, keyboard navigation, chapter III reward and rollback, G4/G5, slots, pause, defeat, series and solo");
    }
    static void CoachChecks(CampaignData data){
        foreach(bool practice in new[]{false,true}){
            var s=new GameSession(data);
            void K(string key)=>s.Advance(.02f,0,key,null,0,0,false);
            K("bill");K("bout4");K(practice?"drill":"fight");
            var g=s.Game;
            foreach(int dir in new[]{1,-1}){
                g.Hazards.Clear();
                g.Hazards.Add(new SliceGame.Hazard{kind=3,x=g.WorldX-dir*157,y=493,dx=dir*400});
                var cue=SliceStage.Lesson(s);
                Check(cue.key==3&&Math.Abs(cue.lead-.2f)<.001f&&s.Draw().Any(m=>m.text==cue.prompt),"both seed directions");
            }
            s.Frame(.02f,0,null,null,0,0,false,0,.8f,.55f,0,0);
            Check(!g.Sliding&&s.FightKey(3)=="B","diagonal keeps running");
            s.Frame(.02f,0,null,null,0,0,false,2,0,0,0,0);
            Check(g.Sliding,"pad slide at cue");
            for(int i=0;i<17;i++)K(null);
            Check(g.Wounds==0,"slide under incoming seed");
            K("pause");K("bill");K("bout1");K(practice?"drill":"fight");
            g=s.Game;
            for(int i=0;i<1300&&!g.Shield&&s.Screen==null;i++)
                s.Advance(.02f,1,g.Grounded&&g.OilFlight>0&&g.OilFlight<.31f?"jump":"fire",null,0,0,false);
            for(int i=0;i<40&&!g.CanTransform;i++)K(null);
            Check(g.CanTransform&&s.Draw().Any(m=>m.text=="Щит! Включай турбо"),$"station first cue practice={practice} screen={s.Screen} scene={g.Id} boss={g.Boss} charge={g.Charge} can={g.CanTransform}");
            s.Frame(.02f,0,null,null,0,0,false,1<<6,0,0,0,0);
            Check(g.Mushroom&&s.Draw().Any(m=>m.text=="Таран вправо"&&m.action==null),"pad turbo leads into ram");
            for(int i=0;i<150&&s.Screen==null;i++)
                s.Frame(.02f,0,null,null,0,0,false,0,1,0,0,0);
            Check(s.RoundWon,"finish by running right");
        }
        Console.WriteLine("PASS 56–57: ranked and practice, seeds from both sides, stick, slide, turbo and ram");
    }
    static void WarningChecks(CampaignData data){
        var s=new GameSession(data);
        void Key(string key)=>s.Advance(.02f,0,key,null,0,0,false);
        Key("bill");Key("bout2");Key("fight");
        var train=s.Game;
        train.EngineHP=train.EngineCapacity/4;
        bool advance=false,reverse=false;
        for(int i=0;i<240&&train.CycleTime<4.2f;i++){
            Key(null);
            var (prompt,_,lead)=SliceStage.Lesson(s);
            if(prompt=="Поезд · прыжок"&&train.CycleTime>2.5f&&lead>.2f){
                Check(Math.Abs(lead-(train.EngineWorld-train.WorldX-96)/(725*1.23f))<.002f,"phase III charge");
                advance=true;
            }
            if(prompt=="Назад! Прыжок"&&train.CycleTime<3.6f){
                float contact=3.6f+(train.WorldX-SliceGame.TrackStart+4)/725f;
                Check(Math.Abs(lead-(contact-train.CycleTime)/1.23f)<.002f,"phase III return");
                reverse=true;
            }
        }
        Check(advance&&reverse,"train in both directions");
        Key("pause");Key("bill");Key("bout5");Key("fight");
        var cart=s.Game;
        for(int i=0;i<400&&cart.WorldX<cart.CartLimit;i++)s.Advance(.025f,1,null,null,0,0,false);
        Check(cart.WorldX==cart.CartLimit,"cart stopped");
        float distance=cart.CartDistance;
        s.Advance(.025f,1,null,null,0,0,false);
        Check(cart.WorldX==cart.CartLimit&&Math.Abs(cart.CartDistance-distance-.025f*483)<.01f,"scroll through arena limit");
        var sunset=s.Draw().Single(m=>m.art=="depths"&&m.t==514);
        Check(sunset.x<=0&&sunset.x+sunset.w>=1280,"no sunset seam");
        cart.Hazards.Clear();
        cart.Hazards.Add(new SliceGame.Hazard{kind=SliceGame.CartSkid,x=cart.WorldX+295,y=587,dx=-615});
        var cue=SliceStage.Lesson(s);
        Check(cue.prompt=="Занос · прыжок"&&Math.Abs(cue.lead-.4f)<.001f,"stop doesn't shorten warning");
        Check(s.Draw().Any(m=>m.text==cue.prompt&&m.action==null),"ranked cue");
        Key("pause");
        Check(!s.Draw().Any(m=>m.text==cue.prompt),"pause hides cue");
        distance=cart.CartDistance;
        s.Advance(.025f,1,null,null,0,0,false);
        Check(distance==cart.CartDistance,"paused cart rolls");
        Console.WriteLine("PASS 77-79: dress frames, ram reach, moving arena, paused cart");
        Console.WriteLine("PASS 54: train phase III return, stopped chariot and noninteractive cue");
    }

    static void DrillChecks(CampaignData data,string profile){
        string[] labels={"Нефть","Поезд","Хвост","Семечки","таран"};
        for(int ix=1;ix<=5;ix++){
            var s=new GameSession(data,profile);
            void K(string key)=>s.Advance(.02f,0,key,null,0,0,false);
            var parked=s.Game;
            int record=s.BestMs(ix);
            K("bill");K("bout"+ix);K("right");Check(s.Selection=="drill","keyboard option");K("next");
            Check(s.Drill&&s.Screen==null,"ready drill "+ix);
            K(null);Check(Math.Abs(s.Game.Time-.015f)<.001f,"slower simulation");
            K("pause");int frozen=s.RoundMs;K(null);Check(frozen==s.RoundMs,"frozen practice timer");K("resume");
            bool cue=false;
            for(int i=0;i<3200&&!s.Game.WonBout&&s.Game.Knockdowns==0;i++){
                s.Advance(.05f,0,null,null,0,0,false);
                if(!cue&&SliceStage.Lesson(s).prompt.Contains(labels[ix-1],StringComparison.OrdinalIgnoreCase))
                    cue=s.Draw().Any(m=>m.text?.Contains(labels[ix-1],StringComparison.OrdinalIgnoreCase)==true);
            }
            Check(cue&&s.RoundHits>0&&s.Game.Knockdowns>0&&s.Screen==null&&!s.Game.Lost,
                $"drill {ix} warning={cue} hits={s.RoundHits} recoveries={s.Game.Knockdowns} screen={s.Screen}");
            K("retry");Check(s.Drill&&s.Game.Knockdowns==0&&s.RoundHits==0&&s.RoundMs==0,"reset practice");
            DuelChecks.Play(s,ix,30);
            Check(s.Screen=="score"&&s.RoundWon&&s.Drill&&!s.NewBest&&s.TakeSave()==null&&s.BestMs(ix)==record,"unranked "+ix);
            Check(s.Draw().Any(m=>m.text?.Contains("ВНЕ ЗАЧЁТА")==true),"drill report");
            K("replay");Check(s.Drill&&s.RoundMs==0&&s.Screen==null,"play again");
            K("pause");K("bill");Check(!s.Drill&&s.Game==parked&&s.TakeSave()==null,"leave practice");
            if(ix==3){
                K("bout3");K("fight");DuelChecks.Play(s,3,30);
                Check(!s.Drill&&s.PriorBestMs==record&&s.Draw().Any(m=>m.text?.Contains("РЕКОРДА")==true||m.text?.Contains("ПРЕЖНИМ")==true),"record delta");
            }
        }
        Console.WriteLine("PASS 47–49: five drills, alerts, health refill, retry, results, record isolation, splits");
    }
}
