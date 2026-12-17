using System;
using System.Collections.Generic;
using MaterialPrint = Kommunisty.Games1.SliceGame.MaterialPrint;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum MaterialPrint { Pillar, Lamp, Flag, Freight, Drum, Impact, Water }
        internal sealed class Fixture
        {
            internal float World, Width, Height, Floor=612;
            internal MaterialPrint Kind;
            internal float Age=-1, Delay;
            internal int Direction;
            internal bool Spent=>Age>=0;
        }

        internal readonly List<Fixture> Fixtures=new List<Fixture>(24);
        internal int Crashes {get; private set;}
        internal bool Wilhelm {get; private set;}
        bool screamDue;
        float screamDelay;
        internal const int LandmarkStep=1260, LandmarkOrigin=420;

        void PrepareFixtures(){
            Fixtures.Clear();Crashes=0;Wilhelm=screamDue=false;screamDelay=0;
            if(!OnRoad||Baggage||Duel)return;
            // Keep the silhouettes and exact ground positions of the existing panorama.
            if(Chapter<=3){
                for(int i=1;i*LandmarkStep+LandmarkOrigin<goal;i++){
                    int world=i*LandmarkStep+LandmarkOrigin;
                    if(world<origin)continue;
                    bool flag=i%3==0, pillar=Chapter==1&&!flag;
                    Fixtures.Add(new Fixture {World=world,Width=flag?64:pillar?86:44,Height=flag?292:pillar?355:310,
                        Kind=flag?MaterialPrint.Flag:pillar?MaterialPrint.Pillar:MaterialPrint.Lamp});
                }
            }
            if(Training||Id=="03.12")return;
            // Clusters occupy gaps in the street. Rewards and route markers stay independent.
            int step=Chapter<=3?2240:Chapter==4?1960:1560;
            for(float center=origin+(RivalActive?485:Chapter==4?1540:995);center<goal-215;center+=step){
                for(int n=0;n<4;n++){
                    float a=center+(n==0?0:n==1?136:n==2?-136:272);
                    if(a<origin+305||a>goal-180||!FreeSpot(a))continue;
                    Fixtures.Add(new Fixture{World=a,Kind=MaterialPrint.Drum,Height=100,Width=66});
                    float b=FreeSpot(a+132)?a+132:a-132;
                    if(b>origin+155&&b<goal-95&&FreeSpot(b))
                        Fixtures.Add(new Fixture{World=b,Kind=MaterialPrint.Freight,Height=97,Width=102});
                    break;
                }
            }
        }

        bool FreeSpot(float x){
            foreach(var p in Fixtures)if(Math.Abs(p.World-x)<119)return false;
            foreach(var p in RoadCrates)if(Math.Abs(p.World-x)<126)return false;
            foreach(var p in streetScenery)if(Math.Abs(p.World-x)<108)return false;
            foreach(int w in Water)if(w>0&&Math.Abs(w-x)<121)return false;
            var s=StreetHere;
            return s==null||(Math.Abs(s.NewsX-x)>115&&Math.Abs(s.CacheX-x)>143&&
                Math.Abs(s.PersonX-x)>128&&Math.Abs(s.PropX-x)>125);
        }

        // All causes share one transition. Scenery cannot collect money or deal extra actor damage.
        void Shatter(Fixture p,int dir){
            if(p.Spent)return;
            p.Age=0;p.Delay=0;p.Direction=dir<0?-1:1;
            Crashes++;
            if(!Wilhelm&&!screamDue&&(Id=="04.01"||Id=="06.01")&&Crashes>=2){
                screamDue=true;screamDelay=.23f;
            }
            foreach(var q in Fixtures){
                float distance=Math.Abs(q.World-p.World);
                if(q.Spent||q.Delay>0||distance>232)continue;
                q.Delay=.085f+distance*.00048f;
                q.Direction=q.World<p.World?-1:1;
            }
        }
        void ImpactPrint(float x,int direction,bool water=false){
            var p=new Fixture{World=x,Kind=water?MaterialPrint.Water:MaterialPrint.Impact};
            Fixtures.Add(p);
            Shatter(p,direction);
        }
        internal bool LandmarkGone(float x){
            foreach(var p in Fixtures)
                if(p.Spent&&p.Kind<=MaterialPrint.Flag&&Math.Abs(p.World-x)<1)return true;
            return false;
        }
        // World space, so camera motion and parallax never move the collision volumes.
        internal void SmashAt(float world,float y,float radius,int direction,bool includeStreet=true){
            foreach(var p in Fixtures){
                if(p.Spent||p.Delay>0||Math.Abs(world-p.World)>radius+p.Width*.5f||
                    y<p.Floor-p.Height-radius||y>p.Floor+radius)continue;
                Shatter(p,direction);
            }
            // Reserve the first platform's tutorial hydrant for the player dash or ram.
            if(!includeStreet||Id=="04.01"&&!RoadRam)return;
            foreach(var item in streetScenery){
                if(item.Broken||Math.Abs(item.World-world)>radius+36||y<532-radius||y>612+radius)continue;
                BreakStreetItem(item,direction,false);
            }
        }
        void SmashAlongShot(){
            if(!OnRoad)return;
            // Stop at the visible impact. A shot above a crate must miss it.
            float from=WorldX,to=ImpactX+CameraX;
            float dx=to-from,dy=ImpactY-LaunchY;
            int samples=Math.Max(1,(int)Math.Ceiling(Math.Max(Math.Abs(dx),Math.Abs(dy))/25));
            for(int i=0;i<=samples;i++){
                float t=(float)i/samples;
                float x=from+t*dx;
                if(x<CameraX||x>CameraX+1280)break;
                SmashAt(x,LaunchY+t*dy,6,Facing);
            }
        }
        void StepFixtures(float next,float dt){
            if(screamDue&&(screamDelay-=dt)<=0){Wilhelm=true;screamDue=false;}
            foreach(var p in Fixtures){
                if(p.Spent){if(p.Age<.86f)p.Age+=dt;continue;}
                if(p.Delay>0&&(p.Delay-=dt)<=0)Shatter(p,p.Direction);
            }
            if(Dashing||Sliding||Mushroom||Ram>0)
                SmashAt(next,588-Height,Ram>0?112:42,Facing,!Dashing);
        }
    }

    public sealed partial class SliceStage
    {
        const float BreakPrintLife=.78f, DrumPrintInterval=.08f, DrumPrintStep=19;

        void DrawFixtures(SliceGame g){
            if(!g.OnRoad)return;
            int bursts=0;
            foreach(var p in g.Fixtures){
                float x=p.World-g.CameraX;
                if(x< -390||x>1670)continue;
                if(p.Spent){
                    if(!holding&&p.Age<BreakPrintLife&&x>=-280&&x<=1560&&bursts<5){
                        bursts++;
                        DrawBreakPrint(p,x);
                    }
                    continue;
                }
                if(p.Kind!=SliceGame.MaterialPrint.Freight&&p.Kind!=SliceGame.MaterialPrint.Drum)continue;
                ContactShadow(x,p.Width);
                if(p.Kind==SliceGame.MaterialPrint.Freight){
                    Art("landmarks",x,612,97,590,147,945,477);
                    // Steel bands distinguish scenery from the red-star cash pickup.
                    for(int i=-1;i<=1;i+=2)Stroke(x-45,566+i*41,x+45,566-i*41,7,"453B35");
                }else{
                    Box(x-32,518,64,92,Black);
                    Box(x-28,521,56,86,"972C1B");Box(x-23,521,13,85,"EB632C");
                    Box(x+13,521,13,85,"561E19");
                    for(int j=0;j<4;j++){
                        float y=515+29*j;
                        Box(x-34,y,68,9,Black);Box(x-32,y+1,60,3,"C3915D");
                        Stroke(x-26,y+4,x-16,y+4,2,Cream);
                    }
                    Box(x-19,510,16,6,Black);
                    Stroke(x-24,547,x-15,531,2,"B3351B");
                    Stroke(x-23,592,x-15,580,2,"B3351B");
                    Cutout(x-12,551,24,21,Gold,0,20,12,0,24,20);
                    Box(x-1,559,3,6,Black);Box(x-1,567,3,2,Black);
                }
            }
        }

        void DrawBreakPrint(SliceGame.Fixture p,float x){
            var (ink,cut,count,spread,lift,gravity,life)=p.Kind switch{
                MaterialPrint.Pillar=>("53505C","D5BD94",7,177f,147f,780f,.43f),
                MaterialPrint.Lamp=>("3C5865","FFE099",8,292f,184f,865f,.40f),
                MaterialPrint.Flag=>("792E49","F59482",5,130f,85f,450f,.52f),
                MaterialPrint.Freight=>("75391F","E8A15B",9,227f,172f,780f,.46f),
                MaterialPrint.Drum=>("B5351B","FFD276",9,238f,216f,900f,.36f),
                MaterialPrint.Water=>("356274","A8DDD3",8,152f,165f,610f,.50f),
                _=>("705044","DFB287",5,164f,95f,625f,.32f)
            };
            float age=p.Age,floor=p.Floor;
            float trace=Unit((BreakPrintLife-age)/.30f);
            float reach=(p.Kind<=MaterialPrint.Drum?28:20)*trace;
            Stroke(x-reach,floor-2,x+reach,floor-2,3*trace,"2B1B17A3");
            Stroke(x-13*trace,floor-4,x+17*trace,floor-6,2*trace,ink);
            Stroke(x+2*trace,floor-7,x+12*trace,floor-9,1.5f*trace,cut);
            if(p.Kind==MaterialPrint.Drum||p.Kind==MaterialPrint.Impact||p.Kind==MaterialPrint.Water)
                Rupture(x,p.Floor,p.Age,(int)p.World,p.Kind==MaterialPrint.Water);
            if(p.Kind<=MaterialPrint.Drum)FlyingPrint(p,x);
            if(p.Kind==MaterialPrint.Drum)DrumBurst(p,x,ink,cut);

            uint seed=(uint)p.World^0x9E3779B9u;
            bool drum=p.Kind==MaterialPrint.Drum;
            bool sparks=drum||p.Kind==MaterialPrint.Lamp;
            float launchHeight=Math.Min(p.Height*.46f,104);
            for(int i=0;i<count;i++){
                int phase=drum?i%3:0;
                float t=age-phase*DrumPrintInterval-(drum?0:(i%3)*.016f);
                float offset=(PrintRandom(ref seed)-.5f)*20;
                float vx=(PrintRandom(ref seed)-.5f)*spread+p.Direction*spread*.30f;
                float vy=-lift*(.54f+PrintRandom(ref seed)*.66f);
                float startY=floor-9-launchHeight*PrintRandom(ref seed);
                float length=.012f+PrintRandom(ref seed)*.033f;
                if(t<0||t>=life)continue;
                float px=x+offset+p.Direction*phase*DrumPrintStep+t*vx;
                float py=startY+t*(vy+gravity*.5f*t);
                if(py>=floor-2)continue;
                float size=Unit((life-t)/.10f);
                float tail=Math.Min(t,length*size);
                float backY=py-tail*(vy+gravity*(t-tail*.5f));
                Stroke(px-vx*tail,backY,px+2*p.Direction*size,py,
                    (sparks?2.4f:3.5f)*size,i%3==0?ink:cut);
            }
        }

        void DrumBurst(SliceGame.Fixture p,float x,string ink,string cut){
            // Three offset impressions spread along the ground without another gameplay event.
            for(int i=0;i<3;i++){
                float t=(p.Age-i*DrumPrintInterval)/.14f;
                if(t<0||t>=1)continue;
                float at=x+p.Direction*i*DrumPrintStep,y=p.Floor-27+i*7;
                float span=13+t*39,weight=1-t;
                Stroke(at-span,y+9,at-span*.35f,y-2-t*8,4*weight,ink);
                Stroke(at+span*.25f,y-5-t*10,at+span,y+6,3*weight,cut);
            }
        }

        // Pieces use the destroyed object's print. Motion is sampled from age, never from draw count.
        void FlyingPrint(SliceGame.Fixture p,float x){
            var (l,t,r,b,rows,cols,spread,lift,spinRate,life)=p.Kind switch{
                MaterialPrint.Pillar=>(156,3,378,502,5,2,132f,180f,310f,.64f),
                MaterialPrint.Lamp=>(1078,3,1468,502,4,2,188f,265f,950f,.54f),
                MaterialPrint.Flag=>(1110,512,1506,1016,4,3,113f,122f,540f,.71f),
                MaterialPrint.Freight=>(590,147,945,477,3,3,205f,222f,830f,.59f),
                _=>(0,0,66,100,2,3,264f,298f,1080f,.53f)
            };
            float age=p.Age,scale=Unit((life-age)/.19f);
            if(scale<=0)return;
            bool drum=p.Kind==MaterialPrint.Drum,cloth=p.Kind==MaterialPrint.Flag;
            float width=Math.Min(p.Height*(r-l)/(b-t),p.Width*1.65f);
            uint seed=(uint)p.World;
            for(int i=0;i<rows*cols;i++){
                int row=i/cols,col=i%cols;
                float vx=p.Direction*spread*.52f+(col-(cols-1)*.5f)*spread*.64f+
                    (PrintRandom(ref seed)-.5f)*spread;
                float vy=-lift*(.72f+PrintRandom(ref seed)*.85f);
                float spin=(PrintRandom(ref seed)-.5f)*spinRate*2;
                float flutter=cloth?(float)Math.Sin(age*22+row*.9f+col*1.8f)*Unit(age*9):0;
                float dx=x+(col+.5f-cols*.5f)*width/cols+age*vx+flutter*7;
                float dy=PrintFall(p.Floor-(rows-1-row)*p.Height/rows,vy,p.Floor-3,age)+flutter*4;
                float h=scale*p.Height/rows*.84f,w=scale*width/cols*(.88f+flutter*.19f);
                int firstMark=marks.Count;
                if(drum){
                    Cutout(dx-w*.5f,dy-h,w,h,i%3==0?"62201A":i%3==1?"D5461D":"C3915D",
                        0,h*.12f,w,0,w*.70f,h,w*.09f,h*.75f);
                }else{
                    Art("landmarks",dx,dy,h,l+(r-l)*col/cols,t+(b-t)*row/rows,
                        l+(r-l)*(col+1)/cols,t+(b-t)*(row+1)/rows,width:w);
                }
                if(marks.Count>firstMark)marks[marks.Count-1].angle=spin*age+flutter*24;
            }
        }
    }
}
