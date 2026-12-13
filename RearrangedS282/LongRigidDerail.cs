#if B99_ALL_STANDARD
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    // James, 3 Dec 2026 (3.1.2): long rigid driver groups derail more readily on tight curves.
    // B99's TrainStress.FixedUpdate tests the instantaneous stress against DerailStressThreshold to
    // start buildup, then adds dt * stress * DerailBuildUpMultiplier; the old (excluded)
    // ChangeDerailThreshold patch moved only the later buildup threshold. Here both native reads of
    // `stress` in that method (the start gate and the increment) read a value whose lateral (x)
    // component is weighted for the car's longest rigid group (CurveDragModel.DerailLateralWeight).
    // The stored stress, the squeal/debug readers and every other car are untouched; cars without
    // an entry, stock S282, tangent track and non-authority multiplayer peers read native stress.
    // Initial A/B targets, not game-tested: 5 km/h (10-coupled), 10 (12-coupled), 25 (4-14-4).
    internal static class LongRigidDerail
    {
        private sealed class Entry
        {
            public TrainCar Car;
            public WheelArrangementType Arrangement;
            public int Axles;
            public float DeltaKmh, Span, Curvature, NextLog;
            public bool Building;
        }
        private static readonly Dictionary<TrainStress, Entry> entries = new Dictionary<TrainStress, Entry>();
        private static readonly FieldInfo StressField = AccessTools.Field(typeof(TrainStress), nameof(TrainStress.stress));
        private static readonly MethodInfo WeightedMethod = AccessTools.Method(typeof(LongRigidDerail), nameof(Weighted));

        // Called by the locomotive's curving step (simulation authority only); delta <= 0 clears.
        internal static void Set(TrainCar car, float deltaKmh, WheelArrangementType arrangement, int axles, float span, float curvature)
        {
            var stress = car != null ? car.stress : null;
            if (stress == null) return;
            if (!(deltaKmh > 0f)) { Clear(car); return; }
            if (!entries.TryGetValue(stress, out var entry) || entry.Arrangement != arrangement)
            {
                entries[stress] = entry = new Entry { Car = car, Arrangement = arrangement };
                Main.Logger.Log($"RigidStress {car.ID} {arrangement} armed axles={axles} span={span:F2}m");
            }
            entry.DeltaKmh = deltaKmh;
            entry.Axles = axles;
            entry.Span = span;
            entry.Curvature = curvature;
        }

        internal static void Clear(TrainCar car)
        {
            if (car != null && car.stress != null && entries.Remove(car.stress))
                Main.Logger.Log($"RigidStress {car.ID} cleared derailed={car.derailed}");
        }

        // Replaces `this.stress` at the native start gate and buildup increment.
        private static float Weighted(TrainStress stress)
        {
            if (stress == null || entries.Count == 0 || !entries.TryGetValue(stress, out var entry) || entry.Car == null || entry.Car.rb == null)
                return stress != null ? stress.stress : 0f;
            float speed = entry.Car.rb.velocity.magnitude * 3.6f;   // the native gate speed
            float minKmh = DV.Globals.G != null && DV.Globals.G.GameParams != null ? DV.Globals.G.GameParams.DerailMinVelocity : 10f;
            float w = (float)CurveDragModel.DerailLateralWeight(speed, entry.DeltaKmh, minKmh);
            var v = stress.stressVector;
            float weighted = new Vector3(v.x * w, v.y, v.z).magnitude;
            var parameters = DV.Globals.G != null ? DV.Globals.G.GameParams : null;
            if (parameters != null)
            {
                bool building = weighted > parameters.DerailStressThreshold;
                float now = Time.fixedTime;
                if ((now >= entry.NextLog && speed > .1f) || (building && !entry.Building))
                {
                    entry.NextLog = now + 1f;
                    Main.Logger.Log($"RigidStress {entry.Car.ID} {entry.Arrangement} read t={now:F2} axles={entry.Axles} span={entry.Span:F2}m " +
                        $"R={1f / entry.Curvature:F1}m kmh={speed:F2} min={minKmh:F2} delta={entry.DeltaKmh:F2} " +
                        $"raw={stress.stress:F5} x={v.x:F5} weight={w:F4} weighted={weighted:F5} gate={parameters.DerailStressThreshold:F5} " +
                        $"buildup={stress.derailBuildUp:F5}/{parameters.DerailBuildUpThreshold:F5}");
                }
                entry.Building = building;
            }
            return weighted;
        }

        [HarmonyPatch(typeof(TrainStress), "FixedUpdate")]
        internal static class FixedUpdatePatch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = new List<CodeInstruction>(instructions);
                var reads = new List<int>();
                for (int i = 1; i < code.Count; i++)
                    if (code[i].opcode == OpCodes.Ldfld && Equals(code[i].operand, StressField) && code[i - 1].opcode == OpCodes.Ldarg_0)
                        reads.Add(i);
                // Native shape (B99): exactly the start-gate and increment reads. Anything else: leave native.
                if (reads.Count != 2)
                {
                    Main.Logger.Warning($"Long-rigid derail stress not applied: TrainStress.FixedUpdate has {reads.Count} stress reads, expected 2.");
                    return code;
                }
                foreach (int i in reads)
                {
                    code[i].opcode = OpCodes.Call;
                    code[i].operand = WeightedMethod;
                }
                Main.Logger.Log("Long-rigid derail stress: weighting the TrainStress start gate and buildup increment.");
                return code;
            }
        }
    }
}
#endif
