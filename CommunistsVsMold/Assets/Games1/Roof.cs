using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public const int RoofSchool=2100, RoofPatrol=4750, RoofEnd=8350;
        internal const int TrackStart=6900;
        internal const int RoofCoverStart=5680, RoofCoverEnd=6780, RoofCoverHeight=93;
        internal const int RoofCrewX=6220, RoofHighHeight=350, RoofRiskPrize=6;
        internal Canopy RoofCover, RoofHighEntry, RoofHighExit;
        internal bool RoofPrizeTaken {get;private set;}
        internal float RoofPrizeFlash {get;private set;}
        bool roofOnHighRoute, roofPastCrew;
        static int RoofStart(string scene)=>scene switch {
            "05.01"=>220,"05.02"=>RoofSchool,"05.03"=>RoofPatrol,
            "05.04" or "05.05"=>RoofEnd,_=>-1
        };
        internal bool BounceKnown=>OnRoad&&(Id=="05.02"||Id=="05.03");
        internal bool CanBounce=>BounceKnown&&!Lost&&Grounded&&!Sliding&&BounceDelay<=0;
        internal float BounceDelay, Echo, Pulse, EngineTime, PassengerX, PassengerRise;
        public bool Bounced { get; private set; }
        internal int EngineHP;
        public bool EngineAlive=>Id=="05.03"&&OnRoad&&EngineHP>0&&EngineTime>0;
        public float EngineWorld { get; private set; }
        internal float EngineFlash;
        internal const float EngineHornStart=1.65f, EngineRamStart=2.4f, EngineTurn=3.6f,
            EngineReturnHorn=3.12f, EngineReturnStart=3.92f, EngineReturnEnd=5.20f, EngineCycle=6f;
        internal const float EngineDock=TrackStart+770, EngineBuffer=TrackStart-100, EngineRamRadius=96;
        internal const float PassengerLaunch=.55f, PassengerFlight=1.26f, PassengerRadius=52;
        int engineRunPhase;
        float engineCycleTime;
        internal float CycleTime=>engineCycleTime;
        internal float EngineRate=>engineRunPhase==3?1.12f:engineRunPhase==2?1.06f:1;
        internal float EngineContactLead(bool back){
            float start=back?EngineReturnStart:EngineRamStart,end=back?EngineReturnEnd:EngineTurn;
            if(CycleTime>=end||back&&!ReturnArmed)return 0;
            float target=WorldX+(back?-EngineRamRadius:EngineRamRadius);
            float low=Math.Max(CycleTime,start),high=end;
            if(back?EnginePositionAt(end)<target:EnginePositionAt(end)>target)return 0;
            for(int i=0;i<18;i++){
                float mid=(low+high)*.5f;
                if(back?EnginePositionAt(mid)<target:EnginePositionAt(mid)>target)low=mid;
                else high=mid;
            }
            return Math.Max(0,(high-CycleTime)/EngineRate);
        }
        internal bool EngineJumpCue=>Grounded&&EngineAlive&&
            ((EngineWarning||Ramming)&&EngineContactLead(false) is >0 and <.23f||
             (ReturnWarning||ReturnRam)&&EngineContactLead(true) is >0 and <.23f);
        internal bool ReturnArmed {get;private set;}
        internal bool EngineWarning=>CycleTime>=EngineHornStart&&CycleTime<EngineRamStart;
        internal bool ReturnWarning=>ReturnArmed&&CycleTime>=EngineReturnHorn&&CycleTime<EngineReturnStart;
        internal bool EngineBacking=>CycleTime>=EngineReturnStart&&CycleTime<EngineReturnEnd;
        internal bool ReturnRam=>ReturnArmed&&EngineBacking;
        internal bool Ramming=>CycleTime>=EngineRamStart&&CycleTime<EngineTurn||ReturnRam;
        bool passengerSpent, forwardSpent, returnSpent, returnDecided;
        bool reflected;
        float pulseX, counterX, passengerStart;
        internal float PassengerTarget {get;private set;}
        internal float PulseX=>pulseX-CameraX;
        internal float CounterX=>counterX-CameraX;
        internal float PassengerTime=>CycleTime-PassengerLaunch;
        internal bool PassengerFlying=>PassengerTime>=0&&PassengerTime<PassengerFlight;
        internal static float EnginePositionAt(float cycle){
            float run=Math.Max(0,Math.Min(1,(cycle-EngineRamStart)/(EngineTurn-EngineRamStart)));
            float back=Math.Max(0,Math.Min(1,(cycle-EngineReturnStart)/(EngineReturnEnd-EngineReturnStart)));
            float travel=(.55f*run+.45f*run*run)-back*back*(3-2*back);
            return EngineDock-(EngineDock-EngineBuffer)*travel;
        }
        internal string RoofSound=>Flow.Done?null:Id switch {
            "05.01" when !OnRoad && Time<1.6f=>"g1_roof_wind",
            "05.01" when !OnRoad && Time>=1.9f=>"g1_land",
            "05.04" when Beat==0&&Time<.5f=>"g1_roof_whistle",
            "05.04" when Beat==1&&Time<.4f=>"g1_brute_slam",
            "05.05" when Time>=2.1f&&Time<2.45f || Time>=3.3f&&Time<3.65f=>"g1_roof_knock",
            _ when Pulse>.49f || Echo>0&&Echo<.30f=>"g1_brute_slam",
            _ when EngineAlive&&(EngineWarning&&CycleTime<EngineHornStart+.25f||ReturnWarning&&CycleTime<EngineReturnHorn+.24f)=>"g1_roof_whistle",
            _ when EngineAlive&&PassengerTime>=0&&PassengerTime<.22f=>"g1_courier_dash",
            _=>null
        };
        void ResetRoof(){
            Bounced=reflected=false;
            Echo=Pulse=BounceDelay=EngineTime=EngineFlash=engineCycleTime=0;
            EngineHP=EngineCapacity;EngineWorld=EngineDock;
            ResetEnginePass();
            RoofCover=RoofHighEntry=RoofHighExit=null;
            RoofPrizeTaken=roofOnHighRoute=roofPastCrew=false;
            RoofPrizeFlash=0;
            if(Id=="05.03"&&OnRoad)PrepareRoofBypass();
        }

        void PrepareRoofBypass()
        {
            RoofCover=new Canopy((RoofCoverStart+RoofCoverEnd)/2,RoofCoverEnd-RoofCoverStart,RoofCoverHeight){CoinTaken=true};
            RoofHighEntry=new Canopy(6060,270,RoofHighHeight){Fragile=true,CoinTaken=true};
            var middle=new Canopy(6355,270,RoofHighHeight){Fragile=true,CoinTaken=true};
            RoofHighExit=new Canopy(6600,164,RoofHighHeight){CoinTaken=true};
            // Replace the old landing over the crew with the two breakable spans.
            roadCanopies=Array.FindAll(roadCanopies,deck=>deck.Home!=5975);
            int count=roadCanopies.Length;
            Array.Resize(ref roadCanopies,count+4);
            roadCanopies[count]=RoofCover;
            roadCanopies[count+1]=RoofHighEntry;
            roadCanopies[count+2]=middle;
            roadCanopies[count+3]=RoofHighExit;
        }

        void StepRoofBypass(float next,float dt)
        {
            RoofPrizeFlash=Math.Max(0,RoofPrizeFlash-dt);
            if(RoofPrizeTaken||RoofHighEntry==null)return;
            if(Height<RoofHighHeight-15){
                roofOnHighRoute=roofPastCrew=false;
                return;
            }
            if(Grounded&&Height==RoofHighHeight&&RoofHighEntry.Contains(WorldX))roofOnHighRoute=true;
            if(!roofOnHighRoute)return;
            if(WorldX<RoofCrewX&&next>=RoofCrewX)roofPastCrew=true;
            if(!roofPastCrew||!Grounded||Height<RoofHighHeight||!RoofHighExit.Contains(WorldX))return;
            RoofPrizeTaken=true;
            RoofPrizeFlash=1.6f;
            Reward(RoofRiskPrize);
        }

        void ResetEnginePass(){
            engineRunPhase=EnginePhase;
            ReturnArmed=returnDecided=passengerSpent=forwardSpent=returnSpent=false;
            PassengerX=PassengerRise=passengerStart=PassengerTarget=0;
        }
        bool Bounce(){
            if(!CanBounce)return false;
            if(Id=="05.02"&&!Bounced){
                Echo=1.95f;
                counterX=Enemies[0].World;
            }
            Bounced=true;Pulse=.6f;BounceDelay=2.5f;pulseX=WorldX;
            velocity=858;
            foreach(var e in Enemies){
                float distance=Math.Abs(e.World-WorldX);
                if(e.Health==0||distance>460||Entering(e))continue;
                if(Id=="05.02"&&e==Enemies[0]&&Echo>0){
                    counterX=e.World=Math.Min(goal-100,e.World+182);continue;
                }
                Damage(e,distance<215?4:2);
                KickAway(e,WorldX,305-distance*.26f);
            }
            if(EngineAlive&&Math.Abs(EngineWorld-WorldX)<380)DentEngine(3);
            return true;
        }

        float RoofStep(float next,float dt){
            Pulse=Math.Max(0,Pulse-dt);BounceDelay=Math.Max(0,BounceDelay-dt);
            if(Id=="05.02"){
                // Wait at the first coupler until the player has tried the skill.
                if(!Bounced)return Math.Min(origin+180,next);
                if(Echo>0){
                    float prev=Echo;
                    Echo=Math.Max(0,Echo-dt);
                    var imitator=Enemies[0];
                    float f=Math.Max(0,Math.Min(1,(Echo-.30f)/.58f));
                    imitator.Rise=4*f*(1-f)*135;
                    if(prev>.30f&&Echo<=.30f&&Height<62&&Math.Abs(next-counterX)<590&&!Dashing){
                        reflected=true;HurtPlayer(6,false);velocity=515;
                    }
                    if(reflected&&Echo<=.30f&&velocity>0&&!Dashing&&Math.Abs(next-counterX)<590)
                        next=Math.Max(origin,next+(next>=counterX?1:-1)*220*dt);
                }
            }
            if(Id!="05.03")return next;
            StepRoofBypass(next,dt);
            if(EngineHP==0||next<TrackStart&&EngineTime==0)return next;
            EngineTime+=dt;
            // Health selects the pace of the next pass. An attack already in motion keeps its timing.
            engineCycleTime+=dt*EngineRate;
            if(engineCycleTime>=EngineCycle){
                engineCycleTime-=EngineCycle;
                ResetEnginePass();
            }
            EngineFlash=Math.Max(0,EngineFlash-dt);
            next=Math.Max(TrackStart,Math.Min(TrackStart+645,next));
            if(!returnDecided&&CycleTime>=EngineReturnHorn){
                returnDecided=true;
                ReturnArmed=EnginePhase==3;
            }
            EngineWorld=EnginePositionAt(CycleTime);
            if(passengerStart==0){
                passengerStart=EngineWorld-71;
                PassengerTarget=next;
            }
            if(PassengerFlying){
                float p=PassengerTime/PassengerFlight;
                PassengerX=passengerStart+(PassengerTarget-passengerStart)*p;
                PassengerRise=128*(1-p)+4*p*(1-p)*226;
                if(!passengerSpent&&Math.Abs(PassengerX-next)<PassengerRadius&&Math.Abs(PassengerRise-Height)<84){
                    passengerSpent=true;
                    HurtPlayer(8,true);
                }
            }
            if(Ramming&&Math.Abs(EngineWorld-next)<EngineRamRadius&&!(ReturnRam?returnSpent:forwardSpent)){
                if(Height<99){
                    if(ReturnRam)returnSpent=true;else forwardSpent=true;
                    HurtPlayer(ReturnRam?7:11,false);
                }else if(Math.Abs(EngineWorld-next)<38){
                    if(ReturnRam)returnSpent=true;else forwardSpent=true;
                    DodgeReply();TakeStar();
                }
            }
            return next;
        }
        bool EngineShot(){
            if(!EngineAlive)return false;
            float x=EngineWorld-CameraX;
            if(!InLine(x,111,450))return false;
            Emit(X,x,true);
            if(!aimed)ImpactY=525;
            flash=ShotHold;
            DentEngine(RoadPower);
            return true;
        }
        void DentEngine(int n){
            EngineFlash=.14f;
            EngineHP=Math.Max(0,EngineHP-ReplyDamage(n,EngineHP,EngineCapacity,EngineWorld,528));
            if(EngineHP==0){EndShowdown();AwardRelic(1);Defeated++;Reward(8);EarnVictory();}
        }
    }
}
