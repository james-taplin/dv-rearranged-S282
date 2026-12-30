#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dummiesman;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private sealed class CasingTemplate
        {
            internal Mesh Mesh, Readable;
            internal Matrix4x4 NativeFromMesh, MeshFromNative;
            internal Vector3[] Vertices;
            internal float MinY, RearZ, FullZ, PistonY;
            internal bool Franklin;
        }
        private sealed class CasingMesh
        {
            internal MeshFilter Filter;
            internal Mesh Original, Corrected;
            internal bool FranklinRearNose;
        }
        private readonly Dictionary<Mesh, CasingTemplate> casingTemplates = new Dictionary<Mesh, CasingTemplate>();
        private readonly List<CasingMesh> casingMeshes = new List<CasingMesh>();
        internal int FranklinRearNoseClearanceCasings => casingMeshes.Count(entry => entry.FranklinRearNose &&
            entry.Filter != null && entry.Corrected != null && entry.Filter.sharedMesh == entry.Corrected);
        private readonly List<Mesh> readableCasingSources = new List<Mesh>();
        private sealed class PrairieFitting
        {
            internal MeshFilter Filter;
            internal Mesh Source;
            internal Vector3[] Vertices;
            internal bool Pipe;
            internal float LowY, HighY;
        }
        private readonly List<PrairieFitting> prairieFittings = new List<PrairieFitting>();
        private readonly List<CasingMesh> prairieFittingMeshes = new List<CasingMesh>();
        private readonly List<(Transform part, Vector3 native)> prairieEmitters = new List<(Transform, Vector3)>();
        private readonly List<(Transform part, Vector3 local)> prairieEmitterBackups = new List<(Transform, Vector3)>();
        private bool franklinCasingsCached;
        internal int CylinderCasingMeshCount => casingMeshes.Count;

        // Capture the prepared native frame before any arrangement transforms.
        // Later rear/tender clones retain the same shared source mesh identity.
        private void CacheCylinderCasings()
        {
            var body = transform.Find("LocoS282A_Body/MovingParts_LOD0");
            if (body == null) return;
            foreach (string lod in new[] { "Static_LOD0", "Static_LOD1" })
            {
                var container = transform.Find("LocoS282A_Body/" + lod);
                Transform split = null;
                if (container != null)
                    foreach (Transform child in container)
                        if (child.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) { split = child; break; }
                if (split == null) continue;
                foreach (string side in new[] { "l", "r" })
                {
                    var part = split.Find("s282a_cylinder_" + side);
                    var filter = part != null ? part.GetComponent<MeshFilter>() : null;
                    if (filter != null) CacheCasing(filter, body.worldToLocalMatrix * filter.transform.localToWorldMatrix, false);
                }
                foreach (string name in new[] { "s282a_cylinder_cocks", "s282a_dry_pipe_l", "s282a_dry_pipe_r" })
                {
                    var part = split.Find(name);
                    var filter = part != null ? part.GetComponent<MeshFilter>() : null;
                    if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable) continue;
                    var frame = body.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    var vertices = filter.sharedMesh.vertices.Select(frame.MultiplyPoint3x4).ToArray();
                    // Height range of the drawn vertices only: LMS LOD1 parts carry the whole
                    // LOD1 body buffer, whose y range would flatten the pipe's socket blend.
                    var used = DrawnMesh.Referenced(filter.sharedMesh);
                    var drawn = vertices.Where((v, i) => used[i]).ToArray();
                    if (drawn.Length == 0) continue;
                    prairieFittings.Add(new PrairieFitting { Filter = filter, Source = filter.sharedMesh,
                        Vertices = vertices, Pipe = name.Contains("dry_pipe"),
                        LowY = drawn.Min(v => v.y), HighY = drawn.Max(v => v.y) });
                }
            }
            foreach (string path in new[] { "LocoS282A_Particles/CylCockSteam", "LocoS282A_Particles/CylCockWaterDrip",
                "LocoS282A_Particles/CylinderCrack" })
            {
                var holder = transform.Find(path);
                if (holder != null)
                    foreach (var system in holder.GetComponentsInChildren<ParticleSystem>(true))
                        prairieEmitters.Add((system.transform, body.InverseTransformPoint(system.transform.position)));
            }
        }

        private void CacheFranklinCasings()
        {
            if (franklinCasingsCached) return;
            foreach (var prefab in new[] { AssetBundleLoader.FranklinBValveGear, AssetBundleLoader.FranklinBValveGear4444 })
            {
                var part = prefab.transform.Find("cylinder/default");
                var filter = part != null ? part.GetComponent<MeshFilter>() : null;
                if (filter != null) CacheCasing(filter, prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix, true);
            }
            franklinCasingsCached = true;
        }

        private void CacheCasing(MeshFilter filter, Matrix4x4 nativeFromMesh, bool franklin)
        {
            var mesh = filter.sharedMesh;
            if (mesh == null || casingTemplates.ContainsKey(mesh)) return;
            var readable = mesh;
            if (!mesh.isReadable && franklin)
            {
                // Original MIT mod asset, exported without changing its geometry.
                // Unity's bundled copy has CPU reads disabled. Use the existing
                // OBJ reader rather than replacing or rebuilding the asset bundle.
                string path = Path.Combine(Main.ModPath, "assets", "franklin_casing.obj");
                if (File.Exists(path))
                {
                    readable = new OBJLoader().Load(path);
                    if (readable != null) readableCasingSources.Add(readable);
                }
            }
            if (readable == null || !readable.isReadable)
            {
                Main.Logger.Warning("Cylinder casing mesh is not readable; retaining its original presentation: " + filter.name);
                return;
            }
            var vertices = readable.vertices;
            if (vertices.Length == 0) return;
            var native = vertices.Select(v => nativeFromMesh.MultiplyPoint3x4(v)).ToArray();
            // Rear face and lowest point of the drawn casing only: an LMS LOD1 cylinder
            // carries the whole LOD1 body buffer (rear z -2.26 instead of 8.81).
            var used = DrawnMesh.Referenced(readable);
            var drawn = native.Where((v, i) => used[i]).ToArray();
            if (drawn.Length == 0) return;
            float rear = drawn.Min(v => v.z) + .16f;
            casingTemplates.Add(mesh, new CasingTemplate { Mesh = mesh, Readable = readable, Vertices = vertices,
                NativeFromMesh = nativeFromMesh, MeshFromNative = nativeFromMesh.inverse,
                MinY = franklin ? drawn.Min(v => v.y) : Math.Min(.2739646f, drawn.Min(v => v.y)),
                RearZ = rear, FullZ = rear + .20f,
                PistonY = franklin ? .71f : CylinderCasingShape.NativePistonY, Franklin = franklin });
        }

        private static bool UsesFullCylinderCasings(int id) =>
            id == (int)WheelArrangementType.s280Big || id == (int)WheelArrangementType.s282Big || id == (int)WheelArrangementType.s284Big ||
            id == (int)WheelArrangementType.s482Big ||
            id == (int)WheelArrangementType.s462 || id == (int)WheelArrangementType.s464 || WheelArrangement.IsScotchGliderVariant(id) ||
            id == (int)WheelArrangementType.s440 || id == (int)WheelArrangementType.s442 ||
            id == (int)WheelArrangementType.s444 || id == (int)WheelArrangementType.s240 ||
            id == (int)WheelArrangementType.s460 || (id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T) ||
            (id >= (int)WheelArrangementType.s0120 && id <= (int)WheelArrangementType.s4122);

        // Three-cylinder test (ThreeCylinderCasingShape): set by the caller before
        // ApplyCylinderCasings; remodels the outside barrels to the smaller bore,
        // including on the otherwise untouched stock 2-8-2.
        private bool threeCylinderCasings;
        private void SetThreeCylinderCasings(bool enabled) => threeCylinderCasings = enabled;
        // Remodelled casings' front face (valve chest front) in the MovingParts_LOD0
        // frame, for the conjugated gear's lever planes; NaN until remodelled.
        private float threeCylinderCasingFrontZ = float.NaN;
        // A visible remodelled outside casing: the inside cylinder's native body finish.
        private MeshRenderer ThreeCylinderCasingRenderer() => casingMeshes.Select(c => c.Filter != null ? c.Filter.GetComponent<MeshRenderer>() : null)
            .FirstOrDefault(r => r != null && r.enabled && r.gameObject.activeInHierarchy && r.sharedMaterial != null);

        private void ApplyCylinderCasings(int id)
        {
            workingBoreScales.Clear();
            threeCylinderCasingFrontZ = float.NaN;
            bool three = threeCylinderCasings;
            if ((id == (int)WheelArrangementType.s282 && !three) || id == (int)WheelArrangementType.s262 ||
                id == (int)WheelArrangementType.s260 || id == (int)WheelArrangementType.s686 ||
                id == (int)WheelArrangementType.s686Turbine) return;
            if (WheelArrangement.IsArticulatedId(id)) CacheFranklinCasings();
            bool fullArrangement = UsesFullCylinderCasings(id);
            var body = transform.Find("LocoS282A_Body/MovingParts_LOD0");
            Matrix4x4 prairieMap = Matrix4x4.identity;
            float prairieY = 1f, prairieZ = 1f;
            bool normalizedCasing = false;
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
            {
                var original = filter.sharedMesh;
                if (!filter.gameObject.activeInHierarchy || original == null || !casingTemplates.TryGetValue(original, out var template)) continue;
                // The actual filter can be a retarget proxy. Read its final frame,
                // without moving the original animation transforms or LOD renderers.
                // The old four-coupled path only translates the static casting;
                // its enlarged valve gear uses a different bore separation.
                // Use the current native drive frame for full-casing layouts,
                // including when optional valve gear is switched off. Keeping
                // the old cylinder-only Y offset leaves the valve bore on a
                // different axis from its spindle (especially on twelve drivers).
                // Move only mesh vertices into that frame, never animated joints.
                bool fullCasing = fullArrangement && !template.Franklin;
                bool compactRearNose = id == (int)WheelArrangementType.s4444 && template.Franklin &&
                    ((articulatedRearL != null && filter.transform.IsChildOf(articulatedRearL)) ||
                    (articulatedRearR != null && filter.transform.IsChildOf(articulatedRearR)));
                bool compactTriplexNose = template.Franklin &&
                    (id == (int)WheelArrangementType.s22222 || id == (int)WheelArrangementType.s24440) &&
                    ((triplexMiddleL != null && filter.transform.IsChildOf(triplexMiddleL)) ||
                    (triplexMiddleR != null && filter.transform.IsChildOf(triplexMiddleR)));
                var nativeToWorld = fullCasing ? CylinderDriveFrame(driveR)
                    : filter.transform.localToWorldMatrix * template.MeshFromNative;
                var sizeFrame = fullCasing ? body.worldToLocalMatrix * nativeToWorld : nativeToWorld;
                float sy = sizeFrame.MultiplyVector(Vector3.up).magnitude;
                float sz = sizeFrame.MultiplyVector(Vector3.forward).magnitude;
                float originY = transform.InverseTransformPoint(nativeToWorld.MultiplyPoint3x4(Vector3.zero)).y;
                float targetY = CylinderCasingShape.ComputeTargetY(sy, template.MinY, template.PistonY, originY);
                // The legacy barrel mapper blends 85% of the requested bulk
                // correction; full normalization restores nominal barrel size.
                bool remodel = three && !template.Franklin;
                RecordWorkingBoreScale(filter,(fullCasing?1f:sy+(targetY-sy)*CylinderCasingShape.BulkStrength)*
                    (remodel?ThreeCylinderCasingShape.BoreScale:1f));
                if (remodel)
                {
                    var front = new Vector3(ThreeCylinderCasingShape.BarrelX, CylinderCasingShape.NativeValveY, ThreeCylinderCasingShape.NativeFrontZ);
                    if (fullCasing) front = CylinderCasingShape.NormalizePrairie(front, sy, sz);
                    float z = body.InverseTransformPoint(nativeToWorld.MultiplyPoint3x4(front)).z;
                    threeCylinderCasingFrontZ = float.IsNaN(threeCylinderCasingFrontZ) ? z : Mathf.Max(threeCylinderCasingFrontZ, z);
                }
                if (Mathf.Abs(targetY - sy) < .001f && !compactRearNose && !compactTriplexNose && !remodel) continue;
                var meshFromMappedNative = filter.transform.worldToLocalMatrix * nativeToWorld;
                var vertices = new Vector3[template.Vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    var point = template.NativeFromMesh.MultiplyPoint3x4(template.Vertices[i]);
                    if (remodel) point = ThreeCylinderCasingShape.Outside(point);
                    point = fullCasing ? CylinderCasingShape.NormalizePrairie(point, sy, sz)
                        : CylinderCasingShape.TransformVertex(point, sy, sz, targetY,
                            template.RearZ, template.FullZ, template.PistonY, template.Franklin);
                    if (compactRearNose) point = CylinderCasingShape.CompactFranklinRearNose(point);
                    if (compactTriplexNose) point = CylinderCasingShape.CompactFranklinTriplexNose(point);
                    vertices[i] = fullCasing ? meshFromMappedNative.MultiplyPoint3x4(point)
                        : template.MeshFromNative.MultiplyPoint3x4(point);
                }
                var copy = Object.Instantiate(template.Readable);
                try
                {
                    copy.name = "[Rearranged cylinder casing] " + original.name;
                    copy.vertices = vertices; copy.RecalculateBounds(); copy.RecalculateNormals();
                    if (copy.uv.Length == copy.vertexCount) copy.RecalculateTangents();
                    casingMeshes.Add(new CasingMesh { Filter = filter, Original = original, Corrected = copy,
                        FranklinRearNose = compactRearNose });
                    filter.sharedMesh = copy;
                    if (fullCasing)
                    {
                        prairieMap = body.worldToLocalMatrix * nativeToWorld;
                        prairieY = sy; prairieZ = sz; normalizedCasing = true;
                    }
                }
                catch { Object.Destroy(copy); throw; }
            }
            if (three && !normalizedCasing && casingMeshes.Count > 0)
            {
                // Native casing frame is the body frame here: cocks, drain pipes and
                // particle outlets follow the remodelled barrels without normalization.
                ApplyPrairieFittings(body, Matrix4x4.identity, 1f, 1f);
                Main.Logger.Log($"{WheelArrangement.WheelArrangementNames[id]} three-cylinder conversion: outside barrels remodelled to bore x" +
                    $"{ThreeCylinderCasingShape.BoreScale:F3}; {casingMeshes.Count} casing meshes, {prairieFittingMeshes.Count} cock/pipe meshes and " +
                    $"{prairieEmitterBackups.Count} particle outlets follow; valve chests, steam pipes and stroke unchanged.");
            }
            if (normalizedCasing)
            {
                ApplyPrairieFittings(body, prairieMap, prairieY, prairieZ);
                Main.Logger.Log($"{WheelArrangement.WheelArrangementNames[id]} cylinders: full casing length, both barrels and caps normalized; {casingMeshes.Count} casing meshes, " +
                    $"{prairieFittingMeshes.Count} cock/pipe meshes and {prairieEmitterBackups.Count} particle outlets; " +
                    "native piston/valve axes, animation and physics retained; inter-bore web follows existing axis separation.");
            }
            else if (casingMeshes.Count > 0)
                Main.Logger.Log($"Cylinder casings: {casingMeshes.Count} mesh(es) reshaped for {WheelArrangement.WheelArrangementNames[id]}; " +
                    "socket/drain/pipe mounts retained; compact engine lengths retained; motion and physics unchanged.");
        }

        private void ApplyPrairieFittings(Transform body, Matrix4x4 nativeToCurrent, float sy, float sz)
        {
            if (prairieFittings.Count != 6)
                throw new InvalidOperationException("Full cylinder normalization needs the native cocks and both dry pipes at both LODs.");
            // Use original native vertices, not the already bent Pacific pipe.
            // The boiler end stays fixed; only the cylinder end follows the
            // resized chest. Cocks and all their shared plumbing follow together.
            foreach (var fitting in prairieFittings)
            {
                if (fitting.Filter == null) continue;
                var bodyToMesh = fitting.Filter.transform.worldToLocalMatrix * body.localToWorldMatrix;
                var vertices = new Vector3[fitting.Vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    var native = fitting.Vertices[i];
                    var shaped = threeCylinderCasings ? ThreeCylinderCasingShape.Outside(native) : native;
                    var target = nativeToCurrent.MultiplyPoint3x4(CylinderCasingShape.NormalizePrairie(shaped, sy, sz));
                    if (fitting.Pipe)
                    {
                        float weight = Mathf.Clamp01((fitting.HighY - native.y) / (fitting.HighY - fitting.LowY));
                        weight = weight * weight * (3f - 2f * weight);
                        target = native + (target - native) * weight;
                    }
                    vertices[i] = bodyToMesh.MultiplyPoint3x4(target);
                }
                var copy = Object.Instantiate(fitting.Source);
                try
                {
                    copy.name = "[Rearranged normalized casing fitting] " + fitting.Source.name;
                    copy.vertices = vertices; copy.RecalculateBounds(); copy.RecalculateNormals();
                    if (copy.uv.Length == copy.vertexCount) copy.RecalculateTangents();
                    prairieFittingMeshes.Add(new CasingMesh { Filter = fitting.Filter, Original = fitting.Filter.sharedMesh, Corrected = copy });
                    fitting.Filter.sharedMesh = copy;
                }
                catch { Object.Destroy(copy); throw; }
            }
            foreach (var emitter in prairieEmitters)
            {
                if (emitter.part == null) continue;
                prairieEmitterBackups.Add((emitter.part, emitter.part.localPosition));
                var shapedEmitter = threeCylinderCasings ? ThreeCylinderCasingShape.Outside(emitter.native) : emitter.native;
                emitter.part.position = body.TransformPoint(nativeToCurrent.MultiplyPoint3x4(
                    CylinderCasingShape.NormalizePrairie(shapedEmitter, sy, sz)));
            }
        }

        private void RestoreCylinderCasings()
        {
            // Tender statics share the locomotive's corrected meshes. Detach them
            // before those meshes are released; never leave a destroyed asset there.
            if (tenderEngineRoot != null) DetachTenderEngine();
            for (int i = prairieEmitterBackups.Count - 1; i >= 0; i--)
                if (prairieEmitterBackups[i].part != null) prairieEmitterBackups[i].part.localPosition = prairieEmitterBackups[i].local;
            prairieEmitterBackups.Clear();
            foreach (var entry in prairieFittingMeshes)
            {
                if (entry.Filter != null && entry.Filter.sharedMesh == entry.Corrected) entry.Filter.sharedMesh = entry.Original;
                if (entry.Corrected != null) Object.Destroy(entry.Corrected);
            }
            prairieFittingMeshes.Clear();
            foreach (var entry in casingMeshes)
            {
                if (entry.Filter != null && entry.Filter.sharedMesh == entry.Corrected)
                    entry.Filter.sharedMesh = entry.Original;
                if (entry.Corrected != null) Object.Destroy(entry.Corrected);
            }
            casingMeshes.Clear();
        }

        private void DisposeCylinderCasings()
        {
            RestoreCylinderCasings();
            foreach (var mesh in readableCasingSources) if (mesh != null) Object.Destroy(mesh);
            readableCasingSources.Clear(); casingTemplates.Clear();
            prairieFittings.Clear(); prairieEmitters.Clear(); franklinCasingsCached = false;
        }
    }
}
#endif
