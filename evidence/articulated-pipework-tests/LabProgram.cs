// 3.2.0 articulated steam pipework fit lab (local evidence; never shipped).
// Drives the production SteamPipePresentation with the 3.1.0 structural
// capture's recorded chest sockets and pins, real engine roots/pins in a
// managed scene, native casing triangles reshaped by the production casing
// helper, and a SYNTHETIC yaw sweep about each recorded pin. Exports body-frame
// meshes, casings, engine poses and route diagnostics for lab.py.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using RearrangedS282;

internal static class LabProgram
{
    static Vector3 V(JsonElement a) => new(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle());
    static Mesh MeshOf(JsonElement a) => new Mesh { vertices = a.GetProperty("vertices").EnumerateArray().Select(V).ToArray(),
        triangles = a.GetProperty("triangles").EnumerateArray().SelectMany(t => t.EnumerateArray().Select(i => i.GetInt32())).ToArray(),
        uv = a.TryGetProperty("uv", out var uv) ? uv.EnumerateArray().Select(p => new Vector2(p[0].GetSingle(), p[1].GetSingle())).ToArray() : new Vector2[a.GetProperty("vertices").GetArrayLength()] };
    static readonly int[] Articulated = { 31, 32, 37, 38, 40, 41, 42, 43, 45, 46, 47, 50, 52, 55 };
    static readonly int[] Compound = { 37, 41, 42, 43, 45, 46, 52 };
    static readonly int[] Franklin = { 31, 32, 38, 40, 47 };
    static int checks;
    static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }

    // Production OutboardPort, on casing vertices relative to the top socket.
    static Vector3 Face(Vector3[] v, int[] t, int side)
    {
        float y = -.16f, z = 0f, outer = float.NegativeInfinity;
        for (int i = 0; i < t.Length; i += 3)
        {
            var a = v[t[i]]; var b = v[t[i + 1]]; var d = v[t[i + 2]];
            float den = (b.z - d.z) * (a.y - d.y) + (d.y - b.y) * (a.z - d.z);
            if (Math.Abs(den) < 1e-9f) continue;
            float u = ((b.z - d.z) * (y - d.y) + (d.y - b.y) * (z - d.z)) / den, w2 = ((d.z - a.z) * (y - d.y) + (a.y - d.y) * (z - d.z)) / den, w = 1f - u - w2;
            if (u < -.0001f || w2 < -.0001f || w < -.0001f) continue;
            outer = Math.Max(outer, side * (u * a.x + w2 * b.x + w * d.x));
        }
        if (float.IsNegativeInfinity(outer)) throw new Exception("No outboard face on casing");
        return new Vector3(side * outer, y, z);
    }

    static void Main(string[] args)
    {
        using var assets = JsonDocument.Parse(File.ReadAllText(args[0]));
        using var fitting = JsonDocument.Parse(File.ReadAllText(args[1]));
        using var casings = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(args[1]), "native-casings.json")));
        using var capture = JsonDocument.Parse(File.ReadAllText(args[2]));
        var output = args[3];
        var only = args.Length > 4 ? args[4].Split(',').Select(int.Parse).ToHashSet() : null;
        foreach (string asset in new[] { "steam_manifold", "steam_transfer" })
            Dummiesman.OBJLoader.Assets[asset + ".obj"] = MeshOf(assets.RootElement.GetProperty("meshes").EnumerateArray().Single(m => m.GetProperty("name").GetString() == asset));
        var late = typeof(SteamPipePresentation).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
        var cases = new List<object>(); var failures = new List<object>();
        var seen = new HashSet<int>();
        foreach (var record in capture.RootElement.GetProperty("arrangements").EnumerateArray())
        {
            int id = record.GetProperty("id").GetInt32();
            if (!Articulated.Contains(id) || (only != null && !only.Contains(id)) || !seen.Add(id)) continue;
            string name = record.GetProperty("name").GetString();
            var steam = record.GetProperty("steamConnections");
            var points = steam.GetProperty("connectionPointsBodyM").EnumerateArray().Select(p => (Side: p.GetProperty("side").GetInt32(), Socket: V(p.GetProperty("cylinder")))).ToArray();
            var pin = V(record.GetProperty("linkageFrames").GetProperty("pinBody"));
            float s = record.GetProperty("converted").GetProperty("forceRadius").GetSingle() / .712f;
            bool franklin = Franklin.Contains(id), compound = Compound.Contains(id);
            var zs = points.Select(p => (float)Math.Round(p.Socket.z, 1)).Distinct().OrderBy(z => z).ToArray();
            bool triplex = zs.Length == 3;

            var car = new GameObject("captured locomotive").AddComponent<TrainCar>(); var body = car.transform.Add("body");
            var lod = body.gameObject.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.5f, new Renderer[] { body.Add("existing").gameObject.AddComponent<MeshRenderer>() }) }); lod.size = 19;
            var native = fitting.RootElement.GetProperty("parts").EnumerateArray().Where(p => p.GetProperty("name").GetString().StartsWith("native-lod0-pipe-")).Select(p => {
                var mesh = MeshOf(p); float lo = mesh.vertices.Min(v => v.y), hi = mesh.vertices.Max(v => v.y);
                var ring = mesh.vertices.Where(v => Math.Abs(v.y - lo) < .003f).Distinct().ToArray();
                var donor = body.Add("material donor").gameObject.AddComponent<MeshRenderer>(); donor.sharedMaterial = new Material();
                return new SteamPipePresentation.NativePipe { Source = mesh, Vertices = mesh.vertices, Lower = ring.Aggregate(Vector3.zero, (a, v) => a + v) / ring.Length, Low = lo, High = hi, Owner = lod, Materials = donor.sharedMaterials, MaterialSource = donor };
            }).ToArray();

            // Engine roots as production: rear fixed; front frame at its pin,
            // root at -pin; triplex middle frame at its pin with the front pin
            // carried on the middle root.
            var rear = body.Add("[Rearranged rear engine]");
            Transform middleFrame = null, middle = null, middlePin = null;
            float middlePinZ = triplex ? zs[0] + .95f : 0f;
            Transform frontParent = body;
            if (triplex)
            {
                middlePin = body.Add("[Rearranged middle articulation pin]"); middlePin.localPosition = new(pin.x, pin.y, middlePinZ);
                middleFrame = body.Add("[Rearranged articulated middle frame]"); middleFrame.localPosition = middlePin.localPosition;
                middle = middleFrame.Add("[Rearranged middle engine]"); middle.localPosition = -middlePin.localPosition;
                frontParent = middle;
            }
            var frontPin = frontParent.Add("[Rearranged articulation pin]"); frontPin.position = body.TransformPoint(pin);
            var frontFrame = frontParent.Add("[Rearranged articulated front frame]"); frontFrame.position = body.TransformPoint(pin);
            var front = frontFrame.Add("[Rearranged front engine]"); front.localPosition = -frontFrame.localPosition;
            if (triplex) front.position = body.TransformPoint(Vector3.zero);

            var nodes = new List<SteamPipePresentation.Cylinder>(); var placed = new List<object>();
            foreach (var p in points)
            {
                float z = (float)Math.Round(p.Socket.z, 1);
                string role = z == zs[zs.Length - 1] ? "front" : z == zs[0] ? "rear" : "middle";
                var owner = role == "front" ? front : role == "rear" ? rear : middle;
                int side = p.Side;
                var source = franklin ? casings.RootElement.GetProperty("sources")[2].GetProperty("parts")[0]
                    : casings.RootElement.GetProperty("sources")[0].GetProperty("parts").EnumerateArray().Single(a => a.GetProperty("name").GetString() == "native-lod0-" + (side > 0 ? "left" : "right"));
                var vertices = source.GetProperty("vertices").EnumerateArray().Select(V).ToArray();
                if (franklin && side < 0) vertices = vertices.Select(v => new Vector3(-v.x, v.y, v.z)).ToArray();
                int[] faces = source.GetProperty("triangles").EnumerateArray().SelectMany(a => a.EnumerateArray().Select(v => v.GetInt32())).ToArray();
                var nativeSource = native.Single(n => n.Side == side);
                var mount = SteamPipeShape.TopSocket(vertices, faces, franklin ? side * 1.09f : nativeSource.Lower.x, franklin ? 9.49f : nativeSource.Lower.z);
                float piston = franklin ? .71f : CylinderCasingShape.NativePistonY;
                float minY = franklin ? vertices.Min(v => v.y) : Math.Min(.2739646f, vertices.Min(v => v.y));
                float targetY = CylinderCasingShape.ComputeTargetY(s, minY, piston, 0);
                float back = vertices.Min(v => v.z) + .16f;
                var corrected = vertices.Select(v => Math.Abs(targetY - s) < .001f ? v : CylinderCasingShape.TransformVertex(v, s, s, targetY, back, back + .20f, piston, franklin)).ToArray();
                var top = mount.Evaluate(corrected);
                var local = corrected.Select(v => new Vector3(v.x - top.x, (v.y - top.y) * s, (v.z - top.z) * s)).ToArray();
                var part = owner.Add(role + " cylinder " + (side > 0 ? "R" : "L"));
                // 3.1.0 recorded the rear top socket and the measured outboard
                // face port of every swinging chest; seat the casing on it.
                var position = role == "rear" ? p.Socket : p.Socket - Face(local, faces, side);
                part.position = body.TransformPoint(position);
                nodes.Add(new SteamPipePresentation.Cylinder { Part = part, Side = side, Scale = Math.Clamp(s, .55f, 1f), Car = car, CasingVertices = local, CasingTriangles = faces });
                placed.Add(new { role, side, top = new[] { position.x, position.y, position.z }, recorded = new[] { p.Socket.x, p.Socket.y, p.Socket.z } });
            }
            var go = body.Add("pipe presentation").gameObject; var actor = go.AddComponent<SteamPipePresentation>();
            var layout = new SteamPipePresentation.Articulation { Id = id, Compound = compound, BoardClear = true, RockerLeanM = id == 55 ? .06f : 0f, Front = front, Middle = middle, Rear = rear, FrontPin = frontPin, MiddlePin = middlePin };
            try { actor.Initialize(body, car, nodes.ToArray(), native, layout); if (actor.Error != null) throw new Exception(actor.Error); }
            catch (Exception error)
            {
                failures.Add(new { id, name, error = error.ToString() });
                Console.WriteLine("FAILED " + id + " " + name + ": " + error.Message);
                actor.Release(); continue;
            }
            Check(actor.ColliderCount == 0, "Pipe collider added");
            Check(actor.UsesArticulatedRoute && actor.ArticulatedFamily == (compound ? "compound receiver" : triplex ? "simple three-engine feed" : "simple two-engine feed"), "Route family mismatch for " + id);
            Check(actor.ChestOwners.Count(c => c.Owner == ArticulatedSteamRoute.Owner.Front) == 2, "Front chests not owned by the front engine");
            Check(actor.ChestOwners.Count(c => c.Owner == ArticulatedSteamRoute.Owner.Middle) == (triplex ? 2 : 0), "Middle chest ownership");
            object Engine(Transform t) => t == null ? null : MatrixOf(body.worldToLocalMatrix * t.localToWorldMatrix);
            object Snapshot(string pose, float frontYaw, float middleYaw) => new {
                pose, frontYawDeg = frontYaw, middleYawDeg = middleYaw, synthetic = frontYaw != 0 || middleYaw != 0,
                gapM = actor.PoseGapM, rockerMarginM = actor.PoseRockerMarginM, glandEngagementM = actor.PoseGlandEngagementM,
                glandTravelM = actor.PoseGlandTravelM, linkAngleDeg = actor.PoseLinkAngleDeg, spanErrorM = actor.SpanLengthErrorM,
                engines = new { front = Engine(front), middle = Engine(middle), rear = Engine(rear) },
                casings = nodes.Select(n => new { side = n.Side, owner = actor.ChestOwners.Single(c => c.Cylinder == n).Owner.ToString(),
                    vertices = n.CasingVertices.Select(v => body.InverseTransformPoint(n.Part.TransformPoint(v))).Select(p => new[] { p.x, p.y, p.z }).ToArray(), triangles = n.CasingTriangles }).ToArray(),
                meshes = go.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh.vertexCount != 0).Select(f => new { name = f.name,
                    vertices = f.sharedMesh.vertices.Select(p => body.InverseTransformPoint(f.transform.TransformPoint(p))).Select(p => new[] { p.x, p.y, p.z }).ToArray(),
                    triangles = f.sharedMesh.triangles }).ToArray() };
            var poses = new List<object> { Snapshot("neutral", 0, 0) };
            Check(actor.MaximumGapM < .003f, "Neutral endpoint gap " + actor.MaximumGapM + " on " + id);
            foreach (float yaw in new[] { -12f, -9f, -6f, -3f, 3f, 6f, 9f, 12f })
            {
                // Synthetic: front yaw about its recorded pin; a triplex middle
                // engine takes half and the front the remainder about its own pin.
                float middleYaw = triplex ? yaw * .5f : 0f, frontYaw = triplex ? yaw * .5f : yaw;
                if (triplex) middleFrame.localRotation = Quaternion.Euler(0, middleYaw, 0);
                frontFrame.localRotation = Quaternion.Euler(0, frontYaw, 0);
                late.Invoke(actor, null);
                Check(actor.Error == null, $"Pose {yaw} on {id}: {actor.Error}");
                Check(actor.SpanLengthErrorM < .003f, "Span changed length on " + id);
                if (Math.Abs(yaw) <= 6f) { Check(actor.PoseGapM < .003f, $"Detached at {yaw} deg on {id}: {actor.PoseGapM}"); }
                poses.Add(Snapshot("synthetic yaw", frontYaw, middleYaw));
            }
            if (middleFrame != null) middleFrame.localRotation = Quaternion.identity;
            frontFrame.localRotation = Quaternion.identity; late.Invoke(actor, null);
            var opening = ArticulatedSteamRoute.FrameBoxOpening(actor.Design);
            cases.Add(new { id, name, compound, franklin, triplex, scale = s, pinZ = pin.z, middlePinZ = triplex ? (float?)middlePinZ : null,
                family = actor.ArticulatedFamily, notes = actor.RouteNotes.ToArray(),
                corridor = new { actor.Design.FixedX, actor.Design.FixedY, actor.Design.LinkY, actor.Design.ReceiverY },
                spans = actor.Spans.Select(p => new { p.Name, owner = p.Owner.ToString(), p.LengthM }).ToArray(),
                renderers = actor.PieceCount, placed, poses,
                frameOpening = new { open = opening.Open, cutZ = opening.CutZ, plates = opening.Plates.Select(p => new[] { p.Rear, p.Front }).ToArray() } });
            Console.WriteLine(opening.Open ? $"{id} frame box opened from z{opening.CutZ:0.000}; plates " + string.Join(", ", opening.Plates.Select(p => $"z{p.Rear:0.00}..{p.Front:0.00}")) : $"{id} frame box left closed");
            Console.WriteLine($"{id} {name}: {actor.ArticulatedFamily}; {actor.PieceCount} renderers; corridor X{actor.Design.FixedX:0.000} Y{actor.Design.FixedY:0.000} link {actor.Design.LinkY:0.000}" +
                (actor.Design.ReceiverY > 0 ? $" receiver {actor.Design.ReceiverY:0.000}" : "") + (actor.RouteNotes.Any() ? "; " + string.Join("; ", actor.RouteNotes) : ""));
            actor.Release();
        }
        File.WriteAllText(output, JsonSerializer.Serialize(new { captureVersion = capture.RootElement.GetProperty("version").GetString(), checks, failures, cases,
            limits = "Production presentation code with recorded 3.1.0 sockets and pins; casings are native triangles reshaped by the production helper and seated on the recorded ports. Yaw poses are SYNTHETIC rotations about recorded pins (triplex middle pin estimated 0.95 m ahead of the rear chest), not native track constraints." },
            new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals }));
        Console.WriteLine($"Exported {cases.Count} articulated cases, {failures.Count} failures, {checks} checks");
        if (failures.Count != 0) Environment.Exit(1);
    }
    static float[] MatrixOf(Matrix4x4 m) => Enumerable.Range(0, 16).Select(i => m[i]).ToArray();
}
