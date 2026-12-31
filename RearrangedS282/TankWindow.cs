#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // The S060's front cab windows in the S282 cab of the 2-6-4T (James, 29 Dec 2026). Lengths are car metres with
    // the cab where arrangement 59 puts it, .30 m behind the native one. At .94 of its size the S060's frame is as
    // deep as this cab's wall and its glass stands where the oval panes stood. The openings clear the two brass
    // pipes inside (x .847 and 1.345) and the top of the side tanks (y 2.81).
    internal static class TankWindow
    {
        internal const float CabShift = -.30f, Size = .94f, Across = 1.075f, Sill = 2.83f, Glass = .5217f;
        internal const float Outer = .5425f, Inner = .487f;
        // The S060 pane: its centre, lower edge, and depth in the S060's own car metres.
        private const float DonorAcross = .976f, DonorSill = 2.818f, DonorGlass = -1.3165f;
        private static readonly Rect Opening = Rect.MinMaxRect(.8635f, 2.83f, 1.2865f, 3.3705f);
        // The sheet renewed around the opening. It takes in all of the native oval and stays below the eaves.
        private static readonly Rect Patch = Rect.MinMaxRect(.80f, 2.32f, 1.34f, 3.41f);
        // The whistle cord and its brackets cross the new window, so they rise clear of it.
        internal const float CordLift = .10f;

        internal static Vector3 Place(Vector3 donor) => new Vector3(
            Size * donor.x + Mathf.Sign(donor.x) * (Across - Size * DonorAcross), Sill + Size * (donor.y - DonorSill), Glass + Size * (donor.z - DonorGlass));

        private sealed class Points
        {
            private readonly Mesh mesh;
            internal readonly List<Vector3> P = new List<Vector3>();
            private readonly List<Vector3> n = new List<Vector3>();
            private readonly List<Vector4> t = new List<Vector4>();
            private readonly List<Color> c = new List<Color>();
            private readonly List<Vector2>[] uv = Enumerable.Range(0, 4).Select(i => new List<Vector2>()).ToArray();
            internal readonly List<Vector3> Car;
            internal Points(Mesh mesh, Matrix4x4 toCar)
            {
                this.mesh = mesh;
                mesh.GetVertices(P); mesh.GetNormals(n); mesh.GetTangents(t); mesh.GetColors(c);
                for (int i = 0; i < 4; i++) mesh.GetUVs(i, uv[i]);
                Car = P.Select(p => toCar.MultiplyPoint3x4(p)).ToList();
            }
            // The texture of point k at point i.
            internal void Wear(int i, int k) { foreach (var set in uv) if (set.Count > 0) set[i] = set[k]; }
            // A new point as a weighted mix of three others, in every channel the mesh has.
            internal int Mix(int i, int j, int k, float a, float b, float d)
            {
                P.Add(a * P[i] + b * P[j] + d * P[k]); Car.Add(a * Car[i] + b * Car[j] + d * Car[k]);
                if (n.Count > 0) n.Add((a * n[i] + b * n[j] + d * n[k]).normalized);
                if (t.Count > 0) t.Add(t[i]);
                if (c.Count > 0) c.Add(c[i]);
                foreach (var set in uv) if (set.Count > 0) set.Add(a * set[i] + b * set[j] + d * set[k]);
                return P.Count - 1;
            }
            internal void Write()
            {
                if (P.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(P);
                if (n.Count > 0) mesh.SetNormals(n);
                if (t.Count > 0) mesh.SetTangents(t);
                if (c.Count > 0) mesh.SetColors(c);
                for (int i = 0; i < 4; i++) if (uv[i].Count > 0) mesh.SetUVs(i, uv[i]);
            }
        }

        // Label of the connected piece each point belongs to (points at one place count as one).
        internal static int[] Pieces(IList<Vector3> p, IEnumerable<int[]> faces)
        {
            var at = new Dictionary<Vector3Int, int>();
            var parent = new int[p.Count];
            for (int i = 0; i < parent.Length; i++)
            {
                var key = Vector3Int.RoundToInt(p[i] * 10000f);
                if (!at.TryGetValue(key, out parent[i])) at[key] = parent[i] = i;
            }
            int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            foreach (var t in faces)
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int a = Root(t[i]);
                    parent[Root(t[i + 1])] = a; parent[Root(t[i + 2])] = a;
                }
            return Enumerable.Range(0, parent.Length).Select(Root).ToArray();
        }

        // Replaces the oval window in one cab front sheet (at car depth wall) with the new opening. With fittings,
        // the old window's rim, lining and bolts go too and the whistle cord's brackets rise.
        internal static Mesh Cut(Mesh source, Matrix4x4 toCar, float wall, bool fittings) => Work(source, toCar, wall, fittings, true);
        // The same for a mesh that only carries the old window's fittings and the cord's brackets.
        internal static Mesh Clear(Mesh source, Matrix4x4 toCar, float wall) => Work(source, toCar, wall, true, false);
        private static Mesh Work(Mesh source, Matrix4x4 toCar, float wall, bool fittings, bool sheet)
        {
            if (!source.isReadable) throw new InvalidOperationException("Cab mesh " + source.name + " cannot be read.");
            var mesh = Object.Instantiate(source);
            mesh.name = source.name;
            var points = new Points(mesh, toCar);
            var car = points.Car;
            var faces = Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetTriangles(s)).ToArray();
            var drop = new HashSet<int>();
            if (fittings)
            {
                var piece = Pieces(points.P, faces);
                var used = new HashSet<int>(faces.SelectMany(t => t));
                var lift = toCar.inverse.MultiplyVector(Vector3.up * CordLift);
                foreach (var part in used.GroupBy(i => piece[i]))
                {
                    var low = Vector3.one * 9f; var high = Vector3.one * -9f;
                    foreach (int i in part)
                    {
                        var q = car[i]; q.x = Mathf.Abs(q.x);
                        low = Vector3.Min(low, q); high = Vector3.Max(high, q);
                    }
                    if (Within(low, high, .80f, 1.345f, 2.34f, 3.11f, wall - .02f, wall + .08f)) drop.Add(part.Key);
                    else if (Within(low, high, .60f, 1.32f, 3.03f, 3.335f, wall - .09f, wall + .01f))
                        foreach (int i in part.Concat(Enumerable.Range(0, piece.Length).Where(i => piece[i] == part.Key)).Distinct().ToArray())
                        { points.P[i] += lift; car[i] += Vector3.up * CordLift; }
                }
                for (int s = 0; s < faces.Length; s++) faces[s] = Keep(faces[s], (a, b, c) => !drop.Contains(piece[a]));
            }
            var best = new Dictionary<float, (float Area, int A, int B, int C, int Set)>();
            for (int s = 0; sheet && s < faces.Length; s++)
            {
                var kept = new List<int>();
                var t = faces[s];
                for (int i = 0; i < t.Length; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    float side = Mathf.Sign(car[a].x + car[b].x + car[c].x);
                    Vector2 A = Flat(car[a], side), B = Flat(car[b], side), C = Flat(car[c], side);
                    bool flat = Mathf.Abs(car[a].z - wall) < .004f && Mathf.Abs(car[b].z - wall) < .004f && Mathf.Abs(car[c].z - wall) < .004f;
                    if (!flat)
                    {
                        // The lining of the oval, which is part of the wall itself.
                        if (fittings && new[] { a, b, c }.All(k => Oval(Flat(car[k], side)) && car[k].z > wall - .004f && car[k].z < wall + .065f)) continue;
                        kept.Add(a); kept.Add(b); kept.Add(c); continue;
                    }
                    var low = Vector2.Min(A, Vector2.Min(B, C)); var high = Vector2.Max(A, Vector2.Max(B, C));
                    if (high.x <= Patch.xMin || low.x >= Patch.xMax || high.y <= Patch.yMin || low.y >= Patch.yMax)
                    { kept.Add(a); kept.Add(b); kept.Add(c); continue; }
                    float area = Mathf.Abs((B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x));
                    if (!best.TryGetValue(side, out var old) || area > old.Area) best[side] = (area, a, b, c, s);
                    // What is outside the renewed sheet stays; each edge splits off its own piece.
                    var rest = new List<int> { a, b, c };
                    foreach (var line in new Func<Vector2, float>[] { q => q.x - Patch.xMin, q => Patch.xMax - q.x, q => q.y - Patch.yMin, q => Patch.yMax - q.y })
                    {
                        var inside = new List<int>(); var outside = new List<int>();
                        for (int k = 0; k < rest.Count; k++)
                        {
                            int p = rest[k], q = rest[(k + 1) % rest.Count];
                            float dp = line(Flat(car[p], side)), dq = line(Flat(car[q], side));
                            if (dp >= 0f) inside.Add(p);
                            if (dp <= 0f) outside.Add(p);
                            if (dp > 0f && dq < 0f || dp < 0f && dq > 0f)
                            { float f = dp / (dp - dq); int cut = points.Mix(p, q, q, 1f - f, f, 0f); inside.Add(cut); outside.Add(cut); }
                        }
                        for (int k = 2; k < outside.Count; k++) { kept.Add(outside[0]); kept.Add(outside[k - 1]); kept.Add(outside[k]); }
                        rest = inside;
                        if (rest.Count < 3) break;
                    }
                }
                faces[s] = kept.ToArray();
            }
            if (sheet && (!best.ContainsKey(-1f) || !best.ContainsKey(1f)))
            { Object.Destroy(mesh); throw new InvalidOperationException("Cab mesh " + source.name + " has no front sheet at " + wall + "."); }
            foreach (var side in best)
            {
                // Four strips round the opening, carrying on the texture and light of the largest piece they replace.
                var (area, a, b, c, set) = side.Value;
                Vector2 A = Flat(car[a], side.Key), B = Flat(car[b], side.Key), C = Flat(car[c], side.Key);
                float turn = (B.x - A.x) * (C.y - A.y) - (B.y - A.y) * (C.x - A.x);
                int Corner(float x, float y)
                {
                    float wb = ((x - A.x) * (C.y - A.y) - (y - A.y) * (C.x - A.x)) / turn, wc = ((B.x - A.x) * (y - A.y) - (B.y - A.y) * (x - A.x)) / turn;
                    return points.Mix(a, b, c, 1f - wb - wc, wb, wc);
                }
                var more = faces[set].ToList();
                void Strip(float x0, float x1, float y0, float y1)
                {
                    int p = Corner(x0, y0), q = Corner(x1, y0), r = Corner(x1, y1), w = Corner(x0, y1);
                    more.AddRange(turn > 0f ? new[] { p, q, r, p, r, w } : new[] { p, r, q, p, w, r });
                }
                Strip(Patch.xMin, Opening.xMin, Opening.yMin, Patch.yMax);
                Strip(Opening.xMax, Patch.xMax, Opening.yMin, Patch.yMax);
                Strip(Opening.xMin, Opening.xMax, Opening.yMax, Patch.yMax);
                // The native texture has the old window painted in below the new sill, so that panel repeats the
                // clean sheet under it, turned over at their joint.
                Strip(Patch.xMin, Patch.xMax, Patch.yMin, Opening.yMin);
                foreach (int corner in more.Skip(more.Count - 6).Distinct().ToArray())
                {
                    float height = Flat(car[corner], side.Key).y;
                    if (height > Patch.yMin + .01f) points.Wear(corner, Corner(Flat(car[corner], side.Key).x, 2f * Patch.yMin - height));
                }
                faces[set] = more.ToArray();
            }
            points.Write();
            for (int s = 0; s < faces.Length; s++) mesh.SetTriangles(faces[s], s);
            mesh.RecalculateBounds();
            return mesh;
        }
        private static Vector2 Flat(Vector3 p, float side) => new Vector2(p.x * side, p.y);
        private static bool Oval(Vector2 p) => new Vector2((p.x - 1.075f) / .205f, (p.y - 2.72f) / .32f).magnitude < 1.06f;
        private static bool Within(Vector3 low, Vector3 high, float x0, float x1, float y0, float y1, float z0, float z1) =>
            low.x > x0 && high.x < x1 && low.y > y0 && high.y < y1 && low.z > z0 && high.z < z1;
        private static int[] Keep(int[] t, Func<int, int, int, bool> test)
        {
            var kept = new List<int>(t.Length);
            for (int i = 0; i < t.Length; i += 3) if (test(t[i], t[i + 1], t[i + 2])) { kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]); }
            return kept.ToArray();
        }

        // The S060's own window frames, lifted out of its cab mesh and finished in this locomotive's steel.
        internal static Mesh Frames(Mesh cab, Matrix4x4 toDonor)
        {
            var source = cab.vertices; var normals = cab.normals;
            var faces = Enumerable.Range(0, cab.subMeshCount).Select(s => cab.GetTriangles(s)).ToArray();
            var piece = Pieces(source, faces);
            var at = source.Select(p => toDonor.MultiplyPoint3x4(p)).ToArray();
            var frames = new HashSet<int>(faces.SelectMany(t => t).Distinct().GroupBy(i => piece[i]).Where(part =>
            {
                var low = Vector3.one * 9f; var high = Vector3.one * -9f;
                foreach (int i in part) { var q = at[i]; q.x = Mathf.Abs(q.x); low = Vector3.Min(low, q); high = Vector3.Max(high, q); }
                return Within(low, high, .74f, 1.212f, 2.805f, 3.404f, -1.365f, -1.285f) && high.y - low.y > .5f && high.x - low.x > .4f;
            }).Select(part => part.Key));
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            foreach (var t in faces)
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (!frames.Contains(piece[t[i]])) continue;
                    var p = new[] { at[t[i]], at[t[i + 1]], at[t[i + 2]] }.Select(Place).ToArray();
                    var face = Vector3.Cross(p[1] - p[0], p[2] - p[0]);
                    float x = Mathf.Abs(face.x), y = Mathf.Abs(face.y), z = Mathf.Abs(face.z);
                    for (int k = 0; k < 3; k++)
                    {
                        // Seen from the front the sheet runs across and up; the sides of the bars run along the depth.
                        float across = x > z ? p[k].z - Inner + .1f : Mathf.Abs(p[k].x) - Patch.xMin, up = y > z && y > x ? p[k].z - Inner + .1f : p[k].y - Sill + .02f;
                        tri.Add(v.Count); v.Add(p[k]); n.Add(toDonor.MultiplyVector(normals[t[i + k]]).normalized);
                        uv.Add(S282Atlas.Plate.min + new Vector2(across, up) * S282Atlas.PlatePerMetre);
                    }
                }
            if (tri.Count == 0) throw new InvalidOperationException("The S060 cab has no front window frames.");
            var mesh = new Mesh { name = "264T window frames" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
