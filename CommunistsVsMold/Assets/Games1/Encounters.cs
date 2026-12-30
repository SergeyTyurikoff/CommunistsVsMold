using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum TierStrike { None, Lob, Slam, Wave }

        public sealed partial class Foe
        {
            public const int Courier=3, Spitter=4, Brute=5;
            public const float Radius=211;
            public float World;
            public float Windup, Cooldown, Sprint, Slam, Travel;
            public float OrbTime, OrbX, OrbY, OrbSpeed, OrbVertical;
            public float MarkX, MarkY, ReturnFlash;
            public bool Returning;
            public bool PounceWindup, PounceFlight;
            public float PounceX, PounceProgress, PounceImpact;
            internal float PounceFromY;
            internal bool PounceEnabled;
            internal float PounceFromX, PounceLeft, PounceWindupSpan;
            internal bool Lob, Breaker, WindingWave;
            internal float Gravity, WaveLeft, Crest, WaveSpeed;
            internal TierStrike CrossTierStrike;
            internal float TierHandoffAt;
            internal const float WaveReach=562f, WaveRate=530f;
            internal float Prep=>WindingWave?.81f:Style==Brute?.73f:Style==Spitter?(Lob?.79f:.64f):.33f;
            internal float WarningSpan;
            internal float ChargeUp=>1-Math.Min(1,Windup/Math.Max(Prep,WarningSpan));
            internal float ArcHeight=>Math.Min(132,Math.Abs(MarkX-World)*.29f);
            internal float MouthX=>World+Direction*Math.Min(71*Scale,Math.Abs(MarkX-World)*.55f);
            internal float MouthY=>Foot-102*Scale;
            public float Rise, Hop, HopFromX, HopFromY, HopToX, HopToY, HopWait;
            internal float HopArc=372f;
            public int Knock;
            internal int Paid;
            public float Foot=>612-Rise-Hover;
            public int Direction=-1;
            public float Width=>Kind==LastKind.Shawarma?ShawarmaHalfWidth:Scale*(Cloudpants?64:Style==Brute?96:58);
            public float Top=>Foot-(Kind==LastKind.Shawarma?ShawarmaHeight:Scale*(SeedGear==3?145:SeedGear==1?178:Cloudpants?154:Style==Brute?261:Style==Courier?190:221));
            public readonly int Style;
            public int Level { get; internal set; }
            internal int AttackBonus;
            public int MaxHealth;
            public int Health;
            public float Stagger, Fall;
            internal float DeathForce=1f;
            public bool Active, Crew;
            internal bool FieldFoe, Cloudpants;
            internal float FieldDelay, FieldReadyAt = -1f, FieldFollowUpAt;
            internal readonly int PlacedX;
            public Foe(int x,int style) {
                PlacedX=x; World=x; Style=style; Health=MaxHealth=style switch{Brute=>5,Spitter or 1 or 2=>3,_=>2};
            }

            public void CancelPounce()
            {
                // KickAway can keep the current height by setting up its hop first.
                if(PounceFlight && Hop<=0 && Health>0)Rise=0;
                PounceWindup=PounceFlight=false;
                PounceX=PounceProgress=PounceImpact=PounceFromX=PounceFromY=PounceLeft=PounceWindupSpan=0;
            }
        }

        public Foe[] Enemies { get; private set; }=Array.Empty<Foe>();
        public int[] Water { get; private set; }=Array.Empty<int>();
        public float WaterFlash { get; private set; }
        public float Splatter { get; private set; }
        internal const float SprayDuration=1.14f;
        internal float SprayLeft {get;private set;}
        internal float SprayX, SprayY;
        internal int SpraySeed;
        float sprayDelay;
        int sprayAt;

        void VictorySpray(Foe e){
            if(!OnRoad||Lost||Training||Duel||!Visible(e)||Defeated<sprayAt||sprayDelay>0)return;
            SpraySeed=Chapter*47+Defeated*13+(int)e.World;
            SprayX=e.World-CameraX;
            SprayY=(e.Top+e.Foot)*.5f+CameraLift;
            SprayLeft=SprayDuration;
            sprayDelay=2.65f;
            sprayAt=Defeated+4+Math.Abs(SpraySeed%4);
        }
        public float ImpactY { get; private set; }
        const int RushPackSize=10;
        public static readonly int[] RushPoints=RushWave();
        static int[] RushWave(){
            // Three packs in staggered ranks. Leave the start and exit free.
            var points=new int[3*RushPackSize];
            for(int i=0;i<points.Length;i++)points[i]=10600+690*(i/RushPackSize)+47*(i%RushPackSize);
            return points;
        }
        internal enum RushPhase { Waiting, Approach, Windup, Lunge, Recover }
        internal sealed class RushFighter
        {
            internal float World, Travel, Until, LungeTarget;
            internal int Direction=-1;
            internal int HitDirection;
            internal bool Spent;
            internal RushPhase Phase;
            internal readonly int Row;
            internal readonly float Foot, Size;
            internal float Top=>Foot-Size;
            internal float HalfWidth=>Size*.40f;

            internal RushFighter(int index){
                World=RushPoints[index];
                Row=index%4;
                Foot=610-(index%3)*9;
                Size=128+Row*7;
            }

            internal bool SpansHeight(float foot,float playerHeight)=>foot>=Top&&foot-playerHeight<=Foot;
            internal bool Overlaps(float x,float foot,float playerHeight,float halfWidth)=>
                Math.Abs(x-World)<=HalfWidth+halfWidth&&SpansHeight(foot,playerHeight);
        }
        internal RushFighter[] RushFighters {get;private set;}=Array.Empty<RushFighter>();
        readonly float[] rushRelease=new float[RushPoints.Length/RushPackSize];

        void PrepareRush(){
            Array.Clear(rushRelease,0,rushRelease.Length);
            RushFighters=new RushFighter[RushPoints.Length];
            for(int i=0;i<RushFighters.Length;i++)RushFighters[i]=new RushFighter(i);
        }

        void ScatterRush(int i,int direction){
            RushHits[i]=Math.Max(.0001f,Time);
            RushFighters[i].HitDirection=direction;
            Scattered++;
        }

        void StepRush(float next,float priorHeight,float dt){
            // Descending onto a silhouette carries the same momentum as running into it.
            bool ramming=Mushroom&&(Math.Abs(next-WorldX)>.001f||priorHeight-Height>.001f);
            float foot=612-Height, playerHeight=205*FigureScale;
            for(int i=0;i<RushFighters.Length;i++){
                if(RushHits[i]>0)continue;
                var fighter=RushFighters[i];
                int pack=i/RushPackSize, rank=i%RushPackSize;
                if(rushRelease[pack]==0&&next>=RushPoints[pack*RushPackSize]-760)
                    rushRelease[pack]=Time;
                if(fighter.Phase==RushPhase.Waiting&&rushRelease[pack]>0&&Time>=rushRelease[pack]+(rank/3)*.17f)
                    fighter.Phase=RushPhase.Approach;
                float delta=next-fighter.World;
                switch(fighter.Phase){
                    case RushPhase.Approach:
                        fighter.Direction=delta<0?-1:1;
                        if(Math.Abs(delta)<=106){
                            if(!fighter.SpansHeight(foot,playerHeight))break;
                            fighter.Phase=RushPhase.Windup;
                            fighter.Until=Time+.32f;
                            float reach=Math.Max(0,Math.Abs(delta)-10);
                            fighter.LungeTarget=Math.Max(origin,Math.Min(goal,fighter.World+fighter.Direction*reach));
                        }else{
                            float speed=108+(rank%3)*52;
                            MoveRush(fighter,next-fighter.Direction*106,speed*dt);
                        }
                        break;
                    case RushPhase.Windup:
                        if(Time>=fighter.Until){
                            fighter.Phase=RushPhase.Lunge;
                            fighter.Until=Time+.24f;
                            fighter.Spent=false;
                        }
                        break;
                    case RushPhase.Lunge:
                        MoveRush(fighter,fighter.LungeTarget,420*dt);
                        if(Time>=fighter.Until){
                            fighter.Phase=RushPhase.Recover;
                            fighter.Until=Time+.66f+(rank%3)*.12f;
                        }
                        break;
                    case RushPhase.Recover:
                        if(Time>=fighter.Until)fighter.Phase=RushPhase.Approach;
                        break;
                }
                if(ramming&&fighter.Overlaps(next,foot,playerHeight,34)){
                    ScatterRush(i,next==WorldX?Facing:Math.Sign(next-WorldX));
                }else if(fighter.Phase==RushPhase.Lunge&&!fighter.Spent&&fighter.Overlaps(next,foot,playerHeight,22)){
                    fighter.Spent=true;
                    HurtPlayer(5,false,0,lifeFloor:Math.Min(1,Life));
                }
            }
        }

        static void MoveRush(RushFighter fighter,float target,float step){
            float move=Math.Max(-step,Math.Min(step,target-fighter.World));
            fighter.World+=move;
            fighter.Travel+=Math.Abs(move);
        }

        public bool MustClear => ShawarmaFight&&!ShawarmaWon || Id=="02.03" && Defeated<ClearGoal;
        bool aimed;
        float aimX,aimY;

        bool VerticalEncounter => Id is "05.03" or "06.01" or "07.03" or "08.03";
        float FieldRight => Id=="05.03" ? TrackStart-90f : goal-72f;

        void PrepareEncounters()
        {
            Defeated=0; Splatter=WaterFlash=0;
            Blood.Clear();ArmLineLeft=0;
            LessonHit=false;
            SprayLeft=sprayDelay=0;
            sprayAt=3+(Chapter%2);
            int[] positions=Id switch {
                "06.01"=>new[]{735,1210,1560,1880,2260,2640,2980,3290,3700,4120,
                    4580,4780,5030,5480,5810,6080,6290,6780,7120,7430,7900,8140,8380,8860,9230,9490,9870},
                "07.03"=>new[]{640,1120,1460,2050,2610,3030,3660,4020,4160,4590,5010,5210,5630,6090,6370,6740,7160,7370}, "08.01"=>new[]{690,790,925,1360},
                "08.02"=>new[]{2510,2660,2800}, "08.03"=>new[]{4410,4560,4710,5540,5720,5880,6870,7050,7220,8450,8640,8820},
                "05.02"=>new[]{2330,2620,3210,3730,4190},
                "05.03"=>new[]{5130,5480,5910,6220,6590},
                "02.02"=>new[]{1420},
                "02.03"=>new[]{4350,4890,5100,5540,6090,6430,7140,7700,8170,8610,9320},
                "02.08"=>new[]{10410,11070,11500,11900,12450,13100},
                "03.01"=>new[]{1150,1690,2230,2710},
                "03.03"=>new[]{4040,4430,4910,5490},
                "03.04"=>new[]{6480,6790,7570},
                "03.07"=>new[]{8870,9130},
                "03.13"=>new[]{13090,13370,13950,12950,13195,14095,14250},
                "04.01"=>new[]{1530,1820,2100,2470,2830},
                "04.02"=>new[]{4130,4590,5100,5500,6670,6950},
                "04.03"=>new[]{8200,8710,9100,9820,10600,11060},
                _=>Array.Empty<int>()
            };
            // Append reserves so the train's index-based ceiling drops keep their places.
            int[] reserves=Id switch{
                "05.03"=>new[]{5650,6355},
                "06.01"=>new[]{2465,6870,8250,8630},
                "07.03"=>new[]{2230,4370,5610},
                "08.03"=>new[]{6280,9220},
                _=>Array.Empty<int>()
            };
            int stock=positions.Length;
            Array.Resize(ref positions,stock+reserves.Length);
            Array.Copy(reserves,0,positions,stock,reserves.Length);
            bool field=VerticalEncounter;
            Enemies=new Foe[positions.Length];
            for(int i=0;i<positions.Length;i++){
                int x=positions[i];
                int style=(Id,x) switch{
                    ("05.03",5650) or ("06.01",2465 or 8250 or 8630) or ("07.03",2230 or 4370)=>Foe.Spitter,
                    ("05.03",6355) or ("07.03",5610)=>Foe.Courier,
                    ("05.02",3730)=>Foe.Courier, ("05.03",6220)=>Foe.Spitter, ("05.03",_)=>2,
                    ("06.01",4580 or 6080 or 7900 or 9230) or ("07.03",4020 or 6090 or 7160)=>Foe.Courier,
                    ("06.01",5480 or 7430 or 9490)=>Foe.Spitter,
                    ("06.01",6290 or 9870) or ("07.03",5010 or 7370)=>Foe.Brute,
                    ("02.02",_)=>Foe.Courier,
                    ("02.03",5100 or 7700)=>Foe.Spitter,
                    ("02.03",5540 or 6090 or 7140 or 8170 or 9320)=>Foe.Courier,
                    ("02.03",6430)=>Foe.Brute,
                    ("02.08",10410) or ("03.01",1690) or ("03.03",4910)=>Foe.Spitter,
                    ("02.08",11900)=>1,
                    ("02.08",11500 or 12450) or ("03.01",1150) or ("03.03",5490)=>Foe.Courier,
                    ("02.08",13100) or ("03.01",2230) or ("03.03",4040)=>Foe.Brute,
                    ("03.04",6790) or ("03.13",13950)=>Foe.Brute,
                    ("03.04",7570) or ("03.07",9130) or ("03.13",13370)=>Foe.Spitter,
                    ("04.01",1530) or ("04.02",5100) or ("04.03",9100)=>Foe.Spitter,
                    ("04.01",1820) or ("04.02",5500 or 6670) or ("04.03",8710 or 9820)=>Foe.Courier,
                    ("04.01",2100) or ("04.02",6950) or ("04.03",10600)=>Foe.Brute,
                    ("03.03",4430) or ("03.04",6480) or ("03.07",8870) or ("03.13",13090 or 12950 or 14095)=>Foe.Courier,
                    _=>Chapter==4?2:i%2
                };
                var enemy=Enemies[i]=new Foe(x,style);
                PrepareStrain(enemy,x);
                if((Id,x)==("06.01",8250))PrepareCloudpants(enemy);
                if((Id,x)==("06.01",6870))enemy.Strain=FoeStrain.Sapper;
                if((Id,x)==("07.03",5610))enemy.Strain=FoeStrain.Climber;
                enemy.PounceEnabled=style==Foe.Courier && (Id,x) is
                    ("04.01",1820) or ("04.02",5500) or ("04.03",8710) or ("05.02",3730) or
                    ("06.01",7900) or ("07.03",6090);
                // Mixed formations keep the old straight shot and short slam too.
                enemy.Lob|=style==Foe.Spitter&&x is 1690 or 7570 or 1530 or 9100 or 5480 or 9490;
                enemy.Breaker=style==Foe.Brute&&x is 6790 or 10600 or 6290 or 5010;
                enemy.Crew=Id=="05.03"&&x==6220;
                if(Id=="02.03"&&x==4350)enemy.Rise=148;
                int perch=x;
                if(style==Foe.Spitter)
                    foreach(var roof in ActiveCanopies)
                        if(roof.Center==perch)enemy.Rise=roof.Height;
                if(field){
                    enemy.FieldFoe=true;
                    enemy.FieldDelay=i>=stock ? .88f+(i-stock)%2*.45f : i%3*.22f;
                    enemy.Lob|=(Id,x) is ("06.01",2465) or ("07.03",4370);
                }
            }
            Water=Id switch{
                "06.01"=>new[]{960,2090,3110,4020,5150,6520,7670,8580,9760,10580,11680,12900,14000},
                "07.03"=>new[]{875,1770,2450,3210,4420,5410,6640,7630,8010,8980,9940,10700},
                "08.01"=>new[]{1020,1740},"08.02"=>new[]{2240,3230},
                "08.03"=>new[]{4210,5200,6250,7580,9330,9980,11000,12220},
                "05.01"=>new[]{610,1850}, "05.02"=>new[]{2900,4480}, "05.03"=>new[]{5080,6170,7030},
                "02.02"=>new[]{780,1660,3120,Kettle},
                "02.03"=>new[]{3950,4680,5650,7120,8740,9660},
                "02.08"=>new[]{10430,12150,13370},
                "03.01"=>new[]{690,1860,2940},
                "03.03"=>new[]{3660,4380,5690},
                "03.04"=>new[]{6530,7740},
                "03.07"=>new[]{8570,9620},
                "03.13"=>new[]{13200},
                "04.01"=>new[]{875,2620},
                "04.02"=>new[]{4550,6510},
                "04.03"=>new[]{8850,10950},
                _=>Array.Empty<int>()
            };
        }

        void AppendLineExtensionEncounters()
        {
            if(LineExtensionStart==0)return;
            var groupMembers=Id switch{
                "06.01"=>new (int, int, float)[]{
                    (10840,Foe.Courier,.25f), (11060,Foe.Spitter,.65f), (11240,1,.95f),
                    (12100,0,.25f), (12320,Foe.Brute,.65f), (12540,Foe.Courier,.95f),
                    (13300,Foe.Courier,.25f), (13520,Foe.Spitter,.65f), (13700,1,.95f),
                    (14650,Foe.Courier,.18f), (WagonBreakDeck,Foe.Spitter,.60f), (15145,Foe.Brute,1.10f)
                },
                "07.03"=>new (int, int, float)[]{
                    (8240,Foe.Courier,.25f), (8430,1,.65f),
                    (9220,0,.25f), (9430,Foe.Brute,.65f), (9600,Foe.Courier,.95f),
                    (10380,Foe.Spitter,.25f), (10540,1,.65f)
                },
                "08.03"=>new (int, int, float)[]{
                    (10260,1,0f), (10440,1,0f), (10620,1,0f),
                    (11530,1,0f), (11720,1,0f), (11910,1,0f),
                    (13170,1,.12f), (13300,1,.46f), (13500,1,.82f)
                },
                _=>Array.Empty<(int, int, float)>()
            };

            var enemies=Enemies;
            int stock=enemies.Length;
            Array.Resize(ref enemies,stock+groupMembers.Length);
            foreach(var (x,style,delay) in groupMembers){
                var e=enemies[stock++]=new Foe(x,style){
                    FieldFoe=true, FieldDelay=delay, Scale=FigureScale
                };
                if(WhiteMarch){
                    PrepareWalker(e);
                    e.WalkerAssault=delay>0;
                }
                if((Id,x)==("07.03",10380))PrepareCloudpants(e);
                if((Id,x)==("06.01",14650)){
                    e.Strain=FoeStrain.Climber;
                    e.PounceEnabled=true;
                }
                if(style==Foe.Spitter){
                    e.Lob=true;
                    foreach(var roof in ActiveCanopies)
                        if(roof.Center==x){e.Rise=roof.Height;break;}
                }
            }
            Enemies=enemies;
        }

        void EncounterStep(float dt,float next)
        {
            WaterFlash=Math.Max(0,WaterFlash-dt);
            Splatter=Math.Max(0,Splatter-dt);
            InkStep(dt);
            SprayLeft=Math.Max(0,SprayLeft-dt);
            sprayDelay=Math.Max(0,sprayDelay-dt);
            for(int i=0;i<Water.Length;i++){
                if(Water[i]==0||Math.Abs(next-Water[i])>50||Height>135||Height< -27)continue;
                if(!TryAddWater())continue;
                Water[i]=0; WaterFlash=.9f;
            }
            CrateStep(dt);
            SpoilsStep(next,dt);
            SlideSweep(next);
            foreach(var e in Enemies){
                e.HitPulse=Math.Max(0,e.HitPulse-dt);
                if(e.FieldFoe&&Id=="05.03"&&next>=TrackStart){
                    e.OrbTime=e.WaveLeft=e.Windup=e.Sprint=e.Slam=e.TacticTime=0;
                    e.Tactic=TacticPhase.Pursue;
                    if(e.Health>0)continue;
                }
                if(WaitingForLastLine(e)){
                    e.Direction=next>=e.World?1:-1;
                    if(e.Kind==LastKind.Medusa)e.World=next+CartOrbit(1,Time);
                    continue;
                }
                if(Distract(e,dt))continue;
                if(Chapter>=9&&LastEnemy(e,next,dt))continue;
                // LineEnemy handles ceiling drops and the walkers' gas and melee behavior.
                if(Chapter>=6&&LineEnemy(e,next,dt)){
                    if(e.Strain==FoeStrain.Sapper&&e.StrainTime==0)EndFieldAttack(e);
                    continue;
                }
                if(Id=="05.02"&&e==Enemies[0]&&(!Bounced||Echo>0))continue;
                if(e.Health>0&&StepArrival(e,next,dt))continue;
                // Resolve body contact on the same tier. Arrival silhouettes are still safe.
                if(ArmedMold&&e.Kind==LastKind.Plain&&e.Health>0&&!e.Dormant&&Math.Abs(next-e.World)<e.Width+40&&
                    612-Height>e.Top+6&&612-Height-201*FigureScale<e.Foot){
                    Damage(e,e.Health);
                    if(e.Health==0&&e.Strain!=FoeStrain.Parasite)Scattered++;
                }
                if(e.FieldFoe&&e.Health>0){
                    if(e.FieldReadyAt<0&&Math.Abs(next-e.World)<660f)e.FieldReadyAt=Time+e.FieldDelay;
                    if(e.FieldReadyAt<0||Time<e.FieldReadyAt)continue;
                }
                if(e.Crew&&e.Health>0){
                    // Fixed lane with a break between bursts. The warning tracks the deck.
                    e.Active|=Math.Abs(next-e.World)<795;
                    e.Stagger=Math.Max(0,e.Stagger-dt);
                    if(e.Active){
                        if(e.Cooldown!=0||!FieldAttackBusy(e,next)){
                            float phase=e.Cooldown+dt;
                            if(e.Cooldown<1.54f&&phase>=1.54f)EndFieldAttack(e);
                            e.Cooldown=phase>=3f?0:phase;
                        }
                        e.Direction=next>e.World?1:-1;
                        e.Windup=e.Cooldown>0&&e.Cooldown<.95f?.95f-e.Cooldown:0;
                        if(e.Cooldown>=.95f&&e.Cooldown<1.54f&&Height>=-27&&Height<79&&Math.Abs(next-e.World)<835)
                            HurtPlayer(e,9,true);
                    }
                    continue;
                }
                float previous=e.World, rise=e.Rise;
                bool hopping=e.Hop>0f;
                WingFlight(e,next,dt);
                EnemyStep(e,next,dt);
                if(!hopping)e.World=KeepBelowRoad(previous,e.World,rise,e.Rise-rise);
            }
            // Damage can arm a host during this pass. A hatch joins the next pass.
            if(dt>0f&&ParasiteRoad)HatchParasite(next);
        }

        void HurtPlayer(Foe e,int amount,bool canSlide) =>
            HurtPlayer(amount,canSlide,e.AttackBonus+(CommanderFor(e)!=null?2:0),e.World);
        void HurtPlayer(int amount,bool canSlide) => HurtPlayer(amount,canSlide,0);

        void HurtPlayer(int amount,bool canSlide,int attackBonus,float source=float.NaN,float lifeFloor=0)
        {
            if(hitDelay>0||Lost||RoadRam||Evaded(canSlide))return;
            DropStyle();wounds++;if(amount>=12)HeavyContact();
            if(Chapter==9)MissOrder();
            BreakChain();
            int damage=CharmGuard(Incoming(amount+attackBonus));
            Life=Math.Max(lifeFloor,Life-damage*(Duel?DuelIncomingScale:1));
            if(Life<=0&&ActiveCharm(6)&&!charmRescue){
                charmRescue=true;Life=1;MarkMove("ЗАВЕТ ИЛЬИЧА",1.3f);
            }
            ContactLoss=Lost;
            hitDelay=1;
            if(amount>=12&&!Lost&&OnRoad&&!Arena&&!RivalActive&&!Exhibition&&!Training&&Id!="03.12"&&
                (Chapter<=4||LateFieldCombat&&!Talking))ReactToHeavyHit(source);
            if(Life<=(Duel?DuelHealth*.35f:35)||amount>=12)Splatter=.44f;
        }

        const float HopDuration=.49f;
        bool TryHop(Foe e,float player)
        {
            // Couriers use the same ledges as the player. Commit to one landing per leap.
            if(e.HopWait>0 || e.Cooldown>0)return false;
            float dx=player-e.World;
            Canopy landing=null;
            foreach(var roof in ActiveCanopies){
                if(!roof.Solid)continue;
                float ahead=(roof.Center-e.World)*e.Direction;
                if(ahead< -30 || ahead>410 || ahead>Math.Abs(dx)+55 ||
                   roof.Height>e.Rise+155 || (roof.Height==e.Rise&&roof.Contains(e.World)))continue;
                if(Height==0 && Math.Abs(dx)<355)continue;
                bool occupied=false;
                foreach(var other in Enemies){
                    if(other==e||other.Health<=0)continue;
                    if((other.Rise==roof.Height&&roof.Contains(other.World)) ||
                       (other.Hop>0&&other.HopToX==roof.Center)){occupied=true;break;}
                }
                if(occupied)continue;
                if(landing==null || Math.Abs(roof.Center-player)<Math.Abs(landing.Center-player))landing=roof;
            }
            if(landing==null && (e.Rise==0 || (Math.Abs(dx)<80 && Math.Abs(e.Rise-Height)<55)))return false;
            e.Hop=HopDuration;
            e.HopFromX=e.World; e.HopFromY=e.Rise;
            e.HopToX=landing?.Center??(e.World+Math.Sign(dx)*Math.Min(Math.Abs(dx),262));
            e.HopToY=landing?.Height??0;
            return true;
        }

        void StepSpore(Foe e,float player,float dt)
        {
            e.ReturnFlash=Math.Max(0,e.ReturnFlash-dt);
            if(e.OrbTime<=0)return;
            e.OrbTime=Math.Max(0,e.OrbTime-dt);
            float next=e.OrbX+dt*e.OrbSpeed;
            if(e.Gravity>0f&&SporeHitsStationEdge(e,next,dt))return;
            if(e.FieldFoe&&!e.Returning&&FieldSporeHitsCover(e,next,dt)){
                e.OrbTime=0f;
                return;
            }
            e.OrbX=next;
            e.OrbY=SporeYAt(e,dt);
            e.OrbVertical+=e.Gravity*dt;
            float floor=RoadSupport(e.OrbX);
            if(e.Gravity>0&&e.OrbY>=611-floor){
                SmashAt(e.OrbX,601-floor,46,Math.Sign(e.OrbSpeed));
                e.OrbTime=0;
                return;
            }
            SmashAt(e.OrbX,e.OrbY,10,Math.Sign(e.OrbSpeed));
            if(e.Returning){
                if(Math.Abs(e.World-e.OrbX)<24 && Math.Abs(e.Foot-102*e.Scale-e.OrbY)<30){
                    e.OrbTime=0;
                    if(e.Health>0)Damage(e,2);
                }
                return;
            }
            if(Math.Abs(player-e.OrbX)>=42 || Math.Abs(612-102*FigureScale-Height-e.OrbY)>=94*FigureScale || Sliding)return;
            if((Dashing||RoadRam) && e.Health>0){
                e.Returning=true;
                e.ReturnFlash=.54f;
                LaunchSpore(e,e.World,e.Foot-102*e.Scale,780);
            }else{
                e.OrbTime=0;
                HurtPlayer(e,8,true);
            }
        }

        static float SporeYAt(Foe e,float time)=>e.OrbY+time*(e.OrbVertical+.5f*e.Gravity*time);

        static bool SporeSurfaceContact(Foe e,float start,float end,float surfaceY,out float time){
            time=start;
            float above=surfaceY-SporeYAt(e,start);
            if(above<=0f)return true;
            if(SporeYAt(e,end)<surfaceY)return false;
            float speed=e.OrbVertical+e.Gravity*start;
            float impactSpeed=(float)Math.Sqrt(speed*speed+2f*e.Gravity*above);
            float fallTime=speed>=0f?2f*above/(impactSpeed+speed):(impactSpeed-speed)/e.Gravity;
            time=Math.Min(end,start+fallTime);
            return true;
        }

        bool SporeHitsStationEdge(Foe e,float next,float dt){
            bool leaving=TryStationPitExit(e.OrbX,next,out float edge);
            if(!leaving&&(RoadSupport(e.OrbX)<0f||!TryStationPitExit(next,e.OrbX,out edge)))return false;

            float edgeTime=dt*(edge-e.OrbX)/(next-e.OrbX);
            float floor=leaving?PitBottom:0f;
            float impactY=601f-floor;
            if(!SporeSurfaceContact(e,0f,edgeTime,611f-floor,out float impactTime)){
                floor=leaving?0f:PitBottom;
                if(!SporeSurfaceContact(e,edgeTime,dt,611f-floor,out impactTime))return false;
                // A spore below the upper road strikes the vertical face at its current height.
                impactY=impactTime==edgeTime?SporeYAt(e,edgeTime):601f-floor;
            }
            e.OrbX=impactTime==edgeTime?edge:e.OrbX+e.OrbSpeed*impactTime;
            e.OrbY=SporeYAt(e,impactTime);
            SmashAt(e.OrbX,impactY,46,Math.Sign(e.OrbSpeed));
            e.OrbTime=0f;
            return true;
        }

        static void LaunchSpore(Foe e,float x,float y,float speed)
        {
            float dx=x-e.OrbX,dy=y-e.OrbY;
            float d=Math.Max(1,(float)Math.Sqrt(dx*dx+dy*dy));
            e.OrbSpeed=dx/d*speed;
            e.OrbVertical=dy/d*speed;
            e.Gravity=0; // Reflected shots always fly straight back.
            if(e.Lob&&!e.Returning&&Math.Abs(dx)>95){
                float flight=d/speed;
                e.Gravity=8*e.ArcHeight/(flight*flight);
                e.OrbVertical-=.5f*e.Gravity*flight;
            }
            e.OrbTime=2.2f;
        }

        const float TierHandoff = .18f;
        const float TierLaneMargin = 125f;

        static bool NearTierLane(float player,float from,float to) =>
            player>=Math.Min(from,to)-TierLaneMargin && player<=Math.Max(from,to)+TierLaneMargin;

        bool CanStartTierStrike(TierStrike strike,float player)
        {
            if(strike==TierStrike.None)return true;
            foreach(var other in Enemies){
                var previous=other.CrossTierStrike;
                if(previous==TierStrike.None || (strike==TierStrike.Lob)==(previous==TierStrike.Lob))continue;
                if(TierStrikeNear(other,player))return false;
            }
            return true;
        }

        bool TierStrikeNear(Foe e,float x)
        {
            // A launched hazard can still cross the landing lane after its owner dies.
            if(e.CrossTierStrike==TierStrike.Lob && e.OrbTime>0 && !e.Returning &&
                NearTierLane(x,e.OrbX,e.OrbX+e.OrbSpeed*e.OrbTime))return true;
            if(e.CrossTierStrike==TierStrike.Wave && e.WaveLeft>0 &&
                NearTierLane(x,e.Crest,e.Crest+e.WaveSpeed*e.WaveLeft))return true;

            if(e.Health<=0 || (e.Windup<=0 && Time>=e.TierHandoffAt))return false;
            return e.CrossTierStrike switch{
                TierStrike.Lob=>NearTierLane(x,e.World,e.MarkX),
                TierStrike.Wave=>NearTierLane(x,e.World,e.World+e.Direction*Foe.WaveReach),
                TierStrike.Slam=>Math.Abs(x-e.World)<=Foe.Radius+TierLaneMargin,
                _=>false
            };
        }

        const float PounceWindupTime=.56f, PounceFlightTime=.38f, PounceRecoveryTime=.25f;
        const float PounceReach=390f, PounceRadius=76f, PounceArc=440f;

        bool TryStartPounce(Foe e,float player,float distance)
        {
            bool parasite=e.Strain==FoeStrain.Parasite;
            float reach=parasite?ParasitePounceReach:PounceReach+(e.Rise>0?108:0);
            if(!e.PounceEnabled || !OnRoad || Arena || Training || Duel || Lost ||
                e.Kind!=LastKind.Plain || e.Walker || e.Ceiling || e.Crew || e.Dormant ||
                e.TacticRole>TacticRank.Regular || e.Tactic!=TacticPhase.Pursue ||
                e.Cooldown>0 || e.Windup>0 || e.Sprint>0 || e.Rise<0 || e.Rise>345 || e.DeckFalling ||
                distance>reach || Height!=0 || !GroundedAt(player) || !Visible(e) || Hidden(e))
                return false;

            if(LateCombatRoute&&(!LateFieldCombat||Talking||!parasite&&distance<108))return false;
            if(FieldAttackBusy(e,player))return false;
            float target=Math.Max(origin,Math.Min(e.FieldFoe ? FieldRight : goal,player));
            if(RoadWaveFoe(e)&&!WavePounceRoute(e,target))return false;
            // A marked landing needs a continuous stretch of road.
            if(TryStationPitExit(target,e.World,out _)||TryStationPitExit(e.World,target,out _)||
                StationPitOpen&&Math.Min(e.World,target)<PitLeft&&Math.Max(e.World,target)>PitRight)return false;
            foreach(var other in Enemies){
                if(TierStrikeNear(other,target))return false;
                if(other.Health<=0)continue;
                if(other.PounceWindup||other.PounceFlight||other.PounceImpact>0&&NearTierLane(target,other.PounceX,other.PounceX))return false;
                if(other.Style==Foe.Brute && (other.Slam>0 || other.Windup>0&&!other.WindingWave) &&
                    NearTierLane(target,other.World-Foe.Radius,other.World+Foe.Radius))return false;
                if((LateFieldCombat||other.TacticRole>TacticRank.Regular) && other.Tactic is (TacticPhase.Windup or TacticPhase.Impact) &&
                    NearTierLane(target,other.TacticLeft,other.TacticRight))return false;
            }

            e.Direction=target>=e.World?1:-1;
            e.PounceFromX=e.World;e.PounceFromY=e.Rise;
            e.PounceX=target;
            e.PounceLeft=e.PounceWindupSpan=(parasite?ParasitePounceWindup:PounceWindupTime)*WarningScale;
            e.PounceProgress=0;
            e.PounceWindup=true;
            return true;
        }

        bool WavePounceRoute(Foe e,float target)
        {
            float left=target-PounceRadius-44f, right=target+PounceRadius+44f;
            bool retreat=(left>=origin && RoadSupport(left)==0 && !TryStationPitExit(left,target,out _)) ||
                (right<=goal && RoadSupport(right)==0 && !TryStationPitExit(right,target,out _));
            return retreat && ChaseHopClear(ActiveCanopies,e.Rise,new ChaseHop(e.World,target),PounceArc);
        }

        bool PounceBlocks(float from,float to)
        {
            foreach(var e in Enemies)
                if(e.Health>0 && (e.PounceWindup || e.PounceFlight || e.PounceImpact>0) &&
                    NearTierLane(e.PounceX,from,to))return true;
            return false;
        }

        bool PounceBlocksTierStrike(Foe e,float player,bool wave)
        {
            if(e.Style==Foe.Brute)
                return wave?PounceBlocks(e.World,e.World+e.Direction*Foe.WaveReach):
                    PounceBlocks(e.World-Foe.Radius,e.World+Foe.Radius);
            return e.Style==Foe.Spitter && e.Lob && PounceBlocks(e.World,player);
        }

        bool PounceBlocksTactic(Foe e,float player,float distance)
        {
            if(e.TacticRole<=TacticRank.Regular || e.Tactic!=TacticPhase.Pursue || e.Rise>0 || e.Cooldown>0)
                return false;
            var attack=TacticAttack(e.TacticRole);
            if(distance>attack.Reach || Height>=attack.HeightLimit+24)return false;

            // Match the endpoints in StartTacticAttack before it commits to a warning.
            int direction=player>=e.World?1:-1;
            var (from,to)=e.TacticRole switch{
                TacticRank.Ring=>(e.World-attack.Reach,e.World+attack.Reach),
                TacticRank.Wave=>(e.World+direction*28,e.World+direction*attack.Reach),
                TacticRank.Mark=>(player-88,player+88),
                _=>(e.World-direction*46,e.World+direction*attack.Reach)
            };
            return PounceBlocks(Math.Max(origin,Math.Min(from,to)),Math.Min(goal,Math.Max(from,to)));
        }

        void StepPounce(Foe e,float player,float dt)
        {
            bool parasite=e.Strain==FoeStrain.Parasite;
            float flight=parasite?ParasitePounceFlight:PounceFlightTime;
            if(e.PounceImpact>0){
                e.PounceImpact=Math.Max(0,e.PounceImpact-dt);
                e.PounceProgress=1-e.PounceImpact/PounceRecoveryTime;
                if(e.PounceImpact==0)e.CancelPounce();
                return;
            }
            if(e.PounceWindup){
                if(dt<e.PounceLeft){
                    e.PounceLeft-=dt;
                    e.PounceProgress=1-e.PounceLeft/e.PounceWindupSpan;
                    return;
                }
                dt-=e.PounceLeft;
                e.PounceWindup=false;
                e.PounceFlight=true;
                e.PounceLeft=flight;
            }

            e.PounceLeft=Math.Max(0,e.PounceLeft-dt);
            float t=1-e.PounceLeft/flight;
            e.PounceProgress=t;
            e.World=e.PounceFromX+(e.PounceX-e.PounceFromX)*t;
            e.Rise=(1-t)*(e.PounceFromY+(parasite?ParasitePounceArc:PounceArc)*t);
            if(e.PounceLeft>0)return;

            e.World=e.PounceX;
            e.Rise=RoadSupport(e.World);
            e.PounceFlight=false;
            e.PounceProgress=0;
            e.PounceImpact=PounceRecoveryTime;
            e.Cooldown=1.25f;
            EndFieldAttack(e);
            if(Math.Abs(player-e.PounceX)<=PounceRadius && e.Rise==0 && Height==0 && GroundedAt(player))
                HurtPlayer(e,parasite?6:LateFieldCombat&&!Talking?12:8,parasite);
        }

        void StepFoeHop(Foe e,float dt){
            if(e.PounceEnabled)e.CancelPounce();
            if(e.Hop==HopDuration)ChooseWaveLanding(e);
            float start=1-e.Hop/HopDuration;
            e.Hop=Math.Max(0,e.Hop-dt);
            float t=1-e.Hop/HopDuration;
            float next=e.HopFromX+(e.HopToX-e.HopFromX)*t;
            float progress=t-start;
            float rise=(e.HopToY-e.HopFromY+e.HopArc*(1f-2f*start))*progress;
            e.World=KeepBelowRoad(e.World,next,e.Rise,rise,-e.HopArc*progress*progress);
            e.Rise=e.HopFromY+(e.HopToY-e.HopFromY)*t+e.HopArc*t*(1-t);
            if(e.Hop==0){e.Rise=e.HopToY;e.HopWait=.35f;e.HopArc=372f;}
        }

        void EnemyStep(Foe e,float player,float dt)
        {
            e.Fall=Math.Max(0,e.Fall-dt);
            bool incoming=(e.FieldFoe||RoadWaveFoe(e))&&e.OrbTime>0&&!e.Returning;
            StepSpore(e,player,dt);
            if(incoming&&(e.OrbTime<=0||e.Returning))EndFieldAttack(e);
            // Once launched, a ground wave can outlive its owner. Sweep even at 15 fps.
            if(e.WaveLeft>0)StepGroundWave(e,player,dt);
            if(StepEarlySkywayFoe(e,player,dt))return;
            if(StepStationPitFoe(e,player,dt))return;
            if(e.Health==0){
                if(e.Strain==FoeStrain.Explosive)e.StrainFlash=Math.Max(0,e.StrainFlash-dt);
                if(e.PounceEnabled)e.CancelPounce();
                return;
            }
            float d=player-e.World, distance=Math.Abs(d);
            e.Active |= distance<825;
            if(!e.Active)return;
            e.Stagger=Math.Max(0,e.Stagger-dt);
            e.Cooldown=Math.Max(0,e.Cooldown-dt);
            e.HopWait=Math.Max(0,e.HopWait-dt);
            if(e.Hop>0){StepFoeHop(e,dt);return;}
            if(e.Strain==FoeStrain.Parasite&&!ParasiteRoad){e.CancelPounce();return;}
            if(e.PounceWindup || e.PounceFlight || e.PounceImpact>0){
                StepPounce(e,player,dt);
                return;
            }
            if(e.Stagger>0)return;
            if(e.Strain==FoeStrain.Parasite){
                StepParasite(e,player,d,distance,dt);
                return;
            }
            if(e.Strain==FoeStrain.Sniper){
                StepSniper(e,player,d,distance,dt);
                return;
            }
            if(e.Rise>0&&e.PounceEnabled&&TryStartPounce(e,player,distance))return;
            bool onWavePerch=WavePerchAttack(e,player);
            if(onWavePerch&&e.Style==Foe.Courier)return;
            if(!onWavePerch&&(DoubleEnabled||e.FieldFoe)&&ChaseTier(e,player,dt))return;
            if(e.Strain!=FoeStrain.None&&
                (e.Strain!=FoeStrain.Sapper||e.StrainTime>0||!FieldAttackBusy(e,player))&&
                StepStrain(e,player,d,distance,dt)){
                if(e.Strain==FoeStrain.Sapper&&e.StrainTime==0)EndFieldAttack(e);
                return;
            }
            if(TryStartPounce(e,player,distance) || PounceBlocksTactic(e,player,distance))return;
            if(StepTactics(e,player,dt))return;

            if(e.Windup>0){
                e.Windup=Math.Max(0,e.Windup-dt);
                if(e.Windup>0)return;
                EndFieldAttack(e);
                if(e.CrossTierStrike!=TierStrike.None)e.TierHandoffAt=Time+TierHandoff;
                if(e.Style==Foe.Spitter){
                    e.OrbX=e.MouthX;
                    e.OrbY=e.MouthY;
                    e.Returning=false;
                    LaunchSpore(e,e.MarkX,e.MarkY,435);
                    e.Cooldown=e.Reinforcement?1.38f:1.88f;
                }else if(e.Style==Foe.Brute){
                    e.Slam=.29f;
                    SmashAt(e.World,e.Foot-18,144,e.Direction);
                    if(e.WindingWave){
                        e.WindingWave=false;
                        e.WaveLeft=Foe.WaveReach/Foe.WaveRate;
                        e.Crest=e.World;
                        e.WaveSpeed=e.Direction*Foe.WaveRate;
                    }else if(distance<=Foe.Radius&&Math.Abs(Height-e.Rise)<49)HurtPlayer(e,16,false);
                    e.Cooldown=1.6f;
                }else{
                    e.Sprint=.46f;
                    e.Cooldown=1.55f;
                }
            }
            e.Slam=Math.Max(0,e.Slam-dt);
            if(e.Slam>0)return;
            if(e.Sprint>0){
                SmashAt(e.World,e.Foot-45,37,e.Direction);
                e.Sprint=Math.Max(0,e.Sprint-dt);
                float next=Math.Max(origin,Math.Min(e.FieldFoe ? FieldRight : goal,e.World+e.Direction*610*dt));
                e.World=KeepBelowRoad(e.World,next,e.Rise,0f);
                e.Travel+=610*dt;
                if(Math.Abs(player-e.World)<63&&Math.Abs(Height-e.Rise)<67)HurtPlayer(e,12,true);
                return;
            }
            e.Direction=d>0?1:-1;
            bool shooter=e.Style==Foe.Spitter, heavy=e.Style==Foe.Brute, fast=e.Style==Foe.Courier;
            // Keep ranged enemies on screen when passed, including on the mandatory clear route.
            if(!e.FieldFoe&&!e.Pursuer&&fast&&TryHop(e,player))return;
            float range=onWavePerch||e.FieldFoe&&e.Rise>0?565:d>0?240:e.Rise>0?800:655;
            bool onRoadFloor=e.Rise==RoadSupport(e.World);
            bool pitLeader=HasStationPit&&e.PackLeader&&WithinStationPit(e.World);
            bool wave=(e.Breaker||pitLeader)&&onRoadFloor&&distance>210&&distance<510&&Visible(e);
            bool sprint=fast&&e.Rise==0&&(!e.PounceEnabled&&distance<355||LateFieldCombat&&distance<108);
            if(onWavePerch&&shooter)e.Lob=true;
            if(e.Cooldown<=0 && (wave||(shooter&&distance<=range&&(!e.FieldFoe||Visible(e)))||(heavy&&distance<177)||sprint) &&
                !FieldAttackBusy(e,player)){
                TierStrike strike=shooter&&e.Lob?TierStrike.Lob:
                    heavy&&onRoadFloor?(wave?TierStrike.Wave:TierStrike.Slam):TierStrike.None;
                if(CanStartTierStrike(strike,player) && !PounceBlocksTierStrike(e,player,wave)){
                    e.CrossTierStrike=strike;
                    e.WindingWave=wave;
                    if(shooter){
                        e.MarkX=player;
                        e.MarkY=612-102*FigureScale-Height;
                    }
                    e.Windup=e.WarningSpan=e.Prep*WarningScale;
                    return;
                }
            }
            bool waveSupport=RoadWaveFoe(e)&&FieldAttackBusy(e,player);
            float stop=shooter?range-50:heavy?93:waveSupport?TacticSupportGap:53;
            if(e.Rise>0){
                if(!shooter&&!heavy&&distance<68&&Math.Abs(Height-e.Rise)<62&&!FieldAttackBusy(e,player))
                    HurtPlayer(e,8,true);
                return;
            }
            if(distance>stop){
                float speed=fast?333:distance>640||d>357?286:heavy?90:shooter?156:109+e.Style*24;
                if(e.Wave)speed*=PackSpeed;
                float next=e.World+e.Direction*speed*dt;
                if(e.FieldFoe)next=Math.Max(origin,Math.Min(FieldRight,next));
                e.Travel+=Math.Abs(next-e.World);
                e.World=next;
            }
            if(!heavy&&!shooter&&distance<68&&Math.Abs(Height-e.Rise-e.Hover)<62&&!FieldAttackBusy(e,player)){
                float life=Life;
                HurtPlayer(e,fast?8:10,true);
                if(Life<life&&RoadWaveFoe(e))EndFieldAttack(e);
            }
        }

        void StepGroundWave(Foe e,float player,float dt){
            float old=e.Crest;
            float next=old+e.WaveSpeed*Math.Min(dt,e.WaveLeft);
            e.WaveLeft=Math.Max(0,e.WaveLeft-dt);
            bool wall=TryStationPitExit(old,next,out float edge);
            e.Crest=wall?edge:next;
            SmashAt(e.Crest,590-RoadSupport(e.Crest),46,Math.Sign(e.WaveSpeed));

            float floor=RoadSupport(e.Crest);
            float playerFloor=RoadSupport(player);
            float from=old,to=e.Crest;
            if(RoadSupport(old)==0f&&TryStationPitExit(e.Crest,old,out edge)){
                if(playerFloor==0f){
                    to=edge;
                    floor=0f;
                }else from=edge;
            }
            if(playerFloor==floor&&Height-floor<55&&player>=Math.Min(from,to)-39&&player<=Math.Max(from,to)+39){
                e.WaveLeft=0f;
                HurtPlayer(e,10,false);
            }
            if(wall)e.WaveLeft=0f;
        }

        public bool AimFire(float x,float y)
        {
            if(PanelOpen||x<0||x>=1280||y<76||y>=622||float.IsNaN(x+y))return false;
            aimX=x; aimY=y-CameraLift; aimed=true;
            try{return Input(Mounted?"weapon":"fire");}
            finally{aimed=false;}
        }

        internal float StickAimY => (Mounted?407:612-166*FigureScale)-Height+CameraLift;
        internal float LaunchY => Mounted?407-Height:612-Height-FigureScale*(Tracking?166:Flow.Selected=="pistol"?198:Flow.Selected=="mosin"?162:157);
        // Intersect the cursor ray with a character's on-screen silhouette.
        bool InLine(float center,float halfWidth,float top,float slope=0,float bottom=612)
        {
            if(!aimed&&slope==0)return (center-X)*Facing>=-18;
            float dx=aimed?aimX-X:Facing,dy=aimed?aimY-LaunchY:0;
            if(slope!=0)(dx,dy)=(dx-dy*slope,dy+dx*slope);
            if(Math.Abs(dx)<.1f)return Math.Abs(center-X)<=halfWidth && (dy>=0?LaunchY<=bottom:LaunchY>=top);
            float a=(center-halfWidth-X)/dx,b=(center+halfWidth-X)/dx;
            float near=Math.Max(0,Math.Min(a,b)),far=Math.Max(a,b);
            if(far<near)return false;
            float y1=LaunchY+dy*near,y2=LaunchY+dy*far;
            return Math.Max(y1,y2)>=top&&Math.Min(y1,y2)<=bottom;
        }

        static bool ClipShotAxis(float start,float direction,float min,float max,ref float near,ref float far)
        {
            if(direction==0)return start>=min&&start<=max;
            float a=(min-start)/direction,b=(max-start)/direction;
            near=Math.Max(near,Math.Min(a,b));
            far=Math.Min(far,Math.Max(a,b));
            return near<=far;
        }

        float ShotEntry(float dx,float dy,float center,float halfWidth,float top,float bottom)
        {
            float near=0,far=float.PositiveInfinity;
            return ClipShotAxis(X,dx,center-halfWidth,center+halfWidth,ref near,ref far)&&
                ClipShotAxis(LaunchY,dy,top,bottom,ref near,ref far)?near:float.PositiveInfinity;
        }

        bool HumanRoadCombat=>OnRoad&&(Chapter is >=2 and <=10)&&!ShawarmaFight&&!Arena&&!ArmedMold&&!RivalActive&&!Exhibition;
        bool RifleRoadCombat=>OnRoad&&(Chapter is >=2 and <=10 or 12)&&!RivalActive&&!Exhibition;
        bool OrdinaryRoadFoe(Foe e)=>e.Style!=Foe.Brute&&e.Strain==FoeStrain.None&&
            e.TacticRole<=TacticRank.Regular&&!e.PackLeader&&!e.Cloudpants&&!e.Crew&&!e.Walker&&
            !e.Dormant&&!Protected(e)&&e!=vaultMimic;

        static float RifleTargetTop(Foe e)=>e.Ceiling?e.Foot-197*e.Scale:e.Kind switch{
            LastKind.Dumpling=>e.Foot-(e.MaxHealth==2?93:122)*e.Scale,
            LastKind.Lizard=>e.Foot-213*e.Scale,
            LastKind.Hood=>e.Foot-179*e.Scale,
            _=>e.Top
        };

        bool RifleHeadHit(Foe e,float center,float dx,float dy,float top,float foot)
        {
            if(e.Kind is not (LastKind.Plain or LastKind.Dumpling or LastKind.Lizard or LastKind.Hood)||!OrdinaryRoadFoe(e))return false;
            // Ceiling enemies hang upside down, with the head at the lower end of the sprite.
            float neck=top+(foot-top)*(e.Ceiling?.75f:.25f);
            float headTop=e.Ceiling?neck:top,headBottom=e.Ceiling?foot:neck;
            float bodyTop=e.Ceiling?top:neck,bodyBottom=e.Ceiling?neck:foot;
            float headWidth=e.Width*.55f;
            // At point-blank range the muzzle can overlap a taller opponent's head.
            // If the cursor is on the sprite, use the actual point the player picked.
            if(Math.Abs(aimX-center)<=e.Width&&aimY>=top&&aimY<=foot)
                return aimY>=headTop&&aimY<=headBottom&&Math.Abs(aimX-center)<=headWidth;
            float head=ShotEntry(dx,dy,center,headWidth,headTop,headBottom);
            return head<float.PositiveInfinity&&head<=ShotEntry(dx,dy,center,e.Width,bodyTop,bodyBottom);
        }

        public bool Visible(Foe e)=>e.World-CameraX>=-70 && e.World-CameraX<=1350;
        public Foe Nearest {
            get {
                Foe pick=null;
                foreach(var e in Enemies)
                    if(e.Health>0&&!WaitingForLastLine(e)&&!Entering(e)&&Visible(e)&&(pick==null||Math.Abs(e.World-WorldX)<Math.Abs(pick.World-WorldX)))pick=e;
                return pick;
            }
        }
        public bool CanHit{
            get {
                var e=Nearest;
                return StunLeft<=0&&OnRoad&&e!=null&&e.World>=CameraX&&e.World-CameraX<1280&&Math.Abs(e.World-WorldX)<RoadReach&&
                    e.Foot-99*e.Scale+CameraLift>=76&&e.Foot-99*e.Scale+CameraLift<622;
            }
        }
        // One damage event per victim, even where two outer rays overlap.
        public int RoadPower => PowerBonus+(Flow.Selected=="mosin"?(Mastered?3:2):1);
        internal int RoadReach=>RivalActive||ArmedMold?1150:Flow.Selected switch {
            "obrez" when HumanRoadCombat=>380,
            "obrez" when EarlyControls=>480,"obrez" when Chapter>=4=>760,"pistol"=>880,"mosin"=>1100,"maxim"=>980,_=>800
        };
        public int RoadPowerAt(Foe e)=>RoadPower+((Chapter>=4||HumanRoadCombat&&e.Kind==LastKind.Plain&&!e.Ceiling&&OrdinaryRoadFoe(e))&&
            !ArmedMold&&Flow.Selected=="obrez"&&
            !e.Walker&&!e.Crew&&(e.Kind is LastKind.Plain or LastKind.Hood or LastKind.Lizard or LastKind.Dumpling)&&
            Math.Abs(e.World-WorldX)<230?1:0);
        public float ShotHold => (Flow.Selected switch {
            "pistol" when EarlyControls||Arena=>Mastered?.26f:.34f,
            "pistol"=>Mastered?.15f:.18f,
            "mosin"=>.31f,
            _=>.205f
        })*AttackInterval;
        public const float Spread=.14f;
        const float CloseFanSpread=.22f;

        // Checkpoints restore the start of the encounter, including full magazines.
        // Ammo is the separate station supply bonus.
        readonly Dictionary<string,int> magazineRounds=new Dictionary<string,int>(StringComparer.Ordinal);
        string reloadItem;
        float reloadLeft;
        internal int MagazineCapacity => CanUseGear&&(!ArmedMold||Chapter==12)&&
            (OnRoad||Arena||Id=="02.09"||Id=="03.04"&&Flow.Selected=="mosin")
            ? WeaponClip(Flow.Selected)
            : 0;
        internal int MagazineRounds => MagazineCapacity==0?0:
            magazineRounds.TryGetValue(Flow.Selected,out int rounds)?rounds:MagazineCapacity;
        float ReloadTime => (Flow.Selected switch { "pistol"=>.76f, "mosin"=>1.02f, "maxim"=>1.8f, "conductor"=>1.32f, _=>.85f })*(Chapter==12?.58f:1f)*(Commune&&!ArmedMold?.93f:1f);
        public bool Reloading => reloadItem==Flow.Selected&&MagazineCapacity>0;
        internal float ReloadProgress => Reloading?1-reloadLeft/reloadDuration:0;
        internal bool CanReload => !Lost&&!Flow.Done&&!ShawarmaWon&&StunLeft<=0&&!PanelOpen&&!DraftOpen&&!Switching&&!Reloading&&MagazineRounds<MagazineCapacity;
        bool RoundReady => MagazineCapacity==0||(!Reloading&&MagazineRounds>0);

        void StartReload()
        {
            reloadItem=Flow.Selected;
            reloadLeft=reloadDuration=ReloadTime*(pouchHits==3&&KitActive(PouchId)?.8f:1f);
            pouchHits=0;
            burst=0;
        }

        void CancelReload()
        {
            reloadItem=null;
            reloadLeft=0;
        }

        void ReloadStep(float dt)
        {
            if(!Reloading){
                CancelReload();
                if(!Switching&&MagazineCapacity>0&&MagazineRounds==0)StartReload();
                return;
            }
            AdvanceReload(dt);
        }

        void AdvanceReload(float dt)
        {
            reloadLeft-=dt;
            if(reloadLeft>0)return;
            magazineRounds[reloadItem]=MagazineCapacity;
            CancelReload();
        }

        void SpendRound()
        {
            if(MagazineCapacity==0)return;
            if(KitActive(PouchId)&&pouchHits<3){
                pouchHits=HitTarget?pouchHits+1:0;
                if(pouchHits==3)MarkMove("ПОДСУМОК  ·  ПЕРЕЗАРЯДКА −20%",1.1f);
            }
            int remaining=MagazineRounds-1;
            magazineRounds[Flow.Selected]=remaining;
            if(remaining==0)StartReload();
        }

        internal const float LessonTargetX=1010;
        internal bool LessonHit {get;private set;}
        void RoadShot()
        {
            // Both the opening shot and each queued shot in a burst use this path.
            if(!RoundReady)return;
            if(EngineShot()){
                SpendRound();
                return;
            }
            Foe primary=null;
            Foe aimedNearest=aimed?Nearest:null;
            bool fan=Flow.Selected=="obrez", rifle=Flow.Selected=="mosin", pierce=ArmedMold||rifle;
            bool humanRoad=HumanRoadCombat;
            bool closeFan=humanRoad&&fan, precisePistol=humanRoad&&Flow.Selected=="pistol";
            bool aimedRifle=rifle&&aimed&&RifleRoadCombat;
            float dx=aimed?aimX-X:Facing,dy=aimed?aimY-LaunchY:0f;
            if(dx==0&&dy==0)dx=Facing;
            float primaryDistance=float.PositiveInfinity;
            int headshots=0;
            foreach(var e in Enemies){
                if(e.Health<=0||WaitingForLastLine(e)||Entering(e)||!Visible(e)||Math.Abs(e.World-WorldX)>RoadReach)continue;
                float center=e.World-CameraX;
                // In the race the rider sits above the wheels, the roadside bandits are smaller.
                bool cart=e.Kind==LastKind.Medusa;
                float top=cart?269:Mounted?444:e.Kind==LastKind.King?e.Foot-450*e.Scale:
                    e.Kind==LastKind.Chief?e.Foot-311*e.Scale:aimedRifle?RifleTargetTop(e):e.Top;
                float foot=cart?550:e.Foot, half=cart?75:e.Width;
                float distance=Math.Abs(e.World-WorldX);
                if(closeFan||precisePistol||aimedRifle){
                    float entry=ShotEntry(dx,dy,center,half,top,foot);
                    if(entry==float.PositiveInfinity){
                        if(!closeFan)continue;
                        float spreadX=dy*CloseFanSpread,spreadY=dx*CloseFanSpread;
                        if(ShotEntry(dx-spreadX,dy+spreadY,center,half,top,foot)==float.PositiveInfinity&&
                           ShotEntry(dx+spreadX,dy-spreadY,center,half,top,foot)==float.PositiveInfinity)continue;
                    }
                    if(precisePistol)distance=entry;
                }else if(!InLine(center,half,top,0,foot) && !(fan&&(InLine(center,half,top,Spread,foot)||
                    InLine(center,half,top,-Spread,foot))))continue;
                if(distance<primaryDistance){primary=e;primaryDistance=distance;}
                if(aimedRifle&&RifleHeadHit(e,center,dx,dy,top,foot)){
                    Damage(e,e.Health,weapon:true,headshot:true);
                    if(e.Health==0)headshots++;
                }else if(fan||pierce)RoadHit(e,aimedNearest);
            }
            if(primary==null&&TitanShot())return;
            if(primary!=null&&!fan&&!pierce)RoadHit(primary,aimedNearest);
            float target=X+Facing*(EarlyControls||closeFan?RoadReach:1300);
            if(primary!=null)target=precisePistol?X+dx*primaryDistance:primary.World-CameraX;
            float rushEntry=float.PositiveInfinity;
            if(Id=="03.12"){
                float maxEntry=RoadReach/(float)Math.Sqrt(dx*dx+dy*dy);
                for(int i=0;i<RushFighters.Length;i++){
                    var fighter=RushFighters[i];
                    float cx=fighter.World-CameraX;
                    if(RushHits[i]>0||cx+fighter.HalfWidth<0||cx-fighter.HalfWidth>=1280)continue;
                    float entry=ShotEntry(dx,dy,cx,fighter.HalfWidth,fighter.Top,fighter.Foot);
                    if(entry>maxEntry)continue;
                    ScatterRush(i,Facing);
                    rushEntry=Math.Min(rushEntry,entry);
                }
                if(rushEntry<float.PositiveInfinity)target=X+dx*rushEntry;
            }
            // Optional painted target. It does not absorb pellets or gate the lesson.
            if(Training&&!LessonHit&&Math.Abs(LessonTargetX-WorldX)<=RoadReach
                &&(aimed||Math.Abs(LaunchY-516)<=43)&&InLine(LessonTargetX-CameraX,38,473,0,559))
                LessonHit=true;
            Emit(X,target,primary!=null||rushEntry<float.PositiveInfinity);
            SpendRound();
            if(rushEntry<float.PositiveInfinity)ImpactY=LaunchY+dy*rushEntry;
            if(primary!=null){
                // Keyboard fire assists vertically, mouse fire respects the actual silhouette.
                if(precisePistol)ImpactY=LaunchY+dy*primaryDistance;
                else if(Mounted){
                    bool boss=primary.Kind==LastKind.Medusa;
                    ImpactY=aimed?Math.Max(boss?269:444,Math.Min(boss?550:612,ImpactY)):boss?397:519;
                }else ImpactY=aimed?Math.Max(primary.Top,Math.Min(primary.Foot,ImpactY)):primary.Foot-102*primary.Scale;
            }
            if(Mounted&&aimed){
                for(int i=0;i<Stones.Length;i++){
                    float cx=Stones[i]-CameraX;
                    if(Stones[i]<=WorldX||cx>1280||!InLine(cx,47,548,0,612))continue;
                    ImpactPrint(Stones[i],1);
                    Stones[i]=0;MarkMove("ПУТЬ СВОБОДЕН",.44f);
                    if(!pierce)break;
                }
            }
            if(!InVault)CrackCrate();
            SmashAlongShot();
            if(ArmedMold&&primary!=null){
                // Early shot support damage has already been resolved once along the ray.
                SmashAt(primary.World,ImpactY,Chapter==12?245:330,Facing,includeSupports:!EarlyControls);
                if(Chapter!=12)HitSkyline(primary.World,Facing);
            }
            if(headshots>0)MarkMove(headshots==1?"ХЕДШОТ":$"ХЕДШОТ ×{headshots}",.48f);
            flash=ShotHold;
        }

        void Damage(Foe e,int power=0,bool weapon=false,bool headshot=false,string source=null)
        {
            if(WaitingForLastLine(e)||e.Dormant)return;
            if(Id=="08.01")UsedGust=true;
            if(e.Health<=0||(Id=="05.02"&&e==Enemies[0]&&(!Bounced||Echo>0)))return;
            if(e==vaultMimic && !VaultMimicExposed){
                e.StrainFlash=.2f;
                return;
            }
            bool hull=weapon&&e.Kind==LastKind.Medusa;
            if(hull){
                power=HullDamage(power==0?RoadPower:power);
                if(power==0)return;
            }
            e.HitPulse=.14f;
            if(power>=3||e.Style==Foe.Brute&&e.Health<=1)HeavyContact();
            e.Stagger=e.Style==Foe.Brute?.04f:Mastered&&Flow.Selected=="obrez"?.33f:.15f;
            int hit=(power==0?RoadPower:power)*(ArmedMold?(Chapter==12?3:4):1);
            if(!TwinScene)hit=CharmStrike(hit,weapon,source??Flow.Selected);
            // Apply the body-shot limit after the Mushroom damage multiplier.
            if(weapon&&!headshot&&(source??Flow.Selected)=="mosin"&&RifleRoadCombat&&e.MaxHealth>1&&e.Health>=e.MaxHealth)
                hit=Math.Min(hit,e.Health-1);
            if(e.Kind==LastKind.Double){
                hit=MirrorPower(hit);
                if(hit==0){e.Stagger=e.HitPulse=0;return;}
            }
            bool shawarma=e.Kind==LastKind.Shawarma;
            bool rival=shawarma||e.Kind==LastKind.King||e.Kind==LastKind.Chief||e.Kind==LastKind.Medusa;
            // Keep the starting loadout viable when fighting the two street bosses up close.
            if((e.Kind==LastKind.King||e.Kind==LastKind.Chief)&&Flow.Selected=="obrez"&&Math.Abs(e.World-WorldX)<350)hit++;
            // Combat starts on the first word. Only a killing blow must wait.
            int floor=Protected(e)?1:0;
            if(hull)StyleHit(Math.Min(hit,e.Health-floor),e.Health,e.MaxHealth,e.World,408,false);
            else if(rival)hit=ReplyDamage(hit,e.Health,e.MaxHealth,e.World,shawarma?e.Foot-ShawarmaHeight*.5f:e.Foot-138,floor);
            int previousHealth=e.Health;
            e.Health=Math.Max(floor,e.Health-hit);
            if(e.Health<previousHealth){
                HitBlood(e);
                if(weapon)CharmShot(e,source??Flow.Selected);
            }
            if(e.PounceWindup || (e.Health==0 && e.PounceEnabled)){
                e.CancelPounce();
                e.Cooldown=Math.Max(e.Cooldown,.78f);
            }
            if(e.Health>0&&(LateFieldCombat||e.FieldFoe)&&e.Kind==LastKind.Plain&&e.Strain==FoeStrain.None&&
                !e.Crew&&!e.Ceiling&&(!e.Walker||e.FieldFoe)&&e.Style!=Foe.Brute)InterruptFieldFoe(e);
            if(e.Health>0)return;
            e.Fall=.82f;
            e.Knock=e.World>=WorldX?1:-1;
            e.DeathForce=ArmedMold||RoadRam||e.Strain==FoeStrain.Explosive?1.55f:
                !weapon?1.1f:Flow.Selected switch{
                    "obrez"=>1.32f,"mosin"=>1.17f,"maxim"=>1.06f,
                    "pistol" or "gas"=>.64f,"conductor"=>1.35f,_=>1f
                };
            e.Sprint=e.Windup=0;
            ReleaseArm(e);
            if(ParasiteRoad&&IsParasiteHost(e)){
                e.ParasiteHatchAt=Time+ParasiteHatchDelay;
                seedSound=Math.Max(seedSound,.15f);
            }
            if(e==vaultMimic)PayoutVaultMimic();
            if(e.Strain==FoeStrain.Explosive)ExplodeFoe(e);
            if(e.NoReward)return;
            if(ActiveCharm(5)&&Defeated%7==6)Reward(1);
            if(shawarma)DefeatShawarma();
            else if(rival)EndShowdown();
            if(e.Kind==LastKind.King)AwardRelic(2);
            if(e.Kind==LastKind.Chief)AwardRelic(3);
            if(e.Kind==LastKind.Medusa)AwardRelic(4);
            if(RushActive)fallen++;
            Defeated++; PayVictory(e);DropSpoils(e);VictoryOrder(e);
            if(Defeated%3==1||ArmedMold)HitSkyline(e.World,e.Knock);
            VictorySpray(e);
        }

        void InterruptFieldFoe(Foe e){
            if(e.PounceFlight){
                e.Hop=HopDuration;
                e.HopFromX=e.HopToX=e.World;
                e.HopFromY=e.Rise;e.HopToY=RoadSupport(e.World);e.HopArc=0;
                e.CancelPounce();
            }
            if(e.Windup>0||e.Sprint>0||e.HopArc==0||e.Tactic==TacticPhase.Windup)
                e.Cooldown=Math.Max(e.Cooldown,.78f);
            e.Windup=e.Sprint=0;
            if(e.Tactic==TacticPhase.Windup){
                e.Tactic=TacticPhase.Pursue;
                e.TacticTime=0;
            }
        }
    }
}
