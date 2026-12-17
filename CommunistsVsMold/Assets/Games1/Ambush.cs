using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        const float ArrivalRange = 700f;
        const float ArrivalLead = .32f;
        const float ArrivalFall = .9f;
        const float ArrivalHeight = 640f;
        Foe arrivalFoe;
        // A selected foe waits at zero until the player comes within range.
        float arrivalLeft;

        void ResetAmbush()
        {
            arrivalFoe = null;
            arrivalLeft = 0;
            int position = Id switch
            {
                "02.03" => 4890,
                "02.08" => 11070,
                "03.03" => 4430,
                "04.02" => 4590,
                "04.03" => 8710,
                _ => 0
            };
            if (position == 0) return;
            foreach (var e in Enemies)
            {
                if (e.World != position || e.Style > Foe.Courier) continue;
                arrivalFoe = e;
                break;
            }
        }

        bool Entering(Foe e) => arrivalFoe != null && e == arrivalFoe;
        internal bool Hidden(Foe e) => Entering(e) && (arrivalLeft == 0 || arrivalLeft > ArrivalFall);
        internal bool ArrivalWarning(Foe e) => Entering(e) && arrivalLeft > 0;

        internal float ArrivalOffset(Foe e)
        {
            if (!Entering(e)) return 0;
            float t = 1 - Math.Min(1, arrivalLeft / ArrivalFall);
            return ArrivalHeight * (1 - t * t);
        }

        bool StepArrival(Foe e, float player, float dt)
        {
            if (!Entering(e)) return false;
            if (arrivalLeft == 0)
            {
                if (Math.Abs(player - e.World) > ArrivalRange) return true;
                arrivalLeft = ArrivalLead + ArrivalFall;
            }

            // Once triggered, the descent finishes even if the player backs away.
            arrivalLeft = Math.Max(0, arrivalLeft - dt);
            if (arrivalLeft == 0) arrivalFoe = null;
            return true;
        }
    }

    public sealed partial class SliceStage
    {
        void Alerts(SliceGame g)
        {
            if (!g.OnRoad || g.Lost || g.PanelOpen) return;
            float camera = g.CameraX;
            int left = 0, right = 0;
            foreach (var e in g.Enemies)
            {
                if (e.Health <= 0) continue;
                float x = e.World - camera;
                if (x < 0) left++;
                else if (x >= 1280) right++;

                if (g.ArrivalWarning(e)) LandingAlert(x, e.Foot, Cream);
                else if (e.Hop > 0) LandingAlert(e.HopToX - camera, 612 - e.HopToY, Gold);
                else if (e.Windup > 0)
                {
                    bool spore = e.Style == SliceGame.Foe.Spitter;
                    // IncomingSpores already marked this target. Keep the fallback for off-screen shooters.
                    if (spore && e.Lob && e.Kind == LastKind.Plain && !e.Dormant && !g.Hidden(e) && g.Visible(e))
                        continue;
                    float target = spore ? e.MarkX - camera : x;
                    float top = spore ? e.MarkY - 12 : e.Top - 82;
                    if (target >= 0 && target < 1280)
                        Box(target - 12, Math.Max(94-g.CameraLift, Math.Min(586-g.CameraLift, top)), 24, 24, Red, "!", 20);
                }
            }

            if (left > 0) Box(12, 258, 68, 28, Black, "← " + left, 18, Gold);
            if (right > 0) Box(1200, 258, 68, 28, Black, right + " →", 18, Gold);
        }

        void LandingAlert(float x, float foot, string ink)
        {
            if (x < 0 || x >= 1280) return;
            float y = Math.Max(150, Math.Min(590, foot - 22));
            Box(x - 34, y + 14, 68, 6, Black);
            Cutout(x - 14, y, 28, 17, ink, 0, 0, 28, 0, 14, 17);
        }
    }
}
