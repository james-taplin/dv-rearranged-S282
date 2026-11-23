#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // One measured plain span in mesh-local +Z, with the rear/cab side fixed.
    // This helper does not choose cuts, claim a clean join on arbitrary geometry,
    // or move fittings, axles, colliders, couplers, or game dimension caches.
    internal sealed class BodySectionMap
    {
        internal const float MinimumSpanM = .001f;
        internal float RearZ { get; }
        internal float FrontZ { get; }
        internal float DeltaM { get; }
        internal float MiddleScale { get; }

        internal BodySectionMap(float rearZ, float frontZ, float deltaM)
        {
            if (!Finite(rearZ) || !Finite(frontZ) || !Finite(deltaM))
                throw new ArgumentException("Body section dimensions must be finite.");
            double oldSpan = (double)frontZ - rearZ;
            double newSpan = oldSpan + deltaM;
            double scale = newSpan / oldSpan;
            if (oldSpan < MinimumSpanM || newSpan < MinimumSpanM ||
                !Finite(frontZ + deltaM) || double.IsInfinity(scale) || scale > float.MaxValue || scale <= 0d)
                throw new ArgumentException("Body section must retain a positive, representable span.");
            RearZ = rearZ;
            FrontZ = frontZ;
            DeltaM = deltaM;
            MiddleScale = (float)scale;
        }

        internal float MapZ(float z)
        {
            if (!Finite(z)) throw new ArgumentException("Body coordinate must be finite.");
            double mapped = z <= RearZ ? z : z >= FrontZ ? (double)z + DeltaM :
                RearZ + ((double)z - RearZ) * MiddleScale;
            float result = (float)mapped;
            if (!Finite(result)) throw new ArgumentException("Body mapping overflows its coordinate.");
            return result;
        }

        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    // Where the boiler barrel stretches or shrinks, in the native car frame.
    // Metres measured from B99 LocoS282A and LMS 1.1.9; front end stays fixed.
    internal static class BoilerStretch
    {
        internal const float RearCut = 5.65f, FrontCut = 8.55f, SandCentre = 7.1785125f;
        // Boiler course seam and its rivet row: car z 6.239..6.284 (body normal
        // map u .3262..0.3296 on the barrel faces z 3.748..6.380). Held rigid with
        // 4 cm either side so length changes neither stretch nor squash it
        // (James, 20 Nov 2026). The next rivet row, z 4.33, is behind RearCut.
        internal const float SeamRear = 6.20f, SeamFront = 6.32f;
        // Measured sand-dome footprint in both LMS LODs: z 6.4246..7.9375.
        internal const float DomeRear = 6.40f, DomeFront = 7.96f;

        internal static BodySectionMap[] Maps(float delta)
        {
            if (delta <= 0f)
            {
                // Shorten both sides of the seam in proportion to their length.
                float rearLength = SeamRear - RearCut, frontLength = FrontCut - SeamFront;
                float rearShare = delta * (rearLength / (rearLength + frontLength));
                return new[] { new BodySectionMap(RearCut, SeamRear, rearShare),
                    new BodySectionMap(SeamFront + rearShare, FrontCut + rearShare, delta - rearShare) };
            }
            // Share extension by width so all clear strips stretch by the
            // same scale. Each map starts where the earlier maps left it.
            float width = 0f;
            foreach (var (rear, front) in ExtensionSlices)
                width += front - rear;
            var maps = new BodySectionMap[ExtensionSlices.Length];
            float moved = 0f;
            for (int i = 0; i < maps.Length; i++)
            {
                float rear = ExtensionSlices[i].Rear, front = ExtensionSlices[i].Front;
                float share = i == maps.Length - 1 ? delta - moved : delta * ((front - rear) / width);
                maps[i] = new BodySectionMap(rear + moved, front + moved, share);
                moved += share;
            }
            return maps;
        }

        // Car z, rear to front. Includes James's widened strip at 2.500..2.790,
        // ending just forward of the rear barrel seam. Keep the dome footprints,
        // side pipe clamps and handrail standoffs between strips.
        // Keep the smokebox joint's mapped rivets (8.809..8.861) and the two
        // lower bolts flanking S1 (9.013..9.057 and 9.185..9.223) outside the cuts.
        internal static readonly (float Rear, float Front)[] ExtensionSlices =
        {
            (2.160f, 2.300f), (2.500f, 2.790f), (3.045f, 3.100f),
            (4.907f, 5.017f), (5.660f, 5.720f), (5.928f, 6.096f),
            (8.220f, 8.610f), (9.092f, 9.159f), (9.245f, 9.285f)
        };
        // Front of the stretched region: native geometry ahead of it never moves.
        internal static float StretchFront(float delta) => delta > 0f ? ExtensionSlices[ExtensionSlices.Length - 1].Front : FrontCut;
    }

    // Each result section keeps the original material slots. Cut edges are open:
    // this is controlled stretching of a continuous span, not solid end caps or
    // an arbitrary remove/insert operation. Keep each section's source transform.
    internal sealed class BodySectionMeshes : IDisposable
    {
        private readonly Mesh[] meshes;
        private readonly bool ownsMeshes;
        private bool disposed;
        internal IReadOnlyList<Mesh> Sections { get; }

        internal BodySectionMeshes(Mesh[] meshes, bool ownsMeshes)
        {
            this.meshes = meshes;
            this.ownsMeshes = ownsMeshes;
            Sections = Array.AsReadOnly(meshes);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ownsMeshes)
                foreach (var mesh in meshes)
                    if (mesh != null) Object.Destroy(mesh);
        }
    }

    internal static class BodySectionResizer
    {
        // Always pass the retained original mesh, never the previous result.
        // Stock returns that exact original without reading or editing its data.
        internal static BodySectionMeshes Create(Mesh source, BodySectionMap map)
            => Create(source,map,true);

        internal static BodySectionMeshes Create(Mesh source, BodySectionMap map,bool requireAllSections)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (map.DeltaM == 0f) return new BodySectionMeshes(new[] { source }, false);
            var owned = new List<Mesh>();
            try
            {
                var axis = new Vector3(0f, 0f, 1f);
                var rearPlane = new Vector3(0f, 0f, map.RearZ);
                var frontPlane = new Vector3(0f, 0f, map.FrontZ);
                Mesh Clip(Mesh input, Vector3 plane, bool forward)
                {
                    var result = ArticulatedFrameClipper.Clip(input, plane, axis, forward);
                    owned.Add(result);
                    return result;
                }
                // Subdivide crossing triangles at both planes before deformation.
                // Mapping only existing vertices would bend a long triangle across
                // rigid and stretched regions and fail to preserve the end shapes.
                var rear = Clip(source, rearPlane, false);
                var ahead = Clip(source, rearPlane, true);
                var middle = Clip(ahead, frontPlane, false);
                var front = Clip(ahead, frontPlane, true);
                if (requireAllSections && (rear.vertices.Length == 0 || middle.vertices.Length == 0 || front.vertices.Length == 0))
                    throw new InvalidOperationException("Body mesh must span both selected section planes.");
                Remap(middle, map, true);
                Remap(front, map, false);
                Object.Destroy(ahead);
                owned.Remove(ahead);
                return new BodySectionMeshes(new[] { rear, middle, front }, true);
            }
            catch
            {
                foreach (var mesh in owned) Object.Destroy(mesh);
                throw;
            }
        }

        private static void Remap(Mesh mesh, BodySectionMap map, bool middle)
        {
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                var vertex = vertices[i];
                if (!BodySectionMap.Finite(vertex.x) || !BodySectionMap.Finite(vertex.y))
                    throw new InvalidOperationException("Body mesh contains a non-finite vertex.");
                vertex.z = map.MapZ(vertex.z);
                vertices[i] = vertex;
            }
            mesh.vertices = vertices;
            if (middle)
            {
                // Normal inverse transpose and tangent forward transform for the
                // local diag(1,1,scale) deformation. Preserve tangent handedness,
                // UV channels and vertex colors from the existing plane cutter.
                var normals = mesh.normals;
                for (int i = 0; i < normals.Length; i++)
                    normals[i] = new Vector3(normals[i].x, normals[i].y, normals[i].z / map.MiddleScale).normalized;
                mesh.normals = normals;
                var tangents = mesh.tangents;
                for (int i = 0; i < tangents.Length; i++)
                {
                    var tangent = tangents[i];
                    var direction = new Vector3(tangent.x, tangent.y, tangent.z * map.MiddleScale).normalized;
                    tangents[i] = new Vector4(direction.x, direction.y, direction.z, tangent.w);
                }
                mesh.tangents = tangents;
            }
            mesh.RecalculateBounds();
        }
    }
}
#endif
