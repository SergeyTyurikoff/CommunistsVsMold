using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        // A run and the resources that paid for it roll back together.
        struct RunLog
        {
            internal int talents, rare, masters, papers, caches, talks, broken, cycle, wins, deals, orders;
            internal int cards, forge, relics, spent, seed, branch, weaponKits;
            internal KitState kit;
            internal int doses; // Stored with the optional history, also rolled back with savedRun.
            internal int charmOwned, charmActive;
            internal bool Extended=>(cards|forge|relics|spent|seed|branch|weaponKits)!=0;
            internal bool Empty => !Extended && (talents|rare|masters|papers|caches|talks|broken|cycle|wins|deals|orders)==0;
            internal string Pack() => string.Join(",",talents,rare,masters,papers,caches,talks,broken,cycle,wins,deals)
                +(Extended?","+string.Join(",",orders,cards,forge,relics,spent,seed,branch):orders==0?"":","+orders)
                +(weaponKits==0?"":","+weaponKits);
            internal static bool Read(string text,int level,bool hasOrders,bool extended,out RunLog run)
            {
                run=default;
                var a=text.Split(',');
                int[] limits={63,15,127,4095,4095,4095,4095,99,999999,12,4095,4095,65535,31,1,65535,3,15};
                bool hasKits=extended&&a.Length==18;
                if(!hasKits&&a.Length!=(extended?17:hasOrders?11:10))return false;
                int[] v=new int[a.Length];
                for(int i=0;i<a.Length;i++)if(!TryCheckpointInt(a[i],limits[i],out v[i]))return false;
                int t=v[0];
                if((t&7)!=0&&(t&56)!=0 || (t&6)!=0&&(t&1)==0 || (t&48)!=0&&(t&8)==0 || CountBits(t)>Tokens(level))return false;
                run=new RunLog{talents=t,rare=v[1],masters=v[2],papers=v[3],caches=v[4],talks=v[5],broken=v[6],cycle=v[7],wins=v[8],deals=v[9],orders=hasOrders?v[10]:0};
                if(extended){
                    if(CountBits(v[11])>=level||!ValidForge(v[12],v[1])||
                       (v[14]!=0&&(v[11]&(1<<Reserve))==0)||!ValidPath(v[16],level,t))return false;
                    run.cards=v[11];run.forge=v[12];run.relics=v[13];run.spent=v[14];run.seed=v[15];run.branch=v[16];
                    if(hasKits){
                        if(v[17]==0||!ValidWeaponKits(v[17],run.masters))return false;
                        run.weaponKits=v[17];
                    }
                    if(!run.Extended)return false;
                }
                return true;
            }
        }
        RunLog run,savedRun;
        internal int RareMask {get=>run.rare;set=>run.rare=value;}
        internal int MasterMask=>run.masters;
        internal int NewsMask {get=>run.papers;set=>run.papers=value;}
        internal int TalkMask {get=>run.talks;set=>run.talks=value;}
        internal int BrokenMask {get=>run.broken;set=>run.broken=value;}
        internal int CacheMask {get=>run.caches;set=>run.caches=value;}
        internal int Talents=>run.talents;
        internal int Wins=>run.wins;
        internal int Deals=>run.deals;
        internal int CycleNumber=>run.cycle;
        public bool Plus=>run.cycle>0;
        internal static int CountBits(int n){int count=0;while(n>0){n&=n-1;count++;}return count;}
        static int Tokens(int level)=>level>=6?3:level>=3?2:1;
        internal int Mandates=>Tokens(Level)-CountBits(Talents);
        internal bool Capital=>(Talents&8)!=0;
        internal bool Commune=>(Talents&1)!=0;
        internal string PathName=>Capital?"Капиталист":Commune?"Коммунист":"Без мандата";
        internal bool Gift(int i)=>(Talents&(1<<i))!=0;
        internal bool CanLearn(int i)=>i>=0&&i<6&&!Gift(i)&&Mandates>0&&
            (i==0?!Capital:i==3?!Commune:i<3?Commune:Capital);
        internal void Inherit(SliceGame prior)
        {
            growth=prior.growth; Upgrades=prior.Upgrades;
            run=new RunLog{cycle=Math.Min(99,prior.run.cycle+1),rare=prior.RareMask,masters=prior.MasterMask,talents=prior.Talents,forge=prior.run.forge,cards=prior.Cards,branch=prior.run.branch,seed=prior.run.seed,weaponKits=prior.run.weaponKits,kit=prior.run.kit};
            Pack.Restore(prior.Pack.Save());
            Life=MaxLife;
            SaveBag();
        }

        static readonly string[] MasterIds={"obrez","pistol","mosin","maxim","conductor","gas","special"};
        static readonly string[] Names={"Конфискация","Сверхурочная","Красная нить","Стахановец","Попутный ветер","Густой туман","Второе дыхание"};
        static readonly string[] Effects={"Дольше оглушает","Быстрее готов снова","+1 к силе удара","Ещё один импульс","Сильнее отталкивает","Шире облако","+1 к силе удара"};
        int MasterIndex=>Array.IndexOf(MasterIds,Flow.Selected);
        internal int MasterBit=>MasterIndex<0||Chapter==11?0:1<<MasterIndex;
        internal bool Mastered=>(MasterMask&MasterBit)!=0;
        internal bool HasMastery(string item){
            int index=Array.IndexOf(MasterIds,item);
            return index>=0&&Chapter!=11&&(MasterMask&(1<<index))!=0;
        }
        internal string MasterName=>MasterBit==0?"Нет предмета":Names[MasterIndex];
        internal string MasterEffect=>MasterBit==0?"":Effects[MasterIndex];
        internal int MasterPriceFor(string item)=>24+3*Math.Max(0,Array.IndexOf(MasterIds,item))-(Gift(4)?4:0);
        internal int MasterPrice=>MasterPriceFor(Flow.Selected);

        internal float Mutation {get;private set;}
        internal float Rest {get;private set;}
        float mutationExtension;
        internal bool Mutant=>Mutation>0||RoadRam||Arena&&Mushroom;
        internal bool CanMutate=>OnRoad&&Chapter>=5&&Chapter<=10&&HasFungus&&BagAvailable&&!Training&&!PanelOpen&&
            !Mushroom&&!AutoMold&&!Mounted&&!Sliding&&!Dashing&&!Switching&&!Flying&&!InVault&&StunLeft<=0&&Rest<=0;
        bool dealTaken;
        float contractTime;
        internal bool Tempted=>!Exhibition&&OnRoad&&Life>3&&Coins<=CoinLimit-6&&Chapter>=6&&Chapter<=10&&Infection>=.5f&&
            !WhiteMarch&&!ShawarmaFight&&!dealTaken&&Time>1.3f&&Time<6.5f;
        internal string Contract=>contractTime>0?"Из 60 выдано 6   /   −3 ОЗ":Tempted?"H   /   Приказ № 0   ·   Получить 60 монет":null;
        void ResetPulse(){Mutation=Rest=contractTime=mutationExtension=0;dealTaken=false;}

        const float HuntTimeBonus = 2.4f;

        void ExtendMutation(Foe foe)
        {
            if (Mutation <= 0 || !foe.Reinforcement || !foe.Wave || mutationExtension >= HuntTimeBonus) return;
            float extension = Math.Min(Capital?.30f:.24f, HuntTimeBonus - mutationExtension);
            mutationExtension += extension;
            Mutation += extension;
        }
        void PolicyTick(float dt){
            Rest=Math.Max(0,Rest-dt);Mutation=Math.Max(0,Mutation-dt);contractTime=Math.Max(0,contractTime-dt);
        }
        bool PolicyInput(string key){
            if(StatsOpen&&key!=null&&key.Length==5&&key.StartsWith("gift",StringComparison.Ordinal)){
                int i=key[4]-'0';
                if(!CanLearn(i))return false;
                run.talents|=1<<i;return true;
            }
            if(key=="master")return BuyWeaponMastery(Flow.Selected);
            if(PanelOpen||Lost||Flow.Done)return false;
            if(key=="deal"&&Tempted&&Life>3&&Coins<=CoinLimit-6){
                Reward(6);Life-=3;dealTaken=true;contractTime=2;
                run.deals=Math.Min(12,run.deals+1);return true;
            }
            return false;
        }
        internal int GreenDoses=>run.doses;
        internal const int DosePercent=8;
        internal float Exposure=>ExposureAfter(GreenDoses);
        internal int InfectionAfterDose=>(int)Math.Round(100*(LockedFace?1:ExposureAfter(Math.Min(99,GreenDoses+1))));
        float ExposureAfter(int doses)=>Math.Max(0,Math.Min(.96f,(Chapter-1+WorldX/Length)*.082f+doses*DosePercent*.01f+
            (Capital?.16f:Commune?-.12f:0)+Deals*.035f+Stains*.12f+(Capital?.04f*CountBits(run.branch):0)+(Mutant?.22f:0)));
        internal int HealBonus=>CharmWaterBonus+RareHealing+(Commune?5:0)+(Gift(1)?2+(Commune&&Major(0)?2:0):0)+ForgeHeal+(HasCard(Clinic)?6:0)+(HasCard(Reserve)?8:0)+(Relic(3)?5:0);
        int roadCashVictories;

        void PayVictory(Foe e){
            int elite=EliteBonus(e);
            int cash=Coins;
            run.wins=Math.Min(999999,run.wins+1);
            ExtendMutation(e);
            if(!e.Reinforcement){
                // Later roads count regular foes for cash. Restarting a road resets
                // this cadence along with its treasury and enemies.
                int paidVictories=Chapter<=3?run.wins:++roadCashVictories;
                int basePay=Chapter<=2||paidVictories%(Chapter==3?2:Chapter>=8?5:4)==0||elite>0?1:0;
                int commission=paidVictories%3==0?RareIncome+BonusCash+(Capital?1:0):0;
                int dividend=HasCard(Dividend)&&paidVictories%4==0?4:0;
                Reward((basePay+elite+commission+dividend)*(Mutant&&Capital?2:1));
                if(RushGift>0&&Payday)Reward(2);
            }
            e.Paid=Coins-cash;
            // Later summoned waves award one XP payment per pair of defeats.
            // Their density must not max out the build at the start of chapter VIII.
            if(Chapter>=8&&e.Wave&&elite==0&&(run.wins&1)!=0)return;
            if(HasCard(FiveYears)&&Wins%3==0)EarnVictory();
            EarnVictory();
            if(elite>0||Plus&&run.wins%3==0)EarnVictory();
        }
    }

    public sealed partial class SliceStage
    {
        void Branches(SliceGame g){
            Box(10,48,1260,319,Brass,key:"panel");
            Box(13,51,1254,313,Soot);
            Box(25,60,350,48,SupplyRed,"ПАРТИЙНЫЙ БИЛЕТ",23);
            Box(385,60,260,48,Black,"МАНДАТЫ   "+g.Mandates,18,Gold);
            Box(652,60,280,48,Black,g.PathName.ToUpperInvariant(),20,Ivory);
            Box(939,60,315,48,Black,"Плесень    "+(int)(100*g.Infection)+" %",20,Lime);
            string[] title={"Коммунист","Взаимопомощь","Солидарность","Капиталист","Скидка акционера","Монополия"};
            string[] note={"+5 ОЗ от кипятка  ·  −12% плесени","+2 ОЗ от кипятка","−10% входящего урона","+1 монета за 3 победы  ·  +16% плесени","Мастерство дешевле на 4","+1 к силе при 30 монетах"};
            for(int i=0;i<6;i++){
                int x=28+i%3*416,y=121+i/3*95;
                bool own=g.Gift(i), can=g.CanLearn(i);
                string tone=i<3?"973328":"996827";
                if(i%3>0)Box(x-24,y+40,26,4,own||can?Gold:DarkBrass);
                Box(x,y,393,84,own?tone:can?SupplyPaper:"372D25",key:can?"gift"+i:"panel");
                Box(x+3,y+5,387,27,null,title[i],20,can?Black:Ivory);
                Box(x+3,y+30,387,24,null,note[i],15,can?SupplyMuted:own?Cream:"C6B994");
                string status=own?"ДЕЙСТВУЕТ":can?"1 МАНДАТ":
                    (i<3&&g.Capital||i>=3&&g.Commune)?"ДРУГОЙ ПУТЬ":i%3==0?"НУЖЕН МАНДАТ":
                    g.Level<(i%3==1?3:6)?"ОТКРОЕТСЯ НА "+(i%3==1?3:6)+" УР.":"НУЖЕН ПРЕДЫДУЩИЙ ТАЛАНТ";
                Box(x+8,y+59,377,20,own?"744A33":can?"E8CF99":"2B2621",status,13,can?Black:Ivory);
            }
            Box(26,310,880,43,null,g.Talents==0?"Выберите один путь на всё прохождение. На уровнях 3 и 6 откроются следующие таланты.":
                "Гриб   /   после самогонки     •     "+(g.Capital?"двойной доход за победы, медленнее бег":"бег быстрее, получаете больше урона"),16,Gold);
            Box(913,309,332,45,g.Unclaimed>0?Gold:DarkBrass,"ВЫБОРЫ ПОСТАНОВЛЕНИЙ   "+g.Unclaimed+"   →",15,g.Unclaimed>0?Black:Cream,"decrees");
        }
        void MandateHud(SliceGame g){
            if(!g.OnRoad||g.TwinScene||g.Lost||g.PanelOpen)return;
            if(g.Chapter>=5&&g.Chapter<=10&&g.HasFungus&&g.BagAvailable&&!g.Mounted){
                string text=g.Mutant?"Гриб   "+Math.Ceiling(g.Mutation)+" с":
                    g.Rest>0?"Гриб через "+Math.Ceiling(g.Rest)+" с":!g.CanMutate?"Гриб  /  "+g.FungusBlock:(g.SpecialContext?"V":"T")+"    /    Гриб";
                Box(92,85,224,38,g.Mutant?Leaf:Black,text,15,g.CanMutate?Lime:Cream,g.CanMutate?"mutation":"panel");
            }
            if(g.Contract!=null){
                // Keep the clickable offer clear of both the speaker and the combo counter.
                float y=g.LiveScore&&!g.Talking?160:85;
                if(g.WaterFlash>0)y+=42;
                Box(950,y,310,38,Leaf,g.Contract,15,Ivory,g.Tempted?"deal":"panel");
            }
        }
    }
}
