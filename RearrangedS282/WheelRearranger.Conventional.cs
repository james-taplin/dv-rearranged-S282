#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DV.ThingTypes;
using DV.Wheels;
using LocoSim.Implementations.Wheels;
using LocoMeshSplitter.MeshLoaders;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private GeometryState stockGeometry, preparedGeometry;
        private Transform[] generatedRoots = Array.Empty<Transform>();
        private bool conventionalFault;
        private ArticulatedSimulation articulatedSimulation;
        private B99ExplosionMaterials explosionMaterials;
        private CylinderCalibration cylinderCalibration;
        private float preliminaryDriverShare = float.NaN;
        internal int ExplosionMaterialRendererCount => explosionMaterials?.Count ?? 0;
        internal bool ConventionalSetupBlocked => conventionalFault;
        internal string LastConventionalError { get; private set; }
        internal static string ConversionErrorMessage(Exception ex)
            => ex.GetType().Name+(string.IsNullOrWhiteSpace(ex.Message)?" (no message; see full exception in log)":": "+ex.Message);
        internal bool LastSwitchRestoredStock { get; private set; }
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
        private bool? structuralTenderOverride;
        // nativeStock: the harness's own returns to stock must be the genuine native
        // 2-8-2, even with the three-cylinder test option on (it is a case of its own).
        internal bool TrySwitchStructural(int id, bool tender, bool nativeStock = false)
        {
            if (!Stage2RuntimeChecks.Running || tender && !PoweredTenderPolicy.Supports(id)) return false;
            structuralTenderOverride = tender;
            structuralNativeStock = nativeStock;
            try { return TrySwitchStage2(id); }
            finally { structuralTenderOverride = null; structuralNativeStock = false; }
        }
        internal bool TrySwitchStructuralBody(int id,bool tender)
        {
            if(!Stage2RuntimeChecks.Running||tender&&!PoweredTenderPolicy.Supports(id))return false;
            structuralTenderOverride=tender;
            try{return TrySwitchBodyLength(id);}
            finally{structuralTenderOverride=null;}
        }
        // The radio's body path with a tender choice that overrides the saved setting for
        // this call only (Powered keeps the stock vehicle and fits the powered engine).
        private Settings.TenderChoice? structuralTenderChoice;
        internal bool TrySwitchStructuralBodyTender(int id,Settings.TenderChoice choice)
        {
            bool powered=choice==Settings.TenderChoice.Powered;
            if(!Stage2RuntimeChecks.Running||powered&&!PoweredTenderPolicy.Supports(id))return false;
            structuralTenderOverride=powered;structuralTenderChoice=choice;
            try{return TrySwitchRadioArrangement(id);}
            finally{structuralTenderOverride=null;structuralTenderChoice=null;}
        }
#endif

        // Background reapply waits silently on exactly the same native guards
        // as a manual switch. Remote snapshots retain their existing bypass.
        internal bool CanAutomaticallyReapply => !skipWheelArrangementChange && !conventionalFault &&
            (independentDrive == null || independentDrive.Settled) && ConventionalRunningGearReady(false);

        private bool ConventionalRunningGearReady(bool remote)
        {
            var car = GetComponent<TrainCar>();
            var sim = car?.SimController;
            return S282Target.CanModify(car) && sim?.simFlow != null &&
                sim.simFlow.TryGetPort("throttle.EXT_IN", out var throttle) &&
                sim.drivingForce != null && sim.wheelslipController != null && car.adhesionController != null &&
                (remote || (!car.derailed && !car.isExploded && Mathf.Abs(car.GetForwardSpeed()) <= .01f &&
                    throttle.Value <= .001f && Mathf.Abs(sim.drivingForce.generatedForce) <= 500f &&
                    !sim.wheelslipController.IsWheelslipping && !car.adhesionController.IsWheelSliding));
        }

        private string ConventionalReadinessDetails()
        {
            var car=GetComponent<TrainCar>();var sim=car?.SimController;
            float? throttle=null;
            if(sim?.simFlow!=null&&sim.simFlow.TryGetPort("throttle.EXT_IN",out var port))throttle=port.Value;
            return $"eligible={S282Target.CanModify(car)}, speed={car?.GetForwardSpeed():F5} m/s (limit 0.01), " +
                $"regulator={throttle} (limit 0.001), force={sim?.drivingForce?.generatedForce} N (limit 500), " +
                $"slip={sim?.wheelslipController?.IsWheelslipping}, slide={car?.adhesionController?.IsWheelSliding}, " +
                $"derailed={car?.derailed}, exploded={car?.isExploded}, simulationReady={sim?.simFlow!=null}.";
        }

        // The arrangement a conversion started from, for its log line only.
        private WheelArrangementType switchingFrom = WheelArrangementType.s282;

        private bool TrySwitchConventional(int id)
        {
            LastSwitchRestoredStock = false;
            bool remote = MultiplayerSync.ApplyingRemote;
            LastConventionalError=null;
            switchingFrom = currentWA;
            if (!WheelArrangement.IsSupportedId(id)) {LastConventionalError="Unsupported arrangement.";return false;}
            if (skipWheelArrangementChange||conventionalFault)
            {LastConventionalError=conventionalFault?"Conversion is blocked after an incomplete setup; reload before retrying.":"Another conversion is in progress.";return false;}
            if (!remote&&independentDrive!=null&&!independentDrive.Settled)
            {LastConventionalError="Independent engine force/slip state is still settling.";return false;}
            loco = GetComponent<TrainCar>();
#if B99_TURBINE_TRIAL
            if (id==TankSupplies.Id && (MultiplayerSync.InSession || (!requestBodyLength && BodyLayout?.Arrangement!=id)))
            {LastConventionalError="Use the single-player radio to convert a stopped S282 with its tender.";return false;}
            if (id == (int)WheelArrangementType.s686Turbine &&
                (MultiplayerSync.InSession || (!requestBodyLength && BodyLayout?.Arrangement != id)))
            {
                LastConventionalError = "The 6-8-6 S2 Turbine Conversion requires a single-player physical body conversion.";
                return false;
            }
#endif
            if (WheelArrangement.IsFatFellow(id) && !requestBodyLength && BodyLayout?.Arrangement != id)
            {
                LastConventionalError = "Fat Fellow requires its extended body. Select it with the rearranger radio.";
                return false;
            }
            var sim = loco?.SimController;
            if (!ConventionalRunningGearReady(remote))
            {
                LastConventionalError = "Conversion readiness refused: " + ConventionalReadinessDetails();
                Main.Logger.Warning(LastConventionalError);
                return false;
            }
            BodyLengthRecipe requestedBody=null;
            if(requestBodyLength)
            {
                try{requestedBody=BodyLengthLayout.ForManual(id);}
                catch(Exception ex){LastConventionalError="Body recipe selection failed: "+ConversionErrorMessage(ex);Main.Logger.LogException(LastConventionalError,ex);return false;}
                if(requestedBody!=null&&!S282Target.CanModify(loco))
                {LastConventionalError="Complete native restoration and servicing before changing this S282.";return false;}
                if(requestedBody!=null&&loco.GetComponent<BodyLengthRestoration>()?.Arrangement!=id&&!BodyLengthDimensions.IsUncoupled(loco)&&!BodyLengthTender.Allows(loco))
                {LastConventionalError="Attach the locomotive and tender, with the tender's rear end free and clear, before changing body length.";return false;}
            }
            Action moveInspectionPivots;
            try { moveInspectionPivots = EasyRiderBogiePlacement.PrepareForArrangement(loco, id); }
            catch (InvalidOperationException ex) { LastConventionalError = ConversionErrorMessage(ex); return false; }
            if(!BodyLengthRestoration.BeforeArrangement(loco,id,out var bodyReason))
            {conventionalFault=true;LastConventionalError=bodyReason;return false;}
            bool wantsTender = restorePoweredTender ?? (ArrangementSettings?.PoweredTenderEnabled(id) == true);
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
            if (Stage2RuntimeChecks.Running && structuralTenderOverride.HasValue) wantsTender = structuralTenderOverride.Value;
#endif
            bool removeTruck=ArrangementSettings?.RemoveTrailingTruck(id)==true;
            if (stockGeometry == null && id == 10 && !wantsTender && !removeTruck) return true;
            LastConventionalError = null;
            skipWheelArrangementChange = true;
            try
            {
                // The joined air lines sit on top of every other body change: take them off first.
                ReleaseArticulatedPilot();
                SuspendAirLines();
#if B99_STIRLING_SINGLE
                // Release the overlay before the body owner restores/destroys
                // its shortened meshes or prepared geometry rewrites bindings.
                SuspendStirlingPresentation();
#endif
                ReleaseIndependentDrive();
                DeltaTrailingTruckCompatibility.Suspend(loco);
                loco.GetComponent<ExpansionLinkVisuals>()?.Suspend();
                loco.GetComponent<S060WheelVisuals>()?.Suspend();
                // Capture and measure the native S282, including automatic first
                // setup and stock-length manual selections. Resume Cruz in finally
                // only when no physical recipe remains committed.
                CruzBodyCompatibility.Set(loco,true);
                DetachTenderEngine();
                if (stockGeometry == null)
                {
                    splitS282A = GetComponent<S282AMeshLoader>();
                    if (splitS282A == null || transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)") == null)
                        throw new InvalidOperationException("Loco Mesh Splitter has not prepared this S282 yet.");
                    // Extract rods before modifying the locomotive, using the original mod's helper.
                    var meshes = MeshFinder.Instance;
                    BodyMassPhysics.For(loco).Capture(loco);
                    stage2Physics = new B99PhysicsState(loco);
                    stockGeometry = new GeometryState(loco);
                    explosionMaterials = new B99ExplosionMaterials(loco,
                        transform.Find("LocoS282A_Body/MovingParts_LOD0"));
                    var originalTransforms = new HashSet<Transform>(GetComponentsInChildren<Transform>(true));
                    try
                    {
                        SetupBody(); SetupLubrication(); SetupAir();
                        if (loco.AreExternalInteractablesLoaded) LoadExternalInteractables(loco.loadedExternalInteractables);
                        SetupFrontBogie(); SetupRearBogie(); SetupDrivers();
                        CacheDriverLayouts();
                        CacheDrivenSprings();
                        CacheConnectingRodSpacing();
                        CacheOilCupMounts();
                        CacheBrakeReleaseMount();
                        CacheCylinderCasings();
                        CacheSteamConnections();
                        SetupPacificHudsonValveGear();
                        SetupArticulatedGeometry();
                        preparedGeometry = new GeometryState(loco);
                    }
                    finally
                    {
                        generatedRoots = GetComponentsInChildren<Transform>(true)
                            .Where(t => !originalTransforms.Contains(t) && originalTransforms.Contains(t.parent)).ToArray();
                    }
                }
                float quarteringCycle = CaptureQuarteringCycle();
                if(requestedBody!=null)PrepareRequestedBody(requestedBody);
                BodyLengthPresentation.Suspend(loco);
                if (cylinderCalibration == null)
                    cylinderCalibration = new CylinderCalibration(sim.simFlow.OrderedSimComps.OfType<LocoSim.Implementations.ReciprocatingSteamEngine>().ToArray(),
                        stage2Physics.DriverRadius, stage2Physics.OriginalSlipCoefficient,
                        stage2Physics.OriginalPowered.Length, stage2Physics.OriginalTotalAxles);
                PrepareThreeCylinder(id);
                // Logged before stock is restored below, so it names the real starting layout.
                Main.Logger.Log($"Switching an S282 from {switchingFrom} to {(WheelArrangementType)id}");
                if (id == 10)
                {
                    moveInspectionPivots?.Invoke();
                    if (wantsTender) { preparedGeometry.Restore(); EnsurePoweredTenderSource(); }
                    RestoreConventionalStock(quarteringCycle);
                    if(removeTruck)ApplyStockTrailingTruckRemoval();
                }
                else
                {
                    cylinderCalibration.Restore();
                    SuspendHiddenNativeLinkages(); SuspendReverserLinks();
                    SuspendSteamConnections();
                    SuspendEasyRiderGeometry();
#if B99_TURBINE_TRIAL
                    SuspendTurbine();
#endif
                    SuspendConnectingRodSpacing();
                    RestoreCylinderCasings();
                    ArticulatedEffects.Deinit(loco);
                    articulatedSimulation?.Restore();
                    SuspendArticulatedGeometry();
                    SuspendAdditionalGeometry();
                    Suspend4144Geometry();
                    SuspendDrivenSprings();
                    SuspendDriverLayout();
                    preparedGeometry.Restore();
                    moveInspectionPivots?.Invoke();
                    var bodyLayout=BodyLayout;
                    var bodyPresentation=bodyLayout==null?null:BodyLengthPresentation.Begin(loco,bodyLayout);
                    currentWA = WheelArrangementType.s282;
                    if (wantsTender) EnsurePoweredTenderSource();
                    if (WheelArrangement.IsArticulatedId(id))
                    {
                        articulatedSimulation = ArticulatedSimulation.Ensure(loco);
                        if (id == (int)WheelArrangementType.s2662)
                        {
                            ApplyMalletGeometry(0f, Mallet262DriverScale);
                            // James, 23 Nov 2026: lead axle 5 cm forward; nothing else changes (the Little Boy shares the geometry call, not this).
                            foreach (var part in new[] { firstFrontAxle, firstFrontAxleSupport, firstFrontAxleSupportLOD })
                                part.localPosition += Vector3.forward * Mallet262LeadForwardM;
                        }
                        else if (id == (int)WheelArrangementType.s4664LittleBoy) ApplyLittleBoyGeometry();
                        else if (id == (int)WheelArrangementType.s22222) ApplyTriplexGeometry(true);
                        else if (id == (int)WheelArrangementType.s02220) ApplyTriplexGeometry(false);
                        else if (id == (int)WheelArrangementType.s24440) ApplyTriplexGeometry(true, true);
                        else if (IsBigMallet(id) || id == (int)WheelArrangementType.s28882) ApplyBigMalletGeometry((WheelArrangementType)id);
                        else ApplyArticulatedGeometry(id);
                        SetOilCupRayPassThrough(true);
#if B99_ALL_STANDARD
                        if (RaisesReservoirs(id)) { RaiseReservoirsOntoBoard(); SeatLubricatorOnBoard(); }
#endif
                    }
                    else
                    {
                        if (id == (int)WheelArrangementType.s4144) Apply4144Geometry();
                        else
                        {
                            ApplyLegacyGeometry(id);
#if B99_TURBINE_TRIAL
                            if (id == (int)WheelArrangementType.s686Turbine) ApplyTurbine();
#endif
                            if (EasyRiderBogiePlacement.IsSelected(id)) ApplyEasyRiderGeometry();
#if B99_STIRLING_SINGLE
                            ApplyStirlingCarryingGeometry(id);
#endif
                            if (WheelArrangement.IsScotchGliderVariant(id)) ApplyScotchGliderGeometry(id == (int)WheelArrangementType.s462Alternate);
                            ApplyScaledLeadBogie(id);
                            if (UsesSmallerSixCoupledLeadWheels(id)) ResizeLeadingWheels(SixCoupledLeadWheelScale / 1.25f);
                            else if (UsesSmallerEightCoupledLeadWheels(id)) ResizeLeadingWheels(EightCoupledLeadWheelScaleFactor);
                            else if (id == (int)WheelArrangementType.s484) ResizeLeadingWheels(NorthernLeadRollingRadiusM / .44375f);
                            ApplyLargeDriverClearance(id, sim.drivingForce.wheelRadius);
                            ApplyHighSpeedDriverScale(id, sim.drivingForce.wheelRadius);
                            ApplyHighSpeedLead(id);
                            ApplyExpressSetback(id);
                            if (WheelArrangement.IsZeroLeadingConventional(id)) ApplyZeroLeadingRunningGear(id);
                            bool prairie = id == (int)WheelArrangementType.s262;
                            bool mogul = id == (int)WheelArrangementType.s260;
                            if (prairie || mogul)
                            {
                                ApplyThreeDriverForwardSpacing(prairie ? PrairieDriverForward : MogulDriverForward);
                                RestoreStockCylinderFittings();
                            }
                            if (prairie) ApplyPrairieTrailingTruck();
                            ApplyAdriaticGeometry(id);
                            ApplyDriverLayout(id);
                            SeatAdriaticDriverFittings(id);
                            ApplyConnectingRodSpacing(id, CentreFourCoupledCylinders(id));
                            ApplyNativeCylinders(id);
                            ApplyTwelveSmallCylinderAdvance(id);
                            if (prairie || mogul)
                                ApplyPacificHudsonValveGear(prairie ? ArrangementSettings.polishedPacificHudsonValveGear :
                                    ArrangementSettings.show6CoupledValveGear, nativeCylinderHardware: true);
                            else if (UsesReservoirClearance(id))
                                ApplyPacificHudsonValveGear(ArrangementSettings.show282BigValveGear);
                            else if (id == (int)WheelArrangementType.s462 || id == (int)WheelArrangementType.s464 || (id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T) || WheelArrangement.IsScotchGliderVariant(id))
                                ApplyPacificHudsonValveGear(ArrangementSettings.polishedPacificHudsonValveGear);
                            else if (id == (int)WheelArrangementType.s440 || id == (int)WheelArrangementType.s442 ||
                                id == (int)WheelArrangementType.s444 || id == (int)WheelArrangementType.s240)
                                ApplyPacificHudsonValveGear(ArrangementSettings.show4CoupledValveGear);
                            else if (id == (int)WheelArrangementType.s460)
                                ApplyPacificHudsonValveGear(ArrangementSettings.show6CoupledValveGear);
                            else if (id >= (int)WheelArrangementType.s0120 && id <= (int)WheelArrangementType.s4122)
                                ApplyPacificHudsonValveGear(ArrangementSettings.show12CoupledValveGear);
                            AlignAdditionalPoweredAxles(id);
                            MoveZeroTwelveGuidePlate(id);
                            MoveUnionPacificGuidePlate(id);
                        }
                    }
                    ApplyCylinderCasings(id);
                    ApplyFranklinDriverPins(id);
                    trailingTruckRemoved=removeTruck;
                    if(removeTruck)RemoveSelectedTrailingTruck();
                    else if(ArrangementSettings?.TrailingBogieFrame(id)==true)ApplyTrailingBogieFrame(id);
                    foreach (var bogie in loco.Bogies)
                        bogie.axles = Enumerable.Range(0, bogie.transform.Find("bogie_car").childCount)
                            .Select(i => bogie.transform.Find("bogie_car").GetChild(i))
                            .Where(t => t.name.StartsWith("[axle]", StringComparison.Ordinal) && t.gameObject.activeInHierarchy)
                            .Select(t => new Bogie.AxleInfo(t)).ToArray();
                    var powered = new[] { driveAxle1, driveAxle2, driveAxle3, driveAxle4, driveAxle5, driveAxle6, driveAxle7 }
                        .Concat(BigMalletExtraAxles())
                        .Where(t => t != null && t.gameObject.activeInHierarchy).Select(t => t.GetComponent<PoweredWheel>()).ToArray();
                    int total = loco.Bogies.Sum(b => b.Axles.Length);
                    var wheels = EffectiveLocomotiveWheels(id);
                    int expectedPowered = WheelArrangement.IsArticulatedId(id) ? wheels.Skip(1).Take(wheels.Length - 2).Sum() / 2 : wheels[1] / 2;
                    if (powered.Length != expectedPowered || total != wheels.Sum() / 2)
                        throw new InvalidOperationException("Active physical axles do not match the selected arrangement.");
                    // Finish geometry before deriving mass and native adhesive load.
                    ApplySteamConnections(id);
                    if(bodyLayout!=null)FinishBodyFittings(bodyPresentation,bodyLayout);
#if B99_STIRLING_SINGLE
                    FinishStirlingPresentation();
#endif
                    // Last geometry step: one spring per visible driven axle (the 2-2-2 has its own suspension).
                    // Presentation only: a failure is logged and never blocks the conversion.
                    if (!WheelArrangement.IsSingleDriver(id))
                        try { ApplyDrivenSprings(id); }
                        catch (Exception ex) { SuspendDrivenSprings(); Main.Logger.LogException("Driven springs could not be placed", ex); }
                    loco.GetComponent<BodyMassPhysics>()?.Apply(id);
                    var groups = WheelArrangement.IsArticulatedId(id)
                        ? wheels.Skip(1).Take(wheels.Length - 2).Select(w => w / 2).ToArray() : new[] { wheels[1] / 2 };
                    float mass = loco.massController.TotalMass;
                    float fraction = WheelArrangement.IsSingleDriver(id)
                        ? ConventionalPhysics.DriverWeightFraction(groups, total, mass)
                        : ConventionalPhysics.TargetDriverWeightFraction(wheels, BodyMassPhysics.Rated(loco), WheelArrangement.IsArticulatedId(id));
                    float cap=groups.Where(g=>g>0).Sum(g=>g*Mathf.Min(32000f,ConventionalPhysics.MaxDrivenAxleLoadKg(g)))/BodyMassPhysics.Rated(loco);
                    fraction=BodyMassPhysics.DriverShare(loco,powered,fraction,Mathf.Min(1f,cap));
                    preliminaryDriverShare = fraction;
                    stage2Physics.Apply(sim.drivingForce.wheelRadius, powered, total, fraction);
                    Main.Logger.Log($"Driver weight: {fraction * mass / 1000f:F1} t on {powered.Length} driven axles " +
                        $"(equal share {(float)powered.Length / total * mass / 1000f:F1} t of {mass / 1000f:F0} t).");
                    currentWA = (WheelArrangementType)id;
                    // Measure the final presented drivers, including pitch replacements and engine clones.
                    try { ClearDriverGuidePlates(id); }
                    catch (Exception ex) { Main.Logger.LogException("Could not check crosshead guide clearance", ex); }
                    if (WheelArrangement.IsArticulatedId(id)) articulatedSimulation.Apply(id);
                    if (powered.Length != 0 && !WheelArrangement.IsSingleDriver(id))
                    {
                        var active = sim.simFlow.OrderedSimComps.OfType<LocoSim.Implementations.ReciprocatingSteamEngine>()
                            .Where(e => !(e is ArticulatedRearEngine aux) || (aux.Active && !aux.TenderMode)).ToArray();
                        // Simple duplexes, triplexes and the Little Boy share their
                        // capacity equally; compounds get a full-size HP rear pair and a larger LP front pair.
                        bool compoundEngines = CompoundSteamCircuit.Supports(id);
                        bool equalEngines = WheelArrangement.IsArticulatedId(id) && !compoundEngines;
                        // 3.x: each working bore follows its visible casing (the only sizing mode).
                        cylinderCalibration.ApplyGeometry(active,WorkingBoreScale,equalEngines,compoundEngines,
                            id == (int)WheelArrangementType.s28882 ? CylinderCalibration.ErieMainLowPressureShare : 1f,
                            PowerBoost.Wanted(id, ArrangementSettings) ? PowerBoost.FlowScale : 1f);
                        Main.Logger.Log("Working cylinder capacity matched to cylinder size: bore x" +
                            string.Join(", x", active.Select(e => WorkingBoreScale(e).ToString("F3"))) +
                            $" on {active.Length} engine(s){EqualEnginesNote(active)}.");
                    }
                    RefreshConventionalRollingAudio();
                }
                if (id != 10) ApplyDriverQuartering(quarteringCycle, true);
                SelectPoweredTender(wantsTender);
                articulatedSimulation?.ConfigureCompound(id);
                // Host-owned per-car profile in multiplayer. A failed boost never blocks the conversion.
                try { PowerBoost.Set(loco, PowerBoost.Wanted(id, ArrangementSettings)); }
                catch (Exception ex) { Main.Logger.LogException("Power boost could not be applied; native boiler kept", ex); }
                try { BoilerWaterUse.Set(loco, BoilerWaterUse.Wanted(id)); }
                catch (Exception ex) { Main.Logger.LogException("Boiler water use could not be changed; native use kept", ex); }
                RefreshCompoundGauges();
                ConfigureIndependentDrive(quarteringCycle);
                UpdateExternalControlPositions();
                RestoreNativeLubricatorAnimation();
                ApplyHiddenNativeLinkages(id);
                ApplyReverserLinks(id);
                ApplyOilCupMounts();
                ApplyBrakeReleaseMount();
                B99Oilcups.Bind(loco, loco.loadedExternalInteractables);
                RefreshBigEndOiling(loco.loadedExternalInteractables);
                ArticulatedEffects.Refresh(loco, WheelArrangement.IsArticulatedId(id) || poweredTenderSelected);
                ApplyThreeCylinder(id, quarteringCycle);
                if(id==TankSupplies.Id)
                {
                    if(!requestBodyLength)TankSupplies.For(loco).Activate(null);
                    FitTankEngine();
                }
                // Includes inactive conventional LODs and lazily created rear
                // engines. Exclude other integrations' separately owned effects.
                // Any proxy registered below must unregister before its owner
                // destroys it, including stock, reapply and pool-return paths.
                foreach (var retarget in GetComponentsInChildren<DriveRetarget>(true))
                    retarget.Retire = renderers => explosionMaterials?.Forget(renderers);
                explosionMaterials?.Refresh(GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => !DeltaTrailingTruckCompatibility.IsPresentation(r.transform) &&
#if B99_STIRLING_SINGLE
                        // Car Changer owns the authored body kit's material swaps.
                        // Include inactive owners: retired kits survive until
                        // frame end and must never enter the native swap cache.
                        r.GetComponentsInParent<StirlingBodywork>(true).Length == 0 &&
#endif
                        !ArticulatedEffects.IsOwnedPresentation(r.transform)));
                BodyLengthPresentation.RefreshGadgetContacts(loco);
                ApplyAirLines();
                if (WheelArrangement.IsArticulatedId(id))
                {
                    BindSingleCarriers();
                    BindArticulatedPilot(id);
                }
#if B99_TURBINE_TRIAL
                if (currentWA == WheelArrangementType.s686Turbine)
                    turbineDrive = TurbineDrive.Bind(loco, sim.drivingForce, MainSteamEngine());
#endif
#if B99_DIAGNOSTICS
                LogStage2State("arrangement applied");
#endif
                return true;
            }
            catch (Exception ex)
            {
                LastConventionalError = ConversionErrorMessage(ex);
                Main.Logger.LogException("Conventional trial conversion failed; restoring stock", ex);
                try { if (stockGeometry != null) {
                    var physical=loco.GetComponent<BodyLengthRestoration>();
                    if(physical?.Committed==true&&!BodyLengthDimensions.IsUncoupled(loco)&&!BodyLengthTender.Allows(loco))
                    {conventionalFault=true;Main.Logger.Error("Body presentation failed after saved connections; retained committed physical anchors. Reload a compatible build.");}
                    else
                    {
                        physical?.RestoreStock();
                        RestoreConventionalStock();
                        // A stock 2-8-2 draws on its tender. The body path rebinds these if it returns to the tank engine.
                        try { loco.GetComponent<TankSupplies>()?.Suspend(); }
                        catch (Exception tank) { Main.Logger.LogException("Tank supply release failed", tank); }
                        try { PowerBoost.Set(loco, false); }
                        catch (Exception boost) { Main.Logger.LogException("Power boost restoration failed", boost); }
                        try { BoilerWaterUse.Set(loco, false); }
                        catch (Exception water) { Main.Logger.LogException("Boiler water use restoration failed", water); }
#if B99_TURBINE_TRIAL
                        if (switchingFrom == WheelArrangementType.s686Turbine || id == (int)WheelArrangementType.s686Turbine)
                        {
                            B99Oilcups.Bind(loco, loco.loadedExternalInteractables);
                            RefreshBigEndOiling(loco.loadedExternalInteractables);
                        }
#endif
                        LastSwitchRestoredStock = true;
                    }
                } }
                catch (Exception restore) { conventionalFault=true;Main.Logger.LogException("Stock restoration failed; further conversion blocked until reload", restore); }
                // An incomplete setup must never be repeated over partially generated geometry.
                conventionalFault |= stockGeometry != null && preparedGeometry == null;
                return false;
            }
            finally { skipWheelArrangementChange = false; DeltaTrailingTruckCompatibility.Refresh(loco);
                loco.GetComponent<ExpansionLinkVisuals>()?.Refresh();
                loco.GetComponent<S060WheelVisuals>()?.Refresh();
                CruzBodyCompatibility.Set(loco,loco.GetComponent<BodyLengthRestoration>()?.Committed==true); }
        }

        private void PrepareRequestedBody(BodyLengthRecipe requestedBody)
        {
            preparedGeometry.Restore();
            CruzBodyCompatibility.RestoreNative(loco);
            // The legacy no-leading-wheel layouts move the native pilot
            // and front coupling by 0.47 m. Undo that known placement
            // before validating the next (leading-wheel) body recipe.
            var front=loco.FrontCouplerAnchor.localPosition;
            var offset=requestedBody.OriginalFront-front;
            if(loco.GetComponent<BodyLengthRestoration>()?.Committed!=true&&
                Mathf.Abs(offset.x)<.0001f&&Mathf.Abs(offset.y)<.0001f&&Mathf.Abs(offset.z-.47f)<.0001f)
                splitS282A.MovePilot(new Vector2(0f,offset.z));
            BodyLengthRestoration.RestoreEarly(loco,requestedBody);
        }

        private void RestoreConventionalStock(float? quarteringCycle = null)
        {
            ReleaseArticulatedPilot();
            SuspendAirLines();
            SuspendThreeCylinder();
#if B99_STIRLING_SINGLE
            SuspendStirlingPresentation();
#endif
            EasyRiderBogiePlacement.Prepare(loco, false)?.Invoke();
            SuspendEasyRiderGeometry();
#if B99_TURBINE_TRIAL
            SuspendTurbine();
#endif
            loco.GetComponent<BodyMassPhysics>()?.RestoreStock();
            BodyLengthPresentation.Suspend(loco);
            float cycle = quarteringCycle ?? CaptureQuarteringCycle();
            ReleaseIndependentDrive();
            DetachTenderEngine();
            poweredTenderSelected = false;
            trailingTruckRemoved = false;
            cylinderCalibration?.Restore();
            preliminaryDriverShare = float.NaN;
            SuspendHiddenNativeLinkages(); SuspendReverserLinks();
            SuspendSteamConnections();
            SuspendConnectingRodSpacing();
            RestoreCylinderCasings();
            ArticulatedEffects.Deinit(loco);
            articulatedSimulation?.Restore();
            SuspendArticulatedGeometry();
            SuspendAdditionalGeometry();
            Suspend4144Geometry();
            SuspendDrivenSprings();
            SuspendDriverLayout();
            stockGeometry.Restore();
            ApplyDriverQuartering(cycle, false);
            // Restore original parent ownership before deactivating generated frames.
            foreach (var t in generatedRoots) if (t != null) t.gameObject.SetActive(false);
            stage2Physics.Restore();
            RefreshConventionalRollingAudio();
            currentWA = WheelArrangementType.s282;
            UpdateExternalControlPositions();
            derailModifier = 0f;
            BodyLengthPresentation.RefreshGadgetContacts(loco);
        }

        // Native pooling can reuse this GameObject for a different locomotive.
        // Restore its per-car stock snapshot before native reset/pooling begins.
        internal bool ResetConventionalForPool()
        {
            try
            {
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
                Stage2RuntimeChecks.Cancel(this);
#endif
                loco = GetComponent<TrainCar>();
                ClearBigEndCups();
                DeltaTrailingTruckCompatibility.Clear(loco);
                loco.GetComponent<ExpansionLinkVisuals>()?.Clear();
                loco.GetComponent<S060WheelVisuals>()?.Clear();
                EasyRiderBogiePlacement.Prepare(loco, false, pooling: true)?.Invoke();
                if (stockGeometry != null) RestoreConventionalStock();
                currentWA = WheelArrangementType.s282;
                return true;
            }
            catch (Exception ex)
            {
                Main.Logger.LogException("Could not restore stock running gear before pooling this S282", ex);
                return false;
            }
        }

        private void OnDestroy()
        {
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
            Stage2RuntimeChecks.Cancel(this);
#endif
            SuspendAirLines();
            SuspendFranklinDriverPins();
            MultiplayerSync.Forget(GetComponent<TrainCar>());
            LongRigidDerail.Clear(GetComponent<TrainCar>());
            { var squealCar = GetComponent<TrainCar>(); if (!ReferenceEquals(squealCar, null)) Squealing.Remove(squealCar); }
            ThreeCylinderAudioOwners.Remove(this);
            ReleaseIndependentDrive();
            cylinderCalibration?.Restore();
            ClearBigEndCups();
            compoundGaugeGeneration++; ClearCompoundGauges();
            SuspendHiddenNativeLinkages(); SuspendReverserLinks();
            SuspendSteamConnections();
            SuspendEasyRiderGeometry();
#if B99_TURBINE_TRIAL
            SuspendTurbine();
#endif
            DisposeConnectingRodSpacing();
            DisposeDriverLayouts();
            DisposeCylinderCasings();
            // The tender engine lives on another car: give the tender its bogies back.
            DetachTenderEngine();
            ArticulatedEffects.Deinit(loco);
            DisposeArticulatedGeometry();
            DisposePacificHudsonValveGear();
            DisposeAdditionalGeometry();
            // Unity may destroy the TrainCar component before this owner. Mesh
            // assets still need explicit cleanup even when the car compares null.
            if (loco == null) return;
            loco.ExternalInteractableLoaded -= OnExternalInteractablesLoaded;
            loco.ExternalInteractableAboutToBeUnloaded -= OnExternalInteractablesUnloading;
            loco.InteriorLoaded -= OnInteriorLoadedForGauges;
            loco.InteriorAboutToBeUnloaded -= OnInteriorUnloadingForGauges;
        }

        private void OnDisable()
        {
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
            Stage2RuntimeChecks.Cancel(this);
#endif
        }

        // Restore only properties the legacy geometry path edits. Never rewind the
        // locomotive or bogie rigidbodies to their location at initialization.
        private sealed class GeometryState
        {
            private readonly List<Action> restore = new List<Action>();
            public GeometryState(TrainCar car)
            {
                CaptureFrontCouplingMounts(car);
                // Car Changer owns the live lamp offsets, glass and S118 door hide.
                // A snapshot can predate selection or removal by many conversions.
                var optics = car.transform.Find("LocoS282A_Headlights/FrontSide");
                foreach (var t in car.GetComponentsInChildren<Transform>(true))
                {
                    if (DeltaTrailingTruckCompatibility.IsPresentation(t) || ArticulatedEffects.IsOwnedPresentation(t)) continue;
                    if ((optics != null && t != optics && t.IsChildOf(optics)) ||
                        t.name == "s282a_headlight" || t.name.StartsWith("s282a_split_smokebox_door", StringComparison.Ordinal)) continue;
                    var p = t.localPosition; var q = t.localRotation; var s = t.localScale;
                    var parent = t.parent; int sibling = t.GetSiblingIndex();
                    var name = t.name; bool active = t.gameObject.activeSelf;
                    bool pose = t != car.transform && t.GetComponent<Rigidbody>() == null;
                    restore.Add(() => { if (t == null || BodyLengthRestoration.Owns(car,t)||CruzBodyCompatibility.Owns(car,t)) return; t.name = name;
                        if (pose) {
                            if (t.parent != parent) t.SetParent(parent, false);
                            t.SetSiblingIndex(sibling);
                            t.localPosition = p; t.localRotation = q; t.localScale = s;
                        }
                        // Car Changer owns this object's active flag. Our rail edits only change renderers.
                        if (name != "s282a_handrail_f") t.gameObject.SetActive(active); });
                }
                foreach (var f in car.GetComponentsInChildren<MeshFilter>(true))
                { if (DeltaTrailingTruckCompatibility.IsPresentation(f.transform) || ArticulatedEffects.IsOwnedPresentation(f.transform)) continue;
                    if (optics != null && f.name == "ext headlights_glass_F" && f.transform.parent == optics) continue;
                    var mesh = f.sharedMesh; restore.Add(() => { if (f != null) f.sharedMesh = mesh; }); }
                foreach (var r in car.GetComponentsInChildren<Renderer>(true))
                { if (DeltaTrailingTruckCompatibility.IsPresentation(r.transform) || ArticulatedEffects.IsOwnedPresentation(r.transform)) continue;
                    bool enabled = r.enabled; restore.Add(() => { if (r != null) r.enabled = enabled; }); }
                foreach (var a in car.GetComponentsInChildren<Animator>(true))
                { if (DeltaTrailingTruckCompatibility.IsPresentation(a.transform) || ArticulatedEffects.IsOwnedPresentation(a.transform)) continue;
                    var controller = a.runtimeAnimatorController;
                    bool keepState = a.keepAnimatorControllerStateOnDisable;
                    restore.Add(() => { if (a != null) { a.runtimeAnimatorController = controller; a.keepAnimatorControllerStateOnDisable = keepState; } }); }
                foreach (var j in car.GetComponentsInChildren<Joint>(true))
                { if (DeltaTrailingTruckCompatibility.IsPresentation(j.transform)) continue;
                    var anchor = j.connectedAnchor; bool auto = j.autoConfigureConnectedAnchor;
                    restore.Add(() => { if (j != null && !BodyLengthRestoration.OwnsJoint(car,j) && !EasyRiderBogiePlacement.OwnsJoint(car,j)) { JointAnchorRestoration.Restore(j,j.anchor,anchor,auto); } }); }
                foreach (var b in car.Bogies)
                { var axles = b.Axles; restore.Add(() => b.axles = axles); }
                foreach (var wheel in car.GetComponentsInChildren<PoweredWheel>(true))
                {
                    var wheelTransform = wheel.wheelTransform; var axis = wheel.localRotationAxis;
                    restore.Add(() => { if (wheel != null) { wheel.wheelTransform = wheelTransform; wheel.localRotationAxis = axis; } });
                }
                // Carrying-wheel radii: SetupRearBogie (0.575 -> 0.529) and ShowFourLeadingWheels
                // (0.355 -> 0.44375) edit them in place. The powered radii belong to B99PhysicsState.
                foreach (var rotater in car.GetComponentsInChildren<WheelRotationViaCode>(true))
                {
                    if (DeltaTrailingTruckCompatibility.IsPresentation(rotater.transform) || ArticulatedEffects.IsOwnedPresentation(rotater.transform)) continue;
                    float radius = rotater.wheelRadius;
                    restore.Add(() => { if (rotater != null) rotater.wheelRadius = radius; });
                }
                // Native component-owned arrays replaced by the original setup.
                var fieldNames = new HashSet<string> { "transformsToRotate", "brakeRenderers", "wheelSparks", "sparkAnchors", "sparks", "chainCouplerPosition", "hosesPosition" };
                foreach (var component in car.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null))
                foreach (var field in component.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (DeltaTrailingTruckCompatibility.IsPresentation(component.transform) || ArticulatedEffects.IsOwnedPresentation(component.transform)) continue;
                    if (!fieldNames.Contains(field.Name) || field.IsInitOnly) continue;
                    var value = field.GetValue(component);
                    restore.Add(() => { if (component != null) field.SetValue(component, value); });
                }
            }
            private void CaptureFrontCouplingMounts(TrainCar car)
            {
                // LMS MovePilot moves these two mount roots along with the pilot.
                // DV parents them under car.interior, a separate scene root, so
                // the car hierarchy snapshot below cannot restore them. Restore
                // only the mount positions, never native chain/hose IK or state.
                var visual = car.frontCoupler?.visualCoupler;
                foreach (var mount in new[] { visual?.chain, visual?.hoses })
                {
                    if (mount == null) continue;
                    var position = mount.localPosition;
                    restore.Add(() => { if (mount != null && !BodyLengthRestoration.Owns(car,mount)) { mount.localPosition = position; NativeChainReset.Follow(mount); } });
                }
            }
            public void Restore() { foreach (var action in restore) action(); }
        }
    }
}
#endif
