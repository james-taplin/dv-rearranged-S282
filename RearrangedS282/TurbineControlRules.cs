#if B99_TURBINE_TRIAL
using System;

namespace RearrangedS282
{
    // Unity-free rules for the Turbine's three-notch reverser (TurbineReverser) and plume remap
    // (TurbinePlume), so the offline fixture (evidence/turbine-control-tests) runs the same code.
    internal static class TurbineControlRules
    {
        // Native ReverserControl values: port = control x 2 - 1.
        internal const float Forward = 1f, Neutral = .5f, Reverse = 0f;
        // TurbineDrive engages above |port| .05, which is control .5 +/- .025.
        internal const float EngageBand = .025f, Tolerance = .002f;
        internal const float PlumeCap = .65f, PlumeSampleTop = 1.25f;

        internal static float Nearest(float control) =>
            control > Neutral + .25f ? Forward : control < Neutral - .25f ? Reverse : Neutral;

        internal static int Direction(float control) =>
            control > Neutral + EngageBand ? 1 : control < Neutral - EngageBand ? -1 : 0;

        // The notch a settled value goes to from the last notch: the nearest one, or one step
        // toward the value when it was only nudged off its notch.
        internal static float Step(float from, float control)
        {
            float nearest = Nearest(control);
            if (nearest != from || Math.Abs(control - from) <= Tolerance) return nearest;
            float step = control > from ? .5f : -.5f;
            return Math.Min(Forward, Math.Max(Reverse, from + step));
        }

        // Neutral is always allowed; otherwise only the engaged direction, or any direction at rest.
        internal static bool Allowed(int wanted, int engaged, bool atRest) => wanted == 0 || wanted == engaged || atRest;

        // The settled selector position: the stepped notch, or neutral when that direction is refused.
        internal static float Settle(float from, float control, int engaged, bool atRest, out bool refused)
        {
            float target = Step(from, control);
            refused = !Allowed(Direction(target), engaged, atRest);
            return refused ? Neutral : target;
        }

        // The value a native plume curve is read at for a Turbine exhaust total-flow value: unchanged
        // up to the stationary (passive-draft) level, then a square-root rise to PlumeCap at full flow.
        internal static float PlumeMap(float value, float idle)
        {
            if (value <= idle) return value;
            float t = Math.Min(PlumeSampleTop, Math.Max(0f, (value - idle) / Math.Max(1e-4f, 1f - idle)));
            return idle + (PlumeCap - idle) * (float)Math.Sqrt(t);
        }

        // Native SteamExhaust.InitializationAfterConnecting: maxTotalFlow = engine max + passive + entrainment x engine max.
        internal static float StationaryLevel(float engineMaxFlow, float passive, float entrainment)
        {
            float maxTotal = engineMaxFlow + passive + entrainment * engineMaxFlow;
            return maxTotal > 0f ? Math.Min(.3f, Math.Max(0f, passive / maxTotal)) : 0f;
        }

        // Native total-flow value with the damper open: (exhaust + passive + entrainment x exhaust) / max total.
        internal static float TotalFlowNormalized(float exhaust, float engineMaxFlow, float passive, float entrainment)
        {
            float maxTotal = engineMaxFlow + passive + entrainment * engineMaxFlow;
            return (exhaust + passive + entrainment * exhaust) / maxTotal;
        }
    }
}
#endif
