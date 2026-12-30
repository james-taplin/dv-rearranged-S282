#if B99_ALL_STANDARD
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS282
{
    // Tender or tank water drawn for each litre the injector puts in the boiler
    // (native Boiler.waterConsumptionMultiplier). DV's S282 uses 4 and its S060 uses 2.
    // James, 30 Dec 2026: 2 on the 2-6-4T, which has no tender, and on every compound.
    // Only the supply drawn changes; injector rate, steam and coal are untouched.
    internal sealed class BoilerWaterUse : MonoBehaviour
    {
        internal const float Reduced = 2f;
        private static readonly FieldInfo Multiplier = AccessTools.Field(typeof(Boiler), "waterConsumptionMultiplier") ??
            throw new MissingFieldException(nameof(Boiler), "waterConsumptionMultiplier");
        private Boiler boiler;
        private BoilerDefinition definition;
        private float native;

        internal static bool Wanted(int id) => id == (int)WheelArrangementType.s264T || CompoundSteamCircuit.Supports(id);

        internal static void Set(TrainCar car, bool wanted)
        {
            var owner = car.GetComponent<BoilerWaterUse>();
            if (!wanted) { if (owner != null) owner.Restore(); return; }
            var live = car.SimController?.simFlow?.OrderedSimComps.OfType<Boiler>().SingleOrDefault() ??
                throw new InvalidOperationException("The native S282 boiler must be initialized first.");
            if (owner == null) owner = car.gameObject.AddComponent<BoilerWaterUse>();
            if (ReferenceEquals(owner.boiler, live)) return;
            owner.Restore();
            var bd = car.SimController.connectionsDefinition.executionOrder.OfType<BoilerDefinition>().Single();
            // Never edit a prefab or shared definition through its reference.
            if (!bd.transform.IsChildOf(car.transform)) throw new InvalidOperationException("Boiler definition is not owned by this locomotive instance.");
            float before = (float)Multiplier.GetValue(live);
            if (!(before > 0f) || bd.waterConsumptionMultiplier != before) throw new InvalidOperationException("Native boiler water use differs from its definition.");
            owner.boiler = live; owner.definition = bd; owner.native = before;
            owner.Write(Mathf.Min(before, Reduced));
            Main.Logger.Log($"Boiler water use: {Mathf.Min(before, Reduced):0.#} L from the supply per litre (native {before:0.#}).");
        }

        private void Write(float value) { definition.waterConsumptionMultiplier = value; Multiplier.SetValue(boiler, value); }

        private void Restore()
        {
            if (boiler == null) return;
            Write(native);
            boiler = null; definition = null;
        }

        internal static bool ResetForPool(TrainCar car)
        {
            try { Set(car, false); return true; }
            catch (Exception ex) { Main.Logger.LogException("Boiler water use restoration before pooling failed", ex); return false; }
        }
    }
}
#endif
