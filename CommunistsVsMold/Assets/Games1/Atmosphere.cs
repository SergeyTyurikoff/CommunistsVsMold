using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private const float CloudScroll = .23f;
        private const float AirScroll = .86f;
        private const int AtmosphereCloudSpacing = 760;
        private const int AtmosphereCloudWidth = 210;

        private static readonly int[][] AtmospherePosterSites =
        {
            new[] { 540, 3420, 5160, 8310, 10800, 13320 },
            new[] { 1150, 3400, 5220, 7700, 10020, 12410, 14000 },
            new[] { 3100, 7120, 11040 }
        };

        private void Atmosphere(SliceGame g)
        {
            // At most two clouds, two wall bays and one roadside sign contribute to a frame.
            int chapter = g.Chapter;
            float vistaOffset = g.CameraX * Scroll + g.TrainOffset;
            if (chapter > 1)
                AtmosphereSky(chapter, g.CameraX, vistaOffset, g.Time);

            AtmosphereAir(chapter, g.CameraX, vistaOffset, g.Time);
            MoldInPrint(g,vistaOffset);
            if (chapter != 2 && chapter != 4)
                AtmosphereWalls(chapter, vistaOffset, g.Time);
            if (chapter > 1 && g.OnRoad)
                AtmosphereRoadSigns(chapter, g.CameraX);
        }

        private static string AtmosphereVista(int chapter, int tile)
        {
            string[] row = scenery[chapter - 1];
            return row[Math.Min(tile, row.Length - 1)];
        }

        private void AtmosphereSky(int chapter, float camera, float vistaOffset, float time)
        {
            var (shadow, body, light, cut) = chapter switch
            {
                2 => ("8D57477D", "EBC9A296", "FFE4BB96", "9C66566E"),
                3 => ("4A64617D", "BCC6A396", "E4DDAD96", "59736A6E"),
                _ => ("49646B7D", "A8BEC096", "D6DDCB96", "58737B6E")
            };
            float drift = camera * CloudScroll - 38f * (float)Math.Sin(time * .12f);
            int first = Math.Max(0, (int)Math.Ceiling((drift - AtmosphereCloudWidth - 180) / AtmosphereCloudSpacing));
            for (int i = first; ; i++)
            {
                float x = 180 + i * AtmosphereCloudSpacing - drift;
                if (x >= Tile) break;

                float scale = 1;
                if (chapter == 3)
                {
                    // Keep the entire print beyond the blended edges of tunnel vistas.
                    float center = x + AtmosphereCloudWidth / 2f + vistaOffset;
                    int tile = Math.Max(0, (int)Math.Floor(center / Tile));
                    if (AtmosphereVista(chapter, tile) == "tunnel") continue;
                    float local = center - tile * Tile;
                    if (tile > 0 && AtmosphereVista(chapter, tile - 1) == "tunnel")
                        scale = Unit((local - 188) / 80);
                    if (AtmosphereVista(chapter, tile + 1) == "tunnel")
                        scale = Math.Min(scale, Unit((Tile - local - 188) / 80));
                    if (scale <= 0) continue;
                }

                float width = AtmosphereCloudWidth * scale;
                x += (AtmosphereCloudWidth - width) / 2;
                float y = 110 + i % 3 * 24 + 6 * (float)Math.Sin(time * .52f + i * 1.7f);
                Cutout(x, y + 22, width, 38, shadow,
                    0, 27, width * .23f, 4, width * .58f, 0, width * .87f, 8, width, 22,
                    width * .78f, 34, width * .29f, 38);
                Cutout(x + width * .05f, y + 16, width * .9f, 34, body,
                    0, 27, width * .19f, 7, width * .47f, 0, width * .73f, 6, width * .9f, 20,
                    width * .68f, 31, width * .22f, 34);
                Cutout(x + width * .23f, y, width * .55f, 33, body,
                    0, 23, width * .12f, 5, width * .3f, 0, width * .46f, 9, width * .55f, 21,
                    width * .31f, 32, width * .12f, 33);
                Stroke(x + width * .27f, y + 19, x + width * .44f, y + 8, 3, light);
                Stroke(x + width * .48f, y + 8, x + width * .63f, y + 10, 2, light);
                Stroke(x + width * .07f, y + 42, x + width * .29f, y + 38, 2, cut);
                Stroke(x + width * .36f, y + 46, x + width * .69f, y + 40, 3, cut);
                Stroke(x + width * .75f, y + 36, x + width * .92f, y + 33, 2, cut);
            }
        }

        private void AtmosphereAir(int chapter, float camera, float vistaOffset, float time)
        {
            const int spacing = 86;
            float offset = camera * AirScroll;
            int first = (int)Math.Floor(offset / spacing) - 1;
            for (int i = first; i < first + 18; i++)
            {
                float x = (i + .5f) * spacing - offset + 26 * (float)Math.Sin(time * .49f + i * 2.4f);
                if (x < -8 || x > Tile + 8) continue;
                int seed = i + 12;
                float y = 251 + seed * 97 % 277 + 14 * (float)Math.Cos(time * .7f + i * 1.6f);
                if (chapter == 3)
                {
                    int tile = Math.Max(0, (int)Math.Floor((x + vistaOffset) / Tile));
                    string spore = AtmosphereVista(chapter, tile) == "tunnel" ? "BCC77D86" : "607F4086";
                    Cutout(x - 3, y - 4, 6, 8, spore, 3, 0, 6, 4, 3, 8, 0, 4);
                    if (seed % 4 == 0) Stroke(x + 7, y + 5, x + 12, y + 7, 2, spore);
                }
                else
                {
                    string dust = chapter == 1 ? "EFD7A875" : chapter == 2 ? "AC7B5278" : "C9DDCF78";
                    Stroke(x, y, x + 4 + seed % 4, y - 2, 1 + seed % 2, dust);
                    if (seed % 5 == 0) Box(x - 5, y + 5, 2, 2, dust);
                }
            }
        }

        private void AtmosphereWalls(int chapter, float vistaOffset, float time)
        {
            // Each bay follows its backdrop tile, with room for the plume to clear the edge.
            const int phase = 1080;
            int first = Math.Max(0, (int)Math.Ceiling((vistaOffset - phase - 150) / Tile));
            for (int i = first; ; i++)
            {
                float x = i * Tile + phase - vistaOffset;
                if (x >= Tile + 34) break;
                if (chapter == 3 && AtmosphereVista(chapter, i) != "tunnel") continue;

                var (shadow, face, edge) = chapter == 4
                    ? ("23333885", "53676B8C", "BCC4B16E")
                    : ("3024218C", "67504091", "B298727D");
                const int top = 273;
                Box(x - 19, top, 38, RoadFloor - top, shadow);
                Box(x - 15, top + 5, 23, RoadFloor - top - 5, face);
                Box(x - 15, top + 5, 3, RoadFloor - top - 12, edge);
                Box(x - 22, top, 43, 8, shadow);
                Box(x - 23, RoadFloor - 12, 46, 12, shadow);
                Stroke(x - 13, 449, x + 7, 444, 2, edge);

                if (chapter == 4)
                    AtmosphereStationVent(x, time, i);
                else
                    AtmosphereSconce(x, time, i);
            }
        }

        private void AtmosphereSconce(float x, float time, int bay)
        {
            const float y = 341;
            Box(x - 6, y - 13, 14, 33, "32241F");
            Stroke(x, y + 13, x + 29, y + 4, 5, "493128");
            Stroke(x + 6, y + 12, x + 21, y + 4, 2, "B68B58");
            Cutout(x + 16, y, 29, 10, "3E2823", 0, 0, 29, 0, 23, 10, 7, 10);
            Box(x + 17, y, 27, 3, "C68D55");

            float flicker = time * 6.7f + bay * 2.2f;
            float sway = 4 * (float)Math.Sin(flicker) + 2 * (float)Math.Sin(flicker * 1.7f);
            float rise = 24 + 4 * (float)Math.Cos(flicker * 1.3f);
            Cutout(x + 5, y - 48, 56, 55, "D98A3842",
                18, 0, 39, 2, 56, 23, 50, 45, 28, 55, 7, 44, 0, 21);
            Cutout(x + 21, y - rise, 19, rise, "E5813D",
                10 + sway, 0, 19, rise * .7f, 14, rise, 5, rise, 0, rise * .7f);
            Cutout(x + 25, y - 15, 11, 15, "FFDF87",
                5 + sway * .3f, 0, 11, 11, 8, 15, 3, 15, 0, 11);
            AtmospherePlume(x + 31, y - 23, time, bay, false);
        }

        private void AtmosphereStationVent(float x, float time, int bay)
        {
            Box(x - 2, 442, 11, 132, "303F43");
            Box(x, 444, 3, 124, "8D9A90");
            Box(x - 6, 565, 19, 9, "344649");
            Box(x - 4, 440, 16, 6, "A5ACA0");
            AtmospherePlume(x + 4, 440, time, bay, true);

            // Short, staggered arcs from the coupling.
            for (int i = 0; i < 5; i++)
            {
                float p = AtmospherePhase(time * .72f + i * .12f + bay * .37f);
                if (p >= .48f) continue;
                float a = p / .48f;
                float sx = x + 7 + a * (25 + i * 11);
                float sy = 568 - (22 + i * 8) * 4 * a * (1 - a);
                float length = 11 * (1 - a);
                Stroke(sx, sy, sx + length, sy + (a - .4f) * length, 2, "F8AF52BA");
                if ((i & 1) == 0) Box(sx, sy, 2, 2, "FFE8AAA6");
            }
        }

        private static float AtmospherePhase(float value) => value - (float)Math.Floor(value);

        private void AtmospherePlume(float x, float y, float time, int bay, bool steam)
        {
            for (int i = 0; i < 4; i++)
            {
                float p = AtmospherePhase(time * (steam ? .54f : .32f) - i * .25f + bay * .27f);
                float envelope = (float)Math.Sin(p * Math.PI);
                if (envelope < .04f) continue;
                float width = (steam ? 34 + p * 56 : 13 + p * 38) * envelope;
                float height = width * .43f;
                float left = x + p * p * (steam ? 106 : 47) - width * .42f;
                float top = y - p * (steam ? 125 : 88) - height / 2;
                string body = steam ? "AFC8C88C" : "786E6275";
                string rim = steam ? "EDF1D9A6" : "AD967481";
                string cut = steam ? "657B7C7A" : "44383074";
                Cutout(left, top, width, height, body,
                    0, height * .65f, width * .19f, height * .15f, width * .62f, 0,
                    width, height * .34f, width * .86f, height * .8f, width * .34f, height);
                Stroke(left + width * .21f, top + height * .21f,
                    left + width * .61f, top + height * .05f, 2, rim);
                Stroke(left + width * .35f, top + height * .68f,
                    left + width * .8f, top + height * .49f, 2, cut);
            }
        }

        private void AtmosphereRoadSigns(int chapter, float camera)
        {
            int[] sites = AtmospherePosterSites[chapter - 2];
            for (int i = 0; i < sites.Length; i++)
            {
                float x = sites[i] - camera;
                if (x < -122 || x > Tile + 122) continue;
                float y = 329 + i % 2 * 17;
                if (chapter == 4 && (i & 1) != 0)
                    AtmosphereWallSlogan(x, y);
                else
                    AtmospherePrintSign(chapter, i, x, y);
            }
        }

        private void AtmospherePrintSign(int chapter, int site, float x, float y)
        {
            bool square = chapter == 2;
            bool station = chapter == 4;
            float width = square ? 171 : station ? 232 : 212;
            float height = square ? 75 : station ? 112 : 94;
            float left = x - width / 2;
            string frame = square ? "695243" : station ? "503837" : "434B3D";
            string paper = square ? "DEC9A2" : station ? "A7352A" : "D9C6A0";
            string ink = square ? "63382D" : station ? "F7DDB3" : "802E27";

            ContactShadow(x - width * .29f, 28);
            ContactShadow(x + width * .29f, 28);
            for (int j = -1; j <= 1; j += 2)
            {
                float post = x + j * width * .29f;
                Box(post - 6, y + height - 5, 12, RoadFloor - y - height + 5, frame);
                Box(post - 4, y + height, 2, RoadFloor - y - height - 4, "BB9C7475");
                Stroke(post, y + height + 35, post + j * 24, y + height - 2, 4, frame);
            }

            Box(left, y, width, height, frame);
            Cutout(left + 5, y + 4, width - 10, height - 8, paper,
                5, 0, width - 17, 0, width - 10, 6, width - 10, height - 16,
                width - 19, height - 8, 0, height - 8, 0, 5);
            Box(left + 13, y + 11, 4, 4, frame);
            Box(left + width - 17, y + 11, 4, 4, frame);
            Stroke(left + 16, y + height - 13, left + width - 18, y + height - 16, 2, ink);
            if (square)
            {
                Box(left + 8, y + 7, width - 16, height - 17, null, "ПРЕДАТЕЛЬ?", 19, ink, literal:true);
            }
            else if (station)
            {
                Box(left + 8, y + 13, width - 16, 30, null, "ЛЕНИН", 24, ink);
                Box(left + 8, y + 38, width - 16, 51, null, "ПРОДАЛ", 43, ink);
                Stroke(left + 21, y + height - 22, left + width - 22, y + height - 25, 4, ink);
            }
            else
            {
                Box(left + 8, y + 12, width - 16, 29, null, (site & 1) == 0 ? "НА ЧЬИ" : "КТО", 25, ink);
                Box(left + 8, y + 37, width - 16, 35, null, (site & 1) == 0 ? "ДЕНЬГИ?" : "ПЛАТИТ?", 31, ink);
            }
        }

        private void AtmosphereWallSlogan(float x, float y)
        {
            const float width = 228;
            float left = x - width / 2;
            float height = RoadFloor - y;
            ContactShadow(x, width);
            Cutout(left, y, width, height, "59504B",
                0, 12, 21, 0, width, 0, width, height, 0, height);
            Box(left + 4, y + 12, 18, height - 12, "413C38");
            Box(left + 21, y + 4, width - 24, 6, "9E8370");
            Box(left + 22, RoadFloor - 10, width - 22, 10, "4A423C");
            Cutout(left + 27, y + 17, 193, 104, "7E5446",
                0, 23, 20, 3, 173, 0, 193, 10, 190, 85, 151, 104, 0, 96);
            Stroke(left + 37, y + 106, left + 206, y + 94, 5, "D98465");
            Box(left + 29, y + 23, 185, 29, null, "ЛЕНИН", 24, "F6CCA5");
            Box(left + 26, y + 46, 195, 53, null, "ПРОДАЛ", 41, "F6CCA5");
            for (int i = 0; i < 3; i++)
            {
                float joint = y + 139 + i * 38;
                Stroke(left + 26, joint, left + width - 4, joint - 2, 2, "3F3A368F");
                Box(left + 61 + i % 2 * 69, joint, 2, 29, "3F3A368F");
            }
        }
    }
}
