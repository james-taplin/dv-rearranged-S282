#if B99_ALL_STANDARD
using System.Collections.Generic;
using DV.Interaction;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // Angus report (30 Nov 2026): oil cup lids are hard to click while the oil
    // can still pours. The native grab ray (GrabberRaycasterDV.RaycastPassThrough)
    // stops at the first solid non-control collider unless it carries the native
    // GrabberRaycastPassThrough marker. These invisible item-layer running-gear
    // guards stay at their stock positions on articulated layouts while the
    // engines and their cups move. Mark only them, only while articulated; item
    // and walking collision are unchanged. Same native fix as Wardale 5AT.
    internal partial class WheelRearranger
    {
        private static readonly string[] OilCupRayGuards = {
            "[colliders]/[items]/[old]/Exterior/Cube (18)",    // full-width wall across the running gear, z 7.16
            "[colliders]/[items]/[old]/Exterior/Cube (22)",    // cylinder block box, z 9.05-9.96
            "[colliders]/[items]/[old]/Exterior/Cube (25)",    // cylinder cross bar, z 9.5
            "[colliders]/[items]/[old]/Exterior/Capsule (19)", // cylinder capsules
            "[colliders]/[items]/[old]/Exterior/Capsule (20)",
            "[colliders]/[items]/[old]/Exterior/Capsule (21)",
            "[colliders]/[items]/[old]/Exterior/Capsule (22)",
        };
        private readonly List<GrabberRaycastPassThrough> oilCupRayMarkers = new List<GrabberRaycastPassThrough>();

        private void SetOilCupRayPassThrough(bool active)
        {
            // Immediate removal, so a re-application in the same frame never
            // mistakes a doomed marker for a native one.
            foreach (var marker in oilCupRayMarkers) if (marker != null) Object.DestroyImmediate(marker);
            oilCupRayMarkers.Clear();
            if (!active || loco == null) return;
            foreach (string path in OilCupRayGuards)
            {
                var guard = loco.transform.Find(path);
                if (guard == null || guard.GetComponent<Collider>() == null || guard.GetComponent<GrabberRaycastPassThrough>() != null) continue;
                oilCupRayMarkers.Add(guard.gameObject.AddComponent<GrabberRaycastPassThrough>());
            }
        }
    }
}
#endif
