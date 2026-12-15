#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 15 Dec 2026: the articulated pilot swings with the front engine, so the native
    // fittings that ran from the pilot deck up to the fixed boiler are divided where they meet.
    // The front steps split at a tread: the bottom tread and the stringer feet ride the engine;
    // the upper treads hang from the running board. The front grab rail becomes two pilot posts
    // with their crossbar (engine) and a smokebox handrail whose rear hook is mirrored at the
    // front (boiler). All stations are straight car metres, measured on the LMS LOD0 split
    // (evidence/articulated-curve-tests/curve.py models the same cuts against every curve pose).
    internal static class ArticulatedPilotFittings
    {
        // Lower stringers stop 10 mm under the hanging ones: the engine only moves in plan.
        internal const float StepLowerTop = 1.42f, StepUpperBottom = 1.43f, StepSplitY = 1.43f;
        // Posts finish just above the crossbar (y2.057..2.095), below the rail's bend (y2.44).
        internal const float PostTop = 2.13f;
        // The boiler handrails also end here, behind the smokebox front ring (z10.571).
        internal const float SmokeboxHookZ = 10.455f;
        // A second, smaller copy of the girder boiler bearing (ThreeCylinderBodyCut.SlabQuads and
        // the front-engine shoes): fixed plate under the smokebox support, shoes on the centre box
        // (seat at y1.026 after the pilot box edit). The plate clears the deck top (y1.039).
        internal const float NoseShoeX = .12f, NoseShoeZ = 10.60f, NoseShoeWidth = .14f, NoseShoeLength = .16f;
        internal const float NoseShoeBottom = 1.026f, NoseShoeTop = 1.041f;
        internal const float NosePlateX = .42f, NosePlateRear = 10.33f, NosePlateFront = 10.77f;
        internal const float NosePlateBottom = 1.045f, NosePlateTop = 1.065f;

        // Front grab rail stations: the upright's straight run, the top run and its bend.
        private const float UprightZ = 10.93f, UprightTop = 2.40f, PostRing = 2.0f;
        private const float RunBottom = 2.55f, RunFront = 10.78f, RunRing = 10.5f;
        private const float CrossbarBottom = 2.04f, CrossbarTop = 2.11f;

        internal static Mesh LowerSteps(Mesh source, Matrix4x4 toCar) => Steps(source, toCar, true);
        internal static Mesh UpperSteps(Mesh source, Matrix4x4 toCar) => Steps(source, toCar, false);

        private static Mesh Steps(Mesh source, Matrix4x4 toCar, bool lower)
        {
            var b = new Builder(source, toCar, lower ? "Rearranged lower steps" : "Rearranged upper steps");
            foreach (var island in b.Islands())
            {
                float y0 = island.Min(i => b.Car[i].y), y1 = island.Max(i => b.Car[i].y);
                if (y1 - y0 < .5f)
                {
                    if ((y0 + y1) * .5f < StepSplitY == lower) b.CopyIsland(island);
                    continue;
                }
                // A stringer: slice it at the cut height, sliding every vertex beyond the cut
                // along the stringer onto it (a stretched contact copy has middle rings too).
                var axis = StringerAxis(b.Car, island);
                if (axis.y <= 0f) continue;
                var end = island.Where(i => lower ? b.Car[i].y > StepLowerTop : b.Car[i].y < StepUpperBottom).ToList();
                var moved = new HashSet<int>(end);
                b.CopyIsland(island, i => moved.Contains(i) ? Slide(b.Car[i], axis, lower ? StepLowerTop : StepUpperBottom) : b.Car[i]);
                b.Cap(end.Select(i => Slide(b.Car[i], axis, lower ? StepLowerTop : StepUpperBottom)).ToList(), end[0], lower ? axis.normalized : -axis.normalized);
            }
            return b.Finish();
        }

        internal static Mesh PilotPosts(Mesh source, Matrix4x4 toCar)
        {
            var b = new Builder(source, toCar, "Rearranged pilot posts");
            foreach (var island in b.Islands())
            {
                if (!IsSideRail(b, island))
                {
                    // The crossbar between the posts. The small beam fittings (y1.07..1.29)
                    // would swing into the girder sole, so they stay hidden as before.
                    if (island.Min(i => b.Car[i].y) > CrossbarBottom && island.Max(i => b.Car[i].y) < CrossbarTop) b.CopyIsland(island);
                    continue;
                }
                var keep = new HashSet<int>(island.Where(i => b.Car[i].z > UprightZ && b.Car[i].y < UprightTop));
                var ring = keep.Where(i => b.Car[i].y > PostRing).ToList();
                Vector3 Place(int i) => ring.Contains(i) ? new Vector3(b.Car[i].x, PostTop, b.Car[i].z) : b.Car[i];
                b.CopyTriangles(island, keep, Place);
                if (ring.Count > 2) b.Cap(ring.Select(Place).ToList(), ring[0], Vector3.up);
            }
            return b.Finish();
        }

        internal static Mesh SmokeboxRail(Mesh source, Matrix4x4 toCar)
        {
            var b = new Builder(source, toCar, "Rearranged smokebox rail");
            foreach (var island in b.Islands())
            {
                if (!IsSideRail(b, island)) continue;
                var keep = new HashSet<int>(island.Where(i => b.Car[i].y > RunBottom && b.Car[i].z < RunFront));
                float mirror = (island.Min(i => b.Car[i].z) + SmokeboxHookZ) * .5f;
                Vector3 Place(int i) => b.Car[i].z > RunRing ? new Vector3(b.Car[i].x, b.Car[i].y, mirror) : b.Car[i];
                b.CopyTriangles(island, keep, Place);
                b.CopyTriangles(island, keep, Place, mirror);
            }
            return b.Finish();
        }

        // The two side rails: an upright from the deck that bends back along the smokebox.
        private static bool IsSideRail(Builder b, List<int> island) =>
            island.Max(i => b.Car[i].y) - island.Min(i => b.Car[i].y) > 1f;

        // Two shoe pads in car metres, for the pilot centre box.
        // advance: the smokebox's forward move (Fat Fellow BodyAdvance); the plate goes with it.
        internal static IEnumerable<(Vector3 Min, Vector3 Max)> NoseShoes(float advance = 0f) =>
            new[] { -NoseShoeX, NoseShoeX }.Select(x => (
                new Vector3(x - NoseShoeWidth * .5f, NoseShoeBottom, NoseShoeZ + advance - NoseShoeLength * .5f),
                new Vector3(x + NoseShoeWidth * .5f, NoseShoeTop, NoseShoeZ + advance + NoseShoeLength * .5f)));

        // Append boxes (car metres) to a readable copy, in the first used submesh, with the
        // finish of one existing vertex. The pilot box copy is already owned by the pilot edit.
        internal static void AppendBoxes(Mesh mesh, Matrix4x4 toCar, IEnumerable<(Vector3 Min, Vector3 Max)> boxes)
        {
            var b = new Builder(mesh, toCar, mesh.name);
            foreach (var island in b.Islands()) b.CopyIsland(island);
            foreach (var (min, max) in boxes) b.Box(min, max);
            var built = b.Finish();
            mesh.Clear();
            mesh.SetVertices(built.vertices.ToList());
            mesh.SetNormals(built.normals.ToList());
            if (built.tangents.Length > 0) mesh.SetTangents(built.tangents.ToList());
            if (built.colors.Length > 0) mesh.SetColors(built.colors.ToList());
            for (int c = 0; c < 4; c++)
            {
                var uv = new List<Vector2>(); built.GetUVs(c, uv);
                if (uv.Count > 0) mesh.SetUVs(c, uv);
            }
            mesh.subMeshCount = built.subMeshCount;
            for (int s = 0; s < built.subMeshCount; s++) mesh.SetTriangles(built.GetTriangles(s), s);
            mesh.RecalculateBounds();
            Object.Destroy(built);
        }

        // The stringer's direction, foot to top (car metres).
        internal static Vector3 StringerAxis(IList<Vector3> car, IEnumerable<int> island)
        {
            var points = island.Select(i => car[i]).ToList();
            float mid = (points.Min(p => p.y) + points.Max(p => p.y)) * .5f;
            return Mean(points.Where(p => p.y > mid)) - Mean(points.Where(p => p.y <= mid));
        }

        // Move a point along the stringer to the height y.
        internal static Vector3 Slide(Vector3 p, Vector3 axis, float y) => p + axis * ((y - p.y) / axis.y);

        private static Vector3 Mean(IEnumerable<Vector3> points)
        {
            var sum = Vector3.zero; int n = 0;
            foreach (var p in points) { sum += p; n++; }
            return n > 0 ? sum / n : sum;
        }

        // Copies triangles of a readable source with every vertex channel, placing vertices in
        // car metres. A mirror about a z plane flips the winding, normals and tangents.
        private sealed class Builder
        {
            internal readonly Vector3[] Car;
            private readonly Mesh source;
            private readonly Matrix4x4 toCar, toMesh;
            private readonly string name;
            private readonly Vector3[] normals;
            private readonly Vector4[] tangents;
            private readonly Color[] colors;
            private readonly List<Vector2>[] uvs = new List<Vector2>[4];
            private readonly int[][] triangles;
            private readonly List<Vector3> outPoints = new List<Vector3>(), outNormals = new List<Vector3>();
            private readonly List<Vector4> outTangents = new List<Vector4>();
            private readonly List<Color> outColors = new List<Color>();
            private readonly List<Vector2>[] outUvs = new List<Vector2>[4];
            private readonly List<int>[] outFaces;
            private readonly int slot;

            internal Builder(Mesh source, Matrix4x4 toCar, string name)
            {
                this.source = source; this.toCar = toCar; toMesh = toCar.inverse; this.name = name;
                var v = source.vertices;
                Car = v.Select(p => toCar.MultiplyPoint3x4(p)).ToArray();
                normals = source.normals; tangents = source.tangents; colors = source.colors;
                for (int c = 0; c < 4; c++) { uvs[c] = new List<Vector2>(); source.GetUVs(c, uvs[c]); outUvs[c] = new List<Vector2>(); }
                triangles = Enumerable.Range(0, source.subMeshCount).Select(s => source.GetTriangles(s)).ToArray();
                outFaces = triangles.Select(_ => new List<int>()).ToArray();
                slot = Array.FindIndex(triangles, t => t.Length > 0);
                if (slot < 0) slot = 0;
            }

            internal IEnumerable<List<int>> Islands() =>
                BodyLengthMesh.Islands(source).Select(island => island.Item1.ToList());

            internal void CopyIsland(List<int> island, Func<int, Vector3> place = null) =>
                CopyTriangles(island, new HashSet<int>(island), place ?? (i => Car[i]));

            internal void CopyTriangles(List<int> island, HashSet<int> keep, Func<int, Vector3> place, float? mirrorZ = null)
            {
                var members = new HashSet<int>(island);
                var map = new Dictionary<int, int>();
                int Vertex(int i)
                {
                    if (map.TryGetValue(i, out int j)) return j;
                    var p = place(i);
                    var n = normals.Length > 0 ? toCar.MultiplyVector(normals[i]) : Vector3.up;
                    var t = tangents.Length > 0 ? tangents[i] : new Vector4(1, 0, 0, 1);
                    var tc = toCar.MultiplyVector(new Vector3(t.x, t.y, t.z));
                    float w = t.w;
                    if (mirrorZ.HasValue) { p.z = 2f * mirrorZ.Value - p.z; n.z = -n.z; tc.z = -tc.z; w = -w; }
                    var tm = toMesh.MultiplyVector(tc);
                    return map[i] = Emit(toMesh.MultiplyPoint3x4(p), toMesh.MultiplyVector(n).normalized, new Vector4(tm.x, tm.y, tm.z, w), i);
                }
                for (int s = 0; s < triangles.Length; s++)
                    for (int k = 0; k + 2 < triangles[s].Length; k += 3)
                    {
                        int a = triangles[s][k], c = triangles[s][k + 1], d = triangles[s][k + 2];
                        if (!members.Contains(a) || !keep.Contains(a) || !keep.Contains(c) || !keep.Contains(d)) continue;
                        int va = Vertex(a), vc = Vertex(c), vd = Vertex(d);
                        if (mirrorZ.HasValue) outFaces[s].AddRange(new[] { va, vd, vc });
                        else outFaces[s].AddRange(new[] { va, vc, vd });
                    }
            }

            // Close a cut tube end: order the ring around its centre and fan it facing outward.
            internal void Cap(List<Vector3> ring, int finish, Vector3 outward)
            {
                var unique = new List<Vector3>();
                foreach (var p in ring) if (!unique.Any(q => (q - p).sqrMagnitude < 1e-8f)) unique.Add(p);
                if (unique.Count < 3) return;
                var centre = Mean(unique);
                var u = Vector3.Cross(outward, Mathf.Abs(outward.y) < .9f ? Vector3.up : Vector3.right).normalized;
                var v = Vector3.Cross(outward, u);
                unique = unique.OrderBy(p => Mathf.Atan2(Vector3.Dot(p - centre, v), Vector3.Dot(p - centre, u))).ToList();
                var n = toMesh.MultiplyVector(outward).normalized;
                var t = toMesh.MultiplyVector(u).normalized;
                int c = Emit(toMesh.MultiplyPoint3x4(centre), n, new Vector4(t.x, t.y, t.z, 1f), finish);
                var ids = unique.Select(p => Emit(toMesh.MultiplyPoint3x4(p), n, new Vector4(t.x, t.y, t.z, 1f), finish)).ToList();
                var faces = finish >= 0 ? FacesOf(finish) : outFaces[slot];
                for (int k = 0; k < ids.Count; k++)
                {
                    int a = ids[k], b = ids[(k + 1) % ids.Count];
                    // Counter-clockwise about the outward axis seen from outside.
                    faces.AddRange(new[] { c, b, a });
                }
                FixWinding(faces, faces.Count - ids.Count * 3, outward);
            }

            internal void Box(Vector3 min, Vector3 max)
            {
                int finish = Array.FindIndex(Car, _ => true);
                Vector3 P(int k) => new Vector3((k & 1) == 0 ? min.x : max.x, (k & 2) == 0 ? min.y : max.y, (k & 4) == 0 ? min.z : max.z);
                foreach (var (a, b, c, d, n) in new[]
                {
                    (0,2,3,1,Vector3.back),(4,5,7,6,Vector3.forward),(0,1,5,4,Vector3.down),
                    (2,6,7,3,Vector3.up),(0,4,6,2,Vector3.left),(1,3,7,5,Vector3.right)
                })
                {
                    var nm = toMesh.MultiplyVector(n).normalized;
                    var tangent = toMesh.MultiplyVector(P(b) - P(a)).normalized;
                    var ids = new[] { a, b, c, d }.Select(k => Emit(toMesh.MultiplyPoint3x4(P(k)), nm, new Vector4(tangent.x, tangent.y, tangent.z, 1f), finish)).ToArray();
                    var faces = outFaces[slot];
                    faces.AddRange(new[] { ids[0], ids[1], ids[2], ids[0], ids[2], ids[3] });
                    FixWinding(faces, faces.Count - 6, n);
                }
            }

            private List<int> FacesOf(int vertex)
            {
                for (int s = 0; s < triangles.Length; s++) if (triangles[s].Contains(vertex)) return outFaces[s];
                return outFaces[slot];
            }

            // Make the last triangles face along a car-frame normal.
            private void FixWinding(List<int> faces, int from, Vector3 carNormal)
            {
                for (int k = from; k + 2 < faces.Count; k += 3)
                {
                    var a = toCar.MultiplyPoint3x4(outPoints[faces[k]]);
                    var b = toCar.MultiplyPoint3x4(outPoints[faces[k + 1]]);
                    var c = toCar.MultiplyPoint3x4(outPoints[faces[k + 2]]);
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), carNormal) < 0f) { int x = faces[k + 1]; faces[k + 1] = faces[k + 2]; faces[k + 2] = x; }
                }
            }

            private int Emit(Vector3 point, Vector3 normal, Vector4 tangent, int finish)
            {
                outPoints.Add(point); outNormals.Add(normal); outTangents.Add(tangent);
                if (colors.Length > 0) outColors.Add(finish >= 0 ? colors[finish] : Color.white);
                for (int c = 0; c < 4; c++) if (uvs[c].Count > 0) outUvs[c].Add(finish >= 0 ? uvs[c][finish] : Vector2.zero);
                return outPoints.Count - 1;
            }

            internal Mesh Finish()
            {
                var mesh = new Mesh { name = name, indexFormat = source.indexFormat };
                mesh.SetVertices(outPoints);
                mesh.SetNormals(outNormals);
                if (tangents.Length > 0) mesh.SetTangents(outTangents);
                if (colors.Length > 0) mesh.SetColors(outColors);
                for (int c = 0; c < 4; c++) if (outUvs[c].Count > 0) mesh.SetUVs(c, outUvs[c]);
                mesh.subMeshCount = outFaces.Length;
                for (int s = 0; s < outFaces.Length; s++) mesh.SetTriangles(outFaces[s], s);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
#endif
