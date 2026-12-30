using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum QuarryPhase { Rest, Warning, Falling }
        internal const float QuarryRestTime = 6f, QuarryWarningTime = 1.15f, QuarryFallTime = 1.65f;
        internal const int QuarryLedgeSections = 3;

        internal QuarryPhase QuarryQuakePhase { get; private set; }
        internal float QuarryQuakeAge { get; private set; }
        internal int QuarryLedgeLost { get; private set; }
        internal bool QuarrySlabDetached { get; private set; }
        internal Canopy QuarryQuakeDeck { get; private set; }
        internal bool QuarryQuakeLive => Duel && !Lost && !Flow.Done && Enemies.Length > 0 &&
            Enemies[0].Kind == LastKind.Double && Enemies[0].Health > 0;
        bool quarryDeckCollapsed;

        void ResetQuarryQuake()
        {
            QuarryQuakePhase = QuarryPhase.Rest;
            QuarryQuakeAge = 0f;
            QuarryLedgeLost = 0;
            QuarrySlabDetached = false;
            QuarryQuakeDeck = null;
            quarryDeckCollapsed = false;
        }

        void StepQuarryQuake(float dt)
        {
            if (!QuarryQuakeLive)
            {
                QuarryQuakePhase = QuarryPhase.Rest;
                QuarryQuakeAge = 0f;
                QuarrySlabDetached = false;
                QuarryQuakeDeck = null;
                return;
            }
            if (PanelOpen || !(dt > 0f) || float.IsInfinity(dt)) return;

            QuarryQuakeAge += dt;
            if (QuarryQuakePhase == QuarryPhase.Rest && QuarryQuakeAge >= QuarryRestTime)
            {
                QuarryQuakeAge -= QuarryRestTime;
                QuarryQuakePhase = QuarryPhase.Warning;
                QuarryQuakeDeck = FindQuarryDeck();
            }
            if (QuarryQuakePhase == QuarryPhase.Warning && QuarryQuakeAge >= QuarryWarningTime)
            {
                QuarryQuakeAge -= QuarryWarningTime;
                QuarryQuakePhase = QuarryPhase.Falling;
                QuarrySlabDetached = QuarryLedgeLost < QuarryLedgeSections;
                if (QuarrySlabDetached) QuarryLedgeLost++;
                SoundMark("g1_fx_crash");

                var deck = QuarryQuakeDeck;
                // Recheck the marked deck and its alternatives after the warning.
                if (deck != null && deck == FindQuarryDeck())
                {
                    // This is the permanent break path used by Solid and the landing solver.
                    deck.StationBrokenAt = Time;
                    deck.StationBreakDirection = 1;
                    quarryDeckCollapsed = true;
                    Collapses++;
                }
                else QuarryQuakeDeck = null;
            }
            if (QuarryQuakePhase == QuarryPhase.Falling && QuarryQuakeAge >= QuarryFallTime)
            {
                QuarryQuakeAge -= QuarryFallTime;
                QuarryQuakePhase = QuarryPhase.Rest;
                QuarrySlabDetached = false;
                QuarryQuakeDeck = null;
            }
        }

        Canopy FindQuarryDeck()
        {
            if (quarryDeckCollapsed) return null;

            Canopy candidate = null;
            int alternatives = 0;
            foreach (var deck in ActiveCanopies)
            {
                if (!deck.Solid || deck.Fragile || deck.LiftRange != 0f || deck.Sweep != 0f)
                    continue;
                if (deck.StationBreakable) candidate ??= deck;
                else alternatives++;
            }
            return alternatives >= 2 ? candidate : null;
        }
    }

    public sealed partial class SliceStage
    {
        const float QuarryRimY = 300f;
        static readonly (float x, float width, float height)[] QuarrySlabs =
        {
            (18f, 60f, 38f), (74f, 66f, 50f), (136f, 69f, 57f)
        };

        void DrawQuarryQuake(SliceGame game)
        {
            if (!game.Duel) return;

            bool live = game.QuarryQuakeLive;
            bool warning = live && game.QuarryQuakePhase == SliceGame.QuarryPhase.Warning;
            bool falling = live && game.QuarryQuakePhase == SliceGame.QuarryPhase.Falling;
            float age = game.QuarryQuakeAge;
            float tremor = (float)Math.Sin(age * 34f);
            float shake = warning ? tremor * Unit(age / .22f) :
                falling ? 1.7f * tremor * Unit(1f - age / .72f) : 0f;
            float left = 970f - (game.CameraX - (SliceGame.MirrorStart - 360f)) * .38f;
            float rim = QuarryRimY + shake * 1.8f + Math.Min(30f,game.CameraLift*.115f);
            int lost = game.QuarryLedgeLost;

            // Exposed rock keeps the background visible between the broken faces.
            for (int i = 0; i < lost; i++)
            {
                var exposed = QuarrySlabs[i];
                float x = left + exposed.x;
                DrawQuarrySlab(x, rim - 22f, exposed.width, 40f, 4);
                marks[marks.Count - 1].transparency = .36f;
            }
            for (int i = lost; i < QuarrySlabs.Length; i++)
            {
                var slab = QuarrySlabs[i];
                float x = left + slab.x;
                DrawQuarrySlab(x, rim - slab.height, slab.width, slab.height, i);
                marks[marks.Count - 1].artTint = "BF907F";
                if (warning && i == lost)
                {
                    Stroke(x + 22f, rim - slab.height + 5f, x + 19f, rim - 18f, 2f, "935E49");
                    Stroke(x + 19f, rim - 18f, x + 30f, rim - 7f, 2f, "935E49");
                }
            }

            if (warning || falling)
            {
                int section = falling ? lost - 1 : Math.Min(lost, QuarrySlabs.Length - 1);
                var slab = QuarrySlabs[section];
                DrawQuarryFall(left + slab.x, rim, slab.width, slab.height, age, falling, game.QuarrySlabDetached);
            }
        }

        void DrawQuarryDecks(SliceGame game)
        {
            bool live = game.QuarryQuakeLive;
            bool warning = live && game.QuarryQuakePhase == SliceGame.QuarryPhase.Warning;
            float age = game.QuarryQuakeAge;
            float shake = (float)Math.Sin(age * 34f) * Unit(age / .22f);
            if (game.CameraLift > 0) Box(0, RoadFloor, 1280, game.CameraLift, "392B24");
            foreach (var deck in game.ActiveCanopies)
            {
                if (deck.Right < game.CameraX || deck.Left > game.CameraX + 1280f) continue;
                bool selected = deck == game.QuarryQuakeDeck;
                int first = marks.Count;
                DrawCanopy(game, deck);
                if (warning && selected)
                    for (int i = first; i < marks.Count; i++) marks[i].x += 1.4f * shake;
            }
        }

        void DrawQuarrySlab(float x, float y, float width, float height, int section)
        {
            int u=(section%3)*512,v=(section/3)*512;
            Art("quarryfall294",x+width*.5f,y+height,height,u,v,u+512,v+512,width:width);
        }

        void DrawQuarryFall(float x, float rim, float width, float height, float age, bool falling, bool detached)
        {
            if (!falling)
            {
                for (int i = 0; i < 4; i++)
                {
                    float t = (age + i * .12f) % .48f;
                    float y = rim + t * t * 170f;
                    Stroke(x + i * 15f, y, x + i * 15f + 3f, y + 3f, 1.5f, "866756B0");
                }
                return;
            }

            float slabScale = Unit((.78f - age) / .16f);
            if (detached && slabScale > 0f)
                DrawQuarrySlab(x - 40f * age, rim - height + 37f * age + 260f * age * age,
                    width * slabScale, height * slabScale, 5);

            for (int i = 0; i < 9; i++)
            {
                float t = age - i * .055f;
                if (t <= 0f) continue;
                float size = (5f + 2f * (i % 3)) * Unit((.85f - t) / .25f);
                if (size <= 0f) continue;
                float px = x + width * (i + .5f) / 9f + (14f * i - 68f) * t;
                float py = rim - 9f - 19f * t + (190f + 10f * i) * t * t;
                Cutout(px, py, size, size, i % 3 == 0 ? "855047" : "51413B",
                    0f, size * .32f, size * .7f, 0f, size, size * .67f, size * .42f, size);
            }
            float dust = Unit((age - .42f) / .2f) * Unit((SliceGame.QuarryFallTime - age) / .45f);
            if (dust <= 0f) return;
            for (int i = 0; i < 7; i++)
            {
                float px = x - 10f + i * 13f + (i - 3f) * 11f * age;
                float py = rim + 130f + i % 3 * 6f - 15f * age;
                Stroke(px, py, px + 18f * dust, py - 4f * dust, 2f * dust, "81685865");
            }
        }
    }
}
