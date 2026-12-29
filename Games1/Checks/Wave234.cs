#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Wave234(CampaignData data)
        {
            var failures = new System.Collections.Generic.List<Exception>();
            foreach (var check in new Action[] {
                () => Wave234Sniper(data),
                () => Wave234Attack(data),
                () => Wave234Arsenal(data)
            })
            {
                try { check(); }
                catch (Exception error) { failures.Add(error); }
            }
            if (failures.Count > 0) throw new AggregateException("Wave234", failures);
        }

        internal static void Wave234Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static SliceGame Wave234Road(CampaignData data, string scene, string item, float start)
        {
            var game = new SliceGame(data);
            Wave234Require(game.Flow.RestoreCheckpoint(scene, item, false, false), scene + " checkpoint");
            game.ResetStage();
            game.WorldX = start;
            game.StartRoad();
            return game;
        }

        static void Wave234Sniper(CampaignData data)
        {
            foreach (int fps in new[] { 15, 30, 60 })
            {
                float dt = 1f / fps;
                var game = Wave234Road(data, "02.08", "obrez", 9900);
                var sniper = new Foe((int)game.CameraX - 18, Foe.Spitter) { Strain = FoeStrain.Sniper };
                game.Enemies = new[] { sniper };
                game.StepSniper(sniper, game.WorldX, 378, 378, dt);
                Wave234Require(sniper.Windup == 0 && sniper.OrbTime == 0, "Off-camera sniper starts a warning");
                sniper.World = game.WorldX + 275;
                game.StepSniper(sniper, game.WorldX, -275, 275, dt);
                float mark = sniper.MarkX;
                Wave234Require(sniper.Windup > 0 &&
                    SliceStage.Compose(game, false).Any(m => m.text == "УЙДИТЕ С ЛИНИИ"), "Visible sniper warning");
                game.WorldX = sniper.World + 395;
                game.StepSniper(sniper, game.WorldX, 395, 395, dt);
                Wave234Require(sniper.Windup == 0 && sniper.OrbTime == 0, "Sniper cancels a lost sight line");
                game.WorldX = mark;
                game.StepSniper(sniper, game.WorldX, -275, 275, dt);
                Wave234Require(sniper.Windup >= .92f * game.WarningScale - .001f, "Full warning on re-entry");
                for (int i = 0; i < fps * 2 && sniper.OrbTime == 0; i++)
                    game.StepSniper(sniper, mark, -275, 275, dt);
                Wave234Require(sniper.OrbTime > 0 && sniper.MarkX == mark, "Warned release keeps its aim");
            }
            Console.WriteLine("PASS 230 sniper: warning, exit, fresh warning and locked shot at 15/30/60 fps");
        }

        static void Wave234Attack(CampaignData data)
        {
            foreach (int fps in new[] { 15, 30, 60 })
            foreach (int direction in new[] { -1, 1 })
            {
                float dt = 1f / fps;
                var game = Wave234Road(data, "04.02", "obrez", 3900);
                game.Enemies = Array.Empty<Foe>();
                game.WorldX = 5100;
                game.Facing = direction;
                game.Mutation = 3;
                var perch = new Canopy(game.WorldX + direction * 263, 140, 180);
                game.roadCanopies = new[] { perch };
                game.MushroomPack(game.WorldX, dt);
                for (int i = 0; i < fps && game.Enemies.Length == 0; i++) game.MushroomPack(game.WorldX, dt);
                Wave234Require(game.Enemies.Length >= 5, "Mutation triggers a road wave");
                float life = game.Life;
                foreach (var foe in game.Enemies)
                    for (int i = 0; i < fps && foe.Hop > 0; i++) game.EnemyStep(foe, game.WorldX, dt);
                Wave234Require(game.Life == life, "Arrival cannot damage before landing");
                var diver = game.Enemies.SingleOrDefault(e => e.PounceEnabled && e.Rise == perch.Height);
                Wave234Require(diver != null && game.Enemies.Any(e => e.Rise == 0), "Wave splits between road and deck");
                diver.Cooldown = diver.HopWait = 0;
                game.EnemyStep(diver, game.WorldX, dt);
                Wave234Require(diver.PounceWindup, "Upper attacker commits to a landing");
                var ground = game.Enemies.First(e => e.Rise == 0);
                Wave234Require(game.FieldAttackBusy(ground, game.WorldX), "Ground attack yields during the dive");
                float landing = diver.PounceX;
                for (int i = 0; i < fps * 2 && diver.PounceImpact == 0; i++)
                {
                    if (diver.PounceFlight) game.WorldX = landing - direction * 145;
                    game.EnemyStep(diver, game.WorldX, dt);
                    Wave234Require(game.Life == life && diver.PounceX == landing, "Fixed warning leaves a safe retreat");
                }
                Wave234Require(diver.PounceImpact > 0 && diver.Rise == 0, "Actual landing precedes the impact");
                for (int i = 0; i < fps; i++)
                {
                    game.Time += dt;
                    if (diver.PounceImpact > 0) game.EnemyStep(diver, game.WorldX, dt);
                }
                Wave234Require(!game.FieldAttackBusy(ground, game.WorldX), "Ground tier gets its turn after recovery");
                game.Mutation = 0;
                ground.World = game.WorldX + direction * 52;
                game.EnemyStep(ground, game.WorldX, dt);
                Wave234Require(game.Life < life, "Ground attack becomes effective after the upper attack");

                game.hitDelay = 0;
                game.WorldX = landing;
                diver.World = perch.Center;
                diver.Rise = perch.Height;
                diver.Cooldown = 0;
                game.Enemies = new[] { diver };
                life = game.Life;
                Wave234Require(game.TryStartPounce(diver, landing, Math.Abs(landing - diver.World)), "Second dive");
                for (int i = 0; i < fps * 2 && diver.PounceImpact == 0; i++)
                {
                    game.EnemyStep(diver, landing, dt);
                    if (diver.PounceImpact == 0)
                        Wave234Require(game.Life == life, "Player on the mark takes no damage in flight");
                }
                Wave234Require(diver.PounceImpact > 0 && diver.Rise == 0 && game.Life < life,
                    "Player on the mark takes damage on landing");
            }
            Console.WriteLine("PASS 230 mutation waves: two tiers, locked landing and retreat in both directions at 15/30/60 fps");
        }

        static void Wave234Arsenal(CampaignData data)
        {
            foreach (int fps in new[] { 15, 30, 60 })
            foreach (int direction in new[] { -1, 1 })
            foreach (string item in Equipment)
            {
                float dt = 1f / fps;
                var game = Wave234Road(data, "12.06", item, LastStart("12.06"));
                game.WorldX += 200;
                game.Facing = direction;
                game.roadCanopies = Array.Empty<Canopy>();
                game.Enemies[0].World = game.WorldX + 700;
                var stand = SliceStage.Wave234Pose(game);
                game.Running = true;
                for (int i = 0; i < 8; i++)
                {
                    game.Stride = i * 60;
                    SliceStage.Wave234Pose(game);
                    game.MovingBackwards = true;
                    SliceStage.Wave234Pose(game);
                    game.MovingBackwards = false;
                }
                Wave234Require(game.Input("jump"), item + " jump input");
                game.Tick(dt, 0);
                Wave234Require(!game.Grounded && game.Height > 0, item + " takeoff");
                var flight = SliceStage.Wave234Pose(game);
                Wave234Require(game.Input("fire"), item + " attack input");
                var attack = SliceStage.Wave234Pose(game);
                if (item is "conductor" or "special")
                {
                    for (int i = 0; i < (fps + 7) / 8; i++) game.Tick(dt, 0);
                    attack = SliceStage.Wave234Pose(game);
                }
                if (item != "gas")
                    Wave234Require(flight.angle != attack.angle, item + " attack pose");
                for (int i = 0; i < fps * 2; i++) game.Tick(dt, 0);
                Wave234Require(game.Grounded && game.Height == 0 && !game.Lost, item + " landing");
                var returned = SliceStage.Wave234Pose(game);
                Wave234Require(Math.Abs(stand.angle - returned.angle) < .001f &&
                    Math.Abs(stand.y - returned.y) < .01f, item + " returns to the idle pose");
            }
            var square = Wave234Road(data, "07.03", "special", 220);
            square.Mutation = 2;
            Wave234Require(SliceStage.Compose(square, false).Count(m => m.paper == "432C23") == 1,
                "Chapter VII draws one special assembly in Mushroom form");
            Console.WriteLine("PASS 229 arsenal: seven items, both facings, eight run frames, reverse, jump, attack and return at 15/30/60 fps");
        }
    }

    public sealed partial class SliceStage
    {
        internal static StageMark Wave234Pose(SliceGame game)
        {
            var stage = new SliceStage();
            stage.Fungus(game);
            if (game.Flow.Selected == "special") stage.LineFight(game);
            var body = stage.marks.First(m => m.art is "moldlenin" or "moldrun" or "moldswing" or "moldrest");
            var item = game.Flow.Selected;
            StageMark weapon = item == "special"
                ? stage.marks.Last(m => m.paper is "EA9381" || m.art == "snapjaw")
                : stage.marks.Single(m => m.art == (item == "maxim" ? "maxim" :
                    item == "conductor" ? "inspector" : item == "gas" ? "bellows" : "arms"));
            SliceGame.Wave234Require(body.flip == (game.Facing < 0) && weapon.w > 0 && weapon.h > 0 &&
                float.IsFinite(weapon.x + weapon.y + weapon.angle), item + " pose integrity");
            if (item == "special")
            {
                var hinge = stage.marks.Single(m => m.paper == "432C23");
                var root = Socket(hinge, game.Facing < 0 ? 1f : 0f, .5f);
                SliceGame.Wave234Require(Math.Abs(root.y - (612 - game.Height - 87 * game.FigureScale)) < 7 &&
                    (weapon.x + weapon.w * .5f - game.X) * game.Facing > 0, "Special root and facing");
                return weapon;
            }
            SliceGame.Wave234Require(weapon.flip == (item == "conductor" ? game.Facing > 0 : game.Facing < 0),
                item + " mirror");
            int frame = (int)(game.Stride / 60) % gait.Length;
            if (game.MovingBackwards) frame = gait.Length - 1 - frame;
            var (gx, gy) = !game.Grounded ? (2028, 122) : !game.Running ? (1477, 472) : MoldHands[frame];
            var hand = Socket(body, (gx - body.l) / (float)(body.r - body.l), (gy - body.t) / (float)(body.b - body.t));
            var (u, v) = item switch {
                "maxim" => (.11f, .30f), "gas" => (.29f, .08f), "conductor" => (.49f, .88f),
                "mosin" => (54f / 646, 134f / 217), "pistol" => (79f / 344, 136f / 228),
                _ => (79f / 562, 117f / 211)
            };
            var grip = Socket(weapon, u, v);
            SliceGame.Wave234Require(Math.Abs(hand.x - grip.x) + Math.Abs(hand.y - grip.y) < .03f, item + " grip slipped");
            if (item != "conductor")
            {
                SliceGame.Wave234Require(stage.muzzle == weapon, item + " muzzle on the weapon mark");
                var muzzle = Socket(stage.muzzle, stage.tipU, stage.tipV);
                SliceGame.Wave234Require((muzzle.x - grip.x) * game.Facing > 1 && float.IsFinite(muzzle.y),
                    item + " muzzle faces forward");
                int first = stage.marks.Count;
                if (game.ShotLeft == SliceGame.ShotDuration) stage.Shot(game);
                var marks = item == "gas" && game.Mist == SliceGame.MistDuration
                    ? stage.marks.Where(m => m.paper == MistEdge[3])
                    : stage.marks.Skip(first);
                if (game.ShotLeft == SliceGame.ShotDuration || item == "gas" && game.Mist == SliceGame.MistDuration)
                    SliceGame.Wave234Require(marks.Any(m => Math.Abs(m.x - muzzle.x) + Math.Abs(m.y - muzzle.y) < .02f),
                        item + " discharge starts at its nozzle");
            }
            return weapon;
        }
    }
}
#endif
