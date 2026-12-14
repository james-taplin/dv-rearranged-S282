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
    // Follow the completed native articulation pose; never own physics or hinges.
    [DefaultExecutionOrder(30000)]
    internal sealed class SteamPipePresentation : MonoBehaviour
    {
        internal sealed class NativePipe
        {
            internal Mesh Source;
            internal Vector3[] Vertices;
            internal Material[] Materials;
            internal MeshRenderer MaterialSource;
            internal Vector3 Lower;
            internal float Low, High;
            internal bool Mirrored;
            internal LODGroup Owner;
            internal int Side => Lower.x >= 0f ? 1 : -1;

            internal NativePipe Advance(float metres)
            {
                var copy = (NativePipe)MemberwiseClone();
                var offset = Vector3.forward * metres;
                copy.Vertices = Vertices.Select(v => v + offset).ToArray();
                copy.Lower += offset;
                return copy;
            }
        }
        internal sealed class Cylinder
        {
            internal Transform Part;
            internal Vector3 Socket;
            internal Vector3 Forward = Vector3.forward, Up = Vector3.up;
            internal Vector3 Outward;
            internal Vector3[] CasingVertices;
            internal int[] CasingTriangles;
            internal bool ForwardBranch { get; set; }
            internal bool CompactCollar, ForwardElbows;
            internal float Scale;
            internal int Side;
            internal TrainCar Car;
            internal Matrix4x4 Previous;
            internal Transform Manifold;
            internal float NoseShortening; // casing nose drawn back, native metres
        }
        private sealed class Duct
        {
            internal Mesh Mesh;
            internal SteamDuctMesh.Builder Builder;
            internal void Upload()
            {
                Mesh.Clear(); Mesh.SetVertices(Builder.Vertices); Mesh.SetNormals(Builder.Normals);
                MapFinishUV(Builder.UV);
                Mesh.SetUVs(0, Builder.UV); Mesh.SetTriangles(Builder.Triangles, 0);
                Mesh.RecalculateBounds(); Mesh.RecalculateTangents();
            }
        }
        private sealed class Direct
        {
            internal Cylinder Cylinder;
            internal NativePipe Native;
            internal Duct Pipe;
            internal Vector3 Start, Direction;
            internal float Radius;
            internal string Style;
        }
        // Incoming articulated layout: engine roots and pins discovered by the
        // rearranger for this arrangement, never a previous arrangement's state.
        internal sealed class Articulation
        {
            internal int Id;
            internal bool Compound;
            // Air tanks and lubricator sit on the running boards: the space beneath is clear.
            internal bool BoardClear;
            // Rocker lean inboard (m) where the casing clears it (tested per layout).
            internal float RockerLeanM;
            internal Transform Front, Middle, Rear, FrontPin, MiddlePin;
            internal Func<float, float> MapZ; // body-length layout (native -> presented car z); null on the stock body
            internal float BoilerAdvance;
        }
        private sealed class OwnerFrame
        {
            internal ArticulatedSteamRoute.Owner Owner;
            internal Transform Root, Visual;
            internal Matrix4x4 RestInverse = Matrix4x4.identity, Pose = Matrix4x4.identity, Last = Matrix4x4.identity;
        }
        private sealed class PosedRocker
        {
            internal ArticulatedSteamRoute.Rocker Spec;
            internal Transform Link, Arm;
            internal Vector3 Knuckle;
        }
        private sealed class PosedSlip
        {
            internal ArticulatedSteamRoute.Slip Spec;
            internal Transform Barrel, Sleeve;
        }
        internal const float MinimumVisualScale = .8f;
        private static Mesh manifoldAsset, compactManifoldAsset, transferAsset;
        private static SteamDuctMesh.Template ductTemplate;
        private readonly List<Mesh> owned = new List<Mesh>();
        private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        private readonly List<Direct> direct = new List<Direct>();
        private readonly Dictionary<ArticulatedSteamRoute.Owner, OwnerFrame> frames = new Dictionary<ArticulatedSteamRoute.Owner, OwnerFrame>();
        private readonly List<PosedRocker> rockers = new List<PosedRocker>();
        private readonly List<PosedSlip> slips = new List<PosedSlip>();
        private readonly Dictionary<Cylinder, ArticulatedSteamRoute.Owner> chestOwners = new Dictionary<Cylinder, ArticulatedSteamRoute.Owner>();
        private readonly Vector3[] neckStarts = new Vector3[2];
        private ArticulatedSteamRoute.Design design;
        private float seatGap;
        private sealed class MaterialBinding
        {
            internal MeshRenderer Renderer, Source;
            internal Material Last;
        }
        private readonly List<MaterialBinding> materialBindings = new List<MaterialBinding>();
        private TrainCar car;
        private Cylinder[] cylinders;
        private Transform body;
        private LODGroup lod;
        private LOD[] originalLods;
        private Vector3 originalReference;
        private float originalSize;
        private bool initialized;
        internal Action Failed;
        internal Action<IEnumerable<Renderer>> MaterialsChanged;
        internal string Error { get; private set; }
        internal int CylinderCount => cylinders?.Length ?? 0;
        internal int PieceCount => renderers.Count;
        internal float MaximumGapM { get; private set; }
        internal int ColliderCount => GetComponentsInChildren<Collider>(true).Length;
        internal bool UsesHeader => false;
        internal bool UsesArticulatedRoute => design != null;
        internal bool UsesDirectRigid => direct.Count != 0;
        internal string DirectStyles => string.Join(", ", direct.Select(d => (d.Cylinder.Side > 0 ? "right " : "left ") + d.Style));
        internal string ArticulatedFamily => design?.Family;
        internal IEnumerable<string> RouteNotes => design?.Notes ?? Enumerable.Empty<string>();
        internal float MinimumRockerMarginM { get; private set; } = float.PositiveInfinity;
        internal float MaximumGlandTravelM { get; private set; }
        internal float MinimumGlandEngagementM { get; private set; } = float.PositiveInfinity;
        internal float MaximumEngineYawDeg { get; private set; }
        internal float MaximumLinkAngleDeg { get; private set; }
        internal float SpanLengthErrorM { get; private set; }
        // Current pose only (the properties above accumulate since setup).
        internal float PoseGapM { get; private set; }
        internal float PoseRockerMarginM { get; private set; } = float.PositiveInfinity;
        internal float PoseGlandEngagementM { get; private set; } = float.PositiveInfinity;
        internal float PoseGlandTravelM { get; private set; }
        internal float PoseLinkAngleDeg { get; private set; }
        internal ArticulatedSteamRoute.Design Design => design;
        // The floor applies to added transfer sections. Retained native boiler
        // castings keep their authored varying profile rather than being inflated.
        internal float MinimumShaftDiameterM => .2032f * MinimumVisualScale;
        internal IEnumerable<(int Side, Vector3 Socket, Vector3 Boiler)> ConnectionPoints => (cylinders ?? Array.Empty<Cylinder>())
            .Select(c => (c.Side, c.Previous.MultiplyPoint3x4(c.Socket), direct.Count != 0
                ? direct.Single(d => d.Cylinder == c).Start : neckStarts[c.Side > 0 ? 1 : 0]));
        internal IEnumerable<(string Name, ArticulatedSteamRoute.Owner Owner, float LengthM)> Spans =>
            rockers.SelectMany(r => new[] { (r.Spec.Name + " link", r.Spec.Fixed, r.Spec.Link), (r.Spec.Name + " rocker", r.Spec.Chest, r.Spec.Arm) })
            .Concat(slips.Select(s => (s.Spec.Name, s.Spec.B, s.Spec.RestLength)));
        internal IEnumerable<(Cylinder Cylinder, ArticulatedSteamRoute.Owner Owner)> ChestOwners => chestOwners.Select(p => (p.Key, p.Value));
        internal IEnumerable<Renderer> Renderers => renderers;
        internal static Mesh ManifoldAsset => manifoldAsset != null ? manifoldAsset : manifoldAsset = Load("steam_manifold.obj");
        private static Mesh CompactManifold(float by)
        {
            if (compactManifoldAsset != null) return compactManifoldAsset;
            var mesh = Object.Instantiate(ManifoldAsset);
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = SteamPipeShape.ShortenManifold(vertices[i], by);
            mesh.vertices = vertices; mesh.RecalculateBounds();
            return compactManifoldAsset = mesh;
        }
        internal static Mesh TransferAsset => transferAsset != null ? transferAsset : transferAsset = Load("steam_transfer.obj");
        private static SteamDuctMesh.Template Template => ductTemplate ?? (ductTemplate = new SteamDuctMesh.Template(TransferAsset.vertices, TransferAsset.triangles, TransferAsset.uv));
        private static Mesh Load(string filename)
        {
            var mesh = new OBJLoader().Load(Path.Combine(Main.ModPath, "assets", filename));
            if (mesh == null || !mesh.isReadable || mesh.vertexCount == 0) throw new InvalidOperationException("Missing/read-protected original steam asset: " + filename);
            return mesh;
        }

        internal void Initialize(Transform frame, TrainCar car, Cylinder[] targets, NativePipe[] native, Articulation articulated)
        {
            body = frame; cylinders = targets; this.car = car;
            foreach (var c in cylinders) c.Previous = body.worldToLocalMatrix * c.Part.localToWorldMatrix;
            if (articulated != null) InitializeArticulated(native, articulated);
            else
            {
                foreach (var c in cylinders)
                {
                    var source = native.Single(p => p.Side == c.Side);
                    if (c.CompactCollar) source = new NativePipe { Source = source.Source,
                        Vertices = SteamPipeLowerCollar.CompactLowerCollar(source.Vertices, source.Source.triangles),
                        Materials = source.Materials, MaterialSource = source.MaterialSource, Lower = source.Lower, Low = source.Low, High = source.High,
                        Mirrored = source.Mirrored, Owner = source.Owner };
                    var d = new Direct { Cylinder = c, Native = source };
                    var casing = c.CasingVertices?.Select(c.Previous.MultiplyPoint3x4).ToArray();
                    if (!c.ForwardBranch && !c.ForwardElbows && casing != null && SteamPipeNativeFit.TryFind(source.Vertices, source.Source.triangles,
                        casing, c.CasingTriangles, out var fit))
                    {
                        NativeNeck(source, fit.CutY, true, out d.Start, out d.Direction, out d.Radius);
                        c.Socket = c.Previous.inverse.MultiplyPoint3x4(d.Start);
                        d.Style = "original branch seated in casting";
                    }
                    else
                    {
                        float cut = c.ForwardBranch ? 2.02f : DirectCut(source, c);
                        NativeNeck(source, cut, false, out d.Start, out d.Direction, out d.Radius);
                        d.Style = c.ForwardBranch ? "original-profile offset casting" :
                            c.ForwardElbows ? "original-profile forward round elbows" : "original-profile round elbows";
                        d.Pipe = NewDuct("matched rigid steam branch", source);
                    }
                    direct.Add(d);
                }
            }
            Tick(true);
            lod = native[0].Owner;
            if (lod == null) throw new InvalidOperationException("Native steam-pipe LOD owner is unavailable.");
            originalLods = lod.GetLODs(); originalReference = lod.localReferencePoint; originalSize = lod.size;
            lod.SetLODs(originalLods.Select(level => new LOD(level.screenRelativeTransitionHeight,
                level.renderers.Length == 0 ? level.renderers : level.renderers.Concat(renderers).Distinct().ToArray())
                { fadeTransitionWidth = level.fadeTransitionWidth }).ToArray());
            RefreshBounds(); initialized = true;
        }

        // The 1.72 m cut suits cylinders seated near their native place. A
        // cylinder set well back (4-10-x and 4-8-2 Express, 1.2 m) leaves too
        // little drop below that cut for two round elbows at the retained bore,
        // so cut higher on the original pipe, keeping the first cut that fits.
        internal static readonly float[] DirectCuts = { 1.72f, 1.85f, 2.0f, 2.15f, 2.3f };
        private static float DirectCut(NativePipe source, Cylinder c)
        {
            var socket = c.Previous.MultiplyPoint3x4(c.Socket);
            var up = Unit(c.Previous.MultiplyVector(c.Up));
            float radius = Radius(c);
            foreach (float cut in DirectCuts)
            {
                try
                {
                    NeckSection(source, cut, out var joint, out var direction, out float nativeRadius);
                    var b = new SteamDuctMesh.Builder(Template);
                    var start = FeedStart(b, joint, direction, nativeRadius, radius);
                    Rounded(b, DirectRoute(start, joint, direction, socket, up, c.ForwardElbows), radius);
                    return cut;
                }
                catch (InvalidOperationException) { }
                catch (ArgumentException) { }
            }
            return DirectCuts[0]; // Tick reports the measured failure as before.
        }
        private static Vector3[] DirectRoute(Vector3 start, Vector3 joint, Vector3 direction, Vector3 socket, Vector3 up,
            bool forwardElbows)
        {
            if (!forwardElbows) return new[] { start, joint + direction * .14f, socket + up * .18f, socket };
            // Sweep the 2-12-0's two circular elbows toward the pilot. The
            // horizontal run stays below the running board, with each leg
            // tangent to its original boiler or cylinder fitting.
            float runY = Math.Min(1.80f, (joint.y + socket.y) * .5f);
            var upperBend = joint + direction * ((runY - joint.y) / direction.y);
            var lowerBend = socket + up * ((runY - socket.y) / up.y);
            if (runY <= socket.y || runY >= joint.y || lowerBend.z <= upperBend.z)
                throw new InvalidOperationException("The forward steam branch cannot descend toward its cylinder.");
            return new[] { start, upperBend, lowerBend, socket };
        }
        private static void NeckSection(NativePipe source, float cut, out Vector3 joint, out Vector3 direction, out float radius)
        {
            Vector3 Section(float y, out float sectionRadius)
            {
                var crossings = new List<Vector3>(); var indices = source.Source.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                    for (int e = 0; e < 3; e++)
                    {
                        var a = source.Vertices[indices[i + e]]; var b = source.Vertices[indices[i + (e + 1) % 3]];
                        if ((a.y < y) == (b.y < y) || Math.Abs(a.y - b.y) < 1e-8f) continue;
                        crossings.Add(a + (b - a) * ((y - a.y) / (b.y - a.y)));
                    }
                if (crossings.Count < 6) throw new InvalidOperationException("Native boiler neck has no usable shaft section.");
                var centre = new Vector3((crossings.Min(v => v.x) + crossings.Max(v => v.x)) * .5f, y,
                    (crossings.Min(v => v.z) + crossings.Max(v => v.z)) * .5f);
                sectionRadius = crossings.Max(v => (v - centre).magnitude);
                return centre;
            }
            joint = Section(cut, out radius);
            direction = SteamPipeShape.Unit(joint - Section(cut + .015f, out _));
            if (SteamPipeNativeFit.TrySection(source.Vertices, source.Source.triangles, source.Source.uv, cut, out var measured))
            {
                var centre = joint; var axis = direction;
                radius = measured.Points.Max(p => Vector3.Cross(p - centre, axis).magnitude);
            }
        }
        private Mesh NativeNeck(NativePipe source, float cut, bool cap, out Vector3 joint, out Vector3 direction, out float radius)
        {
            NeckSection(source, cut, out joint, out direction, out radius);
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            var originalUv = source.Source.uv; bool hasUv = originalUv.Length == source.Vertices.Length;
            var faces = source.Source.triangles;
            for (int i = 0; i < faces.Length; i += 3)
            {
                var polygon = new List<(Vector3 p, Vector2 uv)>();
                for (int e = 0; e < 3; e++)
                {
                    int ia = faces[i + e], ib = faces[i + (e + 1) % 3];
                    var a = source.Vertices[ia]; var b = source.Vertices[ib];
                    var auv = hasUv ? originalUv[ia] : Vector2.zero; var buv = hasUv ? originalUv[ib] : Vector2.zero;
                    if (a.y >= cut) polygon.Add((a, auv));
                    if ((a.y >= cut) == (b.y >= cut)) continue;
                    float t = (cut - a.y) / (b.y - a.y);
                    polygon.Add((a + (b - a) * t, auv + (buv - auv) * t));
                }
                for (int e = 1; e + 1 < polygon.Count; e++)
                {
                    int begin = vertices.Count;
                    foreach (int k in new[] { 0, e, e + 1 }) { vertices.Add(polygon[k].p); uv.Add(polygon[k].uv); }
                    triangles.Add(begin); triangles.Add(source.Mirrored ? begin + 2 : begin + 1); triangles.Add(source.Mirrored ? begin + 1 : begin + 2);
                }
            }
            var centreOfCut = joint;
            var boundary = vertices.Where(v => Math.Abs(v.y - cut) < .00001f).Distinct()
                .OrderBy(v => Math.Atan2(v.z - centreOfCut.z, v.x - centreOfCut.x)).ToArray();
            for (int i = 0; cap && i < boundary.Length; i++)
            {
                int begin = vertices.Count; vertices.Add(joint); vertices.Add(boundary[i]); vertices.Add(boundary[(i + 1) % boundary.Length]);
                uv.Add(Vector2.zero); uv.Add(Vector2.zero); uv.Add(Vector2.zero);
                triangles.Add(begin); triangles.Add(begin + 1); triangles.Add(begin + 2);
            }
            // Weld only equal position/UV pairs. Triangle clipping otherwise
            // duplicates every corner and would flat-shade the retained neck.
            var welded = new Dictionary<(Vector3 p, Vector2 uv), int>();
            var smoothVertices = new List<Vector3>(); var smoothUv = new List<Vector2>();
            var remap = new int[vertices.Count];
            for (int i = 0; i < vertices.Count; i++)
            {
                var key = (vertices[i], uv[i]);
                if (!welded.TryGetValue(key, out int id))
                { id = smoothVertices.Count; welded.Add(key, id); smoothVertices.Add(vertices[i]); smoothUv.Add(uv[i]); }
                remap[i] = id;
            }
            var mesh = Object.Instantiate(source.Source); owned.Add(mesh); mesh.Clear();
            mesh.name = "[Rearranged steam] original boiler collar and neck";
            mesh.vertices = smoothVertices.ToArray(); mesh.triangles = triangles.Select(i => remap[i]).ToArray(); if (hasUv) mesh.uv = smoothUv.ToArray();
            mesh.RecalculateBounds(); mesh.RecalculateNormals(); if (hasUv) mesh.RecalculateTangents();
            Visual("original boiler fitting", mesh, source); return mesh;
        }

        // Native S282 chassis patch, contained by body triangles 22786/22787.
        // Keep the livery's own colour, surface maps and intentional weathering.
        internal static void MapFinishUV(IList<Vector2> uv)
        {
            if (uv.Count == 0) return;
            float minU = uv[0].x, maxU = minU, minV = uv[0].y, maxV = minV;
            for (int i = 1; i < uv.Count; i++)
            {
                minU = Math.Min(minU, uv[i].x); maxU = Math.Max(maxU, uv[i].x);
                minV = Math.Min(minV, uv[i].y); maxV = Math.Max(maxV, uv[i].y);
            }
            for (int i = 0; i < uv.Count; i++)
                uv[i] = new Vector2(.098f + .004f * (maxU - minU > 1e-8f ? (uv[i].x - minU) / (maxU - minU) : .5f),
                    .978f + .010f * (maxV - minV > 1e-8f ? (uv[i].y - minV) / (maxV - minV) : .5f));
        }

        private Transform Visual(string name, Mesh mesh, NativePipe source, Transform parent = null)
        {
            if (!owned.Contains(mesh)) { mesh = Object.Instantiate(mesh); owned.Add(mesh); }
            var uv = mesh.uv; MapFinishUV(uv); mesh.uv = uv;
            if (uv.Length != 0) mesh.RecalculateTangents();
            var part = new GameObject("[Rearranged steam] " + name).transform;
            part.SetParent(parent != null ? parent : transform, false); part.gameObject.layer = body.gameObject.layer;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = source.MaterialSource != null ? source.MaterialSource.sharedMaterials : source.Materials;
            if (source.MaterialSource != null)
                materialBindings.Add(new MaterialBinding { Renderer = renderer, Source = source.MaterialSource, Last = source.MaterialSource.sharedMaterial });
            renderers.Add(renderer); return part;
        }
        private Duct NewDuct(string name, NativePipe source, Transform parent = null)
        {
            var mesh = new Mesh { name = "[Rearranged steam] " + name }; mesh.MarkDynamic(); owned.Add(mesh);
            Visual(name, mesh, source, parent); return new Duct { Mesh = mesh, Builder = new SteamDuctMesh.Builder(Template) };
        }
        private void RefreshMaterials()
        {
            if (car != null && (car.isExploded || car.GetComponent<ExplosionModelHandler>()?.usingExplodedModel == true)) return;
            bool changed = false;
            foreach (var binding in materialBindings)
            {
                if (binding.Source == null || binding.Renderer == null) continue;
                var material = binding.Source.sharedMaterial;
                if (material == null || ReferenceEquals(material, binding.Last)) continue;
                binding.Renderer.sharedMaterial = material; binding.Last = material; changed = true;
            }
            if (changed) MaterialsChanged?.Invoke(renderers);
        }
        private void LateUpdate()
        {
            if (!initialized || Error != null) return;
            try { RefreshMaterials(); Tick(false); }
            catch (Exception error)
            {
                Error = error.Message; gameObject.SetActive(false); Failed?.Invoke();
                Main.Logger.Warning("Steam presentation stopped; native simulation unaffected: " + error);
            }
        }
        private static bool Same(Matrix4x4 a, Matrix4x4 b)
        {
            for (int i = 0; i < 16; i++) if (Math.Abs(a[i] - b[i]) > .00002f) return false;
            return true;
        }
        private static Vector3 Unit(Vector3 v) => SteamPipeShape.Unit(v);
        private static bool OutboardPort(Cylinder c, out Vector3 socket) => OutboardPort(c, c.Previous, out socket);
        private static bool OutboardPort(Cylinder c, Matrix4x4 frame, out Vector3 socket)
        {
            socket = default;
            if (c.CasingVertices == null || c.CasingTriangles == null) return false;
            var vertices = c.CasingVertices.Select(frame.MultiplyPoint3x4).ToArray();
            var top = frame.MultiplyPoint3x4(c.Socket);
            float y = top.y - .16f, z = top.z, outer = float.NegativeInfinity;
            for (int i = 0; i < c.CasingTriangles.Length; i += 3)
            {
                var a = vertices[c.CasingTriangles[i]]; var b = vertices[c.CasingTriangles[i + 1]]; var d = vertices[c.CasingTriangles[i + 2]];
                float denominator = (b.z - d.z) * (a.y - d.y) + (d.y - b.y) * (a.z - d.z);
                if (Math.Abs(denominator) < 1e-9f) continue;
                float u = ((b.z - d.z) * (y - d.y) + (d.y - b.y) * (z - d.z)) / denominator;
                float v = ((d.z - a.z) * (y - d.y) + (a.y - d.y) * (z - d.z)) / denominator;
                float w = 1f - u - v;
                if (u < -.0001f || v < -.0001f || w < -.0001f) continue;
                outer = Math.Max(outer, c.Side * (u * a.x + v * b.x + w * d.x));
            }
            if (float.IsNegativeInfinity(outer)) return false;
            socket = new Vector3(c.Side * outer, y, z); return true;
        }
        private static float Radius(Cylinder c) => .1016f * Math.Max(MinimumVisualScale, c.Scale);
        private void EndGap(SteamDuctMesh.Builder b, Vector3 start, Vector3 end)
        {
            MaximumGapM = Math.Max(MaximumGapM, Math.Max((b.LastStart - start).magnitude, (b.LastEnd - end).magnitude));
        }
        private static void Rounded(SteamDuctMesh.Builder b, Vector3[] points, float radius, bool capStart = false, bool capEnd = false)
        {
            // Prefer generous circular elbows, reducing only their centreline
            // radius where the measured span is short. Never shrink the bore.
            foreach (float ratio in new[] { 2.25f, 1.9f, 1.65f, 1.5001f })
            {
                try { b.Tube(points, radius, radius * ratio, capStart, capEnd); return; }
                catch (InvalidOperationException error) when (error.Message == "Steam duct route is too short to seat its round elbows.") { }
            }
            throw new InvalidOperationException("Measured steam route has no room for a round elbow at its retained diameter.");
        }
        private static Vector3 FeedStart(SteamDuctMesh.Builder b, Vector3 joint, Vector3 direction, float nativeRadius, float radius)
        {
            var start = joint - direction * .015f;
            // Keep the small native shaft, then use a visible gradual reducer
            // into the authored transfer profile. The overlap is inside the neck.
            float neckRadius = Math.Min(nativeRadius, .0741f);
            float length = Math.Max(.06f, 2.1f * Math.Abs(radius - neckRadius));
            b.Reducer(start - direction * length, start, neckRadius, radius);
            return start;
        }
        private void Tick(bool force)
        {
            bool changed = force;
            foreach (var c in cylinders)
            {
                if (c.Part == null) throw new InvalidOperationException("A steam-connected cylinder was unloaded.");
                var frame = body.worldToLocalMatrix * c.Part.localToWorldMatrix;
                changed |= !Same(frame, c.Previous); c.Previous = frame;
            }
            if (!changed) return;
            MaximumGapM = 0f;
            foreach (var d in direct)
            {
                if (d.Pipe == null) continue;
                var b = d.Pipe.Builder; b.Clear();
                var c = d.Cylinder; var socket = c.Previous.MultiplyPoint3x4(c.Socket);
                float radius = Radius(c);
                if (c.ForwardBranch)
                {
                    if (!SteamPipeNativeFit.TrySection(d.Native.Vertices, d.Native.Source.triangles, d.Native.Source.uv, 2.02f, out var section))
                        throw new InvalidOperationException("Native Prairie adapter profile is unavailable.");
                    // Short posed spans cannot always accommodate the full
                    // clearance bulge. Reduce only that offset, retaining the
                    // actual endpoints, bore and folded-face validation.
                    bool fitted = false;
                    foreach (float clearance in new[] { .22f, .16f, .10f, 0f })
                    {
                        b.Clear();
                        try
                        {
                            b.Adapter(section.Points, section.UV, socket, radius, section.EdgeEndUV, Vector3.right * (c.Side * clearance));
                            fitted = true; break;
                        }
                        catch (InvalidOperationException ex) when (ex.Message == "Steam cast adapter contains a folded or collapsed face.") { }
                    }
                    if (!fitted) throw new InvalidOperationException("Prairie adapter cannot fit the posed cylinder without folded faces.");
                    MaximumGapM = Math.Max(MaximumGapM, b.LastAdapterMaximumGapM);
                    b.Collar(socket + Unit(c.Previous.MultiplyVector(c.Up)) * .02f, Unit(c.Previous.MultiplyVector(c.Up)), radius);
                }
                else
                {
                    var start = FeedStart(b, d.Start, d.Direction, d.Radius, radius);
                    var up = Unit(c.Previous.MultiplyVector(c.Up));
                    Rounded(b, DirectRoute(start, d.Start, d.Direction, socket, up, c.ForwardElbows), radius);
                    EndGap(b, start, socket);
                    b.Collar(socket + up * .018f, up, radius);
                }
                d.Pipe.Upload();
            }
            if (design != null) PoseArticulated();
            if (lod != null) RefreshBounds();
        }

        // ---------------------------------------------------------------
        // Articulated route (3.2.0): rigid iron sections meshed once in their
        // owner's rest frame; links, rockers and slip barrels are fixed-length
        // meshes posed after native articulation resolves.
        // ---------------------------------------------------------------
        private static readonly float[] ArticulatedNeckCuts = { 1.72f, 1.80f, 1.88f, 1.96f };
        private Matrix4x4 BodyFrom(Transform t) => body.worldToLocalMatrix * t.localToWorldMatrix;
        private static Quaternion RotationOf(Matrix4x4 m)
            => Quaternion.LookRotation(Unit(m.MultiplyVector(Vector3.forward)), Unit(m.MultiplyVector(Vector3.up)));
        private static float TurnDegrees(Matrix4x4 m)
        {
            var f = Unit(m.MultiplyVector(Vector3.forward)); var u = Unit(m.MultiplyVector(Vector3.up));
            return (float)(Math.Max(Math.Acos(Math.Max(-1f, Math.Min(1f, f.z))), Math.Acos(Math.Max(-1f, Math.Min(1f, u.y)))) * 180.0 / Math.PI);
        }
        private static Matrix4x4 Translate(Vector3 p) => Matrix4x4.TRS(p, Quaternion.identity, Vector3.one);
        // Undo any articulation present when the layout was applied (e.g. on a
        // curve): rotate the engine back about its own pin to straight track.
        private Matrix4x4 RestOf(Matrix4x4 current, Vector3 pin)
        {
            if (TurnDegrees(current) < .01f) return current;
            var undo = Translate(pin) * Matrix4x4.TRS(Vector3.zero, Quaternion.Inverse(RotationOf(current)), Vector3.one) * Translate(-pin);
            return undo * current;
        }

        private void InitializeArticulated(NativePipe[] native, Articulation layout)
        {
            if (layout.Front == null || layout.Rear == null || layout.FrontPin == null)
                throw new InvalidOperationException("Articulated steam route needs the incoming front/rear engine roots and pin.");
            if (layout.BoilerAdvance != 0f)
                native = native.Select(pipe => pipe.Advance(layout.BoilerAdvance)).ToArray();
            var undo = new Dictionary<ArticulatedSteamRoute.Owner, Matrix4x4>();
            void Frame(ArticulatedSteamRoute.Owner owner, Transform root, Matrix4x4 rest, Matrix4x4 current)
            {
                frames[owner] = new OwnerFrame { Owner = owner, Root = root, RestInverse = rest.inverse, Last = current };
                undo[owner] = rest * current.inverse;
            }
            Frame(ArticulatedSteamRoute.Owner.Body, null, Matrix4x4.identity, Matrix4x4.identity);
            var rearCurrent = BodyFrom(layout.Rear);
            Frame(ArticulatedSteamRoute.Owner.Rear, layout.Rear, rearCurrent, rearCurrent);
            var parentUndo = Matrix4x4.identity;
            if (layout.Middle != null && cylinders.Any(c => c.Part.IsChildOf(layout.Middle)))
            {
                if (layout.MiddlePin == null) throw new InvalidOperationException("Triplex middle pin is unavailable.");
                var current = BodyFrom(layout.Middle);
                Frame(ArticulatedSteamRoute.Owner.Middle, layout.Middle, RestOf(current, BodyFrom(layout.MiddlePin).MultiplyPoint3x4(Vector3.zero)), current);
                parentUndo = undo[ArticulatedSteamRoute.Owner.Middle];
            }
            {
                // The triplex front pin rides on the middle frame: straighten
                // the middle first, then the front about its carried pin.
                var current = BodyFrom(layout.Front);
                var pin = parentUndo.MultiplyPoint3x4(BodyFrom(layout.FrontPin).MultiplyPoint3x4(Vector3.zero));
                var straightened = parentUndo * current;
                Frame(ArticulatedSteamRoute.Owner.Front, layout.Front, RestOf(straightened, pin), current);
            }

            float radius = .1016f * Math.Max(MinimumVisualScale, cylinders.Max(c => c.Scale));
            var input = new ArticulatedSteamRoute.Input { Id = layout.Id, Compound = layout.Compound, BoardClear = layout.BoardClear, RockerLeanM = layout.RockerLeanM, Radius = radius, MapZ = layout.MapZ,
                FrontPin = undo[ArticulatedSteamRoute.Owner.Front].MultiplyPoint3x4(BodyFrom(layout.FrontPin).MultiplyPoint3x4(Vector3.zero)) };
            input.BoilerAdvance = layout.BoilerAdvance;
            if (frames.ContainsKey(ArticulatedSteamRoute.Owner.Middle))
                input.MiddlePin = undo[ArticulatedSteamRoute.Owner.Middle].MultiplyPoint3x4(BodyFrom(layout.MiddlePin).MultiplyPoint3x4(Vector3.zero));
            var pairs = new List<(Cylinder Cylinder, ArticulatedSteamRoute.Chest Chest)>();
            foreach (var c in cylinders)
            {
                var owner = c.Part.IsChildOf(layout.Front) ? ArticulatedSteamRoute.Owner.Front
                    : layout.Middle != null && c.Part.IsChildOf(layout.Middle) ? ArticulatedSteamRoute.Owner.Middle
                    : c.Part.IsChildOf(layout.Rear) ? ArticulatedSteamRoute.Owner.Rear : ArticulatedSteamRoute.Owner.Body;
                chestOwners[c] = owner;
                var rest = undo[owner] * c.Previous;
                var chest = new ArticulatedSteamRoute.Chest { Owner = owner, Side = c.Side, Top = rest.MultiplyPoint3x4(c.Socket), Scale = c.Scale,
                    Outward = Vector3.right * c.Side, Up = Unit(rest.MultiplyVector(c.Up)), Forward = Unit(rest.MultiplyVector(c.Forward)) };
                chest.InnerX = InnerFace(c, rest, chest.Top);
                if (owner == ArticulatedSteamRoute.Owner.Front || owner == ArticulatedSteamRoute.Owner.Middle)
                {
                    // Measure a port on the outboard face of the actual resized
                    // chest; its flange stays square to that face.
                    if (!OutboardPort(c, rest, out var face)) throw new InvalidOperationException("An articulated cylinder has no measured outboard steam port.");
                    chest.Face = face;
                }
                else chest.Face = chest.Top;
                input.Chests.Add(chest); pairs.Add((c, chest));
            }
            if (input.Chests.Count(c => c.Owner == ArticulatedSteamRoute.Owner.Front) < 2)
                throw new InvalidOperationException("Articulated steam route found no swinging front chests.");
            var fixedChests = input.Chests.Where(c => c.Owner == ArticulatedSteamRoute.Owner.Body || c.Owner == ArticulatedSteamRoute.Owner.Rear).ToArray();
            if (fixedChests.Length < 2) throw new InvalidOperationException("Articulated steam route found no fixed rear chests.");

            // Owner visuals, posed each frame from the engine roots.
            foreach (var frame in frames.Values)
            {
                frame.Visual = new GameObject("[Rearranged steam] " + frame.Owner.ToString().ToLowerInvariant() + " pipework").transform;
                frame.Visual.SetParent(transform, false); frame.Visual.gameObject.layer = body.gameObject.layer;
            }
            // The broad original casting seats on each rear chest: reuse it as the
            // HP/rear feed foot. Its inlet points forward into the low run.
            var source = native.OrderBy(n => n.Side).First();
            foreach (int side in new[] { -1, 1 })
            {
                var rear = fixedChests.Where(c => c.Side == side).OrderBy(c => c.Top.z).First();
                var cylinder = pairs.First(p => p.Chest == rear).Cylinder;
                var forward = rear.Forward; var up = rear.Up;
                if (rear.Top.z < ArticulatedSteamRoute.AshPanFront)
                {
                    // Under the firebox the broad original casting reaches back
                    // into the native injector pipes (z1.25-1.38): the feed drops
                    // straight onto a boss on the chest top instead.
                    rear.HasManifold = true; rear.ManifoldForward = up;
                    rear.ManifoldInlet = rear.Top + up * .075f;
                    continue;
                }
                var rotation = Quaternion.LookRotation(forward, up);
                float s = Math.Max(MinimumVisualScale, cylinder.Scale);
                var scale = new Vector3(side * s, s, s);
                var manifold = Visual("original rear intake manifold", cylinder.NoseShortening > 0f ? CompactManifold(cylinder.NoseShortening) : ManifoldAsset, native.Single(n => n.Side == side), frames[rear.Owner].Visual);
                manifold.localRotation = rotation; manifold.localScale = scale;
                manifold.localPosition = rear.Top - rotation * Vector3.Scale(SteamPipeShape.NativeManifoldLower, scale);
                var seat = manifold.localPosition + manifold.localRotation * Vector3.Scale(SteamPipeShape.NativeManifoldLower, scale);
                seatGap = Math.Max(seatGap, (seat - rear.Top).magnitude);
                rear.HasManifold = true; rear.ManifoldForward = forward;
                rear.ManifoldInlet = manifold.localPosition + manifold.localRotation * Vector3.Scale(SteamPipeShape.ShortenManifold(SteamPipeShape.NativeManifoldInlet, cylinder.NoseShortening), scale);
                cylinder.Manifold = manifold;
            }

            // Retained neck: cut as low as the fixed run allows.
            Exception last = null;
            foreach (float cut in ArticulatedNeckCuts)
            {
                try
                {
                    var reducers = new (Vector3 Start, Vector3 Joint, Vector3 Direction, float Radius)[2];
                    foreach (var pipe in native)
                    {
                        int index = pipe.Side > 0 ? 1 : 0;
                        NeckSection(pipe, cut, out var joint, out var direction, out float neckRadius);
                        input.NeckStart[index] = joint - direction * .015f;
                        input.NeckDirection[index] = direction;
                        reducers[index] = (input.NeckStart[index], joint, direction, neckRadius);
                    }
                    var candidate = ArticulatedSteamRoute.Build(input);
                    var builders = BuildMeshes(candidate, radius, reducers, out var moving);
                    foreach (var pipe in native) NativeNeck(pipe, cut, false, out _, out _, out _);
                    design = candidate;
                    for (int i = 0; i < 2; i++) neckStarts[i] = input.NeckStart[i];
                    Commit(builders, moving, source);
                    PoseArticulated();
                    return;
                }
                catch (InvalidOperationException error) { last = error; }
                catch (ArgumentException error) { last = error; }
            }
            throw new InvalidOperationException("Articulated steam route has no fit at any neck cut: " + last?.Message, last);
        }

        // Inner face of a chest at its steam level, for saddle castings.
        private static float InnerFace(Cylinder c, Matrix4x4 rest, Vector3 top)
        {
            if (c.CasingVertices == null) return ArticulatedSteamRoute.DefaultChestInnerX;
            float best = float.PositiveInfinity, level = top.y - .14f;
            foreach (var v in c.CasingVertices)
            {
                var p = rest.MultiplyPoint3x4(v);
                if (Math.Abs(p.y - level) < .09f && Math.Abs(p.z - top.z) < .30f && p.x * c.Side > .3f) best = Math.Min(best, p.x * c.Side);
            }
            return float.IsInfinity(best) ? ArticulatedSteamRoute.DefaultChestInnerX : Math.Max(.45f, Math.Min(1.0f, best));
        }

        private sealed class MovingMesh
        {
            internal string Name; internal SteamDuctMesh.Builder Builder; internal object Spec; internal bool Sleeve;
        }
        private Dictionary<ArticulatedSteamRoute.Owner, SteamDuctMesh.Builder> BuildMeshes(ArticulatedSteamRoute.Design candidate, float radius,
            (Vector3 Start, Vector3 Joint, Vector3 Direction, float Radius)[] reducers, out List<MovingMesh> moving)
        {
            var builders = new Dictionary<ArticulatedSteamRoute.Owner, SteamDuctMesh.Builder>();
            SteamDuctMesh.Builder For(ArticulatedSteamRoute.Owner owner)
            {
                if (!builders.TryGetValue(owner, out var b)) { b = new SteamDuctMesh.Builder(Template); b.Clear(); builders[owner] = b; }
                return b;
            }
            var bodyBuilder = For(ArticulatedSteamRoute.Owner.Body);
            foreach (var reducer in reducers)
            {
                float neckRadius = Math.Min(reducer.Radius, .0741f);
                float length = Math.Max(.06f, 2.1f * Math.Abs(radius - neckRadius));
                bodyBuilder.Reducer(reducer.Start - reducer.Direction * length, reducer.Start, neckRadius, radius);
            }
            foreach (var run in candidate.Runs)
            {
                var b = For(run.Owner);
                try { Rounded(b, run.Points, run.Radius, run.CapStart, run.CapEnd); }
                catch (InvalidOperationException error)
                {
                    throw new InvalidOperationException(run.Name + " [" + string.Join(" ", run.Points.Select(p => $"({p.x:0.000},{p.y:0.000},{p.z:0.000})")) + "]: " + error.Message, error);
                }
                EndGap(b, run.Points[0], run.Points[run.Points.Length - 1]);
            }
            foreach (var casting in candidate.Castings)
            {
                var b = For(casting.Owner);
                if (casting.OriginalCollar) b.Collar(casting.Centre, casting.Axis, casting.CollarRadius);
                else b.Revolve(casting.Centre, casting.Axis, casting.Stations);
            }
            foreach (var joint in candidate.Joints)
            {
                var b = For(joint.Owner);
                b.Revolve(joint.Centre, joint.Axis, joint.Cup ? ArticulatedSteamRoute.Cup(joint.PipeRadius) : ArticulatedSteamRoute.Housing(joint.PipeRadius));
                b.Sphere(joint.Centre, joint.BallRadius, joint.Axis);
            }
            // Rear feed collars where the low run meets each original manifold.
            foreach (var run in candidate.Runs.Where(r => r.Name.EndsWith("fixed live-steam run", StringComparison.Ordinal)))
            {
                var end = run.Points[run.Points.Length - 1]; var before = run.Points[run.Points.Length - 2];
                For(run.Owner).Collar(end + Unit(before - end) * .022f, Unit(before - end), run.Radius);
            }
            moving = new List<MovingMesh>();
            foreach (var rocker in candidate.Rockers)
            {
                float ball = rocker.Radius * ArticulatedSteamRoute.BallRatio;
                var link = new SteamDuctMesh.Builder(Template); link.Clear();
                link.Tube(new[] { Vector3.zero, Vector3.forward * rocker.Link }, rocker.Radius, rocker.Radius * 2f);
                link.Sphere(Vector3.forward * rocker.Link, ball, Vector3.forward);
                link.Collar(Vector3.forward * (ball * 1.05f + .03f), Vector3.forward, rocker.Radius);
                moving.Add(new MovingMesh { Name = rocker.Name + " long link", Builder = link, Spec = rocker });
                var arm = new SteamDuctMesh.Builder(Template); arm.Clear();
                float shaft = rocker.Arm - ArticulatedSteamRoute.HousingDepth * ball + .01f;
                if (shaft < .04f) throw new InvalidOperationException("Rocker arm is too short for its knuckle housing.");
                arm.Tube(new[] { Vector3.zero, Vector3.forward * shaft }, rocker.Radius, rocker.Radius * 2f);
                arm.Revolve(Vector3.forward * rocker.Arm, -Vector3.forward, ArticulatedSteamRoute.Cup(rocker.Radius), Vector3.right);
                moving.Add(new MovingMesh { Name = rocker.Name + " rocker", Builder = arm, Spec = rocker });
            }
            foreach (var slip in candidate.Slips)
            {
                var barrel = new SteamDuctMesh.Builder(Template); barrel.Clear();
                barrel.Tube(new[] { Vector3.zero, Vector3.forward * slip.BarrelLength }, slip.Radius, slip.Radius * 2f,
                    capStart: slip.SleeveSwings, capEnd: slip.SleeveSwings);
                moving.Add(new MovingMesh { Name = slip.Name + " barrel", Builder = barrel, Spec = slip });
                if (slip.SleeveSwings)
                {
                    var sleeve = new SteamDuctMesh.Builder(Template); sleeve.Clear();
                    // Close both annular faces of the swinging gland. The outer
                    // casting alone leaves daylight around the inserted tube.
                    var stations = (slip.GlandLength > 0f ? ArticulatedSteamRoute.MouthGland(slip.Radius, slip.SleeveLength, slip.GlandLength)
                        : ArticulatedSteamRoute.Gland(slip.Radius, slip.SleeveLength)).ToList();
                    stations.Insert(0, new Vector2(0f, slip.Radius * .95f));
                    // A mouth gland closes just outside the barrel that runs through it:
                    // its faceted inner edge (13 sides) must clear the barrel's corners.
                    stations.Add(new Vector2(slip.SleeveLength, slip.Radius * (slip.GlandLength > 0f ? 1.06f : .95f)));
                    sleeve.Revolve(Vector3.zero, Vector3.forward, stations);
                    moving.Add(new MovingMesh { Name = slip.Name + " packed sleeve", Builder = sleeve, Spec = slip, Sleeve = true });
                }
            }
            return builders;
        }

        private void Commit(Dictionary<ArticulatedSteamRoute.Owner, SteamDuctMesh.Builder> builders, List<MovingMesh> moving, NativePipe source)
        {
            foreach (var pair in builders)
            {
                if (pair.Value.Vertices.Count == 0) continue;
                var duct = NewDuct(pair.Key.ToString().ToLowerInvariant() + " steam castings and runs", source, frames[pair.Key].Visual);
                duct.Builder = pair.Value; duct.Upload();
            }
            foreach (var item in moving)
            {
                var duct = NewDuct(item.Name, source);
                duct.Builder = item.Builder; duct.Upload();
                var t = renderers[renderers.Count - 1].transform;
                if (item.Spec is ArticulatedSteamRoute.Rocker rocker)
                {
                    var posed = rockers.FirstOrDefault(p => p.Spec == rocker);
                    if (posed == null) rockers.Add(posed = new PosedRocker { Spec = rocker, Knuckle = rocker.RestKnuckle });
                    if (posed.Link == null) posed.Link = t; else posed.Arm = t;
                }
                else if (item.Spec is ArticulatedSteamRoute.Slip slip)
                {
                    var posed = slips.FirstOrDefault(p => p.Spec == slip);
                    if (posed == null) slips.Add(posed = new PosedSlip { Spec = slip });
                    if (item.Sleeve) posed.Sleeve = t; else posed.Barrel = t;
                }
            }
            foreach (var slip in design.Slips.Where(s => slips.All(p => p.Spec != s))) slips.Add(new PosedSlip { Spec = slip });
        }

        private static void Place(Transform t, Vector3 position, Vector3 forward, Vector3 up)
        {
            forward = Unit(forward);
            if (Math.Abs(Vector3.Dot(forward, Unit(up))) > .97f) up = Math.Abs(forward.y) < .9f ? Vector3.up : Vector3.forward;
            t.localPosition = position; t.localRotation = Quaternion.LookRotation(forward, up); t.localScale = Vector3.one;
        }

        private void PoseArticulated()
        {
            foreach (var frame in frames.Values)
            {
                if (frame.Owner == ArticulatedSteamRoute.Owner.Body) { frame.Pose = Matrix4x4.identity; continue; }
                if (frame.Root == null) throw new InvalidOperationException("An articulated engine root was unloaded.");
                frame.Pose = BodyFrom(frame.Root) * frame.RestInverse;
                frame.Visual.localPosition = frame.Pose.MultiplyPoint3x4(Vector3.zero);
                frame.Visual.localRotation = RotationOf(frame.Pose);
                if (frame.Owner == ArticulatedSteamRoute.Owner.Front || frame.Owner == ArticulatedSteamRoute.Owner.Middle)
                {
                    var f = frame.Pose.MultiplyVector(Vector3.forward);
                    MaximumEngineYawDeg = Math.Max(MaximumEngineYawDeg, Math.Abs((float)(Math.Atan2(f.x, f.z) * 180.0 / Math.PI)));
                }
            }
            Matrix4x4 PoseOf(ArticulatedSteamRoute.Owner owner) => frames[owner].Pose;
            float gap = 0f, poseMargin = float.PositiveInfinity, poseEngagement = float.PositiveInfinity, poseTravel = 0f, poseAngle = 0f;
            foreach (var r in rockers)
            {
                var spec = r.Spec;
                var socket = PoseOf(spec.Fixed).MultiplyPoint3x4(spec.Socket);
                var port = PoseOf(spec.Chest).MultiplyPoint3x4(spec.Port);
                var prefer = PoseOf(spec.Chest).MultiplyPoint3x4(spec.RestKnuckle);
                r.Knuckle = ArticulatedSteamRoute.Knuckle(socket, port, spec.Link, spec.Arm, prefer, out float margin, out float miss);
                MinimumRockerMarginM = Math.Min(MinimumRockerMarginM, margin); poseMargin = Math.Min(poseMargin, margin);
                gap = Math.Max(gap, miss);
                Place(r.Link, socket, r.Knuckle - socket, Vector3.up);
                Place(r.Arm, port, r.Knuckle - port, PoseOf(spec.Chest).MultiplyVector(spec.ChestOutward));
                var restDirection = Unit(spec.RestKnuckle - spec.Socket); var direction = Unit(r.Knuckle - socket);
                float angle = (float)(Math.Acos(Math.Max(-1f, Math.Min(1f, Vector3.Dot(restDirection, direction)))) * 180.0 / Math.PI);
                MaximumLinkAngleDeg = Math.Max(MaximumLinkAngleDeg, angle); poseAngle = Math.Max(poseAngle, angle);
                // Fixed lengths: the posed link end and arm end both meet the knuckle.
                var linkEnd = r.Link.localPosition + r.Link.localRotation * (Vector3.forward * spec.Link);
                var armEnd = r.Arm.localPosition + r.Arm.localRotation * (Vector3.forward * spec.Arm);
                SpanLengthErrorM = Math.Max(SpanLengthErrorM, Math.Max((linkEnd - r.Knuckle).magnitude, Math.Max(0f, (armEnd - r.Knuckle).magnitude - miss)));
                gap = Math.Max(gap, (armEnd - r.Knuckle).magnitude);
            }
            foreach (var s in slips)
            {
                var spec = s.Spec;
                var a = PoseOf(spec.A).MultiplyPoint3x4(spec.RestA); var b = PoseOf(spec.B).MultiplyPoint3x4(spec.RestB);
                float span = (b - a).magnitude;
                MaximumGlandTravelM = Math.Max(MaximumGlandTravelM, Math.Abs(span - spec.RestLength)); poseTravel = Math.Max(poseTravel, Math.Abs(span - spec.RestLength));
                float overlap = spec.SleeveSwings ? spec.BarrelLength + spec.SleeveLength - span : spec.BarrelLength - span;
                float limit = spec.SleeveSwings ? Math.Min(spec.BarrelLength, spec.SleeveLength) : spec.SleeveLength;
                MinimumGlandEngagementM = Math.Min(MinimumGlandEngagementM, Math.Min(overlap, limit - overlap));
                poseEngagement = Math.Min(poseEngagement, Math.Min(overlap, limit - overlap));
                if (s.Barrel != null)
                {
                    Place(s.Barrel, a, b - a, Vector3.up);
                    // Keep a minimum insertion on extreme poses. Only the plain
                    // inner tube pays out, never the gland, ball or fixed receiver.
                    // Retain nominal overlap above for travel diagnostics.
                    if (spec.SleeveSwings)
                    {
                        float length = Mathf.Clamp(spec.BarrelLength, span - spec.SleeveLength + .025f, span);
                        s.Barrel.localScale = new Vector3(1f, 1f, length / spec.BarrelLength);
                    }
                }
                if (s.Sleeve != null) Place(s.Sleeve, b, a - b, Vector3.up);
            }
            MaximumGapM = Math.Max(MaximumGapM, Math.Max(gap, seatGap));
            PoseGapM = Math.Max(gap, seatGap); PoseRockerMarginM = poseMargin; PoseGlandEngagementM = poseEngagement;
            PoseGlandTravelM = poseTravel; PoseLinkAngleDeg = poseAngle;
        }
        private void RefreshBounds()
        {
            lod.RecalculateBounds();
            var a = new Bounds(originalReference, Vector3.one * originalSize);
            var b = new Bounds(lod.localReferencePoint, Vector3.one * lod.size);
            a.Encapsulate(b); a.Expand(.2f);
            lod.localReferencePoint = a.center; lod.size = Math.Max(a.size.x, Math.Max(a.size.y, a.size.z));
        }
        internal void Release()
        {
            initialized = false; gameObject.SetActive(false);
            if (lod != null && originalLods != null) { lod.SetLODs(originalLods); lod.localReferencePoint = originalReference; lod.size = originalSize; }
            lod = null; originalLods = null;
            foreach (var mesh in owned) if (mesh != null) Object.Destroy(mesh);
            owned.Clear();
            materialBindings.Clear(); MaterialsChanged = null; car = null;
        }
        private void OnDestroy() => Release();
    }
}
#endif
