using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        internal void ActionRibbon(SliceGame g, string place, string objective, string hint)
        {
            bool roadChapter = (g.Chapter >= 1 && g.Chapter <= 10) || g.Chapter == 12;
            if (!g.OnRoad || !roadChapter || g.Arena || g.TwinScene)
                return;

            Cutout(16, 8, 1248, 68, Black, 9, 0, 1239, 0, 1248, 9, 1248, 59,
                1239, 68, 9, 68, 0, 59, 0, 9);
            Box(29, 10, 1222, 2, Brass);
            Box(29, 72, 1222, 2, Brass);
            for (int y = 17; y < 68; y += 8)
            {
                Box(322, y, 2, 3, Brass);
                Box(1003, y, 2, 3, Brass);
            }

            Box(24, 15, 291, 54, Cream);
            Box(24, 15, 5, 54, Red);
            RibbonCaption(34, 17, 271, 28, place, 20, 14, Black);
            Box(34, 47, 70, 18, Red, g.Id, 15, Cream);
            // Depth belongs in the fixed scene plate. The world beneath it is reserved for windups.
            bool below=g.DepthIndex>0;
            if(below)Box(110,47,83,18,Black,"ЯРУС  −"+g.DepthIndex,14,Gold);
            RibbonTrack(below?199:116,54,below?106:189,11,8,
                RibbonFraction(g.WorldX,g.InVault?SliceGame.VaultEnd:g.Length),"C2A578",Red);

            bool secret = g.WhiteMarch && objective != null && objective.StartsWith("E ", StringComparison.Ordinal);
            string secretKey = secret && !g.PanelOpen ? "secret" : null;
            if (g.Training) LessonPrint(g);
            else if (g.RushActive)
            {
                if(g.CrossWarning>0){
                    for(int sign=-1;sign<=1;sign+=2){
                        float edge=sign<0?0:1280;
                        for(int i=0;i<2;i++){
                            float x=edge-sign*(15+18*i+8*(float)Math.Sin(16*g.CrossWarning));
                            Stroke(x,351,x+sign*16,332,10,Black);
                            Stroke(x,351,x+sign*16,370,10,Black);
                            Stroke(x,351,x+sign*16,332,5,Gold);
                            Stroke(x,351,x+sign*16,370,5,Gold);
                        }
                    }
                }
                Box(334, 15, 658, 54, Red);
                Box(342, 19, 258, 37, null, g.CrossWarning>0?"С ДВУХ СТОРОН!":g.LateSurge?"НАТИСК!":g.Id=="02.03"?"ПЕРЕЖИВИТЕ РАШ":"ЗОМБИ-РАШ",
                    g.CrossWarning>0?24:g.Id=="02.03"?23:29, g.CrossWarning>0?Gold:Cream);
                double seconds = g.RushLeft > 0 && !float.IsInfinity(g.RushLeft) ? Math.Ceiling(g.RushLeft) : 0;
                RibbonCaption(604, 20, 124, 34, seconds.ToString("0") + " с", 25, 16, Black, Gold);
                RibbonCaption(732, 20, secret ? 148 : 252, 34, g.RushKills >= g.RushQuota ? "ПРЕМИЯ  +" + (4 + g.Difficulty * 2) : "До премии   " + (g.RushQuota - g.RushKills),
                    19, 14, Cream);
                if (secret)
                    Box(884, 20, 100, 34, Black, "E  /  Действие", 13, Cream, secretKey);
                RibbonTrack(342, 60, 642, 6, 12, RibbonFraction(g.RushLeft, g.RushTotal), "6E2019", Gold);
            }
            else
            {
                bool result = g.RushResult > 0;
                string detail = g.Lost ? null : hint;
                if (result)
                    detail = g.RushBonus > 0 ? "РАШ ЗАВЕРШЁН   ·   Премия +" + g.RushBonus : "РАШ ЗАВЕРШЁН   ·   Без премии";

                bool hasDetail = !string.IsNullOrWhiteSpace(detail);
                RibbonCaption(334, 16, 658, hasDetail ? 31 : 52, objective, 27, 16,
                    secret ? Black : Cream, secret ? Gold : null, secretKey);
                if (hasDetail)
                    RibbonCaption(334, 49, 658, 20, detail, 16, 13, result ? Cream : Gold, result ? Red : null);
            }

            if (g.HasAirJump)
            {
                Box(1014, 16, 60, 52, "362D25");
                RibbonArrow(1024, Cream, false);
                RibbonArrow(1047, g.AirReady ? Gold : "AA9273", !g.AirReady);
                Box(1014, 44, 60, 19, null, "ПРЫЖОК", 12, Cream);
            }

            int points = g.Points;
            if (points > 0 || g.Unclaimed > 0)
            {
                bool canInspect = g.CanInspect && !g.PanelOpen;
                string paper = canInspect ? Gold : "AA9273";
                string statsKey = canInspect ? "stats" : null;
                if (points > 0)
                {
                    Box(1080, 16, 96, 52, paper, key: statsKey);
                    Box(1088, 21, 24, 23, Black, "C", 17, paper);
                    Box(1114, 17, 54, 29, null, "+" + points, 24, Black);
                    Box(1090, 45, 76, 1, Black);
                    Box(1080, 47, 96, 17, null, "УЛУЧШИТЬ", 12, Black);
                }
                else
                    RibbonButton(1080, 96, "C", "УЛУЧШИТЬ", paper, Black, statsKey);
            }
            RibbonButton(1183, 70, "R", "СНОВА", Red, Cream, g.PanelOpen ? null : "retry");
        }

        static float RibbonFraction(float value, float total)
        {
            float fraction = total > 0 ? value / total : 0;
            return fraction > 0 ? Math.Min(1f, fraction) : 0;
        }

        void RibbonTrack(int x, int y, int width, int height, int segments, float fraction, string paper, string ink)
        {
            const int gap = 3;
            float step = (width + gap) / (float)segments;
            float segmentWidth = step - gap;
            for (int i = 0; i < segments; i++)
            {
                float segmentX = x + i * step;
                Box(segmentX, y, segmentWidth, height, paper);
                float fill = Math.Min(1f, fraction * segments - i);
                if (fill > 0)
                    Box(segmentX, y, segmentWidth * fill, height, ink);
            }
        }

        void RibbonCaption(int x, int y, int width, int height, string text, int size, int minSize, string ink,
            string paper = null, string key = null)
        {
            text = (text ?? "").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();
            // StageMark has no font metrics. Allow extra width for Cyrillic capitals.
            const float emPerCharacter = .8f;
            float textWidth = width - 18;
            size = Math.Max(minSize, Math.Min(size, (int)(textWidth / (emPerCharacter * Math.Max(1, text.Length)))));
            int capacity = (int)(textWidth / (emPerCharacter * size));
            if (text.Length > capacity)
            {
                int end = capacity - 1;
                if (char.IsHighSurrogate(text[end - 1]))
                    end--;
                text = text.Substring(0, end).TrimEnd() + "…";
            }
            Box(x, y, width, height, paper, text, size, ink, key);
        }

        void RibbonArrow(int x, string ink, bool hollow)
        {
            Cutout(x, 22, 16, 9, ink, 8, 0, 16, 9, 0, 9);
            Box(x + 5, 30, 6, 12, ink);
            if (hollow)
            {
                Cutout(x + 4, 26, 8, 4, "362D25", 4, 0, 8, 4, 0, 4);
                Box(x + 7, 29, 2, 11, "362D25");
            }
        }

        void RibbonButton(int x, int width, string letter, string caption, string paper, string ink, string key)
        {
            Box(x, 16, width, 52, paper, key: key);
            Box(x, 18, width, 27, null, letter, 24, ink);
            Box(x + 10, 45, width - 20, 1, ink);
            Box(x, 47, width, 17, null, caption, 12, ink);
        }
    }
}
