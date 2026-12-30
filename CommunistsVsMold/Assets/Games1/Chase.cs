using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public sealed partial class Foe
        {
            public bool Pursuer;

            internal Canopy ChaseGoal, ChaseFrom;
            internal bool ChaseHasHop;
            internal float ChaseRetry, ChaseNextRangedHop;
            internal ChaseHop ChasePlan;
            internal Canopy DeckSupport;
            internal bool DeckFalling;
            internal float DeckFallSpeed;
            internal float StationFallSpeed;
        }

        internal readonly struct ChaseHop
        {
            internal readonly float Start, End;
            internal readonly Canopy Landing;
            internal float Height => Landing?.Height ?? 0f;

            internal ChaseHop(float start, float end, Canopy landing = null)
            {
                Start = start;
                End = end;
                Landing = landing;
            }
        }

        const float ChaseRise = 170f, ChaseReach = 398f, ChaseLocal = 950f;
        const float ChaseInset = 13f, ChaseSide = 56f, ChaseArc = 372f;

        // A short entry is the pack summoned around the current Mushroom run.
        // Send one courier to an existing stable shelf while the others land on the road.
        void ChooseWaveLanding(Foe e)
        {
            if (!RoadWaveFoe(e) || !Mutant || e.Style != Foe.Courier || e.HopToY != 0 || e.HopFromY < 0 ||
                Math.Abs(e.HopFromX - e.HopToX) > 120f) return;
            foreach (var other in Enemies)
                if (other != e && other.Health > 0 && other.Wave && other.PounceEnabled &&
                    (other.Hop > 0 && other.HopToY > 0 || other.Rise > 0) &&
                    Math.Abs(other.World - e.HopToX) < 510f)
                    return;

            Canopy perch = null;
            float distance = 115f;
            foreach (var deck in ActiveCanopies)
            {
                if (!deck.Solid || deck.Sweep > 0 || deck.LiftRange > 0 ||
                    deck.Height < 105f || deck.Height > 305f || deck.Center <= origin || deck.Center >= goal ||
                    (deck.Center - WorldX) * -e.Direction < 180f) continue;
                float gap = Math.Abs(deck.Center - e.HopToX);
                if (gap >= distance) continue;
                perch = deck;
                distance = gap;
            }
            if (perch == null) return;
            e.HopToX = perch.Center;
            e.HopToY = perch.Height;
            e.PounceEnabled = true;
        }

        bool WavePerchAttack(Foe e, float player)
        {
            if (!RoadWaveFoe(e) || e.Rise <= RoadSupport(e.World) || Height >= e.Rise - 52f ||
                Math.Abs(player - e.World) > (e.Style == Foe.Spitter ? 565f : PounceReach + 108f) ||
                (e.Style != Foe.Spitter && (!e.PounceEnabled || e.Rise > 345f || !WavePounceRoute(e, player)))) return false;
            foreach (var deck in ActiveCanopies)
                if (deck.Height == e.Rise && deck.Contains(e.World)) return true;
            return false;
        }

        bool StepStationPitFoe(Foe e,float player,float dt)
        {
            bool overPit=HasStationPit&&WithinStationPit(e.World);
            if((!overPit&&e.Rise<=0)||e.Crew||e.Dormant||e.Ceiling||e.Kind!=LastKind.Plain&&!(HasDeepPit&&MobileFoe(e))||e.DeckFalling)return false;
            if(e.Hop>0f||e.PounceFlight){
                e.StationFallSpeed=0f;
                return false;
            }

            float floor=RoadSupport(e.World);
            bool changed=overPit&&StationPitOpen;
            foreach(var deck in ActiveCanopies){
                changed|=deck.StationBrokenAt>=0f&&e.World>=deck.Left&&e.World<=deck.Right;
                if(deck.Height<=e.Rise&&deck.Height>floor&&deck.Contains(e.World))floor=deck.Height;
            }
            if(!changed)return false;

            if(e.Rise!=floor){
                if(e.StationFallSpeed==0f)CancelPitAttack(e);
                e.Rise=Math.Max(floor,RoadHeightAt(e.Rise,e.StationFallSpeed,dt));
                e.StationFallSpeed=e.Rise==floor?0f:e.StationFallSpeed-RoadGravity*dt;
                return true;
            }

            e.StationFallSpeed=0f;
            if(floor!=PitBottom||e.Health<=0||e.Stagger>0f||
                (WithinStationPit(player)&&Height<0f))
                return false;
            e.Active|=Math.Abs(player-e.World)<825f;
            if(!e.Active)return false;

            float right=e.FieldFoe?FieldRight:goal;
            int side=WithinStationPit(player)
                ? (e.World-PitLeft<=PitRight-e.World?-1:1)
                : (player<PitLeft?-1:1);
            if(right<=PitRight)side=-1;
            float edge=side<0?PitLeft:PitRight;

            // Cross the wall in the middle of the arc, even when starting flush
            // against it. The windup is replaced by visible steps on the floor.
            CancelPitAttack(e);
            float runUp=Math.Max(76f,Math.Min(100f,(edge-e.World)*side));
            if(WalkChase(e,edge-side*runUp,dt))return true;
            if(e.HopWait>0f){
                if(!e.Walker)e.HopWait=Math.Max(0f,e.HopWait-dt);
                return true;
            }

            float exit=PitLanding(e,player,edge,side,right);
            e.Cooldown=Math.Max(e.Cooldown,.35f);
            e.HopArc=Math.Max(ChaseArc,-PitBottom*2.7f);
            return StartChaseHop(e,new ChaseHop(e.World,exit));
        }

        void CancelPitAttack(Foe e)
        {
            if(e.Windup>0f||e.Slam>0f||e.Sprint>0f||e.PounceWindup||e.PounceImpact>0f||
                e.Tactic is TacticPhase.Windup or TacticPhase.Impact)EndFieldAttack(e);
            CancelEarlySkywayAttack(e);
        }

        float PitLanding(Foe foe,float player,float edge,int side,float right)
        {
            float selected=edge, bestRoom=-1f;
            for(int offset=64;offset<=136;offset+=36){
                float landing=Math.Max(origin,Math.Min(right,edge+side*offset));
                float room=Math.Min(60f,Math.Abs(player-landing));
                foreach(var other in Enemies){
                    if(other==foe||other.Health<=0||other.Dormant)continue;
                    float occupied=other.Hop>0f&&other.HopToY==0f?other.HopToX:other.World;
                    if(!WithinStationPit(occupied))room=Math.Min(room,Math.Abs(occupied-landing));
                }
                if(room<=bestRoom)continue;
                selected=landing;
                bestRoom=room;
                if(room>=60f)break;
            }
            return selected;
        }

        static void StepDeckFoe(Foe e, Canopy[] roofs, Canopy lift, Canopy fragile, float dt)
        {
            if (e.Health <= 0 || e.Ceiling || e.Walker || e.Crew ||
                e.Kind != LastKind.Plain && !(e.Kind == LastKind.Hood && e.Pursuer)) return;
            if (e.Hop > 0f)
            {
                e.DeckSupport = null;
                if (lift != null && e.HopToY == lift.PreviousHeight && lift.Contains(e.HopToX))
                    e.HopToY = lift.Height;
                return;
            }

            if (!e.DeckFalling)
            {
                if (lift != null && e.Rise == lift.PreviousHeight && lift.Contains(e.World))
                {
                    e.Rise = lift.Height;
                    e.DeckSupport = lift;
                    return;
                }
                bool onFragile = fragile != null && e.Rise == fragile.Height && Math.Abs(e.World - fragile.Center) <= fragile.Half;
                if (onFragile && fragile.Solid)
                {
                    e.DeckSupport = fragile;
                    return;
                }
                if (e.Rise <= 0f || (!onFragile && e.DeckSupport == null)) return;
                e.DeckSupport = null;
                e.DeckFalling = true;
                e.ChaseHasHop = false;
                e.ChaseRetry = 0f;
            }

            var landing = StepDeckFall(roofs, e.World, dt, ref e.Rise, ref e.DeckFallSpeed);
            e.DeckFalling = landing == null && e.Rise > 0f;
            if (e.DeckFalling) e.Stagger = Math.Max(e.Stagger, dt * 2f);
            else if (landing == lift || landing == fragile) e.DeckSupport = landing;
        }

        bool ChaseTier(Foe e, float player, float dt)
        {
            if (e.Rise < 0 && RoadSupport(e.World) < 0) return false;
            bool follows = e.FieldFoe ? e.TacticRole == TacticRank.Regular || e.Strain == FoeStrain.Climber :
                e.Pursuer && e.Strain == FoeStrain.None && !e.Walker;
            if (!follows || !OnRoad || Arena || string.CompareOrdinal(Id, "02.03") < 0 ||
                e.Style < 0 || e.Style > Foe.Spitter || e.Crew ||
                e.Dormant || e.Ceiling || e.Kind != LastKind.Plain && e.Kind != LastKind.Hood || Entering(e) ||
                (Id == "05.02" && Enemies.Length > 0 && e == Enemies[0]) ||
                e.TacticRole > TacticRank.Regular)
                return false;

            if (e.Health <= 0 || e.Stagger > 0 || e.Hop > 0 || e.Windup > 0 || e.Sprint > 0 ||
                e.Slam > 0 || e.Tactic != TacticPhase.Pursue)
                return false;

            var roofs = ActiveCanopies;
            float right = e.FieldFoe ? FieldRight : goal;
            Canopy support = null, target = null;
            foreach (var roof in roofs)
            {
                if (e.Rise == roof.Height && roof.Contains(e.World)) support = roof;
                // Height is from PlatformStep at player, while WorldX is still the previous position.
                if (player <= right && roof.Height <= Height && roof.Contains(player) &&
                    (target == null || roof.Height > target.Height))
                    target = roof;
            }
            // Keep the previous shelf while the player jumps across a gap.
            if (target == null && velocity > 0 && e.ChaseGoal != null && e.ChaseGoal.Solid && Height >= e.ChaseGoal.Height &&
                player >= e.ChaseGoal.Left - 145f && player <= e.ChaseGoal.Right + 145f)
                target = e.ChaseGoal;

            if (e.Rise > 0 && support == null)
                return StartChaseHop(e, new ChaseHop(e.World, e.World, ChaseBelow(roofs, e.World, e.Rise)));

            if (target == support)
            {
                e.ChaseGoal = target;
                e.ChaseFrom = support;
                e.ChaseHasHop = false;
                e.ChaseRetry = 0;
                if (support == null) return false;

                float delta = player - e.World;
                float gap = e.Style == Foe.Spitter ? 175f : 52f;
                if (Math.Abs(delta) <= gap) return false;
                float stop = Math.Max(support.Left, Math.Min(Math.Min(right, support.Right), player - Math.Sign(delta) * gap));
                return WalkChase(e, stop, dt);
            }

            if (e.ChaseGoal != target || e.ChaseFrom != support || Time >= e.ChaseRetry)
            {
                e.ChaseGoal = target;
                e.ChaseFrom = support;
                e.ChaseHasHop = target != null && Math.Abs(target.Center - e.World) <= ChaseLocal &&
                    FindChaseRoute(roofs, support, target, e.World, right, out e.ChasePlan);
                if (!e.ChaseHasHop && support != null)
                {
                    e.ChasePlan = FindChaseDrop(roofs, support, e.World, player, right);
                    e.ChaseHasHop = true;
                }
                e.ChaseRetry = Time + .24f;
            }

            if (!e.ChaseHasHop) return false;
            var hop = e.ChasePlan;
            if (hop.Landing != null && !hop.Landing.Solid)
            {
                e.ChaseHasHop = false;
                e.ChaseRetry = 0;
                return true;
            }
            if (WalkChase(e, hop.Start, dt)) return true;
            if (e.HopWait > 0) return true;
            if (e.FieldFoe && hop.Landing != null)
                foreach (var other in Enemies)
                    if (other != e && other.Health > 0 && other.Hop > 0 && other.HopToY == hop.Height &&
                        Math.Abs(other.HopToX - hop.End) < 90f)
                        return true;
            if ((hop.Landing != null && !hop.Landing.Contains(hop.End)) ||
                (((support?.LiftRange ?? 0f) > 0f || (hop.Landing?.LiftRange ?? 0f) > 0f) &&
                 (hop.Height - e.Rise > ChaseRise || !ChaseHopClear(roofs, e.Rise, hop))))
            {
                e.ChaseHasHop = false;
                e.ChaseRetry = 0f;
                return true;
            }
            if (e.Style == Foe.Spitter && hop.Height > 0 && target != null && Time < e.ChaseNextRangedHop)
                return support == null;
            return StartChaseHop(e, hop);
        }

        static bool WalkChase(Foe e, float target, float dt)
        {
            float delta = target - e.World;
            if (delta == 0) return false;
            float speed = e.Walker ? 132f : e.Style == Foe.Courier ? 286f : e.Style == Foe.Spitter ? 158f : 192f;
            e.Direction = Math.Sign(delta);
            float next = Math.Abs(delta) <= speed * dt ? target : e.World + e.Direction * speed * dt;
            e.Travel += Math.Abs(next - e.World);
            e.World = next;
            return true;
        }

        bool StartChaseHop(Foe e, ChaseHop hop)
        {
            if (hop.End != e.World) e.Direction = Math.Sign(hop.End - e.World);
            e.HopFromX = e.World;
            e.HopFromY = e.Rise;
            e.HopToX = hop.End;
            e.HopToY = hop.Height;
            e.Hop = HopDuration;
            e.ChaseHasHop = false;
            e.ChaseRetry = 0;
            if (e.Style == Foe.Spitter) e.ChaseNextRangedHop = Time + 1.65f;
            return true;
        }

        bool FindChaseRoute(Canopy[] roofs, Canopy support, Canopy target, float position, float right, out ChaseHop hop)
        {
            // Count hops back from the target. An approach on foot is only needed for the first hop.
            Span<int> distance = stackalloc int[roofs.Length];
            Span<int> queue = stackalloc int[roofs.Length];
            distance.Fill(-1);
            int targetIndex = Array.IndexOf(roofs, target);
            distance[targetIndex] = 0;
            queue[0] = targetIndex;
            int count = 1, bestDistance = int.MaxValue;
            float bestCost = float.PositiveInfinity;
            hop = default;
            for (int head = 0; head < count; head++)
            {
                int index = queue[head];
                int hops = distance[index];
                if (hops > bestDistance) break;
                var landing = roofs[index];
                if (FindChaseLink(roofs, support, landing, position, right, out var first, out float cost) &&
                    cost < bestCost)
                {
                    hop = first;
                    bestDistance = hops;
                    bestCost = cost;
                }
                if (hops >= bestDistance) continue;

                for (int i = 0; i < roofs.Length; i++)
                {
                    var from = roofs[i];
                    if (distance[i] >= 0 || from == support || Math.Abs(from.Center - target.Center) > ChaseLocal ||
                        !FindChaseLink(roofs, from, landing, from.Center, right, out _, out _))
                        continue;
                    queue[count++] = i;
                    distance[i] = hops + 1;
                }
            }
            return bestDistance != int.MaxValue;
        }

        bool FindChaseLink(Canopy[] roofs, Canopy from, Canopy to, float position, float boundary,
            out ChaseHop hop, out float cost)
        {
            hop = default;
            cost = float.PositiveInfinity;
            float height = from?.Height ?? 0;
            if (from == to || !to.Solid || (from != null && !from.Solid) || to.Height - height > ChaseRise) return false;
            float left = Math.Max(origin, to.Left);
            float right = Math.Min(boundary, to.Right);
            if (left > right) return false;
            float inset = Math.Min(ChaseInset, (right - left) * .5f);
            float startLeft = Math.Max(origin, from?.Left ?? origin);
            float startRight = Math.Min(boundary, from?.Right ?? boundary);

            for (int i = 0; i < 3; i++)
            {
                float end = i == 0 ? left + inset : i == 1 ? right - inset : (left + right) * .5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float near = end + side * ChaseSide;
                    if (from == null)
                        near = side < 0 ? Math.Min(near, to.Left - 22f) : Math.Max(near, to.Right + 22f);
                    float far = end + side * ChaseReach;
                    float min = Math.Max(startLeft, side < 0 ? far : near);
                    float max = Math.Min(startRight, side < 0 ? near : far);
                    if (min > max) continue;
                    float nearest = Math.Max(min, Math.Min(max, position));
                    for (int launch = 0; launch < 3; launch++)
                    {
                        float start = launch == 0 ? nearest : launch == 1 ? min : max;
                        if (launch != 0 && start == nearest) continue;
                        float score = Math.Abs(position - start) + .28f * Math.Abs(end - start);
                        var candidate = new ChaseHop(start, end, to);
                        if (score >= cost || !ChaseHopClear(roofs, height, candidate)) continue;
                        cost = score;
                        hop = candidate;
                    }
                }
            }
            return cost < float.PositiveInfinity;
        }

        ChaseHop FindChaseDrop(Canopy[] roofs, Canopy from, float position, float player, float right)
        {
            ChaseHop best = default;
            float cost = float.PositiveInfinity;
            for (int side = -1; side <= 1; side += 2)
            {
                float start = side < 0 ? from.Left : from.Right;
                if (start < origin || start > right) continue;
                for (int reach = 96; reach <= 336; reach += 120)
                {
                    float end = Math.Max(origin, Math.Min(right, start + side * reach));
                    if (end == start) continue;
                    var drop = new ChaseHop(start, end);
                    float score = Math.Abs(start - position) + .7f * Math.Abs(end - player) + .2f * reach;
                    if (score >= cost || !ChaseHopClear(roofs, from.Height, drop)) continue;
                    cost = score;
                    best = drop;
                }
            }
            if (cost < float.PositiveInfinity) return best;

            foreach (var lower in roofs)
            {
                if (lower.Height >= from.Height ||
                    !FindChaseLink(roofs, from, lower, position, right, out var hop, out float approach))
                    continue;
                float score = approach + .7f * Math.Abs(hop.End - player) + lower.Height;
                if (score >= cost) continue;
                cost = score;
                best = hop;
            }
            // With both edges blocked, drop through the current one-way support.
            return cost < float.PositiveInfinity ? best :
                new ChaseHop(position, position, ChaseBelow(roofs, position, from.Height));
        }

        static Canopy ChaseBelow(Canopy[] roofs, float x, float height)
        {
            Canopy below = null;
            foreach (var roof in roofs)
                if (roof.Height < height && roof.Contains(x) && (below == null || roof.Height > below.Height))
                    below = roof;
            return below;
        }

        static bool ChaseHopClear(Canopy[] roofs, float height, ChaseHop hop, float arc = ChaseArc)
        {
            // Descending intersections of the same parabola used by EnemyStep.
            float slope = arc + hop.Height - height;
            foreach (var roof in roofs)
            {
                if (!roof.Solid || roof.Height <= hop.Height || Math.Max(hop.Start, hop.End) < roof.Left ||
                    Math.Min(hop.Start, hop.End) > roof.Right) continue;
                float discriminant = slope * slope + 4f * arc * (height - roof.Height);
                if (discriminant <= 0) continue;
                float t = (slope + (float)Math.Sqrt(discriminant)) / (2f * arc);
                if (t > 0 && t < 1 && roof.Contains(hop.Start + (hop.End - hop.Start) * t))
                    return false;
            }
            return true;
        }
    }
}
