#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.PointSet;
using UnityEngine;

namespace RearrangedS282
{
    // Saved worlds store only a body recipe's identity, so a recipe whose length
    // changed between versions restores at its new length while the car coupled
    // behind it spawns at its old saved place. Native RestoreCarConnections then
    // couples only within 1.5 m (and not at all across an overlap), drawing a
    // gap closed at 5 mm per physics step. Before those native connections, move
    // the saved-coupled rear group along its track to the native coupled
    // distance, as manual conversion moves an attached tender. Never fails the
    // load: an unsafe or ambiguous case is logged and left to native behaviour.
    internal static class BodyLengthLoadSeating
    {
        // Native Coupler joint points sit 0.1 m inside each coupler; the chain
        // adapts their separation to 0.2 m (tight) or 0.3 m (loose).
        internal const float JointInset = .1f, TightGap = .2f, LooseGap = .3f, Tolerance = .02f;
        internal const float SearchAlong = 2.5f, SearchLateral = .35f, ChainTolerance = .15f;
        private const int MaxGroup = 256;

        internal sealed class Result
        {
            internal bool Moved; internal float Gap, Shift; internal int Cars; internal string Skipped;
        }

        internal static bool Attached(int? state) => state == (int)ChainCouplerInteraction.State.Attached_Tight ||
            state == (int)ChainCouplerInteraction.State.Attached_Loose;
        internal static float Target(int state) => state == (int)ChainCouplerInteraction.State.Attached_Loose ? LooseGap : TightGap;
        internal static Vector3 JointPoint(Coupler c) => c.transform.position - c.transform.forward * JointInset;

        // Production entry point: every restored body car, once, before the
        // first native saved connection. savedState(car, front) is the saved
        // couplerStateF/R value.
        internal static void SeatAll(IEnumerable<TrainCar> restored, Func<TrainCar, bool, int?> savedState)
        {
            TrainCar[] cars;
            try { cars = UnityEngine.Object.FindObjectsOfType<TrainCar>(); }
            catch (Exception ex) { Main.Logger.LogException("Saved coupling seating could not list cars", ex); return; }
            foreach (var loco in restored)
            {
                if (loco == null) continue;
                try
                {
                    var result = Seat(loco, savedState, cars);
                    if (result.Moved)
                        Main.Logger.Log($"Saved coupling re-seated behind {loco.ID}: gap {result.Gap:F3} m -> native, {result.Cars} car(s) moved {result.Shift:F3} m along track.");
                    else if (result.Skipped != null)
                        Main.Logger.Warning($"Saved coupling behind {loco.ID} left to native restoration: {result.Skipped}");
                }
                catch (Exception ex) { Main.Logger.LogException("Saved coupling seating failed for " + loco.ID + "; the group was returned to its saved place and native restoration continues", ex); }
            }
        }

        // Locomotives reset to the native 2-8-2: the saved tender stands `offset` further back (+) or
        // nearer (-) than a native coupling, up to several metres. Move the locomotive to it when its
        // front is free, otherwise the group behind.
        internal static void SeatNative(IDictionary<TrainCar, float> reset, Func<TrainCar, bool, int?> savedState)
        {
            if (reset.Count == 0) return;
            try
            {
                var cars = UnityEngine.Object.FindObjectsOfType<TrainCar>();
                foreach (var entry in reset)
                    try
                    {
                        var loco = entry.Key;
                        var result = Seat(loco, savedState, cars, entry.Value);
                        if (result.Moved) Main.Logger.Log($"{loco.ID} reset to native: coupling re-seated, gap {result.Gap:F3} m, {(result.Cars == 0 ? "locomotive" : result.Cars + " car(s) behind")} moved {result.Shift:F3} m along track.");
                        else if (result.Skipped != null) Main.Logger.Warning($"{loco.ID} reset to native: its coupling was left to native restoration: {result.Skipped}");
                    }
                    catch (Exception ex) { Main.Logger.LogException("Seating failed for a locomotive reset to native; it was returned to its saved place", ex); }
            }
            catch (Exception ex) { Main.Logger.LogException("Seating the locomotives reset to native failed", ex); }
        }

        internal static Result Seat(TrainCar loco, Func<TrainCar, bool, int?> savedState, IList<TrainCar> cars)
            => Seat(loco, savedState, cars, 0f);

        private static Result Seat(TrainCar loco, Func<TrainCar, bool, int?> savedState, IList<TrainCar> cars, float offset)
        {
            var result = new Result();
            var coupler = loco.rearCoupler;
            if (coupler == null) return result;
            bool holdsChain = Attached(savedState(loco, false));
            if (coupler.IsCoupled()) { if (holdsChain) result.Skipped = "already coupled"; return result; }
            var partner = Link(coupler, savedState, cars, true, out float gap, out int chain, offset);
            if (partner == null)
            {
                if (holdsChain) result.Skipped = "no saved partner coupler found within " + SearchAlong + " m";
                return result;
            }
            result.Gap = gap;
            float shift = Target(chain) - gap;
            if (Mathf.Abs(shift) <= Tolerance) return result;
            var outward = coupler.transform.forward;
            if (offset != 0f && !loco.frontCoupler.IsCoupled() && !Attached(savedState(loco, true)) &&
                Link(loco.frontCoupler, savedState, cars, true, out _, out _) == null)
            {
                var own = PlanCar(loco, outward, -shift, out _);
                if (own != null && !Blocked(own, new HashSet<TrainCar> { loco, partner.train }))
                {
                    try { Apply(own); } catch { Revert(own); Physics.SyncTransforms(); throw; }
                    Physics.SyncTransforms();
                    result.Moved = true; result.Shift = -shift;
                    return result;
                }
            }
            var group = Group(loco, partner, savedState, cars);
            if (group == null) { result.Skipped = "saved coupled group is ambiguous or too long"; return result; }
            var plans = new List<CarPlan>();
            foreach (var car in group)
            {
                var plan = PlanCar(car, outward, shift, out string why);
                if (plan == null) { result.Skipped = why; return result; }
                plans.Add(plan);
            }
            var moving = new HashSet<TrainCar>(group) { loco };
            foreach (var plan in plans)
                if (Blocked(plan, moving)) { result.Skipped = "the track behind is occupied"; return result; }
            // All-or-nothing: if a move throws part-way, put every car already
            // touched (including the failing one) back at its saved place, so
            // native restoration sees the group exactly as it was loaded.
            var applied = new List<CarPlan>();
            try { foreach (var plan in plans) { applied.Add(plan); Apply(plan); } }
            catch
            {
                for (int i = applied.Count - 1; i >= 0; i--)
                    try { Revert(applied[i]); }
                    catch (Exception ex) { Main.Logger.LogException("Saved coupling seating could not return " + applied[i].Car.ID + " to its saved place", ex); }
                Physics.SyncTransforms();
                throw;
            }
            Physics.SyncTransforms();
            result.Moved = true; result.Shift = shift; result.Cars = group.Count;
            return result;
        }

        // The facing coupler of another car ahead of this coupler's joint point
        // along its outward axis, where the saved pair is coupled. DV saves the
        // chain on one side only: the side holding it is Attached_Tight/Loose
        // and its partner is typically Parked (3.0.9.6 save: every loco rear 8,
        // every tender front 4). Either side holding the chain couples the pair;
        // chain is that saved state. seating=true allows a stale (length-changed)
        // gap anywhere in the window; otherwise the gap must match the chain.
        private static Coupler Link(Coupler from, Func<TrainCar, bool, int?> savedState, IList<TrainCar> cars,
            bool seating, out float gap, out int chain, float offset = 0f)
        {
            gap = 0f; chain = 0; Coupler best = null; float bestScore = float.MaxValue;
            int? own = savedState(from.train, from == from.train.frontCoupler);
            var a = JointPoint(from); var outward = from.transform.forward;
            foreach (var car in cars)
            {
                if (car == null || car == from.train) continue;
                foreach (var c in new[] { car.frontCoupler, car.rearCoupler })
                {
                    if (c == null || c.IsCoupled()) continue;
                    int? other = savedState(car, c == car.frontCoupler);
                    int? held = Attached(own) ? own : Attached(other) ? other : null;
                    if (held == null) continue;
                    if (Vector3.Dot(c.transform.forward, outward) > -.8f) continue; // must face us
                    var d = JointPoint(c) - a; float s = Vector3.Dot(d, outward);
                    if (Mathf.Abs(s - offset) > SearchAlong || (d - outward * s).magnitude > SearchLateral) continue;
                    float score = Mathf.Abs(s - offset - Target(held.Value));
                    if (!seating && score > ChainTolerance) continue;
                    if (score < bestScore) { bestScore = score; best = c; gap = s; chain = held.Value; }
                }
            }
            return best;
        }

        // The partner car and every car saved-coupled beyond it, in order.
        private static List<TrainCar> Group(TrainCar loco, Coupler first, Func<TrainCar, bool, int?> savedState, IList<TrainCar> cars)
        {
            var group = new List<TrainCar>(); var seen = new HashSet<TrainCar> { loco };
            var entry = first;
            while (entry != null)
            {
                var car = entry.train;
                if (!seen.Add(car) || group.Count >= MaxGroup) return null;
                group.Add(car);
                var exit = entry == car.frontCoupler ? car.rearCoupler : car.frontCoupler;
                if (exit == null) break;
                entry = Link(exit, savedState, cars, false, out _, out _);
                if (entry != null && seen.Contains(entry.train)) return null;
            }
            return group;
        }

        private sealed class BogiePlan
        {
            internal Bogie Bogie; internal RailTrack Track; internal double Span, OldSpan; internal int Direction;
            internal Vector3 OldRail, NewRail, OldPosition; internal Quaternion OldRotation;
        }
        private sealed class CarPlan
        {
            internal TrainCar Car; internal BogiePlan[] Bogies; internal Vector3 Position, OldPosition; internal Quaternion Rotation, OldRotation, Turn;
        }

        private static CarPlan PlanCar(TrainCar car, Vector3 outward, float shift, out string why)
        {
            why = null;
            var bogies = car.Bogies;
            if (bogies == null || bogies.Length != 2) { why = car.ID + " does not have two bogies"; return null; }
            var plans = new BogiePlan[2];
            for (int i = 0; i < 2; i++)
            {
                var b = bogies[i];
                if (b == null || b.track == null || b.traveller == null || b.HasDerailed) { why = car.ID + " bogie is not on track"; return null; }
                var points = b.traveller.pointSet; double span = b.traveller.Span;
                // Probe 5 cm along the span to learn which span direction is
                // outward; within 5 cm of the track end, probe backwards instead
                // and invert. (A clamped forward probe stays ahead, so the earlier
                // unconditional flip near the end inverted a correct sign.)
                bool backwards = span + .05d > points.span;
                var probe = new PointSetTraveller(points); probe.MoveToSpan(backwards ? Math.Max(0d, span - .05d) : span + .05d);
                var here = new PointSetTraveller(points); here.MoveToSpan(span);
                int sign = Vector3.Dot((Vector3)(probe.worldPosition - here.worldPosition), outward) >= 0f ? 1 : -1;
                if (backwards) sign = -sign;
                double target = span + sign * shift;
                float localZ = car.transform.InverseTransformPoint(b.transform.position).z;
                float overhang = Mathf.Max(car.Bounds.max.z - localZ, localZ - car.Bounds.min.z) + .25f;
                if (target - overhang < 0d || target + overhang > points.span) { why = car.ID + " would cross a track end or junction"; return null; }
                var moved = new PointSetTraveller(points); moved.MoveToSpan(target);
                plans[i] = new BogiePlan { Bogie = b, Track = b.track, Span = target, OldSpan = span, Direction = (int)b.TrackDirectionSign,
                    OldRail = (Vector3)here.worldPosition + WorldMover.currentMove, NewRail = (Vector3)moved.worldPosition + WorldMover.currentMove,
                    OldPosition = b.transform.position, OldRotation = b.transform.rotation };
            }
            int front = Array.FindIndex(bogies, b => b.isFrontBogie), rear = 1 - front;
            if (front < 0) { why = car.ID + " front bogie is unavailable"; return null; }
            var oldDir = plans[front].OldRail - plans[rear].OldRail; var newDir = plans[front].NewRail - plans[rear].NewRail;
            if (oldDir.sqrMagnitude < 1e-6f || newDir.sqrMagnitude < 1e-6f) { why = car.ID + " bogie spacing is degenerate"; return null; }
            var turn = Quaternion.LookRotation(newDir) * Quaternion.Inverse(Quaternion.LookRotation(oldDir));
            var oldMid = (plans[0].OldRail + plans[1].OldRail) * .5f; var newMid = (plans[0].NewRail + plans[1].NewRail) * .5f;
            return new CarPlan { Car = car, Bogies = plans, Turn = turn,
                OldPosition = car.transform.position, OldRotation = car.transform.rotation,
                Position = newMid + turn * (car.transform.position - oldMid), Rotation = turn * car.transform.rotation };
        }

        private static bool Blocked(CarPlan plan, HashSet<TrainCar> moving)
        {
            var bounds = plan.Car.Bounds;
            float minY = Mathf.Max(.5f, bounds.min.y), maxY = bounds.max.y;
            var center = new Vector3(bounds.center.x, (minY + maxY) * .5f, bounds.center.z);
            var half = new Vector3(bounds.extents.x + .05f, (maxY - minY) * .5f, bounds.extents.z);
            foreach (var collider in Physics.OverlapBox(plan.Position + plan.Rotation * center, half, plan.Rotation, ~0, QueryTriggerInteraction.Ignore))
            {
                if (collider is TerrainCollider) continue;
                var owner = TrainCar.Resolve(collider.gameObject);
                if (owner == null || moving.Contains(owner)) continue;
                return true;
            }
            return false;
        }

        private static void Apply(CarPlan plan)
        {
            var car = plan.Car;
            car.transform.SetPositionAndRotation(plan.Position, plan.Rotation);
            if (car.rb != null) { car.rb.position = plan.Position; car.rb.rotation = plan.Rotation; car.rb.velocity = Vector3.zero; car.rb.angularVelocity = Vector3.zero; }
            foreach (var b in plan.Bogies)
            {
                b.Bogie.SetTrack(b.Track, b.Span, b.Direction);
                var position = b.NewRail + plan.Turn * (b.OldPosition - b.OldRail); var rotation = plan.Turn * b.OldRotation;
                b.Bogie.transform.SetPositionAndRotation(position, rotation);
                if (b.Bogie.rb != null) { b.Bogie.rb.position = position; b.Bogie.rb.rotation = rotation; b.Bogie.rb.velocity = Vector3.zero; b.Bogie.rb.angularVelocity = Vector3.zero; }
            }
        }

        private static void Revert(CarPlan plan)
        {
            var car = plan.Car;
            car.transform.SetPositionAndRotation(plan.OldPosition, plan.OldRotation);
            if (car.rb != null) { car.rb.position = plan.OldPosition; car.rb.rotation = plan.OldRotation; car.rb.velocity = Vector3.zero; car.rb.angularVelocity = Vector3.zero; }
            foreach (var b in plan.Bogies)
            {
                b.Bogie.SetTrack(b.Track, b.OldSpan, b.Direction);
                b.Bogie.transform.SetPositionAndRotation(b.OldPosition, b.OldRotation);
                if (b.Bogie.rb != null) { b.Bogie.rb.position = b.OldPosition; b.Bogie.rb.rotation = b.OldRotation; b.Bogie.rb.velocity = Vector3.zero; b.Bogie.rb.angularVelocity = Vector3.zero; }
            }
        }
    }
}
#endif
