using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void RailArena(SliceGame g)
        {
            if (g.Id == "04.06")
                RailStation(g.Time, g.RivalPhase, g.PhaseAge);
            else if (g.Id == "05.03" && g.EngineAlive)
                RailRoof(g.Time, g.CameraX, g.RivalPhase, g.PhaseAge);
        }

        void RailStation(float time, int phase, float age)
        {
            float leak = phase < 2 ? 0f : phase == 2 ? PrintFightEase(age / .46f) : 1f;
            float relief = phase >= 3 ? PrintFightEase(age / .38f) : 0f;
            float pressure = .18f + .46f * leak + .22f * relief;

            // Stained clerestory glass and the misregistered ink along the steam main.
            for (int i = 0; i < 5; i++)
            {
                float x = 225 + 166 * i;
                Cutout(x, 122, 144, 90, i % 2 == 0 ? "E8C38772" : "9CB9A47A",
                    0, 25, 30, 0, 116, 0, 144, 22, 140, 90, 4, 88);
                Stroke(x + 24, 199, x + 89, 134, 5, "FFF0C26B");
                Stroke(x + 45, 202, x + 103, 152, 2, "FFF0C28F");
            }
            Box(0, 99, 1280, 17, "707F73");
            Box(0, 101, 1280, 4, "CE9B67");
            Box(0, 111, 1280, 3, "B68861");
            for (int i = 0; i < 5; i++)
                Box(246 + 192 * i, 95, 10, 25, "C49770");

            RailValve(174, 1, time, pressure, leak);
            RailValve(1106, -1, time + .51f, pressure, relief);

            RailSteam(164, -1, time * .75f, .20f + .32f * leak + .13f * relief, .35f + .36f * leak);
            if (relief > 0f)
                RailSteam(1116, 1, time * .83f, .71f * relief, .66f * relief);

            // Each valve releases a short staggered cloud as the pressure rises.
            if (phase == 2 || phase == 3)
            {
                bool rightValve = phase == 3;
                for (int i = 0; i < 5; i++)
                {
                    float travel = (age - .045f * i) / (.66f + .065f * i);
                    RailSteamCut(rightValve ? 1116 : 164, rightValve ? 1 : -1,
                        travel, rightValve ? 1f : .83f, .68f, i);
                }
            }
        }

        void RailValve(float x, int side, float time, float pressure, float lamp)
        {
            Box(x - 9, 114, 18, 83, "788879");
            Box(x - 5, 116, 4, 74, "D3AA7D");
            Box(x - 13, 181, 26, 8, "C79A6C");
            Box(x - 11, 194, 22, 8, "A67A59");

            float dial = x + 30 * side;
            Cutout(dial - 18, 149, 36, 36, "8D6957", 8, 0, 28, 0, 36, 9, 36, 26, 27, 36, 9, 36, 0, 27, 0, 9);
            Cutout(dial - 14, 153, 28, 28, "F0D8A5", 7, 0, 21, 0, 28, 7, 28, 21, 21, 28, 7, 28, 0, 21, 0, 7);
            Stroke(dial - 10, 165, dial - 7, 166, 2, "A57E64");
            Stroke(dial, 156, dial, 159, 2, "A57E64");
            Stroke(dial + 10, 165, dial + 7, 166, 2, "A57E64");
            float angle = -1.32f + 2.64f * pressure + .055f * (float)Math.Sin(time * 4f);
            Stroke(dial, 171, dial + 11 * (float)Math.Sin(angle), 171 - 11 * (float)Math.Cos(angle), 2, "7E584B");

            float housing = x - 33 * side;
            Box(housing - 11, 150, 22, 15, "A16759");
            Box(housing - 8, 153, 16, 8, "C28657");
            if (lamp > 0f)
            {
                Box(housing - 8, 153, 16, 8, PrintFightInk("F5A171", lamp * .82f));
                Box(housing - 6, 154, 11 * lamp, 2, "FFDC9D");
            }
        }

        void RailSteam(float x, int side, float cycle, float reach, float opacity)
        {
            for (int i = 0; i < 6; i++)
                RailSteamCut(x, side, (cycle + i / 6f) % 1f, reach, opacity, i);
        }

        void RailSteamCut(float x, int side, float travel, float reach, float opacity, int cut)
        {
            if (travel <= 0f || travel >= 1f) return;
            float fade = PrintFightEase(travel / .16f) * (1f - PrintFightEase((travel - .48f) / .52f));
            float px = x + side * (13 + (34 + 93 * reach) * travel);
            float py = 194 - (26 + 59 * reach) * travel + (cut % 3 - 1) * 11 * travel;
            float w = 14 + (23 + 41 * reach) * travel;
            float h = 6 + (12 + 19 * reach) * travel;
            Cutout(px - w / 2, py - h / 2, w, h, PrintFightInk("F6DCAC", fade * opacity),
                0, h * .65f, w * .18f, h * .22f, w * .73f, 0, w, h * .36f, w * .78f, h * .76f, w * .23f, h);
            Stroke(px - w * .29f, py + h * .14f, px + w * .29f, py - h * .18f, 2,
                PrintFightInk("FFF1CD", fade * opacity * .85f));
        }

        void RailRoof(float time, float camera, int phase, float age)
        {
            float wind = phase < 2 ? 0f : phase == 2 ? PrintFightEase(age / .62f)
                : 1f + PrintFightEase(age / .47f);

            // Distant cloud cuts, then the closer catenary and its hangers.
            for (int i = 0; i < 4; i++)
            {
                float x = 1530 - (time * 24 + camera * .12f + i * 419) % 1780;
                float y = 93 + i % 3 * 28;
                Cutout(x - 240, y, 240, 32, "FDF0C681", 0, 32, 54, 14, 181, 0, 240, 6, 176, 21);
                Stroke(x - 160, y + 23, x - 28, y + 5, 2, "FFF5D6A0");
            }

            const int span = 246;
            float offset = (time * 116 + camera * .37f) % span;
            for (int i = 0; i < 7; i++)
            {
                float x = i * span - offset;
                Stroke(x, 125, x + span / 2, 148, 2, "758D89A6");
                Stroke(x + span / 2, 148, x + span, 125, 2, "758D89A6");
                Stroke(x, 157, x + span, 157, 2, "A28F70AA");
                Stroke(x + span / 2, 148, x + span / 2, 157, 2, "A28F70AA");
            }

            if (phase == 2 || phase == 3)
                RailBridge(phase == 3, age);

            for (int i = 0; i < 14; i++)
            {
                bool near = i % 3 == 0;
                float speed = near ? 465 : 226;
                float parallax = near ? .64f : .24f;
                float x = 1410 - (time * speed + camera * parallax + i * 367) % 1610;
                float y = 176 + i * 47 % 101 + 7 * (float)Math.Sin(time * 2.1f + i);
                float w = 27 + i % 4 * 13 + wind * (near ? 25 : 16);
                Cutout(x - w, y, w, 7, near ? "FFF1C9B0" : "E9F2DB85",
                    0, 7, w * .25f, 3, w, 0, w * .78f, 4);
            }
        }

        void RailBridge(bool throughTruss, float age)
        {
            int bay = throughTruss ? 186 : 136;
            int count = throughTruss ? 5 : 4;
            float width = bay * count;
            float x = 1308 - age * (throughTruss ? 1320 : 955);
            if (x > 1280f || x + width + 24 < 0f) return;

            float top = throughTruss ? 78 : 104;
            float sill = throughTruss ? 189 : 168;
            const string brace = "74918A";
            const string edge = "D1B68D";
            Stroke(x + 18, top + 16, x + width + 18, top + 16, 4, "A7AD91AD");
            Stroke(x + 18, sill + 9, x + width + 18, sill + 9, 4, "849D915E");
            Stroke(x, top, x + width, top, 5, brace);
            Stroke(x, sill, x + width, sill, 7, brace);
            Stroke(x, sill + 2, x + width, sill + 2, 2, edge);
            for (int i = 0; i < count; i++)
            {
                float left = x + i * bay, right = left + bay;
                float join = left + bay / 2f;
                Stroke(left, sill, join, top + 3, 5, brace);
                Stroke(join, top + 3, right, sill, 5, brace);
                Stroke(join, top + 6, join, sill, 2, "A5A884");
                Stroke(left + 8, sill - 2, join, top + 9, 2, edge);
                Box(join - 4, top + 4, 8, 5, edge);
            }
        }
    }
}
