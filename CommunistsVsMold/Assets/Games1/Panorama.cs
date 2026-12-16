using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private const float RoadFloor = 612f;
        private const int LandmarkSpacing = SliceGame.LandmarkStep;
        private const int LandmarkPhase = SliceGame.LandmarkOrigin;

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
                    720, 720, flip: (i & 1) != 0 && g.Chapter != 4, width: Tile + overlap);
                marks[marks.Count - 1].blendLeft = i == 0 ? 0f : overlap;
            }

            Atmosphere(g);
            if(g.Chapter==4)Box(0,0,1280,720,"20303959");
            BeginField(g);
            if (!g.OnRoad && (g.WorldX <= 225 || g.Chapter == 4)) return;

            // These props use world coordinates, independently of the vistas.
            int start = Math.Max(1, (int)Math.Ceiling((g.CameraX - LandmarkPhase - 200) / LandmarkSpacing));
            for (int i = start; g.Chapter!=4; i++)
            {
                float x = i * LandmarkSpacing + LandmarkPhase - g.CameraX;
                if (x >= Tile + 200) break;
                if (g.OnRoad && g.LandmarkGone(i*LandmarkSpacing+LandmarkPhase)) continue;

                if (g.Chapter == 1 && i % 3 != 0)
                    RoadLandmark(x, 355, 156, 3, 378, 502, 7, 41);
                else if (i % 3 == 0)
                    Banner(x,g.Time);
                else
                    RoadLandmark(x, 310, 1078, 3, 1468, 502, 11, 27);
            }

            foreach (var canopy in g.ActiveCanopies)
                if (canopy.Right - g.CameraX > -8 && canopy.Left - g.CameraX < Tile + 8)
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

            if (canopy.LiftRange > 0) DrawLift(canopy, center, y, width);
            if (!canopy.Solid)
            {
                DrawCollapsedCanopy(canopy, center, y, width);
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                int direction = i == 0 ? 1 : -1;
                float post = i == 0 ? x + 23 : x + width - 23;
                if(canopy.LiftRange>0)continue;
                if(g.Chapter==4||canopy.HomeHeight>=190){
                    Stroke(post,y+14,post+direction*23,y+37,5,frame);
                    Stroke(post+direction*23,y+37,post+direction*51,y+14,4,face);
                    continue;
                }
                ContactShadow(post, 23);
                Box(post - 4, y + 14, 8, RoadFloor - y - 14, frame);
                Box(post - 3, y + 18, 2, RoadFloor - y - 22, hatch);
                Stroke(post, y + 43, post + direction * 38, y + 15, 5, frame);
                Stroke(post + direction * 8, y + 40, post + direction * 38, y + 18, 2, hatch);
                Box(post - 6, RoadFloor - 5, 12, 5, frame);
                for (float cut = y + 52; cut < RoadFloor - 12; cut += 17)
                    Stroke(post - 2, cut + 3, post + 3, cut, 1, hatch);
            }

            Box(x + 5, y + 4, width - 10, 16, frame);
            Box(x + 8, y + 5, width - 16, 11, face);
            for (float rib = x + 16; rib + 9 < x + width - 8; rib += 24)
            {
                Stroke(rib, y + 15, rib + 7, y + 7, 1, hatch);
                Stroke(rib + 4, y + 15, rib + 9, y + 10, 1, frame);
            }
            Box(x, y, width, 5, frame);
            Box(x + 2, y, width - 4, 3, rim);

            if(g.Chapter==4 || canopy.Link)
                Box(x+2,y,width-4,4,"F1C06F");
            else Ledge(g.Chapter,center,y,width);
            if(canopy.Sweep>0)DrawTrolley(g,canopy,y);
            if (canopy.Fragile) DrawFragileCanopy(canopy, center, y, width);
            if (!canopy.Link && !canopy.CoinTaken)
            {
                Box(center - 5, y - 37, 10, 21, "56381F");
                Box(center - 8, y - 34, 16, 15, "56381F");
                Box(center - 5, y - 35, 10, 17, Gold);
                Box(center - 6, y - 32, 12, 11, Gold);
                Box(center - 3, y - 32, 2, 8, Cream);
            }
        }

        // Draw the award in front of the actors, just above the platform.
        private void PlatformRewards(SliceGame game)
        {
            foreach(var roof in game.ActiveCanopies)
            {
                if(roof.Feedback<=0)continue;
                float rise=36*(1-roof.Feedback/SliceGame.CanopyFeedbackDuration);
                float left=roof.Center-game.CameraX+55;
                float top=RoadFloor-roof.Height-68-rise;
                Box(left,top,54,27,Black,roof.HomeHeight>=190?"+1":"+3",19,Gold);
                Box(left,top,3,27,Gold);
            }
        }
    }

    public sealed partial class SliceGame
    {
        internal sealed class Canopy
        {
            internal readonly float Home, Half, HomeHeight;
            internal float Center { get; private set; }
            internal float Height { get; private set; }
            internal float PreviousHeight { get; private set; }
            internal float LiftDelta => Height - PreviousHeight;
            internal float Left => Center - Half;
            internal float Right => Center + Half;
            internal float Sweep, Delta;
            internal float LiftRange, WarningLeft, RepairLeft;
            internal bool Fragile, Link;
            internal bool Solid => RepairLeft == 0f;

            internal void MoveLift(float time)
            {
                PreviousHeight = Height;
                Height = HomeHeight + LiftRange * .5f * (1f - (float)Math.Cos(time * 1.55));
            }

            internal void Move(float time){
                float old=Center;
                Center=Home+Sweep*(float)Math.Sin(time*1.72);
                Delta=Center-old;
            }
            internal bool CoinTaken;
            internal float Feedback;

            internal Canopy(float center, float width, float height)
            {
                Home = Center = center;
                Half = width / 2f;
                HomeHeight = Height = PreviousHeight = height;
            }

            internal bool Contains(float x) => Solid && x >= Left && x <= Right;

            internal bool CrossesCoin(float from, float to) =>
                Math.Min(from, to) <= Center + CanopyCoinRadius && Math.Max(from, to) >= Center - CanopyCoinRadius;
        }

        private const float RoadGravity = 1800f;
        private const float CanopyCoinRadius = 27f;
        private const float CanopyCoinReach = 36f;
        internal const float CanopyFeedbackDuration = .78f;
        private Canopy[] roadCanopies = Array.Empty<Canopy>();
        private Canopy liftDropThrough;
        internal Canopy[] ActiveCanopies => Arena ? arenaCanopies : OnRoad ? roadCanopies : Array.Empty<Canopy>();

        public bool Grounded => GroundedAt(WorldX);
        bool GroundedAt(float at)
        {
            if (velocity != 0) return false;
            if (Height == 0) return true;
            foreach (var canopy in ActiveCanopies)
                if (Height == canopy.Height && canopy.Contains(at)) return true;
            return false;
        }

        private void ResetPlatforms()
        {
            liftDropThrough = null;
            roadCanopies = Id switch
            {
                _ when Chapter>=9=>LastPlatforms(),
                "06.01"=>new[]{new Canopy(810,218,108),new Canopy(1120,188,171),new Canopy(2040,236,117),new Canopy(2910,235,120),new Canopy(3660,237,103),
                    new Canopy(4450,228,104),new Canopy(4900,188,140),new Canopy(5480,225,108),
                    new Canopy(6000,191,131),new Canopy(6530,238,114),new Canopy(7190,188,122),
                    new Canopy(7740,204,107),new Canopy(8310,224,145),new Canopy(8960,204,109),new Canopy(9530,192,132)},
                "07.03"=>new[]{new Canopy(942,184,100),new Canopy(1240,210,161),new Canopy(2230,206,117),new Canopy(2950,248,142),
                    new Canopy(3610,203,113),new Canopy(4130,195,142),new Canopy(4680,238,98),
                    new Canopy(5210,174,124),new Canopy(5780,191,105),new Canopy(6460,231,140),new Canopy(7130,219,120)},
                "07.06"=>new[]{new Canopy(8150,192,98),new Canopy(8550,245,159),new Canopy(9750,193,101)},
                "08.01"=>new[]{new Canopy(850,200,112),new Canopy(1270,192,110)},
                "08.02"=>new[]{new Canopy(2810,201,125),new Canopy(3390,224,97)},
                "08.03"=>new[]{new Canopy(4270,201,115),new Canopy(4730,212,98),new Canopy(5270,224,127),new Canopy(5920,206,105),new Canopy(6590,224,107),new Canopy(7450,207,122),new Canopy(7910,220,110),new Canopy(9000,230,124)},
                "05.01" => new[] {new Canopy(770,215,100),new Canopy(1050,182,155),new Canopy(1590,240,112)},
                "05.02" => new[] {new Canopy(3020,236,96),new Canopy(3370,156,158),new Canopy(4010,260,113)},
                "05.03" => new[] {new Canopy(5350,227,94),new Canopy(5650,178,150),new Canopy(6220,222,116),new Canopy(7380,165,108)},
                "01.05" => new[] { new Canopy(760, 184, 100), new Canopy(1040, 160, 150), new Canopy(1310, 184, 92) },
                "01.06" => new[] { new Canopy(3180, 216, 96), new Canopy(3440, 156, 146), new Canopy(3690, 144, 196) },
                "01.08" => new[] { new Canopy(5920, 280, 112),
                    new Canopy(7080, 320, 104), new Canopy(7340, 156, 152), new Canopy(7590, 144, 202) },
                "02.02" => new[] { new Canopy(978, 218, 90), new Canopy(1238, 166, 142),
                    new Canopy(2660, 300, 96), new Canopy(2920, 160, 148) },
                "02.03" => new[] {
                    new Canopy(4010, 216, 98), new Canopy(4270, 156, 148), new Canopy(4520, 144, 200),
                    new Canopy(5770, 240, 104), new Canopy(6030, 156, 155),
                    new Canopy(7420, 312, 120),
                    new Canopy(8800, 280, 110), new Canopy(9060, 156, 158) },
                "02.08" => new[] {
                    new Canopy(10150, 216, 96), new Canopy(10410, 156, 146),
                    new Canopy(12610, 216, 94), new Canopy(12870, 152, 146) },
                "03.01" => new[] { new Canopy(710, 240, 108), new Canopy(1430, 212, 98), new Canopy(1690, 152, 150) },
                "03.03" => new[] { new Canopy(4650, 312, 108), new Canopy(4910, 152, 156) },
                "03.04" => new[] { new Canopy(6160, 216, 98), new Canopy(6420, 156, 150), new Canopy(6670, 144, 201) },
                "03.07" => new[] { new Canopy(8620, 216, 102), new Canopy(8880, 156, 152), new Canopy(9130, 144, 202) },
                "03.12" => new[] { new Canopy(10540, 240, 120), new Canopy(11240, 206, 174), new Canopy(11940, 204, 218) },
                "03.13" => new[] { new Canopy(12860, 216, 98), new Canopy(13120, 156, 148), new Canopy(13370, 144, 198) },
                "04.01" => new[] { new Canopy(775, 212, 106), new Canopy(1530, 216, 100), new Canopy(1790, 156, 149) },
                "04.02" => new[] {
                    new Canopy(3730, 216, 100), new Canopy(3990, 156, 150),
                    new Canopy(6000, 340, 116), new Canopy(6260, 152, 164), new Canopy(6510, 144, 214) },
                "04.03" => new[] {
                    new Canopy(7700, 216, 98), new Canopy(7960, 156, 150),
                    new Canopy(9100, 216, 102), new Canopy(9360, 152, 153), new Canopy(9610, 144, 201),
                    new Canopy(10525, 318, 113) },
                _ => Array.Empty<Canopy>()
            };
            roadCanopies=BuildSkyways(roadCanopies);
        }

        private static float RoadHeightAt(float height, float speed, float time) =>
            height + speed * time - (RoadGravity / 2f) * time * time;

        private float PlatformStep(float next, float dt)
        {
            var canopies = ActiveCanopies;
            StepSpecialDecks(canopies, dt);
            float endHeight = RoadHeightAt(Height, velocity, dt);
            float endVelocity = velocity - RoadGravity * dt;
            Canopy roof = null;
            float landingTime = dt;
            float landingX = next;
            foreach (var canopy in canopies)
            {
                canopy.Feedback = Math.Max(0f, canopy.Feedback - dt);
                if (!canopy.Solid) continue;

                // Use the descending root, including a jump whose apex falls inside this step.
                float above = Height - canopy.PreviousHeight;
                // Input("slide") starts just under the deck. A descending lift can briefly outrun the fall.
                if (canopy.LiftRange > 0f && velocity == -1f && Height == canopy.PreviousHeight - .01f && canopy.Contains(WorldX))
                    liftDropThrough = canopy;
                if (canopy == liftDropThrough)
                {
                    if (velocity <= 0f && above > -12f && canopy.Contains(WorldX)) continue;
                    liftDropThrough = null;
                }
                float surfaceSpeed = canopy.LiftDelta / dt;
                float contactTime = 0f;
                bool ridingLift = canopy.LiftRange > 0f && above == 0f && velocity == 0f && canopy.Contains(WorldX);
                if (!ridingLift)
                {
                    float relativeSpeed = velocity - surfaceSpeed;
                    if (endHeight > canopy.Height || endVelocity > surfaceSpeed ||
                        (above < 0f && relativeSpeed <= 0f)) continue;
                    float speedSquared = relativeSpeed * relativeSpeed + 2f * RoadGravity * above;
                    if (speedSquared < 0f) continue;
                    float speed = (float)Math.Sqrt(speedSquared);
                    contactTime = relativeSpeed >= 0f ? (relativeSpeed + speed) / RoadGravity : 2f * above / (speed - relativeSpeed);
                    contactTime = Math.Min(dt, contactTime);
                }
                if (contactTime > landingTime) continue;

                float contactX = WorldX + (next - WorldX) * (contactTime / dt);
                // Test against the moving edge at the instant the soles cross it.
                if (!canopy.Contains(contactX + canopy.Delta * (1f - contactTime/dt))) continue;
                roof = canopy;
                landingTime = contactTime;
                landingX = contactX;
            }

            CollectAirborneCanopyCoins(canopies, landingX, landingTime, dt);
            if (roof != null)
            {
                if (roof.Fragile && roof.WarningLeft == 0f) roof.WarningLeft = DeckWarningDuration;
                float carry = roof.Delta * (1f - landingTime / dt);
                next += carry;
                landingX += carry;
                passiveTravel += carry;
                float edgeX = Math.Max(roof.Left, Math.Min(next, roof.Right));
                if (roof.CrossesCoin(landingX, edgeX)) CollectCanopyCoin(roof);

                // Resume gravity at the edge. Gaps exceed the travel of one physics step.
                float fallTime = edgeX == next ? 0f : (dt - landingTime) * (next - edgeX) / (next - landingX);
                // Only carry until the foot leaves the platform.
                passiveTravel -= roof.Delta * fallTime / dt;
                next -= roof.Delta * fallTime / dt;
                endHeight = RoadHeightAt(roof.Height - roof.LiftDelta * fallTime / dt, 0f, fallTime);
                endVelocity = -RoadGravity * fallTime;
            }

            Height = Math.Max(0f, endHeight);
            velocity = Height > 0 ? endVelocity : 0f;
            return next;
        }

        private void CollectAirborneCanopyCoins(Canopy[] canopies, float endX, float duration, float dt)
        {
            foreach (var canopy in canopies)
            {
                float relativeStart = WorldX + canopy.Delta;
                float relativeEnd = endX + canopy.Delta * (1 - duration/dt);
                float travel = relativeEnd - relativeStart;
                if (canopy.Link || !canopy.Solid || canopy.CoinTaken || !canopy.CrossesCoin(relativeStart, relativeEnd)) continue;

                // Sample the ends and the apex while the player is within the coin's horizontal reach.
                float enter = 0f;
                float exit = duration;
                if (travel != 0f)
                {
                    float a = (canopy.Center - CanopyCoinRadius - relativeStart) / travel;
                    float b = (canopy.Center + CanopyCoinRadius - relativeStart) / travel;
                    enter = duration * Math.Max(0f, Math.Min(a, b));
                    exit = duration * Math.Min(1f, Math.Max(a, b));
                }

                float relativeHeight = Height - canopy.PreviousHeight;
                float relativeSpeed = velocity - canopy.LiftDelta / dt;
                float start = RoadHeightAt(relativeHeight, relativeSpeed, enter);
                float end = RoadHeightAt(relativeHeight, relativeSpeed, exit);
                float apex = Math.Max(enter, Math.Min(exit, relativeSpeed / RoadGravity));
                if (Math.Min(start, end) <= CanopyCoinReach && RoadHeightAt(relativeHeight, relativeSpeed, apex) >= 0f)
                    CollectCanopyCoin(canopy);
            }
        }

        private void CollectCanopyCoin(Canopy canopy)
        {
            if (canopy.Link || canopy.CoinTaken) return;
            canopy.CoinTaken = true;
            canopy.Feedback = CanopyFeedbackDuration;
            if(Chapter==5)MarkOrder(orderProgress+1);
            Reward(canopy.HomeHeight>=190?1:3);
        }
    }
}
