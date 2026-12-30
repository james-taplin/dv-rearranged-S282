#if B99_ALL_STANDARD
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    internal static class ZCouplersCompatibility
    {
        private const string Visuals = "DvMod.ZCouplers.Visuals.";
        private static Type followerType;
        private static FieldInfo followerInterior, vanillaPosition, atVanillaPose;
        private static bool warned;

        internal static void AnchorMoved(Coupler coupler, Vector3 oldPosition)
        {
            if (coupler == null || coupler.train?.interior == null) return;
            var shift = coupler.transform.position - oldPosition;
            if (shift.sqrMagnitude < 1e-10f) return;
            var interior = coupler.train.interior;
            var pivot = interior.Find(coupler.isFrontCoupler ? "ZCouplers pivot front" : "ZCouplers pivot rear");
            // ZCouplers 2.4.2 creates this under the coupler at this offset,
            // then reparents it to the interior with world position preserved.
            if (pivot != null) pivot.position = coupler.transform.TransformPoint(0f, -.067f, -1f);

            var snap = coupler.visualCoupler?.couplerSnapPoint;
            if (snap == null) return;
            // VisualCouplerInit detaches the tank's item snap from the chain.
            // A live ZCouplers follower owns its own offset (handled below).
            if (!coupler.isFrontCoupler && coupler.visualCoupler.transform.parent == coupler.transform &&
                snap.transform.parent == interior && snap.GetComponent("GadgetAnchorFollower") == null)
                snap.transform.position += shift;
            try
            {
                if (followerType == null)
                {
                    var type = Type.GetType(Visuals + "GadgetAnchorFollower, ZCouplers");
                    if (type == null) return;
                    followerInterior = AccessTools.Field(type, "interior");
                    vanillaPosition = AccessTools.Field(type, "vanillaLocalPosition");
                    atVanillaPose = AccessTools.Field(type, "atVanillaPose");
                    followerType = type;
                }
                if (followerInterior?.FieldType != typeof(Transform) ||
                    vanillaPosition?.FieldType != typeof(Vector3) || atVanillaPose?.FieldType != typeof(bool)) return;
                var follower = snap.GetComponent(followerType);
                if (follower == null || (Transform)followerInterior.GetValue(follower) != interior) return;

                // The live knuckle snap follows its pivot in the follower's
                // LateUpdate. Its separately cached vanilla fallback needs
                // the same delta even while the knuckle is visible.
                var position = (Vector3)vanillaPosition.GetValue(follower) + interior.InverseTransformVector(shift);
                vanillaPosition.SetValue(follower, position);
                if ((bool)atVanillaPose.GetValue(follower)) snap.transform.position = interior.TransformPoint(position);
            }
            catch (Exception ex) { Warn(ex); }
        }

        internal static bool FinishTenderCoupling(Coupler loco, Coupler tender)
        {
            try
            {
                // The assembly can still be loaded when its Harmony patches
                // are disabled. Only use its state convention while active.
                var patch = Harmony.GetPatchInfo(AccessTools.Method(typeof(Coupler), "CreateJoints"))?.Prefixes
                    .FirstOrDefault(p => p.PatchMethod.DeclaringType?.FullName ==
                        "DvMod.ZCouplers.Patches.CouplerPatches+CreateJointsPatch");
                if (patch == null) return false;
                var assembly = patch.PatchMethod.DeclaringType.Assembly;
                var set = assembly.GetType("DvMod.ZCouplers.Core.Utils.CouplerStateChanges")?.GetMethod("SetState");
                var update = assembly.GetType(Visuals + "HookManager")?.GetMethod("UpdateHookVisualStateFromCouplerState");
                if (set == null || update == null) return false;
                // ZCouplers' own Coupled handler sets both ends to Tight.
                // Native CoupleTo can subsequently park one end.
                foreach (var end in new[] { loco, tender })
                {
                    set.Invoke(null, new object[] { end, ChainCouplerInteraction.State.Attached_Tight });
                    update.Invoke(null, new object[] { end });
                }
                return true;
            }
            catch (Exception ex) { Warn(ex); return false; }
        }

        private static void Warn(Exception ex)
        {
            if (warned) return;
            warned = true;
            Main.Logger?.Warning("Refreshing ZCouplers compatibility: " + ex.GetBaseException().Message);
        }
    }
}
#endif
