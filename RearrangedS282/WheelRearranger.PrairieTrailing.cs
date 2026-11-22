#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // Follow the additional 1.118 m shortening of the Prairie body and driver layout.
        // 22 Nov 2026 (James): 8 cm less (2.218 -> 2.138) so the truck keeps its place behind the drivers.
        private const float PrairieTrailingForwardM = 2.138f;

        // Whichever truck option is visible moves together, as on the Scotch Glider.
        private void ApplyPrairieTrailingTruck()
        {
            var forward = Vector3.forward * PrairieTrailingForwardM;
            foreach (var part in new[] { firstRearAxle, secondRearAxle, secondRearAxleSupport })
                if (part.gameObject.activeSelf) part.localPosition += forward;
        }
    }
}
#endif
