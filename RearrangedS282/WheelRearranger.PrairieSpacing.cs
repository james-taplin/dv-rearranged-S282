#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // These offsets account for each layout's coupling pitch and rod spacing.
        // Both put the front driver at Z8.035 under the native Z7.07..8.92 guide.
        private const float PrairieDriverForward = 1.918f;
        private const float MogulDriverForward = 1.538f;

        private void ApplyThreeDriverForwardSpacing(float forward)
        {
            foreach (var drive in new[] { driveL, driveR })
                drive.localPosition += Vector3.forward * forward;
            foreach (var part in prairieDriverFittings) part.Apply(driveR);
            var sparkShift = driveR.parent.TransformVector(Vector3.forward * forward);
            foreach (var spark in new[] { spark1L, spark1R, spark2L, spark2R, spark3L, spark3R })
                if (spark != null) spark.position += sparkShift;
            // The first native axle is hidden on the three-driver engine.
            foreach (string side in new[] { "l", "r" })
                foreach (string lod in new[] { "Static_LOD0", "Static_LOD1" })
                {
                    var container = transform.Find("LocoS282A_Body/" + lod);
                    if (container == null) continue;
                    foreach (Transform split in container)
                    {
                        if (!split.name.StartsWith("s282a_split_body", System.StringComparison.Ordinal)) continue;
                        var spring = split.Find("s282a_suspension_" + side + "_1");
                        if (spring != null) spring.gameObject.SetActive(false);
                    }
                }
        }

        private static Matrix4x4 StockCylinderFrame(Transform drive)
            => drive.parent.localToWorldMatrix * Matrix4x4.TRS(Vector3.zero, drive.localRotation,
                new Vector3(drive.localScale.x, 1f, 1f));

        private static Matrix4x4 CylinderDriveFrame(Transform drive)
        {
            var retarget = drive.GetComponent<DriveRetarget>();
            return retarget != null ? drive.localToWorldMatrix * retarget.CylinderFrameInDrive : drive.localToWorldMatrix;
        }
    }
}
#endif
