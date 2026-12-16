using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        // Stable in world space. A return trip should show the same patches, not a random shimmer.
        void MoldInPrint(SliceGame g,float scroll)
        {
            float spread=Unit((g.Chapter-1+Unit(g.WorldX/g.Length))*.25f);
            int start=(int)(scroll/262);
            for(int i=start;i<=start+5;i++){
                float x=i*262+72-scroll;
                if(x < -100 || x>1380)continue;
                int seed=(i*17+g.Chapter*41)%37;
                float size=spread*(g.Chapter==4?64:131)-seed*1.35f;
                if(size<12)continue;
                float floor=583+(seed%4)*6;
                for(int n=0;n<3;n++){
                    float w=size*(1-n*.25f);
                    float cx=x+(n==0?0:n==1?-.47f:.53f)*size;
                    Art("foes",cx,floor,w,700,124,837,259,n==1);
                    for(int k=0;k<2;k++){
                        float phase=(g.Time*.26f+seed*.13f+k*.5f+n*.26f)%1;
                        float dx=(float)Math.Sin(phase*6+seed+n);
                        float mote=3+5*(1-phase);
                        Box(cx+dx*18,floor-w*.7f-phase*size*1.2f,mote,mote,phase<.65f?"C9DD59CB":"C9DD5955");
                    }
                }
            }
        }

        string speaker;
        void DialogueInk(SliceGame g)
        {
            if(g.Lost||g.PanelOpen)return;
            if(speaker!=null){
                var foe=g.Nearest;
                (float x,float y) = speaker switch {
                    "ВОЕННЫЙ" when g.Id=="01.02" => (351,368),
                    "ВОЕННЫЙ" when g.Id=="01.05" => (g.Beat==0?506:667,368),
                    "ВОЕННЫЙ" => (774,368),
                    "ПЛЕСНЕВЫЙ ВОЕННЫЙ" => (907,365),
                    "КАРАУЛ" => (969,369),
                    "РОТШИЛЬД" => (857,232),
                    "СО СКАМЬИ" => (750,414),
                    "ИЗ-ЗА КИОСКА" => (1035,176),
                    _ => (foe==null?650:foe.World-g.CameraX,foe==null?298:foe.Top+g.CameraLift-48)
                };
                if(speaker!="ЗАРАЖЁННЫЙ"){
                    var actor=marks.FindLast(m=>m.art==(speaker=="ВОЕННЫЙ"||speaker=="ПЛЕСНЕВЫЙ ВОЕННЫЙ"?"officer":
                        speaker=="РОТШИЛЬД"?"stationcast":"_"));
                    if(actor!=null){x=actor.x+actor.w*.5f;y=actor.y-9;}
                    else if(castStart>=0){x=CastX(x);y=CastY(y);}
                }
                headX=Math.Max(38,Math.Min(1242,x));headY=Math.Max(201,y);
                return;
            }
            if(speech==null||g.OnRoad||g.Arena||g.TurboCue||g.Id=="02.09")return;
            int face=g.Id switch{
                "01.02" or "01.05"=>0,
                "03.03" or "01.07" or "02.08"=>3,
                "01.08" or "02.01" or "03.09" or "04.04"=>1,
                _=>2
            };
            // A small reaction portrait in the bottom caption rail leaves the scene unobstructed.
            Box(12,604,111,111,Black);
            Box(15,607,105,105,Gold);
            int left=face%2*627,top=face/2*627;
            Art("reactions",67,709,99,left+5,top+5,left+622,top+622);
        }
    }
}
