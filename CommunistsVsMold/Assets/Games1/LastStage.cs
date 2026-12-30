using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        static readonly int[,] CastRects={
            {9,253,343,557},{348,182,744,566},{749,0,1254,563},
            {0,764,304,1233},{306,660,784,1229},{792,586,1254,1229}
        };
        void NorthActor(int i,float x,float foot,float h,bool flip=false){
            if(i==5){Art("medusa",x,foot,h,0,0,1086,1448,flip);return;}
            Art("northcast",x,foot,h,CastRects[i,0],CastRects[i,1],CastRects[i,2],CastRects[i,3],flip);
        }
        // Each cell is registered to the hips, with a second anchor at the rear hand.
        // Cell edges, hip X, hand X and hand Y in the original 1774 x 887 print.
        static readonly (int left,int right,int hip,int grip,int wrist)[] RacePoses={
            (0,444,225,242,179),(444,887,651,680,178),(887,1330,1094,1126,179),(1330,1774,1546,1565,177)
        };
        const float RaceScale=204f/443f;
        const float RaceCycle=172f;
        static int RaceFrame(float distance,int row,bool airborne){
            if(airborne)return row==0?1:3;
            return ((int)Math.Floor(distance*4/RaceCycle)+row)&3;
        }
        static (float x,float y) RacerHand(int frame,float x,float foot){
            var pose=RacePoses[frame];
            return (x+(pose.grip-pose.hip)*RaceScale,foot+(pose.wrist-435)*RaceScale);
        }
        void Racer(int row,int frame,float x,float foot){
            var pose=RacePoses[frame];
            int top=row*444,bottom=row==0?444:887;
            float centre=x+((pose.left+pose.right)*.5f-pose.hip)*RaceScale;
            Art("workers_run",centre,foot+(bottom-top-435)*RaceScale,(bottom-top)*RaceScale,pose.left,top,pose.right,bottom);
        }
        void Worker(int i,float x,float foot,float h,bool flip=false,bool working=false){
            int top=i%2*444,bottom=i%2==0?441:887;
            int left=working?895:125,right=working?1268:282;
            Art("workers",x,foot,h,left,top,right,bottom,flip);
        }
        void MoldAt(float x,float foot,float h,bool flip=false){
            Art("moldrest",x,foot,h,1050,5,1550,865,flip);
        }
        void SporeTrace(SliceGame g){
            // Specks start at the coat hem and reach the lapel before the mine.
            float bloom=g.Infection;
            if(bloom<.13f||g.Sliding)return;
            int count=(int)(bloom*15);
            for(int j=0;j<count;j++){
                float u=j/12f;
                float px=g.X+g.Facing*g.FigureScale*(-52+65*u+5*(float)Math.Sin(j*2.9));
                float py=612-g.Height-(62+u*101)*g.FigureScale+(g.Running?4*(float)Math.Sin(g.Time*12):0);
                float r=(g.Flicker?7:4)+j%4;
                Box(px,py,r,r,"47643CD9");
                Box(px+1,py+1,r*.48f,r*.48f,g.Flicker?Lime:"A7B453C9");
            }
        }
        void InfectedPlate(SliceGame g){
            if(g.Infection<.12f||g.LockedFace)return;
            int n=(int)(g.Infection*20);
            for(int i=0;i<n;i++){
                float r=3+i%5;
                Box(18+i*19%77,701-(i*7%23),r,r,i%3==0?"95B548E3":"51642AD1");
            }
            if(g.Infection>=.38f){
                // Mycelium spreads from the edge towards the face in three stages.
                int branches=g.Infection>=.78f?3:g.Infection>=.58f?2:1;
                for(int i=0;i<branches;i++){
                    int side=i==1?-1:1;
                    float x=side<0?120:18,y=688-24*i;
                    for(int j=0;j<4;j++){
                        float end=x+side*(5+j*2),top=y-(j%2==0?8:3);
                        Stroke(x,y,end,top,2.4f,"92C845DD");
                        if(j%2==1)Stroke(x,y,x+side*2,y-9,1.7f,"D7E771E0");
                        x=end;y=top;
                    }
                    Blot(x,y,3.8f,"BBCD4D");
                }
            }
            if(g.Flicker){
                for(int i=0;i<5;i++)Box(15,622+i*17,106,2,"D5ED8970");
            }
        }
        static string LastPlace(SliceGame g)=>g.Chapter switch{
            9=>g.Id=="09.03"||g.Id==SliceFlow.Shawarma||g.Id==SliceFlow.ShawarmaMeal?"АРКА ГЛАВНОГО ШТАБА":"ДВОРЦОВАЯ ПЛОЩАДЬ",
            10=>string.CompareOrdinal(g.Id,"10.05")<0?"МУРИНО":"РУДНИК",
            11=>"ДОРОГА К КАРЬЕРУ",_=>"ОКНО ОВЕРТОНА"
        };
        void LastView(SliceGame g){
            int panel=g.Chapter==9?(string.CompareOrdinal(g.Id,"09.03")<0?0:1):
                g.Chapter==10?(string.CompareOrdinal(g.Id,"10.05")<0?2:3):g.Chapter==11?4:5;
            int[] tops={1,514,1026,1,514,1017},bottoms={511,1021,1534,507,1009,1534};
            if(panel==4){
                // The quarry sunset has distinct edges. Pan one print, even in a long duel.
                // Keep the horizon above the axle and leave the faster road layers looping.
                float travel=g.CartTravel;
                float offset=300f*(travel/(travel+3200f));
                Art("depths",790-offset,676,741,1,tops[panel],1023,bottoms[panel],false,1580);
            }else{
                bool loop=panel==2;
                float offset=loop?(g.WorldX*.35f)%1280:Unit(g.WorldX/g.Length)*404;
                float wide=loop?1280:1684;
                int height=g.TwinScene?720:647;
                for(int i=0;i<(loop?2:1);i++){
                    float cx=wide/2-offset+i*wide;
                    Art(panel<3?"north":"depths",cx,height,height,1,tops[panel],1023,bottoms[panel],false,wide);
                }
            }
            if(g.TwinScene){
                if(g.Duel){
                    Box(0,0,1280,720,"131A1B33");
                    ChapterInk(g);
                    DrawQuarryQuake(g);
                    Box(0,395,1280,206,"0E202840");
                    Box(0,453,1280,148,"10222C26");
                    roadStart=marks.Count;
                    DrawQuarryDecks(g);
                    worldEnd=marks.Count;
                    if(!holding)TwinFight(g);
                }else{
                    if(g.HeldWorld==null)Box(0,0,1280,720,"131A1B33");
                    RestoreWorld(g);
                    LastStory(g);
                }
                return;
            }
            if(g.Id=="10.08"&&g.OnRoad)Box(0,0,1280,647,"213A3453");
            if(g.ShawarmaFight)Box(0,0,1280,615,"29172845");
            if(g.Id=="10.08"&&g.OnRoad)Box(0,412,1280,193,"0E20283B");
            if(g.LiveScore)StreetArena(g);
            BeginField(g);
            if(g.OnRoad)DrawRoadCharacters(g);
            if(g.Chapter==11)CartRoad(g);
            if(g.Chapter==12)Quarry(g);
            if(g.Id==SliceFlow.Shawarma)ShawarmaCover();
            if(g.Chapter>=11&&holding){DrawFixtures(g);worldEnd=marks.Count;return;}
            RestoreWorld(g);
            if(!g.FieldAction){Box(0,622,1280,98,Black);Box(0,622,1280,4,Gold);
                Box(0,20,105,44,Red,g.Id,22);}
            if(g.OnRoad){
                if(g.Chapter>=11){
                    DrawFixtures(g);
                    foreach(var deck in g.ActiveCanopies)
                        if(deck.Right>g.CameraX-60&&deck.Left<g.CameraX+1340)DrawCanopy(g,deck);
                    if(g.Chapter==11)CartRace(g);
                    else{
                        Fungus(g);LineFight(g);
                        Box(105,20,300,44,Black,LastPlace(g),17);
                        Box(440,20,400,44,Black,g.LastObjective,20,Gold);
                    }
                }else{
                    var shawarma=g.ShawarmaFight&&g.Enemies.Length==1?g.Enemies[0]:null;
                    if(shawarma!=null)ShawarmaAttackPrint(g,shawarma);
                    foreach(var roof in g.ActiveCanopies)
                        if(roof.Right>g.CameraX-60&&roof.Left<g.CameraX+1340)DrawCanopy(g,roof);
                    Route(g);
                    if(shawarma!=null)ShawarmaMeter(g,shawarma);
                    else if(!holding&&g.Enemies.Length==1)LastGroundPreview(g,g.Enemies[0]);
                }
                return;
            }
            if(g.Chapter<11)castStart=marks.Count;
            LastStory(g);
            Box(26,644,858,53,null,LastPlace(g),20,Gold);
        }

        void LastActor(SliceGame g,SliceGame.Foe e,float x,bool flip){
            float hop=(float)Math.Abs(Math.Sin(e.Travel*.046))*8;
            switch(e.Kind){
                case LastKind.Dumpling:NorthActor(0,x,e.Foot,e.MaxHealth==2?93:122,flip);break;
                case LastKind.Lizard:NorthActor(1,x,e.Foot-hop,213,flip);break;
                case LastKind.King:case LastKind.Chief:LastGroundBoss(g,e,x,flip);break;
                case LastKind.Shawarma:ShawarmaActor(g,e,x);break;
                case LastKind.Hood:
                    if(g.Chapter==10)LastHoodActor(e,x,hop,flip);
                    else NorthActor(3,x,e.Foot-hop,179,flip);
                    break;
            }
        }

        void ShawarmaCover(){
            Box(1098,194,158,208,Black);
            Box(1104,200,146,196,Cream);
            Box(1107,205,140,36,null,"ИСКРИЯ",22,Red);
            Art("iskria",1177,390,140,width:140);
        }

        // Row 1: feet planted / striding. Row 2: lift, kick, defeat.
        void FeastPose(int pose,float x,float floor,float height,bool right=false){
            int u=pose%3*512,v=pose/3*512;
            float pivot=pose==4?303:pose==3?272:256;
            float sole=pose==0?493:pose==5?487:497;
            float size=height*512/484;
            Art("feast326",x+(256-pivot)*size/512*(right?-1:1),floor+(512-sole)*size/512,
                size,u,v,u+512,v+512,right);
        }

        void ShawarmaActor(SliceGame g,SliceGame.Foe e,float x){
            float warning=e.LockedPhase==0?0:Unit(1-e.Cooldown/SliceGame.ShawarmaWarning);
            float squash=g.ShawarmaWon?Unit(1-g.Closing/SliceGame.FinishTime)*.44f:warning*.055f;
            float recoil=Unit(e.HitPulse/.14f);
            ContactShadow(x,316);
            int stride=(int)(g.Time*5)%4;
            int pose=g.ShawarmaWon?5:g.ShawarmaImpact>0?4:warning>.15f?3:stride==1?1:stride==3?2:0;
            bool right=g.WorldX>e.World;
            float sway=pose==1?-12:pose==2?9:0;
            FeastPose(pose,x+(right?-sway:sway),612-6*recoil,SliceGame.ShawarmaHeight*(1-squash),right);
            // The musicians remain visible beside the boots on the far side of the table.
            Art("plate",x+(right?-212:212),619,76,width:199);
            if(!g.ShawarmaWon&&recoil>0)ShowFragments(x,383+g.CameraLift,1-recoil,Gold,5);
        }

        void ShawarmaAttackPrint(SliceGame g,SliceGame.Foe e){
            if(g.ShawarmaWon)return;
            bool impact=g.ShawarmaImpact>0;
            int phase=impact?e.LastVolleyPhase:e.LockedPhase;
            bool columns=impact?g.ShawarmaColumns:SliceGame.ShawarmaColumnAttack(e);
            if(phase==0)return;
            if(impact&&!columns)SauceSplash(e.World-g.CameraX,1-g.ShawarmaImpact/SliceGame.ShawarmaImpactTime);
            if(!columns){
                if(!impact){
                    float x=e.World-g.CameraX;
                    float charge=Unit(1-e.Cooldown/SliceGame.ShawarmaWarning);
                    Box(x-207,596,414,23,"97312498");
                    Box(x-207,615,414*charge,4,Gold);
                }
                return;
            }
            int side=phase==3?1:0;
            float half=SliceGame.ShawarmaLaneWidth(phase);
            for(int i=-side;i<=side;i++){
                float x=SliceGame.ShawarmaLaneX(e,i)-g.CameraX;
                if(impact)SauceSplash(x,1-g.ShawarmaImpact/SliceGame.ShawarmaImpactTime);
                Box(x-half,167,2*half,453,impact?"B52F36A0":"B52F3640");
                Box(x-half,601,2*half,17,impact?Red:Gold);
                if(!impact)Box(x-half,616,2*half*Unit(1-e.Cooldown/SliceGame.ShawarmaWarning),4,Red);
            }
        }

        void ShawarmaMeter(SliceGame g,SliceGame.Foe e){
            int phase=e.Health==0?4:SliceGame.LastBossPhase(e);
            string label=phase switch{
                1=>"ВОЛНА",2=>"КРАСНЫЙ СОУС",3=>"ДВОЙНАЯ ПОДАЧА",_=>"ПОВЕРЖЕНА"
            };
            Box(400,82,480,71,Black);
            Box(408,84,464,28,null,"БОЛЬШАЯ ШАУРМА",22,Gold);
            Box(408,114,464,11,"50332D");
            Box(408,114,464*Unit(e.Health/(float)e.MaxHealth),11,e.HitPulse>0?Cream:Red);
            for(int i=1;i<=2;i++)Box(408+464*i/3f,114,2,11,Black);
            Box(408,127,464,22,null,label+"   "+e.Health+" / "+e.MaxHealth,16,Gold);
            if(g.Lost||g.ShawarmaWon)return;
            if(e.LockedPhase!=0){
                string hint=SliceGame.ShawarmaColumnAttack(e)?"Выйдите из красной зоны":"Перепрыгните волну";
                Box(456,156,368,27,Black,hint,17,Cream);
                Box(456,184,368,3,"50332D");
                Box(456,184,368*Unit(1-e.Cooldown/SliceGame.ShawarmaWarning),3,Gold);
            }
            else if(e.Volley>0&&g.ShawarmaImpact<=0)ShawarmaNextVolley(e);
        }

        void ShawarmaNextVolley(SliceGame.Foe e){
            int phase=SliceGame.LastBossPhase(e);
            float charge=Unit((2.8f-e.Cooldown)/(2.8f-SliceGame.ShawarmaWarning));
            Box(566,155,148,34,Black);
            if(SliceGame.ShawarmaNextColumns(e)){
                int side=phase==3?1:0;
                for(int i=-side;i<=side;i++){
                    float x=640+32*i,tip=174+7*charge;
                    Stroke(x,161,x,tip,4,"EB795F");
                    Stroke(x-7,tip-6,x,tip,3,"EB795F");
                    Stroke(x+7,tip-6,x,tip,3,"EB795F");
                }
            }else{
                for(int dir=-1;dir<=1;dir+=2)
                    for(int i=0;i<(phase==3?2:1);i++){
                        float x=640+dir*(15+18*i+18*charge);
                        Stroke(x-8*dir,164,x,171,4,Gold);
                        Stroke(x,171,x-8*dir,178,4,Gold);
                    }
            }
            Box(566,189,148*charge,2,Gold);
        }
        void LastHoodActor(SliceGame.Foe e,float x,float hop,bool flip){
            float warning=e.Health>0?Unit(e.Windup/SliceGame.HoodWindup):0;
            float release=LastRelease(e,SliceGame.HoodReload+.13f*e.HoodPose,.14f);
            float dir=e.Direction;
            float bodyX=warning>0?x-dir*(4+7*(1-warning)):x;
            float foot=warning>0||release>0?e.Foot:e.Foot-hop;
            if(e.SeedGear>0){
                var (a,crop,c,h)=e.SeedGear switch{1=>(8,284,493,178),2=>(494,130,965,218),_=>(965,382,1536,145)};
                float kick=e.SeedsLeft>0?Unit(e.SeedClock/.094f):release;
                Art("hood366",bodyX-dir*6*kick,foot,h,a,crop,c,890,flip);
                TiltPrint(dir*(4*kick-3*warning),.5f,.95f);
                if(warning>0){
                    float sy=foot-(e.SeedGear==3?148:126);
                    for(int i=-1;i<=1;i++)Stroke(x+dir*70,sy,x+dir*(94+warning*18),sy+i*14,4,Gold);
                    if(e.SeedGear==3)Stroke(x+dir*66,sy,x+dir*1080,sy,2,"F24B45AC");
                }
                if(e.SeedsLeft>0){
                    float shell=(9-e.SeedsLeft)+kick;
                    Stroke(x-dir*(30+shell*9),foot-109-shell*4,x-dir*(36+shell*9),foot-104-shell*4,5,Gold);
                    if(kick>.48f)Burst(x+dir*72,foot-122,20*kick,false);
                }
                return;
            }
            float compression=warning>0?4*(1-warning):e.HoodPose*5;
            float lean=warning>0?dir*(-5+5*warning):release>0?dir*3:dir*(e.HoodPose-1)*3;
            int pose=e.Health<=0?0:e.Hop>0?3:warning>0||release>0?2:
                e.AdvanceSpeed>8?(int)(e.Travel/41)%2:0;
            var (l,t,r,b)=pose switch{
                1=>(840,20,1412,494),2=>(145,532,637,1011),
                3=>(858,514,1429,962),_=>(224,14,589,495)
            };
            // The attack pose has a wider arm silhouette; keep its mouth at the seed socket.
            if(pose==2)bodyX-=dir*9;
            bool alternate=e.HoodPose==1;
            if(alternate)(l,t,r,b)=pose switch{
                1=>(836,18,1411,489),2=>(140,529,618,1015),
                3=>(857,517,1419,963),_=>(212,8,588,496)
            };
            Art(alternate?"hoodalt":"hoodmove",bodyX,foot+3,179-compression,l,t,r,b,flip);
            TiltPrint(lean,.5f,.95f);
            float mouthX=x+(bodyX-x+dir*SliceGame.HoodMouthOffset)*e.Scale;
            float mouthY=foot-SliceGame.HoodMouthHeight*e.Scale;
            if(warning>0){
                float reach=15+11*warning;
                // The puffed cheeks are part of the printed pose; only the warning strokes animate.
                Stroke(mouthX,mouthY,mouthX+dir*9,mouthY,3,Cream);
                Stroke(mouthX+dir*11,mouthY-5,mouthX+dir*reach,mouthY-12,3,Gold);
                Stroke(mouthX+dir*11,mouthY+5,mouthX+dir*reach,mouthY+12,3,Gold);
            }else if(release>0){
                Stroke(mouthX,mouthY,mouthX+dir*(9+14*release),mouthY,2+3*release,Cream);
            }
        }
        float LastWarning(SliceGame g,SliceGame.Foe e)
            =>g.LastBossPreparing(e)?Unit(1-e.Cooldown/SliceGame.LastBossWindup):0;
        float LastRelease(SliceGame.Foe e,float period,float duration)
            =>e.Active&&e.Health>0&&e.Cooldown<=period?Unit(1-(period-e.Cooldown)/duration):0;

        void LastGroundBoss(SliceGame g,SliceGame.Foe e,float x,bool flip){
            bool king=e.Kind==LastKind.King;
            if(e.Health<=0){
                NorthActor(king?2:4,x,e.Foot,king?450:311,flip);
                return;
            }
            float warning=LastWarning(g,e);
            float release=g.WaitingForLastLine(e)?0:LastRelease(e,e.AttackPeriod,king?.29f:.23f);
            int phase=release>0?e.LastVolleyPhase:SliceGame.LastBossPhase(e);
            float recoil=Unit(e.Stagger/.15f);
            float dir=e.Direction;
            float foot=e.Foot;
            if(release>0){
                float sweep=1-release;
                for(int i=0;i<3;i++){
                    float px=x+dir*(55+24*i+sweep*39);
                    float py=king?foot-29-i*5:phase==3?551+i*10:493-i*(phase==2?21:8);
                    Stroke(px,py,px+dir*(12+19*release),py-(king?6:11),2+3*release,king?Gold:"85D5BD");
                }
            }
            // Hold the feet on the floor when pursuit stops. Settle the recoil on a damped spring.
            float stride=(float)Math.Sin(e.Travel*.046f);
            float step=g.WaitingForLastLine(e)?0:Unit(e.AdvanceSpeed/210)*(1-recoil);
            float kick=recoil*recoil*(float)Math.Cos((1-recoil)*8.5f);
            float load=PrintFightEase(warning);
            var strike=e.CloseStrike;
            float windup=strike.Lead>0?PrintFightEase(1-strike.Lead/BossStrike.Windup):0;
            float lunge=strike.Recover/BossStrike.Recovery;
            float bodyX=x+dir*((king?-19:-12)*load+(king?28:17)*release-15*kick);
            bodyX+=strike.Direction*(24*lunge-18*windup);
            float bodyFoot=foot-step*(king?3:6)*Math.Abs(stride)-5*release;
            float compression=king?(phase==3?23:12):(phase==3?18:9);
            float height=(king?450:311)-compression*load+4*release-5*kick;
            ContactShadow(x,king?203:185);
            NorthActor(king?2:4,bodyX,bodyFoot,height,flip);
            float lean=king?(phase==3?4.6f:2.8f):(phase==2?1.5f:3.7f);
            TiltPrint(dir*(4.4f*release-lean*load-2.6f*kick+step*stride*1.1f)+
                strike.Direction*(12*lunge-10*windup),.5f,.98f);
            CloseStrikeLimb(strike,g.CameraX,bodyX+strike.Direction*(king?45:24),
                bodyFoot-(king?110:157),612,king,king?"9C7940":"719E89");
            if(!king&&load>.04f){
                float cheek=bodyX+dir*(64+6*load);
                float y=bodyFoot-height*.74f;
                Stroke(cheek-dir*13,y+4,cheek+dir*2,y+7,2+2*load,"7E422A");
                Stroke(cheek+dir*2,y+7,cheek+dir*10,y,2,"F2C08C");
                for(int i=-1;i<=1;i+=2)
                    Stroke(cheek+dir*20,y+i*7,cheek+dir*(26+13*load),y+i*(11+7*load),2,Sun);
            }
        }
        void LastGroundPreview(SliceGame g,SliceGame.Foe e){
            if(e.Health<=0||(e.Kind!=LastKind.King&&e.Kind!=LastKind.Chief))return;
            CloseStrikeLane(e.CloseStrike,g.CameraX,612);
            float warning=LastWarning(g,e);
            if(warning<=0)return;
            if(e.Kind==LastKind.Chief){
                ChiefPreview(g,e,warning);
                return;
            }

            int phase=e.LockedPhase,dir=e.Direction;
            int half=SliceGame.LastHazardHalfWidth(0);
            for(int i=0;i<e.KingWaves;i++){
                float px=SliceGame.KingWaveX(e,i)-g.CameraX;
                Box(px-half,591,2*half,8,"5C3125CC");
                for(int j=0;j<3;j++){
                    float tip=px+dir*(17*j+12*warning);
                    Stroke(tip-11*dir,568,tip,579,3,Gold);
                    Stroke(tip,579,tip-11*dir,590,3,Cream);
                }
            }
            for(int i=0;i<e.KingDrops;i++){
                float px=e.DropX(i,phase)-g.CameraX;
                // The lane stays lit until release. A separate descending cut reads as falling stone.
                Box(px-half,606,2*half,6,"482C25E0");
                Box(px-half,607,2*half*warning,3,Gold);
                float tip=524+42*warning;
                if(phase==2)tip-=9*i;
                Stroke(px-9,tip-10,px,tip,4,Cream);
                Stroke(px,tip,px+9,tip-10,4,Cream);
                Stroke(px,tip-4,px,tip-24,2,Gold);
            }
        }

        void ChiefPreview(SliceGame g,SliceGame.Foe e,float warning){
            for(int i=0;i<e.ChiefShots;i++){
                var shot=g.ChiefShot(e,i);
                float from=shot.x-g.CameraX;
                float lead=.07f+.11f*warning;
                float tip=from+shot.dx*lead;
                float y=LastPathY(shot.y,shot.dy,shot.gravity,lead);
                Stroke(from,shot.y,tip,y,shot.kind==3?6:4,"173730");
                Stroke(from,shot.y-1,tip,y-1,2,"85D5BD");
                if(shot.bounces==0)continue;
                float time=((float)Math.Sqrt(shot.dy*shot.dy+2*shot.gravity*(600-shot.y))-shot.dy)/shot.gravity;
                float bounce=from+shot.dx*time;
                if(bounce<0||bounce>1280)continue;
                Stroke(bounce-11,593,bounce,601,3,Cream);
                Stroke(bounce,601,bounce+11,593,3,"85D5BD");
            }
        }

        void LastBossReadout(SliceGame g,SliceGame.Foe e,string color){
            if(!g.LastBossPreparing(e))return;
            int phase=e.LockedPhase;
            string line=(e.Kind,phase) switch{
                (LastKind.King,1)=>"ВОЛНА И КАМНИ",
                (LastKind.King,2)=>"ВОЛНА И КОСОЙ ОБВАЛ",
                (LastKind.King,_)=>"W   /   ДВЕ ВОЛНЫ",
                (LastKind.Chief,1)=>"S   /   ЦЕПОЧКА СЕМЕЧЕК",
                (LastKind.Chief,2)=>"S   /   ВЕЕР СЕМЕЧЕК",
                (LastKind.Chief,_)=>"S   /   РИКОШЕТЫ",
                (LastKind.Medusa,1)=>"БРОСОК ПО НИЗКОЙ ДУГЕ",
                (LastKind.Medusa,2)=>"БРОСОК ПО ВЫСОКОЙ ДУГЕ",
                (LastKind.Medusa,_)=>"W   /   ПРЫЖОК ЧЕРЕЗ ЗАНОС",
                _=>""
            };
            Box(456,156,368,27,Black,line,16,Cream);
            Box(456,183,368,3,"50332D");
            Box(456,183,368*LastWarning(g,e),3,color);
        }

        void LastBar(SliceGame.Foe e){
            string name=e.Kind==LastKind.King?"ЯЩЕРОГОЛОВЫЙ":e.Kind==LastKind.Chief?"ГОПНИК":"МЕДУЗА-ГОРГОНА";
            Box(425,96,430,51,Black);
            Box(432,97,414,32,null,name,19,Gold);
            float health=Unit(e.Health/(float)Math.Max(1,e.MaxHealth));
            for(int i=0;i<3;i++){
                float x=432+139*i;
                float fill=136*Unit(3*health-i);
                Box(x,132,136,9,"50332D");
                if(fill>0)Box(x,132,fill,9,e.Stagger>.09f?Cream:i==0?"BF533D":i==1?Red:"DC7453");
            }
        }
        void LastEffects(SliceGame g){
            foreach(var p in g.Hazards){
                float x=p.x-g.CameraX,y=p.y;
                if(x< -220||x>1500)continue;
                switch(p.kind){
                    case 0:
                        float dir=Math.Sign(p.dx);
                        for(int i=0;i<4;i++){
                            float px=x-dir*i*22;
                            float rise=(42-i*8)*(1+.18f*(float)Math.Sin(p.age*20-i));
                            Stroke(px-dir*16,y+22,px+dir*9,y-rise,9-i,"6E3927");
                            Stroke(px+dir*9,y-rise,px+dir*20,y+4,6-i,i==0?Cream:Gold);
                            Stroke(px-dir*22,y+21,px-dir*8,y+18,3,"C38957B8");
                        }
                        break;
                    case 1:
                        float drop=Unit((y-195)/405);
                        Box(x-10-25*drop,607,20+50*drop,5,"482C25A8");
                        if(y< -52)break;
                        for(int i=1;i<=3;i++){
                            float px=x-26+i*13;
                            Stroke(px,y-12,px,y-20-Math.Min(38,p.dy*.12f)+i*4,2,"EDD4A38C");
                        }
                        float landing=Unit((y-568)/43);
                        if(landing>0){
                            for(int i=-1;i<=1;i+=2)
                                Stroke(x+i*23,608,x+i*(33+18*landing),608-15*landing,3,Gold);
                        }
                        NorthActor(0,x,y+34-13*landing,68-15*landing);
                        break;
                    case 2:case 3:
                        if(p.hoodSeed||g.FightShow==ShowFight.Chief){
                            LastSeed(p,x,y);
                            break;
                        }
                        float s=p.kind==2?1:2.6f;
                        Cutout(x-19*s,y-9*s,38*s,18*s,Black,0,8*s,26*s,0,38*s,10*s,28*s,18*s);
                        Stroke(x-13*s,y,x+12*s,y-3*s,2*s,Cream);break;
                    case 4:LastMedusaShot(p,x,y);break;
                    case SliceGame.ShawarmaWave:
                        float sign=Math.Sign(p.dx);
                        for(int i=0;i<4;i++){
                            float px=x-sign*i*18;
                            Stroke(px-sign*20,y+26,px+sign*11,y-7+i*5,9-i,Red);
                            Stroke(px+sign*11,y-7+i*5,px+sign*23,y+18,5-i,Gold);
                        }
                        break;
                    case SliceGame.CartSkid:
                        if(g.Id=="11.06"){
                            MedusaSkidWake(p,x,y);
                            RubberShot(x,y,4,MedusaSkidInk);
                            break;
                        }
                        float spread=Unit(p.age*4);
                        Stroke(x+18,y+10,x+52+60*spread,y+13,4-2*spread,"54342FA6");
                        for(int i=0;i<3;i++){
                            float px=x+26+i*13+(31+i*15)*spread;
                            float py=y+8-(14+i*6)*spread*(2-spread);
                            Stroke(px,py,px+16-9*spread,py-4,2,i==0?"CF719D":"DDB379B8");
                        }
                        break;
                }
            }
        }

        void LastSeed(SliceGame.Hazard p,float x,float y){
            bool large=p.kind==3;
            if(p.load==2){
                Art("hood366",0,0,45,754,130,1000,325);Anchor(.5f,.5f,x,y,p.age*380);return;
            }
            float radius=large?47:p.load==1?13:p.load==3?27:p.hoodSeed?20:18;
            float dir=Math.Sign(p.dx);
            // End the wake at the bounce rather than extending it through the road.
            float wake=Math.Min(.09f,p.age);
            bool risingFromBounce=p.gravity>0&&p.bounces==0&&y>=580&&p.dy<0;
            if(risingFromBounce)wake=Math.Min(wake,Math.Max(0,(p.dy+215)/p.gravity));
            if(wake>0)Stroke(x,y,x-p.dx*wake,y-p.dy*wake+.5f*p.gravity*wake*wake,large?6:3,p.hoodSeed?Gold:"90BBA58C");
            float angle=(float)Math.Atan2(p.dy,Math.Abs(p.dx))+.32f*(float)Math.Sin(p.age*22);
            float ax=radius*(float)Math.Cos(angle)*dir,ay=radius*(float)Math.Sin(angle);
            float bx=-ay*.36f,by=ax*.36f;
            Cutout(x-radius,y-radius,2*radius,2*radius,Black,
                radius-ax,radius-ay,radius+bx,radius+by,
                radius+ax,radius+ay,radius-bx,radius-by);
            Stroke(x-ax*.68f,y-ay*.68f,x+ax*.64f-bx*.28f,y+ay*.64f-by*.28f,large?5:p.hoodSeed?3:2,Cream);
            if(p.hoodSeed){
                float edgeX=x-bx*.82f,edgeY=y-by*.82f;
                Stroke(edgeX-ax*.29f,edgeY-ay*.29f,edgeX+ax*.61f,edgeY+ay*.61f,2,"F8E9AC");
            }
            if(risingFromBounce&&wake<.09f){
                float groundX=x-p.dx*wake;
                Stroke(groundX-9,603,groundX-14-55*wake,603-38*wake,2,Gold);
                Stroke(groundX+9,603,groundX+14+55*wake,603-38*wake,2,Gold);
            }
        }

        const float MedusaHighArcSpeed=-515f;
        const string MedusaArcInk="F19EB7", MedusaHighArcInk="F1C06F", MedusaSkidInk="C2D9A5";
        const string MedusaRamInk="FF8055";

        void MedusaRamWarning(SliceGame g,float cartX,bool danger){
            float start=cartX-45;
            float end=Math.Min(start-22,Math.Max(g.X,start-192));
            Stroke(start,548,end,548,11,"532424");
            Stroke(start,548,end,548,3,danger?Cream:MedusaRamInk);
            for(int i=0;i<3;i++){
                float x=end+i*(start-end)/3;
                Stroke(x+13,537,x,548,4,MedusaRamInk);
                Stroke(x,548,x+13,559,4,MedusaRamInk);
            }
        }

        static float LastPathY(float y,float dy,float gravity,float t)
            =>y+(dy+.5f*gravity*t)*t;

        void MedusaWarning(SliceGame g,SliceGame.Foe e,int phase,float warning){
            // LastEnemy follows the player at launch. Forecast the orbit at release
            // from the player's current world position and project with this frame's camera.
            float world=g.WorldX+SliceGame.CartOrbit(phase,g.Time+e.Cooldown);
            var (x,y,dx,dy,gravity)=SliceGame.CartAttack(phase,world);
            x-=g.CameraX;
            // LastStep only tests for hits up to y=614 even with the cart on the road.
            float end=phase==3?3.2f:((float)Math.Sqrt(dy*dy+2*gravity*(614-y))-dy)/gravity;
            // Cart travel changes the world-space launch point. The dashes show the
            // forecast from the current position, and solid ink is reserved for live shots.
            string ink=phase==1?MedusaArcInk:phase==2?MedusaHighArcInk:MedusaSkidInk;
            float pitch=phase==3?.105f:.14f;
            for(float t=0;t<end;t+=pitch){
                float px=x+dx*t;
                if(px< -12)break;
                float next=Math.Min(end,t+pitch*(.35f+.34f*warning));
                float qx=x+dx*next;
                if(qx>1292||px-qx<2)continue;
                float py=LastPathY(y,dy,gravity,t),qy=LastPathY(y,dy,gravity,next);
                Stroke(px,py,qx,qy,4+2*warning,"43283B");
                Stroke(px,py-1,qx,qy-1,1.5f+warning,ink);
                if(phase==2)Stroke(px-4,py+4,qx,qy+4,2,ink);
                if(phase==3)Stroke(qx+4,qy-8,qx,qy,2+warning,ink);
            }
        }

        void MedusaSplinters(float x,float y,float age,float spread,string ink){
            float edge=1-age;
            for(int i=0;i<7;i++){
                float fan=(i-3)/3f;
                float px=x+spread*fan*(.23f+age);
                float py=y+spread*(.1f+i%3*.15f-age*(.4f+i%2*.55f));
                float length=(5+i%3*3)*edge;
                Stroke(px,py,px+fan*length,py-length,1+3*edge,"43283B");
                if(edge>.23f)Stroke(px+1,py-1,px+1+fan*length*.62f,py-1-length*.62f,1.5f,ink);
            }
        }

        void LastMedusaShot(SliceGame.Hazard p,float x,float y){
            bool high=p.dx==MedusaHighArcSpeed;
            string ink=high?MedusaHighArcInk:MedusaArcInk;
            if(p.age<.23f)
                MedusaSplinters(x-p.dx*p.age,high?402:388,p.age/.23f,26,ink);
            for(int i=1;i<=5;i++){
                float t=i*.035f;
                if(t>p.age)break;
                float px=x-p.dx*t,py=LastPathY(y,p.dy,p.gravity,-t);
                float chip=10-i;
                float lift=i*(high?-3f:2f);
                Stroke(px-3,py+lift,px+chip,py+lift-3,5-i*.65f,"732853AC");
                if(i<=3)Stroke(px,py+lift-1,px+chip*.65f,py+lift-3,2,ink);
            }
            float tilt=Unit(.5f+p.dy/650)*32-16;
            RubberShot(x,y,tilt,ink);
        }

        // Axis follows the velocity. The rounded tip leads and the suction cup trails.
        void RubberShot(float x,float y,float tilt,string ink){
            float a=(float)Math.Atan2(-tilt,23),u=(float)Math.Cos(a),v=(float)Math.Sin(a);
            void Bar(float l,float t,float r,float b,float w,string col){
                // Stroke pivots on the corner, so centre its thickness on the axis.
                float dx=u*(r-l)-v*(b-t),dy=v*(r-l)+u*(b-t);
                float half=w*.5f/(float)Math.Sqrt(dx*dx+dy*dy);
                float px=x+u*l-v*t+dy*half,py=y+v*l+u*t-dx*half;
                Stroke(px,py,px+dx,py+dy,w,col);
            }
            const string line="391630";
            Bar(-26,0,28,0,20,line);
            Bar(-30,0,-24,0,15,line);
            Bar(-33,0,-28,0,9,line);
            Bar(-24,0,-11,0,25,line);
            Bar(16,-12,16,12,11,line);
            Bar(25,-17,25,17,10,line);
            Bar(-11,0,24,0,14,ink);
            Bar(25,-14,25,14,5,ink);
            Bar(-28,0,-14,0,13,"EB5996");
            Bar(-30,0,-27,0,7,"EB5996");
            Bar(-23,0,-14,0,19,"EB5996");
            Bar(-25,-4,-18,-6,3,Cream);
            Bar(-8,-4,12,-4,2,Cream);
            Bar(16,-9,16,9,5,"DA5994");
        }

        void MedusaSkidWake(SliceGame.Hazard p,float x,float y){
            if(p.age<.23f)
                MedusaSplinters(x-p.dx*p.age,y,p.age/.23f,26,MedusaSkidInk);
            for(int i=1;i<=5;i++){
                float t=i*.044f;
                if(t>p.age)break;
                float px=x-p.dx*t;
                if(px>1300)break;
                float py=y+8-i%2*4;
                Stroke(px-7,py,px+16-i,py+3,5-i*.65f,"54342FA6");
                Stroke(px,py-2,px+13-i*2,py-6-i*2,3-i*.36f,MedusaSkidInk);
            }
        }
        const int CartWheelRadius=31;
        const float CartWheelInset=31f, CartAxleLift=46f;
        const float CartTireLine=612-CartAxleLift+CartWheelRadius;

        void CartRoad(SliceGame g){
            float speed=Unit(g.CartSpeed);
            // Two continuous ruts along the far ridge, beneath the boss wheels.
            Box(0,529,1280,16,"50331FD1");
            Box(0,530,1280,3,"B5804B");
            Box(0,536,1280,2,"DFA858");
            Box(0,545,1280,77,"583C2A47");
            for(int lane=0;lane<2;lane++){
                bool near=lane==1;
                float scroll=(g.CameraX+g.CartScroll)*(near?1f:.73f);
                float span=near?76+84*speed:102;
                for(int i=0;i<5;i++){
                    float end=VistaWrap(i*300-scroll,1500)-10;
                    float y=(near?CartTireLine:538)+i%3*3;
                    float start=end-span-i%2*18;
                    if(end<=0||start>=1280)continue;
                    Stroke(start,y,end,y+(near?3:1),near?4:2,near?"68452BC9":"73684DAB");
                }
            }

            float post=VistaWrap(1130-g.CartDistance*.56f,1510)-104;
            if(!g.OnRoad||post< -58||post>1310)return;
            Cutout(post-30,480,88,49,"514332BB",0,46,19,17,51,0,83,24,88,49);
            Stroke(post+6,492,post+9,435,7,"453329");
            Stroke(post-6,446,post+23,444,4,"9A7954");
        }

        void CartContact(SliceGame g,float speed){
            float x=g.X-CartWheelInset, y=CartTireLine+2;
            float lift=Unit(g.Height/150f);
            float reach=24-12*lift;
            Stroke(x-reach-12,y,x+reach,y+1,6-3*lift,g.Height>12?"51352773":"482C25C9");
            if(g.Height>0)return;

            float landing=Unit(g.CartLanding);
            if(landing>0){
                float age=1-landing;
                float rise=(8+52*age*landing)*landing;
                float length=(26+44*age)*landing;
                for(int dir=-1;dir<=1;dir+=2){
                    float root=x+dir*(10+38*age);
                    Stroke(root,y-2,root+dir*length,y-2-rise,1+6*landing,
                        landing>.3f?"D9A265D9":"C08B527A");
                }
                return;
            }

            if(speed<=.12f)return;
            for(int i=0;i<2;i++){
                float t=VistaWrap(g.CartDistance/105f+i*.5f,1f);
                float px=x-13-(26+56*speed)*t;
                float py=y-2-(3+15*speed)*t*(2-t);
                Stroke(px,py,px-(9+24*speed)*(1-t),py-3,1+4*speed*(1-t),
                    i==0?"D6A46AB8":"A16C459E");
            }
        }

        void CartRamWake(float x,float foot,float speed){
            float length=84+52*speed;
            Cutout(x+36,foot-53,length,23,"8F4430E0",0,16,length,0,length*.77f,14,9,23);
            Stroke(x+52,foot-34,x+27+length,foot-50,3,"F0BD76");
        }
        void Chariot(float x,float foot,bool green,float phase,float distance,bool pull=true,bool ram=false,SliceGame rider=null){
            bool airborne=foot<608;
            if(pull){
                // Reins and shoe shadows stay behind the actors and weapons.
                for(int i=1;i>=0;i--){
                    int frame=RaceFrame(distance,i,airborne);
                    float a=x+144+149*i,b=foot-2-i*6;
                    var grip=RacerHand(frame,a,b);
                    Stroke(x+37,foot-62,grip.x,grip.y,6,"351D18");
                    Stroke(x+37,foot-62,grip.x,grip.y,2,"D69849");
                    if(!airborne&&(frame&1)!=0){
                        float shoe=a-10;
                        Stroke(shoe-28,b,shoe+19,b,5,"482C25AB");
                        Stroke(shoe-32,b-2,shoe-46,b-7,3,"F2C97F");
                    }
                }
            }
            if(green)NorthActor(5,x-8,foot-72+3*(float)Math.Sin(phase),210);
            else if(rider!=null)CartRider(rider,foot);
            else MoldAt(x-16,foot-58,212);
            if(!green&&ram){
                Stroke(x+5,foot-196,x+123,foot-267,5,Black);
                Stroke(x+123,foot-267,x+270,foot-208,4,Black);
            }
            int l=green?628:1;
            Art("caravan",x,foot,155,l,683,l+625,1248);
            Wheels(x-CartWheelInset,foot-CartAxleLift,distance/CartWheelRadius,1,CartWheelRadius);
            // The runners are in the near lane. The long weapon passes behind them.
            if(pull)for(int i=1;i>=0;i--)
                Racer(i,RaceFrame(distance,i,airborne),x+144+149*i,foot-2-i*6);
        }
        void MedusaCart(SliceGame g,SliceGame.Foe e,float x,float warning,float contact){
            bool waiting=g.WaitingForLastLine(e);
            float release=waiting?0:LastRelease(e,e.AttackPeriod,.23f);
            int phase=release>0?e.LastVolleyPhase:SliceGame.LastBossPhase(e);
            float recoil=Unit(e.Stagger/.15f);
            float load=PrintFightEase(warning);
            float kick=recoil*recoil*(float)Math.Cos((1-recoil)*8.5f);
            float distance=e.World+g.CartScroll;
            float roll=distance*.024f;
            float foot=532+4*(float)Math.Sin(roll*1.7f)+(phase==2?-8:8)*load-9*release+9*kick;
            float cartX=x+(phase==3?22:12)*load-21*release+29*kick;
            float axle=cartX-CartWheelInset;
            bool danger=!waiting&&g.MedusaContactRisk(e,g.WorldX);
            bool closing=!waiting&&g.MedusaClosing(e);
            if(danger||closing)MedusaRamWarning(g,x,danger);
            // The oncoming chariot runs on the far lane, above the player's track.
            Stroke(cartX-138,539,cartX+120,539,10,"291B19A9");
            if(!g.LightEffects)InkEffect(3,axle+47,544,145,54,.47f);
            Stroke(axle-26,foot,axle+24,foot+2,danger?7:5,danger||closing?MedusaRamInk:"384638B8");
            if(release>0||recoil>0||danger||closing)
                Stroke(axle+7,foot,axle+55+35*recoil,foot+3,3,danger||closing?Gold:"88996BC4");
            Chariot(cartX,foot,true,roll,distance,false);
            if(phase==3&&load>0)
                Stroke(axle-17,foot-3,axle+25+34*load,foot+1,3,MedusaSkidInk);
            if(contact>0){
                for(int i=0;i<5;i++){
                    float edge=axle-29+i*10;
                    Stroke(edge,foot-38,edge-11-i*2,foot-63+i*9,2+2*contact,i%2==0?Cream:Gold);
                }
            }
            if(recoil>0){
                if(recoil>.48f){
                    Stroke(cartX-72,foot-122,cartX-38,foot-136,6*recoil,Cream);
                    Stroke(cartX-65,foot-102,cartX-24,foot-127,4*recoil,Gold);
                }
                MedusaSplinters(cartX-52,foot-116,1-recoil,75,Cream);
            }
        }
        void CartRider(SliceGame g,float foot){
            bool left=g.Facing<0;
            int d=g.Facing;
            float x=g.X;
            MoldAt(x-16*d,foot-58,212,left);
            var hand=Socket(marks[marks.Count-1],(1477f-1050)/500,(472f-5)/860);
            switch(g.Flow.Selected){
                case "mosin":case "obrez":case "pistol":
                    HeldPrint(g,left,foot,hand,1);
                    break;
                case "maxim":
                    double aim=GripTilt(g,left,hand.x,hand.y,foot,1);
                    MaximPrint(hand.x,hand.y,168,85,left,Math.Max(-1.16,Math.Min(1.02,aim)));
                    Tip(MaximTipU,MaximTipV);
                    break;
                case "gas":GasWeapon(hand.x,hand.y,left,110,99);break;
                case "conductor":LauncherPrint(g,hand.x,hand.y);break;
                case "special":SpecialPrint(g,x,foot-58,g.AutoMold?GreenPrint:WarmPrint,false);break;
            }
        }
        void CartRace(SliceGame g){
            float x=g.X;
            foreach(var stone in g.Stones){
                if(stone<=0)continue;
                float px=stone-g.CameraX;
                Cutout(px-47,548,109,66,"3F3027",0,65,21,21,65,0,102,19,109,66);
                Stroke(px-28,570,px+17,551,6,Gold);
            }
            foreach(var e in g.Enemies){
                float ex=e.World-g.CameraX;
                if(e.Kind==LastKind.Medusa){
                    if(e.Health>0){
                        int phase=SliceGame.LastBossPhase(e);
                        float warning=LastWarning(g,e);
                        if(warning>0)MedusaWarning(g,e,phase,warning);
                        if(!g.Visible(e))continue;
                        float contact=g.MoveText=="ТАРАН В БОРТ"?Unit((g.moveTime-.32f)/.17f):0;
                        MedusaCart(g,e,ex,warning,contact);
                        LastBar(e);
                    }else if(e.Fall>0&&g.Visible(e)){
                        MedusaSplinters(ex,509,1-Unit(e.Fall/.82f),118,Cream);
                    }
                }else if(e.Health>0&&g.Visible(e))NorthActor(3,ex,612,168);
            }
            float foot=612-g.Height;
            float speed=Unit(g.CartSpeed);
            if(g.Mist>0)LineFight(g);
            CartContact(g,speed);
            if(g.Ram>.25f)CartRamWake(x,foot,speed);
            Chariot(x,foot,false,g.Time*11,g.CartDistance,rider:g);
            // Shots and obstacle markers must stay legible through the runners.
            LastEffects(g);
            foreach(float stone in g.Stones){
                float ahead=stone-g.WorldX;
                if(stone<=0||ahead<0||ahead>465)continue;
                float px=stone-g.CameraX;
                string ink=ahead<225?Red:Gold;
                Box(px-40,604,80,7,Black);
                Box(px-37,605,74,4,ink);
                for(int sign=-1;sign<=1;sign+=2){
                    Stroke(px+sign*16,538,px,551,8,Black);
                    Stroke(px+sign*16,539,px,552,4,ink);
                }
            }
            Head(x-12,348-g.Height);
            Box(105,20,302,44,Black,LastPlace(g),17);
            Box(430,20,421,44,Black,g.LastObjective,19,Gold);
            if(g.Id=="11.03"&&g.Ram>.2f)Box(x+150,291,142,54,Black,"+ "+(5+(int)g.WorldX/120)+" %",27,Lime);
        }
        void CartHud(SliceGame g){
            Box(0,627,1280,90,Soot,key:"panel");
            Box(0,627,1280,3,Gold);
            Box(0,630,1280,2,DarkBrass);
            Box(0,715,1280,2,DarkBrass);
            Box(13,627,91,90,Gold);
            Art("hudfaces",58,715,86,890,3,1771,884);

            Box(118,639,260,66,"2A231C");
            Box(118,640,260,23,null,"A ТОРМОЗ  /  D РАЗГОН",16,Cream);
            Box(121,665,100,17,null,"СКОРОСТЬ",14,Ivory);
            Box(121,685,100,17,null,"ПРОГРЕСС",14,Ivory);
            Box(226,666,146,15,DarkBrass);
            Box(226,666,146*Unit(g.CartSpeed),15,Leaf);
            Box(226,686,146,15,DarkBrass);
            Box(226,686,146*Unit(g.WorldX/g.Length),15,Gold);

            Box(392,639,142,66,Leaf,key:"jump");
            Box(394,641,138,62,"24352B","W   ПРЫЖОК",18,Cream);

            bool duel=g.Id=="11.06"&&g.Enemies.Length>0&&g.Enemies[0].Health>0;
            bool far=duel&&!g.MedusaInReach, cooling=g.Ram>0;
            bool open=duel&&g.CartOpening>0, strike=open&&!far&&!cooling;
            string label=cooling?"F    ОТКАТ":far?"F    СЛИШКОМ ДАЛЕКО":strike?"F    В БОРТ!":"F    ТАРАН";
            Box(548,639,226,66,strike?Gold:cooling||far?DarkBrass:Red,label,far?15:19,strike?Black:Cream,"fire");
            if(open)Box(553,691,216*Unit(g.CartOpening/SliceGame.CartOpeningTime),4,strike?Black:Gold);
            if(cooling)Box(553,697,216*Unit(1-g.Ram/SliceGame.CartRamDelay),4,Cream);

            string item=HeldName(g);
            Box(788,639,322,37,Brass,key:"switch");
            Box(789,640,320,35,"2A231C");
            Box(795,645,94,25,Gold,"Q / СМЕНА",14,Black);
            Box(893,639,211,37,null,item,19,Cream);
            string use=g.Flow.Selected switch{
                "special"=>g.CanSnap?"ЛКМ  /  УДАР      T  /  КРОКОДИЛ":"ЛКМ  /  УДАР",
                "gas"=>"ЛКМ  /  ОБЛАКО","maxim"=>"ЛКМ  /  ОЧЕРЕДЬ",_=>"ЛКМ  /  ОГОНЬ"
            };
            if(g.MagazineCapacity>0){
                Box(788,678,150,27,"2A231C",$"МАГАЗИН   {g.MagazineRounds} / {g.MagazineCapacity}",14,Ivory);
                Box(942,678,168,27,DarkBrass,key:g.CanReload?"reload":"panel");
                if(g.Reloading)Box(942,678,168*Unit(g.ReloadProgress),27,Leaf);
                Box(942,678,168,27,null,g.Reloading?"Перезарядка":g.CanReload?"TAB / Зарядить":"ЛКМ / Огонь",14,Cream);
            }else Box(788,678,322,27,"2A231C",use,16,Ivory);

            Box(1124,639,143,66,DarkBrass,key:"retry");
            Box(1126,641,139,62,Black,"R  /  СНОВА",18,Gold);
        }
        void Quarry(SliceGame g){
            if(g.Id=="12.01"){
                float x=680-g.CameraX;
                Box(x-262,129,524,74,Black);
                Box(x-259,132,518,68,"63342C","NOSCE TE IPSUM",37,Cream);
            }
            if(!g.OnRoad)return;
            // Each print is carved into a dark block of rock beside the track.
            string[] echoes={"I   1928","II   МОСКВА","III   МГУ","IV   ВОКЗАЛ","V   КРЫША","VI   БИЛЕТ",
                             "VII   ДОСТОИНСТВО","VIII   ГОЛЛАНДИЯ","IX   ИСКРИЯ","X   ХОЗЯИН","XI   ЕЩЁ!"};
            for(int i=0;i<echoes.Length;i++){
                float x=448+i*301-g.CameraX;
                if(x< -250||x>1420)continue;
                float y=246+48*(i%3);
                Box(x-110,y,220,43,"2D1B19D8",echoes[i],17,"E4B480");
                Box(x-108,y+43,216,2,Brass);
                if(i==0)for(int j=0;j<4;j++)Box(x-76-j*12,y+46+j*17,152+24*j,17,"70271D");
                if(i==1)Art("gates",x,y+122,76,width:128);
                if(i==2)Art("future",x,y+122,76,width:128);
                if(i==3)Art("station",x,y+122,76,width:128);
                if(i==4)Art("minitrain",x,y+125,80,width:129);
                if(i==5)Art("inspector",x,y+148,104,width:69);
                if(i==6)Art("snapjaw",x,y+121,67,width:134);
                if(i==7)Art("whitecoat",x,y+146,101,width:67);
                if(i==8)Art("shawarma",x,y+135,96,width:105);
                if(i==9)NorthActor(4,x,y+140,96);
                if(i==10)Wheels(x,y+100,g.Time*3,1,38);
            }
        }

        void TwinWarningLane(SliceGame g){
            bool now=g.MirrorLead<SliceGame.MirrorDodgeLead;
            string color=now?Red:Gold;
            float y=TwinLaneY(g);
            if(g.MirrorPulse<g.MirrorPulses){
                var volley=g.MirrorVolleyZone();
                float start=Math.Max(0,volley.left-g.CameraX),end=Math.Min(1280,volley.right-g.CameraX);
                if(end>start)Box(start,y+5,end-start,2,DarkBrass);
            }
            var zone=g.MirrorZone();
            float left=Math.Max(0,zone.left-g.CameraX),right=Math.Min(1280,zone.right-g.CameraX);
            if(right>left){
                Box(left,y-5,right-left,17,now?"9F382B65":"D69D3838");
                Box(left,y+3,right-left,4,Black);
                Box(left,y+4,right-left,2,color);
                Box(left,y-8,Math.Min(3,right-left),20,color);
                Box(Math.Max(left,right-3),y-8,Math.Min(3,right-left),20,color);
            }
        }

        void TwinWarning(SliceGame g){
            bool high=g.MirrorPattern==1,now=g.MirrorLead<SliceGame.MirrorDodgeLead;
            string color=now?Red:Gold;
            string weapon=TwinWeaponLabel(g.MirrorItem);
            if(g.MirrorPulses>1)weapon+=$"   {g.MirrorPulse}/{g.MirrorPulses}";
            Box(523,88,234,25,Black,weapon,15,Gold);
            Box(523,113,234,33,Black,high?(g.MirrorAttackHeight>0?"S   /   СПУСК":"S   /   ПОДКАТ"):"W   /   ПРЫЖОК",19,now?Cream:Gold);
            Box(523,146,234,4,DarkBrass);
            Box(523,146,234*Unit(1-g.MirrorLead/g.MirrorSpan),4,color);
        }

        static float TwinLaneY(SliceGame g)=>RoadFloor-g.MirrorAttackHeight-g.MirrorClearance;

        void TwinEcho(SliceGame g,float x,float y,int side,float scale){
            string ink=g.MirrorFavoriteWarning?"FFD28C":Cream;
            float spread=17+15*Unit(g.MirrorLead/g.MirrorSpan);
            for(int i=0;i<2;i++){
                float point=x+side*(spread+12*i)*scale;
                float tail=point-side*9*scale, rise=(14+4*i)*scale;
                Stroke(tail,y-rise,point,y,4*scale,ink);
                Stroke(point,y,tail,y+rise,4*scale,ink);
            }
            Blot(x,y,5*scale,ink);
        }

        void TwinEchoBadge(SliceGame g){
            string ink=g.MirrorFavoriteWarning?"FFD28C":Cream;
            Box(566,62,148,22,Black);
            for(int i=0;i<2;i++){
                float x=612+81*i;
                int start=marks.Count;
                TwinWeapon(g.MirrorItem,true,x,73,0,0,0);
                const float scale=.22f;
                ScaleArt(start,x,73,scale,true);
                for(int j=start;j<marks.Count;j++){
                    var polygon=marks[j].polygon;
                    if(polygon==null)continue;
                    for(int k=0;k<polygon.Length;k++)polygon[k]*=scale;
                }
            }
            Stroke(628,73,650,73,2,ink);
            Stroke(644,68,650,73,2,ink);
            Stroke(650,73,644,78,2,ink);
        }

        static string TwinWeaponLabel(MirrorWeapon weapon)=>weapon switch{
            MirrorWeapon.Special=>"ДОСТОИНСТВО",MirrorWeapon.Obrez=>"ОБРЕЗ",
            MirrorWeapon.Pistol=>"ПИСТОЛЕТ",MirrorWeapon.Mosin=>"ВИНТОВКА",
            MirrorWeapon.Maxim=>"МАКСИМ",MirrorWeapon.Conductor=>"ШАУРМАТОР",_=>"ГАЗОМЁТ"
        };

        static string TwinFirearm(MirrorWeapon weapon)=>weapon switch{
            MirrorWeapon.Obrez=>"obrez",MirrorWeapon.Pistol=>"pistol",
            MirrorWeapon.Mosin=>"mosin",MirrorWeapon.Maxim=>"maxim",_=>""
        };

        (float x,float y) TwinWeapon(MirrorWeapon weapon,bool flip,float x,float y,float load,float kick,double aim){
            string item=TwinFirearm(weapon);
            if(item.Length>0){
                var tip=FirearmPrint(item,flip,x,y,aim);
                return Socket(marks[marks.Count-1],tip.u,tip.v);
            }
            int side=flip?-1:1;
            switch(weapon){
                case MirrorWeapon.Special:
                    float extension=82+49*Math.Max(load,kick);
                    float width=extension+7;
                    float CutX(float value)=>flip?value:width-value;
                    Cutout(flip?x-extension:x-7,y-23,width,60,Gold,
                        CutX(0),47,CutX(extension*.5f),18,CutX(extension),0,
                        CutX(width),15,CutX(extension*.68f),37,CutX(13),60);
                    Stroke(x+side*(extension-10),y+28,x+side*5,y-10,7,"573B30");
                    return(x+side*(extension-10),y+28);
                case MirrorWeapon.Conductor:
                    Art("shaurmator",0,0,68,0,200,1536,850,flip:flip,width:161);
                    Anchor(.28f,.66f,x,y,-side*(12*kick+9*load));
                    return Socket(marks[marks.Count-1],.94f,.42f);
                default:
                    Art("bellows",0,0,103,flip:flip,width:110);
                    Anchor(.12f,.5f,x,y,side*(5*kick-8*load));
                    return Socket(marks[marks.Count-1],.98f,.54f);
            }
        }

        static string TwinInk(string ink,float opacity)=>ink+((int)(255*Unit(opacity))).ToString("X2");

        void TwinDischarge(SliceGame g,(float x,float y) tip,double aim,int side,float scale,float strength){
            float left=Math.Max(0,g.MirrorImpactZone.left-g.CameraX);
            float right=Math.Min(1280,g.MirrorImpactZone.right-g.CameraX);
            float edge=TwinLaneY(g)+5;
            float fade=strength*strength;
            if(TwinFirearm(g.MirrorItem).Length>0){
                float flash=Unit((strength-.52f)/.48f);
                if(flash>0){
                    float length=(g.MirrorItem==MirrorWeapon.Obrez?27:18)*scale;
                    float dx=side*(float)Math.Cos(aim)*length,dy=(float)Math.Sin(aim)*length;
                    Stroke(tip.x,tip.y,tip.x+dx,tip.y+dy,(3+4*flash)*scale,TwinInk(Gold,flash));
                    Blot(tip.x,tip.y,5*flash*scale,TwinInk(Cream,flash));
                }
            }
            if(right<=left)return;
            float width=right-left,mid=(left+right)*.5f;
            Box(left,edge-1,width,(1+g.MirrorAttackPhase)*strength,TwinInk(Gold,fade));
            switch(g.MirrorItem){
                case MirrorWeapon.Obrez:
                    for(int i=-1;i<=1;i++)
                        Stroke(tip.x,tip.y,mid+i*width*.38f,edge,(2.3f+fade)*scale,TwinInk(Cream,fade));
                    break;
                case MirrorWeapon.Pistol:
                    Stroke(tip.x,tip.y,mid,edge,2.4f*scale,TwinInk(Cream,fade));
                    Blot(mid,edge,4*strength*scale,TwinInk(Gold,fade));
                    break;
                case MirrorWeapon.Mosin:
                    Stroke(tip.x,tip.y,mid,edge,6*scale,TwinInk(Gold,fade*.66f));
                    Stroke(tip.x,tip.y,mid,edge,2.6f*scale,TwinInk(Cream,strength));
                    break;
                case MirrorWeapon.Maxim:
                    Stroke(tip.x,tip.y,mid,edge,3.8f*scale,TwinInk(Gold,fade));
                    Stroke(tip.x,tip.y,tip.x+(mid-tip.x)*.42f,tip.y+(edge-tip.y)*.42f,
                        1.8f*scale,TwinInk(Cream,fade));
                    break;
                case MirrorWeapon.Conductor:
                    for(int i=1;i<=6;i++){
                        float f=i/6f;
                        float gx=tip.x+(mid-tip.x)*f,gy=tip.y+(edge-tip.y)*f-215*scale*f*(1-f);
                        Box(gx-4,gy-3,8,6,TwinInk(i%2==0?Gold:Cream,fade));
                    }
                    Burst(mid,edge,94*scale*strength,false);
                    break;
                case MirrorWeapon.Special:
                    float knee=(tip.x+mid)*.5f,arc=(tip.y+edge)*.5f-16*scale;
                    Stroke(tip.x,tip.y,knee,arc,8*scale,TwinInk(Cream,fade));
                    Stroke(knee,arc,mid,edge,5*scale,TwinInk(Gold,fade));
                    break;
                case MirrorWeapon.Gas:
                    Stroke(tip.x,tip.y,mid,edge,4*scale,TwinInk("C9DD89",fade));
                    for(int i=0;i<4;i++)
                        InkEffect(0,left+width*(i+.5f)/4,edge+18,72,64+i*8,.57f*strength,i%2!=0);
                    break;
            }
        }

        void TwinFight(SliceGame g){
            var e=g.Enemies[0];
            float other=e.World-g.CameraX;
            float foot=e.Foot,scale=e.Scale;
            if(e.Health<=0){
                Art("poses",other,foot+1,124*scale,44,15,432,499,g.X<=other,182*scale);
                MoldAt(g.X,612-g.Height,238*g.FigureScale,g.Facing<0);
                float crack=Unit(e.Fall/.82f);
                if(crack>0){
                    Stroke(other+53,foot-151,other+4,foot-104,5,Cream);
                    Stroke(other+4,foot-104,other+27,foot-86,4,Gold);
                    Stroke(other+27,foot-86,other-26,foot-35,3,Cream);
                }
                twinWorldEnd=marks.Count;
                TwinMeters(g,e);
                return;
            }
            if(g.MirrorThreat)TwinWarningLane(g);
            if(!g.MirrorAirborne)ContactShadow(other,124*scale,foot);
            int mirrorStart=marks.Count;
            float kick=Unit(g.MirrorFlash/.13f);
            bool attack=g.MirrorThreat||kick>0;
            // Between pulses the next warning can already be live while the last shot fades.
            var zone=kick>0?g.MirrorImpactZone:g.MirrorZone();
            bool aimAtLane=attack&&zone.right>zone.left;
            float target=aimAtLane?(zone.left+zone.right)*.5f-g.CameraX:g.X;
            bool flip=target<=other;
            int side=flip?-1:1;
            float recoil=Unit(e.Stagger/.15f);
            string item=TwinFirearm(g.MirrorItem);
            float load=g.MirrorThreat?PrintFightEase(Unit(1-g.MirrorLead/g.MirrorSpan)):0;
            float shift=(4+2*g.MirrorAttackPhase)*load+9*recoil;
            float dip=(g.MirrorPattern==1?3:8)*load;
            float lean=side*(5*load-5*recoil-6*kick);
            bool moving=Math.Abs(e.AdvanceSpeed)>30;
            if(moving)lean+=Math.Sign(e.AdvanceSpeed)*4;
            (float x,float y) grip;
            if(item.Length>0){
                int frame=FirearmFrame(g.MirrorAirborne,moving&&!attack,e.Travel,e.AdvanceSpeed*side<0);
                grip=FirearmBody(item,frame,flip,other-side*shift,foot,lean,dip,0);
            }else{
                Art("poses",other-side*shift,foot,224-dip,attack?544:44,attack?529:15,attack?941:432,attack?1011:499,flip);
                TiltPrint(lean,.48f,.94f);
                grip=Socket(marks[marks.Count-1],.67f,.385f);
            }
            double aim=aimAtLane?AimFrom(side,other+(grip.x-other)*scale,foot+(grip.y-foot)*scale,target,TwinLaneY(g)+5):0;
            if(!g.MirrorThreat)aim*=PrintFightEase(kick);
            aim=FirearmAim(item,aim-FirearmKick(item,kick));
            (float u,float v) tip=default;
            (float x,float y) muzzlePoint=default;
            if(item.Length>0)tip=FirearmPrint(item,flip,grip.x,grip.y,aim);
            else muzzlePoint=TwinWeapon(g.MirrorItem,flip,grip.x,grip.y,load,kick,aim);
            var weaponPrint=marks[marks.Count-1];
            ScaleArt(mirrorStart,other,foot,scale,true);
            for(int i=mirrorStart;i<marks.Count;i++){
                var poly=marks[i].polygon;
                if(poly!=null)for(int j=0;j<poly.Length;j++)poly[j]*=scale;
            }
            muzzlePoint=item.Length>0?Socket(weaponPrint,tip.u,tip.v):
                (other+(muzzlePoint.x-other)*scale,foot+(muzzlePoint.y-foot)*scale);
            Fungus(g);
            LineFight(g);
            if(kick>0)TwinDischarge(g,muzzlePoint,aim,side,scale,kick);
            if(g.MirrorThreat&&g.EchoingPlayer)TwinEcho(g,muzzlePoint.x,muzzlePoint.y,side,scale);
            if(!g.MirrorThreat&&g.MirrorRecovery>0&&g.MirrorParried){
                Stroke(other+side*67,foot-189,other+side*86,foot-68,7,Gold);
                Stroke(other+side*86,foot-68,other+side*48,foot-37,7,Gold);
            }
            twinWorldEnd=marks.Count;
            if(g.QuarryQuakePhase==SliceGame.QuarryPhase.Warning)
                Box(912,65,257,25,Black,"ОБВАЛ ПОРОДЫ",15,Gold);
            if(g.MirrorThreat){
                if(g.EchoingPlayer)TwinEchoBadge(g);
                TwinWarning(g);
            }
            else if(g.MirrorRecovery>0){
                string color=g.MirrorCounter?Gold:Cream;
                Box(523,88,234,30,g.MirrorPreciseCounter?Leaf:Black,g.MirrorPreciseCounter?"ТОЧНЫЙ КОНТРУДАР":g.MirrorCounter?"КОНТРУДАР":"БЛОК",17,color);
                Box(523,118,234*Unit(g.MirrorRecovery/g.MirrorRecoverySpan),4,color);
            }
            TwinMeters(g,e);
            if(g.Time<1.1f&&!g.MirrorThreat&&g.MirrorRecovery<=0)
                TwinCue("ПРОТИВ СВОЕГО ОТРАЖЕНИЯ");
            Box(0,622,1280,98,"162619",key:"panel");
            Box(0,622,1280,3,Leaf);
            Box(12,627,110,89,Lime);
            Art("hudfaces",67,712,81,890,3,1771,884);
            RankBar(g,Lime);
            Box(141,686,232,25,DarkBrass,"ПЛЕСНЕВАЯ ФОРМА",15,Lime);
            Box(399,646,450,31,Soot,"A / D  ДВИЖЕНИЕ     ·     ЛКМ / F  АТАКА",16,Cream);
            Box(399,681,450,25,Soot,"W  ПРЫЖОК     ·     S  ПОДКАТ",16,Gold);
            string held=HeldName(g);
            Box(873,642,385,32,Black,"Q    /    "+held+"   ×3",18,Lime,g.CanSwitch?"switch":"panel");
            if(g.MagazineCapacity>0){
                Box(873,676,178,25,Black,$"{g.MagazineRounds} / {g.MagazineCapacity}",16,Gold);
                Box(1051,676,207,25,DarkBrass,key:g.CanReload?"reload":"panel");
                if(g.Reloading)Box(1051,676,207*Unit(g.ReloadProgress),25,Leaf);
                Box(1051,676,207,25,null,g.Reloading?"Перезарядка":"TAB / Зарядить",14,Cream);
            }else if(g.Flow.Selected=="special"&&g.FirstHit){
                if(g.CanSnap)Box(873,676,385,25,Black,"T  /  КРОКОДИЛ",16,Lime,"turbo");
                else{
                    float progress=g.AutoMold?Unit(g.Croc/5):Unit(g.Charge);
                    Box(873,676,385,5,Black);
                    if(progress>0)Box(873,676,385*progress,5,g.AutoMold?Lime:Gold);
                }
            }
            if(g.Hurt>0)Box(0,0,1280,622,"81232422");
        }

        void TwinCue(string text){
            Box(378,162,524,52,"151312EF",text,27,Gold);
            Box(408,212,464,3,Brass);
        }

        void TwinMeters(SliceGame g,SliceGame.Foe e){
            // The life meters belong to the fight, not to the subsequent story.
            void Meter(float x,int value,int max,string color,bool right){
                Box(x,24,454,33,Black);
                float width=444*Unit(value/(float)max);
                Box(x+5,29,444,23,"503934");
                if(width>0)Box(x+5+(right?444-width:0),29,width,23,color);
                Box(x+5,29,444,23,null,$"{value} / {max}",17,Cream);
            }
            Meter(98,(int)Math.Ceiling(g.Life),g.MaxLife,"45602C",false);
            Meter(728,e.Health,e.MaxHealth,Red,true);
        }
    }
}
