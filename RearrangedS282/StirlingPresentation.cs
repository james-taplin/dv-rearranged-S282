#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // Native donor fitting. Operates after the existing -2 m body recipe:
    // longitudinal coordinates, cab, couplers and body-length save stay native.
    // The trial is deliberately opt-in until James has accepted the fitting.
    internal sealed class StirlingPresentation : MonoBehaviour, IDisposable
    {
        private readonly List<Action> restore = new List<Action>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private StirlingBodywork bodywork;
        private bool disposed;
        internal void BindRunningGear(IEnumerable<Renderer> renderers) => bodywork.BindRunningGear(renderers);

        internal static StirlingPresentation Attach(TrainCar car)
        {
            var owner = car.gameObject.AddComponent<StirlingPresentation>();
            try
            {
                // Load/validate the authored bundle before altering donor renderers.
                owner.bodywork = StirlingBodywork.Attach(car);
                var body = car.transform.Find("LocoS282A_Body");
                if (body == null) throw new InvalidOperationException("Stirling donor body is unavailable.");
                foreach (int lod in new[] { 0, 1 })
                {
                    var level = body.Find("Static_LOD" + lod);
                    if (level == null) throw new InvalidOperationException("Stirling donor LOD is unavailable.");
                    foreach (var filter in level.GetComponentsInChildren<MeshFilter>(true))
                    {
                        string name = filter.name;
                        if (Replaced(name)) { owner.Hide(filter.GetComponent<Renderer>()); continue; }
                        // James, 2 Dec 2026: no front vertical grab rails on the 2-2-2 or 4-2-2
                        // (their contact islands go in StirlingContactGeometry).
                        if (name.StartsWith("s282a_handrail_f", StringComparison.Ordinal)) { owner.Hide(filter.GetComponent<Renderer>()); continue; }
                        if (name == "s282a_air_tank_l" || name == "s282a_air_tank_r")
                        { owner.Shape(car, filter, FitReservoirTankPoint); continue; }
                        if (name == "s282a_air_pump_output_pipe" || name == "s282a_air_pump_to_air_tank_l_pipe")
                        { owner.Shape(car, filter, FitReservoirPipePoint); continue; }
                        if (name == "s282a_body" || name == "s282a_sand_dome" || name == "s282a_stack" || name == "s282a_bell" ||
                            name == "s282a_bell_air_line" || name == "s282a_whistle" || name == "s282a_dynamo" || name == "s282a_dynamo_bracket" ||
                            name.StartsWith("s282_locomotive_smokebox_door", StringComparison.Ordinal) || name.StartsWith("s282_bell_hammer", StringComparison.Ordinal) ||
                            name.StartsWith("s282a_handrail_", StringComparison.Ordinal))
                            owner.Narrow(car, filter, name != "s282a_body");
                        // LocoMeshSplitter hides the native door and draws its
                        // own door and lamp-hood split clones (3.0.8.6 Player.log:
                        // visible at native 1.78 m width). Narrow them as the door.
                        else if (name == "s282a_smokebox_door" || name == "s282a_headlight")
                        {
                            if (filter.sharedMesh != null && filter.sharedMesh.isReadable) owner.Narrow(car, filter, true);
                            else Main.Logger?.Log("2-2-2: split " + name + " mesh is unreadable; left at native width.");
                        }
                    }
                }
                var headlight = car.transform.Find("LocoS282A_Headlights/FrontSide");
                if (headlight != null)
                {
                    var glass = headlight.Find("ext headlights_glass_F")?.GetComponent<MeshFilter>();
                    // A lamp kit (DVCarChanger) can replace the glass under its native name: L-028's
                    // had 294 triangles against the native 98 (James's 3.1.0 structural run, 1 Dec
                    // 2026), and the native export check refused the whole conversion. The glass is
                    // presentation only: leave a non-native glass, and its glare and beams, at
                    // native width. Body contact exports stay strict (MeshFinder).
                    bool narrowGlass = true;
                    if (glass != null)
                    {
                        try { owner.Narrow(car, glass, true); }
                        catch (InvalidOperationException error)
                        {
                            narrowGlass = false;
                            Main.Logger?.Log("2-2-2: headlight glass left at native width (" + error.Message + ").");
                        }
                    }
                    if (narrowGlass)
                    foreach (string name in new[] { "HeadlightHigh/Glare", "HeadlightHigh/VolumetricBeam", "HeadlightsLow/Glare", "HeadlightsLow/VolumetricBeam", "LightLow", "LightHigh" })
                    {
                        var part = headlight.Find(name); if (part == null) continue;
                        var local = part.localPosition;
                        owner.restore.Add(() => { if (part != null) part.localPosition = local; });
                        part.position = car.transform.TransformPoint(NarrowPoint(car.transform.InverseTransformPoint(part.position)));
                    }
                }
                // Coarse native meshes combine the old boards/frame/cylinders.
                // Reuse the now-shaped native LOD1 renderers at those distances
                // until dedicated Stirling coarse meshes are authored.
                var replacement = body.Find("Static_LOD1").GetComponentsInChildren<Renderer>(true)
                    .Where(r => r.enabled && r.gameObject.activeSelf).ToArray();
                foreach (var group in car.GetComponentsInChildren<LODGroup>(true))
                {
                    var original = group.GetLODs();
                    var edited = group.GetLODs();
                    bool changed = false;
                    for (int i = 0; i < edited.Length; i++)
                    {
                        if (!edited[i].renderers.Any(r => r != null && (r.name == "s282_locomotive_body_LOD2" || r.name == "s282_locomotive_body_LOD3"))) continue;
                        edited[i].renderers = edited[i].renderers.Where(r => r != null && r.name != "s282_locomotive_body_LOD2" && r.name != "s282_locomotive_body_LOD3" && r.name != "s282_locomotive_smokebox_door_LOD2")
                            .Concat(replacement).Distinct().ToArray();
                        changed = true;
                    }
                    if (!changed) continue;
                    owner.restore.Add(() => { if (group != null) { group.SetLODs(original); group.RecalculateBounds(); } });
                    group.SetLODs(edited); group.RecalculateBounds();
                }
                foreach (var filter in body.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.name == "s282_locomotive_body_LOD2" || filter.name == "s282_locomotive_body_LOD3" || filter.name == "s282_locomotive_smokebox_door_LOD2") owner.Hide(filter.GetComponent<Renderer>());
                owner.FitPlates(car);
                try { LogFront(car); }
                catch (Exception error) { Main.Logger?.Log("2-2-2 smokebox front report unavailable: " + error.Message); }
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private static bool Replaced(string name) => name == "s282a_running_boards" || name == "s282a_frame_left" || name == "s282a_frame_right" ||
            name == "s282a_subframe_left" || name == "s282a_subframe_right" || name == "s282a_cylinder_l" || name == "s282a_cylinder_r" || name == "s282a_cylinder_cocks" ||
            name == "s282a_dry_pipe_l" || name == "s282a_dry_pipe_r" || name == "s282a_crosshead_guide_l" || name == "s282a_crosshead_guide_r" ||
            name == "s282a_lifting_arm_support_l" || name == "s282a_lifting_arm_support_r" || name == "s282a_reach_rod_support" ||
            name.StartsWith("s282a_suspension_", StringComparison.Ordinal) || name.StartsWith("s282a_trailing_suspension_", StringComparison.Ordinal) ||
            name.StartsWith("s282a_caliper_", StringComparison.Ordinal);

        private void Hide(Renderer renderer)
        {
            if (renderer == null) return;
            bool enabled = renderer.enabled;
            restore.Add(() => { if (renderer != null) renderer.enabled = enabled; });
            renderer.enabled = false;
        }

        // No Z displacement, including the two boiler ends. A short transition
        // forward of the unchanged firebox avoids scaling the cab/backhead.
        internal static Vector3 NarrowPoint(Vector3 point)
        {
            const float centreY = 2.6096185f, nativeRadius = .8362085f, targetRadius = .65f;
            // Finish the firebox shoulder before the driver's rear envelope
            // (z3.8963); otherwise its original width enters the large tyre.
            float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.00f, 3.80f, point.z));
            float scale = Mathf.Lerp(1f, targetRadius / nativeRadius, blend);
            return new Vector3(point.x * scale, centreY + (point.y - centreY) * scale, point.z);
        }

        // Measured original reservoir bounds Z6.935..8.948 crossed the driver's
        // forward rim. Fit the complete donor tank between wheel and cylinder
        // without changing its native diameter. James (21 Nov 2026): tanks and
        // number plates sit above the running board, clear of the motion. The
        // native tank (car Y1.61..2.20, |X|.57..1.02) stands on the board top
        // (Y2.10) and moves .12 m outboard to clear the .65 m barrel
        // (inner |X|.69, outer 1.14, board edge 1.17).
        internal const float ReservoirLift = .49f, ReservoirOutboard = .12f;
        internal static Vector3 FitReservoirPoint(Vector3 point) => new Vector3(
            point.x + (point.x < 0f ? -ReservoirOutboard : point.x > 0f ? ReservoirOutboard : 0f), point.y + ReservoirLift,
            Mathf.LerpUnclamped(7.45f, 8.65f, (point.z - 6.934819f) / (8.948493f - 6.934819f)));
        // James, 3 Dec 2026 (3.1.2): the tank itself is also rolled a quarter turn about its raised axis so the
        // native stand-offs point into the boiler (ReservoirRoll); the number plates use FitReservoirPoint alone.
        internal static Vector3 FitReservoirTankPoint(Vector3 point) => ReservoirRoll.Point(FitReservoirPoint(point),
            ReservoirRoll.NativeAxisX + ReservoirOutboard, ReservoirRoll.NativeAxisY + ReservoirLift);
        // Pump pipes keep their native height beneath the board, under the
        // raised tanks; only their tank ends follow the shortened reservoir.
        internal static Vector3 FitReservoirPipePoint(Vector3 point)
        {
            float blend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8.95f, 10.0f, point.z));
            return point + new Vector3(0f, 0f, -.298493f * blend);
        }

        // Native number plates hang on the outer face of each reservoir
        // ([car plate anchor1/2], car X±1.004 Y1.995 Z7.946); keep them there.
        private void FitPlates(TrainCar car)
        {
            foreach (string name in PlateAnchors.Names)
            {
                var anchor = car.transform.Find(name);
                if (anchor == null) continue;
                var native = PlateAnchors.Native(PlateAnchors.Side(car.transform, anchor));
                restore.Add(() => PlateAnchors.RestoreNative(car != null ? car.transform : null, anchor));
                PlateAnchors.Set(car.transform, anchor, FitReservoirPoint(native));
            }
        }

        // One line per attach: every renderer drawn at the smokebox top front,
        // so an in-game mismatch there names its owner and narrowing state.
        private static void LogFront(TrainCar car)
        {
            var rows = new List<string>();
            foreach (var renderer in car.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || renderer is ParticleSystemRenderer) continue;
                var centre = car.transform.InverseTransformPoint(renderer.bounds.center);
                if (centre.z < 10.2f || centre.y < 2.6f || Mathf.Abs(centre.x) > .8f) continue;
                string path = renderer.name;
                for (var t = renderer.transform.parent; t != null && t != car.transform; t = t.parent) path = t.name + "/" + path;
                var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                rows.Add(path + " [" + (mesh != null ? mesh.name : renderer.GetType().Name) + (renderer.enabled && renderer.gameObject.activeInHierarchy ? "" : ", hidden") +
                    "] y" + renderer.bounds.min.y.ToString("F2") + ".." + renderer.bounds.max.y.ToString("F2") + " width " + renderer.bounds.size.x.ToString("F2"));
            }
            Main.Logger?.Log("2-2-2 smokebox front renderers (" + rows.Count + "): " + string.Join("; ", rows));
        }

        private void Narrow(TrainCar car, MeshFilter filter, bool fitting)
        {
            Shape(car, filter, point => fitting || point.y > 1.55f && Mathf.Abs(point.x) < 1.06f && point.z > 3.0f ? NarrowPoint(point) : point);
        }

        private void Shape(TrainCar car, MeshFilter filter, Func<Vector3, Vector3> map)
        {
            var original = filter.sharedMesh;
            if (original == null) throw new InvalidOperationException("Stirling donor mesh is missing: " + filter.name);
            var readable = original.isReadable ? original : MeshFinder.Instance.ReadableBodyMesh(original);
            var copy = Object.Instantiate(readable);
            meshes.Add(copy);
            var toCar = car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var fromCar = toCar.inverse;
            var vertices = copy.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                var point = toCar.MultiplyPoint3x4(vertices[i]);
                vertices[i] = fromCar.MultiplyPoint3x4(map(point));
            }
            copy.vertices = vertices;
            if (filter.name == "s282a_body")
            {
                StirlingContactGeometry.StripObsoleteBody(copy, toCar);
                var shape = StirlingFirebox.VisibleShape();
                var mesh = new Mesh { name = "Stirling lower firebox" };
                try
                {
                    mesh.SetVertices(shape.Vertices.Select(fromCar.MultiplyPoint3x4).ToList());
                    var frame = new ThreeCylinderParts.Patch(.098f, .978f, .004f, .010f);
                    mesh.SetUVs(0, shape.Uv.Select(frame.Map).ToList());
                    mesh.subMeshCount = copy.subMeshCount;
                    // The split body hangs under a mirrored transform, which Unity culls the other way
                    // round. Without this the casing is inside out and only its far side is drawn.
                    if (toCar.determinant < 0f) shape.Triangles.Reverse();
                    mesh.SetTriangles(shape.Triangles, 0);
                    var fitted = BodyLengthMesh.Merge(new List<Mesh> { copy, mesh }, copy.subMeshCount);
                    meshes[meshes.Count - 1] = fitted;
                    Object.DestroyImmediate(copy);
                    copy = fitted;
                }
                finally { Object.DestroyImmediate(mesh); }
            }
            copy.RecalculateNormals(); copy.RecalculateTangents(); copy.RecalculateBounds();
            copy.name = "Stirling narrow " + filter.name;
            restore.Add(() => { if (filter != null) filter.sharedMesh = original; });
            filter.sharedMesh = copy;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            for (int i = restore.Count - 1; i >= 0; i--) restore[i]();
            restore.Clear();
            BodyLengthPresentation.RefreshGadgetContacts(GetComponent<TrainCar>());
            bodywork?.Dispose(); bodywork = null;
            foreach (var mesh in meshes) if (mesh != null) Object.Destroy(mesh);
            meshes.Clear();
            if (this != null) Object.Destroy(this);
        }
        private void OnDestroy() => Dispose();
    }
}
#endif
