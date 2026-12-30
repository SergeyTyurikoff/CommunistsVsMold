#if LONG_LEVELS
using System;
using System.Collections.Generic;
using System.Linq;

namespace Kommunisty.Games1
{
    // One uninterrupted play-through. No timers run in dialogue-only scenes or menus.
    internal sealed class RoadLog244
    {
        sealed class Road
        {
            public float Distance;
            public int Frames, Gap, Longest, First=-1, Encounters;
            public bool Seen;
            public float GapX, LongX, LongEnd;
        }
        readonly Dictionary<string,Road> roads=new();
        public void Observe(SliceGame g,int fps){
            if(!g.OnRoad&&!g.Arena||g.PanelOpen||g.Lost)return;
            if(!roads.TryGetValue(g.Id,out var r)){
                roads.Add(g.Id,r=new Road{Distance=Math.Max(0,g.Goal-g.WorldX),GapX=g.WorldX});
            }
            bool crowd=g.Id=="03.12"&&g.RushFighters.Any(e=>e.HitDirection==0&&Math.Abs(e.World-g.WorldX)<750);
            bool danger=g.Arena||g.RivalActive||g.RushActive||crowd||g.Baggage&&g.InspectorActive&&!g.Stamp||
                g.Enemies.Any(e=>e.Health>0&&!e.Dormant&&
                !g.Hidden(e)&&g.Visible(e)&&Math.Abs(g.WorldX-e.World)<750);
            if(r.First<0&&(danger||g.HallChoice||g.StoreAvailable||g.Training||g.Water.Any(x=>x!=0&&Math.Abs(x-g.WorldX)<180)))
                r.First=r.Frames;
            if(danger){
                if(!r.Seen||r.Gap>=fps)r.Encounters++;
                r.Seen=true;r.Gap=0;
            }else{
                if(r.Gap++==0){r.GapX=g.WorldX;}
                if(r.Gap>r.Longest){r.Longest=r.Gap;r.LongX=r.GapX;r.LongEnd=g.WorldX;}
            }
            r.Frames++;
        }
        public void Print(int fps){
            Console.WriteLine("RHYTHM scene,length,field_seconds,first_choice_seconds,contacts,longest_gap,gap_start,gap_end");
            foreach(var pair in roads){
                var r=pair.Value;
                Console.WriteLine(FormattableString.Invariant($"RHYTHM {pair.Key},{r.Distance:F0},{r.Frames/(float)fps:F2},{(r.First<0?-1:r.First/(float)fps):F2},{r.Encounters},{r.Longest/(float)fps:F2},{r.LongX:F0},{r.LongEnd:F0}"));
            }
        }
    }
}
#endif
