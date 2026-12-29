#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dummiesman;
using DV.Util;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // Changes the distance between an animated drivetrain's cylinder side and
    // its drivers without touching the animation. The native clips keep driving
    // every transform; each affected renderer's mesh is drawn by a proxy child:
    // - Shift: cylinder-side parts (crosshead, valve gear at the cylinder,
    //   Franklin cylinder block) are drawn Shift metres further along drive z.
    // - Stretch: rods spanning the gap (main rod, radius rod, Franklin middle
    //   shaft) keep their pivot end, have their far end moved by Shift (mesh
    //   edit when readable, else a length scale) and are re-aimed every frame at
    //   their shifted far pin.
    // Renderers are classified by their transform path relative to the drive.
    // LOD groups are pointed at the proxies; Unbind restores everything.
    internal sealed class DriveRetarget : MonoBehaviour
    {
        internal enum Role { Shift, Stretch }
        private const string EccentricRodPath = "s282_mech_wheels_connect/s282_mech_connect_to_cutoff_base/s282_mech_connect_to_cutoff_rod";

        private sealed class Entry
        {
            internal Role Role;
            internal Transform Source;          // transform carrying the original renderer (animated)
            internal MeshFilter Filter;
            internal MeshRenderer Renderer;
            internal Mesh OriginalMesh, EditedMesh;
            internal Transform Proxy;
            internal MeshRenderer ProxyRenderer;
            internal float PinLength;           // mesh-local pivot-to-far-pin distance along +z (stretch)
            internal float PivotShift;          // drive-local z move of the rod's wheel end (main rod only)
            internal float Along;               // drive-local z move of this part (or of a rod's far end)
            internal float MeshLength;          // far pin distance the proxy mesh is built for
            internal Vector3[] NativeVertices, WorkVertices;
            internal float[] NativePins, PresentedPins;
            internal bool PreserveBosses, HasUv;
            internal bool FixedEndpoint, AnchoredPart;
            internal Transform NearTarget;    // moving pin for the cab span
            internal Transform LinkTarget;      // far end follows this transform's origin (reverser link between engines)
            internal Transform Anchor;
            internal Matrix4x4 NativeDriveInAnchor;
            internal Vector3 FarPin;
            internal Quaternion PinBasis;
            internal float BossWidth;
            internal bool MeshPoseSet;
            internal Matrix4x4 LastAnchorPose;
            internal float LastSpan;
            internal bool CarriesNearPin;       // fixed-endpoint rod whose near pin moves with the expansion link (LinkShift)
            internal float Outboard;            // drive-local +x slide of a fixed-endpoint rod (reach rod clear of a raised boiler side)
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<(LODGroup group, LOD[] lods, Vector3 reference, float size)> lodBackups
            = new List<(LODGroup, LOD[], Vector3, float)>();
        private Transform drive;
        private float shift, mainRodPivotShift, crossheadShift;
        private float? linkShift;
        private Matrix4x4? cylinderFrameInDrive;
        private bool precisionRods;
        private Func<Mesh, Mesh> readableSource;
        private bool endpointBounds;
        internal Action<IEnumerable<Renderer>> Retire;

        internal float Shift => shift;
        // The crosshead and the main rod's far end; the same as Shift unless given separately.
        internal float CrossheadShift => crossheadShift;
        internal Matrix4x4 CylinderFrameInDrive => cylinderFrameInDrive ??
            Matrix4x4.TRS(Vector3.forward * shift, Quaternion.identity, Vector3.one);

        // A Franklin assembly replacing a retargeted renderer must bind to the
        // actual presented transform; the animated source can have no mesh.
        // The renderer's own mesh while a proxy draws it (the source filter is emptied).
        internal Mesh NativeMeshOf(Transform source) => entries.FirstOrDefault(e => e.Source == source)?.OriginalMesh;

        // Slide a fixed-endpoint rod sideways along drive-local x (positive = outboard on either side).
        internal static void SetOutboard(Transform drive, string path, float metres)
        {
            var owner = drive.GetComponent<DriveRetarget>();
            var part = drive.Find(path);
            if (owner == null || part == null) throw new InvalidOperationException("Missing retargeted linkage: " + path);
            foreach (var e in owner.entries.Where(e => e.Source == part && e.FixedEndpoint)) e.Outboard = metres;
            owner.LateUpdate();
        }

        internal float OutboardOf(Transform source) => entries.FirstOrDefault(e => e.Source == source)?.Outboard ?? 0f;

        // The readable copy of a retargeted renderer's native mesh.
        internal Mesh ReadableMeshOf(Transform source) => entries.FirstOrDefault(e => e.Source == source)?.EditedMesh;

        internal Transform PresentedTransform(Transform source)
        {
            var entry=entries.FirstOrDefault(e=>e.Source==source);
            return entry?.Proxy!=null?entry.Proxy:source;
        }

        // shift: drive-local metres along +z applied to the cylinder side.
        // mainRodPivotShift (drive-local metres along z, negative = rearward): moves the main rod's wheel end that far
        // along the drive, so it drives another axle than the native third; the crosshead end stays where it is.
        // crossheadShift: the crosshead and main rod move this far instead, while the rest of the cylinder side keeps shift.
        internal static DriveRetarget Bind(Transform drive, float shift, Func<string, Role?> classify, Transform lodSearchRoot,
            float mainRodPivotShift = 0f, float? crossheadShift = null)
            => BindCore(drive, shift, classify, lodSearchRoot, false, null, mainRodPivotShift, null, crossheadShift);

        // Verified native pin distances at both LODs. Existing arrangements keep
        // their original presentation path; only the new spacing trial opts in.
        internal static DriveRetarget BindNativePrecision(Transform drive, float shift, Transform lodSearchRoot,
            Func<Mesh, Mesh> readableSource = null)
            => BindCore(drive, shift, NativeWalschaertsRole, lodSearchRoot, true, readableSource);

        // Drivers far enough back that the expansion link needs its own place between the return
        // crank and the cylinders: the link, its lifting gear and the near ends of the rods hung on
        // it move by linkShift, the cylinder side by shift (both drive-local metres along +z).
        internal static DriveRetarget BindSplitLink(Transform drive, float shift, float linkShift, Transform lodSearchRoot,
            Func<Mesh, Mesh> readableSource)
            => BindCore(drive, shift, SplitLinkWalschaertsRole, lodSearchRoot, true, readableSource, 0f, null, null, linkShift);

        internal static float LinkShiftOf(Transform drive) => drive.GetComponent<DriveRetarget>()?.linkShift ?? 0f;

        // A fixed-endpoint rod hung on the expansion link's lifting gear starts where that gear is drawn.
        internal static void CarryNearPin(Transform drive, string path)
        {
            var owner = drive.GetComponent<DriveRetarget>();
            var part = drive.Find(path);
            if (owner == null || !owner.linkShift.HasValue || part == null) return;
            foreach (var e in owner.entries.Where(e => e.Source == part && e.FixedEndpoint)) e.CarriesNearPin = true;
            owner.LateUpdate();
        }

        // Keep the cylinder-side animation in its previous frame while the
        // driver-side parts use the enlarged drive. The rods link those frames.
        internal static DriveRetarget BindCylinderFrame(Transform drive, Matrix4x4 frameInDrive, Transform lodSearchRoot,
            float mainRodPivotShift, Func<Mesh, Mesh> readableSource, Func<string, Role?> classify = null)
            => BindCore(drive, 0f, classify ?? NativeWalschaertsRole, lodSearchRoot, true, readableSource, mainRodPivotShift, frameInDrive);

        // These spans end on the cab/oiler rather than the cylinder frame. Add
        // presentation entries to the existing owner: rebinding would discard
        // its main/radius rods. The native animated transforms remain untouched.
        internal static DriveRetarget AddFixedEndpoint(Transform drive, Transform anchor, Matrix4x4 nativeDriveInAnchor,
            string path, float farPinZ, Transform lodSearchRoot, Func<Mesh, Mesh> readableSource = null)
            => AddFixedEndpoint(drive, anchor, nativeDriveInAnchor, path, new Vector3(0f, 0f, farPinZ), lodSearchRoot, readableSource);

        internal static DriveRetarget AddFixedEndpoint(Transform drive, Transform anchor, Matrix4x4 nativeDriveInAnchor,
            string path, Vector3 farPin, Transform lodSearchRoot, Func<Mesh, Mesh> readableSource = null)
            => AddEndpointPart(drive, anchor, nativeDriveInAnchor, path, farPin, false, lodSearchRoot, readableSource);

        // A rod whose far end sits on another animated transform's origin (the rear engine's
        // reverse arm), wherever that engine's animation and articulation put it.
        internal void SeatCabSpan(Transform rod, Transform rearPin)
        {
            foreach (var entry in entries)
                if (entry.FixedEndpoint && entry.LinkTarget == null &&
                    (entry.Source == rod || entry.Source.parent == rod))
                    entry.NearTarget = rearPin;
            LateUpdate();
        }

        internal static DriveRetarget AddLinkedEndpoint(Transform drive, Transform target, string path, Vector3 farPin,
            Transform lodSearchRoot, Func<Mesh, Mesh> readableSource = null)
            => AddEndpointPart(drive, target, Matrix4x4.identity, path, farPin, false, lodSearchRoot, readableSource, target);

        internal static DriveRetarget AddAnchoredPart(Transform drive, Transform anchor, Matrix4x4 nativeDriveInAnchor,
            string path, Transform lodSearchRoot, Func<Mesh, Mesh> readableSource = null)
            => AddEndpointPart(drive, anchor, nativeDriveInAnchor, path, Vector3.zero, true, lodSearchRoot, readableSource);

        private static DriveRetarget AddEndpointPart(Transform drive, Transform anchor, Matrix4x4 nativeDriveInAnchor,
            string path, Vector3 farPin, bool anchored, Transform lodSearchRoot, Func<Mesh, Mesh> readableSource,
            Transform linkTarget = null)
        {
            var owner = drive.GetComponent<DriveRetarget>();
            if (owner == null)
            {
                owner = drive.gameObject.AddComponent<DriveRetarget>();
                owner.drive = drive;
            }
            owner.endpointBounds = true;
            var part = drive.Find(path);
            if (part == null) throw new InvalidOperationException("Missing native linkage: " + path);
            var renderers = anchored ? part.GetComponentsInChildren<MeshRenderer>(true) : part.GetComponents<MeshRenderer>();
            foreach (var renderer in renderers)
            {
                if (renderer.name.StartsWith("[Rearranged retarget]", StringComparison.Ordinal) || owner.entries.Any(e => e.Renderer == renderer)) continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null) continue;
                var entry = new Entry { Role = Role.Stretch, Source = renderer.transform, Filter = filter, Renderer = renderer,
                    OriginalMesh = filter.sharedMesh, FixedEndpoint = !anchored, AnchoredPart = anchored,
                    Anchor = anchor, NativeDriveInAnchor = nativeDriveInAnchor, FarPin = farPin, LinkTarget = linkTarget,
                    BossWidth = .05f };
                owner.entries.Add(entry);
                // The exporter uses OBJ's reflected-X coordinates. The endpoint
                // provider normalizes that import to native coordinates; a raw
                // cached OBJ through the older retarget path would bypass it.
                entry.EditedMesh = entry.OriginalMesh.isReadable ? Object.Instantiate(entry.OriginalMesh)
                    : readableSource?.Invoke(entry.OriginalMesh);
                if (entry.EditedMesh == null || !entry.EditedMesh.isReadable || entry.EditedMesh.vertexCount == 0)
                    throw new InvalidOperationException("Linkage retarget needs readable native mesh: " + entry.OriginalMesh.name);
                entry.NativeVertices = entry.EditedMesh.vertices;
                entry.WorkVertices = new Vector3[entry.NativeVertices.Length];
                entry.HasUv = entry.EditedMesh.uv.Length == entry.NativeVertices.Length;
                if (!anchored)
                {
                    entry.PinLength = farPin.magnitude;
                    entry.PinBasis = Quaternion.FromToRotation(Vector3.forward, farPin.normalized);
                    var inverse = Quaternion.Inverse(entry.PinBasis);
                    for (int i = 0; i < entry.NativeVertices.Length; i++) entry.NativeVertices[i] = inverse * entry.NativeVertices[i];
                    entry.NativePins = new[] { 0f, entry.PinLength };
                    entry.PresentedPins = new[] { 0f, entry.PinLength };
                }
                owner.CreateProxy(entry, entry.EditedMesh);
            }
            owner.RepointLods(lodSearchRoot);
            owner.LateUpdate();
            owner.ExpandPrecisionLodBounds();
            return owner;
        }

        private static DriveRetarget BindCore(Transform drive, float shift, Func<string, Role?> classify,
            Transform lodSearchRoot, bool precisionRods, Func<Mesh, Mesh> readableSource, float mainRodPivotShift = 0f,
            Matrix4x4? cylinderFrameInDrive = null, float? crossheadShift = null, float? linkShift = null)
        {
            Unbind(drive);
            if (!cylinderFrameInDrive.HasValue && Mathf.Abs(shift) < 1e-4f) return null;
            var retarget = drive.gameObject.AddComponent<DriveRetarget>();
            retarget.drive = drive; retarget.shift = shift; retarget.crossheadShift = crossheadShift ?? shift;
            retarget.cylinderFrameInDrive = cylinderFrameInDrive; retarget.linkShift = linkShift;
            retarget.precisionRods = precisionRods; retarget.readableSource = readableSource; retarget.mainRodPivotShift = mainRodPivotShift;
            try
            {
                foreach (var renderer in drive.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (filter == null || filter.sharedMesh == null || renderer.name.StartsWith("[Rearranged retarget]", StringComparison.Ordinal)) continue;
                    var role = classify(RelativePath(drive, renderer.transform));
                    if (role.HasValue) retarget.Add(renderer, filter, role.Value);
                }
                retarget.RepointLods(lodSearchRoot);
                retarget.LateUpdate();
                if (precisionRods) retarget.ExpandPrecisionLodBounds();
            }
            catch
            {
                retarget.Restore(); Object.Destroy(retarget);
                throw;
            }
            return retarget;
        }

        internal static void Unbind(Transform drive)
        {
            if (drive == null) return;
            foreach (var retarget in drive.GetComponents<DriveRetarget>())
            {
                retarget.Restore();
                Object.DestroyImmediate(retarget);
            }
        }

        // Path with LOD suffixes removed, so LOD1 renderers share their LOD0 role.
        private static string RelativePath(Transform root, Transform t)
        {
            var names = new List<string>();
            for (var x = t; x != null && x != root; x = x.parent) names.Add(x.name.Replace("_LOD1", ""));
            names.Reverse();
            // "rod/rod_LOD1" is the LOD1 copy of "rod": collapse to "rod".
            var collapsed = names.Where((n, i) => i == 0 || n != names[i - 1]);
            return string.Join("/", collapsed);
        }

        private void Add(MeshRenderer renderer, MeshFilter filter, Role role)
        {
            var entry = new Entry { Role = role, Source = renderer.transform, Filter = filter, Renderer = renderer, OriginalMesh = filter.sharedMesh };
            // Register ownership before import/proxy work so a failed bind also
            // releases a readable mesh created by the precision path.
            entries.Add(entry);
            string relative = RelativePath(drive, renderer.transform);
            entry.Along = relative == "s282_mech_push_rod" || relative.StartsWith("s282_mech_push_rod/", StringComparison.Ordinal) ||
                relative == "s282_mech_wheels_connect/s282_mech_push_rod_to_connect" ? crossheadShift : shift;
            if (linkShift.HasValue)
            {
                if (relative == RadiusRodPath) entry.PivotShift = linkShift.Value;
                else if (relative == EccentricRodPath || IsLinkPart(relative)) entry.Along = linkShift.Value;
            }
            var mesh = entry.OriginalMesh;
            if (role == Role.Stretch)
            {
                string path = RelativePath(drive, renderer.transform);
                if (path == "s282_mech_wheels_connect/s282_mech_push_rod_to_connect")
                    entry.PivotShift = mainRodPivotShift;
                if (precisionRods)
                {
                    entry.PinLength = path == "s282_mech_wheels_connect/s282_mech_push_rod_to_connect" ? 3.15f
                        : path == "s282_mech_cutoff_boomerang_high/s282_mech_cutoff_rail_connection/s282_mech_cutoff_to_cylinder_rod" ? 1.56f
                        : path == EccentricRodPath ? 2.025f
                        : throw new InvalidOperationException("No measured native rod pin datum for " + path);
                    // Main LOD0 and radius LOD0 are not CPU-readable in B99.
                    // Reuse the existing exporter if a local fallback is absent;
                    // precision mode must never silently scale the whole rod.
                    // The eccentric's native X offset must survive the OBJ exporter reflection.
                    var readable = path == EccentricRodPath && !mesh.isReadable ? readableSource?.Invoke(mesh)
                        : ReadableCopy(mesh) ?? readableSource?.Invoke(mesh);
                    entry.EditedMesh = readable;
                    if (readable == null || !readable.isReadable || readable.vertexCount == 0)
                        throw new InvalidOperationException("Precision retarget needs a readable native rod: " + mesh.name);
                    entry.NativeVertices = readable.vertices;
                    entry.WorkVertices = new Vector3[entry.NativeVertices.Length];
                    entry.NativePins = new[] { 0f, entry.PinLength };
                    entry.PresentedPins = new[] { 0f, entry.PinLength };
                    entry.PreserveBosses = true; entry.HasUv = readable.uv.Length == readable.vertexCount;
                    readable.name = mesh.name + " (precision retargeted)";
                }
                else
                {
                    var b = mesh.bounds;
                    // Preserve the existing presentation on older arrangements.
                    entry.PinLength = b.max.z + Mathf.Min(0f, b.min.z);
                    if (!(entry.PinLength > .05f)) throw new InvalidOperationException("Rod " + renderer.name + " has no measurable length.");
                    entry.MeshLength = entry.PinLength;
                    var readable = ReadableCopy(mesh);
                    if (readable != null)
                    {
                        var vertices = readable.vertices;
                        float half = entry.PinLength * .5f;
                        for (int i = 0; i < vertices.Length; i++) if (vertices[i].z > half) vertices[i].z += entry.Along - entry.PivotShift;
                        readable.vertices = vertices; readable.RecalculateBounds();
                        readable.name = mesh.name + " (retargeted)";
                        entry.EditedMesh = readable; entry.MeshLength = entry.PinLength + entry.Along - entry.PivotShift;
                        if (!(entry.MeshLength > .05f)) throw new InvalidOperationException("Rod " + renderer.name + " would be too short.");
                    }
                }
            }
            CreateProxy(entry, entry.EditedMesh != null ? entry.EditedMesh : mesh);
        }

        private void CreateProxy(Entry entry, Mesh mesh)
        {
            var renderer = entry.Renderer;
            var proxy = new GameObject("[Rearranged retarget] " + renderer.name).transform;
            proxy.SetParent(renderer.transform, false);
            proxy.gameObject.layer = renderer.gameObject.layer;
            proxy.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var proxyRenderer = proxy.gameObject.AddComponent<MeshRenderer>();
            proxyRenderer.sharedMaterials = renderer.sharedMaterials;
            proxyRenderer.shadowCastingMode = renderer.shadowCastingMode;
            proxyRenderer.receiveShadows = renderer.receiveShadows;
            proxyRenderer.lightProbeUsage = renderer.lightProbeUsage;
            proxyRenderer.reflectionProbeUsage = renderer.reflectionProbeUsage;
            entry.Proxy = proxy; entry.ProxyRenderer = proxyRenderer;
            entry.Filter.sharedMesh = null;   // the original draws nothing, whatever enables it
        }

        // Owned readable copy, or an earlier local AssetStudio export. Null if
        // neither is available; precision mode then requests the native exporter.
        private static Mesh ReadableCopy(Mesh mesh)
        {
            try
            {
                if (mesh.isReadable) return Object.Instantiate(mesh);
                string name = mesh.name.Replace(" Instance", "").Replace("(Clone)", "").Trim();
                string path = Path.Combine(Path.Combine(Main.ModPath, "assets"), name + ".obj");
                if (!File.Exists(path)) return null;
                var loaded = new OBJLoader().Load(path);
                if (loaded != null && loaded.isReadable && loaded.vertexCount > 0) return loaded;
                if (loaded != null) Object.Destroy(loaded);
                return null;
            }
            catch (Exception ex)
            {
                Main.Logger.Warning($"Retarget: readable mesh unavailable for {mesh.name} ({ex.Message}).");
                return null;
            }
        }

        private void RepointLods(Transform root)
        {
            if (root == null) return;
            var map = entries.ToDictionary(e => (Renderer)e.Renderer, e => (Renderer)e.ProxyRenderer);
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = group.GetLODs();
                bool changed = false;
                var copy = lods.Select(l => new LOD(l.screenRelativeTransitionHeight, l.renderers.Select(r =>
                {
                    if (r != null && map.TryGetValue(r, out var proxy)) { changed = true; return proxy; }
                    return r;
                }).ToArray()) { fadeTransitionWidth = l.fadeTransitionWidth }).ToArray();
                if (!changed) continue;
                if (!lodBackups.Any(state => state.group == group))
                    lodBackups.Add((group, lods, group.localReferencePoint, group.size));
                group.SetLODs(copy);
            }
        }

        private void ExpandPrecisionLodBounds()
        {
            var worldShift = drive.TransformVector(0f, 0f, shift);
            foreach (var state in lodBackups)
            {
                var group = state.group;
                var localShift = group.transform.InverseTransformVector(worldShift);
                // Keep the original native animation envelope AND its shifted
                // cylinder-side envelope, not only the bind frame's pose.
                var half = Vector3.one * (state.size * .5f);
                var min = state.reference - half + new Vector3(Mathf.Min(0f, localShift.x), Mathf.Min(0f, localShift.y), Mathf.Min(0f, localShift.z));
                var max = state.reference + half + new Vector3(Mathf.Max(0f, localShift.x), Mathf.Max(0f, localShift.y), Mathf.Max(0f, localShift.z));
                group.RecalculateBounds();
                var currentHalf = Vector3.one * (group.size * .5f);
                var currentMin = group.localReferencePoint - currentHalf;
                var currentMax = group.localReferencePoint + currentHalf;
                min = new Vector3(Mathf.Min(min.x, currentMin.x), Mathf.Min(min.y, currentMin.y), Mathf.Min(min.z, currentMin.z));
                max = new Vector3(Mathf.Max(max.x, currentMax.x), Mathf.Max(max.y, currentMax.y), Mathf.Max(max.z, currentMax.z));
                var size = max - min;
                group.localReferencePoint = (min + max) * .5f;
                group.size = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) + .02f;
            }
        }

        private void LateUpdate()
        {
            if (drive == null) return;
            bool fixedCylinderFrame = cylinderFrameInDrive.HasValue;
            var cylinderFromWorld = fixedCylinderFrame
                ? drive.localToWorldMatrix * cylinderFrameInDrive.Value * drive.worldToLocalMatrix : Matrix4x4.identity;
            var cylinderScale = fixedCylinderFrame ? cylinderFrameInDrive.Value.MultiplyVector(Vector3.up).magnitude : 1f;
            foreach (var e in entries)
            {
                if (e.Source == null || e.Proxy == null) continue;
                e.ProxyRenderer.enabled = e.Renderer.enabled;
                if (e.FixedEndpoint || e.AnchoredPart)
                {
                    // Recover the current native animation pose in the captured
                    // cab/oiler frame, independent of drive scale, offset or yaw.
                    var nativePose = drive.worldToLocalMatrix * e.Source.localToWorldMatrix;
                    var anchoredInSource = e.Source.worldToLocalMatrix * e.Anchor.localToWorldMatrix * e.NativeDriveInAnchor * nativePose;
                    bool meshChanged;
                    if (e.AnchoredPart)
                    {
                        e.Proxy.localPosition = Vector3.zero; e.Proxy.localRotation = Quaternion.identity; e.Proxy.localScale = Vector3.one;
                        meshChanged = !e.MeshPoseSet || !e.LastAnchorPose.Equals(anchoredInSource);
                        if (meshChanged)
                            for (int i = 0; i < e.NativeVertices.Length; i++)
                                e.WorkVertices[i] = anchoredInSource.MultiplyPoint3x4(e.NativeVertices[i]);
                        e.LastAnchorPose = anchoredInSource;
                    }
                    else
                    {
                        var targetPin = e.LinkTarget != null ? e.Source.InverseTransformPoint(e.LinkTarget.position)
                            : anchoredInSource.MultiplyPoint3x4(e.FarPin);
                        // Keep the native cab pin and measure from the moving rear arm.
                        var origin = e.NearTarget != null ? e.Source.InverseTransformPoint(e.NearTarget.position) : Vector3.zero;
                        if (e.CarriesNearPin) origin += e.Source.InverseTransformVector(drive.TransformVector(0f, 0f, linkShift ?? 0f));
                        targetPin -= origin;
                        float span = targetPin.magnitude;
                        e.PresentedPins[1] = span;
                        meshChanged = !e.MeshPoseSet || e.LastSpan != span;
                        if (meshChanged) RodRemesher.RemeshInto(e.NativeVertices, e.NativePins, e.PresentedPins, e.WorkVertices, e.BossWidth);
                        e.LastSpan = span;
                        // Both ends slide by the same outboard amount, so the span and its aim are unchanged.
                        e.Proxy.localPosition = e.Outboard != 0f ? e.Source.InverseTransformVector(drive.TransformVector(e.Outboard, 0f, 0f)) + (e.CarriesNearPin ? origin : Vector3.zero) : origin;
                        // Apply the native basis first, keeping its roll when the
                        // span swings under cutoff or articulated front-engine yaw.
                        e.Proxy.localRotation = Quaternion.FromToRotation(e.FarPin.normalized, targetPin.normalized) * e.PinBasis;
                        e.Proxy.localScale = Vector3.one;
                    }
                    if (meshChanged)
                    {
                        e.EditedMesh.vertices = e.WorkVertices;
                        e.EditedMesh.RecalculateBounds(); e.EditedMesh.RecalculateNormals();
                        if (e.HasUv) e.EditedMesh.RecalculateTangents();
                        e.MeshPoseSet = true;
                    }
                    continue;
                }
                var local = e.Source.InverseTransformVector(drive.TransformVector(0f, 0f, e.Along));
                if (e.Role == Role.Shift)
                {
                    if (fixedCylinderFrame)
                    {
                        var position = cylinderFromWorld.MultiplyPoint3x4(e.Source.position);
                        local = e.Source.InverseTransformPoint(position);
                    }
                    e.Proxy.localPosition = local;
                    e.Proxy.localRotation = Quaternion.identity;
                    e.Proxy.localScale = new Vector3(1f, cylinderScale, cylinderScale);
                    continue;
                }
                // Far pin where the native animation puts it, plus the shift. A moved wheel end (main rod on
                // another axle) shifts the pivot and so lengthens the span by the same amount.
                var pivot = e.PivotShift != 0f ? e.Source.InverseTransformVector(drive.TransformVector(0f, 0f, e.PivotShift)) : Vector3.zero;
                var farPin = new Vector3(0f, 0f, e.PinLength);
                if (fixedCylinderFrame)
                    farPin = e.Source.InverseTransformPoint(cylinderFromWorld.MultiplyPoint3x4(e.Source.TransformPoint(farPin)));
                var target = farPin + local - pivot;
                float length = target.magnitude;
                if (!(length > 1e-3f)) continue;
                e.Proxy.localPosition = pivot;
                e.Proxy.localRotation = Quaternion.FromToRotation(Vector3.forward, target / length);
                if (e.PreserveBosses)
                {
                    // Retain the native crosshead trajectory. Only the straight
                    // shaft absorbs its small phase-dependent length difference;
                    // both bearing ends stay rigid instead of breathing in Z.
                    e.PresentedPins[1] = length;
                    if (!e.MeshPoseSet || e.LastSpan != length)
                    {
                        RodRemesher.RemeshInto(e.NativeVertices, e.NativePins, e.PresentedPins, e.WorkVertices);
                        e.EditedMesh.vertices = e.WorkVertices;
                        e.EditedMesh.RecalculateBounds(); e.EditedMesh.RecalculateNormals();
                        if (e.HasUv) e.EditedMesh.RecalculateTangents();
                        e.LastSpan = length; e.MeshPoseSet = true;
                    }
                    e.Proxy.localScale = Vector3.one;
                }
                else e.Proxy.localScale = new Vector3(1f, 1f, length / e.MeshLength);
            }
            foreach (var point in oilPoints)
            {
                if (point.Provider == null || point.Proxy == null) continue;
                point.Provider.position = point.Proxy.TransformPoint(point.NativeLocal);
                // Native consumer LateUpdate can precede this one. Repeating
                // its idempotent position sync here prevents a rendered-frame lag.
                if (point.Consumer != null) point.Consumer.Sync();
            }
            if (endpointBounds) ExpandEndpointLodBounds();
        }

        private void ExpandEndpointLodBounds()
        {
            // Include the fixed cab/oiler even as an articulated group yaws.
            // Union with the captured animation envelope; inspect only our few
            // proxy bounds rather than recalculate every renderer in the car.
            foreach (var state in lodBackups)
            {
                if (state.group == null) continue;
                var half = Vector3.one * (state.size * .5f);
                var min = state.reference - half;
                var max = state.reference + half;
                // A body LOD can be shared by left/right owners. Retain the
                // other owner's envelope too, without adding padding every frame.
                var currentHalf = Vector3.one * (state.group.size * .5f);
                min = Vector3.Min(min, state.group.localReferencePoint - currentHalf);
                max = Vector3.Max(max, state.group.localReferencePoint + currentHalf);
                foreach (var entry in entries)
                {
                    if (entry.Proxy == null) continue;
                    var bounds = (entry.EditedMesh != null ? entry.EditedMesh : entry.OriginalMesh).bounds;
                    var map = state.group.transform.worldToLocalMatrix * entry.Proxy.localToWorldMatrix;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var p = map.MultiplyPoint3x4(new Vector3((corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                            (corner & 2) == 0 ? bounds.min.y : bounds.max.y, (corner & 4) == 0 ? bounds.min.z : bounds.max.z));
                        min = Vector3.Min(min, p - Vector3.one * .01f);
                        max = Vector3.Max(max, p + Vector3.one * .01f);
                    }
                }
                var size = max - min;
                state.group.localReferencePoint = (min + max) * .5f;
                state.group.size = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            }
        }

        private void Restore()
        {
            // Retire while Unity objects are still alive. Include-inactive scans
            // can otherwise re-register proxies awaiting end-of-frame destruction.
            if (entries.Count != 0)
                Retire?.Invoke(entries.Where(e => e.ProxyRenderer != null).Select(e => (Renderer)e.ProxyRenderer).ToArray());
            foreach (var point in oilPoints)
                if (point.Provider != null) point.Provider.localPosition = point.NativeLocal;
            oilPoints.Clear();
            foreach (var state in lodBackups)
                if (state.group != null)
                {
                    state.group.SetLODs(state.lods);
                    if (precisionRods || endpointBounds) { state.group.localReferencePoint = state.reference; state.group.size = state.size; }
                }
            lodBackups.Clear();
            foreach (var e in entries)
            {
                if (e.Filter != null && e.Filter.sharedMesh == null) e.Filter.sharedMesh = e.OriginalMesh;
                if (e.Proxy != null) { e.Proxy.gameObject.SetActive(false); Object.Destroy(e.Proxy.gameObject); }
                if (e.EditedMesh != null) Object.Destroy(e.EditedMesh);
            }
            entries.Clear();
        }

        private void OnDestroy() => Restore();

        // Native S282 Walschaerts drive: crosshead, union link, combination lever
        // and valve spindle sit with the cylinder; main and radius rods span the
        // gap; the expansion link, eccentric rod and coupling rods stay with the drivers.
        internal static Role? NativeWalschaertsRole(string path)
        {
            switch (path)
            {
                case "s282_mech_push_rod":
                case "s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base":
                case "s282_mech_cutoff_rod_hinge":
                case "s282_mech_cutoff_rod_hinge/s282_mech_push_rod_to_cutoff_rod":
                case "s282_mech_cylinder_rod":
                    return Role.Shift;
                case "s282_mech_wheels_connect/s282_mech_push_rod_to_connect":
                case "s282_mech_cutoff_boomerang_high/s282_mech_cutoff_rail_connection/s282_mech_cutoff_to_cylinder_rod":
                    return Role.Stretch;
                default:
                    return null;
            }
        }

        internal static Role? StockGuideWalschaertsRole(string path)
        {
            // The advanced drivers leave the expansion link too close to the
            // radius rod's far pivot. Keep that assembly in its native frame
            // and shorten the eccentric rod from the return crank instead.
            if (path == EccentricRodPath) return Role.Stretch;
            if (IsLinkPart(path)) return Role.Shift;
            return NativeWalschaertsRole(path);
        }

        private const string RadiusRodPath = "s282_mech_cutoff_boomerang_high/s282_mech_cutoff_rail_connection/s282_mech_cutoff_to_cylinder_rod";
        private static bool IsLinkPart(string path) => path == "s282_mech_cutoff_boomerang_high" ||
            path.StartsWith("s282_mech_cutoff_boomerang_high/", StringComparison.Ordinal) ||
            path == "s282_mech_cutoff_rail" || path.StartsWith("s282_mech_cutoff_rail/", StringComparison.Ordinal);

        // As the stock-guide set, but the radius rod spans from the moved link to the cylinder side.
        // The lubricator rod ends on the oiler, so AddFixedEndpoint and CarryNearPin place it instead.
        internal static Role? SplitLinkWalschaertsRole(string path) =>
            path.StartsWith("s282_mech_cutoff_rail/s282_mech_lubricator_rod", StringComparison.Ordinal) ? null :
            path == RadiusRodPath ? Role.Stretch : StockGuideWalschaertsRole(path);

        // Franklin single-driver engine (triplex): the cylinder block with its
        // front shaft and joints, the front shaft mount and the crosshead sit with
        // the cylinder; the main rod and the middle cardan shaft span the gap.
        internal static Role? FranklinRole(string path)
        {
            if (path == "s282_mech_push_rod" || path.StartsWith("s282_mech_push_rod/", StringComparison.Ordinal)) return Role.Shift;
            if (path == "s282_mech_wheels_connect/s282_mech_push_rod_to_connect") return Role.Stretch;
            const string franklin = "franklin_type_b(Clone)/";
            if (!path.StartsWith(franklin, StringComparison.Ordinal)) return null;
            string part = path.Substring(franklin.Length);
            if (part.StartsWith("cylinder/", StringComparison.Ordinal) || part.StartsWith("driveshaft_m_mount/", StringComparison.Ordinal)
                || part.StartsWith("driveshaft_m/u_joint_f/", StringComparison.Ordinal)) return Role.Shift;
            if (part == "driveshaft_m/default") return Role.Stretch;
            return null;
        }
        // Keep native identities/ports while following the rendered gear.
        private sealed class OilPoint
        {
            internal Transform Provider, Proxy;
            internal Vector3 NativeLocal;
            internal PositionSyncConsumer Consumer;
        }
        private readonly List<OilPoint> oilPoints = new List<OilPoint>();

        internal void BindOilCup(Transform provider, Vector3 nativeLocal, PositionSyncConsumer consumer)
        {
            Entry entry = null;
            foreach (var candidate in entries)
                if (candidate.Source == provider.parent) { entry = candidate; break; }
            if (entry == null) return;
            for (int i = oilPoints.Count - 1; i >= 0; i--)
                if (oilPoints[i].Provider == provider) oilPoints.RemoveAt(i);
            oilPoints.Add(new OilPoint { Provider = provider, Proxy = entry.Proxy, NativeLocal = nativeLocal, Consumer = consumer });
            provider.position = entry.Proxy.TransformPoint(nativeLocal);
            consumer.Sync();
        }
    }
}
#endif
