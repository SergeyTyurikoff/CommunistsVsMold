using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private void TitanPrint(float x, float foot, bool left, bool upper, float wind, float strike, float time, float hurt)
        {
            const string ink = "100D13";
            float attack = Math.Max(0f, Math.Min(1f, strike));
            float thrust = attack * attack * (3f - 2f * attack);
            float backswing = attack > 0f ? 1f - thrust : Math.Max(0f, Math.Min(1f, wind));
            float impact = Math.Max(0f, Math.Min(1f, hurt));
            float breath = (float)Math.Sin(time * (upper ? 2.8f : 3.4f));
            float lean = 2f * breath - 5f * backswing + (upper ? 4f : 10f) * thrust - 9f * impact;
            float stretch = 1f + 0.008f * breath - 0.018f * impact;
            float facing = left ? -1f : 1f;

            string skin = upper ? "85BC33" : "D04C35";
            string shade = upper ? "3E652D" : "822A2C";
            string light = upper ? "D2E652" : "F7824C";
            string face = impact > 0.55f ? (upper ? "C9EC81" : "FFAD8C") : skin;
            string metal = upper ? "677874" : "807B88";
            string edge = upper ? "B8C6A0" : "D5C2B2";
            string boot = upper ? "333F3A" : "453037";
            string leather = upper ? "61705B" : "805247";

            float handX = (upper ? 63f : 68f) + (upper ? -15f : -34f) * backswing + (upper ? 32f : 70f) * thrust;
            float handY = -145f + (upper ? 34f : 0f) * backswing - (upper ? 128f : 0f) * thrust;
            float angle = upper ? 0.27f * backswing - 1.15f * thrust : -0.22f * backswing;
            float fistCos = (float)Math.Cos(angle);
            float fistSin = (float)Math.Sin(angle);

            float ScreenX(float px, float py) => x + facing * (px - lean * py / 295f);
            float ScreenY(float py) => foot + py * stretch;

            void Stamp(float dx, float dy, float cos, float sin, string color, float[] points)
            {
                float minX = float.PositiveInfinity;
                float minY = float.PositiveInfinity;
                float maxX = float.NegativeInfinity;
                float maxY = float.NegativeInfinity;
                for (int i = 0; i < points.Length; i += 2)
                {
                    float px = points[i];
                    float py = points[i + 1];
                    float height = dy + px * sin + py * cos;
                    float sx = ScreenX(dx + px * cos - py * sin, height);
                    float sy = ScreenY(height);
                    points[i] = sx;
                    points[i + 1] = sy;
                    minX = Math.Min(minX, sx);
                    minY = Math.Min(minY, sy);
                    maxX = Math.Max(maxX, sx);
                    maxY = Math.Max(maxY, sy);
                }

                for (int i = 0; i < points.Length; i += 2)
                {
                    points[i] -= minX;
                    points[i + 1] -= minY;
                }

                if (left)
                {
                    for (int i = 0, j = points.Length - 2; i < j; i += 2, j -= 2)
                    {
                        (points[i], points[j]) = (points[j], points[i]);
                        (points[i + 1], points[j + 1]) = (points[j + 1], points[i + 1]);
                    }
                }

                Cutout(minX, minY, maxX - minX, maxY - minY, color, points);
            }

            void Shape(string color, params float[] points) => Stamp(0f, 0f, 1f, 0f, color, points);
            void Fist(string color, params float[] points) => Stamp(handX, handY, fistCos, fistSin, color, points);
            void Mark(string color, float width, float ax, float ay, float bx, float by)
                => Stroke(ScreenX(ax, ay), ScreenY(ay), ScreenX(bx, by), ScreenY(by), width, color);
            void Spot(string color, float radius, float px, float py)
                => Blot(ScreenX(px, py), ScreenY(py), radius, color);

            // Stacked soles and angular folds keep the stance weighted at the heels.
            Shape(ink, -72, -58, -35, -63, -16, -48, -14, -9, -22, 0, -72, 0, -81, -12);
            Shape(boot, -68, -54, -36, -58, -21, -47, -19, -11, -25, -5, -70, -5, -76, -13);
            Shape(leather, -72, -21, -57, -31, -30, -29, -23, -22, -24, -16, -73, -16);
            Shape(ink, -61, -127, -10, -129, 10, -105, -13, -51, -38, -41, -69, -56);
            Shape(shade, -58, -119, -9, -122, 3, -102, -17, -56, -40, -48, -63, -59);
            Shape(ink, -2, -110, 39, -113, 56, -88, 59, -35, 40, -21, 2, -28, -11, -56);
            Shape(skin, 0, -104, 35, -106, 49, -87, 50, -42, 39, -33, 6, -37, -5, -60);
            Mark(shade, 5, 11, -71, 20, -48);
            Shape(ink, 3, -48, 47, -53, 56, -42, 71, -18, 73, -7, 64, 0, -1, 0, -10, -12);
            Shape(boot, 7, -44, 44, -48, 51, -39, 67, -16, 68, -8, 63, -5, 1, -5, -5, -13);
            Shape(leather, 21, -22, 48, -29, 65, -16, 64, -12, 14, -12);
            Mark(ink, 3, 32, -40, 50, -40);

            // The far arm frames the shoulder and reads behind the apron or overalls.
            Shape(ink, -94, -175, -83, -202, -59, -216, -37, -210, -30, -189, -41, -144, -65, -128, -93, -139);
            Shape(shade, -89, -176, -78, -199, -58, -211, -42, -205, -35, -190, -46, -148, -66, -134, -88, -143);
            Shape(skin, -86, -176, -77, -195, -59, -204, -49, -202, -51, -184, -74, -165);
            Shape(ink, -104, -158, -96, -170, -74, -174, -58, -161, -58, -140, -71, -121, -96, -123, -104, -134);
            Shape(metal, -100, -157, -93, -165, -75, -169, -64, -159, -64, -141, -73, -126, -94, -128, -100, -135);
            Shape(edge, -98, -155, -93, -161, -76, -163, -70, -158, -80, -150, -98, -148);
            Mark(ink, 4, -98, -142, -76, -145);
            Spot(edge, 2.5f, -85, -134);

            Shape(ink, -66, -211, -39, -229, 17, -231, 53, -214, 69, -188, 54, -133, 34, -104, -30, -97, -62, -119, -72, -165);
            Shape(shade, -63, -207, -36, -223, 16, -225, 49, -210, 63, -186, 47, -134, 30, -110, -29, -103, -57, -122, -67, -166);
            Shape(skin, -60, -204, -35, -218, 10, -221, 44, -207, 54, -189, 27, -168, -21, -162, -56, -177);
            Shape(light, -57, -198, -38, -208, -13, -204, -24, -195, -51, -188);
            Mark(shade, 4, -56, -183, -37, -187);
            Mark(shade, 3, -52, -177, -39, -180);

            if (upper)
            {
                Shape(ink, -50, -205, -25, -213, 23, -205, 42, -180, 51, -122, 36, -95, -44, -95, -60, -120);
                Shape("344B47", -46, -200, -29, -207, 21, -199, 37, -177, 45, -123, 32, -100, -41, -101, -54, -121);
                Shape(skin, -29, -207, 6, -208, 23, -199, 25, -177, -35, -177);
                Shape(metal, -36, -167, 26, -174, 36, -125, 22, -111, -32, -112, -44, -127);
                Mark(edge, 4, -33, -162, 21, -168);
                Mark(ink, 3, -30, -151, 23, -157);
                Spot(edge, 4, -39, -180);
                Spot(edge, 4, 29, -184);
            }
            else
            {
                Shape(ink, -47, -160, -32, -196, -11, -202, 25, -197, 44, -154, 43, -97, 30, -73, -42, -76, -58, -111);
                Shape("A77852", -42, -157, -28, -192, -10, -197, 21, -193, 39, -152, 38, -101, 28, -81, -38, -82, -52, -112);
                Shape("714333", -44, -138, 38, -151, 37, -101, 25, -84, -36, -85, -50, -110);
                Shape(ink, -36, -76, -20, -99, -13, -80);
                Shape(ink, 0, -75, 12, -90, 18, -74);
                Mark("E2AA6A", 4, -34, -156, -22, -180);
                Mark(ink, 3, -42, -122, -33, -101);
                Mark(ink, 3, -35, -127, -26, -111);
            }

            // The jutting jaw and nose establish the facing direction under the brim.
            Shape(ink, -41, -247, -23, -265, 26, -269, 49, -251, 64, -221, 56, -203, 38, -185, -4, -181, -34, -197, -45, -224);
            Shape(face, -36, -245, -20, -260, 24, -264, 44, -248, 59, -222, 52, -206, 35, -190, -3, -186, -30, -201, -40, -224);
            Shape(shade, -36, -235, -23, -243, -12, -229, 6, -191, -5, -189, -29, -202, -38, -224);
            Shape(ink, -17, -235, 6, -244, 22, -240, 24, -230, 15, -216, -10, -220);
            Shape(light, -11, -232, 15, -236, 17, -229, 11, -222, -7, -225);
            Spot(ink, 3.8f, 10, -230);
            Shape(ink, 29, -241, 47, -245, 53, -236, 47, -225, 30, -227);
            Shape(light, 33, -236, 46, -240, 48, -235, 45, -230, 33, -231);
            Spot(ink, 2.6f, 43, -234);
            Shape(ink, 25, -235, 38, -229, 51, -219, 47, -213, 26, -213, 19, -222);
            Shape(light, 26, -231, 37, -226, 47, -219, 44, -217, 28, -218, 23, -222);
            Shape(ink, 0, -214, 19, -215, 51, -209, 46, -199, 30, -192, 8, -197, -1, -205);
            Shape("F6DE9C", 4, -211, 16, -211, 15, -202, 9, -203);
            Shape("F6DE9C", 20, -210, 31, -208, 28, -202, 20, -202);
            Shape("F6DE9C", 35, -207, 46, -206, 41, -199, 34, -201);
            Mark(ink, 2, -24, -213, -14, -209);
            Mark(ink, 2, -24, -208, -15, -204);

            if (upper)
            {
                Shape(ink, -72, -295, -51, -285, -36, -269, -32, -254, -50, -249, -65, -267);
                Shape("E0CE87", -66, -286, -53, -280, -40, -267, -38, -257, -49, -254, -60, -269);
                Mark("9A7350", 3, -58, -274, -50, -269);
                Shape(ink, 44, -269, 61, -285, 77, -291, 75, -271, 64, -250, 49, -248, 39, -255);
                Shape("E0CE87", 48, -267, 64, -281, 72, -284, 69, -270, 61, -255, 50, -253, 44, -256);
                Shape(ink, -54, -264, -32, -288, -2, -295, 34, -291, 51, -278, 61, -252, 58, -240, 28, -237, -25, -239, -55, -247);
                Shape("776739", -49, -262, -29, -283, -1, -290, 32, -286, 47, -274, 55, -254, 53, -245, 28, -242, -24, -244, -50, -251);
                Shape("B49E51", -42, -268, -27, -280, -1, -285, 23, -281, 29, -268, -13, -260, -40, -257);
                Mark(ink, 4, -51, -253, 57, -249);
                Spot(ink, 15, 30, -264);
                Spot(metal, 11, 30, -264);
                Spot("F2E67C", 7, 31, -265);
                Spot("FFF5BD", 2.5f, 33, -267);
                Mark("DDC77C", 2, -39, -269, -27, -274);
            }
            else
            {
                Shape(ink, -84, -255, -72, -275, -46, -291, -16, -295, 17, -293, 45, -279, 65, -259, 73, -244, 47, -237, -14, -238, -63, -242);
                Shape("8F302E", -78, -255, -67, -272, -44, -286, -15, -290, 16, -288, 42, -275, 61, -256, 66, -247, 46, -242, -13, -243, -62, -247);
                Shape("E35436", -72, -259, -64, -271, -42, -283, -16, -287, 14, -285, 38, -275, 55, -260, 30, -254, -15, -254, -58, -256);
                Shape("FF8751", -54, -275, -39, -282, -16, -286, 7, -284, 16, -279, -46, -268);
                Shape("F7C78A", -56, -267, -48, -273, -38, -271, -39, -263, -48, -261);
                Shape("F7C78A", -17, -279, -7, -280, 5, -275, 4, -269, -8, -267, -19, -272);
                Shape("F1A76E", 25, -271, 36, -269, 45, -262, 35, -258, 25, -261);
                Spot("F1A76E", 3, -25, -262);
                Mark(ink, 3, -56, -253, -45, -246);
                Mark(ink, 3, -38, -252, -29, -245);
                Mark(ink, 3, -21, -251, -15, -244);
                Mark(ink, 3, -4, -250, 0, -244);
                Mark(ink, 3, 14, -249, 15, -244);
                Mark(ink, 3, 33, -250, 30, -244);
            }

            float elbowX = 47f - 17f * backswing + 44f * thrust;
            float elbowY = -158f + (upper ? 27f : 0f) * backswing - (upper ? 55f : 0f) * thrust;
            Mark(ink, 45, 37, -191, elbowX, elbowY);
            Mark(shade, 36, 37, -191, elbowX, elbowY);
            Mark(ink, 39, elbowX, elbowY, handX, handY);
            Mark(skin, 31, elbowX, elbowY, handX, handY);
            Shape(ink, 20, -206, 42, -218, 61, -211, 70, -192, 61, -172, 37, -166, 17, -182);
            Shape(skin, 25, -202, 42, -213, 58, -207, 65, -192, 57, -178, 38, -172, 22, -184);
            Shape(light, 29, -199, 42, -208, 56, -204, 59, -198, 32, -187);
            Mark(shade, 3, 37, -179, 49, -185);

            if (upper)
            {
                // The bucket teeth pitch upward with the uppercut.
                Fist(ink, 13, -24, 21, -41, 28, -37, 29, -18);
                Fist(ink, 26, -20, 38, -33, 41, -28, 38, -9);
                Fist(ink, 31, -3, 41, -8, 40, 6, 30, 12);
                Fist(ink, -38, -13, -29, -29, -5, -36, 20, -32, 38, -19, 41, 3, 29, 24, 10, 34, -17, 31, -36, 15);
                Fist(metal, -33, -12, -25, -25, -5, -31, 18, -27, 33, -16, 36, 2, 25, 20, 9, 29, -15, 26, -31, 12);
                Fist("394D4B", -18, 7, -7, -9, 18, -15, 28, -12, 31, 1, 22, 17, 8, 25, -12, 21);
                Fist(edge, -27, -12, -20, -22, -4, -26, 16, -24, 25, -18, -24, 2);
                Fist(edge, -10, 15, 27, 1, 20, 13, 7, 21, -9, 20);
                Fist(ink, -27, 2, -19, 0, -15, 6, -18, 13, -25, 11);
                Fist(edge, -24, 4, -19, 3, -17, 7, -20, 9, -23, 8);
                Fist("E0CE87", 20, -31, 22, -37, 25, -35, 25, -30);
                Fist("E0CE87", 33, -25, 38, -29, 38, -25, 36, -21);
            }
            else
            {
                Fist(ink, -25, -24, -23, -38, -18, -40, -11, -27);
                Fist(edge, -22, -28, -20, -36, -18, -36, -15, -29);
                Fist(ink, -24, 20, -9, 20, -15, 33, -21, 33);
                Fist(edge, -21, 23, -13, 23, -17, 30, -19, 30);
                Fist(ink, -38, -15, -27, -27, 12, -30, 29, -24, 36, -12, 36, 9, 23, 24, -7, 27, -31, 18, -38, 6);
                Fist(shade, -33, -14, -24, -22, 11, -25, 25, -20, 31, -10, 31, 7, 21, 19, -7, 22, -27, 14, -33, 5);
                Fist(skin, -24, -13, -11, -21, 13, -24, 24, -19, 30, -9, 27, 1, 17, 9, -9, 9, -26, 1);
                Fist(light, 4, -17, 12, -21, 22, -17, 24, -12, 18, -9, 6, -11);
                Fist(ink, -19, -24, -10, -31, 3, -27, 4, 8, -3, 25, -22, 25, -27, 12, -26, -9);
                Fist(metal, -17, -21, -10, -26, -2, -23, -1, 7, -6, 20, -18, 20, -22, 11, -21, -8);
                Fist(edge, -17, -19, -10, -23, -6, -21, -6, -7, -11, 0, -18, -1);
                Fist(ink, -18, 7, -13, 4, -8, 6, -8, 12, -12, 15, -17, 13);
                Fist(edge, -15, 8, -12, 7, -10, 8, -11, 11, -14, 11);
                Fist(ink, 7, -5, 26, -5, 24, -2, 9, -1);
                Fist(ink, 9, 3, 23, 2, 21, 5, 11, 6);
            }
        }
    }
}
