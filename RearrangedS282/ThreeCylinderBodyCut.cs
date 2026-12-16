#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 1 Dec 2026: on three-cylinder conversions the inside cylinder sits inside a closed
    // box in the native split body (s282a_body): an 88-triangle island between the frames,
    // x +/-.517, y .852..1.946, from z1.82 back at the firebox to z10.505 under the smokebox
    // (measured on the LOD0 contact frames, build/body-contact-3.0.5). Shorten that island so
    // its front face stands just behind the inside piston-rod gland, and carry the boiler on
    // two thin plates in the body's own material, continuing the box's side walls forward on
    // top of the frames. Presentation only: colliders, mass and body recipes are unchanged.
    internal static class ThreeCylinderBodyCut
    {
        internal const float BoxHalfWidth = .517f; private const float BoxBottom = .852f, BoxTop = 1.946f, BoxFront = 10.505f, Tolerance = .03f;
        // Plates: on the frames (top y.91) up to the front running board (y1.908); they stop
        // short of the native air pump, which reaches in to x.40 from z9.91.
        internal const float PlateThickness = .025f, PlateBottom = .86f, PlateTop = 1.91f, AirPumpRearZ = 9.91f;
        internal const float PlateQuadHalfWidth = BoxHalfWidth - PlateThickness * .5f;   // plate centre line, for the fixture

        // James, 7 Dec 2026: the articulated (multiplex) layouts carry the boiler on narrow
        // trapezoid supports instead of the full-length plates, sized from their sketch on the
        // 4-6-6-4 (a 1.3 m span): .74 m at the foot, .42 m at the head. A long span takes one per
        // 1.6 m or so. Each stays inside its span, so it clears the pipes the span already clears.
        internal const float SupportFoot = .74f, SupportHead = .42f, SupportBay = 1.6f;
        internal static IEnumerable<(float Rear, float Front, float HeadInset)> Supports(float rear, float front)
        {
            float length = front - rear;
            int count = Math.Max(1, (int)Math.Round(length / SupportBay));
            float bay = length / count, foot = Math.Min(SupportFoot, bay);
            float inset = foot * (1f - SupportHead / SupportFoot) * .5f;
            for (int i = 0; i < count; i++)
            {
                float centre = rear + bay * (i + .5f);
                yield return (centre - foot * .5f, centre + foot * .5f, inset);
            }
        }

        // James, 2 Dec 2026 (3.1.1): on the 2-12-x the whole front end is scaled down (.84), so
        // the conjugated gear runs at y1.13 and its levers (z9.90..10.29) pass straight through
        // the native air pump (s282a_air_pump, car x-.85..-.30, y1.02..1.96, z9.89..10.46).
        // The pump goes forward until its rear clears the levers, and up off the pilot plate
        // (top y1.039 from z10.70) where it then stands over it.
        internal const float AirPumpNativeRearZ = 9.888f, AirPumpNativeFrontZ = 10.460f, AirPumpNativeBottomY = 1.019f;
        internal const float AirPumpLeverClearance = .04f, PilotDeckRearZ = 10.70f, PilotDeckClearance = .01f;
        internal static (float Shift, float Lift) AirPumpClearOfLevers(float pumpRearZ, float pumpFrontZ, float pumpBottomY, float leverFrontZ)
        {
            float shift = Math.Max(0f, leverFrontZ + AirPumpLeverClearance - pumpRearZ);
            float lift = shift > 0f && pumpFrontZ + shift > PilotDeckRearZ ? Math.Max(0f, ThreeCylinderValveGear.PilotDeckTop + PilotDeckClearance - pumpBottomY) : 0f;
            return (shift, lift);
        }

        internal sealed class Result
        {
            internal int Cut, Plates;
            private readonly List<Action> undo = new List<Action>();
            internal void Add(Action action) => undo.Add(action);
            internal void Restore() { for (int i = undo.Count - 1; i >= 0; i--) undo[i](); undo.Clear(); }
        }

        // cutZ and plateFrontZ in car metres (z forward).
        internal static Result Apply(TrainCar car, float cutZ, float plateFrontZ) => Apply(car, cutZ, new[] { (cutZ, plateFrontZ) });

        // Several plate spans (rear, front) in car metres: the articulated pipework keeps the
        // plates either side of the pipes that cross them (ArticulatedSteamRoute.FrameBoxOpening).
        internal static Result Apply(TrainCar car, float cutZ, IList<(float Rear, float Front)> plateSpans, bool trapezoids = false)
        {
            var result = new Result();
            var body = car != null ? car.transform.Find("LocoS282A_Body") : null;
            if (body == null) return result;
            foreach (int lod in new[] { 0, 1 })
            {
                var level = body.Find("Static_LOD" + lod);
                var root = level != null ? level.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) : null;
                var filter = root != null ? root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "s282a_body") : null;
                var original = filter != null ? filter.sharedMesh : null;
                if (original == null) continue;
                var copy = Cut(original, car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix, cutZ, plateSpans, trapezoids, out int plates);
                if (copy == null) continue;
                filter.sharedMesh = copy;
                result.Cut++; result.Plates += plates;
                // Only put the original back while this copy is still shown; a later body
                // presentation that replaced it owns that mesh.
                result.Add(() => { if (filter != null && filter.sharedMesh == copy) filter.sharedMesh = original; Object.Destroy(copy); });
            }
            return result;
        }

        // James, 8 Dec 2026: every multiplex has a thick slab along the underside of the boiler, in the
        // supports' finish: the width of the frame box, from the front of the firebox forward, its front
        // end sloping up (measured off their outlined side view). Native body z; callers map them.
        internal const float SlabBottom = 1.70f, SlabTop = 1.92f, SlabRearBottomZ = 2.50f, SlabRearTopZ = 2.62f, SlabFrontZ = 9.05f, SlabSlope = .28f;
        // The firebox front face leans: z2.575 at the slab's foot to z2.69 at its head (native LMS LOD0).
        // The rear end leans with it, a few centimetres inside. Sides stand 2 mm proud of the frame box.
        internal const float SlabHalfWidth = BoxHalfWidth + .002f;

        internal static Result AddSlab(TrainCar car, float rear, float rearTop, float front, bool girder = false, float? bearingZ = null, float bearingHalf = .05f)
        {
            var result = new Result();
            var body = car != null ? car.transform.Find("LocoS282A_Body") : null;
            if (body == null || !(front - rear > SlabSlope + .2f)) return result;
            foreach (int lod in new[] { 0, 1 })
            {
                var level = body.Find("Static_LOD" + lod);
                var root = level != null ? level.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) : null;
                var filter = root != null ? root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "s282a_body") : null;
                var original = filter != null ? filter.sharedMesh : null;
                if (original == null || !original.isReadable) continue;
                var copy = Slab(original, car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix, rear, rearTop, front, girder, bearingZ, bearingHalf);
                if (copy == null) continue;
                filter.sharedMesh = copy;
                result.Plates++;
                result.Add(() => { if (filter != null && filter.sharedMesh == copy) filter.sharedMesh = original; Object.Destroy(copy); });
            }
            return result;
        }

        private static Mesh Slab(Mesh source, Matrix4x4 toCar, float rear, float rearTop, float front, bool girder, float? bearingZ, float bearingHalf)
        {
            var vertices = source.vertices;
            // The frame box's side wall gives the finish (the cut keeps its rear part on every layout).
            int sample = -1;
            for (int i = 0; i < vertices.Length && sample < 0; i++)
            {
                var p = toCar.MultiplyPoint3x4(vertices[i]);
                if (Mathf.Abs(Mathf.Abs(p.x) - BoxHalfWidth) < .01f && Mathf.Abs(p.y - BoxBottom) < Tolerance) sample = i;
            }
            // Split meshes can retain unused vertices. With no added plates,
            // sample a drawn frame wall if the first corner has no material.
            if (girder && (sample < 0 || !source.triangles.Contains(sample)))
            {
                sample = -1;
                foreach (int index in source.triangles)
                {
                    var point = toCar.MultiplyPoint3x4(vertices[index]);
                    if (Mathf.Abs(Mathf.Abs(point.x) - BoxHalfWidth) >= .01f ||
                        point.y < BoxBottom - Tolerance || point.y > BoxTop + Tolerance) continue;
                    sample = index;
                    break;
                }
            }
            if (sample < 0) return null;
            int sub = -1;
            for (int s = 0; s < source.subMeshCount && sub < 0; s++) if (source.GetTriangles(s).Contains(sample)) sub = s;
            if (sub < 0) return null;

            var normals = new List<Vector3>(); source.GetNormals(normals);
            var tangents = new List<Vector4>(); source.GetTangents(tangents);
            var colors = new List<Color>(); source.GetColors(colors);
            var uvs = new List<Vector2>[4];
            for (int c = 0; c < 4; c++) { uvs[c] = new List<Vector2>(); source.GetUVs(c, uvs[c]); }
            var list = new List<Vector3>(vertices);
            var faces = new List<int>(source.GetTriangles(sub));
            var toMesh = toCar.inverse;
            var normalToMesh = toCar.transpose;
            foreach (var quad in SlabQuads(rear, rearTop, front, toMesh.MultiplyPoint3x4, n => normalToMesh.MultiplyVector(n).normalized, bearingZ, bearingHalf))
            {
                var tangent = toMesh.MultiplyVector(Mathf.Abs(quad.CarNormal.x) > .5f ? Vector3.forward : Vector3.right).normalized;
                int start = list.Count;
                foreach (var p in quad.Points)
                {
                    list.Add(p);
                    if (normals.Count > 0) normals.Add(quad.Normal);
                    if (tangents.Count > 0) tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, 1f));
                    if (colors.Count > 0) colors.Add(colors[sample]);
                }
                AddUvs(uvs, sample, quad, toCar);
                foreach (int k in quad.Order) faces.Add(start + k);
            }
            var copy = Object.Instantiate(source);
            copy.name = "Boiler slab " + source.name;
            if (list.Count > 65535) copy.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            copy.SetVertices(list);
            if (normals.Count > 0) copy.SetNormals(normals);
            if (tangents.Count > 0) copy.SetTangents(tangents);
            if (colors.Count > 0) copy.SetColors(colors);
            for (int ch = 0; ch < 4; ch++) if (uvs[ch].Count > 0) copy.SetUVs(ch, uvs[ch]);
            copy.SetTriangles(faces, sub);
            copy.RecalculateBounds();
            return copy;
        }

        internal static List<PlateQuad> SlabQuads(float rear, float rearTop, float front, Func<Vector3, Vector3> toMesh, Func<Vector3, Vector3> normalToMesh, float? bearingZ = null, float bearingHalf = .05f)
        {
            var quads = new List<PlateQuad>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 carNormal)
            {
                var points = new[] { toMesh(a), toMesh(b), toMesh(c), toMesh(d) };
                var normal = normalToMesh(carNormal);
                bool flip = Vector3.Dot(Vector3.Cross(points[1] - points[0], points[2] - points[0]), normal) < 0f;
                quads.Add(new PlateQuad { Points = points, Normal = normal, CarNormal = carNormal,
                    Order = flip ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 } });
            }
            float w = SlabHalfWidth, toe = front - SlabSlope;
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            foreach (float side in new[] { -1f, 1f })
                Quad(P(side * w, SlabBottom, rear), P(side * w, SlabTop, rearTop), P(side * w, SlabTop, front), P(side * w, SlabBottom, toe), Vector3.right * side);
            Quad(P(-w, SlabBottom, rear), P(w, SlabBottom, rear), P(w, SlabBottom, toe), P(-w, SlabBottom, toe), Vector3.down);
            Quad(P(-w, SlabTop, rearTop), P(w, SlabTop, rearTop), P(w, SlabTop, front), P(-w, SlabTop, front), Vector3.up);
            Quad(P(-w, SlabBottom, rear), P(w, SlabBottom, rear), P(w, SlabTop, rearTop), P(-w, SlabTop, rearTop),
                new Vector3(0f, rearTop - rear, SlabBottom - SlabTop).normalized);
            Quad(P(-w, SlabBottom, toe), P(w, SlabBottom, toe), P(w, SlabTop, front), P(-w, SlabTop, front),
                new Vector3(0f, -SlabSlope, SlabTop - SlabBottom).normalized);
            if (bearingZ.HasValue)
            {
                // Two short, sturdy boiler legs under the slab rest on the fixed wear plate the moving
                // front frame carries (ArticulatedFrameClipper.FitJoints), each capped by a wearing
                // shoe that is free to slide on it as the engine swings.
                float top = SlabBottom + .04f, y = ArticulatedFrameClipper.BearingPlateTop, shoe = y + .025f, z = bearingZ.Value;
                void Solid(float x0, float x1, float y0, float y1, float half)
                {
                    float a = z - half, b = z + half;
                    Quad(P(x0,y0,a), P(x1,y0,a), P(x1,y0,b), P(x0,y0,b), Vector3.down);
                    Quad(P(x0,y1,a), P(x1,y1,a), P(x1,y1,b), P(x0,y1,b), Vector3.up);
                    Quad(P(x0,y0,a), P(x0,y1,a), P(x0,y1,b), P(x0,y0,b), Vector3.left);
                    Quad(P(x1,y0,a), P(x1,y1,a), P(x1,y1,b), P(x1,y0,b), Vector3.right);
                    Quad(P(x0,y0,a), P(x0,y1,a), P(x1,y1,a), P(x1,y0,a), Vector3.back);
                    Quad(P(x0,y0,b), P(x0,y1,b), P(x1,y1,b), P(x1,y0,b), Vector3.forward);
                }
                foreach (float s in new[] { -1f, 1f })
                {
                    Solid(Math.Min(s * .155f, s * .33f), Math.Max(s * .155f, s * .33f), y, shoe, .09f);
                    Solid(Math.Min(s * .175f, s * .31f), Math.Max(s * .175f, s * .31f), shoe, top, .065f);
                }
            }
            return quads;
        }

        private static Mesh Cut(Mesh source, Matrix4x4 toCar, float cutZ, IList<(float Rear, float Front)> plateSpans, bool trapezoids, out int plates)
        {
            plates = 0;
            if (!source.isReadable) return null;
            var vertices = source.vertices;
            int n = vertices.Length;
            var car = new Vector3[n];
            for (int i = 0; i < n; i++) car[i] = toCar.MultiplyPoint3x4(vertices[i]);

            // Islands: triangles joined by shared indices or welded positions.
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var triangles = new int[source.subMeshCount][];
            for (int s = 0; s < triangles.Length; s++)
            {
                triangles[s] = source.GetTriangles(s);
                for (int i = 0; i + 2 < triangles[s].Length; i += 3) { Union(triangles[s][i], triangles[s][i + 1]); Union(triangles[s][i], triangles[s][i + 2]); }
            }
            var welded = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < n; i++)
            {
                var key = Vector3Int.RoundToInt(vertices[i] * 10000f);
                if (welded.TryGetValue(key, out int other)) Union(i, other); else welded.Add(key, i);
            }
            var min = new Dictionary<int, Vector3>(); var max = new Dictionary<int, Vector3>();
            for (int i = 0; i < n; i++)
            {
                int r = Find(i);
                min[r] = min.TryGetValue(r, out var lo) ? Vector3.Min(lo, car[i]) : car[i];
                max[r] = max.TryGetValue(r, out var hi) ? Vector3.Max(hi, car[i]) : car[i];
            }
            // The box front may sit ahead of its stock station: the Fat Fellow carries its front end forward
            // (pilot and running gear advanced), so only a lower bound on the front is safe; x/y fix the island.
            var boxes = min.Keys.Where(r =>
                Mathf.Abs(min[r].x + BoxHalfWidth) < Tolerance && Mathf.Abs(max[r].x - BoxHalfWidth) < Tolerance &&
                Mathf.Abs(min[r].y - BoxBottom) < Tolerance && Mathf.Abs(max[r].y - BoxTop) < Tolerance &&
                max[r].z > BoxFront - .2f && min[r].z < cutZ - .5f).ToList();
            if (boxes.Count != 1 || !(cutZ < max[boxes[0]].z - .05f)) return null;
            int box = boxes[0];
            int sub = Array.FindIndex(triangles, t => t.Length > 0 && Find(t[0]) == box);
            if (sub < 0) for (int s = 0; s < triangles.Length && sub < 0; s++) if (triangles[s].Any(i => Find(i) == box)) sub = s;
            if (sub < 0) return null;

            // Shorten: every box vertex ahead of the cut moves back onto it. The front faces
            // (+z) then tile the full section at the cut; side, top and step faces collapse.
            var toMesh = toCar.inverse;
            for (int i = 0; i < n; i++)
                if (Find(i) == box && car[i].z > cutZ) vertices[i] = toMesh.MultiplyPoint3x4(new Vector3(car[i].x, car[i].y, cutZ));

            var copy = Object.Instantiate(source);
            copy.name = "Three-cylinder " + source.name;
            var normals = new List<Vector3>(); source.GetNormals(normals);
            var tangents = new List<Vector4>(); source.GetTangents(tangents);
            var colors = new List<Color>(); source.GetColors(colors);
            var uvs = new List<Vector2>[4];
            for (int c = 0; c < 4; c++) { uvs[c] = new List<Vector2>(); source.GetUVs(c, uvs[c]); }
            var list = new List<Vector3>(vertices);
            var faces = new List<int>(triangles[sub]);

            // Plates take the finish of the box's own side wall behind the cut.
            int sample = -1;
            for (int i = 0; i < n && sample < 0; i++)
                if (Find(i) == box && car[i].z < cutZ - .1f && Mathf.Abs(car[i].x) > BoxHalfWidth - .01f && car[i].y < 1.6f) sample = i;
            if (sample < 0) for (int i = 0; i < n && sample < 0; i++) if (Find(i) == box) sample = i;
            var shapes = new List<(float Rear, float Front, float HeadInset)>();
            foreach (var span in plateSpans)
            {
                float spanRear = Mathf.Max(cutZ, span.Rear), spanFront = Mathf.Min(span.Front, max[box].z);
                if (!(spanFront > spanRear + .1f)) continue;
                if (trapezoids) shapes.AddRange(Supports(spanRear, spanFront)); else shapes.Add((spanRear, spanFront, 0f));
            }
            foreach (var (rear, front, headInset) in shapes)
            {
                plates += 2;
                // Normals take the inverse transpose of the mesh-to-car matrix: toCar transposed.
                var normalToMesh = toCar.transpose;
                foreach (var quad in PlateQuads(rear, front, toMesh.MultiplyPoint3x4, n => normalToMesh.MultiplyVector(n).normalized, headInset))
                {
                    var tangentDirection = toMesh.MultiplyVector(Mathf.Abs(quad.CarNormal.x) > .5f ? Vector3.forward : Vector3.right).normalized;
                    int start = list.Count;
                    foreach (var p in quad.Points)
                    {
                        list.Add(p);
                        if (normals.Count > 0) normals.Add(quad.Normal);
                        if (tangents.Count > 0) tangents.Add(new Vector4(tangentDirection.x, tangentDirection.y, tangentDirection.z, 1f));
                        if (colors.Count > 0) colors.Add(colors[sample]);
                    }
                    AddUvs(uvs, sample, quad, toCar);
                    foreach (int k in quad.Order) faces.Add(start + k);
                }
            }

            if (list.Count > 65535) copy.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            copy.SetVertices(list);
            if (normals.Count > 0) copy.SetNormals(normals);
            if (tangents.Count > 0) copy.SetTangents(tangents);
            if (colors.Count > 0) copy.SetColors(colors);
            for (int ch = 0; ch < 4; ch++) if (uvs[ch].Count > 0) copy.SetUVs(ch, uvs[ch]);
            copy.SetTriangles(faces, sub);
            copy.RecalculateBounds();
            return copy;
        }
        internal struct PlateQuad { internal Vector3[] Points; internal Vector3 Normal, CarNormal; internal int[] Order; }

        // James, 16 Dec 2026: a new quad's texture is plate steel from the body atlas (S282Atlas) on
        // channel 0, laid out in car metres; any other channel keeps the sampled finish's.
        private static void AddUvs(List<Vector2>[] uvs, int sample, PlateQuad quad, Matrix4x4 toCar)
        {
            var atlas = S282Atlas.Steel(quad.Points.Select(p => toCar.MultiplyPoint3x4(p)).ToList(), quad.CarNormal);
            for (int ch = 0; ch < 4; ch++)
                if (uvs[ch].Count > 0)
                    for (int k = 0; k < quad.Points.Length; k++) uvs[ch].Add(ch == 0 ? atlas[k] : uvs[ch][sample]);
        }

        // The two boiler support plates as quads in mesh space, each wound so Unity draws the side
        // its outward normal faces: Cross(b - a, c - a) along the mesh-space normal (Unity keeps that
        // rule under a mirrored transform). Pure, for the three-cylinder fixture.
        // headInset draws the top edge in from both ends (trapezoid supports); 0 is a plain plate.
        internal static List<PlateQuad> PlateQuads(float cutZ, float front, Func<Vector3, Vector3> toMesh, Func<Vector3, Vector3> normalToMesh, float headInset = 0f)
        {
            var quads = new List<PlateQuad>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 carNormal)
            {
                var points = new[] { toMesh(a), toMesh(b), toMesh(c), toMesh(d) };
                var normal = normalToMesh(carNormal);
                bool flip = Vector3.Dot(Vector3.Cross(points[1] - points[0], points[2] - points[0]), normal) < 0f;
                quads.Add(new PlateQuad { Points = points, Normal = normal, CarNormal = carNormal,
                    Order = flip ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 } });
            }
            float headRear = cutZ + headInset, headFront = front - headInset;
            // Outward normals of the end faces, which lean with the inset.
            float height = PlateTop - PlateBottom;
            var forwardFace = new Vector3(0f, headInset, height).normalized;
            var rearFace = new Vector3(0f, headInset, -height).normalized;
            foreach (float side in new[] { -1f, 1f })
            {
                float outer = side * BoxHalfWidth, inner = side * (BoxHalfWidth - PlateThickness);
                Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
                // outer, inner, top, front and rear faces (the bottom stands on the frame)
                Quad(P(outer, PlateBottom, cutZ), P(outer, PlateTop, headRear), P(outer, PlateTop, headFront), P(outer, PlateBottom, front), Vector3.right * side);
                Quad(P(inner, PlateBottom, cutZ), P(inner, PlateTop, headRear), P(inner, PlateTop, headFront), P(inner, PlateBottom, front), Vector3.left * side);
                Quad(P(inner, PlateTop, headRear), P(outer, PlateTop, headRear), P(outer, PlateTop, headFront), P(inner, PlateTop, headFront), Vector3.up);
                Quad(P(inner, PlateBottom, front), P(outer, PlateBottom, front), P(outer, PlateTop, headFront), P(inner, PlateTop, headFront), forwardFace);
                Quad(P(inner, PlateBottom, cutZ), P(outer, PlateBottom, cutZ), P(outer, PlateTop, headRear), P(inner, PlateTop, headRear), rearFace);
            }
            return quads;
        }
    }
}
#endif
