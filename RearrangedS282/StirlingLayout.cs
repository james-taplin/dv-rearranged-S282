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
        internal const float CarryingRadius = .355f;
        internal const float CarryingY = .36f;
        internal const float FrontCarryingZ = 10.20f;
        internal const float RearCarryingZ = 3.10f;
        internal const float CarryingCapsuleY = .35f;
        internal const float CarryingCapsuleRadius = .33f;
        internal const float CarryingCapsuleHeight = 2.13f;
        internal const float CylinderCockY = DriverY - CylinderRadius - .03f;
        internal const float CylinderCockFrontZ = CylinderZ + CylinderLength * .5f - .12f;
        internal const float CylinderCockRearZ = CylinderZ - CylinderLength * .5f + .12f;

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
