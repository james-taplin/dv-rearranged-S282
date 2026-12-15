// Runs the production AirLineRoute on the native LMS split-body vertices (car metres), with the
// reservoirs moved as the conversions move them. args: lms-lod0.json lms-lod1.json [picture.json]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RearrangedS282;
using UnityEngine;

internal static class Program
{
    private static int checks;
    private static void Check(bool value, string label) { if (!value) throw new Exception(label); checks++; }

    private sealed class Part { internal Vector3[] Car; internal int[][] Triangles; }

    private static Dictionary<string, Part> Load(string path)
    {
        var parts = new Dictionary<string, Part>();
        foreach (var e in JsonDocument.Parse(File.ReadAllText(path).TrimStart('﻿')).RootElement.EnumerateArray())
            parts[e.GetProperty("part").GetString()] = new Part
            {
                Car = e.GetProperty("carVertices").EnumerateArray()
                    .Select(v => new Vector3(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle())).ToArray(),
                Triangles = new[] { e.GetProperty("triangles").EnumerateArray().Select(i => i.GetInt32()).ToArray() }
            };
        return parts;
    }

    // Where a conversion puts things; side is -1 left, +1 right.
    private sealed class Scenario
    {
        internal string Name;
        internal Func<float, Vector3, Vector3> Tank = (side, p) => p;
        internal Func<Vector3, Vector3> Body = p => p, Pipe = p => p;
        internal bool Rear, Front;   // expect new tubes at that end
    }

    private static Vector3 Narrow(Vector3 p)   // StirlingPresentation.NarrowPoint, as Narrow applies it
    {
        if (!(p.y > 1.55f && Math.Abs(p.x) < 1.06f && p.z > 3f)) return p;
        float t = Math.Clamp((p.z - 3f) / .8f, 0f, 1f);
        float scale = 1f + (.65f / .8362085f - 1f) * (t * t * (3f - 2f * t));
        return new Vector3(p.x * scale, 2.6096185f + (p.y - 2.6096185f) * scale, p.z);
    }

    private static IEnumerable<Scenario> Scenarios()
    {
        yield return new Scenario { Name = "stock" };
        yield return new Scenario { Name = "high speed", Rear = true, Front = true,
            Tank = (side, p) => p + new Vector3(side * .14f, .49f, 0f) };
        yield return new Scenario { Name = "Turbine", Rear = true, Front = true,
            Tank = (side, p) => new Vector3(side * 1f + (p.x - side * .795f) * .7f, 2.4155f + (p.y - 1.834f) * .7f, p.z) };
        yield return new Scenario { Name = "2-2-2", Rear = true, Front = true,
            Tank = (side, p) => new Vector3(p.x + side * .12f, p.y + .49f, 7.45f + (p.z - 6.934819f) / (8.948493f - 6.934819f) * 1.2f),
            Body = Narrow,
            Pipe = p => { float t = Math.Clamp((p.z - 8.95f) / 1.05f, 0f, 1f); return p + new Vector3(0f, 0f, -.298493f * (1f - t * t * (3f - 2f * t))); } };
        // Tank .1 m back with the line still on its axis: the front stubs now stop short of it.
        yield return new Scenario { Name = "tank 0.1 m back", Front = true, Tank = (side, p) => p - new Vector3(0f, 0f, .1f), Rear = true };
        yield return new Scenario { Name = "tank and pipes 1 m forward", Rear = true,
            Tank = (side, p) => p + new Vector3(0f, 0f, 1f), Pipe = p => p + new Vector3(0f, 0f, 1f) };
    }

    private static void Main(string[] args)
    {
        var lods = new[] { Load(args[0]), Load(args[1]) };
        var picture = new List<object>();
        foreach (var scenario in Scenarios())
            for (int lod = 0; lod < 2; lod++)
            {
                var parts = lods[lod];
                var nipples = new Dictionary<(float, bool), Vector3>();
                var tanks = new Dictionary<float, Vector3[]>();
                foreach (float side in new[] { -1f, 1f })
                {
                    var tank = parts[side < 0 ? "s282a_air_tank_l" : "s282a_air_tank_r"];
                    var moved = tank.Car.Select(p => scenario.Tank(side, p)).ToArray();
                    Check(AirLineRoute.TankEnds(moved, tank.Triangles, out var rear, out var front), "tank ends");
                    nipples[(side, false)] = rear; nipples[(side, true)] = front; tanks[side] = moved;
                    var native = scenario.Tank(side, new Vector3(side * .7955f, 1.831f, 6.945f));
                    Check(new Vector2(native.x - rear.x, native.y - rear.y).magnitude < .012f, $"{scenario.Name} LOD{lod}: nipple on the tank axis {rear.x},{rear.y} v {native.x},{native.y}");
                }

                var drawn = new List<(string, AirLineRoute, Vector3[])>();
                var bodyPart = parts["s282a_body"];
                var body = bodyPart.Car.Select(p => scenario.Body(p)).ToArray();
                var shell = new AirLineRoute(body, bodyPart.Triangles, lod == 0 ? 8 : 5);
                foreach (float side in new[] { -1f, 1f })
                {
                    bool joined = shell.JoinRear(side, nipples[(side, false)]);
                    Check(joined == scenario.Rear, $"{scenario.Name} LOD{lod}: rear line {side} joined={joined}");
                    if (joined) Ends(scenario.Name, shell.Paths.Last(), nipples[(side, false)], +1f);
                }
                bool hasLeft = parts.ContainsKey("s282a_air_pump_to_air_tank_l_pipe");
                Check(hasLeft == (lod == 0), "left pump line is its own part on LOD0 only");
                if (!hasLeft)
                {
                    bool joined = shell.JoinFrontStub(-1f, nipples[(-1f, true)]);
                    Check(joined == scenario.Front, $"{scenario.Name} LOD1: left stub joined={joined}");
                    if (joined) Ends(scenario.Name, shell.Paths.Last(), nipples[(-1f, true)], -1f);
                }
                drawn.Add(("body", shell, body));

                // The old rear line is gone forward of its cut: nothing is left hanging at the old nipple.
                if (scenario.Rear)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var oldEnd = scenario.Body(new Vector3(side * .7955f, 1.831f, 6.94f));
                        var nipple = nipples[(side, false)];
                        if ((oldEnd - nipple).magnitude < .12f) continue;
                        Check(!shell.Faces[0].Where(i => i < body.Length).Any(i => (body[i] - oldEnd).magnitude < .02f),
                            $"{scenario.Name} LOD{lod}: old rear end removed");
                    }

                foreach (float side in new[] { 1f, -1f })
                {
                    string name = side > 0 ? "s282a_air_pump_output_pipe" : "s282a_air_pump_to_air_tank_l_pipe";
                    if (!parts.TryGetValue(name, out var pipe)) continue;
                    var moved = pipe.Car.Select(p => scenario.Pipe(p)).ToArray();
                    var route = new AirLineRoute(moved, pipe.Triangles, lod == 0 ? 8 : 5);
                    bool joined = route.JoinFrontPart(side, nipples[(side, true)]);
                    Check(joined == scenario.Front, $"{scenario.Name} LOD{lod}: pump line {side} joined={joined}");
                    if (joined) Ends(scenario.Name, route.Paths.Last(), nipples[(side, true)], -1f);
                    Check(route.Faces[0].Count >= pipe.Triangles[0].Length, "pump line keeps all of its own pipe");
                    drawn.Add((name, route, moved));
                }

                if (lod == 0)
                {
                    var triangles = new List<object>();
                    void Add(string kind, Vector3 a, Vector3 b, Vector3 c) => triangles.Add(new { kind, p = new[] { new[] { a.x, a.y, a.z }, new[] { b.x, b.y, b.z }, new[] { c.x, c.y, c.z } } });
                    foreach (var (name, route, source) in drawn)
                    {
                        var all = source.Concat(route.Vertices.Select(v => v.IsTube ? v.Position : Vector3.Lerp(source[v.A], source[v.B], v.T))).ToArray();
                        var f = route.Faces[0];
                        for (int i = 0; i < f.Count; i += 3)
                        {
                            Vector3 a = all[f[i]], b = all[f[i + 1]], c = all[f[i + 2]];
                            bool tube = f[i] >= source.Length && route.Vertices[f[i] - source.Length].IsTube;
                            bool near = a.z > 6.3f && a.z < 10.2f && Math.Abs(a.x) > .1f && Math.Abs(a.x) < 1.2f && a.y > 1.1f && a.y < 2.7f;
                            if (tube || name != "body" || near && (b - a).magnitude < .25f && (c - a).magnitude < .25f) Add(tube ? "new" : "old", a, b, c);
                        }
                    }
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var t = parts[side < 0 ? "s282a_air_tank_l" : "s282a_air_tank_r"].Triangles[0];
                        for (int i = 0; i < t.Length; i += 3) Add("tank", tanks[side][t[i]], tanks[side][t[i + 1]], tanks[side][t[i + 2]]);
                    }
                    picture.Add(new { scenario = scenario.Name, triangles });
                }
            }
        CradleSolids();
        ArticulatedPumps(lods, args.Length > 3 ? args[3] : null);
        if (args.Length > 2) File.WriteAllText(args[2], JsonSerializer.Serialize(picture));
        Console.WriteLine($"Air lines: {checks} checks passed.");
    }

    // James, 15 Dec 2026: the compressor cradle's welded pipes are closed solids facing outward:
    // every edge shared by exactly two triangles, and the volume they enclose positive and close to
    // the polygonal tube's own (no hollow ends, nothing inside out). Members in every direction.
    private static void CradleSolids()
    {
        const float r = .018f;
        var members = new[]
        {
            (new Vector3(-.19f, .86f, 10.06f), new Vector3(.19f, .86f, 10.06f)),
            (new Vector3(.19f, .86f, 10.44f), new Vector3(.19f, .86f, 10.06f)),
            (new Vector3(.19f, .86f, 10.44f), new Vector3(.19f, 1.75f, 10.44f)),
            (new Vector3(-.19f, 1.30f, 10.44f), new Vector3(-.44f, 1.30f, 10.50f)),
        };
        foreach (var (a, b) in members)
        {
            var host = new[] { Vector3.zero, Vector3.right, Vector3.up };
            var route = new AirLineRoute(host, new[] { new[] { 0, 1, 2 } }, 8);
            route.CradleTubes(new[] { (a, b) }, r, 0, 0);
            var all = host.Concat(route.Vertices.Select(v => v.Position)).ToArray();
            var f = route.Faces[0].Skip(3).ToArray();
            var edges = new Dictionary<(Vector3Int, Vector3Int), int>();
            Vector3Int Key(Vector3 q) => new Vector3Int((int)Math.Round(q.x * 1e5), (int)Math.Round(q.y * 1e5), (int)Math.Round(q.z * 1e5));
            double volume = 0;
            for (int i = 0; i + 2 < f.Length; i += 3)
            {
                Vector3 p = all[f[i]], q = all[f[i + 1]], s = all[f[i + 2]];
                volume += Vector3.Dot(p - a, Vector3.Cross(q - a, s - a)) / 6.0;
                foreach (var (u, v) in new[] { (p, q), (q, s), (s, p) })
                {
                    var ku = Key(u); var kv = Key(v);
                    var e = ku.x < kv.x || ku.x == kv.x && (ku.y < kv.y || ku.y == kv.y && ku.z < kv.z) ? (ku, kv) : (kv, ku);
                    edges[e] = edges.TryGetValue(e, out int n) ? n + 1 : 1;
                }
            }
            double length = (b - a).magnitude + 2 * r, expected = .5 * 8 * r * r * Math.Sin(2 * Math.PI / 8) * length;
            Check(edges.Values.All(n => n == 2), $"cradle member {a}..{b}: closed (open edges {edges.Values.Count(n => n != 2)})");
            Check(Math.Abs(volume - expected) < expected * .01, $"cradle member {a}..{b}: faces outward, volume {volume} v {expected}");
        }
    }

    // James, 15 Dec 2026: the articulated compressors under the smokebox, in tandem, each led to its
    // reservoir (AirLineJoiner.FitArticulatedPump / AddRearPump; their placement is copied here, the
    // routes are production). For every pump height in use: the right pump's delivery and inlet and
    // the left pump's line from its tee (both LODs) are drawn, end in their ports, bend smoothly and
    // keep clear of both pumps, the cradle and one another.
    private static Vector3 Turn(Vector3 d) => new Vector3(-d.z, d.y, d.x);   // -90 deg about y
    private static void ArticulatedPumps(Dictionary<string, Part>[] lods, string dump)
    {
        const float top = 1.675f, centreZ = 10.25f, pitch = .36f, cradleR = .018f;
        var pump = lods[0]["s282a_air_pump"];
        var feet = new HashSet<int>();
        foreach (var island in AirLineRoute.Islands(pump.Car, pump.Triangles))
            if (island.Any(i => pump.Car[i].x < .30f)) feet.UnionWith(island);
        var body = pump.Triangles[0].Where(i => !feet.Contains(i)).Distinct().ToArray();
        float high = body.Max(i => pump.Car[i].y), low = body.Min(i => pump.Car[i].y);
        var output = new List<object>();
        var tight = new List<string>();
        foreach (float bottom in new[] { .80f, .85f, .95f, .965f, 1.02f, 1.12f })
        {
            float squash = (top - bottom) / (high - low);
            Vector3 Place(Vector3 p)
            {
                var d = Turn(new Vector3(p.x - .569f, 0f, p.z - 10.175f));
                return new Vector3(d.x, top - (high - p.y) * squash, centreZ + d.z);
            }
            Vector3 Behind(Vector3 p) => new Vector3(-p.x, p.y, 2f * centreZ - p.z - pitch);
            var front = body.Select(i => Place(pump.Car[i])).ToArray();
            var rear = front.Select(Behind).ToArray();
            float rim = front.Where(q => new Vector2(q.x, q.z - centreZ).magnitude > .10f).Min(q => q.y);
            var inside = front.Where(q => new Vector2(q.x, q.z - centreZ).magnitude < .175f).ToArray();
            float bodyRear = inside.Min(q => q.z), bodyFront = inside.Max(q => q.z);
            float w = .19f, y = rim - cradleR, fz = bodyFront + .016f, rz = 2f * centreZ - fz - pitch, mid = (bodyRear + 2f * centreZ - bodyRear - pitch) * .5f;
            const float fw = .29f;   // AirLineJoiner.CradleFrontX
            var cradle = new List<(Vector3, Vector3)> { (new Vector3(-w, y, rz), new Vector3(w, y, rz)), (new Vector3(-fw, y, fz), new Vector3(fw, y, fz)), (new Vector3(-w, y, mid), new Vector3(w, y, mid)) };
            foreach (float s in new[] { -1f, 1f })
            {
                cradle.Add((new Vector3(s * w, y, rz), new Vector3(s * w, y, fz)));
                cradle.Add((new Vector3(s * .10f, y, rz), new Vector3(s * .10f, y, fz)));
                foreach (float z in new[] { rz, mid }) cradle.Add((new Vector3(s * w, y, z), new Vector3(s * w, 1.75f, z)));
                cradle.Add((new Vector3(s * fw, y, fz), new Vector3(s * fw, 1.70f, fz)));   // AirLineJoiner.CradleFrontTop
                cradle.Add((new Vector3(s * fw, 1.30f, fz), new Vector3(s * .4355f, 1.30f, 10.50f)));
                cradle.Add((new Vector3(s * fw, 1.30f, fz), new Vector3(s * .10f, 1.30f, 10.52f)));
            }

            var lines = new List<(string, List<Vector3>, float)>();
            var lowPort = Place(new Vector3(.581f, 1.176f, 10.001f));
            var upperPort = Place(new Vector3(.656f, 1.602f, 10.003f));
            var delivery = lods[0]["s282a_air_pump_output_pipe"];
            var dr = new AirLineRoute(delivery.Car, delivery.Triangles, 8);
            dr.MovePumpDelivery(upperPort);
            foreach (var path in dr.Paths) lines.Add(("delivery", path, .02f));
            var inlet = lods[0]["s282a_air_pump_input_pipe"];
            var ir = new AirLineRoute(inlet.Car, inlet.Triangles, 8);
            ir.MovePumpInlet(Place);
            foreach (var path in ir.Paths) lines.Add(("inlet", path, .02f));
            var leftPort = Behind(upperPort);
            for (int lod = 0; lod < 2; lod++)
            {
                var part = lod == 0 ? lods[0]["s282a_air_pump_to_air_tank_l_pipe"] : lods[1]["s282a_body"];
                var lr = new AirLineRoute(part.Car, part.Triangles, 8);
                Check(lr.LeadLeftPump(leftPort), $"pump bottom {bottom} LOD{lod}: left pump line found its tee");
                var path = lr.Paths.Last();
                Check((path[0] - new Vector3(-.55f, 1.80f, 9.025f)).magnitude < .01f, $"pump bottom {bottom} LOD{lod}: tee on the pipe axis {path[0]}");
                Check((path.Last() - (leftPort + Vector3.right * .012f)).magnitude < .001f, $"pump bottom {bottom} LOD{lod}: left line ends in the port");
                if (lod == 0) lines.Add(("left", path, .02f));
            }
            {
                // A coarse body with no left pipe at the tee: the line starts on the native pipe's axis.
                var bare = new AirLineRoute(new[] { new Vector3(-.6f, 1.8f, 9f), new Vector3(-.5f, 1.8f, 9f), new Vector3(-.55f, 1.9f, 9f) }, new[] { new[] { 0, 1, 2 } }, 5);
                Check(!bare.LeadLeftPump(leftPort), $"pump bottom {bottom}: no tee without the pipe");
                Check(bare.LeadLeftPump(leftPort, 0f, true) && (bare.Paths.Last()[0] - new Vector3(AirLineRoute.TeeX, AirLineRoute.TeeY, AirLineRoute.TeeZ)).magnitude < .001f,
                    $"pump bottom {bottom}: coarse LOD left line starts on the native pipe axis");
            }
            foreach (var (name, path, _) in lines)
                for (int i = 2; i < path.Count; i++)
                    Check(Vector3.Dot((path[i - 1] - path[i - 2]).normalized, (path[i] - path[i - 1]).normalized) > .7f, $"pump bottom {bottom} {name}: smooth bend at {i}");

            // Clearance of each line's axis, away from its own port, to the pumps and cradle and to the other lines.
            static IEnumerable<Vector3> Dense(IList<Vector3> path)
            {
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    int n = Math.Max(1, (int)((path[i + 1] - path[i]).magnitude / .005f));
                    for (int k = 0; k < n; k++) yield return Vector3.Lerp(path[i], path[i + 1], k / (float)n);
                }
            }
            static float ToSegment(Vector3 p, Vector3 a, Vector3 b)
            {
                var ab = b - a; float t = Math.Clamp(Vector3.Dot(p - a, ab) / ab.sqrMagnitude, 0f, 1f);
                return (p - (a + ab * t)).magnitude;
            }
            var report = new Dictionary<string, float>();
            foreach (var pumpPoints in new[] { front, rear })
                report[(pumpPoints == front ? "front" : "rear") + " pump to cradle"] =
                    pumpPoints.Min(q => cradle.Min(m => ToSegment(q, m.Item1, m.Item2))) - cradleR;
            foreach (var (name, path, r) in lines)
            {
                var axis = Dense(path).ToList();
                var end = path.Last();
                var free = axis.Where(p => (p - end).magnitude > .10f).ToList();
                var pumps = name == "left" ? rear : front;
                var other = name == "left" ? front : rear;
                report[name + " to own pump"] = free.Min(p => pumps.Min(q => (p - q).magnitude)) - r;
                report[name + " to other pump"] = axis.Min(p => other.Min(q => (p - q).magnitude)) - r;
                report[name + " to cradle"] = axis.Min(p => cradle.Min(m => ToSegment(p, m.Item1, m.Item2))) - r - cradleR;
                foreach (var (otherName, otherPath, r2) in lines)
                    if (otherPath != path && string.CompareOrdinal(name, otherName) <= 0)
                    {
                        var o = Dense(otherPath).ToList();
                        report[$"{name} to {otherName}"] = axis.Min(p => o.Min(q => (p - q).magnitude)) - r - r2;
                    }
            }
            Console.WriteLine($"pump bottom {bottom:F3}: " + string.Join(", ", report.Select(kv => $"{kv.Key} {kv.Value:F3}")));
            foreach (var kv in report) if (kv.Value > .005f) checks++; else tight.Add($"pump bottom {bottom}: {kv.Key} clearance {kv.Value:F3}");
            var solids = new List<float[]>();
            void Solids(AirLineRoute route, int own)
            {
                foreach (var f in route.Faces)
                    for (int i = 0; i + 2 < f.Count; i += 3)
                        if (f[i] >= own && f[i + 1] >= own && f[i + 2] >= own && route.Vertices[f[i] - own].IsTube)
                            solids.Add(new[] { f[i], f[i + 1], f[i + 2] }.SelectMany(k => { var q = route.Vertices[k - own].Position; return new[] { q.x, q.y, q.z }; }).ToArray());
            }
            Solids(dr, delivery.Car.Length); Solids(ir, inlet.Car.Length);
            var lp = lods[0]["s282a_air_pump_to_air_tank_l_pipe"]; var lr0 = new AirLineRoute(lp.Car, lp.Triangles, 8); lr0.LeadLeftPump(leftPort); Solids(lr0, lp.Car.Length);
            output.Add(new { bottom, solids, rear = rear.Select(q => new[] { q.x, q.y, q.z }), lines = lines.Select(l => new { l.Item1, p = l.Item2.Select(q => new[] { q.x, q.y, q.z }) }),
                cradle = cradle.Select(m => new[] { new[] { m.Item1.x, m.Item1.y, m.Item1.z }, new[] { m.Item2.x, m.Item2.y, m.Item2.z } }),
                front = front.Select(q => new[] { q.x, q.y, q.z }) });
        }
        if (dump != null) File.WriteAllText(dump, JsonSerializer.Serialize(output));
        if (tight.Count > 0) throw new Exception("Articulated air lines too close:\n" + string.Join("\n", tight));
    }

    // The tube finishes inside the tank on the nipple, and turns in small steps all the way.
    private static void Ends(string name, List<Vector3> path, Vector3 nipple, float into)
    {
        var last = path[path.Count - 1];
        Check((last - (nipple + Vector3.forward * (into * .015f))).magnitude < .001f, name + ": tube ends in the nipple");
        Check((path[path.Count - 1] - path[path.Count - 2]).normalized.z * into > .98f, name + ": tube enters the tank end square");
        for (int i = 2; i < path.Count; i++)
        {
            Vector3 a = (path[i - 1] - path[i - 2]).normalized, b = (path[i] - path[i - 1]).normalized;
            Check(Vector3.Dot(a, b) > .7f, $"{name}: smooth bend at {i} ({Vector3.Dot(a, b)})");
        }
    }
}
