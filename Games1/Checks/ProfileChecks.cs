using System;
using System.IO;
using System.Linq;
using System.Text;
using Kommunisty.Games1;

internal static class ProfileChecks
{
    static void Check(bool ok,string name){if(!ok)throw new Exception("iteration 3: "+name);}
    static void Key(GameSession s,string key)=>s.Advance(0,0,key,null,0,0,false);
    static string Pack(string point)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(point));
    static string Sign(string body){
        uint h=2166136261;
        foreach(char c in body)h=unchecked((h^c)*16777619u);
        return body+"|"+h.ToString("X8");
    }
    static void ManualProfileArguments(){
        const string flag="-games1-test-profile", id="0123456789ABCDEF0123456789ABCDEF";
        bool Resolve(string[] args,out string suffix)=>ManualTestProfile.TryResolve(args,out suffix,out _);
        Check(Resolve(new[]{"Games1.exe"},out var ordinary)&&ordinary==null,"ordinary profile unchanged");
        Check(Resolve(new[]{"Games1.exe","-games1-check",id,"wagon152"},out var automated)&&automated==null,"automated profile unchanged");
        Check(Resolve(new[]{"Games1.exe",flag,id,"-games1-art-profile"},out var manual)&&
              manual==".manual.0123456789abcdef0123456789abcdef","manual profile isolated");
        Check(Resolve(new[]{"Games1.exe",flag,"11111111111111111111111111111111"},out var other)&&other!=manual,"separate manual sessions");
        foreach(var args in new[]{new[]{"Games1.exe",flag},new[]{"Games1.exe",flag,"bad"},
            new[]{"Games1.exe",flag,"00000000000000000000000000000000"},new[]{"Games1.exe",flag," "+id},
            new[]{"Games1.exe",flag,id,flag,id},new[]{"Games1.exe",flag+"="+id},
            new[]{"Games1.exe","-GAMES1-TEST-PROFILE",id},new[]{"Games1.exe","-"+flag,id},
            new[]{"Games1.exe",flag,id,"-games1-check",id,"wagon152"}}){
            Check(!ManualTestProfile.TryResolve(args,out var rejected,out var message)&&rejected==null&&!string.IsNullOrEmpty(message),"manual profile fail closed");
        }
    }
    static void CampaignProfileMigration(CampaignData data){
        var source=new GameSession(data);
        Key(source,"chapter3");Key(source,"next");
        var profile=source.TakeSave().Split('|');
        var road=source.Game.Checkpoint().Split('|');
        road[4]="37.5";
        string roadBody=string.Join("|",road.Take(road.Length-1));
        profile[1]="70";
        profile[2]="0";
        profile[4]="2";
        profile[6]=GameSession.Defaults.Substring(0,16);
        profile[7]=Pack(Sign(roadBody));
        string oldProfile=string.Join("|",profile);

        var old=new GameSession(data,oldProfile);
        Key(old,"continue");
        Check(old.Game.OnRoad&&old.Game.Life==37.5f&&old.Game.EquippedCharms==0&&
            old.Volume==70&&!old.Camera&&old.Game.Difficulty==2&&old.Bindings==GameSession.Defaults,
            "legacy G5 road, health and settings through Continue");

        profile[0]="G6";
        profile[3]="1";
        profile[8]=Pack(Sign(roadBody+"|a:55|r:10"));
        string newerProfile=string.Join("|",profile)+"|43|57|81";
        var session=new GameSession(data,newerProfile);
        void K(string key)=>Key(session,key);
        K("continue");
        var campaign=session.Game;
        Check(campaign.OnRoad&&campaign.Life==37.5f&&campaign.EquippedCharms==2&&
            campaign.ActiveCharm(0)&&campaign.ActiveCharm(1)&&campaign.HasCharm(2)&&
            campaign.Checkpoint().Split('|').Contains("r:10"),"G6 loadout through Continue");
        K("bag");K("charms");K("wearCharm:1");K("close");
        Check(campaign.ActiveCharm(0)&&!campaign.ActiveCharm(1)&&campaign.HasCharm(1),
            "change equipped amulet on the road");
        session.Advance(.05f,1,null,null,0,0,false);
        K("pause");K("save");
        string notice=session.ManualSaveNotice, pausedSave=session.TakeSave();
        Check(session.Screen=="pause"&&pausedSave!=null,"save prepared in campaign pause");
        float time=campaign.Time, position=campaign.WorldX, life=campaign.Life;
        K("chapters");K("chapter6");
        Check(session.InPractice&&session.Game!=campaign&&session.Game.EquippedCharms==0,
            "one chapter starts in a separate world");
        K("pause");K("save");K("runAgain");K("pause");
        Check(session.Screen=="chapterPause"&&session.TakeSave()==null,"practice pause never queues a campaign save");
        K("route");K("close");
        Check(!session.InPractice&&session.Screen=="pause"&&session.Game==campaign&&
            campaign.Time==time&&campaign.WorldX==position&&campaign.Life==life&&
            session.ManualSaveNotice==notice&&session.TakeSave()==null,"return to live campaign pause");
        K("home");K("continue");
        Check(session.Game!=campaign&&session.Game.OnRoad&&session.Game.Life==37.5f&&
            session.Game.ActiveCharm(0)&&!session.Game.ActiveCharm(1)&&session.Game.HasCharm(1)&&
            session.Game.Checkpoint().Split('|').Contains("r:10")&&session.TakeSave()==null,
            "Continue reads the campaign pause checkpoint after practice");
        var reopened=new GameSession(data,pausedSave);
        Check(reopened.Slot==1&&reopened.Labels[0]=="03.01"&&reopened.Labels[2]==null&&
            reopened.Volume==70&&!reopened.Camera&&reopened.Difficulty==2&&
            reopened.Bindings==GameSession.Defaults&&reopened.MusicVolume==43&&
            reopened.VoiceVolume==57&&reopened.EffectsVolume==81,"pause save keeps slots and settings");

        var station=new GameSession(data);
        Key(station,"chapter4");
        var arena=station.Game.Checkpoint().Split('|');
        arena[1]="04.06";arena[2]="0";arena[3]="11580";arena[4]="37.5";
        var arenaSession=new GameSession(data,"G1|70|1|"+Pack(Sign(string.Join("|",arena.Take(arena.Length-1)))));
        Key(arenaSession,"continue");
        Check(arenaSession.Game.Arena&&arenaSession.Game.Life==37.5f,
            "old station arena boundary and health through Continue");
        Key(arenaSession,"pause");Key(arenaSession,"save");
        var arenaReload=new GameSession(data,arenaSession.TakeSave());
        Key(arenaReload,"continue");
        Check(arenaReload.Game.Arena&&arenaReload.Game.Life==37.5f,"arena health survives pause save");

        string mirror=Path.Combine(Path.GetTempPath(),"games1-profile-check-"+Guid.NewGuid().ToString("N"));
        try{
            GameSession.MirrorProfile(mirror,newerProfile);
            File.WriteAllText(mirror+".writing",pausedSave.Substring(0,pausedSave.Length-4));
            Check(GameSession.RecoverProfile("G4|70|0|1",mirror)==newerProfile,"torn primary and unfinished mirror");
            string tornG5=oldProfile.Substring(0,oldProfile.LastIndexOf('~')+1);
            Check(GameSession.RecoverProfile(tornG5,mirror)==newerProfile,"interrupted G5 records");
            profile[8]="!|bad";
            string damagedSlot=string.Join("|",profile)+"|40|50|60";
            GameSession.MirrorProfile(mirror,damagedSlot);
            Check(GameSession.RecoverProfile("",mirror)==newerProfile,"split slot cannot replace confirmed mirror");
            var recovered=new GameSession(data,GameSession.RecoverProfile(damagedSlot,mirror));
            Check(recovered.Labels[0]=="03.01"&&recovered.Labels[1]==null&&
                recovered.MusicVolume==40&&recovered.VoiceVolume==50&&recovered.EffectsVolume==60,
                "damaged slot keeps intact primary slot and settings");
        }finally{
            File.Delete(mirror);
            File.Delete(mirror+".writing");
        }
    }
    internal static void Run(CampaignData data){
        ManualProfileArguments();
        CampaignProfileMigration(data);
        var s=new GameSession(data);
        void K(string key)=>Key(s,key);
        K("chapter3");K("next");
        var g=s.Game;
        Check(g.OnRoad&&g.Enemies.Any(e=>e.TacticRole==SliceGame.TacticRank.Ring),"mini boss");
        string v3=Sign("3|"+string.Join("|",g.Checkpoint().Split('|').Skip(1).Take(16)));
        foreach(var old in new[]{"G1|70|1|"+Pack(v3),"G2|70|1|"+Pack(v3)+"|2","G3|70|1|"+Pack(v3)+"|1|3,1,1,3,1"}){
            var legacy=new GameSession(data,old);
            Check(legacy.SavedScene=="03.01"&&legacy.Slot==0&&legacy.Labels[1]==null,"import");
        }
        K("close");K("home");K("slots");K("slot2");K("chapter9");
        K("close");K("home");K("slots");K("slot3");K("new");
        K("close");K("home");K("settings");K("keys");K("bind3");K("rawF");
        Check(s.Physical('F')=="jump"&&s.Physical('W')=="fire","swap");
        var payload=s.TakeSave();
        var fields=payload.Split('|');fields[8]="!";
        var read=new GameSession(data,string.Join("|",fields));
        Check(read.Slot==2&&read.Labels[0]=="03.01"&&read.Labels[1]==null&&read.Labels[2]=="01.01","isolated corruption");
        foreach(string broken in new[]{"/w==","!|bad",Pack("invalid checkpoint")}){
            fields=payload.Split('|');
            fields[0]="G6";
            fields[8]=broken;
            var damaged=new GameSession(data,string.Join("|",fields)+"|70|80|90");
            Check(damaged.Labels[0]=="03.01"&&damaged.Labels[1]==null&&damaged.Labels[2]=="01.01"&&
                damaged.MusicVolume==70&&damaged.VoiceVolume==80&&damaged.EffectsVolume==90,"G6 corrupted slot and intact channel settings");
            Key(damaged,"slots");Key(damaged,"slot1");
            var reopened=new GameSession(data,damaged.TakeSave());
            Check(reopened.SavedScene=="03.01"&&reopened.Labels[1]==null&&reopened.Labels[2]=="01.01"&&
                reopened.MusicVolume==70,"G6 rewrite retains healthy slots");
        }
        fields=payload.Split('|');fields[0]="G4";
        var g4=new GameSession(data,string.Join("|",fields.Take(10)));
        Check(g4.Labels[0]=="03.01"&&g4.Labels[1]=="09.01"&&g4.Labels[2]=="01.01","import G4 multi-slot profile");
        s=new GameSession(data,payload);
        Check(s.Labels[1]=="09.01"&&s.Bindings[2]=='F',"reload slot and keys");
        K("slots");K("slot1");K("continue");g=s.Game;
        Check(g.Id=="03.01"&&g.OnRoad,"continue");
        float baseExposure=g.Infection;
        K("stats");K("gift0");K("gift3");Check(g.Commune&&!g.Capital&&g.Infection<baseExposure,"exclusive path");
        K("close");K("mutation");Check(!g.Mutant&&!g.Mushroom,"fungus locked until bottle");
        K("retry");Check(!g.Mutant&&!g.Commune&&g.Talents==0,"restore policy");
        for(int i=0;i<60&&g.WorldX<420;i++)g.Tick(.02f,1);
        Check(g.NewsMask==4&&g.StreetHere!=null,"issue 3");
        K("secret");Check(g.StreetOpen&&s.Draw().Any(m=>m.text!=null&&m.text.Contains("ЛИСТОК")),"street read");
        K("close");K("journal");K("journalNews");
        Check(s.Screen=="journal"&&s.Draw().Any(m=>m.text!=null&&m.text.Contains("Выпуск III")),"newspaper");
        K("journalMap");K("folio1");K("journalFoes");Check(s.Draw().Any(m=>m.art!=null),"portrait");
        K("closeJournal");Check(s.Screen==null,"field return");
        var f=v3.Split('|');f[5]="100";f[13]="180";
        var leveled=new SliceGame(data);
        Check(leveled.RestoreCheckpoint(Sign(string.Join("|",f.Take(17)))),"funded checkpoint");
        g=leveled;
        Check(g.Input("stats")&&g.Input("gift3")&&g.Input("gift4")&&!g.Input("gift1")&&g.Input("close"),"talents");
        Check(g.Input("store")&&g.Input("master")&&!g.Input("master")&&g.Input("buyRareTag")&&!g.Input("buyRareTag")&&!g.Input("buyRareCharm"),"inventory");
        Check(g.Input("close")&&g.Mastered&&g.RareIncome==2,"mastery");
        for(int i=0;i<500&&g.OnRoad&&!g.Lost;i++){
            if(g.CanHit&&!g.Flash)g.Input("fire");
            if(g.WorldX>=1210&&g.WorldX<1280&&g.CacheMask==0){
                Check(g.Input("secret")&&g.StreetOpen&&g.CacheMask==4,"room");
                int coins=g.Coins;g.Input("close");g.Input("secret");g.Input("close");Check(g.Coins==coins,"one prize");
            }
            g.Tick(.025f,1);
        }
        var copy=new SliceGame(data);
        Check(!g.Lost&&g.Id!="03.01"&&copy.RestoreCheckpoint(g.Checkpoint())&&copy.Checkpoint()==g.Checkpoint()&&copy.CacheMask==4&&copy.Mastered&&copy.RareIncome==2&&copy.Capital,"signed extension");
        var bad=g.Checkpoint().Split('|');bad[17]="9,0,0,0,0,0,0,0,0,0";
        Check(!new SliceGame(data).RestoreCheckpoint(Sign(string.Join("|",bad.Take(18)))),"bad tree");
        var dusk=new GameSession(data);
        Key(dusk,"chapter9");Key(dusk,"next");
        var d=dusk.Game;
        for(int i=0;i<16;i++)d.Tick(.1f,0);
        float before=d.Life;int money=d.Coins;
        Check(d.Tempted&&d.Contract.Contains("60"),"false premium offer");
        dusk.Frame(0,0,null,null,0,0,false,1<<12,0,0,0,0);
        Check(!d.Input("deal")&&d.Coins==money+6&&d.Life==before-3&&d.Deals==1&&d.Contract.Contains("выдано 6"),"pad false premium");
        Check(d.Input("retry")&&d.Deals==0&&d.Coins==money,"premium rollback");
        Check(d.Input("mutation"),"second mutation");
        for(int i=0;i<100;i++)d.Tick(.1f,0);
        Check(!d.Mutant&&d.Rest>0&&!d.Input("mutation"),"expiry");
        Console.WriteLine("G1-G4, slot isolation, remap, talents, mutations, masteries, street, journal and shop OK");
    }
    internal static void Finish(CampaignData data,SliceGame final){
        Check(final.NewsMask==4095,"every chapter issue collected "+final.NewsMask);
        var s=new GameSession(data,"G3|60|1|"+Pack(final.Checkpoint())+"|1|0,0,0,1,0");
        Key(s,"continue");Check(s.AtEnding&&s.Draw().Count==2,"ending");
        Key(s,"journal");Check(s.Screen=="epilogue"&&s.Draw().Any(m=>m.action=="plus"),"epilogue");
        Check(s.Draw().Any(m=>m.text!=null&&m.text.Contains("Победы на маршруте")&&m.text.Contains("Уровень"))&&
            s.Draw().Any(m=>m.text!=null&&m.text.Contains("Газеты")&&m.text.Contains("Тайники")),"run stats separate from records");
        Key(s,"plus");Check(s.Game.Plus&&s.Game.Level==final.Level&&s.Game.Upgrades==final.Upgrades&&s.Game.NewsMask==0&&s.Game.Id=="01.01","inheritance");
        s=new GameSession(data,s.TakeSave());Key(s,"continue");Check(s.Game.Plus&&s.Game.Level==final.Level,"NG reload");
    }
}
