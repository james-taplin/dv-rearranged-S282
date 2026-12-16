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
        // James, 15 Dec 2026: the whole step (every tread) hangs from the running board, and the
        // stringers end just under the lowest tread's brackets (plate y1.307..1.322, brackets from
        // y1.269), leaving the swinging pilot below clear. Islands under StepSplitY are dropped.
        internal const float StepUpperBottom = 1.265f, StepSplitY = 1.10f;
        // Posts finish just above the crossbar (y2.057..2.095), below the rail's bend (y2.44).
        internal const float PostTop = 2.13f;
        // The boiler handrails also end here, behind the smokebox front ring (z10.571).
        internal const float SmokeboxHookZ = 10.455f;
        // A smaller copy of the girder boiler bearing (ThreeCylinderBodyCut.SlabQuads and the
        // front-engine shoes): the front support's sole bar (BodyLengthMesh.BuildTrucklessGirder)
        // is fixed; James, 15 Dec 2026: a riser on each bar-frame rail top (y.915, |x| .403..609)
        // under the legs carries a wear plate up to 2 mm below it. The risers stay outboard of the
        // gear chest's low bracket on the centre box (|x| <= .24 from z10.543) and the chest
        // (|x| <= .361 from z10.694), and below the pumps (y1.10) when the engine swings in.
        // James, 15 Dec 2026: beefier. The riser fills the rail top (|x| .41..605, rail .403..609),
        // splays to a wide foot and carries a 38 mm wear plate (|x| .395..625, z10.41..10.59) with
        // chamfered top edges; the plate top stays 2 mm under the sole bar.
        internal const float RiserInner = .41f, RiserOuter = .605f, RiserFootRear = 10.33f, RiserFootFront = 10.66f;
        internal const float RiserHeadRear = 10.42f, RiserHeadFront = 10.58f, RiserTop = 1.055f;
        internal const float RiserPlateInner = .395f, RiserPlateOuter = .625f, RiserPlateTop = 1.093f, PlateChamfer = .008f;
        // James, 15 Dec 2026, no leading truck (BodyLengthMesh.BuildTrucklessGirder single): one centre
        // support whose foot rides a wide wear plate on the pilot (the gear chest is hidden on these
        // layouts). The plate is wide enough for the front engine's swing (~.34 m at the nose) and
        // starts behind the pump. James, 16 Dec 2026: one thick bearing block from that top down to
        // the pilot's low deck (y1.006), slightly longer at each end, instead of a thin plate on a riser.
        internal const float CradleRear = 10.44f, CradleFront = 10.56f, MainLegX = .10f, MainLegRear = 10.50f, MainLegFront = 10.59f;
        internal const float FootX = .16f, FootRear = 10.49f, FootFront = 10.61f, FootBottom = 1.12f;
        internal const float CentrePlateX = .60f, CentrePlateRear = 10.49f, CentrePlateFront = 10.70f;
        internal const float CentrePlateBottom = 1.006f, CentrePlateTop = 1.118f;
        internal const float SoleRear = 10.45f, SoleFront = 10.54f, SoleBottom = 1.095f, SoleTop = 1.13f, SoleX = .67f;

        // Front grab rail stations: the upright's straight run, the top run and its bend.
        private const float UprightZ = 10.93f, UprightTop = 2.40f, PostRing = 2.0f;
        private const float RunBottom = 2.55f, RunFront = 10.78f, RunRing = 10.5f;
        private const float CrossbarBottom = 2.04f, CrossbarTop = 2.11f;

        internal static Mesh UpperSteps(Mesh source, Matrix4x4 toCar)
        {
            var b = new Builder(source, toCar, "Rearranged hanging steps");
            foreach (var island in b.Islands())
            {
                float y0 = island.Min(i => b.Car[i].y), y1 = island.Max(i => b.Car[i].y);
                if (y1 - y0 < .5f)
                {
                    if ((y0 + y1) * .5f >= StepSplitY) b.CopyIsland(island);
                    continue;
                }
                // A stringer: slice its foot at the cut height, sliding every vertex below the cut
                // along the stringer onto it (a stretched contact copy has middle rings too).
                var axis = StringerAxis(b.Car, island);
                if (axis.y <= 0f) continue;
                var end = island.Where(i => b.Car[i].y < StepUpperBottom).ToList();
                if (end.Count == 0) { b.CopyIsland(island); continue; }
                var moved = new HashSet<int>(end);
                b.CopyIsland(island, i => moved.Contains(i) ? Slide(b.Car[i], axis, StepUpperBottom) : b.Car[i]);
                b.Cap(end.Select(i => Slide(b.Car[i], axis, StepUpperBottom)).ToList(), end[0], -axis.normalized);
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

        // The sole risers and their wear plates, in car metres (advance: the Fat Fellow's nose).
        // single: no leading truck, one centre riser and wide plate under the single support.
        internal static void AppendSoleRisers(Mesh mesh, Matrix4x4 toCar, float advance, bool single = false)
        {
            var b = new Builder(mesh, toCar, mesh.name);
            foreach (var island in b.Islands()) b.CopyIsland(island);
            if (single)
            {
                float x = CentrePlateX, c = PlateChamfer, y = CentrePlateTop - c;
                float r0 = CentrePlateRear + advance, r1 = CentrePlateFront + advance;
                b.Box(new Vector3(-x, CentrePlateBottom, r0), new Vector3(x, y, r1));
                b.Block(new[]
                {
                    new Vector3(-x, y, r0), new Vector3(x, y, r0),
                    new Vector3(-x + c, CentrePlateTop, r0 + c), new Vector3(x - c, CentrePlateTop, r0 + c),
                    new Vector3(-x, y, r1), new Vector3(x, y, r1),
                    new Vector3(-x + c, CentrePlateTop, r1 - c), new Vector3(x - c, CentrePlateTop, r1 - c),
                });
            }
            else foreach (float side in new[] { -1f, 1f })
            {
                float lo = Mathf.Min(side * RiserInner, side * RiserOuter), hi = Mathf.Max(side * RiserInner, side * RiserOuter);
                float pl = Mathf.Min(side * RiserPlateInner, side * RiserPlateOuter), ph = Mathf.Max(side * RiserPlateInner, side * RiserPlateOuter);
                // Corner order as Box: bit 0 x, bit 1 y, bit 2 z. A trapezoid seen from the side.
                b.Block(new[]
                {
                    new Vector3(lo, FrameRailTop, RiserFootRear + advance), new Vector3(hi, FrameRailTop, RiserFootRear + advance),
                    new Vector3(lo, RiserTop, RiserHeadRear + advance), new Vector3(hi, RiserTop, RiserHeadRear + advance),
                    new Vector3(lo, FrameRailTop, RiserFootFront + advance), new Vector3(hi, FrameRailTop, RiserFootFront + advance),
                    new Vector3(lo, RiserTop, RiserHeadFront + advance), new Vector3(hi, RiserTop, RiserHeadFront + advance),
                });
                // Wear plate: a block whose top face is inset by the chamfer (corner order as Box).
                float r0 = RiserHeadRear - .01f + advance, r1 = RiserHeadFront + .01f + advance, c = PlateChamfer;
                b.Block(new[]
                {
                    new Vector3(pl, RiserTop, r0), new Vector3(ph, RiserTop, r0),
                    new Vector3(pl + c, RiserPlateTop, r0 + c), new Vector3(ph - c, RiserPlateTop, r0 + c),
                    new Vector3(pl, RiserTop, r1), new Vector3(ph, RiserTop, r1),
                    new Vector3(pl + c, RiserPlateTop, r1 - c), new Vector3(ph - c, RiserPlateTop, r1 - c),
                });
            }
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

        // James, 15 Dec 2026: a clamp for one spring hanger (WheelRearranger.AddSpringFrame), built in
        // the spring unit's own space so it moves with that unit and nothing else. It is found from the
        // inboard nut (y hangerBottom..hangerTop, z hangerRear..hangerFront) and stands on the outer end
        // of the same bolt: an upright against the hanger's outer leg (|x| .624..667) with the nut
        // (.667..699) through the middle of its top, a cap and strap reaching inward over the leg,
        // and a foot reaching inward onto the frame rail top (rail |x| .403..609, y.915). Below the
        // hanger the upright steps in to stay inside the drivers' back faces (|x| .686). The foot
        // starts outboard of the mid bearing's pedestals (|x| <= .50).
        // James, 16 Dec 2026: and a second clamp facing the other way on the inboard end of the bolt:
        // upright on the inner nut (|x| .242..276), cap and strap outward over the inner leg
        // (.276..319), straight down (no wheel here) to a foot running out to meet the outboard one.
        internal const float HangerClampReach = .63f, HangerUprightInner = .667f, HangerUprightOuter = .697f,
            HangerLegInner = .635f, HangerLegOuter = .675f, HangerJoggle = 1.22f, HangerPlate = .03f, HangerLap = .024f,
            HangerFootInner = .505f, HangerFootBottom = .905f, HangerFootTop = .95f,
            HangerInboardInner = .246f, HangerInboardOuter = .276f, HangerInboardReach = .313f;
        internal static void HangerClamp(Builder b, float side, float hangerRear, float hangerFront, float hangerBottom, float hangerTop)
        {
            float r = hangerRear - HangerLap, f = hangerFront + HangerLap;
            void Solid(float x0, float x1, float y0, float y1) => b.Box(
                new Vector3(Mathf.Min(side * x0, side * x1), y0, r), new Vector3(Mathf.Max(side * x0, side * x1), y1, f));
            float top = hangerTop + HangerPlate;
            Solid(HangerUprightInner, HangerUprightOuter, HangerJoggle, top);
            Solid(HangerClampReach, HangerUprightInner, hangerTop, top);
            Solid(HangerClampReach, HangerUprightInner, hangerBottom - HangerPlate, hangerBottom);
            Solid(HangerLegInner, HangerLegOuter, HangerFootTop, HangerJoggle + HangerPlate);
            Solid(HangerFootInner, HangerLegOuter, HangerFootBottom, HangerFootTop);
            Solid(HangerInboardInner, HangerInboardOuter, HangerFootTop, top);
            Solid(HangerInboardOuter, HangerInboardReach, hangerTop, top);
            Solid(HangerInboardOuter, HangerInboardReach, hangerBottom - HangerPlate, hangerBottom);
            Solid(HangerInboardInner, HangerFootInner, HangerFootBottom, HangerFootTop);
        }

        internal static Builder SpringClampBuilder(Mesh finishSource, Matrix4x4 toCar) => new Builder(finishSource, toCar, "Rearranged spring hanger clamps");

        // James, 15 Dec 2026: the four-wheel leading truck (Little Boy, Fat Fellow) showed its bowl
        // between the bar-frame rails (|x| .403..609, y .649..915). Carry it on a pivot barrel from
        // the bowl up to a flat plate flush with the rail tops, with webs out to both rails. The
        // plate stops at the pilot centre box (its underside y boxBottom from boxRear forward);
        // under the box the barrel rises to the box instead. Car metres, straight pose, built with
        // the finish of finishSource (the frame box) for its renderer.
        internal const float FrameRailInner = .403f, FrameRailBottom = .649f, FrameRailTop = .915f;
        internal static Mesh TruckPivot(Mesh finishSource, Matrix4x4 toCar, Vector3 bowl, float boxRear, float boxBottom)
        {
            var b = new Builder(finishSource, toCar, "Rearranged truck pivot");
            const float plate = .04f, half = .42f, radius = .15f, web = .025f, clear = .04f;
            float plateBottom = FrameRailTop - plate;
            bool underBox = bowl.z >= boxRear;
            float top = underBox ? boxBottom : plateBottom;
            b.Barrel(new Vector3(0f, bowl.y + .01f, bowl.z), radius, top, 12);
            float rear = bowl.z - half, front = Mathf.Min(bowl.z + half, boxRear - .01f);
            if (front > rear + .1f)
                b.Box(new Vector3(-FrameRailInner - .04f, plateBottom, rear), new Vector3(FrameRailInner + .04f, FrameRailTop, front));
            // Webs from the barrel to each rail: straight across and diagonally fore and aft.
            foreach (float side in new[] { -1f, 1f })
                foreach (float dz in new[] { -.30f, 0f, .30f })
                {
                    var end = new Vector3(side * FrameRailInner, 0f, bowl.z + dz);
                    if (end.z > boxRear - .03f && !underBox) continue;
                    var along = new Vector3(end.x, 0f, end.z - bowl.z).normalized;
                    var across = Vector3.Cross(Vector3.up, along) * (web * .5f);
                    var start = new Vector3(along.x * radius * .9f, 0f, bowl.z + along.z * radius * .9f);
                    float startBottom = bowl.y + clear, startTop = top, endBottom = FrameRailBottom + .01f, endTop = underBox ? FrameRailTop : plateBottom;
                    // Corner order as Box: bit 0 across, bit 1 up, bit 2 along (start -> end).
                    b.Block(new[]
                    {
                        new Vector3(start.x, startBottom, start.z) - across, new Vector3(start.x, startBottom, start.z) + across,
                        new Vector3(start.x, startTop, start.z) - across, new Vector3(start.x, startTop, start.z) + across,
                        new Vector3(end.x, endBottom, end.z) - across, new Vector3(end.x, endBottom, end.z) + across,
                        new Vector3(end.x, endTop, end.z) - across, new Vector3(end.x, endTop, end.z) + across,
                    });
                }
            return b.Finish();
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
        internal sealed class Builder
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
                var atlas = S282Atlas.Steel(new[] { centre }.Concat(unique).ToList(), outward);
                int c = Emit(toMesh.MultiplyPoint3x4(centre), n, new Vector4(t.x, t.y, t.z, 1f), finish, atlas[0]);
                var ids = unique.Select((p, k) => Emit(toMesh.MultiplyPoint3x4(p), n, new Vector4(t.x, t.y, t.z, 1f), finish, atlas[k + 1])).ToList();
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
                    var atlas = S282Atlas.Steel(new[] { P(a), P(b), P(c), P(d) }, n);
                    var ids = new[] { a, b, c, d }.Select((k, j) => Emit(toMesh.MultiplyPoint3x4(P(k)), nm, new Vector4(tangent.x, tangent.y, tangent.z, 1f), finish, atlas[j])).ToArray();
                    var faces = outFaces[slot];
                    faces.AddRange(new[] { ids[0], ids[1], ids[2], ids[0], ids[2], ids[3] });
                    FixWinding(faces, faces.Count - 6, n);
                }
            }

            // A solid with eight car-metre corners, indexed as Box (bit 0 x, bit 1 y, bit 2 z).
            internal void Block(Vector3[] p)
            {
                var centre = Mean(p);
                foreach (var (a, b, c, d) in new[] { (0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5) })
                {
                    var faceCentre = (p[a] + p[b] + p[c] + p[d]) * .25f;
                    var n = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
                    if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(p[c] - p[a], p[d] - p[a]);
                    n = n.normalized;
                    if (Vector3.Dot(n, faceCentre - centre) < 0f) n = -n;
                    var nm = toMesh.MultiplyVector(n).normalized;
                    var tangent = toMesh.MultiplyVector(p[b] - p[a]).normalized;
                    var atlas = S282Atlas.Steel(new[] { p[a], p[b], p[c], p[d] }, n);
                    var ids = new[] { a, b, c, d }.Select((k, j) => Emit(toMesh.MultiplyPoint3x4(p[k]), nm, new Vector4(tangent.x, tangent.y, tangent.z, 1f), 0, atlas[j])).ToArray();
                    var faces = outFaces[slot];
                    faces.AddRange(new[] { ids[0], ids[1], ids[2], ids[0], ids[2], ids[3] });
                    FixWinding(faces, faces.Count - 6, n);
                }
            }

            // An upright prism of the given sides about (x, z), from y0 to y1, capped both ends.
            internal void Barrel(Vector3 foot, float radius, float top, int sides)
            {
                var low = new List<Vector3>(); var high = new List<Vector3>();
                for (int k = 0; k < sides; k++)
                {
                    float a = (k + .5f) * 2f * Mathf.PI / sides;
                    var r = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                    low.Add(foot + r); high.Add(new Vector3(foot.x, top, foot.z) + r);
                }
                for (int k = 0; k < sides; k++)
                {
                    int j = (k + 1) % sides;
                    var outward = ((low[k] + low[j]) * .5f - foot); outward.y = 0f; outward.Normalize();
                    var nm = toMesh.MultiplyVector(outward).normalized;
                    var tangent = toMesh.MultiplyVector(low[j] - low[k]).normalized;
                    var quad = new[] { low[k], low[j], high[j], high[k] };
                    var atlas = S282Atlas.Steel(quad, outward);
                    var ids = quad.Select((q, i) => Emit(toMesh.MultiplyPoint3x4(q), nm, new Vector4(tangent.x, tangent.y, tangent.z, 1f), 0, atlas[i])).ToArray();
                    var faces = outFaces[slot];
                    faces.AddRange(new[] { ids[0], ids[1], ids[2], ids[0], ids[2], ids[3] });
                    FixWinding(faces, faces.Count - 6, outward);
                }
                Cap(low, 0, Vector3.down);
                Cap(high, 0, Vector3.up);
            }

            private List<int> FacesOf(int vertex)
            {
                for (int s = 0; s < triangles.Length; s++) if (triangles[s].Contains(vertex)) return outFaces[s];
                return outFaces[slot];
            }

            // Make the last triangles face along a car-frame normal. James, 15 Dec 2026: a mesh under a
            // mirrored transform (negative determinant) is culled the other way round, so its stored
            // winding must be reversed or the new solids show their inside and look see-through.
            private void FixWinding(List<int> faces, int from, Vector3 carNormal)
            {
                if (toCar.determinant < 0f) carNormal = -carNormal;
                for (int k = from; k + 2 < faces.Count; k += 3)
                {
                    var a = toCar.MultiplyPoint3x4(outPoints[faces[k]]);
                    var b = toCar.MultiplyPoint3x4(outPoints[faces[k + 1]]);
                    var c = toCar.MultiplyPoint3x4(outPoints[faces[k + 2]]);
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), carNormal) < 0f) { int x = faces[k + 1]; faces[k + 1] = faces[k + 2]; faces[k + 2] = x; }
                }
            }

            // atlas: a new face's place in the body atlas (S282Atlas) for channel 0; copied native
            // vertices keep their own.
            private int Emit(Vector3 point, Vector3 normal, Vector4 tangent, int finish, Vector2? atlas = null)
            {
                outPoints.Add(point); outNormals.Add(normal); outTangents.Add(tangent);
                if (colors.Length > 0) outColors.Add(finish >= 0 ? colors[finish] : Color.white);
                for (int c = 0; c < 4; c++)
                    if (uvs[c].Count > 0) outUvs[c].Add(c == 0 && atlas.HasValue ? atlas.Value : finish >= 0 ? uvs[c][finish] : Vector2.zero);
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
