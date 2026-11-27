// Three-cylinder layouts, step 3 fixture: 120-degree outside crank phasing.
// Compiles the production WheelRearranger.Quartering.cs, DriveQuartering.cs and
// ThreeCylinderPhasing.cs against the managed Unity stand-ins in
// evidence/quartering-tests/Stubs.cs (shared, not modified here). Like that
// fixture it checks phase bookkeeping and wheel poses, not real Animator
// scheduling or rendered rods.
using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using RearrangedS282;
using UnityEngine;
using DV.Wheels;
using DV.Simulation.Ports;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        internal void ApplyQuartering(float cycle, bool threeCylinder) => ApplyDriverQuartering(cycle, true, threeCylinder);
    }
}

internal static class QuarteringThreeCylinder
{
    static int checks;
    static void Check(bool ok, string why) { checks++; if (!ok) throw new Exception("FAILED: " + why); }
    static void Near(float a, float b, string why, float tol = .01f) => Check(Math.Abs(a - b) <= tol, why + $" ({a} vs {b})");
    static float Cycle(float v) => v - (float)Math.Floor(v);
    static float CycleDistance(float a, float b) { float d = Cycle(a - b); return Math.Min(d, 1 - d); }

    static Animator Make(string name, Transform parent, RuntimeAnimatorController controller)
    {
        var go = new GameObject(name); go.transform.SetParent(parent); var a = go.Add<Animator>(); a.runtimeAnimatorController = controller;
        a.state = new() { fullPathHash = controller.State, normalizedTime = 0 };
        for (int i = 1; i <= 4; i++) new GameObject("s282_wheels_driving_" + i).transform.SetParent(go.transform);
        var reader = go.Add<AnimatorPortReader>(); reader.parameterName = "Cutoff"; reader.portId = "reverser";
        return a;
    }
    static float Separation(Animator l, Animator r) => Quaternion.Angle(l.transform.children[0].localRotation, r.transform.children[0].localRotation);

    internal static int Main(string[] args)
    {
        try
        {
            // 1. Phase arithmetic for both native lead directions and arbitrary origins.
            foreach (var (left, right) in new[] { (.75f, 0f), (.25f, 0f), (.1f, .35f), (.6f, .35f), (0f, .75f) })
            {
                float l3 = ThreeCylinderPhasing.LeftPhase(left, right), inside = ThreeCylinderPhasing.InsidePhase(left, right);
                Near(CycleDistance(l3, right), 1f / 3f, $"Left a third from right ({left},{right})", 1e-5f);
                Near(CycleDistance(inside, right), 1f / 3f, $"Inside a third from right ({left},{right})", 1e-5f);
                Near(CycleDistance(inside, l3), 1f / 3f, $"Inside a third from left ({left},{right})", 1e-5f);
                // Lead direction kept: the left moves from a quarter to a third on the same side.
                Check(Math.Sign(Cycle(l3 - right) - .5f) == Math.Sign(Cycle(left - right) - .5f), $"Native lead direction kept ({left},{right})");
                Near(ThreeCylinderPhasing.SeparationDegrees(left, right), 90f, "Native pair separation 90", 1e-3f);
                Near(ThreeCylinderPhasing.SeparationDegrees(l3, right), 120f, "Three-cylinder separation 120", 1e-3f);
            }
            Near(ThreeCylinderPhasing.LeftPhase(.75f, 0f), 2f / 3f, "S282: left moves from .75 to 2/3", 1e-6f);
            Near(ThreeCylinderPhasing.InsidePhase(.75f, 0f), 1f / 3f, "S282: inside crank at 1/3", 1e-6f);
            bool threw = false; try { ThreeCylinderPhasing.LeftPhase(.5f, 0f); } catch (InvalidOperationException) { threw = true; }
            Check(threw, "Non-quartered native pair refused");

            // 2. Production quartering on the native S282 pair (.75 / 0).
            var native = new RuntimeAnimatorController { State = DriveQuartering.NativeState };
            foreach (float start in new[] { -3.4f, 0f, .125f, .9f, 12.6f })
            {
                var car = new GameObject("car"); var l = Make("L", car.transform, native); var r = Make("R", car.transform, native);
                var rotation = car.Add<PoweredWheelRotationViaAnimation>();
                rotation.animatorSetups = new[] { new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair { animator = l, startTimeOffset = .75f },
                    new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair { animator = r, startTimeOffset = 0 } };
                var owner = new WheelRearranger(car, l, r);
                owner.Arrangement((int)WheelArrangementType.s282Big);
                owner.Apply(start); l.Evaluate(); r.Evaluate();
                Near(Separation(l, r), 90f, "Native pair quartered");

                // Convert: capture, then apply three-cylinder phasing. Right wheels must not move.
                float cycle = owner.Capture(); float rightBefore = r.state.normalizedTime;
                Near(CycleDistance(cycle, start), 0, "Capture before conversion", 1e-4f);
                owner.ApplyQuartering(cycle, true); l.Evaluate(); r.Evaluate();
                Near(CycleDistance(r.state.normalizedTime, rightBefore), 0, "Right wheels do not jump on conversion", 1e-4f);
                Near(Separation(l, r), 120f, "Three-cylinder pair 120 degrees apart");
                Near(CycleDistance(owner.Capture(), cycle), 0, "Capture is consistent with the applied left offset", 1e-4f);
                var report = owner.QuarteringReport();
                Check((bool)report["passed"], "Structural report passes the three-cylinder pair");
                Near((float)report["pairs"][0]["expectedSeparationDegrees"], 120f, "Report expects 120 degrees", 1e-3f);

                // Running forwards and backwards keeps the spacing and the capture.
                foreach (float delta in new[] { .021f, -.043f, .155f, 3.5f })
                {
                    l.Evaluate(delta); r.Evaluate(delta);
                    Near(Separation(l, r), 120f, $"Spacing kept after {delta} cycles");
                    Check((bool)owner.QuarteringReport()["passed"], "Report still passes while running");
                }

                // Disable / re-enable keeps the phase.
                car.SetActive(false); car.SetActive(true); l.Evaluate(); r.Evaluate();
                Near(Separation(l, r), 120f, "Disable/re-enable keeps three-cylinder spacing");

                // A fault must still be caught: put the left back at the native offset behind the report's back.
                float good = l.state.normalizedTime;
                l.state.normalizedTime = r.state.normalizedTime + .75f; l.Evaluate();
                Check(!(bool)owner.QuarteringReport()["passed"], "Quartered wheels on a three-cylinder setting fail the report");
                l.state.normalizedTime = good; l.Evaluate();

                // Back to two cylinders: right wheels still do not move; quartering restored.
                cycle = owner.Capture(); rightBefore = r.state.normalizedTime;
                owner.ApplyQuartering(cycle, false); l.Evaluate(); r.Evaluate();
                Near(CycleDistance(r.state.normalizedTime, rightBefore), 0, "Right wheels do not jump on return", 1e-4f);
                Near(Separation(l, r), 90f, "Return restores the native quarter");
                var back = owner.QuarteringReport();
                Check((bool)back["passed"], "Report passes after return");
                Near((float)back["pairs"][0]["expectedSeparationDegrees"], 90f, "Report expects 90 degrees again", 1e-3f);
                Check(rotation.animatorSetups[0].startTimeOffset == .75f && rotation.animatorSetups[1].startTimeOffset == 0,
                    "Native start offsets are never rewritten");
            }
            // 3. Regression (3.0.2.2 structural run, 27 Nov 2026): switches separated only by
            // FixedUpdate waits capture before a queued Play reaches the Animators. Capturing
            // from the left drive then read its old native offset against the new three-cylinder
            // one and stepped the cranks 30 degrees per change. The right drive never changes.
            {
                var car = new GameObject("car"); var l = Make("L", car.transform, native); var r = Make("R", car.transform, native);
                var rotation = car.Add<PoweredWheelRotationViaAnimation>();
                rotation.animatorSetups = new[] { new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair { animator = l, startTimeOffset = .75f },
                    new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair { animator = r, startTimeOffset = 0 } };
                var owner = new WheelRearranger(car, l, r);
                owner.Arrangement((int)WheelArrangementType.s282);
                owner.Apply(.4f); l.Evaluate(); r.Evaluate();
                for (int i = 0; i < 20; i++)
                {
                    // Native case, then the three-cylinder stock return, with no Animator update between.
                    owner.ApplyQuartering(owner.Capture(), false);
                    owner.ApplyQuartering(owner.Capture(), true);
                    Near(CycleDistance(owner.Capture(), .4f), 0, $"No phase step across un-evaluated switches ({i + 1})", 1e-4f);
                }
                l.Evaluate(); r.Evaluate();
                Near(CycleDistance(r.state.normalizedTime, .4f), 0, "Right drive at the original cycle after 40 switches", 1e-4f);
                Near(Separation(l, r), 120f, "Three-cylinder spacing after the switches");
                for (int i = 0; i < 20; i++) { owner.ApplyQuartering(owner.Capture(), i % 2 == 0); l.Evaluate(); r.Evaluate(); }
                Near(CycleDistance(owner.Capture(), .4f), 0, "No phase step across evaluated switches", 1e-4f);
            }
            Console.WriteLine($"Three-cylinder quartering checks passed: {checks}");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); Console.Error.WriteLine($"After {checks} passing checks."); return 1; }
    }
}
