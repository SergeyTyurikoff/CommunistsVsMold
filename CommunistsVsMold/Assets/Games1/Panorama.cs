using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private const float RoadFloor = 612f;
        private const int LandmarkSpacing = 1260;
        private const int LandmarkPhase = 420;

        private void Panorama(SliceGame g)
        {
            float offset = g.CameraX * Scroll + g.TrainOffset;
            float overlap = g.Chapter == 1 ? 96f : 160f;
            float halfOverlap = overlap / 2f;
            int first = Math.Max(0, (int)Math.Floor((offset - halfOverlap) / Tile));
            string[] row = scenery[g.Chapter - 1];
            for (int i = first; ; i++)
            {
                float left = i * Tile - offset - halfOverlap;
                if (left >= Tile) break;

                // Every vista has the same scale. Only the incoming edge fades.
                Art(row[Math.Min(i, row.Length - 1)], left + (Tile + overlap) / 2f,
                    720, 720, flip: (i & 1) != 0, width: Tile + overlap);
                marks[marks.Count - 1].blendLeft = i == 0 ? 0f : overlap;
            }

            if (!g.OnRoad && (g.WorldX <= 225 || g.Chapter == 4)) return;

            // These props use world coordinates, independently of the vistas.
            int start = Math.Max(1, (int)Math.Ceiling((g.CameraX - LandmarkPhase - 200) / LandmarkSpacing));
            for (int i = start; ; i++)
            {
                float x = i * LandmarkSpacing + LandmarkPhase - g.CameraX;
                if (x >= Tile + 200) break;

                if (g.Chapter == 1 && i % 3 != 0)
                    RoadLandmark(x, 355, 156, 3, 378, 502, 7, 41);
                else if (i % 3 == 0)
                    RoadLandmark(x, 292, 1110, 512, 1506, 1016, 8, 39);
                else
                    RoadLandmark(x, 310, 1078, 3, 1468, 502, 11, 27);
            }

            var canopy = g.ActiveCanopy;
            if (canopy != null && canopy.Right - g.CameraX > -8 && canopy.Left - g.CameraX < Tile + 8)
                DrawCanopy(g, canopy);
        }

        private void RoadLandmark(float x, float height, int left, int top, int right, int bottom,
            int transparentBottom, float shadowWidth)
        {
            ContactShadow(x, shadowWidth);
            float foot = RoadFloor + height * transparentBottom / (bottom - top);
            Art("landmarks", x, foot, height, left, top, right, bottom);
        }

        private void ContactShadow(float x, float width)
        {
            Box(x - width / 2, RoadFloor - 2, width, 5, "211D192D");
            Box(x - width * .35f, RoadFloor - 1, width * .7f, 3, "211D1959");
        }

        private void DrawCanopy(SliceGame g, SliceGame.Canopy canopy)
        {
            var (frame, face, hatch, rim) = g.Chapter switch
            {
                1 => ("392A25", "71584C", "84695B", "BEA282"),
                2 => ("3D2821", "864939", "9B5B49", "D6AB78"),
                3 => ("30342A", "62664F", "73775F", "BDB48B"),
                _ => ("243638", "466362", "567370", "ADBAA0")
            };
            float x = canopy.Left - g.CameraX;
            float y = RoadFloor - canopy.Height;
            float width = canopy.Right - canopy.Left;
            float center = canopy.Center - g.CameraX;

            for (int i = 0; i < 2; i++)
            {
                int direction = i == 0 ? 1 : -1;
                float post = i == 0 ? x + 23 : x + width - 23;
                ContactShadow(post, 23);
                Box(post - 4, y + 14, 8, RoadFloor - y - 14, frame);
                Box(post - 3, y + 18, 2, RoadFloor - y - 22, hatch);
                Stroke(post, y + 43, post + direction * 38, y + 15, 5, frame);
                Stroke(post + direction * 8, y + 40, post + direction * 38, y + 18, 2, hatch);
                Box(post - 6, RoadFloor - 5, 12, 5, frame);
            }

            Box(x + 5, y + 4, width - 10, 16, frame);
            Box(x + 8, y + 5, width - 16, 11, face);
            for (float rib = x + 16; rib + 7 < x + width - 8; rib += 22)
                Stroke(rib, y + 14, rib + 7, y + 7, 1, hatch);
            Box(x, y, width, 5, frame);
            Box(x + 2, y, width - 4, 2, rim);

            if (!g.CanopyCoinTaken)
            {
                Box(center - 5, y - 37, 10, 21, "56381F");
                Box(center - 8, y - 34, 16, 15, "56381F");
                Box(center - 5, y - 35, 10, 17, Gold);
                Box(center - 6, y - 32, 12, 11, Gold);
                Box(center - 3, y - 32, 2, 8, Cream);
            }
            else if (g.CanopyFeedback > 0)
            {
                float rise = 24 * (1 - g.CanopyFeedback / SliceGame.CanopyFeedbackDuration);
                Box(center - 27, y - 51 - rise, 54, 25, Black, "+3", 17, Gold);
            }
        }
    }

    public sealed partial class SliceGame
    {
        internal sealed class Canopy
        {
            internal readonly float Center, Left, Right, Height;

            internal Canopy(float center, float width, float height)
            {
                Center = center;
                Left = center - width / 2f;
                Right = center + width / 2f;
                Height = height;
            }

            internal bool Contains(float x) => x >= Left && x <= Right;
        }

        private const float RoadGravity = 1800f;
        internal const float CanopyFeedbackDuration = .55f;
        private Canopy roadCanopy;
        internal Canopy ActiveCanopy => OnRoad ? roadCanopy : null;
        internal bool CanopyCoinTaken { get; private set; }
        internal float CanopyFeedback { get; private set; }

        public bool Grounded => velocity == 0 && (Height == 0 ||
            (ActiveCanopy != null && Height == ActiveCanopy.Height && ActiveCanopy.Contains(WorldX)));

        private void ResetPlatforms()
        {
            roadCanopy = Id switch
            {
                "01.08" => new Canopy(7080, 320, 104),
                "02.02" => new Canopy(2660, 300, 96),
                "02.03" => new Canopy(8800, 280, 110),
                "03.03" => new Canopy(4650, 312, 108),
                "04.02" => new Canopy(6000, 340, 116),
                _ => null
            };
            CanopyCoinTaken = false;
            CanopyFeedback = 0;
        }

        private void PlatformStep(float next, float dt)
        {
            float endHeight = Height + velocity * dt - (RoadGravity / 2f) * dt * dt;
            float endVelocity = velocity - RoadGravity * dt;
            Canopy canopy = ActiveCanopy;
            if (canopy != null && Height >= canopy.Height && endHeight <= canopy.Height && endVelocity <= 0)
            {
                // Find the descending crossing, including a player already on the roof.
                float above = Height - canopy.Height;
                float speed = (float)Math.Sqrt(velocity * velocity + 2f * RoadGravity * above);
                float contactTime = velocity >= 0 ? (velocity + speed) / RoadGravity : 2f * above / (speed - velocity);
                float fraction = Math.Min(1f, contactTime / dt);
                float contactX = WorldX + (next - WorldX) * fraction;
                if (canopy.Contains(contactX))
                {
                    float fallTime = 0f;
                    if (!canopy.Contains(next))
                    {
                        // Gravity resumes at the edge, with the rest of this step.
                        float edge = next > canopy.Right ? canopy.Right : canopy.Left;
                        fallTime = dt * (next - edge) / (next - WorldX);
                    }
                    endVelocity = -RoadGravity * fallTime;
                    endHeight = canopy.Height + endVelocity * fallTime / 2f;
                }
            }

            Height = Math.Max(0f, endHeight);
            velocity = Height > 0 ? endVelocity : 0f;

            CanopyFeedback = Math.Max(0f, CanopyFeedback - dt);
            if (canopy != null && !CanopyCoinTaken && Math.Abs(next - canopy.Center) <= 27 &&
                Height >= canopy.Height && Height <= canopy.Height + 36)
            {
                CanopyCoinTaken = true;
                CanopyFeedback = CanopyFeedbackDuration;
                Reward(3);
            }
        }
    }
}
