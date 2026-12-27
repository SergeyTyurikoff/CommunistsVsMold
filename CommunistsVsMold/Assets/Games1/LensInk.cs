using System;

namespace Kommunisty.Games1
{
    internal sealed class LensInk
    {
        internal const float ScreenWidth = 1280f;
        internal const float ScreenHeight = 720f;
        internal const float HudHeight = 105f;
        internal const float CenterX = ScreenWidth * 0.5f;
        internal const float ReticleHalfWidth = 88f;
        internal const float Lifetime = 1.4f;

        private const int Capacity = 18;
        private const int OutlinePointCount = 16;

        internal struct Drop
        {
            internal float StartX;
            internal float StartY;
            internal float EndX;
            internal float EndY;
            internal float Radius;
            internal float FlightTime;
            internal float Run;
            internal float Age;
        }

        private readonly Drop[] drops = new Drop[Capacity];
        private readonly float[][] outlines = new float[Capacity][];
        private int count;

        internal LensInk()
        {
            for (int i = 0; i < outlines.Length; i++)
                outlines[i] = new float[OutlinePointCount * 2];
        }

        internal int Count => count;

        internal void Burst(float x, float y, int direction, int seed, bool heavy)
        {
            if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y))
                return;

            x = Math.Max(0f, Math.Min(ScreenWidth, x));
            y = Math.Max(0f, Math.Min(ScreenHeight, y));

            uint random = unchecked((uint)seed) ^ 0x9E3779B9u;
            if (random == 0u)
                random = 1u;

            int amount = (heavy ? 8 : 3) + (int)(Next(ref random) % 3u);
            int discard = count + amount - Capacity;
            if (discard > 0)
            {
                Array.Copy(drops, discard, drops, 0, count - discard);
                count -= discard;
            }

            int heading = Math.Sign(direction);
            int side = x < CenterX ? -1 : 1;
            if (heading != 0 && Math.Abs(x - CenterX) < ReticleHalfWidth)
                side = heading;

            float travelSign = heading == 0 || heading == side ? 1f : -1f;
            float minDistance = heavy ? 185f : 140f;
            const float maxDistance = 588f;
            const float minLandingY = 160f;
            const float maxLandingY = 497f;
            float startDistance = Math.Max(minDistance, Math.Min(maxDistance, (x - CenterX) * side));
            float landingBaseY = Math.Max(minLandingY, Math.Min(maxLandingY, y));

            for (int i = 0; i < amount; i++)
            {
                // Small flecks reach the opposite flank while the heavier drops stay on the impact side.
                bool farSide = heavy && i % 4 == 3;
                float distance = startDistance + travelSign * Range(ref random, 14f, heavy ? 312f : 208f);
                float landingY = landingBaseY + Range(ref random, heavy ? -260f : -204f, 96f);

                drops[count++] = new Drop
                {
                    StartX = x,
                    StartY = y,
                    EndX = CenterX + (farSide ? -side : side) * Reflect(distance, minDistance, maxDistance),
                    EndY = Reflect(landingY, minLandingY, maxLandingY),
                    Radius = farSide ? Range(ref random, 3f, 5.5f)
                        : i % 3 == 0 ? Range(ref random, 3f, 7f)
                        : heavy ? Range(ref random, 9f, 21f) : Range(ref random, 6f, 14f),
                    FlightTime = Range(ref random, 0.15f, 0.26f),
                    Run = Range(ref random, 7f, farSide ? 20f : 45f)
                };
            }
        }

        internal void Tick(float dt)
        {
            if (!(dt > 0f))
                return;

            int live = 0;
            for (int i = 0; i < count; i++)
            {
                Drop drop = drops[i];
                drop.Age += dt;
                if (drop.Age < Lifetime)
                    drops[live++] = drop;
            }

            count = live;
        }

        internal void Clear() => count = 0;

        internal Drop GetDrop(int index) => drops[index];
        internal float[] GetOutline(int index) => outlines[index];

        private static float Reflect(float value, float min, float max)
        {
            if (value < min)
                return min + (min - value);
            if (value > max)
                return max - (value - max);
            return value;
        }

        private static uint Next(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return state;
        }

        private static float Range(ref uint state, float min, float max)
        {
            float fraction = (Next(ref state) >> 8) * (1f / 16777216f);
            return min + (max - min) * fraction;
        }
    }

    public sealed partial class SliceStage
    {
        private static readonly string[] LensCherryInk =
        {
            "510D2500", "510D2520", "510D2540", "510D2560", "510D2580", "510D25A0", "510D25C0"
        };

        private static readonly string[] LensRedInk =
        {
            "B51A3000", "B51A3018", "B51A3030", "B51A3048", "B51A3060", "B51A3078", "B51A3090"
        };

        private static readonly string[] LensRayInk =
        {
            "8C122600", "8C122620", "8C122640", "8C122660", "8C122680", "8C1226A0", "8C1226C0"
        };

        private static readonly string[] LensGlintInk =
        {
            "F6918200", "F691821A", "F6918234", "F691824E", "F6918268", "F6918282", "F691829C"
        };

        private void LensBlood(LensInk lens)
        {
            for (int i = 0; i < lens.Count; i++)
            {
                LensInk.Drop drop = lens.GetDrop(i);
                float flight = Math.Min(1f, drop.Age / drop.FlightTime);
                float remaining = 1f - flight;
                float arrival = 1f - remaining * remaining;
                float settled = Math.Max(0f, (drop.Age - drop.FlightTime) / (LensInk.Lifetime - drop.FlightTime));
                float fade = Math.Min(1f, (LensInk.Lifetime - drop.Age) / 0.42f);
                int shade = (int)(Math.Min(arrival * 3f, fade) * (LensCherryInk.Length - 1) + 0.5f);
                if (shade == 0)
                    continue;

                float x = drop.StartX + (drop.EndX - drop.StartX) * arrival;
                float run = drop.Run * settled * settled;
                float y = drop.StartY + (drop.EndY - drop.StartY) * arrival + run;
                float radius = drop.Radius * (0.18f + 0.82f * arrival);
                float tail = radius * (2.9f * remaining + .28f);
                float drip = run * 0.95f;
                float hand = drop.EndX >= drop.StartX ? 1f : -1f;
                float center = radius + (hand > 0f ? tail : 0f);
                float left = x - center;
                float width = radius * 2f + tail;
                float top = y - radius;
                float height = radius * 2f + drip;
                float right = left + width;

                // Cull the entire footprint, including the tail and drip, at the protected bands.
                if (left < 1f || right > LensInk.ScreenWidth - 1f || top < LensInk.HudHeight + 1f ||
                    top + height > LensInk.ScreenHeight - LensInk.HudHeight - 1f ||
                    (left < LensInk.CenterX + LensInk.ReticleHalfWidth + 1f &&
                     right > LensInk.CenterX - LensInk.ReticleHalfWidth - 1f))
                    continue;

                if (radius < 6f)
                {
                    Stroke(x, y - radius * .42f, x + hand * radius * .4f, y + drip, radius * .95f, LensRedInk[shade]);
                    continue;
                }

                float[] outline = lens.GetOutline(i);
                float signedRadius = radius * hand;
                SetLensPoint(outline, 0, hand > 0f ? 0f : width, radius * 0.73f);
                SetLensPoint(outline, 1, center - signedRadius * 0.49f, radius * 0.58f);
                SetLensPoint(outline, 2, center - signedRadius * 0.84f, radius * 0.07f);
                SetLensPoint(outline, 3, center - signedRadius * 0.14f, radius * 0.28f);
                SetLensPoint(outline, 4, center + signedRadius * 0.29f, 0f);
                SetLensPoint(outline, 5, center + signedRadius * 0.52f, radius * 0.38f);
                SetLensPoint(outline, 6, center + signedRadius * 0.98f, radius * 0.66f);
                SetLensPoint(outline, 7, center + signedRadius * 0.73f, radius * 1.12f);
                SetLensPoint(outline, 8, hand > 0f ? width : 0f, radius * 1.38f);
                SetLensPoint(outline, 9, center + signedRadius * 0.41f, radius * 1.66f);
                SetLensPoint(outline, 10, center + signedRadius * 0.17f, height);
                SetLensPoint(outline, 11, center - signedRadius * 0.07f, radius * 1.78f + drip * 0.48f);
                SetLensPoint(outline, 12, center - signedRadius * 0.48f, radius * 2f);
                SetLensPoint(outline, 13, center - signedRadius * 0.58f, radius * 1.54f);
                SetLensPoint(outline, 14, center - signedRadius * 0.96f, radius * 1.23f);
                SetLensPoint(outline, 15, center - signedRadius * 0.72f, radius * 0.98f);

                string silhouetteInk = flight < 0.65f ? LensRayInk[shade] : LensCherryInk[shade];
                Cutout(left, top, width, height, silhouetteInk, outline);
                Blot(x + signedRadius * 0.12f, y - radius * 0.06f, radius * 0.73f, LensRedInk[shade]);
                Stroke(x - radius * 0.26f, y - radius * 0.24f, x + radius * 0.08f, y - radius * 0.38f,
                    radius * 0.12f, LensGlintInk[shade]);
            }
        }

        private static void SetLensPoint(float[] outline, int index, float x, float y)
        {
            outline[index * 2] = x;
            outline[index * 2 + 1] = y;
        }
    }
}
