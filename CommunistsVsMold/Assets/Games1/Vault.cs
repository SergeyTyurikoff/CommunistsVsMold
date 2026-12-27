using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const float Hatch=10740, VaultEnd=3660;
        internal bool AtHatch=>Giant!=null&&!InVault&&!Flying&&Grounded&&
            ((Math.Abs(WorldX-Hatch)<=105&&Height==0)||(Height==StationPitBottom&&WithinStationPit(WorldX)));
        internal bool VaultPrize {get;private set;}
        internal bool Flying=>flightLeft>0;
        internal bool UpperFlight=>Flying&&vertical;
        internal float ThrowDistance=>vertical?Height-launchY:launchX-WorldX;
        internal bool InDrain {get;private set;}
        internal bool DrainPrize {get;private set;}
        internal const float PumpX=2040;
        internal bool AtPump=>InVault&&!Flying&&Grounded&&Math.Abs(WorldX-PumpX)<=105;
        Canopy[] vaultDecks,upperDecks,drainDecks;
        Foe[] surfaceEnemies;
        float returnX,flightLeft,launchX,launchY;
        bool vertical;

        void ResetVault(){
            InVault=vertical=VaultPrize=false;
            InDrain=DrainPrize=false;
            surfaceEnemies=null;vaultDecks=upperDecks=drainDecks=null;
            flightLeft=0;
        }

        void ChangeLevel(float x,float height){
            WorldX=x;Height=height;
            velocity=slide=dash=jumpBuffer=kickTime=airTime=AirKick=ShotLeft=0;
            airUsed=false;strikeTarget=null;liftDropThrough=null;
            CameraLift=Math.Max(0,height-230);
            hitDelay=1.1f;
            Blood.Clear();ArmLineLeft=Splatter=SprayLeft=0;
        }

        void EnterVault(bool drain=false){
            returnX=Height<0?PitLeft-95:Hatch;
            InVault=true;streetNoticeLeft=0;
            surfaceEnemies=Enemies;
            Enemies=Array.Empty<Foe>();
            ChooseTunnel(drain);
            ChangeLevel(280,375);
            Collapses++;
        }

        void SwitchTunnel(){
            ChooseTunnel(!InDrain);
            ChangeLevel(PumpX,249);
        }

        void ChooseTunnel(bool drain){
            InDrain=drain;
            if(drain){
                vaultDecks=drainDecks??=new[]{
                    new Canopy(590,205,93),new Canopy(844,150,187),new Canopy(1120,225,249){CoinTaken=true},
                    new Canopy(1440,160,169),new Canopy(1730,240,92),
                    new Canopy(2270,183,92),new Canopy(2550,210,177),
                    new Canopy(2840,198,235),new Canopy(3150,244,138)
                };
                return;
            }
            vaultDecks=upperDecks??=new[]{
                new Canopy(545,215,100),new Canopy(790,180,185),
                new Canopy(1040,165,251),new Canopy(1360,172,124),
                new Canopy(1990,190,103),new Canopy(2260,220,203),
                new Canopy(2550,190,266),new Canopy(2830,210,156),
                new Canopy(3150,210,96)
            };
        }

        void VaultStep(float dt,int axis){
            InkStep(dt);
            Splatter=Math.Max(0,Splatter-dt);
            if(!Sliding&&!Flash){
                if(Tracking)Facing=CursorX<X?-1:1;
                else if(axis!=0)Facing=axis;
            }
            float dx=Sliding?Facing*500:dash>0?DashDirection*760:axis*RunSpeed*RunFactor;
            float next=Math.Max(150,Math.Min(VaultEnd,WorldX+dx*dt));
            float old=velocity;
            WorldX=PlatformStep(next,dt);
            FollowHeight(dt,old,WorldX);
            if(InDrain){
                if(!DrainPrize&&Math.Abs(WorldX-1120)<106&&Height>=199){
                    DrainPrize=true;Reward(18);TryAddWater();MarkMove("ЗАПАС НАСОСНОЙ  +18 мон.",1.5f);
                }
                for(int i=0;i<3;i++){
                    if(Math.Abs(WorldX-SteamX(i))<43&&Height<104&&SteamAt(i)>.74f&&hitDelay<=0){
                        HurtPlayer(5,false);break;
                    }
                }
            }else if(!VaultPrize&&Math.Abs(WorldX-2520)<102&&Height>193){
                VaultPrize=true;Reward(12);TryAddWater();MarkMove("ТАЙНИК   +12 мон.",1.5f);
            }
            // Both shafts can be reached from bare ground via a second jump.
            if(Height>=187&&velocity>0&&(WorldX<=410||WorldX>=VaultEnd-180)){
                float exit=WorldX<=410?returnX:11960;
                InDrain=InVault=false;
                Enemies=surfaceEnemies;
                ChangeLevel(exit,95);
                return;
            }
            TickTitan(dt);
        }

        internal static float SteamX(int i)=>i==0?900:i==1?1610:2690;
        internal float SteamAt(int i)=>Math.Max(0,(float)Math.Sin(Time*2.35+i*2.15));

        void LaunchTitan(bool up){
            vertical=up;
            launchX=WorldX;launchY=Height;
            flightLeft=up?2:1.6f;
            velocity=slide=dash=jumpBuffer=kickTime=0;
            strikeTarget=null;
        }

        void FlightStep(float dt){
            InkStep(dt);
            float duration=vertical?2:1.6f;
            flightLeft=Math.Max(0,flightLeft-dt);
            float t=1-flightLeft/duration;
            // Evaluate the full arc from elapsed time, independent of frame rate.
            float arc=4*t*(1-t);
            float previous=WorldX;
            if(!vertical)WorldX=Math.Max(origin,launchX-2560*t*(2-t));
            Height=vertical?launchY+1440*arc:launchY*(1-t)+225*arc;
            velocity=4*(vertical?1440:225)*(1-2*t)/duration;
            CameraLift=Math.Max(0,Height-225);
            foreach(var deck in ActiveCanopies){
                if(!deck.Solid||Math.Max(previous,WorldX)<deck.Left||Math.Min(previous,WorldX)>deck.Right||
                   deck.Height<Height-18||deck.Height>Height+127)continue;
                deck.EarlySupportDamage=EarlyDeckLimit;deck.StationBrokenAt=Time;
                deck.StationBreakDirection=-1;Collapses++;
            }
            if(Flying)return;
            Giant.Recovery=1.35f;
            Height=RoadSupport(WorldX);
            CameraLift=velocity=airTime=0;
            airUsed=false;Touchdown=.16f;hitDelay=1.25f;
        }
    }

    public sealed partial class SliceStage
    {
        void HatchView(SliceGame g){
            if(g.Giant==null||g.InVault)return;
            float x=SliceGame.Hatch-g.CameraX;
            if(x< -150||x>1430)return;
            Box(x-102,599,204,17,Black);
            for(int i=-5;i<=5;i++)Box(x+17*i,599,8,16,Gold);
            Box(x-128,409,256,39,Black,"E   /   В КОЛЛЕКТОР",18,Gold,g.AtHatch?"secret":null);
            Cutout(x-13,448,26,17,Gold,0,0,26,0,13,17);
        }

        void PumpGallery(SliceGame g){
            float lift=SliceGame.PumpX-g.CameraX;
            if(lift> -155&&lift<1435){
                Box(lift-7,0,14,347,"241718");
                for(int n=0;n<11;n++)Box(lift-4,32*n,8,16,"CF995B");
                Box(lift-133,317,266,48,Black,g.InDrain?"E  ↑  В КОЛЛЕКТОР":"E  ↓  В ВОДОСБРОС",18,g.AtPump?Gold:Cream,g.AtPump?"secret":null);
                Box(lift-108,365,216,5,g.AtPump?Gold:Red);
            }
            if(!g.InDrain)return;
            for(int i=0;i<3;i++){
                float x=SliceGame.SteamX(i)-g.CameraX;
                if(x< -100||x>1380)continue;
                float k=g.SteamAt(i);
                Box(x-54,597,108,15,Black);
                for(int n=-2;n<=2;n++){
                    float a=x+18*n;
                    Box(a-5,598,10,9,k>.74f?"FA562B":Gold);
                    if(k<=0)continue;
                    float h=20+k*(122-9*Math.Abs(n));
                    float drift=8*(float)Math.Sin(n*7+g.Time*11);
                    Stroke(a,596,a+drift,598-h,7,k>.74f?"FAEAC2D9":"92C9C6A0");
                    Blot(a+drift,598-h,6+6*k,"C7ECE3BC");
                }
            }
            if(!g.DrainPrize){
                float x=1120-g.CameraX;
                if(x>0&&x<1280){
                    Box(x-39,309,78,48,Black);
                    Box(x-35,313,70,40,Gold,"+18",23,Black);
                    Box(x-22,304,44,6,Red);
                }
            }
        }

        void VaultView(SliceGame g){
            VaultBackdrop(g.CameraX,g.Time);
            if(g.InDrain)Box(0,0,1280,720,"003D46A8");
            roadStart=marks.Count;
            if(g.CameraLift>0){
                Box(0,-1536,1280,1536,"170F16");
                for(int i=1;i<=16;i++){
                    float y= -96*i;
                    if(y+g.CameraLift< -100||y+g.CameraLift>720)continue;
                    Box(0,y,1280,8,"652C26");
                    for(int j=0;j<5;j++)Box(280*j+44*(i%2),y,12,96,"542721");
                    if(i%3==0)Box(610,y+22,158,43,Black,"− "+(i*96)+"  −",22,Gold);
                }
            }
            void Exit(float x,string label){
                x-=g.CameraX;
                if(x< -155||x>1440)return;
                Box(x-65,0,130,422,"171717");
                for(int i=0;i<13;i++)Box(x-44,i*31,88,7,"B27740");
                Box(x-125,344,250,42,Black,label,17,Gold);
                Box(x-125,387,250,34,Red,"W  ×  2     НАВЕРХ",16);
            }
            Exit(280,"К ЛЮКУ");
            Exit(3540,"НА ПЛОЩАДЬ");
            foreach(var d in g.ActiveCanopies)
                if(d.Right>g.CameraX&&d.Left<g.CameraX+1280)DrawCanopy(g,d);
            PumpGallery(g);
            if(!g.InDrain&&!g.VaultPrize){
                float x=2520-g.CameraX;
                if(x>0&&x<1280){
                    Blot(x,302,26,Black);Blot(x,302,20,Gold);
                    Box(x-35,290,70,26,"00000000","+12",17,Black);
                }
            }
            GroundBlood(g);DrawTitan(g);Player(g);
            ribbonPlace=g.InDrain?"ВОДОСБРОС":"КОЛЛЕКТОР";
            ribbonObjective=g.VaultPrize?"Найдите выход":"Тайник на верхнем ярусе";
            if(g.InDrain)ribbonObjective=g.DrainPrize?"Пройдите мимо пара":"Запас над трубами  +18";
            ribbonHint=g.AtPump?"E   Сменить ярус":"W × 2   Выйти через шахту";
            if(g.Lost)Talk("ПОРАЖЕНИЕ","Повторите с начала участка.");
        }
    }
}
