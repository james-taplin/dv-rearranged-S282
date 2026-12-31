#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.ServicePenalty;
using DV.Simulation.Cars;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using DV.ThingTypes;
using HarmonyLib;
using LocoSim.Implementations;
using LocoSim.Resources;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // James, 29 Dec 2026: a tender coupled to a tank engine must not feed it. DV's broadcast provider takes
    // the tender gauges when it couples (always before our supplies on a save load) and blanks them when it
    // uncouples, and the engine's own demand would be drawn from the tender as well as the tanks.
    internal static class TankLinks
    {
        internal static bool IsTank(TrainCar car) =>
            car != null && WheelArrangement.IsTank(car.GetComponent<BodyLengthRestoration>()?.Arrangement ?? -1);

        internal static bool Refused(TrainCar own, TrainCar other, string tag) =>
            tag != null && tag.StartsWith("TENDER_", StringComparison.Ordinal) && (IsTank(own) || IsTank(other));

        [HarmonyPatch(typeof(BroadcastPortValueProvider), "OnCoupled")]
        internal static class Supplies
        {
            private static bool Prefix(BroadcastPortValueProvider __instance, TrainCar ___car, CoupleEventArgs e) =>
                !Refused(___car, e?.otherCoupler?.train, __instance.connectionTag);
        }

        private static readonly AccessTools.FieldRef<S282VirtualHandbrake, TrainCar> TenderOf =
            AccessTools.FieldRefAccess<S282VirtualHandbrake, TrainCar>("tender");

        // A conversion that falls back to the 2-8-2 with a tender still coupled needs the links DV would
        // have made when they coupled. The native handler ignores links that already exist.
        internal static void Reconnect(TrainCar car)
        {
            var own = car?.rearCoupler;
            var other = own != null ? own.coupledTo : null;
            if (other == null || IsTank(car)) return;
            var couple = AccessTools.Method(typeof(BroadcastPortValueProvider), "OnCoupled");
            void Link(Coupler from, Coupler to)
            {
                var ports = from.train?.SimController?.broadcastPortController;
                if (ports?.providers == null) return;
                foreach (var provider in ports.providers)
                    if (provider != null) couple.Invoke(provider, new object[] { car, new CoupleEventArgs(from, to, false) });
            }
            Link(own, other);
            Link(other, own);
            if (car.SimController?.controlsOverrider?.Handbrake is S282VirtualHandbrake brake && TenderOf(brake) == null)
                AccessTools.Method(typeof(S282VirtualHandbrake), "RearCouplerOnCoupled").Invoke(brake, new object[] { car, new CoupleEventArgs(own, other, false) });
        }
    }

    // Career fees. DV bills start minus current for each resource its tracker found when the car was created.
    // The tank engine's containers come later, so register them, and move the start value along with every
    // transfer: no bill changes when coal and water change vehicle, and the engine is billed for what it burns.
    internal sealed class TankFees
    {
        private static readonly AccessTools.FieldRef<SimController, SimulatedCarDebtTracker> Tracker =
            AccessTools.FieldRefAccess<SimController, SimulatedCarDebtTracker>("debt");
        private static readonly AccessTools.FieldRef<SimulatedCarDebtTracker, Dictionary<ResourceType, List<ResourceContainer>>> Containers =
            AccessTools.FieldRefAccess<SimulatedCarDebtTracker, Dictionary<ResourceType, List<ResourceContainer>>>("resourceToResourceContainers");
        internal const string TenderKey = "rearrangedS282TankTransfer";
        private readonly Dictionary<ResourceContainer, DebtComponent> bills = new Dictionary<ResourceContainer, DebtComponent>();
        private SimulatedCarDebtTracker tracker;

        // Player-spawned cars have no tracker, and DV never bills them.
        private static SimulatedCarDebtTracker For(TrainCar car) => car != null && car.SimController != null ? Tracker(car.SimController) : null;

        internal void Attach(TrainCar car, ResourceContainer container, float start)
        {
            var type = container.resourceType.ConvertToDVResource();
            var bill = new DebtComponent(start, type);
            bills[container] = bill;
            var found = For(car);
            if (found == null || Containers(found).ContainsKey(type)) return;
            tracker = found;
            Containers(found).Add(type, new List<ResourceContainer> { container });
            var data = found.GetDebtData();
            data.trackedDebts = data.trackedDebts.Concat(new[] { bill }).ToArray();
        }
        internal float Start(ResourceContainer container) => bills.TryGetValue(container, out var bill) ? bill.StartValue : 0f;

        internal void Detach()
        {
            if (tracker != null)
            {
                foreach (var container in bills.Keys)
                {
                    var type = container.resourceType.ConvertToDVResource();
                    if (Containers(tracker).TryGetValue(type, out var held) && held.Contains(container)) Containers(tracker).Remove(type);
                }
                var data = tracker.GetDebtData();
                data.trackedDebts = data.trackedDebts.Where(d => !bills.ContainsValue(d)).ToArray();
            }
            bills.Clear();
            tracker = null;
        }

        internal void Moved(TrainCar tender, ResourceContainer container, float amount)
        {
            if (bills.TryGetValue(container, out var bill)) bill.UpdateStartValue(bill.StartValue + amount);
            var from = Bill(tender, container.resourceType.ConvertToDVResource());
            if (from == null) return;
            from.UpdateStartValue(from.StartValue - amount);
            Mark(tender);
        }
        private static DebtComponent Bill(TrainCar car, ResourceType type) => For(car)?.GetTrackedDebts()?.FirstOrDefault(d => d.Type == type);

        // DV recreates a tender's start value as a full tender on every load, so keep the lowered one with it.
        private sealed class Donor : MonoBehaviour { internal string Guid; }
        private static void Mark(TrainCar tender) =>
            (tender.GetComponent<Donor>() ?? tender.gameObject.AddComponent<Donor>()).Guid = tender.CarGUID;
        internal static void SaveTender(TrainCar tender, JObject data)
        {
            var donor = tender != null ? tender.GetComponent<Donor>() : null;
            if (donor == null || donor.Guid != tender.CarGUID) return;
            var water = Bill(tender, ResourceType.Water);
            var coal = Bill(tender, ResourceType.Coal);
            if (water != null && coal != null) data[TenderKey] = new JObject { ["water"] = water.StartValue, ["coal"] = coal.StartValue };
        }
        internal static void LoadTender(TrainCar tender, JObject data)
        {
            if (!(data?[TenderKey] is JObject start) || tender == null) return;
            var water = Bill(tender, ResourceType.Water);
            var coal = Bill(tender, ResourceType.Coal);
            if (water == null || coal == null) return;
            water.UpdateStartValue((float?)start["water"] ?? water.StartValue);
            coal.UpdateStartValue((float?)start["coal"] ?? coal.StartValue);
            Mark(tender);
        }
    }
}
#endif
