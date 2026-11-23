#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // Follow the additional 1.118 m shortening of the Prairie body and driver layout.
        // 22 Nov 2026 (James): 8 cm less (2.218 -> 2.138) so the truck keeps its place behind the drivers.
        // 23 Nov 2026 (James): 4 cm further back with the drivers and cab (2.138 -> 2.098).
        private const float PrairieTrailingForwardM = 2.098f;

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
