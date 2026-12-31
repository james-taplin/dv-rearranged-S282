#if B99_ALL_STANDARD
using System;
using System.Linq;
using DV;
using DV.CabControls;
using DV.KeyboardInput;
using DV.Simulation.Brake;
using DV.Simulation.Controllers;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // James, 29 Dec 2026: "give it the s060 handbrake". The S060's own wheel, label and native feeder on the
    // bunker wall, working this locomotive's own brake. DV saves and restores the position by itself.
    internal sealed class TankHandbrake : MonoBehaviour
    {
        private const string WheelName = "[Rearranged 264T handbrake]";
        // Car space. The S060 mounts it .034 m proud of its wall; this wall's face is at z -1.53.
        internal static readonly Vector3 Hub = new Vector3(-.522f, 2.79f, -1.496f);
        private TrainCar car;
        private bool given, fitted; // the brake itself, and its wheel

        internal static void Register(Harmony harmony)
        {
            foreach (var patch in new[] { typeof(Reading), typeof(Setting), typeof(TenderCoupled) })
                harmony.CreateClassProcessor(patch).Patch();
        }

        // The brake itself must exist before DV restores the saved position; the wheel follows with the body.
        internal static void Prepare(TrainCar car, JObject arrangement)
        {
            if (car != null && car.brakeSystem != null && TankVehicle.Is(car) && !MultiplayerSync.InSession &&
                WheelArrangement.IsTank((int?)arrangement?["arrangement"] ?? -1)) Give(car);
        }
        private static TankHandbrake Give(TrainCar car)
        {
            var owner = car.GetComponent<TankHandbrake>();
            if (owner == null)
            {
                owner = car.gameObject.AddComponent<TankHandbrake>();
                owner.car = car;
                car.InteriorLoaded += owner.Loaded;
            }
            owner.given = car.brakeSystem.hasHandbrake = true;
            return owner;
        }

        internal static void Set(TrainCar car, bool tank)
        {
            if (car == null || car.brakeSystem == null) return;
            var owner = tank ? Give(car) : car.GetComponent<TankHandbrake>();
            if (!tank && owner != null && owner.given)
            {
                if (car.brakeSystem.handbrakePosition > 0f) car.brakeSystem.SetHandbrakePosition(0f);
                owner.given = car.brakeSystem.hasHandbrake = false;
            }
            if (owner == null || owner.fitted == tank) return;
            owner.fitted = tank;
            owner.Reload();
        }

        // DV gathers a cab's controls once, when the cab loads. Reload it natively, as BodyLengthCab does.
        private void Reload()
        {
            if (car.loadedInterior == null || (Find(car.loadedInterior) != null) == fitted) return;
            if (car.blockInteriorLoading) { Main.Logger.Warning($"{car.ID}: the handbrake wheel follows when the cab next loads."); return; }
            try { car.UnloadInterior(); car.LoadInterior(); }
            catch (Exception ex) { Main.Logger.LogException($"The cab of {car.ID} could not be reloaded for its handbrake", ex); }
        }

        private static Transform Find(GameObject cab) => cab.transform.Find(WheelName);

        private void Loaded(GameObject cab)
        {
            if (cab == null || !fitted || car.isExploded || Find(cab) != null) return;
            try
            {
                if (!Globals.G.Types.TryGetLivery("LocoS060", out var donor) || !donor.interiorPrefab)
                    throw new InvalidOperationException("The native S060 cab is required.");
                Fit(cab, car.interior, donor.interiorPrefab.transform);
            }
            catch (Exception ex) { Main.Logger.LogException("The S060 handbrake wheel could not be fitted; the driving panel still works it", ex); }
        }

        internal static HandbrakeFeeder Fit(GameObject cab, Transform frame, Transform donor)
        {
            var wheel = donor.Find("Back/Handbrake");
            var label = donor.Find("LocoS060_Interior_Labels/Handbrake");
            if (wheel == null) throw new InvalidOperationException("The S060 handbrake was not found.");
            var root = new GameObject(WheelName).transform;
            root.SetParent(cab.transform, false);
            root.SetPositionAndRotation(frame.TransformPoint(Hub), frame.rotation);
            // Native controls build their hinge a frame after they wake, so pose them in this one.
            var copy = Instantiate(wheel.gameObject, root, false).transform;
            var offset = copy.localPosition;
            copy.localPosition = Vector3.zero;
            if (label != null) Instantiate(label.gameObject, root, false).transform.localPosition = label.localPosition - offset;

            var feeder = copy.GetComponentInChildren<HandbrakeFeeder>(true);
            if (feeder == null) throw new InvalidOperationException("The S060 handbrake has no feeder.");
            var feeders = cab.AddComponent<HandbrakeFeedersController>();
            feeders.entries = new[] { feeder };
            var keys = cab.GetComponent<InteractablesKeyboardControl>();
            if (keys != null) keys.entries = (keys.entries ?? new AKeyboardInput[0]).Concat(copy.GetComponentsInChildren<AKeyboardInput>(true)).ToArray();
            return feeder;
        }

        private void OnDestroy() { if (car != null) car.InteriorLoaded -= Loaded; }

        // DV gives the S282 a virtual handbrake that works its tender's. With a brake of its own, use that.
        [HarmonyPatch(typeof(S282VirtualHandbrake), nameof(S282VirtualHandbrake.Value), MethodType.Getter)]
        private static class Reading
        {
            private static bool Prefix(TrainCar ___car, ref float __result)
            {
                if (!___car.brakeSystem.hasHandbrake) return true;
                __result = ___car.brakeSystem.handbrakePosition;
                return false;
            }
        }
        [HarmonyPatch(typeof(S282VirtualHandbrake), nameof(S282VirtualHandbrake.Set))]
        private static class Setting
        {
            private static bool Prefix(TrainCar ___car, float value)
            {
                if (!___car.brakeSystem.hasHandbrake) return true;
                ___car.brakeSystem.SetHandbrakePosition(value);
                return false;
            }
        }
        [HarmonyPatch(typeof(S282VirtualHandbrake), "RearCouplerOnCoupled")]
        private static class TenderCoupled { private static bool Prefix(TrainCar ___car) => !___car.brakeSystem.hasHandbrake; }
    }
}
#endif
