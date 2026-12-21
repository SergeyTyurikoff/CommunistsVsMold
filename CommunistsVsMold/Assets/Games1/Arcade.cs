using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const int PowerPrint=1, LongDash=2, GuardPrint=4;
        internal int Upgrades {get; private set;}
        int savedPrints;
        internal int Difficulty {get;set;}=1;
        internal float LossScale => (RivalActive?arenaMode:Difficulty) switch {0=>.65f,2=>1.35f,_=>1};
        internal bool HasPrint(int print)=>(Upgrades&print)!=0;
        internal int PowerBonus=>(RedPower?1:0)+(Capital&&Major(1)&&Coins>=75?1:0)+(HasPrint(PowerPrint)?1:0)+(Gift(5)&&Coins>=30?1:0);
        int Incoming(int amount)=>Math.Max(1,(int)Math.Round(amount*Plating*RareDamageScale*LossScale*(Gift(2)?.9f:1)*(Mutant&&!Capital?1.25f:1)*(Plus?1.12f:1)*(1-.08f*Defense)*(HasPrint(GuardPrint)?.75f:1)));
        internal bool CellarOpen {get;private set;}
        internal bool TeaTaken {get;private set;}
        internal int Price(int print)=>Chapter<=4?(print==PowerPrint?14:print==LongDash?10:18):(print==PowerPrint?22:print==LongDash?18:30);

        bool BuyPrint(int print){
            int cost=Price(print);
            if(!StoreOpen||HasPrint(print)||Coins<cost)return false;
            Coins-=cost;
            Upgrades|=print;
            return true;
        }

        bool TeaInput(string key){
            if(CellarOpen){
                if(key=="close"||key=="next"){CellarOpen=false;Time=0;return true;}
                if(key!="secret"||TeaTaken||!TryAddWater())return false;
                TeaTaken=true;
                Reward(8);
                return true;
            }
            if(PanelOpen||key!="secret"||!IbrahimVisible)return false;
            Time=0;
            if(!Flow.FoundSecret)return Flow.Signal("secret");
            CellarOpen=true;
            Tracking=false;
            return true;
        }
    }

    public sealed partial class SliceStage
    {
        // Flakes of printed mould fly from the right-hand figure. No gameplay clock here.
        void PosterSpores(float time){
            for(int i=0;i<31;i++){
                float t=(time*.5f+i*.381966f)%1f;
                double direction=i*2.4;
                float speed=116+i%7*22;
                float x=1150+(float)Math.Cos(direction)*(42+speed*t);
                float y=242+(float)Math.Sin(direction)*(35+speed*t)-173*t+240*t*t;
                if(x>1280||y<0||y>510)continue;
                float w=(i%3==0?32:14)*(1-t*t);
                if(w<2)continue;
                float notch=w*(.4f+.32f*(float)Math.Sin(direction+time*6.283185));
                Cutout(x,y,w,w,"1B2111",0,w*.35f,notch,0,w,w*.23f,w*.72f,w,0,w*.78f);
                Cutout(x+w*.08f,y+w*.06f,w*.86f,w*.84f,i%3==0?"678331":"BDCA49",
                       0,w*.34f,notch,0,w*.84f,w*.21f,w*.58f,w*.78f,0,w*.6f);
                if(w>12)Box(x+w*.33f,y+w*.21f,w*.26f,w*.18f,"FFDE69");
            }
        }

        void Cellar(SliceGame g){
            Art("cellar",640,720,720,width:1280);
            Box(0,20,105,44,Red,"02.09",22);
            Box(105,20,354,44,Black,"СЕКРЕТ   /   ЧАЙНАЯ ИБРАГИМА",19,Gold);
            Box(1055,20,225,44,Black,g.Coins+" МОН.    /    "+(int)Math.Ceiling(g.Life)+" ОЗ",18);
            Box(447,214,106,65,null,"ВСЁ",32,Black);
            Box(580,202,123,106,null,"ИДЁТ\nПО",28,Black);
            Box(733,208,99,75,null,"ПЛАНУ",24,Black);
            Pose(289,0);
            Art("ibrahim",843,517,103,width:105,flip:true);
            Box(704,469,293,18,"633721");
            Box(722,487,257,129,"43271C");
            Box(730,495,241,113,"72452C");
            Box(704,469,293,4,Brass);
            Box(0,621,1280,99,Black);
            Box(0,621,1280,4,Gold);
            if(g.TeaTaken){
                Talk("ЛЕНИН","А чай-то с грибом.");
                DrawSpeech(g);
                Box(24,640,760,58,null,"ПАЁК ПОЛУЧЕН   /   +1 порция    ·    +8 монет",23,Gold);
            }else if(g.Flow.Campaign.ItemsConfiscated){
                Box(38,645,764,53,null,"Рюкзак изъят",21,Gold);
            }else if(!g.CanAddWater){
                Box(38,645,764,53,null,"Рюкзак полон   ·   Рюкзак доступен у киоска",21,Gold);
            }else{
                Box(38,645,373,53,Red,"E    /    Взять паёк",21,Cream,"secret");
                Box(416,642,386,58,null,"Кипяток   +1 порция    ·    +8 монет",20,Gold);
            }
            Button(831,410,"Enter    /    Вернуться к киоску","next","534237");
        }

        void PrintShop(SliceGame g){
            Box(946,178,314,364,Gold,key:"panel");
            Box(949,181,308,358,Black);
            Box(949,181,308,75,SupplyRed,"УЛУЧШЕНИЯ",20);
            void Offer(int y,int print,string label,string key){
                bool owned=g.HasPrint(print);
                int price=g.Price(print);
                bool ready=!owned&&price<=g.Coins;
                Box(960,y,286,80,ready?SupplyPaper:"43382E",key:ready?key:"panel");
                Box(964,y+5,278,34,null,label,19,ready?Black:Cream);
                Box(964,y+40,278,31,null,owned?"УЖЕ ЕСТЬ":(ready?"Купить за ":"Нужно монет · ")+price,
                    17,ready?SupplyRed:Gold);
            }
            Offer(268,SliceGame.PowerPrint,"Урон оружия   +1","buyPower");
            Offer(356,SliceGame.LongDash,"Длина рывка   +33%","buyDash");
            Offer(444,SliceGame.GuardPrint,"Урон от врагов   −25%","buyGuard");
        }
    }
}
