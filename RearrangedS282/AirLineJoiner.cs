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

        // exhaustFront: the foremost stock station of the front exhaust ball under the smokebox (the
        // articulated steam route), or +infinity when unknown; it decides whether a tandem pump fits.
        // arrangement: the layout id, for the pump's height and the cradle's front connection.
        internal static ThreeCylinderBodyCut.Result Apply(TrainCar car, out int tubes, bool forwardPump = false, float advance = 0f,
            float exhaustFront = float.PositiveInfinity, int arrangement = -1)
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
                    Vector3? leftPort = forwardPump ? FitArticulatedPump(car, filters, result, advance, exhaustFront, arrangement) : null;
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
                        // The coarse LOD's left pump line is part of the body shell too.
                        if (left == null && leftPort is Vector3 shellPort && !route.LeadLeftPump(shellPort + Vector3.forward * advance, advance, anywhere: true))
                            Main.Logger.Log($"Air lines: no left pump pipe at the tee on LOD{lod}; the left pump is not connected there.");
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
                        if (leftPort is Vector3 port && !route.LeadLeftPump(port + Vector3.forward * advance, advance))
                            Main.Logger.Log($"Air lines: no left pump pipe at the tee on LOD{lod}; the left pump is not connected there.");
                        tubes += Show(left, route, result);
                    }
                }
                return result;
            }
            catch { result.Restore(); throw; }
        }

        // B99 girder-equipped articulateds. Work in car space on the drawn meshes. Keep the
        // inlet transform (the external rotary's reference) and valve seat fixed.
        // James, 15 Dec 2026: hang the compressor under the smokebox on the centreline, behind
        // the girder's upright web (z10.49) and ahead of the front exhaust ball (to z10.05),
        // under the smokebox seat (bottom y1.675). That bay is 0.43 m deep, so the pump turns a
        // quarter turn (its stock rear faces right) and is compressed vertically to the layout's
        // PumpBottomFor (first y1.10 for all; below that the 4-4-4-4 casings reach in). Its
        // inboard feet and return are dropped. Both delivery runs and the steam inlet are led
        // to the turned ports along clear corridors (AirLineRoute).
        internal const float PumpDrumX = .569f, PumpDrumZ = 10.175f, PumpCentreZ = 10.25f;
        // The stock pump's upper delivery port (the stock run centre where it leaves the pump rear).
        internal static readonly Vector3 UpperPort = new Vector3(.656f, 1.602f, 10.003f);
        internal const float PumpTop = 1.675f, PumpBottom = 1.10f, PumpFootX = .30f;
        // James, 15 Dec 2026: the pumps can come down and lose most of their squash (stock drum
        // .95 m tall). Measured on the kept pilot-lab capture (every R35..R50 pose, front casings,
        // ironwork and steam parts posed; no wheels or leading trucks) inside the pump footprint
        // (|x| <= .32, z10.06..10.47; the tandem rear to z9.68): highest front-engine point 1.066
        // on 32 (casing; 31's tandem rear the same), .972 on 40, .902 on 38, .896 on 47, nothing
        // on the others. The bottom stays 5 cm over that (the cradle's sling runs at the bottom).
        // Little Boy and Fat Fellow clear their truck pivot plate (y.915). 41 and 52 have no
        // leading truck; the 2- layouts' pony trucks were not modelled, so they keep .85.
        internal static float PumpBottomFor(int id)
        {
            switch (id)
            {
                case 31: case 32: return 1.12f;
                case 40: return 1.02f;
                case 38: return .95f;
                case 47: return .95f;
                case 50: case 57: return .965f;
                case 41: case 52: return .80f;
                default: return id < 0 ? PumpBottom : .85f;
            }
        }
        // James, 15 Dec 2026: two pumps for two reservoirs, in tandem on the centreline. The fitted
        // pump is the foremost (ports facing right, its lines to the right reservoir); a copy turned
        // half a turn about (x0, z PumpCentreZ) and set TandemPitch behind it faces left and feeds
        // the left reservoir. Where the front exhaust ball (z9.10..9.86 across the layouts) leaves
        // no room behind, only the foremost pump is fitted.
        internal const float TandemPitch = .36f, TandemExhaustGap = .03f;

        // advance: the boiler's forward move (Fat Fellow BodyAdvance). The pump, its lines and
        // reservoirs travel with it, so the fit works in stock stations behind that move.
        // Returns the rear (left) pump's upper delivery port (stock stations), for its line to the left
        // reservoir, or null where only the foremost pump fits.
        private static Vector3? FitArticulatedPump(TrainCar car, MeshFilter[] filters, ThreeCylinderBodyCut.Result result, float advance, float exhaustFront, int arrangement)
        {
            var filter = filters.Single(f => f.name == "s282a_air_pump");
            var original = filter.sharedMesh;
            var toCar = Matrix4x4.Translate(Vector3.back * advance) * car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var local = toCar.inverse;
            var copy = Object.Instantiate(original);
            result.Add(() => { if (filter != null && filter.sharedMesh == copy) filter.sharedMesh = original; Object.Destroy(copy); });
            var vertices = copy.vertices;
            var car3 = vertices.Select(v => toCar.MultiplyPoint3x4(v)).ToArray();
            var submeshes = Enumerable.Range(0, copy.subMeshCount).Select(s => copy.GetTriangles(s)).ToArray();
            var feet = new HashSet<int>();
            foreach (var island in AirLineRoute.Islands(car3, submeshes))
                if (island.Any(i => car3[i].x < PumpFootX)) feet.UnionWith(island);
            float top = float.MinValue, bottom = float.MaxValue;
            foreach (var triangles in submeshes)
                foreach (int i in triangles)
                    if (!feet.Contains(i)) { top = Mathf.Max(top, car3[i].y); bottom = Mathf.Min(bottom, car3[i].y); }
            if (top - bottom < .5f) throw new InvalidOperationException("Unexpected compressor mesh.");
            float pumpBottom = PumpBottomFor(arrangement);
            float squash = (PumpTop - pumpBottom) / (top - bottom);
            var turn = Quaternion.Euler(0f, -90f, 0f);
            Vector3 Place(Vector3 p)
            {
                var d = turn * new Vector3(p.x - PumpDrumX, 0f, p.z - PumpDrumZ);
                return new Vector3(d.x, PumpTop - (top - p.y) * squash, PumpCentreZ + d.z);
            }
            // The cradle is fitted to the placed pump: the cylinder's bottom rim (past the drain plug,
            // |x| <= .057) and its fore and aft faces (measured z10.080..10.424 at every squash).
            float rim = float.MaxValue, bodyRear = float.MaxValue, bodyFront = float.MinValue;
            foreach (var triangles in submeshes)
                foreach (int i in triangles)
                {
                    if (feet.Contains(i)) continue;
                    var p = Place(car3[i]);
                    float r = new Vector2(p.x, p.z - PumpCentreZ).magnitude;
                    if (r > CradlePlugRadius) rim = Mathf.Min(rim, p.y);
                    if (r < CradleBodyRadius) { bodyRear = Mathf.Min(bodyRear, p.z); bodyFront = Mathf.Max(bodyFront, p.z); }
                }
            var normals = copy.normals;
            var tangents = copy.tangents;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = local.MultiplyPoint3x4(Place(car3[i]));
                if (normals.Length != 0)
                {
                    var n = local.transpose.MultiplyVector(normals[i]);
                    n.y /= squash;
                    normals[i] = toCar.transpose.MultiplyVector(turn * n).normalized;
                }
                if (tangents.Length != 0)
                {
                    var t = toCar.MultiplyVector(tangents[i]);
                    t.y *= squash;
                    t = local.MultiplyVector(turn * t).normalized;
                    tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
                }
            }
            copy.vertices = vertices;
            if (normals.Length != 0) copy.normals = normals;
            if (tangents.Length != 0) copy.tangents = tangents;
            for (int s = 0; s < submeshes.Length; s++)
                copy.SetTriangles(Enumerable.Range(0, submeshes[s].Length / 3).Where(k => !feet.Contains(submeshes[s][3 * k]))
                    .SelectMany(k => new[] { submeshes[s][3 * k], submeshes[s][3 * k + 1], submeshes[s][3 * k + 2] }).ToArray(), s);
            copy.RecalculateBounds();
            filter.sharedMesh = copy;
            bool tandem = AddRearPump(filter, copy, toCar, result, exhaustFront);

            // The stock delivery runs leave the pump rear at z10.0 (low run centre x.581 y1.176,
            // upper run x.656 y1.602); turned, both ports face right.
            var delivery = ReadSource(car, filters.Single(f => f.name == Output), includeHidden: true, advance: advance);
            if (delivery == null) throw new InvalidOperationException("Missing compressor delivery mesh.");
            var lines = new AirLineRoute(delivery.Car, delivery.Triangles, 8);
            // The delivery goes to the upper port (the game's delivery pipe used the low one): a much
            // shorter drop beside the pump. The low port is left as the stock pump's plain boss.
            lines.MovePumpDelivery(Place(UpperPort));
            lines.Cradle(Cradle(rim, bodyRear, bodyFront, tandem, WheelArrangement.UsesTrucklessGirder(arrangement)), CradleRadius);
            Show(delivery, lines, result);

            var inlet = ReadSource(car, filters.Single(f => f.name == "s282a_air_pump_input_pipe"), includeHidden: true, advance: advance);
            if (inlet == null) throw new InvalidOperationException("Missing compressor inlet mesh.");
            var route = new AirLineRoute(inlet.Car, inlet.Triangles, 8);
            route.MovePumpInlet(Place);
            Show(inlet, route, result);
            if (!tandem) return null;
            return Behind(Place(UpperPort));
        }

        // The rear pump: the fitted one turned half a turn about the vertical through (0, PumpCentreZ)
        // and set TandemPitch behind it. Not fitted when it would reach the front exhaust ball.
        private static Vector3 Behind(Vector3 p) => new Vector3(-p.x, p.y, 2f * PumpCentreZ - p.z - TandemPitch);
        private static bool AddRearPump(MeshFilter filter, Mesh fitted, Matrix4x4 toCar, ThreeCylinderBodyCut.Result result, float exhaustFront)
        {
            float rear = float.MaxValue;
            var fittedVertices = fitted.vertices;
            foreach (var triangles in Enumerable.Range(0, fitted.subMeshCount).Select(s => fitted.GetTriangles(s)))
                foreach (int i in triangles) rear = Mathf.Min(rear, Behind(toCar.MultiplyPoint3x4(fittedVertices[i])).z);
            if (rear < exhaustFront + TandemExhaustGap)
            {
                Main.Logger.Log($"Air lines: one compressor only; a tandem pump would reach z{rear:F2}, the front exhaust z{exhaustFront:F2}.");
                return false;
            }
            var local = toCar.inverse;
            var mesh = Object.Instantiate(fitted);
            mesh.name = fitted.name + " (rear)";
            var turn = Quaternion.Euler(0f, 180f, 0f);
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var tangents = mesh.tangents;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = local.MultiplyPoint3x4(Behind(toCar.MultiplyPoint3x4(vertices[i])));
                if (normals.Length != 0)
                    normals[i] = toCar.transpose.MultiplyVector(turn * local.transpose.MultiplyVector(normals[i])).normalized;
                if (tangents.Length != 0)
                {
                    var t = local.MultiplyVector(turn * toCar.MultiplyVector(tangents[i])).normalized;
                    tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w);
                }
            }
            mesh.vertices = vertices;
            if (normals.Length != 0) mesh.normals = normals;
            if (tangents.Length != 0) mesh.tangents = tangents;
            mesh.RecalculateBounds();
            var left = Object.Instantiate(filter.gameObject, filter.transform.parent);
            left.name = filter.name + " (rear)";
            foreach (Transform child in left.transform) Object.Destroy(child.gameObject);
            left.GetComponent<MeshFilter>().sharedMesh = mesh;
            result.Add(() => { if (left != null) { left.SetActive(false); Object.Destroy(left); } Object.Destroy(mesh); });
            return true;
        }

        // James, 15 Dec 2026: a simple cradle of small welded pipe, fitted snug to the pump unit (one
        // pump or two in tandem). A flat frame just under the cylinder's bottom rim: two bearers the
        // cylinder sits on (|x| .10, clear of the drain plug), cross bars just fore and aft of the
        // cylinder (and one under the gap between tandem pumps) and side bars at |x| CradleHalfWidth.
        // Hangers rise from the corners (and, in tandem, the middle) into the boiler underside
        // (the smokebox seat and webs); from the front hangers a tie runs to the front support (the
        // two leaned legs, inner edge |x| .43 at the tie, from z10.47, or the single centre leg,
        // |x| <= .10 from z10.50). Measured on the placed native pump (pilot-lab capture), the
        // hanger axes keep at least .031 m from the pump at every height (tube radius .018). Stock
        // stations, car metres; the ties run at y1.30, above the rail risers.
        internal const float CradleRadius = .018f, CradleHalfWidth = .19f, CradleBearerX = .10f, CradleTieY = 1.30f, CradleHangerTop = 1.75f;
        internal const float CradlePlugRadius = .10f, CradleBodyRadius = .175f, CradleGap = .016f;
        // James, 15 Dec 2026 (air lines on all arrangements): the right pump's steam inlet comes in to
        // its port sideways in front of the pump (AirLineRoute.MovePumpInlet, z10.415, x.063..24), where
        // the front hangers stood at |x|.19. The front cross bar now runs out to CradleFrontX and the
        // front hangers (and the ties to the support) stand at its ends, outboard of that inlet and
        // still inside the measured clear footprint (|x| <= .32).
        internal const float CradleFrontX = .29f;
        // The front hangers stop at CradleFrontTop, where they meet the front support's cradle beam
        // (|x| <= .30, y1.62..1.78, from z10.44/10.46), so the steam inlet crosses above them.
        internal const float CradleFrontTop = 1.70f;
        private static IEnumerable<(Vector3, Vector3)> Cradle(float rim, float bodyRear, float bodyFront, bool tandem, bool singleSupport)
        {
            float w = CradleHalfWidth, y = rim - CradleRadius, front = bodyFront + CradleGap;
            // The tandem pump is the fitted one turned about the vertical through PumpCentreZ and set back.
            float rearPumpFront = 2f * PumpCentreZ - bodyRear - TandemPitch;
            float rear = tandem ? 2f * PumpCentreZ - front - TandemPitch : bodyRear - CradleGap;
            float mid = (bodyRear + rearPumpFront) * .5f;
            Vector3 P(float x, float h, float z) => new Vector3(x, h, z);
            yield return (P(-w, y, rear), P(w, y, rear));
            float fw = CradleFrontX;
            yield return (P(-fw, y, front), P(fw, y, front));
            if (tandem) yield return (P(-w, y, mid), P(w, y, mid));
            foreach (float s in new[] { -1f, 1f })
            {
                yield return (P(s * w, y, rear), P(s * w, y, front));
                yield return (P(s * CradleBearerX, y, rear), P(s * CradleBearerX, y, front));
                yield return (P(s * w, y, rear), P(s * w, CradleHangerTop, rear));
                yield return (P(s * fw, y, front), P(s * fw, CradleFrontTop, front));
                if (tandem) yield return (P(s * w, y, mid), P(s * w, CradleHangerTop, mid));
                yield return singleSupport
                    ? (P(s * fw, CradleTieY, front), P(s * BodyLengthMesh.CentreLegX, CradleTieY, ArticulatedPilotFittings.MainLegRear + .02f))
                    : (P(s * fw, CradleTieY, front), P(s * (BodyLengthMesh.LegInnerAt(CradleTieY) + .01f), CradleTieY, BodyLengthMesh.LegRear + .03f));
            }
        }

        // Null for a part that is absent or not drawn.
        private static Source ReadSource(TrainCar car, MeshFilter filter, bool includeHidden = false, float advance = 0f)
        {
            if (filter == null || (!includeHidden && !filter.gameObject.activeSelf) || filter.sharedMesh == null) return null;
            var renderer = filter.GetComponent<Renderer>();
            if (renderer == null || (!includeHidden && !renderer.enabled)) return null;
            var source = new Source { Filter = filter, Original = filter.sharedMesh };
            if (!source.Original.isReadable)
            {
                Main.Logger.Log("Air lines: " + filter.name + " is not readable; left as it is.");
                return null;
            }
            source.Readable = source.Original;
            source.ToCar = Matrix4x4.Translate(Vector3.back * advance) * car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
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
                float advance = BodyLayout?.BodyAdvance ?? 0f;
                airLines = AirLineJoiner.Apply(loco, out int tubes, WheelArrangement.UsesArticulatedGirder((int)currentWA), advance, FrontExhaustFront(advance), (int)currentWA);
                if (tubes > 0) Main.Logger.Log($"Air lines: {tubes} tube(s) run to the reservoir ends across both detail levels.");
            }
            catch (Exception ex) { Main.Logger.LogException("Air lines could not be joined to the reservoirs", ex); }
        }

        // The front exhaust ball under the smokebox (ArticulatedSteamRoute.AddFrontExhaust), its
        // foremost point as a stock station; +infinity without an articulated steam route.
        private float FrontExhaustFront(float advance)
        {
            var ball = steamPresentation?.Design?.Joints.FirstOrDefault(j => j.Name == "smokebox exhaust ball");
            if (ball == null || steamBody == null) return float.PositiveInfinity;
            float z = loco.transform.InverseTransformPoint(steamBody.TransformPoint(ball.Centre)).z;
            return z + ball.BallRadius * ArticulatedSteamRoute.HousingRatio - advance;
        }

        private void SuspendAirLines()
        {
            airLines?.Restore();
            airLines = null;
        }
    }
}
#endif
