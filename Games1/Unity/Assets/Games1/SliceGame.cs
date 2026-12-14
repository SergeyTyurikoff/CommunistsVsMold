using System;

namespace Kommunisty.Games1
{
    // One deterministic clock for Unity and the recorded dress rehearsal.
    public sealed class SliceGame
    {
        public readonly SliceFlow Flow;
        public string Id => Flow.Campaign.CurrentScene.id;
        public bool Active => !Lost && !Flow.Done && Flow.Pending.Length>0;
        public bool Lost => Life<=0;
        public int Beat { get; private set; }
        public float Time { get; private set; }
        public float X { get; private set; }
        public float Height { get; private set; }
        public float Life { get; private set; }
        public int Facing { get; private set; }
        public bool Running { get; private set; }
        public bool Sliding => slide>0;
        public bool Flash => flash>0;
        public bool Switching => change>0;
        public int Defeated { get; private set; }
        public float Rival { get; private set; }
        public bool IbrahimVisible => Id=="02.09" && (Flow.FoundSecret || Time%4<1.6f);
        public bool Training => Id=="02.02";
        public const int Kettle=826;
        float slide,flash,dash,change,velocity,hitDelay;
        public SliceGame(CampaignData data) { Flow=new SliceFlow(data); ResetStage(); }
        public int Beats => Id switch {
            "01.02"=>3,"01.05"=>3,"01.06"=>3,"01.07"=>2,
            "01.10"=>2,"01.11"=>2,"02.01"=>3,"02.06"=>2, _=>1
        };
        void ResetStage()
        {
            Life=84; Defeated=0; Rival=1060; X=220; Facing=1;
            Time=Beat=0; Running=false;
            Height=slide=flash=dash=change=velocity=hitDelay=0;
        }
        public bool Input(string key)
        {
            if(key=="restart"){Flow.Restart();ResetStage();return true;}
            if(key=="retry" && Flow.RetryTraining()){ResetStage();return true;}
            if(Flow.Done||Lost)return false;
            if(Flow.Campaign.NeedsIntroChoice){
                if(key!="sleep"&&key!="wake")return false;
                Beat=0;Time=0;return Flow.Choose(key=="wake");
            }
            if(key=="switch" && (Id!="02.06"||Beat>0) && change<=0 && flash<=0 && Flow.Cycle()){
                change=.12f;return true;
            }
            if(key=="secret")return IbrahimVisible && Flow.Signal("secret");
            if(key=="next"&&!Active){
                if(change>0 || flash>0 || (Id=="01.11"&&Beat==1&&Time<.75f))return false;
                if(++Beat>=Beats) {Beat=0;Flow.Next();if(Training)ResetStage();}
                Time=0; return true;
            }
            if(key=="fire" && (Id=="02.03"&&Defeated<3||Id=="02.09") && flash<=0 && change<=0 && !Sliding && Height<=0){
                flash=.18f;
                if(Id=="02.03" && (Rival-X)*Facing>=-18){
                    Defeated++;
                    Rival=Defeated==1?1120:Defeated==2?115:1320;
                    hitDelay=.6f;
                }
                return true;
            }
            if(!Active)return false;
            if(key=="jump" && Height==0 && velocity==0 && !Sliding){velocity=705;Flow.Signal(key);return true;}
            if(key=="dash" && dash<=0 && !Sliding){dash=.21f;Flow.Signal(key);return true;}
            if(key=="slide"&& Height==0 && velocity==0 && !Sliding){slide=.35f;Flow.Signal(key);return true;}
            return false;
        }
        public void Tick(float dt,int axis)
        {
            if(!(dt>0)||float.IsInfinity(dt)||Flow.Done||Lost)return;
            dt=Math.Min(.25f,dt);
            while(dt>0 && !Lost) {
                float part=Math.Min(1f/90f,dt);
                Step(part,Math.Sign(axis));dt-=part;
            }
        }
        void Step(float dt,int axis)
        {
            Time+=dt;flash-=dt;change-=dt;dash-=dt;slide-=dt;hitDelay-=dt;
            if(!Active)return;
            Life=Math.Max(0,Life-dt*1.6f);
            if(Lost)return;
            if(axis!=0&&!Sliding)Facing=axis;
            Running=axis!=0||dash>0||Sliding;
            float dx=Sliding?Facing*500:dash>0?Facing*670:axis*270;
            X=Math.Max(145,Math.Min(1135,X+dx*dt));
            Height=Math.Max(0,Height+velocity*dt-900*dt*dt);
            velocity=Height<=0?0:velocity-1800*dt;
            if(Training){
                if(Math.Abs(X-220)>=32)Flow.Signal("move");
                if(Math.Abs(X-Kettle)<56 && Height<35 && Flow.Signal("water")){
                    Life=Math.Min(100,Life+31);Time=0;Rival=1110;
                }
            }else if(Defeated>=3){
                if(!Flash) {
                    Flow.Signal("clear");Time=Beat=0;Facing=1;Running=false;
                    X=265;Height=slide=dash=velocity=0;
                }
            }else{
                float d=X-Rival;
                if(Math.Abs(d)>45)Rival+=Math.Sign(d)*(60+Defeated*14)*dt;
                if(Math.Abs(d)<70 && hitDelay<=0 && Height<65 && !Sliding){
                    Life=Math.Max(0,Life-16);hitDelay=1;
                }
            }
        }
    }
}
