using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    internal enum LastKind { Plain, Dumpling, Lizard, King, Hood, Chief, Medusa, Double, Shawarma }
    internal enum MirrorWeapon { Special, Obrez, Pistol, Mosin, Maxim, Conductor, Gas }
    public sealed partial class SliceGame
    {
        public sealed partial class Foe
        {
            internal LastKind Kind;
            internal float AttackPeriod;
            internal int LockedPhase, Volley, LastVolleyPhase;
            internal float DropOrigin, AdvanceSpeed;
            internal BossStrike CloseStrike;
            internal float CloseStrikeWait;
            internal bool Alternate=>(Volley&1)!=0;
            internal float DropX(int i,int phase)=>DropOrigin+(phase==1
                ? (i-2)*(Alternate?176:138)+(Alternate?82:0)
                : (Alternate?-1:1)*(93+i*95));
            internal int KingDrops=>LockedPhase==1?5:LockedPhase==2?4:0;
            internal int KingWaves=>LockedPhase==3?2:1;
            internal float KingDropY(int i)=>LockedPhase==1?52-45*Math.Abs(i-2):92-i*64;

            internal int ChiefShots=>LockedPhase==1?7:LockedPhase==2?5:3;
            internal bool NoReward, LowBounce;
        }
        internal const int MurinoEast = 4610, MurinoEnd = 7870, MineGate = 9470, MineExit = 11040;
        internal const int PalaceExit=9720, CartStart=5820, CartEnd=8540, MirrorStart=4300, QuarryExit=5580;
        // Every pair is also the save point on entry and the exact boundary on exit.
        static int LastStart(string scene)=>scene switch {
            "09.01" or "10.01" or "11.01" or "12.01"=>220,
            "09.02"=>3200,"09.03"=>4660,SliceFlow.Shawarma or SliceFlow.ShawarmaMeal=>PalaceExit,
            "10.02"=>2080,"10.03"=>MurinoEast,"10.04" or "10.05"=>MurinoEnd,
            "10.06" or "10.07" or "10.08"=>MineGate,
            _ when scene.StartsWith("10.",StringComparison.Ordinal)=>MineExit,
            "11.02" or "11.03"=>2840,"11.04" or "11.05" or "11.06"=>CartStart,"11.07"=>CartEnd,
            "12.02" or "12.03"=>2120,"12.04" or "12.05" or "12.06"=>MirrorStart,
            "12.07" or "12.08"=>QuarryExit,_=>-1
        };
        static int LastDestination(string scene)=>scene switch{
            "09.01"=>3200,"09.02"=>4660,"09.03"=>PalaceExit,
            SliceFlow.Shawarma=>PalaceExit+920,
            "10.01"=>2080,"10.02"=>MurinoEast,"10.03"=>MurinoEnd,"10.05"=>MineGate,"10.08"=>MineExit,
            "11.01"=>2840,"11.03"=>CartStart,"11.06"=>CartEnd,
            "12.01"=>2120,"12.03"=>MirrorStart,"12.06"=>QuarryExit,_=>0
        };
        internal int LastEnd=>Chapter==9?(ShawarmaFight?Destination:PalaceExit):Chapter==10?MineExit:Chapter==11?CartEnd:QuarryExit;
        internal bool Duel=>Id=="12.06"&&OnRoad;
        bool CartPackRoad=>Mounted&&Id is ("11.01" or "11.03");
        internal bool TwinScene=>Chapter==12&&string.CompareOrdinal(Id,"12.04")>=0;
        internal bool LockedFace=>Flow.Campaign.Form!=CampaignForm.Normal;
        // These are reversible visual symptoms. The campaign owns both forced changes of face.
        internal float Infection=>LockedFace?1:Exposure;
        internal bool Flicker=>OnRoad&&Chapter>=3&&Chapter<=10&&Time>1.3f&&(Time+Chapter*.17f)%6.4f<Infection*.55f;
        internal string LastMusic=>Flow.Done||Id==SliceFlow.ShawarmaMeal||
            Id=="09.03"&&OnRoad&&WorldX>goal-650||TwinScene?null:
            Id==SliceFlow.Shawarma?(Lost||ShawarmaWon?null:"g1_rock"):
            "g1_music"+Chapter;
        internal string LastSound=>Flow.Done?null:Id switch{
            SliceFlow.Shawarma when ShawarmaImpact>0=>"g1_plate_hit",
            SliceFlow.ShawarmaMeal when Beat==0&&Time>=.68f&&Time<1.02f=>"g1_crunch",
            SliceFlow.ShawarmaMeal when Beat==0&&Time>=1.05f&&Time<1.32f=>"g1_stamp",
            "10.10" or "10.11" or "10.16"=>"g1_strange",
            _ when Chapter==11&&OnRoad&&CartLanding>.65f=>"g1_plate_hit",
            "11.04" when Time>1=>"g1_strange",
            "12.07" when Beat==0&&Time>.65f=>"g1_breath",
            "12.03" when OnRoad&&WorldX<goal-155&&Time%.88f<.23f=>"g1_pulse",
            _ when Chapter==11&&OnRoad&&Time%1.56f<.18f=>"g1_wheel",
            _ when Id=="12.01"&&OnRoad&&Time%1.05f<.21f=>"g1_wheel",
            _ when seedSound>0=>"g1_seed",_ when Chapter==12&&Swing>.26f=>"g1_boss_growl",
            _ when Chapter==12=>null,_=>LineSound
        };
        internal string LastObjective=>Id switch{
            "09.01"=>"К Александровской колонне","09.02"=>Defeated>0?"К Зимнему дворцу":"Победите Ящероголового",
            "09.03"=>"Под арку Главного штаба",
            SliceFlow.Shawarma=>ShawarmaWon?"Шаурма побеждена":"Победите Большую шаурму",
            "10.01"=>"Найдите другой подъезд",
            "10.02"=>"S    /    Уклонитесь от семечек","10.03"=>"Прорвитесь через двор",
            "10.05"=>"К работницам рудника","10.08"=>Defeated>0?"Заберите ключ":"Ключ у Гопника",
            "11.01"=>"D    Разгон    /    W    Прыжок","11.03"=>"ЛКМ    /    Огонь       F    /    Таран",
            "11.06"=>"F    /    Таран на сближении","12.01"=>"Спуститесь в карьер",
            "12.03"=>"Идите на звук",_=>""
        };
        internal sealed class Hazard
        {
            internal float x,y,dx,dy,gravity,age;
            internal int kind, bounces, attackBonus;
            internal bool cleared, hoodSeed;
            internal int load;
        }
        public sealed partial class Foe{
            internal int HoodPose,SeedGear,SeedsLeft;
            internal float SeedClock;
        }
        internal const float HoodWindup=.42f,HoodReload=2.08f,HoodMouthOffset=43,HoodMouthHeight=135;
        const float HoodShotGap=.42f;
        internal readonly List<Hazard> Hazards=new List<Hazard>();
        internal float[] Stones=Array.Empty<float>();
        internal float CartOpening;
        internal const float ShawarmaHeight=460, ShawarmaHalfWidth=226, ShawarmaCenter=660;
        internal const float ShawarmaWarning=.85f, ShawarmaImpactTime=.34f;
        internal const int ShawarmaWave=6;
        internal bool ShawarmaFight=>Id==SliceFlow.Shawarma&&OnRoad;
        internal bool ShawarmaWon=>ShawarmaFight&&Enemies.Length==1&&Enemies[0].Health==0;
        internal float ShawarmaBattleTime {get;private set;}
        internal float ShawarmaImpact {get;private set;}
        internal bool ShawarmaColumns {get;private set;}
        internal static float ShawarmaLaneWidth(int phase)=>phase==3?87:116;
        internal static float ShawarmaLaneX(Foe e,int lane)=>e.DropOrigin+lane*235;
        internal static bool ShawarmaColumnAttack(Foe e)=>e.LockedPhase!=0&&ShawarmaNextColumns(e);
        internal static bool ShawarmaNextColumns(Foe e)=>LastBossPhase(e)>=2&&e.Alternate;
        // The hull absorbs long bursts. The reserve is shared across weapons, not rams.
        float hullReserve, hullTime;
        int HullDamage(int power){
            hullReserve=Math.Min(4f,hullReserve+Math.Max(0,Time-hullTime)*4.6f);
            hullTime=Time;
            int dealt=Math.Min(power,(int)hullReserve);
            hullReserve-=dealt;
            return dealt;
        }
        readonly struct MirrorAttack
        {
            internal readonly float Warning, Gap, Approach, Standoff, Retreat, Range, Width, Clearance;
            internal readonly int Damage, Pulses;
            internal readonly bool High;

            internal MirrorAttack(float warning,float gap,float approach,float standoff,float retreat,
                float range,float width,float clearance,int damage,int pulses=1,bool high=false){
                Warning=warning;Gap=gap;Approach=approach;Standoff=standoff;Retreat=retreat;
                Range=range;Width=width;Clearance=clearance;
                Damage=damage;Pulses=pulses;High=high;
            }
        }
        static readonly MirrorAttack[] MirrorArsenal={
            new MirrorAttack(.76f,0,235,139,100,285,112,68,22),               // Special: late lunge
            new MirrorAttack(.62f,0,170,174,74,365,153,80,20),                // Obrez: plants for a low fan
            new MirrorAttack(.60f,.12f,216,214,124,535,88,158,13,2,high:true), // Pistol: double tap and sidestep
            new MirrorAttack(.90f,0,188,306,64,780,304,158,25,high:true),     // Mosin: steps out before firing
            new MirrorAttack(.69f,.07f,235,204,44,640,133,67,18,3),           // Maxim: advances into a sweeping burst
            new MirrorAttack(.75f,0,234,143,87,324,148,158,19,high:true),     // Launcher: burst over the slide lane
            new MirrorAttack(.82f,.085f,185,235,112,490,108,53,19,3)          // Gas: gives ground and leaves a cloud
        };
        internal float Ram, seedSound;
        const float MirrorLowerTier=112f, MirrorUpperTier=228f, MirrorJumpSpeed=705f;
        float hoodShotDelay, mirrorRearm, mirrorTarget, mirrorStart, mirrorSource, mirrorVerticalSpeed;
        float medusaContactWarning;
        bool medusaContactPassed;
        int mirrorPulse, mirrorAttackPhase;
        internal float MirrorLead, MirrorSpan, MirrorRecovery, MirrorRecoverySpan, MirrorFlash;
        internal int MirrorStrikes;
        internal int MirrorPulse=>mirrorPulse+1;
        internal int MirrorPulses=>CurrentMirrorAttack.Pulses;
        int mirrorMove;
        int[] mirrorOrder;
        bool mirrorPreciseLanded;
        MirrorAttack CurrentMirrorAttack=>MirrorArsenal[mirrorMove];
        internal MirrorWeapon MirrorItem=>(MirrorWeapon)mirrorMove;
        internal int MirrorPattern=>CurrentMirrorAttack.High?1:0;
        internal float MirrorClearance=>CurrentMirrorAttack.Clearance;
        internal float MirrorAttackHeight {get;private set;}
        internal bool MirrorAirborne => mirrorVerticalSpeed != 0f;
        internal int MirrorAttackPhase=>mirrorAttackPhase;
        internal (float left,float right) MirrorImpactZone;
        internal bool MirrorThreat=>Duel&&MirrorLead>0;
        internal bool MirrorFavoriteWarning=>MirrorThreat&&EchoingPlayer&&mirrorMove==mirrorOrder[MirrorIntro];
        internal const float MirrorDodgeLead=.23f;
        float guardReset;
        internal bool MirrorParried;
        internal bool MirrorCounter=>MirrorRecovery>0&&!MirrorParried;
        internal const int MirrorLessons=5;
        int mirrorFavorites;
        int MirrorIntro=>MirrorArsenal.Length-mirrorFavorites;
        internal const float MirrorPreciseWindow=.36f;
        internal bool MirrorPreciseCounter=>mirrorOrder!=null&&MirrorStrikes>MirrorIntro&&MirrorCounter&&
            !mirrorPreciseLanded&&MirrorRecovery>=MirrorRecoverySpan-MirrorPreciseWindow;

        int NextMirrorMove()
        {
            if(mirrorOrder==null)return MirrorStrikes%MirrorArsenal.Length;
            int index=MirrorStrikes<MirrorIntro?MirrorStrikes:MirrorIntro+(MirrorStrikes-MirrorIntro)%mirrorFavorites;
            return mirrorOrder[index];
        }

        internal int MirrorPower(int raw){
            if(MirrorParried&&MirrorRecovery>0||guardReset>Time)return 0;
            var foe=Enemies[0];
            // The slow two-shot gun earns a heavier counter when the player closes the distance.
            if(MirrorCounter&&Flow.Selected=="obrez"&&Math.Abs(foe.World-WorldX)<420)raw+=3;
            // Both phase changes and the complete arsenal play, including both favorites.
            int floor=MirrorStrikes<2?2*foe.MaxHealth/3+1:MirrorStrikes<5?foe.MaxHealth/3+1:
                mirrorOrder==null?54*Math.Max(0,MirrorArsenal.Length+2-MirrorStrikes):
                MirrorStrikes<MirrorLessons+2?84:0;
            // Even a sustained burst needs a clean opening to finish the duel.
            if(!MirrorCounter)floor=Math.Max(floor,36);
            bool precise=MirrorPreciseCounter;
            int power=MirrorThreat?(AutoMold?3:1):MirrorCounter?Math.Min(17,raw+(AutoMold?6:3)):
                Math.Min(8,(raw+1)/2+(AutoMold?3:1));
            if(precise)power+=18;
            int hit=Math.Min(power*3,Math.Max(0,foe.Health-floor));
            if(hit==0)return 0;
            if(precise)mirrorPreciseLanded=true;
            guardReset=Time+(MirrorCounter?(AutoMold?.12f:.145f):.18f);
            return hit;
        }
        void ResetLast(){
            ShawarmaBattleTime=ShawarmaImpact=0;ShawarmaColumns=false;

            hullReserve=4;hullTime=0;
            medusaContactWarning=0;medusaContactPassed=false;
            MirrorParried=false;guardReset=MirrorLead=MirrorSpan=MirrorRecovery=MirrorRecoverySpan=MirrorFlash=0;
            mirrorOrder=null;mirrorFavorites=0;mirrorPreciseLanded=false;
            mirrorTarget=mirrorStart=mirrorSource=MirrorAttackHeight=mirrorVerticalSpeed=0;
            mirrorRearm=.68f;mirrorMove=mirrorPulse=mirrorAttackPhase=MirrorStrikes=0;MirrorImpactZone=default;
            Hazards.Clear();Stones=Array.Empty<float>();CartOpening=Ram=seedSound=hoodShotDelay=0;
        }
        Canopy[] LastPlatforms(){
            if(Duel)return new[]{
                new Canopy(origin+606,908,MirrorLowerTier){Link=true,CoinTaken=true},
                new Canopy(origin+445,360,MirrorUpperTier){Link=true,CoinTaken=true},
                new Canopy(origin+76,112,MirrorLowerTier){Link=true,CoinTaken=true,StationBreakable=true}
            };
            if(Id=="11.06"||ShawarmaFight)return Array.Empty<Canopy>();
            float length=goal-origin;
            return new[]{new Canopy(origin+length*.26f,205,107),new Canopy(origin+length*.57f,191,155),
                new Canopy(origin+length*.78f,172,111)};
        }
        void BeginLast(){
            ResetLast();
            if(Duel)mirrorOrder=FavoriteMirrorOrder();
            var pack=new List<Foe>();
            void Add(LastKind kind,int distance,int life,int style=0){
                var e=new Foe((int)origin+distance,style){Kind=kind,MaxHealth=life,Health=life,Cooldown=.95f+pack.Count*.09f};
                e.LowBounce=kind==LastKind.Dumpling&&life==2;
                pack.Add(e);
            }
            switch(Id){
                case "09.01":
                    for(int i=0;i<13;i++)Add(i<3||i%2==0?LastKind.Dumpling:i==7?LastKind.Plain:LastKind.Lizard,
                        473+187*i,i<3?2:3);
                    break;
                case "09.02":Add(LastKind.King,803,105+24*arenaMode);break;
                case "09.03":
                    for(int i=0;i<8;i++)Add((LastKind)(i%3),436+i*158,3);
                    for(int i=0;i<8;i++)Add((LastKind)((i+1)%3),2420+i*211,i%3==0?4:3);
                    break;
                case SliceFlow.Shawarma:
                    Add(LastKind.Shawarma,(int)ShawarmaCenter,192+28*arenaMode);
                    pack[0].Active=true;
                    pack[0].Cooldown=1.85f;
                    break;
                case "10.01":case "10.02":case "10.03":
                    for(int i=0;i<5;i++){
                        if(Id=="10.02"&&(i==2||i==4))continue;
                        Add(LastKind.Hood,437+201*i,3);
                        var hood=pack[pack.Count-1];
                        hood.HoodPose=i%3;
                        if(Id!="10.01")hood.SeedGear=i switch{1=>1,3=>2,4=>3,_=>0};
                        hood.Pursuer=hood.HoodPose==2;
                        hood.Cooldown=(i%3)*.17f;
                    }
                    if(Id is "10.02" or "10.03"){
                        Add(LastKind.Plain,1540,4);
                        pack[pack.Count-1].Strain=FoeStrain.Guarded;
                        Add(LastKind.Plain,1850,3);
                        pack[pack.Count-1].Strain=FoeStrain.Commander;
                        Add(LastKind.Plain,2140,3,Foe.Spitter);
                        var sniper=pack[pack.Count-1];
                        sniper.Strain=FoeStrain.Sniper;
                        sniper.Rise=238;
                        if(Id=="10.03"){
                            sniper.Rise=285;
                            Add(LastKind.Plain,2370,2);
                            pack[pack.Count-1].Strain=FoeStrain.Explosive;
                        }
                    }
                    break;
                case "10.08":
                    Add(LastKind.Chief,747,108+24*arenaMode);
                    // Leave a full warning but let the first volley reach a stationary player.
                    pack[0].Cooldown=1.28f-.10f*arenaMode;
                    break;
                case "11.01":case "11.03":
                    for(int i=0;i<4;i++)Add(LastKind.Hood,591+428*i,3);
                    Stones=new[]{origin+881,origin+1570,origin+2070};break;
                case "11.06":Add(LastKind.Medusa,706,84+24*arenaMode);break;
                case "12.06":
                    Add(LastKind.Double,760,DuelHealth);pack[0].NoReward=true;pack[0].Scale=StreetScale;
                    break;
            }
            Enemies=pack.ToArray();
            Water=Chapter>=11?Array.Empty<int>():Id=="09.03"?new[]{(int)origin+355,(int)origin+2110,(int)goal-225}:new[]{(int)origin+355,(int)goal-225};
        }

        static void PrepareCartPackFoe(Foe e, int role)
        {
            e.Kind = LastKind.Hood;
            e.HoodPose = role % 3;
            e.Health = e.MaxHealth = role == 4 ? 4 : 3;
        }
#if UNITY_EDITOR
        // The editor driver consumes the same cues as the player without changing simulation state.
        public (int direction,bool jump,bool slide) BatchDodge(){
            int direction=ShawarmaFight?0:1;
            if(ShawarmaFight&&Enemies.Length>0&&ShawarmaColumnAttack(Enemies[0])){
                float lane=Enemies[0].DropOrigin;
                if(Math.Abs(WorldX-lane)<126)direction=lane<CameraX+400?1:-1;
            }
            bool jump=false,slide=false;
            if(Grounded&&!Sliding){
                if(MirrorThreat&&MirrorLead<MirrorDodgeLead&&Height==MirrorAttackHeight){
                    slide=MirrorPattern==1&&(CanSlide||CanDrop);
                    jump=MirrorPattern==0;
                }
                if(Enemies.Length==1&&Enemies[0].CloseStrike.Lead is >0 and <=.20f&&
                   Enemies[0].CloseStrike.Covers(WorldX)){
                    slide=Enemies[0].Kind==LastKind.Chief&&CanSlide;
                    jump=!slide;
                }
                foreach(var h in Hazards){
                    if(h.dx>=0||h.x<WorldX)continue;
                    if(Id=="10.08"&&h.x-WorldX<116)slide=true;
                    if((ShawarmaFight&&h.kind==ShawarmaWave||Id=="09.02"&&h.kind==0)&&h.x-WorldX<155)jump=true;
                }
            }
            return (direction,jump,slide);
        }
#endif
        internal const float CartRamDelay=.62f, CartOpeningTime=1.05f;
        internal const float MedusaContactRange=357, MedusaContactHeight=90, MedusaRamGrace=.26f;
        const float MedusaContactLead=.30f, MedusaMinimumContactWarning=.18f;
        internal bool CartRamInRange(Foe e)
            =>e.Health>0&&Math.Abs(e.World-WorldX)<=(e.Kind==LastKind.Medusa?568:598);
        internal bool MedusaContactRisk(Foe e,float player)
            =>!medusaContactPassed&&e.World-player<MedusaContactRange&&Height<MedusaContactHeight&&Ram<=MedusaRamGrace;
        internal bool MedusaClosing(Foe e)=>MedusaClosing(e,WorldX);
        bool MedusaClosing(Foe e,float player)
            =>!medusaContactPassed&&!WaitingForLastLine(e)&&e.World-player>=MedusaContactRange&&
                Ram<=MedusaRamGrace+MedusaContactLead&&
                CartOrbit(LastBossPhase(e),Time+MedusaContactLead)<MedusaContactRange;

        void MedusaContact(Foe e,float player,float dt)
        {
            if(e.World-player>=MedusaContactRange){
                // Rearm after the closest possible orbit has cleared the contact range.
                if(CartOrbit(3,Time)>=MedusaContactRange)medusaContactPassed=false;
                medusaContactWarning=MedusaClosing(e,player)?medusaContactWarning+dt:0;
                return;
            }
            if(medusaContactPassed)return;
            bool hit=medusaContactWarning>=MedusaMinimumContactWarning&&MedusaContactRisk(e,player)&&!WaitingForLastLine(e);
            medusaContactPassed=true;
            medusaContactWarning=0;
            if(hit)HurtPlayer(6,false);
        }

        internal bool MedusaInReach{
            get{
                if(Id!="11.06")return false;
                foreach(var e in Enemies){
                    if(e.Kind==LastKind.Medusa&&CartRamInRange(e))return true;
                }
                return false;
            }
        }

        bool LastAction(){
            if(Chapter==11){
                if(Ram>0)return false;
                Ram=CartRamDelay;
                foreach(var e in Enemies){
                    if(!CartRamInRange(e))continue;
                    if(!WaitingForLastLine(e)&&e.Kind==LastKind.Medusa&&Math.Abs(e.World-WorldX)<425)TakeStar();
                    bool open=e.Kind==LastKind.Medusa&&CartOpening>0;
                    Damage(e,open?9:4);
                    if(open){CartOpening=0;MarkMove("ТАРАН В БОРТ",.49f);}
                }
                return true;
            }
            return false;
        }
        // Both the preview marks and the launch sample the same phase data.
        internal static float CartOrbit(int phase,float time){
            float orbit=(float)Math.Cos(time*2.7f);
            return phase==1?445+223*orbit:phase==2?415+194*orbit:395+187*orbit;
        }
        internal static (float x,float y,float dx,float dy,float gravity) CartAttack(int phase,float world)
            =>phase==3?(world-54,587f,-615f,0f,0f):
              phase==2?(world-42,402f,-515f,-205f,610f):(world,388f,-405f,-153f,473f);
        void HazardAt(int kind,float x,float y,float dx,float dy=0,float gravity=0,int bounces=0,bool hoodSeed=false,int attackBonus=0){
            Hazards.Add(new Hazard{kind=kind,x=x,y=y,dx=dx,dy=dy,gravity=gravity,bounces=bounces,hoodSeed=hoodSeed,attackBonus=attackBonus});
        }
        (float left,float right) MirrorZone(int pulse){
            var attack=CurrentMirrorAttack;
            float center=mirrorTarget,width=attack.Width;
            if(MirrorItem==MirrorWeapon.Pistol)center-=pulse*34;
            if(MirrorItem==MirrorWeapon.Maxim)center+=(pulse-1)*46;
            if(MirrorItem==MirrorWeapon.Gas)width+=pulse*48;
            return (Math.Max(center-width,mirrorSource-attack.Range),Math.Min(center+width,mirrorSource-32));
        }
        internal (float left,float right) MirrorZone()=>MirrorZone(mirrorPulse);
        internal (float left,float right) MirrorVolleyZone(){
            var first=MirrorZone(mirrorPulse);
            var last=MirrorZone(CurrentMirrorAttack.Pulses-1);
            return (Math.Min(first.left,last.left),Math.Max(first.right,last.right));
        }

        void Mirror(Foe e,float player,float dt){
            int phase=FightPhase(e.Health,e.MaxHealth);
            MirrorFlash=Math.Max(0,MirrorFlash-dt);
            bool airborne=StepMirrorAir(e,dt);
            var support=MirrorDeck(e.World,e.Rise);
            if(MirrorRecovery>0){
                float retreat=mirrorSource+CurrentMirrorAttack.Retreat;
                if(MirrorCounter)retreat=Math.Min(retreat,player+BossGap(e)+28);
                if(!airborne)
                    MoveMirror(e,support,Math.Max(player+BossGap(e),retreat),(MirrorCounter?660:330)*dt,dt);
                MirrorRecovery=Math.Max(0,MirrorRecovery-dt);
                return;
            }
            int move=NextMirrorMove();
            var next=MirrorArsenal[move];
            if(!MirrorThreat){
                mirrorRearm=Math.Max(0,mirrorRearm-dt);
                if(airborne)return;
                bool grounded=GroundedAt(player);
                if(grounded&&Height!=e.Rise&&mirrorRearm==0){
                    FollowMirrorTier(e,support,player,dt);
                    return;
                }
                float distance=e.World-player;
                float ready=move==(int)MirrorWeapon.Special||move==(int)MirrorWeapon.Conductor?48:32;
                if(mirrorRearm>0||distance>next.Approach+ready||!grounded||Height!=e.Rise){
                    MoveMirror(e,support,player+next.Approach,(505+50*phase)*dt,dt);
                    return;
                }
                mirrorMove=move;
                mirrorPulse=0;
                mirrorAttackPhase=phase;
                mirrorTarget=player;
                MirrorAttackHeight=Height;
                mirrorStart=e.World;
                mirrorSource=player+next.Standoff;
                MirrorParried=false;
                mirrorPreciseLanded=false;
                bool readingPounce = EchoingPlayer && PounceHistory >= 8 &&
                    move is (int)MirrorWeapon.Special or (int)MirrorWeapon.Conductor;
                float warning=Math.Max(.56f,(next.Warning+.09f)*WarningScale-.045f*(phase-1)+(readingPounce?.12f:0));
                if(readingPounce)mirrorSource-=38;
                mirrorSource=MirrorOnSupport(support,mirrorSource);
                MirrorImpactZone=default;
                if(next.High){
                    // Finish any shot already committed before the slide window opens.
                    float committed=flash;
                    if(burst>0)committed=Math.Max(committed,burstGap+((burst-1)*.092f+.18f)*AttackInterval);
                    warning=Math.Max(warning,committed+MirrorDodgeLead);
                }
                MirrorLead=MirrorSpan=warning;
            }

            var attack=CurrentMirrorAttack;
            MirrorLead-=dt;
            float progress=1-Math.Max(0,MirrorLead)/MirrorSpan;
            float travel=mirrorPulse>0?1:MirrorItem switch{
                MirrorWeapon.Special=>progress*progress*progress,
                MirrorWeapon.Conductor=>progress*progress,
                MirrorWeapon.Mosin or MirrorWeapon.Gas=>progress*(2-progress),
                _=>progress*progress*(3-2*progress)
            };
            if(!airborne)
                MoveMirror(e,support,mirrorStart+(mirrorSource-mirrorStart)*travel,Math.Abs(mirrorSource-mirrorStart),dt);
            if(MirrorLead>0)return;
            var zone=MirrorZone();
            MirrorImpactZone=zone;
            MirrorFlash=.13f;
            bool caught=!airborne&&e.Rise==MirrorAttackHeight&&player>=zone.left&&player<=zone.right&&
                MirrorCoversHeight(player,attack.Clearance)&&(!attack.High||!Sliding);
            if(caught){
                MirrorParried=true;
                HurtPlayer(attack.Damage+(mirrorAttackPhase-1)*3+Math.Min(3,GreenDoses/2),attack.High);
            }
            Tremor=.105f;
            if(MirrorItem is MirrorWeapon.Special or MirrorWeapon.Conductor){
                bool pit=false;
                DamageEarlySupports((zone.left+zone.right)*.5f,612-MirrorAttackHeight,92f,-1,EarlyDeckLimit,null,ref pit);
            }
            if(++mirrorPulse<attack.Pulses){
                MirrorSpan=attack.Gap;
                MirrorLead+=MirrorSpan;
                return;
            }
            MirrorLead=0;
            MirrorStrikes++;
            if(!MirrorParried)MarkMove("МИМО",.36f);
            MirrorRecovery=MirrorRecoverySpan=MirrorParried?.82f:1.15f-.07f*mirrorAttackPhase;
            if(MirrorCounter)guardReset=0;
            mirrorRearm=.58f-.05f*mirrorAttackPhase;
        }

        bool MirrorCoversHeight(float player,float clearance){
            if(Height<MirrorAttackHeight||Height>=MirrorAttackHeight+clearance)return false;
            foreach(var deck in ActiveCanopies)
                if(deck.Height>MirrorAttackHeight&&deck.Height<=Height&&deck.Contains(player))return false;
            return true;
        }

        Canopy MirrorDeck(float x,float height){
            foreach(var deck in ActiveCanopies)
                if(deck.Height==height&&deck.Contains(x))return deck;
            return null;
        }

        void FollowMirrorTier(Foe e,Canopy support,float player,float dt){
            if(Height<e.Rise){
                // Drop through exactly as the player's slide input does.
                e.Rise-=.01f;
                mirrorVerticalSpeed=-1f;
                return;
            }

            float tier=e.Rise<MirrorLowerTier?MirrorLowerTier:MirrorUpperTier;
            // Both permanent tiers overlap. The optional spur is only a player route.
            foreach(var deck in ActiveCanopies){
                if(!deck.Solid||deck.StationBreakable||deck.Height!=tier)continue;
                float launch=MirrorOnSupport(deck,player+175f);
                if(support!=null&&!support.Contains(launch))continue;
                MoveMirror(e,support,launch,555f*dt,dt);
                if(e.World==launch)mirrorVerticalSpeed=MirrorJumpSpeed;
                return;
            }
        }

        bool StepMirrorAir(Foe e,float dt){
            float floor=RoadSupport(e.World);
            if(mirrorVerticalSpeed==0f&&(e.Rise==floor||MirrorDeck(e.World,e.Rise)!=null))return false;
            float height=RoadHeightAt(e.Rise,mirrorVerticalSpeed,dt);
            float speed=mirrorVerticalSpeed-RoadGravity*dt;
            foreach(var deck in ActiveCanopies){
                if(deck.Height<=floor||height>deck.Height||speed>0f||!deck.Contains(e.World)||
                    !TryRoadContactTime(e.Rise-deck.Height,mirrorVerticalSpeed,dt,out _))continue;
                floor=deck.Height;
            }
            e.Rise=Math.Max(floor,height);
            mirrorVerticalSpeed=e.Rise>floor?speed:0f;
            return e.Rise>floor;
        }

        float MirrorOnSupport(Canopy support,float target)=>
            Math.Max(support?.Left??origin,Math.Min(support?.Right??(goal-45),target));

        void MoveMirror(Foe e,Canopy support,float target,float maxStep,float dt){
            target=MirrorOnSupport(support,target);
            float step=Math.Max(-maxStep,Math.Min(maxStep,target-e.World));
            e.World+=step;
            e.Travel+=Math.Abs(step);
            e.AdvanceSpeed=dt>0?step/dt:0;
        }

        void LastHood(Foe e,float diff,float d,float dt){
            int dir=diff>0?1:-1;
            float screenX=e.World-CameraX;
            bool inRange=d>=124&&d<=(e.SeedGear==3?810:590)&&screenX>=84&&screenX<=1196&&Math.Abs(Height-e.Rise)<118;
            void SeedRound(){
                seedSound=e.SeedGear==1?.047f:.095f;
                float speed=e.SeedGear switch{1=>597,2=>435,3=>833,_=>560};
                float offset=e.SeedGear switch{1=>67,2=>20,3=>62,_=>HoodMouthOffset};
                float muzzle=e.SeedGear switch{1=>126,2=>191,3=>148,_=>HoodMouthHeight};
                float travel=Math.Max(.22f,(d-offset*e.Scale)/speed);
                float vy=e.SeedGear==2?((muzzle*e.Scale-24)/travel-475*travel):0;
                HazardAt(2,e.World+dir*offset*e.Scale,e.Foot-muzzle*e.Scale,dir*speed,vy,
                    e.SeedGear==2?950:0,hoodSeed:true,attackBonus:e.AttackBonus);
                Hazards[Hazards.Count-1].load=e.SeedGear;
            }
            if(e.SeedsLeft>0){
                if(e.Stagger>0||e.Direction!=dir||d>760){e.SeedsLeft=0;return;}
                e.SeedClock-=dt;
                if(e.SeedClock<=0){SeedRound();e.SeedsLeft--;e.SeedClock+=.094f;}
                return;
            }
            if(e.Windup>0){
                if(!inRange||e.Direction!=dir){e.Windup=0;return;}
                e.Windup=Math.Max(0,e.Windup-dt);
                if(e.Windup==0&&hoodShotDelay<=0){
                    e.Cooldown=HoodReload+.13f*e.HoodPose;
                    hoodShotDelay=HoodShotGap;
                    SeedRound();
                    if(e.SeedGear==1){
                        e.SeedsLeft=9;e.SeedClock=.094f;e.Cooldown+=1.05f;hoodShotDelay=1.08f;
                    }
                }
                return;
            }
            e.Direction=dir;
            e.HopWait=Math.Max(0,e.HopWait-dt);
            float before=e.World;
            if(e.Pursuer&&DoubleEnabled&&ChaseTier(e,e.World+diff,dt)){
                e.AdvanceSpeed=dt>0?Math.Abs(e.World-before)/dt:0;
                return;
            }
            if(inRange&&e.Cooldown<=0&&hoodShotDelay<=0&&Array.Find(Enemies,
                mate=>mate!=e&&mate.Kind==LastKind.Hood&&mate.Health>0&&mate.Windup>0)==null){
                // Reserve the warning interval without depending on another foe's update.
                e.Windup=hoodShotDelay=HoodWindup+(e.SeedGear==3?.42f:e.SeedGear==0?0:.19f);
                return;
            }
            // Keep a shooter in the second rank. The front man presses during the reload.
            float space=999;
            foreach(var mate in Enemies){
                if(mate==e||mate.Kind!=LastKind.Hood||mate.Health<=0)continue;
                float ahead=(mate.World-e.World)*dir;
                if(ahead>0&&ahead<d)space=Math.Min(space,ahead);
            }
            if(e.Stagger<=0){
                bool closing=space>600&&e.Cooldown>0&&d<377;
                float step=closing&&d>66?240:space<92?-115:d>288&&space>115?132:0;
                float next=Math.Max(origin,Math.Min(goal-30,e.World+dir*step*dt));
                e.AdvanceSpeed=dt>0?Math.Abs(next-e.World)/dt:0;
                e.Travel+=Math.Abs(next-e.World);e.World=next;
            }
            if(d<78&&Math.Abs(Height-e.Rise)<94)HurtPlayer(e,7,true);
        }

        bool LastEnemy(Foe e,float player,float dt){
            if(e.Kind==LastKind.Plain)return false;
            if(e.Kind==LastKind.Shawarma){
                if(e.Health>0)ShawarmaStep(e,player,dt);
                return true;
            }
            if(e.Health>0&&e.Hop>0){
                EnemyStep(e,player,dt);
                return true;
            }
            e.Fall=Math.Max(0,e.Fall-dt);
            if(e.Health<=0)return true;
            float diff=player-e.World,d=Math.Abs(diff);
            e.Active|=d<890;
            if(!e.Active)return true;
            e.Stagger=Math.Max(0,e.Stagger-dt);
            e.AdvanceSpeed=0;
            e.Cooldown-=dt;
            if(HasDeepPit&&StationPitOpen&&MobileFoe(e)&&StepStationPitFoe(e,player,dt))return true;
            if(Chapter==10&&e.Kind==LastKind.Hood){
                float old=e.World;
                LastHood(e,diff,d,dt);
                if(HasDeepPit)e.World=KeepBelowRoad(old,e.World,e.Rise,0);
                return true;
            }
            e.Direction=diff>0?1:-1;
            if(e.Kind==LastKind.Double){Mirror(e,player,dt);return true;}
            if(Chapter==11&&e.Kind==LastKind.Hood){
                if(e.Wave&&(e.Cooldown>0||Talking))return true;
                if(d<145&&Height<112){if(Ram<=0)HurtPlayer(e,6,false);Damage(e,9);}
                return true;
            }
            float approach=0;
            int healthPhase=FightPhase(e.Health,e.MaxHealth);
            // A new pattern arrives sooner under pressure, with the full warning intact.
            bool groundBoss=e.Kind==LastKind.King||e.Kind==LastKind.Chief;
            if(groundBoss&&e.CloseStrike.Lead<=0&&e.LockedPhase==0&&
               e.Volley>0&&(e.Kind==LastKind.Chief||burstBudget<2)&&healthPhase>e.LastVolleyPhase)
                e.Cooldown=Math.Min(e.Cooldown,e.Kind==LastKind.Chief?LastBossWindup+.05f:1.26f);
            // The cart announces its new pattern sooner, without replacing an attack
            // whose trajectory is already telegraphed.
            if(e.Kind==LastKind.Medusa&&e.LockedPhase==0&&e.Volley>0&&healthPhase>e.LastVolleyPhase)
                e.Cooldown=Math.Min(e.Cooldown,MedusaPhaseHandoff);
            if(groundBoss&&GroundBossStrike(e,player,dt))return true;
            // Once telegraphed, the attack survives a phase change unchanged.
            if((e.Kind==LastKind.King||e.Kind==LastKind.Chief||e.Kind==LastKind.Medusa)&&
                e.Cooldown<=LastBossWindup&&e.LockedPhase==0){
                e.LockedPhase=healthPhase;
                e.DropOrigin=player;
            }
            switch(e.Kind){
                case LastKind.Dumpling:
                    e.Rise=RoadSupport(e.World)<0?PitBottom:Math.Abs((float)Math.Sin(Time*(e.LowBounce?3.5:5.2)+(e.LowBounce?2:3)))*(e.LowBounce?90:182);
                    approach=239;break;
                case LastKind.Lizard:
                    approach=e.Cooldown<0?430:119;
                    if(e.Cooldown<-.49f)e.Cooldown=1.25f;
                    break;
                case LastKind.King:
                    // Keep a safe lane for dodging the columns at the entrance.
                    approach=d>175&&e.LockedPhase==0?171+35*(healthPhase-1):0;
                    if(e.Cooldown<=0){
                        int phase=e.LockedPhase;
                        e.Cooldown=e.AttackPeriod=3.45f-.26f*arenaMode-(phase==3?.18f:0);
                        for(int i=0;i<e.KingWaves;i++)
                            HazardAt(0,KingWaveX(e,i),584,e.Direction*(i==0?611:570));
                        for(int i=0;i<e.KingDrops;i++)
                            HazardAt(1,e.DropX(i,phase),e.KingDropY(i),0,0,550);
                    }
                    break;
                case LastKind.Chief:
                    approach=d>148&&e.LockedPhase==0?196+24*(healthPhase-1):0;
                    if(e.Cooldown<=0){
                        seedSound=.15f;
                        e.Cooldown=e.AttackPeriod=2.97f-.29f*arenaMode;
                        for(int i=0;i<e.ChiefShots;i++){
                            var shot=ChiefShot(e,i);
                            HazardAt(shot.kind,shot.x,shot.y,shot.dx,shot.dy,shot.gravity,shot.bounces);
                        }
                    }
                    break;
                case LastKind.Medusa:
                    int medusaPhase=LastBossPhase(e);
                    e.World=player+CartOrbit(medusaPhase,Time);
                    if(e.Cooldown<=0){
                        var arc=CartAttack(medusaPhase,e.World);
                        HazardAt(medusaPhase==3?CartSkid:4,arc.x,arc.y,arc.dx,arc.dy,arc.gravity);
                        e.Cooldown=e.AttackPeriod=1.99f-.18f*arenaMode;
                        e.LastVolleyPhase=medusaPhase;
                        e.LockedPhase=0;e.Volley++;
                    }
                    MedusaContact(e,player,dt);
                    return true;
            }
            if(e.LockedPhase!=0&&e.Cooldown>LastBossWindup){
                e.LastVolleyPhase=e.LockedPhase;e.LockedPhase=0;e.Volley++;
            }
            if(d>56&&e.CloseStrike.Recover<=0){
                // Bosses keep advancing through automatic fire. Only regular foes are stun-locked.
                float step=approach*dt*(e.Stagger<=0?1:groundBoss?.76f:0);
                if(groundBoss){
                    step=Math.Min(step,Math.Max(0,d-BossGap(e)));
                    if(e.Direction<0){
                        // Leave a strip outside the close strike at the entrance.
                        float entrance=e.Kind==LastKind.King?BossGap(e)+145:ChiefStrikeReach+68;
                        step=Math.Min(step,Math.Max(0,e.World-origin-entrance));
                    }
                    e.AdvanceSpeed=dt>0?step/dt:0;
                }
                e.World=HasDeepPit?KeepBelowRoad(e.World,e.World+e.Direction*step,e.Rise,0):e.World+e.Direction*step;e.Travel+=step;
            }
            if(d<78&&Math.Abs(Height-e.Rise)<94)HurtPlayer(e,7,true);
            return true;
        }

        const float ChiefStrikeReach=167;
        bool GroundBossStrike(Foe e,float player,float dt)
        {
            ref var strike=ref e.CloseStrike;
            if(Talking||WaitingForLastLine(e)){
                strike=default;
                return false;
            }
            bool tail=e.Kind==LastKind.King;
            float reach=tail?212:ChiefStrikeReach,clearance=tail?74:125;
            e.CloseStrikeWait=Math.Max(0,e.CloseStrikeWait-dt);
            if(strike.Step(dt)){
                if(!strike.Covers(player)||Height>=clearance||Dashing||(Sliding&&!tail))
                    DodgeReply(BossStrike.Recovery);
                else HurtPlayer(e,tail?10:8,!tail);
                Tremor=.12f;
                return true;
            }
            if(strike.Lead>0){
                e.Direction=strike.Direction;
                return true;
            }
            if(e.CloseStrikeWait>0||e.Volley==0||e.LockedPhase!=0||
               e.Cooldown<=LastBossWindup+BossStrike.Windup+dt||
               Height>=clearance||Math.Abs(player-e.World)>reach)return false;
            strike.Begin(e.World,e.Direction,reach);
            e.CloseStrikeWait=3.1f;
            return true;
        }
        internal (int kind,float x,float y,float dx,float dy,float gravity,int bounces) ChiefShot(Foe e,int i){
            if(e.LockedPhase==3)
                return (2,e.World-e.Direction*i*(e.Alternate?106:66),522-i*31,e.Direction*(420+35*arenaMode),35,490,1);
            if(i==0)
                return (3,e.World,e.Alternate?526:493,e.Direction*(380+arenaMode*50),0,0,0);
            if(e.LockedPhase==2){
                int j=i-1;
                return (2,e.World,475-j*20,e.Direction*(330+36*j),-(e.Alternate?45:76)*j,330,0);
            }
            return (2,e.World-i*(e.Alternate?45:61)*e.Direction,451+i*16,e.Direction*380,0,0,0);
        }

        internal const float LastBossWindup=.74f;
        internal const float MedusaPhaseHandoff=LastBossWindup+.22f;
        internal static int LastBossPhase(Foe e)=>e.LockedPhase!=0?e.LockedPhase:FightPhase(e.Health,e.MaxHealth);
        internal bool LastBossPreparing(Foe e)=>e.Health>0&&e.LockedPhase>0&&e.Cooldown>0&&!WaitingForLastLine(e);
        internal static int LastHazardHalfWidth(int kind)=>kind==3?77:49;
        internal static float KingWaveX(Foe e,int wave)=>e.World-(wave==0?0:e.Direction*(e.Alternate?286:166));
        internal static float BossGap(Foe e)=>e.Kind==LastKind.King?143:e.Kind==LastKind.Chief?118:108;
        internal float CartLimit=>origin+2130;
        void ShawarmaStep(Foe e,float player,float dt){
            e.Cooldown-=dt;
            e.Stagger=Math.Max(0,e.Stagger-dt);
            ShawarmaImpact=Math.Max(0,ShawarmaImpact-dt);
            if(e.LockedPhase==0&&e.Cooldown<=ShawarmaWarning){
                e.LockedPhase=FightPhase(e.Health,e.MaxHealth);
                e.DropOrigin=Math.Max(origin+100,Math.Min(goal-100,player));
            }
            if(e.Cooldown<=0){
                int phase=e.LockedPhase;
                ShawarmaImpact=ShawarmaImpactTime;
                ShawarmaColumns=ShawarmaColumnAttack(e);
                e.LastVolleyPhase=phase;
                if(ShawarmaColumns){
                    int side=phase==3?1:0;
                    bool hit=false;
                    for(int i=-side;i<=side;i++)
                        hit|=Math.Abs(player-ShawarmaLaneX(e,i))<=ShawarmaLaneWidth(phase);
                    if(hit)HurtPlayer(phase==3?24:19,false);
                    else DodgeReply();
                }else{
                    for(int dir=-1;dir<=1;dir+=2){
                        HazardAt(ShawarmaWave,e.World+dir*148,583,dir*(445+65*phase));
                        if(phase==3)HazardAt(ShawarmaWave,e.World,583,dir*375);
                    }
                }
                e.Cooldown=3.35f-.31f*phase-.13f*arenaMode;
                e.LockedPhase=0;
                e.Volley++;
            }
            if(Math.Abs(player-e.World)<131&&Height<ShawarmaHeight)HurtPlayer(12,false);
        }

        void DefeatShawarma(){
            ShawarmaBattleTime=Time;
            ShawarmaImpact=0;
            Hazards.Clear();
            EndShowdown();
        }

        float LastFightRight(Foe rival){
            if(ShawarmaFight)return goal;
            float stop=Id=="11.06"?CartLimit:origin+745;
            if(rival.Kind is LastKind.King or LastKind.Chief or LastKind.Double)
                stop=Math.Min(stop,rival.World-BossGap(rival));
            if(rival.Kind==LastKind.Double&&MirrorThreat)
                stop=Math.Min(stop,mirrorSource-BossGap(rival));
            return Math.Max(origin,stop);
        }

        float LastStep(float next,float dt){
            if(!ShawarmaFight&&Enemies.Length==1&&Enemies[0].Health>0)
                next=Math.Max(origin,Math.Min(LastFightRight(Enemies[0]),next));
            CartOpening=Math.Max(0,CartOpening-dt);
            Ram=Math.Max(0,Ram-dt);seedSound=Math.Max(0,seedSound-dt);
            hoodShotDelay=Math.Max(0,hoodShotDelay-dt);
            for(int i=Hazards.Count-1;i>=0;i--){
                var p=Hazards[i];p.age+=dt;p.x+=p.dx*dt;p.dy+=p.gravity*dt;p.y+=p.dy*dt;
                SmashAt(p.x,p.y,11,Math.Sign(p.dx));
                if(p.hoodSeed){
                    float heroFoot=612-Height,heroTop=heroFoot-(Sliding?62:140);
                    if(p.load==2&&p.y>=600-RoadSupport(p.x)){
                        SmashAt(p.x,p.y,98,Math.Sign(p.dx));ImpactPrint(p.x,1);
                        if(Math.Abs(p.x-next)<108&&Math.Abs(heroFoot-p.y)<90)HurtPlayer(10,false,p.attackBonus);
                        Hazards.RemoveAt(i);continue;
                    }
                    if(Math.Abs(p.x-next)<34&&p.y+6>=heroTop&&p.y-6<=heroFoot){
                        HurtPlayer(p.load switch{1=>4,2=>10,3=>14,_=>7},true,p.attackBonus);
                        Hazards.RemoveAt(i);
                    }else if(p.age>(p.load==2?1.56f:1.16f)||p.x<CameraX||p.x>CameraX+1280)Hazards.RemoveAt(i);
                    continue;
                }
                if(p.bounces>0&&p.y>=600){
                    p.y=600;p.dy=-215;p.bounces--;
                }
                bool near=Math.Abs(p.x-next)<LastHazardHalfWidth(p.kind);
                if(near&&!p.cleared&&RivalActive&&p.y>614-Height&&p.y<=612&&Height>40){
                    p.cleared=true;
                    if(p.kind==CartSkid){
                        // Jumping a skid frees the next ram before the normal recovery.
                        Ram=0;flash=0;
                        if(Id=="11.06")CartOpening=CartOpeningTime;
                    }
                    DodgeReply();
                    if(Id=="09.02"&&p.kind==0)TakeStar();
                }
                // Ground waves are tested at the feet. Falling hazards and seeds
                // should not hit the empty space above the smaller field sprite.
                float head=612-Height-(FieldAction?221*FigureScale:186);
                if(near&&p.y>=head-(p.kind==3?24:8)&&p.y<=614-Height){
                    if(Id=="10.08"&&Sliding&&(p.kind==2||p.kind==3))TakeStar();
                    if(Id=="11.06"&&Ram>MedusaRamGrace)DodgeReply();
                    else if(Ram<=0||Id=="11.06")
                        HurtPlayer(p.kind==ShawarmaWave?16:p.kind==3?10:7,p.kind==2||p.kind==3);
                    Hazards.RemoveAt(i);
                }else if(p.y>653||p.age>3.2f)Hazards.RemoveAt(i);
            }
            for(int i=0;i<Stones.Length;i++){
                if(Stones[i]<=0||Math.Abs(next-Stones[i])>57)continue;
                if(Height<65&&Ram<=0)HurtPlayer(7,false);
                else if(Height>=65&&Ram<=0)MarkOrder(orderProgress+1);
                if(Ram>0)ImpactPrint(Stones[i],1);
                Stones[i]=0;
            }
            if(Duel&&Enemies[0].Health<=0){
                next=Math.Min(goal,WorldX+735*dt);
                Enemies[0].World=next+410;
                StepMirrorAir(Enemies[0],dt);
            }
            return next;
        }
    }
}
