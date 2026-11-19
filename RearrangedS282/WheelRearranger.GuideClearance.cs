#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 19 Nov 2026 (4-4-0): the guide's thin rear plate hung through the
        // front driver. The mapping above keeps the guide at the pre-spacing drive
        // frame, but the 4-coupled and Mogul rod spacing then carries the drivers
        // ahead of that plate. Hold the guide's front end at the cylinder and pull
        // only its rear end forward, to GuideDriverClearanceM ahead of the front tyre.
        // A plate already clear of the front driver, or sitting behind it in the
        // gap to the next one, is left untouched.
        internal const float GuideDriverClearanceM = .05f, MinGuideLengthM = 1.4f, GuideRearPlateM = .14f;
        private void ShortenCrossheadGuides()
        {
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
                if (mesh == null) continue;
                var rearPoint = new Vector3(0f, 0f, mesh.bounds.min.z); var frontPoint = new Vector3(0f, 0f, mesh.bounds.max.z);
                float rear = transform.InverseTransformPoint(guide.TransformPoint(rearPoint)).z;
                float front = transform.InverseTransformPoint(guide.TransformPoint(frontPoint)).z;
                float length = front - rear;
                if (!(length > .01f)) continue;
                float plate = GuideRearPlateM * length / (mesh.bounds.max.z - mesh.bounds.min.z);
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
