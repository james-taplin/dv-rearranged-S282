#if B99_ALL_STANDARD
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    // James, 7 Dec 2026: the Short and Long tender packs (1.0.5) hang their info boards mid-side.
    // Put them where the stock tender has them (LocoS282B anchors X 1.51, Y 1.507, Z -5.281), the
    // same distance from the rear end: the Long rear moves 1.23 m back, the Short 2.01 m forward.
    [HarmonyPatch(typeof(TrainCar), "Start")]
    internal static class TenderPlates
    {
        private static void Postfix(TrainCar __instance)
        {
            var id = __instance.carLivery?.id;
            if (id != BodyLengthTender.ShortLivery && id != BodyLengthTender.LongLivery) return;
            float z = id == BodyLengthTender.ShortLivery ? -3.271f : -6.511f;
            foreach (float side in new[] { 1f, -1f })
            {
                var anchor = __instance.transform.Find(side > 0f ? "[car plate anchor1]" : "[car plate anchor2]");
                if (anchor != null) anchor.localPosition = new Vector3(side * 1.51f, 1.507f, z);
            }
        }
    }
}
#endif
