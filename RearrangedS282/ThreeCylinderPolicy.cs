#if B99_ALL_STANDARD
namespace RearrangedS282
{
    // Which arrangements offer the three-cylinder option (Settings.threeCylinderArrangements),
    // like PoweredTenderPolicy and TruckOptions. Only layouts whose inside cylinder,
    // rods and conjugated gear have been fitted and checked are listed.
    // James, 1 Dec 2026: every conventional eight-coupled layout whose outside cylinders
    // move with the drive. They use one of three drive placements, each checked in
    // evidence/three-cylinder-tests (InsideLayoutChecks, ValveGearChecks): the native drive
    // (2-8-x, 4-8-x), the 0-8-x drive .32 m forward with its cylinders, and the high-speed
    // 1.2765 drive. Excluded because their drive moves away from unmoved stock cylinders
    // (retargeted main rods), so the inside cylinder, which follows the drive, would sit
    // behind the outside pair: the 6-8-6 Easy Rider (2.36 m; casings not remodelled) and
    // the 4-8-2 Express (1.11 scale, set back; the inside valve spindle cannot reach its
    // cylinder, ValveGearChecks).
    internal static class ThreeCylinderPolicy
    {
        internal static bool Supports(int id) =>
            id >= (int)WheelArrangementType.s080 && id <= (int)WheelArrangementType.s484;
    }
}
#endif
