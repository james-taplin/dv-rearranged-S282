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
    }
}
#endif
