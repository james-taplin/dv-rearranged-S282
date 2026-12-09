#if B99_TURBINE_TRIAL
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Simulation.Controllers;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS282
{
    // James, 9 Dec 2026 (test): Turbine chimney smoke was thin at low regulator and very dense at full.
    // The native S282 plume has two parts. SteamSmokeParticlePortReader puffs on chuff events, which
    // a turbine never sends. The particle controller's generic readers scale the steady plume by
    // exhaust.TOTAL_FLOW_NORMALIZED, the (blower + exhaust + entrained air) flow over the native
    // maximum (S282: throttleMaxFlow 6 kg/s, passive 0.6, entrainment 1.95, so 18.3 kg/s). The
    // turbine's 5.9 kg/s at full admission, from a standstill, holds that near 0.98, where a piston
    // S282 only touches it briefly at full regulator and long cut-off.
    //
    // The draft (exhaust.AIR_FLOW) and the port are untouched. Only this car's plume curves are
    // remapped: through the stationary level (passive draft only) a value reads as before; above it,
    // a square-root rise lifts the low flows that piston chuffs would otherwise fill, toward a cap of
    // a heavily worked piston plume at full flow. The instance's original curves are restored.
    internal sealed class TurbinePlume
    {
        private const float Cap = TurbineControlRules.PlumeCap, SampleTop = TurbineControlRules.PlumeSampleTop;
        private const int Samples = 40;

        private readonly List<(ParticlesPortReadersController.ParticlePortReader.PortParticleUpdateDefinition Updater,
            ParticlesPortReadersController.ParticlePortReader.PropertyChangeDefinition Property, AnimationCurve Original)> swapped =
            new List<(ParticlesPortReadersController.ParticlePortReader.PortParticleUpdateDefinition,
                ParticlesPortReadersController.ParticlePortReader.PropertyChangeDefinition, AnimationCurve)>();
        private Port port;

        internal static TurbinePlume Apply(TrainCar car)
        {
            var flow = car.SimController?.simFlow;
            var exhaust = flow?.OrderedSimComps.OfType<SteamExhaust>().FirstOrDefault();
            var controller = car.SimController?.particlesController;
            if (exhaust == null || controller?.particlePortReaders == null)
            {
                Main.Logger.Warning("Turbine plume: the native exhaust or particle readers were not found; the plume is left native.");
                return null;
            }
            string id = exhaust.totalFlowNormalizedReadOut.id;
            float idle = TurbineControlRules.StationaryLevel(exhaust.engineMaxFlowReader.Value, exhaust.passiveExhaust, exhaust.entrainmentRatio);

            var plume = new TurbinePlume { port = exhaust.totalFlowNormalizedReadOut };
            foreach (var reader in controller.particlePortReaders)
                foreach (var updater in reader.particleUpdaters ?? Enumerable.Empty<ParticlesPortReadersController.ParticlePortReader.PortParticleUpdateDefinition>())
                {
                    if (!string.Equals(updater.portId, id, StringComparison.Ordinal) || updater.propertiesToUpdate == null) continue;
                    foreach (var property in updater.propertiesToUpdate)
                    {
                        if (property.propertyChangeCurve == null || property.propertyChangeCurve.length == 0) continue;
                        plume.swapped.Add((updater, property, property.propertyChangeCurve));
                        property.propertyChangeCurve = Remap(property.propertyChangeCurve, idle);
                    }
                }
            plume.Refresh();
            Main.Logger.Log($"Turbine plume: {plume.swapped.Count} steady smoke curve(s) remapped (stationary level {idle:F3}, full flow to {Cap:F2}).");
            return plume;
        }

        private static AnimationCurve Remap(AnimationCurve original, float idle)
        {
            var times = new List<float> { 0f };
            if (idle > 0f) times.Add(idle);
            for (int i = 1; i <= Samples; i++)
            {
                // Denser near the stationary level, where the square root bends most.
                float u = i / (float)Samples;
                times.Add(idle + (SampleTop - idle) * u * u);
            }
            var keys = times.Distinct().OrderBy(t => t).Select(t => new Keyframe(t, original.Evaluate(TurbineControlRules.PlumeMap(t, idle)))).ToArray();
            for (int i = 0; i < keys.Length; i++)
            {
                var a = keys[Math.Max(0, i - 1)];
                var b = keys[Math.Min(keys.Length - 1, i + 1)];
                float slope = b.time > a.time ? (b.value - a.value) / (b.time - a.time) : 0f;
                keys[i].inTangent = keys[i].outTangent = slope;
            }
            return new AnimationCurve(keys) { preWrapMode = original.preWrapMode, postWrapMode = original.postWrapMode };
        }

        private void Refresh()
        {
            if (port == null) return;
            foreach (var updater in swapped.Select(s => s.Updater).Distinct())
                try { updater.OnValueUpdate(port.Value); }
                catch (Exception ex) { Main.Logger.Warning("Turbine plume refresh failed: " + ex.Message); }
        }

        internal void Restore()
        {
            foreach (var (_, property, original) in swapped)
                if (property != null) property.propertyChangeCurve = original;
            Refresh();
            swapped.Clear();
            port = null;
        }
    }
}
#endif
