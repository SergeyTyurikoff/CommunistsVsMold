using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        // "conductor" remains the serialized key of the sixth weapon in old saves.
        internal bool LightEffects;
        internal float WrapAir,WrapBurst,WrapX,WrapY,WrapBeat,WrapSpan,WrapRadius;
        internal int WrapCount,WrapFlavour;
        float wrapFrom,wrapTop,wrapTo,wrapBottom;
        int wrapPower,wrapSide;
        bool wrapHot;
        bool LaunchWrap()
        {
            if(WrapAir>0)return false;
            wrapSide=Facing;
            wrapFrom=WorldX+Facing*(Mounted?98:78);
            wrapTop=LaunchY;
            float reach=600;
            wrapBottom=552-Height;
            if(aimed){
                reach=Math.Min(850,Math.Max(65,Math.Abs(aimX-X)));
                wrapBottom=Math.Max(65,Math.Min(604-Math.Min(0,Height),aimY));
            }else{
                float best=835;
                foreach(var e in Enemies){
                    float forward=(e.World-WorldX)*Facing;
                    if(e.Health<=0||forward<0||forward>best||Hidden(e)||e.Dormant||WaitingForLastLine(e))continue;
                    best=forward;
                    reach=Math.Max(65,forward);
                    wrapBottom=(e.Foot+e.Top)*.5f;
                }
            }
            if(!aimed&&Giant is { Hp: >0 } target){
                float ahead=(target.At-WorldX)*Facing;
                if(ahead>0&&ahead<=reach){reach=Math.Max(65,ahead);wrapBottom=410;}
            }
            wrapTo=WorldX+Facing*reach;
            WrapX=wrapFrom;WrapY=wrapTop;
            WrapAir=WrapSpan=.19f+.00028f*reach;
            WrapFlavour=WrapCount++%5;
            WrapRadius=(Mastered?253:198)+(ArmedMold?55:0);
            wrapHot=ActiveCharm(10)||WrapFlavour==4;
            wrapPower=(Mastered?6:5)+PowerBonus;
            if(WrapCount%7==0){
                WrapFlavour=0;WrapRadius+=ActiveCharm(10)?57:30;wrapPower+=2;
                MarkMove("ДВОЙНОЕ МЯСО",.8f);
            }
            WrapBeat=2.1f;
            flash=Math.Max(WrapSpan+.1f,.88f*AttackInterval);
            ShotNumber++;ShotItem="conductor";ShotLeft=0;
            SpendRound();
            return true;
        }

        void WrapStep(float dt)
        {
            WrapBeat=Math.Max(0,WrapBeat-dt);
            WrapBurst=Math.Max(0,WrapBurst-dt);
            if(WrapAir<=0)return;
            WrapAir=Math.Max(0,WrapAir-dt);
            float t=1-WrapAir/WrapSpan;
            WrapX=wrapFrom+(wrapTo-wrapFrom)*t;
            WrapY=wrapTop+(wrapBottom-wrapTop)*t-4*t*(1-t)*Math.Min(148,Math.Abs(wrapTo-wrapFrom)*.24f);
            if(WrapAir>0)return;
            WrapBurst=.58f;
            SmashAt(WrapX,WrapY,WrapRadius,wrapSide);
            HeavyContact();
            if(Giant is { Hp: >0 } titan&&Math.Abs(titan.At-WrapX)<=WrapRadius+60&&
               WrapY>=117-WrapRadius&&WrapY<=612+WrapRadius)
                HitTitan(titan,wrapPower,Math.Clamp(WrapY,117,612),wrapSide);
            foreach(var e in Enemies){
                if(e.Health<=0||Entering(e)||e.Dormant||WaitingForLastLine(e))continue;
                float dx=e.World-WrapX,dy=Math.Max(0,Math.Max(e.Top-WrapY,WrapY-e.Foot));
                float r=dx*dx+dy*dy;
                if(r>WrapRadius*WrapRadius)continue;
                int hit=r<WrapRadius*WrapRadius*.38f?wrapPower:Math.Max(2,wrapPower-2);
                Damage(e,hit,weapon:true,source:"conductor");
                if(!MobileFoe(e))continue;
                ThrowFoe(e,Math.Abs(dx)<24?wrapSide:Math.Sign(dx),ArmedMold?290:Mastered?210:165);
                if(e.Health>1&&wrapHot){e.VenomTimer=.35f;e.VenomTicks=2;}
                if(e.Health>0&&WrapFlavour==3)e.Stagger=.85f;
            }
        }

        public sealed partial class Foe
        {
            internal bool Winged, Diving;
        }

        // A hovering gunner and a diving courier share the existing spore and rush tells.
        void PrepareWings()
        {
            if(Id is not ("03.04" or "04.01" or "05.03" or "06.01" or "07.03" or "10.02" or "10.03" or "09.03"))return;
            int flying=0;
            foreach(var e in Enemies){
                if(e.Strain!=FoeStrain.None||e.Crew||e.Ceiling||e.Kind!=LastKind.Plain||e.Walker||
                   e.Style==Foe.Brute||e.NoReward||e.PounceEnabled||e.World<origin+450)continue;
                if(flying==0&&e.Style!=Foe.Spitter&&Chapter<9)continue;
                e.Winged=true;
                e.Diving=e.Style!=Foe.Spitter;
                if(!e.Diving)e.Strain=FoeStrain.FloatingSpore;
                e.Hover=e.Diving?136:114;
                if(++flying>=(Chapter>=6?3:2))break;
            }
        }

        void WingFlight(Foe e,float player,float dt)
        {
            if(!e.Winged||!e.Diving||e.Health<=0)return;
            float dist=Math.Abs(e.World-player);
            float target=e.Stagger>0?0:Math.Max(0,Height-e.Rise)+Math.Min(158,Math.Max(0,dist-54)*.58f);
            e.Hover+=(target-e.Hover)*Math.Min(1,dt*11);
        }
    }

    public sealed partial class SliceStage
    {
        static readonly string[] Filling={"B54D22","EF3724","A4D537","F4D6ED","FF9D20"};
        void WrapInk(SliceGame g){
            if(!g.OnRoad||g.WrapAir<=0&&g.WrapBurst<=0)return;
            float x=g.WrapX-g.CameraX,y=g.WrapY;
            if(g.WrapAir>0){
                float spin=g.WrapAir*770;
                Art("shaurmator",0,0,31,680,200,1536,850,width:52);Anchor(.5f,.5f,x,y,spin);
                for(int j=1;j<=3;j++)Blot(x-g.Facing*16*j,y+j*j,6-j,Filling[g.WrapFlavour]);
                return;
            }
            float t=1-g.WrapBurst/.58f;
            if(t<.47f)Burst(x,y,g.WrapRadius*(.5f+.48f*t)*(1-t*.98f),false);
            int count=g.LightEffects?10:17;
            for(int i=0;i<count;i++){
                int cell=(i*5+g.WrapFlavour)%6,col=cell%3*512,row=cell/3*512;
                float side=i%2==0?1:-1;
                float dx=side*g.WrapRadius*(.28f+i%7*.115f);
                float rise=cell==5?172:64+i%5*24;
                float progress=Unit(t*(cell==5?.94f:1.04f+i%3*.16f));
                float px=x+dx*(.18f+.9f*t);
                float floor=605-g.RoadSupport(px+g.CameraX);
                float py=y+(floor-y)*progress-4*rise*progress*(1-progress);
                if(progress>=1)py-=Math.Abs((float)Math.Sin((t*1.35f-1)*9))*13*(1-t);
                float size=(cell==0?48:cell==5?32:40)*(1-.68f*t*t*t);
                Art("food366",0,0,size,col,row,col+512,row+512);
                Anchor(.5f,.5f,px,py,i*75+t*side*(cell==2?445:190));
                if(progress<.97f&&i%2==0)Blot(px-dx*.09f,py+7,5*(1-t),i%4==0?"E94425":"FFEBBB");
            }
        }
        void WingInk(SliceGame g,SliceGame.Foe e,float x){
            float y=e.Foot-131*e.Scale;
            float up=(float)Math.Sin(g.Time*24+e.PlacedX)*38;
            for(int side=-1;side<=1;side+=2){
                for(int k=0;k<3;k++){
                    float a=x+side*(91-13*k)*e.Scale,b=y+up+(k*16-27)*e.Scale;
                    Stroke(x,y,a,b,13,"241C22");
                    Stroke(x,y,a,b,8,e.Diving?"DF6534":"A7CA6A");
                    Stroke(x,y,a,b,2,Cream);
                }
            }
        }
    }
}
