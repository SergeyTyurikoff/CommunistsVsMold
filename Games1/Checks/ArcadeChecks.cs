#if LONG_LEVELS
using System;
using System.Linq;
using System.Text;
using Kommunisty.Games1;

internal static class ArcadeChecks
{
    internal static void Run(CampaignData data)
    {
        void Check(bool ok,string label){ if(!ok)throw new Exception("arcade: "+label); }
        void Controls(int chapter,bool mouse){
            var session=new GameSession(data);
            void Tick(string key=null,bool run=false,bool fire=false,float x=820)=>
                session.Frame(1f/60,0,key,null,x,273,true,0,0,0,0,0,run,fire&&!mouse,fire&&mouse);
            Tick("chapters");Tick("chapter"+chapter);
            var hero=session.Game;
            for(int i=0;i<(chapter==2?240:12)&&!hero.OnRoad;i++)Tick("next"); // chapter II waits for the goals
            Check(hero.OnRoad,"control entry "+chapter+" "+hero.Id+" "+session.Screen);
            if(chapter==2){
                for(int i=0;i<170&&hero.Id!="02.02";i++)Tick(run:true);
                foreach(int x in new[]{844,42}){
                    Tick(x:x);
                    var arm=SliceStage.Compose(hero,false).Single(m=>m.art=="arms"&&!m.equipmentIcon);
                    float scale=arm.w/(arm.r-arm.l);
                    float px=(arm.flip?arm.r-132:132-arm.l)*scale,py=104*scale;
                    double a=arm.angle*Math.PI/180;
                    Check(arm.flip==(x<hero.X)&&Math.Abs(arm.x+px*Math.Cos(a)-py*Math.Sin(a)-hero.X)<1&&
                        Math.Abs(arm.y+px*Math.Sin(a)+py*Math.Cos(a)-(612-hero.Height-166*hero.FigureScale+hero.CameraLift))<1,"printed shoulder");
                }
                Tick("jump");
                for(int i=0;i<10;i++)Tick();
                Check(hero.CanKick,"second jump available");
                Tick("jump");
                Check(hero.AirKick>0&&!hero.CanKick&&!hero.Input("jump"),"no third jump");
                return;
            }
            Check(hero.Automatic,"Maxim equipped");
            float start=hero.WorldX;
            int emitted=0;
            for(int i=0;i<86;i++){
                float previous=hero.ShotLeft;
                Tick(i==0?"dash":null,true,true);
                if(hero.ShotLeft>previous)emitted++;
            }
            Check(emitted>=10&&hero.WorldX>start+660,"continuous fire and sprint");
            float end=hero.WorldX;
            for(int i=0;i<25;i++)Tick();
            Check(hero.ShotLeft==0&&hero.WorldX==end,"release both");
        }
        foreach(int fps in new[]{15,30,60,144}){
            var session=new GameSession(data);
            void Step(string command=null,bool down=false,float y=140)=>
                session.Frame(1f/fps,0,command,null,930,y,true,0,0,0,0,0,false,false,down);
            Step("chapters");Step("chapter4");
            for(int i=0;i<12&&!session.Game.OnRoad;i++)Step("next");
            var hero=session.Game;
            for(int w=0;w<3;w++){
                int start=hero.ShotNumber;
                for(int i=0;i<fps;i++)Step(down:true);
                int count=hero.ShotNumber-start;
                if(hero.MagazineCapacity==2)Check(count==2&&hero.Reloading&&hero.MagazineRounds==0,"double barrel spent");
                Check(Math.Abs(count-Math.Min(hero.MagazineCapacity,1/hero.ShotHold))<=1.01f,"rate "+fps+" "+hero.Flow.Selected+" "+count);
                start=hero.ShotNumber;
                for(int i=0;i<fps/2;i++)Step(down:true,y:692);
                Check(hero.ShotNumber==start,"stop over HUD");
                Step("pause",true);Step("close",true);
                for(int i=0;i<fps/3;i++)Step(down:true);
                Check(hero.ShotNumber==start,"release after pause");
                Step();Step("switch");
                for(int i=0;i<fps/5;i++)Step();
            }
        }
        Controls(2,false);Controls(6,false);Controls(6,true);
        var s=new GameSession(data);
        void Key(string key)=>s.Advance(.02f,0,key,null,0,0,false);
        Key("settings");Key("difficulty");
        Check(s.Game.LossScale>1,"hard mode");
        Key("difficulty");
        var loaded=new GameSession(data,s.TakeSave());
        Check(loaded.Difficulty==0&&loaded.Game.LossScale<1,"easy mode");
        Key("close");Key("chapter4");Key("next");Key("next");
        var g=s.Game;
        Check(g.OnRoad&&g.Difficulty==0,"difficulty carries over");
        int cash=g.Coins, power=g.RoadPower;
        Check(!g.Input("buyPower")&&g.Input("store")&&!g.Input("buyGuard"),"store guards");
        Check(g.Input("buyPower")&&g.Coins==cash-14&&g.RoadPower==power+1&&!g.Input("buyPower"),"upgrade");
        Check(g.Input("close")&&g.Input("retry")&&g.RoadPower==power&&g.Coins==cash,"upgrade rollback");
        float crate=g.FirstCrateX-g.CameraX;
        Check(crate>0&&crate<1280&&g.AimFire(crate,572)&&g.BrokenCrates==1&&g.Coins==cash+2,"crate hit");
        for(int i=0;i<30;i++)g.Tick(1f/60,0);
        Check(g.AimFire(crate,572)&&g.BrokenCrates==1&&g.Coins==cash+2,"no second payout");
        Check(g.Input("retry")&&g.Coins==cash&&g.BrokenCrates==0,"crate rollback");
        g.Enemies[0]=new SliceGame.Foe(500,0){Health=1};
        g.Enemies[1]=new SliceGame.Foe(625,1){Health=1};
        Check(g.Input("fire")&&g.Chain==2&&g.DropCount==2&&g.Coins==cash,"double kill");
        for(int i=0;i<180&&g.WorldX<620;i++)g.Tick(1f/60,1);
        Check(g.DropCount==0&&g.Drinks==0&&g.Medkits==1&&g.GreenDoses==0,"collect bottle and coin without drinking");
        for(int i=0;i<250;i++)g.Tick(1f/60,0);
        Check(g.Chain==0&&g.Input("retry")&&g.Drinks==0&&g.Medkits==0,"chain expiry and rollback");

        Check(g.Level==1&&g.Points==0&&g.Input("stats")&&!g.Input("speed")&&g.Input("close"),"empty rank");
        for(int i=0;i<3;i++)g.Enemies[i]=new SliceGame.Foe(410+80*i,0){Health=1};
        Check(g.Input("fire")&&g.Level==2&&g.Points==1&&g.LevelXP==0&&g.XPNeeded==160,"rank threshold");
        Check(!g.Input("vitality")&&g.Input("stats")&&g.StatsOpen,"rank menu only");
        float before=g.Life,x=g.WorldX;
        g.Tick(.2f,1);
        Check(x==g.WorldX&&!g.Input("jump")&&!g.Input("fire"),"stats freeze");
        Check(g.Input("vitality")&&g.MaxLife==110&&g.Life==before&&g.Points==0&&!g.Input("speed"),"vitality increases maximum without healing");
        Check(g.Input("close")&&g.Input("retry")&&g.Level==1&&g.MaxLife==100&&g.LevelXP==0,"rank rollback");

        string Signed(string record){
            uint sum=2166136261;
            foreach(char ch in record)sum=unchecked((sum^ch)*16777619u);
            return record+"|"+sum.ToString("X8");
        }
        string baseFields=string.Join("|",g.Checkpoint().Split('|').Skip(1).Take(12));
        var v2=new SliceGame(data);
        Check(v2.RestoreCheckpoint(Signed("2|"+baseFields))&&v2.Level==1&&v2.Points==0,"v2 save");
        var leveled=new SliceGame(data);
        string high="3|"+baseFields+"|180|1|0|0";
        Check(leveled.RestoreCheckpoint(Signed(high))&&leveled.Level==5&&leveled.Points==3&&
            leveled.MaxLife==110&&leveled.Checkpoint().StartsWith("7|"),"v3 rank save");
        var migrated=new SliceGame(data);
        Check(migrated.RestoreCheckpoint(leveled.Checkpoint())&&migrated.Level==leveled.Level&&migrated.Points==leveled.Points,"v7 migrated rank round trip");
        Check(leveled.Input("stats")&&leveled.Input("defense")&&leveled.Input("speed")&&leveled.Defense==1&&
            leveled.RunSpeed>370&&leveled.Points==1&&leveled.Input("close"),"defense and speed");
        foreach(string bad in new[]{"|30|1|1|0","|90|4|0|0","|31|0|0|0","|670|0|0|0","|0|0"})
            Check(!new SliceGame(data).RestoreCheckpoint(Signed("3|"+baseFields+bad)),"invalid ranks "+bad);

        string body="1|"+string.Join("|",g.Checkpoint().Split('|').Skip(1).Take(11));
        uint hash=2166136261;
        foreach(char ch in body)hash=unchecked((hash^ch)*16777619u);
        string payload=Convert.ToBase64String(Encoding.UTF8.GetBytes(body+"|"+hash.ToString("X8")));
        var old=new GameSession(data,"G1|70|0|"+payload);
        old.Advance(.02f,0,"continue",null,0,0,false);
        Check(old.Game.Id=="04.01"&&old.Game.OnRoad&&old.Game.Upgrades==0&&old.Difficulty==1,"legacy save");
        Check(old.Music=="g1_metal_run1"&&old.Archive==null,"station music before call");
        old.Advance(.24f,0,null,null,0,0,false);
        Check(old.Archive=="g1_archive_comrades","station call");
        var spoken=new System.Collections.Generic.List<StageMark>{
            new StageMark{spokenText="Ну и вонь."}
        };
        Check(old.VoiceFor(spoken)=="g1_line_10"&&old.VoiceFor(new())=="g1_archive_comrades",
            "authored line takes priority over an archival cue");
        Check(GameSession.MixAudio(null,null,null,false,false,false,null)==null,"silent frame");
        Check(GameSession.MixAudio("g1_turn","g1_turn","g1_water,g1_coin",true,true,false,null)
            =="g1_turn,g1_water,g1_coin","duplicate pickup cues");
        Check(GameSession.MixAudio("g1_coda",null,"g1_run,g1_fx_pulse,g1_foe_hit",true,false,true,"g1_fx_train")
            =="g1_coda,g1_fx_pulse,g1_water,g1_fx_bell","danger and progression before incidental effects");
        Check(old.ScoreGain==.56f&&old.EffectGain("g1_coin",true)<old.EffectGain("g1_coin",false), "speech mix");
        foreach(var cue in new[]{"g1_caution","g1_turn"}){
            float drum=old.EffectGain(cue,true);
            Check(old.EffectGain(cue,false)==1&&drum>=.5f&&drum<.7f&&drum>old.EffectGain("g1_fx_roll0",true),
                "defense signal remains above automatic fire during speech");
        }
        Check(old.EffectGain("g1_player_hit",true)==1&&old.EffectGain("g1_boss_oil",true)==1,"urgent effects");
        old.Pause();
        Check(old.Archive=="g1_archive_comrades"&&old.AudioPaused&&old.Music==null,"hold voice in pause");
        old.Advance(.01f,0,"resume",null,0,0,false);
        Check(!old.AudioPaused&&old.Music=="g1_metal_run1","music on resume");
        var pad=new GameSession(data);
        void Pad(int mask=0,float lx=0,float rx=0)=>pad.Frame(.025f,0,null,null,0,0,false,mask,lx,0,rx,0);
        void Tap(int button){Pad(1<<button);Pad();}
        Pad(1<<13);Pad(1<<13);Pad();
        Check(pad.Selection=="chapters","D-pad repeat guard");
        Tap(0);Tap(13);Tap(13);Tap(13);Tap(0);
        Check(pad.Game.Chapter==4&&pad.Music=="g1_music4","pad chapter select");
        Tap(0);Tap(0);
        Check(pad.Game.OnRoad&&pad.Game.Enemies.Any(e=>e.Strain==SliceGame.FoeStrain.Guarded),"station strain");
        Pad(1,.15f);
        Check(pad.Game.Height>0&&pad.Game.WorldX==220,"jump and stick dead zone");
        Pad(128,1,1);Check(pad.Game.WorldX>220&&pad.Game.Flash&&pad.Game.Tracking,"aim and move");
        Tap(9);Check(pad.Screen=="pause"&&pad.Music==null,"pad pause");
        Tap(1);Tap(10);Check(pad.Game.StoreOpen,"open shop");
        Tap(1);Check(!pad.Game.PanelOpen,"close shop");
        for(int i=0;i<3;i++)pad.Game.Enemies[i]=new SliceGame.Foe(550+50*i,0){Health=1};
        for(int i=0;i<25;i++)Pad();
        Pad(128);
        Check(pad.Victories==3&&pad.BestChain==3&&pad.Achievements==3,"profile achievements");
        var profile=new GameSession(data,pad.TakeSave());
        Check(profile.Record==pad.Record&&profile.Saved,"saved profile");
        profile.Advance(0,0,null,"records",0,0,false);
        Check(profile.Screen=="records"&&profile.Draw().Any(m=>m.text=="Тройной удар"),"records visible");
        profile.Advance(0,0,"close",null,0,0,false);
        profile.Advance(0,0,"chapter5",null,0,0,false);
        Check(profile.Screen=="confirm","roof confirmation");
        profile.Advance(0,0,"fresh",null,0,0,false);
        Check(profile.Game.Id=="05.01"&&profile.Achievements==3,"chapter V keeps profile");
        profile.Advance(.05f,0,"next",null,0,0,false);
        for(int i=0;i<180&&profile.Game.Id=="05.01";i++)profile.Advance(.05f,1,null,null,0,0,false);
        profile.Advance(.05f,0,"next",null,0,0,false);
        var roofSave=new GameSession(data,profile.TakeSave());
        roofSave.Advance(.01f,0,"continue",null,0,0,false);
        var roof=roofSave.Game;
        Check(roof.Id=="05.02"&&roof.CanBounce&&roofSave.Music=="g1_metal_run2","resume roof");
        int roofCash=roof.Coins;
        for(int i=0;i<800&&!roof.Lost;i++)roofSave.Advance(.05f,1,null,null,0,0,false);
        Check(roof.Lost&&roofSave.Deaths>0,"roof defeat");
        Check(roof.Input("retry")&&roof.WorldX==SliceGame.RoofSchool&&roof.CanBounce&&
            roof.Coins==roofCash&&roof.Attempt==2&&roof.Input("turbo"),"roof retry");
        Console.WriteLine("Pad, music, achievements, arcade, pickups, shop, difficulty and G1 save OK");
    }
}
#endif
