using System;

namespace Kommunisty.Games1
{
    internal enum ShowFight { None, Station, King, Chief, Medusa, Mirror, Shawarma }

    public sealed partial class SliceGame
    {
        internal const int CartSkid=5, ShowRoadSection=720;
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

        internal float ShowPropX(ShowFight fight,int index)
        {
            if(fight==ShowFight.Station)return CameraX+811+192*index;
            if(fight==ShowFight.Medusa)
                return origin+ShowRoadSection*(float)Math.Floor((CartDistance-origin)/ShowRoadSection)+506+195*index-CartScroll;
            return origin+270+337*index;
        }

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
            for(int i=ShowPhase-1;i<phase-1;i++){
                ShowBreakX[i]=ShowPropX(fight,i);
                ShowBreakLeft[i]=.82f;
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
            bool mirror=fight==ShowFight.Mirror;
            string color=fight switch{
                ShowFight.Station=>"E8AC52",ShowFight.King=>"DFAD5D",ShowFight.Chief=>"6FCDB6",
                ShowFight.Medusa=>"CF719D",_=>"B9C9AD"
            };
            if(phase>=2){
                string shade=fight switch{
                    ShowFight.Station=>"482019",ShowFight.King=>"573323",ShowFight.Chief=>"143C36",
                    ShowFight.Medusa=>"542741",_=>"27332D"
                };
                int edge=phase>=3?13:7;
                Box(0,160,1280,348,shade+(phase>=3?"1C":"0D"));
                Box(0,160,edge,348,shade+"B0");
                Box(1280-edge,160,edge,348,shade+"B0");
            }
            // On the moving road only the actual projectiles should look like pink targets.
            if(fight!=ShowFight.Medusa){
                for(int i=0;i<g.ShowBreakLeft.Length;i++){
                    float x=g.ShowPropX(fight,i)-g.CameraX;
                    float y=(mirror?541:269)+i*31+g.CameraLift;
                    ShowScenery(fight,x,y,phase>i+1,color);
                    if(g.ShowBreakLeft[i]>0)
                        ShowFragments(g.ShowBreakX[i]-g.CameraX,y,1-g.ShowBreakLeft[i]/.82f,color,8);
                }
            }else{
                foreach(var p in g.Hazards){
                    if(p.kind!=SliceGame.CartSkid)continue;
                    float x=p.x-g.CameraX,y=p.y;
                    RubberShot(x,y,4,color);
                    Stroke(x+11,y+12,x+42,y+9,4,Gold);
                }
            }
            if(g.ShowHit>0){
                float duration=phase==4?.58f:.21f;
                ShowFragments(g.ShowHitX-g.CameraX,g.ShowHitY+g.CameraLift,1-g.ShowHit/duration,color,phase==4?11:5);
            }
            if(mirror||g.Talking)return;
            string name=fight switch{
                ShowFight.Station=>"РОТШИЛЬД",ShowFight.King=>"ЯЩЕРОГОЛОВЫЙ",
                ShowFight.Chief=>"ГОПНИК",_=>"МЕДУЗА-ГОРГОНА"
            };
            if(g.ShowIntro>0){
                string line=fight switch{
                    ShowFight.Station=>"Перрон оплачен. Падение тоже.",
                    ShowFight.King=>"Площадь затихла. Слышишь хвост?",
                    ShowFight.Chief=>"Семечки будешь? Лови.",
                    _=>"Догони. Поговорим на повороте."
                };
                PrintEntrance(g,name,line,color,1-g.ShowIntro/SliceGame.OpeningTime);
            }else if(g.ShowCue>0&&phase>1){
                string line=(fight,phase) switch{
                    (ShowFight.Station,2)=>"С обоих краёв залью.",
                    (ShowFight.Station,_)=>"Мой перрон держит удар!",
                    (ShowFight.King,2)=>"Карниз пошёл. Смотри вверх!",
                    (ShowFight.King,3)=>"Первый вал был пробным.",
                    (ShowFight.King,_)=>"Камень тяжелее короны.",
                    (ShowFight.Chief,2)=>"Теперь веером!",
                    (ShowFight.Chief,3)=>"С мостовой тоже прилетит.",
                    (ShowFight.Chief,_)=>"Всё. Пачка пуста.",
                    (ShowFight.Medusa,2)=>"Подрежу на повороте!",
                    (ShowFight.Medusa,3)=>"Искры из-под колёс!",
                    _=>"Ось не выдержала."
                };
                if(phase<4)PrintBeat(g,phase,line,color,1-g.ShowCue/1.25f);
                else if(g.Closing<=0)Box(440,205,400,39,Black,line,18,color);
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

        void ShowScenery(ShowFight fight,float x,float y,bool broken,string color)
        {
            if(x< -60||x>1340)return;
            if(broken){
                Stroke(x-20,y+16,x-5,y+24,5,"382D2A");
                Stroke(x+6,y+24,x+19,y+15,4,color);
                return;
            }
            switch(fight){
                case ShowFight.Station:
                    Box(x-15,y-24,30,51,Ink);
                    Box(x-9,y-17,18,28,color);
                    Stroke(x,y-23,x,y+19,3,Ink);
                    break;
                case ShowFight.King:
                    Cutout(x-23,y-13,46,41,"604534",0,10,20,0,46,9,38,33,23,41,7,30);
                    Stroke(x-17,y-5,x+15,y-9,3,color);
                    break;
                case ShowFight.Chief:
                    Box(x-25,y-15,50,33,"203631");
                    Stroke(x-21,y+12,x+15,y-12,5,color);
                    Stroke(x-7,y+16,x+25,y-6,3,color);
                    break;
                case ShowFight.Mirror:
                    Cutout(x-24,y-17,48,41,"39423B",0,28,12,8,35,0,48,26,34,41,9,38);
                    Stroke(x-11,y+13,x+15,y-11,2,color);
                    break;
            }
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
