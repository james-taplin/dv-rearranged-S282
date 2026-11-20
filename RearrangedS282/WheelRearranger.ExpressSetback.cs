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

        // 4-12-2 Union Pacific (James, 19 Nov 2026): same defect, lead truck rear axle
        // under the cylinders (.46 m behind their front face). The mechanism and
        // trailing truck move back together; the bogie stays, so its rear axle ends
        // .44 m ahead of the cylinders. BodyPhysicsProfile.Delta[30] grows to match.
        internal const float UnionPacificSetbackM = .4915f; // .8 less the .3085 m to the native cylinder face (z10.22), James 20 Nov 2026
        // James, 20 Nov 2026: the cylinders go back to the 2-12-2's (stock 12-small) position and the drivers with them,
        // i.e. the mechanism moves .8 (= UnionPacificCylinderAdvanceM, so the cylinders net 0) while the trailing truck
        // keeps its earlier .9 m setback; the lead axles and the body Delta do not change.
        internal const float UnionPacificTrailingSetbackM = .9f;

        // 0-12-0 (James, 20 Nov 2026): cylinders at the native face (z8.803..10.22), the running gear with them, body
        // length unchanged. The 12-small layout puts them .3085 m behind that; the whole mechanism translates forward.
        internal const float ZeroTwelveForwardM = .3085f;

        // 4-10-0 / 4-10-2 / 4-10-4 (James, 19 Nov 2026, on the 4-10-4): the same native-scale
        // ten-coupled mechanism with the bogie rear axle .77 m behind the cylinder front.
        // Set back 1.2 m (axle .43 m ahead). Delta[24..26] grow by the same amount.
        internal const float FourTenSetbackM = 1.2f;

        internal static bool IsFourTen(int id) => id == (int)WheelArrangementType.s4100 || id == (int)WheelArrangementType.s4102 ||
            id == (int)WheelArrangementType.s4104;

        internal static float ExpressSetback(int id) => id == (int)WheelArrangementType.s0120 ? -ZeroTwelveForwardM : IsHighSpeed(id) ? HighSpeedSetbackM : IsFourTen(id) ? FourTenSetbackM : id == (int)WheelArrangementType.s482Big ? ExpressSetbackM
            : id == (int)WheelArrangementType.s4122 ? UnionPacificSetbackM : 0f;

        // Follows ApplyScotchGliderGeometry's pattern for objects outside the
        // drivetrain hierarchy, but as a pure translation.
        private void ApplyExpressSetback(int id)
        {
            guideAdvanceM = 0f;
            float back = ExpressSetback(id);
            if (back == 0f) return;
            bool twelve = id == (int)WheelArrangementType.s4122 || id == (int)WheelArrangementType.s0120, ten = IsFourTen(id);
            var fittings = new[] { leftFirstBrakeCaliper, leftSecondBrakeCaliper, leftThirdBrakeCaliper, leftFourthBrakeCaliper,
                rightFirstBrakeCaliper, rightSecondBrakeCaliper, rightThirdBrakeCaliper, rightFourthBrakeCaliper,
                leftFirstBrakeShoe, rightFirstBrakeShoe,
                spark1L, spark1R, spark2L, spark2R, spark3L, spark3R, spark4L, spark4R };
            if (ten || twelve)
                fittings = fittings.Concat(new[] { leftFifthBrakeCaliper, rightFifthBrakeCaliper, spark5L, spark5R }).ToArray();
            if (twelve)
                fittings = fittings.Concat(new[] { leftSixthBrakeCaliper, rightSixthBrakeCaliper, spark6L, spark6R }).ToArray();
            if (fittings.Any(t => t == null))
                throw new InvalidOperationException("Express setback is missing a native brake or spark anchor.");
            Vector3 before = driveR.position;
            foreach (var drive in new[] { driveL, driveR })
                drive.localPosition += Vector3.back * back;
            Vector3 world = driveR.position - before;
            foreach (var part in fittings) part.position += world;
            splitS282A.MoveCylinders(new Vector3(0f, twelve ? -.11f : ten ? 0f : .145f, -back)); // the layout's own cylinder lift
            lfCrossheadBracket.localPosition += Vector3.back * back;
            rfCrossheadBracket.localPosition += Vector3.back * back;
            // The trailing truck keeps its distance from the rear driver.
            // (High-speed: the rear driver's edge also moves with the bigger wheels, see HighSpeedTrailingSetbackM.)
            float truckBack = IsHighSpeed(id) ? HighSpeedTrailingSetbackM : id == (int)WheelArrangementType.s4122 ? UnionPacificTrailingSetbackM : back;
            foreach (var part in new[] { firstRearAxle, secondRearAxle, secondRearAxleSupport, thirdRearAxle })
                if (part.gameObject.activeSelf) part.localPosition += Vector3.back * truckBack;
            ApplyCylinderAdvance(id);
        }
    }
}
#endif
