#if B99_ALL_STANDARD
using System;

namespace RearrangedS282
{
    // Three-cylinder layouts, step 5 (27 Nov 2026): Gresley conjugated valve gear.
    // The inside valve is worked from the two outside valve spindles by two
    // horizontal levers ahead of the cylinders, at the outside valve height:
    //   2:1 lever: one end on the left spindle extension, fulcrum on the frame
    //     centre line, the short end (half the long arm) a link to...
    //   equal lever: centred on that link, one end on the right spindle, the
    //     other end on the inside valve spindle.
    // The short end moves -dL/2, so the inside end moves 2(-dL/2) - dR = -(dL + dR),
    // which for cranks a third of a turn apart is the inside valve's own motion.
    // Measured on the native valve curves (LocoS282A_Drivetrain Low/Med/High):
    // within 3.5-5.3 mm of the true third-turn motion about each curve's own
    // mid-position. A fixed mid triples its error (up to 24 mm), so MidTracker
    // takes the mid of the native spindle's recent extremes.
    //
    // Coordinates: x across the locomotive, z forward, in the lever plane, in
    // car metres. Displacements are spindle travel from mid-position.
    internal static class ThreeCylinderValveGear
    {
        // Native outside valve spindle (s282_mech_cylinder_rod) in the drive frame.
        internal const float NativeValveX = 1.0874181f, NativeValveY = 1.3470917f;
        internal const float DefaultMidZ = 9.0171f;     // mean of the three cutoff clips' mid-positions
        // Lever planes ahead of the outside casings' front face (car metres).
        // The planes are .22 m apart: the equal lever's inside end swings fore-aft on the
        // centre line, where the 2:1 lever's fulcrum boss is, by the full valve travel.
        // The equal lever's right end also swings back by the valve travel towards the
        // outside chest's spindle gland (ThreeCylinderParts.GlandLength).
        internal const float EqualLeverAhead = .20f, TwoToOneLeverAhead = .42f;
        internal const float LeverHalfDepth = .05f, LeverHalfWidth = .03f, PinRadius = .022f;
        // Detailed parts (ThreeCylinderParts): boss radii fit the .12 m between the lever
        // planes; the fulcrum bracket stands on a frame stretcher FulcrumRise below them.
        internal const float LeverEndRadius = .045f, FulcrumBossRadius = .065f, EqualBossRadius = .055f;
        internal const float ExtensionTail = .25f, SpindleRadius = .03f;
        // Inside spindle (James, 2 Dec 2026): from the universal joint at the equal lever's inside end
        // to the centre of the inside cylinder's front cover, angled, on any layout. Its length is the
        // joint-to-cover distance at mid travel plus InsideSpindleTail (scaled) inside the cylinder.
        internal const float InsideSpindleTail = .25f;
        // James, 2 Dec 2026: the inside spindle must lie at the inside cylinder's own angle, at the
        // same length on every conversion. The whole gear moves forward (GearAdvance; the outside
        // spindle extensions lengthen back to their glands) until the universal joint's cross pin is
        // InsideSpindleReach from the cover centre, as on the stock drive (zero advance there). Then the
        // cross pin drops on the knuckle (SpindleDrop) onto the cylinder's axis line. Where the cylinder
        // stands well back (the 2-8-2T Mikado Tank) that line passes over the lever: the drop is negative.
        internal const float InsideSpindleReach = .477f;
        // All in one frame (car or drive parent): coverZ the front cover centre, axisZ the axis's
        // forward component, hingeBack the lever pin to cross pin distance.
        internal static float GearAdvance(float coverZ, float axisZ, float casingFrontZ, float hingeBack) =>
            Math.Max(0f, coverZ + axisZ * InsideSpindleReach - (casingFrontZ + EqualLeverAhead - hingeBack));
        internal static float SpindleDrop(float leverY, float hingeZ, float coverY, float coverZ, float axisY, float axisZ) =>
            leverY - (coverY + (hingeZ - coverZ) * axisY / axisZ);
        internal static float InsideSpindleLength(float midJointToCover, float scale) => midJointToCover + InsideSpindleTail * scale;
        internal const float FrameHalfSpan = .60f, FulcrumRise = .25f, StretcherHalfThickness = .025f;
        // James, 2 Dec 2026: the stretcher stands on the pilot plate, not hanging off the lever.
        // Top of the native pilot plate (s282a_pilot_frame, car y1.039 over z10.70..11.35,
        // build/body-contact-3.0.5 LOD0). James, later: bring the pedestal back up from the
        // seated stretcher to the lever's lower fork cheek, the stretcher staying put. So the
        // rise (lever plane to stretcher centre) follows each layout's lever height above the plate.
        // James: where a lever sits too low for a pedestal (the 2-12-x, 1.9 cm between the plate
        // and the lower fork cheek), there is none: a thinner stretcher fills the plate to the cheek.
        internal const float PilotDeckTop = 1.039f;
        internal const float MinPedestal = .03f, ForkCheekBelow = LeverHalfDepth + .024f, MinStretcherHalfThickness = .005f;

        internal struct Bracket { internal float Rise, StretcherHalfThickness, Pedestal; }   // Pedestal 0: none

        // Rise: lever plane to the stretcher's centre; the stretcher's underside is on deckY.
        internal static Bracket FulcrumBracketTo(float leverY, float deckY)
        {
            float rise = leverY - deckY - StretcherHalfThickness, pedestal = rise - LeverHalfDepth - .02f;
            if (pedestal >= MinPedestal) return new Bracket { Rise = rise, StretcherHalfThickness = StretcherHalfThickness, Pedestal = pedestal };
            float half = Math.Max((leverY - ForkCheekBelow - deckY) * .5f, MinStretcherHalfThickness);
            return new Bracket { Rise = leverY - deckY - half, StretcherHalfThickness = half, Pedestal = 0f };
        }

        internal struct XZ
        {
            internal float X, Z;
            internal XZ(float x, float z) { X = x; Z = z; }
            internal float Length => (float)Math.Sqrt(X * X + Z * Z);
            public static XZ operator +(XZ a, XZ b) => new XZ(a.X + b.X, a.Z + b.Z);
            public static XZ operator -(XZ a, XZ b) => new XZ(a.X - b.X, a.Z - b.Z);
            public static XZ operator *(XZ a, float s) => new XZ(a.X * s, a.Z * s);
            internal XZ Normal { get { float l = Length; if (!(l > 1e-6f)) throw new ArgumentException("No direction."); return this * (1f / l); } }
        }

        internal struct Levers
        {
            // Spindle tips run straight fore-aft; the rigid lever ends swing on
            // arcs and meet them in a pin and slot (LeftTip/RightTip are the lever ends).
            internal XZ LeftSpindle, RightSpindle, LeftTip, Fulcrum, ShortEnd, EqualCentre, RightTip, InsideTip;
            internal float InsideDisplacement;
        }

        // valveX: half-distance between the outside spindles; frontZ: casing front.
        // Both levers are rigid; the link between them stays fore-aft.
        internal static Levers Solve(float leftDisplacement, float rightDisplacement, float valveX, float frontZ)
        {
            if (!(valveX > .1f)) throw new ArgumentOutOfRangeException(nameof(valveX));
            float z1 = frontZ + EqualLeverAhead, z2 = frontZ + TwoToOneLeverAhead;
            var leftSpindle = new XZ(-valveX, z2 + leftDisplacement);
            var fulcrum = new XZ(0f, z2);
            var longArm = (leftSpindle - fulcrum).Normal;
            var leftEnd = fulcrum + longArm * valveX;
            var shortEnd = fulcrum - longArm * (valveX * .5f);
            var centre = new XZ(shortEnd.X, shortEnd.Z - (z2 - z1));
            var rightSpindle = new XZ(valveX, z1 + rightDisplacement);
            var arm = (rightSpindle - centre).Normal * (valveX * .5f);
            var rightEnd = centre + arm;
            var inside = centre - arm;
            return new Levers { LeftSpindle = leftSpindle, RightSpindle = rightSpindle, LeftTip = leftEnd, Fulcrum = fulcrum,
                ShortEnd = shortEnd, EqualCentre = centre, RightTip = rightEnd, InsideTip = inside, InsideDisplacement = inside.Z - z1 };
        }

        // Mid-position of a native spindle from its latest position at each of
        // Bins crank angles: follows cutoff changes after one revolution, and
        // keeps its value while the locomotive stands.
        internal sealed class MidTracker
        {
            internal const int Bins = 24;
            private readonly float[] samples = new float[Bins];
            private int filled;
            internal MidTracker() { for (int i = 0; i < Bins; i++) samples[i] = float.NaN; }
            internal bool Ready => filled == Bins;

            internal void Add(float turns, float z)
            {
                if (float.IsNaN(z) || float.IsInfinity(z) || float.IsNaN(turns) || float.IsInfinity(turns)) return;
                int bin = (int)Math.Floor((turns - Math.Floor(turns)) * Bins) % Bins;
                if (float.IsNaN(samples[bin])) filled++;
                samples[bin] = z;
            }

            internal float Mid(float fallback)
            {
                if (!Ready) return fallback;
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (float s in samples) { lo = Math.Min(lo, s); hi = Math.Max(hi, s); }
                return (lo + hi) * .5f;
            }
        }

        // Crank angle in turns from a wheel's pin direction (y, z), for MidTracker bins.
        internal static float Turns(float y, float z)
        {
            double a = Math.Atan2(z, -y) / (2 * Math.PI);
            return (float)(a - Math.Floor(a));
        }
    }
}
#endif
