using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    internal sealed partial class SharedRaceWorld
    {
        internal readonly bool Square;
        internal const int Pit=3210, PitWidth=138;
        internal int Slams,Shots;
        internal float Zoom {get;private set;}=1;
        float center=640;
        internal float ScreenX(float x)=>640+(x-center)*Zoom;
        internal float Floor=>606+Math.Min(0,Math.Min(Left.Height,Right.Height))*Zoom;
        internal float ScreenY(float height)=>Floor-height*Zoom;
        float Ground(float x)=>Square&&x>=Pit&&x<=Pit+PitWidth?-58:0;

        void PopulateSquare(){
            void Add(int gate,int x,bool giant=false){
                var enemy=new Enemy(gate,x,giant?SliceGame.Foe.Brute:SliceGame.Foe.Courier);
                if(giant){
                    enemy.Giant=true;enemy.Upper=gate==1;
                    enemy.Body.Health=enemy.Body.MaxHealth=22;
                }
                Enemies.Add(enemy);
            }
            Add(0,830);Add(0,1180);Add(0,1550);
            Add(1,2020);Add(1,2630,true);
            Add(2,3970,true);
            Add(3,4910);Add(3,5240);Add(3,5750);Add(3,5990);
        }

        // Fit the two silhouettes between the scoreboard and the road.
        // Pull out immediately. Ease back in only when both fit.
        void FrameSquare(){
            float span=Math.Abs(Left.World-Right.World);
            float target=Math.Min(1,Math.Min(1110/(span+180),488/(Math.Max(Left.Height,Right.Height)-Math.Min(0,Math.Min(Left.Height,Right.Height))+242)));
            Zoom=Math.Min(target,Zoom+TickSeconds*.86f);
            float half=640/Zoom;
            center=Clamp((Left.World+Right.World)*.5f,half-50,Length+FinishMargin-half);
        }

        internal void Throw(Hero h,bool vertical){
            if(!h.Alive||h.Flying||h.FinishedAt.HasValue)return;
            h.Vertical=vertical;h.Flight=vertical?2:1.6f;
            h.Launch=h.World;h.LaunchHeight=h.Height;h.Velocity=0;h.Attack=0;
        }

        void FlightStep(Hero h){
            h.Flight=Math.Max(0,h.Flight-TickSeconds);
            float t=1-h.Flight/(h.Vertical?2:1.6f);
            if(!h.Vertical)h.World=Math.Max(80,h.Launch-2560*t*(2-t));
            h.Height=h.LaunchHeight*(1-t)+(h.Vertical?1440:245)*4*t*(1-t);
            if(!h.Flying){h.Height=Ground(h.World);h.Hit=1.3f;}
        }

        void StepGiant(Enemy e,int index){
            var b=e.Body;
            b.Stagger=Math.Max(0,b.Stagger-TickSeconds);
            e.Guard=Math.Max(0,e.Guard-TickSeconds);
            if(e.Victim!=null){
                b.Windup=Math.Max(0,b.Windup-TickSeconds);
                if(b.Windup>0)return;
                var h=e.Victim;e.Victim=null;e.Guard=1.75f;Slams++;
                float reach=(h.World-b.World)*e.Side;
                if(!h.Alive||h.Flying||h.Hit>0||reach< -52||reach>270||h.Height>65)return;
                Hurt(h,e);
                Throw(h,e.Upper);
                return;
            }
            var player=Closest(e,index);
            if(player==null||e.Guard>0)return;
            float dx=player.World-b.World;
            b.Active|=Math.Abs(dx)<730;
            if(!b.Active)return;
            b.Direction=dx<0?-1:1;
            if(Math.Abs(dx)>255){
                b.World=Clamp(b.World+85*TickSeconds*b.Direction,GateStarts[wave]+90,Gate-75);
                return;
            }
            e.Side=b.Direction;e.Victim=player;b.Windup=.72f;
        }
    }

    public sealed partial class SliceStage
    {
        List<StageMark> SquareFrame(SharedRaceWorld w){
            float scroll=(640-w.ScreenX(0))*.42f;
            int first=(int)Math.Floor(scroll/1280);
            for(int i=first;i<=first+1;i++){
                Art((i&1)==0?"square":"gates",640+i*1280-scroll,720,720,width:1390);
                if(i!=first)marks[marks.Count-1].blendLeft=110;
            }
            Box(0,106,1280,501,"35180D25");
            float floor=w.Floor;
            Box(0,floor,1280,635-floor,Black);
            Box(0,floor,1280,4,Gold);
            float z=w.Zoom;
            float pit=w.ScreenX(SharedRaceWorld.Pit);
            if(pit> -150&&pit<1280){
                float width=SharedRaceWorld.PitWidth*z;
                Box(pit,floor,width,630-floor,"100D13");
                for(float left=pit;left<pit+width-10;left+=18)
                    Stroke(left,floor+13,left+9,floor+1,5,Gold);
                if(floor<604)Box(pit-18,floor-185,width+36,30,Red,"W  /  ↑",17);
            }
            // The common projection is also applied to the polygons of the giants.
            int start=marks.Count;
            float X(float wx)=>w.ScreenX(wx)/z;
            foreach(var e in w.Enemies){
                var b=e.Body;
                float x=X(b.World);
                if(x*z< -185||x*z>1465||e.Wave>w.Wave||b.Health<=0)continue;
                if(e.Giant){
                    TitanPrint(x,612,b.Direction<0,e.Upper,b.Windup>0?1-b.Windup/.72f:0,
                        Math.Max(0,(e.Guard-1.5f)*4),w.Elapsed,b.Stagger/.12f);
                    if(e.Victim!=null){
                        float left=x+(e.Side<0?-270:0);
                        Box(left,600,270,11,Red);Box(left,600,270*(1-b.Windup/.72f),6,Gold);
                        Box(x-132,250,264,38,Red,"P"+e.Victim.Id+(e.Upper?"   ↑   АППЕРКОТ":"   ←   ЗАМАХ"),19);
                    }
                }else EnemyFrame(b,x,b.Direction<0,155);
                float y=e.Giant?299:431;
                Box(x-54,y,108,10,Black);
                Box(x-52,y+2,104f*b.Health/b.MaxHealth,6,Red);
                if(!e.Giant&&b.Windup>0)Box(x-16,y-36,32,30,Gold,"!",18,Black);
            }
            void Hero(SharedRaceWorld.Hero h){
                float x=X(h.World),foot=612-h.Height;
                string ink=h.Id==1?"F8CB72":"83D7E2";
                if(!h.Alive)return;
                if(h.Height>0)Art("action",x,foot,188,672,66,1095,493,h.Facing<0);
                else{
                    int f=h.Moving?(int)(h.Stride/40)%6:0;
                    int col=f%3*512,row=f/3*512;
                    Art("run",x,foot,200,col,row,col+512,row+512,h.Facing<0);
                }
                marks[marks.Count-1].artTint=ink;
                if(h.Hit>.22f&&h.Hit<.74f)marks[marks.Count-1].transparency=.28f;
                if(h.Attack>.19f){
                    float tip=x+91*h.Facing;
                    Stroke(tip,foot-110,tip+h.Facing*222,foot-111,5,ink);
                    Burst(tip,foot-110,28);
                }
            }
            Hero(w.Left);Hero(w.Right);
            for(int i=start;i<marks.Count;i++){
                var m=marks[i];m.x*=z;m.y=floor+(m.y-612)*z;m.w*=z;m.h*=z;
                if(m.size>0)m.size=Math.Max(12,(int)(m.size*z));
                if(m.polygon==null||z==1)continue;
                m.polygon=(float[])m.polygon.Clone();
                for(int j=0;j<m.polygon.Length;j++)m.polygon[j]*=z;
            }
            float gate=w.ScreenX(w.Gate);
            if(gate>0&&gate<1280){
                Box(gate-3,165,6,floor-165,Gold);
                Box(Math.Max(0,gate-127),135,127,30,Black,w.Wave==4?"ФИНИШ":"ЗАСЛОН",17,Gold);
            }
            void Tag(SharedRaceWorld.Hero h){
                float dx=Math.Abs(w.Left.World-w.Right.World)*z<85?(h.Id==1?-35:35):0;
                float x=Math.Max(0,Math.Min(1214,w.ScreenX(h.World)-33+dx));
                float y=Math.Max(109,w.ScreenY(h.Height)-203*z-33);
                Box(x,y,66,27,h.Id==1?"56372B":"164360",h.Alive?"P"+h.Id:$"{h.Respawn:F1} с",17,h.Id==1?Gold:"83D7E2");
            }
            Tag(w.Left);Tag(w.Right);
            SquareHud(w);
            return marks;
        }
    }
}
