using System;
using FoeStrain = Kommunisty.Games1.SliceGame.FoeStrain;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum FoeStrain { None, FloatingSpore, Explosive, Guarded, Summoner }

        public sealed partial class Foe
        {
            internal FoeStrain Strain;
            internal float Hover, StrainTime, StrainFlash, CompanionTime;
            internal bool Braced => Strain == FoeStrain.Guarded && StrainTime > 0;
        }

        internal const float BlastRadius = 158f, BlastFuse = .72f, BlastFlash = .29f;
        const float FloatingNear = 240f, FloatingFar = 340f, FloatingReach = 420f;
        const float FloatingRetreatSpeed = 210f, FloatingApproachSpeed = 286f;
        const float FloatingWindup = .64f, FloatingCooldown = 1.88f, FloatingShotSpeed = 435f;
        const float CompanionDuration = 3.2f;
        internal const int CompanionCount = 2;

        void PrepareStrain(Foe e, int position)
        {
            e.Strain = (Id, position) switch
            {
                ("02.03", 8610) => FoeStrain.FloatingSpore,
                ("03.01", 2710) => FoeStrain.Explosive,
                ("04.01", 2470) => FoeStrain.Guarded,
                ("04.03", 11060) => FoeStrain.Summoner,
                _ => FoeStrain.None
            };
            if (e.Strain == FoeStrain.FloatingSpore) e.Hover = 78;
        }

        // Return true when the strain takes over the regular encounter behavior.
        bool StepStrain(Foe e, float player, float delta, float distance, float dt)
        {
            e.StrainFlash = Math.Max(0, e.StrainFlash - dt);
            switch (e.Strain)
            {
                case FoeStrain.FloatingSpore:
                    StepFloatingSpore(e, player, delta, distance, dt);
                    return true;
                case FoeStrain.Explosive:
                    return StepBlast(e, distance, dt);
                case FoeStrain.Guarded:
                    if (e.StrainTime > 0)
                    {
                        e.StrainTime = Math.Max(0, e.StrainTime - dt);
                        return true;
                    }
                    if (e.Cooldown > 0 || distance > 310) return false;
                    e.Direction = delta > 0 ? 1 : -1;
                    e.StrainTime = 1.15f;
                    e.Cooldown = 2.45f;
                    return true;
                case FoeStrain.Summoner:
                    return StepSummon(e, player, distance, dt);
                default:
                    return false;
            }
        }

        void StepFloatingSpore(Foe e, float player, float delta, float distance, float dt)
        {
            if (dt <= 0) return;

            if (e.Windup > 0)
            {
                e.Windup = Math.Max(0, e.Windup - dt);
                if (e.Windup > 0) return;

                e.OrbX = e.MouthX;
                e.OrbY = e.MouthY;
                e.Returning = false;
                LaunchSpore(e, e.MarkX, e.MarkY, FloatingShotSpeed);
                e.Cooldown = FloatingCooldown;
                return;
            }

            // A reflected spore aims at the position sampled when it was deflected.
            if (e.Returning && e.OrbTime > 0) return;

            float target = 78 + 59 * (float)Math.Sin(Time * 4);
            e.Hover += (target - e.Hover) * Math.Min(1, dt * 12);

            int side = Math.Sign(delta);
            if (side == 0) side = goal - e.World >= e.World - origin ? -1 : 1;

            float move = 0;
            if (distance < FloatingNear)
                move = -side * Math.Min(FloatingNear - distance, FloatingRetreatSpeed * dt);
            else if (distance > FloatingFar)
                move = side * Math.Min(distance - FloatingFar, FloatingApproachSpeed * dt);

            float next = Math.Max(origin, Math.Min(goal, e.World + move));
            e.Travel += Math.Abs(next - e.World);
            e.World = next;
            e.Direction = player == next ? side : Math.Sign(player - next);

            if (e.Cooldown > 0 || e.OrbTime > 0 || Math.Abs(player - next) > FloatingReach ||
                !Visible(e) || Hidden(e)) return;

            e.MarkX = player;
            e.MarkY = 612 - 102 * FigureScale - Height;
            e.Windup = e.WarningSpan = FloatingWindup * WarningScale;
        }

        bool StepBlast(Foe e, float distance, float dt)
        {
            if (e.StrainTime <= 0)
            {
                if (e.Cooldown > 0 || distance > 145) return false;
                e.StrainTime = BlastFuse;
                return true;
            }
            e.StrainTime = Math.Max(0, e.StrainTime - dt);
            if (e.StrainTime == 0)
            {
                e.StrainFlash = BlastFlash;
                e.Cooldown = 2.3f;
                if (distance <= BlastRadius && Height < 68) HurtPlayer(12, false);
            }
            return true;
        }

        bool StepSummon(Foe e, float player, float distance, float dt)
        {
            if (e.CompanionTime > 0)
            {
                e.CompanionTime = Math.Max(0, e.CompanionTime - dt);
                if (e.CompanionTime <= 0) return false;
                for (int i = 0; i < CompanionCount; i++)
                {
                    var companion = CompanionPosition(e, i);
                    if (Math.Abs(player - companion.X) < 33 && Math.Abs(Height - (612 - companion.Foot)) < 55)
                        HurtPlayer(7, true);
                }
                return false;
            }
            if (e.StrainTime <= 0)
            {
                if (e.Cooldown > 0 || distance > 350) return false;
                e.StrainTime = .61f;
                return true;
            }
            e.StrainTime = Math.Max(0, e.StrainTime - dt);
            if (e.StrainTime == 0)
            {
                e.CompanionTime = CompanionDuration;
                e.Cooldown = CompanionDuration + 1.25f;
            }
            return true;
        }

        internal static (float X, float Foot) CompanionPosition(Foe e, int i)
        {
            float angle = (CompanionDuration - e.CompanionTime) * 4 + i * (float)Math.PI;
            return (e.World + 137 * (float)Math.Cos(angle), e.Foot - 12 - 34 * (1 + (float)Math.Sin(angle)));
        }

        void RoadHit(Foe e, Foe aimedNearest)
        {
            // Aimed fire at the nearest target can find a gap in the shield.
            if (!ArmedMold && e.Braced && e != aimedNearest && (WorldX - e.World) * e.Direction >= 0)
            {
                e.StrainFlash = .19f;
                return;
            }
            Damage(e,weapon:true);
        }
    }

    public sealed partial class SliceStage
    {
        void StrainMarks(SliceGame g, SliceGame.Foe e, float x, float bar)
        {
            bool warning = e.StrainTime > 0;
            string label;
            switch (e.Strain)
            {
                case FoeStrain.FloatingSpore:
                    warning = e.Windup > 0;
                    Spore(x, e.Foot - 17, 44);
                    if (warning) DrawFloatingAim(g, e);
                    label = warning ? "ВЫСТРЕЛ!" : "ПАРЯЩАЯ СПОРА";
                    break;
                case FoeStrain.Explosive:
                    DrawBlast(e, e.World - g.CameraX);
                    label = warning ? "ВЗРЫВ! ПРЫГАЙ!" : "ВЗРЫВНОЙ";
                    break;
                case FoeStrain.Guarded:
                    if (warning) DrawShield(e, x);
                    label = warning ? "ЦЕЛЬСЯ!" : "ПАНЦИРНИК";
                    break;
                case FoeStrain.Summoner:
                    if (warning)
                    {
                        Spore(x - 58, e.Foot - 98, 25);
                        Spore(x + 58, e.Foot - 98, 25);
                    }
                    if (e.CompanionTime > 0) DrawCompanions(g, e);
                    label = warning ? "ПРИЗЫВ!" : "ПРИЗЫВАТЕЛЬ";
                    break;
                default:
                    return;
            }
            Box(Math.Max(6, Math.Min(1102, x - 86)), bar - 26, 172, 26, warning ? Red : Black, label, 15, warning ? Cream : Gold);
        }

        void DrawFloatingAim(SliceGame g, SliceGame.Foe e)
        {
            float mouthX = e.MouthX - g.CameraX, mouthY = e.MouthY;
            float dx = e.MarkX - e.MouthX, dy = e.MarkY - mouthY;
            float charge = e.ChargeUp;
            for (int i = 1; i < 9; i++)
            {
                float fraction = i / 9f;
                float x = mouthX + dx * fraction, y = mouthY + dy * fraction;
                Box(x - 5, y - 5, 10, 10, Black);
                Box(x - 3, y - 3, 6, 6, fraction <= charge ? Sun : Lime);
            }
            Spore(mouthX, mouthY, 23 + 21 * charge);
        }

        void DrawBlast(SliceGame.Foe e, float x)
        {
            if (e.StrainTime <= 0 && e.StrainFlash <= 0) return;
            float radius = SliceGame.BlastRadius;
            float lit = e.StrainTime > 0 ? 1 - e.StrainTime / SliceGame.BlastFuse : 1;
            Box(x - radius, 601, 2 * radius, 11, Red);
            Box(x - radius, 603, 2 * radius * lit, 7, Sun);
            if (e.StrainFlash <= 0) return;
            float height = 68 * e.StrainFlash / SliceGame.BlastFlash;
            for (int i = -4; i <= 4; i++)
            {
                float px = x + i * radius / 5;
                Stroke(px, 606, px + i * 5, 606 - height, 5, Sun);
            }
            Burst(x, 584, 39);
        }

        void DrawShield(SliceGame.Foe e, float x)
        {
            float edge = x + e.Direction * 53, top = e.Foot - 175;
            Cutout(edge - 24, top, 48, 119, Black, 0, 12, 24, 0, 48, 12, 44, 94, 24, 119, 4, 94);
            Cutout(edge - 19, top + 6, 38, 104, Gold, 0, 10, 19, 0, 38, 10, 35, 83, 19, 104, 3, 83);
            Box(edge - 3, top + 18, 6, 65, Cream);
            if (e.StrainFlash > 0) Burst(edge, top + 52, 23);
        }

        void DrawCompanions(SliceGame g, SliceGame.Foe e)
        {
            for (int i = 0; i < SliceGame.CompanionCount; i++)
            {
                var companion = SliceGame.CompanionPosition(e, i);
                float x = companion.X - g.CameraX;
                ContactShadow(x, 24);
                Art("courier", x, companion.Foot, 65, 0, 512, 512, 1024, x < g.X);
            }
        }
    }
}
