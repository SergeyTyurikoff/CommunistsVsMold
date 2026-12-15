namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void ChapterPrint(SliceGame g)
        {
            if (g.OnRoad || g.Beat != 0) return;

            switch (g.Id)
            {
                case "01.01" when g.Time >= 1.61f: MausoleumPrint(); break;
                case "02.01": SquarePrint(); break;
                case "03.01": MushroomPrint(); break;
                case "04.01": StationPrint(); break;
                case "05.01": RoofPrint(); break;
                case "06.01": CarriagePrint(); break;
                case "07.01": DignityPrint(); break;
                case "08.01": NewHollandPrint(); break;
                case "09.01": PalaceSquarePrint(); break;
                case "10.01" when g.Time<2.1f: MurinoPrint(); break;
                case "11.01": QuarryRoadPrint(); break;
                case "12.01": QuarryPrint(); break;
            }
        }

        void MausoleumPrint()
        {
            const string copper = "C48855", stone = "764632";
            // The caption above and the sleeper to the left stay in view.
            Cutout(544, 323, 652, 203, "2F211DEB",
                16, 0, 636, 0, 652, 16, 652, 187, 636, 203, 16, 203, 0, 187, 0, 16);
            Box(566, 340, 608, 2, copper);
            Box(566, 506, 608, 2, copper);
            Box(771, 362, 2, 125, copper);

            Box(582, 462, 164, 24, stone);
            Box(597, 438, 134, 24, stone);
            Box(612, 414, 104, 24, stone);
            Box(628, 390, 72, 24, stone);
            Box(654, 423, 20, 63, Black);
            Box(628, 390, 72, 3, copper);
            Box(612, 414, 104, 3, copper);
            Box(597, 438, 134, 3, copper);
            Box(582, 462, 164, 3, copper);
            for (int i = 0; i < 10; i++)
                Stroke(586 + i * 16, 483, 598 + i * 16, 467, 1, copper);

            Box(791, 353, 366, 47, null, "I", 32, copper);
            Box(791, 402, 366, 78, null, "МАВЗОЛЕЙ", 46);
        }

        void SquarePrint()
        {
            const string vermilion = "9D3027", sky = "F0BD76";
            // A broadside below the opening dialogue, set to the right of Lenin.
            Cutout(470, 221, 735, 207, "9D3027ED",
                40, 0, 735, 0, 701, 207, 0, 207);
            Cutout(835, 232, 352, 185, "DE805B",
                103, 0, 352, 0, 321, 185, 0, 185);
            Cutout(1019, 249, 86, 82, sky,
                25, 0, 61, 0, 86, 24, 86, 58, 61, 82, 25, 82, 0, 58, 0, 24);

            for (int i = 0; i < 7; i++)
                Stroke(878 + i * 35, 405, 1044 + i * 9, 344, 2, vermilion);
            Box(925, 352, 49, 39, vermilion);
            Cutout(921, 321, 57, 32, vermilion, 28, 0, 57, 32, 0, 32);
            Box(985, 325, 50, 66, vermilion);
            Cutout(978, 270, 64, 56, vermilion, 32, 0, 64, 56, 0, 56);
            Box(1063, 340, 46, 51, vermilion);
            Cutout(1059, 305, 54, 35, vermilion, 27, 0, 54, 35, 0, 35);
            Box(909, 383, 216, 8, vermilion);

            Box(509, 245, 76, 49, null, "II", 33, sky);
            Box(523, 304, 345, 62, null, "КРАСНАЯ ПЛОЩАДЬ", 34);
            Box(510, 387, 318, 2, sky);
        }

        void MushroomPrint()
        {
            const string olive = "3E583D", paper = "F2E8C4", grid = "C1C39A";
            // The exhibit label starts below this print.
            Box(478, 219, 720, 185, "3E583DEB");
            Box(484, 225, 708, 173, "F2E8C4E8");
            for (int i = 0; i < 5; i++)
            {
                Box(507, 251 + i * 30, 199, 1, grid);
                Box(520 + i * 43, 241, 1, 142, grid);
            }
            Cutout(581, 297, 58, 77, olive,
                17, 0, 41, 0, 58, 77, 0, 77);
            Cutout(529, 253, 162, 62, olive,
                46, 7, 81, 0, 119, 8, 145, 28, 162, 55, 134, 62, 28, 62, 0, 55, 16, 28);
            for (int i = 0; i < 9; i++)
                Stroke(545 + i * 16, 305, 604 + i * 1.5f, 290, 1.4f, paper);
            for (int i = 0; i < 4; i++)
            {
                float x = 660 + i * 11, y = 328 + i * 11;
                Cutout(x, y, 7, 9, olive, 3, 0, 7, 4, 3, 9, 0, 4);
            }

            Box(727, 240, 2, 143, olive);
            Box(749, 241, 417, 40, null, "III", 29, olive);
            Box(749, 284, 417, 76, null, "ГРИБ БУДУЩЕГО", 42, olive);
            Box(790, 371, 335, 2, olive);
        }

        void StationPrint()
        {
            const string railwayInk = "254D59", ticket = "ECD5A2", punch = "4A747B";
            // Hang the ticket underneath the timetable.
            Box(474, 357, 724, 176, "254D59EB");
            Box(480, 363, 712, 164, ticket);
            for (int i = 0; i < 11; i++)
            {
                Box(492, 373 + i * 14, 4, 6, punch);
                Box(1176, 373 + i * 14, 4, 6, punch);
            }
            Cutout(546, 382, 130, 77, railwayInk,
                31, 0, 99, 0, 130, 27, 130, 77, 0, 77, 0, 27);
            Box(559, 415, 44, 23, ticket);
            Box(619, 415, 44, 23, ticket);
            Box(572, 390, 79, 10, ticket);
            for (int i = 0; i < 5; i++)
                Box(571 - i * 12, 461 + i * 12, 80 + i * 24, 3, punch);
            Stroke(580, 459, 521, 516, 4, railwayInk);
            Stroke(642, 459, 701, 516, 4, railwayInk);

            Box(721, 379, 2, 132, punch);
            Box(737, 380, 425, 43, null, "IV", 29, railwayInk);
            Box(737, 421, 425, 67, null, "МОСКОВСКИЙ ВОКЗАЛ", 34, railwayInk);
            Box(754, 500, 391, 2, punch);
        }

        void RoofPrint()
        {
            const string ink = "102D52", blue = "20558C", sky = "64B5E5";
            const string gold = "FFD365", sunlight = "FFF2B0";

            Cutout(510, 227, 686, 288, ink,
                0, 0, 662, 0, 686, 24, 686, 264, 662, 288, 0, 288);
            Cutout(517, 234, 672, 274, blue,
                0, 0, 652, 0, 672, 20, 672, 254, 652, 274, 0, 274);
            Cutout(815, 234, 374, 274, sky,
                87, 0, 354, 0, 374, 20, 374, 254, 354, 274, 0, 274);
            Cutout(1008, 255, 116, 116, gold,
                35, 0, 81, 0, 116, 35, 116, 81, 81, 116, 35, 116, 0, 81, 0, 35);
            Box(1000, 295, 139, 4, sunlight);
            Box(1010, 314, 105, 2, sunlight);
            Stroke(918, 285, 979, 285, 3, sunlight);
            Stroke(937, 291, 990, 291, 2, sunlight);
            Stroke(1105, 335, 1170, 335, 3, sunlight);
            Stroke(1121, 342, 1158, 342, 2, sunlight);

            Cutout(805, 355, 379, 130, ink,
                215, 0, 257, 0, 379, 130, 0, 130);
            Cutout(826, 357, 344, 118, "326EA2",
                196, 0, 232, 0, 344, 118, 0, 118);
            Box(805, 483, 376, 13, ink);
            for (int i = 0; i < 6; i++)
            {
                float depth = i * (i + 4), y = 363 + 2.25f * depth;
                Stroke(1015 - 3.73f * depth, y, 1062 + 2.14f * depth, y, 2, gold);
                Box(831 + i * 57, 487, 37, 5, blue);
            }
            Stroke(1022, 357, 826, 475, 3, sunlight);
            Stroke(1058, 357, 1170, 475, 3, gold);
            Stroke(826, 475, 1170, 475, 3, sunlight);

            Box(541, 257, 262, 2, gold);
            Box(544, 274, 254, 49, null, "V", 38, gold);
            Box(537, 325, 280, 68, null, "КРЫША ЕДЕТ", 39, sunlight);
            Box(541, 403, 262, 2, gold);
        }

        void CarriagePrint()
        {
            const string ink = "281B19", rust = "8C382A", brass = "F0BA68", paper = "F7DC9E";

            Cutout(500, 217, 698, 288, ink,
                20, 0, 678, 0, 698, 20, 698, 268, 678, 288, 20, 288, 0, 268, 0, 20);
            Box(520, 237, 658, 248, rust);
            Box(528, 245, 278, 232, ink);
            Cutout(528, 245, 278, 83, "5E3529", 0, 0, 278, 0, 166, 83, 112, 83);
            Cutout(528, 399, 278, 78, "AD5840", 112, 0, 166, 0, 278, 78, 0, 78);
            Box(639, 327, 56, 73, brass);
            Box(645, 333, 44, 67, "543026");
            Box(651, 341, 32, 29, paper);
            Box(677, 378, 6, 2, brass);

            for (int i = 0; i < 3; i++)
            {
                int inset = 25 * i, rise = 12 * i;
                int width = 57 - 7 * i, height = 78 - 2 * rise, slope = 18 - 3 * i;
                Box(607 + inset, 261 + rise * 2, 120 - inset * 2, 4, brass);
                Cutout(539 + inset, 292 + rise, width, height, "CB7C4C",
                    0, 0, width, slope, width, height - slope, 0, height);
                Cutout(795 - inset - width, 292 + rise, width, height, "CB7C4C",
                    0, slope, width, 0, width, height, 0, height - slope);
            }
            Cutout(528, 399, 112, 66, rust, 0, 22, 112, 0, 49, 66, 0, 66);
            Cutout(694, 399, 112, 66, rust, 0, 0, 112, 22, 112, 66, 63, 66);
            Stroke(530, 421, 636, 401, 3, brass);
            Stroke(698, 401, 804, 421, 3, brass);
            Stroke(657, 406, 618, 475, 2, brass);
            Stroke(677, 406, 716, 475, 2, brass);

            Box(824, 251, 2, 218, brass);
            Box(845, 255, 308, 40, null, "VI", 33, brass);
            Box(845, 299, 308, 54, null, "ПРЕДЪЯВИТЕ", 39, paper);
            Box(845, 353, 308, 56, null, "БИЛЕТ", 49, paper);
            Box(877, 423, 244, 2, brass);
            Box(845, 433, 308, 37, null, "ВАГОН", 20, paper);
        }

        void DignityPrint()
        {
            const string ink = "333B35", paper = "EEE6D1", rule = "817657";

            Box(507, 231, 686, 263, ink);
            Box(514, 238, 672, 249, paper);
            Box(528, 250, 644, 1, rule);
            Box(528, 474, 644, 1, rule);
            Box(531, 254, 638, 1, rule);
            Box(531, 470, 638, 1, rule);
            Box(720, 278, 1, 168, rule);

            Box(546, 375, 149, 49, "C8BEA6");
            Box(541, 370, 159, 5, rule);
            for (int i = 0; i < 9; i++)
                Box(550 + i * 17, 382, 7, 17, paper);
            Cutout(601, 303, 44, 109, ink, 15, 0, 29, 0, 44, 109, 0, 109);
            Cutout(623, 303, 22, 109, rule, 7, 0, 22, 109, 0, 109);
            Cutout(612, 279, 22, 22, ink,
                11, 0, 14, 8, 22, 8, 16, 13, 18, 22, 11, 17, 4, 22, 6, 13, 0, 8, 8, 8);
            Box(591, 412, 64, 8, ink);
            Box(579, 420, 88, 8, ink);
            Box(540, 433, 160, 1, rule);
            for (int i = 0; i < 13; i++)
                Stroke(543 + i * 12, 444, 549 + i * 12, 438, 1, rule);

            Box(744, 270, 405, 42, null, "VII", 29, ink);
            Box(791, 320, 311, 1, rule);
            Box(744, 327, 405, 66, null, "ДОСТОИНСТВО", 38, ink);
            Box(791, 399, 311, 1, rule);
            Box(744, 407, 405, 39, null, "ПЛОЩАДЬ ВОССТАНИЯ", 20, ink);
        }

        void NewHollandPrint()
        {
            const string night = "161F31", ice = "D7EDF0", brick = "9F574E", snow = "85B8C6";

            Cutout(500, 202, 699, 314, night,
                0, 23, 48, 0, 699, 0, 699, 289, 655, 314, 0, 314);
            Cutout(513, 219, 342, 280, "304B61", 42, 0, 342, 0, 302, 280, 0, 280);
            Cutout(554, 242, 84, 84, ice,
                25, 0, 59, 0, 84, 25, 84, 59, 59, 84, 25, 84, 0, 59, 0, 25);
            Box(521, 432, 299, 64, "406378");

            Cutout(538, 290, 292, 143, brick,
                0, 27, 72, 27, 72, 0, 236, 0, 236, 27, 292, 27, 292, 143, 0, 143);
            Box(608, 287, 168, 5, snow);
            Box(539, 317, 290, 4, "C48777");
            for (int i = 0; i < 5; i++)
                Box(539, 344 + i * 17, 290, 2, "6E3E40");
            Cutout(629, 322, 128, 111, "C48777",
                0, 111, 0, 44, 10, 22, 31, 7, 64, 0, 97, 7, 118, 22, 128, 44, 128, 111);
            Cutout(642, 335, 102, 98, night,
                0, 98, 0, 34, 8, 16, 27, 4, 51, 0, 75, 4, 94, 16, 102, 34, 102, 98);
            Box(549, 429, 270, 4, snow);
            for (int i = 0; i < 5; i++)
            {
                Stroke(539 + 10 * i, 444 + 10 * i, 619 + 14 * i, 444 + 10 * i, 2, snow);
                Stroke(676 + 7 * i, 449 + 8 * i, 809 - 4 * i, 449 + 8 * i, 2, snow);
            }

            for (int i = 0; i < 3; i++)
            {
                int x = 660 + 47 * i, y = 360 + 19 * i;
                Cutout(x, y, 34, 73, ice,
                    11, 4, 17, 0, 23, 4, 24, 13, 21, 19, 30, 25, 34, 49, 28, 51,
                    24, 36, 24, 73, 18, 73, 16, 54, 13, 73, 7, 73, 9, 36, 5, 50, 0, 47, 4, 26, 13, 19, 10, 13);
                Box(x + 13, y + 9, 8, 2, "406378");
            }

            Box(850, 236, 317, 2, snow);
            Box(852, 250, 313, 42, null, "VIII", 32, snow);
            Box(852, 293, 313, 56, null, "АТАКА", 48, ice);
            Box(852, 346, 313, 57, null, "МЕРТВЕЦОВ", 42, ice);
            Box(878, 423, 261, 2, snow);
            Box(852, 435, 313, 39, null, "НОВАЯ ГОЛЛАНДИЯ", 20, snow);
        }

        void LateChapterPrint(string location, string title, string paper, string accent, string secondLine = null)
        {
            Cutout(598, 322, 602, 186, paper,
                0, 0, 586, 0, 602, 16, 602, 186, 16, 186, 0, 170);
            Box(620, 340, 359, 2, accent);
            Box(620, 351, 359, 35, null, location, 19, accent);
            Box(620, 389, 359, secondLine == null ? 75 : 36, null, title, secondLine == null ? 26 : 22);
            if (secondLine != null)
                Box(620, 425, 359, 39, null, secondLine, 26);
            Box(620, 485, 359, 2, accent);
            Box(995, 340, 2, 147, accent);
        }

        void PalaceSquarePrint()
        {
            const string gold = "F3CF88", stone = "4A8275";
            LateChapterPrint("IX   /   Дворцовая площадь", "Русы, ящеры, пельмени", "163E39F5", gold);

            Box(1016, 426, 158, 40, stone);
            Box(1016, 426, 158, 3, gold);
            for (int i = 0; i < 9; i++)
                Box(1024 + i * 17, 437, 5, 15, "163E39");
            Cutout(1087, 377, 16, 78, gold, 3, 0, 13, 0, 16, 78, 0, 78);
            Box(1083, 372, 24, 5, gold);
            Box(1093, 355, 4, 17, gold);
            Box(1088, 360, 14, 3, gold);
            Box(1082, 455, 26, 6, gold);
            Box(1076, 461, 38, 6, gold);
            Box(1016, 470, 158, 2, gold);
        }

        void MurinoPrint()
        {
            const string amber = "FFBD79", concrete = "78536C";
            LateChapterPrint("X   /   Мурино", "Прибавочная стоимость есть?", "39273BF5", amber, "А если найду?");

            Box(1019, 405, 41, 65, "584057");
            Box(1057, 359, 62, 111, concrete);
            Box(1122, 385, 49, 85, "644860");
            for (int row = 0; row < 7; row++)
            {
                Box(1067, 369 + 14 * row, 12, 4, row % 3 == 1 ? amber : "39273B");
                Box(1096, 369 + 14 * row, 12, 4, row % 3 == 0 ? amber : "39273B");
            }
            for (int row = 0; row < 4; row++)
            {
                Box(1027, 415 + 13 * row, 20, 3, amber);
                Box(1130, 397 + 15 * row, 29, 3, amber);
            }
            Box(1016, 470, 158, 2, amber);
        }

        void QuarryRoadPrint()
        {
            const string light = "F9D98A", field = "81844D";
            LateChapterPrint("XI   /   Дорога к карьеру", "Вперёд, в светлое будущее!", "3B432CF5", light);

            Cutout(1072, 358, 46, 46, light,
                14, 0, 32, 0, 46, 14, 46, 32, 32, 46, 14, 46, 0, 32, 0, 14);
            Cutout(1016, 393, 158, 39, field, 0, 19, 34, 0, 158, 26, 158, 39, 0, 39);
            Cutout(1016, 393, 158, 79, "637148", 0, 34, 125, 0, 158, 18, 158, 79, 0, 79);
            Cutout(1035, 415, 120, 57, "322F26", 56, 0, 64, 0, 120, 57, 0, 57);
            Box(1094, 424, 2, 5, light);
            Box(1093, 437, 4, 9, light);
            Box(1092, 456, 6, 13, light);
            Box(1016, 470, 158, 2, light);
        }

        void QuarryPrint()
        {
            const string ice = "BFE7E8", frame = "5F98A8";
            LateChapterPrint("XII   /   Карьер", "Окно Овертона", "243545F5", ice);

            Box(1022, 356, 146, 116, frame);
            Box(1027, 361, 136, 106, "527684");
            Cutout(1027, 391, 54, 76, "355768", 0, 0, 54, 23, 54, 76, 0, 76);
            Cutout(1081, 391, 82, 76, "355768", 0, 23, 82, 0, 82, 76, 0, 76);
            Cutout(1027, 418, 54, 49, "294656", 0, 0, 54, 17, 54, 49, 0, 49);
            Cutout(1081, 418, 82, 49, "294656", 0, 17, 82, 0, 82, 49, 0, 49);
            Cutout(1027, 445, 54, 22, "243545", 0, 0, 54, 11, 54, 22, 0, 22);
            Cutout(1081, 445, 82, 22, "243545", 0, 11, 82, 0, 82, 22, 0, 22);
            Box(1022, 356, 146, 4, ice);
            Box(1022, 468, 146, 4, ice);
            Box(1093, 360, 4, 108, frame);
        }

        void LossPrint(SliceGame g, int attempt)
        {
            if (!g.Lost) return;

            var (chapter, accent) = g.Chapter switch
            {
                1 => ("I  /  МАВЗОЛЕЙ", "965230"),
                2 => ("II  /  КРАСНАЯ ПЛОЩАДЬ", "9D3027"),
                3 => ("III  /  ГРИБ БУДУЩЕГО", "46603A"),
                5 => ("V  /  КРЫША ЕДЕТ", "20558C"),
                6 => ("VI  /  ПРЕДЪЯВИТЕ БИЛЕТ", "8C382A"),
                7 => ("VII  /  ДОСТОИНСТВО", "5E5948"),
                8 => ("VIII  /  АТАКА МЕРТВЕЦОВ", "304B61"),
                _ => ("IV  /  МОСКОВСКИЙ ВОКЗАЛ", "254D59")
            };
            var (reason, first, second, third) = g switch
            {
                { Chapter: 6 } => ("ВОЛНЫ ЗАРАЖЁННЫХ",
                    "Первая волна взяла тамбур. Вторая дошла до вас.",
                    "Грибница прошла по вагону от двери до двери.",
                    "Вагон один. Заражённых на целый состав."),
                { Id: "07.06" } => ("КОНТРОЛЁР ВЗЯЛ РЕВАНШ",
                    "На площади контролёр предъявил встречный счёт.",
                    "Спор о билете закончился на площади.",
                    "Контролёр оставил себе оба экземпляра акта."),
                { Id: "07.03" } => ("ВРАГИ ВЗЯЛИ ПЛОЩАДЬ",
                    "На площади Восстания противники сомкнули ряды.",
                    "До памятника оставалось несколько шагов.",
                    "Противники перекрыли все проходы."),
                { Chapter: 8 } => ("БЕЛЫЕ ХОДОКИ ОДОЛЕЛИ",
                    "Под аркой Новой Голландии побелели даже тени.",
                    "Белые ходоки прошли по набережной строем.",
                    "На снегу у канала остались только их следы."),
                { ContactLoss: true, Chapter: 5, EngineAlive: false } => ("ЗАРАЖЁННЫЕ ОДОЛЕЛИ",
                    "Заражённые добрались до крыши без лестницы.",
                    "Грибница заняла все места на крыше.",
                    "На крыше объявили пересадку в грибницу."),
                { EngineAlive: true } => ("МИНИ-ПОЕЗД ПОБЕДИЛ",
                    "Маленький состав. Большой тормозной путь.",
                    "У мини-поезда оказался полноразмерный буфер.",
                    "В журнале записали наезд в масштабе 1:1."),
                { Arena: true } => ("НЕФТЬ НА ПЕРРОНЕ",
                    "Билет был в купе. Получилось в мазуте.",
                    "Перрон натёрли до скользящего состава.",
                    "У РОТшильда даже лужи берут за проезд."),
                { TimedOut: true } => ("ТУРБО ВЫДОХЛОСЬ",
                    "Гриб скороспелый. Маршрут долгий.",
                    "На выставке обещали будущее. Время вышло.",
                    "Споры успели. Их никто не засекал."),
                { ContactLoss: true, Chapter: 1 } => ("ЗАРАЖЁННЫЕ ОДОЛЕЛИ",
                    "Караул принял вас обратно на хранение.",
                    "В графе «встал» караул поставил прочерк.",
                    "Дежурный гриб победил по уставу."),
                { ContactLoss: true, Chapter: 2 } => ("ЗАРАЖЁННЫЕ ОДОЛЕЛИ",
                    "Газетчик уже набрал некролог. Вот прыть.",
                    "Плесень взяла площадь без очереди.",
                    "На скамейке освободилось место."),
                { ContactLoss: true, Chapter: 3 } => ("ЗАРАЖЁННЫЕ ОДОЛЕЛИ",
                    "Макет вышел на удивление боевой.",
                    "Экспонат трогал руками первым.",
                    "Диплом выставки достался плесени."),
                { ContactLoss: true } => ("ЗАРАЖЁННЫЕ ОДОЛЕЛИ",
                    "Караул принял багаж вместе с пассажиром.",
                    "Плесень перешла пути в неположенном месте.",
                    "Товарный идёт. Товарищ лежит."),
                { Id: "03.12" } => ("ТУРБО СЪЕЛО СИЛЫ",
                    "Гриб работал на вожде. Вождь кончился.",
                    "На выставке забыли указать расход вождей.",
                    "Смета на гриб сошлась. Здоровье списали."),
                { Chapter: 1 } => ("ОБЕЗВОЖИВАНИЕ",
                    "В мавзолее кипяток выдают по записи.",
                    "Сухое хранение зашло слишком далеко.",
                    "Караул сменился. Вода так и не пришла."),
                { Chapter: 2 } => ("ОБЕЗВОЖИВАНИЕ",
                    "На площади сухо даже по прогнозу.",
                    "В киоске снова один сухой остаток.",
                    "Кипяток ушёл в печать."),
                { Chapter: 3 } => ("ОБЕЗВОЖИВАНИЕ",
                    "Вода пока на стадии проекта.",
                    "В макете река есть. Кран забыли.",
                    "Питьевой фонтан открывается в будущем."),
                { Chapter: 5 } => ("ОБЕЗВОЖИВАНИЕ",
                    "Солнце припекло. Чай ехал этажом ниже.",
                    "На крыше ветер выдул последнюю каплю.",
                    "До вагона с кипятком не добрались."),
                _ => ("ОБЕЗВОЖИВАНИЕ",
                    "Кипяток ушёл предыдущим поездом.",
                    "Чай подадут после отправления.",
                    "До станции «Кипяток» не дотянули.")
            };
            int number = System.Math.Max(1, attempt);
            string joke = ((number - 1) % 3) switch { 0 => first, 1 => second, _ => third };

            // The opaque impression covers both lines of the old loss banner.
            Box(258, 100, 764, 249, Black);
            Box(264, 106, 752, 237, accent);
            Box(271, 113, 738, 223, Cream);
            for (int i = 0; i < 12; i++)
            {
                float y = 126 + i * 17;
                Stroke(279, y + 10, 290, y, 1, accent);
                Stroke(990, y + 10, 1001, y, 1, accent);
            }
            Box(299, 119, 420, 31, null, chapter, 17, accent);
            Box(732, 119, 249, 31, null, "ПОПЫТКА " + number, 17, accent);
            Box(302, 151, 676, 2, accent);
            Box(303, 159, 674, 54, null, reason, 37, Black);
            Box(302, 217, 676, 42, null, joke, 23, Black);
            Box(489, 269, 302, 51, accent, "R   /   Повторить", 23, Cream, "retry");
        }
    }
}
