// Three-cylinder layouts, detailed parts fixture. Runs the production
// ThreeCylinderParts builders at both Mikado scales: mesh validity, outward
// solids, raw UVs and their native patches, and the clearances the detail adds
// (crosshead boss/gland/rear dome, flange under the boiler, lever bosses, glands,
// fulcrum stretcher), with the valve gear swept over the native valve curves.
// Rendering and the actual native textures are not checked here.
using System;
using System.Collections.Generic;
using System.Linq;
using RearrangedS282;
using UnityEngine;
using L = RearrangedS282.ThreeCylinderInsideLayout;
using P = RearrangedS282.ThreeCylinderParts;
using V = RearrangedS282.ThreeCylinderValveGear;
using M = RearrangedS282.ThreeCylinderValveGear;

internal static class PartsChecks
{
    static void Valid(P.Part part, string name, bool closed = true)
    {
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;
        C(part.Vertices.Count > 0 && part.Triangles.Count % 3 == 0 && part.Uv.Count == part.Vertices.Count, $"{name}: mesh arrays consistent");
        C(part.Vertices.All(v => !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) && !float.IsInfinity(v.x + v.y + v.z)), $"{name}: finite vertices");
        C(part.Triangles.All(i => i >= 0 && i < part.Vertices.Count), $"{name}: valid indices");
        C(part.Uv.All(u => u.x >= -1e-5f && u.x <= 1.00001f && u.y >= -1e-5f && u.y <= 1.00001f), $"{name}: raw UVs in 0..1");
        int degenerate = 0;
        for (int i = 0; i < part.Triangles.Count; i += 3)
        {
            var a = part.Vertices[part.Triangles[i]]; var b = part.Vertices[part.Triangles[i + 1]]; var c = part.Vertices[part.Triangles[i + 2]];
            if (Vector3.Cross(b - a, c - a).magnitude < 1e-12f) degenerate++;
        }
        C(degenerate == 0, $"{name}: no zero-area triangles ({degenerate})");
        if (!closed) return;
        double volume = 0;
        for (int i = 0; i < part.Triangles.Count; i += 3)
            volume += Vector3.Dot(part.Vertices[part.Triangles[i]], Vector3.Cross(part.Vertices[part.Triangles[i + 1]], part.Vertices[part.Triangles[i + 2]]));
        C(volume > 0, $"{name}: solid faces outward");
    }

    static float Sep(V.XZ a, V.XZ b) => (a - b).Length;

    internal static void Run(string animationPath, List<string> report)
    {
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;
        // 1. Native finishes: patches sit inside the measured native islands.
        foreach (var (finish, u0, u1, v0, v1) in new[] { (P.Finish.Rod, .775f, .785f, .8374f, .8380f), (P.Finish.Casing, .001f, .082f, .636f, .817f) })
            foreach (var corner in new[] { Vector2.zero, Vector2.one, new Vector2(1, 0), new Vector2(0, 1), new Vector2(-.5f, 2f) })
            {
                var m = P.For(finish).Map(corner);
                C(m.x >= u0 - 1e-6f && m.x <= u1 + 1e-6f && m.y >= v0 - 1e-6f && m.y <= v1 + 1e-6f, $"{finish} patch stays in its native island");
            }
        // 2. Primitive orientation: reversed profiles and outlines still face outward.
        Valid(P.Lathe(P.Finish.Rod, new[] { new Vector2(1f, .2f), new Vector2(0f, .2f) }), "Reversed lathe");
        Valid(P.Plate(P.Finish.Rod, P.Stadium(new Vector2(0, 0), new Vector2(1, 0), .1f, .1f).AsEnumerable().Reverse().ToList(), .02f), "Reversed plate");

        var curves = ValveGearChecks.Load(animationPath);
        report.Add("");
        report.Add("Detailed parts (car metres):");
        foreach (var mk in InsideLayoutChecks.Mikados)
        {
            float s = mk.Scale, frontZ = mk.Name.StartsWith("stock") ? 10.220f : 10.536f;   // logged in game, 3.0.2.3
            float S(float n) => n * s;
            string n = mk.Name;
            // 3. Every built part is a valid outward solid.
            float casting = S(L.CylinderFrontS - L.CylinderRearS - 2f * L.CoverThickness), radius = S(L.CylinderRadius);
            var parts = new (string, P.Part)[] {
                ("casting", P.InsideCylinderCasting(casting, radius)), ("front cover", P.Cover(radius, true)), ("rear cover", P.Cover(radius, false)),
                ("gland", P.Gland(S(.034f))), ("drain cock", P.DrainCock(S(.10f))), ("slide bar", P.SlideBar(S(L.GuideFrontS - L.GuideRearS), S(L.CrossheadHalfWidth), S(L.GuideHalfThickness))),
                ("guide yoke", P.GuideYoke(.18f, S(L.CrossheadHalfHeight + 2f * L.GuideHalfThickness) + .02f, S(.05f))),
                ("crosshead", P.Crosshead(S(L.CrossheadHalfLength), S(L.CrossheadHalfHeight), S(L.CrossheadHalfWidth))),
                ("crank web", P.CrankWeb(S(L.Throw), S(L.PinRadius) * 1.7f, S(L.AxleRadius) * 1.6f, L.WebHalfThickness)),
                ("2:1 lever", P.Lever(new Vector2(-V.NativeValveX, 0), new Vector2(V.NativeValveX * .5f, 0), Vector2.zero, V.LeverHalfDepth, M.LeverEndRadius, M.FulcrumBossRadius)),
                ("equal lever", P.Lever(new Vector2(V.NativeValveX * .5f, 0), new Vector2(-V.NativeValveX * .5f, 0), Vector2.zero, V.LeverHalfDepth, M.LeverEndRadius, M.EqualBossRadius)),
                ("lever link", P.LeverLink(V.TwoToOneLeverAhead - V.EqualLeverAhead, V.LeverHalfDepth, .04f)),
                ("fulcrum bracket", P.FulcrumBracket(M.FrameHalfSpan, M.FulcrumRise, V.LeverHalfDepth, M.FulcrumBossRadius)),
                ("spindle extension", P.SpindleExtension(V.TwoToOneLeverAhead + M.ExtensionTail, S(M.SpindleRadius))),
                ("joint pin", P.JointPin(V.PinRadius, V.LeverHalfDepth + .02f)) };
            foreach (var (name, part) in parts) Valid(part, $"{n} {name}");

            // 4. Crosshead boss, piston-rod gland and rear dome fit between crosshead and rear cover.
            float crossFront = S(L.CrossheadFrontS + L.CrossheadHalfLength) + P.CrossheadBoss;
            float glandRear = S(L.CylinderRearS + L.CoverThickness) - P.DomeRear - P.GlandLength;
            C(crossFront <= glandRear - .01f, $"{n}: crosshead boss stops {((glandRear - crossFront) * 1000):F0} mm short of the piston-rod gland");
            // 5. Cover flange and bolts stay under the boiler and inside the frames.
            var front = L.AxisPoint(L.CylinderFrontS);
            float flangeTop = front.Y * s + (radius + .035f) * L.Axis.Z, boiler = 2.6096185f - .65f;
            C(flangeTop <= boiler - .05f, $"{n}: cover flange {((boiler - flangeTop) * 1000):F0} mm under the boiler");
            C(radius + .035f + .014f < L.WheelInnerFaceX - .2f, $"{n}: flange and bolts inside the frames");
            // 6. Inside front dome behind the equal lever's inside end and its gland seated on the cover.
            float CarZ(float z) => 8.0018787f + (z - 8.0018787f) * s;   // this Mikado's scale about driver 1
            float domeFront = CarZ(front.Z) + P.DomeFront * L.Axis.Z;
            float z1 = frontZ + V.EqualLeverAhead;
            C(domeFront + P.GlandLength <= z1 - M.LeverEndRadius - .02f, $"{n}: inside cover and gland {((z1 - M.LeverEndRadius - domeFront - P.GlandLength) * 1000):F0} mm behind the equal lever");
            float valveY = V.NativeValveY * s, rho = Math.Abs(valveY - front.Y * s);
            C(rho < radius + .035f, $"{n}: inside spindle gland on the front cover face");
            float seat = P.CoverSurface(radius, rho, true);
            C(seat >= .030f - 1e-5f && seat <= P.DomeFront + 1e-5f, $"{n}: gland seat on the cover profile");
            // 7. Swept valve gear: lever bosses, the outside glands and the fulcrum stretcher.
            float minPair = float.MaxValue, minGland = float.MaxValue;
            foreach (var c in curves)
                for (int k = 0; k < 360; k++)
                {
                    float ph = k / 360f;
                    var g = V.Solve((c.At(ph + 2f / 3f) - c.Mid) * s, (c.At(ph) - c.Mid) * s, V.NativeValveX, frontZ);
                    var two = new[] { (g.LeftTip, M.LeverEndRadius), (g.Fulcrum, M.FulcrumBossRadius), (g.ShortEnd, M.LeverEndRadius) };
                    var eq = new[] { (g.RightTip, M.LeverEndRadius), (g.EqualCentre, M.EqualBossRadius), (g.InsideTip, M.LeverEndRadius) };
                    foreach (var (a, ra) in two) foreach (var (b, rb) in eq) minPair = Math.Min(minPair, Sep(a, b) - ra - rb);
                    minGland = Math.Min(minGland, g.RightTip.Z - M.LeverEndRadius - (frontZ + P.GlandLength));
                }
            C(minPair >= .005f, $"{n}: 2:1 and equal lever bosses never touch ({minPair * 1000:F0} mm)");
            C(minGland >= .003f, $"{n}: equal lever right end clears the outside gland ({minGland * 1000:F0} mm)");
            float stretcherY = valveY - M.FulcrumRise;
            C(stretcherY - .025f > mk.Lead.Max(l => l.R) * 2f + .1f, $"{n}: fulcrum stretcher above the pony truck");
            C(M.FrameHalfSpan < L.WheelInnerFaceX, $"{n}: fulcrum stretcher between the frames");
            report.Add($"  {n}: crosshead-to-gland {(glandRear - crossFront) * 1000:F0} mm, flange-to-boiler {(boiler - flangeTop) * 1000:F0} mm, " +
                $"lever bosses {minPair * 1000:F0} mm, lever-to-gland {minGland * 1000:F0} mm, inside cover-to-lever {(z1 - M.LeverEndRadius - domeFront - P.GlandLength) * 1000:F0} mm");
        }
    }
}
