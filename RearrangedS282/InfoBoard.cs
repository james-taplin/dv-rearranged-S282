#if B99_ALL_STANDARD
using System.Collections.Generic;
using DV.HUD;
using DV.Localization;
using DV.ThingTypes.TransitionHelpers;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    // James, 16 Dec 2026: the info boards (and the HUD panel that copies them) follow the
    // rearrangement: the class digits of the locomotive's name, and the real mass and coupled
    // length of locomotive and tender. The game writes all three once, when the car is created.
    // This compares them once a second, which covers radio changes, saves, multiplayer sync,
    // restoring to stock and pooled cars without hooking each of those.
    internal sealed class InfoBoard : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<TrainCarPlatesController, List<TrainCarPlate>> Plates =
            AccessTools.FieldRefAccess<TrainCarPlatesController, List<TrainCarPlate>>("trainCarPlates");

        private TrainCar car;
        private TrainCarPlatesController controller;
        private float next;

        // James, 16 Dec 2026: the B99 build registers its patches one by one (no PatchAll), and
        // these two were never registered, so no board was ever rewritten on any path: radio,
        // random spawn, structural test or load. Called from Main.Load with the others.
        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(PlatesCreated)).Patch();
            harmony.CreateClassProcessor(typeof(CabHud)).Patch();
        }

        // The game's own label with the class digits replaced: S282-730A to S080-730A,
        // S4884-730A, or ST686-730A for the turbine. Anything else is left alone.
        internal static string Name(TrainCar car, string livery)
        {
            // The 2-6-4T vehicle takes its number from the S282's name, like every other arrangement.
            if (TankVehicle.Is(car)) livery = DV.ThingTypes.TrainCarType.LocoSteamHeavy.ToV2().parentType.localizationKey;
            string stock = LocalizationAPI.L(livery);
            var rearranger = car.GetComponent<WheelRearranger>();
            if (rearranger == null || !S282Target.IsCanonical(car)) return stock;
            int id = (int)rearranger.currentWA;
            if (id == (int)WheelArrangementType.s282 || !WheelArrangement.IsSupportedId(id)) return stock;
            string digits = WheelArrangement.WheelArrangementNames[id].Split(' ')[0].Replace("-", "");
#if B99_TURBINE_TRIAL
            if (id == (int)WheelArrangementType.s686Turbine) return stock.Replace("S282", "ST" + digits);
#endif
            return stock.Replace("282", digits);
        }

        // James, 16 Dec 2026: the tenders take the stock tender's label with a letter for the
        // choice: -730BS short, -730BV Venti (long), -730BP powered; the regular one stays -730B.
        internal static string TenderName(TrainCar car)
        {
            string livery = car.carLivery.id;
            var engine = car.transform.Find("[Rearranged tender engine]");
            string letter = engine != null && engine.gameObject.activeSelf ? "P"
                : livery == BodyLengthTender.ShortLivery ? "S"
                : livery == BodyLengthTender.LongLivery ? "V"
                : livery == BodyLengthTender.RegularLivery ? "" : null;
            if (letter == null) return null;
            return LocalizationAPI.L(DV.ThingTypes.TrainCarType.Tender.ToV2().parentType.localizationKey) + letter;
        }

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            if (car == null) car = GetComponent<TrainCar>();
            if (controller == null) controller = GetComponent<TrainCarPlatesController>();
            if (car == null || controller == null || car.massController == null) return;
            string type = TenderName(car) ?? Name(car, car.carLivery.parentType.localizationKey);
            string mass = Mathf.RoundToInt(car.massController.CarMass) + "kg";
            string length = $"{car.InterCouplerDistance:0.#}m";
            string massLength = mass + length.PadLeft(TrainCarPlate.VEHICLE_INFO_CHARACTERS_PER_ROW - mass.Length);
            if (controller.carTypeText == type && controller.carMassLengthText == massLength) return;
            var plates = Plates(controller);
            if (plates == null) return;
            controller.carTypeText = type;
            controller.carMassLengthText = massLength;
            foreach (var plate in plates)
            {
                if (plate == null) continue;
                plate.carType.text = type;
                plate.carMassLength.text = massLength;
            }
            // The only public way to raise ValueChanged, which the HUD panel listens to.
            controller.OverrideId(controller.carIdText);
        }

        [HarmonyPatch(typeof(TrainCarPlatesController), nameof(TrainCarPlatesController.CreateTrainCarPlates))]
        private static class PlatesCreated
        {
            private static void Postfix(TrainCarPlatesController __instance, TrainCar trainCar)
            {
                var type = trainCar.carType;
                string livery = trainCar.carLivery?.id;
                if (!S282Target.IsType(trainCar) && type != DV.ThingTypes.TrainCarType.Tender &&
                    livery != BodyLengthTender.ShortLivery && livery != BodyLengthTender.LongLivery) return;
                var board = __instance.GetComponent<InfoBoard>();
                if (board == null) board = __instance.gameObject.AddComponent<InfoBoard>();
                board.car = trainCar; board.controller = __instance; board.next = 0f;
            }
        }

        // The loco type beside the cab controls on the HUD is written from the livery name.
        [HarmonyPatch(typeof(LocoHUDProvider), "HUDChanged")]
        private static class CabHud
        {
            private static void Postfix(HUDInterfacer.HUDChangeEvent __0)
            {
                var loco = __0.newBase != null ? __0.newBase.car : null;
                if (loco == null || !__0.newManager || !__0.newControls || !S282Target.IsType(loco)) return;
                var label = __0.newControls.text.locoTypeText;
                if (label) label.SetTextValue(Name(loco, loco.carLivery.localizationKey));
            }
        }
    }
}
#endif
