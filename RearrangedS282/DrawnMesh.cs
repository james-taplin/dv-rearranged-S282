#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RearrangedS282
{
    // LocoMeshSplitter's LOD1 split parts keep the whole LOD1 body vertex buffer
    // (13,683 vertices, z -2.26..12.03) while each part's triangles use only its
    // own vertices (202 for a crosshead guide). mesh.bounds and a min/max over
    // mesh.vertices therefore measure the whole locomotive on LOD1. Measure the
    // vertices the triangles actually draw. LOD0 parts are pruned, so their
    // results equal the old full-buffer ones.
    internal static class DrawnMesh
    {
        // True for every vertex index referenced by any of the triangle lists.
        internal static bool[] Referenced(int vertexCount, IEnumerable<int[]> triangleLists)
        {
            if (vertexCount < 0) throw new ArgumentOutOfRangeException(nameof(vertexCount));
            if (triangleLists == null) throw new ArgumentNullException(nameof(triangleLists));
            var used = new bool[vertexCount];
            foreach (var triangles in triangleLists)
            {
                if (triangles == null) throw new ArgumentNullException(nameof(triangleLists));
                foreach (int index in triangles)
                {
                    if (index < 0 || index >= vertexCount) throw new ArgumentOutOfRangeException(nameof(triangleLists));
                    used[index] = true;
                }
            }
            return used;
        }

        internal static bool[] Referenced(Mesh mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var lists = new List<int[]>(mesh.subMeshCount);
            for (int sub = 0; sub < mesh.subMeshCount; sub++) lists.Add(mesh.GetTriangles(sub));
            return Referenced(mesh.vertexCount, lists);
        }

        // Mesh-local z extent of the drawn vertices. An unreadable mesh falls back
        // to its bounds, as before; false when the mesh draws nothing.
        internal static bool TryZRange(Mesh mesh, out float min, out float max)
        {
            min = float.PositiveInfinity; max = float.NegativeInfinity;
            if (mesh == null) return false;
            if (!mesh.isReadable) { min = mesh.bounds.min.z; max = mesh.bounds.max.z; return min <= max; }
            var vertices = mesh.vertices;
            var used = Referenced(mesh);
            for (int i = 0; i < vertices.Length; i++)
            {
                if (!used[i]) continue;
                float z = vertices[i].z;
                if (z < min) min = z;
                if (z > max) max = z;
            }
            return min <= max;
        }
    }
}
#endif
