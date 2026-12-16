using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void StreetArena(SliceGame g)
        {
            if (!g.OnRoad) return;
            int phase = g.RivalPhase;
            if (phase < 1 || phase > 3) return;
            float age = Math.Max(0f, g.PhaseAge);

            switch (g.Id)
            {
                case "09.02": VistaSquare(g.Time, age, phase); break;
                case "10.08": VistaMine(g.Time, age, phase); break;
                case "11.06": VistaStorm(g.Time, age, phase, g.CameraX); break;
            }
        }

        void VistaSquare(float time, float age, int phase)
        {
            VistaCornice(42, 168, time, phase == 2 ? age : phase > 2 ? 3f : -1f);
            VistaCornice(942, 157, time, phase == 3 ? age : -1f);

            // Shallow incisions in the paving run below the combat signals.
            for (int i = 0; i < 9; i++)
            {
                float x = 26 + i * 141;
                float y = 629 + i % 3 * 5;
                Stroke(x, y, x + 72 + i % 4 * 13, y - 5, 2, "CC9B716C");
            }
            for (int i = 0; i < phase; i++)
            {
                float grow = i < phase - 1 ? 1f : VistaEase(age * 1.55f);
                if (grow <= 0f) continue;

                float x = i == 0 ? 414 : i == 1 ? 130 : 984;
                float y = 618 + i * 3;
                float span = (i == 0 ? 216 : 150) * grow;
                Stroke(x, y, x + span * .39f, y + 7 * grow, 3, "85654B9A");
                Stroke(x + span * .39f, y + 7 * grow, x + span * .58f, y + 4 * grow, 2, "85654B9A");
                Stroke(x + span * .58f, y + 4 * grow, x + span, y + 11 * grow, 2, "85654B9A");
                Stroke(x + span * .39f, y + 7 * grow, x + span * .47f, y + 18 * grow, 2, "A67D5B8C");
                Stroke(x + span * .59f, y + 9 * grow, x + span * .86f, y + 14 * grow, 2, "DEC09A83");
            }
        }

        void VistaCornice(float x, float y, float time, float damageAge)
        {
            Cutout(x + 9, y + 14, 273, 119, "BD957876", 0, 0, 273, 0, 273, 102, 3, 119);
            for (int i = 0; i < 4; i++)
            {
                float rib = x + 31 + i * 64;
                Stroke(rib, y + 23, rib + 2, y + 113 - i * 3, 7, "9B6F5870");
                Stroke(rib + 6, y + 25, rib + 8, y + 110 - i * 3, 2, "E1BC8F85");
            }
            VistaLedge(x, y, 108, 16);
            VistaLedge(x + 197, y + 1, 93, 16);

            // The loosened block falls into the facade's own dust, well above the paving.
            float fall = VistaEase(damageAge / .84f);
            float scale = 1 - VistaEase((fall - .55f) / .45f);
            if (scale > .01f)
                VistaLedge(x + 103 + 26 * fall, y + 72 * fall * fall, 99 * scale, 16 * scale);

            for (int i = 0; i < 8; i++)
            {
                float drift = (damageAge - .14f - i * .047f) / 1.56f;
                if (drift <= 0f || drift >= 1f) continue;
                float width = (24 + i % 4 * 7) * 4 * drift * (1 - drift);
                float px = x + 109 + i * 10 + (18 + i * 5) * drift;
                float py = y + 24 + i % 3 * 13 + 36 * drift
                    + 3 * drift * (float)Math.Sin(time * 2 + i);
                Cutout(px, py, width, width * .24f, i % 3 == 0 ? "CEA8828C" : "E2C7A884",
                    0, width * .15f, width * .37f, 0, width, width * .09f, width * .68f, width * .24f);
            }
        }

        void VistaLedge(float x, float y, float width, float height)
        {
            Cutout(x, y, width, height, "986C53C7",
                0, height * .21f, width * .89f, 0, width, height * .38f, width * .94f, height,
                width * .05f, height * .95f);
            Stroke(x + width * .05f, y + height * .36f, x + width * .87f, y + height * .17f,
                height * .19f, "E5B689B8");
        }

        void VistaMine(float time, float age, int phase)
        {
            for (int lane = 0; lane < 2; lane++)
            {
                float y = 156 + lane * 54;
                float pitch = lane == 0 ? 22 : -16;
                Stroke(0, y, 1280, y + pitch, 4, "64796DCC");
                Stroke(0, y - 3, 1280, y + pitch - 3, 2, "9BB29A9C");

                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? 124 : 1156;
                    float top = y + pitch * x / 1280f;
                    Stroke(x - 20, top - 24, x, top - 5, 5, "6C8475B0");
                    Stroke(x + 22, top - 25, x, top - 5, 4, "A6AD8499");
                    VistaPulley(x, top - 5, (lane == 0 ? 1 : -1) * (time * 2 + age * phase));
                }

                if (lane == 1 && phase == 1) continue;
                float speed = 180 + (phase - 1) * 112 + lane * 34;
                float travel = VistaWrap(Math.Max(0f, age * speed - lane * 320), 1696);
                float cartX = lane == 0 ? travel - 160 : 1440 - travel;
                if (cartX < -50 || cartX > 1330) continue;
                float lineY = y + pitch * cartX / 1280f;
                float sway = (2 + phase) * (float)Math.Sin(time * (3 + phase) + lane);
                VistaOreCart(cartX, lineY, sway);
            }
        }

        void VistaPulley(float x, float y, float turn)
        {
            Cutout(x - 14, y - 14, 28, 28, "556D62DB",
                0, 9, 8, 0, 20, 0, 28, 9, 28, 19, 20, 28, 8, 28, 0, 19);
            Cutout(x - 9, y - 9, 18, 18, "B3AC7EC4",
                0, 6, 6, 0, 12, 0, 18, 6, 18, 12, 12, 18, 6, 18, 0, 12);
            float a = 7 * (float)Math.Cos(turn);
            float b = 7 * (float)Math.Sin(turn);
            Stroke(x - a, y - b, x + a, y + b, 2, "50685CEA");
            Stroke(x - b, y + a, x + b, y - a, 2, "50685CEA");
            Box(x - 2, y - 2, 4, 4, "CEB780");
        }

        void VistaOreCart(float x, float lineY, float sway)
        {
            float y = lineY + 28;
            Box(x - 9, lineY - 4, 18, 6, "566F63");
            Stroke(x - 7, lineY, x + sway - 19, y + 3, 2, "839789");
            Stroke(x + 7, lineY, x + sway + 19, y + 3, 2, "839789");
            x += sway;

            Cutout(x - 22, y - 10, 44, 13, "AF8653", 0, 12, 9, 4, 27, 0, 39, 3, 44, 12);
            Cutout(x - 13, y - 12, 19, 11, "D7AB61", 0, 9, 7, 0, 15, 2, 19, 10);
            Cutout(x + 7, y - 8, 14, 9, "C8A16B", 0, 8, 6, 0, 11, 1, 14, 8);
            Cutout(x - 29, y, 58, 21, "59746B", 0, 0, 58, 1, 49, 18, 12, 21);
            Stroke(x - 27, y + 2, x + 26, y + 3, 3, "9BAA8F");
            for (int i = -1; i <= 1; i++)
                Stroke(x + i * 12 - 2, y + 6, x + i * 11 + 2, y + 14, 2, "ADC09C8C");
        }

        void VistaStorm(float time, float age, int phase, float camera)
        {
            float force = (phase - 1) * VistaEase(age * .8f);
            float gust = force * .55f
                + (.5f + .5f * (float)Math.Sin(time * 1.6f - .7f)) * (1 + force * .65f);

            // Long cloud banks, broken hatch lines and fast spindrift occupy separate depths.
            for (int i = 0; i < 7; i++)
            {
                float x = 1280 - VistaWrap(i * 246 + camera * .13f + time * 19, 1722);
                float y = 143 + i % 3 * 23 + 5 * (float)Math.Sin(time * .57f + i);
                float width = 168 + i % 4 * 31 + gust * 12;
                Cutout(x, y, width, 34, "A9B4C688",
                    0, 29, width * .24f, 9, width * .56f, 0, width * .83f, 3, width, 18, width * .68f, 30, width * .17f, 34);
                Stroke(x + width * .17f, y + 27, x + width * .77f, y + 14, 3, "CDD4CA99");
                Stroke(x + width * .43f, y + 31, x + width * .92f, y + 22, 2, "A39CB9A0");
            }
            for (int i = 0; i < 11; i++)
            {
                float x = 1280 - VistaWrap(i * 137 + camera * .34f + time * 57 + gust * 11, 1507);
                float y = 206 + i * 23 % 63 + 4 * (float)Math.Sin(time * 1.1f + i);
                float width = 72 + i % 4 * 23 + gust * 20;
                Stroke(x, y, x + width * .45f, y - 8, 3, "A2BEB78C");
                Stroke(x + width * .45f, y - 8, x + width, y - 11, 2, "A2BEB78C");
            }
            for (int i = 0; i < 14; i++)
            {
                float x = 1280 - VistaWrap(i * 109 + camera * .67f + time * 124 + gust * 24, 1526);
                float y = 247 + i * 19 % 74 - gust * 7;
                float reach = 33 + i % 5 * 9 + gust * 17;
                Stroke(x, y, x + reach, y - 6 - gust * 2, 2 + i % 3, "B4CAC68C");
            }
        }

        static float VistaWrap(float value, float period)
        {
            float wrapped = value % period;
            return wrapped < 0f ? wrapped + period : wrapped;
        }

        static float VistaEase(float value)
        {
            float t = Math.Max(0f, Math.Min(1f, value));
            return t * t * (3 - 2 * t);
        }
    }
}
