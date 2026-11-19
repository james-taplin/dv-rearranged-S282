#if B99_ALL_STANDARD
using System;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // 4-8-2 Express (James, 19 Nov 2026): the lead truck's rear axle (z9.45) sat
        // under the cylinders (z8.98..10.39) with the first driver hard against
        // them, so no truck can straddle them. Move the whole mechanism (drive
        // groups, cylinders, crossheads, brake gear, sparks) and the trailing truck
        // back together by this much; BodyPhysicsProfile.Delta grows by the same
        // amount so the cab and trailing gaps are unchanged. The bogie moves
        // forward .2 m (ScaledLeadBogie*AxleZ) so its rear wheel clears the cylinders.
        internal const float ExpressSetbackM = 1.2f;

        internal static float ExpressSetback(int id) => id == (int)WheelArrangementType.s482Big ? ExpressSetbackM : 0f;

        // Follows ApplyScotchGliderGeometry's pattern for objects outside the
        // drivetrain hierarchy, but as a pure translation.
        private void ApplyExpressSetback(int id)
        {
            float back = ExpressSetback(id);
            if (back == 0f) return;
            var fittings = new[] { leftFirstBrakeCaliper, leftSecondBrakeCaliper, leftThirdBrakeCaliper, leftFourthBrakeCaliper,
                rightFirstBrakeCaliper, rightSecondBrakeCaliper, rightThirdBrakeCaliper, rightFourthBrakeCaliper,
                leftFirstBrakeShoe, rightFirstBrakeShoe,
                spark1L, spark1R, spark2L, spark2R, spark3L, spark3R, spark4L, spark4R };
            if (fittings.Any(t => t == null))
                throw new InvalidOperationException("Express setback is missing a native brake or spark anchor.");
            Vector3 before = driveR.position;
            foreach (var drive in new[] { driveL, driveR })
                drive.localPosition += Vector3.back * back;
            Vector3 world = driveR.position - before;
            foreach (var part in fittings) part.position += world;
            splitS282A.MoveCylinders(new Vector3(0f, .145f, -back));
            lfCrossheadBracket.localPosition += Vector3.back * back;
            rfCrossheadBracket.localPosition += Vector3.back * back;
            // The trailing truck keeps its distance from the rear driver.
            foreach (var part in new[] { firstRearAxle, secondRearAxle, secondRearAxleSupport })
                if (part.gameObject.activeSelf) part.localPosition += Vector3.back * back;
        }
    }
}
#endif
