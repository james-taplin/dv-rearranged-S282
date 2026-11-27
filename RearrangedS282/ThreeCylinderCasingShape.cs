#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    // Three-cylinder layouts, step 6 (27 Nov 2026): remodelled outside casings.
    // Presentation in the prepared native casing frame (the same frame as
    // CylinderCasingShape), applied before any arrangement normalization.
    //
    // Measured native casing (evidence/cylinder-casing-tests/native-casings.json,
    // LOD0 right): the barrel is a true cylinder of radius .342 about the piston
    // axis (|x| 1.0874, y .7129), z8.84..10.22, with end rings at .318; the valve
    // chest stands above it to y1.70 and the drain bracket hangs below to y.274.
    //
    // Three cylinders of the same total area need sqrt(2/3) of the stock bore.
    // The barrel shrinks radially by that factor about the piston axis; anything
    // outside the barrel surface (drain bracket, cock bosses, flanges) moves in
    // by the same distance so it stays on the surface. The valve chest, its
    // steam-pipe socket and the casing length (the stroke) are unchanged: the
    // correction fades out between y1.02 and 1.30, as CylinderCasingShape does.
    // The casing then records this bore scale for CylinderCalibration (3.x sizes
    // bores from the visible casings), so the engine conversion keeps the area
    // by geometry and ThreeCylinderEngine.Apply must not scale the bore again.
    internal static class ThreeCylinderCasingShape
    {
        internal static readonly float BoreScale = (float)Math.Sqrt(2d / 3d);
        internal const float BarrelX = 1.0874181f, BarrelY = CylinderCasingShape.NativePistonY, BarrelRadius = .342f;
        internal const float ChestFromY = 1.02f, ChestToY = 1.30f;
        internal const float NativeFrontZ = 10.220049f;              // drawn casing front face (LOD0)
        // Beyond the barrel surface: the drain bracket (to .10) moves fully; the
        // cock manifold under the frames (.30-.45 beyond, |x| .2-.5) stays put and
        // only its pipe ends at the barrel bottom follow.
        internal const float OffsetFromR = .12f, OffsetToR = .26f;

        internal static float Weight(float y) => 1f - Smooth(ChestFromY, ChestToY, y);

        internal static Vector3 Outside(Vector3 point, float factor)
        {
            if (!(factor > 0f) || factor > 1f || float.IsNaN(factor)) throw new ArgumentOutOfRangeException(nameof(factor));
            if (float.IsNaN(point.x) || float.IsInfinity(point.x) || float.IsNaN(point.y) || float.IsInfinity(point.y) ||
                float.IsNaN(point.z) || float.IsInfinity(point.z)) throw new ArgumentOutOfRangeException(nameof(point));
            float w = Weight(point.y);
            if (w <= 0f || factor == 1f) return point;
            float side = point.x < 0f ? -1f : 1f;
            float dx = Math.Abs(point.x) - BarrelX, dy = point.y - BarrelY;
            float r = (float)Math.Sqrt(dx * dx + dy * dy);
            if (r < 1e-6f) return point;
            // Inside the barrel: scale. Just outside it: move in by the barrel's change,
            // fading out by OffsetToR so the cock manifold under the locomotive is
            // not pulled towards either barrel.
            float target = r <= BarrelRadius ? r * factor
                : r - BarrelRadius * (1f - factor) * (1f - Smooth(BarrelRadius + OffsetFromR, BarrelRadius + OffsetToR, r));
            float k = 1f + (target / r - 1f) * w;
            return new Vector3(side * (BarrelX + dx * k), BarrelY + dy * k, point.z);
        }

        internal static Vector3 Outside(Vector3 point) => Outside(point, BoreScale);

        private static float Smooth(float from, float to, float value)
        {
            float t = Math.Max(0f, Math.Min(1f, (value - from) / (to - from)));
            return t * t * (3f - 2f * t);
        }
    }
}
#endif
