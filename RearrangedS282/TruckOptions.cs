#if B99_ALL_STANDARD
using System;
namespace RearrangedS282
{
    internal static class TruckOptions
    {
        internal static bool Supports(int id)
        {
            if(!WheelArrangement.IsSupportedId(id)||id==(int)WheelArrangementType.s264T||id==(int)WheelArrangementType.s686Turbine||WheelArrangement.IsFatFellow(id))return false;
            var wheels=WheelArrangement.LocomotiveWheels(id);
            return wheels[wheels.Length-1]>0;
        }
        internal static int[] Wheels(int id,bool remove)
        {
            var wheels=WheelArrangement.LocomotiveWheels(id);
            if(remove)wheels[wheels.Length-1]=0;
            return wheels;
        }
    }
}
#endif
