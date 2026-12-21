using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const float MineFloor = 612f;
        const float MineBeatSeconds = 3.6f;
        const string MineIron = "38332B", MineRust = "78452E", MineShade = "343326";
        const string MineMoss = "566B39", MineSpore = "D1EB79";

        void MineStory(SliceGame g)
        {
            if (g.Active || g.Arena) return;

            float t = Math.Min(MineBeatSeconds, Math.Max(0f, g.Time));
            bool secondBeat = g.Beat > 0;
            switch (g.Id)
            {
                case "10.01":
                    Stroke(92, 250, 92, 556, 13, MineIron);
                    Stroke(443, 250, 443, 556, 13, MineIron);
                    MinePlate(50, 152, 435, 126, "D4B779");
                    Box(66, 165, 403, 54, null, "Жильё в двух шагах от метро.", 24, Black);
                    Box(64, 214, 407, 52, null, "Мурино", 38, Red);
                    Pose(254 + 52 * Unit(t / 1.4f), 0);
                    for (int i = 0; i < 3; i++)
                        NorthActor(3, 742 + 160 * i, MineFloor, 211);
                    break;

                case "10.02":
                    Pose(321, 0);
                    NorthActor(3, 925, MineFloor, 215);
                    NorthActor(3, 780 - 117 * Unit(t / 1.3f), MineFloor, 224);
                    StoryLine("10.02",0);
                    break;

                case "10.03":
                    NorthActor(3, 458 - 63 * Unit(t / .85f), MineFloor, 224, true);
                    NorthActor(3, 981 - 157 * Unit(t / 1.18f), MineFloor, 224);
                    Pose(611, 3);
                    StoryLine("10.03",0);
                    break;

                case "10.04":
                    Pose(323, 0);
                    NorthActor(3, 694, MineFloor, 218);
                    NorthActor(3, 984, MineFloor, 218);
                    NorthActor(4, 880 - 66 * Unit(t / 1.4f), MineFloor, 265);
                    Talk("БОСС", "Абырвалг");
                    break;

                case "10.05":
                    Stroke(109, 224, 109, 551, 14, MineIron);
                    Stroke(600, 224, 600, 551, 14, MineIron);
                    MinePlate(69, 124, 571, 123, "E1C793");
                    Box(86, 132, 537, 53, null, "Эй, брат, дальше по сюжету", 29, Black);
                    Box(86, 179, 537, 57, null, "зачем-то шахта", 35, Red);
                    MineProfit(t);
                    Pose(319, 0);
                    MineCrew(752, 1101, false, working:true);
                    break;

                case "10.06":
                    MineProfit(t);
                    Pose(371, 0);
                    MineCrew(752, 1101, false);
                    Talk("АННА", "Мы добываем. Они считают");
                    break;

                case "10.07":
                    MineGate(false);
                    Pose(354, 0);
                    NorthActor(5, 739, MineFloor, 247, true);
                    MineMedusaGesture();
                    Talk("МЕДУЗА", "Ключ у него");
                    break;

                case "10.08":
                    MineGate(false);
                    Pose(324, 3);
                    NorthActor(3, 761, MineFloor, 239);
                    MineSeed(656, 471 + 5 * (float)Math.Sin(t * 3f));
                    break;

                case "10.09":
                    float drop = Unit(t / .84f);
                    float take = Unit((t - 1.12f) / .64f);
                    float keyX = 790 - 47 * drop - 311 * take;
                    float keyY = 433 + 145 * drop * drop - 119 * take;
                    MineGate(t >= 1.76f);
                    NorthActor(4, 845 + 70 * Unit(t / 1.3f), MineFloor, 211 - 44 * drop);
                    Pose(425 - 24 * take, t < 1.76f ? 3 : 0);
                    MineCrew(641, 1070, false);
                    MineKey(keyX, keyY);
                    if (t >= 1.76f) MineSpeech(220, 277, 253, 423, 381, "Вы свободны");
                    break;

                case "10.10":
                    float spread = Unit(t / 1.95f);
                    MineGate(true);
                    MineCrew(641, 1070, false);
                    if (t < 2.25f)
                    {
                        Pose(401, 0);
                        MineBloom(432, 458, spread);
                    }
                    else
                    {
                        MoldAt(401, MineFloor, 224);
                    }
                    MineKey(432, 459);
                    MineThreads(432, 459, spread, t);
                    break;

                case "10.11":
                    MineGate(true);
                    MineCrew(641, 1070, false);
                    MineMarkedLenin(401, t);
                    MineWarpedLine(t);
                    break;

                case "10.12":
                    MineGate(true);
                    MineCrew(751, 1040, true);
                    NorthActor(5, 612, MineFloor, 227);
                    MinePortrait();
                    MoldAt(403, MineFloor, 224);
                    if (!secondBeat)
                    {
                        MineKey(432, 459, true);
                        Talk("МЕДУЗА", "Ты только хозяина сменил");
                    }
                    else
                    {
                        MineEmbeddedTag(t);
                        if (t >= 1.4f)
                            MineSpeech(291, 274, 219, 423, 380, "Она под кожей");
                    }
                    break;

                case "10.13":
                    float advance = 61 * Unit(t / 1.9f);
                    MineGate(true);
                    MineCrew(777, 1054, true);
                    MineMarkedLenin(442 + advance, t);
                    MineSpeech(294, 258, 328, 464 + advance, 381, "Вперёд. Это временно");
                    break;

                case "10.14":
                    float reach = secondBeat ? Unit(t / 1.25f) : 0;
                    MineGate(true);
                    MineCrew(792, 1054, true);
                    MineMarkedLenin(463 + 48 * reach, t);
                    MineWhip(584 - 46 * reach, 579 - 121 * reach, reach, 0);
                    if (!secondBeat)
                        MineSpeech(237, 241, 411, 485, 381, "Сначала доберёмся. А там уж…");
                    break;

                case "10.15":
                    MineGate(true);
                    MineCrew(788 + 29 * Unit(t / 1.5f), 1048 + 29 * Unit(t / 1.5f), true);
                    MineMarkedLenin(510, t);
                    MineWhip(538, 458, 1, secondBeat ? 0 : (float)Math.Sin(Math.PI * Unit(t / .72f)));
                    if (!secondBeat)
                        MineSpeech(229, 240, 460, 532, 381, "Вперёд, в светлое будущее!");
                    else
                        Talk("ТЯГА И ПОГРУЗКА", "Ещё!");
                    break;

                case "10.16":
                    MineGate(true);
                    MineCrew(825, 1082, true);
                    float overgrowth = secondBeat ? 1f : Unit(t / 2.65f);
                    MoldAt(510, MineFloor, 224 + 25 * overgrowth);
                    MineKey(539, 459, true);
                    MineBloom(539, 456, overgrowth);
                    MineThreads(539, 459, .76f + .24f * overgrowth, secondBeat ? 2.65f : t);
                    MineWhip(538, 458, 1, 0);
                    if (!secondBeat)
                        MineSpeech(428, 237, 169, 532, 354, "Ещё!");
                    break;
            }
        }

        void MinePlate(float x, float y, float w, float h, string paper)
        {
            int first=marks.Count;
            Box(x + 5, y + 6, w - 5, h, "211D1977");
            Box(x, y, w, h, Black);
            Box(x + 4, y + 4, w - 8, h - 8, paper);
            Box(x + 9, y + 9, 4, 4, Gold);
            Box(x + w - 13, y + 9, 4, 4, Gold);
            Box(x + 9, y + h - 13, 4, 4, Gold);
            Box(x + w - 13, y + h - 13, 4, 4, Gold);
            if(w>=400)for(int j=first;j<marks.Count;j++)marks[j].fixedSize=true;
        }

        void MineProfit(float t)
        {
            MinePlate(697, 210, 510, 106, MineRust);
            Box(709, 218, 486, 40, null, "ПРИБАВОЧНАЯ СТОИМОСТЬ.", 27, Gold);
            Box(709, 257, 486, 45, null, "РУКАМИ НЕ ТРОГАТЬ — СОБСТВЕННОСТЬ ХОЗЯИНА", 15);
            int first=marks.Count;
            for (int i = 0; i < 2; i++)
            {
                float x = 861 + i * 131;
                float y = 328 + 4 * (float)Math.Sin(t * 2f + i);
                Stroke(x + 39, 316, x + 39, y + 4, 4, MineIron);
                MinePlate(x, y, 78, 74, MineShade);
                Box(x, y + 3, 78, 68, null, "%", 53, Gold);
            }
            for(int j=first;j<marks.Count;j++)marks[j].fixedSize=true;
        }

        void MineCrew(float anna, float vera, bool renamed,bool working=false)
        {
            Worker(0, anna, MineFloor, 214,working:working);
            Worker(1, vera, MineFloor, 214,working:working);
            string paper = renamed ? MineShade : "785438";
            MinePlate(anna - 53, 558, 106, 34, paper);
            MinePlate(vera - 61, 558, 122, 34, paper);
            Box(anna - 53, 558, 106, 34, null, renamed ? "ТЯГА" : "АННА", 18, renamed ? Gold : Cream);
            Box(vera - 61, 558, 122, 34, null, renamed ? "ПОГРУЗКА" : "ВЕРА", 17, renamed ? Gold : Cream);
        }

        void MineGate(bool open)
        {
            Box(963, 318, 19, 294, MineIron);
            Box(1188, 318, 19, 294, MineIron);
            Box(953, 303, 264, 21, Black);
            MinePlate(1007, 255, 156, 50, MineRust);
            Box(1011, 258, 148, 42, null, "РУДНИК", 23, Gold);
            float right = open ? 1028 : 1188;
            for (float x = 989; x < right; x += open ? 12 : 31)
                Box(x, 324, open ? 7 : 10, 274, MineIron);
            Box(976, 357, right - 976, 10, MineRust);
            Box(976, 533, right - 976, 10, MineRust);
            MineLock(open ? 1007 : 1067, open);
        }

        void MineLock(float x, bool open)
        {
            Stroke(x - 12, 439, x - 12, 419, 6, Black);
            Stroke(x - 12, 419, x, 411, 6, Gold);
            Stroke(x, 411, x + 12, 419, 6, Gold);
            if (!open) Stroke(x + 12, 419, x + 12, 439, 6, Black);
            Box(x - 21, 432, 42, 34, Black);
            Box(x - 18, 435, 36, 28, Gold);
            Box(x - 3, 443, 6, 12, Black);
        }

        void MineMedusaGesture()
        {
            Stroke(784, 460, 822, 447, 11, MineShade);
            Stroke(822, 447, 851, 434, 7, Cream);
            for (int i = 0; i < 5; i++)
                Stroke(873 + i * 33, 431, 887 + i * 33, 431, 2, Gold);
        }

        void MineSeed(float x, float y)
        {
            Cutout(x - 48, y - 64, 96, 123, Black, 38, 0, 68, 11, 92, 42,
                96, 75, 74, 109, 49, 123, 24, 108, 2, 77, 0, 44, 13, 15);
            Cutout(x - 42, y - 58, 84, 111, "6C5943", 32, 0, 60, 10, 81, 37,
                84, 67, 65, 98, 43, 111, 21, 95, 2, 70, 0, 38, 11, 13);
            Stroke(x - 20, y - 42, x - 25, y + 2, 6, "D2B787");
            Stroke(x - 25, y + 2, x - 2, y + 42, 6, "D2B787");
            Stroke(x + 1, y - 47, x + 14, y - 10, 4, Cream);
            Stroke(x + 14, y - 10, x + 8, y + 37, 4, Cream);
        }

        void MineKey(float x, float y, bool embedded = false)
        {
            if (!embedded)
            {
                Stroke(x + 8, y - 8, x + 25, y - 20, 6, Black);
                Stroke(x + 8, y - 8, x + 25, y - 20, 3, Gold);
                Box(x + 22, y - 28, 17, 15, Black);
                Box(x + 25, y - 25, 11, 9, Gold);
                Box(x + 28, y - 23, 5, 5, Black);
                Stroke(x + 37, y - 22, x + 65, y - 22, 6, Gold);
                Box(x + 52, y - 22, 5, 10, Gold);
                Box(x + 61, y - 22, 5, 8, Gold);
            }
            Box(x - 41, y - 12, 82, 25, embedded ? MineMoss : Black);
            Box(x - 38, y - 9, 76, 19, embedded ? "81834E" : Gold);
            Box(x - 38, y - 9, 76, 19, null, "ХОЗЯИН", 12, Black);
            if (embedded)
            {
                Stroke(x - 43, y + 5, x - 30, y + 12, 6, MineMoss);
                Stroke(x + 37, y - 7, x + 44, y + 2, 6, MineMoss);
            }
        }

        void MineThreads(float x, float y, float spread, float t)
        {
            for (int i = 0; i < 9; i++)
            {
                float length = Unit(spread * 1.7f - i * .08f);
                if (length <= 0f) continue;

                float dx = (i - 4) * 40 * length;
                float dy = (i % 3 == 0 ? 109 : -121 + i * 6) * length;
                float bend = 12 * length * (float)Math.Sin(t * 3f + i);
                float midX = x + dx * .47f + bend;
                float midY = y + dy * .58f;
                Stroke(x, y, midX, midY, 3, MineMoss);
                Stroke(midX, midY, x + dx, y + dy, 2, MineSpore);
                float mote = 1 - (t * .8f + i * .17f) % 1;
                Box(x + (midX - x) * mote - 2, y + (midY - y) * mote - 2, 4, 4, MineSpore);
            }
        }

        void MineBloom(float x, float y, float spread)
        {
            for (int i = 0; i < 16; i++)
            {
                float size = (6 + i % 4 * 3) * Unit(spread * 2f - i * .06f);
                if (size <= 0f) continue;

                float dx = (i * 29 % 87 - 43) * spread;
                float dy = (i * 47 % 135 - 86) * spread;
                Box(x + dx, y + dy, size, size, MineMoss);
                Box(x + dx, y + dy, size * .47f, size * .47f, MineSpore);
            }
        }

        void MineMarkedLenin(float x, float t)
        {
            MoldAt(x, MineFloor, 224);
            MineKey(x + 31, 459, true);
            MineThreads(x + 31, 459, .22f, t);
        }

        void MinePortrait()
        {
            int first=marks.Count;
            MinePlate(83, 248, 134, 151, MineRust);
            Art("reactions", 150, 378, 113, 5, 632, 622, 1249);
            Box(95, 375, 110, 17, Black, "ЛЕНИН", 13, Gold);
            for(int j=first;j<marks.Count;j++)marks[j].fixedSize=true;
        }

        void MineEmbeddedTag(float t)
        {
            float pull = (float)Math.Sin(Math.PI * Unit(t / 1.36f));
            MineKey(432, 459, true);
            Stroke(378, 499, 395 + 15 * pull, 477 - 10 * pull, 13, MineMoss);
            Stroke(395 + 15 * pull, 477 - 10 * pull, 420, 459, 8, MineSpore);
            MineThreads(432, 459, .34f * pull, t);
        }

        void MineSpeech(float x, float y, float w, float tipX, float tipY, string line)
        {
            int first=marks.Count;
            float dx=x-tipX,dy=y-tipY;
            tipX=CastX(tipX);tipY=CastY(tipY);
            x=tipX+dx; y=tipY+dy;
            const float h = 63;
            float point = tipX - x;
            float tail = tipY - y - h + 4;
            Cutout(x, y + h - 4, w, tail, Black, point - 20, 0, point + 20, 0, point, tail);
            MinePlate(x, y, w, h, "FFF0CA");
            Box(x + 14, y + 5, w - 28, h - 10, null, line, 24, Black);
            marks[marks.Count-1].spokenText=line;
            for(int i=first;i<marks.Count;i++)marks[i].fixedSize=true;
        }

        void MineWarpedLine(float t)
        {
            MinePlate(126, 225, 584, 92, MineShade);
            marks[marks.Count-1].spokenText="Свободный труд — самый дешёвый";
            string[] words = "Свободный труд — самый дешёвый".Split(' ');
            int[] widths = { 152, 84, 43, 106, 161 };
            float x = 145;
            for (int i = 0; i < words.Length; i++)
            {
                float y = 246 + 5 * (float)Math.Sin(t * 5 + i * 1.8);
                Box(x - 2, y + 4, widths[i], 48, null, words[i], 28, MineMoss);
                Box(x, y, widths[i], 48, null, words[i], 28, MineSpore);
                marks[marks.Count-2].fixedSize=marks[marks.Count-1].fixedSize=true;
                x += widths[i];
            }
        }

        void MineWhip(float x, float y, float lifted, float swing)
        {
            Stroke(x + 13, y - 8 * lifted, x - 13, y + 4 * lifted, 11, Black);
            Stroke(x + 9, y - 7 * lifted, x - 9, y + 3 * lifted, 5, Gold);
            float bendY = y + 12 + 48 * lifted - 90 * swing;
            float tipY = y + 20 + 70 * lifted - 103 * swing;
            Stroke(x - 13, y + 4 * lifted, x - 44, bendY, 6, Black);
            Stroke(x - 44, bendY, x - 82, tipY, 5, Black);
            Stroke(x - 82, tipY, x - 108, tipY - 5, 3, MineRust);
        }
    }
}
