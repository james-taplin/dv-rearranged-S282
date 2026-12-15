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
