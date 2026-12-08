#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    // James, 8 Dec 2026: during structural sweeps one or two layouts showed their info boards floating
    // mid-boiler. Every placement moved the anchors relative to wherever they were, and the body/Stirling
    // presentations restored them to the position captured at that moment (already raised), so a later
    // raise stacked on a stale one. Each placement now writes an absolute car-space position derived
    // from the native anchor, and restores go back to the native anchor itself, never a captured pose.
    internal static class PlateAnchors
    {
        // Native number plates on the outer face of each reservoir ([car plate anchor1/2]).
        internal const float NativeX = 1.004f, NativeY = 1.995f, NativeZ = 7.946f;
        internal static readonly string[] Names = { "[car plate anchor1]", "[car plate anchor2]" };

        internal static float Side(Transform car, Transform anchor) =>
            car.InverseTransformPoint(anchor.position).x < 0f ? -1f : 1f;

        internal static Vector3 Native(float side) => new Vector3(side * NativeX, NativeY, NativeZ);

        internal static Vector3 Current(Transform car, Transform anchor) => car.InverseTransformPoint(anchor.position);

        internal static void Set(Transform car, Transform anchor, Vector3 carPoint) => anchor.position = car.TransformPoint(carPoint);

        internal static void RestoreNative(Transform car, Transform anchor)
        {
            if (car != null && anchor != null) Set(car, anchor, Native(Side(car, anchor)));
        }
    }
}
#endif
