#if B99_TURBINE_TRIAL
using UnityEngine;

namespace RearrangedS282
{
    // Native car space, before the longitudinal body stretch. The cab-side
    // join stays at its original radius; the main barrel gains 150 mm diameter.
    internal static class WideBoilerBarrel
    {
        internal const float AxisY = 2.607f;
        internal const float RadialGrowth = .075f;
        internal const float RearJoinZ = .950f;
        internal const float FullRadiusZ = 2.680f;
        internal static readonly float[] TaperStations =
            { RearJoinZ, 1.30f, 1.65f, 2f, 2.35f, FullRadiusZ };

        // The shell is one island in each measured LMS split body, the fused
        // LOD2 and the B99 player/item shells. Their attached details differ.
        internal static bool IsShell(Bounds b) =>
            b.min.x > -.87f && b.min.x < -.82f && b.max.x > .82f && b.max.x < .87f &&
            b.min.y > 1.73f && b.min.y < 1.78f && b.max.y > 3.43f && b.max.y < 4.15f &&
            b.min.z > .81f && b.min.z < .86f && b.max.z > 10.54f && b.max.z < 10.60f;

        // The pipe run along each side of the barrel (native z .81..7.38, y 1.96..2.53, x .66..95)
        // and its clamps/end fittings (y 2.43..2.57, x .77..95). They touch the shell surface, so they
        // take the shell's growth or the widened barrel swallows them. Stanchions, rails and the
        // low skirt (y below 1.9 or x beyond .97) keep their own positions.
        internal static bool IsSidePipework(Bounds b) =>
            b.min.x * b.max.x > 0f && b.min.y > 1.90f && b.max.y < 2.62f &&
            b.min.z > .80f && b.max.z < 8.0f &&
            Mathf.Min(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) > .58f &&
            Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) > .80f &&
            Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)) < .97f;

        // Radial growth of the shell at native car z, the same smoothstep taper Widen applies.
        internal static float GrowthAt(float z)
        {
            float t = Mathf.Clamp01((z - RearJoinZ) / (FullRadiusZ - RearJoinZ));
            return RadialGrowth * t * t * (3f - 2f * t);
        }

        internal static void Widen(Mesh mesh)
        {
            var positions = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            float span = FullRadiusZ - RearJoinZ;
            for (int i = 0; i < positions.Length; i++)
            {
                var p = positions[i];
                if (p.z <= RearJoinZ) continue;
                var radial = new Vector3(p.x, p.y - AxisY, 0f);
                float radius = radial.magnitude;
                if (radius < 1e-6f) continue;
                radial /= radius;

                float t = Mathf.Clamp01((p.z - RearJoinZ) / span);
                float growth = RadialGrowth * t * t * (3f - 2f * t);
                float slope = 6f * RadialGrowth * t * (1f - t) / span;
                float circumferentialScale = 1f + growth / radius;
                positions[i] = p + growth * radial;

                // The derivative scales only the circumferential direction in
                // XY and adds radial slope in Z. Transform normals inversely
                // and keep the authored tangent handedness for the body finish.
                if (normals.Length != 0)
                {
                    var n = normals[i];
                    var nXY = new Vector3(n.x, n.y, 0f);
                    var nRadial = Vector3.Dot(nXY, radial) * radial;
                    normals[i] = (nRadial + (nXY - nRadial) / circumferentialScale +
                        (n.z - slope * Vector3.Dot(nXY, radial)) * Vector3.forward).normalized;
                }
                if (tangents.Length != 0)
                {
                    var tangent = tangents[i];
                    var tangentXY = new Vector3(tangent.x, tangent.y, 0f);
                    var tangentRadial = Vector3.Dot(tangentXY, radial) * radial;
                    var direction = (tangentRadial + (tangentXY - tangentRadial) * circumferentialScale +
                        tangent.z * (Vector3.forward + slope * radial)).normalized;
                    tangents[i] = new Vector4(direction.x, direction.y, direction.z, tangent.w);
                }
            }
            mesh.vertices = positions;
            if (normals.Length != 0) mesh.normals = normals;
            if (tangents.Length != 0) mesh.tangents = tangents;
            mesh.RecalculateBounds();
        }
    }
}
#endif
