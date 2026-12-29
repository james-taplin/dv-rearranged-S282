#if B99_ALL_STANDARD
namespace RearrangedS282
{
    // James, 1 Dec 2026: an option, per arrangement, to give an x-x-4's
    // four-wheel trailing truck the two-axle bogie frame the 4-6-6-4 Little Boy
    // and 6-8-6 Easy Rider use (the native S282 tender bogie frame, scaled to the
    // axle pair) in place of its pony-style support. Presentation only: axles,
    // wheels, physical bogies and mass are unchanged.
    internal static class TrailingBogieFrameOptions
    {
        // The Little Boy and the 2-6-4 Adriatic already have this frame; the Easy Rider's trailing truck is x-x-6.
        // James, 1 Dec 2026: not offered on the 4-14-4 or 4-0-4. James, 3 Dec 2026 (3.1.2): the 4-4-4-4 is offered.
        internal static bool Supports(int id)
        {
            if(!WheelArrangement.IsSupportedId(id)||id==(int)WheelArrangementType.s4664LittleBoy||(id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T)||WheelArrangement.IsFatFellow(id)||
                id==(int)WheelArrangementType.s4144||id==(int)WheelArrangementType.s404)return false;
            var wheels=WheelArrangement.LocomotiveWheels(id);
            return wheels[wheels.Length-1]==4;
        }
    }
}
#endif
