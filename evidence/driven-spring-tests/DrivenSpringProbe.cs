using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;

// James, 24 Nov 2026: one native leaf spring per visible driven axle. Real native
// S282 hierarchy (measured B99 nodes) with the actual Loco Mesh Splitter split bodies
// (their real s282a_suspension_* parts), production WheelRearranger.DrivenSprings code.
// Each case reproduces a layout family's drive/wheel/spring transforms, then checks:
// every visible driver has exactly one active spring centred on its axle at its
// scale (each split-body LOD that has springs), no active spring is left without
// a driver, articulated springs stay with their engine, and copies are destroyed.
public static class DrivenSpringNativeProbe
{
    public static IEnumerator Run(string output) => BodyRecipeProbe.RunDrivenSprings(output);
}

public static partial class BodyRecipeProbe
{
    static readonly Regex WheelName = new Regex(@"^s282_wheels_driving_\d+$");
    static readonly Regex SpringPart = new Regex(@"s282a_suspension_(?<side>[lr])_(?<index>[1-4])$");

    public static IEnumerator RunDrivenSprings(string output)
    {
        string dir = Path.GetDirectoryName(typeof(DrivenSpringNativeProbe).Assembly.Location);
        var config = JObject.Parse(File.ReadAllText(Path.Combine(dir, "recipe-config.json")));
        // Loads the actual LMS splitters (their split-body prefabs), as the Stirling fit fixture does.
        var inspect = InspectBodyNative.Run(Path.Combine(Path.GetDirectoryName(output), "inspect.json")); while (inspect.MoveNext()) yield return inspect.Current;
        foreach (string dependency in new[] { "UnityModManager.dll", "0Harmony.dll" })
            Assembly.LoadFrom(Path.Combine((string)config["managed"], "UnityModManager", dependency));
        core = Assembly.LoadFrom((string)config["core"]); lms = Assembly.LoadFrom(Path.Combine((string)config["lms"], "LocoMeshSplitter.dll"));
        data = JObject.Parse(File.ReadAllText((string)config["native"]));
        var logger = T("Main").GetProperty("Logger", F);
        logger.GetSetMethod(true).Invoke(null, new[] { Activator.CreateInstance(logger.PropertyType, new object[] { "DrivenSpringFixture" }) });
        var template = Template();
        var root = UnityEngine.Object.Instantiate(template); root.name = "[driven spring fixture]"; root.SetActive(false);
        var moving = root.transform.Find("LocoS282A_Body/MovingParts_LOD0");
        var driveL = moving.Find("LocoS282A_Drivetrain L"); var driveR = moving.Find("LocoS282A_Drivetrain R");
        var wheelMesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.up, Vector3.forward }, triangles = new[] { 0, 1, 2 } };
        foreach (var drive in new[] { driveL, driveR })
            for (int i = 1; i <= 4; i++)
            {
                var wheel = drive.Find("s282_wheels_driving_" + i);
                wheel.gameObject.AddComponent<MeshFilter>().sharedMesh = wheelMesh; wheel.gameObject.AddComponent<MeshRenderer>();
            }
        var runner = (Behaviour)root.AddComponent(T("WheelRearranger")); runner.enabled = false;
        Set(runner, "driveL", driveL); Set(runner, "driveR", driveR);
        root.SetActive(true);
        Call(T("WheelRearranger"), "CacheDrivenSprings", runner);

        // Independent stock datum: each native spring's axle centre in its own frame.
        var springs = root.GetComponentsInChildren<Transform>(true).Where(t => SpringPart.IsMatch(t.name)).ToArray();
        var lodsWithSprings = springs.Select(Coarse).Distinct().ToArray();
        Check(springs.Length == 8 * lodsWithSprings.Length && lodsWithSprings.Contains(false), "Actual LMS split body has four native springs a side: " + springs.Length);
        var axleInPart = new Dictionary<(bool, string, int), Vector3>(); var stockLength = new Dictionary<(bool, string, int), float>();
        foreach (var s in springs)
        {
            var key = Key(s); var wheel = (key.Item2 == "l" ? driveL : driveR).Find("s282_wheels_driving_" + key.Item3);
            axleInPart[key] = s.InverseTransformPoint(wheel.position);
            stockLength[key] = root.transform.InverseTransformVector(s.TransformVector(Vector3.forward)).magnitude;
            // LMS split meshes keep the whole body's vertex buffer; use the vertices this part draws.
            var centre = UsedBounds(s.GetComponent<MeshFilter>().sharedMesh, s, root.transform).center;
            Check(Mathf.Abs(centre.z - root.transform.InverseTransformPoint(wheel.position).z) < .03f, "Native spring is centred on its own axle: " + s.name);
        }
        var poses = root.GetComponentsInChildren<Transform>(true).ToDictionary(t => t, t => (t.parent, t.localPosition, t.localRotation, t.localScale, t.gameObject.activeSelf));
        var extras = new List<GameObject>();
        var results = new JArray();

        void Reset()
        {
            Call(T("WheelRearranger"), "SuspendDrivenSprings", runner);
            // Native parts first (some sit under fixture engine roots), then the fixture extras.
            foreach (var p in poses)
            {
                if (p.Key.parent != p.Value.parent) p.Key.SetParent(p.Value.parent, false);
                p.Key.localPosition = p.Value.localPosition; p.Key.localRotation = p.Value.localRotation; p.Key.localScale = p.Value.localScale;
                p.Key.gameObject.SetActive(p.Value.activeSelf);
            }
            foreach (var e in extras) { e.SetActive(false); UnityEngine.Object.DestroyImmediate(e); }
            extras.Clear();
        }
        Transform AddWheel(Transform drive, int number, float z)
        {
            var wheel = UnityEngine.Object.Instantiate(drive.Find("s282_wheels_driving_4").gameObject, drive).transform;
            wheel.name = "s282_wheels_driving_" + number; wheel.localPosition = new Vector3(0f, .7121298f, z); extras.Add(wheel.gameObject); return wheel;
        }
        void Drives(float z, float scale)
        {
            driveL.localPosition = driveR.localPosition = new Vector3(0f, 0f, z);
            driveL.localScale = new Vector3(-1f, scale, scale); driveR.localScale = new Vector3(1f, scale, scale);
        }
        void Wheels(params int[] hidden)
        {
            foreach (var drive in new[] { driveL, driveR }) foreach (int n in hidden) drive.Find("s282_wheels_driving_" + n).gameObject.SetActive(false);
        }
        // Articulated: springs 1-2 travel under an engine root (as MoveArticulatedPart /
        // MapMalletPart do); a rear engine is a drive copy with copied springs.
        Transform Engine(string name, float z)
        {
            var engine = new GameObject(name).transform; engine.SetParent(root.transform.Find("LocoS282A_Body"), false); extras.Add(engine.gameObject);
            engine.localPosition = Vector3.forward * z; return engine;
        }

        void Verify(string label, int expectedDrivers, Func<Transform, Transform, bool> parentRule = null)
        {
            var visible = root.GetComponentsInChildren<Transform>(false).Where(t => WheelName.IsMatch(t.name) &&
                t.GetComponent<MeshFilter>()?.sharedMesh != null && t.GetComponent<MeshRenderer>()?.enabled == true).ToList();
            Check(visible.Count == 2 * expectedDrivers, label + ": fixture shows " + expectedDrivers + " drivers a side (" + visible.Count + ")");
            var active = root.GetComponentsInChildren<Transform>(false).Where(t => SpringPart.IsMatch(t.name) && t.GetComponent<MeshRenderer>() != null).ToList();
            var used = new HashSet<Transform>(); float worst = 0f;
            foreach (bool coarse in lodsWithSprings)
                foreach (var wheel in visible)
                {
                    string side = root.transform.InverseTransformVector(wheel.TransformVector(Vector3.right)).x < 0f ? "l" : "r";
                    var axle = root.transform.InverseTransformPoint(wheel.position);
                    float scale = root.transform.InverseTransformVector(wheel.TransformVector(Vector3.up)).magnitude;
                    var on = active.Where(s => Coarse(s) == coarse && Key(s).Item2 == side).Select(s =>
                    {
                        var key = Key(s); var at = root.transform.InverseTransformPoint(s.TransformPoint(axleInPart[key]));
                        float k = root.transform.InverseTransformVector(s.TransformVector(Vector3.forward)).magnitude / stockLength[key];
                        return (s, error: Mathf.Max(Mathf.Max(Mathf.Abs(at.z - axle.z), Mathf.Abs(at.y - axle.y)), Mathf.Max(Mathf.Abs(at.x - axle.x), Mathf.Abs(k - scale))));
                    }).Where(p => p.error < .002f).ToList();
                    Check(on.Count == 1, label + ": exactly one " + (coarse ? "LOD1" : "LOD0") + " spring on the " + side + " driver at z" + axle.z.ToString("F3") + " (" + on.Count + ")");
                    used.Add(on[0].s); worst = Mathf.Max(worst, on[0].error);
                    if (parentRule != null) Check(parentRule(wheel, on[0].s), label + ": spring follows its engine at z" + axle.z.ToString("F3"));
                }
            var stray = active.Where(s => !used.Contains(s)).ToList();
            Check(stray.Count == 0, label + ": no spring without a driver (" + string.Join(", ", stray.Select(s => s.name)) + ")");
            int copies = active.Count(s => s.name.StartsWith("[Rearranged driven spring]", StringComparison.Ordinal));
            results.Add(new JObject { ["case"] = label, ["driversPerSide"] = expectedDrivers, ["activeSprings"] = active.Count, ["copies"] = copies, ["worstError"] = worst });
        }
        void Place(int id) => Call(T("WheelRearranger"), "ApplyDrivenSprings", runner, id);

        // Stock 2-8-2: all eight kept unchanged.
        Reset(); var before = springs.ToDictionary(s => s, s => s.localToWorldMatrix); Place(10); Verify("2-8-2 stock", 4);
        foreach (var s in springs) Check(s.localToWorldMatrix == before[s], "Stock springs untouched: " + s.name);
        // Show6Drivers (Pacific/Hudson/Scotch): enlarged three-driver drive, first wheel hidden.
        Reset(); Drives(-2.1f, 1.2879f); Wheels(1); Place(4); Verify("4-6-2 (Show6Drivers)", 3);
        // Show4Drivers (4-4-x): 1.42 drive, wheels 1/4 hidden, wheel 2 moved.
        Reset(); Drives(-3.935f, 1.42f); Wheels(1, 4);
        foreach (var d in new[] { driveL, driveR }) d.Find("s282_wheels_driving_2").localPosition = new Vector3(0f, .7121298f, 6.62f);
        Place(0); Verify("4-4-0 (Show4Drivers)", 2);
        // Show8RearDrivers (4-8-x): first wheel hidden, fifth added behind.
        Reset(); Drives(0f, 1f); Wheels(1); AddWheel(driveL, 5, 1.65f); AddWheel(driveR, 5, 1.65f); Place(16); Verify("4-8-2 (Show8RearDrivers)", 4);
        // Ten-coupled: four kept, the fifth gets a copy on its drive.
        Reset(); AddWheel(driveL, 5, 1.65f); AddWheel(driveR, 5, 1.65f); Place(21); Verify("2-10-0 (Show10Drivers)", 5);
        // Twelve small drivers: 0.84 drive, two added wheels; every spring re-placed or copied.
        Reset(); Drives(1.1f, .84f); foreach (var d in new[] { driveL, driveR }) { AddWheel(d, 5, 1.65f); AddWheel(d, 6, .1f); } Place(28); Verify("2-12-0 (Show12SmallDrivers)", 6);
        // High-speed: springs mapped at 1.11 (reservoir clearance) before the drive grows to 1.2765.
        // (PacificHudsonPart.Apply maps them with the right drive, whose stock frame is the car frame.)
        Reset(); Drives(-.9f, 1.11f);
        foreach (var s in springs) { var p0 = s.position; s.localScale = Vector3.Scale(s.localScale, new Vector3(1f, 1.11f, 1.11f)); s.position = driveR.TransformPoint(p0); }
        Drives(-1.3f, 1.2765f); Place(13); Verify("2-8-2 High-speed", 4);
        // Articulated 2-4-4-2 style: springs 1-2 under the front engine root, rear engine copy.
        Reset();
        {
            var front = Engine("[fixture front engine]", 0f);
            foreach (var s in springs.Where(s => Key(s).Item3 <= 2)) s.SetParent(front, true);
            foreach (var s in springs.Where(s => Key(s).Item3 >= 3)) s.gameObject.SetActive(false);
            front.localPosition = Vector3.forward * .35f; Drives(.35f, 1f); Wheels(3, 4);
            var rear = Engine("[fixture rear engine]", -3.5f);
            foreach (var drive in new[] { driveL, driveR })
            {
                var copy = UnityEngine.Object.Instantiate(drive.gameObject, rear).transform; copy.name = "[fixture rear drive " + drive.name + "]";
                copy.localPosition = Vector3.zero; copy.localScale = drive.localScale;
                foreach (int n in new[] { 3, 4 }) copy.Find("s282_wheels_driving_" + n).gameObject.SetActive(false);
            }
            foreach (var s in springs.Where(s => Key(s).Item3 <= 2))
            {
                var c = UnityEngine.Object.Instantiate(s.gameObject, rear).transform; c.name = "[Rearranged rear suspension] " + s.name;
                c.rotation = s.rotation; c.localScale = s.localScale; c.position = s.position + rear.position - front.position;
            }
            Func<Transform, Transform, bool> withEngine = (wheel, spring) => wheel.IsChildOf(rear) ? spring.IsChildOf(rear) : spring.IsChildOf(front);
            Place(31);
            Verify("2-4-4-2 articulated", 4, withEngine);
            // The front engine's third axle reappears (a five-coupled engine's extra axle):
            // its spring must be a copy that travels with the front engine.
            Call(T("WheelRearranger"), "SuspendDrivenSprings", runner);
            foreach (var d in new[] { driveL, driveR }) d.Find("s282_wheels_driving_3").gameObject.SetActive(true);
            foreach (var s in springs.Where(s => Key(s).Item3 >= 3)) s.gameObject.SetActive(false);
            Place(46);
            Verify("articulated extra axle", 5, withEngine);
        }
        Reset();
        yield return null;
        int leftovers = root.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("[Rearranged driven spring]", StringComparison.Ordinal));
        Check(leftovers == 0, "Suspend destroys every driven-spring copy (" + leftovers + " left)");
        foreach (var s in springs) Check(s.gameObject.activeSelf && (s.localToWorldMatrix == before[s]), "Native spring restored by its owner: " + s.name);
        File.WriteAllText(output, new JObject { ["passed"] = true, ["checks"] = checks, ["lodsWithSprings"] = new JArray(lodsWithSprings), ["cases"] = results,
            ["scope"] = "Production WheelRearranger.DrivenSprings on the measured native S282 hierarchy with actual LMS split bodies, in the private Unity runtime. Layout drive/wheel/spring poses are reproduced per family, not produced by the full conversion; no game run." }.ToString());
    }

    static bool Coarse(Transform t) { for (var p = t; p != null; p = p.parent) if (p.name == "Static_LOD1") return true; return false; }
    static (bool, string, int) Key(Transform s) { var m = SpringPart.Match(s.name); return (Coarse(s), m.Groups["side"].Value, int.Parse(m.Groups["index"].Value)); }
}
