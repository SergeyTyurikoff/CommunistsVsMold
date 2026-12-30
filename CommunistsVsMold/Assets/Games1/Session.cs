using System;
using System.Collections.Generic;
using System.Text;

namespace Kommunisty.Games1
{
    // One session per player. Hosts only persist opaque snapshots and route input.
    public sealed partial class GameSession
    {
        readonly CampaignData data;
        Soundscape sounds = new Soundscape();
        string checkpoint, pending, lastCue, back;
        public string Screen {get; private set;} = "home";
        public SliceGame Game {get; private set;}
        public bool Saved => !string.IsNullOrEmpty(checkpoint);
        internal bool AtEnding => Game.Id=="12.08"&&Game.Flow.Done;
        public int Difficulty {get;private set;}=1;
        internal string DifficultyName=>Difficulty==0?"Лёгкая":Difficulty==1?"Обычная":"Тяжёлая";
        public int Volume {get; private set;} = 60;
        const int DefaultChannelVolume=100;
        public int MusicVolume {get; private set;} = DefaultChannelVolume;
        public int VoiceVolume {get; private set;} = DefaultChannelVolume;
        public int EffectsVolume {get; private set;} = DefaultChannelVolume;
        internal bool LightEffects;
        public bool Camera {get; private set;} = true;
        public string Audio {get; private set;}
        public bool CanAim => Screen==null && !Game.PanelOpen && !Game.Lost && !Game.Flow.Done &&
            (Game.OnRoad||Game.Arena||Game.Id=="03.04"||Game.Id=="02.09");
        public string TakeSave(){var result=pending;pending=null;return result;}
        public GameSession(CampaignData campaign,string saved=null){
            data=campaign;
            Game=new SliceGame(data);
            if(string.IsNullOrEmpty(saved)||saved.Length>65536)return;
            RestoreProfile(saved);
        }
        // The joke ending is not a permanent replacement for the choice checkpoint.
        internal bool SleepEnding=>Game.Id=="01.04"&&Game.Flow.Done;
        internal string ManualSaveNotice {get;private set;}
        bool Save(){
            if(InMatch||InPractice||SleepEnding)return false;
            var value=Game.Checkpoint();
            if(string.IsNullOrEmpty(value))return false;
            checkpoint=value;SavedScene=Game.Id;Store();return true;
        }
        void SaveFromPause(){
            var value=Game.Lost?null:Game.Checkpoint();
            // Refuse to replace a durable slot unless the candidate restores into a fresh isolated session.
            var valid=!string.IsNullOrEmpty(value)&&new SliceGame(data).RestoreCheckpoint(value);
            ManualSaveNotice=!valid||!Save()?"Сохранение недоступно · прежняя точка сохранена":
                "Контрольная точка подготовлена · "+SavedScene;
            focus="save";
        }
        SliceGame CreateGame(string action){
            var next=new SliceGame(data){Difficulty=Difficulty};
            int chapter=Array.IndexOf(Chapters,action)+1;
            if(action=="continue"){
                if(!Saved||!next.RestoreCheckpoint(checkpoint))return null;
            }else if(action=="plus"){
                var end=new SliceGame(data);
                if(!Finished||!end.RestoreCheckpoint(checkpoint)||!end.Flow.Done)return null;
                next.Inherit(end);
            }else if(chapter>=2)next.Input(action);
            if(chapter>=5&&next.Id!=chapter.ToString("00",System.Globalization.CultureInfo.InvariantCulture)+".01")return null;
            if(next.Id=="01.01")next.EnterFromMenu();
            return next;
        }
        void Begin(string action){
            var next=CreateGame(action);
            if(next==null)return;
            skipping=false;
            Game=next;Game.Difficulty=Difficulty;CutLeft=0;playingSeconds=0;
            Screen=null;requested=null;lastCue=null;EndingSeconds=0;sounds=new Soundscape();
            next.EnterDialogue();
            sounds.Sample(next);
            if(action=="plus")Achievements|=512;
            if(action!="continue")Save();
        }
        // A menu owns input until it closes. Game controls beneath the pause card are inert.
        static readonly string[] Home={"new","continue","chapters","settings","records","slots","bill","squareDuo"};
        static readonly string[] Completed={"new","continue","chapters","settings","records","slots","bill","squareDuo","plus"};
        static readonly string[] RecordsPage={"close"};
        static readonly string[] Paused={"resume","settings","chapters","journal","save","home","close"};
        const int ChapterRows=4;
        static readonly string[] Chapters={
            "chapter1","chapter2","chapter3","chapter4","chapter5","chapter6","chapter7","chapter8",
            "chapter9","chapter10","chapter11","chapter12","mode","close"
        };
        static readonly string[] Settings={"quieter","louder","audio","camera","difficulty","keys","effectsLite","close"};
        internal static readonly string[] AudioChoices={
            "musicQuieter","musicLouder","voiceQuieter","voiceLouder","effectsQuieter","effectsLouder","close"
        };
        static readonly string[] Confirm={"fresh","close"};
        string focus,requested;
        internal string Selection => focus ?? (Saved?"continue":"new");
        internal bool ChangingChapter => requested!=null;
        internal string SavedScene {get;private set;}
        string[] Choices => Screen switch{
            "chapterPause"=>RunPause,"chapterResult"=>RunResults,
            "bill"=>BillOptions,"ready"=>Series?SeriesReady:ReadyOptions,"matchPause"=>MatchPause,
            "score"=>Series&&RoundWon&&Bout<5?SeriesScores:Scores,
            "slots"=>SlotKeys,"journal"=>Pages,"keys"=>KeyChoices,"epilogue"=>EndKeys,"audio"=>AudioChoices,
            "home"=>Finished?Completed:Home,"records"=>RecordsPage,"pause"=>Paused,"chapters"=>Chapters,"settings"=>Settings,_=>Confirm
        };
        void Show(string name,string selected=null){
            skipping=false;
            Screen=name;
            focus=selected??(name switch{
                "records"=>"close","pause"=>"resume","chapters"=>"chapter1","settings"=>"quieter","confirm"=>"close",_=>null
            });
        }
        public void Pause(){
            ManualSaveNotice=null;
            if(Screen==null&&!AtEnding)Show(InMatch?"matchPause":InPractice?"chapterPause":"pause","resume");
            Audio=null;
        }
        void Navigate(string direction){
            var choices=Choices;
            int index=Array.IndexOf(choices,Selection);
            bool horizontal=direction=="left"||direction=="right";
            if(Screen=="home"){
                // Match the printed rows: slots / rematch, play, chapters / settings, records.
                if(horizontal){
                    index=index switch{0=>Saved?1:3,1=>0,2=>3,3=>2,5=>6,6=>5,7=>Finished?8:7,8=>7,_=>index};
                }else if(direction=="up"){
                    index=index switch{0=>5,1=>6,2=>0,3=>Saved?1:6,4=>2,7 or 8=>4,6=>Finished?8:7,_=>7};
                }else{
                    index=index switch{0=>2,1=>3,2 or 3=>4,4=>7,5=>0,6=>Saved?1:3,8=>6,_=>5};
                }
            }else if(Screen=="chapters"&&horizontal){
                int target=index+(direction=="right"?ChapterRows:-ChapterRows);
                if(index>=12)index=index==12?13:12;
                else if(index>=0&&target>=0&&target<12)index=target;
                else return;
            }else if(Screen=="settings"&&index<3){
                if(horizontal){
                    string masterKey=direction=="left"?"quieter":"louder";
                    if(index==2)SetFocus(masterKey);
                    else Menu(masterKey);
                    return;
                }
                if(direction=="up")index=choices.Length-1;
                else index=index==2?3:2;
            }else if(Screen=="audio"){
                int row=index/2;
                if(horizontal){
                    if(index<choices.Length-1)Menu(choices[row*2+(direction=="right"?1:0)]);
                    return;
                }
                int rows=(choices.Length+1)/2;
                int target=(row+(direction=="up"?-1:1)+rows)%rows;
                index=target*2+(target==rows-1?0:index%2);
            }else{
                int step=direction=="left"||direction=="up"?-1:1;
                index=(index+step+choices.Length)%choices.Length;
            }
            SetFocus(choices[index]);
        }
        void Menu(string k){
            if(string.IsNullOrEmpty(k))return;
            if(Binding){TakeBinding(k);return;}
            if(k=="up"||k=="down"||k=="left"||k=="right"){Navigate(k);return;}
            if(k=="next")k=Selection;
            if(InPractice&&Screen!="journal"){RunMenu(k);return;}
            if(Screen=="audio"){AudioMenu(k);return;}
            if(BoutMenu(k)||ExtraMenu(k))return;
            if(Screen=="chapters"&&k=="mode"){PracticeMode=!PracticeMode;focus="mode";return;}
            if(k=="close"){
                if(Screen=="confirm"){
                    if(ChangingChapter){PracticeMode=Saved;Show("chapters",requested);}
                    else Show("home");
                    requested=null;
                }else if(Screen=="pause")Show(null);
                else if(Screen!="home")Show(back,Screen);
                return;
            }
            int chapterIndex=Array.IndexOf(Chapters,k);
            if(Screen=="chapters"&&chapterIndex>=0&&chapterIndex<12){
                RoutePage=chapterIndex+1;
                if(PracticeMode){StartRun();return;}
            }
            if(chapterIndex>=12)return;
            if(chapterIndex>=2){
                if(Screen=="home"){OpenRoute();RoutePage=chapterIndex+1;}
                else if(Screen!="chapters")return;
            }else if(Array.IndexOf(Choices,k)<0)return;
            if(k=="new"||chapterIndex>=0){
                if(!Saved){Begin(k);return;}
                requested=k=="new"?null:k;
                Show("confirm");return;
            }
            switch(k){
                case "resume":Show(null);break;
                case "home":Show("home");break;
                case "squareDuo":SharedRace=new SharedRaceWorld(true);break;
                case "save":if(Screen=="pause")SaveFromPause();break;
                case "chapters":OpenRoute();break;
                case "settings":case "records":back=Screen;Show(k);break;
                case "audio":Show("audio",AudioChoices[0]);break;
                case "quieter":case "louder":
                    focus=k;
                    Volume=AdjustVolume(Volume,k=="louder");Store();break;
                case "difficulty":
                    focus=k;Difficulty=(Difficulty+1)%3;Game.Difficulty=Difficulty;Store();break;
                case "effectsLite":focus=k;LightEffects=!LightEffects;break;
                case "camera":focus=k;Camera=!Camera;Store();break;
                case "fresh":Begin(requested??"new");break;
                case "continue":Begin(k);break;
            }
        }
        static int AdjustVolume(int volume,bool up)=>Math.Max(0,Math.Min(100,volume+(up?10:-10)));
        void AudioMenu(string action){
            if(action=="close"){Show("settings","audio");return;}
            int index=Array.IndexOf(AudioChoices,action);
            if(index<0)return;
            focus=action;
            bool up=index%2==1;
            switch(index/2){
                case 0:MusicVolume=AdjustVolume(MusicVolume,up);break;
                case 1:VoiceVolume=AdjustVolume(VoiceVolume,up);break;
                case 2:EffectsVolume=AdjustVolume(EffectsVolume,up);break;
            }
            Store();
        }
        void Hover(float x,float y){
            foreach(var m in Draw())
                if(m.action!=null&&x>=m.x&&x<m.x+m.w&&y>=m.y&&y<m.y+m.h){
                    SetFocus(m.action);
                    return;
                }
        }
        double playingSeconds;
        internal string PlayingTime=>ClockText(Math.Max(1,(int)Math.Min(int.MaxValue,playingSeconds*1000)));
        bool skipping;
        internal float EndingSeconds { get; private set; }
        internal float CutLeft {get;private set;}
        internal const float CutDuration=.48f;
        internal float InkTime { get; private set; }
        public void Advance(float dt,int axis,string key,string click,float x,float y,bool pointer,bool repeat=false,bool ram=false){
            Audio=null;
            if(SharedRace!=null)return;
            if(Screen!=null){
                if(Screen=="home"&&Camera&&dt>0&&dt<1)InkTime=(InkTime+dt)%12;
                if(!Binding&&pointer&&click==null&&key==null)Hover(x,y);
                Menu(click??key);return;
            }
            var g=Game;
            if(InPractice){
                if(g.Flow.Done){
                    if(key=="next"||key=="restart"||key=="close"||key=="pause"||click=="restart"||click=="pause")
                        FinishRun();
                    return;
                }
                if(IsJump(key))key=null;
                if(IsJump(click))click=null;
            }
            // The chapter-I joke returns to the actual home menu; a practice run still shows its report.
            if(SleepEnding&&!InPractice&&(key=="next"||key=="restart"||key=="close"||key=="home"||click=="home"||click=="restart")){
                Show("home");return;
            }
            if(InMatch&&g.WonBout&&g.Closing>0&&!g.Lost){
                g.RollPrint(dt);
                if(g.Closing<=0)MatchStep(0);
                return;
            }
            if(InMatch&&(key=="retry"||click=="retry")){RestartBout();return;}
            if(AtEnding){
                if(dt>0&&dt<1)EndingSeconds+=dt;
                if(key=="journal"||key=="pause"||key=="close"||
                    EndingSeconds>=3.5f&&(key=="next"||key=="restart"||click=="endReport"))
                    Show("epilogue","home");
                return;
            }
            if((key=="journal"||click=="journal"||key=="orders"||click=="orders")&&!InMatch&&!g.PanelOpen&&!g.Lost&&!g.Flow.Done&&!g.TwinScene){OpenBook(key=="orders"||click=="orders");return;}
            if(key=="pause"||click=="pause"||key=="close"&&!g.PanelOpen){Pause();return;}
            // Use the ordinary beat transition so grants, choices and saves still run.
            if(!InMatch&&g.CanSkip&&(key=="skip"||click=="skip"))skipping=true;
            if(skipping){key="next";click=null;}
            float before=g.Time;
            int beat=g.Beat;
            int level=g.Level, previous=g.Defeated,orderBefore=g.OrderMask;
            int counters=g.CounterHits;
            bool dead=g.Lost,arena=g.Arena;
            var id=g.Id;bool road=g.OnRoad, done=g.Flow.Done, panel=g.PanelOpen,secret=g.Flow.FoundSecret,tea=g.TeaTaken;
            bool track=CanAim&&pointer&&(!g.Mushroom||g.ArmedMold)&&x>=0&&x<1280&&y>=76&&y<622;
            g.Point(track,x,y);
            bool used=!string.IsNullOrEmpty(key)&&g.Input(key);
            if(id==g.Id&&!panel&&!g.PanelOpen){
                if(ram&&g.Mounted&&key!="retry"&&click!="retry")g.Input("fire");
                if(click=="aim"&&track)g.AimFire(x,y);
                else if(click=="fire"||click=="weapon")g.Input(click);
                else if(!used&&click!=null&&click!="aim")g.Input(click);
            }else if(panel&&g.PanelOpen&&!used&&click!=null)g.Input(click);
            if(!InMatch&&!InPractice&&!panel&&!g.PanelOpen&&!dead&&!done&&dt>0&&dt<1)
                playingSeconds+=dt;
            if(done&&!g.Flow.Done)playingSeconds=0;
            // Slow the whole simulation, including its response windows. Menu input stays real-time.
            bool held=repeat&&road==g.OnRoad&&id==g.Id&&!panel&&(click=="aim"&&track||click=="weapon"||!g.Mounted&&(click=="fire"||key=="fire"));
            g.Tick(Drill?dt*.75f:dt,axis,held,click=="aim"&&track);
            if(!InMatch&&id!=g.Id)g.EnterDialogue();
            if(skipping&&(!g.CanSkip||SliceGame.ChapterOf(id)!=g.Chapter))skipping=false;
            if(!InMatch&&!panel&&!g.PanelOpen){
                if(dt>0&&dt<1)CutLeft=Math.Max(0,CutLeft-dt);
                bool boundary=(road||arena)!=(g.OnRoad||g.Arena)||SliceGame.ChapterOf(id)!=g.Chapter;
                if(g.Talking||skipping)CutLeft=0;
                else if(boundary&&g.Closing==0&&!g.TwinScene&&!g.Flow.Done&&!g.Lost&&Camera)
                    CutLeft=CutDuration;
            }
            if(InMatch){MatchStep(panel||g.PanelOpen?0:dt);if(Screen!=null)return;}
            else if(InPractice){
                RunStep(dt,previous,dead,panel);
                if(Screen!=null)return;
            }
            else Tally(previous,dead,arena);
            g.MovingBackwards=axis*g.Facing<0;
            if(g.Id!=id||road!=g.OnRoad||done!=g.Flow.Done||secret!=g.Flow.FoundSecret||tea!=g.TeaTaken)Save();
            string cue=g.SoundCue;
            string sampled=sounds.Sample(g);
            bool tookTea=!tea&&g.TeaTaken;
            bool progressed=!InMatch&&g.OrderMask!=orderBefore;
            string signal=g.TakeStinger();
            string foley=null;
            if(!g.Lost && !g.PanelOpen && !g.Flow.Done && !panel && !dead && g.Id==id && beat==g.Beat && road==g.OnRoad && g.Time>before)
                foley=StageSound(g,before);
            if(g.CounterHits>counters&&id=="11.06")foley="g1_fx_effort";
            if(!g.Flow.Campaign.Blackout)
                Audio=MixAudio(signal,cue!=lastCue?cue:null,sampled,tookTea,progressed,g.Level>level,foley);
            SyncArchive();
            lastCue=cue;
        }
        internal static string MixAudio(string signal,string cue,string sampled,bool tookTea,bool progressed,bool levelUp,string foley){
            if(signal==null&&cue==null&&sampled==null&&!tookTea&&!progressed&&!levelUp&&foley==null)return null;

            const int limit=4;
            var mix=new List<string>(limit);
            void Add(string sound){
                if(mix.Count<limit&&!string.IsNullOrEmpty(sound)&&!mix.Contains(sound))
                    mix.Add(sound);
            }
            void AddCues(string[] cues,bool urgentOnly){
                if(cues==null)return;
                foreach(string sound in cues)
                    if(!urgentOnly||UrgentCue(sound))Add(sound);
            }

            var sceneCues=cue?.Split(',');
            var sampledCues=sampled?.Split(',');
            Add(signal);
            AddCues(sceneCues,true);
            AddCues(sampledCues,true);
            AddCues(sceneCues,false);
            if(tookTea)Add("g1_water");
            if(levelUp)Add("g1_fx_bell");
            if(tookTea||progressed)Add("g1_coin");
            AddCues(sampledCues,false);
            Add(foley);
            return mix.Count==0?null:string.Join(",",mix);
        }
        static bool UrgentCue(string cue)=>cue switch{
            "g1_fx_pulse" or "g1_caution" or "g1_turn" or "g1_fx_hiss" or "g1_fx_howl" or "g1_fx_snarl" or
            "g1_boss_growl" or "g1_boss_oil" or "g1_player_hit" or "g1_player_down" or "g1_boss_victory"=>true,
            _=>false
        };
        static string StageSound(SliceGame g,float before){
            bool Cross(float at)=>before<at&&g.Time>=at;
            if(g.OnRoad){
                if(g.Chapter==5 && (Cross(.32f)||(int)((g.Time+2.08f)/2.4f)>(int)((before+2.08f)/2.4f)))return "g1_fx_train";
                return null;
            }
            return g.Id switch{
                "01.02" when g.Beat==0 && (Cross(.14f)||Cross(1.14f))=>"g1_fx_clock",
                "01.06" when g.Beat==0&&Cross(.07f)=>"g1_fx_brakes",
                "01.06" when g.Beat==0&&Cross(2.50f)=>"g1_obrez",
                "01.06" when g.Beat==1&&Cross(.08f)=>"g1_fx_shatter",
                "04.07" when g.Beat==2&&Cross(2.15f)=>"g1_fx_whistle",
                "10.01" when Cross(.28f)=>"g1_fx_laugh",
                "10.09" when Cross(1.48f)=>"g1_fx_relief",
                "10.10" when Cross(1.85f)=>"g1_fx_gasp",
                "01.11" when g.Beat==0&&Cross(.10f)=>"g1_fx_splat",
                "02.04" when Cross(.15f)=>"g1_fx_snore",
                "02.06" or "02.07" when g.Beat==0&&Cross(.16f)=>"g1_fx_paper",
                "04.07" when g.Beat==2&&Cross(1.74f)=>"g1_fx_door",
                "03.11" when Cross(.09f)=>"g1_fx_morph",
                "06.09" when Cross(2.48f)=>"g1_fx_door",
                _=>null
            };
        }
        public List<StageMark> Draw()=>SharedRace!=null?SliceStage.SharedRaceFrame(SharedRace):Hints(SliceStage.SessionView(this));
    }

    public sealed partial class SliceStage
    {
        // The campaign and ranked fights share the drill physics. Only show an
        // imminent danger or the station finisher, never an idle attack prompt.
        void CombatPrompt(GameSession s){
            var g=s.Game;
            if(g.Lost||g.PanelOpen||g.Closing>0||g.Flow.Done||g.TwinScene)return;
            int bout=g.FightShow switch{
                ShowFight.Station=>1, ShowFight.King=>3, ShowFight.Chief=>4,
                ShowFight.Medusa=>5, _=>g.EngineAlive?2:0
            };
            if(bout==0||!g.RivalActive)return;
            var (prompt,key,lead)=Lesson(g,bout);
            bool finish=bout==1&&g.Shield&&(g.Charge>=1||g.Mushroom);
            if(finish&&!g.Mushroom&&!g.CanTransform){
                Box(23,s.InMatch?(s.Series?170:130):130,264,42,Black,"Щит! Прекрати огонь",18,Gold);
                return;
            }
            if(!finish&&(lead<=0||lead>.78f))return;
            float y=s.InMatch?(s.Series?170:130):g.Arena||g.Chapter==11?130:192;
            bool waiting=lead>DefenseWindow(key);
            string hue=finish?Leaf:waiting?Gold:Red;
            bool coach=bout==4&&key==3||finish;
            float w=coach?282:250;
            Box(23,y,w,42,coach&&!waiting?hue:Black);
            Box(26,y+3,48,36,coach&&!waiting?Cream:hue,s.FightKey(key),19,waiting||coach?Black:Cream,literal:true);
            Box(75,y,w-54,42,null,prompt,prompt.Length>17?16:18,Cream,literal:true);
            if(!finish){
                Box(23,y+42,w,5,Black);
                Box(23,y+42,w*Unit(1-lead/.78f),5,hue);
                Box(23+w*(1-DefenseWindow(key)/.78f)-2,y+40,4,9,Cream);
            }
            if(coach){
                string hint=finish?(g.Mushroom?"Врежься в босса на земле":"Затем держи  "+s.FightKey(1)+"  до удара"):
                    waiting?"Подожди до красной метки":"Жми сейчас!";
                Box(23,y+(finish?42:50),w,28,Black,hint,16,Gold,literal:true);
            }
        }

        internal static List<StageMark> SessionView(GameSession s){
            s.Game.LightEffects=s.LightEffects;
            if(s.AtEnding&&s.Screen==null){
                var title=Compose(s.Game,s.Camera);
                if(s.EndingSeconds<3.5f)return title;
                var end=new SliceStage();
                end.marks.AddRange(title);
                end.Box(464,574,352,54,Black,"Итоги прохождения",23,Gold,"endReport");
                return end.marks;
            }
            var page=new SliceStage();
            if(s.Screen=="chapters"){page.RoutePrint(s);return page.marks;}
            if(s.Screen=="chapterPause"||s.Screen=="chapterResult"){page.RunPrint(s);return page.marks;}
            if(s.Screen=="bill"||s.InMatch&&s.Screen!=null){
                page.BoutOverlay(s);return page.marks;
            }
            if(s.Screen==null||s.Screen=="pause"){
                page.marks.AddRange(Compose(s.Game,s.Camera));
                if(s.Screen==null){
                    if(!s.Game.TwinScene&&!s.Game.PanelOpen&&!s.Game.AtIntro){
                        page.Box(28,85,54,38,Black,"II",19,Gold,"pause");
                        if(!s.InMatch&&s.Game.OnRoad&&!s.Game.Lost){
                            page.Box(28,130,54,38,Black,"M",19,Gold,"journal");
                            if(s.Game.OrderActive)page.OrderBadge(s.Game);
                        }
                    }
                    if(s.InMatch)page.MatchWatch(s);
                    else if(s.Camera&&s.CutLeft>0&&!s.Game.PanelOpen&&!s.Game.TwinScene&&!s.Game.Lost&&!s.Game.Flow.Done)
                        page.PressCut(s.Game.Chapter,1-s.CutLeft/GameSession.CutDuration,s.Game.OnRoad||s.Game.Arena);
                    if(s.InPractice)page.RunOverlay(s);
                    if(!s.Drill)page.CombatPrompt(s);
                    page.PadCursor(s);
                    return page.marks;
                }
                foreach(var mark in page.marks)mark.action=null;
            }else page.Poster();
            if(page.ExtraPage(s))return page.marks;
            if(s.Screen=="home"&&s.Camera)page.PosterSpores(s.InkTime);
            if(s.Screen=="records")page.Records(s);else page.MenuPage(s);
            return page.marks;
        }
        void MenuPage(GameSession s){
            void Tab(float x,float y,float w,string text,string key,string secondLine=null){
                bool main=key!=null&&s.Selection==key;
                string ink=main?Black:key==null?"978D7A":Cream;
                Box(x,y,w,54,"120F0DEC");
                Box(x+2,y+2,w-4,50,main?"F8BE33":"261F1B",secondLine==null?text:"",21,ink,key);
                Box(x+2,y+2,5,50,key==null?"544B42":"D4331B");
                if(secondLine!=null){
                    Box(x+8,y+3,w-16,24,null,text,19,ink);
                    Box(x+8,y+27,w-16,24,null,secondLine,19,ink);
                }
            }
            if(s.Screen=="home"){
                // Keep the bottom of the printed title clear, including on a completed save.
                void Ticket(int x,int y,int width,string label,string key){
                    bool hot=key!=null&&s.Selection==key;
                    Box(x,y,width,43,hot?Gold:"211D19FA",label,20,
                        hot?Black:key==null?"988C76":Ivory,key);
                    Box(x,y,4,43,key==null?"544B42":"D4331B");
                }
                Ticket(30,459,233,"ВДВОЁМ   /   II","squareDuo");
                if(s.Finished)Ticket(271,459,233,"НОВАЯ ИГРА +","plus");
                Ticket(30,509,233,"СОХРАНЕНИЕ  0"+(s.Slot+1)+" / 3","slots");
                Ticket(271,509,233,"РЕВАНШ","bill");
                Ticket(30,559,233,"НОВАЯ ИГРА","new");
                Ticket(271,559,233,s.Saved?"ПРОДОЛЖИТЬ  "+s.SavedScene:"ПРОДОЛЖИТЬ",s.Saved?"continue":null);
                Ticket(30,609,233,"ВЫБОР ГЛАВЫ","chapters");
                Ticket(271,609,233,"НАСТРОЙКИ","settings");
                Ticket(30,659,474,"ДОСТИЖЕНИЯ   /   СТАТИСТИКА","records");
                Box(1060,677,195,27,"211D19EC","БЕТА   /   214",16,Ivory);
                return;
            }
            Box(0,0,1280,720,"100D0AB8");
            float width=586;
            float left=(1280-width)/2;
            Box(left,104,width,512,Gold);
            Box(left+4,108,width-8,504,Black);
            string title=s.Screen switch{"settings"=>"НАСТРОЙКИ","audio"=>"КАНАЛЫ ЗВУКА","confirm"=>s.ChangingChapter?"СМЕНИТЬ ГЛАВУ?":"НАЧАТЬ ЗАНОВО?",_=>"ПАУЗА"};
            Box(left+4,108,width-8,77,Red,title,32);
            void Row(int n,string label,string key)=>Tab(395,213+n*72,490,label,key);
            switch(s.Screen){
                case "confirm":
                    Box(370,238,540,56,null,"Сохранение "+s.SavedScene+" будет заменено.",20);
                    Row(2,s.ChangingChapter?"Перейти к главе":"Начать новую игру","fresh");break;
                case "settings":
                    Tab(395,213,74,"−","quieter");Tab(811,213,74,"+","louder");
                    Tab(471,213,338,"ЗВУК     "+s.Volume+" %","audio","Каналы  ›");
                    Box(395,287,490,7,"4C4032");Box(395,287,4.9f*s.Volume,7,Gold);
                    Tab(395,310,490,"Камера в сценах    /    "+(s.Camera?"ВКЛ":"ВЫКЛ"),"camera");
                    Tab(395,375,490,"Сложность    /    "+s.DifficultyName,"difficulty");
                    Tab(395,440,224,"Клавиши","keys");
                    Tab(624,440,261,s.LightEffects?"Эффекты • лёгкие":"Эффекты • полные","effectsLite");break;
                case "audio":
                    void Channel(int row,string label,int volume){
                        int y=213+row*72;
                        Tab(395,y,74,"−",GameSession.AudioChoices[row*2]);
                        Box(471,y,338,54,null,label+"     "+volume+" %",22);
                        Tab(811,y,74,"+",GameSession.AudioChoices[row*2+1]);
                    }
                    Channel(0,"Музыка",s.MusicVolume);
                    Channel(1,"Голос",s.VoiceVolume);
                    Channel(2,"Эффекты",s.EffectsVolume);
                    Box(395,435,490,42,null,"↑ / ↓   Канал     ← / →   Громкость",18,Gold);
                    break;
                default:
                    Row(0,"Продолжить","resume");Row(1,"Настройки","settings");
                    Tab(395,357,239,"Выбор главы","chapters");Tab(646,357,239,"Журнал","journal");
                    Tab(395,429,239,"Сохранить","save");Tab(646,429,239,"Главное меню","home");break;
            }
            Row(4,"Esc    /    Назад","close");
            if(s.Screen=="pause")Box(380,566,520,34,null,s.ManualSaveNotice??("Время за этот сеанс    "+s.PlayingTime),17,Gold);
        }
    }
}
