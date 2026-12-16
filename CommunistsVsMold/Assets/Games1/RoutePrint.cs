using System.Globalization;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const string RoutePrintInk = "27241E", RoutePrintPaper = "ECD6A6", RoutePrintLight = "FFF0CB";
        const string RoutePrintRed = "8B3429", RoutePrintGreen = "2D5146", RoutePrintGold = "F3CE82";
        const string RoutePrintRule = "98764B", RoutePrintShadow = "171D19";

        void RoutePrint(GameSession s)
        {
            int page = s.RoutePage;
            int savedChapter = RoutePrintSavedChapter(s, out int savedScene);

            Box(0, 0, 1280, 720, RoutePrintInk);
            Box(24, 23, 1240, 682, RoutePrintShadow);
            Box(20, 18, 1240, 682, RoutePrintPaper);
            Box(28, 26, 1224, 666, RoutePrintRule);
            Box(30, 28, 1220, 662, RoutePrintPaper);

            // Perforation separates the chapter list from the illustrated ticket stub.
            for (int y = 36; y < 688; y += 12)
                Box(760, y, 2, 5, RoutePrintRule);
            Box(751, 18, 20, 6, RoutePrintInk);
            Box(755, 24, 12, 5, RoutePrintInk);
            Box(755, 689, 12, 5, RoutePrintShadow);
            Box(751, 694, 20, 6, RoutePrintShadow);

            Box(42, 40, 704, 102, RoutePrintRed);
            Box(50, 47, 688, 1, RoutePrintGold);
            Box(50, 134, 688, 1, RoutePrintGold);
            RoutePrintRails(64);
            RoutePrintRails(654);
            Box(144, 49, 500, 24, null, "БИЛЕТ НА 12 ГЛАВ", 17, RoutePrintGold);
            Box(144, 74, 500, 59, null, "ВЫБОР ГЛАВЫ", 44, RoutePrintLight);

            string saveLine = s.Saved ? "Точка сохранения недоступна" : "Пустой слот";
            if (savedChapter != 0)
            {
                saveLine = "Сохранение · глава " + JournalNumbers[savedChapter - 1];
                if (savedScene > 0)
                    saveLine += " · сцена " + savedScene;
            }
            Box(42, 153, 704, 40, RoutePrintLight);
            Box(42, 153, 128, 40, RoutePrintGreen, "СЛОТ " + (s.Slot + 1), 19, RoutePrintLight);
            Box(178, 153, 560, 40, null, saveLine, 20, RoutePrintInk);

            for (int index = 0; index < JournalChapters.Length; index++)
                RoutePrintCard(s, index, page, savedChapter);

            RoutePrintPreview(s, page);
            RoutePrintFooter(s);
        }

        void RoutePrintRails(int x)
        {
            for (int tie = 0; tie < 5; tie++)
                Box(x + 4 + tie * 13, 87, 2, 22, RoutePrintGold);
            Box(x, 91, 70, 2, RoutePrintGold);
            Box(x, 103, 70, 2, RoutePrintGold);
        }

        void RoutePrintCard(GameSession s, int index, int page, int savedChapter)
        {
            const int width = 228, height = 92;
            int number = index + 1;
            int x = 42 + index / 4 * (width + 10);
            int y = 204 + index % 4 * (height + 8);
            string key = "chapter" + number;
            bool focused = s.Selection == key;
            bool preview = number == page;
            bool saved = number == savedChapter;
            bool sealedOrder = RoutePrintHasSeal(s.RouteOrders, number);
            int inset = focused ? 4 : 2;

            Box(x, y, width, height, focused ? RoutePrintRed : preview ? RoutePrintGreen : RoutePrintRule, key: key);
            Box(x + inset, y + inset, width - 2 * inset, height - 2 * inset,
                preview ? RoutePrintGold : RoutePrintLight);
            Box(x + 7, y + 7, 42, 78, preview || focused ? RoutePrintRed : RoutePrintGreen,
                JournalNumbers[index], 17, RoutePrintLight);
            Box(x + 53, y + 5, 167, saved || sealedOrder ? 56 : 82, null,
                JournalChapters[index].ShortName, 20, RoutePrintInk);

            if (saved)
                Box(x + (sealedOrder ? 55 : 97), y + 63, 78, 21, RoutePrintRed, "СОХР.", 14, RoutePrintLight);
            if (sealedOrder)
                Box(x + (saved ? 140 : 97), y + 63, 78, 21, RoutePrintGreen, "ПЕЧАТЬ", 14, RoutePrintLight);
        }

        void RoutePrintPreview(GameSession s, int page)
        {
            var chapter = JournalChapters[page - 1];
            Box(778, 40, 460, 556, RoutePrintGreen);
            Box(782, 44, 452, 548, RoutePrintLight);
            Box(788, 50, 440, 26, RoutePrintGreen,
                "ГЛАВА " + JournalNumbers[page - 1] + "   /   ВСЕГО СЦЕН  " + s.RouteCount(page), 17, RoutePrintLight);
            string title = page == 10 ? "Прибавочная стоимость есть?\nА если найду?" : chapter.Title;
            Box(790, 77, 436, 74, null, title, title.Contains("\n") ? 27 : 33, RoutePrintInk);
            JournalLandscape(chapter, page, 788, 152, 440, 252);
            Box(788, 409, 440, 36, null, chapter.Place, 19, RoutePrintGreen);
            Box(788, 452, 440, 2, RoutePrintRule);

            bool sealedOrder = RoutePrintHasSeal(s.RouteOrders, page);
            Box(788, 463, 440, 26, null, sealedOrder ? "ПОРУЧЕНИЕ  ·  ПЕЧАТЬ ПОЛУЧЕНА" : "ПОРУЧЕНИЕ",
                16, sealedOrder ? RoutePrintGreen : RoutePrintRed);
            Box(788, 490, 440, 39, null, SliceGame.OrderName(page), 27, RoutePrintInk);
            Box(908, 540, 200, 36, RoutePrintGold, "Награда  +" + SliceGame.OrderCoins(page) + " монет",
                18, RoutePrintInk);
        }

        void RoutePrintFooter(GameSession s)
        {
            bool practice = s.PracticeMode;
            bool modeFocus = s.Selection == "mode";
            string modeInk = modeFocus ? RoutePrintInk : RoutePrintLight;
            Box(42, 612, 368, 64, RoutePrintInk, key: "mode");
            Box(45, 615, 362, 58, modeFocus ? RoutePrintGold : RoutePrintGreen);
            Box(51, 615, 350, 33, null, practice ? "ОДНА ГЛАВА" : "КАМПАНИЯ", 24, modeInk);
            Box(51, 648, 350, 23, null, practice ? "Перейти к кампании  →" : "Перейти к одной главе  →", 16, modeInk);

            string effect = practice ? "Без сохранения прогресса" : s.Saved ? "Замена сохранения\nс подтверждением" : "Прогресс сохраняется";
            Box(422, 612, 324, 64, null, effect, 20, RoutePrintInk);

            bool closeFocus = s.Selection == "close";
            Box(778, 612, 460, 64, RoutePrintInk, key: "close");
            Box(781, 615, 454, 58, closeFocus ? RoutePrintGold : RoutePrintLight,
                "←  Назад", 23, RoutePrintInk);
        }

        static bool RoutePrintHasSeal(int mask, int chapter)
        {
            return (mask & (1 << (chapter - 1))) != 0;
        }

        static int RoutePrintSavedChapter(GameSession s, out int scene)
        {
            scene = 0;
            if (!s.Saved || string.IsNullOrEmpty(s.SavedScene))
                return 0;

            string id = s.SavedScene;
            int separator = id.IndexOf('.');
            if (separator <= 0 || !int.TryParse(id.Substring(0, separator), NumberStyles.None,
                    CultureInfo.InvariantCulture, out int chapter) || chapter < 1 || chapter > JournalChapters.Length)
                return 0;

            int.TryParse(id.Substring(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out scene);
            return chapter;
        }
    }
}
