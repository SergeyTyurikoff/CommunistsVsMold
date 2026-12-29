using System;
using System.Globalization;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        // A full entrance card would hide the charioteer and her first throw.
        void CartLine(SliceGame g,string line,string ink,string paper,string dye){
            float aim=g.Enemies[0].World-g.CameraX;
            float left=Math.Max(390,Math.Min(830,aim-207));
            float tip=Math.Max(left+30,Math.Min(left+378,aim));
            Cutout(tip-15,210,35,23,paper,0,0,35,0,12,23);
            Box(left,158,410,58,paper);
            Box(left+3,161,404,52,ink,line,22,paper);
            Box(left+3,161,6,52,dye);
        }
        // The caller supplies normalized progress over 1.48 seconds.
        void PrintEntrance(SliceGame g, string name, string line, string color, float progress)
        {
            if (!(progress > 0f && progress < 1f)) return;

            float arrive = PrintFightEase(progress / .16f);
            float leave = PrintFightEase((progress - .78f) / .22f);
            float opacity = arrive * (1f - leave);
            string paper = PrintFightInk(Cream, opacity);
            string ink = PrintFightInk(Black, opacity);
            string dye = PrintFightInk(color, opacity);
            if(g.FightShow==ShowFight.Medusa){CartLine(g,line,ink,paper,dye);return;}
            const float width = 704f;
            float x = 288f - 76f * (1f - arrive) + 54f * leave;
            float y = 204f + 12f * (1f - arrive) - 16f * leave;

            // Offset the ink impression and leave the carved marks outside the lettering.
            Cutout(x - 19, y + 9, width + 40, 116, dye,
                0, 33, width + 40, 0, width + 14, 97, 19, 116);
            Cutout(x, y, width, 114, paper,
                30, 7, width - 8, 0, width, 77, width - 25, 106, 0, 114);
            Cutout(x + 5, y + 5, width - 10, 103, ink,
                27, 6, width - 19, 0, width - 10, 69, width - 34, 95, 0, 103);
            Cutout(x + 102, y + 108, 500, 18, paper, 0, 18, 500, 0, 431, 11);
            PrintFightCuts(x - 27, y + 88, -1, 6, arrive, dye);
            PrintFightCuts(x + width + 24, y + 42, 1, 5, arrive, paper);

            if (!string.IsNullOrEmpty(name))
                Box(x + 47, y + 8, 610, 63, null, name, PrintFightType(name, 610, 56), paper);
            if (!string.IsNullOrEmpty(line))
                Box(x + 47, y + 69, 610, 30, null, line, PrintFightType(line, 610, 23), paper);
        }

        void CloseStrikeLane(BossStrike strike,float camera,float floor)
        {
            if(strike.Lead<=0&&strike.Recover<=BossStrike.Recovery-BossStrike.Flash)return;
            bool impact=strike.Lead<=0;
            float left=Math.Min(strike.Source,strike.Tip)-camera;
            float right=Math.Max(strike.Source,strike.Tip)-camera;
            float load=impact?1:Unit(1-strike.Lead/BossStrike.Windup);
            Box(left,floor-7,right-left,12,impact?"B52F36A0":"D69D3838");
            Box(left,floor+3,right-left,3,impact?Red:Gold);
            float tip=strike.Tip-camera;
            Stroke(tip,floor-12,tip,floor+6,3,impact?Cream:Gold);
            if(impact)ShowFragments(tip,floor-4,(BossStrike.Recovery-strike.Recover)/BossStrike.Flash,Gold,7);
            else{
                float needle=strike.Source-camera+(strike.Tip-strike.Source)*load;
                Box(Math.Min(needle,tip),floor+6,Math.Abs(needle-tip),2,"654126");
            }
        }

        void CloseStrikeLimb(BossStrike strike,float camera,float jointX,float jointY,float floor,
            bool tail,string ink)
        {
            if(strike.Lead<=0&&strike.Recover<=0)return;
            float load=strike.Lead>0?PrintFightEase(1-strike.Lead/BossStrike.Windup):0;
            float swing=strike.Lead>0?0:Unit((strike.Recover-.12f)/(BossStrike.Recovery-.12f));
            int dir=strike.Direction;
            float tip=strike.Tip-camera;
            float elbowX=jointX+dir*(18-51*load+54*swing);
            float elbowY=jointY-(tail?62:42)*load+22*swing;
            float endX=jointX+dir*(40-57*load);
            endX+=(tip-endX)*swing;
            float endY=jointY-(tail?119:58)*load;
            endY+=((tail?floor:floor-86)-endY)*swing;
            Stroke(jointX,jointY,elbowX,elbowY,tail?29:19,Black);
            Stroke(elbowX,elbowY,endX,endY,tail?19:16,Black);
            Stroke(jointX,jointY,elbowX,elbowY,tail?21:13,ink);
            Stroke(elbowX,elbowY,endX,endY,tail?11:9,ink);
            if(!tail)Blot(endX,endY,9,ink);
        }

        // The caller supplies normalized progress over the 0.72 seconds before the scorecard.
        void PrintFinish(SliceGame g, string color, float progress)
        {
            if (!(progress > 0f && progress < 1f)) return;

            float strike = PrintFightEase(progress / .19f);
            float release = PrintFightEase((progress - .19f) / .81f);
            float opacity = strike * (1f - release);
            string dye = PrintFightInk(color, opacity);
            string paper = PrintFightInk(Cream, opacity);
            float span = 132f + 190f * strike - 74f * release;
            float left = 100f - 56f * (1f - strike) - 42f * release;
            float right = 1280f - left - span;
            float lower = 373f + 31f * release;
            float upper = 285f - 31f * release;

            // Two opposing cuts frame the fight and peel apart towards the sides.
            Cutout(left, lower, span, 83, dye,
                0, 58, span, 0, span * .76f, 32, 14, 83);
            Cutout(right, upper, span, 83, dye,
                0, 83, span * .24f, 51, span - 14, 0, span, 25);
            Stroke(left + 18, lower + 61, left + span - 28, lower + 13, 3, paper);
            Stroke(right + span - 18, upper + 22, right + 28, upper + 70, 3, paper);
            PrintFightCuts(left + 38, lower + 45, 1, 5, strike, paper);
            PrintFightCuts(right + span - 38, upper + 91, -1, 5, strike, paper);
        }

        // The caller supplies normalized progress over 1.25 seconds for phases two and three.
        void PrintBeat(SliceGame g, int phase, string line, string color, float progress)
        {
            if (!(progress > 0f && progress < 1f) || (phase != 2 && phase != 3) ||
                string.IsNullOrEmpty(line)) return;

            bool third = phase == 3;
            int side = third ? 1 : -1;
            float arrive = PrintFightEase(progress / .13f);
            float leave = PrintFightEase((progress - .77f) / .23f);
            float opacity = arrive * (1f - leave);
            string dye = PrintFightInk(color, opacity);
            string paper = PrintFightInk(Cream, opacity);
            string ink = PrintFightInk(Black, opacity);
            if(g.FightShow==ShowFight.Medusa){CartLine(g,line,ink,paper,dye);return;}
            const float width = 476f;
            float x = 640f - width / 2f + side * (76f + 64f * (1f - arrive) - 47f * leave);
            float y = (third ? 239f : 207f) + 8f * (1f - arrive) - 8f * leave;

            Cutout(x - 6, y + 5, width + 12, 57, dye,
                0, 14, width + 12, 0, width - 6, 50, 12, 57);
            Cutout(x, y, width, 52, paper, 20, 4, width, 0, width - 20, 48, 0, 52);
            float edge = third ? x + width + 18 : x - 18;
            PrintFightCuts(edge, y + 31, side, third ? 6 : 4, arrive, dye);
            if (third) Stroke(x + 198, y + 63, x + width - 17, y + 54, 2, paper);
            Box(x + 31, y + 4, 414, 44, null, line, PrintFightType(line, 414, 23), ink);
        }

        void PrintFightCuts(float x, float y, int side, int count, float reach, string color)
        {
            for (int i = 0; i < count; i++)
            {
                float startX = x + side * i * 11;
                float startY = y + i * 4;
                Stroke(startX, startY, startX + side * (25 + i % 3 * 9) * reach,
                    startY - (16 + i % 2 * 5) * reach, 2 + i % 3, color);
            }
        }

        static float PrintFightEase(float value)
        {
            float t = Math.Max(0f, Math.Min(1f, value));
            return t * t * (3f - 2f * t);
        }

        static int PrintFightType(string text, int width, int largest)
            => Math.Max(1, Math.Min(largest, (int)(width / (.78f * text.Length))));

        static string PrintFightInk(string color, float opacity)
        {
            if (string.IsNullOrEmpty(color)) color = Gold;
            if (opacity >= 1f) return color;

            int alpha = 255;
            if (color.Length == 8 && int.TryParse(color.Substring(6, 2), NumberStyles.HexNumber,
                CultureInfo.InvariantCulture, out int suppliedAlpha))
            {
                alpha = suppliedAlpha;
                color = color.Substring(0, 6);
            }
            return color + ((int)(alpha * opacity + .5f)).ToString("X2", CultureInfo.InvariantCulture);
        }
    }
}
