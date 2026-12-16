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
        // (A, B, T) or a tube vertex (Position, Normal, colour taken from source vertex Sample and its
        // texture from Uv, a place in the body atlas: S282Atlas).
        internal struct Added
        {
            internal bool IsTube;
            internal int A, B, Sample;
            internal float T;
            internal Vector3 Position, Normal;
            internal Vector2 Uv;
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

        // James, 15 Dec 2026 (air lines that follow the body): on every articulated the lines run
        // high and tucked in, the way a real loco's pipework is clipped to its frame and boiler, not
        // in long open spans through the front engine. Measured on the production body (pilot rig
        // export) and the curve lab's front engines over every pose:
        // - the front engine never rises above y1.63 (any layout, any pose), the fixed steam runs to
        //   the front cylinders keep to |x| >= .7 and the exhaust to |x| <= .2;
        // - the smokebox underside is y1.86 at |x|.40 and 1.89 at .45, the girder plates (|x| <= .385,
        //   y1.675..1.71) end beside it, the left web (x-.355..-.21, y1.69..1.885, z9.57..10.16)
        //   hangs inboard and the hanging steps start at |x|.84, z10.36.
        // So each line runs in the corner between the girder side and the smokebox underside
        // (|x| RunX, y RunY), held up by clips into the smokebox, steps down under the girder to
        // HugY, comes in beside its pump at |x| RiseX and turns into the pump's upper port.
        internal const float RunX = .42f, RunY = 1.825f, HugY = 1.635f, RiseX = .30f, CrossZ = 9.02f;
        internal const float ClipSpacing = .33f, ClipHalfLength = .014f, ClipWrap = .007f;
        // The smokebox underside over the runs (car metres, either side), for the clips' tops.
        internal static float SmokeboxUnderside(float x) => 1.86f + .6f * (Mathf.Abs(x) - .40f);

        // Steam inlet: keep the stock drop down the right side to the inlet cut (y2.06), come down to
        // InletRunY, turn inboard before the hanging steps and run forward beside the delivery
        // (outboard of it, both under the smokebox), then down to InletCrossY and across the slot in
        // front of the pump (z InletRunZ, clear of the cradle's front hangers at |x|.29) to the port,
        // which faces forward. Place maps a stock pump point onto the fitted pump.
        internal const float InletRunX = .48f, InletRunY = 1.855f, InletCrossY = 1.76f, InletRunZ = 10.415f, InletDropX = .24f;
        internal void MovePumpInlet(Func<Vector3, Vector3> place)
        {
            var line = islands.Single(group => group.Any(i => car[i].z > 10.08f && car[i].y < 1.80f));
            float x = line.Min(i => car[i].x);
            var ring = line.Where(i => car[i].x < x + .001f).ToArray();
            Box(car, ring, out var min, out var max);
            var port = place((min + max) * .5f);
            if (!Cut(line, -2.06f, out var start, out float radius, out int sub, true))
                throw new InvalidOperationException("No vertical compressor feed at the inlet cut.");
            radius *= 1.03f;
            Tube(new[] {
                start + Vector3.up * .012f,
                new Vector3(start.x, InletRunY, start.z),
                new Vector3(InletRunX, InletRunY, start.z),
                new Vector3(InletRunX, InletRunY, InletRunZ),
                new Vector3(InletRunX, InletCrossY, InletRunZ),
                new Vector3(InletDropX, InletCrossY, InletRunZ),
                new Vector3(InletDropX, port.y, InletRunZ),
                new Vector3(port.x, port.y, InletRunZ),
                port - Vector3.forward * .012f
            }, radius, ring[0], sub);
            Clips(new Vector3(InletRunX, InletRunY, start.z), new Vector3(InletRunX, InletRunY, InletRunZ), radius, ring[0], sub);
        }

        // The stock delivery leaves the right reservoir's front nipple (ring x.796 y1.829 z8.929),
        // drops inboard to a low run (x.569 y1.176) and runs forward to the stock pump. Keep only the
        // nipple stub (cut DeliveryStub past the pipe's rearmost point), then lead the new line inboard
        // across the reservoir front at CrossZ (as the native left reservoir pipe crosses), forward in
        // the corner under the smokebox, down under the girder and in to the pump's upper port, which
        // faces right.
        internal const float DeliveryStub = .03f;
        internal void MovePumpDelivery(Vector3 port)
        {
            var line = new HashSet<int>(islands.SelectMany(i => i));
            float cut = line.Min(i => car[i].z) + DeliveryStub;
            var section = new List<Vector3>();
            if (!Cut(line, cut, out _, out _, out int sub, section: section) || section.Count < 3)
                throw new InvalidOperationException("No compressor delivery stub at the reservoir.");
            Vector3 min = section[0], max = section[0];
            foreach (var p in section) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            var start = (min + max) * .5f;
            float radius = Mathf.Clamp(Mathf.Max(max.x - min.x, max.y - min.y) * .5f, .012f, .024f) * 1.03f;
            int sample = line.First();
            pumpSample = sample; pumpSubmesh = sub;
            Tube(Lead(start - Vector3.forward * .012f, new Vector3(start.x, start.y, CrossZ), 1f, port), radius, sample, sub);
            Clips(new Vector3(RunX, RunY, CrossZ), new Vector3(RunX, RunY, port.z), radius, sample, sub);
        }

        // From the run's start: along the corner under the smokebox (side +1 right, -1 left) to the
        // port's station, down under the girder, in beside the pump and into the port, which faces out.
        private static Vector3[] Lead(Vector3 from, Vector3 turn, float side, Vector3 port)
        {
            float run = side * RunX, rise = side * RiseX;
            return new[] {
                from, turn,
                new Vector3(run, RunY, turn.z), new Vector3(run, RunY, port.z),
                new Vector3(run, HugY, port.z), new Vector3(rise, HugY, port.z),
                new Vector3(rise, port.y, port.z), port - Vector3.right * (side * .012f)
            };
        }

        // Pipe clips along a straight run: a strap round the pipe up into the smokebox underside,
        // every ClipSpacing, clear of the bends at either end.
        private void Clips(Vector3 a, Vector3 b, float radius, int sample, int submesh)
        {
            float length = (b - a).magnitude;
            int count = Mathf.FloorToInt((length - 2f * BendRadius) / ClipSpacing) + 1;
            if (count < 1 || length < 2f * BendRadius) return;
            float used = (count - 1) * ClipSpacing;
            for (int k = 0; k < count; k++)
            {
                var c = Vector3.Lerp(a, b, (length - used) * .5f / length + k * ClipSpacing / length);
                float half = radius + ClipWrap, top = SmokeboxUnderside(c.x) + .012f;
                var along = (b - a).normalized;
                var across = Vector3.Cross(Vector3.up, along).normalized;
                Block(c - across * half - along * ClipHalfLength, across * (2f * half), Vector3.up * (top - (c.y - half)), along * (2f * ClipHalfLength),
                    c.y - half, sample, submesh);
            }
        }

        // A closed box from corner o along u, v, w (v vertical): flat faces, normals out. Show winds
        // tube faces to their normals, so the order here does not matter.
        private void Block(Vector3 o, Vector3 u, Vector3 v, Vector3 w, float bottom, int sample, int submesh)
        {
            o.y = bottom;
            Solid(o, u, v, w, sample, submesh);
        }

        // A closed box from corner o along u, v, w, each face textured with plate steel.
        private void Solid(Vector3 o, Vector3 u, Vector3 v, Vector3 w, int sample, int submesh)
        {
            var faces = Faces[submesh];
            var centre = o + (u + v + w) * .5f;
            foreach (var (e0, e1, e2) in new[] { (u, v, w), (v, w, u), (w, u, v) })
                foreach (float s in new[] { 0f, 1f })
                {
                    var corner = o + e2 * s;
                    var normal = (e2 * (s - .5f)).normalized;
                    int first = car.Length + Vertices.Count;
                    var quad = new[] { corner, corner + e0, corner + e0 + e1, corner + e1 };
                    var uv = S282Atlas.Steel(quad, normal);
                    for (int q = 0; q < 4; q++)
                        Vertices.Add(new Added { IsTube = true, Sample = sample, Position = quad[q], Normal = normal, Uv = uv[q] });
                    faces.Add(first); faces.Add(first + 1); faces.Add(first + 2);
                    faces.Add(first); faces.Add(first + 2); faces.Add(first + 3);
                }
            TubeSubmeshes.Add(submesh);
        }

        // James, 16 Dec 2026: the compressors sit in a cradle of flat welded steel strap (was round
        // pipe), StrapWidth by StrapThickness, in this delivery line's colour and plate steel texture.
        // Each strap is a solid bar from A to B, its wide face normal to Face, run ExtA and ExtB past
        // its ends so the joints close inside the strap it meets.
        internal const float StrapWidth = .05f, StrapThickness = .01f;
        internal struct Strap
        {
            internal Vector3 A, B, Face;
            internal float ExtA, ExtB;
        }
        private int pumpSample = -1, pumpSubmesh = -1;
        internal void Cradle(IEnumerable<Strap> straps)
        {
            if (pumpSample < 0) return;
            Straps(straps, pumpSample, pumpSubmesh);
        }

        internal void Straps(IEnumerable<Strap> straps, int sample, int submesh)
        {
            foreach (var s in straps)
            {
                var along = (s.B - s.A).normalized;
                var face = (s.Face - along * Vector3.Dot(s.Face, along)).normalized;
                var wide = Vector3.Cross(face, along).normalized;
                var o = s.A - along * s.ExtA - wide * (StrapWidth * .5f) - face * (StrapThickness * .5f);
                Solid(o, wide * StrapWidth, face * StrapThickness, along * ((s.B - s.A).magnitude + s.ExtA + s.ExtB), sample, submesh);
            }
        }

        // The cradle's layout, fitted to the placed pump unit (one pump or two in tandem; stock
        // stations, car metres). A flat sling just under the cylinder's bottom rim (rim): two
        // bearers the cylinder sits on (|x| CradleBearerX, clear of the drain plug), cross bars just
        // fore and aft of the cylinder (and one under the gap between tandem pumps) and side bars
        // at |x| CradleHalfWidth, all lying flat. Hangers rise on edge from the corners (and, in
        // tandem, the middle) into the boiler underside; the front ones stand at the ends of the
        // longer front cross bar (|x| CradleFrontX) and stop at CradleFrontTop. From the front
        // hangers a tie runs on edge at CradleTieY to the front support: tieEnd for +x, mirrored.
        // bodyRear, bodyFront: the cylinder's aft and fore faces; centreZ, pitch: the tandem pump
        // is the fitted one turned about the vertical through centreZ and set pitch behind it.
        internal const float CradleHalfWidth = .19f, CradleBearerX = .10f, CradleTieY = 1.30f, CradleHangerTop = 1.75f, CradleGap = .016f;
        internal const float CradleFrontX = .29f, CradleFrontTop = 1.70f;
        // The sling's flat top stands this far under the rim: seated, without the two faces fighting.
        internal const float CradleSeat = .002f;
        internal static List<Strap> CradleStraps(float rim, float bodyRear, float bodyFront, bool tandem, float centreZ, float pitch, Vector3 tieEnd)
        {
            float w = CradleHalfWidth, fw = CradleFrontX, y = rim - CradleSeat - StrapThickness * .5f, front = bodyFront + CradleGap;
            float rear = tandem ? 2f * centreZ - front - pitch : bodyRear - CradleGap;
            float mid = (bodyRear + 2f * centreZ - bodyRear - pitch) * .5f;
            float half = StrapWidth * .5f, edge = StrapThickness * .5f;
            var straps = new List<Strap>();
            void Add(Vector3 a, Vector3 b, Vector3 face, float extA, float extB) =>
                straps.Add(new Strap { A = a, B = b, Face = face, ExtA = extA, ExtB = extB });
            Vector3 P(float x, float h, float z) => new Vector3(x, h, z);
            Add(P(-w, y, rear), P(w, y, rear), Vector3.up, half, half);
            Add(P(-fw, y, front), P(fw, y, front), Vector3.up, half, half);
            if (tandem) Add(P(-w, y, mid), P(w, y, mid), Vector3.up, half, half);
            foreach (float s in new[] { -1f, 1f })
            {
                Add(P(s * w, y, rear), P(s * w, y, front), Vector3.up, half, half);
                Add(P(s * CradleBearerX, y, rear), P(s * CradleBearerX, y, front), Vector3.up, half, half);
                Add(P(s * w, y, rear), P(s * w, CradleHangerTop, rear), Vector3.forward, edge, 0f);
                if (tandem) Add(P(s * w, y, mid), P(s * w, CradleHangerTop, mid), Vector3.forward, edge, 0f);
                Add(P(s * fw, y, front), P(s * fw, CradleFrontTop, front), Vector3.right, edge, 0f);
                var tieStart = P(s * fw, CradleTieY, front);
                var end = new Vector3(s * tieEnd.x, tieEnd.y, tieEnd.z);
                Add(tieStart, end, Vector3.Cross(end - tieStart, Vector3.up), edge, .01f);
            }
            return straps;
        }

        // James, 15 Dec 2026: the rear pump (AirLineJoiner.AddRearPump, ports facing left) feeds
        // the left reservoir. The native pump-to-left-tank pipe runs straight across in front of
        // that tank (rings at x-.753 y1.825 and x-.149 y1.763, both z9.023, r.021) into the girder
        // slab (|x| .385). It has no vertices between its ends, so the tee is found by cutting its
        // long edges with the plane x = TeeX, outside the slab and the cut-away frame box (|x| .517,
        // which on the coarse LOD takes the pipe's inboard part with it), inside the pipe's window
        // (stock y1.70..1.90, z8.85..9.10; advance: the boiler's forward move). The coarse LOD draws
        // the same pipe inside s282a_body; the window keeps the cut to it. From the tee the line
        // leads forward, in to the run and on as the right delivery does, mirrored, to the rear
        // pump's upper port.
        // anywhere: the coarse LOD's converted body keeps only a stub of that pipe, so there the line
        // may start at the native pipe's axis (TeeY, TeeZ) in the finish of the nearest body vertex.
        internal const float TeeX = -.55f, TeeY = 1.804f, TeeZ = 9.023f, TeeRadius = .021f;
        internal bool LeadLeftPump(Vector3 port, float advance = 0f, bool anywhere = false)
        {
            const float tee = TeeX;
            var ring = new List<Vector3>();
            int sample = -1, sub = -1;
            for (int s = 0; s < Faces.Length; s++)
                for (int i = 0; i + 2 < Faces[s].Count; i += 3)
                    for (int k = 0; k < 3; k++)
                    {
                        int a = Faces[s][i + k], b = Faces[s][i + (k + 1) % 3];
                        if (a >= car.Length || b >= car.Length) continue;
                        Vector3 p = car[a], q = car[b];
                        if ((p.x - tee) * (q.x - tee) >= 0f || Mathf.Abs(q.x - p.x) < .25f) continue;
                        var c = Vector3.Lerp(p, q, (tee - p.x) / (q.x - p.x));
                        if (c.y < 1.70f || c.y > 1.90f || c.z < 8.85f + advance || c.z > 9.10f + advance) continue;
                        ring.Add(c);
                        if (sample < 0) { sample = a; sub = s; }
                    }
            Vector3 centre;
            float radius;
            if (ring.Count >= 3)
            {
                Vector3 min = ring[0], max = ring[0];
                foreach (var p in ring) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
                centre = (min + max) * .5f;
                radius = Mathf.Clamp(Mathf.Min(max.y - min.y, max.z - min.z) * .5f, .012f, .024f) * 1.03f;
            }
            else if (anywhere)
            {
                centre = new Vector3(tee, TeeY, TeeZ + advance);
                radius = TeeRadius * 1.03f;
                float best = float.MaxValue;
                for (int s = 0; s < Faces.Length; s++)
                    foreach (int i in Faces[s])
                        if (i < car.Length && (car[i] - centre).sqrMagnitude < best) { best = (car[i] - centre).sqrMagnitude; sample = i; sub = s; }
                if (sample < 0) return false;
            }
            else return false;
            // The tee leaves the cross pipe forward and rises the few centimetres to the run.
            var lead = Lead(centre, new Vector3(tee, centre.y, centre.z + .10f), -1f, port);
            Tube(lead, radius, sample, sub);
            Clips(new Vector3(-RunX, RunY, centre.z + .10f), new Vector3(-RunX, RunY, port.z), radius, sample, sub);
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
            // Distance along the run, for its place on the atlas pipe strip.
            var along = new float[path.Count];
            for (int i = 1; i < path.Count; i++) along[i] = along[i - 1] + (path[i] - path[i - 1]).magnitude;
            float length = along[path.Count - 1];
            for (int i = 0; i < path.Count; i++)
            {
                var axis = (path[Math.Min(i + 1, path.Count - 1)] - path[Math.Max(i - 1, 0)]).normalized;
                across -= axis * Vector3.Dot(across, axis);
                if (across.sqrMagnitude < 1e-6f)
                    across = Vector3.Cross(axis, Mathf.Abs(axis.y) < .9f ? Vector3.up : Vector3.right);
                across = across.normalized;
                var other = Vector3.Cross(axis, across);
                for (int k = 0; k < sides; k++)
                {
                    float angle = k * 2f * Mathf.PI / sides;
                    var normal = across * Mathf.Cos(angle) + other * Mathf.Sin(angle);
                    Vertices.Add(new Added { IsTube = true, Sample = sample, Position = path[i] + normal * radius, Normal = normal,
                        Uv = S282Atlas.PipeAt((float)k / sides, along[i], length) });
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
                    Vertices.Add(new Added { IsTube = true, Sample = sample, Position = path[end ? path.Count - 1 : 0], Normal = axis,
                        Uv = S282Atlas.PipeAt(.25f, end ? length : 0f, length) });
                    for (int k = 0; k < sides; k++)
                        Vertices.Add(new Added { IsTube = true, Sample = sample, Position = Vertices[ring - car.Length + k].Position, Normal = axis,
                            Uv = Vertices[ring - car.Length + k].Uv });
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
