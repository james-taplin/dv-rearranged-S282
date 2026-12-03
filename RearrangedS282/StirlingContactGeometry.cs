#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Refines the existing three native contact meshes before BodyLengthPhysical
    // takes ownership. Whole welded islands are retained or removed; no triangle
    // centroid deletion or uncapped cut is introduced. Moving wheel contacts are
    // closed rotational envelopes, deliberately filling the spoke openings.
    internal static class StirlingContactGeometry
    {
        internal static bool Applies(BodyLengthLayout layout) => WheelArrangement.IsSingleDriver(layout.Arrangement) && Mathf.Abs(layout.Delta + 2f) < .001f;

        // The 4-2-2 gets one front wheel envelope per bogie axle (StirlingLayout.FrontCarryingZs).
        internal static Mesh Refine(Mesh source, Matrix4x4 toCar) => Refine(source, toCar, (int)WheelArrangementType.s222);
        internal static Mesh Refine(Mesh source, Matrix4x4 toCar, int arrangement)
        {
            var points = source.vertices.Select(toCar.MultiplyPoint3x4).ToArray();
            var kept = new bool[points.Length];
            int removed = 0, retained = 0;
            foreach (var island in Islands(points, source.triangles))
            {
                var bounds = island.Item2;
                bool tank = Reservoir(bounds), pipe = ReservoirPipe(bounds), ashpan = Ashpan(bounds);
                if (!tank && !pipe && !ashpan && (ObsoleteContact(bounds) || FrontGrabRail(bounds))) { removed++; continue; }
                retained++;
                foreach (int i in island.Item1)
                {
                    kept[i] = true;
                    if (tank) points[i] = StirlingPresentation.FitReservoirTankPoint(points[i]);
                    else if (pipe) points[i] = StirlingPresentation.FitReservoirPipePoint(points[i]);
                    else
                    {
                        // Same body/fitting map as the visible donor, preserving Z.
                        if (points[i].y > 1.55f && Mathf.Abs(points[i].x) < 1.06f && points[i].z > 3f)
                            points[i] = StirlingPresentation.NarrowPoint(points[i]);
                        if (ashpan) points[i] = LiftAshpan(points[i]);
                    }
                }
            }
            if (removed == 0 || retained == 0) throw new InvalidOperationException("Stirling contact donor islands differ from the measured native S282.");
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            var indices = new Dictionary<int, int>();
            int Index(int i)
            {
                if (!indices.TryGetValue(i, out int value)) { value = vertices.Count; indices.Add(i, value); vertices.Add(points[i]); }
                return value;
            }
            var input = source.triangles;
            for (int i = 0; i < input.Length; i += 3)
                if (kept[input[i]]) { triangles.Add(Index(input[i])); triangles.Add(Index(input[i + 1])); triangles.Add(Index(input[i + 2])); }

            var prefab = StirlingBodywork.ContactPrefab;
            int kit = 0;
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!ContactPart(filter.name)) continue;
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) throw new InvalidOperationException("Stirling fixed contact source must remain CPU readable: " + filter.name);
                var matrix = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                int offset = vertices.Count;
                vertices.AddRange(mesh.vertices.Select(matrix.MultiplyPoint3x4));
                triangles.AddRange(mesh.triangles.Select(i => i + offset)); kit++;
            }
            if (kit < 10) throw new InvalidOperationException("Stirling guard, board and frame contact source is incomplete.");
            foreach (float sign in new[] { -1f, 1f })
            {
                // Authored giant tyre/hub/ flange profile, revolved through every
                // wheel angle. This avoids walking through an animated spoke.
                Revolve(vertices, triangles, new Vector3(0f, StirlingLayout.DriverY, StirlingLayout.DriverZ),
                    new[] { new Vector2(sign * .685f, .30f), new Vector2(sign * .700f, StirlingLayout.DriverRadius + .028f),
                        new Vector2(sign * .737f, StirlingLayout.DriverRadius + .028f), new Vector2(sign * .737f, StirlingLayout.DriverRadius),
                        new Vector2(sign * .880f, StirlingLayout.DriverRadius), new Vector2(sign * .915f, .30f) }, true);
                foreach (var (z, y, k) in new[] { (StirlingLayout.RearCarryingZ, StirlingLayout.RearCarryingY, StirlingLayout.RearCarryingRadius / .355f) }
                    .Concat(StirlingLayout.FrontCarryingZs(arrangement == (int)WheelArrangementType.s422).Select(front => (front, StirlingLayout.FrontCarryingY, StirlingLayout.FrontCarryingRadius / .355f))))
                    Revolve(vertices, triangles, new Vector3(0f, y, z),
                        // Native front-wheel mesh3276 revolved profile (flange .38681 at
                        // tread .355), scaled radially to each spoked wheel's tread.
                        new[] { new Vector2(sign * .6886f, .3835f * k), new Vector2(sign * .6942f, .38681f * k),
                            new Vector2(sign * .7005f, .38285f * k), new Vector2(sign * .7085f, .3600f * k),
                            new Vector2(sign * .7998f, .35155f * k), new Vector2(sign * .8065f, .34655f * k) }, true);
                Revolve(vertices, triangles, new Vector3(sign * StirlingLayout.CrossheadPlaneX, StirlingLayout.DriverY, StirlingLayout.CylinderZ),
                    new[] { new Vector2(-StirlingLayout.CylinderLength * .5f - .016f, StirlingLayout.CylinderRadius),
                        new Vector2(StirlingLayout.CylinderLength * .5f + .016f, StirlingLayout.CylinderRadius) }, false);
            }
            var fromCar = toCar.inverse;
            var result = new Mesh { name = "Stirling contacts " + source.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            result.SetVertices(vertices.Select(fromCar.MultiplyPoint3x4).ToList()); result.SetTriangles(triangles, 0);
            result.RecalculateNormals(); result.RecalculateBounds(); return result;
        }

        internal static bool ContactPart(string name) => name.StartsWith("solid_guard_", StringComparison.Ordinal) ||
            name.StartsWith("guard_cap_", StringComparison.Ordinal) || name.StartsWith("runningboard_", StringComparison.Ordinal) ||
            name.StartsWith("sideframe_", StringComparison.Ordinal);

        // Called on the already narrowed, instance-owned visible split body. This
        // shares the measured island operation with contacts, without taking mesh
        // lifetime ownership away from the existing presentation lease.
        internal static void StripObsoleteBody(Mesh mesh, Matrix4x4 toCar)
        {
            var points = mesh.vertices.Select(toCar.MultiplyPoint3x4).ToArray(); var remove = new bool[points.Length];
            foreach (var island in Islands(points, mesh.triangles))
            {
                if (Ashpan(island.Item2)) foreach (int i in island.Item1) points[i] = LiftAshpan(points[i]);
                else if (ObsoleteLowerBody(island.Item2)) foreach (int i in island.Item1) remove[i] = true;
            }
            var fromCar = toCar.inverse; mesh.vertices = points.Select(fromCar.MultiplyPoint3x4).ToArray();
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var input = mesh.GetTriangles(sub); var output = new List<int>();
                for (int i = 0; i < input.Length; i += 3)
                    if (!remove[input[i]]) { output.Add(input[i]); output.Add(input[i + 1]); output.Add(input[i + 2]); }
                mesh.SetTriangles(output, sub);
            }
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        }

        private static bool Ashpan(Bounds b) => b.min.x < -.50f && b.max.x > .50f &&
            Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) < .56f && b.min.y < .20f && b.max.y > 2f &&
            b.min.z > 2.1f && b.max.z < 4.9f;
        private static Vector3 LiftAshpan(Vector3 p) => new Vector3(p.x,
            Mathf.LerpUnclamped(1.05f, 2.199f, (p.y - .152f) / (2.199f - .152f)), p.z);
        // The native gear-light housing (stock Mikado LMS body: |X| 1.167..1.218, Y 1.140..1.265, Z .380..518,
        // plus its rim and mounting details). Shortening the Super Single carries it to Z 2.38..2.52, where the
        // lower-body cleanup below would delete it while the bulb is still drawn there.
        private static bool GearLightHousing(Bounds b) => b.min.x * b.max.x > 0f &&
            Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) > 1.15f && Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) < 1.25f &&
            b.min.y > 1.12f && b.max.y < 1.28f && b.size.x < .07f && b.size.y < .17f && b.size.z < .16f;
        private static bool ObsoleteLowerBody(Bounds b) => !GearLightHousing(b) && b.max.y < 2.15f && b.min.z >= 2.2f && b.max.z < 10.4f ||
            // Measured disconnected former trailing-truck brackets behind the
            // shortened firebox; preserve all other rear cab/step islands.
            b.min.x * b.max.x > 0f && Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) > .26f &&
            Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) < .51f && b.min.y > 1.16f && b.max.y < 1.30f &&
            b.min.z > -.06f && b.max.z < .58f && b.size.z > .50f;
        private static bool Reservoir(Bounds b) => b.min.x * b.max.x > 0f &&
            Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) > .50f && Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) < 1.05f &&
            b.min.y > 1.60f && b.max.y < 2.21f && b.min.z > 6.90f && b.max.z < 9f;
        private static bool ReservoirPipe(Bounds b) => b.min.x * b.max.x > 0f && Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) > .50f &&
            b.min.y > 1.85f && b.max.y < 2.40f && b.min.z > 8.45f && b.max.z < 10f && b.size.z > .5f;
        // James, 2 Dec 2026: the front vertical grab rails and their cross bar are hidden on the
        // singles; the same measured islands the three-cylinder front removes (ThreeCylinderFrontSteps).
        private static bool FrontGrabRail(Bounds b)
        {
            bool side = b.min.x * b.max.x > 0f;
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)), inner = side ? Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) : 0f;
            return ThreeCylinderFrontSteps.Classify(b.min, b.max, inner, outer) == ThreeCylinderFrontSteps.Island.Rail;
        }

        private static bool ObsoleteContact(Bounds b)
        {
            float outer = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)), inner = Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            bool side = b.min.x * b.max.x > 0f;
            // Native boards, long sideframes and rear subframes are separate closed
            // islands in all three measured contact donors.
            // Item donor boards are segmented longitudinally; player/camera
            // boards are long islands. Both use the same measured vertical band.
            if (side && inner > .70f && outer < 1.20f && b.min.y > 2.15f && b.max.y < 2.25f &&
                b.min.z > 2.80f && b.max.z < 10.51f && b.size.z > .20f) return true;
            // Separate native board outriggers survive length resizing as their
            // own islands. The actual failed rear-board ray hit this support.
            if (side && inner > .58f && outer < 1.12f && b.min.y > 1.95f && b.max.y < 2.21f &&
                b.min.z > 2.85f && b.max.z < 8.95f && b.size.z < .15f) return true;
            if (side && inner > .40f && outer < .65f && b.min.y < .70f && b.max.y < 1.40f && b.size.z > 2.6f) return true;
            // Old side wheels (including the old rear axle behind the cab) and
            // their transverse axles must not survive inside the new wheelbase.
            if (side && inner > .68f && outer < .82f && b.min.y < .01f && b.max.y < 1.50f) return true;
            if (!side && b.min.x < -.70f && b.max.x > .70f && outer < .73f && b.max.y < .85f && b.size.z < .25f) return true;
            if (side && inner > .35f && outer < .65f && b.min.y > .85f && b.max.y < 1.30f && b.min.z < .05f && b.max.z < 1.60f) return true;
            // Cylinder plumbing/support islands rise above the old chassis band.
            if (side && inner > .60f && outer < 1.50f && b.min.y > 1.50f && b.min.y < 2f && b.max.y < 2.50f && b.min.z > 8.65f && b.max.z < 9.80f) return true;
            return ObsoleteLowerBody(b);
        }

        // The same weld tolerance as BodyLengthMesh, used only for connectivity;
        // source vertex positions, seams and face winding are otherwise retained.
        private static IEnumerable<Tuple<HashSet<int>, Bounds>> Islands(Vector3[] points, int[] triangles)
        {
            var parent = Enumerable.Range(0, points.Length).ToArray();
            int Root(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
            void Join(int a, int b) { parent[Root(a)] = Root(b); }
            var weld = new Dictionary<(int, int, int), int>();
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i]; var key = (Mathf.RoundToInt(p.x * 100000f), Mathf.RoundToInt(p.y * 100000f), Mathf.RoundToInt(p.z * 100000f));
                if (weld.TryGetValue(key, out int other)) Join(i, other); else weld.Add(key, i);
            }
            for (int i = 0; i < triangles.Length; i += 3) { Join(triangles[i], triangles[i + 1]); Join(triangles[i], triangles[i + 2]); }
            var groups = new Dictionary<int, HashSet<int>>();
            foreach (int i in triangles) { int root = Root(i); if (!groups.TryGetValue(root, out var group)) groups.Add(root, group = new HashSet<int>()); group.Add(i); }
            foreach (var group in groups.Values)
            {
                var bounds = new Bounds(points[group.First()], Vector3.zero); foreach (int i in group) bounds.Encapsulate(points[i]);
                yield return Tuple.Create(group, bounds);
            }
        }

        // Closed profile of revolution, with outward winding on both sides.
        private static void Revolve(List<Vector3> vertices, List<int> triangles, Vector3 centre, Vector2[] profile, bool axisX)
        {
            const int segments = 64;
            Array.Sort(profile, (a, b) => a.x.CompareTo(b.x));
            int start = vertices.Count;
            Vector3 Point(float axis, float y, float radial) => centre + (axisX ? new Vector3(axis, y, radial) : new Vector3(radial, y, axis));
            foreach (var ring in profile)
                for (int i = 0; i < segments; i++)
                { float angle = i * Mathf.PI * 2f / segments; vertices.Add(Point(ring.x, Mathf.Cos(angle) * ring.y, Mathf.Sin(angle) * ring.y)); }
            void Triangle(int a, int b, int c) { triangles.Add(a); triangles.Add(axisX ? b : c); triangles.Add(axisX ? c : b); }
            for (int ring = 0; ring < profile.Length - 1; ring++) for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments, a = start + ring * segments + i, b = start + ring * segments + j;
                Triangle(a, b, a + segments); Triangle(b, b + segments, a + segments);
            }
            int first = vertices.Count; vertices.Add(Point(profile[0].x, 0f, 0f));
            int last = vertices.Count; vertices.Add(Point(profile[profile.Length - 1].x, 0f, 0f));
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments;
                Triangle(first, start + j, start + i);
                Triangle(last, start + (profile.Length - 1) * segments + i, start + (profile.Length - 1) * segments + j);
            }
        }
    }
}
#endif
