using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void QuarryMap(bool second)
        {
            int first=marks.Count;
            const string ink = "33291F";
            const string paper = "F3E2BB";
            const string mapPaper = "EAD5AC";
            const string engraving = "9C805E";
            const string water = "817B68";
            const string red = "8B362A";
            string route = second ? red : ink;

            Box(286, 88, 708, 392, ink);
            Box(289, 91, 702, 386, paper);
            Box(297, 99, 686, 370, engraving);
            Box(298, 100, 684, 368, paper);

            Box(310, 101, 238, 27, null, "ВЕЧЕРНИЙ ЛИСТОК", 18, ink, literal: true);
            Box(736, 101, 234, 27, null, "СПЕЦИАЛЬНЫЙ ВЫПУСК", 14, ink, literal: true);
            Stroke(310, 131, 970, 131, 2, ink);
            Box(310, 137, 660, 54, null, second ? "ПРОДАЛ" : "Ленин продал нас американцам",
                second ? 52 : 38, second ? red : ink, literal: true);
            Box(310, 193, 660, 22, null, second ? "КАРЬЕР ЗА ПЕТЕРБУРГОМ" : "ДОРОГА ИЗ МОСКВЫ НА СЕВЕР",
                16, ink, literal: true);
            Stroke(310, 219, 970, 219, 1, ink);

            Box(310, 228, 454, 217, ink);
            Box(311, 229, 452, 215, mapPaper);

            // River bends and engraved banks form the background of the route.
            Stroke(312, 304, 355, 297, 2, water);
            Stroke(355, 297, 385, 305, 2, water);
            Stroke(385, 305, 422, 293, 2, water);
            Stroke(422, 293, 456, 306, 2, water);
            Stroke(456, 306, 475, 321, 2, water);
            Stroke(475, 321, 457, 350, 2, water);
            Stroke(457, 350, 467, 377, 2, water);
            Stroke(467, 377, 433, 396, 2, water);
            Stroke(433, 396, 422, 413, 2, water);
            Stroke(422, 413, 384, 429, 2, water);
            Stroke(323, 394, 348, 375, 1, engraving);
            Stroke(333, 401, 364, 377, 1, engraving);
            Stroke(343, 408, 377, 382, 1, engraving);
            Stroke(356, 413, 390, 387, 1, engraving);
            Stroke(369, 417, 398, 395, 1, engraving);
            Stroke(549, 315, 567, 301, 1, engraving);
            Stroke(558, 320, 582, 301, 1, engraving);
            Stroke(568, 324, 595, 303, 1, engraving);
            Stroke(580, 326, 605, 306, 1, engraving);
            Stroke(592, 327, 613, 311, 1, engraving);

            // The road runs through Petersburg and continues to the quarry.
            Stroke(671, 402, 650, 389, 3, route);
            Stroke(650, 389, 634, 393, 3, route);
            Stroke(634, 393, 611, 373, 3, route);
            Stroke(611, 373, 586, 373, 3, route);
            Stroke(586, 373, 571, 354, 3, route);
            Stroke(571, 354, 543, 350, 3, route);
            Stroke(543, 350, 524, 332, 3, route);
            Stroke(524, 332, 498, 333, 3, route);
            Stroke(498, 333, 475, 321, 3, route);
            Stroke(475, 321, 494, 309, second ? 5 : 3, route);
            Stroke(494, 309, 502, 296, second ? 5 : 3, route);
            Stroke(502, 296, 523, 296, second ? 5 : 3, route);
            Stroke(523, 296, 537, 286, second ? 5 : 3, route);

            Blot(671, 402, 6, ink);
            Blot(671, 402, 2, paper);
            Blot(475, 321, 6, ink);
            Blot(475, 321, 2, paper);
            Blot(537, 286, second ? 14 : 9, red);
            Blot(537, 286, second ? 10 : 6, mapPaper);
            Blot(537, 286, second ? 5 : 3, red);

            Box(324, 235, 174, 24, null, "КАРТА МЕСТНОСТИ", 14, ink, literal: true);
            Box(337, 319, 128, 26, null, "Петербург", 19, ink, literal: true);
            Box(571, 404, 85, 26, null, "Москва", 19, ink, literal: true);
            Box(554, 259, 104, 30, null, second ? "КАРЬЕР" : "Карьер", second ? 21 : 18, red, literal: true);
            Box(716, 237, 28, 22, null, "С", 14, ink, literal: true);
            Stroke(730, 262, 730, 289, 1, ink);
            Stroke(730, 262, 724, 272, 1, ink);
            Stroke(730, 262, 736, 272, 1, ink);
            Stroke(724, 279, 736, 279, 1, ink);

            Stroke(774, 228, 774, 445, 1, engraving);
            Box(784, 228, 186, 36, null, second ? "КАРЬЕР" : "МАРШРУТ",
                24, second ? red : ink, literal: true);
            Stroke(794, 267, 960, 267, 1, ink);
            Box(784, 277, 186, 24, null, second ? "За Петербургом" : "Из Москвы", 18, ink, literal: true);
            Box(784, 302, 186, 24, null, second ? "Дорога ведёт" : "через Петербург", 18, ink, literal: true);
            Box(784, 327, 186, 24, null, second ? "к старой выработке" : "к карьеру", 18, ink, literal: true);
            Stroke(794, 361, 960, 361, 1, engraving);
            Stroke(802, 386, 832, 386, 3, route);
            Box(838, 374, 116, 24, null, "Дорога", 16, ink, literal: true);
            Blot(817, 417, 7, red);
            Blot(817, 417, 3, paper);
            Box(838, 405, 116, 24, null, "Карьер", 16, ink, literal: true);
            Box(310, 446, 454, 20, null, "СХЕМА БЕЗ МАСШТАБА", 12, ink, literal: true);
            // The ink dots and the map must stay in the same coordinate system.
            for(int i=first;i<marks.Count;i++)marks[i].fixedSize=true;
        }
    }
}
