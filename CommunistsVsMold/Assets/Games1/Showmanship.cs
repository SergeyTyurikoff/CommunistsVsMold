using System;

namespace Kommunisty.Games1
{
    // One score per encounter. A multi-hit volley counts once, and dodges only
    // score on converting the opening into a hit. No passive gain for waiting.
    public sealed partial class SliceGame
    {
        internal const float LinkTime=2.2f;
        internal float PhaseAge {get;private set;}
        internal float LinkLeft {get;private set;}
        internal int HitChain {get;private set;}
        internal int LongestChain {get;private set;}
        internal int RiskReplies {get;private set;}
        internal int StyleCoins {get;private set;}
        internal bool StarTaken {get;private set;}
        internal float StarPulse {get;private set;}
        internal float StrikeX,StrikeY;
        int progressPoints,styleWounds,phaseReplies;
        float hitGroup,riskLock,rankPulse;
        bool sealedScore;
        internal bool LiveScore=>RivalActive&&!Duel&&!sealedScore;
        internal int StylePoints=>Math.Min(100,Math.Max(0,progressPoints+Math.Min(20,LongestChain*2)+
            Math.Min(40,RiskReplies*10)+(StarTaken?15:0)-Math.Min(15,styleWounds*3)));
        internal string StyleRank=>StylePoints>=87?"S":StylePoints>=65?"A":StylePoints>=50?"B":StylePoints>=25?"C":"D";
        internal float RankPulse=>rankPulse;
        internal float StarX=>arenaCanopies[1].Center-CameraX;
        internal bool StarLive=>LiveScore&&RivalPhase>=2&&RivalPhase<=3&&!StarTaken;
        internal string StarHint=>Chapter switch{
            4=>"На правый навес",5=>"Прыгни над поездом",9=>"Вверх над волной",
            10=>"Подкат под семечки",_=>"Таран на сближении"
        };

        void ClearStyle(){
            progressPoints=styleWounds=phaseReplies=HitChain=LongestChain=RiskReplies=StyleCoins=0;
            LinkLeft=PhaseAge=StarPulse=hitGroup=riskLock=rankPulse=0;
            sealedScore=StarTaken=false;
        }
        void DropStyle(){
            if(!LiveScore)return;
            styleWounds++;
            HitChain=0;LinkLeft=hitGroup=0;
        }
        void StyleTick(float dt){
            PhaseAge+=dt;
            hitGroup=Math.Max(0,hitGroup-dt);
            riskLock=Math.Max(0,riskLock-dt);
            rankPulse=Math.Max(0,rankPulse-dt);
            LinkLeft=Math.Max(0,LinkLeft-dt);
            if(LinkLeft==0)HitChain=0;
            StarPulse=Math.Max(0,StarPulse-dt);
            if(!StarLive||!Arena||!Grounded)return;
            var ledge=arenaCanopies[1];
            if(Height==ledge.Height&&Math.Abs(WorldX-ledge.Center)<=CanopyCoinRadius)TakeStar();
        }
        void TakeStar(){
            if(!StarLive)return;
            StarTaken=true;StarPulse=.92f;rankPulse=.37f;
            SoundMark("g1_coin");
        }
        void StyleHit(int damage,int before,int capacity,float x,float y,bool allowCounter=true){
            if(sealedScore||damage<=0||before<=0)return;
            string old=StyleRank;
            int dealt=capacity-Math.Max(0,before-damage);
            progressPoints=Math.Max(progressPoints,35*dealt/capacity);
            if(hitGroup<=0){
                hitGroup=.27f;
                HitChain++;
                LongestChain=Math.Max(LongestChain,HitChain);
            }
            LinkLeft=LinkTime;
            if(allowCounter&&CounterReady){
                StrikeX=x;StrikeY=y;
                if(riskLock<=0&&phaseReplies<2){
                    phaseReplies++;RiskReplies++;riskLock=1.15f;
                }
            }
            if(old!=StyleRank)rankPulse=.37f;
        }
        void PayStyle(){
            // The caller has just acquired a new campaign relic. The relic bit and
            // coins live in the same checkpoint and roll back together on retry.
            if(RiskReplies==0&&!StarTaken)return;
            int before=Coins;
            Reward(StyleRank switch{"S"=>10,"A"=>6,"B"=>3,_=>0});
            StyleCoins=Coins-before;
        }
    }

    public sealed partial class SliceStage
    {
        // Five convex wedges also work with the fan triangulation in the Windows player.
        void MedalStar(float x,float y,float radius,string color){
            for(int i=0;i<5;i++){
                double a=(i*.4-.5)*Math.PI;
                float ux=(float)Math.Cos(a),uy=(float)Math.Sin(a),r=radius;
                Cutout(x-r,y-r,2*r,2*r,color,
                    r,r,r+r*(.36f*ux+.27f*uy),r+r*(.36f*uy-.27f*ux),
                    r+r*ux,r+r*uy,r+r*(.36f*ux-.27f*uy),r+r*(.36f*uy+.27f*ux));
            }
        }

        void StylePrint(SliceGame g,bool motion){
            if(g.TwinScene||g.Lost||g.PanelOpen)return;
            if(g.Closing>0&&!g.Exhibition){
                Box(440,258,400,46,Black,"СТИЛЬ   "+g.StyleRank+"    /    "+g.StylePoints+" очк."+
                    (g.StyleCoins>0?"    +"+g.StyleCoins+" мон.":""),21,Gold,literal:true);
                return;
            }
            if(!g.LiveScore)return;
            if(g.RiposteHit>0&&motion&&!g.Mounted)
                ReplyCut(g.StrikeX-g.CameraX,g.StrikeY+g.CameraLift,1-g.RiposteHit/.33f,Gold);
            if(g.StarLive&&g.Arena){
                float y=426+(motion?5*(float)Math.Sin(6*g.Time):0);
                float target=g.StarX;
                MedalStar(target,y,30,Black);MedalStar(target,y,23,Gold);
            }
            float top=g.WaterFlash>0?128:86;
            const int x=955;
            bool high=g.StylePoints>=65;
            string ink=high?"7B271E":Black;
            float pulse=motion?Unit(g.RankPulse/.37f):0;
            Cutout(x-8,top,315,68,ink,12,0,315,0,305,68,0,68);
            Cutout(x-4,top+4,62,54,Gold,8,0,62,0,54,54,0,54);
            Box(x-3,top+3,56,54,null,g.StyleRank,36+(int)(pulse*7),Black,literal:true);
            Box(x+61,top+2,235,29,null,"СЕРИЯ  ×"+g.HitChain+"    /    "+g.StylePoints+" ОЧК.",17,Cream);
            if(g.StarLive||g.StarTaken){
                MedalStar(x+79,top+45,g.StarPulse>0?15:11,g.StarTaken?Gold:Cream);
                Box(x+92,top+29,207,29,null,g.StarTaken?(g.StarPulse>0?"РИСК   +15":"Звезда получена"):g.StarHint,16,Gold);
            }else Box(x+60,top+29,236,29,null,"Контрудар даёт очки",16,Gold);
            Box(x+2,top+60,287,4,"5C5043");
            if(g.LinkLeft>0)Box(x+2,top+60,287*g.LinkLeft/SliceGame.LinkTime,4,Gold);
        }
    }
}
