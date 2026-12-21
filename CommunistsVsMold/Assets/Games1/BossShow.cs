using System;

namespace Kommunisty.Games1
{
    internal enum ShowFight { None, Station, King, Chief, Medusa, Mirror, Shawarma }

    public sealed partial class SliceGame
    {
        internal const int CartSkid=5;
        internal ShowFight FightShow=>Id switch{
            "04.06"=>ShowFight.Station,
            "09.02" when OnRoad=>ShowFight.King,
            SliceFlow.Shawarma when OnRoad=>ShowFight.Shawarma,
            "10.08" when OnRoad=>ShowFight.Chief,
            "11.06" when OnRoad=>ShowFight.Medusa,
            "12.06" when Duel=>ShowFight.Mirror,
            _=>ShowFight.None
        };
        internal int ShowPhase { get; private set; }
        internal float ShowIntro { get; private set; }
        internal float ShowCue { get; private set; }
        internal float ShowHit { get; private set; }
        internal float ShowHitX { get; private set; }
        internal float ShowHitY { get; private set; }
        internal float StationFinish { get; private set; }
        internal readonly float[] ShowBreakLeft=new float[3], ShowBreakX=new float[3];
        int showHealth;
        bool inspectorPushed;
        internal float InspectorGustLead=>2.55f-InspectorCycle;
        internal const float InspectorWindup=.82f;
        internal int VoicePhase {get;private set;}
        float voiceHold;
        // A fast burst can change phase during the opening exchange. Play the
        // existing takes in sequence without delaying attacks or health changes.
        void BattleVoice(ShowFight fight,int phase,float dt){
            if(Talking||phase>3||fight==ShowFight.Mirror||fight==ShowFight.Shawarma)return;
            voiceHold=Math.Max(0,voiceHold-dt);
            if(VoicePhase>=phase||voiceHold>0)return;
            VoicePhase++;
            // Rounded up from the lengths of g1_bark_* takes, with a short gap.
            voiceHold=(fight,VoicePhase) switch{
                (ShowFight.King,1)=>2.7f,(ShowFight.King,2)=>2.62f,
                (ShowFight.Medusa,1)=>2.98f,(ShowFight.Medusa,2)=>1.52f,
                (ShowFight.Chief,1)=>2.04f,(ShowFight.Chief,2)=>1.01f,
                (ShowFight.Station,1)=>2.7f,(ShowFight.Station,2)=>1.56f,
                _=>0
            };
        }

        static int FightPhase(int life,int max)=>life==0?4:life*3<=max?3:life*3<=2*max?2:1;

        internal void ResetShow()
        {
            ShowPhase=showHealth=VoicePhase=0;voiceHold=0;
            inspectorPushed=false;
            ShowIntro=ShowCue=ShowHit=ShowHitX=ShowHitY=StationFinish=0;
            Array.Clear(ShowBreakLeft,0,ShowBreakLeft.Length);
        }

        internal float StationShowPropX(int index)=>CameraX+811+192*index;

        internal void ShowStep(float dt)
        {
            if(PanelOpen||Lost)return;
            if(Baggage&&!Stamp){
                if(Recoil<=0)inspectorPushed=false;
                else if(!inspectorPushed){
                    inspectorPushed=true;
                    Recoil+=.06f*arenaMode;
                }
            }
            var fight=FightShow;
            if(fight==ShowFight.None){
                StationFinish=Id=="04.07"&&Beat==0?Math.Max(0,StationFinish-dt):0;
                return;
            }
            bool station=fight==ShowFight.Station;
            if(!station&&Enemies.Length!=1)return;
            var foe=station?null:Enemies[0];
            int max=station?StationCapacity:foe.MaxHealth;
            int life=station?Boss:foe.Health;
            if(ShowPhase==0){
                ShowPhase=1;
                showHealth=max;
                if(!Talking&&fight!=ShowFight.Mirror)ShowIntro=OpeningTime;
            }
            ShowIntro=Math.Max(0,ShowIntro-dt);
            ShowCue=Math.Max(0,ShowCue-dt);
            ShowHit=Math.Max(0,ShowHit-dt);
            for(int i=0;i<ShowBreakLeft.Length;i++)ShowBreakLeft[i]=Math.Max(0,ShowBreakLeft[i]-dt);

            if(life<showHealth){
                ShowHit=life==0?.58f:.21f;
                ShowHitX=station?CameraX+StationBossX:foe.World;
                ShowHitY=station?395:fight==ShowFight.Medusa?408:foe.Foot-138;
            }
            showHealth=life;
            int phase=FightPhase(life,max);
            BattleVoice(fight,phase,dt);
            if(phase<=ShowPhase)return;
            if(station){
                for(int i=ShowPhase-1;i<phase-1;i++){
                    ShowBreakX[i]=StationShowPropX(i);
                    ShowBreakLeft[i]=.82f;
                }
            }
            ShowPhase=phase;
            ShowIntro=0;
            ShowCue=phase==4?1.1f:1.25f;
        }
    }

    public sealed partial class SliceStage
    {
        internal void DrawShow(SliceGame g)
        {
            if(g.PanelOpen||g.Lost)return;
            if(g.Baggage)InspectorGustPrint(g);
            if(g.StationFinish>0&&g.Id=="04.07"&&g.Beat==0)
                ShowFragments(SliceGame.BossX,450,1-g.StationFinish/.48f,"E8AC52",7);

            var fight=g.FightShow;
            int phase=g.ShowPhase;
            if(fight==ShowFight.None||fight==ShowFight.Shawarma||phase==0)return;
            string color=fight switch{
                ShowFight.Station=>"E8AC52",ShowFight.King=>"DFAD5D",ShowFight.Chief=>"6FCDB6",
                ShowFight.Medusa=>"CF719D",_=>"B9C9AD"
            };
            if(fight==ShowFight.Station)StationShowScenery(g,phase,color);
            else if(g.ShowCue>0&&phase is 2 or 3)LastPhaseInk(fight,phase,g.ShowCue,color);

            if(g.ShowHit>0){
                float duration=phase==4?.58f:.21f;
                ShowFragments(g.ShowHitX-g.CameraX,g.ShowHitY+g.CameraLift,1-g.ShowHit/duration,color,phase==4?11:5);
            }
            if(g.Talking)return;
            if(fight!=ShowFight.Station){
                if(fight!=ShowFight.Mirror&&g.Enemies.Length==1){
                    LastBossReadout(g,g.Enemies[0],color);
                    // Keep the existing voiced barks readable in a narrow caption.
                    string line=g.ShowIntro>0?(fight switch{
                        ShowFight.King=>"Площадь затихла. Слышишь хвост?",
                        ShowFight.Chief=>"Семечки будешь? Лови.",
                        _=>"Догони. Поговорим на повороте."
                    }):g.ShowCue>0?(fight,phase) switch{
                        (ShowFight.King,2)=>"Карниз пошёл. Смотри вверх!",
                        (ShowFight.King,3)=>"Первый вал был пробным.",
                        (ShowFight.King,4)=>"Камень тяжелее короны.",
                        (ShowFight.Chief,2)=>"Теперь веером!",
                        (ShowFight.Chief,3)=>"С мостовой тоже прилетит.",
                        (ShowFight.Chief,4)=>"Всё. Пачка пуста.",
                        (ShowFight.Medusa,2)=>"Подрежу на повороте!",
                        (ShowFight.Medusa,3)=>"Искры из-под колёс!",
                        (ShowFight.Medusa,4)=>"Ось не выдержала.",_=>null
                    }:null;
                    if(line!=null&&g.Closing<=0)Box(411,194,458,32,Black,line,17,color);
                }
                return;
            }

            if(g.ShowIntro>0)
                PrintEntrance(g,"РОТШИЛЬД","Перрон оплачен. Падение тоже.",color,1-g.ShowIntro/SliceGame.OpeningTime);
            else if(g.ShowCue>0&&phase>1){
                string line=phase==2?"С обоих краёв залью.":"Мой перрон держит удар!";
                if(phase<4)PrintBeat(g,phase,line,color,1-g.ShowCue/1.25f);
                else if(g.Closing<=0)Box(440,205,400,39,Black,line,18,color);
            }
        }

        void LastPhaseInk(ShowFight fight,int phase,float remaining,string color)
        {
            float strength=Unit((remaining-.73f)/.52f);
            if(strength<=0)return;
            float slope=fight switch{
                ShowFight.King=>29,ShowFight.Chief=>-19,ShowFight.Medusa=>7,_=>0
            };
            for(int side=-1;side<=1;side+=2){
                float x=side==1?4:1276;
                for(int i=0;i<phase+1;i++){
                    float y=250+i*17+(1-strength)*13;
                    float length=(32-i*4)*strength;
                    Stroke(x,y,x+side*length,y+slope*strength,2+2*strength,color);
                }
            }
        }

        void StationShowScenery(SliceGame g,int phase,string color)
        {
            if(phase>=2){
                int edge=phase>=3?13:7;
                Box(0,160,1280,348,phase>=3?"4820191C":"4820190D");
                Box(0,160,edge,348,"482019B0");
                Box(1280-edge,160,edge,348,"482019B0");
            }
            for(int i=0;i<g.ShowBreakLeft.Length;i++){
                float x=g.StationShowPropX(i)-g.CameraX;
                float y=269+i*31+g.CameraLift;
                StationShowProp(x,y,phase>i+1,color);
                if(g.ShowBreakLeft[i]>0)
                    ShowFragments(g.ShowBreakX[i]-g.CameraX,y,1-g.ShowBreakLeft[i]/.82f,color,8);
            }
        }

        void InspectorGustPrint(SliceGame g)
        {
            float cart=SliceGame.Luggage-g.CameraX;
            if(cart< -115||cart>1395)return;
            float inspector=SliceGame.InspectorStand-61-g.CameraX;
            if(g.Stamp||g.Recoil>0){
                float impact=g.Stamp?Unit((g.Reversal-.68f)/.57f):Unit(g.Recoil/.58f);
                if(impact<=0)return;
                float x=g.Stamp?cart+115:g.X;
                ShowFragments(x,489,1-impact,g.Stamp?Lime:Gold,7);
                return;
            }
            float lead=g.InspectorGustLead;
            if(lead<=0||lead>SliceGame.InspectorWindup)return;
            float charge=Unit(1-lead/SliceGame.InspectorWindup);
            float label=Math.Max(125,Math.Min(1155,cart));
            Box(label-124,185,248,32,Black,"ПОРЫВ КОНТРОЛЁРА",17,g.Cover?Lime:Gold);
            if(charge>0)Box(label-124,217,248*charge,4,g.Cover?Lime:Red);
            for(int i=0;i<5;i++){
                float x=inspector-(i+1)*92*charge;
                float y=397+i*24;
                Stroke(x,y,x-30-28*charge,y+11,3,Gold);
            }
            if(g.Cover)Box(cart-115,601,230,4,Lime);
        }

        void StationShowProp(float x,float y,bool broken,string color)
        {
            if(x< -60||x>1340)return;
            if(broken){
                Stroke(x-20,y+16,x-5,y+24,5,"382D2A");
                Stroke(x+6,y+24,x+19,y+15,4,color);
                return;
            }
            Box(x-15,y-24,30,51,Ink);
            Box(x-9,y-17,18,28,color);
            Stroke(x,y-23,x,y+19,3,Ink);
        }

        void ShowFragments(float x,float y,float progress,string color,int count)
        {
            if(x< -140||x>1420)return;
            for(int i=0;i<count;i++){
                float dx=(i-(count-1)*.5f)*25;
                float offsetY=-28-i%3*35;
                float px=x+dx*progress,py=y+offsetY*progress+108*progress*progress;
                float size=1+5*(1-progress);
                Stroke(px,py,px+size*(i%2==0?2:-2),py-size,size,i%3==0?Cream:color);
            }
        }
    }
}
