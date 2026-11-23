using System;
using System.IO;
using System.Linq;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using RearrangedS282;

internal static partial class NativeFeatureProbe
{
    sealed class Size { internal float Bore, Area, Volume, Flow, Chest, ChestMass; }
    static Size Read(ReciprocatingSteamEngine e) => new Size { Bore = e.cylinderBore, Area = PrivateFloat(e, "pistonArea"),
        Volume = PrivateFloat(e, "cylinderVolume"), Flow = e.throttleMaxFlow, Chest = e.steamChestVolume, ChestMass = PrivateFloat(e, "steamChestSteamMass") };
    static void Same(Size a, Size b, string label)
    { Near(a.Bore, b.Bore, label + " bore"); Near(a.Area, b.Area, label + " area"); Near(a.Volume, b.Volume, label + " volume"); Near(a.Flow, b.Flow, label + " flow"); Near(a.Chest, b.Chest, label + " chest"); }
    static void Close(double a, double b, double rel, string name) => Check(Math.Abs(a - b) <= Math.Abs(b) * rel, name + $" ({a:G6} vs {b:G6})");

    internal static int Main(string[] args)
    {
        try
        {
            var cal = JObject.Parse(File.ReadAllText(args[0]));
            // Production fraction from ArticulatedSimulation.Prepare with the native .61 m / .711 m main.
            float f = 2f * .55f * .55f * .97f * .97f * .97f * .711f / (.61f * .61f * .711f) - 1f;
            var main = new ReciprocatingSteamEngine(Definition(cal));
            var rearDef = Definition(cal, f); rearDef.ID = "rear"; var midDef = Definition(cal, f); midDef.ID = "middle";
            var rear = new ArticulatedRearEngine(rearDef) { Active = true };
            var middle = new ArticulatedRearEngine(midDef) { Active = true };
            foreach (var e in new ReciprocatingSteamEngine[] { main, rear, middle }) Setup(e, 120, true);
            var all = new ReciprocatingSteamEngine[] { main, rear, middle };
            var stock = all.Select(Read).ToArray();
            Check(stock[1].Bore < stock[0].Bore * .7f, "Baseline reproduces the unequal auxiliary engine");
            var cc = new CylinderCalibration(all, .712f, .24f, 4, 6);

            // Compound path (no equalisation) leaves stock sizing exactly.
            cc.ApplyGeometry(new ReciprocatingSteamEngine[] { main, rear }, _ => 1f);
            for (int i = 0; i < 3; i++) Same(Read(all[i]), stock[i], "Compound geometry keeps stock " + i);
            cc.Apply(new ReciprocatingSteamEngine[] { main, rear }, .6f, 124000, .8f, 8);
            Near(rear.cylinderBore / main.cylinderBore, stock[1].Bore / stock[0].Bore, "Compound calibration keeps HP/LP bore ratio");
            Check(cc.EqualisedEngines == 0, "Compound reports no equalisation");
            float compoundScale = cc.AreaScale; double compoundBefore = cc.BeforeForceN;

            foreach (var group in new[] { new ReciprocatingSteamEngine[] { main, rear }, all })
            {
                string label = group.Length == 2 ? "Duplex" : "Triplex";
                var src = group.Select(e => stock[Array.IndexOf(all, e)]).ToArray();
                double area = src.Sum(s => s.Area), flow = src.Sum(s => s.Flow), chest = src.Sum(s => s.Chest);
                foreach (float scale in new[] { 1f, .977f })
                {
                    cc.Restore(); // every production switch restores stock before sizing
                    foreach (var e in all) Setup(e, 120, true);
                    var before = group.Select(Read).ToArray();
                    cc.ApplyGeometry(group, _ => scale, true);
                    var after = group.Select(Read).ToArray();
                    Check(cc.EqualisedEngines == group.Length && cc.GeometrySizing, label + " geometry reports equal engines");
                    for (int i = 1; i < after.Length; i++)
                    { Near(after[i].Bore, after[0].Bore, label + " equal bore"); Near(after[i].Flow, after[0].Flow, label + " equal flow"); Near(after[i].Chest, after[0].Chest, label + " equal chest"); }
                    Close(after.Sum(s => s.Area), area * scale * scale, 1e-5, label + " total piston area kept at casing scale " + scale);
                    Close(after.Sum(s => s.Flow), flow, 1e-5, label + " total steam flow kept");
                    Close(after.Sum(s => s.Chest), chest, 1e-5, label + " total chest volume kept");
                    Check(cc.Consistent, label + " bore/area/volume consistent");
                    for (int i = 0; i < after.Length; i++)
                    {
                        if (after[i].Chest < before[i].Chest) Close(after[i].ChestMass / after[i].Chest, before[i].ChestMass / before[i].Chest, 1e-5, label + " shrunk chest keeps pressure, vents excess");
                        else Near(after[i].ChestMass, before[i].ChestMass, label + " enlarged chest creates no steam");
                    }
                    if (group.Length == 2) Same(Read(middle), stock[2], "Duplex leaves the dormant middle engine at stock");
                }
                // Equal engines in identical conditions now produce identical work.
                foreach (var e in all)
                {
                    Setup(e, 120, true);
                    // Native torque depends on crank phase; start every engine in the same state.
                    Set(e, "crankRotation", 0f); Set(e, "prevCrankRotation", 0f); Set(e, "torqueVelocity", 0f); e.torqueOut.Value = 0f;
                }
                for (int t = 0; t < 40; t++) foreach (var e in group) e.Tick(.02f);
                for (int i = 1; i < group.Length; i++)
                {
                    Near(group[i].torqueOut.Value, group[0].torqueOut.Value, label + " equal torque");
                    Near(group[i].intakeFlowReadOut.Value, group[0].intakeFlowReadOut.Value, label + " equal steam intake");
                }
                Check(group[0].torqueOut.Value > 0, label + " engines produce torque");
                Console.WriteLine($"{label}: equal bore {group[0].cylinderBore * 1000:F1} mm, torque {group[0].torqueOut.Value:F0} N·m each");

                // Default (adhesion) calibration: same reference pull before scaling, equal bores after.
                cc.Apply(group, .6f, 124000, .8f, 8, 124000, true);
                Check(cc.EqualisedEngines == group.Length, label + " default mode reports equal engines");
                for (int i = 1; i < group.Length; i++) Near(group[i].cylinderBore, group[0].cylinderBore, label + " default mode equal bore");
                double unequalBefore = group.Length == 2 ? compoundBefore : 0;
                if (group.Length == 2) { Close(cc.BeforeForceN, unequalBefore, 1e-4, "Equalising keeps total reference pull"); Near(cc.AreaScale, compoundScale, "Equalising keeps the adhesion area scale"); }
            }
            cc.Restore();
            for (int i = 0; i < 3; i++) Same(Read(all[i]), stock[i], "Restore returns stock sizing " + i);
            Check(cc.EqualisedEngines == 0, "Restore clears equalisation");
            Console.WriteLine($"PASS {Checks.Count} equal-engine checks");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine("FAIL " + ex); return 1; }
    }
}
namespace RearrangedS282 {internal static class MultiplayerSync {internal static bool IsSimulationAuthority=true;}}
