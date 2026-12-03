#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using DV.Util;
using LocoSim.Definitions;
using LocoSim.Implementations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // A live oil cup on every driven wheel's big end (crank pin), on every engine.
    // The front engine's main-rod big end keeps its native cup; every other driven
    // big end gets a copy of that side's native cup, instantiated from the
    // external-interactables prefab, wired to its own extra native oiling point
    // (BigEndOiling) and following a marker on the engine's coupling rod.
    // Stock 2-8-2 keeps the native cups only. Unsupported rod cups on the
    // 4-0-4 and the 2-2-2 prototype are hidden by the presentation layer.
    internal partial class WheelRearranger
    {
        private const string BigEndCupPrefix = "[Rearranged big end ";
        private readonly List<Transform> bigEndMarkers = new List<Transform>();
        private readonly List<GameObject> bigEndCups = new List<GameObject>();

        internal static bool IsBigEndCup(Transform t)
        {
            for (var x = t; x != null; x = x.parent) if (x.name.StartsWith(BigEndCupPrefix, StringComparison.Ordinal)) return true;
            return false;
        }

        private sealed class BigEndSite
        {
            internal bool Left, NativeCup, Crosshead;
            internal Transform DirectMount;
            internal Transform Wheel, Rod, Drive;
            internal Vector3 PinWorld;
        }

        private int bigEndGeneration;
        internal bool BigEndCupsReady { get; private set; } = true;

        // Called after every switch and whenever the external interactables load.
        // The simulation side applies at once; the cups are built a few frames
        // later, after the native controllers have run their own start-up. (Built
        // earlier, those controllers initialise our cups a second time, leaving a
        // port subscription to a destroyed cup once it is cleared.)
        private void RefreshBigEndOiling(GameObject external)
        {
            var car = loco;
            if (car == null || car.SimController == null || car.SimController.simFlow == null) return;
            ClearBigEndCups(external);
            BigEndCupsReady = true;
            int generation = ++bigEndGeneration;
            var flow = car.SimController.simFlow;
            var points = BigEndOiling.Points(flow);
            if (points == null || points.oilingPoints.Length != BigEndOilingPlan.TotalPoints) return;
            var plan = PlanBigEnds(car, out int dropped);
            if (dropped > 0) Main.Logger.Warning($"Big-end oiling: {dropped} big ends have no spare oiling point on {currentWA}.");
            var active = BigEndOilingPlan.ActivePoints(plan.allocation);
            for (int i = 0; i < BigEndOilingPlan.NativePoints; i++) active[i] = NativePointVisible(i);
            BigEndOiling.SetActive(flow, active);
            if (external != null && plan.allocation.Any(a => a >= 0))
            {
                BigEndCupsReady = false;
                StartCoroutine(BuildBigEndCupsLater(car, external, generation));
            }
        }

        private (List<BigEndSite> sites, int[] allocation) PlanBigEnds(TrainCar car, out int dropped)
        {
            var sites = BigEndSites();
            var allocation = BigEndOilingPlan.Allocate(sites.Select(s => new BigEndOilingPlan.BigEnd(s.Left,
                car.transform.InverseTransformPoint(s.PinWorld).z, s.NativeCup, s.Crosshead)).ToList(), out dropped);
            return (sites, allocation);
        }

        private IEnumerator BuildBigEndCupsLater(TrainCar car, GameObject external, int generation)
        {
            yield return null; yield return null; yield return null;
            var feeders = external != null ? external.GetComponentInChildren<InteractablePortFeedersController>(true) : null;
            while (feeders != null && feeders.IsCurrentlySettingInitialValues && generation == bigEndGeneration) yield return null;
            if (generation != bigEndGeneration || car == null || external == null || car.SimController?.simFlow == null) yield break;
            var points = BigEndOiling.Points(car.SimController.simFlow);
            var created = new List<(GameObject cup, InteractablePortFeeder[] feeders)>();
            try
            {
                var plan = PlanBigEnds(car, out _);
                for (int i = 0; i < plan.sites.Count; i++)
                {
                    if (plan.allocation[i] < 0) continue;
                    var cup = CreateBigEndCup(car, external, points, plan.sites[i], plan.allocation[i]);
                    if (cup.cup != null) created.Add(cup);
                }
                Main.Logger.Log($"Big-end oiling: {created.Count} extra cups on {currentWA} " +
                    $"({plan.sites.Where((s, i) => s.Left && plan.allocation[i] >= 0).Count()} left, " +
                    $"{plan.sites.Where((s, i) => !s.Left && plan.allocation[i] >= 0).Count()} right).");
            }
            catch (Exception ex)
            {
                Main.Logger.Error("Big-end oil cups could not be created; native cups only: " + ex);
                FailBigEndCups();
                yield break;
            }
            // Lids bind once their controls have finished spawning, as natively.
            yield return null; yield return null;
            if (generation != bigEndGeneration) yield break;
            var flow = car != null ? car.SimController?.simFlow : null;
            if (flow == null) { FailBigEndCups(); yield break; }
            bool spawnedControl = false;
            try
            {
                foreach (var (_, cupFeeders) in created)
                    foreach (var feeder in cupFeeders)
                        if (feeder != null && feeder.GetComponent<DV.CabControls.ControlImplBase>() == null)
                        {
                            var spec = feeder.GetComponent<DV.CabControls.Spec.ControlSpec>();
                            if (spec != null) { ControlsInstantiatorBase.Instance.Spawn(spec); spawnedControl = true; }
                        }
            }
            catch (Exception ex)
            {
                Main.Logger.Error("Extra oilcup native controls could not be created: " + ex);
                FailBigEndCups(); yield break;
            }
            if (spawnedControl)
            {
                // Native Button implementations initialize their own model and
                // input state before a feeder pushes the initial simulation value.
                yield return null;
                if (generation != bigEndGeneration) yield break;
            }
            try
            {
                foreach (var (cup, cupFeeders) in created)
                {
                    if (cup == null) continue;
                    foreach (var feeder in cupFeeders)
                    {
                        if (feeder == null) continue;
                        if (!flow.TryGetPort(feeder.portId, out var port))
                            throw new InvalidOperationException("Extra oilcup lid simulation port is missing: " + feeder.portId);
                        // ControlSpec normally spawns the platform's native Button
                        // in Awake. Missing controls must not silently pass readiness.
                        if (feeder.GetComponent<DV.CabControls.ControlImplBase>() == null)
                            throw new InvalidOperationException("Extra oilcup lid has no native interaction control: " + feeder.name);
                        feeder.Deinit(); feeder.Init(port, null); feeder.SetupControlChangedListeners(); Append(feeders, feeder);
                    }
                }
            }
            catch (Exception ex)
            {
                Main.Logger.Error("Extra oilcup lid binding failed; reverting to native cups: " + ex);
                FailBigEndCups(); yield break;
            }
            BigEndCupsReady = true;
        }

        private void FailBigEndCups()
        {
            // Keep the native visibility mask, but remove every inaccessible
            // extra point from consumption/starvation. Leave readiness failed
            // so diagnostics cannot report a fully usable set of extra cups.
            BigEndOiling.DeactivateExtras(loco?.SimController?.simFlow);
            BigEndCupsReady = false;
            ClearBigEndCups();
        }

        // Driven big ends of the current arrangement: every active driving wheel of
        // every engine on the locomotive, its crank pin taken from its own engine's
        // main rod (all wheels of one engine turn in phase).
        private List<BigEndSite> BigEndSites()
        {
            var result = new List<BigEndSite>();
            if (currentWA == WheelArrangementType.s404) return result;
#if B99_TURBINE_TRIAL
            if (currentWA == WheelArrangementType.s686Turbine) return result;
#endif
#if B99_STIRLING_SINGLE
            if(StirlingSingleActive)
            {
                foreach(bool left in new[]{true,false})
                {
                    var motion=stirlingMotion[left?0:1];
                    result.Add(new BigEndSite{Left=left,NativeCup=true,PinWorld=motion.CrankCentre});
                    result.Add(new BigEndSite{Left=left,NativeCup=true,Crosshead=true,PinWorld=motion.CrossheadCentre});
                }
                return result;
            }
#endif
            if(WheelArrangement.IsSingleDriver((int)currentWA))return result; // legacy stock-length clearance model
            var body = transform.Find("LocoS282A_Body/MovingParts_LOD0");
            if (body == null) return result;
            var drives = body.GetComponentsInChildren<Animator>(false).Select(a => a.transform)
                .Where(d => d.Find("s282_mech_wheels_connect/s282_mech_push_rod_to_connect") != null && d.gameObject.activeInHierarchy).Concat(new[]{tenderDriveL,tenderDriveR}.Where(d=>d!=null&&d.gameObject.activeInHierarchy)).Distinct().ToArray();
            foreach (var drive in drives)
            {
                bool left = drive.name.EndsWith("L", StringComparison.Ordinal) || drive.name.EndsWith("L]", StringComparison.Ordinal);
                var rod = drive.Find("s282_mech_wheels_connect");
                var main = rod.Find("s282_mech_push_rod_to_connect");
                var wheels = drive.Cast<Transform>().Where(w => w.name.StartsWith("s282_wheels_driving_", StringComparison.Ordinal) &&
                    !w.name.Contains("LOD") && w.gameObject.activeInHierarchy)
                    .Select(ResolvePresentedWheel).Distinct().ToArray();
                if (wheels.Length == 0) continue;
                float Along(Transform t) => transform.InverseTransformPoint(t.position).z;
                var mainWheel = wheels.OrderBy(w => Mathf.Abs(Along(w) - Along(main))).First();
                var crank = main.position - mainWheel.position;
                bool front = drive == driveL || drive == driveR;
                var crossMount=drive.Find("s282_mech_push_rod/Oiling1");
                if(crossMount==null)throw new InvalidOperationException("Active engine has no native crosshead oil mount.");
                result.Add(new BigEndSite{Left=left,NativeCup=front,Crosshead=true,DirectMount=crossMount,PinWorld=crossMount.position});
                foreach (var wheel in wheels)
                    result.Add(new BigEndSite { Left = left, Wheel = wheel, Rod = rod, Drive = drive,
                        NativeCup = front && wheel == mainWheel, PinWorld = wheel.position + crank });
            }
            return result;
        }

        private (GameObject cup, InteractablePortFeeder[] feeders) CreateBigEndCup(TrainCar car, GameObject external,
            ManualOilingPoints points, BigEndSite site, int pointIndex)
        {
            var flow = car.SimController.simFlow;
            // Template: this side's native main-rod cup, as authored in the prefab.
            var nativeProvider = (site.Left ? driveL : driveR).Find("s282_mech_wheels_connect/s282_mech_push_rod_to_connect/Oiling2")?.GetComponent<PositionSyncProvider>();
            if (nativeProvider == null) throw new InvalidOperationException("Native main-rod oil cup provider is missing.");
            var liveReader = external.GetComponentsInChildren<OilingPointPortFeederReader>(true)
                .FirstOrDefault(r => !IsBigEndCup(r.transform) && r.GetComponentInParent<PositionSyncConsumer>()?.syncTag == nativeProvider.syncTag);
            if (liveReader == null) throw new InvalidOperationException("Native main-rod oil cup was not found.");
            var liveCup = liveReader.GetComponentInParent<PositionSyncConsumer>().transform;
            string path = RelativeTo(external.transform, liveCup);
            var prefabRoot = car.isExploded && car.carLivery.explodedExternalInteractablesPrefab != null
                ? car.carLivery.explodedExternalInteractablesPrefab : car.carLivery.externalInteractablesPrefab;
            var template = prefabRoot != null ? prefabRoot.transform.Find(path) : null;
            if (template == null) throw new InvalidOperationException("Oil cup prefab not found at " + path);
            int nativeIndex = Enumerable.Range(0, BigEndOilingPlan.NativePoints)
                .First(i => points.id + "." + Definition(i).refillExtIn.ID == liveReader.refillPortId);
            var from = Definition(nativeIndex); var to = Definition(pointIndex);
            var portMap = new Dictionary<string, string>
            {
                [points.id + "." + from.oilLevelReadOut.ID] = points.id + "." + to.oilLevelReadOut.ID,
                [points.id + "." + from.oilLevelNormalizedReadOut.ID] = points.id + "." + to.oilLevelNormalizedReadOut.ID,
                [points.id + "." + from.pointDoorExtIn.ID] = points.id + "." + to.pointDoorExtIn.ID,
                [points.id + "." + from.refillExtIn.ID] = points.id + "." + to.refillExtIn.ID,
                [points.id + "." + from.refillingFlowNormalizedReadOut.ID] = points.id + "." + to.refillingFlowNormalizedReadOut.ID,
            };
            string tag = "RS_BIGEND_" + pointIndex;

            // Follow the native coupling-rod clock, including its tiny authored rock.
            var marker = new GameObject("[Rearranged big end marker " + pointIndex + "]").transform;
            marker.SetParent(site.DirectMount ?? site.Rod, false);
            if(site.DirectMount!=null){marker.SetParent(site.DirectMount,false);marker.localPosition=Vector3.zero;}
            else if (!SeatBigEndMarker(marker, site.Rod, site.PinWorld, MeshFinder.Instance.NativeSideRodMesh))
            {
                Object.Destroy(marker.gameObject);
                throw new InvalidOperationException("Oilcup has no visible coupling-rod bearing beneath it on " + currentWA);
            }
            var provider = marker.gameObject.AddComponent<PositionSyncProvider>();
            provider.syncTag = tag;
            bigEndMarkers.Add(marker);

            var cup = Object.Instantiate(template.gameObject, liveCup.parent, false);
            cup.name = BigEndCupPrefix + (site.Left ? "L" : "R") + " " + pointIndex + "]";
            bigEndCups.Add(cup);
            foreach (var behaviour in cup.GetComponentsInChildren<MonoBehaviour>(true)) RewritePortIds(behaviour, portMap);
            var consumer = cup.GetComponent<PositionSyncConsumer>() ?? cup.GetComponentInChildren<PositionSyncConsumer>(true);
            if (consumer != null)
            {
                consumer.syncTag = tag;
                consumer.SetProviderTransform(provider);
                consumer.Sync();
                cup.AddComponent<OilCupFollower>().Consumer=consumer;
                Append(external.GetComponentInChildren<PositionSyncConsumerController>(true), consumer);
            }
            foreach (var reader in cup.GetComponentsInChildren<OilingPointPortFeederReader>(true))
                if (flow.TryGetPort(reader.refillPortId, out var refill) && flow.TryGetPort(reader.refillingFlowNormalizedPortId, out var refillFlow))
                { reader.Deinit(); reader.Init(refill, refillFlow); Append(external.GetComponentInChildren<OilingPointsPortController>(true), reader); }
            foreach (var indicator in cup.GetComponentsInChildren<IndicatorPortReader>(true))
                if (flow.TryGetPort(indicator.portId, out var level))
                {
                    flow.TryGetPort(indicator.indicatorRangeScalerPortId, out var scaler, canBeNullOrEmpty: true);
                    indicator.Deinit(); indicator.Init(level, null, scaler);
                    Append(external.GetComponentInChildren<IndicatorPortReadersController>(true), indicator);
                }
            return (cup, cup.GetComponentsInChildren<InteractablePortFeeder>(true));

            ManualOilingPointsDefinition.OilingPointDefinition Definition(int i) => BigEndOiling.Definition(car).oilingPoints[i];
        }

        private void ClearBigEndCups(GameObject external = null)
        {
            bigEndGeneration++;
            var rootExternal = external != null ? external : loco != null ? loco.loadedExternalInteractables : null;
            var leftovers = rootExternal != null ? rootExternal.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith(BigEndCupPrefix, StringComparison.Ordinal)).Select(t => t.gameObject) : Enumerable.Empty<GameObject>();
            foreach (var cup in bigEndCups.Concat(leftovers).Where(c => c != null).Distinct().ToArray())
            {
                foreach (var reader in cup.GetComponentsInChildren<OilingPointPortFeederReader>(true)) reader.Deinit();
                foreach (var feeder in cup.GetComponentsInChildren<InteractablePortFeeder>(true)) feeder.Deinit();
                foreach (var indicator in cup.GetComponentsInChildren<IndicatorPortReader>(true)) indicator.Deinit();
                var root = cup.transform.root;
                RemoveOurs(root.GetComponentInChildren<PositionSyncConsumerController>(true));
                RemoveOurs(root.GetComponentInChildren<OilingPointsPortController>(true));
                RemoveOurs(root.GetComponentInChildren<IndicatorPortReadersController>(true));
                RemoveOurs(root.GetComponentInChildren<InteractablePortFeedersController>(true));
                cup.SetActive(false); Object.Destroy(cup);
            }
            bigEndCups.Clear();
            var staleMarkers = GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("[Rearranged big end marker ", StringComparison.Ordinal));
            foreach (var marker in bigEndMarkers.Concat(staleMarkers).Where(m => m != null).Distinct().ToArray()) { marker.gameObject.SetActive(false); Object.Destroy(marker.gameObject); }
            bigEndMarkers.Clear();
        }

        private static bool SeatBigEndMarker(Transform marker, Transform rod, Vector3 pinWorld, Mesh readable)
        {
            if (!OilCupSeat.TryCouplingTop(rod, pinWorld, readable, out var seat)) return false;
            var nativeBearingMount = rod.Find("s282_mech_push_rod_to_connect/Oiling2");
            if (nativeBearingMount != null && (seat - nativeBearingMount.position).magnitude < .00001f)
            {
                // Follow the connecting rod's own rock, not just the coupling
                // rod's translating crank clock, throughout the full revolution.
                marker.SetParent(nativeBearingMount, false); marker.localPosition = Vector3.zero;
            }
            else { marker.SetParent(rod, false); marker.position = seat; }
            return true;
        }

        private static string RelativeTo(Transform root, Transform t)
        {
            var names = new List<string>();
            for (var x = t; x != null && x != root; x = x.parent) names.Add(x.name);
            names.Reverse();
            return string.Join("/", names);
        }

        // Port IDs and sync tags live in plain serialized string fields.
        private static void RewritePortIds(MonoBehaviour behaviour, Dictionary<string, string> map)
        {
            if (behaviour == null) return;
            foreach (var field in behaviour.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (field.FieldType == typeof(string) && field.GetValue(behaviour) is string value && map.TryGetValue(value, out var replacement))
                    field.SetValue(behaviour, replacement);
        }

        private static void Append<T>(ARefreshableChildrenController<T> controller, T item) where T : MonoBehaviour
        {
            if (controller == null || item == null) return;
            controller.entries = (controller.entries ?? Array.Empty<T>()).Where(e => e != null && e != item).Concat(new[] { item }).ToArray();
        }

        private static void RemoveOurs<T>(ARefreshableChildrenController<T> controller) where T : MonoBehaviour
        {
            if (controller?.entries == null) return;
            controller.entries = controller.entries.Where(e => e != null && !IsBigEndCup(e.transform)).ToArray();
        }
    }
}
#endif
