using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        Canopy[] fieldCover = Array.Empty<Canopy>();
        private const int WagonBreakDeck=14890, HollandBreakDeck=13290;

        private Canopy[] pitPlayerSupports = Array.Empty<Canopy>();
        internal Canopy[] PitSteps { get; private set; } = Array.Empty<Canopy>();
        internal Canopy[] DeepPitSteps => HasDeepPit ? PitSteps : Array.Empty<Canopy>();
        private Canopy[] PlayerCanopies => HasStationPit && PitSteps.Length > 0 ? pitPlayerSupports : ActiveCanopies;

        private void OpenPitSteps()
        {
            // Leave a clear shaft through the middle for the floor and its cache.
            // Side ledges catch a jump that reaches the wall too low to clear it.
            westFound=eastFound=false;
            const float span=196;
            // Stagger the internal seams, leave the central shaft open all the way down.
            var tiers=new System.Collections.Generic.List<Canopy>();
            for(int tier=1;tier<=2;tier++)
            foreach(int side in new[]{-1,1}){
                float inner=side<0?PitLeft:PitRight;
                float outer=side<0?CellarWest:CellarEast;
                float lip=HasDeepPit?82f:48f;
                float from=inner-side*lip;
                float end=inner+side*(tier==1?span:span+126);
                float y=PitBottom*tier/3;
                tiers.Add(new Canopy((from+end)/2,Math.Abs(from-end),y){Link=true});
                float far=end+side*94;
                if((outer-far)*side>45)
                    tiers.Add(new Canopy((far+outer)/2,Math.Abs(far-outer),y){Link=true});
            }
            PitSteps=tiers.ToArray();
            // Include the ledges in the swept landing solver. Road deck damage,
            // rewards and above-ground route searches only see ActiveCanopies.
            pitPlayerSupports = new Canopy[roadCanopies.Length + PitSteps.Length];
            Array.Copy(roadCanopies, pitPlayerSupports, roadCanopies.Length);
            Array.Copy(PitSteps, 0, pitPlayerSupports, roadCanopies.Length, PitSteps.Length);
        }

        bool SquareSkyway => EarlySkywayRoad && Id is ("02.03" or "02.08");

        bool EarlySkywayRoad => OnRoad && !Arena && !RivalActive && !Duel && !Training && !Baggage &&
            Id is ("02.03" or "02.08" or "03.01" or "03.03" or "03.04" or "03.07" or "03.13" or
                "04.01" or "04.02" or "04.03");

        void PrepareEarlySkyway()
        {
            if (!EarlySkywayRoad) return;

            // Each crossing has a lower span and a stair to the street at either end.
            switch (Id)
            {
                case "02.03":
                    AddEarlySkyway(8050, 8170, (7300,142,69), (7470,150,116), (7665,148,216), (7860,126,317),
                        (8050,142,240), (8270,156,335), (8490,148,243), (8655,148,144), (8830,145,54));
                    break;
                case "02.08":
                    AddEarlySkyway(11045, 10410, (10230,144,74), (10425,144,165), (10620,140,251),
                        (10835,122,355), (11045,136,258), (11260,154,350), (11275,146,279),
                        (11275,146,177), (11305,150,88));
                    break;
                case "03.01":
                    AddEarlySkyway(1020, 1150, (430,124,98), (565,116,194), (810,136,293), (1020,150,293),
                        (1215,166,320), (1235,166,228), (1395,148,132), (1545,154,48));
                    break;
                case "03.03":
                    AddEarlySkyway(4070, 4040, (3385,124,57), (3440,168,108), (3650,132,210), (3855,138,312),
                        (4070,154,239), (4245,152,330), (4440,152,228), (4640,148,130), (4815,150,60));
                    break;
                case "03.04":
                    AddEarlySkyway(6780, 6790, (5985,124,66), (6120,146,123), (6325,114,225), (6560,132,317),
                        (6780,164,242), (7015,154,334), (7025,154,265), (7135,134,208), (7235,178,152), (7425,148,75));
                    break;
                case "03.07":
                    AddEarlySkyway(9000, 8870, (8430,112,96), (8600,130,141), (8745,108,208),
                        (8960,154,170), (9105,132,205), (9115,138,105));
                    break;
                case "03.13":
                    AddEarlySkyway(13555, 13370, (12675,106,103), (12825,142,156), (12990,112,227), (13135,142,265),
                        (13270,126,301), (13555,212,236), (13770,144,328), (13830,156,275), (13950,138,193),
                        (13950,138,111), (14110,138,65));
                    break;
                case "04.01":
                    // This stair starts beyond the tutorial's first roof and drop.
                    AddEarlySkyway(1556, -1, (1324,132,314), (1450,120,369),
                        (1556,150,270), (1765,158,342), (1870,142,252), (1925,134,155), (2080,160,63));
                    break;
                case "04.02":
                    AddEarlySkyway(4620, 4590, (4200,138,88), (4285,133,172), (4200,138,251), (4410,124,354),
                        (4620,140,255), (4800,150,344), (4960,158,248), (5090,140,181), (5070,190,110), (5250,142,62));
                    break;
                case "04.03":
                    AddEarlySkyway(9750, 9820, (8840,140,95), (9040,140,156), (9240,120,231), (9480,126,311),
                        (9750,220,238), (9960,154,335), (9990,152,258), (10210,132,155), (10400,150,65));
                    break;
            }
        }

        void AddEarlySkyway(float crest, float sentry, params (float Center, float Width, float Height)[] stairs)
        {
            var bridge = Array.Find(roadCanopies, deck => deck.Home == crest && deck.Height >= 260f &&
                deck.Solid && (SquareSkyway || !deck.StationBreakable && !deck.Fragile) &&
                deck.Sweep == 0f && deck.LiftRange == 0f);
            if (bridge == null) return;

            // Lay out the whole bypass before changing the bridge or any existing deck.
            var added = new List<Canopy>(stairs.Length);
            for (int i = 0; i < stairs.Length; i++)
            {
                var (center, width, height) = stairs[i];
                var step = Array.Find(roadCanopies, deck => deck.Home == center && deck.Height == height &&
                    deck != bridge && deck.Solid);
                if (step == null)
                {
                    step = new Canopy(center, width, height) { CoinTaken = true };
                    if (step.Left <= origin || step.Right >= goal ||
                        (HasStationPit && step.Left < PitRight && step.Right > PitLeft))
                        return;
                    // A procedural connector can already occupy this rung.
                    if (Array.Exists(roadCanopies, d => d.Link &&
                        Math.Abs(d.Home-center) <= d.Half+step.Half && Math.Abs(d.Height-height)<92f))
                        continue;
                    added.Add(step);
                }
            }

            int count = roadCanopies.Length;
            Array.Resize(ref roadCanopies, count + added.Count);
            added.CopyTo(roadCanopies, count);
            bridge.StationBreakable = true;

            // Keep the original encounter and tactic assignment, with one foe guarding the span.
            if (sentry < 0) return; // Keep the moving trolley lesson clear.
            var guard = Array.Find(Enemies, e => e.World == sentry && e.Kind == LastKind.Plain && !e.Crew &&
                !e.Dormant && (e.Strain == FoeStrain.Sniper || e.Rise == 0f && e.Strain == FoeStrain.None));
            if (guard == null) return;
            guard.World = guard.Strain == FoeStrain.Sniper ? bridge.Home :
                Math.Max(bridge.Left + 18f, Math.Min(bridge.Right - 18f, guard.World));
            guard.Rise = bridge.Height;
            guard.SkywayGuard = SquareSkyway;
        }

        Canopy[] AddFieldCover(Canopy[] existing)
        {
            (float Center, float Width, float Height)[] steps = Id switch
            {
                "05.03" => new (float,float,float)[] { (5000,126,91), (6115,124,305), (6540,128,120), (6618,124,416) },
                "06.01" => new (float,float,float)[] { (2650,140,109), (3060,130,322), (4050,140,104), (4250,138,192) },
                "07.03" => new (float,float,float)[] { (3160,128,242), (3270,130,110), (3800,134,119),
                    (4820,146,202), (6030,142,213), (6240,128,299), (6480,130,223) },
                "08.03" => new (float,float,float)[] { (4510,126,112), (6240,134,111), (6420,138,216),
                    (7660,144,225), (8910,136,315), (9150,142,216) },
                _ => Array.Empty<(float,float,float)>()
            };
            if (steps.Length == 0) return existing;

            var cover = new System.Collections.Generic.List<Canopy>(steps.Length);
            foreach (var (center, width, height) in steps)
            {
                var deck = new Canopy(center, width, height) { CoinTaken = true };
                if (deck.Left < origin + 120f || deck.Right > FieldRight ||
                    (Id == "05.03" && deck.Right > TrackStart - 200f)) continue;
                if (Array.Exists(existing, other =>
                    Math.Abs(center - other.Home) <= deck.Half + other.Half + other.Sweep &&
                    height > other.HomeHeight - 92f &&
                    height < other.HomeHeight + other.LiftRange + 92f &&
                    (other.Link || other.Sweep > 0f || other.LiftRange > 0f))) continue;
                cover.Add(deck);
            }

            fieldCover = cover.ToArray();
            int count = existing.Length;
            Array.Resize(ref existing, count + fieldCover.Length);
            Array.Copy(fieldCover, 0, existing, count, fieldCover.Length);
            return existing;
        }

        bool FieldSporeHitsCover(Foe e, float next, float dt)
        {
            if (dt <= 0f) return false;
            float start = e.Gravity > 0f && e.OrbVertical < 0f ? -e.OrbVertical / e.Gravity : 0f;
            if (start >= dt) return false;
            float earliest = dt;
            Canopy hit = null;
            foreach (var deck in fieldCover)
            {
                if (!deck.Solid || Math.Max(e.OrbX, next) < deck.Left || Math.Min(e.OrbX, next) > deck.Right)
                    continue;
                float top = 612f - deck.Height;
                if (SporeYAt(e, start) >= top || SporeYAt(e, earliest) < top ||
                    !SporeSurfaceContact(e, start, earliest, top, out float time))
                    continue;
                if (!deck.Contains(e.OrbX + e.OrbSpeed * time)) continue;
                earliest = time;
                hit = deck;
            }
            if (hit == null) return false;
            e.OrbX += e.OrbSpeed * earliest;
            e.OrbY = 612f - hit.Height;
            return true;
        }

        // Add short unadorned steps from fixed footholds only, after lift and trolley
        // travel is known. Keep the existing coin budget and the boss approaches clear.
        void ConnectSkyways()
        {
            if (roadCanopies.Length < 4 || Id=="05.02" || Id=="07.06" || RivalActive) return;
            var decks = new System.Collections.Generic.List<Canopy>(roadCanopies);
            float limit = Id=="05.03" ? TrackStart-240 : Id=="05.01" ? RoofSchool-400 :
                (LineExtensionStart>0 ? LineExtensionStart : goal)-300;
            float left = origin + (Id=="04.01" ? 1140 : 210);
            foreach (var step in roadCanopies)
            {
                if (step.Sweep>0 || step.LiftRange>0 || step.Fragile || step.Height>330) continue;
                for (int side=1;side>=-1;side-=2)
                {
                    float x=step.Home+side*205, h=step.Height+110;
                    if (x<left || x>limit) continue;
                    bool clear=true;
                    foreach (var deck in decks)
                    {
                        float dx=Math.Abs(x-deck.Home);
                        if (dx<deck.Half+deck.Sweep+112 && h>deck.Height-92 && h<deck.Height+deck.LiftRange+92
                            || deck.Link && dx<385) { clear=false; break; }
                    }
                    if (!clear) continue;
                    decks.Add(new Canopy(x,142,h){Link=true});
                    break;
                }
            }
            roadCanopies=decks.ToArray();
        }

        // Extend established stairs with optional upper runs. PrepareFixtures calls this
        // after the road's special decks have been set up.
        private void AddSkywayTiers()
        {
            if (RivalActive) return;

            switch (Id)
            {
                case "03.01":
                    AddSkywayRun(1020, (1220, 208, 485), (1510, 260, 525), (1790, 220, 455));
                    break;
                case "03.03":
                    AddSkywayRun(4070, (4310, 220, 514), (4605, 276, 518), (4895, 224, 460));
                    break;
                case "03.04":
                    AddSkywayRun(6780, (7010, 222, 505), (7310, 282, 525), (7620, 242, 445));
                    break;
                case "04.02":
                    AddSkywayRun(4620, (4850, 210, 518), (5135, 274, 525), (5435, 234, 480));
                    break;
                case "04.03":
                    AddSkywayRun(9750, (9985, 218, 502), (10275, 268, 521), (10545, 210, 445));
                    break;
                case "06.01":
                    AddSkywayRun(1490, (1730, 224, 516), (2015, 270, 515), (2300, 210, 430));
                    AddSkywayRun(5180, (5420, 220, 514), (5710, 278, 526), (6010, 238, 446));
                    AddSkywayRun(6740, (6970, 218, 520), (7260, 274, 526), (7560, 238, 444));
                    break;
                case "08.03":
                    AddSkywayRun(4850, (5085, 222, 509), (5375, 270, 520), (5670, 240, 469));
                    AddSkywayRun(7280, (7515, 220, 512), (7805, 270, 525), (8100, 238, 514));
                    break;
                case "09.01":
                    AddSkywayRun(883, (1125, 220, 504), (1415, 270, 522), (1710, 238, 445), (2010, 254, 490));
                    break;
                case "09.03":
                    AddSkywayRun(833, (1080, 220, 520), (1370, 270, 530), (1655, 220, 503));
                    break;
                case "10.01":
                    AddSkywayRun(850, (1068, 202, 505), (1294, 190, 520));
                    break;
            }
        }

        // Optional high crossings extend the existing stairways. The first and last
        // spans survive a broken middle deck so a blast never strands the player.
        private void AddHighCrossings()
        {
            AddHighCrossingRuns();
            // Add a foothold after the generated crossings so their anchors stay in place.
            Canopy approach = Id switch
            {
                "02.08" when !RivalActive => new Canopy(12420, 144, 330),
                "04.03" when !RivalActive => new Canopy(10750, 144, 320),
                "10.03" when !RivalActive => new Canopy(origin + 333, 100, 154),
                _ => null
            };
            if (approach != null && approach.Left > origin && approach.Right < goal &&
                !Array.Exists(roadCanopies, deck =>
                    Math.Abs(deck.Home - approach.Home) < deck.Half + deck.Sweep + approach.Half + 24f &&
                    approach.Height > deck.HomeHeight - 92f &&
                    approach.Height < deck.HomeHeight + deck.LiftRange + 92f))
            {
                approach.CoinTaken = true;
                Array.Resize(ref roadCanopies, roadCanopies.Length + 1);
                roadCanopies[roadCanopies.Length - 1] = approach;
            }
            if (VerticalEncounter && !RivalActive) roadCanopies = AddFieldCover(roadCanopies);
        }

        private void AddHighCrossingRuns()
        {
            if (RivalActive || Id is not ("02.03" or "02.08" or "03.01" or "03.03" or "03.04" or "03.07" or "03.13" or "04.01" or "04.02" or "04.03" or "06.01" or "07.03" or "08.03" or "09.01" or "09.03" or "10.01")) return;
            var anchors = (Canopy[])roadCanopies.Clone();
            Array.Sort(anchors, (a,b) => a.Home.CompareTo(b.Home));
            float offset = Chapter >= 9 ? origin : 0f;
            float last = origin - 1300f;
            int crossings = 0;
            foreach (var anchor in anchors)
            {
                if (crossings == 2) break;
                if (anchor.Height < 400f || anchor.Height > 535f || anchor.Home < last + 1300f ||
                    anchor.Link || anchor.Sweep > 0 || anchor.LiftRange > 0 || anchor.Fragile || anchor.StationBreakable) continue;
                float first = anchor.Right - offset + 55f + 150f;
                float second = first + 150f + 52f + 160f;
                float third = second + 160f + 55f + 125f;
                int count = roadCanopies.Length;
                AddSkywayRun(anchor.Home - offset, (first,300f,anchor.Height+95f),
                    (second,320f,anchor.Height+185f), (third,250f,anchor.Height+105f));
                if (roadCanopies.Length == count) continue;
                for (int i=count; i<roadCanopies.Length; i++) roadCanopies[i].CoinTaken=true;
                roadCanopies[count+1].StationBreakable=true;
                last=anchor.Home;
                crossings++;
            }
        }

        private void AddSkywayRun(float anchor, params (float center, float width, float height)[] tiers)
        {
            float offset = Chapter >= 9 ? origin : 0f;
            Canopy previous = Array.Find(roadCanopies, deck => deck.Home == anchor + offset &&
                deck.Solid && deck.Sweep == 0f && deck.LiftRange == 0f && !deck.Fragile && !deck.StationBreakable);
            if (previous == null) return;

            float end = (LineExtensionStart>0 ? LineExtensionStart : goal) - (Id == "09.03" ? 650f : 450f);
            var run = new Canopy[tiers.Length];
            for (int i = 0; i < tiers.Length; i++)
            {
                var (center, width, height) = tiers[i];
                float x = center + offset;
                float left = x - width / 2f;
                float right = x + width / 2f;
                float gap = left - previous.Right;
                if (left < origin + 540f || right > end || gap < 26f || gap > 100f ||
                    Math.Abs(height - previous.Height) > 105f ||
                    (HasStationPit && left < PitRight + 90f && right > PitLeft - 90f))
                    return;

                foreach (var deck in roadCanopies)
                {
                    // Reserve the entire swept footprint and lift travel, including clearance.
                    bool moving = deck.Sweep > 0f || deck.LiftRange > 0f;
                    float horizontal = deck.Half + deck.Sweep + (moving ? 36f : 26f);
                    float vertical = moving ? 104f : 96f;
                    if (left < deck.Home + horizontal && right > deck.Home - horizontal &&
                        height > deck.HomeHeight - vertical && height < deck.HomeHeight + deck.LiftRange + vertical)
                        return;
                }

                previous = run[i] = new Canopy(x, width, height);
            }

            // Commit the entire run so that a blocked deck cannot leave an isolated tier.
            int count = roadCanopies.Length;
            Array.Resize(ref roadCanopies, count + run.Length);
            Array.Copy(run, 0, roadCanopies, count, run.Length);
        }

        private Canopy[] BuildSkyways(Canopy[] existing)
        {
            fieldCover = Array.Empty<Canopy>();
            if (!OnRoad || Arena)
                return existing;

            string scene = Id;
            float start = origin + 120f;
            float end = goal - 260f;
            if (scene == "05.01")
                end = Math.Min(end, RoofSchool - 380f);
            if (scene == "05.02")
                start = Math.Max(start, RoofSchool + 540f);
            if (scene == "05.03")
                end = Math.Min(end, TrackStart - 200f);

            // Each triple is the center, width and height in world pixels.
            // Baggage platforms are relative to the luggage route entrance. Chapters IX onward use origin.
            (float center, float width, float height)[] layout = scene switch
            {
                // Continue the stock steps out of the kettle square into a high crossing.
                "02.03" => new (float, float, float)[]
                {
                    (4165, 120, 224), (4700, 136, 302), (4960, 132, 410), (5210, 155, 274),
                    (5330, 150, 108), (5515, 136, 188), (6240, 138, 248), (6470, 124, 352),
                    (6675, 144, 431), (7110, 136, 105), (7665, 148, 216), (7860, 126, 317),
                    (8050, 142, 420), (8270, 156, 335), (8490, 148, 243),
                    (8720, 138, 357), (8950, 166, 417), (9130, 130, 312), (9320, 132, 270), (9530, 136, 367)
                },
                "02.08" => new (float, float, float)[]
                {
                    (10620, 140, 251), (10835, 122, 355), (11045, 136, 440), (11275, 146, 279),
                    (11460, 180, 121), (12020, 188, 96), (13070, 148, 250), (13275, 138, 340)
                },
                // The opening staircase joins the first stock roof. The last stretch stays open.
                "03.01" => new (float, float, float)[]
                {
                    (430, 124, 98), (565, 116, 194), (810, 136, 293), (1020, 132, 395),
                    (1235, 166, 228), (1920, 136, 242), (2155, 154, 354)
                },
                "03.03" => new (float, float, float)[]
                {
                    (3440, 168, 108), (3650, 132, 210), (3855, 138, 312), (4070, 154, 429),
                    (5140, 132, 264), (5370, 158, 372)
                },
                "03.04" => new (float, float, float)[]
                {
                    (6325, 114, 225), (6560, 132, 317), (6780, 122, 420), (7025, 154, 265),
                    (7235, 178, 152), (7700, 124, 110), (7900, 136, 206)
                },
                "03.07" => new (float, float, float)[]
                {
                    (8430, 112, 96), (8745, 108, 208), (9000, 120, 269),
                    (9290, 142, 322), (9375, 120, 109), (9485, 142, 432)
                },
                "03.13" => new (float, float, float)[]
                {
                    (12675, 106, 103), (12990, 112, 227), (13270, 126, 301), (13555, 140, 408),
                    (13830, 156, 275), (13950, 138, 111)
                },
                // Preserve the approach from x535 to the stock roof and the drop at x764.
                "04.01" => new (float, float, float)[]
                {
                    (445, 136, 96), (1119, 136, 205), (1324, 132, 314), (1556, 140, 438),
                    (2035, 134, 247), (2255, 124, 348),
                    (2730, 180, 254), (2950, 164, 119)
                },
                "04.02" => new (float, float, float)[]
                {
                    (4200, 138, 251), (4410, 124, 354), (4620, 140, 434),
                    (5070, 190, 110), (5310, 116, 184), (5550, 148, 284), (5755, 136, 402),
                    (6670, 140, 321), (6900, 148, 430)
                },
                "04.03" => new (float, float, float)[]
                {
                    (8180, 136, 245), (8400, 120, 346), (8610, 152, 439), (8795, 114, 280),
                    (8840, 140, 95), (9240, 120, 231), (9480, 126, 311), (9750, 136, 420),
                    (9990, 152, 258), (10210, 132, 155)
                },
                "05.01" => new (float, float, float)[]
                {
                    (447, 144, 96), (615, 110, 189), (890, 122, 260),
                    (1260, 144, 250), (1430, 132, 346), (1700, 144, 432)
                },
                "05.02" => new (float, float, float)[]
                {
                    (3490, 122, 253), (3690, 130, 355), (3885, 124, 432),
                    (4240, 140, 218), (4440, 132, 321)
                },
                "05.03" => new (float, float, float)[]
                {
                    (5220, 112, 183), (5500, 120, 246), (5780, 126, 270), (5975, 132, 365),
                    (6300, 146, 224), (6475, 114, 327), (6690, 142, 433)
                },
                "06.01" => new (float, float, float)[]
                {
                    (444, 148, 101), (630, 114, 202), (990, 132, 261), (1240, 118, 373),
                    (1490, 156, 434), (2240, 124, 219), (2465, 136, 334),
                    (3125, 136, 220), (3355, 148, 371), (4680, 142, 210), (4920, 132, 325), (5180, 158, 428),
                    (6260, 130, 242), (6500, 142, 341), (6740, 140, 436), (8040, 145, 211),
                    (8380, 118, 267), (8630, 123, 357), (9200, 149, 228), (9450, 141, 339),
                    (10610, 180, 104), (10840, 144, 205), (11060, 152, 307), (11310, 176, 414),
                    (11580, 200, 306), (11850, 170, 196), (12080, 186, 102),
                    (12300, 144, 206), (12540, 146, 310), (12790, 196, 414),
                    (13070, 168, 301), (13300, 164, 203), (13520, 152, 303),
                    (13770, 192, 407), (14040, 182, 302),
                    (14310, 168, 201), (14580, 256, 302), (WagonBreakDeck, 224, 409), (15145, 176, 300), (15305, 148, 198)
                },
                "07.03" => new (float, float, float)[]
                {
                    (460, 162, 98), (670, 132, 205), (910, 126, 307), (1160, 138, 421),
                    (1420, 134, 294), (1870, 118, 264), (2445, 158, 223), (2680, 136, 327),
                    (2930, 142, 420), (3860, 140, 219), (4120, 145, 317), (4370, 142, 410),
                    (5480, 136, 232), (5720, 131, 344), (6750, 140, 235), (6990, 121, 352),
                    (8080, 178, 98), (8300, 148, 193), (8520, 154, 296), (8770, 183, 400),
                    (9040, 172, 295), (9300, 176, 190), (9530, 194, 106), (9760, 150, 203),
                    (9990, 146, 306), (10240, 180, 411), (10500, 160, 306), (10630, 150, 203)
                },
                "07.06" => new (float, float, float)[]
                {
                    (350, 138, 202), (565, 144, 305),
                    (800, 186, 416), (1050, 160, 310),
                    (1280, 152, 205), (1530, 164, 112),
                    (1770, 136, 218), (2660, 166, 112),
                    (2880, 154, 216), (3130, 170, 317)
                },
                "08.01" => new (float, float, float)[]
                {
                    (450, 160, 98), (635, 122, 204), (880, 128, 294), (1120, 144, 425),
                    (1390, 136, 262), (1620, 118, 364), (2000, 124, 116)
                },
                "08.02" => new (float, float, float)[]
                {
                    (2410, 138, 101), (2610, 120, 203), (2850, 130, 306), (3110, 152, 433),
                    (3350, 136, 263), (3580, 120, 365), (3710, 120, 210)
                },
                "08.03" => new (float, float, float)[]
                {
                    (4080, 124, 95), (4445, 136, 218), (4620, 118, 320), (4850, 142, 430),
                    (5470, 130, 230), (5680, 136, 340), (5890, 138, 429),
                    (6110, 148, 263), (6820, 136, 224), (7050, 124, 341), (7280, 142, 429),
                    (8140, 153, 217), (8390, 144, 322), (8640, 164, 413),
                    (10110, 174, 105), (10330, 154, 205), (10560, 148, 308), (10810, 194, 410),
                    (11080, 182, 302), (11340, 164, 203), (11570, 194, 103),
                    (11800, 150, 203), (12030, 156, 306), (12280, 184, 409), (12470, 156, 304),
                    (12730, 172, 201), (13000, 214, 309), (HollandBreakDeck, 238, 411), (13550, 180, 307), (13700, 116, 200)
                },
                "09.01" => new (float, float, float)[]
                {
                    (252, 152, 97), (443, 122, 192), (657, 122, 296), (883, 138, 412),
                    (1100, 168, 253), (1510, 122, 229), (1880, 128, 266),
                    (2110, 132, 368), (2450, 140, 229)
                },
                "09.03" => new (float, float, float)[]
                {
                    (212, 134, 98), (368, 120, 204), (609, 130, 299), (833, 148, 431),
                    (1085, 136, 268), (1435, 138, 278), (1660, 130, 404),
                    (1900, 204, 522), (2240, 376, 635), (2590, 168, 501),
                    (2820, 214, 372), (3060, 172, 245), (3290, 176, 138),
                    (3530, 172, 253), (3790, 266, 366), (4050, 148, 236)
                },
                "10.01" => new (float, float, float)[]
                {
                    (226, 146, 98), (399, 112, 208), (632, 134, 319), (850, 124, 422),
                    (1100, 146, 271), (1470, 142, 243)
                },
                "10.02" => new (float, float, float)[]
                {
                    (217, 134, 100), (570, 120, 220), (765, 142, 336),
                    (963, 126, 435), (1150, 156, 535), (1355, 194, 425),
                    (1210, 160, 262), (1420, 136, 178),
                    (1600, 184, 278), (1790, 168, 390), (1950, 174, 315), (2140, 202, 238), (2340, 140, 123)
                },
                "10.03" => new (float, float, float)[]
                {
                    (197, 114, 96), (535, 126, 219), (711, 116, 326),
                    (910, 138, 429), (1040, 144, 530), (1170, 120, 416),
                    (1136, 120, 264), (1360, 184, 167), (1540, 160, 270),
                    (1720, 168, 380), (1920, 218, 482), (2140, 188, 285), (2340, 164, 196), (2470, 134, 97)
                },
                "10.05" => new (float, float, float)[]
                {
                    (213, 132, 125), (366, 110, 216), (582, 144, 333),
                    (817, 132, 437), (1030, 118, 260)
                },
                _ => Array.Empty<(float, float, float)>()
            };

            Canopy[] result = existing;
            int count = existing.Length;
            float offset = scene == "07.06" ? SquareBags : Chapter >= 9 ? origin : 0f;
            foreach (var (center, width, height) in layout)
            {
                float x = center + offset;
                float left = x - width / 2f;
                float right = x + width / 2f;
                if (left < start || right > end)
                    continue;
                if (scene == "07.06" && left < Luggage + 220f && right > Luggage - 220f)
                    continue;

                if (result == existing)
                {
                    result = new Canopy[existing.Length + layout.Length];
                    Array.Copy(existing, result, existing.Length);
                }
                bool breakable = (scene == "06.01" && center == WagonBreakDeck) ||
                    (scene == "08.03" && center == HollandBreakDeck);
                result[count++] = new Canopy(x, width, height) { StationBreakable = breakable };
            }

            if (count < result.Length)
                Array.Resize(ref result, count);
            return result;
        }
    }
}
