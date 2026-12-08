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
    // Optional player power boost (Settings.powerBoost*), per locomotive.
    // Native S282 (DV.Simulation): the boiler explodes when pressure exceeds
    // safetyValveOpeningPressure x explosionPressureThreshold(body health)
    // (curve 0.5 at 0% to 3.0 at 100%), and the firebox burns at most
    // maxCoalCapacity / burnTime kg/s (150 / 120 s). The boost raises both
    // safety-valve pressures by BoostBar (15 to 17.8 bar; the cab gauge reads
    // 1-19 bar), the coal capacity by FireboxScale, and halves the curve's
    // climb with health (0.5 to 1.75: explodes at working pressure below 40%
    // health instead of 20%). Low-water (crown sheet) explosions are unchanged.
    // The instance-owned definitions and the live components' copies change
    // together and the exact originals are restored.
    internal sealed class PowerBoost : MonoBehaviour
    {
        internal const float BoostBar = 2.8f, FireboxScale = 1.2f, FlowScale = CylinderCalibration.BoostFlowScale; // regulator/valve steam flow
        private static readonly FieldInfo BoilerOpen = Field(typeof(Boiler), "safetyValveOpeningPressure"),
            BoilerClose = Field(typeof(Boiler), "safetyValveClosingPressure"), BoilerCurve = Field(typeof(Boiler), "explosionPressureThreshold"),
            Capacity = Field(typeof(Firebox), "maxCoalCapacity"), Rate = Field(typeof(Firebox), "maxCombustionRate"),
            Heat = Field(typeof(Firebox), "maxHeatOutput"), Coal = Field(typeof(Firebox), "coalMass"),
            BurnTime = Field(typeof(Firebox), "burnTime"), Efficiency = Field(typeof(Firebox), "efficiencyAtMaxCombustion"),
            CapacityReadOut = Field(typeof(Firebox), "coalCapacityReadOut");
        private const float CoalHeatContent = 3.2e7f; // Firebox.COAL_HEAT_CONTENT

        private TrainCar car;
        private Boiler boiler;
        private Firebox firebox;
        private BoilerDefinition boilerDefinition;
        private FireboxDefinition fireboxDefinition;
        private float open, close, capacity, rate, heat;
        private AnimationCurve curve;
        internal bool Active { get; private set; }

        private static FieldInfo Field(Type type, string name) =>
            AccessTools.Field(type, name) ?? throw new MissingFieldException(type.Name, name);

        // Excluded: the native 2-8-2, the singles, the Turbine and the unpowered 4-0-4.
        internal static bool Wanted(int id, Settings settings)
        {
            if (settings == null || id == (int)WheelArrangementType.s282 || WheelArrangement.IsSingleDriver(id) ||
                id == (int)WheelArrangementType.s686Turbine || id == (int)WheelArrangementType.s404 || !WheelArrangement.IsSupportedId(id))
                return false;
            if (CompoundSteamCircuit.Supports(id)) return settings.powerBoostCompound;
            return WheelArrangement.IsArticulatedId(id) ? settings.powerBoostSimple : settings.powerBoostConventional;
        }

        internal static void Set(TrainCar car, bool wanted)
        {
            var owner = car.GetComponent<PowerBoost>();
            if (!wanted && owner == null) return;
            owner ??= car.gameObject.AddComponent<PowerBoost>();
            owner.Bind(car);
            if (wanted == owner.Active) return;
            try { if (wanted) owner.Boost(); else owner.Restore(); }
            catch { owner.Restore(); throw; }
            Main.Logger.Log(wanted
                ? $"Power boost on: safety valve {owner.open + BoostBar:F1} bar, firebox {owner.capacity * FireboxScale:F0} kg, explosion margin halved."
                : "Power boost off: native boiler and firebox restored.");
        }

        private void Bind(TrainCar target)
        {
            var flow = target.SimController?.simFlow;
            var liveBoiler = flow?.OrderedSimComps.OfType<Boiler>().SingleOrDefault();
            var liveFirebox = flow?.OrderedSimComps.OfType<Firebox>().SingleOrDefault();
            if (liveBoiler == null || liveFirebox == null) throw new InvalidOperationException("The native S282 boiler and firebox must be initialized first.");
            if (ReferenceEquals(boiler, liveBoiler) && ReferenceEquals(firebox, liveFirebox) && car == target) return;
            if (Active) throw new InvalidOperationException("The boosted boiler or firebox was replaced before being restored.");
            var order = target.SimController.connectionsDefinition.executionOrder;
            var bd = order.OfType<BoilerDefinition>().Single();
            var fd = order.OfType<FireboxDefinition>().Single();
            // Never edit a prefab or shared definition through its reference.
            if (!bd.transform.IsChildOf(target.transform) || !fd.transform.IsChildOf(target.transform))
                throw new InvalidOperationException("Boiler or firebox definition is not owned by this locomotive instance.");
            car = target; boiler = liveBoiler; firebox = liveFirebox; boilerDefinition = bd; fireboxDefinition = fd;
            open = bd.safetyValveOpeningPressure; close = bd.safetyValveClosingPressure; curve = bd.explosionPressureThreshold;
            capacity = (float)Capacity.GetValue(liveFirebox); rate = (float)Rate.GetValue(liveFirebox); heat = (float)Heat.GetValue(liveFirebox);
            if (!(open > close) || curve == null || curve.length == 0 || !(capacity > 0f) || fd.maxCoalCapacity != capacity ||
                (float)BoilerOpen.GetValue(liveBoiler) != open || (float)BoilerClose.GetValue(liveBoiler) != close)
                throw new InvalidOperationException("Native boiler or firebox values differ from their definitions.");
        }

        // Halve the rise of the explosion factor with body health, keeping its 0% value.
        private static AnimationCurve HalvedMargin(AnimationCurve native)
        {
            float start = native.Evaluate(0f);
            return new AnimationCurve(native.keys.Select(k => new Keyframe(k.time, start + (k.value - start) * .5f,
                k.inTangent * .5f, k.outTangent * .5f, k.inWeight, k.outWeight) { weightedMode = k.weightedMode }).ToArray())
                { preWrapMode = native.preWrapMode, postWrapMode = native.postWrapMode };
        }

        private void Boost()
        {
            var boosted = HalvedMargin(curve);
            WriteBoiler(open + BoostBar, close + BoostBar, boosted);
            float cap = capacity * FireboxScale;
            float maxRate = cap / (float)BurnTime.GetValue(firebox);
            WriteFirebox(cap, maxRate, maxRate * CoalHeatContent * (float)Efficiency.GetValue(firebox));
            Active = true;
        }

        private void Restore()
        {
            if (boiler == null) return;
            WriteBoiler(open, close, curve);
            WriteFirebox(capacity, rate, heat);
            // Coal above the native grate capacity is spilled, never kept as extra heat.
            if ((float)Coal.GetValue(firebox) > capacity) Coal.SetValue(firebox, capacity);
            Active = false;
        }

        private void WriteBoiler(float opening, float closing, AnimationCurve threshold)
        {
            boilerDefinition.safetyValveOpeningPressure = opening; boilerDefinition.safetyValveClosingPressure = closing;
            boilerDefinition.explosionPressureThreshold = threshold;
            BoilerOpen.SetValue(boiler, opening); BoilerClose.SetValue(boiler, closing); BoilerCurve.SetValue(boiler, threshold);
        }

        private void WriteFirebox(float cap, float maxRate, float maxHeat)
        {
            fireboxDefinition.maxCoalCapacity = cap;
            Capacity.SetValue(firebox, cap); Rate.SetValue(firebox, maxRate); Heat.SetValue(firebox, maxHeat);
            ((Port)CapacityReadOut.GetValue(firebox)).Value = cap;
        }

        internal static bool ResetForPool(TrainCar car)
        {
            var owner = car.GetComponent<PowerBoost>();
            if (owner == null || !owner.Active) return true;
            try { owner.Restore(); return true; }
            catch (Exception ex) { Main.Logger.LogException("Power boost restoration before pooling failed", ex); return false; }
        }
    }
}
#endif
