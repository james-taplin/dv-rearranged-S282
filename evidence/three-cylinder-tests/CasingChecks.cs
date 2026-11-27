// Three-cylinder layouts, step 6 fixture: remodelled outside casings.
// Runs the production ThreeCylinderCasingShape over the measured native casing and
// cock meshes (evidence/cylinder-casing-tests/native-casings.json, LOD0 and LOD1,
// body frame). Checks the barrel bore, the untouched valve chest and length, the
// attached bracket and cocks, folds and symmetry. Rendering is not checked.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using RearrangedS282;
using UnityEngine;
using Shape = RearrangedS282.ThreeCylinderCasingShape;

internal static class CasingChecks
{
    static float Radius(Vector3 p) { float dx = Mathf.Abs(p.x) - Shape.BarrelX, dy = p.y - Shape.BarrelY; return (float)Math.Sqrt(dx * dx + dy * dy); }
    static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
    static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

    internal static void Run(string path, List<string> report)
    {
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;
        void Near(float a, float b, string why, float tol) => C(Math.Abs(a - b) <= tol, why + $" ({a:G6} vs {b:G6})");
        float f = Shape.BoreScale, shift = Shape.BarrelRadius * (1f - f);
        Near(f, ThreeCylinderEngine.BoreScale, "Casing bore scale equals the engine conversion's", 1e-7f);
        Near(f * f, ThreeCylinderEngine.AreaScale, "Recorded casing scale gives two-thirds piston area per cylinder", 1e-6f);
        var probe = new Vector3(1.2f, .5f, 9.4f);
        C(Shape.Outside(probe, 1f) == probe, "Factor 1 changes nothing");
        bool refused = false; try { Shape.Outside(probe, 1.2f); } catch (ArgumentOutOfRangeException) { refused = true; }
        C(refused, "Enlarging is refused");

        report.Add("");
        report.Add("Outside casings (native body frame):");
        var sources = (JArray)JObject.Parse(File.ReadAllText(path))["sources"];
        foreach (JObject source in sources.Take(2))
            foreach (JObject part in source["parts"])
            {
                string name = (string)part["name"];
                bool cocks = name.EndsWith("cocks");
                var v = part["vertices"].Select(q => new Vector3((float)q[0], (float)q[1], (float)q[2])).ToArray();
                var tris = part["triangles"].Select(t => new[] { (int)t[0], (int)t[1], (int)t[2] }).ToArray();
                var used = new HashSet<int>(tris.SelectMany(t => t));
                var m = v.Select(p => Shape.Outside(p)).ToArray();
                float maxMove = 0f; int chest = 0;
                foreach (int i in used)
                {
                    C(m[i].z == v[i].z, $"{name}: length unchanged");
                    maxMove = Math.Max(maxMove, (m[i] - v[i]).magnitude);
                    if (v[i].y >= Shape.ChestToY) { C(m[i] == v[i], $"{name}: valve chest unchanged"); chest++; }
                    var mirror = Shape.Outside(new Vector3(-v[i].x, v[i].y, v[i].z));
                    C(mirror.x == -m[i].x && mirror.y == m[i].y, $"{name}: left and right mirror each other");
                }
                C(maxMove <= shift + 1e-4f, $"{name}: nothing moves more than the barrel's change ({maxMove * 1000:F1} mm)");
                // Folds: no triangle with real area turns over.
                int flips = 0, faces = 0;
                foreach (var t in tris)
                {
                    var n0 = Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]); var n1 = Cross(m[t[1]] - m[t[0]], m[t[2]] - m[t[0]]);
                    if (n0.magnitude < 1e-7f) continue;
                    faces++; if (Dot(n0, n1) <= 0f) flips++;
                }
                C(flips == 0, $"{name}: no folded triangles ({faces} faces)");
                if (cocks)
                {
                    // The cross pipe under the locomotive stays; cock bodies at the barrels move with them.
                    var manifold = used.Where(i => Math.Abs(v[i].x) < .55f && Radius(v[i]) >= Shape.BarrelRadius + Shape.OffsetToR).ToArray();
                    foreach (int i in manifold) C(m[i] == v[i], $"{name}: cock manifold under the locomotive unchanged");
                    int stretched = used.Count(i => Math.Abs(v[i].x) < .55f && m[i] != v[i]);
                    C(manifold.Length > used.Count / 2, $"{name}: most of the cock mesh is the fixed manifold ({manifold.Length}/{used.Count})");
                    var near = used.Where(i => Radius(v[i]) > Shape.BarrelRadius && Radius(v[i]) < Shape.BarrelRadius + Shape.OffsetFromR && v[i].y < Shape.ChestFromY).ToArray();
                    C(near.Length > 0, $"{name}: cock bodies found beside the barrels");
                    foreach (int i in near) Near(Radius(v[i]) - Radius(m[i]), shift, $"{name}: cock body follows the barrel surface", 2e-4f);
                    report.Add($"  {name,-18} {used.Count,5} vertices: {manifold.Length} manifold kept, {near.Length} pipe-end vertices at the barrels moved {shift * 1000:F0} mm, {stretched} inboard pipe vertices on the blend, max move {maxMove * 1000:F1} mm, 0 folds");
                    continue;
                }
                // Barrel: the measured outer surface goes to the new bore.
                var barrel = used.Where(i => v[i].z > 9.0f && v[i].z < 10.15f && v[i].y < 1.0f && Math.Abs(Radius(v[i]) - Shape.BarrelRadius) < .004f).ToArray();
                C(barrel.Length >= 16, $"{name}: barrel surface found ({barrel.Length})");
                foreach (int i in barrel)
                {
                    float r = Radius(v[i]);
                    Near(Radius(m[i]), r <= Shape.BarrelRadius ? r * f : r - shift, $"{name}: barrel surface at the three-cylinder bore", 1e-4f);
                    C(Math.Abs(Radius(m[i]) - Shape.BarrelRadius * f) <= Math.Abs(r - Shape.BarrelRadius) + 1e-4f,
                        $"{name}: barrel no less round than the native one");
                }
                float low0 = used.Min(i => v[i].y), low1 = used.Min(i => m[i].y);
                Near(low1 - low0, shift, $"{name}: drain bracket rises with the barrel bottom", .003f);
                float inner0 = used.Where(i => v[i].y < Shape.ChestFromY).Min(i => Math.Abs(v[i].x)), inner1 = used.Where(i => v[i].y < Shape.ChestFromY).Min(i => Math.Abs(m[i].x));
                C(inner1 >= inner0, $"{name}: barrel's inboard face moves away from the frames, not into them");
                report.Add($"  {name,-18} {used.Count,5} vertices: barrel r {Shape.BarrelRadius:F3} -> {Shape.BarrelRadius * f:F3}, lowest y {low0:F3} -> {low1:F3}, inboard |x| {inner0:F3} -> {inner1:F3}, {chest} chest vertices kept, 0 folds");
            }
    }
}
