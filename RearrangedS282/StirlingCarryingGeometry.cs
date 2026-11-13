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

        internal static StirlingCarryingGeometry Apply(TrainCar car, Transform front, Transform rear,
            Transform frontSupport, Transform frontSupportLod, Transform rearSupport)
        {
            if (car == null || front == null || rear == null || frontSupport == null || frontSupportLod == null || rearSupport == null)
                throw new InvalidOperationException("Stirling native carrying-axle fittings are unavailable.");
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
                owner.Place(car, front, new Vector3(0f, StirlingLayout.CarryingY, StirlingLayout.FrontCarryingZ), false);
                owner.Place(car, rear, new Vector3(0f, StirlingLayout.CarryingY, StirlingLayout.RearCarryingZ), false);
                foreach (var support in new[] { frontSupport, frontSupportLod })
                {
                    var point = car.transform.InverseTransformPoint(support.position);
                    point.z += StirlingLayout.FrontCarryingZ - frontBefore;
                    owner.Place(car, support, point, false);
                }
                // The prepared rear support is already a copy of this native
                // small-wheel support. Restore its original unit proportions.
                owner.Place(car, rearSupport, new Vector3(0f, .38f, StirlingLayout.RearCarryingZ - .01f), true);
                for (int i = 0; i < capsules.Length; i++)
                {
                    var capsule = capsules[i]; var centre = capsule.center; float radius = capsule.radius, height = capsule.height;
                    owner.restore.Add(() => { if (capsule != null) { capsule.center = centre; capsule.radius = radius; capsule.height = height; } });
                    float z = i == 0 ? StirlingLayout.RearCarryingZ : StirlingLayout.FrontCarryingZ;
                    capsule.center = capsule.transform.InverseTransformPoint(car.transform.TransformPoint(new Vector3(0f, StirlingLayout.CarryingCapsuleY, z)));
                    capsule.radius = StirlingLayout.CarryingCapsuleRadius;
                    capsule.height = StirlingLayout.CarryingCapsuleHeight;
                }
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private void Place(TrainCar car, Transform part, Vector3 carPoint, bool nativeSupport)
        {
            var position = part.localPosition; var scale = part.localScale; var rotation = part.localRotation;
            bool active = part.gameObject.activeSelf;
            restore.Add(() => { if (part != null) { part.localPosition = position; part.localScale = scale; part.localRotation = rotation; part.gameObject.SetActive(active); } });
            part.position = car.transform.TransformPoint(carPoint);
            if (nativeSupport) { part.localScale = Vector3.one; part.rotation = car.transform.rotation; part.gameObject.SetActive(true); }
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
