#if B99_ALL_STANDARD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // James's side-tank outline (29 Dec 2026), measured from his marked-up pictures in car metres: z along the
    // locomotive, y above the rail. The second picture took the two steps out of the front underside. The outer leg follows it in full; the inner half stays above the coupling rods between
    // the drivers and reaches in to the boiler, leaving a slot for the reach rod and a recess for the reversing levers (31 Dec 2026).
    internal static class TankShape
    {
        internal const float Rear = .542f, Front = 6.89f, Outside = 1.49f, Inside = .865f, Face = 1.503f;
        // Inboard edge, inside the boiler skin (|x| .62 at y 2.0, .84 at y 2.65).
        internal const float Seat = .60f;

        private static Vector2[] Line(params float[] zy) => Enumerable.Range(0, zy.Length / 2).Select(i => new Vector2(zy[2 * i], zy[2 * i + 1])).ToArray();

        // One engine's tank: the outline seen from the side, and the closed boxes across it that go round its motion.
        internal sealed class Outline
        {
            internal readonly Vector2[] Bottom;
            internal readonly (float In, float Out, Vector2[] Floor, Vector2[] Roof)[] Boxes;
            internal Outline(Vector2[] bottom, params (float, float, Vector2[], Vector2[])[] boxes) { Bottom = bottom; Boxes = boxes; }
        }

        internal static readonly Vector2[] Top = { new Vector2(Rear, 2.59f), new Vector2(.775f, 2.81f), new Vector2(Front, 2.68f) };
        private const float Rods = 1.764f, Leg = 1.22f, Levers = 6.44f, LeverRoof = 2.42f;
        private static readonly Vector2[] Adriatic = Line(Rear, 1.245f, 1.797f, 1.245f, 2.50f, Rods, 3.65f, Rods, 3.89f, 1.378f, 4.42f, 1.378f,
            4.61f, Rods, 5.032f, Rods, 6.337f, 1.856f, Front, 1.856f);
        internal static readonly Outline TankEngine = new Outline(Adriatic,
            (Leg, Outside, Adriatic, Top),
            (Inside, Leg, Adriatic.Take(3).Concat(Line(5.032f, Rods, 6.337f, 1.856f, Levers, 1.856f)).ToArray(), Top),
            // The reversing levers swing between here and the front, up to y 2.39.
            (Inside, Leg, Line(Levers, LeverRoof, Front, LeverRoof), Top),
            // Over and under the reach rod (|x| .82 to .84) through its whole travel, 20 mm clear. The lower one closes the
            // front, where the boiler curves away.
            (Seat, Inside, Line(Rear, 2.04f, Front, LeverRoof), Top),
            (Seat, Inside, Line(5.27f, 1.92f, Levers, 1.92f), Line(5.27f, 2.10f, Levers, 2.165f)));

        // The 2-8-2T Mikado Tank (James's red line, 31 Dec 2026): flat 1.516 above the rail, clear of the smaller drivers, with
        // the front corner cut off. Its motion is lower: the lifting-arm shelf (|x| to 1.277, y 1.40 to 1.70) starts at z 5.74,
        // the levers swing from z 6.7 up to y 1.97, and the reach rod runs level between y 1.83 and 1.97.
        private const float Flat = 1.516f, Shelf = 5.70f, ShelfRoof = 1.74f, MikadoLeg = 1.29f, MikadoLevers = 6.60f, OverMikadoRod = 2.00f;
        private static readonly Vector2[] Straight = Line(Rear, Flat, 6.53f, Flat, Front, 1.88f);
        internal static readonly Outline MikadoTank = new Outline(Straight,
            (MikadoLeg, Outside, Straight, Top),
            (Inside, MikadoLeg, Line(Rear, Flat, Shelf, Flat, Shelf, ShelfRoof, MikadoLevers, ShelfRoof), Top),
            (Inside, MikadoLeg, Line(MikadoLevers, OverMikadoRod, Front, OverMikadoRod), Top),
            (Seat, Inside, Line(Rear, OverMikadoRod, Front, OverMikadoRod), Top),
            (Seat, Inside, Line(Rear, ShelfRoof, MikadoLevers, ShelfRoof), Line(Rear, 1.80f, MikadoLevers, 1.80f)));

        internal static Outline Of(int id) => id == (int)WheelArrangementType.s282T ? MikadoTank : TankEngine;

        // Sheet joints; the rearmost is the one James drew, where the deep rear well ends.
        internal static readonly float[] Seams = { 1.797f, 3.495f, 5.193f };

        internal static float Height(Vector2[] line, float z)
        {
            for (int i = 1; i < line.Length; i++)
                if (z <= line[i].x && line[i].x > line[i - 1].x)
                    return Mathf.Lerp(line[i - 1].y, line[i].y, (z - line[i - 1].x) / (line[i].x - line[i - 1].x));
            return line[line.Length - 1].y;
        }

        internal sealed class Sheet
        {
            internal readonly List<Vector3> Points = new List<Vector3>();
            internal readonly List<Vector2> Coords = new List<Vector2>();
            internal readonly List<int> Faces = new List<int>();
            private readonly System.Func<Vector3, Vector3, Vector3, Vector2> uv;
            internal Sheet(System.Func<Vector3, Vector3, Vector3, Vector2> uv) { this.uv = uv; }
            // One flat convex face, wound to look along its outward normal.
            internal void Add(Vector3 outward, params Vector3[] p)
            {
                if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), outward) < 0f) System.Array.Reverse(p);
                int start = Points.Count;
                var centre = p.Aggregate(Vector3.zero, (sum, v) => sum + v) / p.Length;
                foreach (var v in p) { Points.Add(v); Coords.Add(uv(v, outward, centre)); }
                for (int i = 2; i < p.Length; i++) { Faces.Add(start); Faces.Add(start + i - 1); Faces.Add(start + i); }
            }
            internal Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(Points); mesh.SetUVs(0, Coords); mesh.SetTriangles(Faces, 0);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                return mesh;
            }
        }

        // A closed box section between two lines of the side view, from x0 (inboard) to x1 (outboard).
        private static void Prism(Sheet sheet, float s, float x0, float x1, Vector2[] floor, Vector2[] roof, params float[] cuts)
        {
            Vector3 P(float x, Vector2 q) => new Vector3(s * x, q.y, q.x);
            float start = floor[0].x, end = floor[floor.Length - 1].x;
            var stations = floor.Concat(roof).Select(q => q.x).Concat(cuts).Where(z => z >= start && z <= end).Distinct().OrderBy(z => z).ToArray();
            // Heights just inside each slice, so an upright step belongs to the correct side.
            Vector2 At(Vector2[] line, float z, float mid)
            {
                for (int i = 1; i < line.Length; i++)
                    if (mid > line[i - 1].x && mid < line[i].x)
                        return new Vector2(z, Mathf.LerpUnclamped(line[i - 1].y, line[i].y, (z - line[i - 1].x) / (line[i].x - line[i - 1].x)));
                return new Vector2(z, line[line.Length - 1].y);
            }
            for (int i = 1; i < stations.Length; i++)
            {
                float a = stations[i - 1], b = stations[i], mid = (a + b) * .5f;
                Vector2 fa = At(floor, a, mid), fb = At(floor, b, mid), ra = At(roof, a, mid), rb = At(roof, b, mid);
                sheet.Add(Vector3.right * s, P(x1, fa), P(x1, fb), P(x1, rb), P(x1, ra));
                sheet.Add(Vector3.left * s, P(x0, fa), P(x0, fb), P(x0, rb), P(x0, ra));
                sheet.Add(Vector3.down, P(x0, fa), P(x0, fb), P(x1, fb), P(x1, fa));
                sheet.Add(Vector3.up, P(x0, ra), P(x0, rb), P(x1, rb), P(x1, ra));
            }
            for (int i = 1; i < floor.Length; i++)
                if (floor[i].x == floor[i - 1].x)
                    sheet.Add(floor[i].y > floor[i - 1].y ? Vector3.forward : Vector3.back,
                        P(x0, floor[i - 1]), P(x0, floor[i]), P(x1, floor[i]), P(x1, floor[i - 1]));
            foreach (float z in new[] { start, end })
            {
                float f = z == start ? floor[0].y : floor[floor.Length - 1].y, r = Height(roof, z);
                sheet.Add(z == start ? Vector3.back : Vector3.forward, P(x0, new Vector2(z, f)), P(x0, new Vector2(z, r)), P(x1, new Vector2(z, r)), P(x1, new Vector2(z, f)));
            }
        }

        internal static void Body(Sheet sheet, float s, Outline shape)
        {
            foreach (var box in shape.Boxes) Prism(sheet, s, box.In, box.Out, box.Floor, box.Roof, Seams);
        }

        // Angle-iron edging mitred round the whole outline, and a cover strip on each joint.
        internal static void Edging(Sheet sheet, float s, Outline shape)
        {
            var Bottom = shape.Bottom;
            const float width = .045f;
            var line = Bottom.Concat(Top.Reverse()).ToArray();
            int n = line.Length;
            var inner = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (line[i] - line[(i + n - 1) % n]).normalized, b = (line[(i + 1) % n] - line[i]).normalized;
                Vector2 na = new Vector2(-a.y, a.x), nb = new Vector2(-b.y, b.x);
                inner[i] = line[i] + (na + nb) * (width / (1f + Vector2.Dot(na, nb)));
            }
            Vector3 P(float x, Vector2 q) => new Vector3(s * x, q.y, q.x);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 d = (line[j] - line[i]).normalized;
                var away = new Vector3(0f, -d.x, d.y);
                sheet.Add(Vector3.right * s, P(Face, line[i]), P(Face, line[j]), P(Face, inner[j]), P(Face, inner[i]));
                sheet.Add(away, P(Outside, line[i]), P(Outside, line[j]), P(Face, line[j]), P(Face, line[i]));
                sheet.Add(-away, P(Outside, inner[i]), P(Outside, inner[j]), P(Face, inner[j]), P(Face, inner[i]));
            }
            foreach (float z in Seams)
            {
                float x = Face - .002f, y0 = Height(Bottom, z) + width, y1 = Height(Top, z) - width;
                Vector2 a = new Vector2(z - .0225f, y0), b = new Vector2(z + .0225f, y0), c = new Vector2(z + .0225f, y1), d = new Vector2(z - .0225f, y1);
                sheet.Add(Vector3.right * s, P(x, a), P(x, b), P(x, c), P(x, d));
                sheet.Add(Vector3.back, P(Outside, a), P(x, a), P(x, d), P(Outside, d));
                sheet.Add(Vector3.forward, P(Outside, b), P(x, b), P(x, c), P(Outside, c));
            }
            // Top plate, lapped over the outer edge and inboard towards the boiler.
            for (int i = 1; i < Top.Length; i++)
            {
                Vector2 a = Top[i - 1], b = Top[i];
                var up = new Vector2(0f, .014f);
                sheet.Add(Vector3.up, P(.915f, a + up), P(.915f, b + up), P(Face + .012f, b + up), P(Face + .012f, a + up));
                sheet.Add(Vector3.down, P(.915f, a), P(.915f, b), P(.975f, b), P(.975f, a));
                sheet.Add(Vector3.down, P(Face, a), P(Face, b), P(Face + .012f, b), P(Face + .012f, a));
                sheet.Add(Vector3.left * s, P(.915f, a), P(.915f, b), P(.915f, b + up), P(.915f, a + up));
                sheet.Add(Vector3.right * s, P(Face + .012f, a), P(Face + .012f, b), P(Face + .012f, b + up), P(Face + .012f, a + up));
            }
            Vector2 end = Top[Top.Length - 1];
            sheet.Add(Vector3.forward, P(.915f, end), P(.915f, end + new Vector2(0f, .014f)), P(Face + .012f, end + new Vector2(0f, .014f)), P(Face + .012f, end));
        }

        // Only the length of a flat-sided part ahead of (car) z survives: the running boards beyond the tanks.
        internal static void Ahead(Mesh mesh, Matrix4x4 toCar, float z, System.Func<Vector3, bool> subject)
        {
            var v = new List<Vector3>(); mesh.GetVertices(v);
            var n = new List<Vector3>(); mesh.GetNormals(n);
            var uv = new List<Vector2>(); mesh.GetUVs(0, uv);
            var tan = new List<Vector4>(); mesh.GetTangents(tan);
            bool hasN = n.Count == v.Count, hasUv = uv.Count == v.Count, hasT = tan.Count == v.Count;
            var car = v.Select(p => toCar.MultiplyPoint3x4(p)).ToList();
            int Cut(int a, int b)
            {
                float f = (z - car[a].z) / (car[b].z - car[a].z);
                v.Add(Vector3.Lerp(v[a], v[b], f)); car.Add(Vector3.Lerp(car[a], car[b], f));
                if (hasN) n.Add(Vector3.Lerp(n[a], n[b], f).normalized);
                if (hasUv) uv.Add(Vector2.Lerp(uv[a], uv[b], f));
                if (hasT) tan.Add(tan[a]);
                return v.Count - 1;
            }
            var all = new List<int>[mesh.subMeshCount];
            for (int s = 0; s < all.Length; s++)
            {
                var t = mesh.GetTriangles(s); var kept = all[s] = new List<int>();
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    if (!subject(car[t[i]]) || !subject(car[t[i + 1]]) || !subject(car[t[i + 2]]))
                    { kept.Add(t[i]); kept.Add(t[i + 1]); kept.Add(t[i + 2]); continue; }
                    var ring = new List<int>();
                    for (int k = 0; k < 3; k++)
                    {
                        int a = t[i + k], b = t[i + (k + 1) % 3];
                        if (car[a].z >= z) ring.Add(a);
                        if (car[a].z >= z != car[b].z >= z) ring.Add(Cut(a, b));
                    }
                    for (int k = 2; k < ring.Count; k++) { kept.Add(ring[0]); kept.Add(ring[k - 1]); kept.Add(ring[k]); }
                }
            }
            if (v.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            if (hasN) mesh.SetNormals(n);
            if (hasUv) mesh.SetUVs(0, uv);
            if (hasT) mesh.SetTangents(tan);
            for (int s = 0; s < all.Length; s++) mesh.SetTriangles(all[s], s);
            mesh.RecalculateBounds();
        }
        // The boards' walking surface and its brackets, in either contact mesh or the split part.
        internal static bool Board(Vector3 p)
        {
            float x = Mathf.Abs(p.x);
            return x >= .60f && x <= 1.19f && p.y >= 1.98f && p.y <= 2.26f && p.z >= .3f && p.z <= 11.2f;
        }
    }
}
#endif
