#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;

namespace RearrangedS282
{
    // Native car coordinates in metres. The trial retains the existing short
    // 2-2-2 body recipe and the original midpoint between drivers 2 and 3.
    internal static class StirlingLayout
    {
        internal const float RailY = .000129354f;
        internal const float BoilerAxisY = 2.6096185f;
        internal const float BoilerRadius = .65f;
        internal const float BoilerCrownY = BoilerAxisY + BoilerRadius;
        internal const float DriverRadius = (BoilerCrownY - RailY) * .5f;
        internal const float DriverY = RailY + DriverRadius;
        internal const float DriverZ = 5.526031733f;
        internal const float CrankThrow = .34f;
        internal const float RodLength = 2.65f;
        internal const float RodBigEndRadius = .175f;
        internal const float RodSmallEndRadius = .075f;
        internal const float RodWebHalfHeight = .060f;
        internal const float RodPlaneX = 1.05f;
        // FranklinRodMesh retains its machined bearing thickness/offset; only
        // its pin-to-pin length changes. The piston follows its small-end plane.
        internal const float CrossheadPlaneX = RodPlaneX + .084f;
        // Native long cup's angled stem enters the crosshead side. Root stays
        // upright; the original mirrored left/right cups retain their handedness.
        internal const float CrossheadOilOutboard = .105f;
        internal const float CrossheadOilHeight = .07f;
        internal const float CylinderZ = 9.4f;
        internal const float CylinderLength = 1.05f;
        internal const float CylinderRadius = .24f;
        internal const float GuideRearZ = 7.66f;
        internal const float GuideFrontZ = 8.70f;
        // Keep the existing native small carrying-wheel profile. These are
        // fitting choices inside measured native clearances, not prototype data.
        // James, 24 Nov 2026: both carrying axles use the native S282 spoked trailing
        // wheel (native tread .575; Rearranged presents it at .529), the front at 80%.
        // The rear axle moves back to keep the 400 mm driver-to-flange gap.
        internal const float NativeTrailingRadius = .575f, FlangeRatio = .38681f / .355f;
        internal const float RearCarryingRadius = .529f, FrontCarryingRadius = RearCarryingRadius * .8f;
        internal const float RearCarryingY = .53f, FrontCarryingY = FrontCarryingRadius;
        internal const float FrontCarryingZ = 10.20f;
        // The 4-2-2 uses two 80% spoked lead axles. The authored front suspension stays
        // at Z10.20 and is copied onto the rear lead axle; each axle sits under its box.
        // Bogie pivots, contact capsule and all other fittings stay fixed.
        internal const float BogieHalfWheelbase = .55f;
        // James, 27 Nov 2026: move only the second lead axle back 1.1 m.
        internal const float BogieRearSetbackM = 1.1f;
        // James, 3 Dec 2026 (3.1.2): the front axle comes back under the authored front suspension's axle box
        // (Z10.20, as on the 2-2-2; it was Z10.75, .55 m ahead of it). The rear axle stays at Z8.55 under the
        // copied suspension (StirlingBodywork.CopyBogieSprings).
        internal const float BogieFrontZ = FrontCarryingZ, BogieRearZ = FrontCarryingZ - BogieHalfWheelbase - BogieRearSetbackM;
        internal static float[] FrontCarryingZs(bool bogie) => bogie ? new[] { BogieFrontZ, BogieRearZ } : new[] { FrontCarryingZ };
        internal const float RearCarryingZ = 2.90f;
        internal const float FrontCapsuleRadius = FrontCarryingRadius - .02f, RearCapsuleRadius = RearCarryingRadius - .02f;
        internal const float CarryingCapsuleHeight = 2.13f;
        internal const float CylinderCockY = DriverY - CylinderRadius - .03f;
        internal const float CylinderCockFrontZ = CylinderZ + CylinderLength * .5f - .12f;
        internal const float CylinderCockRearZ = CylinderZ - CylinderLength * .5f + .12f;

        // James, 23 Nov 2026 polish: outside Walschaerts-style gear (a Rearranged S282
        // fusion). Drive-local metres; each plane clears the one inboard of it:
        // rod big end <=1.095, return crank 1.15, eccentric rod 1.19, link 1.22,
        // radius rod 1.28, combination lever/union link 1.33 (guide bracket <=1.294).
        internal const float ReturnCrankX = 1.15f, EccentricRodX = 1.19f, LinkX = 1.22f, RadiusRodX = 1.28f, LeverX = 1.33f;
        internal const float ReturnCrankPinY = -.06f, ReturnCrankPinZ = .15f;   // wheel-local, from the axle
        internal const float LinkPivotY = 1.80f, LinkPivotZ = 7.45f, LinkFoot = .18f, DieOffset = .10f, LinkHalfLength = .20f;
        // James, 3 Dec 2026 (3.1.2): the combination lever (9.4 cm), the radius rod's front eye (5.7 cm) and
        // the lever pin (1.6 cm) swept through the cylinder's rear cover (z8.859, x to 1.382). A first .35 m
        // set-back cleared the cylinder but let the crosshead drop arm cross the lever (same plane, x1.33) at
        // front dead centre. Refit (swept over a full turn at five cutoffs, evidence/stirling-valve-gear-tests):
        // radius rod 1.37 -> 1.14 m; lever .90 m below its pin (was .78) so it swings at most 32 degrees, with
        // the union arm lowered to y.97; drop arm .10 m behind the crosshead centre (was .13 ahead); union link
        // .46 m. Every part clears the cylinder by >= 7 cm and the lever stays >= 4.7 cm ahead of the drop arm.
        internal const float RadiusRodPinY = 1.87f, RadiusRodLength = 1.14f;
        internal const float LeverAbovePin = .08f, LeverBelowPin = .90f, UnionArmY = .97f, UnionArmAhead = -.10f, UnionLinkLength = .46f;
        internal const float ValveChestRearZ = 8.95f;
        // James, 24 Nov 2026: the reverser is animated from the native drive Animator's
        // "Cutoff" reader (its port value, -1 back .. 1 forward). The die travels this
        // far either side of the link pivot; the lifting arm turns on the authored
        // weighshaft (x1.10..1.26, y2.24, z7.41) and lifts the radius rod through a link.
        internal const float DieTravel = .17f, LiftShaftY = 2.24f, LiftShaftZ = 7.41f, LiftArmX = 1.24f, LiftArmLength = .30f,
            ReachArmLength = .14f, LiftArmSwingDeg = 32f, LiftLinkX = 1.26f, RadiusRodHanger = .16f;
        // Right-hand reach rod from the cab guide bracket to the lifting arm's upper end.
        internal const float ReachRodX = 1.105f, ReachRodY = 2.185f, ReachRodRearZ = 2.95f;
        // The native lubricator box (z8.67..8.95, outer face x1.17) takes its drive
        // from the combination lever through a short arm and link.
        // 3 Dec 2026: the arm pivots at the box's rear end (was z8.81) to follow the set-back lever.
        internal const float LubricatorArmX = 1.19f, LubricatorArmY = 1.92f, LubricatorArmZ = 8.70f, LubricatorArmLength = .14f;

        internal static float SliderZ(float pinY, float pinZ)
        {
            if (float.IsNaN(pinY) || float.IsInfinity(pinY) ||
                float.IsNaN(pinZ) || float.IsInfinity(pinZ))
                throw new ArgumentOutOfRangeException(nameof(pinY), "The wheel pin must be finite.");
            double dy = DriverY - pinY;
            double square = (double)RodLength * RodLength - dy * dy;
            if (square <= 0) throw new InvalidOperationException("Stirling connecting rod cannot reach the fixed slider axis.");
            return pinZ + (float)Math.Sqrt(square);
        }
    }
}
#endif
