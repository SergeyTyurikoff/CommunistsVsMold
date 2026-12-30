using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        int roadStart=-1;
        string ribbonPlace, ribbonObjective, ribbonHint;
        SliceGame.Foe pinnedBoss;

        void BeginField(SliceGame g){
            int facadeStart=marks.Count;
            if(!Skyline(g))DistantFires(g);
            int facadeEnd=marks.Count;
            if(g.Chapter>=2 && g.Chapter-2<AtmospherePosterSites.Length && g.OnRoad)AtmosphereRoadSigns(g.Chapter,g.CameraX);
            if(!g.FieldAction)return;
            // Shift the print much less than the playable foreground. Its top stays behind the ticket.
            // The print, its broken windows and their flames share one vertical plane.
            // Debris already has an independent age-based trajectory within that plane.
            for(int i=0;i<marks.Count;i++){
                var m=marks[i];
                if(i>=facadeStart&&i<facadeEnd || m.art!=null && m.h>=640)m.y+=Math.Min(61,g.CameraLift*.115f);
                else m.y+=g.CameraLift*.29f;
            }
            // The dark window frames and bright seats compete with the actors in 06.01.
            // A warm print veil reduces the contrast of the distant wagon only, before
            // pollen, platforms, characters and attack signals are drawn.
            if(g.Id=="06.01")Box(0,0,1280,720,"87602F66");
            // Two depth planes of paper scraps and drifting pollen in front of the distant print.
            for(int i=0;i<(g.LightEffects?5:g.Chapter==10?12:24);i++){
                bool near=i%3==0;
                float x=(i*673+1500-(g.CameraX*(near?.79f:.32f)+g.Time*(near?43:16))%1500)%1500-85;
                float y=102+i*197%399+13*(float)Math.Sin(g.Time*1.6+i)+g.CameraLift*(near?.54f:.23f);
                if(near)Cutout(x,y,13,7,i%2==0?"963725A0":"FFE28ABC",0,5,11,0,13,2,4,7);
                else Box(x,y,4,3,"FDE6A0C0");
            }
            if(g.Chapter==5){
                for(int i=0;i<12;i++){
                    float x=1450-(g.Time*582+g.CameraX*.51f+i*383)%1670;
                    float y=170+i*73%340+g.CameraLift*.39f;
                    Stroke(x,y,x-30-i*4,y+2,2,"FFF2D391");
                }
            }
            // Fixed headroom hides the cropped sky at the very top of the highest leaps.
            if(g.CameraLift>0)Box(0,0,1280,Math.Min(62,g.CameraLift*.115f+1),Black);
            ChapterInk(g);
            roadStart=marks.Count;
        }

        void ProjectField(SliceGame g){
            if(roadStart<0)return;
            float lift=g.CameraLift;
            int end=twinWorldEnd<0?marks.Count:twinWorldEnd;
            for(int i=roadStart;i<end;i++)marks[i].y+=lift;
            if(twinEffectsStart>=0)
                for(int i=twinEffectsStart;i<marks.Count;i++)marks[i].y+=lift;
            if(hasHead)headY+=lift;
            if(g.Duel)return;
            if(pinnedBoss!=null)LastBar(pinnedBoss);

            if(g.WaterFlash>0&&!g.RushActive)Box(933,84,334,36,Leaf,$"КИПЯТОК В РЮКЗАКЕ   /   {g.Drinks} из {SliceGame.WaterLimit}",17);
            if(lift>95){
                foreach(var e in g.Enemies){
                    if(!e.Active||e.Health<=0||g.Hidden(e)||e.Top+lift<617||!g.Visible(e))continue;
                    float x=Math.Max(136,Math.Min(1258,e.World-g.CameraX));
                    Cutout(x-12,602,24,16,Black,0,0,24,0,12,16);
                    Cutout(x-8,604,16,10,Gold,0,0,16,0,8,10);
                }
            }
        }

        void DrawIncursion(SliceGame g){
            if(!g.FieldAction||g.RushSeed==0)return;
            if(g.RushGift>0){
                Box(22,134,296,33,g.Payday?Black:Leaf,g.Payday?"АВАНС    +2 мон. за победу":"ДЕРЖАТЬ ОБОРОНУ",16,Cream);
                Box(22,167,296*g.RushGift/2.2f,3,Gold);
            }
            var elite=g.RushElite;
            if(elite!=null&&elite.Active&&elite.Health>0&&g.Visible(elite)&&!g.Hidden(elite)){
                float x=elite.World-g.CameraX,y=elite.Top+g.CameraLift-24;
                string ink=g.EliteOpening>0?Cream:Gold;
                Cutout(x-19,y,38,26,Black,0,6,19,0,38,6,33,18,19,26,5,18);
                Cutout(x-13,y+4,26,15,ink,0,0,7,5,13,0,19,5,26,0,22,13,4,13);
                if(g.EliteOpening>0){
                    Stroke(x-25,y+4,x-33,y,3,ink);
                    Stroke(x+25,y+4,x+33,y,3,ink);
                }
            }

            var sign=g.IncursionSign;
            if(sign==SliceGame.Incursion.None)return;
            bool above=sign==SliceGame.Incursion.Above;
            Box(938,128,329,37,Black);
            Box(975,128,292,37,Black,above?"НАЛЁТ СВЕРХУ":"ПОДЗЕМНЫЙ ХОД",17);
            float tip=above?154:138,tail=above?138:154;
            Stroke(957,tail,957,tip,3,Gold);
            Stroke(949,(tip+tail)*.5f,957,tip,3,Gold);
            Stroke(965,(tip+tail)*.5f,957,tip,3,Gold);
        }

        void ScaleArt(int start,float x,float foot,float scale,bool whole=false){
            if(scale==1)return;
            for(int i=start;i<marks.Count;i++){
                var m=marks[i];
                // Short arm overlays use the same local shoulder pivot as the torso.
                if(!whole&&(m.art==null||m.h<60&&m.art is not ("arms" or "run")))continue;
                m.x=x+(m.x-x)*scale;m.y=foot+(m.y-foot)*scale;
                m.w*=scale;m.h*=scale;
            }
        }

        void FlightInk(SliceGame g){
            if(!g.HasAirJump)return;
            float foot=612-g.Height;
            if(g.Flying){
                for(int i=-3;i<=3;i++){
                    if(i==0)continue;
                    float t=(g.Time*4+Math.Abs(i)*.27f)%1;
                    float x=g.X+(g.UpperFlight?i*45:90+170*t);
                    float y=foot-(g.UpperFlight?124-190*t:113+i*31);
                    Stroke(x,y,x+(g.UpperFlight?0:85),y+(g.UpperFlight?90:-8),2,"FFD698B0");
                }
            }else if(g.AirKick>0||g.Touchdown>0){
                bool air=g.AirKick>0;
                float t=1-(air?g.AirKick/.32f:g.Touchdown/.16f);
                for(int sign=-1;sign<=1;sign+=2)for(int j=0;j<3;j++){
                    float x=g.X+sign*(14+17*j+t*61);
                    float y=foot+(air?13+39*t:-6)-j*6;
                    Stroke(x,y,x+sign*(1-t)*28,y+(air?13:-4),3,air?Gold:Cream);
                }
            }else if(g.Running&&g.Grounded){
                for(int i=0;i<4;i++){
                    float t=(g.Stride/95f+i*.25f)%1;
                    float x=g.X-g.Facing*(22+48*t);
                    Box(x,foot-5-15*t,10-8*t,4,"F9E6BDB0");
                }
            }
        }

        void HitInk(SliceGame.Foe e,float x){
            if(e.HitPulse<=0)return;
            float t=1-Unit(e.HitPulse/.15f);
            for(int j=0;j<7;j++){
                float dx=(float)Math.Cos(j*.898f),dy=(float)Math.Sin(j*.898f);
                float y=e.Foot-103*e.Scale;
                float r=13+t*51;
                Stroke(x+dx*r,y+dy*r,x+dx*(r+19*(1-t)),y+dy*(r+19*(1-t)),4,j%2==0?Cream:Gold);
            }
        }

        void Peek(float x,float y,float t){
            // Only a sliver of the cap is visible between glances.
            float glance=Unit(.55f+.95f*(float)Math.Cos((t-.8f)*Math.PI*.5));
            Art("ibrahim",x-67+61*glance,y+32,107,width:107);
            Art("squarecast",x-67,609,259,68,642,532,1230);
        }
    }
}
