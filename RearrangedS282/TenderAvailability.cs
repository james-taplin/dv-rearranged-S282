#if B99_ALL_STANDARD
using DV;
using UnityModManagerNet;

namespace RearrangedS282
{
    internal static class TenderAvailability
    {
        internal static bool Short => IsLoaded(BodyLengthTender.ShortLivery);
        internal static bool Venti => IsLoaded(BodyLengthTender.LongLivery);

        private static bool IsLoaded(string id)
        {
            // Installation alone is insufficient: the pack may be disabled,
            // still loading, or have failed to register its prefab.
            if (UnityModManager.FindMod("DVCustomCarLoader")?.Active != true) return false;
            var types = Globals.G?.Types;
            return types != null && types.TryGetLivery(id, out var livery) && livery != null && livery.prefab != null;
        }
    }
}
#endif
