// Three-cylinder layouts, step 1 fixture. Runs the production ThreeCylinderEngine
// against the game's own ReciprocatingSteamEngine (DV.Simulation.dll). Detached
// definitions bypass Unity's MonoBehaviour constructor only; engine construction,
// port operations and Tick are the game code.
//
// The main check: a stock engine converted in place must tick identically to an
// engine the game itself constructed with numCylinders = 3 and the same bore.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using RearrangedS282;

internal static class ThreeCylinderChecks
{
    private static int checks;
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    internal static void Check(bool value, string name) { if (!value) throw new Exception("FAILED: " + name); checks++; }
    internal static void Near(float a, float b, string name, float rel = 1e-6f) =>
        Check(Math.Abs(a - b) <= Math.Max(1e-5f, Math.Abs(b) * rel), name + $" ({a:G7} vs {b:G7})");

    private static object Get(object target, string name)
    {
        for (var t = target.GetType(); t != null; t = t.BaseType) { var f = t.GetField(name, Fields); if (f != null) return f.GetValue(target); }
        throw new MissingFieldException(name);
    }
    private static void Set(object target, string name, object value)
    {
        for (var t = target.GetType(); t != null; t = t.BaseType) { var f = t.GetField(name, Fields); if (f != null) { f.SetValue(target, value); return; } }
        throw new MissingFieldException(name);
    }
    private static string PortName(string name) => Regex.Replace(name.Replace("ReadOut", ""), "([a-z])([A-Z])", "$1_$2").ToUpperInvariant();

    internal static ReciprocatingSteamEngineDefinition Definition(JObject saved, int cylinders, float boreScale)
    {
        var def = (ReciprocatingSteamEngineDefinition)FormatterServices.GetUninitializedObject(typeof(ReciprocatingSteamEngineDefinition));
        def.ID = "steamEngine";
        foreach (var field in typeof(ReciprocatingSteamEngineDefinition).GetFields(Fields))
        {
            if (field.FieldType == typeof(float) && saved[field.Name] != null) field.SetValue(def, saved.Value<float>(field.Name));
            else if (field.FieldType == typeof(int) && saved[field.Name] != null) field.SetValue(def, saved.Value<int>(field.Name));
            else if (field.FieldType == typeof(PortReferenceDefinition))
                field.SetValue(def, new PortReferenceDefinition(PortValueType.GENERIC, PortName(field.Name)));
            else if (field.FieldType == typeof(PortDefinition))
                field.SetValue(def, new PortDefinition(field.Name == "torqueOut" ? PortType.OUT : field.Name == "healthStateExtIn" ? PortType.EXTERNAL_IN : PortType.READONLY_OUT,
                    PortValueType.GENERIC, field.Name == "torqueOut" ? "TORQUE_OUT" : PortName(field.Name)));
        }
        def.numCylinders = cylinders;
        def.cylinderBore *= boreScale;
        return def;
    }
    private static void Reference(PortReference reference, float value) => Set(reference, "defaultValue", value);
    internal static void Setup(ReciprocatingSteamEngine e, float rpm, float reverser, float throttle = 1f)
    {
        e.SetGameParams(new SimGameParams(true, true, true, 1, 1));
        Reference(e.throttleControl, throttle); Reference(e.reverserControl, reverser);
        Reference(e.cylinderCockControl, 0); Reference(e.crankRpm, rpm);
        Reference(e.intakePressure, 16); Reference(e.intakeTemperature, 350);
        Reference(e.intakeQuality, 1); Reference(e.lubricationNormalized, 1);
        e.healthStateExtIn.ExternalValueUpdate(1);
        Set(e, "steamChestSteamMass", e.steamChestVolume / SteamTables.SteamSpecificVolume(16));
        Set(e, "temperatureInCylinders", 300f);
        e.steamChestPressureReadOut.Value = 16;
        e.waterInCylindersNormalizedReadOut.Value = 0;
    }
    private static IEnumerable<FieldInfo> PortFields => typeof(ReciprocatingSteamEngine).GetFields(Fields).Where(f => f.FieldType == typeof(Port));
    private static void SameOutputs(ReciprocatingSteamEngine actual, ReciprocatingSteamEngine expected, string label)
    {
        foreach (var f in PortFields)
            Near(((Port)f.GetValue(actual)).Value, ((Port)f.GetValue(expected)).Value, label + ": " + f.Name);
    }
    private static void SameDerived(ReciprocatingSteamEngine a, ReciprocatingSteamEngine b, string label)
    {
        Check(a.numCylinders == b.numCylinders, label + " cylinder count");
        Check(((Array)Get(a, "cylinderData")).Length == ((Array)Get(b, "cylinderData")).Length, label + " cylinder array length");
        foreach (var name in new[] { "pistonRotationLead", "pistonArea", "cylinderVolume" })
            Near((float)Get(a, name), (float)Get(b, name), label + " " + name);
        Check((int)Get(a, "chuffsPerCycle") == (int)Get(b, "chuffsPerCycle"), label + " chuffsPerCycle");
        Near(a.cylinderBore, b.cylinderBore, label + " bore");
    }

    // Beats in exactly `revs` revolutions at a fixed rpm, counted from the native event port.
    private static int Beats(ReciprocatingSteamEngine e, float rpm, int revs)
    {
        int beats = 0; Action<float> count = _ => beats++;
        e.chuffEventReadOut.ValueUpdatedInternally += count;
        const int steps = 2400; float dt = 60f / rpm / steps;
        for (int i = 0; i < steps * revs; i++) e.Tick(dt);
        e.chuffEventReadOut.ValueUpdatedInternally -= count;
        return beats;
    }

    private sealed class Run { internal float MeanTorque, MinTorque, MaxTorque, Exhaust, Intake; internal int Beats; internal HashSet<int> Events = new HashSet<int>(); }
    private static Run Drive(ReciprocatingSteamEngine e, float rpm, float reverser, float seconds, float settle)
    {
        Setup(e, rpm, reverser);
        var run = new Run { MinTorque = float.MaxValue, MaxTorque = float.MinValue };
        Action<float> seen = v => { run.Beats++; run.Events.Add(UnityEngine.Mathf.RoundToInt(v)); };
        const float dt = 1f / 600f; int n = 0; double torque = 0, exhaust = 0, intake = 0;
        for (float t = 0; t < settle; t += dt) e.Tick(dt);
        e.chuffEventReadOut.ValueUpdatedInternally += seen;
        for (float t = 0; t < seconds; t += dt, n++)
        {
            e.Tick(dt);
            float q = e.torqueOut.Value; torque += q; exhaust += e.exhaustFlowReadOut.Value; intake += e.intakeFlowReadOut.Value;
            run.MinTorque = Math.Min(run.MinTorque, q); run.MaxTorque = Math.Max(run.MaxTorque, q);
        }
        e.chuffEventReadOut.ValueUpdatedInternally -= seen;
        run.MeanTorque = (float)(torque / n); run.Exhaust = (float)(exhaust / n); run.Intake = (float)(intake / n);
        return run;
    }

    internal static int Main(string[] args)
    {
        try
        {
            var saved = JObject.Parse(File.ReadAllText(args[0]));
            var report = new List<string>();
            Check(saved.Value<int>("numCylinders") == 2, "Native S282 definition is two-cylinder");

            // 1. Stock state and in-place conversion against a natively built three-cylinder engine.
            var stock = new ReciprocatingSteamEngine(Definition(saved, 2, 1f));
            var stockData = Get(stock, "cylinderData");
            var conv = new ThreeCylinderEngine(stock);
            Check(ThreeCylinderEngine.Consistent(stock), "Stock engine is consistent");
            var reference2 = new ReciprocatingSteamEngine(Definition(saved, 2, 1f));
            var native3 = new ReciprocatingSteamEngine(Definition(saved, 3, ThreeCylinderEngine.BoreScale));
            Near((float)Get(native3, "pistonRotationLead"), 1f / 3f, "Game constructor gives three cylinders a 1/3 lead");
            Check((int)Get(native3, "chuffsPerCycle") == 6, "Game constructor gives three cylinders six beats");

            conv.Apply();
            Check(conv.Active && ThreeCylinderEngine.Consistent(stock), "Converted engine is consistent");
            SameDerived(stock, native3, "In-place conversion matches game construction:");
            var data = (Array)Get(stock, "cylinderData");
            Check(data.Cast<object>().Distinct().Count() == 3 && data.Cast<object>().All(d => ReferenceEquals(Get(d, "sim"), stock)),
                "Three distinct cylinder objects bound to the converted engine");
            Near((float)Get(stock, "pistonArea") * 3f, (float)Get(reference2, "pistonArea") * 2f, "Total piston area kept", 1e-5f);
            conv.Apply();
            Check(ReferenceEquals(Get(stock, "cylinderData"), data), "Apply is idempotent");

            // 2. Tick-for-tick equality with the game-built engine over a range of conditions.
            foreach (float rpm in new[] { 8f, 30f, 50f, 120f, 300f })
                foreach (float rev in new[] { .2f, .6f, 1f, -.6f })
                {
                    var a = new ReciprocatingSteamEngine(Definition(saved, 2, 1f)); new ThreeCylinderEngine(a).Apply();
                    var b = new ReciprocatingSteamEngine(Definition(saved, 3, ThreeCylinderEngine.BoreScale));
                    Setup(a, rpm, rev); Setup(b, rpm, rev);
                    for (int i = 0; i < 1800; i++)
                    {
                        a.Tick(1f / 600f); b.Tick(1f / 600f);
                        if (i % 60 == 59) SameOutputs(a, b, $"rpm {rpm} reverser {rev} tick {i}");
                    }
                }

            // 3. Beats per revolution through the native event port, forward and reverse.
            foreach (float rpm in new[] { 60f, -60f, 240f })
            {
                var e = new ReciprocatingSteamEngine(Definition(saved, 2, 1f)); var c = new ThreeCylinderEngine(e);
                Setup(e, rpm, .6f); Check(Beats(e, rpm, 3) == 12, $"Stock: 4 beats per revolution at {rpm} rpm");
                c.Apply(); Check(Beats(e, rpm, 3) == 18, $"Converted: 6 beats per revolution at {rpm} rpm");
                c.Restore(); Check(Beats(e, rpm, 3) == 12, $"Restored: 4 beats per revolution at {rpm} rpm");
            }

            // 4. Restore puts back the exact stock objects and values.
            conv.Restore();
            Check(!conv.Active && ReferenceEquals(Get(stock, "cylinderData"), stockData), "Restore returns the original cylinder objects");
            SameDerived(stock, reference2, "Restore matches a stock engine:");
            Check(ThreeCylinderEngine.Consistent(stock), "Restored engine is consistent");
            conv.Restore(); Check(!conv.Active, "Restore is idempotent");
            Check(stock.GetSaveStateData().Count == 0, "Save data is unchanged (no cylinder state)");

            // 5. Refusals.
            bool refused = false; try { new ThreeCylinderEngine(native3); } catch (InvalidOperationException) { refused = true; }
            Check(refused, "Refuses an engine that is not stock two-cylinder");

            // 5b. Game path: the remodelled casings set the bore through CylinderCalibration,
            // then the conversion changes only the count (keepTotalArea: false).
            {
                var calibrated = new ReciprocatingSteamEngine(Definition(saved, 2, 1f));
                float bore = calibrated.cylinderBore * ThreeCylinderCasingShape.BoreScale, calArea = (float)Math.PI / 4f * bore * bore;
                calibrated.cylinderBore = bore; Set(calibrated, "pistonArea", calArea); Set(calibrated, "cylinderVolume", calArea * calibrated.pistonStroke * 1000f);
                var game = new ThreeCylinderEngine(calibrated);
                game.Apply(keepTotalArea: false);
                Check(calibrated.numCylinders == 3 && ThreeCylinderEngine.Consistent(calibrated), "Game path converts the count consistently");
                Near(calibrated.cylinderBore, bore, "Game path keeps the calibrated bore");
                Near((float)Get(calibrated, "pistonArea"), calArea, "Game path keeps the calibrated area");
                SameDerived(calibrated, native3, "Game path (casing bore) matches game construction:");
                var gameRef = new ReciprocatingSteamEngine(Definition(saved, 3, ThreeCylinderEngine.BoreScale));
                Setup(calibrated, 120f, .6f); Setup(gameRef, 120f, .6f);
                for (int i = 0; i < 1200; i++) { calibrated.Tick(1f / 600f); gameRef.Tick(1f / 600f); if (i % 60 == 59) SameOutputs(calibrated, gameRef, $"Game path tick {i}"); }
                game.Restore();
                Check(calibrated.numCylinders == 2 && ThreeCylinderEngine.Consistent(calibrated), "Game path restores two cylinders");
                Near(calibrated.cylinderBore, bore, "Game path restore leaves the calibrated bore to CylinderCalibration");
            }

            // 6. Behaviour: starting torque, mean torque, steam use. Converted vs stock at equal total area.
            report.Add("rpm  reverser  torque3/2  min3/min2  ripple2  ripple3  exhaust3/2  intake3/2  events3");
            foreach (float rpm in new[] { 10f, 30f, 120f, 240f, 400f })
                foreach (float rev in new[] { .2f, .4f, .75f })
                {
                    var two = new ReciprocatingSteamEngine(Definition(saved, 2, 1f));
                    var three = new ReciprocatingSteamEngine(Definition(saved, 2, 1f)); new ThreeCylinderEngine(three).Apply();
                    float seconds = Math.Max(2f, 4f * 60f / rpm);
                    var r2 = Drive(two, rpm, rev, seconds, 3f); var r3 = Drive(three, rpm, rev, seconds, 3f);
                    Check(new[] { r2.MeanTorque, r3.MeanTorque, r2.Exhaust, r3.Exhaust }.All(v => !float.IsNaN(v) && !float.IsInfinity(v)), $"Finite outputs at {rpm}/{rev}");
                    Check(r3.Events.SetEquals(Enumerable.Range(0, 6)), $"All six beat indices fire at {rpm}/{rev}");
                    float ripple2 = (r2.MaxTorque - r2.MinTorque) / r2.MeanTorque, ripple3 = (r3.MaxTorque - r3.MinTorque) / r3.MeanTorque;
                    // Accepted by James, 27 Nov 2026: the native per-beat valve cap totals 3/2 of stock.
                    // Bound the gain so a later change cannot silently exceed it.
                    Check(r3.Exhaust / r2.Exhaust <= 1.5f + 1e-3f, $"Steam use at most 1.5x stock at {rpm}/{rev}");
                    Check(r3.Intake / r2.Intake <= 1.5f + 1e-3f, $"Regulator intake at most 1.5x stock at {rpm}/{rev}");
                    Check(r3.MeanTorque / r2.MeanTorque <= 2.05f && r3.MeanTorque / r2.MeanTorque >= .99f, $"Torque within the accepted 0.99-2.05x of stock at {rpm}/{rev}");
                    if (rpm < 45f || rev >= .75f) Check(r3.MeanTorque / r2.MeanTorque <= 1.10f, $"Low-speed or long-cutoff torque within 10% of stock at {rpm}/{rev}");
                    if (rpm < 45f) Check(ripple3 < ripple2, $"Lower torque ripple at {rpm} rpm reverser {rev}");
                    if (rpm < 45f) Check(r3.MinTorque > r2.MinTorque, $"Higher minimum crank torque at {rpm} rpm reverser {rev}");
                    report.Add($"{rpm,4} {rev,8} {r3.MeanTorque / r2.MeanTorque,10:F4} {(r2.MinTorque > 0 ? (r3.MinTorque / r2.MinTorque).ToString("F3") : "n/a"),10} {ripple2,8:F3} {ripple3,8:F3} {r3.Exhaust / r2.Exhaust,11:F4} {r3.Intake / r2.Intake,10:F4} {r3.Events.Count,8}");
                }

            // 7. Production tractive-effort model agrees that equal total area means equal force.
            double area = Math.PI / 4 * .61 * .61;
            var f2 = TractiveEffortModel.MeanForceN(2, area, .711, .712, TractiveEffortModel.ReferencePressureBarAbs, TractiveEffortModel.ReferenceCutoff, TractiveEffortModel.ReferenceTemperatureC);
            var f3 = TractiveEffortModel.MeanForceN(3, area * ThreeCylinderEngine.AreaScale, .711, .712, TractiveEffortModel.ReferencePressureBarAbs, TractiveEffortModel.ReferenceCutoff, TractiveEffortModel.ReferenceTemperatureC);
            Check(f2.HasValue && f3.HasValue && Math.Abs(f3.Value / f2.Value - 1) < 1e-6, "Tractive-effort model: equal force at equal total area");

            // 8. Step 2: chuff audio banks and loop pitch curves.
            ThreeCylinderAudioChecks.Run(saved, report);
            // 9. Step 4: inside cylinder kinematics and clearances.
            InsideLayoutChecks.Run(report);
            // 11. Step 6: remodelled outside casings on the measured native meshes.
            CasingChecks.Run(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])), "..", "..",
                "evidence", "cylinder-casing-tests", "native-casings.json"), report);
            // 10. Step 5: conjugated valve gear on the native valve curves.
            ValveGearChecks.Run(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])), "..", "..",
                "evidence", "pacific-hudson-valve-gear", "native-animation.json"), report);
            // 12. Detailed parts: validity, native UV patches and the clearances the detail adds.
            PartsChecks.Run(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[0])), "..", "..",
                "evidence", "pacific-hudson-valve-gear", "native-animation.json"), report);

            foreach (var line in report) Console.WriteLine(line);
            if (args.Length > 1) File.WriteAllLines(args[1], report);
            Console.WriteLine($"Three-cylinder engine checks passed: {checks}");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); Console.Error.WriteLine($"After {checks} passing checks."); return 1; }
    }
}
