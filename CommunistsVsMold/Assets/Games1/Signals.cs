using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const float SignalWidth=1280, SignalHeight=720, SignalGround=612;
        const float TailSpeed=611, FallingRadius=49;
        const float PassengerRadius=52, PassengerFlight=1.26f, PassengerHitHeight=114;
        const float PassengerLaunchOffset=71, PassengerStartRise=128, PassengerArc=4*226;
        const float RamRadius=96, RamHeight=99;
        const string TailSignal="F7CB72", DropSignal="FFE4B2", SeedSignal="ECA358";
        const string MedusaSignal="F2A5D0", RoofSignal="F9D582";

        void HazardSignals(SliceGame g)
        {
            if(!g.OnRoad||g.Lost||g.PanelOpen||g.Flow.Done)return;
            switch(g.Id){
                case "09.02": LastHazardSignals(g,LastKind.King); break;
                case "10.08": LastHazardSignals(g,LastKind.Chief); break;
                case "11.06": LastHazardSignals(g,LastKind.Medusa); break;
                case "05.03":
                    if(g.EngineAlive)RoofHazardSignals(g);
                    break;
            }
        }

        void LastHazardSignals(SliceGame g,LastKind kind)
        {
            foreach(var e in g.Enemies){
                if(e.Kind!=kind||!e.Active||e.Health<=0||!(e.Cooldown>0&&e.Cooldown<=.5f))continue;
                float x=e.World-g.CameraX, progress=1-e.Cooldown/.5f;
                int direction=g.WorldX>e.World?1:-1;
                if(kind==LastKind.King){
                    // Show the outgoing wave close to its source, along the low lane.
                    for(int i=1;i<=3;i++){
                        float travel=TailSpeed*(.09f*i+.08f*progress);
                        if(travel<Math.Abs(e.World-g.WorldX))
                            SignalArrow(x+direction*travel,SignalGround-25,direction,11,TailSignal);
                    }
                }else if(kind==LastKind.Chief){
                    SignalLaunch(x,g.ChiefShot(e,0).y,e.Direction,progress,SeedSignal);
                }else{
                    int phase=SliceGame.LastBossPhase(e);
                    float launch=g.WorldX+SliceGame.CartOrbit(phase,g.Time+e.Cooldown);
                    var arc=SliceGame.CartAttack(phase,launch);
                    for(int i=1;i<=3;i++){
                        float time=.10f*i;
                        float y=arc.y+arc.dy*time+.5f*arc.gravity*time*time;
                        SignalDiamond(arc.x-g.CameraX+arc.dx*time,y,2+3*progress,MedusaSignal);
                    }
                }
            }

            float groundHitTop=612-221*g.FigureScale-8;
            const float edgeLead=.65f, dropLead=.62f;
            float leftTime=edgeLead,rightTime=edgeLead,leftY=0,rightY=0;
            foreach(var p in g.Hazards){
                float x=p.x-g.CameraX;
                if(kind==LastKind.King&&p.kind==1&&p.y<groundHitTop&&p.dy>=0){
                    // Use the committed drop columns and the first grounded hit height.
                    float distance=groundHitTop-p.y;
                    float remaining=2*distance/(p.dy+(float)Math.Sqrt(p.dy*p.dy+2*p.gravity*distance));
                    if(remaining<=dropLead)
                        SignalZone(x-FallingRadius,x+FallingRadius,1-remaining/dropLead,DropSignal);
                }
                bool fromLeft=x<0&&p.dx>0, fromRight=x>SignalWidth&&p.dx<0;
                if(!fromLeft&&!fromRight)continue;
                float remainingToEdge=((fromLeft?0:SignalWidth)-x)/p.dx;
                if(!(remainingToEdge<(fromLeft?leftTime:rightTime))||p.age+remainingToEdge>3.2f)continue;
                float y=p.y+p.dy*remainingToEdge+.5f*p.gravity*remainingToEdge*remainingToEdge;
                if(!(y>=0&&y<=SignalGround))continue;
                if(fromLeft){leftTime=remainingToEdge;leftY=y;}
                else{rightTime=remainingToEdge;rightY=y;}
            }
            string color=kind==LastKind.King?TailSignal:kind==LastKind.Chief?SeedSignal:MedusaSignal;
            if(leftTime<edgeLead)SignalEdge(1,leftY,color);
            if(rightTime<edgeLead)SignalEdge(-1,rightY,color);
        }

        void RoofHazardSignals(SliceGame g)
        {
            float x=g.EngineWorld-g.CameraX,t=g.CycleTime,flight=g.PassengerTime;
            if(flight<0){
                SignalLaunch(x-PassengerLaunchOffset,SignalGround-PassengerStartRise,-1,Unit(1+flight/.55f),RoofSignal);
            }else if(flight>=.52f*PassengerFlight&&flight<PassengerFlight){
                // The engine stands still throughout this flight. Recover the locked target
                // from the passenger's current position and the interpolation used by RoofStep.
                const float riseSlope=PassengerArc-PassengerStartRise;
                float hit=(riseSlope+(float)Math.Sqrt(riseSlope*riseSlope+
                    4*PassengerArc*(PassengerStartRise-PassengerHitHeight)))/(2*PassengerArc);
                float p=flight/PassengerFlight;
                if(p<hit){
                    float launch=x-PassengerLaunchOffset;
                    float target=launch+(g.PassengerTarget-g.CameraX-launch);
                    float entry=launch+(target-launch)*hit;
                    SignalZone(Math.Min(entry,target)-PassengerRadius,Math.Max(entry,target)+PassengerRadius,
                        Unit((p-.52f)/(hit-.52f)),RoofSignal);
                }
            }
            if(g.EngineWarning){
                // The headlamp marks the front face of the contact box above the rail chevrons.
                SignalLaunch(x-RamRadius,SignalGround-RamHeight,-1,
                    (t-SliceGame.EngineHornStart)/(SliceGame.EngineRamStart-SliceGame.EngineHornStart),RoofSignal);
            }
            if(g.ReturnWarning){
                SignalLaunch(x+RamRadius,SignalGround-RamHeight,1,
                    (t-SliceGame.EngineReturnHorn)/(SliceGame.EngineReturnStart-SliceGame.EngineReturnHorn),RoofSignal);
            }
        }

        void SignalLaunch(float x,float y,int direction,float progress,string color)
        {
            if((x<0&&direction>0)||(x>SignalWidth&&direction<0)){
                SignalEdge(direction,y,color);
                return;
            }
            SignalDiamond(x,y,5+5*progress,"2D201BC8");
            SignalDiamond(x,y,2+4*progress,color);
            SignalArrow(x+direction*(13+10*progress),y,direction,10,color);
        }

        void SignalEdge(int direction,float y,string color)
        {
            float x=direction>0?24:SignalWidth-24;
            y=Math.Max(200,Math.Min(595,y));
            SignalMark(x-15,y-12,30,24,"2D201BD9",0,6,6,0,24,0,30,6,30,18,24,24,6,24,0,18);
            SignalArrow(x,y,direction,16,color);
        }

        void SignalZone(float left,float right,float progress,string color)
        {
            float a=Math.Max(8,left),b=Math.Min(SignalWidth-8,right);
            if(!(b>a))return;
            SignalMark(a,SignalGround-4,b-a,2,"2D201BC8");
            float h=6+5*progress;
            if(left>=8)SignalMark(left,SignalGround-3-h,2,h,color);
            if(right<=SignalWidth-8)SignalMark(right-2,SignalGround-3-h,2,h,color);
            SignalDiamond(a+(b-a)*.5f,SignalGround-7,2+2*progress,color);
        }

        void SignalArrow(float x,float y,int direction,float size,string color)
        {
            float half=size*.5f;
            if(direction>0)SignalMark(x-half,y-half,size,size,color,0,0,size,half,0,size);
            else SignalMark(x-half,y-half,size,size,color,size,0,size,size,0,half);
        }

        void SignalDiamond(float x,float y,float radius,string color)
        {
            float d=2*radius;
            SignalMark(x-radius,y-radius,d,d,color,radius,0,d,radius,radius,d,0,radius);
        }

        void RankSeal(SliceGame.Foe e,float x,float bar)
        {
            // Both slots sit beside the HP bar, below the tactic label.
            if(!(x>-52&&x<SignalWidth+52))return;
            float side=x+77<=SignalWidth-8?68:-68;
            DrawRankSeal(e.TacticRole,x+side,bar+9,9);
        }

        void PortraitSeal(int index,float x,float y)
        {
            float radius=Math.Min(22,Math.Min(Math.Min(x,SignalWidth-x),Math.Min(y,SignalHeight-y)));
            if(!(radius>=1))return;
            switch(index){
                case 1: DrawRankSeal(SliceGame.TacticRank.Ring,x,y,radius); break;
                case 2: DrawRankSeal(SliceGame.TacticRank.Wave,x,y,radius); break;
                case 3: DrawRankSeal(SliceGame.TacticRank.Mark,x,y,radius); break;
            }
        }

        void DrawRankSeal(SliceGame.TacticRank rank,float x,float y,float r)
        {
            const string rim="211D19", amber="FFC35F", teal="75E4D4", pink="FF8AB8";
            float d=2*r;
            switch(rank){
                case SliceGame.TacticRank.Ring:
                    SignalOctagon(x,y,r,rim);
                    SignalOctagon(x,y,r*.79f,amber);
                    SignalOctagon(x,y,r*.43f,rim);
                    break;
                case SliceGame.TacticRank.Wave:
                    SignalMark(x-r,y-r,d,d,rim,0,r*1.52f,r*.74f,r*.36f,r*1.18f,r*.36f,
                        d,r*.75f,d,r*1.19f,r*1.26f,r*1.64f,0,r*1.64f);
                    SignalMark(x-r*.77f,y-r*.49f,r*1.53f,r,teal,
                        0,r,r*.60f,0,r*.96f,0,r*1.53f,r*.24f,r*1.53f,r*.49f,r*.60f,r);
                    break;
                case SliceGame.TacticRank.Mark:
                    SignalDiamond(x,y,r,rim);
                    SignalDiamond(x,y,r*.78f,pink);
                    SignalMark(x-r*.44f,y-r*.09f,r*.88f,r*.18f,rim);
                    SignalMark(x-r*.09f,y-r*.44f,r*.18f,r*.88f,rim);
                    SignalDiamond(x,y,r*.13f,pink);
                    break;
            }
        }

        void SignalOctagon(float x,float y,float r,string color)
        {
            float d=2*r,cut=r*.59f,far=d-cut;
            SignalMark(x-r,y-r,d,d,color,cut,0,far,0,d,cut,d,far,far,d,cut,d,0,far,0,cut);
        }

        void SignalMark(float x,float y,float w,float h,string color,params float[] outline)
        {
            if(!(x>=0&&y>=0&&w>0&&h>0&&x+w<=SignalWidth&&y+h<=SignalHeight))return;
            if(outline.Length==0)Box(x,y,w,h,color);
            else Cutout(x,y,w,h,color,outline);
        }
    }
}
