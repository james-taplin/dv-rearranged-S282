// 3.2.3 articulated curve lab (local evidence; never shipped). Copy of the
// 3.2.0 pipework lab (articulated-pipework-tests) with RAIL-FITTED poses in
// place of synthetic yaw: an analytic straight joined directly to a circular
// arc (no easement, so entry/exit are worst case) at R35-R60 each way. The
// body chord runs between the native bogie pivots (z3.2/8.0); the production
// ArticulatedRailFit solves each engine line through its powered axles as
// EngineRail does; the rear root is placed as PlaceRear and the next hinges
// are carried on it as SteerArticulatedEngines. Axle stations follow the
// build/3.2.2-coal/sweep.py layout rules on the capture (3.2.3 since 14 Dec
// 2026). Bodies are stretched as the manual body mode does: the production
// BodyPhysicsProfile.Delta and BoilerStretch maps give the route its MapZ (as
// WheelRearranger.ApplySteamConnections) and are exported for curve.py; the
// running gear does not move with the body. CURVE_LAB_STOCK_BODY=1 keeps the
// native length. Meshes are exported once with a body-frame transform per pose.
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using RearrangedS282;

internal static class CurveLabProgram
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
        bool stockBody = Environment.GetEnvironmentVariable("CURVE_LAB_STOCK_BODY") == "1";
        bool topSockets = !capture.RootElement.GetProperty("version").GetString().StartsWith("3.1.");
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
            // 3.2.x captures record every chest's top socket (3.1.0 recorded the outboard face port of the
            // swinging chests). The running-gear run sees each pair a few mm out of line (settled engine yaw):
            // seat each left/right pair symmetrically about the centreline for the straight rest pose.
            if (topSockets)
                points = points.Select(p =>
                {
                    var pair = points.Where(q => Math.Abs(q.Socket.z - p.Socket.z) < .2f).ToArray();
                    if (pair.Length != 2 || pair[0].Side == pair[1].Side) return p;
                    return (p.Side, new Vector3(p.Side * pair.Average(q => Math.Abs(q.Socket.x)), pair.Average(q => q.Socket.y), pair.Average(q => q.Socket.z)));
                }).ToArray();
            var pin = V(record.GetProperty("linkageFrames").GetProperty("pinBody"));
            float s = record.GetProperty("converted").GetProperty("forceRadius").GetSingle() / .712f;
            bool franklin = Franklin.Contains(id), compound = Compound.Contains(id);
            var zs = points.Select(p => (float)Math.Round(p.Socket.z, 1)).Distinct().OrderBy(z => z).ToArray();
            bool triplex = zs.Length == 3;
            var driveL = record.GetProperty("linkageFrames").GetProperty("driveL");
            var (railNodes, samples, middleFromLayout) = Stations(id, pin.z, driveL.GetProperty("scale")[2].GetSingle(), driveL.GetProperty("position")[2].GetSingle());
            // BodyLengthLayout.MapZ for the arrangement's recipe (no pilot stretch or body advance off the Fat Fellow).
            float bodyDelta = stockBody ? 0f : BodyPhysicsProfile.Delta(id);
            var stretchMaps = bodyDelta == 0f ? new BodySectionMap[0] : BoilerStretch.Maps(bodyDelta);
            Func<float, float> mapZ = bodyDelta == 0f ? null : z => { foreach (var m in stretchMaps) z = m.MapZ(z); return z - bodyDelta; };
            Console.WriteLine($"{id} body {(bodyDelta == 0f ? "stock length" : $"delta {bodyDelta:+0.000;-0.000} m, cab z{mapZ(0f):0.000}")}");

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
            // Middle pin from the wheel layout (the pipework lab estimated chest + 0.95 m).
            float middlePinZ = triplex ? middleFromLayout : 0f;
            if (triplex) Console.WriteLine($"{id} middle pin z{middlePinZ:0.000} (pipework lab estimate z{zs[0] + .95f:0.000})");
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
                // face port of every swinging chest; 3.2.x records every top socket.
                var position = role == "rear" || topSockets ? p.Socket : p.Socket - Face(local, faces, side);
                part.position = body.TransformPoint(position);
                nodes.Add(new SteamPipePresentation.Cylinder { Part = part, Side = side, Scale = Math.Clamp(s, .55f, 1f), Car = car, CasingVertices = local, CasingTriangles = faces });
                placed.Add(new { role, side, top = new[] { position.x, position.y, position.z }, recorded = new[] { p.Socket.x, p.Socket.y, p.Socket.z } });
            }
            var go = body.Add("pipe presentation").gameObject; var actor = go.AddComponent<SteamPipePresentation>();
            var layout = new SteamPipePresentation.Articulation { Id = id, Compound = compound, BoardClear = true, RockerLeanM = id == 55 ? .06f : 0f, MapZ = mapZ, Front = front, Middle = middle, Rear = rear, FrontPin = frontPin, MiddlePin = middlePin };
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
            var filters = go.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh.vertexCount != 0).ToArray();
            var meshes = filters.Select(f => new { name = f.name, vertices = f.sharedMesh.vertices.Select(p => new[] { p.x, p.y, p.z }).ToArray(), triangles = f.sharedMesh.triangles }).ToArray();
            var sums = filters.Select(f => Sum(f.sharedMesh.vertices)).ToArray();
            var casingsOut = nodes.Select(n => new { side = n.Side, owner = actor.ChestOwners.Single(c => c.Cylinder == n).Owner.ToString(),
                vertices = n.CasingVertices.Select(p => new[] { p.x, p.y, p.z }).ToArray(), triangles = n.CasingTriangles }).ToArray();
            Console.WriteLine($"STATIONS {id} nodes [{string.Join(" ", railNodes.Select(z => z.ToString("0.00")))}] samples [{string.Join(" ", samples.Select(z => z.ToString("0.00")))}]");
            var rails = new ArticulatedRailFit(railNodes);
            var engineOf = samples.Select(z => Enumerable.Range(0, railNodes.Length - 1).First(k => z <= railNodes[k + 1] + 1e-4f || k == railNodes.Length - 2)).ToArray();
            var poses = new List<object>();
            // Per-slip insertion from the engine poses: overlap of the barrel in its
            // gland. Negative is pulled out past the sleeve; above the limit is bottomed.
            Matrix4x4 BodyOf(Transform t) => body.worldToLocalMatrix * t.localToWorldMatrix;
            var restOf = new Dictionary<ArticulatedSteamRoute.Owner, Matrix4x4> { [ArticulatedSteamRoute.Owner.Rear] = BodyOf(rear).inverse, [ArticulatedSteamRoute.Owner.Front] = BodyOf(front).inverse };
            if (middle != null) restOf[ArticulatedSteamRoute.Owner.Middle] = BodyOf(middle).inverse;
            Vector3 Posed(ArticulatedSteamRoute.Owner o, Vector3 p) => o == ArticulatedSteamRoute.Owner.Body ? p
                : (BodyOf(o == ArticulatedSteamRoute.Owner.Rear ? rear : o == ArticulatedSteamRoute.Owner.Front ? front : middle) * restOf[o]).MultiplyPoint3x4(p);
            object[] Slips() => actor.Design.Slips.Select(spec =>
            {
                float span = (Posed(spec.B, spec.RestB) - Posed(spec.A, spec.RestA)).magnitude;
                float overlap = spec.SleeveSwings ? spec.BarrelLength + spec.SleeveLength - span : spec.BarrelLength - span;
                float limit = spec.SleeveSwings ? Math.Min(spec.BarrelLength, spec.SleeveLength) : spec.SleeveLength;
                return (object)new { name = spec.Name, rest = spec.RestLength, span, overlap, limit };
            }).ToArray();
            object Snapshot(string pose, float radius, int sign, string where, float c, float[] yaws, bool solved, float railErrorMm)
            {
                var rebuilt = new List<object>();
                for (int i = 0; i < filters.Length; i++)
                    if (Math.Abs(Sum(filters[i].sharedMesh.vertices) - sums[i]) > 1e-3f)
                        rebuilt.Add(new { mesh = i, vertices = filters[i].sharedMesh.vertices.Select(p => new[] { p.x, p.y, p.z }).ToArray() });
                return new { pose, radius, sign, where, c, engineYawDeg = yaws, solved, railErrorMm, slips = Slips(),
                    gapM = actor.PoseGapM, rockerMarginM = actor.PoseRockerMarginM, glandEngagementM = actor.PoseGlandEngagementM,
                    glandTravelM = actor.PoseGlandTravelM, linkAngleDeg = actor.PoseLinkAngleDeg, spanErrorM = actor.SpanLengthErrorM,
                    engines = new { front = Engine(front), middle = Engine(middle), rear = Engine(rear) },
                    meshMatrices = filters.Select(f => MatrixOf(body.worldToLocalMatrix * f.transform.localToWorldMatrix)).ToArray(),
                    casingMatrices = nodes.Select(n => MatrixOf(body.worldToLocalMatrix * n.Part.localToWorldMatrix)).ToArray(), rebuilt };
            }
            var restMiddlePin = triplex ? middlePin.localPosition : Vector3.zero;
            void Rest()
            {
                rear.localRotation = Quaternion.identity; rear.localPosition = Vector3.zero;
                if (triplex) { middlePin.localPosition = middleFrame.localPosition = restMiddlePin; middleFrame.localRotation = Quaternion.identity; }
                else frontPin.localPosition = frontFrame.localPosition = pin;
                frontFrame.localRotation = Quaternion.identity;
            }
            poses.Add(Snapshot("straight", 0f, 0, "straight", 0f, new float[railNodes.Length - 1], true, 0f));
            Check(actor.MaximumGapM < .003f, "Neutral endpoint gap " + actor.MaximumGapM + " on " + id);
            // James, 16 Dec 2026: each front saddle arm enters the centre boss's end face level and on its
            // axis, with its elbow outside the boss (a sloped drop left the socket open below the pipe).
            foreach (var arm in actor.Design.Runs.Where(r => r.Name.EndsWith("front saddle arm")))
            {
                var p = arm.Points; var leg = p[p.Length - 1] - p[p.Length - 2];
                Check(Math.Abs(leg.normalized.x) > .9999f, $"{arm.Name} enters the saddle boss off its axis on {id}: last leg {leg}");
                Check(Math.Abs(leg.x) >= ArticulatedSteamRoute.SaddleBossLength * .5f + arm.Radius, $"{arm.Name} elbow inside the saddle boss on {id}");
            }
            foreach (float radius in Radii)
                foreach (int sign in new[] { 1, -1 })
                    foreach (var (where, c) in Positions(railNodes))
                    {
                        bool entry = where != "exit";
                        rails.Clear();
                        var body0 = BodyFrame(c, radius, sign, entry);
                        var observed = samples.Select(z => Lateral(body0, z, c, radius, sign, entry)).ToArray();
                        for (int i = 0; i < samples.Length; i++) rails.Sample(engineOf[i], samples[i], observed[i]);
                        bool solved = rails.Solve();
                        var yaws = Enumerable.Range(0, railNodes.Length - 1).Select(k => solved ? (float)(Math.Asin(rails.Sine(k)) * 180.0 / Math.PI) : 0f).ToArray();
                        float error = 0f;
                        if (solved)
                        {
                            for (int i = 0; i < samples.Length; i++)
                            {
                                int k = engineOf[i]; float b = (samples[i] - railNodes[k]) / (railNodes[k + 1] - railNodes[k]);
                                error = Math.Max(error, Math.Abs((1 - b) * rails.Lateral(k) + b * rails.Lateral(k + 1) - observed[i]) * 1000f);
                            }
                            // PlaceRear, then the hinge chain as SteerArticulatedEngines.
                            var rot0 = Quaternion.AngleAxis(yaws[0], Vector3.up); var end = new Vector3(0f, 0f, railNodes[0]);
                            rear.localRotation = rot0; rear.localPosition = end + Vector3.right * rails.Lateral(0) - rot0 * end;
                            if (triplex)
                            {
                                middlePin.localPosition = middleFrame.localPosition = rear.localPosition + rot0 * restMiddlePin;
                                middleFrame.localRotation = Quaternion.AngleAxis(yaws[1], Vector3.up);
                                frontFrame.localRotation = Quaternion.AngleAxis(yaws[2] - yaws[1], Vector3.up);
                            }
                            else
                            {
                                frontPin.localPosition = frontFrame.localPosition = rear.localPosition + rot0 * pin;
                                frontFrame.localRotation = Quaternion.AngleAxis(yaws[1], Vector3.up);
                            }
                        }
                        else Rest(); // production RestoreEngineSteering
                        late.Invoke(actor, null);
                        Check(actor.Error == null, $"R{radius} {where} {c} on {id}: {actor.Error}");
                        poses.Add(Snapshot($"R{radius:0} {(sign > 0 ? "left" : "right")} {where} tangent z{5.6f - c:0.0}", radius, sign, where, c, yaws, solved, error));
                        Console.WriteLine($"POSE {id} R{radius:0} {(sign > 0 ? "L" : "R")} {where,-6} z{5.6f - c,5:0.0} yaw [{string.Join(" ", yaws.Select(y => y.ToString("+0.00;-0.00")))}] {(solved ? "" : "UNSOLVED ")}rail {error:0.0} mm gap {actor.PoseGapM * 1000:0.0} mm rocker {actor.PoseRockerMarginM * 1000:0} mm gland {actor.PoseGlandEngagementM * 1000:0} mm; " + string.Join("; ", actor.Design.Slips.Select(sp => { float span = (Posed(sp.B, sp.RestB) - Posed(sp.A, sp.RestA)).magnitude; float ov = sp.SleeveSwings ? sp.BarrelLength + sp.SleeveLength - span : sp.BarrelLength - span; float lim = sp.SleeveSwings ? Math.Min(sp.BarrelLength, sp.SleeveLength) : sp.SleeveLength; return $"{sp.Name} {ov * 1000:0}/{lim * 1000:0}"; })));
                    }
            Rest(); late.Invoke(actor, null);
            var opening = ArticulatedSteamRoute.FrameBoxOpening(actor.Design);
            cases.Add(new { id, name, compound, franklin, triplex, scale = s, pinZ = pin.z, bodyDelta,
                stretchMaps = stretchMaps.Select(m => new { rear = m.RearZ, front = m.FrontZ, delta = m.DeltaM }).ToArray(), middlePinZ = triplex ? (float?)middlePinZ : null,
                family = actor.ArticulatedFamily, notes = actor.RouteNotes.ToArray(),
                corridor = new { actor.Design.FixedX, actor.Design.FixedY, actor.Design.LinkY, actor.Design.ReceiverY },
                spans = actor.Spans.Select(p => new { p.Name, owner = p.Owner.ToString(), p.LengthM }).ToArray(),
                renderers = actor.PieceCount, placed, poses, meshes,
                route = new {
                    runs = actor.Design.Runs.Select(r => new { name = r.Name, owner = r.Owner.ToString(), points = r.Points.Select(p => new[] { p.x, p.y, p.z }).ToArray(), radius = r.Radius }).ToArray(),
                    joints = actor.Design.Joints.Select(j => new { name = j.Name, owner = j.Owner.ToString(), centre = new[] { j.Centre.x, j.Centre.y, j.Centre.z } }).ToArray(),
                    castings = actor.Design.Castings.Select(c => new { name = c.Name, owner = c.Owner.ToString(), centre = new[] { c.Centre.x, c.Centre.y, c.Centre.z } }).ToArray() }, casings = casingsOut, railNodes, samples, engineOf,
                frameOpening = new { open = opening.Open, cutZ = opening.CutZ, plates = opening.Plates.Select(p => new[] { p.Rear, p.Front }).ToArray() } });
            Console.WriteLine(opening.Open ? $"{id} frame box opened from z{opening.CutZ:0.000}; plates " + string.Join(", ", opening.Plates.Select(p => $"z{p.Rear:0.00}..{p.Front:0.00}")) : $"{id} frame box left closed");
            Console.WriteLine($"{id} {name}: {actor.ArticulatedFamily}; {actor.PieceCount} renderers; corridor X{actor.Design.FixedX:0.000} Y{actor.Design.FixedY:0.000} link {actor.Design.LinkY:0.000}" +
                (actor.Design.ReceiverY > 0 ? $" receiver {actor.Design.ReceiverY:0.000}" : "") + (actor.RouteNotes.Any() ? "; " + string.Join("; ", actor.RouteNotes) : ""));
            actor.Release();
        }
        File.WriteAllText(output, JsonSerializer.Serialize(new { captureVersion = capture.RootElement.GetProperty("version").GetString(), checks, failures, cases,
            stockBody, limits = "Production presentation code with recorded sockets and pins from the capture named in captureVersion; casings are native triangles reshaped by the production helper and seated on the recorded ports. Poses are rail fits on an analytic straight-to-arc track (no easement) with the production ArticulatedRailFit and PlaceRear/hinge chain; axle stations from sweep.py layout rules; body chord between bogie pivots z3.2/8.0. Body stretch per the manual body mode (production Delta and BoilerStretch) unless stockBody." },
            new JsonSerializerOptions { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals }));
        Console.WriteLine($"Exported {cases.Count} articulated cases, {failures.Count} failures, {checks} checks");
        if (failures.Count != 0) Environment.Exit(1);
    }
    static float[] MatrixOf(Matrix4x4 m) => Enumerable.Range(0, 16).Select(i => m[i]).ToArray();
    static float Sum(Vector3[] v) { double t = 0; foreach (var p in v) t += p.x * 1.3 + p.y * 1.7 + p.z * 1.1; return (float)t; }

    // James, 14 Dec 2026: R35 is the tightest curve in the game (one only); all others R45-R50+.
    static readonly float[] Radii = { 35f, 45f, 50f };
    // Tangent point stepped through the body station span covering every powered
    // axle and both bogie pivots: entry (arc ahead of it), steady (whole
    // locomotive on the arc) and exit (arc behind it). c is the arc distance of
    // the body centre (z5.6) from the tangent point.
    static (string, float)[] Positions(float[] nodes)
    {
        float lo = Math.Min(nodes[0], 3.2f) - .5f, hi = Math.Max(nodes[nodes.Length - 1], 8.0f) + .5f;
        var tangent = Enumerable.Range(0, 6).Select(i => lo + (hi - lo) * i / 5f).ToArray();
        return tangent.Select(t => ("entry", 5.6f - t)).Concat(new[] { ("steady", 60f) }).Concat(tangent.Select(t => ("exit", 5.6f - t))).ToArray();
    }
    // Track point at arc distance t: x lateral (+ right), z forward. Arc on t>0 (entry) or t<0 (exit).
    static Vector3 Track(float t, float radius, int sign, bool entry)
    {
        if (entry ? t <= 0f : t >= 0f) return new Vector3(0f, 0f, t);
        double a = t / radius;
        return new Vector3((float)(-sign * radius * (1 - Math.Cos(a))), 0f, (float)(radius * Math.Sin(a)));
    }
    struct Frame { internal Vector3 O, F, X; }
    static Frame BodyFrame(float c, float radius, int sign, bool entry)
    {
        var a = Track(c + 2.4f, radius, sign, entry); var b = Track(c - 2.4f, radius, sign, entry);
        var f = (a - b).normalized;
        return new Frame { F = f, X = new Vector3(f.z, 0f, -f.x), O = (a + b) * .5f - f * 5.6f };
    }
    static float Lateral(Frame body, float z, float c, float radius, int sign, bool entry)
    {
        var q = body.O + body.F * z; float t = c + (z - 5.6f);
        for (int i = 0; i < 6; i++)
        {
            var tangent = (Track(t + .01f, radius, sign, entry) - Track(t - .01f, radius, sign, entry)).normalized;
            t += Vector3.Dot(q - Track(t, radius, sign, entry), tangent);
        }
        return Vector3.Dot(Track(t, radius, sign, entry) - body.O, body.X);
    }

    // build/3.2.2-coal/sweep.py layout(): powered axle stations and pins per engine.
    static (float[] Nodes, float[] Samples, float MiddlePin) Stations(int id, float p, float s, float o)
    {
        var pins = new List<float> { p }; List<float[]> groups;
        if (id == 31 || id == 32) groups = new List<float[]> { new[] { 1.65f, 3.35f }, id == 31 ? new[] { 6.3f, 8f } : new[] { 6.06f, 7.76f } };
        else if (id == 38 || id == 40 || id == 47)
        {
            float last = o + 6.30f * s;
            float frank = (o - (id == 40 ? .85f : .25f) - s * (id == 47 ? .1f : .45f)) / (1 - s);
            float step = (frank - 6.3f - (id == 47 ? .10f : .45f) + .71f) * s + (id == 40 ? .25f : .08f);
            groups = new[] { 2, 1, 0 }.Select(k => id == 47 ? new[] { last - k * step, last + 1.7f * s - k * step } : new[] { last - k * step }).ToList();
            pins = new List<float> { p - step, p };
        }
        else
        {
            var (n, m) = id switch { 37 => (3, 3), 42 => (3, 4), 45 => (3, 3), 46 => (5, 5), 50 => (3, 3), 52 => (3, 3), _ => (4, 4) };
            float[] Wheels(int count, float off) => new[] { count == 3 ? 7.8505f : 8f, 6.3f, 4.7495f, 3.2f, 1.65f }.Take(count).Select(x => off + s * x).OrderBy(x => x).ToArray();
            var front = Wheels(n, o); var rear = Wheels(m, 2 * p - front[0] - 10.22005f * s);
            groups = new List<float[]> { rear, front };
        }
        var z = groups.SelectMany(g => g).ToArray();
        var nodes = new[] { z.Min() }.Concat(pins).Concat(new[] { z.Max() }).ToArray();
        var samples = z.Length == groups.Count ? z.Concat(pins).ToArray() : z;
        return (nodes, samples, pins.Count > 1 ? pins[0] : 0f);
    }
}
