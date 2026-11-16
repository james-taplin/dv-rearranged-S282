// Actual creation, suspension, renderer snapshot and prototype hide statements;
// managed hierarchy/clone stand-ins, native rod triangles. No Unity game run.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using UnityEngine;
using RearrangedS282;

internal static class RendererFixture
{
    internal static int Clones, FailClone, Queries, FailQuery;
    internal static IEnumerable<Transform> Query<T>(IEnumerable<Transform> nodes)
    {
        if (typeof(T) == typeof(Renderer) && ++Queries == FailQuery) throw new InvalidOperationException("Injected renderer capture failure");
        return nodes;
    }
    internal static Transform Clone(Transform source, Transform parent)
    {
        if (++Clones == FailClone) throw new InvalidOperationException("Injected clone failure");
        var children = source.children.ToArray();
        var t = Node(parent, source.name, source.GetComponent<MeshFilter>()?.sharedMesh);
        t.localPosition = source.localPosition; t.localRotation = source.localRotation; t.localScale = source.localScale;
        t.gameObject.SetActive(source.gameObject.activeSelf);
        if (source.GetComponent<MeshRenderer>() is MeshRenderer renderer) t.GetComponent<MeshRenderer>().enabled = renderer.enabled;
        foreach (var child in children) Clone(child, t);
        return t;
    }
    internal static Transform Node(Transform parent, string name, Mesh mesh = null)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, false);
        if (mesh != null) { t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; t.gameObject.AddComponent<MeshRenderer>(); }
        return t;
    }
    static Mesh ReadMesh(string path)
    {
        var vertices = new List<Vector3>(); var triangles = new List<int>();
        foreach (var line in File.ReadLines(path)) {
            var p = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0) continue;
            if (p[0] == "v") vertices.Add(new Vector3(float.Parse(p[1], CultureInfo.InvariantCulture), float.Parse(p[2], CultureInfo.InvariantCulture), float.Parse(p[3], CultureInfo.InvariantCulture)));
            if (p[0] == "f") {
                var face = p.Skip(1).Select(x => int.Parse(x.Split('/')[0], CultureInfo.InvariantCulture) - 1).ToArray();
                for (int i = 1; i + 1 < face.Length; i++) triangles.AddRange(new[] { face[0], face[i], face[i + 1] });
            }
        }
        var mesh = new Mesh { vertices = vertices.ToArray(), triangles = triangles.ToArray() }; mesh.RecalculateBounds(); return mesh;
    }
    static int checks;
    internal static void Check(bool ok, string message) { checks++; if (!ok) throw new InvalidOperationException(message); }
    static void Main(string[] args)
    {
        var native = ReadMesh(args[0]); Check(native.vertices.Length == 508, "Native rod vertex order/count changed");
        var longer = native.Clone(); var v = longer.vertices;
        foreach (var range in new[] { (102, 136), (317, 349), (476, 508) }) for (int i = range.Item1; i < range.Item2; i++) v[i].z -= .15f;
        for (int i = 177; i < 236; i += 2) v[i].z -= .15f;
        longer.vertices = v; longer.RecalculateBounds();
        var nativeBefore = native.vertices.ToArray(); var longerBefore = longer.vertices.ToArray();
        foreach (bool disabledChild in new[] { false, true }) {
            var rig = new WheelRearranger(native, longer, disabledChild);
            rig.Switch("4144"); rig.CheckFourteen("first creation");
            rig.Switch("stock"); rig.CheckHidden("stock");
            rig.Switch("4144"); rig.CheckFourteen("stock return");
            rig.Switch("222"); rig.CheckPrototype();
            rig.Switch("4144"); rig.CheckFourteen("after 2-2-2");
            rig.Switch("4144"); rig.CheckFourteen("repeat conversion");
            rig.Switch("222"); rig.CheckPrototype();
            rig.Switch("stock"); rig.CheckHidden("stock after prototype");
            rig.Switch("4144"); rig.CheckFourteen("second prototype return");
            var fresh = new WheelRearranger(native, longer, disabledChild);
            fresh.Switch("222"); fresh.Switch("4144"); fresh.CheckFourteen("prototype before creation");
        }
        var failure = new WheelRearranger(native, longer, true);
        Clones = 0; FailClone = 5;
        try { failure.Switch("4144"); throw new Exception("Clone fault was not injected"); }
        catch (InvalidOperationException ex) when (ex.Message == "Injected clone failure") { failure.CheckFailedCreation(); }
        finally { FailClone = 0; }
        failure.Switch("4144"); failure.CheckFourteen("retry after creation failure");
        bool capturesLazyStates = typeof(WheelRearranger).GetField("fourteenRendererStates", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) != null;
        if (capturesLazyStates) {
            var captureFailure = new WheelRearranger(native, longer, true);
            Queries = 0; FailQuery = 2;
            try { captureFailure.Switch("4144"); throw new Exception("Capture fault was not injected"); }
            catch (InvalidOperationException ex) when (ex.Message == "Injected renderer capture failure") { captureFailure.CheckFailedCreation(); }
            finally { FailQuery = 0; }
            captureFailure.Switch("4144"); captureFailure.CheckFourteen("retry after partial renderer capture");
        }
        Check(nativeBefore.SequenceEqual(native.vertices) && longerBefore.SequenceEqual(longer.vertices), "Shared rod mesh changed");
        var result = new { passed = true, checks, capturesLazyStates, source = "Extracted production Ensure4144Assets, Suspend4144Geometry, GeometryState renderer capture and actual prototype hide/restore ownership; production OilCupSeat", limitations = "Managed hierarchy/clone stand-ins and native triangles. Creation-time renderer-capture fault applies only to 2.x's local list; 3.x uses its existing general prototype owner. No Unity animation, live cup construction, lids/refilling or gameplay acceptance." };
        File.WriteAllText(args[1], JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(result));
    }
}

namespace RearrangedS282
{
    internal static class DeltaTrailingTruckCompatibility { internal static bool IsPresentation(Transform t) => false; }
    internal static class ArticulatedEffects { internal static bool IsOwnedPresentation(Transform t) => false; }
    internal static class DriveRetarget { internal static void Unbind(Transform t) { } }
    internal partial class WheelRearranger
    {
        private readonly TrainCar car;
        private readonly List<Action> restore = new List<Action>();
        private readonly Transform driveL, driveR, fourthLeftDriveWheel, fourthRightDriveWheel, leftSixAxleSideRod, rightSixAxleSideRod,
            leftThirdBrakeCaliper, rightThirdBrakeCaliper, rightFirstBrakeShoe, leftBrakeShoes, rightBrakeShoes, splitLoco, spark5L, driveAxle4, rearBogie;
        private readonly Mesh native;
        private readonly bool disabledChild;
        internal WheelRearranger(Mesh native, Mesh longer, bool disabledChild)
        {
            this.native = native; this.disabledChild = disabledChild;
            car = new GameObject("car").AddComponent<TrainCar>();
            Transform Node(string name, Mesh mesh = null) => RendererFixture.Node(car.transform, name, mesh);
            driveL = Node("drive L"); driveR = Node("drive R");
            Transform Rod(Transform drive) {
                drive.localScale = new Vector3(drive == driveL ? -1 : 1, .692f, .692f);
                var gameMesh = native.Clone(); gameMesh.isReadable = false;
                var rod = RendererFixture.Node(drive, "s282_mech_wheels_connect", gameMesh);
                rod.localPosition = new Vector3(.976f, .71f, 6.3f); rod.localRotation = Quaternion.Euler(.05f, 0, 0);
                var six = RendererFixture.Node(rod, "six-axle source", longer);
                six.localPosition = new Vector3(-.003f, -.004f, -3.1f); six.localRotation = Quaternion.Euler(0, 0, 180);
                var child = RendererFixture.Node(six, "s282_mech_wheels_connect_LOD1", longer);
                child.GetComponent<MeshRenderer>().enabled = !disabledChild; child.gameObject.SetActive(false); six.gameObject.SetActive(false);
                return six;
            }
            leftSixAxleSideRod = Rod(driveL); rightSixAxleSideRod = Rod(driveR);
            Transform Wheel(Transform drive) {
                var wheel = RendererFixture.Node(drive, "fourth wheel", native);
                var lod = RendererFixture.Node(wheel, "LOD1", native); lod.GetComponent<MeshRenderer>().enabled = !disabledChild;
                return wheel;
            }
            fourthLeftDriveWheel = Wheel(driveL); fourthRightDriveWheel = Wheel(driveR);
            leftThirdBrakeCaliper = Node("left caliper", native); rightThirdBrakeCaliper = Node("right caliper", native);
            rightFirstBrakeShoe = Node("shoe", native); leftBrakeShoes = Node("left shoes"); rightBrakeShoes = Node("right shoes");
            splitLoco = Node("split"); spark5L = Node("spark"); driveAxle4 = Node("fourth axle"); rearBogie = Node("bogie");
            foreach (var t in car.GetComponentsInChildren<Transform>(true)) { var active = t.gameObject.activeSelf; restore.Add(() => t.gameObject.SetActive(active)); }
            CapturePreparedRenderers();
        }
        internal void Switch(string arrangement)
        {
            RestorePrototypeRenderers(); Suspend4144Geometry(); foreach (var action in restore) action();
            if (arrangement == "222") HidePrototypeRenderers();
            if (arrangement == "4144") {
                Ensure4144Assets(new FourteenLayout());
                foreach (var asset in fourteenAssets) asset.gameObject.SetActive(true);
                leftSixAxleSideRod.gameObject.SetActive(false); rightSixAxleSideRod.gameObject.SetActive(false);
            }
        }
        internal void CheckFourteen(string step)
        {
            foreach (var pair in new[] { (seventhLeftDriveWheel, leftSevenAxleSideRod), (seventhRightDriveWheel, rightSevenAxleSideRod) }) {
                foreach (var t in new[] { pair.Item1, pair.Item2 }) {
                    RendererFixture.Check(t.gameObject.activeInHierarchy && t.GetComponent<MeshRenderer>().enabled, step + ": seventh part renderer not restored");
                    var child = t.GetChild(0);
                    RendererFixture.Check(!child.gameObject.activeSelf && child.GetComponent<MeshRenderer>().enabled == !disabledChild, step + ": child renderer/LOD state changed");
                }
                var rod = pair.Item2.parent;
                foreach (float z in new[] { 1.7f, 0f, -1.55f, -3.1f, -4.65f, -6.2f, -7.75f })
                    RendererFixture.Check(OilCupSeat.TryCouplingTop(rod, rod.TransformPoint(new Vector3(.156308f, 0, z)), native, out _), step + ": bearing rejected at " + z);
            }
            RendererFixture.Check(fourteenAssets.Count == 11, step + ": lazy assets duplicated or missing");
        }
        internal void CheckHidden(string step) => RendererFixture.Check(fourteenAssets.All(t => !t.gameObject.activeSelf), step + ": lazy part remains active");
        internal void CheckPrototype() => RendererFixture.Check(new[] { driveL, driveR }.SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(true)).All(r => !r.enabled), "Prototype no longer hides drive renderers");
        internal void CheckFailedCreation()
        {
            RendererFixture.Check(driveAxle7 == null && seventhLeftDriveWheel == null && seventhRightDriveWheel == null, "Failed creation retained lazy roots");
            RendererFixture.Check(fourteenAssets.Count == 0, "Failed creation registered partial assets");
            var states = GetType().GetField("fourteenRendererStates", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.GetValue(this) as System.Collections.ICollection;
            RendererFixture.Check(states == null || states.Count == 0, "Failed creation retained renderer states");
        }
    }
}
