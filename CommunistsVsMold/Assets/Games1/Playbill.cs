namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const string BillPaper = "EAD5A5", BillIvory = "FFF0CB", BillInk = "27221E";
        const string BillRed = "9F3025", BillTeal = "28554F", BillGold = "F2BD55";
        const int BillLeft = 64, BillWidth = 1152, BillGround = 612;

        static readonly string[] BillNames = { "РОТшильд", "Мини-поезд", "Ящер", "Гопник", "Медуза" };
        void Playbill(GameSession s)
        {
            BillPaperwork("ПОВТОРНЫЕ БОИ", "ВЫБОР БОЯ", s.DifficultyName);
            const int cardWidth = 224, cardTop = 168, cardHeight = 365, gap = 8;
            for (int bout = 1; bout <= BillNames.Length; bout++)
            {
                int x = BillLeft + (bout - 1) * (cardWidth + gap);
                string key = "bout" + bout;
                bool selected = s.Selection == key;
                Box(x + 3, cardTop + 5, cardWidth, cardHeight, "BBA16F");
                Box(x, cardTop, cardWidth, cardHeight, BillInk, key: key);
                Box(x + 3, cardTop + 3, cardWidth - 6, cardHeight - 6, selected ? BillGold : BillIvory);
                Box(x + 6, cardTop + 6, cardWidth - 12, cardHeight - 12, BillIvory);
                BillPortrait(bout, x + 8, 176, cardWidth - 16, 221);
                Box(x + 14, 182, 47, 34, BillInk, "0" + bout, 23, BillIvory);
                Box(x + 8, 403, cardWidth - 16, 43, selected ? BillGold : BillIvory,
                    BillNames[bout - 1], 28, BillInk);
                Box(x + 18, 452, cardWidth - 36, 2, "AE9162");
                string record=s.ClassicMs(bout)>0?"АРХИВ   "+GameSession.ClockText(s.ClassicMs(bout)):"РЕКОРД ВРЕМЕНИ";
                Box(x + 8, 460, cardWidth - 16, 25, null, record, 15, BillRed);
                Box(x + 8, 486, cardWidth - 16, 35, null, GameSession.ClockText(s.BestMs(bout)), 29, BillInk);
            }

            bool seriesSelected = s.Selection == "marathon";
            string seriesInk = seriesSelected ? BillInk : BillIvory;
            Box(BillLeft, 549, BillWidth, 56, BillInk);
            Box(BillLeft + 3, 552, BillWidth - 6, 50, seriesSelected ? BillGold : BillRed, key: "marathon");
            BillPortrait(6,72,554,46,46);
            Box(122, 552, 300, 50, null, "СЕРИЯ ИЗ 5 БОЁВ", 27, seriesInk);
            Box(428, 563, 2, 28, seriesInk);
            bool archive=s.ClassicMs(6)>0;
            Box(450, 552, 420, archive?29:50, null, "РЕКОРД СЕРИИ   " + GameSession.ClockText(s.BestMs(6)), 21, seriesInk);
            if(archive)Box(450,580,420,21,null,"АРХИВ   "+GameSession.ClockText(s.ClassicMs(6)),15,seriesInk);
            Box(921, 552, 268, 50, null, "НАЧАТЬ СЕРИЮ  →", 22, seriesInk);

            Box(BillLeft, 634, 452, 60, null, "Режим не меняет кампанию", 22, BillIvory);
            BillButton(s, 974, 242, "Назад", "close", false);
        }

        void Scorecard(GameSession s)
        {
            bool following = s.Series && s.RoundWon && s.Bout < 5;
            string context = s.Series ? "БОЙ " + s.Bout + " ИЗ 5" : "ОДИНОЧНЫЙ БОЙ";
            BillPaperwork(s.Series ? "ПРОТОКОЛ СЕРИИ" : "ПРОТОКОЛ БОЯ", context, s.DifficultyName);

            Box(BillLeft + 4, 173, 368, 410, "BBA16F");
            Box(BillLeft, 168, 368, 410, BillInk);
            Box(BillLeft + 6, 174, 356, 398, BillIvory);
            BillPortrait(s.Series&&s.Bout==5&&s.RoundWon?6:s.Bout, BillLeft + 10, 178, 348, 298);
            Box(BillLeft + 18, 489, 332, 63, null, s.Series&&s.Bout==5&&s.RoundWon?"Кубок серии":BillNames[s.Bout - 1], 39, BillInk);

            const int panelX = 456, panelWidth = 760;
            Box(panelX + 4, 173, panelWidth, 410, "BBA16F");
            Box(panelX, 168, panelWidth, 410, BillInk);
            Box(panelX + 6, 174, panelWidth - 12, 398, BillIvory);
            string result = s.RoundWon ? (s.Series && s.Bout == 5 ? "СЕРИЯ ВЫИГРАНА" : "ПОБЕДА") : "ПОРАЖЕНИЕ";
            string resultDye = s.RoundWon ? BillTeal : BillRed;
            Box(panelX + 10, 178, panelWidth - 20, 86, resultDye, result, 48, BillIvory);

            int recordIndex = s.Series ? 6 : s.Bout;
            if (s.Series)
            {
                for (int bout = 1; bout <= BillNames.Length; bout++)
                {
                    bool current = bout == s.Bout;
                    string color = current ? resultDye : bout < s.Bout ? "C0C7A1" : BillPaper;
                    Box(466 + (bout - 1) * 150, 280, 140, 43, color, "0" + bout, 23,
                        current ? BillIvory : BillInk);
                }

                BillTime(466, 343, 240, 164, "ВРЕМЯ БОЯ", s.RoundMs);
                BillTime(716, 343, 240, 164, "ВРЕМЯ СЕРИИ", s.TotalMs);
                BillTime(966, 343, 240, 164, s.NewBest ? "НОВЫЙ РЕКОРД" : "РЕКОРД СЕРИИ",
                    s.BestMs(recordIndex), s.NewBest);
            }
            else
            {
                BillTime(466, 280, 365, 227, "ВРЕМЯ БОЯ", s.RoundMs);
                BillTime(841, 280, 365, 227, s.NewBest ? "НОВЫЙ РЕКОРД" : "РЕКОРД БОЯ",
                    s.BestMs(recordIndex), s.NewBest);
            }

            var g=s.Game;
            Box(466,515,90,46,BillRed,"РАНГ  "+g.StyleRank,18,BillIvory);
            Box(556,515,650,46,BillTeal,g.StylePoints+" очк.    /    Серия ×"+g.LongestChain+
                "    /    Контрудары "+g.CounterHits+"    /    "+(g.StarTaken?"Звезда +15":"Без звезды"),18,BillIvory);

            BillButton(s, BillLeft, following ? 368 : 566, s.Series ? "Начать серию заново" : "Повторить бой",
                "replay", !following);
            BillButton(s, following ? 456 : 650, following ? 356 : 566, "К списку боёв", "bill", false);
            if (following)
                BillButton(s, 836, 380, "Следующий бой", "following", true);
        }

        void BillPaperwork(string title, string context, string difficulty)
        {
            Box(0, 0, 1280, 720, BillPaper);
            for (int i = 0; i < 96; i++)
            {
                int x = 35 + (i * 197 + i * i * 7) % 1200;
                int y = 28 + (i * 79 + i * i * 11) % 570;
                Box(x, y, 2 + i % 4, 1, "C9AA75");
            }
            Box(30, 25, 1220, 2, "AE9162");
            Box(30, 27, 2, BillGround - 27, "AE9162");
            Box(1248, 27, 2, BillGround - 27, "AE9162");
            Box(0, BillGround, 1280, 720 - BillGround, BillInk);
            Box(0, BillGround, 1280, 4, BillGold);
            Box(30, 704, 1220, 1, "806A4B");

            Box(BillLeft, 48, 796, 101, BillInk);
            Box(BillLeft, 42, 796, 101, BillRed);
            for (int i = 0; i < 4; i++)
            {
                Cutout(77 + 6 * i, 57, 33, 65, BillIvory, 23, 0, 33, 0, 4, 65, 0, 65);
                Cutout(806 - 6 * i, 57, 33, 65, BillIvory, 29, 0, 33, 0, 10, 65, 0, 65);
            }
            Box(120, 42, 684, 101, null, title, 62, BillIvory);
            Box(884, 42, 332, 101, BillIvory);
            Box(884, 42, 332, 4, BillTeal);
            Box(894, 49, 312, 49, null, context, 24, BillTeal);
            Box(906, 100, 288, 1, "AE9162");
            Box(894, 102, 312, 34, null, "Сложность   /   " + difficulty, 19, BillInk);
        }

        void BillPortrait(int bout, int x, int y, int width, int height)
        {
            // Sample inside each print to avoid neighbouring colours when scaled.
            int column=(bout-1)%3, row=(bout-1)/3;
            int side=System.Math.Min(width,height);
            int l=column*512+4,t=row*512+4;
            Box(x,y,width,height,BillInk);
            Art("boutprints",x+width*.5f,y+(height+side)*.5f,side,l,t,l+504,t+504);
        }

        void BillTime(int x, int y, int width, int height, string label, int milliseconds, bool best = false)
        {
            string ink = best ? BillInk : BillTeal;
            Box(x, y, width, height, best ? BillGold : BillPaper);
            Box(x, y, width, 4, ink);
            int center = y + height / 2;
            Box(x + 8, center - 67, width - 16, 33, null, label, 19, ink);
            Box(x + 22, center - 28, width - 44, 2, "AE9162");
            Box(x + 8, center - 12, width - 16, 71, null, GameSession.ClockText(milliseconds),
                width < 300 ? 40 : 54, BillInk);
        }

        void BillButton(GameSession s, int x, int width, string label, string key, bool primary)
        {
            bool selected = s.Selection == key;
            Box(x, 634, width, 60, selected ? BillIvory : "AE9162");
            Box(x + 3, 637, width - 6, 54, selected ? BillGold : primary ? BillRed : "40342A",
                label, 24, selected ? BillInk : BillIvory, key);
        }
    }
}
