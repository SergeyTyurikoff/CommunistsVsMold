using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        internal void OrdersPrint(SliceGame g, int page)
        {
            page = Math.Max(1, Math.Min(JournalChapters.Length, page));

            Box(0, 0, 1280, 720, JournalInk);
            Box(14, 14, 1252, 692, JournalRule);
            Box(19, 19, 1242, 682, JournalPaper);
            Box(29, 29, 1222, 662, JournalPale);
            Box(36, 36, 1208, 648, JournalPaper);
            Box(52, 39, 1176, 48, JournalInk, "ПУТЕВОЙ ЖУРНАЛ", 34, JournalPale);

            JournalButton(1000,41,220,44,"Оружие и приёмы","journalGuide",false);
            JournalButton(52, 98, 229, 44, "Карта путешествия", "journalMap", false);
            JournalButton(294, 98, 229, 44, "Бестиарий", "journalFoes", false);
            JournalButton(536, 98, 229, 44, "Подшивка газет", "journalNews", false);
            JournalButton(778, 98, 220, 44, "Задания", "journalOrders", true);
            Box(1011, 98, 217, 44, JournalInk, "Вернуться в игру", 19, JournalPale, "closeJournal");
            Box(52, 154, 1176, 2, JournalRule);
            Box(52, 617, 1176, 2, JournalRule);

            Box(52, 169, 1176, 433, JournalRule);
            Box(56, 173, 1168, 425, JournalPale);
            Box(72, 179, 862, 48, null, "ВЕДОМОСТЬ ЗАДАНИЙ", 34, JournalInk);
            Box(960, 187, 248, 34, JournalGreen,
                "Выполнено   " + SliceGame.CountBits(g.OrderMask) + " / " + JournalChapters.Length, 19, JournalPale);
            Box(72, 230, 1136, 3, JournalInk);
            Box(72, 236, 1136, 1, JournalRule);

            if (page > g.Chapter)
            {
                Box(357, 275, 566, 259, JournalRule);
                Box(360, 278, 560, 253, JournalClosed);
                Box(378, 293, 524, 88, null, JournalNumbers[page - 1], 58, JournalRed);
                Box(400, 388, 480, 2, JournalRule);
                Box(378, 400, 524, 53, null, "Глава ещё закрыта", 30, JournalInk);
                Box(378, 461, 524, 43, null, "Задание появится после открытия главы.", 20, JournalInk);
            }
            else
            {
                OrderEntry(g, page);
            }

            Box(72, 566, 1136, 1, JournalRule);
            Box(72, 571, 1136, 23, null,
                g.Deals>0?"Приказ № 0   •   Начислено 60. Удержано 54. На руки 6. Здоровье −3."+
                    (g.Deals>1?"   Условия знакомы. Подписано "+g.Deals+" раз.":""):
                    "Задания необязательны. Награда начисляется автоматически. Прогресс сохраняется вместе с участком.",
                17, g.Deals>0?JournalRed:JournalMuted);
            JournalFolios(page, g.Chapter, 0, false);
        }

        void OrderEntry(SliceGame g, int page)
        {
            var chapter = JournalChapters[page - 1];
            bool completed = (g.OrderMask & (1 << (page - 1))) != 0;
            bool current = page == g.Chapter;
            int goal = SliceGame.OrderGoal(page);
            string name = SliceGame.OrderName(page);
            int nameSize = Math.Max(18, Math.Min(32, 690 / Math.Max(1, name.Length)));

            JournalLandscape(chapter, page, 72, 247, 561, 282);
            Box(72, 534, 561, 22, null, SliceGame.OrderScene(page) + "   /   " + chapter.Place, 18, JournalRed);
            Box(651, 247, 2, 305, JournalRule);

            Box(674, 247, 534, 53, null, name, nameSize, JournalInk);
            Box(674, 305, 534, 2, JournalRule);
            Box(674, 314, 534, 57, null, SliceGame.OrderNote(page), 20, JournalInk);
            Box(674, 381, 534, 1, JournalRule);

            if (current || completed)
            {
                int progress = completed ? goal : g.OrderProgress;
                float fraction = completed ? 1f : Math.Max(0f, Math.Min(1f, (float)progress / Math.Max(1, goal)));
                Box(674, 389, 534, 29, null, "Прогресс   " + progress + " / " + goal, 21, JournalInk);
                Box(674, 424, 534, 12, JournalClosed);
                if (fraction > 0f)
                    Box(676, 426, 530 * fraction, 8, JournalGreen);
            }
            else
            {
                Box(674, 389, 534, 29, null, "Прогресс   — / " + goal, 21, JournalInk);
                Box(674, 419, 534, 22, null, "Счётчик доступен в текущей главе", 16, JournalMuted);
            }

            Box(674, 446, 534, 1, JournalRule);
            Box(674, 458, 258, 94, JournalClosed);
            Box(674, 464, 258, 24, null, completed ? "ЗАЧИСЛЕНО" : "НАГРАДА", 16, JournalInk);
            Box(674, 489, 258, 54, null, "+" + SliceGame.OrderCoins(page) + " мон.", 32, JournalInk);

            if (completed)
            {
                Box(947, 458, 261, 94, JournalRed);
                Box(950, 461, 255, 88, JournalPale);
                Box(955, 466, 245, 78, JournalRed);
                Box(957, 468, 241, 74, JournalPale, "ВЫПОЛНЕНО", 24, JournalRed);
            }
            else
            {
                Box(947, 458, 261, 94, JournalClosed, !current || g.MissedOrder ? "НЕ ВЫПОЛНЕНО" : g.OrderActive ? "В РАБОТЕ" : "ВПЕРЕДИ", 21, JournalInk);
            }
        }

        void OrderBadge(SliceGame g)
        {
            int chapter = g.Chapter;
            if (chapter < 1 || chapter > JournalChapters.Length)
                return;

            bool completed = (g.OrderMask & (1 << (chapter - 1))) != 0;
            int goal = SliceGame.OrderGoal(chapter);
            string title = SliceGame.OrderName(chapter);
            if (title.Length > 19)
                title = title.Substring(0, 18).TrimEnd() + "…";

            string detail = g.MissedOrder ? "Условие нарушено" : (completed ? goal : g.OrderProgress) + " / " + goal;
            if (completed)
                detail += "   ·   +" + SliceGame.OrderCoins(chapter) + " мон.";

            // The journal shortcut occupies x=28..82 on the same row.
            const int x = 88, y = 130, width = 227, height = 38;
            float flash = completed ? Math.Max(0f, Math.Min(1f, g.OrderFlash / 2.4f)) : 0f;
            Box(x, y, width, height, flash > 0f ? JournalRed : completed ? JournalGreen : JournalInk, key: "orders");
            Box(x, y, 3, height, completed ? Gold : JournalRule);
            Box(x + 6, y + 1, width - 12, 18, null, title, 15, JournalPale);
            Box(x + 6, y + 19, width - 12, 16, null, detail, 14, completed ? JournalPale : JournalPaper);
            if (flash > 0f)
                Box(x + 3, y + height - 2, (width - 3) * flash, 2, Gold);
        }
    }
}
