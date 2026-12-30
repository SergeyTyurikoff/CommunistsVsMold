using System;
using TacticRank = Kommunisty.Games1.SliceGame.TacticRank;
using TacticPhase = Kommunisty.Games1.SliceGame.TacticPhase;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum TacticRank { None, Regular, Elite, Ring, Wave, Mark }
        internal enum TacticPhase { Pursue, Reposition, Windup, Impact }

        public sealed partial class Foe
        {
            internal TacticRank TacticRole;
            internal TacticPhase Tactic;
            internal float TacticHome, TacticTarget, TacticSpeed, TacticReady;
            internal float TacticTime, TacticLeft, TacticRight;
            internal float TacticRise;
            internal float TacticFollowUpAt;
            internal bool TacticRetreated, TacticFlanked;
            internal float EarlySkywayFallSpeed;
            internal int EarlySkywayDropSide;
            internal bool SkywayGuard, SkywayStrike;
            internal float SkywayTell, SkywayEdge, SkywayLanding;
        }

        const float TacticImpactTime = .20f;
        const float TacticFollowUpDelay = .28f;
        const float TacticGroupRange = 275f;
        const float TacticSupportGap = 126f;
        const float TacticSupportSpacing = 56f;
        internal const float SkywayDropLead = .58f, SkywayDropReach = 72f;

        void PrepareTactics()
        {
            if (!OnRoad || Arena || MustClear ||
                (!VerticalEncounter && Id is not ("02.08" or "03.01" or "03.03" or "04.01" or "04.02" or "04.03")))
                return;

            foreach (var e in Enemies)
            {
                if (e.TacticRole != TacticRank.None || e.Strain != FoeStrain.None || e.Crew ||
                    (e.Rise > 0 && !(e.FieldFoe && e.Ceiling)) ||
                    e.World < origin + 32 || e.World > TacticRoadEnd(e) ||
                    (e.FieldFoe && Id=="07.03" && e.World==640))
                    continue;

                e.TacticRole = (Id, (int)e.World) switch
                {
                    ("02.08", 13100) or ("04.01", 2100) or ("04.03", 9820) => TacticRank.Elite,
                    ("03.01", 2230) => TacticRank.Ring,
                    ("06.01", 15145) => TacticRank.Ring,
                    ("03.03", 4040) or ("06.01", 12320) => TacticRank.Wave,
                    ("04.02", 6950) or ("07.03", 9430) => TacticRank.Mark,
                    _ => e.Style <= Foe.Courier ? TacticRank.Regular : TacticRank.None
                };
                if (e.TacticRole == TacticRank.None) continue;

                e.TacticHome = e.World;
                if (e.TacticRole == TacticRank.Regular) continue;

                int extraLife = e.TacticRole == TacticRank.Elite ? 2 : 3;
                e.MaxHealth += extraLife + (Plus ? 1 : 0);
                e.Health = e.MaxHealth;
                e.Cooldown = .45f;
            }
        }

        internal int EliteBonus(Foe e)
        {
            if (e.Health > 0 || e.NoReward) return 0;
            return e.TacticRole switch
            {
                TacticRank.Elite => 2,
                TacticRank.Ring or TacticRank.Wave or TacticRank.Mark => 5,
                _ => 0
            };
        }

        // The trigger range, warning, and hit rules are shared by all ground attacks.
        internal static (float Reach, float Lead, float HeightLimit, int Damage, float Recovery, bool CanSlide)
            TacticAttack(TacticRank rank) => rank switch
            {
                TacticRank.Elite => (172f, .52f, 64f, 9, 1.65f, true),
                TacticRank.Ring => (150f, .70f, 54f, 11, 1.65f, false),
                TacticRank.Wave => (335f, .74f, 72f, 10, 1.80f, false),
                TacticRank.Mark => (320f, .78f, 110f, 10, 1.85f, false),
                _ => (94f, .33f, 58f, 6, 1.35f, true)
            };

        float TacticRoadEnd(Foe e) => e.FieldFoe ? FieldRight : goal - 72;
        float TacticMin(Foe e) => Math.Max(origin + 32, e.TacticHome - 400);
        float TacticMax(Foe e) => Math.Min(TacticRoadEnd(e), e.TacticHome + 350);
        float TacticClamp(Foe e, float target) => Math.Max(TacticMin(e), Math.Min(TacticMax(e), target));

        bool RoadWaveFoe(Foe e) => e.Wave && HordeRoad && DoubleEnabled &&
            !InVault && !RivalActive && !Exhibition && !WhiteMarch;

        void EndFieldAttack(Foe e)
        {
            if (e.FieldFoe || RoadWaveFoe(e)) e.FieldFollowUpAt = Time + .42f;
        }

        bool FieldAttackBusy(Foe e, float player)
        {
            if (!e.FieldFoe && !RoadWaveFoe(e)) return false;
            // Let committed attacks finish while dialogue or a collapse delays new attacks.
            if (e.Wave && DirectedRoad &&
                (Talking || DeepPitWarning || seenCollapses != Collapses || Time < collapseRestUntil)) return true;
            foreach (var other in Enemies)
            {
                if (other == e || (!other.FieldFoe && !RoadWaveFoe(other))) continue;
                if (other.OrbTime > 0 && !other.Returning &&
                    NearTierLane(player, other.OrbX, other.OrbX + other.OrbSpeed * other.OrbTime))
                    return true;
                if (other.WaveLeft > 0 &&
                    NearTierLane(player, other.Crest, other.Crest + other.WaveSpeed * other.WaveLeft))
                    return true;
                if (other.Health <= 0 || other.Dormant || Math.Abs(other.World - player) > 680f) continue;
                if (other.Windup > 0 || other.Slam > 0 || other.Sprint > 0 || other.StrainTime > 0 ||
                    other.PounceWindup || other.PounceFlight || other.PounceImpact > 0 ||
                    other.Tactic is (TacticPhase.Windup or TacticPhase.Impact) ||
                    (other.Crew && other.Cooldown > 0 && other.Cooldown < 1.54f) ||
                    Time < other.FieldFollowUpAt)
                    return true;
            }
            return false;
        }

        static void WalkTactic(Foe e, float target, float step)
        {
            float next = Math.Max(e.World - step, Math.Min(e.World + step, target));
            e.Travel += Math.Abs(next - e.World);
            e.World = next;
        }

        bool StepEarlySkywayFoe(Foe e, float player, float dt)
        {
            if (!EarlySkywayRoad || dt <= 0f || e.Health <= 0 || e.Kind != LastKind.Plain ||
                e.Crew || e.Dormant || e.Ceiling || e.Walker)
                return false;
            if (e.Hop > 0f || e.PounceFlight || e.DeckFalling || (e.Rise <= 0f && e.EarlySkywayFallSpeed == 0f))
            {
                e.EarlySkywayFallSpeed = 0f;
                e.EarlySkywayDropSide = 0;
                e.SkywayTell = 0f;
                e.SkywayStrike = false;
                return false;
            }

            var roofs = ActiveCanopies;
            Canopy support = null;
            foreach (var deck in roofs)
            {
                if (!deck.Solid || deck.StationBrokenAt >= 0f || deck.Height != e.Rise || !deck.Contains(e.World))
                    continue;
                support = deck;
                break;
            }

            bool walkingOff = false;
            if (support != null)
            {
                e.EarlySkywayFallSpeed = 0f;
                bool playerBelow = Height <= RoadSupport(player) || Height <= e.Rise - 24f;
                if (e.Strain == FoeStrain.Sniper || e.PounceWindup || WavePerchAttack(e, player)) return false;
                bool committed = e.SkywayGuard && e.EarlySkywayDropSide != 0;
                float distance = Math.Abs(player - e.World);
                if (e.Stagger > 0f || (!committed && (!playerBelow || distance > 825f)))
                {
                    e.EarlySkywayDropSide = 0;
                    e.SkywayTell = 0f;
                    return false;
                }
                if (e.SkywayGuard && !committed && distance > 175f) return true;

                float left = origin, right = goal - 24f;
                if (e.EarlySkywayDropSide == 0)
                {
                    // Prefer the player's side. Directly overhead, use the closer edge.
                    e.EarlySkywayDropSide = Math.Abs(player - e.World) > 24f ? Math.Sign(player - e.World) :
                        e.World - support.Left <= support.Right - e.World ? -1 : 1;
                    if (support.Left <= left) e.EarlySkywayDropSide = 1;
                    else if (support.Right >= right) e.EarlySkywayDropSide = -1;
                    CancelEarlySkywayAttack(e);
                    if (e.SkywayGuard) e.SkywayTell = SkywayDropLead * WarningScale;
                }
                e.Active = true;
                float edge = e.EarlySkywayDropSide < 0 ? Math.Max(left, support.Left - 2f) :
                    Math.Min(right, support.Right + 2f);
                if (e.SkywayGuard)
                {
                    e.SkywayEdge = edge;
                    e.SkywayLanding = SkywayLandingAt(roofs, edge, e.Rise);
                    if (e.SkywayTell > 0f)
                    {
                        e.SkywayTell = Math.Max(0f, e.SkywayTell - dt);
                        return true;
                    }
                }
                if (WalkChase(e, edge, dt) &&
                    (!e.SkywayGuard || e.World != edge && support.Contains(e.World))) return true;
                e.World = edge;
                walkingOff = true;
            }

            // A broken perch or a hop onto a destroyed deck both enter the same fall.
            if (e.EarlySkywayFallSpeed == 0f)
            {
                CancelEarlySkywayAttack(e);
                e.SkywayStrike = e.SkywayGuard && walkingOff;
                e.SkywayTell = 0f;
            }
            e.EarlySkywayDropSide = 0;
            float next = RoadHeightAt(e.Rise, e.EarlySkywayFallSpeed, dt);
            float landing = SkywayLandingAt(roofs, e.World, e.Rise);
            e.Rise = Math.Max(landing, next);
            e.EarlySkywayFallSpeed = e.Rise == landing ? 0f : e.EarlySkywayFallSpeed - RoadGravity * dt;
            if (e.Rise == landing && e.SkywayStrike)
            {
                e.SkywayStrike = false;
                e.Slam = .22f;
                e.Cooldown = 1.1f;
                if (Math.Abs(player - e.World) <= SkywayDropReach && Math.Abs(Height - landing) < 52f)
                    HurtPlayer(e, 9, true);
            }
            return true;
        }

        float SkywayLandingAt(Canopy[] roofs, float world, float rise)
        {
            float landing = RoadSupport(world);
            foreach (var deck in roofs)
                if (deck.Solid && deck.Height < rise && deck.Height > landing && deck.Contains(world))
                    landing = deck.Height;
            return landing;
        }

        static void CancelEarlySkywayAttack(Foe e)
        {
            e.Tactic = TacticPhase.Pursue;
            e.TacticTime = e.Windup = e.Sprint = e.Slam = 0f;
            e.WindingWave = false;
            e.CrossTierStrike = TierStrike.None;
            e.ChaseHasHop = false;
            e.ChaseRetry = 0f;
            if (e.PounceEnabled) e.CancelPounce();
        }

        bool StepTactics(Foe e, float player, float dt)
        {
            if (e.TacticRole == TacticRank.None) return false;
            if (e.Tactic != TacticPhase.Pursue)
            {
                ContinueTactic(e, player, dt);
                return true;
            }

            float delta = player - e.World, distance = Math.Abs(delta);
            e.Direction = delta >= 0 ? 1 : -1;
            bool regular = e.TacticRole == TacticRank.Regular;

            if (e.Rise > 0 && !e.FieldFoe)
            {
                HopTactically(e, player);
                return true;
            }
            if (distance > 660)
            {
                WalkTactic(e, e.TacticHome, 116 * dt);
                return true;
            }

            if (regular && e.Rise == 0 && TryRegroup(e, player, distance)) return true;
            if (regular && e.Rise == 0 && Time >= e.TacticReady && TryTacticManeuver(e, player, distance)) return true;
            if (!e.FieldFoe && regular && e.Style == Foe.Courier && Height >= 90 && distance > 185 &&
                HopTactically(e, player))
                return true;
            if (regular && HoldTacticSupport(e, player, distance, dt)) return true;

            var attack = TacticAttack(e.TacticRole);
            if (e.Cooldown <= 0 && distance <= attack.Reach &&
                (e.FieldFoe ? Math.Abs(Height - e.Rise) : Height) < attack.HeightLimit + 24 &&
                !FieldAttackBusy(e, player))
            {
                StartTacticAttack(e, player, attack.Reach, attack.Lead);
                return true;
            }

            float gap = attack.Reach * .56f;
            if (distance > gap && e.Rise == 0)
            {
                float speed = regular ? (e.Style == Foe.Courier ? 230 : 196) : 146;
                float target = TacticClamp(e, player - e.Direction * gap);
                WalkTactic(e, target, (speed + (distance > 310 ? 30 : 0)) * dt);
            }
            return true;
        }

        bool HopTactically(Foe e, float player)
        {
            if (!TryHop(e, player)) return false;
            if (e.HopToX >= TacticMin(e) && e.HopToX <= TacticMax(e)) return true;

            if (e.Rise > 0)
            {
                e.HopToX = e.World;
                e.HopToY = 0;
                return true;
            }
            e.Hop = 0;
            return false;
        }

        bool TacticAllyReady(Foe e) => e.TacticRole == TacticRank.Regular && e.Health > 0 &&
            e.Rise == 0 && e.Hop <= 0 && e.Tactic == TacticPhase.Pursue &&
            (!e.FieldFoe || e.FieldReadyAt >= 0 && Time >= e.FieldReadyAt && !e.Dormant) &&
            e.Stagger <= 0 && !Entering(e);

        bool HoldTacticSupport(Foe e, float player, float distance, float dt)
        {
            if (distance > TacticGroupRange + TacticSupportSpacing) return false;

            float gap = 0;
            foreach (var other in Enemies)
            {
                if (other == e || other.TacticRole != TacticRank.Regular || other.Health <= 0 ||
                    Math.Abs(other.World - player) > TacticGroupRange || Entering(other))
                    continue;
                if (other.Tactic is not (TacticPhase.Windup or TacticPhase.Impact) &&
                    Time >= other.TacticFollowUpAt)
                    continue;

                float sameSideOffset = (player - other.World) * e.Direction;
                gap = Math.Max(gap, Math.Max(TacticSupportGap, sameSideOffset + TacticSupportSpacing));
            }
            if (FieldAttackBusy(e, player) || (LateFieldCombat && PounceBlocks(player, e.World)))
                gap = Math.Max(gap, TacticSupportGap);
            if (gap == 0) return false;

            float target = TacticClamp(e, player - e.Direction * gap);
            float speed = e.Style == Foe.Courier ? 230 : 196;
            if (e.Rise == 0) WalkTactic(e, target, speed * dt);
            return true;
        }

        bool TryRegroup(Foe e, float player, float distance)
        {
            if (e.TacticRetreated || e.Health * 2 > e.MaxHealth || distance > 225) return false;
            int away = -e.Direction;
            float target = TacticClamp(e, e.World + away * 116);
            if (Math.Abs(target - e.World) < 52) return false;

            bool group = false;
            foreach (var other in Enemies)
            {
                if (other == e || other.TacticRetreated || !TacticAllyReady(other)) continue;
                float offset = (other.World - player) * away;
                if (offset <= 0 || offset > 345 || Math.Abs(other.World - e.World) > 225) continue;

                float otherTarget = TacticClamp(other, other.World + away * 116);
                if (Math.Abs(otherTarget - other.World) < 52) continue;
                other.TacticRetreated = true;
                RepositionTactically(other, otherTarget, 200);
                group = true;
            }
            if (!group) return false;

            e.TacticRetreated = true;
            RepositionTactically(e, target, 200);
            return true;
        }

        bool TryTacticManeuver(Foe e, float player, float distance)
        {
            bool charging = (Sliding || dash > 0) && distance < 145 && (e.World - WorldX) * Facing > 0;
            bool inSight = Tracking && distance < 270 && Height < 72 &&
                CursorY >= e.Top && CursorY <= e.Foot && Math.Abs(CursorX - (e.World - CameraX)) < e.Width;
            if (charging || inSight)
            {
                float dodge = TacticClamp(e, e.World - e.Direction * 92);
                if (Math.Abs(dodge - e.World) >= 44)
                {
                    RepositionTactically(e, dodge, 292);
                    return true;
                }
            }

            if (e.TacticFlanked || distance > 132 || (Height < 76 && !Sliding)) return false;
            float flank = player + e.Direction * TacticSupportGap;
            if (flank < TacticMin(e) || flank > TacticMax(e)) return false;

            // A second foe behind this one can hold the original side while this one passes.
            bool allyBehind = false;
            foreach (var other in Enemies)
            {
                if (other == e || other.TacticRole != TacticRank.Regular || other.Health <= 0 ||
                    (other.FieldFoe && (other.Dormant || other.FieldReadyAt < 0 || Time < other.FieldReadyAt))) continue;

                float ahead = (other.World - player) * e.Direction;
                if (Math.Abs(ahead) <= TacticGroupRange && !Entering(other) &&
                    (ahead > 0 || (other.Tactic == TacticPhase.Reposition &&
                        (other.TacticTarget - player) * e.Direction > 0)))
                    return false;

                float behind = (e.World - other.World) * e.Direction;
                if (behind >= 36 && behind <= TacticGroupRange && TacticAllyReady(other))
                    allyBehind = true;
            }
            if (!allyBehind) return false;

            e.TacticFlanked = true;
            RepositionTactically(e, flank, 300);
            return true;
        }

        void RepositionTactically(Foe e, float target, float speed)
        {
            e.Tactic = TacticPhase.Reposition;
            e.TacticTarget = target;
            e.TacticSpeed = speed;
            e.TacticReady = Time + 2.8f;
        }

        internal float WarningScale => Difficulty==0 ? 1.24f : 1f;
        void StartTacticAttack(Foe e, float player, float reach, float lead)
        {
            // Fixed world-space endpoints are used for both the warning and the hit.
            var (a, b) = e.TacticRole switch
            {
                TacticRank.Ring => (e.World - reach, e.World + reach),
                TacticRank.Wave => (e.World + e.Direction * 28, e.World + e.Direction * reach),
                TacticRank.Mark => (player - 88, player + 88),
                _ => (e.World - e.Direction * 46, e.World + e.Direction * reach)
            };
            e.TacticLeft = Math.Max(origin, Math.Min(a, b));
            e.TacticRight = Math.Min(e.FieldFoe ? FieldRight : goal, Math.Max(a, b));
            e.TacticRise = e.Rise;
            e.Tactic = TacticPhase.Windup;
            e.TacticTime = lead * WarningScale;
        }

        void ContinueTactic(Foe e, float player, float dt)
        {
            if (e.Tactic == TacticPhase.Reposition)
            {
                WalkTactic(e, e.TacticTarget, e.TacticSpeed * dt);
                if (e.World == e.TacticTarget) e.Tactic = TacticPhase.Pursue;
                return;
            }

            e.TacticTime = Math.Max(0, e.TacticTime - dt);
            if (e.TacticTime > 0) return;
            if (e.Tactic == TacticPhase.Impact)
            {
                e.Tactic = TacticPhase.Pursue;
                if (e.TacticRole == TacticRank.Regular)
                    e.TacticFollowUpAt = Time + TacticFollowUpDelay;
                EndFieldAttack(e);
                return;
            }

            var attack = TacticAttack(e.TacticRole);
            e.Tactic = TacticPhase.Impact;
            e.TacticTime = TacticImpactTime;
            e.Cooldown = attack.Recovery;
            bool onTier = e.FieldFoe ? e.Rise == e.TacticRise && Math.Abs(Height - e.TacticRise) < attack.HeightLimit :
                Height < attack.HeightLimit;
            if (player >= e.TacticLeft && player <= e.TacticRight && onTier)
                HurtPlayer(e, attack.Damage, attack.CanSlide);
        }
    }

    public sealed partial class SliceStage
    {
        void TacticMarks(SliceGame g, SliceGame.Foe e, float x, float bar)
        {
            if (e.TacticRole == TacticRank.None || e.Health <= 0) return;
            bool warning = e.Tactic == TacticPhase.Windup;
            bool impact = e.Tactic == TacticPhase.Impact;
            if (warning || impact) DrawTacticZone(g, e, impact);
            if (!warning && (e.TacticRole == TacticRank.Regular || Crowded(g,e))) return;

            string label = warning ? e.TacticRole switch
            {
                TacticRank.Regular => "ВЫПАД",
                TacticRank.Elite => "ПОДКАТ",
                TacticRank.Mark => "УЙДИ С МЕТКИ",
                _ => "ПРЫЖОК"
            } : e.TacticRole switch
            {
                TacticRank.Ring => "КРУГОВИК",
                TacticRank.Wave => "ВОЛНОВИК",
                TacticRank.Mark => "МЕТОЧНИК",
                _ => "ЭЛИТА"
            };
            float y = Math.Max(77-g.CameraLift,bar - (e.Windup>0 ? 48 : 22));
            Box(Math.Max(0, Math.Min(1138, x - 71)), y, 142, 20,
                warning ? Red : Black, label, 15, warning ? Cream : Gold);
        }

        void DrawTacticZone(SliceGame g, SliceGame.Foe e, bool impact)
        {
            float start = e.TacticLeft - g.CameraX, end = e.TacticRight - g.CameraX;
            float left = Math.Max(0, start), right = Math.Min(1280, end);
            if (right <= left) return;

            float fill = impact ? 1 : 1 - e.TacticTime / (SliceGame.TacticAttack(e.TacticRole).Lead*g.WarningScale);
            float y = 604 - (e.FieldFoe ? e.TacticRise : 0f);
            Box(left, y, right - left, 6, Red);
            float filled = Math.Min(right, start + (end - start) * fill) - left;
            if (filled > 0) Box(left, y + 1, filled, 4, Gold);
            if (start >= 0) Box(left, y - 8, 3, 14, impact ? Gold : Red);
            if (end <= 1280) Box(right - 3, y - 8, 3, 14, impact ? Gold : Red);
        }
    }
}
