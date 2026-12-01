// Three-cylinder layouts, step 5 fixture: Gresley conjugated valve gear.
// Runs the production ThreeCylinderValveGear (lever geometry and mid-position
// tracker) against the recorded native valve-spindle curves
// (evidence/pacific-hudson-valve-gear/native-animation.json, clips Low/Med/High,
// binding s282_mech_cylinder_rod z), with the right crank at phase p, the left at
// p + 2/3 (ThreeCylinderPhasing) and the inside at p + 1/3. Rendering is not checked.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using RearrangedS282;
using L = RearrangedS282.ThreeCylinderInsideLayout;
using V = RearrangedS282.ThreeCylinderValveGear;

internal static class ValveGearChecks
{
    internal sealed class Curve
    {
        internal string Name; internal float[] T, Z; internal float Mid, Half;
        internal float At(float phase)
        {
            float p = (float)(phase - Math.Floor(phase)) * T[T.Length - 1];
            for (int i = 0; i < T.Length - 1; i++)
                if (p >= T[i] && p <= T[i + 1]) return Z[i] + (p - T[i]) / (T[i + 1] - T[i]) * (Z[i + 1] - Z[i]);
            return Z[Z.Length - 1];
        }
    }

    internal static List<Curve> Load(string path)
    {
        var clips = (JArray)JObject.Parse(File.ReadAllText(path))["clips"];
        var result = new List<Curve>();
        foreach (JObject clip in clips)
        {
            var binding = clip["bindings"].First(b => (string)b["path"] == "s282_mech_cylinder_rod" && (int)b["attribute"] == 1);
            string key = ((int)binding["indices"][2]).ToString();
            var frames = (JArray)clip["frames"];
            var c = new Curve { Name = (string)clip["name"], T = frames.Select(f => (float)f["time"]).ToArray(), Z = frames.Select(f => (float)f["values"][key]).ToArray() };
            c.Mid = (c.Z.Max() + c.Z.Min()) * .5f; c.Half = (c.Z.Max() - c.Z.Min()) * .5f;
            result.Add(c);
        }
        return result;
    }

    internal static void Run(string animationPath, List<string> report)
    {
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;
        void Near(float a, float b, string why, float tol) => C(Math.Abs(a - b) <= tol, why + $" ({a:G6} vs {b:G6})");
        var curves = Load(animationPath);
        C(curves.Count == 3 && curves.All(c => c.Half > .04f && c.Half < .08f), "Three native cutoff curves with 40-80 mm spindle travel");
        Near(V.DefaultMidZ, curves.Average(c => c.Mid), "Default mid is the mean of the clip mid-positions", 1e-4f);
        float x = V.NativeValveX;

        // 1. Lever geometry: rigid arms, and the inside end moves -(dL + dR).
        float worstLinear = 0f, slot = 0f;
        for (float dl = -.09f; dl <= .0901f; dl += .005f)
            for (float dr = -.09f; dr <= .0901f; dr += .005f)
            {
                var g = V.Solve(dl, dr, x, 10f);
                Near((g.ShortEnd - g.Fulcrum).Length, x * .5f, "2:1 lever short arm is rigid", 1e-4f);
                Near((g.InsideTip - g.EqualCentre).Length, x * .5f, "Equal lever inside arm is rigid", 1e-4f);
                Near((g.RightTip - g.EqualCentre).Length, x * .5f, "Equal lever right arm is rigid", 1e-4f);
                Near((g.LeftTip - g.Fulcrum).Length, x, "2:1 lever long arm is rigid", 1e-4f);
                // Slot play between each straight spindle and its lever end's arc.
                slot = Math.Max(slot, Math.Max((g.LeftTip - g.LeftSpindle).Length, (g.RightTip - g.RightSpindle).Length));
                Near(g.ShortEnd.Z - g.EqualCentre.Z, V.TwoToOneLeverAhead - V.EqualLeverAhead, "Link between the levers keeps its length", 1e-4f);
                Near(g.Fulcrum.X, 0f, "Fulcrum on the centre line", 0f);
                slot = Math.Max(slot, Math.Abs(g.InsideTip.X)); // the inside spindle runs straight on the centre line
                worstLinear = Math.Max(worstLinear, Math.Abs(g.InsideDisplacement + dl + dr));
            }
        // Corners of the grid ask for 180 mm of inside travel, more than 120-degree cranks ever give.
        C(worstLinear <= .006f, $"Inside end moves -(left + right) within 6 mm over +/-90 mm travel ({worstLinear * 1000:F1} mm)");
        C(slot <= .025f, $"Spindle-to-lever slot play within 25 mm ({slot * 1000:F1} mm)");
        report.Add($"Lever geometry over +/-90 mm: inside motion within {worstLinear * 1000:F1} mm of -(left + right); slot play {slot * 1000:F1} mm");

        // 2. Native curves: conjugated motion against the inside crank's own valve motion.
        report.Add("");
        report.Add("Conjugated gear on native valve curves (native mm; x1.2765 on the high-speed):");
        report.Add("clip                          half-travel  fixed-mid error  tracked-mid error");
        foreach (var c in curves)
        {
            var right = new V.MidTracker(); var left = new V.MidTracker();
            float fixedWorst = 0f, trackedWorst = 0f;
            for (int k = 0; k < 3 * 720; k++)
            {
                float p = k / 720f;
                float zr = c.At(p), zl = c.At(p + 2f / 3f), want = c.At(p + 1f / 3f) - c.Mid;
                right.Add(p, zr); left.Add(p + 2f / 3f, zl);
                float fixedM = V.Solve(zl - V.DefaultMidZ, zr - V.DefaultMidZ, x, 10f).InsideDisplacement;
                fixedWorst = Math.Max(fixedWorst, Math.Abs(fixedM - want));
                if (k < 720) continue; // the tracker needs one revolution
                C(right.Ready && left.Ready, "Mid tracker ready after one revolution");
                float tracked = V.Solve(zl - left.Mid(V.DefaultMidZ), zr - right.Mid(V.DefaultMidZ), x, 10f).InsideDisplacement;
                trackedWorst = Math.Max(trackedWorst, Math.Abs(tracked - want));
            }
            C(trackedWorst <= .0075f, $"{c.Name}: conjugated inside valve within 7.5 mm of its own motion ({trackedWorst * 1000:F1} mm)");
            C(trackedWorst < fixedWorst, $"{c.Name}: tracked mid beats the fixed mid");
            Near(right.Mid(0f), c.Mid, $"{c.Name}: tracked mid equals the curve's mid", .002f);
            report.Add($"{c.Name,-30}{c.Half * 1000,8:F0} mm {fixedWorst * 1000,12:F1} mm {trackedWorst * 1000,14:F1} mm");
        }

        // 3. Cutoff change while running, then standing still.
        {
            var right = new V.MidTracker();
            for (int k = 0; k < 720; k++) right.Add(k / 720f, curves[0].At(k / 720f));
            Near(right.Mid(0f), curves[0].Mid, "Tracker on the first cutoff", .002f);
            for (int k = 0; k < 720; k++) right.Add(k / 720f, curves[1].At(k / 720f));
            Near(right.Mid(0f), curves[1].Mid, "Tracker follows a cutoff change within one revolution", .002f);
            float held = right.Mid(0f);
            for (int k = 0; k < 500; k++) right.Add(.3f, curves[1].At(.3f));
            Near(right.Mid(0f), held, "Tracker keeps its mid while the locomotive stands", .004f);
            var fresh = new V.MidTracker(); fresh.Add(.1f, 9f);
            C(!fresh.Ready && fresh.Mid(V.DefaultMidZ) == V.DefaultMidZ, "Default mid used until a revolution is recorded");
            fresh.Add(float.NaN, 1f); fresh.Add(.2f, float.PositiveInfinity); C(!fresh.Ready, "Invalid samples ignored");
        }
        Near(V.Turns(-1f, 0f), 0f, "Pin straight down is turn 0", 1e-6f);
        Near(V.Turns(0f, 1f), .25f, "Pin forward is a quarter", 1e-6f);

        // 4. Fit on every three-cylinder drive placement (car metres): levers between casings and frame end, inside spindle into the inside cylinder.
        foreach (var m in InsideLayoutChecks.Layouts)
        {
            float s = m.Scale;
            float valveY = V.NativeValveY * s;
            // Swept envelope of every lever point over a revolution of each native cutoff curve (scaled).
            float leverFront = float.MinValue, leverBack = float.MaxValue, insideMin = float.MaxValue;
            foreach (var c in curves)
                for (int k = 0; k < 720; k++)
                {
                    float p = k / 720f;
                    var g = V.Solve((c.At(p + 2f / 3f) - c.Mid) * s, (c.At(p) - c.Mid) * s, x, m.CasingFrontZ);
                    foreach (var q in new[] { g.LeftSpindle, g.RightSpindle, g.LeftTip, g.Fulcrum, g.ShortEnd, g.EqualCentre, g.RightTip, g.InsideTip })
                    { leverFront = Math.Max(leverFront, q.Z); leverBack = Math.Min(leverBack, q.Z); }
                    insideMin = Math.Min(insideMin, g.InsideTip.Z);
                }
            leverFront += V.LeverHalfWidth; leverBack -= V.LeverHalfWidth;
            C(leverBack >= m.CasingFrontZ + .03f, $"{m.Name}: levers stay ahead of the outside casings ({(leverBack - m.CasingFrontZ) * 1000:F0} mm)");
            C(leverFront <= 11.23f - .1f, $"{m.Name}: levers stay behind the pilot cross-member (front z{leverFront:F3})");
            C(valveY + V.LeverHalfDepth <= 2.6096185f - .65f - .1f, $"{m.Name}: levers stay below the boiler");
            // The fulcrum stretcher (ThreeCylinderParts) sits FulcrumRise below the lever plane; any lead wheel under the levers must pass beneath it.
            float stretcherBottom = valveY - ThreeCylinderValveGear.FulcrumRise - .025f;
            foreach (var (leadZ, leadR) in m.Lead)
                if (leadZ + leadR > leverBack && leadZ - leadR < leverFront)
                    C(stretcherBottom > 2f * leadR + .1f, $"{m.Name}: fulcrum stretcher clears the lead wheel at z{leadZ:F2} ({(stretcherBottom - 2f * leadR) * 1000:F0} mm)");
            // Inside cylinder front cover at the lever height: the spindle's gland.
            var axisFront = L.AxisPoint(L.CylinderFrontS);
            float coverZ = m.Offset + axisFront.Z * s, coverY = axisFront.Y * s, coverR = (L.CylinderRadius + .012f) * s;
            C(Math.Abs(valveY - coverY) <= coverR - .06f, $"{m.Name}: inside valve spindle enters the inside cylinder's front cover ({(coverR - Math.Abs(valveY - coverY)) * 1000:F0} mm inside its edge)");
            float spindleReach = V.EqualLeverAhead + 1f;
            float tipMin = insideMin;
            C(tipMin - spindleReach < coverZ - .05f, $"{m.Name}: inside spindle stays engaged in the cover gland");
            C(tipMin > coverZ + .05f, $"{m.Name}: inside spindle tip stays ahead of the cover ({(tipMin - coverZ) * 1000:F0} mm)");
            report.Add($"{m.Name}: lever plane y{valveY:F3}, levers z{leverBack:F3}..{leverFront:F3}, inside cover z{coverZ:F3}");
        }
    }

}
