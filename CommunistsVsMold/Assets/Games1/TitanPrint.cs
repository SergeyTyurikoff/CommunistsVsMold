using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private void TitanPrint(float x, float foot, bool left, bool upper, float wind, float strike, float time, float hurt)
        {
            // All four impressions share the same ground contact and collision centre.
            float dir=left?-1:1;
            float breathe=2.5f*(float)Math.Sin(time*3);
            float cx=x-dir*wind*12+dir*strike*8-dir*hurt*6;
            int body=marks.Count;
            if(upper){
                if(strike>0)Art("g1miner",cx+dir*18,foot,325,50,618,583,1254,!left);
                else if(wind>.05f)Art("g1miner",cx,foot,266-7*wind,637,64,1187,612,left);
                else if(hurt>.18f)Art("g1miner",cx,foot,262,715,683,1118,1254,left);
                else Art("g1miner",cx,foot,292+breathe,95,0,530,613,left);
            }else{
                if(strike>0)Art("g1bruiser",cx+dir*45,foot,292,4,643,680,1249,!left);
                else if(wind>.05f)Art("g1bruiser",cx,foot,292-7*wind,642,14,1249,615,!left);
                else if(hurt>.18f)Art("g1bruiser",cx,foot,282,748,642,1198,1249,!left);
                else Art("g1bruiser",cx,foot,292+breathe,70,0,548,615,!left);
            }
            ScaleArt(body,cx,foot,1.74f);
            if(strike<=0)return;
            for(int i=0;i<5;i++){
                float sx=cx+dir*(upper?85+i*12:123+(1-strike)*57);
                float y=foot-(upper?224+(1-strike)*76:118+i*16);
                Stroke(sx,y,sx+dir*(upper?7:61)*strike,y-(upper?66:8)*strike,2+i%2,Gold);
            }
        }
    }
}
