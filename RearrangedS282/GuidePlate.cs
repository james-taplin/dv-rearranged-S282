using System;
using System.Collections.Generic;

namespace RearrangedS282
{
    // The native crosshead guide (s282a_crosshead_guide_l/r) is one mesh: the two slide bars plus a thin
    // C-shaped plate at its rear end (native z7.07..7.21, 0.14 m, full frame height) that wraps the loco's
    // running gear. Every native vertex of the plate lies within PlateDepthM of the mesh's rearmost point;
    // the bars' next vertices are at +0.69 m, so any depth in that gap selects the plate alone.
    internal static class GuidePlate
    {
        internal const float PlateDepthM = .25f;

        // Triangles that are not wholly inside the plate slab, i.e. the guide without its rear plate.
        internal static int[] WithoutPlate(float[] vertexZ, int[] triangles)
        {
            if (vertexZ == null) throw new ArgumentNullException(nameof(vertexZ));
            if (triangles == null) throw new ArgumentNullException(nameof(triangles));
            if (vertexZ.Length == 0) return triangles;
            float min = float.MaxValue;
            for (int i = 0; i < vertexZ.Length; i++) if (vertexZ[i] < min) min = vertexZ[i];
            float limit = min + PlateDepthM;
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
