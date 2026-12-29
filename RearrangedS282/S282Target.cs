using System;
using DV;


namespace RearrangedS282
{
    // Native identity owns preparation, persistence and cleanup. Permission to
    // change an arrangement is separate and must never discard saved intent.
    internal static partial class S282Target
    {
        [ThreadStatic] internal static bool UniqueSpawnInProgress;

        internal static bool IsNormal(TrainCar car)
        {
            return IsCanonical(car) && !car.uniqueCar && !UniqueSpawnInProgress;
        }

        internal static bool IsCanonical(TrainCar car)
        {
            if (car == null || car.carLivery == null) return false;
            var types = Globals.G?.Types;
            return types != null && types.TryGetLivery("LocoS282A", out var normal) &&
                ReferenceEquals(car.carLivery, normal) || IsTank(car);
        }
        private static bool IsTank(TrainCar car)
        {
#if B99_ALL_STANDARD
            return TankVehicle.Is(car);
#else
            return false;
#endif
        }
        // The native S282, or the 2-6-4T vehicle made from it.
        internal static bool IsType(TrainCar car) =>
            car != null && (car.carType == DV.ThingTypes.TrainCarType.LocoSteamHeavy || IsTank(car));

    }
}
