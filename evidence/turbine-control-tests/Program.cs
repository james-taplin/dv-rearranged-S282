using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RearrangedS282;

// Offline checks for the Turbine's three-notch reverser and plume remap (TurbineControlRules).
// The native S282 figures come from resources.assets (LocoS282A): throttleMaxFlow 6 kg/s,
// exhaust passive 0.6, entrainment 1.95; the turbine rated ahead flow is TurbineDrive.AheadFlow 5.9.
internal static class Program
{
    private static int checks, failures;
    private static readonly List<string> failed = new List<string>();

    private static void Check(bool ok, string what)
    {
        checks++;
        if (ok) return;
        failures++;
        if (failed.Count < 40) failed.Add(what);
    }

    // TurbineDrive.Tick: requested = port > .05 ? 1 : port < -.05 ? -1 : 0, port = control x 2 - 1.
    private static int DriveRequest(float control)
    {
        float port = control * 2f - 1f;
        return port > .05f ? 1 : port < -.05f ? -1 : 0;
    }

    private static int Main(string[] args)
    {
        const float F = TurbineControlRules.Forward, N = TurbineControlRules.Neutral, R = TurbineControlRules.Reverse;
        var notches = new[] { R, N, F };

        // Notches and the drive agree on direction.
        Check(TurbineControlRules.Direction(F) == 1 && DriveRequest(F) == 1, "forward notch engages ahead");
        Check(TurbineControlRules.Direction(N) == 0 && DriveRequest(N) == 0, "neutral notch closes admission");
        Check(TurbineControlRules.Direction(R) == -1 && DriveRequest(R) == -1, "reverse notch engages astern");

        // Nudges move one notch; drags go to the nearest; a notch stays put.
        Check(TurbineControlRules.Step(N, .55f) == F, "neutral nudged forward goes to full forward");
        Check(TurbineControlRules.Step(N, .45f) == R, "neutral nudged back goes to full reverse");
        Check(TurbineControlRules.Step(F, .9f) == N, "forward nudged back goes to neutral");
        Check(TurbineControlRules.Step(R, .1f) == N, "reverse nudged forward goes to neutral");
        Check(TurbineControlRules.Step(F, .05f) == R, "forward dragged to the reverse end goes to reverse");
        Check(TurbineControlRules.Step(R, .95f) == F, "reverse dragged to the forward end goes to forward");
        foreach (var n in notches) Check(TurbineControlRules.Step(n, n) == n, $"notch {n} is stable");

        // Refusals: moving ahead, reverse is refused to neutral; neutral and ahead stay allowed.
        float s = TurbineControlRules.Settle(F, .05f, 1, false, out bool refused);
        Check(refused && s == N, "reverse while moving ahead is refused to neutral");
        s = TurbineControlRules.Settle(N, .4f, 1, false, out refused);
        Check(refused && s == N, "reverse from neutral while still rolling ahead is refused");
        s = TurbineControlRules.Settle(F, .9f, 1, false, out refused);
        Check(!refused && s == N, "neutral while moving is allowed");
        s = TurbineControlRules.Settle(N, .6f, 1, false, out refused);
        Check(!refused && s == F, "back to the engaged direction while moving is allowed");
        s = TurbineControlRules.Settle(N, .4f, 1, true, out refused);
        Check(!refused && s == R, "reverse at rest with the regulator closed is allowed");
        s = TurbineControlRules.Settle(N, .6f, -1, false, out refused);
        Check(refused && s == N, "ahead while moving astern is refused");

        // Exhaustive sweep: every settled result is a notch, never selects a refused direction,
        // and is something the drive reads as that same direction.
        int sweep = 0;
        foreach (var from in notches)
            for (int i = 0; i <= 200; i++)
                foreach (var engaged in new[] { -1, 0, 1 })
                    foreach (var atRest in new[] { false, true })
                    {
                        float c = i / 200f;
                        float r = TurbineControlRules.Settle(from, c, engaged, atRest, out bool no);
                        int dir = TurbineControlRules.Direction(r);
                        Check(notches.Contains(r), $"settle {from}->{c} gives a notch");
                        Check(DriveRequest(r) == dir, $"settle {from}->{c} reads the same in the drive");
                        Check(atRest || dir == 0 || dir == engaged, $"settle {from}->{c} engaged {engaged} moving never selects a refused direction");
                        Check(!no || r == N, $"refusal {from}->{c} goes to neutral");
                        sweep++;
                    }

        // Plume remap against the native S282 exhaust.
        const float engineMax = 6f, passive = .6f, entrain = 1.95f, aheadFlow = 5.9f;
        float idle = TurbineControlRules.StationaryLevel(engineMax, passive, entrain);
        Check(Math.Abs(idle - passive / (engineMax + passive + entrain * engineMax)) < 1e-6f, "stationary level is passive over native max total");
        Check(TurbineControlRules.PlumeMap(idle, idle) == idle, "stationary plume unchanged");
        Check(TurbineControlRules.PlumeMap(0f, idle) == 0f, "no-flow plume unchanged");
        float previous = -1f;
        for (int i = 0; i <= 250; i++)
        {
            float v = i / 200f;
            float m = TurbineControlRules.PlumeMap(v, idle);
            Check(m >= previous - 1e-6f, $"plume map rises at {v}");
            previous = m;
        }
        float full = TurbineControlRules.TotalFlowNormalized(aheadFlow, engineMax, passive, entrain);
        float fullMapped = TurbineControlRules.PlumeMap(full, idle);
        Check(full > .95f, "native reading at full turbine flow is near the top of the scale");
        Check(fullMapped < full && Math.Abs(fullMapped - TurbineControlRules.PlumeCap) < .02f, "full turbine flow reads as a heavily worked plume, not the maximum");
        var table = new List<object>();
        foreach (var share in new[] { 0f, .05f, .1f, .2f, .35f, .5f, .75f, 1f })
        {
            float flow = aheadFlow * share;
            float native = TurbineControlRules.TotalFlowNormalized(flow, engineMax, passive, entrain);
            float mapped = TurbineControlRules.PlumeMap(native, idle);
            if (share > 0f && share <= .2f) Check(mapped > native, $"low flow {share:P0} plume lifted");
            table.Add(new { regulatorShare = share, exhaustKgPerS = Math.Round(flow, 3), nativeReading = Math.Round(native, 4), turbineReading = Math.Round(mapped, 4) });
        }

        var report = new
        {
            passed = failures == 0,
            checks,
            failures,
            failed,
            selectorSweepCases = sweep,
            stationaryLevel = Math.Round(idle, 4),
            fullFlowNativeReading = Math.Round(full, 4),
            fullFlowTurbineReading = Math.Round(fullMapped, 4),
            plumeTable = table
        };
        string json = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        if (args.Length > 0) File.WriteAllText(args[0], json);
        Console.WriteLine(json);
        return failures == 0 ? 0 : 1;
    }
}
