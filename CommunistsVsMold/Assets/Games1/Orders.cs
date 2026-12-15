using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        // Each errand belongs to one road. Only the paid seal crosses a checkpoint.
        static readonly (string scene,string name,string note,int goal,int coins)[] orders={
            ("01.05","Проверка пропуска","Поговорите с вахтёром и загляните\nв комнату пропусков.",2,5),
            ("02.03","Без очереди","На пути к киоску соберите серию\nиз четырёх побед.",4,6),
            ("03.01","Ревизия сметы","Разбейте рекламу и обыщите\nкомнату запасных смет.",2,7),
            ("04.02","Снять с учёта","На товарном пути победите\nМеточника до ухода с участка.",1,8),
            ("05.01","Верхняя полка","На первой крыше возьмите монеты\nс двух разных платформ.",2,6),
            ("06.01","Пятый вагон","Внутри бронепоезда победите\nпятерых за один участок.",5,7),
            ("07.03","Без багажа","Превратитесь в крокодила и\nпобедите в этом облике двоих.",2,8),
            ("08.02","Утренняя смена","Поднимите всех троих ходоков\nпервого ряда одним облаком.",3,8),
            ("09.02","Сухой закон","Победите Ящероголового, ни разу\nне получив урон в этом бою.",1,10),
            ("10.01","Местный актив","Поговорите с домоуправом\nи проверьте кладовую во дворе.",2,8),
            ("11.01","Без тряски","На первом спуске перепрыгните\nхотя бы два камня без тарана.",2,10),
            ("12.01","Свидетели","На первом уступе найдите газету,\nзамерщика и его тайник.",3,12)
        };
        static int Index(int chapter)=>Math.Max(0,Math.Min(orders.Length-1,chapter-1));
        internal static string OrderName(int chapter)=>orders[Index(chapter)].name;
        internal static string OrderNote(int chapter)=>orders[Index(chapter)].note;
        internal static int OrderGoal(int chapter)=>orders[Index(chapter)].goal;
        internal static int OrderCoins(int chapter)=>orders[Index(chapter)].coins;
        internal static string OrderScene(int chapter)=>orders[Index(chapter)].scene;
        internal int OrderMask=>run.orders;
        internal int OrderProgress=>OrderDone?OrderGoal(Chapter):OrderActive?orderProgress:0;
        internal float OrderFlash {get;private set;}
        internal bool OrderDone=>(run.orders&(1<<(Chapter-1)))!=0;
        internal bool OrderActive=>!Exhibition&&OnRoad&&Id==OrderScene(Chapter);
        internal bool MissedOrder=>!OrderDone&&(string.CompareOrdinal(Id,OrderScene(Chapter))>0||orderFailed);
        int orderProgress;
        bool orderFailed;

        void BeginOrder(){
            orderProgress=0;orderFailed=false;OrderFlash=0;
        }
        void MarkOrder(int value){
            if(!OrderActive||OrderDone||Lost||orderFailed)return;
            orderProgress=Math.Max(orderProgress,value);
            if(orderProgress<OrderGoal(Chapter))return;
            run.orders|=1<<(Chapter-1);
            Reward(OrderCoins(Chapter));
            OrderFlash=2.4f;
        }
        void StreetOrder(){
            if(!OrderActive||OrderDone)return;
            int bit=1<<(Chapter-1);
            int Seen(int mask)=>(mask&bit)!=0?1:0;
            switch(Chapter){
                case 1:case 10:MarkOrder(Seen(TalkMask)+Seen(CacheMask));break;
                case 3:MarkOrder(Seen(BrokenMask)+Seen(CacheMask));break;
                case 12:MarkOrder(Seen(NewsMask)+Seen(TalkMask)+Seen(CacheMask));break;
            }
        }
        void VictoryOrder(Foe e){
            if(!OrderActive||OrderDone)return;
            switch(Chapter){
                case 2:MarkOrder(Chain);break;
                case 4:if(e.TacticRole==TacticRank.Mark)MarkOrder(1);break;
                case 6:MarkOrder(Defeated);break;
                case 7:if(AutoMold)MarkOrder(orderProgress+1);break;
                case 9:if(e.Kind==LastKind.King)MarkOrder(1);break;
            }
        }
        void MissOrder(){
            if(OrderActive&&!OrderDone&&!orderFailed){
                orderFailed=true;OrderFlash=2.4f;
            }
        }
    }
}
