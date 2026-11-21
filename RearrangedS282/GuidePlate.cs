using System;
using System.Collections.Generic;

namespace RearrangedS282
{
    // The native crosshead guide (s282a_crosshead_guide_l/r) is one mesh: the two slide bars plus a thin
    // C-shaped plate at its rear end (native z7.07..7.21, 0.14 m, full frame height) that wraps the loco's
    // running gear. Every native vertex of the plate lies within PlateDepthM of the guide's rearmost drawn
    // point; the bars' next vertices are at +0.69 m (LOD0) / +0.71 m (LOD1), so any depth in that gap
    // selects the plate alone.
    //
    // LocoMeshSplitter's LOD1 parts keep the whole LOD1 body's vertex buffer (13,683 vertices, z -2.26..12.03)
    // while each part's triangles use only its own (202 for a guide). Measure only the vertices the triangles
    // reference, across every submesh, never the buffer's minimum.
    internal static class GuidePlate
    {
        internal const float PlateDepthM = .25f;

        // Rearmost z of the vertices actually drawn by these triangle lists (NaN when they draw nothing).
        internal static float RearmostDrawnZ(float[] vertexZ, params int[][] triangleLists)
        {
            if (vertexZ == null) throw new ArgumentNullException(nameof(vertexZ));
            if (triangleLists == null) throw new ArgumentNullException(nameof(triangleLists));
            float min = float.PositiveInfinity;
            foreach (var triangles in triangleLists)
            {
                if (triangles == null) throw new ArgumentNullException(nameof(triangleLists));
                foreach (int index in triangles)
                {
                    if (index < 0 || index >= vertexZ.Length) throw new ArgumentOutOfRangeException(nameof(triangleLists));
                    if (vertexZ[index] < min) min = vertexZ[index];
                }
            }
            return float.IsPositiveInfinity(min) ? float.NaN : min;
        }

        // Triangles that are not wholly inside the plate slab, i.e. the guide without its rear plate.
        internal static int[] WithoutPlate(float[] vertexZ, int[] triangles)
            => WithoutPlate(vertexZ, triangles, RearmostDrawnZ(vertexZ, triangles));

        // As above, with the rearmost drawn z of the whole mesh (all submeshes) supplied by the caller.
        internal static int[] WithoutPlate(float[] vertexZ, int[] triangles, float rearmostZ)
        {
            if (vertexZ == null) throw new ArgumentNullException(nameof(vertexZ));
            if (triangles == null) throw new ArgumentNullException(nameof(triangles));
            if (triangles.Length == 0 || float.IsNaN(rearmostZ)) return triangles;
            float limit = rearmostZ + PlateDepthM;
            var kept = new List<int>(triangles.Length);
            for (int i = 0; i + 2 < triangles.Length; i += 3)
            {
                if (vertexZ[triangles[i]] <= limit && vertexZ[triangles[i + 1]] <= limit && vertexZ[triangles[i + 2]] <= limit) continue;
                kept.Add(triangles[i]); kept.Add(triangles[i + 1]); kept.Add(triangles[i + 2]);
            }
            return kept.ToArray();
        }
    }
}
