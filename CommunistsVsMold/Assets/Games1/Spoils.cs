using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum SpoilsKind { Water, Medkit, Coin }

        internal readonly struct SpoilsDrop
        {
            internal readonly float World, Height;
            internal readonly SpoilsKind Kind;

            internal SpoilsDrop(float world, float height, SpoilsKind kind)
            {
                World = world;
                Height = height;
                Kind = kind;
            }
        }

        private const float ChainWindow = 4f;
        private readonly List<SpoilsDrop> spoilsDrops = new List<SpoilsDrop>();
        private readonly HashSet<Foe> spoilsDefeated = new HashSet<Foe>();
        private float chainTime;

        internal int Chain { get; private set; }
        internal int DropCount => spoilsDrops.Count;
        internal float ChainFraction => chainTime / ChainWindow;
        internal IReadOnlyList<SpoilsDrop> SpoilsDrops => spoilsDrops;

        void ResetSpoils()
        {
            spoilsDrops.Clear();
            spoilsDefeated.Clear();
            BreakChain();
        }

        void BreakChain()
        {
            Chain = 0;
            chainTime = 0;
        }

        void DropSpoils(Foe e)
        {
            if (e.Health > 0 || !spoilsDefeated.Add(e))
                return;

            float height = 0;
            foreach (var roof in ActiveCanopies)
                if (roof.Height > height && roof.Height <= e.Rise && roof.Contains(e.World))
                    height = roof.Height;

            var kind = e.Style switch
            {
                Foe.Courier or 0 => SpoilsKind.Water,
                Foe.Brute or 1 => SpoilsKind.Medkit,
                _ => SpoilsKind.Coin
            };
            spoilsDrops.Add(new SpoilsDrop(e.World, height, kind));

            if (Lost)
                return;

            chainTime = ChainWindow;
            Chain++;
            if (Chain >= 2)
                Reward(1);
        }

        void SpoilsStep(float next, float dt)
        {
            if (Chain > 0)
            {
                chainTime -= dt;
                if (chainTime <= 0)
                    BreakChain();
            }

            for (int i = spoilsDrops.Count - 1; i >= 0; i--)
            {
                var drop = spoilsDrops[i];
                if (Math.Abs(next - drop.World) > 48 || Math.Abs(Height - drop.Height) > 36)
                    continue;

                spoilsDrops.RemoveAt(i);
                switch (drop.Kind)
                {
                    case SpoilsKind.Water:
                        if (drinks < WaterLimit) drinks++;
                        else Reward(WaterPrice / 4);
                        break;
                    case SpoilsKind.Medkit:
                        if (medkits < MedkitLimit) medkits++;
                        else Reward(MedkitPrice / 4);
                        break;
                    case SpoilsKind.Coin:
                        Reward(1);
                        break;
                }
            }
        }
    }

    public sealed partial class SliceStage
    {
        void Spoils(SliceGame g)
        {
            foreach (var drop in g.SpoilsDrops)
            {
                float x = drop.World - g.CameraX;
                if (x < -24 || x > 1304)
                    continue;

                float foot = 612 - drop.Height;
                Box(x - 15, foot - 4, 30, 4, Soot);
                if (drop.Kind == SliceGame.SpoilsKind.Coin)
                    SpoilsCoin(x, foot - 24, 34);
                else
                {
                    Box(x - 22, foot - 47, 44, 44, Soot);
                    Box(x - 20, foot - 45, 40, 40, Brass);
                    HudIcon(drop.Kind == SliceGame.SpoilsKind.Water ? 4 : 5, x, foot - 7, 36);
                }
            }

            if (g.Chain < 2 || g.Lost)
                return;

            Box(470, 113, 108, 34, Black);
            Box(474, 140, 100, 4, DarkBrass);
            Box(474, 140, 100 * g.ChainFraction, 4, Gold);
            Box(474, 114, 43, 25, null, $"×{g.Chain}", 18, Cream);
            SpoilsCoin(530, 126, 20);
            Box(543, 114, 31, 25, null, "+1", 17, Gold);
        }

        void SpoilsCoin(float x, float y, float size)
        {
            float edge = size / 4;
            Cutout(x - size / 2, y - size / 2, size, size, Soot,
                edge, 0, size - edge, 0, size, edge, size, size - edge,
                size - edge, size, edge, size, 0, size - edge, 0, edge);
            float face = size * .8f;
            float corner = face / 4;
            Cutout(x - face / 2, y - face / 2, face, face, Gold,
                corner, 0, face - corner, 0, face, corner, face, face - corner,
                face - corner, face, corner, face, 0, face - corner, 0, corner);
            Box(x - corner, y - face * .32f, 2 * corner, face * .1f, Ivory);
            Box(x - face * .08f, y - corner, face * .16f, 2 * corner, DarkBrass);
        }
    }
}
