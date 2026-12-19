#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using UnityEngine;

namespace RearrangedS282
{
    internal static class StirlingFirebox
    {
        // The upper rim overlaps the round boiler wrapper and tucks behind the
        // cab front. The lower hopper is inboard of the frames and above the
        // rear carrying axle. Both Singles share these car-space datums.
        internal static ThreeCylinderParts.Part Shape()
        {
            var part = new ThreeCylinderParts.Part(ThreeCylinderParts.Finish.Frame);
            var rings = new[]
            {
                Ring(1.33f, 2.90f, 3.78f, .32f),
                Ring(1.91f, 2.73f, 4.40f, .44f),
                Ring(2.35f, 2.73f, 4.84f, .48f)
            };
            var uv0 = new Vector2(0f, 0f);
            var uv1 = new Vector2(1f, 0f);
            var uv2 = new Vector2(1f, 1f);
            var uv3 = new Vector2(0f, 1f);
            for (int band = 1; band < rings.Length; band++)
            {
                var lower = rings[band - 1];
                var upper = rings[band];
                for (int i = 0; i < lower.Length; i++)
                {
                    int j = (i + 1) % lower.Length;
                    part.Quad(part.Add(lower[i], uv0), part.Add(upper[i], uv3),
                        part.Add(upper[j], uv2), part.Add(lower[j], uv1));
                }
            }
            Cap(rings[0], false);
            Cap(rings[rings.Length - 1], true);
            return part.Outward();

            void Cap(Vector3[] ring, bool reverse)
            {
                int start = part.Vertices.Count;
                foreach (var p in ring)
                    part.Add(p, new Vector2(p.x + .5f, (p.z - 2.7f) / 2.2f));
                for (int i = 1; i < ring.Length - 1; i++)
                    part.Tri(start, start + (reverse ? i + 1 : i), start + (reverse ? i : i + 1));
            }
        }

        private static Vector3[] Ring(float y, float rear, float front, float width)
        {
            const float corner = .075f;
            return new[]
            {
                new Vector3(-width + corner, y, rear), new Vector3(width - corner, y, rear),
                new Vector3(width, y, rear + corner), new Vector3(width, y, front - corner),
                new Vector3(width - corner, y, front), new Vector3(-width + corner, y, front),
                new Vector3(-width, y, front - corner), new Vector3(-width, y, rear + corner)
            };
        }

        // The drawn casing. Its sides and floor run back inside the backhead and it has no rear
        // wall or lid: seen from the fire door, those would stand across the inner firebox.
        internal static ThreeCylinderParts.Part VisibleShape()
        {
            var part = new ThreeCylinderParts.Part(ThreeCylinderParts.Finish.Frame);
            var rings = new Vector3[Levels.Length][];
            for (int i = 0; i < rings.Length; i++) rings[i] = OpenRing(Levels[i].y, Levels[i].z, Levels[i].x);
            for (int band = 1; band < rings.Length; band++)
                for (int i = 0; i + 1 < rings[band].Length; i++)
                    part.Quad(part.Add(rings[band - 1][i], new Vector2(0f, 0f)), part.Add(rings[band][i], new Vector2(0f, 1f)),
                        part.Add(rings[band][i + 1], new Vector2(1f, 1f)), part.Add(rings[band - 1][i + 1], new Vector2(1f, 0f)));
            int floor = part.Vertices.Count;
            foreach (var p in rings[0]) part.Add(p, new Vector2(p.x + .5f, (p.z - BackheadZ) / 2.7f));
            for (int i = 1; i + 1 < rings[0].Length; i++) part.Tri(floor, floor + i + 1, floor + i);
            // An open shell has no signed volume to orient it by: face each triangle away from its middle.
            var middle = new Vector3(0f, 1.85f, 3.3f);
            for (int i = 0; i < part.Triangles.Count; i += 3)
            {
                Vector3 a = part.Vertices[part.Triangles[i]], b = part.Vertices[part.Triangles[i + 1]], c = part.Vertices[part.Triangles[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - middle) >= 0f) continue;
                int t = part.Triangles[i + 1]; part.Triangles[i + 1] = part.Triangles[i + 2]; part.Triangles[i + 2] = t;
            }
            return part;
        }

        private const float BackheadZ = 2.24f, Corner = .075f;
        // Half width, height and front z of the drawn casing at each level. The rim runs on to the end
        // of the opening in the boiler underside (the contact shape stops at 4.84).
        private static readonly Vector3[] Levels =
        {
            new Vector3(.32f, 1.33f, 3.78f), new Vector3(.44f, 1.91f, 4.40f), new Vector3(.48f, 2.35f, 5.16f)
        };

        private static Vector3[] OpenRing(float y, float front, float width) => new[]
        {
            new Vector3(-width, y, BackheadZ), new Vector3(-width, y, front - Corner), new Vector3(-width + Corner, y, front),
            new Vector3(width - Corner, y, front), new Vector3(width, y, front - Corner), new Vector3(width, y, BackheadZ)
        };

        // The native chamber is wider, longer and over a metre deeper than this casing. Returns the
        // car-space place of one of its points: the grate raised above the casing floor, then the
        // walls kept inside the casing, or inside the narrowed boiler above its rim.
        internal static Vector3 FitChamberPoint(Vector3 p)
        {
            const float shoulder = 1.62f, stockFloor = .15548f, floor = 1.36f, rim = 2.35f;
            if (p.y < shoulder) p.y = shoulder + (p.y - shoulder) * (shoulder - floor) / (shoulder - stockFloor);
            if (p.y < rim)
            {
                // The throat edge and the foot of the tube plate, where the chamber enters the boiler.
                if (p.z > 5f) return new Vector3(Mathf.Sign(p.x) * .40f, 2.30f, p.z);
                if (p.z > 4.5f) return new Vector3(Mathf.Sign(p.x) * .45f, 2.30f, 4.68f);
                var a = p.y < Levels[1].y ? Levels[0] : Levels[1];
                var b = p.y < Levels[1].y ? Levels[1] : Levels[2];
                var level = Vector3.Lerp(a, b, Mathf.InverseLerp(a.y, b.y, p.y));
                p.x = Mathf.Clamp(p.x, -level.x + .02f, level.x - .02f);
                p.z = Mathf.Min(p.z, level.z - .10f);
            }
            else if (p.z > 3.8f)
            {
                var radial = new Vector2(p.x, p.y - 2.6096185f);
                if (radial.magnitude > .62f) { radial = radial.normalized * .62f; p.x = radial.x; p.y = 2.6096185f + radial.y; }
            }
            return p;
        }
    }
}
#endif
