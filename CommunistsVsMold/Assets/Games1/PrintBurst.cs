using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private const float PrintMarkTop = 75f;
        private const float PrintMarkBottom = 621f;
        private static readonly float[] BurstRows = { .23f, .48f, .73f, 1f };
        private static readonly float[][] BurstColumns =
        {
            new[] { .27f, .73f, 1f },       // Head and its outer edges
            new[] { .18f, .51f, .81f, 1f }, // Sleeves and shoulders
            new[] { .35f, .77f, 1f },       // Torso and coat panels
            new[] { .53f, 1f }              // Legs and lower hems
        };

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
            float facing = sprite.flip ? -1f : 1f;
            float travel = direction == 0 ? facing : Math.Sign(direction);
            uint grain = unchecked((uint)seed);
            uint motion = grain ^ 0x9E3779B9u;
            int columnsAvailable = Math.Min(10, sourceWidth);
            bool useZones = sourceWidth >= 4 && sourceHeight >= BurstRows.Length;
            int rows = useZones ? BurstRows.Length
                : Math.Min(sourceHeight, Math.Max(3, (10 + columnsAvailable - 1) / columnsAvailable));
            int parts = Math.Min(10, rows * columnsAvailable);
            int top = 0;
            for (int row = 0; row < rows; row++)
            {
                int bottom = useZones
                    ? PrintZoneCut(sourceHeight, top, row + 1, rows, BurstRows[row], ref grain)
                    : PrintCut(sourceHeight, top, row + 1, rows, ref grain);
                int columns = useZones ? BurstColumns[row].Length
                    : (parts * (row + 1) + rows / 2) / rows - (parts * row + rows / 2) / rows;
                int left = 0;
                for (int column = 0; column < columns; column++)
                {
                    int right = useZones
                        ? PrintZoneCut(sourceWidth, left, column + 1, columns, BurstColumns[row][column], ref grain)
                        : PrintCut(sourceWidth, left, column + 1, columns, ref grain);
                    int displayLeft = sprite.flip ? sourceWidth - right : left;
                    float width = (right - left) * scaleX;
                    float height = (bottom - top) * scaleY;
                    float localX = displayLeft * scaleX + width * .5f;
                    float localY = top * scaleY + height * .5f;
                    float side = 2f * localX / sprite.w - 1f;
                    float level = localY / sprite.h;
                    float area = ((right - left) / (float)sourceWidth) * ((bottom - top) / (float)sourceHeight);
                    float mass = Unit(7.5f * area + .2f * level);
                    var piece = new StageMark
                    {
                        art = sprite.art,
                        l = sprite.l + left,
                        t = sprite.t + top,
                        r = sprite.l + right,
                        b = sprite.t + bottom,
                        flip = sprite.flip,
                        w = width,
                        h = height
                    };
                    PrintBurstPiece(piece, sprite.x + localX, sprite.y + top * scaleY + height,
                        side, level, mass, elapsed, travel, facing, floor, ref motion);
                    left = right;
                }
                top = bottom;
            }

            uint redSeed = motion ^ 0x523AFF13u;
            PrintInk(sprite, elapsed, travel, floor, true, ref redSeed);
            PrintInk(sprite, elapsed, travel, floor, false, ref motion);
        }

        private void PrintBurstPiece(StageMark piece, float startX, float startBottom, float side,
            float level, float mass, float elapsed, float travel, float facing, float floor, ref uint random)
        {
            float lightness = 1f - mass;
            float speedX = travel * (185f + 145f * lightness + 110f * PrintRandom(ref random))
                + side * (145f + 115f * lightness) + facing * (PrintRandom(ref random) - .5f) * 80f;
            float speedY = -155f - 305f * lightness - 85f * PrintRandom(ref random) + 56f * level;
            float spin = facing * (150f + 260f * lightness + 160f * PrintRandom(ref random))
                * (PrintRandom(ref random) < .5f ? -1f : 1f);
            float lifetime = .58f + .24f * PrintRandom(ref random);
            float fade = Unit((lifetime - elapsed) / .28f);
            if (fade <= 0f)
                return;

            float edge = Math.Max(floor, startBottom);
            float gravity = 910f + 1050f * mass;
            float impactSpeed = (float)Math.Sqrt(speedY * speedY + 2f * gravity * (edge - startBottom));
            float impactTime = (impactSpeed - speedY) / gravity;
            float airTime = Math.Min(elapsed, impactTime);
            float groundTime = elapsed - airTime;
            float rebound = (.16f + .18f * lightness) * impactSpeed;
            float bottom = groundTime > 0f
                ? edge + Math.Min(0f, groundTime * (.5f * gravity * groundTime - rebound))
                : startBottom + airTime * (speedY + .5f * gravity * airTime);
            float slideTime = .10f + .16f * lightness;
            float slide = groundTime / (1f + groundTime / slideTime);
            float distance = speedX * (airTime + slide);
            // Ease the spread at the sides of the playfield so the early burst stays visible.
            float room = Math.Max(0f, speedX < 0f ? startX : 1280f - startX);
            float centerX = startX + distance * (room / Math.Max(1f, room + Math.Abs(distance)));
            float scale = Math.Min(fade * (.65f + .35f * fade), (PrintMarkBottom - PrintMarkTop) / (piece.w + piece.h));
            piece.w *= scale;
            piece.h *= scale;
            PrintMark(piece, centerX, bottom, spin * (airTime + .45f * slide), edge, anchorBottom: true);
        }

        private const float BloodPrintTop = 83f;
        private const float BloodPrintBottom = 606f;
        private const float BloodPrintEdgeWidth = 448f;

        // The brief wash crosses the playfield. Dense ink stays in the side lanes.
        void BloodPrint(float age, float originX, float originY, int seed)
        {
            float opacity = Unit(age / .065f) * Unit((SliceGame.SprayDuration - age) / .46f);
            if (opacity <= 0f)
                return;

            uint random = unchecked((uint)seed) ^ 0xC8217ABDu;
            string Hex(int alpha) => ((int)(opacity * alpha)).ToString("X2");
            string stain = "700810" + Hex(228);
            string redInk = "AC0B13" + Hex(223);
            string light = "F95337" + Hex(176);
            float direction = originX < 640f ? 1f : -1f;
            float edge = direction > 0f ? 0f : 1280f;
            float unexpanded = 1f - Unit(age / .17f);
            float expansion = 1f - unexpanded * unexpanded * unexpanded;
            float drip = Unit((age - .12f) / .88f);
            float y = Math.Max(192f, Math.Min(435f, originY - 93f));
            float wash = Unit(1f - age / .38f);
            int washAlpha = (int)(43f * wash * wash);
            if ((int)(opacity * washAlpha) > 0)
                Box(0f, BloodPrintTop, 1280f, BloodPrintBottom - BloodPrintTop, "9D0710" + Hex(washAlpha));

            for (int i = 0; i < 5; i++)
            {
                float sign = i % 2 == 0 ? direction : -direction;
                float px = sign == direction ? edge : 1280f - edge;
                float cy = i == 0 ? y : i == 1 ? 255f + 60f * PrintRandom(ref random)
                    : i == 2 ? 164f : i == 3 ? 482f : 510f;
                float radius = expansion * (i == 0 ? 132f : i == 1 ? 82f : i == 2 ? 59f : 49f);
                float inset = radius * (i < 2 ? .6f : 1.65f);
                float cx = px + sign * inset;
                int fanSeed = unchecked(seed + i * 59);
                InkFan(cx, cy, radius, sign, fanSeed, stain);
                InkFan(cx - sign * radius * .08f, cy - radius * .035f, radius * .86f, sign, fanSeed, redInk);

                int splashes = i == 0 ? 12 : 5;
                for (int j = 0; j < splashes; j++)
                {
                    float angle = PrintRandom(ref random) * 2f - 1f;
                    float reach = .75f + 2.55f * PrintRandom(ref random);
                    float width = radius * (.045f + .14f * PrintRandom(ref random));
                    float length = Math.Min(radius * reach, BloodPrintEdgeWidth - inset - 2f * width);
                    float tx = cx + sign * length;
                    float ty = Math.Max(BloodPrintTop + 2f * width,
                        Math.Min(BloodPrintBottom - 2f * width, cy + angle * length * .72f));

                    if ((j & 1) == 0)
                    {
                        float dy = ty - cy;
                        float dx = tx - cx;
                        Cutout(cx, cy, length + width, Math.Abs(dy) + width, stain,
                            0f, -width * .82f, dx, dy - width * .09f, dx, dy + width * .09f, 0f, width);
                    }

                    Blot(tx, ty, width * .76f, j % 3 == 0 ? stain : redInk);
                    if (j % 3 == 0)
                        Blot(tx + sign * width, ty + width * 1.25f, width * .24f, stain);
                    if (width > 6f)
                        Stroke(tx - width * .35f, ty - width * .38f, tx + width * .14f, ty - width * .49f, 1.4f, light);
                }

                for (int j = 0; j < 3; j++)
                {
                    float width = radius * (.07f + .018f * j);
                    if (width < .5f)
                        continue;

                    float x = cx + sign * radius * (.18f + .27f * j);
                    float top = cy + radius * .2f;
                    float length = radius * (.38f + drip * (j == 1 ? 1.8f : 1.04f));
                    float bottom = Math.Min(BloodPrintBottom - width, top + length);
                    float lean = sign * width * .42f;
                    Cutout(x - width, top, 2f * width, bottom - top, stain,
                        0f, 0f, 2f * width, 0f, (1.42f * width) - lean, bottom - top,
                        (.58f * width) - lean, bottom - top);
                    float bead = width * Unit(drip * 6f);
                    if (bead >= .5f)
                    {
                        Blot(x - lean, bottom, bead, stain);
                        Stroke(x, top, x - lean * .7f, bottom - width, bead * .66f, redInk);
                    }
                }
            }

            // Flecks fan out from the impact and appear once they reach the side lanes.
            for (int i = 0; i < 19; i++)
            {
                float t = Unit(age * (3f + PrintRandom(ref random) * 4f));
                float side = i % 4 == 0 ? -direction : direction;
                float x = originX + ((side == direction ? edge : 1280f - edge) - originX) * t
                    + side * (22f + 304f * PrintRandom(ref random)) * t;
                float target = 120f + 430f * PrintRandom(ref random);
                float sy = originY + (target - originY) * t - 86f * t * (1f - t);
                float r = (3 + i % 9) * t;
                if ((x + r <= BloodPrintEdgeWidth || x - r >= 1280f - BloodPrintEdgeWidth) &&
                    sy - r >= BloodPrintTop && sy + r <= BloodPrintBottom)
                    Blot(x, sy, r, i % 2 == 0 ? stain : redInk);
            }
        }

        // The first vertex anchors a triangle fan. Repeating the rim vertex
        // closes it identically in Unity's mesh and the browser's filled path.
        void InkFan(float x, float y, float r, float sign, int seed, string ink)
        {
            if (r < 1f)
                return;

            uint random = unchecked((uint)seed);
            const int count = 64;
            var fan = new float[2 * count + 4];
            fan[0] = fan[1] = r;
            for (int j = 0; j < count; j++)
            {
                double a = (j + .22 * PrintRandom(ref random)) * Math.PI * 2 / count;
                float reach = .69f + .16f * (float)Math.Sin(a * 5 + seed) + .2f * PrintRandom(ref random);
                float spike = PrintRandom(ref random);
                if (spike > .77f)
                    reach += (spike - .77f) * 4.5f;

                float dx = (float)Math.Cos(a) * r * reach;
                float dy = (float)Math.Sin(a) * r * reach;
                fan[2 + j * 2] = r + dx * 1.28f;
                fan[3 + j * 2] = r + Math.Max(BloodPrintTop - y,
                    Math.Min(BloodPrintBottom - y, dy * .76f - dx * sign * .18f));
            }
            fan[fan.Length - 2] = fan[2];
            fan[fan.Length - 1] = fan[3];
            Cutout(x - r, y - r, 2f * r, 2f * r, ink, fan);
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

        private static int PrintZoneCut(int length, int previous, int index, int count, float fraction, ref uint random)
        {
            if (index == count)
                return length;

            float jitter = (PrintRandom(ref random) - .5f) * .56f / count;
            int cut = (int)(length * (fraction + jitter) + .5f);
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

            float originX = sprite.x + sprite.w * (.5f + travel * (red ? .08f : -.13f));
            float originY = sprite.y + sprite.h * (red ? .56f : .41f);
            int count = red ? 12 : 7;
            for (int fleck = 0; fleck < count; fleck++)
            {
                float startY = originY + sprite.h * .24f * (PrintRandom(ref random) - .5f);
                float speedX = travel * (red ? 195f + 380f * PrintRandom(ref random)
                    : 85f - 310f * PrintRandom(ref random));
                float speedY = (PrintRandom(ref random) - .83f) * (red ? 420f : 285f);
                float reach = (3f + 17f * PrintRandom(ref random)) * opacity;
                float width = (1.2f + 4f * PrintRandom(ref random)) * opacity;
                float radius = reach + width;
                if (radius < .5f)
                    continue;

                float x = originX + speedX * elapsed;
                if (x + radius < 0f || x - radius > 1280f)
                    continue;

                float edge = Math.Max(floor, startY);
                float y = Math.Max(BloodPrintTop + radius,
                    Math.Min(PrintFall(startY, speedY, edge, elapsed), Math.Min(edge, BloodPrintBottom) - radius));
                float length = (float)Math.Sqrt(speedX * speedX + speedY * speedY);
                float dx = speedX / Math.Max(1f, length);
                float dy = speedY / Math.Max(1f, length);
                float tailX = dx * reach;
                float tailY = dy * reach;
                float rimX = -dy * width;
                float rimY = dx * width;
                string pigment = red
                    ? (fleck % 3 == 0 ? "700810" : fleck % 3 == 1 ? "AC0B13" : "E45135")
                    : (fleck % 3 == 0 ? "C58539" : "FFE08A");
                string ink = pigment + ((int)(255f * opacity)).ToString("X2");
                Cutout(x - radius, y - radius, 2f * radius, 2f * radius, ink,
                    radius - tailX, radius - tailY,
                    radius + rimX, radius + rimY,
                    radius + .45f * tailX + .65f * rimX, radius + .45f * tailY + .65f * rimY,
                    radius + .65f * tailX, radius + .65f * tailY,
                    radius + .45f * tailX - .65f * rimX, radius + .45f * tailY - .65f * rimY,
                    radius - rimX, radius - rimY);
            }
        }

        private void PrintMark(StageMark mark, float centerX, float centerY, float angle, float edge)
        {
            PrintMark(mark, centerX, centerY, angle, edge, anchorBottom: false);
        }

        private void PrintMark(StageMark mark, float centerX, float centerY, float angle, float edge, bool anchorBottom)
        {
            double radians = angle * (Math.PI / 180.0);
            float cosine = (float)Math.Cos(radians);
            float sine = (float)Math.Sin(radians);
            float halfWidth = mark.w * .5f;
            float halfHeight = mark.h * .5f;
            float extentY = Math.Abs(sine) * halfWidth + Math.Abs(cosine) * halfHeight;
            if (anchorBottom)
                centerY -= extentY;
            if (centerX < -mark.w - mark.h || centerX > 1280f + mark.w + mark.h)
                return;
            centerY = Math.Max(PrintMarkTop + extentY, Math.Min(centerY, Math.Min(edge, PrintMarkBottom) - extentY));

            // The renderer rotates around the upper-left corner.
            mark.x = centerX - (cosine * halfWidth - sine * halfHeight);
            mark.y = centerY - (sine * halfWidth + cosine * halfHeight);
            mark.angle = angle;
            marks.Add(mark);
        }
    }
}
