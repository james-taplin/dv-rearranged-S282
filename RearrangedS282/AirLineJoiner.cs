#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // Applies AirLineRoute to the visible split-body meshes after a conversion. It runs after every
    // step that moves a reservoir or reshapes the body, and is taken off before any of them is undone,
    // so each measures and restores the mesh it expects. Presentation only: no contacts, no mass.
    internal static class AirLineJoiner
    {
        private const string Output = "s282a_air_pump_output_pipe", ToLeftTank = "s282a_air_pump_to_air_tank_l_pipe";

        private sealed class Source
        {
            internal MeshFilter Filter;
            internal Mesh Original, Readable;
            internal Matrix4x4 ToCar;
            internal Vector3[] Car;
            internal int[][] Triangles;
        }

        internal static ThreeCylinderBodyCut.Result Apply(TrainCar car, out int tubes)
        {
            var result = new ThreeCylinderBodyCut.Result();
            tubes = 0;
            var body = car != null ? car.transform.Find("LocoS282A_Body") : null;
            if (body == null) return result;
            try
            {
                foreach (int lod in new[] { 0, 1 })
                {
                    var level = body.Find("Static_LOD" + lod);
                    var root = level != null ? level.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) : null;
                    if (root == null) continue;
                    var filters = root.GetComponentsInChildren<MeshFilter>(true);
                    Source Read(string name) => ReadSource(car, filters.FirstOrDefault(f => f.name == name));

                    var rear = new Dictionary<float, Vector3>();
                    var front = new Dictionary<float, Vector3>();
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var tank = Read(side < 0f ? "s282a_air_tank_l" : "s282a_air_tank_r");
                        if (tank != null && AirLineRoute.TankEnds(tank.Car, tank.Triangles, out var back, out var nose))
                        { rear[side] = back; front[side] = nose; }
                    }
                    int sides = lod == 0 ? 8 : 5;
                    var right = Read(Output);
                    var left = Read(ToLeftTank);

                    var shell = Read("s282a_body");
                    if (shell != null)
                    {
                        var route = new AirLineRoute(shell.Car, shell.Triangles, sides);
                        foreach (var end in rear) route.JoinRear(end.Key, end.Value);
                        // Only where the coarse LOD has no separate left pump line.
                        if (left == null && front.TryGetValue(-1f, out var nose)) route.JoinFrontStub(-1f, nose);
                        tubes += Show(shell, route, result);
                    }
                    if (right != null && front.TryGetValue(1f, out var rightNose))
                    {
                        var route = new AirLineRoute(right.Car, right.Triangles, sides);
                        route.JoinFrontPart(1f, rightNose);
                        tubes += Show(right, route, result);
                    }
                    if (left != null && front.TryGetValue(-1f, out var leftNose))
                    {
                        var route = new AirLineRoute(left.Car, left.Triangles, sides);
                        route.JoinFrontPart(-1f, leftNose);
                        tubes += Show(left, route, result);
                    }
                }
                return result;
            }
            catch { result.Restore(); throw; }
        }

        // Null for a part that is absent or not drawn.
        private static Source ReadSource(TrainCar car, MeshFilter filter)
        {
            if (filter == null || !filter.gameObject.activeSelf || filter.sharedMesh == null) return null;
            var renderer = filter.GetComponent<Renderer>();
            if (renderer == null || !renderer.enabled) return null;
            var source = new Source { Filter = filter, Original = filter.sharedMesh };
            if (!source.Original.isReadable)
            {
                Main.Logger.Log("Air lines: " + filter.name + " is not readable; left as it is.");
                return null;
            }
            source.Readable = source.Original;
            source.ToCar = car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var vertices = source.Readable.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] = source.ToCar.MultiplyPoint3x4(vertices[i]);
            source.Car = vertices;
            source.Triangles = Enumerable.Range(0, source.Readable.subMeshCount).Select(s => source.Readable.GetTriangles(s)).ToArray();
            return source;
        }

        private static int Show(Source source, AirLineRoute route, ThreeCylinderBodyCut.Result result)
        {
            if (!route.Changed) return 0;
            var mesh = source.Readable;
            var positions = new List<Vector3>(mesh.vertices);
            var normals = new List<Vector3>(); mesh.GetNormals(normals);
            var tangents = new List<Vector4>(); mesh.GetTangents(tangents);
            var colors = new List<Color>(); mesh.GetColors(colors);
            var uvs = new List<Vector4>[4];
            for (int c = 0; c < 4; c++) { uvs[c] = new List<Vector4>(); mesh.GetUVs(c, uvs[c]); }
            var toMesh = source.ToCar.inverse;
            var normalToMesh = source.ToCar.transpose;
            int own = positions.Count;

            foreach (var added in route.Vertices)
            {
                if (added.IsTube)
                {
                    var normal = normalToMesh.MultiplyVector(added.Normal).normalized;
                    positions.Add(toMesh.MultiplyPoint3x4(added.Position));
                    if (normals.Count > 0) normals.Add(normal);
                    if (tangents.Count > 0)
                    {
                        var along = Vector3.Cross(normal, Mathf.Abs(normal.y) < .9f ? Vector3.up : Vector3.right).normalized;
                        tangents.Add(new Vector4(along.x, along.y, along.z, 1f));
                    }
                    if (colors.Count > 0) colors.Add(colors[added.Sample]);
                    foreach (var uv in uvs) if (uv.Count > 0) uv.Add(uv[added.Sample]);
                }
                else
                {
                    positions.Add(Vector3.Lerp(positions[added.A], positions[added.B], added.T));
                    if (normals.Count > 0) normals.Add(Vector3.Lerp(normals[added.A], normals[added.B], added.T).normalized);
                    if (tangents.Count > 0) tangents.Add(Vector4.Lerp(tangents[added.A], tangents[added.B], added.T));
                    if (colors.Count > 0) colors.Add(Color.Lerp(colors[added.A], colors[added.B], added.T));
                    foreach (var uv in uvs) if (uv.Count > 0) uv.Add(Vector4.Lerp(uv[added.A], uv[added.B], added.T));
                }
            }

            var copy = Object.Instantiate(mesh);
            copy.name = "Air line " + source.Original.name;
            if (positions.Count > 65535) copy.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            copy.SetVertices(positions);
            if (normals.Count > 0) copy.SetNormals(normals);
            if (tangents.Count > 0) copy.SetTangents(tangents);
            if (colors.Count > 0) copy.SetColors(colors);
            for (int c = 0; c < 4; c++) if (uvs[c].Count > 0) copy.SetUVs(c, uvs[c]);
            for (int s = 0; s < route.Faces.Length; s++)
            {
                var faces = route.Faces[s];
                // Tube triangles face outward: Cross(b - a, c - a) along the mesh normal, as the
                // boiler support plates do (Unity keeps that rule under a mirrored transform).
                if (route.TubeSubmeshes.Contains(s) && normals.Count > 0)
                    for (int i = 0; i + 2 < faces.Count; i += 3)
                    {
                        int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                        if (a < own || b < own || c < own || !route.Vertices[a - own].IsTube) continue;
                        var outward = normals[a] + normals[b] + normals[c];
                        if (Vector3.Dot(Vector3.Cross(positions[b] - positions[a], positions[c] - positions[a]), outward) < 0f)
                        { faces[i + 1] = c; faces[i + 2] = b; }
                    }
                copy.SetTriangles(faces, s);
            }
            copy.RecalculateBounds();

            var filter = source.Filter;
            var original = source.Original;
            filter.sharedMesh = copy;
            result.Add(() => { if (filter != null && filter.sharedMesh == copy) filter.sharedMesh = original; Object.Destroy(copy); });
            return route.Paths.Count;
        }
    }

    internal partial class WheelRearranger
    {
        private ThreeCylinderBodyCut.Result airLines;

        private void ApplyAirLines()
        {
            SuspendAirLines();
            try
            {
                airLines = AirLineJoiner.Apply(loco, out int tubes);
                if (tubes > 0) Main.Logger.Log($"Air lines: {tubes} tube(s) run to the reservoir ends across both detail levels.");
            }
            catch (Exception ex) { Main.Logger.LogException("Air lines could not be joined to the reservoirs", ex); }
        }

        private void SuspendAirLines()
        {
            airLines?.Restore();
            airLines = null;
        }
    }
}
#endif
