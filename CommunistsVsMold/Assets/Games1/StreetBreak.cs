using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const float SceneryShatterTime = .48f;
        internal const float StreetWaveRadius = 165f;
        const float StreetBreakReach = 52f;

        internal sealed class BreakableScenery
        {
            internal readonly float World;
            internal readonly bool Hydrant;
            internal bool Broken;
            internal float BreakLeft;

            internal BreakableScenery(float world, bool hydrant)
            {
                World = world;
                Hydrant = hydrant;
            }
        }

        readonly List<BreakableScenery> streetScenery = new List<BreakableScenery>(3);
        internal IReadOnlyList<BreakableScenery> StreetScenery => streetScenery;
        internal int BrokenScenery { get; private set; }
        internal float FirstSceneryX
        {
            get
            {
                if (OnRoad)
                    foreach (var item in streetScenery)
                        if (!item.Broken) return item.World;
                return 0f;
            }
        }

        void ResetBreakables()
        {
            streetScenery.Clear();
            BrokenScenery = 0;
            if (!OnRoad || Training || RushTotal <= 0f) return;

            if (Id == "04.01" && origin < 1440f && 1440f < goal)
            {
                streetScenery.Add(new BreakableScenery(1440f, true));
                return;
            }

            float length = goal - origin;
            int count = length >= 3900f ? 3 : length >= 1950f ? 2 : 1;
            float span = length / count;
            for (int i = 0; i < count; i++)
            {
                float center = origin + (i + .5f) * span;
                bool hydrant = (Chapter + i) % 2 == 0;
                for (float offset = 0f; offset <= span * .5f - 85f; offset += 24f)
                    if (TryPlaceBreakable(center + offset, hydrant) ||
                        (offset > 0f && TryPlaceBreakable(center - offset, hydrant)))
                        break;
            }
        }

        bool TryPlaceBreakable(float x, bool hydrant)
        {
            foreach (var crate in RoadCrates)
                if (Math.Abs(crate.World - x) < CrateHalfWidth + 82f) return false;
            foreach (int point in Water)
                if (point != 0 && Math.Abs(point - x) < 105f) return false;
            streetScenery.Add(new BreakableScenery(x, hydrant));
            return true;
        }

        void StepBreakables(float next, float dt)
        {
            bool canBreak = Dashing && Height < 76f;
            float left = Math.Min(WorldX, next) - StreetBreakReach;
            float right = Math.Max(WorldX, next) + StreetBreakReach;
            foreach (var item in streetScenery)
            {
                if (item.Broken)
                {
                    item.BreakLeft = Math.Max(0f, item.BreakLeft - dt);
                    continue;
                }
                if (!canBreak || item.World < left || item.World > right) continue;

                item.Broken = true;
                item.BreakLeft = SceneryShatterTime;
                BrokenScenery++;
                foreach (var e in Enemies)
                {
                    if (e.Health <= 0 || e.Kind != LastKind.Plain || e.Dormant || e.NoReward ||
                        e.PackLeader || e.TacticRole>TacticRank.Regular || e.Crew || (Id == "05.02" && e == Enemies[0]) || Hidden(e)) continue;
                    if (Math.Abs(e.World - item.World) <= StreetWaveRadius &&
                        Math.Abs(e.Foot - CrateFloor) <= 85f)
                        e.Stagger = Math.Max(e.Stagger, .6f);
                }
            }
        }
    }

    public sealed partial class SliceStage
    {
        const string HydrantRed = "F4673E", SignTeal = "53D9BA";

        void DrawBreakables(SliceGame g)
        {
            foreach (var item in g.StreetScenery)
            {
                float x = item.World - g.CameraX;
                if (x < -180f || x > 1460f) continue;
                const float y = SliceGame.CrateFloor;
                if (item.Broken)
                {
                    if (item.BreakLeft > 0f) DrawStreetBreak(x, y, item);
                    continue;
                }

                ContactShadow(x, 65f);
                if (item.Hydrant)
                {
                    Box(x - 20, y - 59, 40, 58, Black);
                    Box(x - 15, y - 57, 28, 48, HydrantRed);
                    Box(x - 37, y - 49, 74, 25, Black);
                    Box(x - 33, y - 45, 22, 16, HydrantRed);
                    Box(x + 10, y - 45, 22, 16, HydrantRed);
                    Cutout(x - 28, y - 79, 56, 24, Black, 16, 0, 40, 0, 56, 24, 0, 24);
                    Stroke(x - 17, y - 65, x + 17, y - 65, 6, HydrantRed);
                    Box(x - 27, y - 10, 54, 10, Black);
                    for (int i = 0; i < 4; i++) Stroke(x - 8 + i * 6, y - 12, x - 2 + i * 6, y - 23, 2, Black);
                }
                else
                {
                    Box(x - 6, y - 48, 12, 48, Black);
                    Box(x - 2, y - 45, 3, 35, Cream);
                    Box(x - 43, y - 80, 57, 38, Black);
                    Cutout(x + 13, y - 89, 33, 56, Black, 0, 0, 33, 28, 0, 56);
                    Box(x - 38, y - 75, 58, 28, SignTeal);
                    Cutout(x + 18, y - 79, 21, 36, SignTeal, 0, 0, 21, 18, 0, 36);
                    Stroke(x - 29, y - 69, x + 12, y - 69, 3, Cream);
                    for (int i = 0; i < 4; i++) Stroke(x - 28 + i * 6, y - 46, x - 23 + i * 6, y - 54, 2, Black);
                }
            }
        }

        void DrawStreetBreak(float x, float floor, SliceGame.BreakableScenery item)
        {
            float elapsed = SliceGame.SceneryShatterTime - item.BreakLeft;
            float t = elapsed / SliceGame.SceneryShatterTime;
            float radius = 23f + (SliceGame.StreetWaveRadius - 23f) * t;
            string alpha = ((int)(240f * (1f - t))).ToString("X2");
            for (int i = 0; i < 12; i++)
            {
                float a = i * (float)Math.PI / 6f, b = a + .43f;
                Stroke(x + radius * (float)Math.Cos(a), floor - 16f + .09f * radius * (float)Math.Sin(a),
                    x + radius * (float)Math.Cos(b), floor - 16f + .09f * radius * (float)Math.Sin(b), 3f, "FFF1AD" + alpha);
            }

            uint grain = (uint)item.World;
            string ink = item.Hydrant ? HydrantRed : SignTeal;
            for (int i = 0; i < 8; i++)
            {
                float vx = (PrintRandom(ref grain) - .5f) * 396f;
                float vy = -75f - 180f * PrintRandom(ref grain);
                float size = (6f + 8f * PrintRandom(ref grain)) * (1f - t);
                float py = PrintFall(floor - 35 - i * 4, vy, floor - size, elapsed);
                float px = x + vx * (elapsed + .09f);
                Cutout(px, py, size, size, (i % 3 == 0 ? "FFF1AD" : ink) + alpha,
                    0f, size * .72f, size * .43f, 0f, size, size * .28f, size * .7f, size);
            }
        }
    }
}
