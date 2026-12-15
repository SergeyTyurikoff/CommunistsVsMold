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
                    float speedX = side * (95f + 80f * PrintRandom(ref motion))
                        + travel * (125f + 105f * PrintRandom(ref motion))
                        + (PrintRandom(ref motion) - .5f) * 70f;
                    float speedY = -110f - 170f * PrintRandom(ref motion) + 52f * level;
                    float spin = (180f + 440f * PrintRandom(ref motion))
                        * (PrintRandom(ref motion) < .5f ? -1f : 1f);
                    float lifetime = .56f + .26f * PrintRandom(ref motion);
                    float fade = Unit((lifetime - elapsed) / .32f);

                    if (fade > 0f)
                    {
                        float scale = fade * (.65f + .35f * fade);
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

            PrintInk(sprite, elapsed, travel, floor, true, ref motion);
            PrintInk(sprite, elapsed, travel, floor, false, ref motion);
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
            centerY = Math.Min(centerY, Math.Min(edge, 621f) - extentY);

            // The renderer rotates around the upper-left corner.
            mark.x = centerX - (cosine * halfWidth - sine * halfHeight);
            mark.y = centerY - (sine * halfWidth + cosine * halfHeight);
            mark.angle = angle;
            marks.Add(mark);
        }
    }
}
