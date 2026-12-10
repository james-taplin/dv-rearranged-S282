#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 10 Dec 2026 (2-10-10-2, both ends): carrying wheels slewed the wrong way and ran off the
        // rail on curves. Every S282 axle rides one of the two native bogies, and Bogie.UpdateRotation turns
        // a bogie to the track tangent at its own traveller point. An axle d metres ahead of or behind that
        // point therefore keeps the pivot's heading and sits on the tangent line: outside the curve by about
        // d^2/2R and turned by d/R the wrong way for its own position. Rearranged layouts put carrying axles
        // several metres from the pivots, so it shows. Each frame, every carrying axle on a native bogie is
        // put back on the track at its own station: sideways onto the centreline and turned to the local
        // tangent. Visual only; drivers (coupled by rods) and the Turbine's framed trucks are left alone.
        private const float CarryingSteerMinOffsetM = .5f, CarryingSteerMaxLateralM = .4f, CarryingSteerMaxYawDeg = 20f;

        private void SteerCarryingAxles()
        {
            // Easy Rider steers its own pinned singles; the Turbine's framed three-axle trucks are not per axle.
            // Those layouts (and a derailed car) get their carrying axles straightened instead, so no turn left
            // over from an earlier layout stays on a reused axle.
            bool steer = inspectionLeadPin == null && !loco.derailed;
#if B99_TURBINE_TRIAL
            steer &= turbineFront == null;
#endif
            SteerCarryingAxles(frontBogie, steer);
            SteerCarryingAxles(rearBogie, steer);
        }

        private void SteerCarryingAxles(Transform bogieCar, bool steer)
        {
            if (bogieCar == null) return;
            var bogie = bogieCar.GetComponentInParent<Bogie>();
            if (bogie == null || bogie.track == null) steer = false;
            var up = bogieCar.up;
            for (int i = 0; i < bogieCar.childCount; i++)
            {
                var axle = bogieCar.GetChild(i);
                if (!axle.gameObject.activeSelf || !axle.name.StartsWith("[axle]", StringComparison.Ordinal) ||
                    axle.name.IndexOf("drive", StringComparison.Ordinal) >= 0) continue;
                var local = axle.localPosition;
                if (Mathf.Abs(local.z) < CarryingSteerMinOffsetM || Mathf.Abs(local.x) > CarryingSteerMaxLateralM) continue;
                // Neutral station: the axle on the bogie's centreline (native axles all sit at x 0).
                if (!steer)
                {
                    if (local.x != 0f) axle.localPosition = new Vector3(0f, local.y, local.z);
                    Turn(axle, 0f);
                    continue;
                }
                var neutral = bogieCar.TransformPoint(new Vector3(0f, local.y, local.z));
                var along = bogieCar.forward * .5f;
                if (float.IsPositiveInfinity(EasyRiderBogiePlacement.Project(bogie, neutral, up, out _, out _, out var rail)) ||
                    float.IsPositiveInfinity(EasyRiderBogiePlacement.Project(bogie, neutral + along, up, out _, out _, out var ahead)) ||
                    float.IsPositiveInfinity(EasyRiderBogiePlacement.Project(bogie, neutral - along, up, out _, out _, out var behind)))
                    continue;
                float lateral = Mathf.Clamp(bogieCar.InverseTransformVector(rail - neutral).x, -CarryingSteerMaxLateralM, CarryingSteerMaxLateralM);
                var tangent = Vector3.ProjectOnPlane(ahead - behind, up);
                if (tangent.sqrMagnitude < 1e-6f) continue;
                float yaw = Mathf.Clamp(Vector3.SignedAngle(bogieCar.forward, tangent, up), -CarryingSteerMaxYawDeg, CarryingSteerMaxYawDeg);
                axle.localPosition = new Vector3(lateral, local.y, local.z);
                Turn(axle, yaw);
            }
        }

        // The axle's spin is about its own x axis, so that axis carries only our yaw: read the current yaw
        // from it and turn by the difference about the bogie's up. Spin code multiplying on the right is unaffected.
        private static void Turn(Transform axle, float yaw)
        {
            var across = Vector3.ProjectOnPlane(axle.localRotation * Vector3.right, Vector3.up);
            float current = across.sqrMagnitude < 1e-6f ? 0f : Vector3.SignedAngle(Vector3.right, across, Vector3.up);
            if (Mathf.Abs(yaw - current) > .001f) axle.localRotation = Quaternion.AngleAxis(yaw - current, Vector3.up) * axle.localRotation;
        }
    }
}
#endif
