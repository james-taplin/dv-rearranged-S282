#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.ThingTypes;
using DV.Wheels;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // 2-8-8-8-2 Erie triplex: the third engine rides under the S282 tender, a
    // separate car. Its steam comes from the loco's native graph (the middle
    // engine in TenderMode); its pull is applied to the tender's bogies and is
    // limited by the tender's own weight, so grip falls as coal and water are
    // used, as on the real P-1. Its exhaust leaves the loco's blast.
    //
    // Nothing is saved on the tender: the link is rebuilt whenever the loco is
    // in this arrangement with an S282 tender coupled behind it, and removed on
    // uncoupling, switching, derailment or destruction (polled every physics tick).
    internal partial class WheelRearranger
    {
        // Tender engine cylinders just behind the tender's front buffer beam.
        private const float TenderCylinderFrontZ = -.35f;
        // Four of the tender's five visible axles (drivers plus trailing wheel) carry the drivers.
        private const float TenderDriverWeightShare = .8f, TenderEngineFriction = .24f;

        private TrainCar tenderEngineCar;
        private TrainCar reversedTenderReported;
        private BigMalletLayout tenderLayout;
        private float tenderNativeCylinderFront;
        private readonly Dictionary<Transform, Matrix4x4> tenderStaticMaps = new Dictionary<Transform, Matrix4x4>();
        private Transform tenderSourceRoot, tenderSourceL, tenderSourceR;
        private bool poweredTenderSelected;
        internal bool PoweredTenderSelected => poweredTenderSelected;
        private Transform tenderEngineRoot, tenderDriveL, tenderDriveR;
        private readonly List<GameObject> tenderHidden = new List<GameObject>();
        private float tenderForceN, tenderLimitN, tenderDemandN;
        private bool tenderSlipping;
        internal Transform TenderEffectsRoot => tenderEngineRoot != null && tenderEngineRoot.gameObject.activeInHierarchy ? tenderEngineRoot : null;
        internal Transform TenderExhaustOutlet => tenderPresentation != null ? tenderPresentation.Outlet : null;
        private ErieTenderPresentation tenderPresentation;

        internal bool TryMapTenderOutlet(Vector3 nativeOrigin, Vector3 nativeCentre, out Vector3 local)
        {
            local = default;
            if (tenderLayout == null || steamBody == null) return false;
            var layout = tenderLayout;
            var native = steamBody.InverseTransformPoint(nativeOrigin);
            var centre = steamBody.InverseTransformPoint(nativeCentre);
            var map = EngineMap(TenderCylinderFrontZ - layout.Scale * tenderNativeCylinderFront, layout.Scale);
            local = native + map.MultiplyPoint3x4(centre) - centre;
            return true;
        }

        // Called only in the prepared native pose, before changing the host.
        private void EnsurePoweredTenderSource()
        {
            if (tenderLayout != null) return;
            try
            {
                EnsureArticulatedAssets();
                // Hide the freshly created optional Franklin variants BEFORE
                // cloning a Walschaerts rear drive. Their clones are not in
                // articulatedAssets, so hiding the originals afterwards leaves
                // four stray cylinders in the shared rear/tender templates.
                foreach (var asset in articulatedAssets) if (asset != null) asset.gameObject.SetActive(false);
                tenderNativeCylinderFront = MeasureNativeCylinderFront();
                tenderLayout = MeasureBigMallet(WheelArrangementType.s28882, tenderEngine: true);
                EnsureBigMalletAssets(tenderLayout);
                // Shared Mallet parts can be destroyed/rebuilt for a later
                // layout. Keep our own inactive templates and their frozen
                // native poses instead of keys into that disposable cache.
                tenderSourceRoot = new GameObject("[Rearranged tender source]").transform;
                tenderSourceRoot.SetParent(MalletBody, false);
                tenderSourceRoot.gameObject.SetActive(false);
                tenderSourceL = CloneEngineDrive(bigMalletRearL, lfAnimator, "[Rearranged tender source L]", tenderSourceRoot, d => { });
                tenderSourceR = CloneEngineDrive(bigMalletRearR, rfAnimator, "[Rearranged tender source R]", tenderSourceRoot, d => { });
                foreach (var source in bigMalletStatics[WheelArrangementType.s28882].Statics)
                {
                    var clone = Object.Instantiate(source.gameObject, tenderSourceRoot).transform;
                    clone.name = source.name;
                    tenderStaticMaps.Add(clone, MalletBody.worldToLocalMatrix * source.localToWorldMatrix);
                }
                BuildTenderFrameSources();
            }
            catch
            {
                if (tenderSourceRoot != null) Object.Destroy(tenderSourceRoot.gameObject);
                tenderSourceRoot = tenderSourceL = tenderSourceR = null;
                tenderLayout = null; tenderStaticMaps.Clear(); throw;
            }
        }

        private void SelectPoweredTender(bool selected)
        {
            poweredTenderSelected = selected;
            if (!selected)
            {
                DetachTenderEngine();
                if (articulatedSimulation != null && !ArticulatedSimulation.IsTriplexId((int)currentWA))
                    articulatedSimulation.ConfigureTender(false, 1f);
                return;
            }
            if (tenderLayout == null) throw new InvalidOperationException("Powered tender source was not prepared.");
            articulatedSimulation = ArticulatedSimulation.Ensure(loco);
            float radius = .712f * tenderLayout.Scale;
            articulatedSimulation.ConfigureTender(true, PoweredTenderPolicy.RpmRatio(loco.SimController.drivingForce.wheelRadius, radius));
            SizeTenderEngine(radius, CylinderCalibration.TenderDesignMassKg);
        }

        // Tender cylinders keep their design adhesion at the loco's working
        // pressure (PowerBoost raises it). The Erie's tender engine is an LP stage
        // sized from the full-size HP bore; every other tender takes boiler steam.
        private void SizeTenderEngine(float radius, float ratedMassKg)
        {
            int id = (int)currentWA;
            double boiler = TractiveEffortModel.ReferencePressureBarAbs + (PowerBoost.Wanted(id, ArrangementSettings) ? PowerBoost.BoostBar : 0d);
            float? hpBore = CompoundSteamCircuit.FeedsTender(id)
                ? articulatedSimulation.RearEngine?.cylinderBore ?? throw new InvalidOperationException("Compound HP engine is missing.") : (float?)null;
            cylinderCalibration.ApplyTender(articulatedSimulation.MiddleEngine, radius, ratedMassKg, boiler, hpBore);
            Main.Logger.Log($"Tender engine: {articulatedSimulation.MiddleEngine.cylinderBore * 1000f:F0} mm bore at {boiler:F1} bar boiler" +
                (hpBore.HasValue ? $", LP stage of the {hpBore.Value * 1000f:F0} mm HP" : "") + $"; area scale {cylinderCalibration.TenderAreaScale:F2}.");
        }

        internal Vector3 TenderMechanismLocal
        {
            get
            {
                if (tenderDriveL == null || tenderEngineRoot == null) return Vector3.zero;
                float z = Enumerable.Range(1, 4).Average(i => tenderDriveL.Find("s282_wheels_driving_" + i).localPosition.z);
                return tenderEngineRoot.InverseTransformPoint(tenderDriveL.TransformPoint(new Vector3(0f, .7f, z)));
            }
        }

        private static bool IsS282Tender(TrainCar car) =>
            car != null && car.carLivery?.id == BodyLengthTender.RegularLivery && car.carType == TrainCarType.Tender;

        // Called every physics tick from FixedUpdate.
        private void TickTenderEngine(TrainCar car)
        {
            TrainCar wanted = null;
            if (car != null && poweredTenderSelected && tenderLayout != null && articulatedSimulation != null && !car.derailed)
            {
                var coupled = car.rearCoupler != null ? car.rearCoupler.coupledTo : null;
                var other = coupled != null ? coupled.train : null;
                if (IsS282Tender(other) && !other.derailed)
                {
                    // Engine placement and the kept trailing wheelset assume the tender's
                    // front faces the loco. A reversed tender runs unpowered instead.
                    if (coupled == other.frontCoupler) { wanted = other; reversedTenderReported = null; }
                    else if (!ReferenceEquals(reversedTenderReported, other))
                    {
                        reversedTenderReported = other;
                        Main.Logger.Warning($"Erie triplex tender {other.ID} is coupled rear-first; its tender engine stays off until it is turned.");
                    }
                }
            }
            if (wanted != tenderEngineCar || wanted == null && !ReferenceEquals(tenderEngineCar, null))
            {
                DetachTenderEngine();
                if (wanted != null)
                {
                    try { AttachTenderEngine(wanted); }
                    catch (Exception ex)
                    {
                        Main.Logger.Error($"Erie triplex tender engine could not be attached to {wanted.ID}: {ex}");
                        DetachTenderEngine();
                        tenderEngineCar = wanted;   // do not retry every tick; re-armed by uncoupling
                        return;
                    }
                }
            }
            if (tenderEngineRoot != null) ApplyTenderForce(car);
        }

        private void AttachTenderEngine(TrainCar tender)
        {
            if (tenderSourceL == null || tenderSourceR == null || tenderStaticMaps.Count == 0)
                throw new InvalidOperationException("The powered tender source has not been built.");
            tenderEngineCar = tender;
            BodyMassPhysics tenderMass=null;
            if(loco.GetComponent<BodyMassPhysics>()?.Enabled==true)
            {tenderMass=BodyMassPhysics.For(tender);tenderMass.Capture(tender);tenderMass.Enable();}
            float s = tenderLayout.Scale;
            float cylinderFront = tenderNativeCylinderFront;
            // The tender is rail-level at its front coupler, like the body frame.
            float offset = TenderCylinderFrontZ - s * cylinderFront;
            tenderEngineRoot = new GameObject("[Rearranged tender engine]").transform;
            tenderEngineRoot.SetParent(tender.transform, false);

            // Drives: copies of the configured four-axle rear engine.
            // The tender clock owns playback speed. A phase-driven host keeps its
            // speed parameter at zero. Configure the new mirror directly while
            // cloning, before activation and before copied mirrors are destroyed.
            tenderDriveL = CloneEngineDrive(tenderSourceL, lfAnimator, "[Rearranged tender drivetrain L]", tenderEngineRoot, d => { }, copySpeed: false);
            tenderDriveR = CloneEngineDrive(tenderSourceR, rfAnimator, "[Rearranged tender drivetrain R]", tenderEngineRoot, d => { }, copySpeed: false);
            foreach (var (drive, mirrored) in new[] { (tenderDriveL, true), (tenderDriveR, false) })
            {
                drive.localPosition = new Vector3(0f, 0f, offset);
                drive.localRotation = Quaternion.identity;
                drive.localScale = new Vector3(mirrored ? -1f : 1f, s, s);
                drive.gameObject.SetActive(true);
            }

            tenderRail = new EngineRail();
            for (int i = 1; i <= 4; i++)
                tenderRail.Add(0, offset + s * RequireArticulatedPart(tenderDriveL, "s282_wheels_driving_" + i).localPosition.z);
            tenderRail.Prepare();

            // Cylinders, guides, brakes and springs: the rear engine's, moved by
            // the rear-to-tender engine offset (body frame = tender frame axes).
            var body = MalletBody;
            var shift = Matrix4x4.Translate(new Vector3(0f, 0f, offset - tenderLayout.RearOffset));
            CloneTenderStatics(tenderEngineRoot, shift);

            // The tender's own bogie wheels and frames give way to the engine,
            // except the rearmost wheelset, which becomes the trailing truck.
            var rearmost = tender.Bogies.SelectMany(b => b.Axles.Select(a => a.transform))
                .OrderBy(a => tender.transform.InverseTransformPoint(a.position).z).FirstOrDefault();
            foreach (var bogie in tender.Bogies)
            {
                var frame = bogie.transform.Find("bogie_car");
                if (frame == null) continue;
                foreach (Transform child in frame)
                {
                    bool axle = child.name.StartsWith("[axle]", StringComparison.Ordinal);
                    if (axle && child == rearmost) continue;
                    var targets = axle ? child.Cast<Transform>().Select(t => t.gameObject) : new[] { child.gameObject };
                    foreach (var go in targets)
                        if (go.activeSelf && go.name != "ContactPoints") { go.SetActive(false); tenderHidden.Add(go); }
                }
            }

            // Native controller and rods retained; tender animation uses its
            // own engine frequency so different host diameters do not alter wheel speed.
            var animationClock = tenderEngineRoot.gameObject.AddComponent<TenderDriveAnimation>();
            animationClock.Initialize(articulatedSimulation, tenderDriveL.GetComponent<Animator>(), tenderDriveR.GetComponent<Animator>(),
                lfAnimator, rfAnimator, nativeLeftPhase, nativeRightPhase);
            articulatedSimulation.SetTenderEngine(true);
            // Presentation failure must never remove a working tender engine.
            try
            {
                tenderPresentation = tenderEngineRoot.gameObject.AddComponent<ErieTenderPresentation>();
                tenderPresentation.Releasing = () => ArticulatedEffects.TenderChanged(GetComponent<TrainCar>());
                tenderPresentation.Initialize(tender, steamNative.First().Materials);
            }
            catch (Exception ex) { Main.Logger.LogException("Erie tender exhaust presentation", ex); }
            try
            {
                tenderPolish = tenderEngineRoot.gameObject.AddComponent<ErieTenderPolish>();
                tenderPolish.Initialize(loco, tender, steamNative.First().Materials);
            }
            catch (Exception ex)
            {
                tenderPolish?.Release();
                Main.Logger.LogException("Erie tender underframe presentation", ex);
            }
            ArticulatedEffects.TenderChanged(GetComponent<TrainCar>());
            RefreshSteamConnectionsForTender();
            if(tenderMass!=null)
            {
                tenderMass.ApplyTender((int)currentWA,.712f*tenderLayout.Scale);
                SizeTenderEngine(.712f*tenderLayout.Scale,tenderMass.RatedMass);
            }
            if(!skipWheelArrangementChange)RefreshBigEndOiling(loco.loadedExternalInteractables);
            ExpansionLinkVisuals.SetTender(loco, tenderEngineRoot);
            Main.Logger.Log($"Erie triplex: tender engine attached to {tender.ID}; {2f * tenderLayout.Radius:0.00} m drivers, " +
                $"cylinders at {TenderCylinderFrontZ:0.00}, drivers {offset + s * firstLeftDriveWheel.localPosition.z:0.00}..{offset + s * fourthLeftDriveWheel.localPosition.z:0.00} (tender z).");
        }

        private void CloneTenderStatics(Transform parent, Matrix4x4 shift)
        {
            foreach (var entry in tenderStaticMaps)
            {
                var source = entry.Key;
                var bodyPose = shift * entry.Value;
                var clone = Object.Instantiate(source.gameObject, parent).transform;
                clone.name = "[Rearranged tender] " + source.name.Replace("[Rearranged eight-coupled rear] ", "");
                if (PacificHudsonAffine.TryDecompose(bodyPose, source.lossyScale, out var position, out var rotation, out var scale))
                { clone.localPosition = position; clone.localRotation = rotation; clone.localScale = scale; }
                else clone.localPosition = bodyPose.MultiplyPoint3x4(Vector3.zero);
                clone.gameObject.SetActive(true);
                EnableGeneratedRenderers(clone);
            }
        }

        private void DetachTenderEngine()
        {
            tenderRail = null;
            bool hadOilMounts=tenderEngineRoot!=null;
            if(hadOilMounts)ClearBigEndCups();
            if(tenderEngineCar!=null)tenderEngineCar.GetComponent<BodyMassPhysics>()?.SetEnabled(false);
            tenderPolish?.Release(); tenderPolish = null;
            articulatedSimulation?.SetTenderEngine(false);
            foreach (var go in tenderHidden) if (go != null) go.SetActive(true);
            tenderHidden.Clear();
            // Unbind native readers while their leaves and active hierarchy
            // still exist. Release removes the outlet before its callback, so
            // refresh cannot recreate tender effects during teardown.
            if (tenderPresentation != null) tenderPresentation.Release();
            else ArticulatedEffects.TenderChanged(GetComponent<TrainCar>());
            if (tenderEngineRoot != null)
            {
                ExpansionLinkVisuals.SetTender(loco, null);
                tenderEngineRoot.gameObject.SetActive(false);
                Object.Destroy(tenderEngineRoot.gameObject);
            }
            if (tenderEngineCar != null && tenderEngineRoot != null) Main.Logger.Log($"Erie triplex: tender engine detached from {tenderEngineCar.ID}.");
            tenderEngineRoot = tenderDriveL = tenderDriveR = null;
            tenderPresentation = null;
            tenderEngineCar = null;
            tenderForceN = tenderLimitN = tenderDemandN = 0f; tenderSlipping = false;
            RefreshSteamConnectionsForTender();
            if(hadOilMounts&&!skipWheelArrangementChange)RefreshBigEndOiling(loco.loadedExternalInteractables);
        }

        // Pull at the tender's rails, limited by the tender's own adhesion.
        private void ApplyTenderForce(TrainCar loco)
        {
            if (!MultiplayerSync.IsSimulationAuthority) return;
            var tender = tenderEngineCar;
            if (tender == null || tender.massController == null) return;
            float radius = .712f * tenderLayout.Scale;
            tenderDemandN = radius > 0f ? articulatedSimulation.TenderTorque / radius : 0f;
            tenderLimitN = TenderEngineFriction * tender.massController.TotalMass * -Physics.gravity.y * TenderDriverWeightShare;
            tenderSlipping = Mathf.Abs(tenderDemandN) > tenderLimitN;
            tenderForceN = Mathf.Clamp(tenderDemandN, -tenderLimitN, tenderLimitN);
            if (tenderForceN == 0f || tender.Bogies == null || tender.Bogies.Length == 0) return;
            if (tender.isEligibleForSleep) tender.ForceOptimizationState(sleep: false);
            float perBogie = tenderForceN / tender.Bogies.Length;
            var forward = loco.transform.forward;
            foreach (var bogie in tender.Bogies)
            {
                if (bogie == null || !bogie.enabled || bogie.rb == null || bogie.rb.isKinematic) continue;
                var axis = bogie.transform.forward;
                bogie.ApplyForce(Mathf.Sign(Vector3.Dot(axis, forward)) * perBogie);
            }
        }

        internal JObject TenderEngineReport() => !poweredTenderSelected ? null : new JObject
        {
            ["selected"] = poweredTenderSelected, ["hostArrangement"] = (int)currentWA,
            ["sourceReady"] = tenderSourceRoot != null && tenderSourceL != null && tenderSourceR != null && tenderStaticMaps.Count != 0,
            ["sourceStaticCount"] = tenderStaticMaps.Count,
            ["undercarriagePresentationReady"] = tenderPolish != null && tenderPolish.Ready,
            ["underframeSteamConnection"] = tenderPolish != null ? tenderPolish.Report() : null,
            ["unexpectedFranklinAssemblies"] = tenderEngineRoot == null ? 0 : tenderEngineRoot.GetComponentsInChildren<Transform>(true)
                .Count(t => t.gameObject.activeInHierarchy && (t.name == "franklin_type_b(Clone)" || t.name == "franklin_type_b_4444(Clone)")),
            ["driverRadiusM"] = tenderLayout != null ? .712f * tenderLayout.Scale : (float?)null,
            ["tender"] = tenderEngineCar != null ? tenderEngineCar.ID : null, ["attached"] = tenderEngineRoot != null,
            ["exhaustOutlet"] = TenderExhaustOutlet != null, ["visualEffects"] = ArticulatedEffects.TenderParticlesReady(GetComponent<TrainCar>()),
            ["audioEffects"] = ArticulatedEffects.TenderAudioReady(GetComponent<TrainCar>()),
            ["demandN"] = tenderDemandN, ["limitN"] = tenderLimitN, ["appliedN"] = tenderForceN, ["slipping"] = tenderSlipping,
            ["tenderMassKg"] = tenderEngineCar != null && tenderEngineCar.massController != null ? tenderEngineCar.massController.TotalMass : (float?)null
        };
    }
}
#endif
