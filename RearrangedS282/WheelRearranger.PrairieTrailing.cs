#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // Follow the additional 1.118 m shortening of the Prairie body and driver layout.
        private const float PrairieTrailingForwardM = 2.218f;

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
