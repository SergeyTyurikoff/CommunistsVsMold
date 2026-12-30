using System;
using System.Linq;

namespace Kommunisty.Games1
{
    // One world unit equals one pixel at the original 1280×720 design resolution.
    public sealed partial class SliceGame
    {
        public readonly SliceFlow Flow;
        public string Id => Flow.Campaign.CurrentScene.id;
        internal static int ChapterOf(string id)=>id!=null&&id.Length==5&&id[2]=='.'&&id[0]>='0'&&id[0]<='1'&&id[1]>='0'&&id[1]<='9'?(id[0]-'0')*10+id[1]-'0':-1;
        public int Chapter => ChapterOf(Id);
        public int Beat { get; private set; }
        public float Time { get; private set; }
        public float WorldX { get; private set; }
        internal float PickupPan=>Id=="01.06"&&!OnRoad&&Beat==2?208f*Math.Clamp(Time/1.4f,0f,1f):0f;
        internal float SlideTime=>slide;
        public float CameraX => Arena ? StationEnd-360 : ShawarmaFight ? origin-220 : Math.Max(0,WorldX-360);
        public float X => WorldX-CameraX;
        public float Height { get; private set; }
        public float Life { get; private set; }
        public int Facing { get; private set; }
        internal float Stride { get; private set; }
        public bool Running { get; private set; }
        public bool Sliding => slide>0;
        public bool Flash => flash>0;
        public bool Switching => change>0;
        public bool Lost => Life<=0 || TimedOut;
        public bool TimedOut { get; private set; }
        public bool ContactLoss { get; private set; }
        public int Defeated { get; private set; }
        public bool IbrahimVisible => Id=="02.09" && (Flow.FoundSecret || Time%4<1.6f);
        public bool Training => Id=="02.02";
        public const int Kettle=3750;
        internal int LessonMask=>Flow.LessonMask;
        internal int LessonStep=>Flow.LessonStep;
        internal bool OnDeck=>Height>0&&Grounded;
        internal float LessonPulse {get;private set;}
        internal float CartLanding {get;private set;}
        internal float CartSpeed {get;private set;}
        // Beyond the arena limit the road keeps passing under the wheels.
        internal float CartScroll {get;private set;}
        internal float CartDistance=>WorldX+CartScroll;
        internal float CartTravel=>Math.Max(0,CartDistance-origin);
        float jumpBuffer;
        internal bool SprintHeld;
        internal int TravelDirection;
        bool earlyControlsDismissed;
        // A single optional high line in each hall. No reward farming or mandatory gates.
        internal float HallSealX=>Id switch{"01.05"=>1380,"01.06"=>4040,"01.08"=>6540,_=>0};
        internal bool HallSealTaken{get;private set;}
        internal const int ThirstGrace=12;
        internal bool ThirstDraining=>Flow.Campaign.ThirstActive&&(!Training||Time>ThirstGrace);
        internal bool HallChoice=>OnRoad&&HallSealX>0&&!HallSealTaken&&HallSealX-WorldX is >=-56 and <820;
        internal string FieldLesson {
            get {
                if(!OnRoad||Lost||PanelOpen||!Flow.Campaign.ThirstActive||Chapter!=2)return null;
                if(!Training&&(Id!="02.03"||Time>6&&WaterFlash<=0))return null;
#if UNITY_ANDROID && !UNITY_EDITOR
                const string cup="Коснись «Кипяток»", reload="Коснись «Зарядить»";
#else
                const string cup="Нажми 1", reload="Tab";
#endif
                if(Drinks>0&&Life<MaxLife&&(WaterFlash>0||Life<MaxLife*.66f||Training&&!Reloading))
                    return (ThirstDraining?"Жизнь убывает. ":"Кружка подобрана. ")+cup+" — выпить кипяток";
                if(Reloading)return "Идёт перезарядка. Можно двигаться и прыгать";
                if(CanReload&&(Training||Time<6))return reload+" — зарядить. Пустое оружие зарядится само";
                if(!Training&&Time>4&&WaterFlash<=0)return null;
                if(Drinks>0)return "Кипяток в рюкзаке. "+cup+", когда потеряешь здоровье";
                if(!ThirstDraining)return "Через "+(int)Math.Ceiling(ThirstGrace-Time)+" с жизнь начнёт убывать. Подбери кружку";
                return "Жизнь убывает! Пройди через кружку и выпей кипяток";
            }
        }
        internal bool EarlyInstruction=>Id=="01.05"&&OnRoad&&!earlyControlsDismissed&&!PanelOpen&&!Lost&&WorldX<origin+180;
        internal bool EarlyControls=>Chapter<=2&&!RivalActive&&!Exhibition;
        internal float RunFactor=>SprintHeld?1.52f:1f;
        int DashDirection=>SprintHeld&&TravelDirection!=0?TravelDirection:Facing;
        internal bool ArmedMold=>OnRoad&&(Chapter==12||Mushroom)||Arena&&Mushroom;
        internal bool Mounted=>OnRoad&&Chapter==11;
        internal bool CanUseGear=>Mounted||Chapter!=11&&(!Mushroom||ArmedMold);
        internal bool Automatic=>OnRoad&&CanUseGear&&Flow.Selected=="maxim";
        void Learn(string action){
            if(Training&&Flow.Signal(action))LessonPulse=1;
        }
        public string Supply { get; private set; }="";
        public int Ammo { get; private set; }
        public float Charge { get; private set; }
        public float TurboTime { get; private set; }
        public bool Mushroom => !Lost && (Mutation>0 || (Arena || OnRoad) && TurboTime>0 || Id=="03.12" || (Id=="03.11" && Time>=.38f));
        internal const float RamDuration=2.8f;
        internal bool HasFungus=>Flow.Campaign.Skills.Contains("turbo");
        internal bool CanFungus=>Id=="03.10"||CanRam||CanTransform||CanMutate;
        internal bool SpecialContext=>BounceKnown || (Chapter>=7&&Flow.Selected=="special"&&(Id=="07.03"||Chapter>=8)&&FirstHit);
        internal bool MoldRoad=>OnRoad&&(Id=="03.13"||Chapter==4)&&Flow.Campaign.Skills.Contains("turbo");
        internal bool RoadRam=>MoldRoad&&Mushroom;
        internal string FungusBlock=>Lost?"поражение":PanelOpen?"закрой окно":
            Flying?"в полёте":InVault?"под землёй":StunLeft>0?"оглушение":
            Sliding?"подкат":Dashing?"рывок":Switching?"смена оружия":Mounted?"в пути":
            Rest>0?"ещё "+Math.Ceiling(Rest)+" с":!OnRoad&&!Arena?"после сцены":"недоступен";
        internal bool CanRam=>MoldRoad&&Charge>=1&&!Mushroom&&!Sliding&&!Dashing&&!Switching&&!Lost&&!PanelOpen&&!Flying&&!InVault&&StunLeft<=0;
        internal readonly float[] RushHits=new float[RushPoints.Length];
        float entryCharge;
        public int Scattered { get; private set; }
        public bool OnRoad => goal>0;
        public bool Active => !Lost && !Flow.Done && (OnRoad || Id==SliceFlow.Shawarma || Flow.Pending.Length>0);
        public float Goal => goal;
        public int Length => Chapter>=9?LastEnd:Chapter>=6?LineEnd:Chapter==1 ? HallEnd : Chapter==2 ? SquareRoadEnd : Chapter==3 ? ExhibitionRoadEnd : Chapter==5 ? RoofEnd : StationEnd;
        float goal, origin, checkpointLife;
        float callUntil;
        internal string SoundCue => Chapter>=9?LastSound:Chapter>=6?LineSound:Chapter==5 ? RoofSound : OnRoad ? null :
            Id=="01.06" && Beat==0 && Time>=1.08f ? "InkCrack" :
            Id=="01.06" && Beat==1 ? "InkBoom" :
            ShotLeft>0 && Id=="01.11" ? "InkCrack" : null;
        internal bool CallingGuide => OnRoad && !Lost && Time<callUntil;
        float slide,flash,dash,change,velocity,hitDelay;
        bool trialHit;
        public SliceGame(CampaignData data) { Flow=new SliceFlow(data); ResetStage(); }
        public const int GalleryEnd=2820, BoilerEnd=5400, HallEnd=8440, SquareRoadEnd=14420, ExhibitionRoadEnd=15280;
        public bool AtIntro => Id=="01.01"||Id=="01.02"||Id=="01.03";
        public bool Cinematic => !Active&&!Lost&&!Flow.Done&&!Flow.Campaign.NeedsIntroChoice;
        public float BeatDuration => Id switch {
            "12.05" when Beat==3=>7.92f,
            "12.05" when Beat==4=>7.55f,
            // Chapter I gaps are shorter; retain the measured voice takes plus a short reading margin.
            "01.02" when Beat==0=>1.85f,"01.02" when Beat==1=>1.15f,"01.02" when Beat==2=>1.45f,
            "01.05" when Beat==1=>2.85f,"01.05" when Beat==2=>3.1f,
            "01.07" when Beat==0=>1.85f,"01.07" when Beat==1=>1.45f,
            "01.08" when Beat==1=>1.65f,"01.08"=>3.4f,"01.10" when Beat==0=>2.45f,"01.10"=>3.3f,
            "06.03" or "07.02"=>3.75f,
            "04.07" when Beat==0=>4.1f,
            "12.07" when Beat==1=>1.35f,"12.07" when Beat==0=>4.8f,
            SliceFlow.ShawarmaMeal when Beat==0=>2.16f,
            "11.07"=>3.25f,
            _ when Chapter>=9=>3.6f,
            "06.01" or "06.02" or "07.01" or "08.01"=>3.45f,
            "06.06" when Beat==2=>2f, "06.07"=>1.95f, "07.04"=>3.5f,
            "08.04"=>4.25f,
            "01.01"=>5.6f, "01.06" when Beat==0=>3.2f,"01.06" when Beat==1=>2.3f,"01.06"=>3.1f,
            "01.09"=>3.2f, "01.11" when Beat==0=>1.15f,"01.11"=>5f,
            "02.01" when Beat==0=>4.8f,"02.01" when Beat==3=>4.8f, "02.09"=>6f, "03.11"=>2.6f,
            "04.01" when Beat==0=>3.6f, "04.02"=>3.4f, "04.05"=>3.3f,
            "05.01"=>2.55f,"05.02"=>2.4f,"05.04"=>2.1f,"05.05"=>4.5f,"04.07"=>2.55f,
            "12.07" when Beat==1=>1.35f, _=>2.9f
        };
        public int Beats => Id switch {
            "09.02" or SliceFlow.ShawarmaMeal or "10.12" or "10.14" or "10.15" or "10.16" or "11.06" or "12.07"=>2,
            "11.07"=>3,"12.05"=>7,
            "06.01"=>2,"06.06"=>3,"07.08"=>2,"08.01"=>2,
            "01.02"=>3,"01.05"=>3,"01.06"=>3,"01.07"=>2,"01.08"=>2,
            "01.10"=>2,"01.11"=>2,"02.01"=>4,"02.06"=>2,
            "04.01"=>2,"04.02"=>2,"04.04"=>3,"04.05"=>2,"04.07"=>3,"05.04"=>2, _=>1
        };
        public int Destination => Id switch {
            "01.05"=>GalleryEnd, "01.06"=>BoilerEnd, "01.08"=>HallEnd,
            "02.02"=>Kettle,"02.03"=>9900,"02.08"=>SquareRoadEnd,
            "03.01"=>3200,"03.03"=>5800,"03.04"=>8250,"03.07"=>9900,
            "03.12"=>12500,"03.13"=>ExhibitionRoadEnd,
            "04.01"=>3380,"04.02"=>7360,"04.03"=>StationEnd,"05.01"=>RoofSchool,"05.02"=>RoofPatrol,"05.03"=>RoofEnd,_=>Chapter>=9?LastDestination(Id):LineDestination(Id)
        };

        // Playable exchanges use the same lines as the storyboard. Checkpoints
        // store the road, never a reference to an actor from the previous world.
        internal static (string who,string text,float seconds) RoadLine(string id,int line) => (id,line) switch {
            ("02.08",0)=>("ЛЕНИН","Пора остановить это мазафака.",1.95f),
            ("03.03",0)=>("ЛЕНИН","Ну и вонь.",1.45f),
            ("03.07",0)=>("ЛЕНИН","Самогонка, но это не точно. Ну, за жизнь!",3.05f),
            ("07.06",0)=>("КОНТРОЛЁР","Повторный проезд — повторная оплата.",2.25f),
            ("09.02",0)=>("ЯЩЕРОГОЛОВЫЙ","Русы! Мы ждали вас тысячу лет!",3f),
            ("09.02",1)=>("ЛЕНИН","А покороче? У меня уже двадцать восьмой.",2.8f),
            (SliceFlow.Shawarma,0)=>("БОЛЬШАЯ ШАУРМА","О, красный соус!",2.65f),
            ("10.02",0)=>("ГОПНИК","Деньги есть? А если найду?",2.45f),
            ("10.03",0)=>("ГОПНИК","Гоп-стоп",1.15f),
            ("11.06",0)=>("МЕДУЗА-ГОРГОНА","Ты понимаешь, кем ты стал?",2.6f),
            ("11.06",1)=>("ЛЕНИН","Я теперь гопник?",1.3f),
            ("11.06",2)=>("МЕДУЗА-ГОРГОНА","Да.",.9f),
            _=>default
        };
        int lineIndex;
        internal float LineLeft {get;private set;}
        internal (string who,string text,float seconds) CurrentLine=>RoadLine(Id,lineIndex);
        internal bool Talking=>LineLeft>0&&!Lost;
        internal Foe Talker {get;private set;}
        internal bool Protected(Foe e)=>e!=null&&e==Talker&&Talking;
        internal bool WaitingForLastLine(Foe e)=>Protected(e)&&e.Health==1;
        internal bool CanSkip=>!PanelOpen&&!Exhibition&&!TwinScene&&Cinematic;
        internal void EnterDialogue(){
            if(Exhibition||PanelOpen||Lost||Flow.Done||Destination<=0||RoadLine(Id,0).seconds<=0)return;
            if(!OnRoad){
                if(!Cinematic)return;
                StartRoad();
            }
            LineLeft=CurrentLine.seconds;
            if(Id=="09.02"||ShawarmaFight||Id=="10.02"||Id=="10.03"||Id=="11.06")
                Talker=Enemies.FirstOrDefault(e=>e.Health>0&&!e.Dormant);
        }
        internal void EndDialogue(){
            LineLeft=0;lineIndex=0;Talker=null;
        }
        void NextLine(){
            lineIndex++;
            LineLeft=CurrentLine.seconds;
            if(LineLeft<=0)EndDialogue();
        }

        void Settle(bool keepScore=false)
        {
            WrapAir=WrapBurst=WrapBeat=0;lastCharmWeapon=null;
            EndDialogue();
            ResetTitans();
            magazineRounds.Clear();CancelReload();
            if(!keepScore)ClearStyle();
            ClearShowdown();ResetMoves();ResetShow();ResetTempo();BeginOrder();ResetPulse();ResetStreet();Tracking=MovingBackwards=false;
            CartScroll=CartLanding=CartSpeed=LessonPulse=jumpBuffer=0;
            Stride=callUntil=0; Time=Beat=0; Running=false; Facing=1;
            musicianPassed=false;musicianLineLeft=0;
            Height=slide=flash=dash=change=velocity=hitDelay=0;
            ShotLeft=0;
        }
        // Presentation only. Never serialize or re-apply the departed encounter.
        internal SliceStage HeldWorld;
        void ResetStage()
        {
            HeldWorld=null;Settle();
            lessonScene=null;announced=0;NoticeIndex=-1;
            Blood.Clear();ArmLineLeft=0;
            earlyControlsDismissed=false;
            Attempt=1;
            WorldX=220; Life=84; goal=0; ResetBag();ResetLine();ResetLast();ResetQuarryQuake();
            Enemies=Array.Empty<Foe>(); Water=Array.Empty<int>(); Splatter=WaterFlash=0;
            ContactLoss=TimedOut=trialHit=false;
            Defeated=Scattered=Ammo=0;
            Charge=TurboTime=0; Supply=""; ResetArena();ResetRoof();
            ResetSpoils();ResetCrates();ResetAmbush();
        }
        void StartRoad()
        {
            HeldWorld=null;Settle();
            Attempt=1;
            if(Id==SliceFlow.Shawarma){
                WorldX=LastStart(Id);
                if(string.IsNullOrEmpty(Flow.Selected))Flow.RestoreSelection("obrez");
            }
            goal=Destination; origin=WorldX; HallSealTaken=false;
            entryCharge=Charge;
            TurboTime=0;
            if(MoldRoad)Scattered=0;
            Array.Clear(RushHits,0,RushHits.Length);
            if(Duel){
                Life=DuelHealth;
                ResetQuarryQuake();
            }
            checkpointLife=Life;
            // A full campaign rolls once at the kettle. Its first combat save fixes every later hand.
            if(Id=="02.03"&&run.seed==0)run.seed=new Random().Next(1,65536);
            SaveBag();
            ResetPlatforms();
            PrepareEncounters();
            if(Chapter==5)ResetRoof();
            if(Chapter>=6){BeginLine();AppendLineExtensionEncounters();}
            if(Chapter>=9)BeginLast();
            PrepareTactics();
            ResetSpoils();ResetCrates();ResetAmbush();PrepareCrowd();SpaceRoadWater();ResetBreakables();PrepareFixtures();
            AddFinalStretch();
            PrepareFoeLevels();PrepareWings();
            if(Id=="03.12"){Scattered=0; TurboTime=6; Charge=0;PrepareRush();}
        }
        void Arrive()
        {
            bool shawarma=ShawarmaFight;
            if(shawarma&&!ShawarmaWon)return;
            float battleTime=ShawarmaBattleTime;
            if(!Training)HeldWorld=SliceStage.Hold(this);
            TurboTime=0;
            if(Id=="02.08"&&squareRoute==0)squareRoute=1;
            FileReport();
            if(Duel)Life=Math.Max(1,Life*CampaignMaxLife/DuelHealth);
            goal=0;
            if(Chapter>=6)ResetLine();
            if(Chapter>=9)ResetLast();
            Settle();
            switch(Id)
            {
                case "02.02":
                    Flow.FinishTraining();
                    StartRoad();
                    return;
                case "02.03":Flow.Signal("clear");break;
                case "03.04":Flow.Signal("target");break;
                case "03.12":Flow.Signal("cross");TurboTime=0;Charge=1;break;
                case SliceFlow.Shawarma:
                    Flow.FinishShawarma();
                    ShawarmaBattleTime=battleTime;
                    break;
                default:Flow.Next();break;
            }
            if(Id=="03.08"){Life=MaxLife;GrantMoonshine();}
            if(Id==SliceFlow.Shawarma)StartRoad();
        }
        internal int Attempt {get;private set;}=1;
        bool Retry()
        {
            if(!OnRoad&&!Arena)return false;
            if(Arena){Attempt++;BeginBattle(true);return true;}
            int nextAttempt=Attempt+1;
            // Keep the checkpoint intact. Only a failed, depleted late run gets an extra pickup.
            bool relief=Lost&&nextAttempt>=3&&Id=="09.03"&&checkpointLife<=MaxLife*.25f;
            if(MoldRoad||HasStationPit)Charge=entryCharge;
            WorldX=origin;RestoreBag();
            if(Chapter>=6)Flow.RestoreSelection(lineSelection);
            Life=checkpointLife;
            ContactLoss=TimedOut=false;
            if(Training)Flow.RetryTraining();
            StartRoad();Attempt=nextAttempt;
            if(relief&&Drinks==0&&Medkits==0&&CanAddWater){
                var cups=new int[Water.Length+1];
                cups[0]=(int)origin+140;
                Array.Copy(Water,0,cups,1,Water.Length);
                Water=cups;
            }
            return true;
        }

        public bool Input(string key)
        {
            if(key=="closeControls"&&EarlyInstruction){earlyControlsDismissed=true;return true;}
            if(EarlyControls&&key=="secret"&&StoreOpen)return BagInput("store");
            if(Exhibition&&(key=="restart"||key=="retry"||key=="next"))return false;
            if(StreetOpen)return StreetInput(key);
            if(!PanelOpen&&OnRoad&&!Lost&&!Flow.Done){
                if(Flying&&key!="retry"&&key!="restart")return false;
                if(key=="secret"&&AtHatch){EnterVault(Height<0);return true;}
                if(key=="secret"&&AtPump){SwitchTunnel();return true;}
                if(!InVault&&StreetInput(key))return true;
                if(InVault&&key=="pounce")return false;
            }
            if(DraftInput(key))return true;
            if(DraftOpen&&key!="close"&&key!="stats")return false;
            // Keep the old V binding and stored command IDs for existing profiles.
            bool fungusKey=key=="mutation";
            if(fungusKey)key="turbo";
            if(key!=null&&key.StartsWith("quick:",StringComparison.Ordinal))return QuickEquip(key.Substring(6));
            if(PolicyInput(key)||MarketInput(key))return true;
            if(Id!="03.05"&&(key=="one"||key=="two"))key=NumberAction(key=="one"?1:2);
            if(key=="secret"&&WhiteMarch&&!PanelOpen){
                if(!QuickFog())return false;
                CancelReload();burst=0;return true;
            }
            if(CellarOpen)return TeaInput(key);
            if(key=="secret"){
                if(TeaInput(key))return true;
                return !PanelOpen&&StoreAvailable&&BagInput("store");
            }
            if(BagInput(key))return true;
            if(PanelOpen)return false;
            if(key=="chapter2"&&AtIntro){Flow.StartSquare();ResetStage();return true;}
            if(key=="restart"){
                // Restart uses this instance, unlike New Game from the menu.
                Flow.Restart();ImportWeaponUsage(null);squareRoute=0;
                Pack.SetPair(-1,-1);ResetStage();return true;
            }
            if(AtIntro&&(key=="chapter6"||key=="chapter7"||key=="chapter8")){
                Flow.StartLine(key[7]-'0');ResetStage();return true;
            }
            if(AtIntro&&(key=="chapter9"||key=="chapter10"||key=="chapter11"||key=="chapter12")){
                Flow.StartLast(int.Parse(key.Substring(7),System.Globalization.CultureInfo.InvariantCulture));ResetStage();return true;
            }
            if(key=="chapter5"&&AtIntro){Flow.StartRoof();ResetStage();return true;}
            if(key=="chapter4"&&AtIntro){Flow.StartStation();ResetStage();Charge=1;return true;}
            if(key=="chapter3"&&AtIntro){Flow.StartExhibition();ResetStage();return true;}
            if(key=="retry")return Retry();
            if(Flow.Done||Lost||StunLeft>0)return false;
            if(Id==SliceFlow.Shawarma&&!OnRoad)StartRoad();
            if(ShawarmaWon)return false;
            if(Flow.Campaign.NeedsIntroChoice){
                if(key!="sleep"&&key!="wake")return false;
                Settle();return Flow.Choose(key=="wake");
            }
            if(Id=="03.05"){
                if(key!="one"&&key!="two"&&key!="drink"&&key!="ammo"&&key!="takeAll")return false;
                if(!Flow.Signal("supply"))return false;
                // Both supplies fit independently. Keep the existing ammo checkpoint tag.
                Ammo=6; Supply="ammo";
                if(CanAddWater)drinks++;
                Settle();
                return true;
            }
            if(Id=="03.10"){
                if(key!="turbo")return false;
                Settle();
                return Flow.Signal("turbo");
            }
            if(key=="turbo"&&CanRam){
                Charge=0;Stride=0;Scattered=0;TurboTime=RamDuration;
                CancelReload();
                return true;
            }
            if(key=="turbo"){
                if(Arena)return Transform();
                if(!fungusKey&&SpecialContext)return Chapter==5?Bounce():LineSkill();
                if(!CanMutate)return false;
                Mutation=6+Math.Min(2,GreenDoses)*.45f;
                mutationExtension=0;Rest=18;
                CancelReload();return true;
            }
            if(key=="reload"){
                if(!CanReload)return false;
                StartReload();return true;
            }
            if(key=="switch" && CanSwitch && (Id!="02.06"||Beat>0) && Id!="03.11" && Id!="03.14"
                && Flow.Cycle()){
                CancelReload();burst=0;change=.12f;return true;
            }
            if(key=="next"&&!Active){
                if(change>0 || flash>0 || (Id=="01.11"&&Beat==1&&Time<5f)||(Id=="02.01"&&Beat==3&&Time<2.8f)||
                    (Id=="01.06"&&(Beat==0&&Time<2.84f||Beat==1&&Time<1.6f||Beat==2&&Time<1.4f)) ||
                    (Id=="03.11"&&Time<.52f) ||
                    (Id==SliceFlow.ShawarmaMeal&&Beat==0&&Time<1.32f))return false;
                if(++Beat>=Beats) {
                    if(Destination>0){if(Id=="01.06")WorldX=GalleryEnd+208;StartRoad();return true;}
                    int chapter=Chapter;
                    Flow.Next();Settle();
                    if(Chapter!=chapter){HeldWorld=null;WorldX=220;Defeated=0;
                        if(Chapter==5){ResetArena();ResetRoof();}
                        if(Chapter>=6)BoardLine();}
                    if(Training){StartRoad();}
                    if(Id=="03.12")StartRoad();
                    if(Arena)BeginBattle(false);
                }
                Time=0;
                if(Id=="01.11"&&Beat==0)Emit(400,905,true);
                return true;
            }
            // The original fire command remains the keyboard/HUD ram in chapter XI.
            // A mounted shot can overlap it, even while the belt is running.
            if(Mounted&&key=="fire")return LastAction();
            if((Mounted?key=="weapon":key=="fire")&&dash<=0&&CanUseGear&&!Flash&&!Switching){
                if(!OnRoad&&!Arena&&Id!="02.09"&&Id!="03.04")return false;
                if(Mounted&&Id=="11.06"&&Enemies[0].Health<=0)return false;
                if(Duel&&Enemies[0].Health<=0)return false;
                if(Flow.Selected.Length==0)return false;
                if(!RoundReady)return false;
                if(aimed)Facing=aimX<X?-1:1;
                else if(Mounted)Facing=1;
                if(Id=="03.04"&&!OnRoad){
                    if(Flow.Selected!="mosin"||trialHit)return false;
                    trialHit=InLine(927,65,390);
                    Emit(X,927,trialHit);SpendRound();flash=.32f;return true;
                }
                if(Arena){
                    if(!BattleShot())return false;
                    RecordWeaponUse(Flow.Selected);
                    SmashAlongShot();
                    SpendRound();return true;
                }
                if(!Duel&&!Mounted&&!Training&&OnRoad)RecordWeaponUse(Flow.Selected);
                if(Duel)Swing=.32f;
                // LineAction fires the Maxim through RoadShot. Its other actions use no rounds.
                if(Chapter>=6&&OnRoad&&LineAction())return true;
                if(OnRoad)RoadShot();
                else {Emit(X,X+Facing*1190,false);SpendRound();}
                return true;
            }
            if(!OnRoad&&!Arena)return false;
            if(key=="pounce")return StartPounce();
            if(key=="jump"){
                if(CanJump){
                    jumpBuffer=0;
                    strikeTarget=null;LaunchJump();
                    Learn(key);
                    return true;
                }
                // A short early press during descent survives until landing, never an extra air jump.
                if(OnRoad&&!Grounded&&velocity<0&&!Sliding&&Chapter<11&&!Mushroom){
                    jumpBuffer=.105f;
                    return true;
                }
                return false;
            }
            if(Flash&&!RivalActive)return false;
            if(key=="slide"&&CanDrop){
                // Start below the support so PlatformStep can continue the fall.
                jumpBuffer=0;Height-=.01f;
                velocity=-1f;
                return true;
            }
            if(Mushroom)return false;
            if(key=="dash"&&CanDash){Burst();Learn(key);return true;}
            if(key=="slide"&&CanSlide){slide=.35f;dodgeWindow=.108f;Learn(key);return true;}
            return false;
        }
        internal void EnterFromMenu(){
            // The menu already showed the cover.
            if(Id=="01.01")Time=1.61f;
        }

        public void Tick(float dt,int axis)=>Tick(dt,axis,false,false);
        internal void Tick(float dt,int axis,bool held,bool cursorFire)
        {
            if(PanelOpen||!(dt>0)||float.IsInfinity(dt)||Flow.Done||Lost)return;
            if(Id==SliceFlow.Shawarma&&!OnRoad)StartRoad();
            dt=CombatDelta(Math.Min(.25f,dt));
            if(dt<=0)return;
            // A new segment starts at its exact checkpoint, even on a long frame.
            string scene=Id;
            float previous=WorldX;
            passiveTravel=0;
            bool wasRoad=OnRoad;
            while(dt>0&&!PanelOpen&&!Lost&&!Flow.Done&&Id==scene&&wasRoad==OnRoad){
                float part=Math.Min(1f/90f,dt);
                float previousLock=Math.Max(StunLeft,Math.Max(Math.Max(flash,change),dash));
                if(Reloading)previousLock=Math.Max(previousLock,reloadLeft);
                if(Arena)previousLock=Math.Max(previousLock,attackWait);
                Step(part,Math.Sign(axis));
                // Sample a held trigger on the simulation clock. Never bank shots while disabled.
                if(held&&Id==scene&&wasRoad==OnRoad&&(OnRoad||Arena)&&StunLeft<=0&&!Flash&&!Reloading&&!Lost&&!Flow.Done&&!PanelOpen){
                    bool fired=cursorFire?AimFire(CursorX,CursorY+CameraLift):Input(Mounted?"weapon":"fire");
                    if(fired&&previousLock>0){
                        float remaining=Math.Max(0,part-previousLock);
                        flash-=remaining;
                        if(Reloading)AdvanceReload(remaining);
                    }
                }
                if(Sparring&&Life<=0){
                    // A knockdown ends the sparring round before the next one starts at full health.
                    Knockdowns++;
                    Life=MaxLife;
                    ContactLoss=false;
                    hitDelay=1.5f;
                    MarkMove("СНОВА В СТРОЮ",1.2f);
                    break;
                }
                dt-=part;
            }
            // The final physics substep can be a rounding remainder with zero displacement.
            // Measure the whole rendered tick so the stride also works at 15 and 30 fps.
            float travel=Math.Abs(WorldX-previous-passiveTravel);
            Running=!Lost && Id==scene && (OnRoad||Arena) && travel>.01f;
            if(!Running||Sliding)Stride=0;
            else if(Grounded)Stride=(Stride+travel)%(Mushroom||ArmedMold?480f:320f);
        }
        void Step(float dt,int axis)
        {
            if(Chapter==5)TrainOffset+=dt*41;
            if(Id=="01.11"&&Beat==0){
                if(Time<.09f&&Time+dt>=.09f){
                    Blood.Clear();
                    Blood.SplashAtFeet(907,0,1);
                    Blood.Spill(907,84,1,17,true);
                    Blood.Lens.Burst(907,482,1,17,true);
                }
                if(Time+dt>=.09f)Blood.Tick(dt,HallFloor);
            }
            Time+=dt;ShotLeft=Math.Max(0,ShotLeft-dt);flash-=dt;change-=dt;dash-=dt;slide-=dt;hitDelay-=dt;
            if(!OnRoad&&Id=="01.06"&&Beat==2)WorldX=GalleryEnd+PickupPan;
            LessonClock(dt);
            WrapStep(dt);
            StepKit(dt);
            ReloadStep(dt);
            if(!OnRoad&&Id=="03.04"&&trialHit&&!Flash){StartRoad();return;}
            MoveClock(dt);
            TickCharms(dt);
            if(Talking&&(LineLeft-=dt)<=0)NextLine();
            ShowStep(dt);ScoreBeat(dt);
            if(ShawarmaWon){
                if(Closing<=0)Arrive();
                return;
            }
            if(Arena){BattleStep(dt,axis);return;}
            if(Cinematic&&Time>=BeatDuration){Input("next");return;}
            if(RoadRam)TurboTime=Math.Max(0,TurboTime-dt);
            else if(Id=="03.13"||Id=="03.14"||Chapter==4)Charge=Math.Min(1,Charge+dt/7);
            if(!OnRoad)return;
            if(Flying){FlightStep(dt);return;}
            if(InVault){VaultStep(dt,axis);return;}
            StreetTick(dt);PolicyTick(dt);
            if(PanelOpen)return;
            OrderFlash=Math.Max(0,OrderFlash-dt);
            if(LessonPulse>0)LessonPulse=Math.Max(0,LessonPulse-dt/.4f);
            if(ThirstDraining)Life=Math.Max(0,Life-dt*LossScale*(Supply=="drink"?.45f:.85f));
            if(Id=="03.12"){
                TurboTime=Math.Max(0,TurboTime-dt);
                // This timed, inventory-locked sequence must remain retryable at low health.
                Life=Math.Max(Math.Min(1,Life),Life-dt*4);
                TimedOut=TurboTime<=0;
            }
            if(Lost){Running=false;return;}
            if(StunLeft<=0&&!Sliding&&!Flash){
                if(Tracking)Facing=CursorX<X?-1:1;
                else if(axis!=0)Facing=axis;
            }
            float dx=Sliding?Facing*500:dash>0?DashDirection*760:axis*(Mushroom?(Mutation>0?(Capital?552:828):690):Math.Min(698,RunSpeed*RunFactor*(DoubleEnabled?1.14f:1)));
            if(Chapter==11){
                dx=axis<0?154:axis>0?483:305;
                if(!Tracking&&!Flash)Facing=1;
                CartSpeed=(dx-154)/329;
                CartLanding=Math.Max(0,CartLanding-dt/.28f);
            }
            bool knockedBack=kickTime>0;
            dx=HitReactionStep(dx,dt);
            dx=ChaseStrike(dt,dx);
            float next=Math.Max(origin,Math.Min(goal,WorldX+dx*dt));
            if(knockedBack)next=LimitKnockback(next);
            if(Id=="01.05" && callUntil==0 && next>=origin+50)callUntil=Time+2.6f;
            if(Chapter==5)next=RoofStep(next,dt);
            if(Chapter>=6){
                // A queued shot fires when its gap expires inside this substep.
                float untilBurst=burstGap;
                bool wasReloading=Reloading;
                next=LineStep(next,dt);
                if(!wasReloading&&Reloading)AdvanceReload(Math.Max(0,dt-Math.Max(0,untilBurst)));
            }
            // A queued Maxim round can end the fight inside LineStep.
            if(ShawarmaWon)return;
            if(Chapter>=9)next=LastStep(next,dt);
            if(Duel)StepQuarryQuake(dt);
            float lastVy=velocity,prior=Height;
            MoveTrolleys();
            next=PlatformStep(next,dt);
            StrikeLanding(next,prior);
            LandOnEnemy(prior,lastVy,next);
            FollowHeight(dt,lastVy,next);
            if(Chapter==11&&prior>0&&lastVy<0&&Height==0)CartLanding=1;
            if(jumpBuffer>0){
                if(GroundedAt(next)&&!Sliding&&next<goal){
                    LaunchJump(true);Learn("jump");jumpBuffer=0;
                }else jumpBuffer=Math.Max(0,jumpBuffer-dt);
            }
            CrowdStep(next,dt);
            StepBreakables(next,dt);StepFixtures(next,dt);
            if(Training&&(LessonMask&1)==0&&next>=origin+32)Learn("move");
            if(Training&&EarlyControls&&SprintHeld&&axis!=0&&Math.Abs(next-WorldX)>.01f)Learn("dash");
            int beforeContact=Scattered;
            if(HallSealX>0&&!HallSealTaken&&Math.Abs(next-HallSealX)<=56&&Height is >=78 and <=240){
                HallSealTaken=true;
                MarkMove(Id=="01.05"?"ПРОПУСК  ·  ЖИВ":Id=="01.06"?"ПРОПУСК  ·  ВООРУЖЁН":"ПРОПУСК  ·  ОСОБО ЖИВ",1.5f);
            }
            BossAid(next);
            EncounterStep(dt,next);
            StepRoadMusician(next,dt);
            if(Id=="03.13"&&RoadRam&&beforeContact<3&&Scattered>=3){
                Reward(3);
                MarkMove("СТРОЙ ПРОРВАН   /   +3 мон.",1.4f);
            }
            if(Id=="03.12")StepRush(next,prior,dt);
            if(Id=="11.06"&&next==CartLimit&&Enemies.Length==1&&Enemies[0].Health>0)
                CartScroll+=Math.Max(0,dx*dt-(next-WorldX));
            bool followRushImpact=Id=="03.12"&&ShotLeft>0&&HitTarget;
            float shotCamera=followRushImpact?CameraX:0;
            WorldX=next;
            if(followRushImpact)ImpactX+=shotCamera-CameraX;
            if(!Lost&&AtHatch&&Height<0){EnterVault(true);return;}
            TickTitan(dt);
            if(!Lost&&!knockedBack&&StunLeft<=0&&!ShawarmaFight&&!MustClear&&!RushActive&&WorldX>=goal&&Height<=0&&!Flash)Arrive();
        }
    }
}
