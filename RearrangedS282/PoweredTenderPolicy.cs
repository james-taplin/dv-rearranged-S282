#if B99_ALL_STANDARD
namespace RearrangedS282
{
    // The third native engine can serve a tender unless three locomotive groups
    // already own it. The unfinished giant prototype stays excluded. James, 2 Dec 2026
    // (3.1.1): the unpowered 4-0-4 (ID 33) may take one; its tender is then its only drive
    // (B99PhysicsState stops its driverless main engine taking steam).
    internal static class PoweredTenderPolicy
    {
        internal static bool Supports(int id) => WheelArrangement.IsSupportedId(id) &&
            !WheelArrangement.IsSingleDriver(id) && id != (int)WheelArrangementType.s22222 && id != (int)WheelArrangementType.s02220 && id != (int)WheelArrangementType.s24440 &&
            id != (int)WheelArrangementType.s4664LittleBoy && id != (int)WheelArrangementType.s686Turbine &&
            !WheelArrangement.IsFatFellow(id) && id != (int)WheelArrangementType.s264T;
        internal static float RpmRatio(float hostRadius, float tenderRadius)
        {
            if (!(hostRadius > 0f) || !(tenderRadius > 0f) || float.IsInfinity(hostRadius) || float.IsInfinity(tenderRadius))
                throw new System.ArgumentOutOfRangeException(nameof(tenderRadius));
            return hostRadius / tenderRadius;
        }
    }
}
#endif
