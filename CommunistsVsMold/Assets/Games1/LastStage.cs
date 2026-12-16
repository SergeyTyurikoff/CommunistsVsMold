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
            Art("northcast",x,foot,h,CastRects[i,0],CastRects[i,1],CastRects[i,2],CastRects[i,3],flip);
        }
        void Worker(int i,float x,float foot,float h,bool flip=false){
            int left=i%2==0?4:639;
            Art("caravan",x,foot,h,left,4,left+609,639,flip);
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
            if(g.Flicker){
                for(int i=0;i<5;i++)Box(15,622+i*17,106,2,"D5ED8970");
            }
        }
        static string LastPlace(SliceGame g)=>g.Chapter switch{
            9=>g.Id=="09.03"?"АРКА ГЛАВНОГО ШТАБА":"ДВОРЦОВАЯ ПЛОЩАДЬ",
            10=>string.CompareOrdinal(g.Id,"10.05")<0?"МУРИНО":"РУДНИК",
            11=>"ДОРОГА К КАРЬЕРУ",_=>"ОКНО ОВЕРТОНА"
        };
        void LastView(SliceGame g){
            int panel=g.Chapter==9?(string.CompareOrdinal(g.Id,"09.03")<0?0:1):
                g.Chapter==10?(string.CompareOrdinal(g.Id,"10.05")<0?2:3):g.Chapter==11?4:5;
            int[] tops={1,514,1026,1,514,1017},bottoms={511,1021,1534,507,1009,1534};
            float pan=g.Chapter==11?g.WorldX*.195f%1278:Unit(g.WorldX/g.Length)*404;
            float offset=panel==4?pan:panel==2?(g.WorldX*.35f)%1280:pan;
            bool loop=panel==4||panel==2;
            float wide=loop?1280:1684;
            int height=g.TwinScene?720:647;
            for(int i=0;i<(loop?2:1);i++){
                float cx=wide/2-offset+i*wide;
                Art(panel<3?"north":"depths",cx,height,height,1,tops[panel],1023,bottoms[panel],false,wide);
            }
            if(g.TwinScene){
                Box(0,0,1280,720,"131A1B33");
                if(g.OnRoad)TwinFight(g);else LastStory(g);
                return;
            }
            BeginField(g);
            if(g.Chapter==11)RoadDust(g);
            if(g.Chapter==12)Quarry(g);
            if(g.Id=="09.03"&&g.OnRoad&&g.WorldX>g.Goal-880){
                float x=g.Goal-g.CameraX+250;
                Box(x-129,147,258,307,Black);
                Box(x-123,153,246,48,Cream,"ИСКРИЯ",28,Red);
                Art("iskria",x,448,246,width:246);
            }
            if(!g.FieldAction){Box(0,622,1280,98,Black);Box(0,622,1280,4,Gold);
                Box(0,20,105,44,Red,g.Id,22);}
            if(g.OnRoad){
                if(g.Chapter>=11){
                    if(g.Chapter==11)CartRace(g);
                    else{
                        Fungus(g);
                        Box(105,20,300,44,Black,LastPlace(g),17);
                        Box(440,20,400,44,Black,g.LastObjective,20,Gold);
                    }
                }else{
                    foreach(var roof in g.ActiveCanopies)
                        if(roof.Right>g.CameraX-60&&roof.Left<g.CameraX+1340)DrawCanopy(g,roof);
                    Route(g);
                }
                return;
            }
            LastStory(g);
            Box(26,644,858,53,null,LastPlace(g),20,Gold);
            Button(938,312,"Enter    /    Дальше","next");
        }

        void LastActor(SliceGame g,SliceGame.Foe e,float x,bool flip){
            float hop=(float)Math.Abs(Math.Sin(e.Travel*.046))*8;
            switch(e.Kind){
                case LastKind.Dumpling:NorthActor(0,x,e.Foot,e.MaxHealth==2?93:122,flip);break;
                case LastKind.Lizard:NorthActor(1,x,e.Foot-hop,213,flip);break;
                case LastKind.King:NorthActor(2,x,e.Foot,342,flip);break;
                case LastKind.Hood:NorthActor(3,x,e.Foot-hop,179,flip);break;
                case LastKind.Chief:NorthActor(4,x,e.Foot,311,flip);break;
            }
        }
        void LastBar(SliceGame.Foe e){
            string name=e.Kind==LastKind.King?"ЯЩЕРОГОЛОВЫЙ":e.Kind==LastKind.Chief?"ГОПНИК":"МЕДУЗА-ГОРГОНА";
            Box(425,96,430,51,Black);
            Box(432,97,414,32,null,name,19,Gold);
            Box(432,132,415*e.Health/e.MaxHealth,9,Red);
            if(e.Cooldown<.5f&&e.Kind!=LastKind.Medusa)
                Box(519,150,242,34,Red,e.Kind==LastKind.King?"ХВОСТ!    /    W":"СЕМЕЧКИ!    /    W",17);
        }
        void LastEffects(SliceGame g){
            foreach(var p in g.Hazards){
                float x=p.x-g.CameraX,y=p.y;
                switch(p.kind){
                    case 0:
                        for(int i=0;i<5;i++)Stroke(x+i*18,609,x+i*18+18,541+i*13,10,Gold);
                        break;
                    case 1:NorthActor(0,x,y+34,68);break;
                    case 2:case 3:
                        float s=p.kind==2?1:2.6f;
                        Cutout(x-19*s,y-9*s,38*s,18*s,Black,0,8*s,26*s,0,38*s,10*s,28*s,18*s);
                        Stroke(x-13*s,y,x+12*s,y-3*s,2*s,Cream);break;
                    case 4:
                        Stroke(x-24,y-17,x+29,y+14,21,"732853");
                        Stroke(x-25,y-18,x+29,y+13,14,"EC87AE");
                        Stroke(x+20,y+23,x+35,y+3,9,"C94578");break;
                }
            }
        }
        void RoadDust(SliceGame g){
            for(int i=0;i<13;i++){
                float x=1280-((g.WorldX*1.52f+i*227)%1300);
                Stroke(x,583+i%4*10,x+43,585+i%4*10,3,"6E3927AB");
            }
            if(g.OnRoad){
                float pole=1280-g.WorldX*1.1f%1510;
                Stroke(pole,128,pole,578,15,"301D1A");
                Stroke(pole-51,150,pole+51,150,10,"301D1A");
            }
        }
        void Chariot(float x,float foot,bool green,float phase,bool pull=true,bool ram=false){
            if(pull){
                for(int i=0;i<2;i++){
                    float a=x+136+98*i,b=foot-11+8*(float)Math.Sin(phase+i*3.1);
                    Stroke(x+37,foot-62,a+20,b-78,5,"56241C");
                    Worker(i,a,b,158);
                }
            }
            if(green)NorthActor(5,x-8,foot-72,210);
            else MoldAt(x-16,foot-58,212);
            if(!green&&ram){
                Stroke(x+5,foot-196,x+123,foot-267,5,Black);Stroke(x+123,foot-267,x+270,foot-208,4,Black);
            }
            int l=green?628:1;
            Art("caravan",x,foot,155,l,683,l+625,1248);
            Wheels(x-31,foot-46,phase,1,31);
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
                if(e.Health<=0||!g.Visible(e))continue;
                float ex=e.World-g.CameraX;
                if(e.Kind==LastKind.Medusa){
                    Chariot(ex,550,true,g.Time*11,false);
                    LastBar(e);
                    if(ex-x<417)Stroke(ex-90,367,ex-219,450,17,"758C35");
                }else NorthActor(3,ex,612,168);
            }
            LastEffects(g);
            Chariot(x,612-g.Height,false,g.Time*11,true,g.Ram>.25f);
            Head(x-12,348-g.Height);
            Box(105,20,302,44,Black,LastPlace(g),17);
            Box(430,20,421,44,Black,g.LastObjective,19,Gold);
            if(g.Id=="11.03"&&g.Ram>.2f)Box(x+150,291,142,54,Black,"+ "+(5+(int)g.WorldX/120)+" %",27,Lime);
        }
        void CartHud(SliceGame g){
            Box(13,627,91,90,Gold);Art("hudfaces",58,715,86,890,3,1771,884);
            Box(111,637,311,40,null,"А    ТОРМОЗ      /      D    РАЗГОН",18);
            Box(111,681,311,21,DarkBrass);
            Box(111,681,311*Unit(g.WorldX/g.Length),21,Gold);
            Box(449,644,199,53,Leaf,"W    ПРЫЖОК",19,Cream,"jump");
            Box(662,644,226,53,g.Ram>0?DarkBrass:Red,"F    ТАРАН",19,Cream,"fire");
            Box(954,644,296,53,Black,"R    /    СНАЧАЛА",19,Gold,"retry");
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

        void TwinFight(SliceGame g){
            var e=g.Enemies[0];
            float other=e.World-g.CameraX;
            if(e.Health>0){
                bool attack=g.mirrorFlash>.09f;
                Art("poses",other,612-e.Rise,224,attack?544:44,attack?529:15,attack?941:432,attack?1011:499,true);
                if(attack)Stroke(other-31,460-e.Rise,other-194,494-e.Rise,6,"FFE4A9A1");
                if(e.Stagger>0)Burst(other,463-e.Rise,38);
            }else Art("poses",other,613,124,44,15,432,499,true,182);
            if(e.Health<=0){MoldAt(g.X,612,238);return;}
            if(g.Swing>.06f){
                Art("moldswing",g.X+46,612-g.Height,232,1341,8,1773,376);
                Stroke(g.X+34,434-g.Height,g.X+218,524-g.Height,9,"A2C865BE");
            }else Fungus(g);
            if(g.Hurt>0)Box(0,0,1280,720,"81232422");
        }
    }
}
