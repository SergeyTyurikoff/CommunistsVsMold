using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private void SquareHud(SharedRaceWorld w)
        {
            const string Coal = "201616";
            const string Shadow = "382321";
            const string Red = "901F25";
            const string Cream = "F6E7C4";
            const string Gold = "F4C568";
            const string Turquoise = "77DCD0";

            var left = w.Left;
            var right = w.Right;

            if (w.Ended)
            {
                string result = "НИЧЬЯ ПО ОЧКАМ";
                string resultInk = Cream;
                if (left.Score > right.Score)
                {
                    result = "ПОБЕДА ИГРОКА 1";
                    resultInk = Gold;
                }
                else if (right.Score > left.Score)
                {
                    result = "ПОБЕДА ИГРОКА 2";
                    resultInk = Turquoise;
                }

                Box(0, 0, 1280, 720, Coal);
                Box(24, 22, 1232, 676, Cream);
                Box(28, 26, 1224, 668, Shadow);
                Box(48, 44, 1184, 150, Red);
                Box(72, 81, 170, 3, Gold);
                Box(1038, 81, 170, 3, Turquoise);
                Box(260, 57, 760, 32, Red, "ГЛАВА 2  /  КРАСНАЯ ПЛОЩАДЬ", 20);
                Box(240, 91, 800, 61, Red, result, 48, resultInk);
                Box(288, 157, 704, 26, Red, $"ВРЕМЯ БОЯ  {Clock((int)w.Elapsed)}", 18);

                Box(84, 212, 1112, 374, Coal);
                Box(88, 216, 296, 40, Gold, "ИГРОК 1", 23, Coal);
                Box(386, 216, 508, 40, Red, "ИТОГИ БОЯ", 23);
                Box(896, 216, 296, 40, Turquoise, "ИГРОК 2", 23, Coal);
                Box(88, 260, 296, 58, Shadow, $"{left.Score}", 38, Gold);
                Box(386, 260, 508, 58, Cream, "ОЧКИ", 28, Coal);
                Box(896, 260, 296, 58, Shadow, $"{right.Score}", 38, Turquoise);
                ResultRow(322, "НАНЕСЕНО УРОНА", $"{left.Damage}", $"{right.Damage}");
                ResultRow(366, "УБИЙСТВА", $"{left.Kills}", $"{right.Kills}");
                ResultRow(410, "СОВМЕСТНЫЕ УБИЙСТВА", $"{left.JointKills}", $"{right.JointKills}");
                ResultRow(454, "ГИБЕЛИ", $"{left.Deaths}", $"{right.Deaths}");
                ResultRow(498, "БОНУС ЗА ФИНИШ", $"{left.FinishBonus}", $"{right.FinishBonus}");
                ResultRow(542, "ВРЕМЯ ФИНИША", FinishTime(left.FinishedAt), FinishTime(right.FinishedAt));

                ActionHint(307, 616, 318, "F2", "ПОВТОРИТЬ");
                ActionHint(655, 616, 318, "Tab", "МЕНЮ");
                return;
            }

            Box(0, 0, 1280, 104, Coal);
            Box(0, 100, 1280, 4, Red);
            PlayerCard(16, left, Gold);
            PlayerCard(936, right, Turquoise);

            string lead = "НИЧЬЯ";
            string leadInk = Cream;
            if (w.Leader < 0)
            {
                lead = "ЛИДИРУЕТ ИГРОК 1";
                leadInk = Gold;
            }
            else if (w.Leader > 0)
            {
                lead = "ЛИДИРУЕТ ИГРОК 2";
                leadInk = Turquoise;
            }

            Box(356, 8, 568, 36, Red, lead, 23, leadInk);
            int remaining = (int)Math.Ceiling(Math.Max(0, 240 - w.Elapsed));
            MatchStat(356, "ОСТАЛОСЬ", Clock(remaining));
            MatchStat(499, "ВОЛНА", w.Wave == 4 ? "ФИНИШ" : $"{w.Wave + 1} / 4");
            MatchStat(642, "ВРАГОВ", $"{w.Enemies.Count}");
            MatchStat(785, "ПОВЕРЖЕНО", $"{w.Defeated}");

            Box(0, 628, 1280, 92, Coal);
            Box(0, 628, 1280, 4, Red);
            Box(16, 637, 382, 23, Gold, "ИГРОК 1", 16, Coal);
            Box(413, 637, 558, 23, Turquoise, "ИГРОК 2      •      БЕГ НА NUMPAD — NUM ENTER", 16, Coal);
            Box(986, 637, 278, 23, Cream, "ОБЩИЕ КЛАВИШИ", 16, Coal);
            Control(16, 130, "A / D", "Движение");
            Control(152, 120, "W", "Прыжок");
            Control(278, 120, "F", "Огонь");
            Control(413, 182, "← →  /  Num 4 6", "Движение");
            Control(601, 178, "↑  /  Num 8", "Прыжок");
            Control(785, 186, "Пр. Ctrl  /  Num 0", "Огонь");
            Control(986, 136, "Shift", "Бег");
            Control(1128, 136, "Esc", "Пауза");

            if (w.Paused)
            {
                Box(282, 225, 716, 270, Coal);
                Box(290, 233, 700, 254, Cream);
                Box(298, 241, 684, 238, Shadow);
                Box(314, 257, 652, 98, Red, "ПАУЗА", 48);
                ActionHint(320, 383, 310, "Esc", "ПРОДОЛЖИТЬ");
                ActionHint(650, 383, 310, "Tab", "МЕНЮ");
            }

            void PlayerCard(int x, SharedRaceWorld.Hero hero, string accent)
            {
                Box(x, 8, 328, 88, Shadow);
                Box(x, 8, 5, 88, accent);
                Box(x + 12, 12, 105, 30, accent, $"ИГРОК {hero.Id}", 17, Coal);
                Box(x + 122, 12, 194, 30, Shadow, $"ОЧКИ  {hero.Score}", 18, accent);

                float life = Math.Max(0f, Math.Min(100f, hero.Life));
                Box(x + 12, 45, 154, 23, Shadow, $"ЗДОРОВЬЕ  {life:0}", 16);
                if (!hero.Alive)
                {
                    string state = hero.Respawn > 0
                        ? $"ВОЗВРАТ  {Math.Ceiling(hero.Respawn):0} с"
                        : "ВНЕ БОЯ";
                    Box(x + 166, 45, 150, 23, Shadow, state, 16, accent);
                }

                Box(x + 12, 71, 304, 18, Coal);
                if (life > 0)
                {
                    Box(x + 14, 73, 300 * life / 100, 14, accent);
                }
            }

            void MatchStat(int x, string label, string value)
            {
                Box(x, 48, 139, 48, Shadow);
                Box(x, 49, 139, 21, Shadow, label, 16);
                Box(x, 69, 139, 26, Shadow, value, 20);
            }

            void Control(int x, int width, string key, string action)
            {
                Box(x, 664, width, 25, Shadow, key, 18);
                Box(x, 690, width, 23, Coal, action, 16);
            }

            void ActionHint(int x, int y, int width, string key, string action)
            {
                Box(x, y, width, 56, Coal);
                Box(x + 8, y + 8, 70, 40, Cream, key, 22, Coal);
                Box(x + 82, y + 8, width - 90, 40, Coal, action, 21);
            }

            void ResultRow(int y, string label, string leftValue, string rightValue)
            {
                Box(88, y, 296, 40, Shadow, leftValue, 22, Gold);
                Box(386, y, 508, 40, Cream, label, 19, Coal);
                Box(896, y, 296, 40, Shadow, rightValue, 22, Turquoise);
            }

            string Clock(int seconds)
            {
                return $"{seconds / 60:00}:{seconds % 60:00}";
            }

            string FinishTime(float? seconds)
            {
                if (!seconds.HasValue)
                {
                    return "НЕ ФИНИШИРОВАЛ";
                }

                int tenths = (int)Math.Round(seconds.Value * 10, MidpointRounding.AwayFromZero);
                return $"{Clock(tenths / 10)},{tenths % 10}";
            }
        }
    }
}
