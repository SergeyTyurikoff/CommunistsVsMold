using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        static int Previous264Boundary(string scene) => scene switch
        {
            "05.04" or "05.05" => 8350,
            "10.04" or "10.05" => 7210,
            "10.06" or "10.07" or "10.08" => 8810,
            "10.09" or "10.10" or "10.11" or "10.12" or "10.13" or "10.14" or "10.15" or "10.16" => 10380,
            "11.04" or "11.05" or "11.06" => 5100,
            "11.07" => 7820,
            "12.04" or "12.05" or "12.06" => 3650,
            "12.07" or "12.08" => 4930,
            _ => -1
        };

        // Preserve the established fights and their scripted positions. Give
        // each chapter a short playable section before its old exit transition.
        internal static (int start, string title) FinalStretch(string scene) => scene switch
        {
            "01.08" => (7900, "К ВЫХОДУ ИЗ КОЛОННАДЫ"),
            "02.08" => (13700, "ОБХОД ЧЕРЕЗ ВОРОТА"),
            "03.13" => (14500, "ПРОРВИТЕСЬ К ВОКЗАЛУ"),
            "04.03" => (11580, "ДВОР ТОВАРНОЙ СТАНЦИИ"),
            "05.03" => (8350, "ПОСЛЕДНИЙ ТАМБУР"),
            "06.01" => (15660, "ХВОСТ СОСТАВА"),
            "07.06" => (14440, "ПРОЙДИТЕ К ПЛОЩАДИ"),
            "08.03" => (14020, "ПРОХОД ВДОЛЬ КАНАЛА"),
            "09.03" => (9060, "ЗА АРКОЙ"),
            "10.03" => (7210, "ДАЛЬНИЙ ДВОР"),
            "11.03" => (5100, "РАЗБИТАЯ ДОРОГА"),
            "12.03" => (3650, "СПУСК В КАРЬЕР"),
            _ => (0, null)
        };

        void AddFinalStretch()
        {
            var (entry,title)=FinalStretch(Id);
            if(title==null||goal<=entry+350||Exhibition)return;
            // Cart riders keep the authored ride and jump over two more rocks.
            if(Id=="11.03"){
                int count=Stones.Length;
                Array.Resize(ref Stones,count+2);
                Stones[count]=entry+225;
                Stones[count+1]=entry+475;
                return;
            }
            // The baggage checkpoint remains a crossing with the recovered items.
            if(Id=="07.06")return;

            int n=roadCanopies.Length;
            Array.Resize(ref roadCanopies,n+2);
            roadCanopies[n]=new Canopy(entry+165,150,99);
            roadCanopies[n+1]=new Canopy(entry+355,Chapter>=5?224:152,176);
            if(Chapter==1)return; // Let the player take the upper route before the encounter.

            void AddFoe(int offset,int style,float height=0)
            {
                float world=entry+offset;
                if(world>goal-65||Array.Exists(Enemies,e=>Math.Abs(e.World-world)<60))return;
                var foe=new Foe((int)world,style){
                    Scale=FigureScale, Pursuer=true, Rise=height,
                    PounceEnabled=height>0&&Chapter>=4&&style==Foe.Courier
                };
                if(WhiteMarch)PrepareWalker(foe);
                var crowd=Enemies;
                Array.Resize(ref crowd,crowd.Length+1);
                crowd[crowd.Length-1]=foe;
                Enemies=crowd;
            }
            AddFoe(172,Chapter==12?0:Foe.Courier);
            AddFoe(355,Chapter<=3?0:Foe.Courier,176);
            if(Chapter>=6&&Chapter!=12)AddFoe(485,Foe.Spitter);
        }

        internal string StretchObjective
        {
            get {
                var (entry,title)=FinalStretch(Id);
                return OnRoad&&WorldX>=entry-100&&!Talking&&!RushActive?title:null;
            }
        }
    }
}
