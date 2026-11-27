#if B99_ALL_STANDARD
using System;

namespace RearrangedS282
{
    // Three-cylinder layouts, step 4 (27 Nov 2026): inside cylinder and motion.
    // Pure geometry in the native drive's local metres (y up, z forward, x = 0
    // on the centre line), before any driver scale. The presentation maps these
    // points through the drive's own matrix, so a scaled drive (the high-speed
    // 1.2765) scales this layout with its wheels and outside motion.
    //
    // Layout: all three cylinders drive the second coupled axle, as the outside
    // pair already does natively (the main rod's big end, s282_mech_wheels_connect,
    // sits on driver 2 at z6.3026). The inside cylinder lies on the centre line,
    // in line with the outside cylinders, inclined 1 in 7 so its connecting rod
    // passes over the leading coupled axle. Measured on the high-speed Mikado:
    // 1 in 8 leaves the rod 3 mm short of the axle-plus-rod allowance; 1 in 7
    // gives 36 mm. Driving the leading axle instead needed a 1.5 m rod and a
    // cylinder reaching the pilot.
    internal static class ThreeCylinderInsideLayout
    {
        internal struct YZ
        {
            internal float Y, Z;
            internal YZ(float y, float z) { Y = y; Z = z; }
            internal float Length => (float)Math.Sqrt(Y * Y + Z * Z);
            public static YZ operator +(YZ a, YZ b) => new YZ(a.Y + b.Y, a.Z + b.Z);
            public static YZ operator -(YZ a, YZ b) => new YZ(a.Y - b.Y, a.Z - b.Z);
            public static YZ operator *(YZ a, float s) => new YZ(a.Y * s, a.Z * s);
            internal static float Dot(YZ a, YZ b) => a.Y * b.Y + a.Z * b.Z;
        }

        // Native drive (LocoS282A_Drivetrain R) positions.
        internal const float AxleY = .7121295f, CrankAxleZ = 6.3025618f, LeadingAxleZ = 8.0018787f;
        internal const float Throw = .3555f;                    // half the native .711 m stroke
        internal const float Incline = 1f / 7f;                  // rise per metre forward
        internal const float RodLength = 1.9585f;                // 2.50 m at the high-speed 1.2765
        // Crosshead, guides and cylinder along the inclined axis (distance s from the crank axle).
        internal const float CrossheadHalfLength = .086f, CrossheadHalfHeight = .055f, CrossheadHalfWidth = .063f;
        internal const float GuideHalfThickness = .022f, GuideRearS = 1.42f;
        internal const float GlandLength = .20f;                 // crosshead front at full forward stroke to the rear cover joint:
        // room for the crosshead boss, the piston-rod gland and the shallow rear cover dome (ThreeCylinderParts)
        internal const float CylinderRadius = .235f, CoverThickness = .03f, PistonHalfThickness = .05f;
        // Visual crank axle, webs and pin, centre-line x; the axle runs between the wheel inner faces.
        internal const float AxleRadius = .082f, WheelInnerFaceX = .6886f;
        internal const float PinRadius = .065f, PinHalfLength = .075f, WebHalfThickness = .035f, WebHalfWidth = .11f;
        internal const float RodBigEndRadius = .125f, RodSmallEndRadius = .06f, RodWebHalfHeight = .047f;

        internal static readonly YZ CrankCentre = new YZ(AxleY, CrankAxleZ);
        internal static readonly YZ Axis = Normal(new YZ(Incline, 1f));
        // Upward normal to the axis (for guides above and below the crosshead).
        internal static readonly YZ AxisUp = new YZ(Axis.Z, -Axis.Y);

        internal static YZ Normal(YZ v)
        {
            float l = v.Length;
            if (!(l > 1e-6f)) throw new ArgumentException("Direction has no length.");
            return v * (1f / l);
        }

        internal static YZ AxisPoint(float s) => CrankCentre + Axis * s;

        // Crosshead travel along the axis. The axis passes through the crank
        // centre (an in-line engine), so the extremes are exactly rod +/- throw.
        internal static float CrossheadFrontS => RodLength + Throw;
        internal static float CrossheadRearS => RodLength - Throw;
        internal static float CylinderRearS => CrossheadFrontS + CrossheadHalfLength + GlandLength;
        // Piston face at the crosshead plus the fixed piston-rod length; the cylinder holds the full stroke.
        internal static float PistonOffset => CylinderRearS + CoverThickness + PistonHalfThickness - CrossheadRearS;
        internal static float CylinderFrontS => CrossheadFrontS + PistonOffset + PistonHalfThickness + CoverThickness;
        internal static float GuideFrontS => CylinderRearS;

        // The inside crank sits a third of a turn from both outside cranks: the
        // negative sum of their unit pin directions. Exact when they are 120 apart;
        // independent of which way the native animation turns.
        internal static YZ InsideDirection(YZ right, YZ left)
        {
            var sum = Normal(right) + Normal(left);
            if (!(sum.Length > .2f)) throw new InvalidOperationException("Outside cranks are not phased for three cylinders.");
            return Normal(sum) * -1f;
        }

        internal struct Pose
        {
            internal YZ Pin, Crosshead;
            internal float S;      // crosshead distance along the axis
        }

        // Crosshead on the axis at rod length from the pin (the forward root).
        internal static Pose Solve(YZ direction)
        {
            var pin = CrankCentre + Normal(direction) * Throw;
            var d = pin - CrankCentre;
            float along = YZ.Dot(d, Axis);
            float s = along + (float)Math.Sqrt(Math.Max(0f, RodLength * RodLength - YZ.Dot(d, d) + along * along));
            return new Pose { Pin = pin, Crosshead = AxisPoint(s), S = s };
        }

        // Height of the rod's centre line where it passes z, or NaN if it does not span z.
        internal static float RodHeightAt(Pose pose, float z)
        {
            float z0 = pose.Pin.Z, z1 = pose.Crosshead.Z;
            if (z < Math.Min(z0, z1) || z > Math.Max(z0, z1)) return float.NaN;
            float f = (z - z0) / (z1 - z0);
            return pose.Pin.Y + f * (pose.Crosshead.Y - pose.Pin.Y);
        }

        // Height of the axis at z (for guides, crosshead and cylinder clearances).
        internal static float AxisHeightAt(float z) => CrankCentre.Y + (z - CrankCentre.Z) * Axis.Y / Axis.Z;
        internal static float AlongAxisAt(float z) => (z - CrankCentre.Z) / Axis.Z;
    }
}
#endif
