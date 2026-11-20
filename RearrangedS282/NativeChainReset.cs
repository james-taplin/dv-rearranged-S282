#if B99_ALL_STANDARD
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    // DV's ChainCouplerFixPositionBug records a coupler mount's localPosition in
    // Awake and writes it back in every OnEnable. ChainCouplerVisibilityOptimizer
    // disables the chain while it is out of view and the camera is over 50 m
    // away, so a mount we moved (body length, pilot offset) snapped back to its
    // stock place when the player returned (3.0.7.9, 0-8-0 L-028: the save
    // refused "Committed native body surface/mount changed: ChainCoupler").
    // Keep the native reset point equal to wherever we last placed the mount.
    internal static class NativeChainReset
    {
        private static readonly AccessTools.FieldRef<ChainCouplerFixPositionBug, Vector3> Initial =
            AccessTools.FieldRefAccess<ChainCouplerFixPositionBug, Vector3>("initialLocalPosition");

        internal static void Follow(Transform mount)
        {
            if (mount == null) return;
            foreach (var fix in mount.GetComponents<ChainCouplerFixPositionBug>())
                if (fix != null) Initial(fix) = mount.localPosition;
        }

        internal static Vector3? ResetPoint(Transform mount)
        {
            var fix = mount != null ? mount.GetComponent<ChainCouplerFixPositionBug>() : null;
            return fix != null ? Initial(fix) : (Vector3?)null;
        }
    }
}
#endif
