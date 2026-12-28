#if B99_ALL_STANDARD
using System;
using System.Linq;
using System.Reflection;
using DV.Logic.Job;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    // Per-instance dimension transaction. Geometry owns moving/restoring the
    // actual anchors and collision shapes; publish only after that edit succeeds.
    // No logic-car replacement, shared definition edit or additional Harmony hook.
    internal sealed class BodyLengthDimensions
    {
        private static readonly FieldInfo DistanceCache = AccessTools.Field(typeof(TrainCar), "_interCouplerDistance");
        private static readonly FieldInfo BoundsCache = AccessTools.Field(typeof(TrainCar), "_bounds");
        private static readonly FieldInfo LogicLength = AccessTools.Field(typeof(Car), nameof(Car.length));
        // DV measures a car's length once, in world space, where it is created. Saved cars are created
        // before WorldMover.ForceMove, at raw map coordinates, so on a 67.6 km map that native value is
        // up to ~9 mm out (player report, 28 Dec 2026). The smallest body change is 109 mm.
        private const float NativeRoundingM = .02f;
        private readonly TrainCar car;
        private readonly Car logic;
        private readonly string guid;
        private readonly float originalCache, originalLogicLength;
        private readonly Bounds originalBoundsCache;
        private readonly Vector3 originalFrontAnchor, originalRearAnchor;
        internal float OriginalAnchorDistanceM { get; }
        internal bool Changed { get; private set; }

        internal BodyLengthDimensions(TrainCar car)
        {
            if (car == null || car.logicCar == null) throw new ArgumentException("An initialized logic car is required.");
            if (DistanceCache?.FieldType != typeof(float) || BoundsCache?.FieldType != typeof(Bounds) ||
                LogicLength?.FieldType != typeof(float) || LogicLength.IsStatic)
                throw new InvalidOperationException("The installed game dimension fields differ from the verified implementation.");
            this.car = car;
            logic = car.logicCar;
            guid = logic.carGuid;
            originalCache = (float)DistanceCache.GetValue(car);
            originalBoundsCache = (Bounds)BoundsCache.GetValue(car);
            originalLogicLength = logic.length;
            OriginalAnchorDistanceM = AnchorDistance();
            originalFrontAnchor = car.FrontCouplerAnchor.localPosition;
            originalRearAnchor = car.RearCouplerAnchor.localPosition;
            if (!FinitePositive(originalLogicLength)) throw new InvalidOperationException("The native logic-car length is invalid.");
            if (Mathf.Abs(originalLogicLength - OriginalAnchorDistanceM) > NativeRoundingM ||
                originalCache != 0f && (!FinitePositive(originalCache) || Mathf.Abs(originalCache - OriginalAnchorDistanceM) > NativeRoundingM))
                throw new InvalidOperationException("Restore a consistent native coupling baseline before capturing body dimensions.");
        }

        // Both ends, including the rear/tender end. Do not automatically
        // disconnect a chain/hose or recreate a joint on the player's behalf.
        internal static bool IsUncoupled(TrainCar car) => car != null && car.couplers != null && car.couplers.Length == 2 &&
            Detached(car.frontCoupler) && Detached(car.rearCoupler);

        private static bool Detached(Coupler coupler) => coupler != null && !coupler.IsCoupled() &&
            coupler.rigidCJ == null && !coupler.IsJointAdaptationActive &&
            (coupler.hoseAndCock == null || !coupler.hoseAndCock.IsHoseConnected);

        internal void RequireUncoupled()
        {
            RequireIdentity();
            if (!IsUncoupled(car)&&!BodyLengthTender.Allows(car))
                throw new InvalidOperationException("Detach both locomotive couplers and air hoses before changing or restoring body length.");
        }

        internal void Apply(float expectedDeltaM, Action editGeometry, Action rollbackGeometry)
            => RunTransaction(editGeometry, rollbackGeometry, () => Publish(expectedDeltaM));
        internal void ApplyRear(float expectedDeltaM,Action editGeometry,Action rollbackGeometry)
            => RunTransaction(editGeometry,rollbackGeometry,()=>PublishRear(expectedDeltaM));
        internal void ApplyArrangement(float bodyDelta,float pilotOffset,Action editGeometry,Action rollbackGeometry)
            => RunTransaction(editGeometry,rollbackGeometry,()=>PublishAnchored(bodyDelta+pilotOffset,true,pilotOffset));

        internal void RestoreGeometry(Action restoreGeometry, Action rollbackGeometry)
            => RunTransaction(restoreGeometry, rollbackGeometry, Restore);

        private void RunTransaction(Action edit, Action rollback, Action commit)
        {
            if (edit == null || rollback == null) throw new ArgumentNullException("Geometry edit and rollback are required.");
            RequireUncoupled(); // Refuse before the first transform/collider edit.
            float previousLength = logic.length;
            var previousFront = car.FrontCouplerAnchor.position;
            var previousRear = car.RearCouplerAnchor.position;
            float previousCache = (float)DistanceCache.GetValue(car);
            var previousBounds = (Bounds)BoundsCache.GetValue(car);
            bool previousChanged = Changed;
            try { edit(); commit(); }
            catch (Exception failure)
            {
                try
                {
                    rollback();
                    Write(previousLength, previousCache, previousBounds);
                    Changed = previousChanged;
                }
                catch (Exception restoreFailure)
                {
                    throw new AggregateException("Body-length edit and its rollback both failed.", failure, restoreFailure);
                }
                throw;
            }
            finally
            {
                ZCouplersCompatibility.AnchorMoved(car.frontCoupler, previousFront);
                ZCouplersCompatibility.AnchorMoved(car.rearCoupler, previousRear);
            }
        }

        internal void Publish(float expectedDeltaM)
            => PublishAnchored(expectedDeltaM,false);
        internal void PublishRear(float expectedDeltaM)
            => PublishAnchored(expectedDeltaM,true);
        private void PublishAnchored(float expectedDeltaM,bool rearward,float pilotOffset=0f)
        {
            RequireUncoupled();
            if (!Finite(expectedDeltaM)) throw new ArgumentException("Length change must be finite.");
            float distance = AnchorDistance();
            var front = car.FrontCouplerAnchor.localPosition;
            var rear=car.RearCouplerAnchor.localPosition;
            if(rearward ? (front-originalFrontAnchor-Vector3.forward*pilotOffset).sqrMagnitude>1e-6f||Mathf.Abs(rear.x-originalRearAnchor.x)>.001f||Mathf.Abs(rear.y-originalRearAnchor.y)>.001f :
                (rear-originalRearAnchor).sqrMagnitude>1e-6f||Mathf.Abs(front.x-originalFrontAnchor.x)>.001f||Mathf.Abs(front.y-originalFrontAnchor.y)>.001f)
                throw new InvalidOperationException("Body resizing must retain its fixed anchor and both coupling heights/alignment.");
            if (Mathf.Abs(distance - (OriginalAnchorDistanceM + expectedDeltaM)) > .001f)
                throw new InvalidOperationException("Coupler anchors do not match the requested body-length change.");
            // The native helper expects prefab paths. Awake reparents the live
            // collision root directly under the car; use its same native AABB
            // conversion on that resolved root instead of a stale prefab path.
            var collision=BodyLengthLayout.Resolve(car.transform,"[colliders]/[collision]");
            // Native boxes only: a Car Changer pilot box is an add-on, as in stock DV's own bounds.
            var boxes=collision!=null?collision.GetComponentsInChildren<BoxCollider>().Where(b=>!CruzBodyCompatibility.IsAddOn(b.transform)).ToArray():Array.Empty<BoxCollider>();
            if(boxes.Length==0)throw new InvalidOperationException("Native live collision boxes are unavailable.");
            var bounds=BoundsUtil.BoxColliderAABB(boxes[0],car.transform);
            for(int i=1;i<boxes.Length;i++)bounds.Encapsulate(BoundsUtil.BoxColliderAABB(boxes[i],car.transform));
            bounds.Encapsulate(car.FrontCouplerAnchor.localPosition);
            bounds.Encapsulate(car.RearCouplerAnchor.localPosition);
            if (!Valid(bounds.center) || !Valid(bounds.size) || !FinitePositive(bounds.size.z))
                throw new InvalidOperationException("Resized collision bounds are invalid.");
            Write(distance, distance, bounds);
            Changed = true;
        }

        // Restore geometry/anchors first. Preserve the exact original cache
        // values (including a not-yet-evaluated zero cache), not recomputed ones.
        internal void Restore()
        {
            RequireUncoupled();
            if ((car.FrontCouplerAnchor.localPosition - originalFrontAnchor).sqrMagnitude > 1e-6f ||
                (car.RearCouplerAnchor.localPosition - originalRearAnchor).sqrMagnitude > 1e-6f)
                throw new InvalidOperationException("Restore original coupler anchors before restoring native dimensions.");
            Write(originalLogicLength, originalCache, originalBoundsCache);
            Changed = false;
        }

        private void Write(float length, float cachedDistance, Bounds bounds)
        {
            RequireIdentity();
            float previousLength = logic.length;
            float previousCache = (float)DistanceCache.GetValue(car);
            var previousBounds = (Bounds)BoundsCache.GetValue(car);
            try
            {
                // The installed Car has an instance readonly field with no native
                // resize API. Reflection here is explicit and is exercised against
                // the original assembly under Unity Mono, not its publicized copy.
                LogicLength.SetValue(logic, length);
                DistanceCache.SetValue(car, cachedDistance);
                BoundsCache.SetValue(car, bounds);
                if (logic.length != length || (float)DistanceCache.GetValue(car) != cachedDistance ||
                    !((Bounds)BoundsCache.GetValue(car)).Equals(bounds))
                    throw new InvalidOperationException("Native dimensions did not retain the requested values.");
            }
            catch
            {
                LogicLength.SetValue(logic, previousLength);
                DistanceCache.SetValue(car, previousCache);
                BoundsCache.SetValue(car, previousBounds);
                throw;
            }
        }

        private void RequireIdentity()
        {
            if (car == null || !ReferenceEquals(car.logicCar, logic) || logic.carGuid != guid)
                throw new InvalidOperationException("The locomotive identity changed; its previous dimension snapshot cannot be reused.");
        }

        private float AnchorDistance()
        {
            if (car.FrontCouplerAnchor == null || car.RearCouplerAnchor == null)
                throw new InvalidOperationException("Both native coupler anchors are required.");
            // Both anchors are direct children of the unscaled car (TrainCar finds them by name). World
            // positions round to several mm far from the origin and refused correct bodies there.
            float distance = Vector3.Distance(car.FrontCouplerAnchor.localPosition, car.RearCouplerAnchor.localPosition);
            if (!FinitePositive(distance)) throw new InvalidOperationException("Native coupler anchors have invalid separation.");
            return distance;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool FinitePositive(float value) => Finite(value) && value > .001f;
        private static bool Valid(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);
    }
}
#endif
