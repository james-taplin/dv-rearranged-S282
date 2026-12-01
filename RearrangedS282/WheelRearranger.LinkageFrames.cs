#if B99_ALL_STANDARD
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // Structural-test evidence for the offline hidden-linkage fixtures: where the
        // applied arrangement actually left each drivetrain root and the lubricator,
        // in the drivetrain parent's (body) frame. Read-only.
        internal JObject LinkageFrameReport()
        {
            var body = transform.Find("LocoS282A_Body/MovingParts_LOD0");
            var report = new JObject { ["arrangementId"] = (int)currentWA, ["frame"] = "LocoS282A_Body/MovingParts_LOD0" };
            if (body == null) { report["error"] = "Native drivetrain parent was not found."; return report; }
            report["driveL"] = LinkageFrame(body, driveL);
            report["driveR"] = LinkageFrame(body, driveR);
            if (lubricator != null)
            {
                report["lubricatorLocalPosition"] = LinkageVector(lubricator.localPosition);
                report["lubricatorParent"] = lubricator.parent != null ? lubricator.parent.name : null;
                report["lubricator"] = LinkageFrame(body, lubricator);
            }
            bool articulated = WheelArrangement.IsArticulatedId((int)currentWA);
            report["articulated"] = articulated;
            if (articulated && articulatedPin != null)
            {
                report["pinLocal"] = LinkageVector(articulatedPin.localPosition);
                report["pinBody"] = LinkageVector(body.InverseTransformPoint(articulatedPin.position));
            }
            return report;
        }

        private static JArray LinkageVector(Vector3 v) => new JArray(v.x, v.y, v.z);

        private static JObject LinkageFrame(Transform body, Transform part)
        {
            if (part == null) return null;
            var m = body.worldToLocalMatrix * part.localToWorldMatrix;
            Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
            bool mirrored = Vector3.Dot(Vector3.Cross(x, y), z) < 0f;
            var rotation = Quaternion.LookRotation(z.normalized, y.normalized);
            return new JObject
            {
                ["path"] = part.name,
                ["active"] = part.gameObject.activeInHierarchy,
                ["position"] = LinkageVector(m.GetColumn(3)),
                // Signed: a mirrored (left) root reports a negative x scale.
                ["scale"] = new JArray(mirrored ? -x.magnitude : x.magnitude, y.magnitude, z.magnitude),
                ["rotation"] = new JArray(rotation.x, rotation.y, rotation.z, rotation.w),
                ["localPosition"] = LinkageVector(part.localPosition),
                ["localScale"] = LinkageVector(part.localScale),
            };
        }
    }
}
#endif
