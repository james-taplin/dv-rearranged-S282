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
using P = RearrangedS282.ThreeCylinderParts;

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
            // James, 2 Dec 2026: the gear moves forward (GearAdvance) so the inside spindle has the stock
            // length, and the knuckle drops its joint onto the cylinder's axis line (SpindleDrop).
            var axisFront = L.AxisPoint(L.CylinderFrontS - L.CoverThickness);
            float coverY = axisFront.Y * s + L.Axis.Y * P.DomeFront, coverZ = m.Offset + axisFront.Z * s + L.Axis.Z * P.DomeFront;
            float r = V.SpindleRadius * s, hingeBack = P.UJointHingeBack(r);
            float advance = V.GearAdvance(coverZ, L.Axis.Z, m.CasingFrontZ, hingeBack), gearZ = m.CasingFrontZ + advance;
            float drop = V.SpindleDrop(valveY, gearZ + V.EqualLeverAhead - hingeBack, coverY, coverZ, L.Axis.Y, L.Axis.Z);
            // Swept envelope of every lever point over a revolution of each native cutoff curve (scaled).
            float leverFront = float.MinValue, leverBack = float.MaxValue, insideMin = float.MaxValue, insideMax = float.MinValue;
            foreach (var c in curves)
                for (int k = 0; k < 720; k++)
                {
                    float p = k / 720f;
                    var g = V.Solve((c.At(p + 2f / 3f) - c.Mid) * s, (c.At(p) - c.Mid) * s, x, gearZ);
                    foreach (var q in new[] { g.LeftSpindle, g.RightSpindle, g.LeftTip, g.Fulcrum, g.ShortEnd, g.EqualCentre, g.RightTip, g.InsideTip })
                    { leverFront = Math.Max(leverFront, q.Z); leverBack = Math.Min(leverBack, q.Z); }
                    insideMin = Math.Min(insideMin, g.InsideTip.Z); insideMax = Math.Max(insideMax, g.InsideTip.Z);
                }
            leverFront += V.LeverHalfWidth; leverBack -= V.LeverHalfWidth;
            C(leverBack >= m.CasingFrontZ + .03f, $"{m.Name}: levers stay ahead of the outside casings ({(leverBack - m.CasingFrontZ) * 1000:F0} mm)");
            // Ahead at the lever height only the buffer beam (s282a_pilot_frame, rear face z11.354 at y1.15)
            // remains on a three-cylinder conversion (steps, rails and gear chest moved or hidden).
            C(leverFront + V.FulcrumBossRadius <= 11.354f - .01f, $"{m.Name}: levers stay behind the buffer beam (front z{leverFront:F3})");
            C(advance < .002f || m.Name.StartsWith("high-speed") || m.Name.StartsWith("2-6-4") && advance < .06f, $"{m.Name}: gear moves forward only where the inside spindle would be short ({advance * 1000:F0} mm)");
            C(valveY + V.LeverHalfDepth <= 2.6096185f - .65f - .1f, $"{m.Name}: levers stay below the boiler");
            // The fulcrum stretcher (ThreeCylinderParts) stands on the pilot plate; any lead wheel under the levers must pass beneath it.
            float stretcherBottom = ThreeCylinderValveGear.PilotDeckTop;
            // Pedestal from the seated stretcher up to the 2:1 lever's lower fork cheek.
            var bracket = V.FulcrumBracketTo(valveY, V.PilotDeckTop);
            float stretcherTop = valveY - bracket.Rise + bracket.StretcherHalfThickness;
            C(Math.Abs(valveY - bracket.Rise - bracket.StretcherHalfThickness - V.PilotDeckTop) < 1e-4f, $"{m.Name}: fulcrum stretcher rests on the pilot plate");
            if (bracket.Pedestal > 0f)
            {
                C(bracket.Pedestal >= V.MinPedestal, $"{m.Name}: fulcrum pedestal reaches the lever's fork ({bracket.Pedestal * 1000:F0} mm)");
                report.Add($"{m.Name}: fulcrum pedestal {bracket.Pedestal * 1000:F0} mm from the plate to the lever fork");
            }
            else
            {
                C(Math.Abs(stretcherTop - (valveY - V.ForkCheekBelow)) < 1e-4f, $"{m.Name}: no pedestal; the fork's lower cheek rests on the stretcher");
                report.Add($"{m.Name}: no fulcrum pedestal; stretcher {bracket.StretcherHalfThickness * 2000:F0} mm thick, plate to fork cheek");
            }
            foreach (var (leadZ, leadR) in m.Lead)
                if (leadZ + leadR > leverBack && leadZ - leadR < leverFront)
                    C(stretcherBottom > 2f * leadR + .1f, $"{m.Name}: fulcrum stretcher clears the lead wheel at z{leadZ:F2} ({(stretcherBottom - 2f * leadR) * 1000:F0} mm)");
            // Inside spindle (James, 2 Dec 2026): from a universal joint behind the equal lever's inside
            // end, angled to the centre of the inside cylinder's front cover, on every layout.
            (float dy, float dz, float len) Rod(float tipZ) { float dy = valveY - drop - coverY, dz = tipZ - hingeBack - coverZ; return (dy, dz, (float)Math.Sqrt(dy * dy + dz * dz)); }
            float Pitch((float dy, float dz, float len) v) => (float)(Math.Atan2(v.dy, v.dz) * 180.0 / Math.PI);
            var near = Rod(insideMin); var far = Rod(insideMax); var mid = Rod(gearZ + V.EqualLeverAhead);
            float axisPitch = (float)(Math.Atan2(L.Axis.Y, L.Axis.Z) * 180.0 / Math.PI);
            C(Math.Abs(Pitch(mid) - axisPitch) < .05f, $"{m.Name}: inside spindle on the cylinder's axis at mid travel ({Pitch(mid):F2} vs {axisPitch:F2} deg)");
            C(Math.Abs(Pitch(near) - axisPitch) <= 3f && Math.Abs(Pitch(far) - axisPitch) <= 3f,
                $"{m.Name}: inside spindle within 3 degrees of the cylinder's angle over the stroke ({Pitch(near) - axisPitch:F1}..{Pitch(far) - axisPitch:F1})");
            C(Math.Abs(mid.len - V.InsideSpindleReach) < .005f || advance < .002f, $"{m.Name}: inside spindle at the stock length ({mid.len:F3} m)");
            C(drop >= (m.Name.Contains("T ") ? -.09f : 0f) && drop <= .15f * s, $"{m.Name}: knuckle drop {drop * 1000:F0} mm");
            float glandPitch = Pitch(mid), swing = Math.Max(Math.Abs(Pitch(near) - glandPitch), Math.Abs(Pitch(far) - glandPitch));
            C(near.dz > 0f, $"{m.Name}: universal joint stays ahead of the inside cylinder's front cover");
            // The cover gland swivels with the spindle; the joint's shapes clear at any pitch (ThreeCylinderParts).
            float pitchMax = Math.Max(Math.Abs(Pitch(near)), Math.Abs(Pitch(far)));
            C(pitchMax <= 60f, $"{m.Name}: inside spindle pitch stays within 60 degrees ({pitchMax:F1})");
            float yokeToGland = near.len - P.UJointYokeBaseRadii * r - P.GlandLength;
            C(yokeToGland >= .03f, $"{m.Name}: spindle yoke clears the cover gland ({yokeToGland * 1000:F0} mm)");
            float spindle = V.InsideSpindleLength(mid.len, s), tailFar = spindle - far.len;
            C(tailFar >= .1f, $"{m.Name}: inside spindle stays engaged in the cover gland ({tailFar * 1000:F0} mm in)");
            // Spindle end inside the cylinder at closest approach: behind the cover centre along the axis and off it.
            {
                float ux = near.dz / near.len, uy = near.dy / near.len, tail = spindle - near.len;
                float endY = coverY - uy * tail, endZ = coverZ - ux * tail;
                float relY = endY - coverY, relZ = endZ - coverZ;
                float along = -(relY * L.Axis.Y + relZ * L.Axis.Z), off = Math.Abs(relY * L.Axis.Z - relZ * L.Axis.Y);
                float depth = P.DomeFront + (L.CylinderFrontS - L.CylinderRearS - 2f * L.CoverThickness) * s;
                C(along <= depth - .05f, $"{m.Name}: inside spindle end stays inside the cylinder ({(depth - along) * 1000:F0} mm short of the rear cover)");
                C(off <= L.CylinderRadius * s - r - .02f, $"{m.Name}: inside spindle stays within the bore ({off * 1000:F0} mm off the axis)");
            }
            report.Add($"{m.Name}: gear forward {advance * 1000:F0} mm, knuckle drop {drop * 1000:F0} mm; inside spindle pitch {glandPitch:F1} deg at mid travel (cylinder {axisPitch:F1}, swing {swing:F1}), joint-to-cover {near.len:F3}..{far.len:F3} m");
            report.Add($"{m.Name}: lever plane y{valveY:F3}, levers z{leverBack:F3}..{leverFront:F3}, inside cover z{coverZ:F3}");
            // James, 2 Dec 2026 (3.1.1): the native air pump (car x-.85..-.30, y1.02..1.96, z9.89..10.46)
            // clipped the 2-12-x's low gear. Production moves it there (UsesTwelveSmallCylinderAdvance) by
            // ThreeCylinderBodyCut.AirPumpClearOfLevers, from the 2:1 lever's front (CutFrameBox's twoToOneFront).
            if (m.Name.StartsWith("2-12"))
            {
                const float pumpTop = 1.955f, beamRear = 11.354f;
                float twoToOneFront = gearZ + V.TwoToOneLeverAhead + V.LeverHalfDepth + V.LeverEndRadius;
                var (shift, lift) = ThreeCylinderBodyCut.AirPumpClearOfLevers(ThreeCylinderBodyCut.AirPumpNativeRearZ, ThreeCylinderBodyCut.AirPumpNativeFrontZ, ThreeCylinderBodyCut.AirPumpNativeBottomY, twoToOneFront);
                float rear = ThreeCylinderBodyCut.AirPumpNativeRearZ + shift, front = ThreeCylinderBodyCut.AirPumpNativeFrontZ + shift, bottom = ThreeCylinderBodyCut.AirPumpNativeBottomY + lift;
                C(rear >= leverFront + .02f && rear >= gearZ + V.TwoToOneLeverAhead + V.FulcrumBossRadius + .02f, $"{m.Name}: air pump stands clear ahead of the swept levers and fulcrum boss ({(rear - leverFront) * 1000:F0} mm)");
                C(front <= beamRear - .3f, $"{m.Name}: air pump stays well behind the buffer beam (front z{front:F3})");
                C(front <= ThreeCylinderBodyCut.PilotDeckRearZ || bottom >= V.PilotDeckTop + .005f, $"{m.Name}: air pump stands on, not in, the pilot plate (bottom y{bottom:F3})");
                C(lift <= .05f && pumpTop + lift <= 2.10f, $"{m.Name}: air pump stays under the front running board (top y{pumpTop + lift:F3})");
                report.Add($"{m.Name}: air pump {shift * 1000:F0} mm forward, {lift * 1000:F0} mm up: z{rear:F3}..{front:F3}, y{bottom:F3}..{pumpTop + lift:F3}; levers to z{leverFront:F3}");
            }
            else report.Add($"{m.Name}: air pump native (z..10.460); levers z{leverBack:F3}..{leverFront:F3} at y{valveY:F3}");
        }
    }

}
