using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        // A draft costs one level, independently of stat points and the two political paths.
        internal const int FiveYears=0, Levy=1, Reserve=2, RedAlert=3, Cuts=4, Cult=5,
            Clinic=6, Spring=7, Dividend=8, Solidarity=9, Overtime=10, Strike=11;
        internal static readonly string[] Decrees={
            "Пятилетка за три года","Экспроприация","Бронепоезд в запасе","Красная угроза",
            "Оптимизация расходов","Культ личности","Здравпункт","На подрессорках",
            "Дивиденды","Субботник","Сверх плана","Ударник"};
        internal static readonly string[] Benefits={
            "Каждая 3-я победа даёт ещё 10 опыта","+1 монета за каждую победу","Один раз вернуться с 36 ОЗ",
            "При 35 ОЗ и ниже сила удара +1","+3 монеты за победу, предел ОЗ −10","За серию от 3 побед ещё +1 монета",
            "Кипяток и аптечки лечат ещё на 6 ОЗ","Отскок от врага выше на 20%",
            "Каждая 4-я победа даёт ещё 8 монет","За отскок от врага +3 ОЗ",
            "Рывок в воздухе длиннее на 25%","Точное уклонение лечит на 4 ОЗ"};
        internal static readonly string[] Relics={"Нефтяной пай","Гудок","Чешуя","Ключ","Зеркало"};
        internal static readonly string[] RelicEffects={"+1 монета за победу","Высокий отскок","−5% урона","+5 ОЗ к лечению","−10% урона"};
        // Advanced nodes require the parent in the corresponding column.
        static bool ValidPath(int branch,int level,int talents){
            int parents=(talents&1)!=0?talents:talents>>3;
            return (branch&~(parents>>1))==0&&CountBits(branch)<=(level>=9?2:level>=7?1:0);
        }
        internal bool Major(int i)=>(run.branch&(1<<i))!=0;
        internal bool CanMajor(int i)=>!Major(i)&&ValidPath(run.branch|(1<<i),Level,Talents);
        internal int Cards=>run.cards;
        internal int RelicMask=>run.relics;
        internal int Unclaimed=>Level-1-CountBits(Cards);
        internal bool HasCard(int id)=>(Cards&(1<<id))!=0;
        internal bool Relic(int i)=>(RelicMask&(1<<i))!=0;
        internal bool ReserveSpent=>run.spent!=0;
        internal static bool ForProfit(int i)=>i==Cuts||i==Dividend||i==Overtime;
        internal int Stains=>CountBits(Cards&((1<<Cuts)|(1<<Dividend)|(1<<Overtime)));
        internal bool ArchiveOpen {get;private set;}
        internal bool DraftOpen=>StatsOpen&&ArchiveOpen;
        internal int Offer(int slot){
            if(Unclaimed<=0||slot<0||slot>=3)return -1;
            // Each draw samples without replacement. Retrying a segment cannot reroll its hand.
            uint state=unchecked((uint)(run.seed+7919*Cards+563*CycleNumber));
            int seen=Cards;
            for(int j=0;j<=slot;j++){
                state=unchecked(state*1664525u+1013904223u);
                int offset=(int)((state>>8)%(Decrees.Length-CountBits(seen)));
                for(int i=0;i<Decrees.Length;i++){
                    if((seen&(1<<i))!=0)continue;
                    if(offset--!=0)continue;
                    if(j==slot)return i;
                    seen|=1<<i;break;
                }
            }
            return -1;
        }
        int lastDraft=-1;
        internal int LastDraft=>lastDraft;
        bool DraftInput(string key){
            if(!StatsOpen){ArchiveOpen=false;return false;}
            if(key=="decrees"){ArchiveOpen=!ArchiveOpen;return true;}
            if(!DraftOpen)return false;
            if(key=="major0"||key=="major1"){
                int side=key=="major0"?0:1;
                if(!CanMajor(side))return false;
                run.branch|=1<<side;return true;
            }
            int k=key switch{"pick0" or "one"=>0,"pick1" or "two"=>1,"pick2" or "three"=>2,_=>-1};
            int id=Offer(k);
            if(id<0)return false;
            run.cards|=1<<id;lastDraft=id;
            Life=Math.Min(MaxLife,Life);
            if(ForProfit(id)){
                creedSeconds=2.3f;
                creed=Stains==1?"Ничего личного. Для общего дела.":Stains==2?"Общего? Я сказал — моего.":"Рабочих много. Я один.";
            }
            return true;
        }
        float creedSeconds;
        string creed;
        internal string Creed=>creedSeconds>0&&!TwinScene?creed:null;
        internal int BonusCash=>ForgeIncome+(HasCard(Levy)?1:0)+(Capital&&Major(0)?2:0)+(HasCard(Cuts)?3:0)+
            (HasCard(Cult)&&Chain>=2?1:0)+(HasCard(Dividend)&&Wins%4==0?8:0)+(Relic(0)?1:0);
        internal float Plating=>(Commune&&Major(1)?.88f:1)*ForgeGuard*(Relic(2)?.95f:1)*(Relic(4)?.90f:1);
        internal bool RedPower=>HasCard(RedAlert)&&Life<=35;
        void AwardRelic(int i){
            if(Exhibition||Relic(i))return;
            run.relics|=1<<i;
            PayStyle();
            prize=Relics[i]+"   /   "+RelicEffects[i]+(StyleCoins>0?"   +"+StyleCoins+" мон.":"");
            prizeTime=3;
        }
        internal bool Rescue(){
            if(!Lost||TimedOut||!HasCard(Reserve)||ReserveSpent||Exhibition)return false;
            run.spent=1;
            Life=36;hitDelay=1.5f;ContactLoss=false;
            MarkMove("БРОНЕПОЕЗД   +36",1.3f);
            return true;
        }
    }

    public sealed partial class SliceStage
    {
        void DecreePanel(SliceGame g){
            Box(10,48,1260,566,Brass,key:"panel");
            Box(13,51,1254,560,Soot);
            Box(24,62,1230,55,SupplyRed);
            Box(36,67,354,44,null,"ПОСТАНОВЛЕНИЯ",22);
            Box(426,69,355,40,Black,g.PathName+"   ·   Плесень "+(int)(100*g.Infection)+"%",18,Lime);
            Box(806,69,270,40,Black,"←   Характеристики",18,Gold,"decrees");
            Box(1084,69,156,40,Black,"Esc   Закрыть",17,Gold,"close");
            Box(32,124,387,34,Black,"ВЫБОРОВ ОСТАЛОСЬ   "+g.Unclaimed,17,Gold);
            Box(439,124,386,34,Black,"ОЧКИ ХАРАКТЕРИСТИК   "+g.Points,17,Cream);
            Box(845,124,389,34,Black,"МАНДАТЫ   "+g.Mandates,17,Cream);
            if(g.Unclaimed>0){
                for(int j=0;j<3;j++){
                    int i=g.Offer(j), x=34+j*409;
                    bool profit=SliceGame.ForProfit(i);
                    string tone=profit?"385637":SupplyRed;
                    Box(x,169,393,139,SupplyPaper,key:"pick"+j);
                    Box(x,169,393,6,tone);
                    Box(x+8,179,377,30,null,SliceGame.Decrees[i],21,Black);
                    Box(x+5,209,383,26,null,SliceGame.Benefits[i],16,SupplyMuted);
                    Box(x+5,235,383,24,null,profit?"Плесень   +12%":"Без заражения",16,tone);
                    Box(x+14,264,365,37,tone,"Принять · 1 выбор",17,Ivory);
                }
            }else{
                Box(32,174,1216,52,null,g.Level==SliceGame.LevelCap?"Все постановления приняты":"Следующий выбор на уровне "+(g.Level+1),24,Gold);
                Box(32,208,1216,35,null,"Усиления действуют до конца прохождения",18,Cream);
            }
            int accepted=g.LastDraft;
            if(accepted>=0&&g.HasCard(accepted)){
                string status=accepted==SliceGame.Reserve&&g.ReserveSpent?"ИЗРАСХОДОВАНО":"ПРИНЯТО";
                Box(34,315,1211,32,Leaf,status+"   ·   "+SliceGame.Decrees[accepted]+
                    "   ·   "+SliceGame.Benefits[accepted],17,Ivory);
            }else Box(34,315,1211,32,Black,"ПРИНЯТЫЕ ПОСТАНОВЛЕНИЯ",17,Cream);
            int owned=0;
            for(int i=0;i<SliceGame.Decrees.Length;i++)if(g.HasCard(i)){
                int x=34+owned%3*409,y=351+owned/3*23;
                string name=SliceGame.Decrees[i];
                if(i==SliceGame.Reserve&&g.ReserveSpent)name+="  ·  израсходовано";
                Box(x,y,393,21,SliceGame.ForProfit(i)?"345034":"443528",name,16,Ivory);owned++;
            }
            for(int i=0;i<2;i++){
                string name=g.Capital?(i==0?"Рента  ·  +2 монеты":"Картель  ·  при 75 монетах сила +1"):
                    (i==0?"Бригада  ·  ещё +2 ОЗ за победу":"Круговая порука  ·  −12% урона");
                string status=g.Major(i)?"★  ":g.CanMajor(i)?"+  ":!g.Commune&&!g.Capital?"Нужен путь   /   ":!g.Gift((g.Capital?4:1)+i)?"Нужен талант "+(i+2)+"   /   ":g.Level<7?"Ур. 7   /   ":"Ур. 9   /   ";
                Box(34+i*613,449,598,42,g.CanMajor(i)?Gold:g.Major(i)?Leaf:DarkBrass,status+name+(g.Capital?"   ·   +4%":""),
                    17,g.CanMajor(i)?Black:Ivory,g.CanMajor(i)?"major"+i:"panel");
            }
            for(int j=0;j<5;j++){
                int x=34+j*245;bool won=g.Relic(j);
                Box(x,507,236,81,won?"69442B":"292521");
                Box(x+4,516,228,27,null,won?SliceGame.Relics[j]:"Глава "+new[]{"IV","V","IX","X","XI"}[j],18,won?Gold:"C0AC8D");
                Box(x+4,546,228,28,null,won?SliceGame.RelicEffects[j]:"Трофей не получен",15,Cream);
            }
        }
    }
}
