#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Terrain237(CampaignData data)
        {
            foreach (int fps in new[] { 15, 30, 60 })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    Terrain237Hero(data, fps, side);
                    Terrain237Foes(data, fps, side);
                }
                Terrain237Bridge(data, fps);
                Console.WriteLine($"PASS 237 at {fps} fps: intact road, both pit lips, two enemy landings, bridge collapse");
            }
            Terrain237Prints(data);
            Console.WriteLine("PASS 237: pit lip cues, flash opacity and actor/warning draw order");
        }

        static void Terrain237Expect(bool condition, string context)
        {
            if (!condition) throw new InvalidOperationException("237 " + context);
        }

        static SliceGame Terrain237Road(CampaignData data, string scene, float start)
        {
            var g = new SliceGame(data);
            Terrain237Expect(g.Flow.RestoreCheckpoint(scene, "obrez", false, false), scene + " checkpoint");
            g.ResetStage();
            g.WorldX = start;
            g.StartRoad();
            g.Enemies = Array.Empty<Foe>();
            g.rushStart = g.RushLeft = 0f;
            return g;
        }

        static void Terrain237OpenPit(SliceGame g, int side)
        {
            float center = (g.PitLeft + g.PitRight) * .5f;
            Terrain237Expect(g.HasStationPit && !g.StationPitOpen, "intact station pit");
            bool hit = false;
            g.DamageEarlySupports(center, 612f, 9f, side, EarlyPitLimit, null, ref hit);
            Terrain237Expect(hit && g.StationPitOpen, "ground opens through support damage");
        }

        static void Terrain237Hero(CampaignData data, int fps, int side)
        {
            var g = Terrain237Road(data, "04.02", 3380f);
            string context = $"hero, {fps} fps, direction {side}";
            float entry = side > 0 ? g.PitLeft : g.PitRight;
            float edge = side < 0 ? g.PitLeft : g.PitRight;
            g.WorldX = entry - side * 65f;
            for (int i = 0; i < fps / 3; i++) g.Tick(1f / fps, side);
            Terrain237Expect(g.WithinStationPit(g.WorldX) && g.Grounded && g.Height == 0f,
                context + " walks across intact soil");

            Terrain237OpenPit(g, side);
            // A step starting at the wall clears it partway through the ascent.
            float swept = g.KeepBelowRoad(edge, edge + side * 10f, -4f, 8f, -1f);
            Terrain237Expect(Math.Abs((swept - edge) * side - 4.641f) < .02f,
                context + " resumes travel only after gaining clearance");
            Terrain237Expect(g.KeepBelowRoad(edge, edge + side * 10f, -4f, 2f, -1f) == edge,
                context + " wall stops a foot below road level");
            for (int i = 0; i < fps && !g.Grounded; i++) g.Tick(1f / fps, 0);
            Terrain237Expect(g.Grounded && g.Height == StationPitBottom, context + " falls to the floor");

            void ExitGallery(){
                int tiers=0;
                for(int i=0;i<fps*4&&g.Height<0;i++){
                    if(g.Grounded){
                        tiers|=1<<g.DepthIndex;
                        Terrain237Expect(g.Input("jump"),context+" jump from lower platform");
                    }
                    float old=g.WorldX;
                    g.Tick(1f/fps,(g.WorldX-edge)*side<68?side:0);
                    Terrain237Expect(Math.Abs(g.WorldX-old)<=850f/fps+.05f&&(g.InCellar(g.WorldX)||g.Height>=0),context+" continuous movement");
                }
                Terrain237Expect(tiers==14&&(g.WorldX-edge)*side>50&&g.Height>=0&&!g.Lost&&g.Id=="04.02",
                    context+" three tiers to the road "+tiers+" "+g.WorldX+" "+g.Height);
            }
            for(int i=0;i<2*fps&&(g.WorldX-edge)*side<60;i++)g.Tick(1f/fps,side);
            Terrain237Expect((g.WorldX-edge)*side>=60&&g.Height==g.PitBottom&&g.Grounded,context+" travel beneath intact pavement");
            ExitGallery();
            Terrain237Expect(g.Input("retry") && !g.StationPitOpen && g.Height == 0f,
                context + " retry restores solid ground");

            g.Enemies = Array.Empty<Foe>();
            g.rushStart = g.RushLeft = 0f;
            g.WorldX = (g.PitLeft + g.PitRight) * .5f;
            Terrain237OpenPit(g, side);
            for (int i = 0; i < fps && !g.Grounded; i++) g.Tick(1f / fps, 0);
            Terrain237Expect(g.Height == StationPitBottom,context+" center of the shaft");
            ExitGallery();
        }

        static void Terrain237Foes(CampaignData data, int fps, int side)
        {
            var g = Terrain237Road(data, "04.02", 3380f);
            string context = $"foes, {fps} fps, direction {side}";
            float edge = side < 0 ? g.PitLeft : g.PitRight;
            g.WorldX = edge + side * 320f;
            var courier = new Foe((int)edge, Foe.Courier) { Active = true };
            var brute = new Foe((int)edge, Foe.Brute) { Active = true, Windup = .6f, WindingWave = true };
            g.Enemies = new[] { courier, brute };
            Terrain237OpenPit(g, side);
            bool bottom = false;
            for (int i = 0; i < fps * 3 && (g.WithinStationPit(courier.World) || g.WithinStationPit(brute.World) ||
                courier.Hop > 0f || brute.Hop > 0f); i++)
            {
                float beforeCourier = courier.World, beforeBrute = brute.World;
                g.Tick(1f / fps, 0);
                bottom |= courier.Rise == StationPitBottom && brute.Rise == StationPitBottom;
                foreach (var foe in g.Enemies)
                    Terrain237Expect(g.WithinStationPit(foe.World) || foe.Rise >= 0f, context + " no wall penetration");
                Terrain237Expect(Math.Abs(courier.World - beforeCourier) < 510f / fps + .05f &&
                    Math.Abs(brute.World - beforeBrute) < 510f / fps + .05f, context + " no snap to hop path");
            }
            Terrain237Expect(bottom && (edge - courier.HopFromX) * side >= 75f &&
                (edge - brute.HopFromX) * side >= 75f, context + " fall and run-up");
            Terrain237Expect((courier.World - edge) * side > 40f && (brute.World - edge) * side > 40f &&
                courier.Rise == 0f && brute.Rise == 0f && Math.Abs(courier.HopToX - brute.HopToX) >= 60f,
                context + " separate landings leave both foes on the road");
            Terrain237Expect(courier.Health == courier.MaxHealth && brute.Health == brute.MaxHealth &&
                !brute.WindingWave && brute.WaveLeft == 0f && !g.Lost && g.Id == "04.02",
                context + " collapse cancels the old attack without awarding a defeat");
        }

        static void Terrain237Bridge(CampaignData data, int fps)
        {
            var g = Terrain237Road(data, "03.01", 220f);
            var bridge = g.ActiveCanopies.First(c => c.StationBreakable && c.HomeHeight > 540f);
            var lower = g.ActiveCanopies.Single(c => c.Right + 52f == bridge.Left && c.HomeHeight + 90f == bridge.HomeHeight);
            g.WorldX = bridge.Center;
            g.Height = bridge.Height;
            var foe = new Foe((int)bridge.Center + 40, Foe.Brute) { Rise = bridge.Height, Active = true, Stagger = 1f };
            g.Enemies = new[] { foe };
            g.SmashStationSupports(bridge.Center, 612f - bridge.Height, 28f, 1);
            float height = g.Height;
            for (int i = 0; i < fps / 3; i++) g.Tick(1f / fps, 0);
            Terrain237Expect(!bridge.Solid && lower.Solid && g.Height < height && foe.Rise < height &&
                foe.Health == foe.MaxHealth, $"broken crossing drops both figures at {fps} fps");
        }

        static void Terrain237Prints(CampaignData data)
        {
            var g = Terrain237Road(data, "04.02", 3380f);
            g.WorldX = (g.PitLeft + g.PitRight) * .5f;
            Terrain237OpenPit(g, 1);
            g.Height = StationPitBottom;
            var spitter = new Foe((int)g.WorldX + 30, Foe.Spitter) { Active = true, Windup = .52f, WarningSpan = .52f, Lob = true };
            var courier = new Foe((int)g.WorldX - 30, Foe.Courier) { Active = true, Rise = StationPitBottom };
            g.Enemies = new[] { spitter, courier };
            g.ImpactPrint(g.WorldX, 1);
            g.DeckBlasts[0] = (g.WorldX, 520f, g.Time, 1);

            var marks = SliceStage.Compose(g, false);
            var flashes = marks.Where(m => m.paper == "FFE8A4AD").ToArray();
            int hero = marks.FindIndex(m => m.art == "poses" && m.l == 1059);
            int foe = marks.FindIndex(m => m.art == "courier");
            int warning = marks.FindIndex(m => m.text == "НАВЕС!");
            var depth=marks.Single(m=>m.text=="ЯРУС  −3");
            Terrain237Expect(depth.y+depth.h<=70 && warning>=0 && marks[warning].y>=76,
                "underground tier stays inside the header above the attack warning");
            var lips = marks.Where(m => m.paper == "E5AC4A" && m.h == 3f && Math.Abs(m.angle) > 10f &&
                (Math.Abs(m.x - (g.PitLeft - g.CameraX)) < 18f || Math.Abs(m.x - (g.PitRight - g.CameraX)) < 18f)).ToArray();
            Terrain237Expect(flashes.Length == 12 && flashes.All(m => m.h <= 2.5f && m.polygon == null),
                "street and deck flashes consist of short translucent strokes");
            Terrain237Expect(hero >= 0 && foe >= 0 && warning >= 0 && lips.Length == 6 &&
                flashes.All(m => marks.IndexOf(m) < hero && marks.IndexOf(m) < foe && marks.IndexOf(m) < warning) &&
                lips.All(m => marks.IndexOf(m) < hero && marks.IndexOf(m) < warning),
                $"lip cues and flashes before hero={hero}, foe={foe}, warning={warning}, strokes={lips.Length}");
        }
    }
}
#endif
