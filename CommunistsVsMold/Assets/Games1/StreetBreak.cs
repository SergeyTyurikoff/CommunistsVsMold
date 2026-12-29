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

                BreakStreetItem(item,Facing,true);
            }
        }

        void BreakStreetItem(BreakableScenery item,int dir,bool stun){
            if(item.Broken)return;
            item.Broken = true;
            item.BreakLeft = SceneryShatterTime;
            BrokenScenery++;
            ImpactPrint(item.World,dir,item.Hydrant);
            if(!stun)return;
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

    public sealed partial class SliceStage
    {
        const string HydrantRed = "F4673E", SignTeal = "53D9BA";

        void DrawBreakables(SliceGame g)
        {
            if (g is { Id: "02.08", HasStationPit: true, StationPitOpen: false } &&
                g.Giant is { Hp: > 0 } titan)
            {
                float x=(g.PitLeft+g.PitRight)*.5f-g.CameraX;
                if (x>=0f && x<=1280f)
                {
                    bool strike=g.TitanAimsAtGrate && titan.Wind>0f;
                    Box(Math.Max(0,Math.Min(1008,x-136)),356,272,27,Black,
                        strike?"УЙДИТЕ ИЗ-ПОД УДАРА":"ЗАМАНИТЕ ГРОМИЛУ",15,strike?Cream:Gold);
                    if(strike)Box(g.PitLeft-g.CameraX,593,g.PitRight-g.PitLeft,4,Red);
                }
            }
            foreach (var item in g.StreetScenery)
            {
                float x = item.World - g.CameraX;
                if (x < -180f || x > 1460f) continue;
                const float y = SliceGame.CrateFloor;
                if (item.Broken)
                {
                    if (!holding && item.BreakLeft > 0f) DrawStreetBreak(x, y, item);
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
            if (!holding && g.HasStationPit && g.StationPitOpen &&
                g.WithinStationPit(g.WorldX) && g.Height < 0f)
            {
                DrawPitLip(g.PitLeft - g.CameraX, -1);
                DrawPitLip(g.PitRight - g.CameraX, 1);
            }
        }

        void DrawPitLip(float edge, int side)
        {
            if (edge < -40f || edge > 1320f) return;
            // Follow the jump arc up and away from the broken face.
            float start = edge - side * 16f, tip = edge + side * 13f;
            Stroke(start, 634f, tip, 600f, 7f, Black);
            Stroke(tip, 600f, tip - side * 13f, 603f, 7f, Black);
            Stroke(tip, 600f, tip - side * 1f, 613f, 7f, Black);
            Stroke(start, 634f, tip, 600f, 3f, Gold);
            Stroke(tip, 600f, tip - side * 13f, 603f, 3f, Gold);
            Stroke(tip, 600f, tip - side * 1f, 613f, 3f, Gold);
        }

        void Rupture(float x, float floor, float elapsed, int seed, bool wet)
        {
            const float duration = .85f;
            const float flashTime = .16f;
            const string outline = "161319";
            if (elapsed < 0f || elapsed >= duration) return;

            float y = floor - 52f;
            uint grain = unchecked((uint)seed) ^ 0x9E3779B9u;
            if (grain == 0u) grain = 1u;

            for (int i = 0; i < 3; i++)
            {
                float drift = (i - 1f) * 68f + (PrintRandom(ref grain) - .5f) * 18f;
                float lift = 72f + 28f * PrintRandom(ref grain);
                float size = PrintRandom(ref grain);
                float delay = .04f + .035f * i;
                float age = elapsed - delay;
                if (age <= 0f) continue;

                float fade = 1f - age / (duration - delay);
                float opacity = Unit(age / .075f) * fade * fade;
                float px = x + drift * (.08f + age * (1f - .29f * age));
                float py = y - age * (lift - 40f * age);
                float width = 17f + 6f * size + 15f * age;
                float height = 12f + 5f * size + 13f * age;
                float left = px - width * .5f;
                float top = py - height * .5f;
                Cutout(left, top, width, height, RuptureInk(outline, .58f * opacity),
                    0f, .54f * height, .55f * width, .16f * height, width, .46f * height, .66f * width, height);
                Cutout(left, top, width, height, RuptureInk(wet ? "75A6A0" : "A58A78", .62f * opacity),
                    .10f * width, .42f * height, .45f * width, 0f, .85f * width, .25f * height, .68f * width, .75f * height);
                Stroke(px - width * .19f, py + height * .19f, px + width * .04f, py + height * .06f,
                    1.3f, RuptureInk(outline, .6f * opacity));
            }

            for (int i = 0; i < 7; i++)
            {
                float angle = .19f + .43f * i + (PrintRandom(ref grain) - .5f) * .17f;
                float speed = 309f + 193f * PrintRandom(ref grain);
                float weight = PrintRandom(ref grain);
                bool water = wet && i % 4 != 0;
                float lifetime = (water ? .64f : .48f) + .06f * weight;
                float vx = speed * (float)Math.Cos(angle);
                float vy = -speed * (float)Math.Sin(angle);
                float halfGravity = water ? 310f : 255f;
                float head = elapsed + .018f;
                float tail = Math.Max(0f, head - .027f - .019f * weight);
                float py = y + head * (vy + halfGravity * head);
                float fade = Unit(1f - elapsed / lifetime);
                float opacity = fade * fade * Unit((floor - py) / 12f);
                if (opacity <= 0f) continue;

                float px = x + vx * head;
                float tx = x + vx * tail;
                float ty = y + tail * (vy + halfGravity * tail);
                float width = (water ? 3.4f : 2.5f) * (.45f + .55f * fade);
                string ink = water ? (i % 2 == 0 ? "B8FFF0" : "53D9BA") : (i % 3 == 0 ? "FFF1AD" : "FFAD42");
                Stroke(tx, ty, px, py, width + 1.8f, RuptureInk(outline, .88f * opacity));
                Stroke(tx, ty, px, py, width, RuptureInk(ink, opacity));
            }

            if (elapsed < flashTime)
            {
                float t = elapsed / flashTime;
                float radius = 30f + 44f * t;
                FlareStrokes(x, y, radius, radius * .65f, (1f - t) * (1f - t), wet ? -1 : 1);
            }
        }

        string RuptureInk(string ink, float opacity) => ink + ((int)(255f * Unit(opacity))).ToString("X2");

        void FlareStrokes(float x, float y, float width, float height, float fade, int direction)
        {
            string ink = RuptureInk("FFE8A4", .68f * fade);
            for (int i = 0; i < 6; i++)
            {
                float angle = .35f + i * (float)Math.PI / 3f;
                float dx = direction * width * (float)Math.Cos(angle);
                float dy = height * (float)Math.Sin(angle);
                Stroke(x + dx * .46f, y + dy * .46f, x + dx, y + dy, 2.5f * fade, ink);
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
