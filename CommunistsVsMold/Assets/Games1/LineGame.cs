using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        // Save order follows MirrorWeapon. Keep this order when transferring a run.
        readonly int[] weaponUsage=new int[7], savedUsage=new int[7];
        int squareRoute,savedSquareRoute,savedPounces;
        internal int PounceHistory { get; private set; }

        static int LegacyMurinoStart(string scene) => scene switch {
            "10.03"=>3830,"10.04" or "10.05"=>5330,
            "10.06" or "10.07" or "10.08"=>6930,
            "10.09" or "10.10" or "10.11" or "10.12" or "10.13" or "10.14" or "10.15" or "10.16"=>8500,
            _=>-1
        };
        internal int SquareRoute=>squareRoute;
        internal bool EchoingPlayer=>mirrorOrder!=null&&MirrorStrikes>=MirrorIntro;

        // Call once after an accepted player attack, including misses. A burst is one action.
        public bool RecordWeaponUse(string item)
        {
            int index=item switch {
                "special"=>0,"obrez"=>1,"pistol"=>2,"mosin"=>3,"maxim"=>4,"conductor"=>5,"gas"=>6,_=>-1
            };
            if(index<0||TwinScene||Exhibition||Flow.Done)return false;
            if(weaponUsage[index]<int.MaxValue)weaponUsage[index]++;
            return true;
        }

        public int[] ExportWeaponUsage()=>(int[])weaponUsage.Clone();

        // Null represents a new run or a save written before weapon usage was tracked.
        public bool ImportWeaponUsage(int[] counts)
        {
            if(counts==null){
                Array.Clear(weaponUsage,0,weaponUsage.Length);
                return true;
            }
            if(counts.Length!=weaponUsage.Length||Array.Exists(counts,count=>count<0))return false;
            Array.Copy(counts,weaponUsage,weaponUsage.Length);
            return true;
        }

        int[] FavoriteMirrorOrder()
        {
            if(!Array.Exists(weaponUsage,count=>count>0))return null;
            var weapons=Enumerable.Range(0,weaponUsage.Length);
            int[] favorites=weapons.Where(index=>weaponUsage[index]>0)
                .OrderByDescending(index=>weaponUsage[index]).ThenBy(index=>index).Take(2).ToArray();
            mirrorFavorites=favorites.Length;
            // Demonstrate the other weapons first, then alternate the two favorites.
            return weapons.Where(index=>!favorites.Contains(index)).Concat(favorites).ToArray();
        }

        const int WagonExtensionStart=10360, SquareExtensionStart=7880, HollandExtensionStart=9920;
        internal const int Beta152WagonExit=14460, Beta152HollandExit=12820;
        internal const int WagonExit=Beta152WagonExit+1980, SquareBags=SquareExtensionStart+3100,
            SquareExit=SquareBags+4060, Arch=2050, Formation=3960,
            HollandExit=Beta152HollandExit+1920, Luggage=SquareBags+2280;
        internal const int InspectorStand=Luggage+690;
        internal int LineEnd=>Chapter==6?WagonExit:Chapter==7?SquareExit:HollandExit;
        int LineExtensionStart=>Id switch{
            "06.01"=>WagonExtensionStart,"07.03"=>SquareExtensionStart,"08.03"=>HollandExtensionStart,_=>0
        };
        static int LineStart(string id)=>id switch{
            "06.01" or "07.01" or "07.02" or "07.03" or "08.01"=>220,
            "07.04" or "07.05" or "07.06"=>SquareBags,
            "07.07" or "07.08"=>SquareExit,"08.02"=>Arch,"08.03"=>Formation,"08.04"=>HollandExit,
            _ when id.StartsWith("06.",StringComparison.Ordinal)=>WagonExit,_=>-1
        };
        static int LineDestination(string id)=>id switch{
            "06.01"=>WagonExit,"07.03"=>SquareBags,"07.06"=>SquareExit,
            "08.01"=>Arch,"08.02"=>Formation,"08.03"=>HollandExit,_=>0
        };

        // These effects belong to a single stretch of road, not the player's inventory.
        string lineSelection;
        internal const float MistDuration=1.28f;
        internal float Gust, Mist, Swing, Reversal, GateLift, Croc, Recoil, FogX, FogY;
        internal int FogDirection;
        public bool Stamp {get;private set;}
        internal bool UsedGust, UsedFog, FirstHit;
        string beforeGas;
        internal bool QuickFog(){
            if(!OnRoad||!WhiteMarch||Lost||Switching||Flash||!CanSwitch)return false;
            if(Flow.Selected=="gas")Flow.RestoreSelection(beforeGas??"obrez");
            else {beforeGas=Flow.Selected;Flow.RestoreSelection("gas");}
            change=.12f;return true;
        }
        internal enum InspectorAttack { Gust, Suitcase, Conveyor }
        internal const int InspectorMaxHP=9;
        internal const float InspectorCaseFlight=.58f, InspectorReturnFlight=.38f;
        internal const float InspectorCoverHalf=115;
        const float InspectorLanding=Luggage+303, InspectorGate=Luggage+193;
        const float InspectorFlightSpan=.92f, InspectorRecoverySpan=.91f;
        internal float InspectorWorld {get;private set;}
        internal float InspectorHeight {get;private set;}
        internal int InspectorHP {get;private set;}
        internal int InspectorPhase=>Math.Min(3,1+(InspectorMaxHP-InspectorHP)/3);
        internal bool InspectorActive {get;private set;}
        internal InspectorAttack InspectorMove {get;private set;}
        internal float InspectorLead {get;private set;}
        internal float InspectorCase {get;private set;}
        internal float InspectorReturn {get;private set;}
        internal float InspectorReturnFrom {get;private set;}
        internal float InspectorReturnHeight {get;private set;}
        internal float InspectorTarget {get;private set;}
        internal float InspectorWarningSpan=>InspectorMove==InspectorAttack.Gust?.9f:1.04f;
        internal float InspectorRelease=>Stamp?0:Math.Max(0,inspectorRecovery-InspectorRecoverySpan+.24f);
        internal float InspectorLeft=>InspectorMove==InspectorAttack.Suitcase?InspectorTarget-105:
            InspectorMove==InspectorAttack.Conveyor?Luggage-394:InspectorWorld-1075;
        internal float InspectorRight=>InspectorMove==InspectorAttack.Suitcase?InspectorTarget+105:InspectorWorld-61;
        internal float InspectorCaseX=>InspectorWorld-64+(InspectorTarget-(InspectorWorld-64))*InspectorCase;
        internal float InspectorCaseHeight=>124*(1-InspectorCase)+113*(float)Math.Sin(Math.PI*InspectorCase)+22*InspectorCase;
        internal bool InspectorOpen=>inspectorRecovery>0&&!inspectorCountered&&!Stamp;
        float inspectorRecovery,inspectorFlight,inspectorFlightFrom;
        int inspectorTurn;
        bool inspectorCountered;
        bool BehindLuggage(float x)=>Math.Abs(x-Luggage)<=InspectorCoverHalf&&Height<22;
        public bool Cover=>Baggage&&!Stamp&&BehindLuggage(WorldX);
        internal bool WhiteMarch=>Id=="08.02"||Id=="08.03";
        internal bool Baggage=>OnRoad&&Id=="07.06";
        internal bool AutoMold=>OnRoad&&Flow.Selected=="special"&&Croc>0;
        internal bool CanSnap=>OnRoad&&Flow.Selected=="special"&&(Id=="07.03"||Chapter>=8)&&FirstHit&&Croc<=0&&Charge>=1;
        internal bool Streaming;
        internal float SpecialReach=>AutoMold?368:285;
        int burst;
        float burstGap;
        bool burstAimed;
        float burstAimX,burstAimY;

        public sealed partial class Foe
        {
            internal bool Ceiling,Walker,WalkerAssault;
            internal float Rising;
            internal bool Dormant=>Walker&&Rising!=0&&Health>0;
        }

        void BoardLine(){
            ResetArena();ResetRoof();ResetLine();
            Charge=TurboTime=0;
        }
        void ResetLine(){
            Gust=Mist=Swing=Reversal=GateLift=Croc=Recoil=FogX=0;
            Stamp=UsedGust=UsedFog=FirstHit=false;
            InspectorWorld=InspectorStand;
            InspectorHP=InspectorMaxHP;
            InspectorHeight=InspectorLead=InspectorCase=InspectorReturn=InspectorTarget=0;
            InspectorReturnFrom=InspectorReturnHeight=inspectorFlight=inspectorRecovery=0;
            inspectorFlightFrom=InspectorStand;inspectorTurn=0;
            InspectorActive=inspectorCountered=false;InspectorMove=InspectorAttack.Gust;
            beforeGas=null;burst=0;burstGap=0;
        }
        void BeginLine(){
            ResetLine();
            lineSelection=Flow.Selected;
            if(Id=="07.03")Charge=0;
            for(int i=0;i<Enemies.Length;i++){
                var e=Enemies[i];
                if(Id=="06.01"&&(i==1||i==4||i==7||i==12||i==17||i==22)){e.Ceiling=true;e.Rise=310;}
                if(e.Strain==FoeStrain.Climber)e.PounceEnabled=true;
                if(WhiteMarch)PrepareWalker(e);
            }
        }
        static void PrepareWalker(Foe e){
            e.Walker=true;e.Rising=-1;
            e.MaxHealth+=3;e.Health=e.MaxHealth;
        }
        internal string LineSound=>Flow.Done?null:Id switch{
            "06.06" when Beat==2=>"g1_gust","06.07"=>"g1_ticket",
            "06.09" when Time>1.3f=>"g1_land","07.08" when Beat==1=>"g1_ticket",
            "07.04" when Time%.72f<.12f=>"g1_brute_slam",
            "08.04" when Time>2.4f=>"g1_land",
            _ when Baggage&&Stamp&&Reversal>1f=>"g1_stamp",
            _ when Gust>.56f || Baggage&&InspectorMove==InspectorAttack.Gust&&InspectorRelease>0=>"g1_gust",
            _ when Baggage&&InspectorMove==InspectorAttack.Conveyor&&InspectorRelease>0=>"g1_land",
            _ when Mist>1.05f=>"g1_fog",
            _ when WhiteMarch&&OnRoad&&UsedFog&&Mist>.2f=>"g1_steps",
            _ when Swing>.26f=>AutoMold?"g1_boss_growl":"g1_brute_slam",
            _=>null
        };

        bool LineSkill(){
            if(!CanSnap)return false;
            Croc=4;Charge=0;
            // No shop during confiscation. This mastery is earned by transforming.
            if(Flow.Selected=="special")run.masters|=MasterBit;
            return true;
        }

        // Special actions use the same keyboard, mouse, and pad input path.
        bool LineAction(){
            switch(Flow.Selected){
                case "maxim":
                    burst=Streaming?0:Mastered?3:2;burstGap=.092f*AttackInterval;
                    burstAimed=aimed;burstAimX=aimX;burstAimY=aimY;
                    RoadShot();flash=Streaming?burstGap:.375f*AttackInterval;return true;
                case "special":
                    Swing=.38f;flash=.34f*AttackInterval;
                    if(Baggage&&!Stamp){InspectorStrike();return true;}
                    SmashAt(WorldX+Facing*SpecialReach*.5f,553-Height,SpecialReach*.5f,Facing);
                    bool hit=false;
                    foreach(var e in Enemies){
                        float d=(e.World-WorldX)*Facing;
                        if(e.Health<=0||WaitingForLastLine(e)||d< -70||d>SpecialReach||Math.Abs(Height-e.Rise)>158)continue;
                        Damage(e,(AutoMold?7:3)+(Mastered?1:0),weapon:true);hit=true;
                    }
                    if(hit&&!FirstHit){FirstHit=true;Croc=5;Charge=0;}
                    return true;
                case "conductor":return LaunchWrap();
                case "gas":
                    int awakened=0;
                    Mist=MistDuration;flash=.55f*AttackInterval;FogX=WorldX+315*Facing;
                    FogDirection=Facing;
                    FogY=(Mounted?441:501)-Height;
                    SmashAt(FogX,543,215,Facing);
                    foreach(var e in Enemies){
                        if(e.Health<=0||Math.Abs(e.World-FogX)>(Mastered?643:506))continue;
                        if(e.Walker){
                            if(e.Rising<0){e.Rising=1.05f+(e.WalkerAssault?e.FieldDelay:0);UsedFog=true;awakened++;}
                            else if(e.Rising==0){
                                Damage(e,2+PowerBonus,weapon:true);
                                if(e.Health>0)e.Stagger=.23f;
                            }
                        }else Damage(e,2+PowerBonus,weapon:true);
                    }
                    if(awakened>0&&OrderActive){
                        MarkOrder(awakened);
                        if(awakened<3)MissOrder();
                    }
                    return true;
                default:return false;
            }
        }
        bool LineEnemy(Foe e,float next,float dt){
            if(e.Health<=0)return false;
            if(e.Strain==FoeStrain.Climber&&(e.PounceWindup||e.PounceFlight)){
                float previous=e.World,rise=e.Rise;
                e.Stagger=Math.Max(0,e.Stagger-dt);
                StepPounce(e,next,dt);
                if(e.PounceFlight)e.Rise+=400f*e.PounceProgress*(1-e.PounceProgress);
                e.World=KeepBelowRoad(previous,e.World,rise,e.Rise-rise);
                return true;
            }
            if(e.Strain==FoeStrain.Sapper&&e.StrainTime>0){
                e.Stagger=Math.Max(0,e.Stagger-dt);
                float delta=next-e.World;
                return StepBlast(e,next,delta,Math.Abs(delta),dt);
            }
            if(e.Ceiling){
                e.Active|=Math.Abs(next-e.World)<740;
                if(!e.Active)return true;
                e.World-=138*dt;e.Travel+=138*dt;
                if(next>=e.World-144||e.Rise<310)e.Rise=Math.Max(0,e.Rise-415*dt);
                if(e.Rise<=0)e.Ceiling=false;
                return true;
            }
            if(!e.Walker)return false;
            if(e.Rising!=0){
                if(e.Rising>0){
                    e.Rising=Math.Max(0,e.Rising-dt);
                    // The initial gas attack takes effect once the walker is above ground.
                    if(e.Rising==0)Damage(e,1+PowerBonus,weapon:true);
                }
                return true;
            }
            e.Stagger=Math.Max(0,e.Stagger-dt);
            e.HopWait=Math.Max(0,e.HopWait-dt);
            e.Active=true;
            if(e.Hop>0){StepFoeHop(e,dt);return true;}
            if(StepStationPitFoe(e,next,dt))return true;
            if(e.Stagger>0)return true;
            float toward=next-e.World,distance=Math.Abs(toward);
            bool assault=e.WalkerAssault;
            if(assault){
                e.Cooldown=Math.Max(0,e.Cooldown-dt);
                if(e.Windup>0){
                    e.Windup=Math.Max(0,e.Windup-dt);
                    if(e.Windup==0){
                        if(distance<82&&Math.Abs(Height-e.Rise)<62)HurtPlayer(e,10,true);
                        e.Cooldown=1.38f;
                        EndFieldAttack(e);
                    }
                    return true;
                }
            }
            e.Direction=toward>=0?1:-1;
            float move=Math.Min(132f*dt,Math.Max(0,distance-46));
            float destination=KeepBelowRoad(e.World,e.World+e.Direction*move,e.Rise,0);
            e.Travel+=Math.Abs(destination-e.World);
            e.World=destination;
            if(Math.Abs(next-e.World)<64&&Math.Abs(Height-e.Rise)<62){
                if(!assault)HurtPlayer(e,10,true);
                else if(e.Cooldown<=0&&!FieldAttackBusy(e,next))e.Windup=e.WarningSpan=.52f*WarningScale;
            }
            return true;
        }
        float LineStep(float next,float dt){
            Gust=Math.Max(0,Gust-dt);Mist=Math.Max(0,Mist-dt);Swing=Math.Max(0,Swing-dt);
            Reversal=Math.Max(0,Reversal-dt);Recoil=Math.Max(0,Recoil-dt);
            if(burst>0&&Flow.Selected=="maxim"&&(burstGap-=dt)<=0){
                burst--;burstGap=.092f*AttackInterval;
                aimed=burstAimed;aimX=burstAimX;aimY=burstAimY;
                RoadShot();aimed=false;flash=.18f*AttackInterval;
            }
            Croc=Math.Max(0,Croc-dt);
            if(FirstHit&&Croc<=0)Charge=Math.Min(1,Charge+dt/5);
            if(Id=="07.03"&&!FirstHit)next=Math.Min(610,next);
            if(Baggage)next=InspectorStep(next,dt);
            if(Id=="08.01"&&!UsedGust)next=Math.Min(origin+452,next);
            if(WhiteMarch){
                if(Defeated==Enemies.Length)GateLift=Math.Min(1,GateLift+dt*1.6f);
                else foreach(var e in Enemies)
                    if(e.Health>0)next=Math.Min(next,Math.Max(WorldX,e.World-(e.Dormant?94:30)));
                if(GateLift<1)next=Math.Min(goal-152,next);
            }
            return next;
        }
        float InspectorStep(float next,float dt){
            InspectorReturn=Math.Max(0,InspectorReturn-dt);
            if(Stamp){
                InspectorWorld=Math.Min(InspectorStand,InspectorWorld+290*dt);
                return next;
            }
            // Walking meets the luggage rack. A jump or dash reaches the exposed side.
            float rack=Luggage+InspectorCoverHalf-3;
            next=Math.Min(WorldX>rack||Height>=22||dash>0?InspectorGate:rack,next);
            if(!InspectorActive){
                if(next<Luggage-650)return next;
                InspectorActive=true;
                InspectorTakeoff();
            }
            if(inspectorFlight>0){
                inspectorFlight=Math.Max(0,inspectorFlight-dt);
                float t=1-inspectorFlight/InspectorFlightSpan;
                float arc=(float)Math.Sin(Math.PI*t);
                InspectorWorld=inspectorFlightFrom+(InspectorLanding-inspectorFlightFrom)*t+176*arc;
                InspectorHeight=(144+22*InspectorPhase)*arc;
                if(inspectorFlight==0){
                    InspectorWorld=InspectorLanding;
                    InspectorHeight=0;
                    InspectorMove=InspectorPhase switch{
                        1=>InspectorAttack.Gust,
                        2=>inspectorTurn%2==0?InspectorAttack.Suitcase:InspectorAttack.Gust,
                        _=>inspectorTurn%2==0?InspectorAttack.Conveyor:InspectorAttack.Suitcase
                    };
                    inspectorTurn++;
                    InspectorTarget=next;
                    InspectorLead=InspectorWarningSpan;
                }
            }else if(InspectorLead>0){
                InspectorLead=Math.Max(0,InspectorLead-dt);
                if(InspectorLead==0){
                    if(InspectorMove==InspectorAttack.Suitcase)InspectorCase=.001f;
                    else InspectorImpact(next);
                }
            }else if(InspectorCase>0){
                InspectorCase+=dt/InspectorCaseFlight;
                if(InspectorCase>=1){
                    InspectorCase=0;
                    InspectorImpact(next);
                }
            }else{
                inspectorRecovery=Math.Max(0,inspectorRecovery-dt);
                if(inspectorRecovery==0)InspectorTakeoff();
            }
            if(Recoil>0)next=Math.Max(Math.Max(origin,WorldX-750*dt),next-590*dt);
            if(InspectorMove==InspectorAttack.Conveyor&&InspectorRelease>0&&Height<22&&
                next>=InspectorLeft&&next<=InspectorRight&&!BehindLuggage(next))
                next=Math.Max(Math.Max(origin,WorldX-750*dt),next-750*dt);
            return next;
        }
        void InspectorTakeoff(){
            inspectorFlightFrom=InspectorWorld;
            inspectorFlight=InspectorFlightSpan;
            inspectorCountered=false;
        }
        void InspectorImpact(float next){
            inspectorRecovery=InspectorRecoverySpan;
            if(next<InspectorLeft||next>InspectorRight)return;
            if(BehindLuggage(next)){
                InspectorCounter(1,InspectorMove==InspectorAttack.Suitcase?InspectorTarget:Luggage,22);
                return;
            }
            float clearance=InspectorMove==InspectorAttack.Gust?142:88;
            if(Height<clearance){
                HurtPlayer(InspectorMove==InspectorAttack.Suitcase?10:11,false);
                if(InspectorMove==InspectorAttack.Gust)Recoil=.34f;
            }
        }
        void InspectorStrike(){
            float distance=(InspectorCaseX-WorldX)*Facing;
            if(InspectorCase>0&&distance>=-48&&distance<=170&&Math.Abs(InspectorCaseHeight-Height-95)<=82){
                float x=InspectorCaseX,height=InspectorCaseHeight;
                InspectorCase=0;
                inspectorRecovery=InspectorRecoverySpan;
                InspectorCounter(2,x,height);
                return;
            }
            distance=(InspectorWorld-WorldX)*Facing;
            if(InspectorOpen&&distance>=-38&&distance<=225&&Math.Abs(Height-InspectorHeight)<125){
                Reversal=.78f;
                InspectorDamage(2);
            }
        }
        void InspectorCounter(int damage,float x,float height){
            InspectorReturnFrom=x;InspectorReturnHeight=height;
            InspectorReturn=InspectorReturnFlight;
            InspectorDamage(damage);
        }
        void InspectorDamage(int damage){
            inspectorCountered=true;
            int phase=InspectorPhase;
            InspectorHP=Math.Max(InspectorMaxHP-phase*3,InspectorHP-damage);
            if(InspectorPhase!=phase)inspectorTurn=0;
            if(InspectorHP==0){
                Stamp=true;
                Reversal=1.25f;
                Recoil=0;
            }
        }
        string InspectorObjective{
            get{
                if(Stamp)return "Заберите багаж";
                if(!InspectorActive)return "К багажной стойке";
                if(InspectorOpen)return "Подойдите и ударьте   /   ЛКМ или F";
                if(InspectorMove==InspectorAttack.Suitcase&&(InspectorLead>0||InspectorCase>0)){
                    return Cover?"Держитесь за тележкой":"Уйдите с метки или отбейте чемодан ударом";
                }
                return Cover?"Тележка отразит удар":"За тележку или перепрыгните удар";
            }
        }
        internal string LineObjective=>Id switch{
            "06.01" when Flow.Selected!="maxim"=>"Q    /    Выберите «Максим»",
            "06.01" when WorldX<4300=>"Через вагоны    /    Зажмите ЛКМ или F",
            "06.01" when WorldX<7320=>"Через вагон-ресторан",
            "06.01" when WorldX>=14040&&WorldX<14210&&
                !Enemies.Any(e=>e.Health>0&&e.Active&&Math.Abs(e.World-WorldX)<420)=>"Передышка перед грузовым настилом",
            "06.01" when WorldX<Beta152WagonExit=>"Через хвостовые вагоны",
            "06.01" when WorldX<WagonExit-390=>"По грузовым полкам или по полу",
            "06.01"=>"К последнему тамбуру",
            "07.03" when !FirstHit=>"Вплотную к врагу    /    ЛКМ или F",
            "07.03"=>AutoMold?"Крокодил!    /    ЛКМ или F":"К багажной стойке",
            "07.06"=>InspectorObjective,
            "08.01"=>UsedGust?"Пройдите под аркой":"Расчистите проход под арку",
            _ when GateLift>0=>"Шлагбаум открыт",
            "08.03" when WorldX>=12380&&WorldX<12720&&
                !Enemies.Any(e=>e.Health>0&&Math.Abs(e.World-WorldX)<420)=>"Передышка перед последней шеренгой",
            _ when NeedFog=>Flow.Selected=="gas"?"ЛКМ или F    /    Выпустите облако":"E    /    Выберите газомёт",
            _ when WhiteMarch&&Flow.Selected=="gas"=>"Белые ходоки     "+Defeated+" / "+Enemies.Length+"    ·    ЛКМ / газ",
            _=>"Белые ходоки     "+Defeated+" / "+Enemies.Length
        };
        public bool NeedFog{
            get{
                foreach(var e in Enemies)if(e.Health>0)return e.Rising<0;
                return false;
            }
        }
    }
}
