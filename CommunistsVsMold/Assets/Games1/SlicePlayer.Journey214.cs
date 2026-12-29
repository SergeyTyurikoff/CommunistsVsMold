#if UNITY_STANDALONE_WIN && !UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Kommunisty.Games1
{
    public sealed partial class SlicePlayer
    {
        sealed partial class WindowsCheck
        {
            // Run immediately after Journey204 in the same Run branch, with the same devices.
            IEnumerator Journey214(Guid id)
            {
                var session = Session;
                var game = Game;
                Journey214Require(session.Screen == null && !session.InPractice && !session.InMatch &&
                    game.Id == "06.02" && !game.OnRoad && !game.Lost && !game.Flow.Done &&
                    game.Flow.Campaign.Items.Contains("maxim") && session.Bindings == GameSession.Defaults,
                    "expected live Journey204 handoff at 06.02 with default controls");

                string shots = Path.Combine(Application.temporaryCachePath, "Games1-" + id.ToString("N"), "journey214");
                try { Directory.CreateDirectory(shots); }
                catch (Exception error) { Journey214Require(false, $"capture directory failed ({error.GetType().Name})"); }
                Debug.Log($"G1JOURNEY214 start id={id:N} captures={shots}");
                Journey214Neutral();

                int[] lastLine = { 9, 8, 4, 5, 16, 7, 8 }; // Chapters VI–XII.
                int chapter = 6, line = 2, scenes = 0, passed = 0, captures = 0, sceneStart = 0;
                bool captureMurino=Environment.GetCommandLineArgs().Contains("-games1-murino254");
                bool murinoShot=false;
                string previous = null;
                SliceGame.Foe[] roadEnemies = null;
                var milestones = new HashSet<string>();
                var stores = new HashSet<float>();
                int water = game.Drinks, moon = game.Medkits;
                double started = Time.realtimeSinceStartupAsDouble;
                double sceneSeconds = 0;

                for (int tick = 0; tick < 24 * 1200; tick++)
                {
                    Journey214Require(ReferenceEquals(session, Session) && ReferenceEquals(game, Game) &&
                        session.Screen == null && !session.InPractice && !session.InMatch, "campaign session changed");
                    Journey214Require(!game.Lost, game.TimedOut ? "game timer expired" : "player defeated");
                    Journey214Require(Time.realtimeSinceStartupAsDouble - started < 1200, "wall-clock deadline");

                    if (game.Id != previous)
                    {
                        if(profile244&&game.Id=="12.06")player.StartCoroutine(Window244("12.06"));
                        Journey214Require(game.Chapter == chapter && game.Id == $"{chapter:00}.{line:00}",
                            $"scene order expected {chapter:00}.{line:00}, after {previous}");
                        if (Journey214NeedsClear(previous))
                        {
                            Journey214Require(roadEnemies != null && roadEnemies.Length > 0 &&
                                roadEnemies.All(foe => foe.Health <= 0), $"combat clear missing for {previous}");
                            milestones.Add(previous);
                            Debug.Log($"G1JOURNEY214 cleared scene={previous} foes={roadEnemies.Length}");
                        }
                        if (line == 1)
                        {
                            Journey214VerifyChapter(chapter - 1, milestones);
                            passed++;
                        }

                        previous = game.Id;
                        scenes++;
                        sceneStart = tick;
                        sceneSeconds = 0;
                        roadEnemies = null;
                        stores.Clear();
                        Debug.Log($"G1JOURNEY214 scene={game.Id} hp={game.Life:F1}/{game.MaxLife} " +
                            $"water={game.Drinks} moon={game.Medkits} coins={game.Coins} weapon={game.Flow.Selected}");
                        if (++line > lastLine[chapter - 6]) { chapter++; line = 1; }
                    }

                    int sceneFrames = tick - sceneStart;
                    // Profiling temporarily releases the 24 Hz capture clock. Count actual game time.
                    sceneSeconds += Time.unscaledDeltaTime;
                    Journey214Require(sceneSeconds < 150, "scene time deadline");
                    Journey214Require(!game.Flow.Done || game.Id == "12.08", "campaign ended early");
                    if (sceneFrames > 0 && sceneFrames % (24 * 15) == 0)
                        Debug.Log($"G1JOURNEY214 progress scene={game.Id} x={game.WorldX:F0}/{game.Goal:F0} " +
                            $"hp={game.Life:F1} weapon={game.Flow.Selected} foes={game.Enemies.Count(foe => foe.Health > 0)}");
                    if (game.OnRoad && roadEnemies == null)
                    {
                        roadEnemies = game.Enemies;
                        Debug.Log($"G1JOURNEY214 road={game.Id} x={game.WorldX:F0} goal={game.Goal:F0} " +
                            $"foes={roadEnemies.Length} attempt={game.Attempt}");
                    }
                    if (game.OnRoad) Journey214Require(game.Attempt == 1, "unexpected retry");
                    Journey214Observe(game, milestones);

                    if (game.Medkits != moon || game.Drinks != water)
                    {
                        Debug.Log($"G1JOURNEY214 supplies scene={game.Id} hp={game.Life:F1} " +
                            $"water={water}->{game.Drinks} moon={moon}->{game.Medkits} " +
                            $"confiscated={game.Flow.Campaign.ItemsConfiscated}");
                        moon = game.Medkits;
                        water = game.Drinks;
                    }

                    bool final = game.Id == "12.08";
                    if (final)
                    {
                        var marks = session.Draw();
                        Journey214Require(session.AtEnding && game.Flow.Done && game.Flow.Campaign.Blackout &&
                            !game.OnRoad && !game.Mounted && !game.Flow.Campaign.InChariot && !game.PanelOpen &&
                            marks.Count == 2 && marks.All(mark => mark.action == null) &&
                            marks.Any(mark => mark.text?.Contains("ПЛЕСЕНИ") == true), "final blackout card missing");
                        Journey214VerifyChapter(12, milestones);
                        passed++;
                        Journey214Require(passed == 7 && scenes == lastLine.Sum() - 1 && captures == 9,
                            $"incomplete evidence chapters={passed} scenes={scenes} frames={captures}");
                    }

                    if(captureMurino&&!murinoShot&&game.Id=="10.03"&&game.OnRoad&&game.Giant is { Hp: > 0 } giant&&
                        giant.At-game.WorldX is > 345 and < 720)
                    {
                        murinoShot=true;
                        yield return new WaitForEndOfFrame();
                        Journey214Capture(shots,0,"murino-giant");
                    }
                    string shot = Journey214Shot(game);
                    if (shot != null && milestones.Add("shot:" + shot))
                    {
                        Journey214Neutral();
                        yield return new WaitForEndOfFrame();
                        Journey214Capture(shots, ++captures, shot);
                    }
                    if (final)
                    {
                        Journey214Require(!captureMurino||murinoShot,"Murino evidence");
                        Debug.Log($"G1JOURNEY214 PASS scene={game.Id} chapters={passed}/7 scenes={scenes} " +
                            $"frames={captures} hp={game.Life:F1} wallSeconds={Time.realtimeSinceStartupAsDouble - started:F1}");
                        yield break;
                    }

                    if (game.StatsOpen)
                    {
                        string stat = game.CanRaiseStat(game.Defense) ? "defense" :
                            game.CanRaiseStat(game.Vitality) ? "vitality" : game.CanRaiseStat(game.Speed) ? "speed" : null;
                        if (stat == null)
                        {
                            yield return Press(Key.Escape);
                            Journey214Require(!game.StatsOpen, "stats did not close");
                        }
                        else
                        {
                            int points = game.Points;
                            yield return Journey214Click(stat);
                            Journey214Require(game.Points == points - 1, $"stat purchase rejected: {stat}");
                        }
                        continue;
                    }
                    if (game.StoreOpen)
                    {
                        string item = Journey214ShopItem(game);
                        if (item == null)
                        {
                            yield return Press(Key.Escape);
                            Journey214Require(!game.StoreOpen, "kiosk did not close");
                        }
                        else
                        {
                            int coins = game.Coins;
                            yield return Journey214Click(item);
                            Journey214Require(game.Coins < coins, $"purchase rejected: {item}");
                            Debug.Log($"G1JOURNEY214 bought scene={game.Id} item={item} coins={game.Coins}");
                        }
                        continue;
                    }
                    Journey214Require(!game.PanelOpen, "unexpected gameplay panel");
                    if (game.CanInspect && game.Points > 0)
                    {
                        Journey214Neutral();
                        yield return Press(Key.C);
                        Journey214Require(game.StatsOpen, "stats did not open");
                        continue;
                    }
                    if (game.StoreAvailable && !game.Reloading && game.StunLeft <= 0 && stores.Add(game.StoreWorld))
                    {
                        Journey214Neutral();
                        yield return Press(Key.B);
                        Journey214Require(game.StoreOpen, "kiosk did not open");
                        continue;
                    }

                    Journey214Input(game, tick);
                    yield return null;
                }

                Journey214Require(false, "campaign frame deadline");
            }

            static bool Journey214NeedsClear(string scene) =>
                scene is "08.02" or "08.03" or "09.02" or "09.04" or "10.08" or "11.06" or "12.06";

            static void Journey214Observe(SliceGame game, HashSet<string> milestones)
            {
                var campaign = game.Flow.Campaign;
                if (game.Id == "06.06" && campaign.TabletInHand && campaign.ItemsConfiscated)
                    milestones.Add("seizure");
                if (game.Id == "07.03" && game.AutoMold && !campaign.TabletInHand && !game.BagAvailable)
                    milestones.Add("tablet");
                if (game.Baggage && game.Stamp) milestones.Add("stamp");
                if (game.Id == "07.08" && !campaign.ItemsConfiscated && !campaign.Items.Contains("tablet") &&
                    campaign.Items.Contains("maxim") && campaign.Items.Contains("conductor")) milestones.Add("return");
                if (game.Id == "08.01" && game.OnRoad && game.UsedGust) milestones.Add("gust");
                if (game.WhiteMarch && game.OnRoad && game.UsedFog) milestones.Add("fog:" + game.Id);
                if (game.Id == "10.10" && game.LockedFace) milestones.Add("changed-face");
                if (game.Id == "10.12" && !game.LockedFace) milestones.Add("normal-face");
                if (game.Id == "10.16" && game.LockedFace) milestones.Add("locked-face");
                if (game.Mounted && campaign.InChariot) milestones.Add("chariot");
            }

            void Journey214VerifyChapter(int chapter, HashSet<string> milestones)
            {
                string[] required = chapter switch
                {
                    6 => new[] { "seizure" },
                    7 => new[] { "tablet", "stamp", "return" },
                    8 => new[] { "gust", "fog:08.02", "fog:08.03", "08.02", "08.03" },
                    9 => new[] { "09.02", "09.04" },
                    10 => new[] { "10.08", "changed-face", "normal-face", "locked-face" },
                    11 => new[] { "chariot", "11.06" },
                    12 => new[] { "12.06" },
                    _ => throw new ArgumentOutOfRangeException(nameof(chapter))
                };
                Journey214Require(required.All(milestones.Contains),
                    $"chapter {chapter} missing {string.Join(",", required.Where(step => !milestones.Contains(step)))}");
                Debug.Log($"G1JOURNEY214 chapter={chapter} PASS evidence={string.Join(",", required)}");
            }

            static string Journey214ShopItem(SliceGame game)
            {
                if (game.MoonshineUnlocked && game.Medkits == 0 && game.Coins >= game.MoonshinePrice)
                    return "buyMoon";
                if (!game.HasPrint(SliceGame.GuardPrint) && game.Coins >= game.Price(SliceGame.GuardPrint))
                    return "buyGuard";
                if (!game.HasPrint(SliceGame.PowerPrint) && game.Coins >= game.Price(SliceGame.PowerPrint))
                    return "buyPower";
                if (game.MoonshineUnlocked && game.Medkits < SliceGame.MedkitLimit && game.Coins >= game.MoonshinePrice)
                    return "buyMoon";
                if (game.Drinks < SliceGame.WaterLimit && game.Coins >= game.WaterPrice) return "buyWater";
                return null;
            }

            bool withdrawing;
            void Journey214Input(SliceGame game, int tick)
            {
                var keys = new KeyboardState();
                var pointer = new MouseState();
                bool edge = tick % 2 == 0;
                if (game.OnRoad)
                {
                    var foe = game.Nearest;
                    float ahead = foe == null ? float.PositiveInfinity : foe.World - game.WorldX;
                    int move = 1;
                    if (game.Id == "10.02" && game.RushActive)
                    {
                        if (game.WorldX >= game.Goal - 180) withdrawing = true;
                        if (game.WorldX <= game.Goal - 1500) withdrawing = false;
                        move = withdrawing ? -1 : 1;
                    }
                    if (game.Baggage && !game.Stamp && game.WorldX >= SliceGame.Luggage - 35) move = 0;
                    if (game.MedusaInReach && ahead < 470) move = 0;
                    if (game.ShawarmaFight)
                        move = foe == null ? 0 : Journey214ShawarmaMove(game, foe);
                    if (game.Duel && game.MirrorThreat) move = 0;

                    bool jump = game.Grounded && (game.Height < 0 ||
                        game.Mounted && game.Stones.Any(x => x > game.WorldX && x - game.WorldX < 200) ||
                        game.Id == "07.03" && game.FirstHit && !game.AutoMold && ahead > 0 && ahead < 130 ||
                        game.Chapter is >= 9 and <= 10 && !game.ShawarmaFight && game.RushActive && ahead > 0 && ahead < 130 ||
                        game.Hazards.Any(h => (h.kind == SliceGame.ShawarmaWave || h.kind == SliceGame.CartSkid ||
                            game.Id == "09.02" && h.kind == 0) && (game.WorldX - h.x) * h.dx > 0 &&
                            Math.Abs(h.x - game.WorldX) < 169));
                    bool slide = game.Chapter == 10 && game.CanSlide && game.Hazards.Any(h =>
                        (h.kind == 2 || h.kind == 3 || h.hoodSeed) && (game.WorldX - h.x) * h.dx > 0 &&
                        Math.Abs(h.x - game.WorldX) < 145 && h.y >= 410);
                    if (game.MirrorThreat && game.MirrorLead <= SliceGame.MirrorDodgeLead && game.Grounded)
                    {
                        jump |= game.MirrorPattern == 0;
                        slide |= game.MirrorPattern == 1 && game.CanSlide;
                    }

                    string weapon = game.WhiteMarch ? "gas" : game.Id == "08.01" ? "conductor" :
                        game.ShawarmaFight ? "maxim" : game.Duel || game.Chapter is 9 or 10 ? "mosin" : null;
                    bool equip = weapon != null && game.Flow.Selected != weapon && game.Flow.Campaign.Items.Contains(weapon);
                    float missing = game.MaxLife - game.Life;
                    bool moon = game.BagAvailable && game.MoonshineUnlocked && game.Medkits > 0 &&
                        (missing >= SliceGame.MoonshineHealing || game.Drinks == 0 && missing >= 24);
                    bool water = game.BagAvailable && game.Drinks > 0 && missing >= SliceGame.WaterHealing + game.HealBonus;

                    if (move != 0) keys.Set(move > 0 ? Key.D : Key.A, true);
                    bool dodge = jump || slide;
                    if (edge)
                    {
                        if (jump) keys.Set(Key.W, true);
                        else if (slide) keys.Set(Key.S, true);
                        else if (moon || water) keys.Set(moon ? Key.Digit2 : Key.Digit1, true);
                        else if (equip && game.CanSwitch) keys.Set(game.WhiteMarch ? Key.E : Key.Q, true);
                        else if (game.Id == "07.03" && game.CanSnap) keys.Set(Key.T, true);
                        else if (game.CanReload && game.MagazineRounds == 0) keys.Set(Key.Tab, true);
                    }

                    if (game.Mounted && foe != null && game.CartRamInRange(foe)) keys.Set(Key.F, true);
                    if (!equip && !dodge && game.Chapter == 8)
                    {
                        // Swing towards the rank, even if an enemy is crossing through the player.
                        if (edge && !game.Flash && !moon && !water) keys.Set(Key.F, true);
                    }
                    else if (!equip && !dodge && foe != null && (game.CanHit || game.ShawarmaFight))
                    {
                        float x = foe.World - game.CameraX;
                        float y = (game.Mounted && game.Id == "11.06" ? 400 : game.ShawarmaFight ? 435 :
                            game.Flow.Selected=="mosin" && foe.Kind is LastKind.Hood or LastKind.Plain ?
                                foe.Top+17*foe.Scale : foe.Foot - 92 * foe.Scale) + game.CameraLift;
                        if (x >= 0 && x < 1280 && y >= 76 && y < 622)
                        {
                            pointer = new MouseState { position = Journey214Point(x, y) }.WithButton(MouseButton.Left);
                        }
                    }
                }
                else if (game.Cinematic && tick % 12 == 0)
                    keys.Set(Key.Enter, true);

                InputSystem.QueueStateEvent(keyboard, keys);
                InputSystem.QueueStateEvent(mouse, pointer);
            }

            static int Journey214ShawarmaMove(SliceGame game, SliceGame.Foe foe)
            {
                if (SliceGame.ShawarmaColumnAttack(foe))
                {
                    int side = foe.LockedPhase == 3 ? 1 : 0;
                    float clearance = SliceGame.ShawarmaLaneWidth(foe.LockedPhase) + 10;
                    for (int lane = -side; lane <= side; lane++)
                    {
                        float center = SliceGame.ShawarmaLaneX(foe, lane);
                        float offset = game.WorldX - center;
                        if (Math.Abs(offset) > clearance) continue;
                        if (center - clearance <= game.CameraX + 220) return 1;
                        if (center + clearance >= game.Goal) return -1;
                        return offset >= 0 ? 1 : -1;
                    }
                    return 0;
                }
                return foe.World - game.WorldX > 475 ? 1 : 0;
            }

            static string Journey214Shot(SliceGame game) => game.Id switch
            {
                "06.02" => "wagon-handoff",
                "07.03" when game.AutoMold => "tablet-crowd",
                "07.06" when game.Stamp => "luggage-stamp",
                "08.03" when game.OnRoad && game.Mist > .4f => "white-walkers",
                "09.03" when game.OnRoad && game.RushActive => "palace-crowd",
                "09.04" when game.OnRoad && game.ShawarmaImpact > 0 => "shawarma",
                "10.08" when game.OnRoad && game.Hazards.Count > 0 => "mine-fight",
                "11.06" when game.Mounted && game.Ram > 0 => "chariot-ram",
                "12.06" when game.MirrorThreat => "mirror-duel",
                "12.08" => "blackout",
                _ => null
            };

            Vector2 Journey214Point(float x, float y) =>
                player.stageCenter + player.scale * new Vector2(x - 640, 360 - y);

            IEnumerator Journey214Click(string action)
            {
                var mark = Session.Draw().LastOrDefault(m => m.action == action);
                Journey214Require(mark != null, $"game button missing: {action}");
                Journey214Neutral();
                var pointer = new MouseState { position = Journey214Point(mark.x + mark.w / 2, mark.y + mark.h / 2) };
                InputSystem.QueueStateEvent(mouse, pointer);
                yield return null;
                InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, pointer);
                yield return null;
            }

            void Journey214Capture(string directory, int number, string label)
            {
                var camera = player.sceneCamera;
                var oldTarget = camera.targetTexture;
                var oldActive = RenderTexture.active;
                RenderTexture target = null;
                Texture2D image = null;
                try
                {
                    target = RenderTexture.GetTemporary(camera.pixelWidth, camera.pixelHeight, 24);
                    image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                    camera.targetTexture = target;
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    image.Apply(false);
                    var colors = image.GetRawTextureData<byte>();
                    int min = 255, max = 0;
                    for (int i = 0; i < colors.Length; i += 127)
                    {
                        min = Math.Min(min, colors[i]);
                        max = Math.Max(max, colors[i]);
                    }
                    if (max - min <= 32) throw new InvalidDataException("frame has no visible contrast");
                    string path = Path.Combine(directory, $"{number:D2}-{label}.png");
                    File.WriteAllBytes(path, image.EncodeToPNG());
                    Debug.Log($"G1JOURNEY214 capture scene={Game.Id} file={path}");
                }
                catch (Exception error)
                {
                    Journey214Require(false, $"capture {label} failed ({error.GetType().Name}): {error.Message}");
                }
                finally
                {
                    camera.targetTexture = oldTarget;
                    RenderTexture.active = oldActive;
                    if (target != null) RenderTexture.ReleaseTemporary(target);
                    if (image != null) UnityEngine.Object.Destroy(image);
                }
            }

            void Journey214Neutral()
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.QueueStateEvent(pad, new GamepadState());
            }

            void Journey214Require(bool ok, string reason)
            {
                if (ok) return;
                Journey214Neutral();
                string message = $"G1JOURNEY214 STOP {reason} scene={Game.Id} beat={Game.Beat} screen={Session.Screen ?? "play"} " +
                    $"x={Game.WorldX:F0} y={Game.Height:F0} hp={Game.Life:F1} attempt={Game.Attempt} " +
                    $"road={Game.OnRoad} panel={Game.PanelOpen} weapon={Game.Flow.Selected} foes={Game.Enemies.Count(foe => foe.Health > 0)}";
                Debug.LogError(message);
                Application.Quit(1);
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif
