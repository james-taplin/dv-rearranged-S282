// Offline pre-release physics table (read-only diagnostic, not shipped).
// Runs the production CompoundSteamCycle (compiled from RearrangedS282/) for every layout in a
// structural capture: simple engines as one expansion stage exhausting near atmosphere, compounds
// as the real HP -> receiver -> LP circuit configured exactly as CompoundSteamCircuit.Configure.
// Chest volumes and flows follow ArticulatedSimulation (native main 1000 L / 6 kg/s, auxiliary
// pairs x RearCapacityFraction) and CylinderCalibration (equal simple bases; flow/chest kept).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RearrangedS282;

static class Program
{
    const double NativeBore = .61, NativeStroke = .711, NativeChestM3 = 1.0, NativeFlow = 6.0;
    const double OpenExhaustM3 = 1e5, MinCutoff = .05, MaxCutoff = .9, BoilerBarAbs = 15, BoilerC = 300;
    static readonly double RearFraction = 2 * .55 * .55 * .97 * .97 * .97 * .711 / (NativeBore * NativeBore * NativeStroke) - 1;
    static readonly CultureInfo I = CultureInfo.InvariantCulture;
    const double BoostBar = 2.8; // PowerBoost.BoostBar: safety valve 15 -> 17.8 bar
    static double Boiler = BoilerBarAbs, Flow = 1; // Flow: PowerBoost.FlowScale on boosted runs

    sealed class Engine { public string Id; public int Cyl; public double Bore, Stroke; public bool Pull; }
    sealed class Row
    {
        public int Id; public string Name; public bool Tender, Compound; public int Equalised;
        public double Radius, TenderRadius, MassKg, GripPerAxle, RefForce; public int Powered, Total;
        public List<Engine> Engines;
    }

    static int Main(string[] args)
    {
        var rows = File.ReadAllLines(args[0]).Skip(1).Select(Parse).ToList();
        var output = new List<string> { string.Join(",", "id", "name", "kind", "engines", "driverDiaM", "powered",
            "gripKN", "nativeRefKN", "start5KN", "pull30KN", "pull60KN", "steam60KgS", "start_vs_stock", "pull60_vs_stock",
            "start_vs_grip", "hp_lp_area", "receiver5Bar", "tenderStart5KN", "tender60KN", "boostStart5KN", "boostPull60KN", "boostStartGain", "boostStart_vs_grip", "boostTenderStart5KN", "note") };
        // Stock baseline from native constants (2 x 610 mm, 1.424 m drivers), independent of local three-cylinder settings.
        var stock = Simple(new[] { (2, NativeBore, NativeFlow, NativeChestM3) }, NativeStroke, .712);
        var cross = CrossCheck();
        Console.WriteLine($"Single-stage cross-check (15 bar abs, 0.75 cutoff, 300 C, 2 x 610 mm, r .712): native MeanForceN {cross.Native / 1000:F1} kN, cycle {cross.Cycle / 1000:F1} kN, ratio {cross.Cycle / cross.Native:F3}");
        Console.WriteLine($"Stock 2-8-2 baseline (native constants): start {stock.F5 / 1000:F1} kN, 30 km/h {stock.F30 / 1000:F1} kN, 60 km/h {stock.F60 / 1000:F1} kN, steam {stock.Steam60:F2} kg/s");
        foreach (var r in rows.Where(r => !r.Tender || (r.Compound && r.Id == 43)).OrderBy(r => r.Id).ThenBy(r => r.Tender))
        {
            var pull = r.Engines.Where(e => e.Pull).ToList();
            if (pull.Count == 0) continue;
            Func<Result> calc; string kind, note = "", ratio = "";
            if (r.Compound)
            {
                var lp = pull.First(e => e.Id == "steamEngine"); var hp = pull.First(e => e.Id == "rearrangedRearSteamEngine");
                var tenderLp = r.Id == 43 && r.Tender ? r.Engines.FirstOrDefault(e => e.Id == "rearrangedMiddleSteamEngine") : null;
                // Erie: the main LP takes half the LP area; the tender LP the other half (CylinderCalibration.ErieMainLowPressureShare).
                double share = r.Id == 43 ? .5 : 1, hpBore = hp.Bore, lpBore = lp.Bore;
                if (hpBore * hpBore / (lpBore * lpBore) < .7)
                {
                    // Capture predates full-size HP: rebuild from each casing's bore scale.
                    hpBore = hp.Bore / Math.Sqrt(RearFraction);
                    lpBore = lp.Bore * Math.Sqrt(CompoundSteamCycle.LowPressureAreaRatio * share);
                    note = "HP/LP rebuilt from casing scales";
                }
                double? tenderBore = tenderLp?.Bore;
                if (tenderBore.HasValue && tenderBore.Value < .8 * hpBore)
                {
                    // Capture predates the Erie LP split; at 4.4-5.2 bar the tender stays inside its grip (no adhesion cap).
                    tenderBore = hpBore * Math.Sqrt(CompoundSteamCycle.LowPressureAreaRatio * (1 - share));
                    note = (note + "; tender LP rebuilt").TrimStart(';', ' ');
                }
                double lpChest = NativeChestM3 * CompoundSteamCycle.LowPressureAreaRatio * share, hpB = hpBore, lpB = lpBore;
                calc = () => CompoundRun(hpB, lpB, hp.Stroke, r.Radius, tenderBore, r.TenderRadius, lpChest);
                kind = tenderLp != null ? "compound+tenderLP" : "compound";
                ratio = (lpBore * lpBore / (hpBore * hpBore)).ToString("F2", I);
                pull = new List<Engine> { new Engine { Cyl = 2, Bore = lpBore }, new Engine { Cyl = 2, Bore = hpBore } };
            }
            else
            {
                int n = pull.Count;
                bool eq = r.Equalised > 1;
                // Flow/chest bases: conventional main keeps native; equalised simple layouts share the stock total.
                double flow = eq ? (NativeFlow + (n - 1) * NativeFlow * RearFraction) / n : NativeFlow;
                double chest = eq ? (NativeChestM3 + (n - 1) * NativeChestM3 * RearFraction) / n : NativeChestM3;
                if (!eq && n > 1) note = "unequal simple engines";
                var engines = pull.Select(e => (e.Cyl, e.Bore, eq || e.Id == "steamEngine" ? flow : NativeFlow * RearFraction,
                    eq || e.Id == "steamEngine" ? chest : NativeChestM3 * RearFraction)).ToArray();
                double stroke = pull[0].Stroke;
                calc = () => Simple(engines, stroke, r.Radius);
                kind = n == 1 ? (pull[0].Cyl == 3 ? "conventional 3-cyl" : "conventional") : "simple x" + n;
            }
            var res = calc();
            Boiler = BoilerBarAbs + BoostBar; Flow = 1.2; var boosted = calc(); Boiler = BoilerBarAbs; Flow = 1;
            double grip = r.GripPerAxle * r.Powered;
            if (r.Id == 43) note = (note + " Erie capture predates 929cf9b5 drivers").Trim();
            output.Add(string.Join(",", r.Id, Q(r.Name + (r.Tender ? " (tender)" : "")), kind,
                Q(string.Join(" ", pull.Select(e => $"{e.Cyl}x{e.Bore * 1000:F0}"))), F(2 * r.Radius, 3), r.Powered,
                F(grip / 1000), F(r.RefForce / 1000), F(res.F5 / 1000), F(res.F30 / 1000), F(res.F60 / 1000), F(res.Steam60, 2),
                F(res.F5 / stock.F5, 2), F(res.F60 / stock.F60, 2), F(grip > 0 ? res.F5 / grip : 0, 2), ratio, r.Compound ? F(res.Receiver5, 2) : "", res.Tender5 != 0 ? F(res.Tender5 / 1000) : "", res.Tender60 != 0 ? F(res.Tender60 / 1000) : "",
                F(boosted.F5 / 1000), F(boosted.F60 / 1000), F(boosted.F5 / res.F5, 2), F(grip > 0 ? boosted.F5 / grip : 0, 2), boosted.Tender5 != 0 ? F(boosted.Tender5 / 1000) : "", Q(note)));
        }
        File.WriteAllLines(args[1], output);
        Console.WriteLine($"Wrote {output.Count - 1} rows to {args[1]}");
        return 0;
    }

    sealed class Result { public double F5, F30, F60, Steam60, Receiver5, Tender5, Tender60; }
    static double lastReceiverBar, lastTenderN;

    // One expansion stage per engine, exhausting into a 1e5 m3 receiver that stays at about 1 bar (open exhaust).
    static Result Simple((int Cyl, double Bore, double Flow, double ChestM3)[] engines, double stroke, double radius)
    {
        var res = new Result();
        foreach (var e in engines)
        {
            double bore = e.Bore * Math.Sqrt(e.Cyl / 2.0); // Stage models two double-acting cylinders
            res.F5 += Run(() => new CompoundSteamCycle(bore, 2.0, stroke, e.ChestM3, .05, e.Flow * Flow, OpenExhaustM3, 2), radius, 5, .75, false, out _, null) ;
            res.F30 += Run(() => new CompoundSteamCycle(bore, 2.0, stroke, e.ChestM3, .05, e.Flow * Flow, OpenExhaustM3, 2), radius, 30, .50, false, out _, null);
            res.F60 += Run(() => new CompoundSteamCycle(bore, 2.0, stroke, e.ChestM3, .05, e.Flow * Flow, OpenExhaustM3, 2), radius, 60, .30, false, out double steam, null);
            res.Steam60 += steam;
        }
        return res;
    }

    // As CylinderCalibration.CompoundBases and CompoundSteamCircuit.Configure: full native HP flow and chest,
    // LP chest x LowPressureAreaRatio, receiver = 2 x HP sweep, LP intake capacity = 2 x HP flow per LP engine.
    static Result CompoundRun(double hpBore, double lpBore, double stroke, double radius, double? tenderLpBore, double tenderRadius, double lpChest)
    {
        double hpFlow = NativeFlow * Flow, hpChest = NativeChestM3;
        double receiver = Math.PI * hpBore * hpBore * stroke * 2;
        int count = tenderLpBore.HasValue ? 2 : 1;
        Func<CompoundSteamCycle> make = () =>
        {
            var c = new CompoundSteamCycle(hpBore, lpBore, stroke, hpChest, lpChest, hpFlow, receiver, count);
            if (count == 2) c.LowPressure[1] = new CompoundSteamCycle.Stage(tenderLpBore.Value, stroke, NativeChestM3 * RearFraction, 2 * hpFlow);
            return c;
        };
        var res = new Result();
        res.F5 = Run(make, radius, 5, .75, true, out _, count == 2 ? tenderRadius : (double?)null); res.Receiver5 = lastReceiverBar; res.Tender5 = lastTenderN;
        res.F30 = Run(make, radius, 30, .50, true, out _, count == 2 ? tenderRadius : (double?)null);
        res.F60 = Run(make, radius, 60, .30, true, out res.Steam60, count == 2 ? tenderRadius : (double?)null); res.Tender60 = lastTenderN;
        return res;
    }

    // Steady state at a fixed road speed: 15 s settle, average force over the last 3 s.
    static double Run(Func<CompoundSteamCycle> make, double radius, double kmh, double cutoff, bool compound, out double steamKgS, double? tenderRadius)
    {
        var c = make();
        double rpm = kmh / 3.6 / (2 * Math.PI * radius) * 60;
        double tRpm = tenderRadius.HasValue && tenderRadius > 0 ? kmh / 3.6 / (2 * Math.PI * tenderRadius.Value) * 60 : rpm;
        var lpRpm = c.LowPressure.Select((_, i) => i == 0 ? rpm : tRpm).ToArray();
        double reverser = (cutoff - MinCutoff) / (MaxCutoff - MinCutoff);
        double force = 0, steam = 0, receiverSum = 0, tenderSum = 0; int samples = 0; const double step = .05;
        for (double t = 0; t < 18; t += step)
        {
            c.Advance(step, Boiler, BoilerC, 1, reverser, rpm, lpRpm, 0, false, false, MinCutoff, MaxCutoff);
            if (t < 15) continue;
            double f = c.Hp.Torque / radius;
            if (compound) for (int i = 0; i < c.LowPressure.Length; i++) f += c.LowPressure[i].Torque / (i == 0 ? radius : tenderRadius ?? radius);
            force += f; steam += c.Hp.Intake; samples++;
            receiverSum += c.Receiver.Pressure / 1e5; if (c.LowPressure.Length > 1) tenderSum += c.LowPressure[1].Torque / (tenderRadius ?? radius);
        }
        steamKgS = steam / samples; lastReceiverBar = receiverSum / samples; lastTenderN = tenderSum / samples;
        return force / samples;
    }

    static (double Native, double Cycle) CrossCheck()
    {
        double area = Math.PI / 4 * NativeBore * NativeBore;
        double native = TractiveEffortModel.MeanForceN(2, area, NativeStroke, .712, BoilerBarAbs, .75, BoilerC).Value;
        // Very low speed with an unlimited flow cap, so the chest sits at boiler pressure.
        var c = new CompoundSteamCycle(NativeBore, 2.0, NativeStroke, NativeChestM3, .05, 1000, OpenExhaustM3, 2);
        double rpm = .5 / 3.6 / (2 * Math.PI * .712) * 60, f = 0; int n = 0;
        for (double t = 0; t < 6; t += .05)
        {
            c.Advance(.05, BoilerBarAbs, BoilerC, 1, (.75 - MinCutoff) / (MaxCutoff - MinCutoff), rpm, new[] { rpm, rpm }, 0, false, false, MinCutoff, MaxCutoff);
            if (t >= 4) { f += c.Hp.Torque / .712; n++; }
        }
        return (native, f / n);
    }

    static Row Parse(string line)
    {
        var p = SplitCsv(line);
        return new Row
        {
            Id = int.Parse(p[0], I), Name = p[1], Tender = p[2] == "1", Compound = p[3] == "1", Equalised = (int)double.Parse(p[4], I),
            Radius = double.Parse(p[5], I), TenderRadius = double.Parse(p[6], I), Powered = int.Parse(p[7], I), Total = int.Parse(p[8], I),
            MassKg = double.Parse(p[9], I), GripPerAxle = double.Parse(p[10], I), RefForce = double.Parse(p[11], I),
            Engines = p[12].Split(';').Where(s => s.Length > 0).Select(s => s.Split(':')).Select(e => new Engine
            { Id = e[0], Cyl = int.Parse(e[1], I), Bore = double.Parse(e[2], I), Stroke = double.Parse(e[3], I), Pull = e[4] == "1" }).ToList()
        };
    }
    static List<string> SplitCsv(string line)
    {
        var r = new List<string>(); var cur = new System.Text.StringBuilder(); bool q = false;
        foreach (char ch in line) { if (ch == '"') q = !q; else if (ch == ',' && !q) { r.Add(cur.ToString()); cur.Clear(); } else cur.Append(ch); }
        r.Add(cur.ToString()); return r;
    }
    static string F(double v, int d = 1) => v.ToString("F" + d, I);
    static string Q(string s) => "\"" + s.Replace("\"", "'") + "\"";
}
