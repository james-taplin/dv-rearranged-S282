#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // James, 7 Dec 2026: every layout that moves an air reservoir left its air lines ending in mid air.
    // Work out, in car metres (x right, y up, z forward), where each line now ends and where its
    // reservoir end now is, and draw a plain tube with smooth bends between the two. Pure geometry,
    // so evidence/air-line-tests can run it on the native vertices; AirLineJoiner applies it.
    //
    // Native measurements (LMS split body, both LODs): each reservoir's end nipples are on its axis
    // (|x|.796, y1.83, rear z6.935, front z8.948). The cab-side line is one island per side of
    // s282a_body, straight from z.83 to z6.83 at |x|.625, then an S bend out to the rear nipple. The
    // pump lines meet the front nipples with a short stub from z8.93.
    internal sealed class AirLineRoute
    {
        internal const float Joined = .04f;        // line end to nipple: native is 4..28 mm
        internal const float Lateral = .03f;       // less sideways offset than this needs no bends
        internal const float BendRadius = .07f;
        internal const float Standoff = .10f;      // the upright run stands this far off the tank end
        private const float Seat = .015f;          // the tube ends this far inside the tank
        private const int BendSteps = 6;

        // Appended vertices follow the source's own, in order: either a point cut on a source edge
        // (A, B, T) or a tube vertex (Position, Normal, finish taken from source vertex Sample).
        internal struct Added
        {
            internal bool IsTube;
            internal int A, B, Sample;
            internal float T;
            internal Vector3 Position, Normal;
        }

        internal readonly List<Added> Vertices = new List<Added>();
        internal readonly List<int>[] Faces;
        internal readonly List<List<Vector3>> Paths = new List<List<Vector3>>();
        internal readonly HashSet<int> TubeSubmeshes = new HashSet<int>();
        internal bool Changed => Paths.Count > 0;

        private readonly Vector3[] car;
        private readonly int sides;
        private readonly List<HashSet<int>> islands;

        internal AirLineRoute(Vector3[] carVertices, IList<int[]> submeshes, int tubeSides)
        {
            car = carVertices;
            sides = tubeSides;
            Faces = submeshes.Select(s => new List<int>(s)).ToArray();
            islands = Islands(carVertices, submeshes);
        }

        // Where a reservoir's end nipples are: on the axis of its shell (the largest island), at the
        // rear and front of the whole part. The quarter roll and the Turbine's slimmer fit keep this.
        internal static bool TankEnds(Vector3[] tank, IList<int[]> submeshes, out Vector3 rear, out Vector3 front)
        {
            rear = front = Vector3.zero;
            var parts = Islands(tank, submeshes);
            if (parts.Count == 0) return false;
            Box(tank, parts.OrderByDescending(p => p.Count).First(), out var min, out var max);
            Box(tank, parts.SelectMany(p => p), out var allMin, out var allMax);
            float x = (min.x + max.x) * .5f, y = (min.y + max.y) * .5f;
            rear = new Vector3(x, y, allMin.z);
            front = new Vector3(x, y, allMax.z);
            return true;
        }

        // The long cab-side line of one side, cut short of its old S bend and led into the rear nipple.
        internal bool JoinRear(float side, Vector3 nipple)
        {
            HashSet<int> line = null;
            float longest = 1f;
            foreach (var island in islands)
            {
                Box(car, island, out var min, out var max);
                if (min.x * side <= 0f || max.x * side <= 0f) continue;
                if (Mathf.Min(Mathf.Abs(min.x), Mathf.Abs(max.x)) < .40f || Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)) > .95f) continue;
                if (min.y < 1.70f || max.y > 2.15f || min.z > nipple.z - 1f || max.z - min.z <= longest) continue;
                longest = max.z - min.z;
                line = island;
            }
            if (line == null) return false;
            Ring(line, true, out var end, out _, out int sample);
            // Its S bend runs sideways, so only an end on the nipple counts: one buried in the tank still
            // goes in through the edge of the end face.
            if ((end - nipple).magnitude <= Joined) return false;

            Box(car, line, out var low, out _);
            float cut = Mathf.Min(end.z - .15f, nipple.z - Standoff - .10f);
            if (cut < low.z + .2f) return false;
            if (!Cut(line, cut, out var start, out float radius, out int submesh)) return false;

            var into = nipple + Vector3.forward * Seat;
            var behind = start - Vector3.forward * .01f;
            var path = new List<Vector3> { behind };
            if (Sideways(start, nipple) >= Lateral)
            {
                float upright = nipple.z - Standoff;
                path.Add(new Vector3(start.x, start.y, upright));
                path.Add(new Vector3(nipple.x, nipple.y, upright));
            }
            path.Add(into);
            Tube(path, radius, sample, submesh);
            return true;
        }

        // A pump line that is its own mesh: its outermost island holds the stub into the nipple.
        internal bool JoinFrontPart(float side, Vector3 nipple)
        {
            var part = islands.Where(i => i.Any(v => car[v].x * side > 0f))
                .OrderByDescending(i => i.Max(v => car[v].x * side)).FirstOrDefault();
            return part != null && JoinFront(part, nipple);
        }

        // The coarse LOD draws the left pump line inside s282a_body.
        internal bool JoinFrontStub(float side, Vector3 nipple)
        {
            foreach (var island in islands)
            {
                Box(car, island, out var min, out var max);
                if (min.x * side <= 0f || max.x * side <= 0f) continue;
                if (Mathf.Min(Mathf.Abs(min.x), Mathf.Abs(max.x)) < .05f || Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)) > .95f) continue;
                if (max.x - min.x < .30f || max.z - min.z < .05f || max.z - min.z > .25f) continue;
                if (min.y < 1.65f || max.y > 2.15f || Mathf.Abs((min.z + max.z) * .5f - nipple.z) > .9f) continue;
                return JoinFront(island, nipple);
            }
            return false;
        }

        // The old pipe is kept whole; the new tube leaves its tank-end stub and turns into the nipple.
        private bool JoinFront(HashSet<int> part, Vector3 nipple)
        {
            Ring(part, false, out var end, out float radius, out int sample);
            // Joined already: on the nipple, or the straight stub runs on into the tank.
            if ((end - nipple).magnitude <= Joined || end.z <= nipple.z + .01f && Sideways(end, nipple) < Lateral) return false;
            var into = nipple - Vector3.forward * Seat;
            var path = new List<Vector3>();
            if (Sideways(end, nipple) < Lateral)
            {
                path.Add(end + Vector3.forward * .01f);
                path.Add(into);
            }
            else
            {
                float upright = nipple.z + Standoff;
                if (Mathf.Abs(end.z - upright) < .06f) upright = Mathf.Max(end.z, upright) + .06f;
                path.Add(upright < end.z ? end + Vector3.forward * .01f : end);
                path.Add(new Vector3(end.x, end.y, upright));
                path.Add(new Vector3(nipple.x, nipple.y, upright));
                path.Add(into);
            }
            int submesh = Array.FindIndex(Faces, f => f.Any(part.Contains));
            // A hair fatter than the stub it overlaps, so the two do not flicker.
            Tube(path, radius * 1.04f, sample, submesh);
            return true;
        }

        private static float Sideways(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.y - b.y).magnitude;

        private void Ring(HashSet<int> part, bool foremost, out Vector3 centre, out float radius, out int sample)
        {
            float z = foremost ? part.Max(v => car[v].z) : part.Min(v => car[v].z);
            var ring = part.Where(v => Mathf.Abs(car[v].z - z) < .006f).ToList();
            Box(car, ring, out var min, out var max);
            centre = (min + max) * .5f;
            radius = Mathf.Clamp(Mathf.Max(max.x - min.x, max.y - min.y) * .5f, .012f, .024f);
            sample = ring[0];
        }

        // Keep the valve and vertical feed through the running board. Both B99
        // LODs have a single lower elbow, with a 5 mm difference in port station.
        // James, 15 Dec 2026: the pump hangs under the smokebox (AirLineJoiner.FitArticulatedPump,
        // place maps a stock pump point to it; the port turns from facing right to facing forward).
        // Keep the stock drop to y1.80, run forward to z10.42 and across under the smokebox (clear
        // of the front engines on every articulated in the curve lab), then down beside the pump.
        // James, 15 Dec 2026 (air lines on all arrangements): the leg in to the port (x.063) runs in
        // the slot between the pump front (to z10.443) and the supports ahead (z10.44 up). The
        // cradle's front hangers now stand outboard of it (AirLineJoiner.CradleFrontX), and the drop
        // is just outside the port boss (to x.213 at y1.55..1.65).
        internal const float InletRunY = 1.80f, InletRunZ = 10.42f, InletDropX = .24f;
        internal void MovePumpInlet(Func<Vector3, Vector3> place)
        {
            var line = islands.Single(group => group.Any(i => car[i].z > 10.08f && car[i].y < 1.80f));
            float x = line.Min(i => car[i].x);
            var ring = line.Where(i => car[i].x < x + .001f).ToArray();
            Box(car, ring, out var min, out var max);
            var port = place((min + max) * .5f);
            if (!Cut(line, -2.06f, out var start, out float radius, out int sub, true))
                throw new InvalidOperationException("No vertical compressor feed at the inlet cut.");
            Tube(new[] {
                start + Vector3.up * .012f,
                new Vector3(start.x, InletRunY, start.z),
                new Vector3(start.x, InletRunY, InletRunZ),
                new Vector3(InletDropX, InletRunY, InletRunZ),
                new Vector3(InletDropX, port.y, InletRunZ),
                new Vector3(port.x, port.y, InletRunZ),
                port - Vector3.forward * .012f
            }, radius * 1.03f, ring[0], sub);
        }

        // James, 15 Dec 2026: the stock delivery mesh holds two runs from the pump rear (z10.0) to
        // the right reservoir, straight from z9.05 to 9.8 (low x.569 y1.176, upper x.78 y1.52),
        // where the front right casing swings on some layouts. Cut both at DeliveryCut, keeping
        // their reservoir ends, drop the rest, and lead each to its turned port (facing right):
        // up to RunY on an inboard corridor (x.39..48, clear of the girder slab at |x|.385, the
        // body bracket at x.487 and every front engine in the curve lab), forward, then across
        // and down beside the pump at RiseX.
        internal const float DeliveryCut = 9.12f, RunY = 1.745f, LowRunX = .41f, UpperRunX = .458f, RiseX = .30f;
        internal void MovePumpDelivery(Vector3 lowPort, Vector3 upperPort)
        {
            var line = new HashSet<int>();
            foreach (var island in islands)
            {
                Box(car, island, out var min, out var max);
                if (max.z <= DeliveryCut) continue;
                if (min.z > DeliveryCut)
                {
                    for (int s = 0; s < Faces.Length; s++)
                    {
                        var kept = new List<int>(Faces[s].Count);
                        for (int i = 0; i + 2 < Faces[s].Count; i += 3)
                            if (!island.Contains(Faces[s][i])) { kept.Add(Faces[s][i]); kept.Add(Faces[s][i + 1]); kept.Add(Faces[s][i + 2]); }
                        Faces[s] = kept;
                    }
                }
                else line.UnionWith(island);
            }
            var section = new List<Vector3>();
            if (!Cut(line, DeliveryCut, out _, out _, out int sub, section: section))
                throw new InvalidOperationException("No compressor delivery runs at the cut.");
            // The game's delivery is one pipe: from the reservoir top it drops to the low run,
            // and only that run crosses the cut (the LMS copy also draws an upper run). Lead
            // whichever runs are there.
            Vector3? Run(bool upper, out float radius)
            {
                radius = 0f;
                var ring = section.Where(p => p.y >= 1.35f == upper).ToList();
                if (ring.Count < 3) return null;
                Vector3 min = ring[0], max = ring[0];
                foreach (var p in ring) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
                radius = Mathf.Clamp(Mathf.Max(max.x - min.x, max.y - min.y) * .5f, .012f, .024f);
                return (min + max) * .5f;
            }
            int sample = line.First();
            pumpSample = sample; pumpSubmesh = sub;
            var lowRun = Run(false, out float lowRadius);
            var upperRun = Run(true, out float upperRadius);
            if (lowRun == null && upperRun == null) throw new InvalidOperationException("Missing compressor delivery run at the cut.");
            // The upper run turns up first (on the 2-4-4-2 the front right casing reaches it below
            // y1.55 near the reservoir end), outside the low one; their cross legs are apart in z.
            if (lowRun is Vector3 low) Tube(new[] {
                low - Vector3.forward * .012f, new Vector3(low.x, low.y, 9.22f),
                new Vector3(LowRunX, RunY, 9.22f), new Vector3(LowRunX, RunY, lowPort.z),
                new Vector3(RiseX, RunY, lowPort.z), new Vector3(RiseX, lowPort.y, lowPort.z),
                lowPort - Vector3.right * .012f
            }, lowRadius * 1.03f, sample, sub);
            if (upperRun is Vector3 upper) Tube(new[] {
                upper - Vector3.forward * .012f, new Vector3(upper.x, upper.y, 9.16f),
                new Vector3(UpperRunX, RunY, 9.16f), new Vector3(UpperRunX, RunY, upperPort.z),
                new Vector3(RiseX, RunY, upperPort.z), new Vector3(RiseX, upperPort.y, upperPort.z),
                upperPort - Vector3.right * .012f
            }, upperRadius * 1.03f, sample, sub);
        }

        // James, 15 Dec 2026: the compressors sit in a cradle of small welded pipe
        // (AirLineJoiner.Cradle), drawn as straight tubes in this delivery line's finish. Each member
        // runs a radius past its ends so the joints close inside the neighbouring tube.
        private int pumpSample = -1, pumpSubmesh = -1;
        internal void Cradle(IEnumerable<(Vector3 A, Vector3 B)> members, float radius)
        {
            if (pumpSample < 0) return;
            CradleTubes(members, radius, pumpSample, pumpSubmesh);
        }

        // Each member a straight tube run a radius past both ends into its joints, closed with flat
        // end caps so no open end shows where it stands past a crossing bar.
        internal void CradleTubes(IEnumerable<(Vector3 A, Vector3 B)> members, float radius, int sample, int submesh)
        {
            foreach (var (a, b) in members)
            {
                var along = (b - a).normalized * radius;
                Tube(new[] { a - along, b + along }, radius, sample, submesh, capped: true);
            }
        }

        // James, 15 Dec 2026: the rear pump (AirLineJoiner.AddRearPump, ports facing left) feeds
        // the left reservoir. The native pump-to-left-tank pipe runs straight across in front of
        // that tank (rings at x-.753 y1.825 and x-.149 y1.763, both z9.023, r.021) into the girder
        // slab (|x| .385). It has no vertices between its ends, so the tee is found by cutting its
        // long edges with the plane x = TeeX, outside the slab, inside the pipe's window (stock
        // y1.70..1.90, z8.85..9.10; advance: the boiler's forward move). The coarse LOD draws the
        // same pipe inside s282a_body; the window keeps the cut to it. From the tee the line
        // mirrors the right delivery: up to RunY, forward, out and down beside the pump to its port.
        internal const float TeeX = -.43f;
        internal bool LeadLeftPump(Vector3 port, float advance = 0f)
        {
            var ring = new List<Vector3>();
            int sample = -1, sub = -1;
            for (int s = 0; s < Faces.Length; s++)
                for (int i = 0; i + 2 < Faces[s].Count; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = Faces[s][i + k], b = Faces[s][i + (k + 1) % 3];
                        if (a >= car.Length || b >= car.Length) continue;
                        Vector3 p = car[a], q = car[b];
                        if ((p.x - TeeX) * (q.x - TeeX) >= 0f || Mathf.Abs(q.x - p.x) < .25f) continue;
                        var c = Vector3.Lerp(p, q, (TeeX - p.x) / (q.x - p.x));
                        if (c.y < 1.70f || c.y > 1.90f || c.z < 8.85f + advance || c.z > 9.10f + advance) continue;
                        ring.Add(c);
                        if (sample < 0) { sample = a; sub = s; }
                    }
            if (ring.Count < 3) return false;
            Vector3 min = ring[0], max = ring[0];
            foreach (var p in ring) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            var tee = (min + max) * .5f;
            float radius = Mathf.Clamp(Mathf.Min(max.y - min.y, max.z - min.z) * .5f, .012f, .024f);
            float x = TeeX, rise = -RiseX, ahead = max.z + .10f;
            Tube(new[] {
                tee, new Vector3(x, tee.y, ahead),
                new Vector3(x, RunY, ahead), new Vector3(x, RunY, port.z),
                new Vector3(rise, RunY, port.z), new Vector3(rise, port.y, port.z),
                port + Vector3.right * .012f
            }, radius * 1.03f, sample, sub);
            return true;
        }

        // Drop everything of the line forward of z = cut, splitting the triangles that cross it.
        private bool Cut(HashSet<int> line, float cut, out Vector3 centre, out float radius, out int submesh, bool downward = false, List<Vector3> section = null)
        {
            float Station(int index) => downward ? -car[index].y : car[index].z;
            section = section ?? new List<Vector3>();
            var edges = new Dictionary<(int, int), int>();
            submesh = -1;
            for (int s = 0; s < Faces.Length; s++)
            {
                var source = Faces[s];
                var kept = new List<int>(source.Count);
                for (int i = 0; i + 2 < source.Count; i += 3)
                {
                    int a = source[i], b = source[i + 1], c = source[i + 2];
                    if (!line.Contains(a) || Station(a) <= cut && Station(b) <= cut && Station(c) <= cut)
                    { kept.Add(a); kept.Add(b); kept.Add(c); continue; }
                    submesh = s;
                    var polygon = new List<int>(4);
                    var triangle = new[] { a, b, c };
                    for (int k = 0; k < 3; k++)
                    {
                        int from = triangle[k], to = triangle[(k + 1) % 3];
                        if (Station(from) <= cut) polygon.Add(from);
                        if (Station(from) <= cut == Station(to) <= cut) continue;
                        int low = Math.Min(from, to), high = Math.Max(from, to);
                        if (!edges.TryGetValue((low, high), out int made))
                        {
                            float t = (cut - Station(low)) / (Station(high) - Station(low));
                            made = car.Length + Vertices.Count;
                            Vertices.Add(new Added { A = low, B = high, T = t });
                            edges.Add((low, high), made);
                            section.Add(Vector3.Lerp(car[low], car[high], t));
                        }
                        polygon.Add(made);
                    }
                    for (int k = 2; k < polygon.Count; k++) { kept.Add(polygon[0]); kept.Add(polygon[k - 1]); kept.Add(polygon[k]); }
                }
                Faces[s] = kept;
            }
            centre = Vector3.zero;
            radius = 0f;
            if (section.Count < 3) return false;
            Vector3 min = section[0], max = section[0];
            foreach (var p in section) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            centre = (min + max) * .5f;
            radius = Mathf.Clamp(Mathf.Max(max.x - min.x, downward ? max.z - min.z : max.y - min.y) * .5f, .012f, .024f);
            return true;
        }

        // Round each corner of a polyline; the two end runs may be used up entirely by their bend.
        internal static List<Vector3> Smooth(IList<Vector3> corners, float radius)
        {
            var path = new List<Vector3> { corners[0] };
            for (int i = 1; i + 1 < corners.Count; i++)
            {
                Vector3 back = corners[i - 1] - corners[i], on = corners[i + 1] - corners[i];
                float r = Mathf.Min(radius, back.magnitude * (i == 1 ? 1f : .5f), on.magnitude * (i + 2 == corners.Count ? 1f : .5f));
                var enter = corners[i] + back.normalized * r;
                var leave = corners[i] + on.normalized * r;
                for (int k = 0; k <= BendSteps; k++)
                {
                    float t = k / (float)BendSteps, u = 1f - t;
                    var p = enter * (u * u) + corners[i] * (2f * u * t) + leave * (t * t);
                    if ((p - path[path.Count - 1]).magnitude > 1e-4f) path.Add(p);
                }
            }
            if ((corners[corners.Count - 1] - path[path.Count - 1]).magnitude > 1e-4f) path.Add(corners[corners.Count - 1]);
            return path;
        }

        // A round tube along the path. The ends are buried in the old pipe and in the tank, so open.
        private void Tube(IList<Vector3> corners, float radius, int sample, int submesh, bool capped = false)
        {
            var path = Smooth(corners, BendRadius);
            if (path.Count < 2 || submesh < 0) return;
            int first = car.Length + Vertices.Count;
            var across = Vector3.zero;
            for (int i = 0; i < path.Count; i++)
            {
                var along = (path[Math.Min(i + 1, path.Count - 1)] - path[Math.Max(i - 1, 0)]).normalized;
                across -= along * Vector3.Dot(across, along);
                if (across.sqrMagnitude < 1e-6f)
                    across = Vector3.Cross(along, Mathf.Abs(along.y) < .9f ? Vector3.up : Vector3.right);
                across = across.normalized;
                var other = Vector3.Cross(along, across);
                for (int k = 0; k < sides; k++)
                {
                    float angle = k * 2f * Mathf.PI / sides;
                    var normal = across * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                    Vertices.Add(new Added { IsTube = true, Sample = sample, Position = path[i] + normal * radius, Normal = normal });
                }
            }
            var faces = Faces[submesh];
            for (int i = 0; i + 1 < path.Count; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = first + i * sides + k, b = first + i * sides + (k + 1) % sides, c = a + sides, d = b + sides;
                    faces.Add(a); faces.Add(b); faces.Add(c);
                    faces.Add(b); faces.Add(d); faces.Add(c);
                }
            if (capped)
                foreach (bool end in new[] { false, true })
                {
                    // Flat caps of their own vertices. The ring turns from `across` towards
                    // Cross(along, across), so (centre, k+1, k) faces back and (centre, k, k+1) forward.
                    int ring = first + (end ? path.Count - 1 : 0) * sides;
                    var axis = end ? (path[path.Count - 1] - path[path.Count - 2]).normalized : (path[0] - path[1]).normalized;
                    int centre = car.Length + Vertices.Count;
                    Vertices.Add(new Added { IsTube = true, Sample = sample, Position = path[end ? path.Count - 1 : 0], Normal = axis });
                    for (int k = 0; k < sides; k++)
                        Vertices.Add(new Added { IsTube = true, Sample = sample, Position = Vertices[ring - car.Length + k].Position, Normal = axis });
                    for (int k = 0; k < sides; k++)
                    {
                        int a = centre + 1 + k, b = centre + 1 + (k + 1) % sides;
                        faces.Add(centre);
                        if (end) { faces.Add(a); faces.Add(b); } else { faces.Add(b); faces.Add(a); }
                    }
                }
            TubeSubmeshes.Add(submesh);
            Paths.Add(path);
        }

        // Connected pieces: triangles joined by shared vertices or welded positions.
        internal static List<HashSet<int>> Islands(Vector3[] vertices, IList<int[]> submeshes)
        {
            var parent = new int[vertices.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            void Union(int a, int b) { parent[Find(a)] = Find(b); }
            var welded = new Dictionary<(int, int, int), int>();
            foreach (var triangles in submeshes)
                foreach (int i in triangles)
                {
                    var p = vertices[i];
                    var key = ((int)Math.Round(p.x * 10000f), (int)Math.Round(p.y * 10000f), (int)Math.Round(p.z * 10000f));
                    if (welded.TryGetValue(key, out int other)) Union(i, other); else welded.Add(key, i);
                }
            foreach (var triangles in submeshes)
                for (int i = 0; i + 2 < triangles.Length; i += 3) { Union(triangles[i], triangles[i + 1]); Union(triangles[i], triangles[i + 2]); }
            var groups = new Dictionary<int, HashSet<int>>();
            foreach (var triangles in submeshes)
                foreach (int i in triangles)
                {
                    int root = Find(i);
                    if (!groups.TryGetValue(root, out var group)) groups.Add(root, group = new HashSet<int>());
                    group.Add(i);
                }
            return groups.Values.ToList();
        }

        private static void Box(Vector3[] vertices, IEnumerable<int> part, out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = -min;
            foreach (int i in part) { min = Vector3.Min(min, vertices[i]); max = Vector3.Max(max, vertices[i]); }
        }
    }
}
#endif
