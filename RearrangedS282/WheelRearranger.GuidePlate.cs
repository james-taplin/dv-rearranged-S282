#if B99_ALL_STANDARD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 21 Nov 2026: optional fleet-wide setting that hides the crosshead guides' C-shaped rear plate
        // (see GuidePlate). Only meshes are swapped, never transforms, so the guide bars, crosshead and every
        // mapping stay as they were; the original meshes return on the next switch.
        private readonly List<(MeshFilter filter, Mesh original, Mesh copy)> guidePlateMeshes = new List<(MeshFilter, Mesh, Mesh)>();

        private void ApplyGuidePlateSetting()
        {
            RestoreGuidePlate();
            if (!ArrangementSettings.hideGuidePlate) return;
            var guides = NativeCrossheadGuides().Concat(new[] { lfCrossheadBracket, rfCrossheadBracket, rearGuideL, rearGuideR })
                .Where(t => t != null).Distinct().ToList();
            int hidden = 0;
            foreach (var guide in guides)
            {
                var filter = guide.GetComponent<MeshFilter>();
                var source = filter != null ? filter.sharedMesh : null;
                if (source == null) continue;
                if (!source.isReadable)
                {
                    Main.Logger.Warning("Guide plate: mesh is not readable; left as it was: " + guide.name);
                    continue;
                }
                var copy = Object.Instantiate(source);
                try
                {
                    copy.name = "[Rearranged guide, plate hidden] " + source.name;
                    var z = copy.vertices.Select(v => v.z).ToArray();
                    var submeshes = Enumerable.Range(0, copy.subMeshCount).Select(copy.GetTriangles).ToArray();
                    // Drawn vertices only: LMS LOD1 guides carry the whole LOD1 body buffer.
                    float rearmost = GuidePlate.RearmostDrawnZ(z, submeshes);
                    for (int sub = 0; sub < submeshes.Length; sub++)
                        copy.SetTriangles(GuidePlate.WithoutPlate(z, submeshes[sub], rearmost), sub);
                    copy.RecalculateBounds();
                    guidePlateMeshes.Add((filter, source, copy));
                    filter.sharedMesh = copy;
                    hidden++;
                }
                catch { Object.Destroy(copy); throw; }
            }
            Main.Logger.Log("Crosshead guide rear plate hidden on " + hidden + " guide mesh(es).");
        }

        private void RestoreGuidePlate()
        {
            for (int i = guidePlateMeshes.Count - 1; i >= 0; i--)
            {
                var entry = guidePlateMeshes[i];
                if (entry.filter != null && entry.filter.sharedMesh == entry.copy) entry.filter.sharedMesh = entry.original;
                if (entry.copy != null) Object.Destroy(entry.copy);
            }
            guidePlateMeshes.Clear();
        }
    }
}
#endif
