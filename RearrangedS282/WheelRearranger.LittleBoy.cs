#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // The 4-6-6-4 shares the 2-6-6-2's measured 3+3 native engines and
        // articulation pin. Keep the complete native setup and its lifetime;
        // only the carrying trucks differ.
        // James, 19 Nov 2026: the four-wheel leading truck (axles z9.45/10.75) sat
        // under the front cylinders (z9.157..10.22) with the first driver hard
        // against them. Both engines, the pin and the trailing truck move back
        // together by this much (body Delta grows by the same amount so the cab
        // gap is unchanged), leaving the truck wheel clear of the cylinders (rear axle .41 m ahead of their front face).
        internal const float LittleBoyEngineBackM = 1.2f;
        // James, 20 Nov 2026: 1.2 m drivers (.6 m radius), smaller than the 2-6-6-2's .75. The
        // front cylinder face stays put (FrontOffset keeps cylinderFront - LittleBoyEngineBackM), so the
        // lead truck keeps its .43 m to the cylinders; the engines shorten behind it, and Delta[50]
        // puts the cab front midway between the two trailing axles.
        internal const float LittleBoyDriverScale = .8426f;

        private void ApplyLittleBoyGeometry()
        {
            ApplyMalletGeometry(LittleBoyEngineBackM, LittleBoyDriverScale);
            ShowFourLeadingWheels();
            ShowFourTrailingWheelsFor10Coupled();

            // Put the leading trailing axle at the measured Mallet clearance,
            // while retaining the working four-wheel truck's axle spacing and
            // moving its native support with the entire truck.
            float target = rearBogie.InverseTransformPoint(
                MalletBody.TransformPoint(new Vector3(0f, 0f, mallet.TrailingZ))).z;
            float shift = target - secondRearAxle.localPosition.z;
            Vector3 delta = Vector3.forward * shift;
            secondRearAxle.localPosition += delta;
            thirdRearAxle.localPosition += delta;
            secondRearAxleSupport.localPosition += delta;
        }
    }
}
#endif
