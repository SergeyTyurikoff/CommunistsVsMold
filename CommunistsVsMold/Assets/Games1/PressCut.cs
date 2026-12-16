using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        // The caller supplies normalized progress over 0.48 seconds.
        void PressCut(int chapter, float progress, bool intoRoad)
        {
            if (!(progress > 0f && progress < 1f)) return;

            bool alternate = (chapter & 1) == 0;
            string key = intoRoad ? "243D3B" : "462C33";
            string dye = intoRoad ? (alternate ? "407B73" : "527957")
                : (alternate ? "A55A58" : "A55642");
            string warm = intoRoad ? "BB9256" : "C99374";

            float delay = intoRoad ? .055f : .14f;
            PressRibbon(progress / (1f - delay), 1f, intoRoad, key, dye, warm);
            PressRibbon((progress - delay) / (1f - delay), -1f, intoRoad, key, dye, warm);
        }

        void PressRibbon(float progress, float side, bool intoRoad, string key, string dye, string warm)
        {
            float lay = PrintFightEase(progress / (intoRoad ? .29f : .38f));
            float peel = PrintFightEase((progress - (intoRoad ? .38f : .49f)) / (intoRoad ? .62f : .51f));
            float coverage = lay * (1f - peel);
            if (coverage < .004f) return;

            // Both ink plates and all the cuts use the same moving coordinates.
            float inset = 25f + 18f * lay - (intoRoad ? 13f : 28f) * peel;
            float lift = intoRoad ? 150f - 36f * PrintFightEase(progress)
                : -124f + 42f * peel - 23f * (1f - lay);
            float x = side > 0f ? inset : 1280f - inset;
            float y = 360f + side * lift;
            float runX = side * (intoRoad ? 143f : 114f) * (.77f + .23f * lay);
            float runY = side * (intoRoad ? -185f : 168f) * (.85f + .15f * lay);
            float width = (.46f + .54f * lay) * (1f - (intoRoad ? .25f : .62f) * peel);
            float crossX = side * (intoRoad ? 63f : 80f) * width;
            float crossY = side * (intoRoad ? 19f : -28f) * width;

            string dark = PrintFightInk(key, coverage * .88f);
            string ink = PrintFightInk(dye, coverage * .93f);
            string accent = PrintFightInk(warm, coverage * .81f);
            void PressRibbonMark(string color, params float[] points)
                => PressPlate(color, x, y, runX, runY, crossX, crossY, points);

            PressRibbonMark(dark, 0f,.24f, .15f,-.04f, .91f,.04f, 1f,.23f,
                .90f,.76f, .13f,.91f, .04f,.67f);
            PressRibbonMark(ink, .07f,.42f, .18f,.22f, .97f,.18f, .89f,.67f,
                .19f,.82f, .10f,.67f);

            // Small tears extend from the same sloping edge as the color plate.
            for (int i = 0; i < 7; i++)
            {
                float t = .19f + i * .096f;
                float edge = .82f - i * .096f * (.15f / .70f);
                float tip = intoRoad ? .105f + .06f * (i % 3) : .15f + .075f * (i % 2);
                PressRibbonMark(ink, t,edge - .012f, t + .082f,edge - .030f,
                    t + (intoRoad ? .056f : .022f),edge + tip);
            }

            if (intoRoad)
            {
                PressRibbonMark(accent, .10f,.21f, .29f,-.12f, .89f,-.21f, .75f,.02f);
                PressRibbonMark(dark, .12f,.46f, .28f,.32f, .86f,.29f, .67f,.39f);
                PressRibbonMark(dark, .18f,.61f, .32f,.48f, .71f,.44f, .58f,.53f);
            }
            else
            {
                PressRibbonMark(accent, .24f,1.08f, .48f,.97f, .74f,.91f, .59f,1.09f, .34f,1.20f);
                for (int i = 0; i < 4; i++)
                {
                    float t = .23f + i * .139f;
                    float edge = .63f - i * .032f;
                    PressRibbonMark(dark, t,edge, t + .04f,edge - .24f, t + .074f,edge - .27f,
                        t + .038f,edge - .059f);
                }
            }
        }

        // The caller supplies normalized progress over 0.33 seconds and the canvas hit point.
        void ReplyCut(float x, float y, float progress, string color)
        {
            if (!(progress > 0f && progress < 1f)) return;

            float bite = PrintFightEase(progress / .16f);
            float travel = PrintFightEase(progress);
            float coverage = bite * (1f - PrintFightEase((progress - .24f) / .76f));
            if (coverage < .004f) return;

            // The short opposing cuts catch the blow before the longer cuts drive inward.
            float side = x < 640f ? 1f : -1f;
            float rise = y < 130f ? 1f : -1f;
            float runX = side * (53f + 63f * bite + 15f * travel);
            float runY = rise * (20f + 19f * bite);
            float crossY = 50f - 16f * travel;
            string dark = PrintFightInk(Black, coverage * .90f);
            string ink = PrintFightInk(color, coverage * .94f);
            string accent = PrintFightInk(Cream, coverage * .61f);
            void PressReplyMark(string paint, params float[] points)
                => PressPlate(paint, x, y, runX, runY, side * 11f, crossY, points);

            PressReplyMark(dark, -.31f,-.34f, -.08f,-.28f, .08f,-.06f, -.05f,.01f);
            PressReplyMark(ink, -.25f,.44f, -.06f,.17f, .08f,.09f, -.07f,.36f);
            PressReplyMark(dark, .06f,-.11f, .38f,-.24f, .98f,-.10f, .63f,.04f, .18f,.10f);
            PressReplyMark(ink, .15f,-.07f, .43f,-.15f, .98f,-.10f, .58f,-.01f);
            PressReplyMark(ink, .20f,.28f, .45f,.15f, .83f,.17f, .52f,.33f);
            PressReplyMark(accent, .24f,-.34f, .49f,-.50f, .77f,-.49f, .54f,-.34f);
        }

        void PressPlate(string color, float x, float y, float runX, float runY,
            float crossX, float crossY, float[] points)
        {
            float left = float.PositiveInfinity, top = float.PositiveInfinity;
            float right = float.NegativeInfinity, bottom = float.NegativeInfinity;
            for (int i = 0; i < points.Length; i += 2)
            {
                float px = x + points[i] * runX + points[i + 1] * crossX;
                float py = y + points[i] * runY + points[i + 1] * crossY;
                points[i] = px;
                points[i + 1] = py;
                left = Math.Min(left, px);
                top = Math.Min(top, py);
                right = Math.Max(right, px);
                bottom = Math.Max(bottom, py);
            }

            for (int i = 0; i < points.Length; i += 2)
            {
                points[i] -= left;
                points[i + 1] -= top;
            }

            // Preserve clockwise winding when the projection is mirrored.
            if (runX * crossY < runY * crossX)
            {
                for (int i = 0, opposite = points.Length - 2; i < opposite; i += 2, opposite -= 2)
                {
                    (points[i], points[opposite]) = (points[opposite], points[i]);
                    (points[i + 1], points[opposite + 1]) = (points[opposite + 1], points[i + 1]);
                }
            }
            Cutout(left, top, right - left, bottom - top, color, points);
        }
    }
}
