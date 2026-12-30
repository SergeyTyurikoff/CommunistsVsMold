using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        bool musicianPassed;
        float musicianLineLeft;

        internal (float World, int Cell, string Line)? RoadMusician
            => !OnRoad || Arena || RivalActive || Exhibition || InVault ? null : Id switch
            {
                "02.03" => (5420f,0,"Вечно сонный человек!"),
                "06.01" => (6600f,1,"Уже назад не повернуть."),
                "10.01" => (1270f,2,"Нужно кушать груш."),
                _ => null
            };

        internal bool MusicianSpeaking => musicianLineLeft>0 && !Lost && !Talking &&
            !PanelOpen && !CombatTelegraph;

        void StepRoadMusician(float next,float dt)
        {
            musicianLineLeft=Math.Max(0,musicianLineLeft-dt);
            if(musicianPassed||Lost||Talking||CombatTelegraph||RoadMusician is not { } musician||
                Math.Abs(next-musician.World)>235f)return;
            musicianPassed=true;
            musicianLineLeft=3.15f;
        }

        // Events live in panorama coordinates. Only the camera moves when the player backtracks.
        internal readonly System.Collections.Generic.List<(float x,float time,int dir)> Ruins=new();
        internal float SkylineOffset=>Chapter<=4?CameraX*.675f+TrainOffset:
            Chapter<=8?Math.Min(1,CameraX/(Length-360))*330:
            Chapter==10&&string.CompareOrdinal(Id,"10.05")<0?WorldX*.35f:Math.Min(1,WorldX/Length)*404;
        internal void HitSkyline(float world,int dir){
            if(!OnRoad||Training||ShawarmaFight||Chapter<2||Chapter==5||Chapter==6||Chapter>10)return;
            float x=world-CameraX+SkylineOffset;
            foreach(var hit in Ruins)if(Math.Abs(hit.x-x)<155)return;
            if(Ruins.Count>=48){
                int farthest=0;
                for(int i=1;i<Ruins.Count;i++)
                    if(Math.Abs(Ruins[i].x-x)>Math.Abs(Ruins[farthest].x-x))farthest=i;
                Ruins.RemoveAt(farthest);
            }
            Ruins.Add((x,Time,dir));
        }
    }

    public sealed partial class SliceStage
    {
        private const float RoadFloor = 612f;
        private const int LandmarkSpacing = SliceGame.LandmarkStep;
        private const int LandmarkPhase = SliceGame.LandmarkOrigin;

        // Selected windows on the original prints, in reference coordinates (336 px wide).
        // Multi-panel panoramas use the vertical offset of the exact source crop.
        static readonly (string art,int panel,int l,int t,int r,int b)[] Bays={
            ("square",0,18,53,63,125),("square",0,146,101,224,129),("square",0,272,88,316,128),
            ("gates",0,89,69,154,136),("gates",0,177,49,221,134),("gates",0,230,60,293,136),
            ("future",0,50,68,101,105),("future",0,98,29,133,91),("future",0,174,41,227,96),("future",0,270,77,315,111),
            ("station",0,29,91,99,137),("station",0,123,62,200,138),("station",0,249,75,293,136),
            ("freight",0,22,68,89,118),("freight",0,145,67,218,122),("freight",0,221,44,260,87),
            ("vosstanie",0,38,86,117,141),("vosstanie",0,191,99,248,142),("vosstanie",0,256,89,323,142),
            ("holland",0,8,57,79,128),("holland",0,112,26,214,65),("holland",0,246,56,320,123),
            ("north",1,16,85,81,151),("north",1,145,78,211,154),("north",1,234,86,313,152),
            ("north",514,9,47,83,147),("north",514,116,29,216,73),("north",514,251,54,324,148),
            ("north",1026,5,9,67,124),("north",1026,78,13,141,100),("north",1026,273,17,331,132)
        };
        bool Skyline(SliceGame g){
            if(!g.OnRoad||holding)return false;
            bool mapped=false;
            int count=marks.Count;
            for(int i=0;i<count;i++){
                var m=marks[i];
                if(m.art==null||m.w<1280||m.h<640)continue;
                int tile=(int)Math.Round((m.x+g.SkylineOffset)/1280);
                float origin=m.x+g.SkylineOffset;
                float px=m.w/336;
                float py=m.h/(m.art=="north"?167f:189f);
                int damaged=0;
                foreach(var hit in g.Ruins){
                    float spot=(hit.x-origin)/px;
                    if(spot<0||spot>=336)continue;
                    if(m.flip)spot=336-spot;
                    int picked=-1;float best=130;
                    for(int j=0;j<Bays.Length;j++){
                        var a=Bays[j];
                        if(m.art!=a.art||m.t!=a.panel)continue;
                        float dx=Math.Abs((a.l+a.r)*.5f-spot);
                        if(dx<best){picked=j;best=dx;}
                    }
                    if(picked<0||(damaged&(1<<picked))!=0)continue;
                    damaged|=1<<picked;
                    var bay=Bays[picked];
                    float cx=(bay.l+bay.r)*.5f;
                    float left=m.x+(m.flip?336-cx:cx)*px;
                    if(left< -290||left>1570)continue;
                    bool panel=m.art=="north";
                    float sx=(panel?m.r-m.l:1672)/336f, sy=(panel?m.b-m.t:941)/(panel?167f:189f);
                    if(panel&&(m.t==1||m.t==1026)){
                        PanelFacadeDamage(m,px,py,cx,g.Time-hit.time,hit.dir,tile*731+picked);
                    }else{
                        RuinFacade(g,left,m.y+bay.t*py,(bay.r-bay.l)*px,(bay.b-bay.t)*py,g.Time-hit.time,hit.dir,
                            tile*731+picked,m.art,m.l+(int)(bay.l*sx),m.t+(int)(bay.t*sy),
                            m.l+(int)(bay.r*sx),m.t+(int)(bay.b*sy),m.flip);
                    }
                    mapped=true;
                }
                // A background cameo, behind the sill. The head and cap have no collider or prompt.
                if(m.art=="station"||m.art=="north"&&m.t==1026||m.art=="vosstanie"){
                    float u=m.art=="station"?72:m.art=="north"?121:88;
                    float cx=m.x+(m.flip?336-u:u)*px;
                    if(cx<26||cx>1254)continue;
                    float sill=m.y+py*(m.art=="station"?120:m.art=="north"?88:126);
                    float peek=Unit(.7f+.55f*(float)Math.Cos(g.Time*1.83+tile));
                    int high=(int)(177+390*peek);
                    // A recessed opening gives the cameo a real wall to peek through.
                    if(m.art=="vosstanie")sill-=17;
                    Box(cx-29,sill-57,58,57,"7F573C");
                    Box(cx-26,sill-54,52,54,"392D29");
                    Box(cx-31,sill-59,62,4,"F5DAAC");
                    Box(cx-30,sill-56,3,56,"CFA279");
                    Box(cx+27,sill-56,3,56,"CFA279");
                    Art("ibrahim",cx,sill,high*.081f,395,76,967,76+high,cx>640,46);
                    marks[marks.Count-1].artTint="DBBB99";
                    Box(cx-33,sill,66,5,"503727");Box(cx-33,sill,66,2,"D7AD71");
                }
            }
            return mapped;
        }

        private void Panorama(SliceGame g)
        {
            float offset = g.SkylineOffset;
            float overlap = g.Chapter == 1 ? 96f : 160f;
            float halfOverlap = overlap / 2f;
            int first = Math.Max(0, (int)Math.Floor((offset - halfOverlap) / Tile));
            string[] row = scenery[g.Chapter - 1];
            for (int i = first; ; i++)
            {
                float left = i * Tile - offset - halfOverlap;
                if (left >= Tile) break;

                // Every vista has the same scale. Only the incoming edge fades.
                Art(row[Math.Min(i, row.Length - 1)], left + (Tile + overlap) / 2f,
                    720, 720, flip: (i & 1) != 0 && g.Chapter != 4, width: Tile + overlap);
                marks[marks.Count - 1].blendLeft = i == 0 ? 0f : overlap;
            }

            Atmosphere(g);
            if(g.Chapter==4)Box(0,0,1280,720,g.Id=="04.01"&&g.OnRoad?"26363680":"20303959");
            BeginField(g);
            if (g.OnRoad) DrawRoadCharacters(g);
            if (!g.OnRoad && (g.WorldX <= 225 || g.Chapter == 4)) return;

            // These props use world coordinates, independently of the vistas.
            int start = Math.Max(1, (int)Math.Ceiling((g.CameraX - LandmarkPhase - 200) / LandmarkSpacing));
            for (int i = start; g.Chapter!=4; i++)
            {
                float x = i * LandmarkSpacing + LandmarkPhase - g.CameraX;
                if (x >= Tile + 200) break;
                if(g.Chapter==1&&i==2)continue; // Clear sightline to the falling gun.
                if (g.OnRoad && g.LandmarkGone(i*LandmarkSpacing+LandmarkPhase)) continue;

                if (g.Chapter == 1 && i % 3 != 0)
                    RoadLandmark(x, 355, 156, 3, 378, 502, 7, 41);
                else if (i % 3 == 0)
                    Banner(x,g.Time);
                else
                    RoadLandmark(x, 310, 1078, 3, 1468, 502, 11, 27);
            }

            foreach (var canopy in g.ActiveCanopies)
                if (canopy.Right - g.CameraX > -8 && canopy.Left - g.CameraX < Tile + 8)
                    DrawCanopy(g, canopy);
        }


        private void DrawRoadCharacters(SliceGame g)
        {
            DrawRoadPropaganda(g);
            if(g.RoadMusician is { } musician)
                DrawRoadMusician(g,musician.World,musician.Cell);
            switch (g.Id)
            {
                case "02.03": DrawCloudpants(g,6700f); break;
                case "02.08": DrawCloudpants(g,12200f); break;
                case "03.07": DrawCloudpants(g,9250f); break;
                case "10.05": DrawCloudpants(g,6230f); break;
            }
            if(g.HasStationPit)DrawStationPit(g);
        }

        // The increasingly hostile prints are scenery. The spoken comment in the
        // train and the final conversation carry the explicit philosophical payoff.
        private void DrawRoadPropaganda(SliceGame g)
        {
            var (position,first,second)=g.Id switch{
                "02.08"=>(11460f,"ЛЕНИН","ГЕРОЙ?") ,
                "03.04"=>(g.Goal-700f,"КТО ОПЛАТИЛ","РЕВОЛЮЦИЮ?") ,
                "04.03"=>(g.Goal-1100f,"ЛЕНИН","НА ДЕНЬГИ ВРАГОВ") ,
                "06.01"=>(7200f,"ЛЕНИН","ВРАГ НАРОДА") ,
                "07.03"=>(4320f,"ЛЕНИН","ПРЕДАТЕЛЬ") ,
                "10.02"=>(g.Goal-1250f,"ГДЕ НАСТОЯЩИЙ","ЛЕНИН?") ,
                _=>(0f,null,null)
            };
            if(first!=null)RoadPropagandaPoster(g,position,first,second);
            var (later,a,b)=g.Id switch{
                "06.01"=>(11900f,"НА ЧЬИ","ДЕНЬГИ?") ,
                "07.03"=>(9680f,"ЛЕНИН","ВРАГ НАРОДА") ,
                "08.03"=>(11130f,"ЛЕНИН","ЧУЖОЙ ГЕРОЙ?") ,
                "09.03"=>(g.Goal-1080f,"ПРАВДА?","ИЛИ ПОРТРЕТ?") ,
                _=>(0f,null,null)
            };
            if(a!=null)RoadPropagandaPoster(g,later,a,b);
        }

        private void RoadPropagandaPoster(SliceGame g,float position,string first,string second){
            float x=position-g.CameraX;
            if(x<-92||x>1372)return;
            const float top=342,w=174,h=91;
            Box(x-w*.5f-3,top-3,w+6,h+6,"392B238A");
            bool rewriting=g.Chapter>=6&&g.Infection>=.52f&&(g.Flicker||g.DoseLineLeft>0||g.Infection>=.82f);
            if(rewriting){
                (first,second)=g.Chapter switch{
                    6=>("ЛЕНИН","ХОЗЯИН"),
                    7=>("СВОБОДА","ПО ПРИКАЗУ"),
                    8=>("КАЖДЫЙ","ЗА СЕБЯ"),
                    9=>("ТОВАРИЩ","ИЛИ ТОВАР?"),
                    _=>("РАБОЧИЕ","МОИ")
                };
            }
            Box(x-w*.5f,top,w,h,"C8AE86");
            Box(x-w*.5f+3,top+3,w-6,h-6,rewriting?"B3C37A":"E2C99F");
            Box(x-w*.5f+5,top+5,w-10,3,"773B2C");
            int face=rewriting?887:0;
            Art("hudfaces",x-55,top+76,61,face+3,3,face+884,884);
            Box(x-20,top+14,102,25,null,first,first.Length>10?11:15,"593323");
            Box(x-20,top+43,102,29,null,second,second.Length>11?11:16,"8C3628");
            Stroke(x-w*.5f+10,top+h-9,x+w*.5f-15,top+h-6,1,"8A684B");
        }

        private void DrawCloudpants(SliceGame g, float worldX)
        {
            const float width = 148f;
            float x = worldX - g.CameraX + 12f * (float)Math.Sin(g.Time * .7f);
            if (x + width / 2f <= 0f || x - width / 2f >= Tile) return;

            float foot = 455f + 5f * (float)Math.Cos(g.Time * .9f);
            Art("cloudpants", x, foot, 154f, width: width);
        }

        void MusicianCaption(SliceGame g,StageMark health)
        {
            if(!g.MusicianSpeaking||speech!=null||g.RoadMusician is not { } musician)return;
            float center=musician.World-g.CameraX;
            if(center< -160f||center>1440f)return;
            const float width=310f;
            float left=Math.Max(18f,Math.Min(1280f-18f-width,center-width/2));
            float top=Math.Max(208f,Math.Min(502f,420f+g.CameraLift));
            if(health!=null&&left<health.x+health.w&&left+width>health.x&&
                top<health.y+health.h&&top+54f>health.y)top-=63f;
            Box(left,top,width,54,"392B23");
            Box(left+4,top+3,width-8,20,Black,"ИСКРИЯ",13,Gold);
            Box(left+8,top+24,width-16,26,null,musician.Line,17,Cream);
        }

        private void DrawRoadMusician(SliceGame g, float worldX, int cell)
        {
            const int cellWidth = 512, cellHeight = 1024;
            const float height = 138f;
            const float width = height * cellWidth / cellHeight;
            float x = worldX - g.CameraX;
            if (x + width / 2f <= 0f || x - width / 2f >= Tile) return;

            int left = cell * cellWidth;
            if(g.Arena||g.RivalActive)return;
            ContactShadow(x,width*.85f);
            Art("iskriapeople", x, RoadFloor, height, left, 0, left + cellWidth, cellHeight);
        }

        private void RoadLandmark(float x, float height, int left, int top, int right, int bottom,
            int transparentBottom, float shadowWidth)
        {
            ContactShadow(x, shadowWidth);
            float foot = RoadFloor + height * transparentBottom / (bottom - top);
            Art("landmarks", x, foot, height, left, top, right, bottom);
        }

        private void ContactShadow(float x, float width, float floor=RoadFloor)
        {
            Box(x - width / 2, floor - 2, width, 5, "211D192D");
            Box(x - width * .35f, floor - 1, width * .7f, 3, "211D1959");
        }

        private void DrawStationPit(SliceGame g)
        {
            float left=g.PitLeft-g.CameraX, right=g.PitRight-g.CameraX;
            if((right<0||left>Tile)&&!g.HasCellars)return;
            if(g.StationPitOpen&&g.PitSteps.Length>0){
                DrawPitInterior(g,left,right);
                return;
            }
            float depth=-g.PitBottom;
            if(g.StationPitOpen){
                Box(left,RoadFloor,right-left,depth,"262A2A");
                Box(left,RoadFloor,8,depth,"5F4F40");
                Box(right-8,RoadFloor,8,depth,"4A4036");
                Box(left,RoadFloor+depth,right-left,18,"3F4844");
                Box(left,RoadFloor+depth,right-left,4,"9D9E7A");
                if(g.EarlyControls&&!g.EarlyPitCollected)Box((left+right)*.5f-45,RoadFloor+depth-31,90,25,"39271A","ТАЙНИК",15,Gold);
                if(g.StationPitAge<.45f)
                    DrawStationFragments(left,RoadFloor,right-left,g.StationPitAge,1,depth);
                return;
            }
            Box(left,RoadFloor,right-left,13,"685747");
            if(g.Id=="02.08"){
                Box(left,594,right-left,18,Black);
                for(float x=left+5;x<right-8;x+=17)Stroke(x,608,x+6,595,6,Gold);
            }
            Box(left,RoadFloor,right-left,3,"C8A375");
            if(g.EarlyControls&&g.EarlyPitDamage>0)Box(left,RoadFloor+3,(right-left)*g.EarlyPitDamage/SliceGame.EarlyPitLimit,4,Red);
            for(float x=left+10;x<right-16;x+=35)
                Stroke(x,RoadFloor+2,x+10,RoadFloor+12,2,"312A25");
        }

        private void DrawPitInterior(SliceGame g,float left,float right)
        {
            float width=right-left,depth=-g.PitBottom,bottom=RoadFloor+depth;
            bool deep=g.HasDeepPit;
            string rail=g.Chapter switch{1 or 2=>"B76744",3 or 4 or 6=>"789698",8 or 9=>"BD956B",_=>"867262"};
            float shift=g.CameraX*.33f%1280;
            Box(0,RoadFloor,1280,depth+30,"161C20");
            for(int i=0;i<2;i++){
                float x=i*1280-shift;
                Art("cave366",x+640,bottom,depth,0,85,1536,962,(i+(int)(g.CameraX*.33f/1280))%2!=0,width:1280);
            }
            Box(0,RoadFloor,1280,depth,g.Chapter switch{1 or 2=>"620E162D",4 or 6=>"14396338",8 or 9=>"39733A33",_=>"16141931"});
            void Slab(float a,float b,float y,string color,bool ground=false){
                a=Math.Max(-8,a);b=Math.Min(Tile+8,b);
                if(b<=a)return;
                float h=ground?27:16;
                Box(a,y,b-a,h+3,"191613");Box(a,y+3,b-a,h-4,color);
                Box(a,y,b-a,3,"C69C73");
                for(float dx=a+22;dx<b-7;dx+=36){
                    Stroke(dx,y+4,dx-5,y+h-2,2,"332D2A");
                    Stroke(dx+2,y+4,dx+5,y+5,2,"CDA676");
                }
            }
            Slab(0,left,RoadFloor,rail,true);Slab(right,Tile,RoadFloor,rail,true);
            float west=g.CellarWest-g.CameraX,east=g.CellarEast-g.CameraX;
            // Keep the vault visible through the grating at each impassable end.
            void Gate(float a,float b){
                if(b-a<1)return;
                float top=RoadFloor+27;
                Box(a,top,b-a,depth-27,"141A20AF");
                for(float x=a+21;x<b-8;x+=51){
                    Box(x,top,9,bottom-top,"161A1C");
                    Box(x,top,2,bottom-top,"695744");
                }
                for(int level=1;level<3;level++){
                    float y=RoadFloor+depth*level/3;
                    Box(a,y,b-a,12,"171518");
                    Box(a,y,b-a,2,"8E725A");
                }
            }
            Gate(0,west);Gate(east,Tile);
            for(int side=-1;side<=1;side+=2){
                float x=side<0?west:east,lip=side<0?left:right;
                if(x>=-30&&x<Tile+30){
                    Box(x-10,RoadFloor+26,20,depth-26,Black);
                    for(float y=RoadFloor+28;y<bottom;y+=25)Box(x-8,y,16,22,rail);
                }
                for(int n=0;n<3;n++)Stroke(lip+side*(4+7*n),RoadFloor,lip+side*(11+7*n),RoadFloor+18,4,Gold);
                if(!g.NicheTaken(side)&&g.CameraLift< -140){
                    float nx=g.NicheX(side)-g.CameraX;
                    Blot(nx,bottom-27,26,"E4B24F55");Art("props",nx,bottom,49,695,634,1214,1210);
                }
            }
            Slab(0,Tile,bottom,rail,true);
            foreach(var step in g.PitSteps){
                float x=step.Left-g.CameraX, y=RoadFloor-step.Height;
                Slab(x,step.Right-g.CameraX,y,rail);
                if(x> -260&&x<Tile){
                    Stroke(x+12,y+16,x+40,y+41,5,Black);Stroke(x+40,y+41,x+40,y+16,6,rail);
                }
            }
            if(g.StationPitAge<.45f)
                DrawStationFragments(left,RoadFloor,width,g.StationPitAge,1,depth);
            if(g.EarlyControls&&!deep&&!g.EarlyPitCollected)
                Box((left+right)*.5f-45,bottom-31,90,25,"39271A","ТАЙНИК",15,Gold);
            if(g.DeepPitWarning&&g.CameraLift>=0)
                Box((left+right)*.5f-87,RoadFloor-42,174,27,"39271A","ВРАГИ ВНИЗУ!",16,Gold);
        }

        private void DrawStationFragments(float x,float y,float width,float age,int direction,float depth)
        {
            for(int i=0;i<8;i++){
                float part=x+width*(i+.5f)/8f;
                float drop=age*(360*age-62-i*11);
                float size=12-17*age;
                Box(part+direction*age*(30+i*8),y+Math.Min(depth,drop),size,5,i%2==0?"B28C65":"6D6855");
            }
        }

        private static readonly (int left, int top, int right, int bottom, int walk)[] PlatformCuts =
        {
            (11,136,372,337,137), (400,133,750,335,134), (784,135,1136,337,137), (1165,133,1522,339,137),
            (13,455,368,652,457), (399,456,753,645,457), (779,445,1137,655,496), (1167,450,1525,656,452),
            (11,754,368,971,850), (396,802,755,964,805), (779,762,1139,966,813), (1164,803,1523,975,806)
        };

        private static readonly (int left, int top, int right, int bottom, int walk)[] PlatformDetailCuts =
        {
            (18,110,371,282,113), (401,97,752,300,129), (779,107,1136,288,111), (1164,106,1516,283,108),
            (12,431,377,608,438), (399,424,753,634,428), (778,432,1141,614,435), (1163,409,1527,623,478),
            (15,740,373,959,809), (398,770,753,958,773), (777,778,1143,945,782), (1163,766,1524,959,769)
        };

        // Local materials, with a second bespoke object for each chapter and an occasional shared fragment.
        private static readonly (int main, int detail, int accent)[] PlatformSets =
        {
            (0,12,11), (1,13,4), (2,14,1), (6,15,4),
            (3,16,5), (5,17,3), (4,18,2), (10,19,4),
            (8,20,9), (7,21,6), (9,22,10), (11,23,9)
        };

        private static int PlatformPrint(int chapter, int deckIndex, int part)
        {
            var set = PlatformSets[Math.Max(0, Math.Min(PlatformSets.Length - 1, chapter - 1))];
            int variant = (deckIndex + part) % 3;
            return variant == 0 ? set.main : variant == 1 ? set.detail : set.accent;
        }

        private void DrawPlatformObject(int print, float left, float walk, float width, bool flip, float maxDepth=110f)
        {
            var cut = print < PlatformCuts.Length ? PlatformCuts[print] : PlatformDetailCuts[print - PlatformCuts.Length];
            // The walkable lip is fixed. Compress only the print, never move a contact plane.
            float scale = Math.Min(Math.Min(.5f, width / (cut.right - cut.left)), maxDepth / (cut.bottom - cut.walk));
            Art(print < PlatformCuts.Length ? "platforms306" : "platformdetails306", left + width * .5f,
                walk + (cut.bottom - cut.walk) * scale, (cut.bottom - cut.top) * scale,
                cut.left, cut.top, cut.right, cut.bottom, flip, width);
        }

        private void DrawPlatformRubble(int print, float x, float y, float width, float age, int direction)
        {
            float chunk = width / 3;
            for (int i = 0; i < 3; i++)
            {
                float spread = (i - 1) * 122 * age + direction * 38 * age;
                float down = age * (480 * age - 89 + i * 26);
                float left = x + chunk * i + spread;
                float size = Math.Min(70, chunk * .86f) * (1 - age);
                DrawPlatformObject(print, left, y + down, size, i == 2);
                marks[marks.Count - 1].angle = (i - 1) * 135 * age;
                marks[marks.Count - 1].transparency = Unit(age / .48f);
            }
        }

        internal static float DeckDepth(float rise) => rise<=0 ? 14 : Math.Min(94,Math.Max(5,Math.Min(rise*.48f,rise-12)));

        private void DrawCanopy(SliceGame g, SliceGame.Canopy canopy)
        {
            float x = canopy.Left - g.CameraX;
            float y = RoadFloor - canopy.Height;
            float width = canopy.Right - canopy.Left;
            float center = canopy.Center - g.CameraX;
            int deckIndex = Math.Max(0, Array.IndexOf(g.ActiveCanopies, canopy));
            int firstPrint = PlatformPrint(g.Chapter, deckIndex, 0);

            if (canopy.StationBrokenAt >= 0f)
            {
                float age = g.Time - canopy.StationBrokenAt;
                if (age < .45f)
                {
                    DrawPlatformRubble(firstPrint, x, y, width, age, canopy.StationBreakDirection);
                    DrawStationFragments(x, y, width, age, canopy.StationBreakDirection, 180f);
                }
                return;
            }

            if (canopy.LiftRange > 0) DrawLift(canopy, center, y, width);
            if (!canopy.Solid)
            {
                DrawCollapsedCanopy(canopy, center, y, width);
                return;
            }

            float depth=DeckDepth(canopy.Height);
            // Suspension rods behind the lip of railway and mine walkways.
            if ((g.Chapter is 4 or 5 or 6 or 11 or 12) && canopy.Height>150 && deckIndex%3==1){
                float hang=Math.Min(103, width*.38f);
                for(int side=-1;side<=1;side+=2){
                    float hook=center+side*(width*.5f-11);
                    Stroke(hook,y+3,hook-side*hang*.38f,y-hang,3,"38271F");
                    Stroke(hook+1,y+3,hook-side*hang*.38f+1,y-hang,1,"DABC80");
                    Box(hook-side*hang*.38f-6,y-hang-3,12,6,"42332A");
                }
            }
            int count = Math.Max(1, (int)Math.Ceiling(width / 306));
            float span = width / count;
            for (int part = 0; part < count; part++)
            {
                float left = x + span * part;
                int print = PlatformPrint(g.Chapter, deckIndex, part);
                bool flip = ((int)canopy.Home + part) % 3 == 1 && print != 7 && print != 21;
                if (deckIndex%3==2 && span>=116 && canopy.Height>=72)
                {
                    int tile=g.Chapter switch{1=>0,2=>1,3 or 6=>2,4 or 5 or 7=>3,8 or 10=>4,11 or 12=>5,_=>1};
                    int l=tile%2==0?6:632,t=tile<2?174:tile<4?560:961;
                    float thick=Math.Min(depth,span*.29f);
                    Art("decks366",left+span*.5f,y+thick-1,thick,l,t,l+618,t+181,flip,span);
                }
                else if (print is 18 or 23)
                {
                    float stairs = Math.Min(135, span * .75f);
                    DrawPlatformObject(print, left + (flip ? 0 : span - stairs), y + depth*.18f, stairs, flip, depth*.82f);
                    DrawPlatformObject(print == 18 ? 4 : 11, left, y, span, flip, depth);
                }
                else DrawPlatformObject(print, left, y, span, flip, depth);
                // Only short glints on the lip, anchored to the landing segment.
                float radius = Math.Min(31, span * .17f);
                string edge = g.Chapter <= 3 ? "ECD1A5" : "D5B48C";
                Stroke(left + 3, y + 1, left + radius, y + 1, 1.5f, edge);
                Stroke(left + span - radius, y + 1, left + span - 3, y + 1, 1.5f, edge);
            }
            if (canopy.EarlySupportDamage > 0)
                for (int i = 0; i < canopy.EarlySupportDamage / 3; i++)
                {
                    float seam = x + width * (i + 1) / 5;
                    Stroke(seam, y + 2, seam - 5, y + 10, 2, "391C16");
                    Stroke(seam - 5, y + 10, seam + 4, y + 21, 2, "873C28");
                }
            const string frame = "302722";

            if(canopy.StationBreakable)
                for(float seam=x+20;seam<x+width-10;seam+=27)
                    Stroke(seam,y+1,seam+6,y+12,2,frame);
            if(canopy.Sweep>0)DrawTrolley(g,canopy,y);
            if (canopy.Fragile) DrawFragileCanopy(canopy, center, y, width);
            if (!canopy.Link && !canopy.CoinTaken)
            {
                if(g.MoonshineLanding(canopy)&&g.CanAddMoonshine){HudIcon(5,center,y-14,35);return;}
                SpoilsCoin(center, y - 27, 26);
            }
        }

        // Draw the award in front of the actors, just above the platform.
        private void PlatformRewards(SliceGame game)
        {
            foreach(var roof in game.ActiveCanopies)
            {
                if(roof.Feedback<=0)continue;
                float rise=36*(1-roof.Feedback/SliceGame.CanopyFeedbackDuration);
                float left=roof.Center-game.CameraX+55;
                float top=RoadFloor-roof.Height-68-rise;
                float labelWidth=roof.BottleTaken?111:54;
                if(left<game.X+65&&left+labelWidth>game.X-65)left=game.X+70;
                left=Math.Clamp(left,10,1270-labelWidth);
                Box(left,top,roof.BottleTaken?111:54,27,Black,roof.BottleTaken?"САМОГОНКА":roof.HomeHeight>=190?"+1":"+3",roof.BottleTaken?13:19,Gold);
                Box(left,top,3,27,Gold);
            }
        }
    }

    public sealed partial class SliceGame
    {
        internal sealed class Canopy
        {
            internal readonly float Home, Half, HomeHeight;
            internal float Center { get; private set; }
            internal float Height { get; private set; }
            internal float PreviousHeight { get; private set; }
            internal float LiftDelta => Height - PreviousHeight;
            internal float Left => Center - Half;
            internal float Right => Center + Half;
            internal float Sweep, Delta;
            internal float LiftRange, WarningLeft, RepairLeft;
            internal bool Fragile, Link;
            internal bool StationBreakable;
            internal int EarlySupportDamage;
            internal float EarlyImpactAt=-10;
            internal float StationBrokenAt=-1f;
            internal int StationBreakDirection;
            internal bool Solid => RepairLeft == 0f && StationBrokenAt < 0f;

            internal void MoveLift(float time)
            {
                PreviousHeight = Height;
                Height = HomeHeight + LiftRange * .5f * (1f - (float)Math.Cos(time * 1.55));
            }

            internal void Move(float time){
                float old=Center;
                Center=Home+Sweep*(float)Math.Sin(time*1.72);
                Delta=Center-old;
            }
            internal bool CoinTaken, BottleTaken;
            internal float Feedback;

            internal Canopy(float center, float width, float height)
            {
                Home = Center = center;
                Half = width / 2f;
                HomeHeight = Height = PreviousHeight = height;
            }

            internal bool Contains(float x) => Solid && x >= Left && x <= Right;

            internal bool CrossesCoin(float from, float to) =>
                Math.Min(from, to) <= Center + CanopyCoinRadius && Math.Max(from, to) >= Center - CanopyCoinRadius;
        }

        private const float RoadGravity = 1800f;
        private const float CanopyCoinRadius = 27f;
        private const float CanopyCoinReach = 36f;
        internal const float CanopyFeedbackDuration = .78f;
        private Canopy[] roadCanopies = Array.Empty<Canopy>();
        private Canopy liftDropThrough;
        internal Canopy[] ActiveCanopies => InVault ? vaultDecks : Arena ? arenaCanopies : OnRoad ? roadCanopies : Array.Empty<Canopy>();

        public bool Grounded => GroundedAt(WorldX);
        bool GroundedAt(float at)
        {
            if (velocity != 0) return false;
            if (Height == RoadSupport(at)||Height==PitBottom&&InCellar(at)) return true;
            foreach (var canopy in PlayerCanopies)
                if (Height == canopy.Height && canopy.Contains(at)) return true;
            return false;
        }

        private void ResetPlatforms()
        {
            liftDropThrough = null;
            StationPitOpen = false;
            stationPitBrokenAt = 0f;
            deepPitGroupSpawned = false;
            PitSteps = pitPlayerSupports = Array.Empty<Canopy>();
            earlyPitDamage=0;earlyPitImpactAt=-10;EarlyPitCollected=false;
            roadCanopies = Id switch
            {
                _ when Chapter>=9=>LastPlatforms(),
                "06.01"=>new[]{new Canopy(810,218,108),new Canopy(1120,188,171),new Canopy(2040,236,117),new Canopy(2910,235,120),new Canopy(3660,237,103),
                    new Canopy(4450,228,104),new Canopy(4900,188,140),new Canopy(5480,225,108),
                    new Canopy(6000,325,131),new Canopy(6530,238,114),new Canopy(7190,188,122),
                    new Canopy(7740,204,107),new Canopy(8310,224,145),new Canopy(8960,204,109),new Canopy(9530,192,132)},
                "07.03"=>new[]{new Canopy(942,184,100),new Canopy(1240,210,161),new Canopy(2230,206,117),new Canopy(2950,248,142),
                    new Canopy(3610,203,113),new Canopy(4130,195,142),new Canopy(4680,238,98),
                    new Canopy(5210,174,124),new Canopy(5780,191,105),new Canopy(6460,231,140),new Canopy(7130,219,120)},
                "07.06"=>new[]{new Canopy(SquareBags+270,192,98),new Canopy(SquareBags+670,245,159),new Canopy(SquareBags+1870,193,101)},
                "08.01"=>new[]{new Canopy(850,200,112),new Canopy(1270,192,110)},
                "08.02"=>new[]{new Canopy(2810,201,125),new Canopy(3390,224,97)},
                "08.03"=>new[]{new Canopy(4270,201,115),new Canopy(4730,212,98),new Canopy(5270,224,127),new Canopy(5920,206,105),new Canopy(6590,224,107),new Canopy(7450,340,122),new Canopy(7910,220,110),new Canopy(9000,230,124)},
                "05.01" => new[] {new Canopy(770,215,100),new Canopy(1050,182,155),new Canopy(1590,240,112)},
                "05.02" => new[] {new Canopy(3020,236,96),new Canopy(3370,156,158),new Canopy(4010,260,113)},
                "05.03" => new[] {new Canopy(5350,227,94),new Canopy(5650,178,150),new Canopy(6220,222,116),new Canopy(7380,165,108)},
                "01.05" => new[] { new Canopy(760, 184, 100), new Canopy(1040, 160, 150), new Canopy(1310, 184, 92) },
                "01.06" => new[] { new Canopy(3180, 216, 96), new Canopy(3440, 156, 146), new Canopy(3690, 144, 196) },
                "01.08" => new[] { new Canopy(5920, 280, 112),
                    new Canopy(7080, 320, 104), new Canopy(7340, 156, 152), new Canopy(7590, 144, 202) },
                "02.02" => new[] { new Canopy(978, 218, 90), new Canopy(1238, 166, 142),
                    new Canopy(2660, 300, 96), new Canopy(2920, 160, 148) },
                "02.03" => new[] {
                    new Canopy(4010, 216, 98), new Canopy(4270, 228, 148), new Canopy(4520, 144, 200),
                    new Canopy(5770, 240, 104), new Canopy(6030, 156, 155),
                    new Canopy(7420, 362, 120),
                    new Canopy(8800, 280, 110), new Canopy(9060, 156, 158) },
                "02.08" => new[] {
                    new Canopy(10150, 216, 96), new Canopy(10410, 156, 146),
                    new Canopy(12610, 216, 94), new Canopy(12870, 152, 146) },
                "03.01" => new[] { new Canopy(710, 240, 108), new Canopy(1430, 212, 98), new Canopy(1690, 152, 150) },
                "03.03" => new[] { new Canopy(4650, 312, 108), new Canopy(4910, 152, 156) },
                "03.04" => new[] { new Canopy(6160, 216, 98), new Canopy(6420, 156, 150), new Canopy(6670, 144, 201) },
                "03.07" => new[] { new Canopy(8620, 216, 102), new Canopy(8880, 156, 152), new Canopy(9130, 144, 202) },
                "03.12" => new[] { new Canopy(10540, 240, 120), new Canopy(11240, 206, 174), new Canopy(11940, 204, 218) },
                "03.13" => new[] { new Canopy(12860, 216, 98), new Canopy(13120, 156, 148), new Canopy(13370, 144, 198) },
                "04.01" => new[] { new Canopy(775, 212, 106), new Canopy(1530, 216, 100), new Canopy(1790, 156, 149) },
                "04.02" => new[] {
                    new Canopy(3730, 216, 100), new Canopy(3990, 156, 150){StationBreakable=HasStationPit},
                    new Canopy(6000, 340, 116), new Canopy(6260, 152, 164), new Canopy(6510, 144, 214) },
                "04.03" => new[] {
                    new Canopy(7700, 216, 98), new Canopy(7960, 156, 150),
                    new Canopy(9100, 216, 102), new Canopy(9360, 152, 153), new Canopy(9610, 144, 201),
                    new Canopy(10525, 318, 113) },
                _ => Array.Empty<Canopy>()
            };
            roadCanopies=BuildSkyways(roadCanopies);
            if(EarlyControls&&!Training&&!Duel)foreach(var deck in roadCanopies)
                if(!deck.Link&&!deck.Fragile&&deck.LiftRange==0&&deck.Sweep==0)deck.StationBreakable=true;
        }

        private static float RoadHeightAt(float height, float speed, float time) =>
            height + speed * time - (RoadGravity / 2f) * time * time;

        private static bool TryRoadContactTime(float above, float relativeSpeed, float dt, out float contactTime)
        {
            contactTime = 0f;
            if (above < 0f && relativeSpeed <= 0f) return false;
            float speedSquared = relativeSpeed * relativeSpeed + 2f * RoadGravity * above;
            if (speedSquared < 0f) return false;
            float speed = (float)Math.Sqrt(speedSquared);
            contactTime = relativeSpeed >= 0f ? (relativeSpeed + speed) / RoadGravity : 2f * above / (speed - relativeSpeed);
            contactTime = Math.Min(dt, contactTime);
            return true;
        }

        private float PlatformStep(float next, float dt)
        {
            StepSpecialDecks(ActiveCanopies, dt);
            var canopies = PlayerCanopies;
            float endHeight = RoadHeightAt(Height, velocity, dt);
            float endVelocity = velocity - RoadGravity * dt;
            // The pavement is a one-way deck above a continuous side gallery.
            bool below=Height<0f&&InCellar(WorldX);
            if(below)next=Math.Clamp(next,CellarWest,CellarEast);
            float airEnd = below?next:KeepBelowRoad(WorldX, next, Height, velocity * dt, -RoadGravity * .5f * dt * dt);
            float airTravelTime = airEnd == next ? dt : dt * (airEnd - WorldX) / (next - WorldX);
            Canopy roof = null;
            float landingTime = dt;
            float landingX = airEnd;
            foreach (var canopy in canopies)
            {
                canopy.Feedback = Math.Max(0f, canopy.Feedback - dt);
                if (!canopy.Solid) continue;

                // Use the descending root, including a jump whose apex falls inside this step.
                float above = Height - canopy.PreviousHeight;
                // Input("slide") starts just under the deck. A descending lift can briefly outrun the fall.
                if (canopy.LiftRange > 0f && velocity == -1f && Height == canopy.PreviousHeight - .01f && canopy.Contains(WorldX))
                    liftDropThrough = canopy;
                if (canopy == liftDropThrough)
                {
                    if (velocity <= 0f && above > -12f && canopy.Contains(WorldX)) continue;
                    liftDropThrough = null;
                }
                float surfaceSpeed = canopy.LiftDelta / dt;
                float contactTime = 0f;
                bool ridingLift = canopy.LiftRange > 0f && above == 0f && velocity == 0f && canopy.Contains(WorldX);
                if (!ridingLift)
                {
                    float relativeSpeed = velocity - surfaceSpeed;
                    if (endHeight > canopy.Height || endVelocity > surfaceSpeed ||
                        !TryRoadContactTime(above, relativeSpeed, dt, out contactTime)) continue;
                }
                if (contactTime > landingTime) continue;

                float contactX = WorldX + (next - WorldX) * (Math.Min(contactTime, airTravelTime) / dt);
                // Test against the moving edge at the instant the soles cross it.
                if (!canopy.Contains(contactX + canopy.Delta * (1f - contactTime/dt))) continue;
                roof = canopy;
                landingTime = contactTime;
                landingX = contactX;
            }

            CollectAirborneCanopyCoins(canopies, landingX, Math.Min(landingTime, airTravelTime), dt);
            if (roof != null)
            {
                if (landingTime > airTravelTime) next = airEnd;
                if (roof.Fragile && roof.WarningLeft == 0f) roof.WarningLeft = DeckWarningDuration;
                float carry = roof.Delta * (1f - landingTime / dt);
                next += carry;
                landingX += carry;
                passiveTravel += carry;
                float edgeX = Math.Max(roof.Left, Math.Min(next, roof.Right));
                if (roof.CrossesCoin(landingX, edgeX)) CollectCanopyCoin(roof);

                // Resume gravity at the edge. Gaps exceed the travel of one physics step.
                float fallTime = edgeX == next ? 0f : (dt - landingTime) * (next - edgeX) / (next - landingX);
                // Only carry until the foot leaves the platform.
                passiveTravel -= roof.Delta * fallTime / dt;
                next -= roof.Delta * fallTime / dt;
                endHeight = RoadHeightAt(roof.Height - roof.LiftDelta * fallTime / dt, 0f, fallTime);
                endVelocity = -RoadGravity * fallTime;
            }
            else
            {
                next = airEnd;
                if (!below && RoadSupport(WorldX) == 0f && TryStationPitExit(next, WorldX, out float edge))
                {
                    float edgeTime = dt * (edge - WorldX) / (next - WorldX);
                    if (RoadHeightAt(Height, velocity, edgeTime) <= 0f && velocity - RoadGravity * edgeTime <= 0f)
                    {
                        // The road supports the player up to the lip.
                        float fallTime = dt - edgeTime;
                        endHeight = RoadHeightAt(0f, 0f, fallTime);
                        endVelocity = -RoadGravity * fallTime;
                    }
                }
            }

            float floor = below&&endHeight<0f ? PitBottom : RoadSupport(next);
            Height = Math.Max(floor, endHeight);
            velocity = Height > floor ? endVelocity : 0f;
            return next;
        }

        private void CollectAirborneCanopyCoins(Canopy[] canopies, float endX, float duration, float dt)
        {
            foreach (var canopy in canopies)
            {
                float relativeStart = WorldX + canopy.Delta;
                float relativeEnd = endX + canopy.Delta * (1 - duration/dt);
                float travel = relativeEnd - relativeStart;
                if (canopy.Link || !canopy.Solid || canopy.CoinTaken || !canopy.CrossesCoin(relativeStart, relativeEnd)) continue;

                // Sample the ends and the apex while the player is within the coin's horizontal reach.
                float enter = 0f;
                float exit = duration;
                if (travel != 0f)
                {
                    float a = (canopy.Center - CanopyCoinRadius - relativeStart) / travel;
                    float b = (canopy.Center + CanopyCoinRadius - relativeStart) / travel;
                    enter = duration * Math.Max(0f, Math.Min(a, b));
                    exit = duration * Math.Min(1f, Math.Max(a, b));
                }

                float relativeHeight = Height - canopy.PreviousHeight;
                float relativeSpeed = velocity - canopy.LiftDelta / dt;
                float start = RoadHeightAt(relativeHeight, relativeSpeed, enter);
                float end = RoadHeightAt(relativeHeight, relativeSpeed, exit);
                float apex = Math.Max(enter, Math.Min(exit, relativeSpeed / RoadGravity));
                if (Math.Min(start, end) <= CanopyCoinReach && RoadHeightAt(relativeHeight, relativeSpeed, apex) >= 0f)
                    CollectCanopyCoin(canopy);
            }
        }

        internal bool MoonshineLanding(Canopy canopy)=>Id=="10.03"&&canopy.HomeHeight==482;

        private void CollectCanopyCoin(Canopy canopy)
        {
            if (canopy.Link || canopy.CoinTaken) return;
            canopy.CoinTaken = true;
            canopy.Feedback = CanopyFeedbackDuration;
            if(Chapter==5)MarkOrder(orderProgress+1);
            // The higher route provides a bottle at one marked, reachable landing.
            if(MoonshineLanding(canopy)&&TryAddMoonshine()){canopy.BottleTaken=true;return;}
            Reward(Chapter<=3||Arena?canopy.HomeHeight>=190?1:3:1);
        }
    }
}
