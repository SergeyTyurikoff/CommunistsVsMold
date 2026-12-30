using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum Incursion { None, Above, Below }

        public sealed partial class Foe
        {
            internal bool Wave, Reinforcement, PackLeader;
            internal float Scale=1, HitPulse;
            internal int MoldWave;
        }

        // All clocks below run on gameplay substeps. No advancing during pause or a journal visit.
        internal bool FieldAction=>OnRoad&&!TwinScene&&Chapter<11;
        internal bool DoubleEnabled=>Duel||FieldAction&&Chapter>=2&&!Training&&Id!="03.12";
        bool LateCombatRoute=>Id is "05.02" or "06.01" or "07.03" or "09.01" or "09.03" or
            "10.01" or "10.02" or "10.03";
        bool LateFieldCombat=>DoubleEnabled&&!Exhibition&&!RivalActive&&LateCombatRoute&&
            (Id!="05.02"||Bounced&&Echo<=0)&&(Id!="07.03"||FirstHit);
        // The tutorial and arena allow a second jump without unlocking rush events.
        internal bool HasAirJump=>(OnRoad&&Chapter!=11&&Id!="03.12")||Arena;
        internal bool AirReady=>HasAirJump&&!airUsed;
        internal bool CanKick=>AirReady&&!Grounded&&!Sliding&&airTime>0;
        internal const float StreetScale=.51f;
        internal float FigureScale=>FieldAction||Arena||Duel?StreetScale:1;
        public float CameraLift {get;private set;}
        internal float AirKick, Touchdown;
        bool airUsed;
        float airTime;
        internal float RushLeft {get;private set;}
        internal float RushTotal {get;private set;}
        internal float RushResult {get;private set;}
        internal int RushBonus {get;private set;}
        internal bool RushActive=>RushLeft>0;
        internal int RushAlive {
            get {
                int count=0;
                foreach(var e in Enemies)if(e.Wave&&e.Health>0)count++;
                return count;
            }
        }
        float rushStart,spawnClock;
        int spawnIndex,fallen;
        int formations;
        internal float RushGift {get;private set;}
        internal bool Payday {get;private set;}
        bool giftTriggered;
        const float IncursionLead=.64f, IncursionWindow=3.6f;
        static int rushAttempts;
        float firstIncursionAt,secondIncursionAt;
        Incursion firstIncursion;
        bool firstIncursionUsed,secondIncursionUsed,eliteOpened;
        internal uint RushSeed {get;private set;}
        internal Foe RushElite {get;private set;}
        internal float EliteOpening {get;private set;}
        internal Incursion IncursionSign {
            get {
                if(RushSeed==0||RushLeft<.8f||CrossWarning>0)return Incursion.None;
                float elapsed=RushTotal-RushLeft;
                if(!firstIncursionUsed&&elapsed>=firstIncursionAt&&elapsed<firstIncursionAt+IncursionWindow)
                    return firstIncursion;
                if(!secondIncursionUsed&&elapsed>=secondIncursionAt&&elapsed<secondIncursionAt+IncursionWindow)
                    return firstIncursion==Incursion.Above?Incursion.Below:Incursion.Above;
                return Incursion.None;
            }
        }
        // Ease in at the square. Permanent capacity never drops under an active formation.
        int CrowdTier=>Chapter<=2?0:!HasFungus?1:Chapter<=4?2:Chapter<=7?3:4;
        internal int RushCap=>DirectedRoad||CartPackRoad ? 31+Difficulty*2 : 5+Difficulty+CrowdTier*2;
        internal bool MoldHunt => Mutant && !Arena && HordeRoad && fungusPacks>0 && !Lost;
        const float MoldWavePause=.95f, MoldWavePressureLimit=1.8f;
        int fungusPacks;
        float packDelay;
        bool fungusBurst;
        bool HordeRoad=>Id is "03.13" or "04.01" or "04.02" or "04.03" or "05.01" or "05.03"
            or "06.01" or "07.03" or "08.01" or "08.03" or "09.01" or "09.03" or "10.01" or "10.02" or "10.03";
        bool DirectedRoad=>DoubleEnabled&&Id is ("08.01" or "09.01" or "09.03" or "10.01" or "10.02" or "10.03");
        bool RoadRelief=>Life<=MaxLife*.34f;
        bool MoldMomentum=>HasFungus&&Mutant&&!RoadRelief&&Defeated>=3;
        int roadPacks, packRemaining, packSlot, crossRemaining, seenCollapses;
        bool packMold;
        float roadEntryAt, packEntryAt, collapseRestUntil;
        internal float CrossWarning {get;private set;}
        internal int Formations => formations;
        internal bool LateSurge => RushActive && RushLeft<=RushTotal*.38f;
        internal float PackSpeed => (1 + Difficulty*.075f + (Chapter>=6?.09f:0)) *
            (LateSurge?1.13f:1) * (DirectedRoad&&MoldMomentum?1.16f:1);
        internal int ClearGoal {get;private set;}
        internal int RushQuota=>Difficulty==0?4:Difficulty==1?6:8;
        internal int RushKills=>fallen;
        internal bool WillRush=>rushStart>0;

        void ResetTempo(){
            airUsed=false;CameraLift=airTime=AirKick=Touchdown=0;
            RushTotal=RushLeft=RushResult=spawnClock=rushStart=0;
            fungusPacks=0;packDelay=0;fungusBurst=false;
            roadPacks=packRemaining=packSlot=crossRemaining=seenCollapses=0;packMold=false;
            roadEntryAt=packEntryAt=collapseRestUntil=0;
            formations=spawnIndex=fallen=RushBonus=0;CrossWarning=0;TrolleyCount=0;
            RushGift=0;giftTriggered=Payday=false;RushSeed=0;RushElite=null;EliteOpening=0;
            firstIncursionUsed=secondIncursionUsed=eliteOpened=false;
        }
        void LaunchJump(bool landed=false){
            if(!landed&&!Grounded){
                airUsed=true;AirKick=.32f;velocity=718;
            }else velocity=Mushroom?960:705;
            Touchdown=airTime=0;
        }
        void FollowHeight(float dt,float oldVelocity,float next){
            if(GroundedAt(next)){
                if(airTime>.13f&&oldVelocity< -210)Touchdown=.16f;
                airUsed=false;airTime=0;
            }else airTime+=dt;
            AirKick=Math.Max(0,AirKick-dt);
            Touchdown=Math.Max(0,Touchdown-dt);
            bool belowRoad=(InCellar(next)||StationPitOpen&&HasStationPit&&WithinStationPit(next))&&Height<0f;
            if(!DoubleEnabled&&!belowRoad&&CameraLift>=0f)return;
            // Look ahead during the fall so the landing stays clear of the HUD.
            float target=belowRoad?Math.Max(PitBottom,Height+Math.Min(0,velocity)*.075f):
                DoubleEnabled?Math.Max(0,Height-211+Math.Max(0,velocity)*.092f):0f;
            CameraLift+=(target-CameraLift)*(1-(float)Math.Exp(-dt*(target>CameraLift?12f:8f)));
            CameraLift=Math.Max(Height-291,Math.Min(Height+(belowRoad?8f:18f),CameraLift));
            if(Math.Abs(CameraLift)<.1f)CameraLift=0;
        }

        void PrepareCrowd(){
            ClearGoal=Enemies.Length;
            if(!FieldAction||Exhibition)return;
            SetTrolleys();
            if(DoubleEnabled)ConnectSkyways();
            foreach(var e in Enemies)e.Scale=e.Kind==LastKind.Shawarma||e.Crew?1:
                e.Kind==LastKind.King?.57f:e.Kind==LastKind.Chief?.56f:FigureScale;
            if(!DoubleEnabled)return;
            if(Id=="09.01")
                foreach(var e in Enemies)
                    if(e.Kind==LastKind.Plain)e.PounceEnabled=true;
            // No waves in tutorials, single duels or scripted puzzle encounters.
            int trigger=Id switch{
                "02.03"=>280,"03.03"=>340,"04.01"=>565,"04.02"=>410,"05.02"=>600,
                "06.01"=>580,"09.03"=>350,"10.02"=>FirstParasiteIntroEnd,"04.03"=>475,"07.03"=>840,"08.03"=>650,_=>0
            };
            if(trigger>0){
                rushStart=origin+trigger;
                RushTotal=Id=="02.03"?10:Chapter>=6?15:12;
            }
            int spacing=Id switch{
                "02.03" or "02.08" or "04.01" or "04.02" or "04.03"=>440,
                "03.01" or "03.03" or "03.04" or "03.07" or "03.13"=>480,
                "05.01" or "05.02" or "05.03" or "06.01"=>555,
                "07.03" or "09.03" or "10.01" or "10.02" or "10.03"=>550,
                _=>0
            };
            if(spacing==0)return;
            if(HasFungus)spacing=Math.Min(spacing,Chapter<5?365:Chapter<8?340:310);
            var crowd=new List<Foe>(Enemies);
            var water=new List<int>(Water);
            int i=0;
            // Keep the original reinforcement sequence. The extensions have authored groups.
            float end=Id=="05.03"?TrackStart:LineExtensionStart>0?LineExtensionStart:goal;
            for(float x=origin+(Id=="04.01"?1410:Id=="03.01"?1570:Id=="02.03"?765:525);x<end-160;x+=spacing){
                int kind=(++i+Chapter)%5;
                if(Id=="10.02"&&x<origin+FirstParasiteIntroEnd)continue;
                int style=kind switch{0=>Foe.Spitter,1 or 3=>Foe.Courier,2=>0,_=>1};
                if(Chapter==7)style=kind%2==0?Foe.Courier:0;
                bool blocked=false;
                foreach(var other in crowd)if(Math.Abs(other.World-x)<95){blocked=true;break;}
                if(blocked)continue;
                var foe=AddFighter(x,style,false);
                if(kind==0||kind==3){
                    foreach(var roof in ActiveCanopies){
                        if(Math.Abs(roof.Center-x)>145||roof.Height>265)continue;
                        if(crowd.Exists(other=>Math.Abs(other.World-roof.Center)<95))continue;
                        foe.World=roof.Center;foe.Rise=roof.Height;break;
                    }
                }
                PrepareFieldFighter(foe,kind);
                if(foe.Rise>0&&foe.Style==Foe.Courier&&Chapter>=3)foe.PounceEnabled=true;
                crowd.Add(foe);
            }
            // Divers wait on actual ledges. Keep the centre clear for the scripted actors.
            if(HordeRoad&&HasFungus&&Id!="08.03"&&Id!="03.13"){
                int divers=0;
                // In the first parasite encounter, keep the closest diving perches quiet too.
                float firstPerch=origin+(Id=="10.02"?1780:Id=="04.01"?1250:450);
                foreach(var roof in ActiveCanopies){
                    if(!roof.Solid||roof.Height<112||roof.Height>340||roof.Center<firstPerch||
                        roof.Center>end-220||crowd.Exists(f=>Math.Abs(f.World-roof.Center)<115&&
                        Math.Abs(f.Rise-roof.Height)<91))continue;
                    var diver=AddFighter(roof.Center,Foe.Courier,false);
                    diver.PounceEnabled=true;diver.Rise=roof.Height;diver.Direction=-1;
                    crowd.Add(diver);
                    if(++divers>=CrowdTier)break;
                }
            }
            // Extra water in long gaps. A short survival run should not require shopping first.
            for(float x=origin+940;x<end-115;x+=1120){
                if(!water.Exists(other=>Math.Abs(x-other)<480))water.Add((int)x);
            }
            Water=water.ToArray();
            Enemies=crowd.ToArray();
        }
        Foe AddFighter(float x,int style,bool wave){
            var e=new Foe((int)x,style){Pursuer=true,Reinforcement=true,Wave=wave,Scale=FigureScale};
            if(wave)e.Health=e.MaxHealth=style==Foe.Spitter?3:2;
            return e;
        }

        void PrepareFieldFighter(Foe e,int slot){
            if(!LateCombatRoute||Exhibition)return;
            if(e.Style==Foe.Courier&&slot%3==0)e.PounceEnabled=true;
            if(e.Style>=Foe.Courier||e.Rise!=0||e.World<origin+32||e.World>goal-72)return;
            e.TacticRole=TacticRank.Regular;
            e.TacticHome=e.World;
        }

        // Give each wave time to land and leave a short opening between waves.
        void MushroomPack(float next,float dt){
            packDelay=Math.Max(0,packDelay-dt);
            if(!Mutant){fungusBurst=false;return;}
            if(!HordeRoad||InVault||Exhibition||Training||!HasFungus||RivalActive||fungusPacks>=(Chapter>=8?3:2)||
                (Id=="05.03"&&next>TrackStart-820)||(Id=="10.02"&&rushStart>0)||WhiteMarch&&!UsedFog)return;
            if(!fungusBurst){
                fungusBurst=true;packDelay=Math.Max(packDelay,.10f);
                return;
            }
            if(packDelay>0){
                if(fungusPacks==0||packDelay>MoldWavePressureLimit-MoldWavePause)return;
                int remaining=0;
                foreach(var e in Enemies)
                    if(e.MoldWave==fungusPacks&&e.Health>0&&++remaining>2)return;
            }
            int direction=Facing<0?-1:1;
            float limit=direction>0?goal-next:next-origin;
            if(Chapter<8&&(Height>160||limit<395))return;
            if(limit<395){
                direction=-direction;
                limit=direction>0?goal-next:next-origin;
            }
            if(limit<395)return;
            int count=Math.Min(Math.Min(6+CrowdTier,(int)((limit-215)/68)),RushCap-RushAlive);
            if(count<2)return;
            var expanded=Enemies;
            int start=expanded.Length;
            Array.Resize(ref expanded,start+count);
            for(int i=0;i<count;i++){
                bool rear=i%4==3 && (direction>0?next-origin:goal-next)>=
                    (Chapter>=8?420+28*i:545);
                int approach=rear?-direction:direction;
                float target=rear?next+approach*(325+28*i):next+direction*(195+68*i);
                var e=AddFighter(target,i%3==1?Foe.Courier:0,true);
                e.MoldWave=fungusPacks+1;
                e.Active=true;e.Direction=-approach;e.Cooldown=.55f+.06f*i;
                e.PounceEnabled=Chapter>=8&&e.Style==Foe.Courier;
                e.Hop=HopDuration;e.HopFromX=target+approach*95;
                if(Chapter>=8)e.HopFromX=Math.Max(origin,Math.Min(goal-24,e.HopFromX));
                e.HopFromY=150+35*(i%3);e.HopToX=target;e.HopToY=RoadSupport(e.HopToX);
                e.World=e.HopFromX;e.Rise=e.HopFromY;
                SetFoeLevel(e,Level);
                expanded[start+i]=e;
            }
            Enemies=expanded;fungusPacks++;packDelay=MoldWavePressureLimit;
        }

        bool CanDirectRoad(float player)
        {
            if (seenCollapses != Collapses)
            {
                seenCollapses = Collapses;
                collapseRestUntil = Time + 1.15f;
            }
            return !Training && !Exhibition && !InVault && !RivalActive && !Talking &&
                !DeepPitWarning && Height>=0 && Time >= collapseRestUntil &&
                (Id != "08.01" || UsedGust) &&
                (Id != "10.02" || player >= origin + FirstParasiteIntroEnd);
        }

        int RoadCapacity(float player, bool building)
        {
            int nearby = 0, waves = 0;
            foreach (var foe in Enemies)
            {
                if (foe.Health <= 0) continue;
                if (foe.Wave) waves++;
                if (!foe.Dormant && Math.Abs(foe.World - player) < 910f)
                    nearby++;
            }
            int limit = RoadRelief ? 8 : building || MoldMomentum ? RushCap : 17 + Difficulty * 2;
            return Math.Min(RushCap - waves, limit - nearby);
        }

        void StepPack(float player)
        {
            if (Time < packEntryAt || Time < roadEntryAt) return;
            if (!packMold && DirectedRoad && Mutant && !RoadRelief && fungusPacks<3)
                packRemaining=0;
            if (packRemaining == 0)
            {
                packMold = DirectedRoad && HasFungus && Mutant && !RoadRelief && fungusPacks < 3;
                if (packMold)
                    packRemaining = (MoldMomentum ? 9 : 5) + fungusPacks * 3 + Difficulty;
                else
                {
                    if (RushActive || rushStart>0 || RushResult>0 || roadPacks >= 3 || CartPackRoad && roadPacks >= 2) return;
                    float trigger = CartPackRoad ? .34f + roadPacks * .27f : .26f + roadPacks * .24f;
                    if (player < origin + (goal - origin) * trigger) return;
                    packRemaining = (CartPackRoad ? 6 : 5) + roadPacks * 3 + Difficulty;
                }
                packSlot = 0;
            }

            if (packMold && !Mutant)
            {
                packRemaining = 0;
                if (packSlot > 0) packEntryAt = Time + .95f;
                return;
            }
            packEntryAt = Time + .18f;
            if (RoadCapacity(player, roadPacks > 1 || fungusPacks > 1) <= 0) return;
            int role = packSlot % 5;
            int direction = CartPackRoad ? 1 : (Facing < 0 ? -1 : 1);
            roadEntryAt = Time + .16f;
            if (!TryRoadEntry(player, role == 2 ? -direction : direction, role, packMold, false, false))
                return;

            if (packSlot++ == 0)
            {
                if (packMold) fungusPacks++;
                else roadPacks++;
            }
            packRemaining--;
            float interval = RoadRelief ? .78f : CartPackRoad ? .25f : MoldMomentum ? .18f : .31f;
            float rest = RoadRelief ? 2f : CartPackRoad ? .65f : MoldMomentum ? .95f : 1.65f;
            packEntryAt = Time + (packRemaining == 0 ? rest : interval);
        }

        bool TryRoadEntry(float player, int preferred, int role, bool mold, bool rush, bool group)
        {
            float left = origin + 24f, right = goal - 36f;
            if (Id == "10.02") left = origin + FirstParasiteIntroEnd;
            bool leader = rush && spawnIndex == 4;
            int direction = preferred;
            for (int attempt = 0; attempt < (group?1:2); attempt++, direction = -direction)
            {
                float room = direction > 0 ? right - player : player - left;
                float clearance = CartPackRoad ? 290f : 215f;
                if (room < clearance + 46f) continue;
                if (!CartPackRoad && !group && !leader && (role == 1 || role == 3))
                {
                    foreach (var deck in ActiveCanopies)
                    {
                        float gap = (deck.Center - player) * direction;
                        if (!deck.Solid || deck.Sweep > 0 || deck.LiftRange > 0 ||
                            deck.Height < 105f || deck.Height > 340f || gap < 300f || gap > 720f ||
                            deck.Center < left || deck.Center > right ||
                            !RoadEntryClear(deck.Center, deck.Height)) continue;
                        AddRoadEntry(direction, deck.Center, deck.Height, role, mold, rush, group, leader);
                        return true;
                    }
                }

                float preferredGap = CartPackRoad ? 505f + 32f * role :
                    rush ? (group ? 370f : 555f) + 35f * role : 295f + 77f * role;
                float gapStart = Math.Min(room - 46f, preferredGap);
                for (int slot = 0; slot < 7; slot++)
                {
                    float gap = gapStart + (slot % 2 == 0 ? 1 : -1) * ((slot + 1) / 2) * 102f;
                    if (gap < clearance || gap > room - 46f) continue;
                    float x = player + direction * gap;
                    if (RoadSupport(x) < 0 || !RoadEntryClear(x, 0f)) continue;
                    AddRoadEntry(direction, x, 0f, role, mold, rush, group, leader);
                    return true;
                }
            }
            return false;
        }

        bool RoadEntryClear(float x, float rise)
        {
            foreach (var foe in Enemies)
            {
                if (foe.Health <= 0 || foe.Dormant) continue;
                float otherX = foe.Hop > 0 ? foe.HopToX : foe.World;
                float otherRise = foe.Hop > 0 ? foe.HopToY : foe.Rise;
                if (Math.Abs(x - otherX) < 94f && Math.Abs(rise - otherRise) < 68f) return false;
            }
            return true;
        }

        void AddRoadEntry(int direction, float x, float rise, int role,
            bool mold, bool rush, bool group, bool leader)
        {
            int style = leader ? Foe.Brute : role switch { 0 or 3 => Foe.Courier, 1 => Foe.Spitter, 4 => 1, _ => 0 };
            var e = AddFighter(x, CartPackRoad ? 0 : style, true);
            if (CartPackRoad) PrepareCartPackFoe(e, role);
            if (leader)
            {
                e.PackLeader = true;
                e.MaxHealth = e.Health = 4 + Difficulty;
                e.Scale = .72f;
                RushElite = e;
            }
            if (rush) spawnIndex++;
            if (mold) e.MoldWave = fungusPacks + (packSlot == 0 ? 1 : 0);
            int levelOffset = rush ? (LateSurge || leader ? 1 : -1) : 0;
            SetFoeLevel(e, Level + levelOffset);
            e.Active = true;
            e.Direction = -direction;
            e.Cooldown = (RoadRelief ? .78f : .40f) + .09f * role;
            if (CartPackRoad) e.Cooldown += HopDuration;
            e.PounceEnabled = !CartPackRoad && style == Foe.Courier;
            var entry = TakeIncursion(group || !rush, direction < 0, rise);
            e.Hop = HopDuration;
            float boundary = direction > 0 ? goal - 24f : Id == "10.02" ? origin + FirstParasiteIntroEnd : origin + 16f;
            e.HopFromX = entry == Incursion.None ?
                (direction > 0 ? Math.Min(boundary, x + 135f) : Math.Max(boundary, x - 135f)) : x;
            e.HopFromY = rise + (entry == Incursion.Above ? 480f : entry == Incursion.Below ? -310f : 96f);
            e.HopToX = x;
            e.HopToY = rise;
            e.World = e.HopFromX;
            e.Rise = e.HopFromY;
            var expanded = Enemies;
            Array.Resize(ref expanded, expanded.Length + 1);
            expanded[expanded.Length - 1] = e;
            Enemies = expanded;
        }

        void CrowdStep(float next,float dt){
            bool directed=DirectedRoad||CartPackRoad;
            bool canEnter=directed&&CanDirectRoad(next);
            if(!directed)MushroomPack(next,dt);
            RushResult=Math.Max(0,RushResult-dt);
            StepRushElite(dt);
            RushGift=Math.Max(0,RushGift-dt);
            if(RushSeed!=0&&!giftTriggered&&RushActive&&RushLeft<RushTotal*.60f){
                giftTriggered=true;RushGift=2.2f;
            }
            if(rushStart>0&&next>=rushStart&&(!WhiteMarch||UsedFog)){
                rushStart=0;RushLeft=RushTotal;
                if(Id!="02.03")StartIncursions();
            }
            if(!RushActive){
                if(canEnter)StepPack(next);
                return;
            }
            RushLeft=Math.Max(0,RushLeft-dt);
            if(!RushActive){
                if(directed){CrossWarning=0;crossRemaining=0;}
                RushResult=2.2f;
                if(fallen>=RushQuota){RushBonus=4+Difficulty*2;Reward(RushBonus);}
                return;
            }
            if(directed){
                if(!canEnter){CrossWarning=0;crossRemaining=0;}
                if(canEnter){
                    StepDirectedRush(next,dt);
                    if(crossRemaining==0)StepPack(next);
                }
                return;
            }
            spawnClock-=dt;
            // Reserve room for a pincer and show its direction before the simultaneous entry.
            int capacity=RushCap-RushAlive;
            if(CrossWarning>0){
                CrossWarning=Math.Max(0,CrossWarning-dt);
                if(CrossWarning>0)return;
                if(capacity<2)return;
                formations++;
                JoinWave(next,2,true);
                JoinWave(next,formations%2==1?3:1,true);
                if(capacity>=3 && Difficulty==2)JoinWave(next,0,true);
                spawnClock=.7f;
                return;
            }
            float elapsed=RushTotal-RushLeft;
            if(formations<(Difficulty==0?1:2) && elapsed>=RushTotal*(formations==0?.17f:.55f)
                && RushLeft>1.8f && next-origin>=315 && capacity>=2){
                CrossWarning=Difficulty==0?.88f:.64f;
                return;
            }
            if(spawnClock>0||RushLeft<.8f||capacity<1)return;
            spawnClock=(Difficulty==0?1.15f:Difficulty==1?.82f:.65f)*(LateSurge?.69f:1)*(1-.09f*CrowdTier);
            JoinWave(next,spawnIndex%5,false);
            if(HasFungus&&capacity>=2&&spawnIndex%3==0&&RushLeft>1.3f)
                JoinWave(next,3,true);
        }

        void StepDirectedRush(float player, float dt)
        {
            if (CrossWarning > 0) CrossWarning = Math.Max(0, CrossWarning - dt);
            if (CrossWarning > 0 || Time < roadEntryAt || Time < spawnClock || RushLeft < .65f) return;

            float elapsed = RushTotal - RushLeft;
            if (RoadCapacity(player, LateSurge) <= 0)
            {
                spawnClock = Time + .16f;
                return;
            }
            if (crossRemaining == 0 && !RoadRelief && formations < (Difficulty == 0 ? 1 : 2) &&
                elapsed >= RushTotal * (formations == 0 ? .17f : .55f) &&
                RushLeft > 2.6f && player - origin >= 425f && goal - player >= 425f)
            {
                CrossWarning = Difficulty == 0 ? .88f : .64f;
                crossRemaining = Difficulty == 2 ? 3 : 2;
                return;
            }

            bool cross = crossRemaining > 0;
            int role = cross ? (crossRemaining == 2 ? 3 : crossRemaining == 1 ? 2 : 1) : spawnIndex % 5;
            roadEntryAt = Time + (RoadRelief ? .78f : cross ? .28f : .14f);
            if (!TryRoadEntry(player, role == 2 ? -1 : 1, role, false, true, cross)) {
                if(cross){crossRemaining=0;formations++;spawnClock=Time+.5f;}
                return;
            }
            if (cross && --crossRemaining == 0) formations++;
            spawnClock = Time + (RoadRelief ? .85f : MoldMomentum ? .19f : LateSurge ? .25f : .37f);
        }

        void StartIncursions(){
            uint seed=unchecked(2166136261u^(uint)System.Threading.Interlocked.Increment(ref rushAttempts));
            foreach(char c in Id)seed=unchecked((seed^c)*16777619u);
            seed=unchecked((seed^(uint)Difficulty)*16777619u);
            PlanIncursions(seed==0?1u:seed);
        }

        void PlanIncursions(uint seed){
            RushSeed=seed;
            firstIncursion=IncursionRoll(ref seed)<.5f?Incursion.Above:Incursion.Below;
            firstIncursionAt=.12f+.27f*IncursionRoll(ref seed);
            secondIncursionAt=RushTotal*(.63f+.05f*IncursionRoll(ref seed));
            Payday=IncursionRoll(ref seed)<.5f;
        }

        static float IncursionRoll(ref uint state){
            state^=state<<13;
            state^=state>>17;
            state^=state<<5;
            return (state>>8)/16777216f;
        }

        void StepRushElite(float dt){
            if(RushElite==null||RushElite.Health<=0)return;
            EliteOpening=Math.Max(0,EliteOpening-dt);
            if(eliteOpened||RushElite.Health>=RushElite.MaxHealth)return;
            eliteOpened=true;
            EliteOpening=.75f;
            RushElite.Cooldown=Math.Max(RushElite.Cooldown,EliteOpening);
            RushElite.Stagger=Math.Max(RushElite.Stagger,EliteOpening);
        }

        Incursion TakeIncursion(bool group,bool behind,float rise){
            if(group||behind)return Incursion.None;
            var sign=IncursionSign;
            if(sign==Incursion.None||(sign==Incursion.Below&&rise!=0))return Incursion.None;
            bool first=sign==firstIncursion;
            if(RushTotal-RushLeft<(first?firstIncursionAt:secondIncursionAt)+IncursionLead)return Incursion.None;
            if(first)firstIncursionUsed=true;
            else secondIncursionUsed=true;
            return sign;
        }

        void SeparateStationEntry(Foe foe,float player,bool behind){
            float requested=foe.World;
            float clearance=foe.PackLeader?178:118;
            bool IsClear(float target){
                foreach(var other in Enemies){
                    if(other.Health<=0||other.Dormant)continue;
                    float lane=other.Hop>0?other.HopToY:other.Rise;
                    float center=other.Hop>0?other.HopToX:other.World;
                    if(Math.Abs(lane-foe.Rise)<68&&Math.Abs(center-target)<clearance)return false;
                }
                return true;
            }
            if(IsClear(requested))return;
            if(foe.Rise>0){
                foreach(var deck in ActiveCanopies){
                    float distance=deck.Center-player;
                    if(!deck.Solid||distance<445||distance>900||deck.Height<105||deck.Height>305)continue;
                    float prior=foe.Rise;
                    foe.Rise=deck.Height;
                    if(IsClear(deck.Center)){foe.World=deck.Center;return;}
                    foe.Rise=prior;
                }
                return;
            }
            for(int i=1;i<=3;i++){
                float target=requested+(behind?-1:1)*i*clearance;
                if(target<origin||target>goal-30||Math.Abs(target-player)>980)break;
                if(IsClear(target)){foe.World=target;return;}
            }
        }
        void JoinWave(float next,int role,bool group){
            ++spawnIndex;
            bool behind=role==2&&next-origin>=315;
            float x=behind?next-315:next+(group?415:723)+role*31;
            bool leader=spawnIndex==5;
            int style=leader?Foe.Brute:role switch{1=>Foe.Spitter,2 or 4=>0,_=>Foe.Courier};
            var e=AddFighter(Math.Max(origin,Math.Min(goal-30,x)),style,true);
            if(leader){
                e.PackLeader=true;e.MaxHealth=e.Health=4+Difficulty;e.Scale=.72f;
                if(RushSeed!=0)RushElite=e;
            }
            int offset=Id=="02.03"?0:LateSurge||leader?1:-1;
            SetFoeLevel(e,Level+offset);
            e.Active=true;e.Direction=behind?1:-1;
            e.Cooldown=.24f;
            if(!leader && (role==1||role==3)){
                foreach(var roof in ActiveCanopies){
                    if(!roof.Solid)continue;
                    if(roof.Center-next<445||roof.Center-next>880||roof.Height<105||roof.Height>305)continue;
                    e.World=roof.Center;e.Rise=roof.Height;break;
                }
            }
            if(Id=="04.01"&&(leader||e.Rise>0))SeparateStationEntry(e,next,behind);
            PrepareFieldFighter(e,role);
            if(e.Rise>0&&e.Style==Foe.Courier&&Chapter>=4)e.PounceEnabled=true;
            // Jump in from beyond the viewport rather than appearing on the player.
            var entry=TakeIncursion(group,behind,e.Rise);
            e.Hop=HopDuration;e.HopFromX=next+(behind?-435:group&&role==0?1140:1010);
            if(entry!=Incursion.None)e.HopFromX=e.World;
            e.HopFromY=e.Rise+(entry==Incursion.Above?480:entry==Incursion.Below?-310:78);
            e.HopToX=e.World;e.HopToY=e.Rise;
            e.World=e.HopFromX;e.Rise=e.HopFromY;
            var expanded=Enemies;
            Array.Resize(ref expanded,expanded.Length+1);
            expanded[expanded.Length-1]=e;
            Enemies=expanded;
        }
    }
}
