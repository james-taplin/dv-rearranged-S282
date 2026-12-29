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
    // James, 2 Dec 2026: full coverage is to be 2-6-x, 2-8-x, 2-10-x and 2-12-x (the 0-8-x and
    // 4-8-x stay for now). Added: the 2-10-x (native drive and cylinders, as the 2-8-x) and the
    // 2-12-x (drive .84 at z+1.1, cylinders a further .10 forward; the fulcrum bracket has no
    // pedestal there). Both are in the three-cylinder fixture's layouts. The 2-6-x waits for its
    // own inside placement: its drive is 1.11 about .7 m forward with stock cylinders.
    // James, 3 Dec 2026 (3.1.2): the 0-8-x are no longer offered. Every layout without a leading
    // truck now gets the forward steps, longer running board and no front grab rails instead
    // (WheelRearranger.ApplyNoLeadingTruckFront).
    // James, 28 Dec 2026: the 2-6-4 Adriatic is offered. Its main rod drives the middle of three
    // equally spaced axles, so the inside crank sits on that axle too and the inside rod passes
    // over the leading one (WheelRearranger.InsideMotionShift).
    internal static class ThreeCylinderPolicy
    {
        internal static bool Supports(int id) =>
            id >= (int)WheelArrangementType.s280 && id <= (int)WheelArrangementType.s484 ||
            id == (int)WheelArrangementType.s2100 || id == (int)WheelArrangementType.s2102 || id == (int)WheelArrangementType.s2104 ||
            id == (int)WheelArrangementType.s2120 || id == (int)WheelArrangementType.s2122 ||
            (id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T);
    }
}
#endif
