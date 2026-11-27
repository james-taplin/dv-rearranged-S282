#if B99_ALL_STANDARD
using System;

namespace RearrangedS282
{
    // Three-cylinder layouts, step 3 (27 Nov 2026): outside crank phasing.
    // Native PoweredWheelRotationViaAnimation runs each drive Animator at the
    // wheels' rev/s from a fixed start offset: S282 left .75, right 0, so the
    // right crank leads by a quarter turn. A three-cylinder engine spaces its
    // cranks a third apart (the native engine model's 1/3 lead). Keep the native
    // side in the lead and the right Animator exactly where it is; move the left
    // to a third behind it. The inside crank takes the remaining third, so all
    // three are 120 degrees apart.
    //
    // As on stock, the visible cranks are not tied to the simulation's crank
    // angle: the Animators and the engine integrate the same rev/s separately.
    // Matching cylinders to beats is therefore presentation, not physics.
    internal static class ThreeCylinderPhasing
    {
        internal const float Spacing = 1f / 3f;

        internal static float Cycle(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), "Drive phase must be finite.");
            return value - (float)Math.Floor(value);
        }

        // +1 when the left crank is a quarter ahead of the right, -1 when behind.
        private static float Direction(float nativeLeft, float nativeRight)
        {
            float gap = Cycle(nativeLeft - nativeRight);
            if (Math.Abs(gap - .25f) <= .001f) return 1f;
            if (Math.Abs(gap - .75f) <= .001f) return -1f;
            throw new InvalidOperationException("Native drivetrain offsets are not quartered.");
        }

        internal static float LeftPhase(float nativeLeft, float nativeRight) =>
            Cycle(nativeRight + Direction(nativeLeft, nativeRight) * Spacing);

        internal static float InsidePhase(float nativeLeft, float nativeRight) =>
            Cycle(nativeRight - Direction(nativeLeft, nativeRight) * Spacing);

        // Wheel separation two drive offsets put between their cranks, in degrees.
        internal static float SeparationDegrees(float leftOffset, float rightOffset)
        {
            float d = Cycle(rightOffset - leftOffset);
            return Math.Min(d, 1f - d) * 360f;
        }
    }
}
#endif
