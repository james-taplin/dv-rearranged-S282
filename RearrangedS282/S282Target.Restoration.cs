using System;
using DV.LocoRestoration;
using DV.Utils;

namespace RearrangedS282
{
    internal static partial class S282Target
    {
        internal static bool CanModify(TrainCar car)
        {
            if (!IsCanonical(car)) return false;
            bool serviced = false, loading = false;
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
                loading |= !restoration.loadingDone;
                serviced |= restoration.garageSpawner != null &&
                    SingletonBehaviour<LicenseManager>.Instance?.IsGarageUnlocked(restoration.garageSpawner.garageType) == true;
            }
            // Unknown unique vehicles fail closed, with one evidenced exception. MoreDemoLocos
            // copies the S282 restoration controller under the game's single save key, so after a
            // reload the record follows the copy and the serviced demonstrator is left unclaimed.
            // Its garage stays unlocked (the game unlocks it only on servicing). A controller's
            // own unfinished locomotive is still refused above.
            return IsNormal(car) || serviced && !loading && !UniqueSpawnInProgress;
        }
    }
}
