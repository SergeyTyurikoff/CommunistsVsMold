using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const float CrateFloor = 612f, CrateHeight = 80f, CrateHalfWidth = 43f;
        internal const float CrateBreakDuration = .64f;

        internal sealed class CoinCrate
        {
            internal readonly int World;
            internal bool Broken;
            internal float BreakLeft;
            internal int Direction;

            internal CoinCrate(int world) => World = world;
        }

        internal CoinCrate[] RoadCrates { get; private set; } = Array.Empty<CoinCrate>();
        internal int BrokenCrates { get; private set; }
        internal float FirstCrateX
        {
            get
            {
                if (OnRoad)
                    foreach (var crate in RoadCrates)
                        if (!crate.Broken) return crate.World;
                return 0f;
            }
        }

        void ResetCrates()
        {
            BrokenCrates = 0;
            RoadCrates = Array.Empty<CoinCrate>();
            if (!OnRoad) return;

            int[] positions = Id switch
            {
                "01.06" => new[] { 3980, 4780 },
                "01.08" => new[] { 6420, 6790 },
                "02.02" => new[] { 1980, 2350 },
                "02.03" => new[] { 5270, 6940, 7990 },
                "02.08" => new[] { 10730, 11690 },
                "03.01" => new[] { 980, 2470 },
                "03.03" => new[] { 3850, 5250 },
                "03.04" => new[] { 7070, 8010 },
                "03.07" => new[] { 8450, 9380 },
                "03.13" => new[] { 13595, 14210 },
                "04.01" => new[] { 1230, 3110 },
                "04.02" => new[] { 4330, 5760, 7180 },
                "04.03" => new[] { 8480, 10175 },
                _ => Array.Empty<int>()
            };
            if (positions.Length == 0) return;

            RoadCrates = new CoinCrate[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                RoadCrates[i] = new CoinCrate(positions[i]);
        }

        void CrateStep(float dt)
        {
            foreach (var crate in RoadCrates)
            {
                if (crate.Broken)
                    crate.BreakLeft = Math.Max(0f, crate.BreakLeft - dt);
                else if (Dashing && Height < CrateHeight - 12f && Math.Abs(crate.World - WorldX) <= CrateHalfWidth + 18f)
                    BreakCrate(crate);
            }
        }

        void CrackCrate()
        {
            if (HitTarget || (aimed ? aimY <= LaunchY : Height > 0f)) return;

            CoinCrate closest = null;
            float distance = float.PositiveInfinity;
            float top = CrateFloor - CrateHeight;
            foreach (var crate in RoadCrates)
            {
                if (crate.Broken) continue;
                float x = crate.World - CameraX;
                float dx = Math.Abs(x - X);
                if (x + CrateHalfWidth <= 0f || x - CrateHalfWidth >= 1280f || dx >= distance) continue;
                // InLine provides the directional assist for F and tests the actual ray for mouse fire.
                if (!InLine(x, CrateHalfWidth, top, bottom: CrateFloor)) continue;
                closest = crate;
                distance = dx;
            }
            if (closest != null) BreakCrate(closest);
        }

        private void BreakCrate(CoinCrate crate)
        {
            if (crate.Broken) return;
            crate.Broken = true;
            ImpactPrint(crate.World,Facing);
            crate.BreakLeft = CrateBreakDuration;
            crate.Direction = Facing;
            BrokenCrates++;
            Reward(Chapter<=3?3:2);
        }
    }

    public sealed partial class SliceStage
    {
        private const int CrateArtLeft = 590, CrateArtTop = 147, CrateArtRight = 945, CrateArtBottom = 477;

        void Crates(SliceGame g)
        {
            foreach (var crate in g.RoadCrates)
            {
                float x = crate.World - g.CameraX;
                if (x < -160f || x > 1440f) continue;
                if (!crate.Broken)
                {
                    ContactShadow(x, 77f);
                    Art("landmarks", x, SliceGame.CrateFloor, SliceGame.CrateHeight,
                        CrateArtLeft, CrateArtTop, CrateArtRight, CrateArtBottom);
                }
                else if (crate.BreakLeft > 0f)
                    CrateChips(x, crate);
            }
        }

        private void CrateChips(float x, SliceGame.CoinCrate crate)
        {
            float elapsed = SliceGame.CrateBreakDuration - crate.BreakLeft;
            float fade = Unit(crate.BreakLeft / .24f);
            float floor = SliceGame.CrateFloor;
            float scale = SliceGame.CrateHeight / (CrateArtBottom - CrateArtTop);
            uint grain = (uint)crate.World;
            const int columns = 3, rows = 2;
            for (int i = 0; i < columns * rows; i++)
            {
                int column = i % columns, row = i / columns;
                int l = CrateArtLeft + (CrateArtRight - CrateArtLeft) * column / columns;
                int r = CrateArtLeft + (CrateArtRight - CrateArtLeft) * (column + 1) / columns;
                int t = CrateArtTop + (CrateArtBottom - CrateArtTop) * row / rows;
                int b = CrateArtTop + (CrateArtBottom - CrateArtTop) * (row + 1) / rows;
                var chip = new StageMark
                {
                    art = "landmarks", l = l, t = t, r = r, b = b,
                    w = (r - l) * scale * fade, h = (b - t) * scale * fade
                };
                float startY = floor - (CrateArtBottom - (t + b) * .5f) * scale;
                float vx = crate.Direction * 70f + (column - 1) * 90f + (PrintRandom(ref grain) - .5f) * 70f;
                float vy = -75f - 85f * PrintRandom(ref grain);
                float y = PrintFall(startY, vy, floor - chip.h * .5f, elapsed);
                PrintMark(chip, x + (column - 1) * 29f + vx * elapsed, y, vx * 3f * elapsed, floor);
            }

            for (int i = 0; i < 4; i++)
            {
                float px = x + (i - 1.5f) * (10f + 50f * elapsed);
                float py = PrintFall(floor - 47f, -117f - i * 19f, floor - 8f, elapsed);
                Box(px - 3f * fade, py - 5f * fade, 6f * fade, 10f * fade, i % 2 == 0 ? Sun : Gold);
            }
            Box(x + 16f, 536f - 25f * Unit(elapsed / .35f), 44f, 23f, null, "+4", 17, Sun);
        }

        void MoldFlecks(SliceGame g, SliceGame.Foe e, float x)
        {
            bool falling = e.Health == 0;
            float duration = falling ? .82f : e.Style == SliceGame.Foe.Brute ? .04f : .15f;
            float left = falling ? e.Fall : e.Stagger;
            if (left <= 0f) return;

            float progress = Unit(1f - left / duration);
            float fade = Unit((1f - progress) / .56f);
            float elapsed = progress * (falling ? .72f : .20f);
            float startY = e.Foot - (e.Foot - e.Top) * .45f;
            float direction = falling ? e.Knock : e.World < g.WorldX ? -1f : 1f;
            var (spore, paint, crumb) = e.Style switch
            {
                SliceGame.Foe.Spitter => ("E6F69C", "70AA3E", "B8C85E"),
                SliceGame.Foe.Courier => ("CDE9A4", "579C8E", "D2BC77"),
                SliceGame.Foe.Brute => ("E4E5A0", "928342", "BA965B"),
                _ => ("E7EDAF", "82994B", "C5AA6A")
            };
            uint grain = falling ? (uint)e.World : (uint)(397 * e.Style + 127 * e.Health + 1);
            // Keep a few spores in the death burst when the blood fountain already fills the space.
            int flecks = falling && !g.ShowsHitBlood(e) ? 15 : 6;
            string alpha = ((int)(225f * fade)).ToString("X2");
            for (int i = 0; i < flecks; i++)
            {
                int kind = i % 3;
                float scatter = PrintRandom(ref grain) - .5f;
                float vx = direction * (falling ? 72f : 104f) + scatter * 248f;
                float vy = -55f - 100f * PrintRandom(ref grain);
                float size = (3f + 5f * PrintRandom(ref grain)) * fade;
                float px = x + scatter * e.Width + vx * elapsed;
                float py = kind == 0 ? startY - 38f * progress + scatter * 55f
                    : PrintFall(startY + scatter * 34f, vy, e.Foot - 9f, elapsed);
                if (py < Math.Max(155f, e.Top + 12f) || NearMoldBar(g, px, py, size + 3f)) continue;

                if (kind == 0)
                    Box(px - size * .5f, py - size * .5f, size, size, spore + alpha);
                else if (kind == 1)
                    Stroke(px, py, px + Math.Sign(vx) * size, py - size * .42f, size * .35f, paint + alpha);
                else
                    Cutout(px, py, size, size, crumb + alpha, 0f, size * .42f, size * .52f, 0f, size, size * .27f,
                        size * .73f, size);
            }
        }

        private static bool NearMoldBar(SliceGame g, float x, float y, float radius)
        {
            foreach (var foe in g.Enemies)
            {
                if (foe.Health <= 0 || !g.Visible(foe)) continue;
                float bar = foe.Top - 30f;
                float top = foe.Style >= SliceGame.Foe.Courier ? bar - 26f : bar;
                if (y + radius >= top && y - radius <= bar + 14f &&
                    Math.Abs(x - (foe.World - g.CameraX)) <= 73f + radius) return true;
            }
            return false;
        }
    }
}
