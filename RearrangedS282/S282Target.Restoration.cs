using System;
using DV.LocoRestoration;

namespace RearrangedS282
{
    internal static partial class S282Target
    {
        internal static bool CanModify(TrainCar car)
        {
            if (!IsCanonical(car)) return false;
            foreach (var restoration in LocoRestorationController.allLocoRestorationControllers)
            {
                if (restoration == null || !ReferenceEquals(restoration.locoLivery, car.carLivery)) continue;
                // The saved GUID also identifies a stored/recalled car while the
                // controller's scene reference is absent or still being resolved.
                bool sameGuid = !string.IsNullOrEmpty(car.CarGUID) &&
                    string.Equals((string)restoration.saveData?["loco"], car.CarGUID, StringComparison.Ordinal);
                if (restoration.loco == car || sameGuid)
                    return restoration.loadingDone &&
                        restoration.State >= LocoRestorationController.RestorationState.S9_LocoServiced;
            }
            // Unknown unique vehicles fail closed; a late ownership flag change
            // never bypasses a matching restoration controller above.
            return IsNormal(car);
        }
    }
}
