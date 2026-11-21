#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // With the existing coupling pitch and group adjustment, the front driver
        // lands at Z8.035, near the centre of the native Z7.07..8.92 guide.
        private const float PrairieDriverForward = 1.918f;

        private void ApplyPrairieForwardSpacing()
        {
            foreach (var drive in new[] { driveL, driveR })
                drive.localPosition += Vector3.forward * PrairieDriverForward;
            foreach (var part in prairieDriverFittings) part.Apply(driveR);
            var sparkShift = driveR.parent.TransformVector(Vector3.forward * PrairieDriverForward);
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
            Main.Logger.Log("Prairie spacing: drivers under the native guide, native cylinders and steam pipes.");
        }

        private static Matrix4x4 NativePrairieCylinderFrame(Transform drive)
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
