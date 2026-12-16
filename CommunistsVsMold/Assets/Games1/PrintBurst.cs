using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private void PrintBurst(float elapsed, int direction, float floor, int seed)
        {
            if (marks.Count == 0)
                return;

            int last = marks.Count - 1;
            StageMark sprite = marks[last];
            int sourceWidth = sprite.r - sprite.l;
            int sourceHeight = sprite.b - sprite.t;
            if (string.IsNullOrEmpty(sprite.art) || sourceWidth <= 0 || sourceHeight <= 0 ||
                sprite.w <= 0f || sprite.h <= 0f)
                return;

            marks.RemoveAt(last);
            if (!(elapsed >= 0f && elapsed < .82f))
                return;

            float scaleX = sprite.w / sourceWidth;
            float scaleY = sprite.h / sourceHeight;
            float travel = Math.Sign(direction);
            uint grain = unchecked((uint)seed);
            uint motion = grain ^ 0x9E3779B9u;
            int columnsAvailable = Math.Min(10, sourceWidth);
            int rows = Math.Min(sourceHeight, Math.Max(3, (10 + columnsAvailable - 1) / columnsAvailable));
            int parts = Math.Min(10, rows * columnsAvailable);
            int top = 0;
            for (int row = 0; row < rows; row++)
            {
                int bottom = PrintCut(sourceHeight, top, row + 1, rows, ref grain);
                int columns = (parts * (row + 1) + rows / 2) / rows - (parts * row + rows / 2) / rows;
                int left = 0;
                for (int column = 0; column < columns; column++)
                {
                    int right = PrintCut(sourceWidth, left, column + 1, columns, ref grain);
                    int displayLeft = sprite.flip ? sourceWidth - right : left;
                    float width = (right - left) * scaleX;
                    float height = (bottom - top) * scaleY;
                    float localX = displayLeft * scaleX + width * .5f;
                    float localY = top * scaleY + height * .5f;
                    float side = 2f * localX / sprite.w - 1f;
                    float level = 2f * localY / sprite.h - 1f;
                    float speedX = side * (325f + 245f * PrintRandom(ref motion))
                        + travel * (142f + 167f * PrintRandom(ref motion))
                        + (PrintRandom(ref motion) - .5f) * 70f;
                    float speedY = -235f - 410f * PrintRandom(ref motion) + 90f * level;
                    float spin = (180f + 440f * PrintRandom(ref motion))
                        * (PrintRandom(ref motion) < .5f ? -1f : 1f);
                    float lifetime = .56f + .26f * PrintRandom(ref motion);
                    float fade = Unit((lifetime - elapsed) / .32f);

                    if (fade > 0f)
                    {
                        float depth = (row+column)%3==0 ? 1f+.95f*Unit(elapsed*3) : 1f;
                        float scale = fade * (.65f + .35f * fade) * depth;
                        float startY = sprite.y + localY;
                        float edge = Math.Max(floor, startY + height * .5f);
                        var piece = new StageMark
                        {
                            art = sprite.art,
                            l = sprite.l + left,
                            t = sprite.t + top,
                            r = sprite.l + right,
                            b = sprite.t + bottom,
                            flip = sprite.flip,
                            w = width * scale,
                            h = height * scale
                        };
                        PrintMark(piece, sprite.x + localX + speedX * elapsed,
                            PrintFall(startY, speedY, edge - height * .5f, elapsed), spin * elapsed, edge);
                    }
                    left = right;
                }
                top = bottom;
            }

            uint redSeed=motion^0x523AFF13u;
            PrintInk(sprite, elapsed, travel, floor, true, ref redSeed);
            PrintInk(sprite, elapsed, travel, floor, false, ref motion);
        }

        // Screen-space ink sticks to the glass while the camera keeps moving.
        // Leave the central lane open, and stop the longest runs above the HUD.
        void BloodPrint(float age,float originX,float originY,int seed)
        {
            float opacity=Unit(age/.065f)*Unit((SliceGame.SprayDuration-age)/.46f);
            if(opacity<=0)return;
            uint random=unchecked((uint)seed)^0xC8217ABDu;
            string Hex(int a)=>((int)(opacity*a)).ToString("X2");
            string stain="700810"+Hex(215), redInk="AC0B13"+Hex(218), light="F95337"+Hex(176);
            float direction=originX<640?1:-1;
            float edge=direction>0?0:1280;
            float expansion=1-(float)Math.Pow(1-Unit(age/.17f),3);
            float drip=Unit((age-.12f)/.88f);
            float y=Math.Max(192,Math.Min(435,originY-93));
            Box(0,77,1280,537,"9D0710"+Hex((int)(43*Unit(1-age/.38f))));
            for(int i=0;i<5;i++){
                float sign=i==0||i==2||i==4?direction:-direction;
                float px=sign==direction?edge:1280-edge;
                float cy=i==0?y:i==1?255+60*PrintRandom(ref random):i==2?164:i==3?482:510;
                float radius=expansion*(i==0?105:i==1?68:i==2?53:42);
                float cx=px+sign*radius*(i<2?.55f:1.75f);
                InkFan(cx,cy,radius,sign,seed+i*59,stain);
                InkFan(cx-sign*radius*.08f,cy-radius*.035f,radius*.86f,sign,seed+i*59,redInk);
                for(int j=0;j<(i==0?12:5);j++){
                    float a=PrintRandom(ref random)*2-1;
                    float len=radius*(.75f+2.55f*PrintRandom(ref random));
                    float tx=cx+sign*len,ty=Math.Max(104,Math.Min(576,cy+a*len*.72f));
                    float w=radius*(.045f+.14f*PrintRandom(ref random));
                    if((j&1)==0){
                        float dy=ty-cy;
                        float dx=tx-cx;
                        Cutout(cx,cy,Math.Abs(dx)+w,Math.Abs(dy)+w,stain,
                            0,-w*.82f,dx,dy-w*.09f,dx,dy+w*.09f,0,w);
                    }
                    Blot(tx,ty,w*.72f,j%3==0?stain:redInk);
                    Blot(tx+sign*w,ty+w*1.3f,w*.21f,stain);
                    if(w>6)Stroke(tx-w*.35f,ty-w*.38f,tx+w*.14f,ty-w*.49f,1.4f,light);
                    if(j%3==0){
                        float tail=Math.Min(591-ty,drip*(35+78*PrintRandom(ref random)));
                        Stroke(tx,ty,tx+2,ty+tail,Math.Max(1,w*.38f),redInk);
                        Blot(tx+2,ty+tail,w*.53f,redInk);
                    }
                }
                for(int j=0;j<3;j++){
                    float offset=radius*(.21f+.24f*j);
                    float length=drip*radius*(j==1?1.67f:.99f);
                    float top=cy+radius*.24f, bottom=Math.Min(598,top+radius*.4f+length);
                    float x=cx+sign*offset;
                    Stroke(x,top,x+2,bottom,radius*.047f,stain);
                    Blot(x+2,bottom,radius*.052f,stain);
                }
            }
            // Smaller flecks travel out from the impact, with a different scale on each beat.
            for(int i=0;i<19;i++){
                float t=Unit(age*(3+PrintRandom(ref random)*4));
                float side=i%4==0?-direction:direction;
                float x=originX+(side==direction?edge-originX:1280-edge-originX)*t+
                    side*(22+304*PrintRandom(ref random))*t;
                float target=120+430*PrintRandom(ref random);
                float sy=originY+(target-originY)*t-86*t*(1-t);
                if(sy>=98&&sy<=594)Blot(x,sy,(3+i%9)*t,i%2==0?stain:redInk);
            }
        }

        // The first vertex anchors a triangle fan. Repeating the rim vertex
        // closes it identically in Unity's mesh and the browser's filled path.
        void InkFan(float x,float y,float r,float sign,int seed,string ink){
            if(r<1)return;
            uint random=unchecked((uint)seed);
            const int count=88;
            var fan=new float[2*count+4];
            fan[0]=fan[1]=r;
            for(int j=0;j<count;j++){
                double a=(j+.22*PrintRandom(ref random))*Math.PI*2/count;
                float reach=.68f+.16f*(float)Math.Sin(a*5+seed)+.23f*PrintRandom(ref random);
                float spike=PrintRandom(ref random);
                if(spike>.81f)reach+=(spike-.81f)*5.5f;
                float dx=(float)Math.Cos(a)*r*reach;
                float dy=(float)Math.Sin(a)*r*reach;
                fan[2+j*2]=r+dx*1.28f;
                fan[3+j*2]=r+Math.Max(83-y,Math.Min(606-y,dy*.76f-dx*sign*.18f));
            }
            fan[fan.Length-2]=fan[2];fan[fan.Length-1]=fan[3];
            Cutout(x-r,y-r,2*r,2*r,ink,fan);
        }

        void Blot(float x,float y,float r,string ink){
            if(r<.5f||x+r<0||x-r>1280)return;
            Cutout(x-r,y-r,2*r,2*r,ink,0,r*.64f,r*.44f,r*.11f,r*1.28f,0,
                r*1.88f,r*.54f,r*2,r*1.24f,r*1.38f,r*1.92f,r*.61f,r*2,r*.05f,r*1.42f);
        }

        private static int PrintCut(int length, int previous, int index, int count, ref uint random)
        {
            if (index == count)
                return length;

            float jitter = (PrintRandom(ref random) - .5f) * .56f;
            int cut = (int)(length * ((index + jitter) / count) + .5f);
            return Math.Max(previous + 1, Math.Min(length - (count - index), cut));
        }

        private static float PrintRandom(ref uint random)
        {
            random = unchecked(random * 1664525u + 1013904223u);
            return (random >> 8) * (1f / 16777216f);
        }

        private static float PrintFall(float start, float velocity, float rest, float elapsed)
        {
            const float gravity = 1040f;
            float impactSpeed = (float)Math.Sqrt(velocity * velocity + 2f * gravity * Math.Max(0f, rest - start));
            float impactTime = (impactSpeed - velocity) / gravity;
            if (elapsed <= impactTime)
                return start + elapsed * (velocity + .5f * gravity * elapsed);

            float rebound = elapsed - impactTime;
            return rest + Math.Min(0f, rebound * (.5f * gravity * rebound - .28f * impactSpeed));
        }

        private void PrintInk(StageMark sprite, float elapsed, float travel, float floor, bool red, ref uint random)
        {
            float opacity = Unit(elapsed / .045f) * Unit(((red ? .43f : .52f) - elapsed) / .24f);
            if (opacity <= 0f)
                return;

            float startX = sprite.x + sprite.w * (.5f + travel * (red ? .09f : -.14f));
            float startY = sprite.y + sprite.h * (red ? .57f : .42f);
            float edge = Math.Max(floor, startY);
            for (int fleck = 0; fleck < 7; fleck++)
            {
                float scatter = PrintRandom(ref random);
                float speedX = travel * (red ? 235f : -120f) + (scatter - .5f) * 245f;
                float speedY = -65f - 210f * PrintRandom(ref random);
                float width = (fleck == 0 ? 36f : 6f + 20f * PrintRandom(ref random)) * opacity;
                float height = (fleck == 0 ? 11f : 2f + 5f * PrintRandom(ref random)) * opacity;
                string pigment = red
                    ? (fleck % 3 == 0 ? "AD3023" : "E45135")
                    : (fleck % 3 == 0 ? "E5AC4A" : "FFE08A");
                var drop = new StageMark
                {
                    paper = pigment + ((int)(255f * opacity)).ToString("X2"),
                    w = width,
                    h = height
                };
                float angle = (float)(Math.Atan2(speedY, speedX) * (180.0 / Math.PI));
                PrintMark(drop, startX + speedX * elapsed,
                    PrintFall(startY, speedY, edge, elapsed), angle + (scatter - .5f) * 90f * elapsed, edge);
            }
        }

        private void PrintMark(StageMark mark, float centerX, float centerY, float angle, float edge)
        {
            double radians = angle * (Math.PI / 180.0);
            float cosine = (float)Math.Cos(radians);
            float sine = (float)Math.Sin(radians);
            float halfWidth = mark.w * .5f;
            float halfHeight = mark.h * .5f;
            float extentY = Math.Abs(sine) * halfWidth + Math.Abs(cosine) * halfHeight;
            if(centerX < -mark.w-mark.h || centerX>1280+mark.w+mark.h)return;
            centerY = Math.Max(75f+extentY,Math.Min(centerY, Math.Min(edge, 621f) - extentY));

            // The renderer rotates around the upper-left corner.
            mark.x = centerX - (cosine * halfWidth - sine * halfHeight);
            mark.y = centerY - (sine * halfWidth + cosine * halfHeight);
            mark.angle = angle;
            marks.Add(mark);
        }
    }
}
