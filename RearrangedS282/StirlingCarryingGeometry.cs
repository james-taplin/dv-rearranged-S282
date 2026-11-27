#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Same native axle-transform relocation as the other arrangements. The
    // caller rebuilds Bogie.AxleInfo through the existing conversion sequence;
    // neither bogie rigidbody/pivot nor the locomotive couplings move.
    internal sealed class StirlingCarryingGeometry : IDisposable
    {
        private readonly List<Action> restore = new List<Action>();
        private bool disposed;

        // bogieRear (with its two supports) is given only for the 4-2-2: the native second lead axle
        // that ShowProper4LeadingWheels activated becomes the bogie's rear axle.
        // Overloads, not optional parameters: fixtures resolve Apply reflectively by parameter count.
        internal static StirlingCarryingGeometry Apply(TrainCar car, Transform front, Transform rear, Transform smallRear,
            Transform frontSupport, Transform frontSupportLod, Transform rearSupport)
            => Apply(car, front, rear, smallRear, frontSupport, frontSupportLod, rearSupport, null, null, null);
        internal static StirlingCarryingGeometry Apply(TrainCar car, Transform front, Transform rear, Transform smallRear,
            Transform frontSupport, Transform frontSupportLod, Transform rearSupport,
            Transform bogieRear, Transform bogieRearSupport, Transform bogieRearSupportLod)
        {
            if (car == null || front == null || rear == null || smallRear == null || frontSupport == null || frontSupportLod == null || rearSupport == null)
                throw new InvalidOperationException("Stirling native carrying-axle fittings are unavailable.");
            bool bogie = bogieRear != null;
            if (bogie && (bogieRearSupport == null || bogieRearSupportLod == null || !bogieRear.gameObject.activeInHierarchy))
                throw new InvalidOperationException("The 4-2-2 lead bogie's native second axle and supports are unavailable.");
            var group = BodyLengthLayout.Resolve(car.transform, "[colliders]/[bogies]");
            var capsules = group != null ? group.GetComponents<CapsuleCollider>() : Array.Empty<CapsuleCollider>();
            if (capsules.Length != 2 || capsules.Any(c => c.direction != 0))
                throw new InvalidOperationException("Expected the two native S282 X-axis bogie capsules.");
            capsules = capsules.OrderBy(c => car.transform.InverseTransformPoint(c.transform.TransformPoint(c.center)).z).ToArray();
            if (Mathf.Abs(capsules[1].radius - .33f) > .001f || Mathf.Abs(capsules[1].height - 2.13f) > .001f ||
                Mathf.Abs(capsules[0].radius - .56f) > .001f || Mathf.Abs(capsules[0].height - 2.34f) > .001f)
                throw new InvalidOperationException("Native bogie capsule dimensions differ from the measured S282 baseline.");
            foreach (var capsule in capsules)
            {
                var frame = car.transform.worldToLocalMatrix * capsule.transform.localToWorldMatrix;
                if ((frame.MultiplyVector(Vector3.right) - Vector3.right).sqrMagnitude > 1e-6f ||
                    (frame.MultiplyVector(Vector3.up) - Vector3.up).sqrMagnitude > 1e-6f ||
                    (frame.MultiplyVector(Vector3.forward) - Vector3.forward).sqrMagnitude > 1e-6f)
                    throw new InvalidOperationException("Native bogie capsule frame is not the measured unscaled car frame.");
            }
            var owner = new StirlingCarryingGeometry();
            try
            {
                float frontBefore = car.transform.InverseTransformPoint(front.position).z;
                float bogieRearBefore = bogie ? car.transform.InverseTransformPoint(bogieRear.position).z : 0f;
                float frontZ = bogie ? StirlingLayout.BogieFrontZ : StirlingLayout.FrontCarryingZ;
                // Rear: the native trailing axle (spoked wheel) replaces the small-wheel copy.
                owner.SetActive(smallRear, false);
                owner.SetActive(rear, true);
                owner.Place(car, front, new Vector3(0f, StirlingLayout.FrontCarryingY, frontZ), false);
                if (bogie) owner.Place(car, bogieRear, new Vector3(0f, StirlingLayout.FrontCarryingY, StirlingLayout.BogieRearZ), false);
                owner.Place(car, rear, new Vector3(0f, StirlingLayout.RearCarryingY, StirlingLayout.RearCarryingZ), false);
                // Front: the native lead axle keeps its physics role and rotater; it draws the
                // trailing wheel's renderers at 80% of the presented rear size.
                owner.DressFront(car, front, rear);
                if (bogie) owner.DressFront(car, bogieRear, rear);
                float frontRise = StirlingLayout.FrontCarryingY - .36f, frontScale = StirlingLayout.FrontCarryingRadius / .355f;
                // Each native support keeps its own offset from the axle it carries.
                var supports = new List<(Transform Support, float Shift)> { (frontSupport, frontZ - frontBefore), (frontSupportLod, frontZ - frontBefore) };
                if (bogie) { supports.Add((bogieRearSupport, StirlingLayout.BogieRearZ - bogieRearBefore)); supports.Add((bogieRearSupportLod, StirlingLayout.BogieRearZ - bogieRearBefore)); }
                foreach (var (support, shift) in supports)
                {
                    var point = car.transform.InverseTransformPoint(support.position);
                    point.z += shift; point.y += frontRise;
                    owner.Place(car, support, point, false, frontScale);
                }
                // The prepared rear support is a copy of the native small-wheel support,
                // scaled to the larger trailing wheel.
                float rearScale = StirlingLayout.RearCarryingRadius / .355f;
                owner.Place(car, rearSupport, new Vector3(0f, StirlingLayout.RearCarryingY + .02f * rearScale, StirlingLayout.RearCarryingZ - .01f), true, rearScale);
                for (int i = 0; i < capsules.Length; i++)
                {
                    // The front capsule stays at FrontCarryingZ: the 4-2-2 bogie's centre, as the Easy Rider
                    // centres its capsules on its bogie pivots.
                    var capsule = capsules[i]; var centre = capsule.center; float radius = capsule.radius, height = capsule.height;
                    owner.restore.Add(() => { if (capsule != null) { capsule.center = centre; capsule.radius = radius; capsule.height = height; } });
                    bool rearCapsule = i == 0;
                    float z = rearCapsule ? StirlingLayout.RearCarryingZ : StirlingLayout.FrontCarryingZ;
                    float y = rearCapsule ? StirlingLayout.RearCarryingY : StirlingLayout.FrontCarryingY;
                    capsule.center = capsule.transform.InverseTransformPoint(car.transform.TransformPoint(new Vector3(0f, y, z)));
                    capsule.radius = rearCapsule ? StirlingLayout.RearCapsuleRadius : StirlingLayout.FrontCapsuleRadius;
                    capsule.height = StirlingLayout.CarryingCapsuleHeight;
                }
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private void Place(TrainCar car, Transform part, Vector3 carPoint, bool nativeSupport, float scale = 1f)
        {
            var position = part.localPosition; var oldScale = part.localScale; var rotation = part.localRotation;
            bool active = part.gameObject.activeSelf;
            restore.Add(() => { if (part != null) { part.localPosition = position; part.localScale = oldScale; part.localRotation = rotation; part.gameObject.SetActive(active); } });
            part.position = car.transform.TransformPoint(carPoint);
            if (nativeSupport) { part.localScale = Vector3.one * scale; part.rotation = car.transform.rotation; part.gameObject.SetActive(true); }
            else if (scale != 1f) part.localScale = new Vector3(oldScale.x, oldScale.y * scale, oldScale.z * scale);
        }

        private void SetActive(Transform part, bool value)
        {
            bool active = part.gameObject.activeSelf;
            restore.Add(() => { if (part != null) part.gameObject.SetActive(active); });
            part.gameObject.SetActive(value);
        }

        // Hide the lead axle's own wheel renderers and draw clones of the trailing
        // axle's (spoked) renderers in their place, sized to the front radius. The
        // lead axle's rotater turns them at their presented radius.
        private void DressFront(TrainCar car, Transform front, Transform trailing)
        {
            foreach (Transform child in front)
                if (child.GetComponentInChildren<Renderer>(true) != null) SetActive(child, false);
            var clones = new List<GameObject>();
            foreach (Transform child in trailing)
            {
                if (child.GetComponentInChildren<Renderer>(true) == null) continue;
                var clone = UnityEngine.Object.Instantiate(child.gameObject, front, false);
                clone.name = child.name + " [Stirling front]"; clone.SetActive(true); clones.Add(clone);
            }
            if (clones.Count == 0) throw new InvalidOperationException("The native S282 trailing wheel renderers are unavailable.");
            restore.Add(() => { foreach (var clone in clones) if (clone != null) { clone.SetActive(false); UnityEngine.Object.Destroy(clone); } });
            var scale = front.localScale;
            restore.Add(() => { if (front != null) front.localScale = scale; });
            float k = StirlingLayout.FrontCarryingRadius / StirlingLayout.NativeTrailingRadius;
            front.localScale = new Vector3(scale.x, k, k);
            var rotation = car.transform.Find("[wheel rotation]");
            foreach (var rotater in rotation != null ? rotation.GetComponents<DV.Wheels.WheelRotationViaCode>() : Array.Empty<DV.Wheels.WheelRotationViaCode>())
            {
                if (rotater.transformsToRotate == null || !rotater.transformsToRotate.Contains(front)) continue;
                float radius = rotater.wheelRadius;
                restore.Add(() => { if (rotater != null) rotater.wheelRadius = radius; });
                rotater.wheelRadius = StirlingLayout.FrontCarryingRadius;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            for (int i = restore.Count - 1; i >= 0; i--) restore[i]();
            restore.Clear();
        }
    }
}
#endif
