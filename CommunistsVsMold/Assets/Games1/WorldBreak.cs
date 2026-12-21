using System;
using System.Collections.Generic;
using MaterialPrint = Kommunisty.Games1.SliceGame.MaterialPrint;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum MaterialPrint { Pillar, Lamp, Flag, Freight, Drum, Impact, Water, Poster }
        internal enum FreightDetail { None, WagonPanel, WagonWheels, MineTimber, MineChute }
        internal sealed class Fixture
        {
            internal float World, Width, Height, Floor=612;
            internal MaterialPrint Kind;
            internal FreightDetail Detail;
            internal float Age=-1, Delay, ExpiresAt=-1;
            internal float FireAge=-1, FireCamera;
            internal int Direction;
            internal bool Spent=>Age>=0;
        }

        internal readonly List<Fixture> Fixtures=new List<Fixture>(24);
        internal int Crashes {get; private set;}
        internal bool Wilhelm {get; private set;}
        bool screamDue;
        float screamDelay;
        internal const int LandmarkStep=1260, LandmarkOrigin=420;
        internal const float DistantFireLife=4f;

        internal const float StationPitLeft=3820f, StationPitRight=4100f, StationPitBottom=-72f;
        internal float PitLeft=>Id switch{
            "02.08"=>11400f,"03.07"=>9240f,"04.01"=>2360f,"04.02"=>StationPitLeft,
            "04.03"=>8410f,"06.01"=>3720f,"07.03"=>3420f,"09.03"=>origin+2180f,_=>-1f
        };
        internal float PitRight=>PitLeft+(Id=="04.02"?StationPitRight-StationPitLeft:210f);
        internal bool HasStationPit=>OnRoad&&!Arena&&origin<PitLeft&&goal>PitRight;
        internal bool StationPitOpen {get;private set;}
        internal float StationPitAge=>Time-stationPitBrokenAt;
        float stationPitBrokenAt;
        internal bool WithinStationPit(float x)=>x>=PitLeft&&x<=PitRight;
        internal float RoadSupport(float x)=>StationPitOpen&&HasStationPit&&WithinStationPit(x)?StationPitBottom:0f;

        bool TryStationPitExit(float from,float to,out float edge){
            edge=to<from?PitLeft:PitRight;
            return StationPitOpen&&HasStationPit&&WithinStationPit(from)&&
                (to<from?to<=edge:to>from&&to>=edge);
        }

        float KeepBelowRoad(float from,float to,float height,float rise,float curve=0f){
            if(!TryStationPitExit(from,to,out float edge))return to;
            // The coefficients describe the height over the normalized movement step.
            float t=(edge-from)/(to-from);
            return height+t*(rise+t*curve)<0f?edge:to;
        }

        void SmashStationSupports(float world,float y,float radius,int direction){
            if(!OnRoad||Arena)return;
            if(HasStationPit&&!StationPitOpen&&world+radius>=PitLeft&&world-radius<=PitRight&&Math.Abs(y-612f)<=radius){
                StationPitOpen=true;
                stationPitBrokenAt=Time;
            }
            foreach(var deck in ActiveCanopies){
                if(!deck.StationBreakable||!deck.Solid||world+radius<deck.Left||world-radius>deck.Right)continue;
                float top=612f-deck.Height;
                if(y+radius<top||y-radius>top+18f)continue;
                deck.StationBrokenAt=Time;
                deck.StationBreakDirection=direction<0?-1:1;
            }
        }

        void PrepareFixtures(){
            Fixtures.Clear();Ruins.Clear();Crashes=0;Wilhelm=screamDue=false;screamDelay=0;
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
            AddSkywayTiers();
            AddHighCrossings();
            // Clusters occupy gaps in the street. Rewards and route markers stay independent.
            int step=Chapter<=3?2240:Chapter==4?1960:1560;
            int freightIndex=0;
            for(float center=origin+(RivalActive?485:Chapter==4?1540:995);center<goal-215;center+=step){
                for(int n=0;n<4;n++){
                    float a=center+(n==0?0:n==1?136:n==2?-136:272);
                    if(a<origin+305||a>goal-180||!FreeSpot(a))continue;
                    Fixtures.Add(new Fixture{World=a,Kind=MaterialPrint.Drum,Height=100,Width=66});
                    float b=FreeSpot(a+132)?a+132:a-132;
                    if(b>origin+155&&b<goal-95&&FreeSpot(b)){
                        Fixtures.Add(new Fixture{World=b,Kind=MaterialPrint.Freight,Height=97,Width=102,
                            Detail=DetailForFreight(freightIndex++)});
                    }
                    break;
                }
            }

            // Fill street-level gaps after regular clusters have claimed their positions.
            float extraDrum=Id switch {"06.01"=>7040f,"08.03"=>6120f,_=>0f};
            if(extraDrum>0f&&!RivalActive&&extraDrum>=origin+305f&&extraDrum<=goal-215f&&FreeSpot(extraDrum))
                Fixtures.Add(new Fixture{World=extraDrum,Kind=MaterialPrint.Drum,Height=100,Width=66});
        }

        FreightDetail DetailForFreight(int index){
            if(index%2!=0)return FreightDetail.None;
            bool first=index%4==0;
            switch(Id){
                case "06.01": return first?FreightDetail.WagonPanel:FreightDetail.WagonWheels;
                case "10.05":
                case "11.06": return first?FreightDetail.MineTimber:FreightDetail.MineChute;
                case "10.08": return first?FreightDetail.MineChute:FreightDetail.MineTimber;
                default: return FreightDetail.None;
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
            if(p.Kind==MaterialPrint.Poster)return;
            if(p.Kind<=MaterialPrint.Drum){
                p.FireAge=0;
                p.FireCamera=CameraX;
                HitSkyline(p.World,p.Direction);
            }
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
            SmashStationSupports(world,y,radius,direction);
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
                if(p.Spent){
                    if(p.Age<.86f)p.Age+=dt;
                    if(p.FireAge>=0&&p.FireAge<DistantFireLife)p.FireAge+=dt;
                    continue;
                }
                if(p.Kind==MaterialPrint.Poster&&Time>=p.ExpiresAt){p.Age=.86f;continue;}
                if(p.Delay>0&&(p.Delay-=dt)<=0)Shatter(p,p.Direction);
            }
            if(Dashing||Sliding||Mushroom||Ram>0)
                SmashAt(next,588-Height,Ram>0?112:42,Facing,!Dashing);
        }
    }

    public sealed partial class SliceStage
    {
        const float BreakPrintLife=.78f, DrumPrintInterval=.08f, DrumPrintStep=19;

        // Architectural details are placed in the same 336×167 coordinates as their source panel.
        static readonly (int x,int y,int w,int h)[] PalaceWindows={
            (20,107,6,9),(28,104,6,10),(34,125,7,12),(45,99,6,10),(48,119,7,13),(65,118,7,13),
            (76,136,7,13),(87,114,7,13),(121,105,6,13),
            (137,101,7,9),(140,114,8,13),(151,96,7,10),(159,96,7,10),(163,111,8,13),
            (173,97,7,10),(174,113,8,12),(187,135,9,16),(195,134,9,18),
            (205,111,8,13),(214,111,8,13),(229,134,8,17),(251,110,8,16),
            (280,97,7,10),(280,116,8,14),(291,96,7,10),(291,116,8,14),
            (301,114,8,14),(308,134,9,17),(320,115,8,13)
        };
        static readonly (int x,int y,int w,int h)[] MurinoWindows={
            (14,21,6,9),(15,39,7,10),(17,56,8,9),(19,74,7,9),
            (25,9,7,10),(25,27,6,8),(25,44,7,9),(26,61,8,9),(28,79,8,9),
            (36,29,6,9),(36,48,7,9),(39,67,7,9),
            (65,20,6,10),(66,38,7,10),(68,53,6,10),(68,69,7,9),(69,86,7,9),
            (81,14,8,10),(82,36,8,10),(83,55,7,9),(86,72,8,8),(87,92,7,9),
            (286,24,7,10),(287,45,7,9),(289,63,8,10),(294,84,8,9),
            (303,25,7,11),(303,44,7,10),(304,64,7,9),(303,79,8,9),
            (319,30,7,10),(319,51,7,12),(318,68,7,10),(318,85,7,10)
        };

        void PanelFacadeDamage(StageMark panel,float px,float py,float site,float age,int direction,int seedKey){
            bool palace=panel.t==1;
            var windows=palace?PalaceWindows:MurinoWindows;
            uint seed=unchecked((uint)seedKey)^0x62A9D9EDu;
            float heat=Unit((2.3f-age)/.95f);
            float X(float x)=>panel.x+(panel.flip?336-x:x)*px;
            float Y(float y)=>panel.y+y*py;
            int first=-1;
            float distance=float.MaxValue;
            for(int i=0;i<windows.Length;i++){
                var a=windows[i];
                float d=Math.Abs(a.x-site)+Math.Abs(a.y-(palace?113:50))*.35f;
                if(d<distance){first=i;distance=d;}
            }
            var impact=windows[first];
            float cx=X(impact.x), foot=Y(palace?152:132);
            string wall=palace?"BBB59A":"9D5E46", chip=palace?"DED0A5":"BF8761";
            for(int i=0;i<windows.Length;i++){
                var a=windows[i];
                float dx=Math.Abs(a.x-impact.x),dy=Math.Abs(a.y-impact.y);
                if(dx>(palace?12:9)||dy>(palace?19:22))continue;
                float w=a.w*px,h=a.h*py, x=X(a.x)-w*.5f,y=Y(a.y);
                float settle=Unit(age*6);
                if(i!=first&&settle<.75f)continue;
                Cutout(x-3,y-9,w+6,h+12,"50362DC2",
                    0,10,w*.62f,0,w+6,10,w+4,h+10,1,h+12);
                Cutout(x,y,w,h,"18181F",0,h*.22f,w*.25f,0,w,h*.12f,w*.83f,h,0,h*.94f);
                Stroke(x,y+h,x+w*.73f,y+h-2,3,wall);
                Stroke(x+w*.96f,y+2,x+w*.8f,y+h,3,chip);
                Stroke(x+w*.27f,y+h*.32f,x+w*.5f,y+h*.57f,2,"A9C9C6");
                if(palace)Stroke(x+w+5,y-5,x+w+3,y+h*.61f,3,wall);
                else Stroke(x+2,y-2,x-w*.57f,y-9,2,"69463A");
                if(heat>0){
                    float flare=(.7f+.25f*(float)Math.Sin(age*18+i))*heat;
                    Stroke(x+w*.18f,y+h*.92f,x+w*.46f,y+h*(1-flare),4,"CE8654");
                }
            }
            for(int i=0;i<5;i++){
                float x=cx+(PrintRandom(ref seed)-.5f)*px*21;
                float w=4+PrintRandom(ref seed)*px*2;
                float y=foot-PrintRandom(ref seed)*9;
                Cutout(x,y,w+4,10,i%2==0?wall:chip,0,9,w*.31f,1,w*.74f,0,w+4,9);
            }
            if(heat>0){
                float at=Y(impact.y);
                DrawFacadeSmoke(cx,at-24,px*19,py*17,age,direction,seed);
                float burst=Unit(1-age/.65f);
                if(burst>0)for(int j=0;j<7;j++){
                    float v=(PrintRandom(ref seed)-.44f+direction*.10f)*128;
                    float x=cx+(1-burst)*v;
                    float y=at+age*(age*115-78-j*4);
                    float w=(j%3==0?9:5)*burst;
                    Stroke(x,y,x+w,y+(j%2==0?3:-3),w,j%3==0?chip:"B0BEB2AA");
                }
            }
        }

        internal void RuinFacade(SliceGame g, float center, float roof, float width, float height,
            float age, int dir, int seedKey, string art, int l, int t, int r, int b, bool flip){
            if(!(age>=0&&width>0&&height>0))return;

            float left=center-width*.5f;
            float ink=Math.Min(width,height);
            float heat=Unit((3.7f-age)/1.25f);
            int direction=dir<0?-1:1;
            uint seed=unchecked((uint)seedKey)^0x62A9D9EDu;

            // The panorama still supplies the standing walls around the collapsed bays.
            Cutout(left,roof,width,height,"492C2C",width*.16f,height*.34f,width*.24f,height*.24f,
                width*.28f,height*.12f,width*.44f,height*.21f,width*.52f,height*.10f,
                width*.62f,height*.24f,width*.76f,height*.17f,width*.79f,height*.33f,
                width*.88f,height*.44f,width*.80f,height*.56f,width*.85f,height*.74f,
                width*.71f,height*.88f,width*.28f,height*.93f,width*.17f,height*.76f,
                width*.23f,height*.62f,width*.12f,height*.51f);
            Cutout(left,roof,width,height,"241C27",width*.22f,height*.37f,width*.30f,height*.27f,
                width*.32f,height*.18f,width*.45f,height*.28f,width*.53f,height*.17f,
                width*.61f,height*.31f,width*.73f,height*.23f,width*.74f,height*.38f,
                width*.82f,height*.46f,width*.75f,height*.56f,width*.79f,height*.73f,
                width*.67f,height*.83f,width*.32f,height*.88f,width*.23f,height*.75f,
                width*.29f,height*.62f,width*.18f,height*.50f);
            Stroke(left+width*.28f,roof+height*.14f,left+width*.19f,roof+height*.07f,ink*.013f,"63352C");
            Stroke(left+width*.80f,roof+height*.55f,left+width*.91f,roof+height*.66f,ink*.014f,"63352C");
            for(int i=0;i<7;i++){
                float x=left+width*(.23f+i*.088f);
                float y=roof+height*(.26f+PrintRandom(ref seed)*.045f);
                Stroke(x,y,x+width*.039f,y-height*.053f,ink*.009f,i%2==0?"BD7951":"815044");
            }

            for(int i=0;i<3;i++){
                float x=left+width*(.29f+i*.15f);
                float y=roof+height*(i==1?.44f:.52f);
                float w=width*.12f,h=height*.19f;
                Cutout(x,y,w,h,"110F18",0,h*.22f,w*.31f,0,w,h*.15f,w*.87f,h,w*.14f,h*.88f);
                if(heat>0){
                    float hot=h*.83f*heat;
                    Cutout(x+w*.12f,y+h-hot,w*.74f,hot,"AE462D",0,hot*.23f,w*.24f,0,
                        w*.74f,hot*.16f,w*.64f,hot,w*.10f,hot*.87f);
                    Stroke(x+w*.20f,y+h-hot*.25f,x+w*.68f,y+h-hot*.46f,ink*.012f*heat,"F9B459");
                }
            }
            for(int i=0;i<3;i++){
                float x=left+width*(.13f+i*.21f);
                float h=height*(.16f+PrintRandom(ref seed)*.11f);
                float w=width*.30f,y=roof+height*.97f-h;
                Cutout(x,y,w,h,i%2==0?"684035":"86513A",0,h,w*.16f,h*.49f,w*.37f,h*.53f,
                    w*.54f,0,w*.71f,h*.37f,w*.84f,h*.29f,w,h*.90f);
                Stroke(x+w*.19f,y+h*.76f,x+w*.55f,y+h*.23f,ink*.012f,"C98A58");
            }

            // 20 ruin marks, plus up to 6 for hot openings and 24 for the blast.
            if(heat<=0)return;
            DrawFacadeSmoke(center,roof,width,height,age,direction,seed);
            for(int i=0;i<2;i++){
                float x=center+width*(i==0?-.065f:.12f);
                float foot=roof+height*(i==0?.66f:.74f);
                float sway=(float)Math.Sin(age*13+i*2.7f);
                float h=height*(.20f+sway*.045f)*heat,w=width*.13f*heat;
                Cutout(x-w*.5f,foot-h,w,h,"B8432D",0,h,w*.10f,h*.54f,w*(.48f+sway*.18f),0,
                    w*.67f,h*.52f,w*.90f,h*.36f,w,h*.83f,w*.83f,h);
                Cutout(x-w*.24f,foot-h*.66f,w*.53f,h*.66f,"FFC468",0,h*.66f,
                    w*(.22f+sway*.13f),0,w*.53f,h*.61f,w*.37f,h*.66f);
            }

            float flash=Unit(1-age/.19f);
            if(flash>0){
                float w=width*(.42f+.18f*(1-flash))*flash;
                float h=height*(.45f+.16f*(1-flash))*flash;
                float x=center-w*.5f,y=roof+height*.43f-h*.5f;
                Cutout(x,y,w,h,"ED7431",0,h*.53f,w*.32f,h*.36f,w*.22f,0,w*.53f,h*.28f,
                    w*.84f,h*.06f,w*.73f,h*.41f,w,h*.51f,w*.69f,h*.64f,w*.78f,h,
                    w*.48f,h*.75f,w*.17f,h*.94f,w*.29f,h*.63f);
                Cutout(x+w*.23f,y+h*.22f,w*.55f,h*.57f,"FFE6A5",0,h*.29f,w*.18f,h*.19f,
                    w*.28f,0,w*.35f,h*.18f,w*.55f,h*.24f,w*.36f,h*.37f,w*.28f,h*.57f,w*.19f,h*.38f);
            }
            if(age<.64f){
                float flight=age/.64f;
                for(int i=0;i<4;i++){
                    float vx=width*((i-1.5f)*.16f+direction*.10f);
                    float x=center+vx*(.21f+flight*.80f);
                    float y=roof+height*(.43f+flight*(flight*.36f-.58f)-i*.035f);
                    Stroke(x-vx*.15f,y+height*.044f,x,y,ink*.015f*(1-flight),"F7B458");
                }
            }
            DrawFacadeFragments(center,roof,width,height,age,direction,seed,art,l,t,r,b,flip);
        }

        void DrawFacadeSmoke(float center,float roof,float width,float height,float age,int direction,uint seed){
            float fade=Unit((3.7f-age)/.9f);
            for(int i=3;i>=0;i--){
                float t=age-.06f-i*.24f;
                float offset=(PrintRandom(ref seed)-.5f)*.16f;
                if(t<=0)continue;
                float rise=Unit(t/3);
                float size=Unit(t*3)*fade;
                float w=width*(.19f+rise*.17f)*size,h=height*(.10f+rise*.08f)*size;
                float x=center+width*(offset+direction*rise*.21f)-w*.5f;
                float y=roof+height*(.46f-rise*.33f+i*.022f)-h*.5f;
                Cutout(x,y,w,h,i%2==0?"6C566CC8":"947076B8",0,h*.68f,w*.14f,h*.30f,
                    w*.35f,h*.36f,w*.51f,0,w*.79f,h*.18f,w,h*.59f,w*.83f,h,w*.19f,h*.88f);
                Stroke(x+w*.18f,y+h*.72f,x+w*.78f,y+h*.37f,Math.Min(w,h)*.07f,"C39B8A");
            }
        }

        void DrawFacadeFragments(float center,float roof,float width,float height,float age,int direction,
            uint seed,string art,int l,int t,int r,int b,bool flip){
            if(age>=.92f||string.IsNullOrEmpty(art)||l<0||t<0||r<=l||b<=t)return;
            float flight=age/.92f;
            float size=Unit((1-flight)/.29f);
            float w=Math.Min(width*.19f,height*.36f)*size;
            float h=Math.Min(height*.19f,width*.30f)*size;
            float left=center-width*.5f;
            float margin=w*.5f+h;
            for(int i=0;i<6;i++){
                int row=i/3,col=i%3,sourceCol=flip?2-col:col;
                int sl=l+(int)((r-l)*(.215f+sourceCol*.19f));
                int sr=l+(int)((r-l)*(.215f+(sourceCol+1)*.19f));
                int st=t+(int)((b-t)*(.20f+row*.19f));
                int sb=t+(int)((b-t)*(.20f+(row+1)*.19f));
                float vx=direction*.29f+(col-1)*.39f+(PrintRandom(ref seed)-.5f)*.20f;
                float lift=.71f+PrintRandom(ref seed)*.31f;
                float spin=(PrintRandom(ref seed)-.5f)*370;
                if(sr<=sl||sb<=st)continue;
                float x=center+width*((col-1)*.19f+vx*flight);
                float foot=roof+height*(.39f+row*.19f+flight*(1.22f*flight-lift));
                // Allow for rotation while keeping the pieces inside the facade's screen bounds.
                x=Math.Max(left+margin,Math.Min(left+width-margin,x));
                foot=Math.Max(roof+margin,Math.Min(roof+height-margin,foot));
                int firstMark=marks.Count;
                Art(art,x,foot,h,sl,st,sr,sb,flip,w);
                if(marks.Count>firstMark)marks[marks.Count-1].angle=direction*8+(col-1)*15+spin*flight;
            }
        }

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
                if(p.Kind==MaterialPrint.Poster){
                    float left=x-p.Width*.5f, top=p.Floor-p.Height;
                    Box(left,top,p.Width,p.Height,Black);
                    Box(left+5,top+5,p.Width-10,p.Height-10,"E4C797");
                    Box(left+12,top+12,p.Width-24,50,Red,"ЛЕНИН — ВРАГ?",23,Cream);
                    Box(left+14,top+72,p.Width-28,8,Black);
                    Box(left+14,top+94,p.Width-48,6,"6A442E");
                    Box(left+14,top+113,p.Width-34,6,"6A442E");
                    continue;
                }
                if(p.Kind!=SliceGame.MaterialPrint.Freight&&p.Kind!=SliceGame.MaterialPrint.Drum)continue;
                ContactShadow(x,p.Width);
                if(p.Kind==SliceGame.MaterialPrint.Freight){
                    if(p.Detail!=SliceGame.FreightDetail.None){
                        DrawFreightDetail(p,x);
                        continue;
                    }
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

        void DrawFreightDetail(SliceGame.Fixture p,float x){
            float y=p.Floor-p.Height;
            switch(p.Detail){
                case SliceGame.FreightDetail.WagonPanel:
                    Cutout(x-51,y,102,97,Black,0,9,83,0,102,13,99,94,5,97);
                    Cutout(x-46,y+5,91,78,"346166",0,9,78,0,91,10,89,75,3,78);
                    for(int i=0;i<5;i++){
                        float seam=x-39+i*18;
                        Stroke(seam,y+20,seam+3,y+77,3,"1C383A");
                        Stroke(seam+4,y+22,seam+6,y+58,1.5f,"9CB6A0");
                    }
                    Stroke(x-41,y+72,x+38,y+24,8,"B8915E");
                    Box(x-45,y+84,91,7,"7F4933");
                    break;
                case SliceGame.FreightDetail.WagonWheels:
                    Box(x-47,y+4,94,27,Black);
                    Box(x-43,y+8,86,14,"7D5040");
                    Stroke(x-41,y+11,x+40,y+11,2,"D6A973");
                    Stroke(x-34,y+65,x+34,y+65,10,Black);
                    for(int i=-1;i<=1;i+=2){
                        float wheel=x+i*26;
                        Cutout(wheel-24,y+31,48,66,Black,13,0,35,0,48,16,48,50,35,66,13,66,0,50,0,16);
                        Cutout(wheel-19,y+36,38,56,"A75A3A",10,0,28,0,38,13,38,42,28,56,10,56,0,42,0,13);
                        Stroke(wheel-13,y+50,wheel+13,y+78,6,"443439");
                        Stroke(wheel+13,y+50,wheel-13,y+78,6,"443439");
                        Box(wheel-5,y+59,10,10,"DFAB70");
                    }
                    break;
                case SliceGame.FreightDetail.MineTimber:
                    Stroke(x-43,y+92,x-32,y+12,15,Black);
                    Stroke(x+43,y+92,x+31,y+12,15,Black);
                    Stroke(x-43,y+92,x-32,y+12,8,"9A602F");
                    Stroke(x+43,y+92,x+31,y+12,8,"C0894A");
                    Stroke(x-33,y+82,x+29,y+21,13,Black);
                    Stroke(x-33,y+82,x+29,y+21,7,"A56C39");
                    Cutout(x-48,y,96,23,Black,0,4,91,0,96,15,3,23);
                    Stroke(x-43,y+10,x+43,y+6,5,"DCAC6A");
                    Stroke(x-38,y+75,x-32,y+40,2,"E9AE63");
                    Stroke(x+33,y+43,x+38,y+75,2,"704326");
                    break;
                case SliceGame.FreightDetail.MineChute:
                    Stroke(x-33,y+37,x-36,y+94,13,Black);
                    Stroke(x+26,y+63,x+31,y+94,13,Black);
                    Stroke(x-32,y+45,x-36,y+93,5,"99603B");
                    Stroke(x+27,y+66,x+31,y+93,5,"99603B");
                    Cutout(x-51,y,102,81,Black,0,0,36,3,53,33,102,54,93,81,6,46);
                    Cutout(x-46,y+5,92,70,"4D5269",0,0,28,2,43,32,92,53,86,70,6,37);
                    Stroke(x-39,y+15,x+43,y+56,5,"B88154");
                    for(int i=0;i<5;i++){
                        float notch=x-35+i*16, row=y+23+i*8;
                        Stroke(notch,row,notch-5,row+13,2,"A1A7A7");
                    }
                    break;
            }
        }

        void DistantFires(SliceGame g){
            if(!g.OnRoad||holding)return;
            int visible=0;
            foreach(var p in g.Fixtures){
                float age=p.FireAge;
                if(age<0||age>=SliceGame.DistantFireLife)continue;
                uint seed=(uint)p.World^0x7F4A7C15u;
                float x=p.World-p.FireCamera-(g.CameraX-p.FireCamera)*.52f;
                x+=(PrintRandom(ref seed)-.5f)*64;
                float drift=p.Direction*SmokeDrift(age);
                if(Math.Max(x,x+drift)< -80||Math.Min(x,x+drift)>1360)continue;
                float y=407+PrintRandom(ref seed)*43;
                DrawDistantFire(x,y,age,p.Direction,seed);
                if(++visible==3)break;
            }
        }

        static float SmokeDrift(float age)=>age*(13+4*age);

        void DrawDistantFire(float x,float y,float age,int direction,uint seed){
            // Rising smoke is printed first so the flames and the initial flash stay legible.
            float fade=Unit((SliceGame.DistantFireLife-age)/.85f);
            for(int i=4;i>=0;i--){
                float delay=.06f+i*.29f;
                float offset=(PrintRandom(ref seed)-.5f)*22;
                float t=age-delay;
                if(t<=0)continue;
                float w=(26+25*t)*Unit(t*4)*fade;
                float h=w*.49f;
                float px=x+offset+direction*SmokeDrift(t), py=y-29-39*t-i*5;
                Cutout(px-w*.5f,py-h,w,h,i%2==0?"675561":"80656B",
                    0,h*.72f,w*.15f,h*.28f,w*.43f,h*.37f,w*.61f,0,w*.85f,h*.19f,w,h*.66f,w*.74f,h,w*.17f,h*.91f);
                Stroke(px-w*.32f,py-h*.27f,px+w*.22f,py-h*.49f,2*fade,"B19083");
                Stroke(px-w*.21f,py-h*.13f,px+w*.29f,py-h*.30f,1.5f*fade,"B19083");
            }
            float flame=Unit((3.45f-age)/.9f);
            if(flame<=0)return;
            float flash=Unit(1-age/.33f);
            if(flash>0){
                float radius=34+45*(1-flash);
                Stroke(x-radius,y-27,x-radius*.66f,y-35,3*flash,"E6A656");
                Stroke(x+radius*.66f,y-35,x+radius,y-27,3*flash,"E6A656");
            }
            for(int i=-1;i<=1;i++){
                float sway=(float)Math.Sin(age*14+i*2.2f);
                float cx=x+i*20*flame;
                float h=(43-10*Math.Abs(i)+sway*10+flash*50)*flame;
                float w=(23+flash*18)*flame;
                float tip=w*(.54f+sway*.20f);
                Cutout(cx-w*.5f,y-h,w,h,"8F372F",0,h,w*.11f,h*.54f,tip,0,
                    w*.72f,h*.47f,w*.93f,h*.34f,w,h*.82f,w*.87f,h);
                Cutout(cx-w*.28f,y-h*.78f,w*.66f,h*.78f,"E97B35",0,h*.78f,w*.09f,h*.49f,
                    tip*.68f,0,w*.43f,h*.52f,w*.58f,h*.36f,w*.66f,h*.78f);
                Stroke(cx-w*.12f,y-4*flame,cx+sway*w*.19f,y-h*.40f,3*flame,"F8C774");
            }
            for(int i=0;i<9;i++){
                float phase=PrintRandom(ref seed)*.72f;
                float vx=(PrintRandom(ref seed)-.5f)*103;
                float vy=54+PrintRandom(ref seed)*67;
                float t=age-phase;
                if(t<0)continue;
                t%=.72f;
                if(t>=.60f)continue;
                float strength=Unit((.60f-t)*5)*flame;
                float px=x+t*vx, py=y-22-t*(vy-31*t);
                Stroke(px-vx*.07f,py+vy*.07f,px,py,(i%3==0?3:2)*strength,
                    i%3==0?"FFE19A":"ECA648");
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
                }else if(p.Detail!=SliceGame.FreightDetail.None){
                    string splinter=p.Detail==SliceGame.FreightDetail.MineTimber?"A56C39":
                        p.Detail==SliceGame.FreightDetail.WagonPanel?"346166":
                        p.Detail==SliceGame.FreightDetail.WagonWheels?"A75A3A":"4D5269";
                    Cutout(dx-w*.5f,dy-h,w,h,i%3==0?"332A2C":i%3==1?splinter:"BF8956",
                        0,h*.18f,w*.87f,0,w,h*.69f,w*.27f,h);
                }else{
                    Art("landmarks",dx,dy,h,l+(r-l)*col/cols,t+(b-t)*row/rows,
                        l+(r-l)*(col+1)/cols,t+(b-t)*(row+1)/rows,width:w);
                }
                if(marks.Count>firstMark)marks[marks.Count-1].angle=spin*age+flutter*24;
            }
        }
    }
}
