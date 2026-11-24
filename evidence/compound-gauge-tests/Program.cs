using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RearrangedS282;
using UnityEngine;

// Offline check of the compound LP receiver dial geometry against the actual
// native s282_gauges mesh (exported locally from the game; not committed).
static class Program
{
    static int checks;
    static void Check(bool ok, string label) { if (!ok) throw new Exception(label); checks++; }
    static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

    static int Main(string[] args)
    {
        var (vertices, normals, uv, triangles) = LoadObj(args[0]);
        var pieces = CompoundGaugeGeometry.Pieces(vertices, uv, new[] { triangles });
        Check(pieces.Count == 26, "Native s282_gauges splits into 26 welded pieces (" + pieces.Count + ")");

        // Chest dial: the 0-18 bar print at UV ~(.86,.37); hub at (-0.698, 2.684, 1.492) in mesh space.
        var chest = CompoundGaugeGeometry.DialNear(pieces, vertices, uv, new Vector3(-.698f, 2.684f, 1.492f));
        Check(Math.Abs(chest.Body.UvCentre.x - .86f) < .03f && Math.Abs(chest.Body.UvCentre.y - .365f) < .03f, "Chest dial carries the small 0-18 bar print");
        Check(chest.Body.Triangles.Count / 3 == 32 && chest.Hub.Triangles.Count / 3 == 48, "Chest dial body and hub found");
        var lp = CompoundGaugeGeometry.DialWithFace(pieces, vertices, uv, CompoundGaugeGeometry.LowPressureFaceUv);
        Check(lp.Body != chest.Body && (lp.Body.Centroid - new Vector3(-.676f, 2.521f, 1.475f)).magnitude < .01f, "0-8 bar brake dial found by its print");
        Check(lp.Body.Triangles.Count / 3 == 32 && lp.Hub.Triangles.Count / 3 == 48, "Brake dial body and hub found");
        foreach (var f in new[] { chest.Frame, lp.Frame })
        {
            Check(Math.Abs(f.Right.magnitude - 1) < 1e-4 && Math.Abs(f.Up.magnitude - 1) < 1e-4 && Math.Abs(f.Normal.magnitude - 1) < 1e-4, "Dial frame axes are unit");
            Check(Math.Abs(Dot(f.Right, f.Up)) < 1e-4 && Math.Abs(Dot(f.Right, f.Normal)) < 1e-4 && Math.Abs(Dot(f.Up, f.Normal)) < 1e-4, "Dial frame is orthogonal");
        }
        Check((chest.Frame.Centre - chest.Hub.Centroid).magnitude < .005f, "Chest dial centre is on its needle hub");

        // Place the LP dial and measure it again as if it were native.
        var offset = WheelRearrangerGaugeOffset();
        var copy = CompoundGaugeGeometry.Place(lp, chest, offset, vertices, normals, uv, 1);
        Check(copy.Vertices.Length == (32 + 48) * 3 && copy.SubMeshTriangles[0].Length == copy.Vertices.Length, "Copy keeps every dial and hub triangle");
        var copyPieces = CompoundGaugeGeometry.Pieces(copy.Vertices, copy.Uv, copy.SubMeshTriangles);
        var placed = CompoundGaugeGeometry.DialWithFace(copyPieces, copy.Vertices, copy.Uv, CompoundGaugeGeometry.LowPressureFaceUv);
        Check(Dot(placed.Frame.Right, chest.Frame.Right) > .9999f && Dot(placed.Frame.Up, chest.Frame.Up) > .9999f && Dot(placed.Frame.Normal, chest.Frame.Normal) > .9999f,
            "Placed LP print is upright and faces the same way as the CHEST print");
        var expected = chest.Frame.Centre + chest.Frame.Right * offset.x + chest.Frame.Up * offset.y + chest.Frame.Normal * offset.z;
        Check((placed.Frame.Centre - expected).magnitude < .001f && (copy.Centre - expected).magnitude < 1e-5f, "Placed LP centre is the CHEST centre plus the offset");

        // The two dials must not overlap in the dial plane.
        float Radius(CompoundGaugeGeometry.Dial d, Vector3[] v) => d.Body.Triangles.Max(i => { var l = d.Frame.ToLocal(v[i]); return (float)Math.Sqrt(l.x * l.x + l.y * l.y); });
        float rChest = Radius(chest, vertices), rLp = Radius(placed, copy.Vertices);
        float gap = (float)Math.Sqrt(offset.x * offset.x + offset.y * offset.y) - rChest - rLp;
        Check(gap > .004f && gap < .03f, $"LP dial sits just clear of the CHEST dial (gap {gap * 1000:F1} mm; radii {rChest * 1000:F1}/{rLp * 1000:F1} mm)");
        Check(Math.Abs(rChest - rLp) < .004f, "LP dial is the same size as the CHEST dial");

        // Housing: the cab mesh s282_glass draws one can/glass piece per dial. The LP dial copies the CHEST
        // dial's piece, moved by the same offset, so it carries the same housing.
        var (gv, gn, guv, gt) = LoadObj(args[1]);
        var glassPieces = CompoundGaugeGeometry.Pieces(gv, guv, new[] { gt });
        Check(glassPieces.Count == 5 && glassPieces.All(p => p.Triangles.Count / 3 == 160), "Native s282_glass splits into five 160-triangle housings (" + glassPieces.Count + ")");
        var housing = CompoundGaugeGeometry.HousingNear(glassPieces, chest.Frame.Centre);
        Check((housing.Centroid - chest.Frame.Centre).magnitude < .03f && glassPieces.Where(p => p != housing).All(p => (p.Centroid - chest.Frame.Centre).magnitude > .15f), "The CHEST dial's housing is the nearest glass piece, the next is more than 15 cm away");
        var shift = chest.Frame.DirectionToMesh(offset);
        var hcopy = CompoundGaugeGeometry.PlaceHousing(housing, shift, gv, gn, guv, 1);
        Check(hcopy.Vertices.Length == 160 * 3 && hcopy.SubMeshTriangles[0].Length == hcopy.Vertices.Length, "Housing copy keeps every triangle");
        var hmin = hcopy.Vertices.Aggregate((a, b) => new Vector3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z)));
        var hmax = hcopy.Vertices.Aggregate((a, b) => new Vector3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z)));
        Check(((hmin + hmax) * .5f - (housing.Min + housing.Max) * .5f - shift).magnitude < 1e-4f, "Housing copy is the CHEST housing moved by exactly the LP offset");
        // The LP housing must stay clear of the CHEST housing in the dial plane and cover the LP print.
        float housingRadius = housing.Triangles.Distinct().Max(i => { var l = chest.Frame.ToLocal(gv[i]); return (float)Math.Sqrt(l.x * l.x + l.y * l.y); });
        float housingGap = (float)Math.Sqrt(offset.x * offset.x + offset.y * offset.y) - 2f * housingRadius;
        Check(housingGap > -.001f, $"The LP housing does not overlap the CHEST housing (gap {housingGap * 1000:F1} mm, radius {housingRadius * 1000:F1} mm)");
        Check(housingRadius >= rLp - .002f, "The housing is at least as wide as the LP print");

        // Needle mapping: native CHEST is absolute 1..19 bar over the 0-18 print at
        // +-135 deg; the 0-8 print shares the sweep, so absolute 1..9 bar.
        Check(WheelRearrangerLpRange() == (1f, 9f), "LP needle maps absolute 1..9 bar to the 0-8 bar print");

        Console.WriteLine($"{{\"passed\":true,\"checks\":{checks},\"pieces\":{pieces.Count},\"gapMm\":{gap * 1000:F1}," +
            $"\"chestCentre\":\"{chest.Frame.Centre}\",\"lpCentre\":\"{placed.Frame.Centre}\",\"scope\":\"Pure geometry on the exported native s282_gauges mesh. In-game placement on the copper line, needle hierarchy and port binding need James's look.\"}}");
        return 0;
    }

    // Mirrors WheelRearranger.LowPressureDialOffset / range (kept in step by Validate.CompoundGauges.ps1).
    static Vector3 WheelRearrangerGaugeOffset() => new Vector3(float.Parse(Environment.GetEnvironmentVariable("LP_OFFSET_X"), CultureInfo.InvariantCulture),
        float.Parse(Environment.GetEnvironmentVariable("LP_OFFSET_Y"), CultureInfo.InvariantCulture), float.Parse(Environment.GetEnvironmentVariable("LP_OFFSET_Z"), CultureInfo.InvariantCulture));
    static (float, float) WheelRearrangerLpRange() => (float.Parse(Environment.GetEnvironmentVariable("LP_MIN"), CultureInfo.InvariantCulture), float.Parse(Environment.GetEnvironmentVariable("LP_MAX"), CultureInfo.InvariantCulture));

    static (Vector3[], Vector3[], Vector2[], int[]) LoadObj(string path)
    {
        var v = new List<Vector3>(); var vt = new List<Vector2>(); var vn = new List<Vector3>();
        var outV = new List<Vector3>(); var outN = new List<Vector3>(); var outT = new List<Vector2>(); var tris = new List<int>();
        var map = new Dictionary<string, int>();
        float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        foreach (var line in File.ReadLines(path))
        {
            var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) continue;
            if (p[0] == "v") v.Add(new Vector3(F(p[1]), F(p[2]), F(p[3])));
            else if (p[0] == "vt") vt.Add(new Vector2(F(p[1]), F(p[2])));
            else if (p[0] == "vn") vn.Add(new Vector3(F(p[1]), F(p[2]), F(p[3])));
            else if (p[0] == "f")
            {
                var corners = p.Skip(1).Select(c =>
                {
                    if (!map.TryGetValue(c, out int i))
                    {
                        var q = c.Split('/'); i = outV.Count; map[c] = i;
                        outV.Add(v[int.Parse(q[0]) - 1]); outT.Add(vt[int.Parse(q[1]) - 1]); outN.Add(q.Length > 2 && q[2] != "" ? vn[int.Parse(q[2]) - 1] : Vector3.zero);
                    }
                    return i;
                }).ToArray();
                for (int k = 1; k + 1 < corners.Length; k++) { tris.Add(corners[0]); tris.Add(corners[k]); tris.Add(corners[k + 1]); }
            }
        }
        return (outV.ToArray(), outN.ToArray(), outT.ToArray(), tris.ToArray());
    }
}
