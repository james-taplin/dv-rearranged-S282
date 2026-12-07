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
        // James, 2 Dec 2026: lever pins and nuts were invisible from some angles. A net positive
        // volume let inward lathe sides pass behind outward caps. Every edge of a consistently
        // wound closed solid is used once in each direction (positions welded at 0.1 mm).
        var directed = new Dictionary<(Vector3Int, Vector3Int), int>();
        Vector3Int Key(int i) => Vector3Int.RoundToInt(part.Vertices[i] * 10000f);
        for (int i = 0; i < part.Triangles.Count; i += 3)
            for (int k = 0; k < 3; k++)
            {
                var e = (Key(part.Triangles[i + k]), Key(part.Triangles[i + (k + 1) % 3]));
                if (e.Item1 == e.Item2) continue;
                directed[e] = directed.TryGetValue(e, out int n) ? n + 1 : 1;
            }
        int unpaired = directed.Count(e => !directed.TryGetValue((e.Key.Item2, e.Key.Item1), out int back) || back != e.Value);
        C(unpaired == 0, $"{name}: every edge wound consistently ({unpaired} unpaired)");
    }

    // Every triangle of a quad set faces its stated outward normal (ThreeCylinderBodyCut plates).
    internal static void Faces(IList<Vector3> vertices, IList<int> triangles, IList<Vector3> normals, string name)
    {
        int wrong = 0;
        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), normals[triangles[i]]) <= 0f) wrong++;
        }
        ThreeCylinderChecks.Check(wrong == 0, $"{name}: every face wound towards its normal ({wrong} reversed)");
    }

    // ThreeCylinderBodyCut's boiler support plates under the car frames a split body part can
    // have: identity, mirrored in x (as the LMS split parts measure), and rotated plus mirrored.
    static void BoilerPlates()
    {
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;
        Vector3 Mirror(Vector3 p) => new Vector3(-p.x, p.y, p.z);
        Vector3 Turn(Vector3 p) => new Vector3(p.z, p.y, -p.x);       // 90 degrees about y
        Vector3 Unturn(Vector3 p) => new Vector3(-p.z, p.y, p.x);
        var offset = new Vector3(.3f, -1.2f, 4.88f);
        var frames = new (string Name, Func<Vector3, Vector3> ToMesh, Func<Vector3, Vector3> ToCar, Func<Vector3, Vector3> Normal)[] {
            ("identity", p => p, p => p, n => n),
            ("mirrored", p => Mirror(p - offset), q => Mirror(q) + offset, Mirror),
            ("rotated and mirrored", p => Mirror(Unturn(p - offset)), q => Turn(Mirror(q)) + offset, n => Mirror(Unturn(n))) };
        // Plain plates (three-cylinder) and the articulated layouts' trapezoid supports.
        foreach (var f in frames)
        foreach (float inset in new[] { 0f, .16f })
        {
            var quads = ThreeCylinderBodyCut.PlateQuads(8.68f, 9.88f, f.ToMesh, f.Normal, inset);
            C(quads.Count == 10, $"Boiler support plates ({f.Name}): ten faces");
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var triangles = new List<int>();
            foreach (var q in quads)
            {
                int start = vertices.Count;
                foreach (var p in q.Points) { vertices.Add(p); normals.Add(q.Normal); }
                foreach (int k in q.Order) triangles.Add(start + k);
                // The stated normal points out of its own plate (car frame).
                var centre = f.ToCar((q.Points[0] + q.Points[2]) * .5f);
                float plateX = Math.Sign(centre.x) * (ThreeCylinderBodyCut.PlateQuadHalfWidth);
                var plateCentre = new Vector3(plateX, (ThreeCylinderBodyCut.PlateBottom + ThreeCylinderBodyCut.PlateTop) * .5f, (8.68f + 9.88f) * .5f);
                C(Vector3.Dot(centre - plateCentre, q.CarNormal) > 0f, $"Boiler support plates ({f.Name}): face normal points out of its plate");
            }
            Faces(vertices, triangles, normals, $"Boiler support plates ({f.Name})");
        }
        // Supports stay inside their span, in order, narrow at the head: one on the 4-6-6-4's
        // 1.3 m span, three on a Mallet's 5 m, and a sliver on the shortest.
        foreach (var (rear, front, count) in new[] { (8.58f, 9.88f, 1), (4.43f, 9.43f, 3), (9.36f, 9.52f, 1) })
        {
            var supports = ThreeCylinderBodyCut.Supports(rear, front).ToList();
            C(supports.Count == count, $"Boiler supports over {rear}..{front}: {count} expected, {supports.Count} built");
            float previous = rear;
            foreach (var s in supports)
            {
                C(s.Rear >= previous - 1e-4f && s.Front <= front + 1e-4f && s.Front - s.Rear <= ThreeCylinderBodyCut.SupportFoot + 1e-4f,
                    $"Boiler support over {rear}..{front}: inside its span, no wider than the foot");
                C(s.HeadInset > 0f && s.Front - s.Rear - 2f * s.HeadInset > 0f, $"Boiler support over {rear}..{front}: tapers to a head");
                previous = s.Front;
            }
        }
    }

    static float Sep(V.XZ a, V.XZ b) => (a - b).Length;

    internal static void Run(string animationPath, List<string> report)
    {
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;
        // 1. Native finishes: patches sit inside the measured native islands.
        foreach (var (finish, u0, u1, v0, v1) in new[] { (P.Finish.Rod, .775f, .785f, .8374f, .8380f), (P.Finish.Casing, .001f, .082f, .636f, .817f), (P.Finish.Frame, .590f, .854f, .776f, .790f) })
            foreach (var corner in new[] { Vector2.zero, Vector2.one, new Vector2(1, 0), new Vector2(0, 1), new Vector2(-.5f, 2f) })
            {
                var m = P.For(finish).Map(corner);
                C(m.x >= u0 - 1e-6f && m.x <= u1 + 1e-6f && m.y >= v0 - 1e-6f && m.y <= v1 + 1e-6f, $"{finish} patch stays in its native island");
            }
        // 2. Primitive orientation: reversed profiles and outlines still face outward.
        Valid(P.Lathe(P.Finish.Rod, new[] { new Vector2(1f, .2f), new Vector2(0f, .2f) }), "Reversed lathe");
        Valid(P.Plate(P.Finish.Rod, P.Stadium(new Vector2(0, 0), new Vector2(1, 0), .1f, .1f).AsEnumerable().Reverse().ToList(), .02f), "Reversed plate");
        Valid(P.Lathe(P.Finish.Rod, new[] { new Vector2(0f, .03f), new Vector2(.004f, .03f) }, 12), "Thin washer (caps outweigh sides)");
        Valid(P.Lathe(P.Finish.Rod, new[] { new Vector2(0f, .005f), new Vector2(1f, .005f) }, 12), "Long rod (sides outweigh caps)");
        BoilerPlates();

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
                ("fulcrum bracket without pedestal", P.FulcrumBracket(M.FrameHalfSpan, V.LeverHalfDepth + .034f, V.LeverHalfDepth, M.FulcrumBossRadius, .0095f, false)),
                ("spindle extension", P.SpindleExtension(V.TwoToOneLeverAhead + M.ExtensionTail, S(M.SpindleRadius))),
                ("universal joint knuckle", P.UJointKnuckle(S(M.SpindleRadius))), ("universal joint spindle", P.UJointSpindle(M.InsideSpindleLength(.5f, 1f), S(M.SpindleRadius))),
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
            C(V.PilotDeckTop > mk.Lead.Max(l => l.R) * 2f + .1f, $"{n}: fulcrum stretcher (on the pilot plate) above the pony truck");
            C(M.FrameHalfSpan < L.WheelInnerFaceX, $"{n}: fulcrum stretcher between the frames");
            report.Add($"  {n}: crosshead-to-gland {(glandRear - crossFront) * 1000:F0} mm, flange-to-boiler {(boiler - flangeTop) * 1000:F0} mm, " +
                $"lever bosses {minPair * 1000:F0} mm, lever-to-gland {minGland * 1000:F0} mm, inside cover-to-lever {(z1 - M.LeverEndRadius - domeFront - P.GlandLength) * 1000:F0} mm");
        }

        // 8. Inside cylinder bay (James, 2 Dec 2026), on every layout: gussets, crossmember, steam
        // pipes, relief valves, lubricator and drain rod, as ThreeCylinderInsideMotion.BuildBay builds them.
        report.Add("Inside cylinder bay (car metres):");
        float plateX = ThreeCylinderBodyCut.BoxHalfWidth - ThreeCylinderBodyCut.PlateThickness;
        foreach (var lay in InsideLayoutChecks.Layouts)
        {
            float s = lay.Scale;
            Vector3 Car(L.YZ p) => new Vector3(0f, p.Y * s, lay.Offset + p.Z * s);
            var bay = P.Bay(Car(L.AxisPoint(L.CylinderRearS + L.CoverThickness)), Car(L.AxisPoint(L.CylinderFrontS - L.CoverThickness)),
                new Vector3(0f, L.Axis.Y, L.Axis.Z), L.CylinderRadius * s, s, M.FrameHalfSpan, .18f);
            string n = lay.Name; var i = bay.Info;
            Valid(bay.Frame, $"{n}: bay frames"); Valid(bay.Plumbing, $"{n}: bay plumbing");
            C(i.GussetInnerX < plateX - .05f && i.GussetTop > ThreeCylinderBodyCut.PlateBottom + .1f && i.GussetTop <= ThreeCylinderBodyCut.PlateTop,
                $"{n}: rear gussets span cylinder to side plate (inner x{i.GussetInnerX:F3}, top y{i.GussetTop:F3})");
            C(i.LivePipe >= P.MinSteamPipeRise && i.ExhaustPipe >= P.MinSteamPipeRise, $"{n}: both steam pipes reach the smokebox ({i.LivePipe * 1000:F0}, {i.ExhaustPipe * 1000:F0} mm)");
            C(i.CrossmemberBottom > .3f && i.RodLow > .3f, $"{n}: crossmember and drain rod clear the track ({i.CrossmemberBottom:F3}, {i.RodLow:F3})");
            C(i.CrossmemberZ + i.CrossmemberHalfDepth < ThreeCylinderBodyCut.AirPumpRearZ - .01f || i.CrossmemberHalfSpan <= .38f, $"{n}: front crossmember clears the native air pump");
            foreach (var (leadZ, leadR) in lay.Lead)
                if (Math.Abs(leadZ - i.CrossmemberZ) < leadR + i.CrossmemberHalfDepth)
                    C(i.CrossmemberBottom > 2f * leadR + .03f, $"{n}: front crossmember clears the lead wheel at z{leadZ:F2}");
            report.Add($"  {n}: gussets x{i.GussetInnerX:F3}..{plateX:F3} to y{i.GussetTop:F3}; crossmember z{i.CrossmemberZ:F3} x+-{i.CrossmemberHalfSpan:F2} y{i.CrossmemberBottom:F3}..{i.CrossmemberTop:F3}; " +
                $"live/exhaust pipes {i.LivePipe * 1000:F0}/{i.ExhaustPipe * 1000:F0} mm");
        }
    }
}
