#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 19 Nov 2026 (4-4-0): the guide's thin rear plate hung through the
        // front driver. The mapping above keeps the guide at the pre-spacing drive
        // frame, but changes to the coupled spacing can carry the drivers
        // ahead of that plate. Hold the guide's front end at the cylinder and pull
        // only its rear end forward, to GuideDriverClearanceM ahead of the front tyre.
        // A plate already clear of the front driver, or sitting behind it in the
        // gap to the next one, is left untouched.
        internal const float GuideDriverClearanceM = .05f, MinGuideLengthM = 1.4f, GuideRearPlateM = .14f;
        // James, 20 Nov 2026: where the cylinders were drawn forward (ApplyCylinderAdvance) the guide
        // is stretched rearward by the same amount, so its rear plate stays where it was, in the gap
        // between the first two drivers, instead of moving into the front tyre.
        // A negative advance on the Ten-Wheeler shortens the guide at the cylinder end.
        private float guideAdvanceM;

        private void StretchGuidesRearward(IEnumerable<Transform> guides, float advance)
        {
            foreach (var guide in guides)
            {
                var mesh = guide != null ? guide.GetComponent<MeshFilter>()?.sharedMesh : null;
                // Drawn extent, not bounds: LMS LOD1 guides carry the whole LOD1 body buffer
                // (bounds measured 12.00 m and 15.86 m "guides" on the 4-12-2 and 4-8-2 Express).
                if (!DrawnMesh.TryZRange(mesh, out float meshRear, out float meshFront)) continue;
                var frontPoint = new Vector3(0f, 0f, meshFront);
                float rear = transform.InverseTransformPoint(guide.TransformPoint(new Vector3(0f, 0f, meshRear))).z;
                float front = transform.InverseTransformPoint(guide.TransformPoint(frontPoint)).z;
                float length = front - rear;
                if (!(length > .01f)) continue;
                var before = guide.TransformPoint(frontPoint);
                var scale = guide.localScale; scale.z *= (length + advance) / length; guide.localScale = scale;
                guide.position += before - guide.TransformPoint(frontPoint);
                Main.Logger.Log("Crosshead guide " + guide.name + " length adjusted from " + length.ToString("F2") + " to " +
                    (length + advance).ToString("F2") + " m with its rear plate held.");
            }
        }

        private IEnumerable<Transform> NativeCrossheadGuides()
        {
            foreach (string lod in new[] { "Static_LOD0", "Static_LOD1" })
            {
                var container = transform.Find("LocoS282A_Body/" + lod);
                if (container == null) continue;
                foreach (Transform split in container)
                {
                    if (!split.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) continue;
                    foreach (string side in new[] { "l", "r" })
                    {
                        var guide = split.Find("s282a_crosshead_guide_" + side);
                        if (guide != null) yield return guide;
                    }
                }
            }
        }

        private void ShortenCrossheadGuides()
        {
            if (guideAdvanceM != 0f)
                StretchGuidesRearward(pacificHudsonParts.Where(p => p.IsGuide).Select(p => p.Transform), guideAdvanceM);
            bool found = false; float frontZ = float.NegativeInfinity;
            foreach (var wheel in new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel, fourthRightDriveWheel })
            {
                if (wheel == null || !wheel.gameObject.activeInHierarchy) continue;
                frontZ = Mathf.Max(frontZ, transform.InverseTransformPoint(ResolvePresentedWheel(wheel).position).z);
                found = true;
            }
            if (!found) return;
            float radius = .7121f * driveR.localScale.z;
            foreach (var entry in pacificHudsonParts)
            {
                var guide = entry.IsGuide ? entry.Transform : null;
                var mesh = guide != null ? guide.GetComponent<MeshFilter>()?.sharedMesh : null;
                // Drawn extent, not bounds (LOD1 guides were never shortened: their bounds start at z -2.26).
                if (!DrawnMesh.TryZRange(mesh, out float meshRear, out float meshFront)) continue;
                var rearPoint = new Vector3(0f, 0f, meshRear); var frontPoint = new Vector3(0f, 0f, meshFront);
                float rear = transform.InverseTransformPoint(guide.TransformPoint(rearPoint)).z;
                float front = transform.InverseTransformPoint(guide.TransformPoint(frontPoint)).z;
                float length = front - rear;
                if (!(length > .01f)) continue;
                float plate = GuideRearPlateM * length / (meshFront - meshRear);
                float limit = frontZ + radius + GuideDriverClearanceM;
                if (rear >= limit || rear + plate <= frontZ - radius) continue;
                float newLength = Mathf.Max(front - limit, MinGuideLengthM);
                var before = guide.TransformPoint(frontPoint);
                var scale = guide.localScale; scale.z *= newLength / length; guide.localScale = scale;
                guide.position += before - guide.TransformPoint(frontPoint);
                Main.Logger.Log("Crosshead guide " + guide.name + " shortened from " + length.ToString("F2") + " to " +
                    newLength.ToString("F2") + " m, rear plate clear of the front driver.");
            }
        }
    }
}
#endif
