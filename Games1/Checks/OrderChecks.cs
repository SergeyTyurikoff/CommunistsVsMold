using System;
using System.Globalization;
using System.Linq;
using Kommunisty.Games1;

internal static class OrderChecks
{
    const float Frame = 1f / 60f;
    const int RoadBudget = 1800;

    internal static void Run(CampaignData data)
    {
        var orders = new (string scene, int goal, int coins)[]
        {
            ("01.05", 2, 5), ("02.03", 4, 6), ("03.01", 2, 7),
            ("04.02", 1, 8), ("05.01", 2, 6), ("06.01", 5, 7),
            ("07.03", 2, 8), ("08.02", 3, 8), ("09.02", 1, 10),
            ("10.01", 2, 8), ("11.01", 2, 10), ("12.01", 3, 12)
        };

        for (int chapter = 1; chapter <= orders.Length; chapter++)
        {
            var g = new SliceGame(data);
            var (scene, goal, coins) = orders[chapter - 1];
            Check(g, SliceGame.OrderScene(chapter) == scene && SliceGame.OrderGoal(chapter) == goal &&
                SliceGame.OrderCoins(chapter) == coins &&
                !string.IsNullOrWhiteSpace(SliceGame.OrderName(chapter)) &&
                !string.IsNullOrWhiteSpace(SliceGame.OrderNote(chapter)), "order metadata for " + scene);
            Check(g, !g.OrderActive && !g.OrderDone && g.OrderProgress == 0, "inactive on the cover");
            Enter(g, chapter, scene);
            Check(g, g.Id == scene && g.Chapter == chapter && g.OrderActive &&
                g.Goal == g.Destination && g.Goal > g.WorldX, "order road " + scene);
            State(g, 0);

            switch (chapter)
            {
                case 1:
                case 10:
                case 12:
                    Street(g, data);
                    break;
                case 2:
                case 6:
                case 7:
                    Check(g, g.Enemies.Count(e => Reachable(g, e.World) && e.Health > 0) >= goal,
                        "enough opponents on the order road");
                    if (chapter == 7) Crocodile(g);
                    else Defend(g);
                    break;
                case 3:
                    // RematchChecks covers breaking the poster and opening this room through input.
                    StreetTargets(g);
                    Check(g, g.StreetHere.Prop == SliceGame.StreetProp.Poster, "budget poster");
                    break;
                case 4:
                    Check(g, g.Enemies.Any(e => e.Health > 0 && Reachable(g, e.World) &&
                        e.TacticRole.ToString() == "Mark"), "marked opponent on the freight road");
                    Defend(g);
                    break;
                case 5:
                    Roof(g);
                    break;
                case 8:
                    Fog(g);
                    break;
                case 9:
                    King(g);
                    break;
                case 11:
                    Stones(g);
                    break;
            }
        }
    }

    static void Check(SliceGame g, bool ok, string detail)
    {
        if (!ok)
            throw new Exception($"OrderChecks {g.Id} x={g.WorldX:F0} h={g.Height:F0} " +
                $"progress={g.OrderProgress} mask={g.OrderMask:X} coins={g.Coins} lost={g.Lost}: {detail}");
    }

    static void Press(SliceGame g, string key) => Check(g, g.Input(key), "input " + key);

    static void Enter(SliceGame g, int chapter, string scene)
    {
        switch (chapter)
        {
            case 2: LoadRoad(g, scene, SliceGame.Kettle, "obrez"); return;
            case 4: LoadRoad(g, scene, 3380, "mosin"); return;
            case 8: LoadRoad(g, scene, SliceGame.Arch, "gas"); return;
            case 9: LoadRoad(g, scene, 3200, "mosin"); return;
            case 1:
                for (int i = 0; i < 8 && !g.Flow.Campaign.NeedsIntroChoice; i++) Press(g, "next");
                Check(g, g.Flow.Campaign.NeedsIntroChoice, "intro choice");
                Press(g, "wake");
                break;
            default:
                Press(g, "chapter" + chapter.ToString(CultureInfo.InvariantCulture));
                break;
        }

        int nextLimit = g.Beats + 3; // Also allows the short lead-in to 07.03.
        for (int i = 0; i < nextLimit && !g.OnRoad; i++) Press(g, "next");
    }

    // Isolate later roads using the checkpoint loader and the game's own fresh record.
    static void LoadRoad(SliceGame g, string scene, int start, string selected)
    {
        string[] fields = g.Checkpoint().Split('|');
        fields[1] = scene;
        fields[2] = "1";
        fields[3] = start.ToString(CultureInfo.InvariantCulture);
        fields[10] = selected;
        string body = string.Join("|", fields, 0, fields.Length - 1);
        uint hash = 2166136261;
        foreach (char c in body) hash = unchecked((hash ^ c) * 16777619u);
        Check(g, g.RestoreCheckpoint(body + "|" + hash.ToString("X8", CultureInfo.InvariantCulture)),
            "restore road entry for " + scene);
    }

    static bool Reachable(SliceGame g, float x) => x > g.WorldX && x < g.Goal;

    static void State(SliceGame g, int progress, bool missed = false)
    {
        bool done = progress == SliceGame.OrderGoal(g.Chapter);
        Check(g, !g.Lost && g.OrderProgress == progress && g.OrderDone == done &&
            g.MissedOrder == missed && g.OrderMask == (done ? 1 << (g.Chapter - 1) : 0),
            $"expected progress {progress}, missed={missed}");
    }

    static void WalkTo(SliceGame g, float x, bool defend = false)
    {
        int axis = x < g.WorldX ? -1 : 1;
        for (int i = 0; i < RoadBudget && g.OrderActive && !g.Lost && (x - g.WorldX) * axis > 0; i++)
        {
            if (defend && !g.Flash && g.CanHit)
            {
                var target = g.Nearest;
                g.AimFire(target.World - g.CameraX, target.Foot - 90);
            }
            g.Tick(Frame, axis);
        }
        Check(g, g.OrderActive && !g.Lost && (x - g.WorldX) * axis <= 0, $"walk to {x:F0}");
    }

    static SliceGame.StreetBlock StreetTargets(SliceGame g)
    {
        var block = g.StreetHere;
        Check(g, block != null && block.Scene == g.Id && Reachable(g, block.NewsX) &&
            Reachable(g, block.PropX) && Reachable(g, block.PersonX) && Reachable(g, block.CacheX) &&
            block.Room && block.CachePrize > 0, "street contacts and room on the order road");
        return block;
    }

    static void Street(SliceGame g, CampaignData data)
    {
        var block = StreetTargets(g);
        int openingCoins = g.Coins;
        int goal = SliceGame.OrderGoal(g.Chapter);

        void Visit(int x, SliceGame.StreetSpot spot, int payout)
        {
            WalkTo(g, x, defend: g.Chapter == 10);
            Check(g, g.StreetNearby(block) == spot, "within reach of " + spot);
            int before = g.Coins;
            Press(g, "secret");
            Check(g, g.StreetOpen && g.StreetPanel == spot && g.Coins - before == payout,
                "street payout at " + spot);
            Press(g, "close");
        }

        void Earn()
        {
            WalkTo(g, block.NewsX);
            int progress = g.Chapter == 12 ? 1 : 0;
            Check(g, g.StreetRead && g.Coins == openingCoins, "passing the newspaper");
            State(g, progress);
            Visit(block.NewsX, SliceGame.StreetSpot.News, 0);
            State(g, progress);
            Visit(block.PersonX, SliceGame.StreetSpot.Person, 1);
            State(g, ++progress);
            Visit(block.PersonX, SliceGame.StreetSpot.Person, 0);
            State(g, progress);
            Visit(block.CacheX, SliceGame.StreetSpot.Cache, block.CachePrize + SliceGame.OrderCoins(g.Chapter));
            State(g, goal);
            Visit(block.CacheX, SliceGame.StreetSpot.Cache, 0);
            State(g, goal);
        }

        Earn();
        if (g.Chapter != 1) return;

        var restored = new SliceGame(data);
        Check(g, restored.RestoreCheckpoint(g.Checkpoint()) && restored.OrderActive &&
            restored.OrderMask == 0 && restored.OrderProgress == 0 && restored.Coins == openingCoins,
            "mid-road checkpoint restores the entry state");
        Press(g, "retry");
        Check(g, g.Coins == openingCoins && !g.StreetRead && !g.StreetCached, "retry rolls back rewards");
        State(g, 0);
        Earn();
        for (int i = 0; i < RoadBudget && g.OrderActive && !g.Lost; i++) g.Tick(Frame, 1);
        Check(g, !g.Lost && !g.OrderActive && g.OrderDone &&
            restored.RestoreCheckpoint(g.Checkpoint()) && restored.Id == g.Id &&
            restored.OrderMask == g.OrderMask && restored.Coins == g.Coins, "seal survives road exit and reload");
    }

    static void Roof(SliceGame g)
    {
        // A straight jump under a low coin leaves tall platforms elsewhere on the roof alone.
        SliceGame.Canopy[] Targets() => g.ActiveCanopies
            .Where(p => Reachable(g, p.Center) && p.Height > 36 && p.Height < 135)
            .OrderBy(p => p.Center).ToArray();

        void JumpFor(SliceGame.Canopy platform, int expectedCoins)
        {
            // A smaller courier now fits under this jump. Keep stomp payout separate
            // from the single-collection assertion for the platform.
            foreach (var foe in g.Enemies) foe.Stagger = 10;
            int before = g.Coins;
            Press(g, "jump");
            g.Tick(Frame, 0);
            for (int i = 0; i < RoadBudget && g.OrderActive && !g.Lost && !g.Grounded; i++)
                g.Tick(Frame, 0);
            Check(g, g.Grounded && platform.CoinTaken && g.Coins - before == expectedCoins,
                $"coin at canopy {platform.Center:F0}");
        }

        int openingCoins = g.Coins;
        var targets = Targets();
        Check(g, targets.Length >= 2, "two coins within reach of ground jumps");
        WalkTo(g, targets[0].Center);
        Check(g, !targets[0].CoinTaken && g.Coins == openingCoins, "walking under a coin");
        State(g, 0);
        JumpFor(targets[0], 3);
        State(g, 1);
        JumpFor(targets[0], 0);
        State(g, 1);

        Press(g, "retry");
        Check(g, g.Coins == openingCoins && g.ActiveCanopies.All(p => !p.CoinTaken), "retry restores roof coins");
        State(g, 0);
        targets = Targets();
        WalkTo(g, targets[0].Center);
        JumpFor(targets[0], 3);
        State(g, 1);
        WalkTo(g, targets[1].Center);
        JumpFor(targets[1], 3 + SliceGame.OrderCoins(g.Chapter));
        State(g, 2);
        JumpFor(targets[1], 0);
        State(g, 2);
    }

    static void Crocodile(SliceGame g)
    {
        Check(g, !g.Input("turbo") && !g.AutoMold && g.Flow.Selected == "special", "transformation locked on entry");
        int credited = 0;
        int goal = SliceGame.OrderGoal(g.Chapter);
        for (int i = 0; i < RoadBudget && g.OrderActive && !g.Lost && !g.OrderDone; i++)
        {
            float reach = g.AutoMold || g.CanSnap ? 350 : 225;
            bool inReach = g.Enemies.Any(e => e.Health > 0 && e.World >= g.WorldX - 60 &&
                e.World <= g.WorldX + reach && Math.Abs(g.Height - e.Rise) <= 150);
            if (inReach && !g.Flash)
            {
                if (g.CanSnap) Press(g, "turbo");
                if (!g.FirstHit || g.AutoMold)
                {
                    bool transformed = g.AutoMold;
                    int before = g.Defeated;
                    Press(g, "fire");
                    if (transformed) credited += g.Defeated - before;
                    else Check(g, g.FirstHit && g.AutoMold, "first strike triggers the transformation");
                    State(g, Math.Min(goal, credited));
                }
            }
            if (!g.OrderDone) g.Tick(Frame, inReach ? 0 : 1);
        }
        State(g, goal);
    }

    static void Fog(SliceGame g)
    {
        const float ForwardShift = 315;
        const float Radius = 506;
        int goal = SliceGame.OrderGoal(g.Chapter);
        float entryX = g.WorldX;
        int openingCoins = g.Coins;
        var walkers = g.Enemies.Where(e => e.Dormant && Reachable(g, e.World)).OrderBy(e => e.World).ToArray();
        Check(g, g.Flow.Selected == "gas" && walkers.Length >= goal, "sleeping first rank and gas equipped");

        int Cloud(int direction)
        {
            for (int i = 0; i < RoadBudget && !g.Lost && g.Flash; i++) g.Tick(Frame, 0);
            int before = g.Enemies.Count(e => e.Walker && e.Rising < 0);
            Check(g, g.AimFire(g.X + 100 * direction, 520), "cast gas cloud");
            return before - g.Enemies.Count(e => e.Walker && e.Rising < 0);
        }

        Check(g, Cloud(-1) == 0 && g.Coins == openingCoins, "empty cloud does not count");
        State(g, 0);
        // Place the right edge of a backward cloud between the first two walkers.
        WalkTo(g, (walkers[0].World + walkers[1].World) / 2 - (Radius - ForwardShift));
        int partial = Cloud(-1);
        Check(g, partial > 0 && partial < goal && g.Coins == openingCoins, "partial first cloud");
        State(g, partial, missed: true);
        Check(g, Cloud(1) > 0 && g.Coins == openingCoins, "later cloud wakes more walkers without paying");
        State(g, partial, missed: true);

        Press(g, "retry");
        Check(g, g.WorldX == entryX && g.Coins == openingCoins && g.NeedFog && !g.UsedFog, "retry resets fog");
        State(g, 0);
        Check(g, Cloud(1) >= goal && g.Coins - openingCoins == SliceGame.OrderCoins(g.Chapter),
            "one cloud wakes the first rank and pays once");
        State(g, goal);
        Check(g, Cloud(1) == 0 && g.Coins - openingCoins == SliceGame.OrderCoins(g.Chapter), "repeat cloud");
        State(g, goal);
    }

    static void Defend(SliceGame g)
    {
        int initial = g.OrderMask;
        for (int i = 0; i < RoadBudget && g.OrderActive && !g.OrderDone && !g.Lost; i++)
        {
            if (g.CanHit && !g.Flash) {
                var e = g.Nearest;
                g.AimFire(e.World - g.CameraX, e.Foot - 92 * e.Scale + g.CameraLift);
            }
            g.Tick(Frame, g.WorldX < g.Goal - 180 ? 1 : 0);
        }
        Check(g, g.OrderDone && !g.Lost, "combat objective");
        Press(g,"retry");
        Check(g, g.OrderMask == initial && g.OrderProgress == 0, "combat rollback");
    }

    static void King(SliceGame g)
    {
        SliceGame.Foe Target() => g.Enemies.FirstOrDefault(e => e.Kind == LastKind.King && e.Health > 0);
        var king = Target();
        Check(g, king != null && Reachable(g, king.World), "king on the order road");
        float entryX = g.WorldX;
        int openingCoins = g.Coins;
        int goal = SliceGame.OrderGoal(g.Chapter);

        void Fight(SliceGame.Foe target, bool missed)
        {
            for (int i = 0; i < RoadBudget && g.OrderActive && !g.Lost && target.Health > 0; i++)
            {
                // Jump the ground wave and step sideways out of the falling columns.
                var wave = g.Hazards.FirstOrDefault(p => p.kind == 0 &&
                    (p.x - g.WorldX) * p.dx < 0 && Math.Abs(p.x - g.WorldX) < 155);
                if (wave != null && (g.Grounded || g.CanKick && g.Height > 86)) g.Input("jump");
                var column = g.Hazards.FirstOrDefault(p => p.kind == 1 && Math.Abs(p.x - g.WorldX) < 60);
                int axis = column == null ? 0 : column.x < entryX + 65 ? 1 : -1;

                if (!g.Flash && !g.Reloading)
                {
                    int coins = g.Coins;
                    Check(g, g.AimFire(target.World - g.CameraX, target.Foot - 90), "shoot the king");
                    if (target.Health == 0)
                    {
                        Check(g, g.Coins - coins == target.Paid + g.StyleCoins + (missed ? 0 : SliceGame.OrderCoins(g.Chapter)),
                            "king victory payout");
                        break;
                    }
                }
                g.Tick(Frame, axis);
                State(g, 0, missed);
            }
            Check(g, target.Health == 0, "king defeated");
            State(g, missed ? 0 : goal, missed);
        }

        for (int i = 0; i < RoadBudget && !g.Lost && !g.MissedOrder; i++) g.Tick(Frame, 0);
        State(g, 0, missed: true);
        Fight(king, missed: true);
        Press(g, "retry");
        State(g, 0);
        king = Target();
        Check(g, king != null && g.Coins == openingCoins && g.StyleCoins == 0 && !g.Relic(2) && g.StylePoints == 0, "retry restores king and rolls back victory coins");
        Fight(king, missed: false);
    }

    static void Stones(SliceGame g)
    {
        int goal = SliceGame.OrderGoal(g.Chapter);
        Check(g, g.Stones.Count(x => Reachable(g, x)) >= goal, "enough stones on the descent");

        int Cross(bool jump, bool ram)
        {
            float x = g.Stones.Where(stone => stone > 0).DefaultIfEmpty(0f).Min();
            Check(g, Reachable(g, x), "next stone on the descent");
            int stoneIndex = Array.IndexOf(g.Stones, x);
            WalkTo(g, x - 145);
            Check(g, g.Grounded && g.Stones[stoneIndex] == x, "approach to an untouched stone");
            if (jump) Press(g, "jump");
            if (ram) Press(g, "fire");

            int coins = g.Coins;
            for (int i = 0; i < RoadBudget && g.OrderActive && !g.Lost && g.Stones[stoneIndex] != 0; i++)
            {
                coins = g.Coins;
                g.Tick(Frame, 0);
            }
            Check(g, g.OrderActive && g.Stones[stoneIndex] == 0 && (g.Height >= 65) == jump &&
                (g.Ram > 0) == ram, $"crossing stone at {x:F0}");
            return g.Coins - coins;
        }

        Check(g, Cross(jump: false, ram: false) == 0, "ground crossing does not pay");
        State(g, 0);
        Press(g, "retry");
        Check(g, Cross(jump: true, ram: true) == 0, "ram crossing does not pay");
        State(g, 0);
        Press(g, "retry");
        State(g, 0);

        for (int progress = 1; progress <= goal; progress++)
        {
            int payout = Cross(jump: true, ram: false);
            State(g, progress);
            Check(g, payout == (progress == goal ? SliceGame.OrderCoins(g.Chapter) : 0), "stone payout");
        }
        if (g.Stones.Any(x => Reachable(g, x)))
        {
            Check(g, Cross(jump: true, ram: false) == 0, "extra stone does not pay");
            State(g, goal);
        }
    }
}
