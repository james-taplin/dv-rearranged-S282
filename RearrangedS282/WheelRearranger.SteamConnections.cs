#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private readonly List<SteamPipePresentation.NativePipe> steamNative = new List<SteamPipePresentation.NativePipe>();
        private readonly HashSet<Mesh> steamDetailSources = new HashSet<Mesh>();
        private readonly Dictionary<Mesh, SteamPipeShape.Socket> steamSockets = new Dictionary<Mesh, SteamPipeShape.Socket>();
        private readonly List<(MeshRenderer renderer, bool enabled)> steamHidden = new List<(MeshRenderer, bool)>();
        private Transform steamBody;
        private SteamPipePresentation steamPresentation;
        // James, 2 Dec 2026: the articulated route's opening in the native frame box
        // (ArticulatedSteamRoute.FrameBoxOpening, cut by ThreeCylinderBodyCut).
        private ThreeCylinderBodyCut.Result steamFrameCut, steamBoilerSlab;
        private bool steamSuspended = true;
        private int steamExpected;

        private void CacheSteamConnections()
        {
            SuspendSteamConnections(); steamNative.Clear(); steamDetailSources.Clear(); steamSockets.Clear();
            steamBody = transform.Find("LocoS282A_Body/MovingParts_LOD0");
            if (steamBody == null) throw new InvalidOperationException("Steam connection body frame is missing.");
            foreach (var cylinder in new[] { lfCylinder, rfCylinder })
            {
                var mesh = cylinder.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null) steamDetailSources.Add(mesh);
            }
            foreach (var fitting in prairieFittings.Where(f => f.Pipe))
            {
                bool detail = false;
                for (var t = fitting.Filter.transform; t != null; t = t.parent)
                    if (t.name == "Static_LOD0") { detail = true; break; }
                if (!detail) continue;
                var face = fitting.Vertices.Where(p => Math.Abs(p.y - fitting.LowY) < .003f).Distinct().ToArray();
                if (face.Length < 3) throw new InvalidOperationException("Native steam pipe cylinder fitting could not be measured.");
                var lower = face.Aggregate(Vector3.zero, (sum, p) => sum + p) / face.Length;
                var renderer = fitting.Filter.GetComponent<MeshRenderer>();
                var owners = GetComponentsInChildren<LODGroup>(true).Where(g => g.GetLODs().Any(l => l.renderers.Contains(renderer))).ToArray();
                var owner = owners.Length == 1 ? owners[0] : renderer.GetComponentInParent<LODGroup>();
                if (owner == null)
                {
                    var body = transform.Find("LocoS282A_Body");
                    owner = body?.GetComponent<LODGroup>() ?? body?.GetComponentsInChildren<LODGroup>(true).FirstOrDefault(g => g.GetLODs().Length != 0);
                }
                steamNative.Add(new SteamPipePresentation.NativePipe { Source = fitting.Source, Vertices = fitting.Vertices,
                    Low = fitting.LowY, High = fitting.HighY, Lower = lower,
                    Materials = renderer.sharedMaterials, MaterialSource = renderer, Owner = owner,
                    Mirrored = (steamBody.worldToLocalMatrix * fitting.Filter.transform.localToWorldMatrix).determinant < 0f });
            }
            if (steamNative.Count != 2 || steamNative.Select(p => p.Side).Distinct().Count() != 2)
                throw new InvalidOperationException("Both native steam branch fittings are required.");
        }

        private bool SteamTemplate(Mesh mesh, out CasingTemplate template)
        {
            if (casingTemplates.TryGetValue(mesh, out template)) return true;
            foreach (var entry in casingMeshes)
                if (entry.Corrected == mesh && casingTemplates.TryGetValue(entry.Original, out template)) return true;
            template = null; return false;
        }

        private SteamPipePresentation.Cylinder SteamCylinder(MeshFilter filter, CasingTemplate template)
        {
            if (!steamSockets.TryGetValue(template.Mesh, out var socket))
            {
                var vertices = template.Vertices.Select(template.NativeFromMesh.MultiplyPoint3x4).ToArray();
                Vector3 reference;
                if (template.Franklin) reference = template.NativeFromMesh.MultiplyPoint3x4(Vector3.zero);
                else
                {
                    float centre = vertices.Average(v => v.x);
                    reference = steamNative.Single(p => p.Side == (centre >= 0f ? 1 : -1)).Lower;
                }
                socket = SteamPipeShape.TopSocket(vertices, template.Readable.triangles, reference.x, reference.z);
                steamSockets.Add(template.Mesh, socket);
            }
            var current = filter.sharedMesh.isReadable ? filter.sharedMesh.vertices : template.Vertices;
            var local = socket.Evaluate(current);
            var car = filter.GetComponentInParent<TrainCar>();
            var carFrame = car != null ? car.transform : transform;
            float orientation = Vector3.Dot(carFrame.forward, transform.forward) >= 0f ? 1f : -1f;
            var nativeSocket = template.NativeFromMesh.MultiplyPoint3x4(socket.Evaluate(template.Vertices));
            var nativeRight = filter.transform.TransformVector(template.MeshFromNative.MultiplyVector(Vector3.right));
            int side = nativeSocket.x * carFrame.InverseTransformDirection(nativeRight).x * orientation >= 0f ? 1 : -1;
            var up = template.MeshFromNative.MultiplyVector(Vector3.up);
            return new SteamPipePresentation.Cylinder { Part = filter.transform, Socket = local,
                Forward = template.MeshFromNative.MultiplyVector(Vector3.forward), Up = up,
                Scale = Mathf.Clamp(filter.transform.TransformVector(up).magnitude, .55f, 1f), Side = side, Car = car,
                NoseShortening = casingMeshes.Any(m => m.Filter == filter && m.FranklinRearNose) ? CylinderCasingShape.FranklinRearNoseShorteningM : 0f,
                CasingVertices = current, CasingTriangles = filter.sharedMesh.isReadable ? filter.sharedMesh.triangles : template.Readable.triangles };
        }

        private static bool LegacySteamRenderer(Transform part)
        {
            for (var t = part; t != null; t = t.parent)
                if (t.name.StartsWith("s282a_dry_pipe_", StringComparison.Ordinal) ||
                    t.name.StartsWith("intake_manifold_", StringComparison.Ordinal) ||
                    t.name.StartsWith("dry_pipe_new", StringComparison.Ordinal)) return true;
            return false;
        }

        private void ApplySteamConnections(int id)
        {
            SuspendSteamConnections();
            if (id == (int)WheelArrangementType.s282 || id == (int)WheelArrangementType.s262 ||
                id == (int)WheelArrangementType.s260 || id == (int)WheelArrangementType.s404 ||
                WheelArrangement.IsSingleDriver(id) || id == (int)WheelArrangementType.s686 ||
                id == (int)WheelArrangementType.s686Turbine) return;
            bool articulated = WheelArrangement.IsArticulatedId(id);
            if (articulated) CacheFranklinCasings();
            var cylinders = new List<SteamPipePresentation.Cylinder>();
            var candidates = GetComponentsInChildren<MeshFilter>(true).AsEnumerable();
            // Erie tender LP supply is internal: no exterior pipe across the cab/coupler.
            foreach (var filter in candidates)
            {
                var mesh = filter.sharedMesh;
                if (!filter.gameObject.activeInHierarchy || mesh == null || !SteamTemplate(mesh, out var template) ||
                    (!template.Franklin && !steamDetailSources.Contains(template.Mesh))) continue;
                cylinders.Add(SteamCylinder(filter, template));
            }
            bool forwardElbows = WheelArrangement.IsZeroLeadingConventional(id);
            foreach (var cylinder in cylinders)
            {
                cylinder.ForwardElbows = forwardElbows;
                cylinder.CompactCollar = id == (int)WheelArrangementType.s460 || id == (int)WheelArrangementType.s462 || WheelArrangement.IsScotchGliderVariant(id) ||
                    id == (int)WheelArrangementType.s464 || (id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T);
            }
            var wheels = WheelArrangement.LocomotiveWheels(id);
            steamExpected = (articulated ? wheels.Length - 2 : 1) * 2;
            if (cylinders.Count != steamExpected || cylinders.Count(c => c.Side == 1) != steamExpected / 2)
                throw new InvalidOperationException("Steam connections found " + cylinders.Count + " cylinders; expected " + steamExpected + ".");
            var legacy = GetComponentsInChildren<MeshRenderer>(true).Where(r => LegacySteamRenderer(r.transform)).ToArray();
            var root = new GameObject("[Rearranged steam connections]"); root.transform.SetParent(steamBody, false);
            steamPresentation = root.AddComponent<SteamPipePresentation>();
            try
            {
                steamPresentation.Failed = RestoreSteamSources;
                if (explosionMaterials != null) steamPresentation.MaterialsChanged = explosionMaterials.UpdateRecoveryMaterials;
                // Requested layout only: ApplySteamConnections runs before currentWA
                // and ConfigureCompound(id) are updated for this arrangement.
                var articulation = articulated ? new SteamPipePresentation.Articulation { Id = id, Compound = CompoundSteamCircuit.Supports(id),
#if B99_ALL_STANDARD
                    BoardClear = RaisesReservoirs(id),
                    RockerLeanM = id == (int)WheelArrangementType.s2882Simple ? .06f : 0f,
#endif
                    Front = ArticulatedFrontRoot, Middle = ArticulatedMiddleRoot, Rear = ArticulatedRearRoot,
                    FrontPin = articulatedPin, MiddlePin = ArticulatedMiddleRoot != null ? triplexMiddlePin : null,
                    MapZ = BodyLayout != null ? (Func<float, float>)BodyLayout.MapZ : null,
                    BoilerAdvance = BodyLayout?.BodyAdvance ?? 0f } : null;
                steamPresentation.Initialize(steamBody, loco, cylinders.ToArray(), steamNative.ToArray(), articulation);
                foreach (var renderer in legacy) { steamHidden.Add((renderer, renderer.enabled)); renderer.enabled = false; }
                steamSuspended = false;
                if (articulated)
                {
                    OpenFrameBoxForSteam(id);
                    Func<float, float> map = BodyLayout != null ? (Func<float, float>)BodyLayout.MapZ : z => z;
                    bool girder = WheelArrangement.UsesArticulatedGirder(id);
                    steamBoilerSlab = ThreeCylinderBodyCut.AddSlab(loco, map(ThreeCylinderBodyCut.SlabRearBottomZ),
                        map(ThreeCylinderBodyCut.SlabRearTopZ), map(ThreeCylinderBodyCut.SlabFrontZ), girder,
                        girder ? FrontBearingZ() : (float?)null,
                        girder ? ArticulatedFrameClipper.BearingPlateHalfLength : .05f);
                    Main.Logger.Log($"Steam connections: boiler slab z{map(ThreeCylinderBodyCut.SlabRearBottomZ):F2}..{map(ThreeCylinderBodyCut.SlabFrontZ):F2} on {steamBoilerSlab.Plates} body LOD(s).");
                }
                explosionMaterials?.Refresh(steamPresentation.Renderers);
                Main.Logger.Log("Steam connections: " + WheelArrangement.WheelArrangementNames[id] + "; " + steamExpected +
                    " cylinder sockets; " + (articulated ? steamPresentation.ArticulatedFamily + " (rigid sections, ball joints, posed links)"
                    + (steamPresentation.RouteNotes.Any() ? "; " + string.Join("; ", steamPresentation.RouteNotes) : "")
                    : "native boiler fittings, original Franklin manifolds and adaptive flanged runs") + ".");
            }
            catch { SuspendSteamConnections(); throw; }
        }

        private void OpenFrameBoxForSteam(int id)
        {
            var design = steamPresentation.Design;
            if (design == null) return;
            var opening = ArticulatedSteamRoute.FrameBoxOpening(design);
            if (!opening.Open) return;
            float CarZ(float z) => loco.transform.InverseTransformPoint(steamBody.TransformPoint(new Vector3(0f, 1f, z))).z;
            float cutZ = CarZ(opening.CutZ);
            var plates = opening.Plates.Select(p => (CarZ(p.Rear), CarZ(p.Front))).ToList();
            // A steam-only opening can leave solid bodywork through the hinge and shoes.
            // Keep the box behind the rearmost locomotive pin, including on a triplex.
            if (WheelArrangement.UsesArticulatedGirder(id))
            {
                var first = ArticulatedMiddleRoot ?? articulatedFrontRoot;
                cutZ = Mathf.Min(cutZ, BodyStationInCar(-first.localPosition.z) - .34f);
                plates.Clear();
            }
            steamFrameCut = ThreeCylinderBodyCut.Apply(loco, cutZ, plates, trapezoids: true);
            if (steamFrameCut.Cut == 0) Main.Logger.Warning("Steam connections: the native frame box was not found to open for the articulated pipework (already opened or reshaped).");
            else Main.Logger.Log($"Steam connections: frame box opened ahead of z{cutZ:F3} on {steamFrameCut.Cut} body LOD(s); {steamFrameCut.Plates} trapezoid boiler support(s)" +
                (plates.Count > 0 ? " within " + string.Join(", ", plates.Select(p => $"z{p.Item1:F2}..{p.Item2:F2}")) + "." : "."));
        }

        private void RefreshSteamConnectionsForTender()
        {
            if (steamSuspended || currentWA != WheelArrangementType.s28882) return;
            // The frame cut and the joined air lines both own s282a_body: unwind and redo in order.
            bool joined = airLines != null;
            SuspendAirLines();
            ApplySteamConnections((int)currentWA);
            if (joined) ApplyAirLines();
        }

        private void RestoreSteamSources()
        {
            foreach (var item in steamHidden) if (item.renderer != null) item.renderer.enabled = item.enabled;
            steamHidden.Clear();
        }

        private void SuspendSteamConnections()
        {
            steamSuspended = true;
            steamBoilerSlab?.Restore(); steamBoilerSlab = null;
            steamFrameCut?.Restore(); steamFrameCut = null;
            RestoreSteamSources();
            if (steamPresentation != null)
            {
                explosionMaterials?.Forget(steamPresentation.Renderers);
                steamPresentation.Release(); Object.Destroy(steamPresentation.gameObject); steamPresentation = null;
            }
            steamExpected = 0;
        }

        internal JObject SteamConnectionReport() => new JObject {
            ["expectedCylinders"] = steamExpected, ["connectedCylinders"] = steamPresentation != null ? steamPresentation.CylinderCount : 0,
            ["renderers"] = steamPresentation != null ? steamPresentation.PieceCount : 0,
            ["maximumEndpointGapM"] = steamPresentation != null ? steamPresentation.MaximumGapM : 0f,
            ["colliders"] = steamPresentation != null ? steamPresentation.ColliderCount : 0,
            ["manifoldHeader"] = steamPresentation != null && steamPresentation.UsesHeader,
            ["articulatedRoute"] = steamPresentation != null && steamPresentation.UsesArticulatedRoute,
            ["routeFamily"] = steamPresentation?.ArticulatedFamily,
            ["routeNotes"] = steamPresentation == null ? new JArray() : new JArray(steamPresentation.RouteNotes),
            ["corridorM"] = steamPresentation?.Design == null ? null : new JObject { ["fixedX"] = steamPresentation.Design.FixedX,
                ["fixedY"] = steamPresentation.Design.FixedY, ["linkY"] = steamPresentation.Design.LinkY, ["receiverY"] = steamPresentation.Design.ReceiverY },
            ["chestOwners"] = steamPresentation == null ? new JArray() : new JArray(steamPresentation.ChestOwners.Select(p => {
                var socket = p.Cylinder.Previous.MultiplyPoint3x4(p.Cylinder.Socket);
                return new JObject { ["side"] = p.Cylinder.Side, ["owner"] = p.Owner.ToString(), ["socketBody"] = new JArray(socket.x, socket.y, socket.z) }; })),
            ["spans"] = steamPresentation == null ? new JArray() : new JArray(steamPresentation.Spans.Select(p => new JObject {
                ["name"] = p.Name, ["owner"] = p.Owner.ToString(), ["lengthM"] = p.LengthM })),
            ["minimumRockerMarginM"] = steamPresentation == null || float.IsInfinity(steamPresentation.MinimumRockerMarginM) ? null : (JToken)steamPresentation.MinimumRockerMarginM,
            ["maximumGlandTravelM"] = steamPresentation?.MaximumGlandTravelM ?? 0f,
            ["minimumGlandEngagementM"] = steamPresentation == null || float.IsInfinity(steamPresentation.MinimumGlandEngagementM) ? null : (JToken)steamPresentation.MinimumGlandEngagementM,
            ["maximumEngineYawDeg"] = steamPresentation?.MaximumEngineYawDeg ?? 0f,
            ["maximumLinkAngleDeg"] = steamPresentation?.MaximumLinkAngleDeg ?? 0f,
            ["spanLengthErrorM"] = steamPresentation?.SpanLengthErrorM ?? 0f,
            ["error"] = steamPresentation?.Error == null ? JValue.CreateNull() : new JValue(steamPresentation.Error),
            ["internallyFedTenderCylinders"] = poweredTenderSelected && tenderEngineRoot != null && (tenderPolish == null || !tenderPolish.Ready) ? 2 : 0,
            ["externallyFedTenderCylinders"] = tenderPolish != null && tenderPolish.Ready ? 2 : 0,
            ["minimumVisualPipeScale"] = SteamPipePresentation.MinimumVisualScale,
            ["minimumShaftDiameterM"] = steamPresentation != null ? steamPresentation.MinimumShaftDiameterM : 0f,
            ["route"] = steamPresentation == null ? "native" : steamPresentation.UsesDirectRigid ? "compact rigid" : steamPresentation.UsesArticulatedRoute ? "articulated rigid sections" : "locomotive manifold header",
            ["rigidConnectionStyle"] = steamPresentation != null ? steamPresentation.DirectStyles : "native",
            ["connectionPointsBodyM"] = steamPresentation == null ? new JArray() : new JArray(steamPresentation.ConnectionPoints.Select(p => new JObject {
                ["side"] = p.Side, ["cylinder"] = new JArray(p.Socket.x, p.Socket.y, p.Socket.z),
                ["boiler"] = new JArray(p.Boiler.x, p.Boiler.y, p.Boiler.z) })),
            ["limitation"] = "Endpoint/socket, span, rocker reach and gland checks only; observed yaw is what this car has seen since the layout was applied. Full body/gear clearance and appearance require in-game inspection. Visual presentation of the steam circuit, not a physics change."
        };
    }
}
#endif
