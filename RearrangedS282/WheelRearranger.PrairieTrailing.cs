#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // 19 Nov 2026 (James): the 2-6-2's trailing wheel sits under the cab front, with the
        // drivers unchanged; the rear driver still clears it by 0.40 m or more.
        private const float PrairieTrailingForwardM = 1.1f;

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
