#if B99_ALL_STANDARD
namespace RearrangedS282
{
    // Which arrangements offer the three-cylinder option (Settings.threeCylinderArrangements),
    // like PoweredTenderPolicy and TruckOptions. Only layouts whose inside cylinder,
    // rods and conjugated gear have been fitted and checked are listed; the
    // stock and high-speed 2-8-2 share one layout (one is a rescale of the other).
    internal static class ThreeCylinderPolicy
    {
        internal static bool Supports(int id) =>
            id == (int)WheelArrangementType.s282 || id == (int)WheelArrangementType.s282Big;
    }
}
#endif
