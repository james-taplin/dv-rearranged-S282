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
            if (brakeReleaseLastOffset != offset && !noGuide)
                Main.Logger.Log($"Brake cylinder release handle follows the guide: offset y {offset.y:+0.000;-0.000} z {offset.z:+0.000;-0.000} m" +
                    (joints > 0 ? $", {joints} joint anchor(s) moved at rest." : "."));
            brakeReleaseLastOffset = offset;
        }
    }
}
#endif
