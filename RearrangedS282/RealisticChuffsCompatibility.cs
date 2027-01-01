#if B99_ALL_STANDARD
using HarmonyLib;
using LocoSim.Implementations;

namespace RearrangedS282
{
    // Realistic Chuffs (optional) sounds every engine from its steam chest and crank, not from its exhaust. On a
    // compound that gave the HP engine, which exhausts into the receiver, a full chimney beat and left the real LP
    // beat 15-25 dB under it; the turbine got piston beats. Correct only the chest pressure that mod is told.
    internal static class RealisticChuffsCompatibility
    {
        internal static void Register(Harmony harmony)
        {
            var type = AccessTools.TypeByName("RealisticChuffs.ChuffSynth");
            if (type == null) return;
            var chest = AccessTools.Method(type, "PortChest", new[] { typeof(ReciprocatingSteamEngine), typeof(bool) });
            if (chest == null || chest.ReturnType != typeof(float))
            {
                Main.Logger.Warning("Realistic Chuffs compatibility disabled: this version reads the steam chest differently. Compound chuffs may come from the wrong engine.");
                return;
            }
            harmony.Patch(chest, postfix: new HarmonyMethod(typeof(RealisticChuffsCompatibility), nameof(Chest)));
            Main.Logger.Log("Realistic Chuffs: compounds beat from their low-pressure engines; the turbine has no piston beat.");
        }

        private static void Chest(ReciprocatingSteamEngine __0, ref float __result)
        {
            var main = __0 as CompoundMainEngine;
#if B99_TURBINE_TRIAL
            if (main?.Turbine != null) { __result = 1f; return; }
#endif
            var extra = __0 as ArticulatedRearEngine;
            bool low = main != null && main.Circuit.Active;
            if (!low && (extra?.Compound == null || !extra.Compound.Handles(extra))) return;
            // The rear engine is the HP engine on every compound; the Erie's tender engine is a second LP engine.
            __result = low || extra.TenderMode ? (float)CompoundSteamCircuit.BlastPressure(__result) : 1f;
        }
    }
}
#endif
