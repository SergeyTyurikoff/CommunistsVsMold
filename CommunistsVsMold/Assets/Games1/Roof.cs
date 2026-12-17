using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public const int RoofSchool=2100, RoofPatrol=4750, RoofEnd=8350;
        internal const int TrackStart=6900;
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
        internal float EngineRate=>EnginePhase==3?1.23f:EnginePhase==2?1.10f:1f;
        internal float CycleTime=>EngineTime%5.8f;
        internal bool ReturnArmed {get;private set;}
        internal bool ReturnRam=>ReturnArmed&&CycleTime>=3.6f&&CycleTime<4.8f;
        internal bool Ramming=>CycleTime>=2.4f&&CycleTime<3.6f||ReturnRam;
        bool reflected;
        float pulseX, counterX, passengerStart, passengerTarget, lastCycle;
        internal float PulseX=>pulseX-CameraX;
        internal float CounterX=>counterX-CameraX;
        internal float PassengerTime=>CycleTime-.55f;
        internal string RoofSound=>Flow.Done?null:Id switch {
            "05.01" when !OnRoad && Time<1.6f=>"g1_roof_wind",
            "05.01" when !OnRoad && Time>=1.9f=>"g1_land",
            "05.04" when Beat==0&&Time<.5f=>"g1_roof_whistle",
            "05.04" when Beat==1&&Time<.4f=>"g1_brute_slam",
            "05.05" when Time>=2.1f&&Time<2.45f || Time>=3.3f&&Time<3.65f=>"g1_roof_knock",
            _ when Pulse>.49f || Echo>0&&Echo<.30f=>"g1_brute_slam",
            _ when EngineAlive&&(CycleTime>=1.53f&&CycleTime<1.78f||ReturnArmed&&CycleTime>=3.02f&&CycleTime<3.24f)=>"g1_roof_whistle",
            _ when EngineAlive&&PassengerTime>=0&&PassengerTime<.22f=>"g1_courier_dash",
            _=>null
        };
        void ResetRoof(){
            Bounced=reflected=ReturnArmed=false;
            Echo=Pulse=BounceDelay=EngineTime=EngineFlash=PassengerRise=lastCycle=0;
            EngineHP=EngineCapacity;EngineWorld=TrackStart+770;
            PassengerX=passengerStart=passengerTarget=0;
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
            if(Id!="05.03"||EngineHP==0||next<TrackStart&&EngineTime==0)return next;
            if(EngineTime==0)Life=Math.Max(52,Life);
            EngineTime+=dt*EngineRate;
            EngineFlash=Math.Max(0,EngineFlash-dt);
            float t=CycleTime;
            if(t<lastCycle){passengerStart=0;PassengerX=0;ReturnArmed=false;}
            // A phase change after the warning deadline must not arm a silent return.
            if(t<3.02f)ReturnArmed=EnginePhase==3;
            lastCycle=t;
            // Keep the entire duel visible. The engine charges and rolls back along the same rails.
            next=Math.Max(TrackStart,Math.Min(TrackStart+645,next));
            float d=t<2.4f?0:t<3.6f?(t-2.4f)/1.2f:t<4.8f?(4.8f-t)/1.2f:0;
            EngineWorld=TrackStart+770-870*d;
            if(PassengerTime>=0&&passengerStart==0){
                passengerStart=EngineWorld-71;passengerTarget=next;
            }
            if(passengerStart>0){
                float p=Math.Min(1,PassengerTime/1.26f);
                PassengerX=passengerStart+(passengerTarget-passengerStart)*p;
                PassengerRise=128*(1-p)+4*p*(1-p)*226;
                if(p<1&&Math.Abs(PassengerX-next)<52&&Math.Abs(PassengerRise-Height)<114)
                    HurtPlayer(9,true);
            }
            if(Ramming&&Math.Abs(EngineWorld-next)<96){
                if(Height<99)HurtPlayer(11,false);
                else {DodgeReply();TakeStar();}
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
