#if B99_ALL_STANDARD
using System.Collections.Generic;
using UnityEngine;

namespace RearrangedS282
{
    // James, 16 Dec 2026: new solids and pipes on the split body take their texture from proper places
    // in the LocoS282A_Body atlas (2048 square, used by every body LOD and the LMS split parts)
    // instead of one sampled texel. Measured on the B99 body (s282_locomotive_body, resources.assets;
    // car z = mesh z + 4.88):
    // - Plate: the clean middle of the frame saddle plate (car x .219, z9.684..10.505, y.852..1.801),
    //   mapped u .4949..5298 along z and v .4309..4709 up y, PlatePerMetre. Plain weathered dark steel.
    // - Pipe: the strip every native air pipe wraps (the pump-to-left-tank pipe v .4619..4856, the
    //   delivery low run v .488..5249): its eight sides across u .9805..9868, along v at PipePerMetre.
    // A face larger than the artwork is squeezed onto it rather than repeated, so no vertex, and no
    // blend between vertices, falls outside the rectangle into a neighbouring island.
    internal static class S282Atlas
    {
        internal static readonly Rect Plate = Rect.MinMaxRect(.4985f, .4365f, .5255f, .4655f);
        internal const float PlatePerMetre = .0424f;
        internal static readonly Rect Pipe = Rect.MinMaxRect(.9805f, .4625f, .9868f, .5245f);
        internal const float PipePerMetre = .039f;

        // A flat steel face (corners in any metre frame, its normal in the same frame): projected on
        // the two axes across its main direction, at the plate's density where it fits.
        internal static Vector2[] Steel(IList<Vector3> corners, Vector3 normal)
        {
            var n = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
            Vector3 ua, ub;
            if (n.x >= n.y && n.x >= n.z) { ua = Vector3.forward; ub = Vector3.up; }
            else if (n.y >= n.z) { ua = Vector3.forward; ub = Vector3.right; }
            else { ua = Vector3.right; ub = Vector3.up; }
            float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
            foreach (var p in corners)
            {
                float a = Vector3.Dot(p, ua), b = Vector3.Dot(p, ub);
                minA = Mathf.Min(minA, a); maxA = Mathf.Max(maxA, a); minB = Mathf.Min(minB, b); maxB = Mathf.Max(maxB, b);
            }
            float sa = Mathf.Min(PlatePerMetre, Plate.width / Mathf.Max(maxA - minA, 1e-4f));
            float sb = Mathf.Min(PlatePerMetre, Plate.height / Mathf.Max(maxB - minB, 1e-4f));
            // Where the face is smaller than the plate, start at a place fixed by where it is, so
            // neighbouring faces do not all show the same patch.
            float offA = (Plate.width - (maxA - minA) * sa) * Mathf.Repeat(minA * 3.1f + minB * 1.7f, 1f);
            float offB = (Plate.height - (maxB - minB) * sb) * Mathf.Repeat(minB * 2.3f + minA * 1.3f, 1f);
            var uv = new Vector2[corners.Count];
            for (int i = 0; i < uv.Length; i++)
                uv[i] = new Vector2(Plate.xMin + offA + (Vector3.Dot(corners[i], ua) - minA) * sa,
                    Plate.yMin + offB + (Vector3.Dot(corners[i], ub) - minB) * sb);
            return uv;
        }

        // A point on a round pipe: around 0..1 from its seam, along metres of a run length long. The
        // strip covers half the circumference, mirrored, so the ring closes without a seam vertex.
        internal static Vector2 PipeAt(float around, float along, float length)
        {
            float t = Mathf.Repeat(2f * around, 2f);
            if (t > 1f) t = 2f - t;
            float s = Mathf.Min(PipePerMetre, Pipe.height / Mathf.Max(length, 1e-4f));
            return new Vector2(Pipe.xMin + Pipe.width * t, Pipe.yMin + Mathf.Clamp(along * s, 0f, Pipe.height));
        }
    }
}
#endif
