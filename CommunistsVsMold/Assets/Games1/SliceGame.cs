using System;

namespace Kommunisty.Games1
{
    // One world unit equals one pixel at the original 1280×720 design resolution.
    public sealed partial class SliceGame
    {
        public readonly SliceFlow Flow;
        public string Id => Flow.Campaign.CurrentScene.id;
        public int Chapter => Id[1]-'0';
        public int Beat { get; private set; }
        public float Time { get; private set; }
        public float WorldX { get; private set; }
        public float CameraX => Arena ? StationEnd-360 : Math.Max(0,WorldX-360);
        public float X => WorldX-CameraX;
        public float Height { get; private set; }
        public float Life { get; private set; }
        public int Facing { get; private set; }
        public bool Running { get; private set; }
        public bool Sliding => slide>0;
        public bool Flash => flash>0;
        public bool Switching => change>0;
        public bool Lost => Life<=0 || TimedOut;
        public bool TimedOut { get; private set; }
        public bool ContactLoss { get; private set; }
        public int Defeated { get; private set; }
        public float Rival => rivalWorld-CameraX;
        public bool IbrahimVisible => Id=="02.09" && (Flow.FoundSecret || Time%4<1.6f);
        public bool Training => Id=="02.02";
        public const int Kettle=3750;
        public string Supply { get; private set; }="";
        public int Ammo { get; private set; }
        public float Charge { get; private set; }
        public float TurboTime { get; private set; }
        public bool Mushroom => !Lost && ((Arena && TurboTime>0) || Id=="03.12" || (Id=="03.11" && Time>=.38f));
        public int Scattered { get; private set; }
        public bool OnRoad => goal>0;
        public bool Active => !Lost && !Flow.Done && (OnRoad || Flow.Pending.Length>0);
        public float Goal => goal;
        public int Length => Chapter==1 ? HallEnd : Chapter==2 ? 13700 : Chapter==3 ? 14500 : StationEnd;
        public float NextGate => gateIndex<Gates.Length ? Gates[gateIndex] : float.PositiveInfinity;
        public bool AtGate => OnRoad && NextGate-WorldX<=100 && NextGate<=goal;
        public bool RivalVisible => Id=="02.03" && Defeated<3 && (Defeated!=2||ambush) && Rival>=-90 && Rival<=1370;
        public bool CanHit => RivalVisible && Math.Abs(rivalWorld-WorldX)<=560;
        public int[] Obstacles => barriers[Chapter-1];
        public int[] Gates => doors[Chapter-1];
        static readonly int[][] barriers = {
            new[]{1320,3880,6340},
            new[]{2290,5440,9040,11270,12800},
            new[]{1120,2690,4520,7110,9160,10600,11400,12100,13640},
            new[]{1380,2780,4660,6400,8090,9700,10900}
        };
        static readonly int[][] doors = {new[]{2280,4830},new[]{11900},new[]{3700,7650},new[]{5500,9170}};
        float goal, origin, checkpointLife, rivalWorld;
        float slide,flash,dash,change,velocity,hitDelay;
        int gateIndex, checkpointGate;
        bool trialHit, ambush;
        public SliceGame(CampaignData data) { Flow=new SliceFlow(data); ResetStage(); }
        public const int GalleryEnd=2820, BoilerEnd=5400, HallEnd=7900;
        public bool AtIntro => Id=="01.01"||Id=="01.02"||Id=="01.03";
        public bool Cinematic => !Active&&!Lost&&!Flow.Done&&!Flow.Campaign.NeedsIntroChoice;
        public float BeatDuration => Id switch {
            "01.01"=>4f, "01.05" when Beat>0=>3.6f, "01.06"=>1.65f,
            "01.09"=>1.5f, "01.11" when Beat==0=>1.15f,
            "02.01" when Beat==0=>4.8f, "02.09"=>6f, "03.11"=>2.6f,
            "04.01" when Beat==0=>3.6f, "04.02"=>3.4f, "04.05"=>3.3f,
            "04.07"=>2.55f, _=>2.9f
        };
        public int Beats => Id switch {
            "01.02"=>3,"01.05"=>3,"01.06"=>3,"01.07"=>2,
            "01.10"=>2,"01.11"=>2,"02.01"=>3,"02.06"=>2,
            "04.01"=>2,"04.02"=>2,"04.04"=>3,"04.05"=>2,"04.07"=>3, _=>1
        };
        public int Destination => Id switch {
            "01.05"=>GalleryEnd, "01.06"=>BoilerEnd, "01.08"=>HallEnd,
            "02.02"=>Kettle,"02.03"=>9900,"02.08"=>13700,
            "03.01"=>3200,"03.03"=>5800,"03.04"=>8250,"03.07"=>9900,
            "03.12"=>12500,"03.13"=>14500,
            "04.01"=>3380,"04.02"=>7360,"04.03"=>StationEnd,_=>0
        };

        void Settle()
        {
            Time=Beat=0; Running=false; Facing=1;
            Height=slide=flash=dash=change=velocity=hitDelay=0;
            ShotLeft=0;
        }
        void ResetStage()
        {
            Settle();
            WorldX=220; Life=84; goal=0; gateIndex=0;
            ContactLoss=TimedOut=trialHit=false;
            Defeated=Scattered=Ammo=0;
            Charge=TurboTime=0; Supply=""; ResetArena();
        }
        void StartRoad()
        {
            Settle();
            goal=Destination; origin=WorldX;
            checkpointGate=gateIndex; checkpointLife=Life;
            if(Id=="02.03"){Defeated=0; rivalWorld=4350; ambush=false;}
            if(Id=="03.12"){Scattered=0; TurboTime=6; Charge=0;}
        }
        void Arrive()
        {
            goal=0;
            Settle();
            switch(Id)
            {
                case "02.02":
                    Life=Math.Min(100,Life+31);
                    Flow.Signal("water");
                    StartRoad();
                    return;
                case "02.03":Flow.Signal("clear");break;
                case "03.04":Flow.Signal("target");break;
                case "03.12":Flow.Signal("cross");TurboTime=0;break;
                default:Flow.Next();break;
            }
        }
        bool Retry()
        {
            if(Arena){BeginBattle(true);return true;}
            if(!OnRoad)return false;
            WorldX=origin;gateIndex=checkpointGate;
            Life=Math.Max(checkpointLife,Id=="03.12"?35:24);
            ContactLoss=TimedOut=false;
            if(Training)Flow.RetryTraining();
            StartRoad();
            return true;
        }

        public bool Input(string key)
        {
            if(key=="restart"){Flow.Restart();ResetStage();return true;}
            if(key=="chapter4"&&AtIntro){Flow.StartStation();ResetStage();Charge=1;return true;}
            if(key=="chapter3"&&AtIntro){Flow.StartExhibition();ResetStage();return true;}
            if(key=="retry")return Retry();
            if(Flow.Done||Lost)return false;
            if(Flow.Campaign.NeedsIntroChoice){
                if(key!="sleep"&&key!="wake")return false;
                Settle();return Flow.Choose(key=="wake");
            }
            if(key=="secret"&&AtGate){gateIndex++;return true;}
            if(key=="secret")return IbrahimVisible && Flow.Signal("secret");
            if(Id=="03.05"){
                if(key!="drink"&&key!="medkit"&&key!="ammo")return false;
                Supply=key;
                if(key=="ammo")Ammo=6;
                else Life=Math.Min(100,Life+(key=="drink"?16:32));
                Settle();
                return Flow.Signal("supply");
            }
            if(Id=="03.10"){
                if(key!="turbo")return false;
                Settle();
                return Flow.Signal("turbo");
            }
            if(Arena && key=="turbo")return Transform();
            if(key=="switch" && (Id!="02.06"||Beat>0) && !Mushroom && Id!="03.11" && Id!="03.14"
                && change<=0 && flash<=0 && Flow.Cycle()){
                change=.12f;return true;
            }
            if(key=="next"&&!Active){
                if(change>0 || flash>0 || (Id=="01.11"&&Beat==1&&Time<.75f) ||
                    (Id=="03.11"&&Time<.52f))return false;
                if(++Beat>=Beats) {
                    if(Destination>0){StartRoad();return true;}
                    int chapter=Chapter;
                    Flow.Next();Settle();
                    if(Chapter!=chapter){WorldX=220;gateIndex=0;Defeated=0;}
                    if(Training){ResetStage();StartRoad();}
                    if(Id=="03.12")StartRoad();
                    if(Arena)BeginBattle(false);
                }
                Time=0;
                if(Id=="01.11"&&Beat==0)Emit(400,905,true);
                return true;
            }
            if(key=="fire"&&dash<=0&&velocity==0&&!Mushroom&&!Flash&&!Switching&&!Sliding&&Height<=0){
                if(Id=="03.04"&&Flow.Selected=="mosin"&&!OnRoad&&!trialHit){trialHit=true;Emit(X,927,true);flash=.32f;return true;}
                if(Arena)return BattleShot();
                if(Id=="02.03"&&Defeated<3){
                    bool hit=CanHit && (rivalWorld-WorldX)*Facing>=-18;
                    Emit(X,hit?Rival:X+Facing*1190,hit);
                    if(hit){
                        Defeated++;
                        rivalWorld=Defeated==1?6480:Defeated==2?7540:0;
                        hitDelay=.6f;
                    }
                    return true;
                }
                if((Id=="02.09"||OnRoad&&!Training)&&Flow.Selected.Length>0){
                    Emit(X,X+Facing*1190,false);
                    return true;
                }
            }
            if((!OnRoad&&!Arena) || Flash)return false;
            if(key=="jump"&&Height==0&&velocity==0&&!Sliding){
                velocity=Mushroom?960:705;
                if(Training)Flow.Signal(key);
                return true;
            }
            if(Mushroom)return false;
            if(key=="dash"&&dash<=0&&!Sliding){dash=.21f;if(Training)Flow.Signal(key);return true;}
            if(key=="slide"&&Height==0&&velocity==0&&!Sliding){slide=.35f;if(Training)Flow.Signal(key);return true;}
            return false;
        }
        public void Tick(float dt,int axis)
        {
            if(!(dt>0)||float.IsInfinity(dt)||Flow.Done||Lost)return;
            dt=Math.Min(.25f,dt);
            while(dt>0&&!Lost&&!Flow.Done){
                float part=Math.Min(1f/90f,dt);
                Step(part,Math.Sign(axis));dt-=part;
            }
        }
        void Step(float dt,int axis)
        {
            Time+=dt;ShotLeft=Math.Max(0,ShotLeft-dt);flash-=dt;change-=dt;dash-=dt;slide-=dt;hitDelay-=dt;
            if(!OnRoad&&Id=="03.04"&&trialHit&&!Flash){StartRoad();return;}
            if(Arena){BattleStep(dt,axis);return;}
            if(Cinematic&&Time>=BeatDuration){Input("next");return;}
            if(Id=="03.13"||Id=="03.14"||Chapter==4)Charge=Math.Min(1,Charge+dt/7);
            if(!OnRoad)return;
            if(Flow.Campaign.ThirstActive)Life=Math.Max(0,Life-dt*(Supply=="drink"?.45f:.85f));
            if(Id=="03.12"){
                TurboTime=Math.Max(0,TurboTime-dt);
                Life=Math.Max(0,Life-dt*4);
                TimedOut=TurboTime<=0;
            }
            if(Lost){Running=false;return;}
            if(Flash)axis=0;
            if(axis!=0&&!Sliding)Facing=axis;
            float dx=Sliding?Facing*500:dash>0?Facing*760:axis*(Mushroom?690:370);
            float next=Math.Max(origin,Math.Min(goal,WorldX+dx*dt));
            Height=Math.Max(0,Height+velocity*dt-900*dt*dt);
            velocity=Height<=0?0:velocity-1800*dt;
            next=Math.Min(next,NextGate-76);
            foreach(int obstacle in Obstacles){
                if(obstacle<origin||obstacle>goal)continue;
                if(Height<72 && WorldX<=obstacle-55 && next>obstacle-55)next=obstacle-55;
                if(Height<72 && WorldX>=obstacle+55 && next<obstacle+55)next=obstacle+55;
                if(Math.Abs(next-obstacle)<55 && Height<72){Height=72;velocity=0;}
            }
            if(Training){
                if(next>=origin+32)Flow.Signal("move");
                if(Flow.Pending!="water")next=Math.Min(next,goal-180);
            }
            if(Id=="02.03"&&Defeated<3){
                next=Math.Min(next,Defeated==0?4460:Defeated==1?6590:8150);
                if(Defeated==2&&WorldX>=7850)ambush=true;
                if(Defeated!=2||ambush){
                    float d=WorldX-rivalWorld;
                    if(Math.Abs(d)<630&&Math.Abs(d)>45)rivalWorld+=Math.Sign(d)*(60+Defeated*14)*dt;
                    if(Math.Abs(d)<70&&hitDelay<=0&&Height<65&&!Sliding){
                        Life=Math.Max(0,Life-16);ContactLoss=Lost;hitDelay=1;
                    }
                }
            }
            if(Id=="03.12")while(Scattered<3&&next>Obstacles[5+Scattered])Scattered++;
            Running=Math.Abs(next-WorldX)>.01f;
            WorldX=next;
            if(!Lost&&WorldX>=goal&&Height<=0&&!Flash)Arrive();
        }
    }
}
