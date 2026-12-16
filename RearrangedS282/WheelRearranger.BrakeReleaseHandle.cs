#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    // James, 3 Dec 2026 (3.1.2): the external brake cylinder release handle
    // (Interactables/BrakeCylinderRelease-OverrideSteamer, a native ButtonBase driving
    // BrakeCylinderReleaseButtonFeeder) stayed at its stock place behind the right cylinder
    // while the running gear moved, so on rearranged locomotives it clipped a driver.
    // Like the oil cups (WheelRearranger.OilCupMounts), it now keeps its native offset from
    // the right-hand guide: the front (cylinder) end of the guide is measured in the car
    // frame on the stock layout, and the handle takes that end's y/z movement on every layout.
    // It is moved with its joints and rigidbodies at rest (JointAnchorRestoration.MoveJointed,
    // as the air compressor valve and dynamo), so the button is not pulled back or re-pressed.
    internal partial class WheelRearranger
    {
        private const string BrakeReleasePath = "Interactables/BrakeCylinderRelease-OverrideSteamer";
        private Transform brakeReleaseHandle;
        private Vector3 brakeReleaseNativeLocal, brakeReleaseNativeGuideEnd;
        private float brakeReleaseNativeSide;
        private bool brakeReleaseCached;
        private Vector3 brakeReleaseLastOffset = new Vector3(float.NaN, 0f, 0f);

        // Stock layout, during setup (with CacheOilCupMounts).
        private void CacheBrakeReleaseMount()
        {
            brakeReleaseCached = false;
            var prefab = loco.carLivery?.externalInteractablesPrefab;
            var handle = prefab != null ? prefab.transform.Find(BrakeReleasePath) : null;
            if (handle == null) { Main.Logger.Warning("Brake cylinder release handle not found on the S282 external controls; it will not follow the running gear."); return; }
            brakeReleaseNativeLocal = prefab.transform.InverseTransformPoint(handle.position);
            brakeReleaseNativeSide = Mathf.Sign(brakeReleaseNativeLocal.x);
            if (!TryGuideFrontEnd(brakeReleaseNativeSide, out brakeReleaseNativeGuideEnd))
            { Main.Logger.Warning("No stock guide beside the brake cylinder release handle; it will not follow the running gear."); return; }
            brakeReleaseCached = true;
        }

        // Front-end centre (largest car z) of the active guide on one side, in the car frame.
        private bool TryGuideFrontEnd(float side, out Vector3 end)
        {
            end = default;
            bool found = false;
            foreach (var guide in new[] { lfCrossheadBracket, rfCrossheadBracket })
            {
                var mesh = guide != null && guide.gameObject.activeInHierarchy ? guide.GetComponent<MeshFilter>()?.sharedMesh : null;
                if (mesh == null) continue;
                var b = mesh.bounds;
                Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var p = loco.transform.InverseTransformPoint(guide.TransformPoint(corner));
                    min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                }
                // LMS labels and reflected articulated guides do not share one L/R convention: choose by car-frame side.
                if (Mathf.Sign((min.x + max.x) * .5f) != side) continue;
                end = new Vector3((min.x + max.x) * .5f, (min.y + max.y) * .5f, max.z);
                found = true;
            }
            return found;
        }

        private void BindBrakeReleaseHandle(Transform externalRoot)
        {
            brakeReleaseHandle = externalRoot != null ? externalRoot.Find(BrakeReleasePath) : null;
            brakeReleaseLastOffset = new Vector3(float.NaN, 0f, 0f);
        }

        private void ApplyBrakeReleaseMount()
        {
            var handle = brakeReleaseHandle;
            if (handle == null || !brakeReleaseCached) return;
            var root = loco.loadedExternalInteractables != null ? loco.loadedExternalInteractables.transform : null;
            if (root == null || !handle.IsChildOf(root)) return;
            Vector3 offset = Vector3.zero;
            bool noGuide = false;
            if (currentWA != WheelArrangementType.s282)
            {
                if (!TryGuideFrontEnd(brakeReleaseNativeSide, out var end))
                {
                    noGuide = true;
                    if (!(brakeReleaseLastOffset == Vector3.zero))
                        Main.Logger.Log($"Brake cylinder release handle: no guide on its side for {currentWA}; kept at the stock place.");
                }
                else offset = new Vector3(0f, end.y - brakeReleaseNativeGuideEnd.y, end.z - brakeReleaseNativeGuideEnd.z);
            }
            var target = root.TransformPoint(brakeReleaseNativeLocal + offset);
            int joints = JointAnchorRestoration.MoveJointed(handle, target - handle.position);
            // James, 16 Dec 2026: the handle must not clip a driver on any arrangement. Its
            // body runs .875 m forward of the pivot at |x| .62-.72, across the drivers' inner
            // faces (|x| .686), so slide it along the car to the nearest clear place.
            int drivers = 0; float nearest = float.NaN;
            float clear = currentWA == WheelArrangementType.s282 ? 0f : DriverClearShift(handle, out drivers, out nearest);
            if (clear != 0f) JointAnchorRestoration.MoveJointed(handle, loco.transform.TransformVector(Vector3.forward * clear));
            if (brakeReleaseLastOffset != offset && !noGuide)
                Main.Logger.Log($"Brake cylinder release handle follows the guide: offset y {offset.y:+0.000;-0.000} z {offset.z:+0.000;-0.000} m" +
                    (clear != 0f ? $", then {clear:+0.000;-0.000} m along the car to clear the drivers" : "") +
                    (currentWA == WheelArrangementType.s282 ? "" : drivers < 0 ? ", handle mesh not found for the driver check" : float.IsNaN(nearest) ? $", {drivers} driver(s), none beside it" : $", nearest of {drivers} driver(s) {nearest:0.000} m clear") +
                    (joints > 0 ? $", {joints} joint anchor(s) moved at rest." : "."));
            brakeReleaseLastOffset = offset;
        }

        private const float DriverClearanceM = .02f, DriverClearStepM = .01f, DriverClearReachM = 2f;
        private readonly System.Collections.Generic.List<Bounds> handleClearWheels = new System.Collections.Generic.List<Bounds>();

        // Car-frame box of a renderer's mesh.
        private Bounds CarBounds(Renderer renderer)
        {
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            var b = mesh != null ? mesh.bounds : new Bounds(renderer.transform.InverseTransformPoint(renderer.bounds.center), Vector3.zero);
            var box = new Bounds(loco.transform.InverseTransformPoint(renderer.transform.TransformPoint(b.center)), Vector3.zero);
            for (int i = 0; i < 8; i++)
                box.Encapsulate(loco.transform.InverseTransformPoint(renderer.transform.TransformPoint(b.center +
                    Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)))));
            return box;
        }

        // Shift along the car (0 if already clear) that keeps the handle's visible parts at least
        // DriverClearanceM from every active driver on its side, treating each driver as a disc
        // in the y-z plane across its x span. The smallest shift either way wins; none within
        // reach leaves it in place with a warning.
        private float DriverClearShift(Transform handle, out int drivers, out float nearest)
        {
            handleClearWheels.Clear();
            foreach (var renderer in loco.GetComponentsInChildren<MeshRenderer>(false))
                if (renderer.enabled && renderer.name.StartsWith("s282_wheels_driving", System.StringComparison.Ordinal))
                    handleClearWheels.Add(CarBounds(renderer));
            Bounds? part = null;
            foreach (var renderer in handle.GetComponentsInChildren<MeshRenderer>(true))
            { var b = CarBounds(renderer); if (part is Bounds p) { p.Encapsulate(b); part = p; } else part = b; }
            drivers = part == null ? -1 : handleClearWheels.Count; nearest = float.NaN;
            if (!(part is Bounds h) || handleClearWheels.Count == 0) return 0f;
            bool Clear(float dz)
            {
                foreach (var w in handleClearWheels)
                {
                    if (w.max.x + DriverClearanceM < h.min.x || w.min.x - DriverClearanceM > h.max.x) continue;
                    float r = Mathf.Max(w.extents.y, w.extents.z) + DriverClearanceM;
                    float y = Mathf.Clamp(w.center.y, h.min.y, h.max.y), z = Mathf.Clamp(w.center.z, h.min.z + dz, h.max.z + dz);
                    if ((y - w.center.y) * (y - w.center.y) + (z - w.center.z) * (z - w.center.z) < r * r) return false;
                }
                return true;
            }
            float Gap(float dz)
            {   // Smallest tyre-to-handle-box distance among the drivers beside it (NaN if none).
                float best = float.NaN;
                foreach (var w in handleClearWheels)
                {
                    if (w.max.x + DriverClearanceM < h.min.x || w.min.x - DriverClearanceM > h.max.x) continue;
                    float y = Mathf.Clamp(w.center.y, h.min.y, h.max.y), z = Mathf.Clamp(w.center.z, h.min.z + dz, h.max.z + dz);
                    float g = Mathf.Sqrt((y - w.center.y) * (y - w.center.y) + (z - w.center.z) * (z - w.center.z)) - Mathf.Max(w.extents.y, w.extents.z);
                    if (float.IsNaN(best) || g < best) best = g;
                }
                return best;
            }
            if (Clear(0f)) { nearest = Gap(0f); return 0f; }
            for (float d = DriverClearStepM; d <= DriverClearReachM; d += DriverClearStepM)
            {
                if (Clear(-d)) { nearest = Gap(-d); return -d; }
                if (Clear(d)) { nearest = Gap(d); return d; }
            }
            Main.Logger.Warning($"Brake cylinder release handle: no place within {DriverClearReachM:0.0} m clears the drivers on {currentWA}; left at the guide.");
            return 0f;
        }
    }
}
#endif
