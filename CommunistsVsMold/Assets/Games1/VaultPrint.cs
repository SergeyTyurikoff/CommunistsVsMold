using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private const float VaultBayWidth = 592f;

        void DrawVaultCrack(SliceGame g)
        {
            float x=SliceGame.VaultCrack-g.CameraX;
            if(x< -100f||x>1380f)return;
            Box(x-54,552,108,60,"432C2E");
            Box(x-39,569,78,43,Black);
            Stroke(x-46,570,x-28,555,4,Cream);
            Stroke(x+31,556,x+46,570,4,Gold);
            if(Math.Abs(g.WorldX-SliceGame.VaultCrack)<205f&&g.Height<94f)
                Box(x-81,516,162,28,Black,"S   /   ЩЕЛЬ",16,Gold);
        }

        void VaultAlcoveView(SliceGame g)
        {
            float exit=SliceGame.VaultAlcoveExit-g.CameraX;
            Box(exit-72,486,144,126,"170F16");
            Box(Math.Max(0,exit-88),453,176,28,Black,"←   В ВОДОСБРОС",16,Gold);
            Box(0,612,1280,45,"35292C");
            Box(0,612,1280,4,"C49063");
            var e=g.VaultMimic;
            float x=e.World-g.CameraX;
            if(e.Health==0){
                Box(x-61,579,122,33,Black);
                Stroke(x-52,583,x+37,561,9,"A26C54");
                return;
            }

            bool open=g.VaultMimicExposed, warning=g.MimicWind>0f;
            if(warning){
                float left=x+(e.Direction<0?-SliceGame.MimicReach:-22f);
                float width=SliceGame.MimicReach+22f;
                Box(left,604,width,8,Red);
                Box(left,606,width*Unit(1-g.MimicWind/(SliceGame.MimicLead*g.WarningScale)),4,Gold);
            }
            Box(x-58,474,116,138,Black);
            Box(x-51,480,102,128,"593C34");
            Box(x-44,489,88,64,open?Red:Soot);
            Box(x-58,open?391:464,116,open?60:34,Black);
            Box(x-51,open?396:468,102,open?50:27,"A26C54");
            for(int i=-2;i<=2;i++)
                Stroke(x+i*18,490,x+i*18,open?511:478,4,open?Cream:Black);
            if(open)Spore(x,520,26);
            if(e.HitPulse>0f||e.StrainFlash>0f)Burst(x,open?520:482,28);

            float label=Math.Max(0,Math.Min(1068,x-106));
            Box(label,351,212,29,warning?Red:Black,
                open?"ПАСТЬ ОТКРЫТА":warning?"ПРЫЖОК / ОТХОД":"МИМИК",16,open?Gold:Cream);
            Box(label+8,380,196,5,Black);
            Box(label+8,380,196f*e.Health/e.MaxHealth,5,Gold);
        }

        // Reuse the Cutout point arrays across frames.
        private static readonly float[] VaultOuterArch =
        {
            0, 502, 0, 214, 14, 150, 47, 96, 93, 51, 163, 18, 231, 1,
            261, 1, 329, 18, 399, 51, 445, 96, 478, 150, 492, 214, 492, 502
        };

        private static readonly float[] VaultInnerArch =
        {
            0, 466, 0, 184, 12, 130, 41, 82, 82, 44, 137, 14, 196, 0,
            222, 0, 281, 14, 336, 44, 377, 82, 406, 130, 418, 184, 418, 466
        };

        private static readonly float[] VaultKeystone =
        {
            0, 0, 62, 0, 56, 32, 44, 63, 18, 63, 6, 32
        };

        private static readonly float[] VaultLampCap =
        {
            0, 17, 7, 5, 15, 0, 27, 0, 35, 5, 42, 17
        };

        private void VaultBackdrop(float camera, float time)
        {
            Box(0, 0, 1280, 720, "1B1216");
            Box(0, 80, 1280, 532, "2D191D");
            Box(0, 89, 1280, 7, "3E2427");
            Box(0, 96, 1280, 5, "231418");
            Box(0, 338, 1280, 3, "211316");
            Box(0, 482, 1280, 5, "231418");
            Box(0, 574, 1280, 38, "241619");

            float masonryTravel = camera * 0.58f;
            float masonryOffset = -(masonryTravel % VaultBayWidth);
            for (float x = masonryOffset; x - 39f < 1280f; x += VaultBayWidth)
            {
                if (x + 39f > 0f)
                    VaultPier(x);
            }

            float recessOffset = (masonryTravel - camera * 0.29f) % 204f;
            for (float x = masonryOffset - VaultBayWidth; x + 49.5f < 1280f; x += VaultBayWidth)
            {
                if (x + 545f > 0f)
                    VaultArch(x, recessOffset);
            }

            for (float x = masonryOffset; x - 91f < 1280f; x += VaultBayWidth)
            {
                if (x + 91f > 0f)
                    VaultLamp(x, time + (x + masonryTravel) / VaultBayWidth * 0.71f);
            }

            Box(0, 431, 1280, 37, "100C10");
            Box(0, 432, 1280, 28, "423033");
            Box(0, 433, 1280, 4, "6C4942");
            Box(0, 439, 1280, 2, "59403C");
            Box(0, 453, 1280, 7, "2A1D22");
            Box(0, 460, 1280, 2, "513133");
            Box(0, 512, 1280, 20, "120D11");
            Box(0, 513, 1280, 14, "413036");
            Box(0, 515, 1280, 2, "634843");
            Box(0, 523, 1280, 4, "2A1D23");

            float pipeTravel = camera * 0.83f;
            float pipeOffset = 293f - pipeTravel % VaultBayWidth;
            for (float x = pipeOffset - VaultBayWidth; x - 69f < 1280f; x += VaultBayWidth)
            {
                if (x + 85f > 0f)
                    VaultValveAndLeak(x, time + (x + pipeTravel - 293f) / VaultBayWidth * 0.47f);
            }

            Box(0, 612, 1280, 108, "0B090B");
            Box(0, 612, 1280, 2, "302125");
            Box(0, 617, 1280, 2, "171014");
        }

        private void VaultPier(float x)
        {
            Box(x - 39, 105, 78, 507, "221317");
            Box(x - 35, 108, 68, 504, "422429");
            Stroke(x - 32, 110, x - 32, 609, 2, "533033");
            for (int y = 167; y <= 567; y += 80)
                Stroke(x - 35, y, x + 33, y + 2, 3, "27171C");
        }

        private void VaultArch(float x, float recessOffset)
        {
            Cutout(x + 53, 114, 492, 502, "170E13", VaultOuterArch);
            Cutout(x + 50, 110, 492, 502, "573236", VaultOuterArch);
            Cutout(x + 87, 146, 418, 466, "130D12", VaultInnerArch);
            Cutout(x + 87, 163, 418, 466, "2B1B21", VaultInnerArch);

            Box(x + 87, 477, 418, 135, "24181F");
            Box(x + 87, 571, 418, 41, "1B161C");
            Stroke(x + 88, 352, x + 504, 352, 3, "21151B");
            Stroke(x + 88, 396, x + 504, 396, 3, "21151B");
            Stroke(x + 88, 477, x + 504, 477, 3, "1A1218");
            Stroke(x + 88, 568, x + 504, 568, 2, "36252B");
            VaultRecessCourse(x + 92, 353, 396, (recessOffset + 31f) % 204f);
            VaultRecessCourse(x + 92, 397, 477, (recessOffset + 108f) % 204f);
            Stroke(x + 115, 584, x + 157, 583, 2, "38282D");
            Stroke(x + 277, 598, x + 339, 598, 2, "302631");
            Stroke(x + 406, 579, x + 450, 580, 2, "3A282B");

            VaultArchJoint(x, 64, 261, 99, 277);
            VaultArchJoint(x, 97, 207, 128, 229);
            VaultArchJoint(x, 143, 162, 169, 191);
            VaultArchJoint(x, 213, 129, 224, 161);
            VaultArchJoint(x, 51, 352, 87, 352);
            VaultArchJoint(x, 51, 403, 87, 405);
            VaultArchJoint(x, 51, 553, 87, 551);

            Stroke(x + 104, 211, x + 139, 177, 2, "754644");
            Stroke(x + 156, 162, x + 204, 139, 2, "794946");
            Stroke(x + 58, 306, x + 65, 274, 2, "754644");
            Stroke(x + 489, 197, x + 470, 178, 2, "693C3D");

            Cutout(x + 267, 109, 62, 63, "25151A", VaultKeystone);
            Cutout(x + 265, 104, 62, 63, "87534B", VaultKeystone);
            Stroke(x + 271, 109, x + 277, 136, 3, "AC705C");
            Stroke(x + 285, 161, x + 306, 161, 3, "593134");
        }

        private void VaultArchJoint(float x, float outside, float outsideY, float inside, float insideY)
        {
            Stroke(x + outside, outsideY, x + inside, insideY, 3, "301B22");
            Stroke(x + VaultBayWidth - outside, outsideY, x + VaultBayWidth - inside, insideY, 3, "301B22");
        }

        private void VaultRecessCourse(float left, float top, float bottom, float offset)
        {
            // Taper the joints as they enter and leave the stone opening.
            if (offset > 0f)
            {
                float height = Math.Min(bottom - top, offset * 4f);
                Stroke(left + offset, top, left + offset + 1, top + height, 2, "21151B");
            }

            float right = left + offset + 204;
            float remainingHeight = Math.Min(bottom - top, (204f - offset) * 4f);
            Stroke(right, top, right + 1, top + remainingHeight, 2, "21151B");
        }

        private void VaultLamp(float x, float time)
        {
            float glow = (float)Math.Sin(time * 5.2) * 2f + (float)Math.Sin(time * 9.7);
            Blot(x, 299, 88 + glow, "F38B3108");
            Blot(x, 299, 72 + glow, "F38B3109");
            Blot(x, 299, 58 + glow, "F590310C");
            Blot(x, 299, 45 + glow, "F79B3812");
            Blot(x, 299, 33 + glow, "FFAB4520");
            Blot(x, 299, 23 + glow, "FFC35B2A");

            Stroke(x, 246, x, 279, 7, "1C1117");
            Box(x - 17, 275, 34, 48, "1B1116");
            Cutout(x - 21, 262, 42, 17, "382121", VaultLampCap);
            Box(x - 12, 280, 24, 34, "B65B2D");
            Blot(x + 1, 298, 10 + glow * 0.35f, "FFB64E");
            Stroke(x + 1, 301, x + 1, 290, 5, "FFE2A0");
            Stroke(x - 12, 281, x - 9, 315, 3, "643825");
            Stroke(x + 12, 281, x + 9, 315, 3, "643825");
            Box(x - 15, 314, 30, 6, "6F412C");
        }

        private void VaultValveAndLeak(float x, float time)
        {
            Box(x - 69, 428, 15, 37, "291C22");
            Box(x - 65, 430, 4, 31, "785348");
            Box(x - 11, 424, 22, 43, "5C3631");
            Blot(x + 2, 447, 27, "180F14");
            Blot(x, 444, 24, "A46044");
            Blot(x, 444, 17, "302027");
            Stroke(x - 16, 444, x + 16, 444, 4, "A46044");
            Stroke(x, 428, x, 460, 4, "8A4C39");
            Blot(x, 444, 7, "C07B51");
            Blot(x + 1, 445, 3, "66392F");
            Stroke(x - 16, 431, x - 8, 425, 3, "DA9365");
            Stroke(x + 12, 460, x + 17, 456, 2, "5F3330");

            Box(x + 66, 509, 18, 23, "624039");
            Box(x + 69, 511, 3, 18, "946550");
            Blot(x + 77, 534, 2, "74818A");
            float cycle = time * 0.81f;
            float phase = cycle - (float)Math.Floor(cycle);
            if (phase < 0.86f)
            {
                float fall = phase / 0.86f;
                float y = 537f + 69f * fall * fall;
                Stroke(x + 77, y - 4, x + 77, y, 2, "72919C");
                Blot(x + 77, y, 2, "A6B8B8");
            }
            else
            {
                float impact = (phase - 0.86f) / 0.14f;
                float radius = 1f + 6f * impact;
                string ripple = impact < 0.6f ? "536A794D" : "536A7927";
                Stroke(x + 77 - radius, 608, x + 77 + radius, 608, 2, ripple);
            }
        }
    }
}
