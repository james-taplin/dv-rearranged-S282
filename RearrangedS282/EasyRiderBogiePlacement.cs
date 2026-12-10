#if B99_ALL_STANDARD
using System;
using DV.PointSet;
using UnityEngine;

namespace RearrangedS282
{
    // Move the two existing native rail supports. Their save slots, joints,
    // traction routing and rail followers remain owned by the game.
    internal sealed class EasyRiderBogiePlacement : MonoBehaviour
    {
        internal const float FrontPivotZ = 7.73f, RearPivotZ = -.88f;
        private float stockFrontZ, stockRearZ;
        internal static bool IsSelected(int id) => id == (int)WheelArrangementType.s686;

        internal static bool OwnsJoint(TrainCar car, Joint joint) =>
            car.GetComponent<EasyRiderBogiePlacement>() != null && joint.GetComponent<Bogie>() != null;

        internal static Action Prepare(TrainCar car, bool inspection, bool useSavedSpans = false, bool pooling = false)
            => PrepareAt(car, inspection ? (float?)FrontPivotZ : null, RearPivotZ, useSavedSpans, pooling);

        internal static Action PrepareForArrangement(TrainCar car, int id, bool useSavedSpans = false)
        {
#if B99_TURBINE_TRIAL
            if (id == (int)WheelArrangementType.s686Turbine)
                return PrepareAt(car, 9.51f, -.68f, useSavedSpans, false);
#endif
            return Prepare(car, IsSelected(id), useSavedSpans);
        }

        internal static bool UsesMovedPivots(int id) => IsSelected(id)
#if B99_TURBINE_TRIAL
            || id == (int)WheelArrangementType.s686Turbine
#endif
            ;

        private static Action PrepareAt(TrainCar car, float? frontTarget, float rearTarget, bool useSavedSpans, bool pooling)
        {
            var owner = car.GetComponent<EasyRiderBogiePlacement>();
            if (!frontTarget.HasValue && owner == null) return null;
            if (car.Bogies?.Length != 2 || car.FrontBogie == null || car.RearBogie == null || car.FrontBogie == car.RearBogie)
                throw new InvalidOperationException("Easy Rider requires the two native S282 rail supports.");
            var front = car.FrontBogie;
            var rear = car.RearBogie;
            float stockFront = owner != null ? owner.stockFrontZ : front.startingLocalPosition.z;
            float stockRear = owner != null ? owner.stockRearZ : rear.startingLocalPosition.z;
            float frontZ = frontTarget ?? stockFront, rearZ = frontTarget.HasValue ? rearTarget : stockRear;
            if (Mathf.Abs(front.startingLocalPosition.z - frontZ) < .001f &&
                Mathf.Abs(rear.startingLocalPosition.z - rearZ) < .001f) return null;

            var first = new Move(car, front, frontZ, useSavedSpans, pooling);
            var second = new Move(car, rear, rearZ, useSavedSpans, pooling);
            return () =>
            {
                if (owner == null)
                {
                    owner = car.gameObject.AddComponent<EasyRiderBogiePlacement>();
                    owner.stockFrontZ = stockFront;
                    owner.stockRearZ = stockRear;
                }
                try { first.Apply(); second.Apply(); }
                catch
                {
                    try { second.Restore(); } finally { first.Restore(); }
                    throw;
                }
            };
        }

        private sealed class Move
        {
            private readonly Bogie bogie;
            private readonly Transform part;
            private readonly ConfigurableJoint joint;
            private readonly Vector3 oldStart, oldInitial, oldJoint, oldPosition;
            private readonly Quaternion oldRotation;
            private readonly RailTrack oldTrack, track;
            private readonly double oldSpan, span;
            private readonly int oldDirection;
            private readonly Vector3 start, position;
            private readonly Quaternion rotation;
            private readonly int direction;
            private bool applied;

            internal Move(TrainCar car, Bogie bogie, float z, bool saved, bool pooling)
            {
                this.bogie = bogie;
                part = bogie.transform;
                joint = bogie.GetComponent<ConfigurableJoint>();
                oldStart = bogie.startingLocalPosition;
                oldInitial = bogie.initialConnectedAnchor;
                oldJoint = joint != null ? joint.connectedAnchor : Vector3.zero;
                oldPosition = part.position;
                oldRotation = part.rotation;
                oldTrack = bogie.track;
                oldSpan = bogie.traveller?.Span ?? 0;
                oldDirection = (int)bogie.TrackDirectionSign;
                start = new Vector3(oldStart.x, oldStart.y, z);
                position = part.parent.TransformPoint(start);
                rotation = part.parent.rotation * bogie.startingLocalRotation;

                // The saved spans already point at the inspection pivots.
                // Set their rest pose before native Start binds the joints.
                if (pooling || (saved && joint == null) || (saved && oldTrack == null)) return;
                if (saved)
                {
                    track = oldTrack;
                    span = oldSpan;
                }
                else
                {
                    if (oldTrack == null) throw new InvalidOperationException("Seat both S282 bogies on the rails before changing their pivots.");
                    var near = Project(bogie, position, car.transform.up, out var firstTrack, out double firstSpan, out _);
                    var other = bogie == car.FrontBogie ? car.RearBogie : car.FrontBogie;
                    var far = Project(other, position, car.transform.up, out var secondTrack, out double secondSpan, out _);
                    if (Mathf.Min(near, far) > .25f * .25f)
                        throw new InvalidOperationException("Use clear, gently curved track to seat the Easy Rider's bogie pivots.");
                    bool useNear = near <= far;
                    track = useNear ? firstTrack : secondTrack;
                    span = useNear ? firstSpan : secondSpan;
                }
                var follower = new PointSetTraveller(track.GetKinkedPointSet());
                follower.MoveToSpan(span);
                position = (Vector3)follower.worldPosition + WorldMover.currentMove;
                direction = Vector3.Dot(follower.worldForward, car.transform.forward) >= 0 ? 1 : -1;
                rotation = Quaternion.LookRotation(follower.worldForward * direction, follower.worldUp);
            }

            internal void Apply()
            {
                applied = true;
                bogie.startingLocalPosition = start;
                if (joint != null)
                {
                    var shift = Vector3.forward * (start.z - oldStart.z);
                    bogie.initialConnectedAnchor = oldInitial + shift;
                    joint.connectedAnchor = oldJoint + shift;
                }
                if (track != null) bogie.SetTrack(track, span, direction);
                Place(position, rotation);
            }

            internal void Restore()
            {
                if (!applied) return;
                bogie.startingLocalPosition = oldStart;
                if (joint != null)
                {
                    bogie.initialConnectedAnchor = oldInitial;
                    joint.connectedAnchor = oldJoint;
                }
                if (oldTrack != null) bogie.SetTrack(oldTrack, oldSpan, oldDirection);
                Place(oldPosition, oldRotation);
            }

            private void Place(Vector3 pos, Quaternion rot)
            {
                part.SetPositionAndRotation(pos, rot);
                if (bogie.rb != null) { bogie.rb.position = pos; bogie.rb.rotation = rot; }
                bogie.PreventSlopePositionHolding();
            }
        }

        // At a section end, look along the same connected branch the native
        // bogie uses. The end singles reach it before their reference bogies.
        internal static float Project(Bogie bogie, Vector3 world, Vector3 up, out RailTrack track, out double span, out Vector3 rail)
        {
            track = bogie != null ? bogie.track : null;
            span = 0;
            rail = world;
            var traveller = bogie?.traveller;
            if (track == null || traveller?.pointSet?.points == null) return float.PositiveInfinity;
            var points = traveller.pointSet.points;
            Vector3 at = world - WorldMover.currentMove;
            float best = ProjectPoints(points, traveller.curPoint.index, at, up, out span, out var closest);
            var branch = span <= .001 ? track.GetInBranch() :
                         span >= traveller.pointSet.span - .001 ? track.GetOutBranch() : null;
            var next = branch?.track;
            var nextPoints = next != null ? next.GetKinkedPointSet()?.points : null;
            if (nextPoints != null)
            {
                int end = branch.first ? 0 : nextPoints.Length - 1;
                float connected = ProjectPoints(nextPoints, end, at, up, out double connectedSpan, out var connectedPoint);
                if (connected < best)
                {
                    track = next;
                    span = connectedSpan;
                    closest = connectedPoint;
                    best = connected;
                }
            }
            if (!float.IsPositiveInfinity(best)) rail = closest + WorldMover.currentMove;
            return best;
        }

        private static float ProjectPoints(EquiPointSet.Point[] points, int middle, Vector3 at, Vector3 up,
            out double span, out Vector3 rail)
        {
            span = 0;
            rail = at;
            float best = float.PositiveInfinity;
            // Reach at least 12 m of track either way (carrying axles stand up to ~8 m from their bogie),
            // and never fewer than the original 48 points.
            double spacing = points.Length > 1 ? (points[points.Length - 1].span - points[0].span) / (points.Length - 1) : 1.0;
            int window = Math.Min(2000, Math.Max(48, (int)Math.Ceiling(12.0 / Math.Max(spacing, .01))));
            for (int i = Math.Max(0, middle - window); i < Math.Min(points.Length - 1, middle + window); i++)
            {
                var a = (Vector3)points[i].position;
                var v = Vector3.ProjectOnPlane((Vector3)points[i + 1].position - a, up);
                float length = v.sqrMagnitude;
                if (length < 1e-8f) continue;
                var from = Vector3.ProjectOnPlane(at - a, up);
                float t = Mathf.Clamp01(Vector3.Dot(from, v) / length);
                float distance = (from - t * v).sqrMagnitude;
                if (distance >= best) continue;
                span = points[i].span + t * (points[i + 1].span - points[i].span);
                rail = Vector3.LerpUnclamped(a, (Vector3)points[i + 1].position, t);
                best = distance;
            }
            return best;
        }
    }
}
#endif
