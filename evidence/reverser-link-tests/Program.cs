using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using RearrangedS282;
using UnityEngine;

// Offline managed geometry fixture for the Walschaerts Mallet reverser link rod. Synthetic engines
// carry the production reach-rod / lubricator part names and pins; it checks the production
// retarget machinery, not Unity rendering, the Animator or in-game appearance.
internal static class ReverserLinkFixture
{
    const string Reach = "s282_mech_cutoff_rod", Rail = "s282_mech_cutoff_rail", Link = "[Rearranged reverser link]";
    static int checks, poses, cases;
    static float worst;
    static void Check(bool c, string m) { checks++; if (!c) throw new InvalidOperationException(m); }
    static void Near(Vector3 a, Vector3 b, string m, float tol = .0002f) { float e = (a - b).magnitude; worst = Math.Max(worst, e); Check(e < tol, m + " error=" + e); }

    static Mesh Bar(string name, float farZ)
    {
        var mesh = new Mesh { name = name };
        const int stations = 24;
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= stations; i++)
        {
            float z = farZ * i / stations;
            foreach (var (x, y) in new[] { (-.02f, -.02f), (.02f, -.02f), (.02f, .02f), (-.02f, .02f) }) v.Add(new Vector3(x, y, z));
        }
        for (int i = 0; i < stations; i++)
            for (int k = 0; k < 4; k++)
            {
                int a = i * 4 + k, b = i * 4 + (k + 1) % 4, c = a + 4, d = b + 4;
                t.AddRange(new[] { a, b, c, b, d, c });
            }
        mesh.vertices = v.ToArray(); mesh.triangles = t.ToArray(); mesh.RecalculateBounds();
        return mesh;
    }

    static Renderer Part(Transform t, Mesh mesh)
    {
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        return t.gameObject.AddComponent<MeshRenderer>();
    }

    sealed class Engine
    {
        internal readonly Transform drive, rod, rodLod1;
        internal readonly LODGroup lod;
        internal readonly LOD[] nativeLods;
        internal readonly Mesh rodMesh;
        internal Engine(Transform parent, string name, bool left, Vector3 position, float scale)
        {
            drive = new GameObject(name).transform; drive.SetParent(parent, false);
            drive.localPosition = position; drive.localScale = new(left ? -1 : 1, scale, scale);
            var rail = drive.Add(Rail);
            rod = drive.Add(Reach); rod.localPosition = new(.7f, 1.9f, 6.5f);
            rodMesh = Bar("reach", -6.07456827f);
            var r0 = Part(rod, rodMesh);
            rodLod1 = rod.Add(Reach + "_LOD1"); var r1 = Part(rodLod1, Bar("reach lod1", -5.74456787f));
            var lube = rail.Add("s282_mech_lubricator_rod"); var l0 = Part(lube, Bar("lube", 1.9299124f));
            var lube1 = lube.Add("s282_mech_lubricator_rod_LOD1"); var l1 = Part(lube1, Bar("lube lod1", 1.92260874f));
            var parts = drive.Add("LubricatorParts"); var p0 = Part(parts.Add("s282_mech_lubricator_part_1"), Bar("part", .2f));
            lod = drive.gameObject.AddComponent<LODGroup>();
            nativeLods = new[] { new LOD(.4f, new[] { r0, l0, p0 }), new LOD(.1f, new[] { r1, l1 }) };
            lod.SetLODs(nativeLods); lod.size = 40;
        }
    }

    sealed class Car
    {
        internal readonly Transform root = new GameObject("car").transform;
        internal readonly WheelRearranger owner;
        internal readonly Engine frontL, frontR, rearL, rearR;
        internal Car(float scale = .75f, float separation = -8f)
        {
            root.localPosition = new(13, 2, -7); root.localRotation = Quaternion.AngleAxis(19, Vector3.up);
            owner = root.gameObject.AddComponent<WheelRearranger>();
            frontL = new Engine(root, "front L", true, Vector3.zero, scale); frontR = new Engine(root, "front R", false, Vector3.zero, scale);
            rearL = new Engine(root, "rear L", true, new(0, 0, separation), scale); rearR = new Engine(root, "rear R", false, new(0, 0, separation), scale);
            foreach (var rear in new[] { rearL, rearR }) rear.rod.gameObject.SetActive(false);   // as ConfigureMalletDrive does
            owner.driveL = frontL.drive; owner.driveR = frontR.drive;
            owner.malletRearL = rearL.drive; owner.malletRearR = rearR.drive; owner.bigRearL = rearL.drive; owner.bigRearR = rearR.drive;
            owner.lubricator = new GameObject("native oiler").transform; owner.lubricator.SetParent(root, false);
            owner.CacheFixture();
        }
        internal IEnumerable<(Engine front, Engine rear)> Sides => new[] { (frontL, rearL), (frontR, rearR) };
        internal void Update()
        {
            foreach (var engine in new[] { frontL, frontR })
                foreach (var r in engine.drive.GetComponents<DriveRetarget>())
                    typeof(DriveRetarget).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(r, null);
        }
        internal void Articulate(float yaw, float pin = -4f)
        {
            foreach (var engine in new[] { rearL, rearR })
            {
                var turn = Matrix4x4.TRS(new(0, 0, pin), Quaternion.AngleAxis(yaw, Vector3.up), Vector3.one) * Matrix4x4.TRS(new(0, 0, -pin), Quaternion.identity, Vector3.one);
                engine.drive.localPosition = turn.MultiplyPoint3x4(new Vector3(0, 0, -8));
                engine.drive.localRotation = Quaternion.AngleAxis(yaw, Vector3.up);
            }
        }
    }

    static Transform Proxy(Transform source) => source.children.Single(c => c.name.StartsWith("[Rearranged retarget]"));
    static Transform LinkOf(Transform rod) => rod.children.Single(c => c.name == Link);

    static void CheckEnds(Car car, string label)
    {
        foreach (var (front, rear) in car.Sides)
        {
            var proxy = Proxy(LinkOf(front.rod));
            var mesh = proxy.GetComponent<MeshFilter>().sharedMesh;
            float far = mesh.vertices.Max(v => v.z);
            Near(proxy.position, front.rod.position, label + ": link near end sits on the front arm pin");
            Near(proxy.TransformPoint(new Vector3(0, 0, far)), rear.rod.position, label + ": link far end sits on the rear arm pin");
            Check(mesh.vertices.Min(v => v.z) >= -.0001f, label + ": link has no length behind the front pin");
            Check(proxy.GetComponent<MeshRenderer>().enabled, label + ": link renders");
            // The cab reach rod keeps its own single proxy.
            Check(front.rod.children.Count(c => c.name.StartsWith("[Rearranged retarget]")) == 1, label + ": cab reach rod keeps one proxy");
        }
    }

    static void Animate(Car car, float phase)
    {
        // Both engines run the same cutoff clip: same local pin travel, scale and a little rotation.
        var delta = new Vector3(0, .03f * (float)Math.Sin(phase), .05f * (float)Math.Cos(phase));
        foreach (var (front, rear) in car.Sides)
            foreach (var engine in new[] { front, rear })
            {
                engine.rod.localPosition = new Vector3(.7f, 1.9f, 6.5f) + delta;
                engine.rod.localScale = new Vector3(1, 1, 1 - .005f * (1 + (float)Math.Sin(phase)) * .5f);
                engine.rod.localRotation = Quaternion.AngleAxis(.4f * (float)Math.Sin(phase), Vector3.right);
            }
        poses++;
    }

    static void Main(string[] args)
    {
        foreach (int id in new[] { 37, 41, 42, 43, 45, 46, 50 })
            foreach (float rearYaw in new[] { 0f, -11f, 9f })
            {
                var car = new Car();
                car.Articulate(rearYaw);
                var lodBefore = new[] { car.frontL, car.frontR }.Select(e => e.lod.GetLODs().Select(l => l.renderers.ToArray()).ToArray()).ToArray();
                car.owner.ApplyFixture(id); cases++;
                foreach (var (front, rear) in car.Sides)
                {
                    Check(front.drive.GetComponents<DriveRetarget>().Length == 1, id + ": one retarget owner per front drive");
                    Check(front.rod.children.Count(c => c.name == Link) == 1, id + ": exactly one link per side");
                    Check(!rear.rod.gameObject.activeSelf, id + ": rear engine's own cab rod stays hidden");
                    var link = LinkOf(front.rod);
                    var lod0 = front.lod.GetLODs()[0].renderers;
                    Check(lod0.Contains(Proxy(link).GetComponent<MeshRenderer>()) && !lod0.Contains(link.GetComponent<MeshRenderer>()),
                        id + ": link proxy replaces its source in LOD0");
                    Check(!front.lod.GetLODs()[1].renderers.Contains(Proxy(link).GetComponent<MeshRenderer>()), id + ": no coarse link copy");
                }
                car.Update(); CheckEnds(car, id + " yaw " + rearYaw + " rest");
                for (int i = 0; i < 12; i++)
                {
                    Animate(car, i * (float)Math.PI / 6);
                    car.Update(); CheckEnds(car, id + " yaw " + rearYaw + " pose " + i);
                }
                // Articulation changing while running.
                foreach (float swing in new[] { -6f, 0f, 7f })
                {
                    car.Articulate(swing);
                    car.Update(); CheckEnds(car, id + " swing " + swing);
                }
                // Switching away unwinds everything the link added.
                car.owner.SuspendFixture();
                foreach (var (front, rear) in car.Sides)
                {
                    Check(front.drive.GetComponents<DriveRetarget>().Length == 0, id + ": suspend removes the retarget owner");
                    Check(!front.rod.children.Any(c => c.name == Link || c.name.StartsWith("[Rearranged retarget]")), id + ": suspend leaves no link or proxy");
                    Check(ReferenceEquals(front.rod.GetComponent<MeshFilter>().sharedMesh, front.rodMesh), id + ": suspend restores the native reach rod mesh");
                }
                Check(car.owner.LinkObjects == 0, id + ": suspend forgets every link object");
                for (int e = 0; e < 2; e++)
                {
                    var front = e == 0 ? car.frontL : car.frontR;
                    var now = front.lod.GetLODs();
                    for (int l = 0; l < now.Length; l++) Check(now[l].renderers.SequenceEqual(lodBefore[e][l]), id + ": suspend restores native LOD renderers in order");
                }
                // And it can be applied again on the same car.
                car.owner.ApplyFixture(id);
                car.Update(); CheckEnds(car, id + " reapplied");
                car.owner.SuspendFixture();
            }

        // Layouts that must never grow a link.
        foreach (int id in new[] { 0, 10, 31, 32, 36, 38, 39, 40, 47 })
        {
            var car = new Car();
            car.owner.ApplyFixture(id); cases++;
            foreach (var (front, _) in car.Sides) Check(!front.rod.children.Any(c => c.name == Link), id + ": no link outside the Walschaerts articulated layouts");
            car.owner.SuspendFixture();
        }

        // No rear engine yet: nothing is added, nothing throws, the cab reach rod stays bound.
        {
            var car = new Car(); car.owner.malletRearL = car.owner.malletRearR = null;
            car.owner.ApplyFixture(37); cases++;
            foreach (var (front, _) in car.Sides)
            {
                Check(!front.rod.children.Any(c => c.name == Link), "missing rear engine adds no link");
                Check(front.rod.children.Count(c => c.name.StartsWith("[Rearranged retarget]")) == 1, "missing rear engine keeps the cab reach rod");
            }
            car.owner.SuspendFixture();
        }

        // Hidden valve gear: the front rail is off, so the link is not drawn either.
        {
            var car = new Car();
            foreach (var (front, _) in car.Sides) front.drive.Find(Rail).gameObject.SetActive(false);
            car.owner.ApplyFixture(37); cases++;
            foreach (var (front, _) in car.Sides) Check(!front.rod.children.Any(c => c.name == Link), "hidden valve gear shows no link");
            car.owner.SuspendFixture();
        }

        var report = new { checks, cases, poses, worstEndpointErrorMetres = worst };
        File.WriteAllText(args[0], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("Reverser link fixture passed: " + JsonSerializer.Serialize(report));
    }
}
