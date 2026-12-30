#if B99_ALL_STANDARD
using System;
using System.Collections;
using DV.Simulation.Cars;
using DV.ThingTypes;
using HarmonyLib;
using LocoMeshSplitter.MeshLoaders;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // Per-instance lifecycle only: shared loco definitions and prefabs are never
    // edited. Native simCarState follows ordinary S282 save/restore, including a
    // pending choice that could not safely be applied, including unique cars.
    internal sealed class ConventionalSpawn : MonoBehaviour
    {
        private static readonly System.Random Random = new System.Random();
        private readonly ConventionalArrangementState state = new ConventionalArrangementState();
        private TrainCar car;
        private Coroutine pending;
        private bool waitingReported;
        // A spawn that changes the body or tender waits this long for its tender to be ready.
        private const float BodyWaitSeconds = 30f;

        internal static void RegisterPatches(Harmony harmony)
        {
            LocoOwnershipCompatibility.Register(harmony);
            harmony.CreateClassProcessor(typeof(TankSupplies.AutoCouple)).Patch();
            harmony.CreateClassProcessor(typeof(TankLinks.Supplies)).Patch();
            TankHandbrake.Register(harmony);
            TankVehicle.Register(harmony);
            TankExchange.Register(harmony);
            BodyLengthLoad.Register(harmony);
            BodyLengthNativePlacement.Register(harmony);
            BodyLengthCab.Register(harmony);
            TenderPaint.Register(harmony);
            harmony.CreateClassProcessor(typeof(TrainCarStarted)).Patch();
            harmony.CreateClassProcessor(typeof(NewLogicCar)).Patch();
            harmony.CreateClassProcessor(typeof(ReturningToPool)).Patch();
            harmony.CreateClassProcessor(typeof(SavingCarState)).Patch();
            harmony.CreateClassProcessor(typeof(LoadingCarState)).Patch();
        }

        private static bool IsS282(TrainCar candidate) => S282Target.IsCanonical(candidate) && candidate.logicCar != null;

        private static ConventionalSpawn For(TrainCar candidate)
        {
            if (!IsS282(candidate)) return null;
            var owner = candidate.GetComponent<ConventionalSpawn>() ?? candidate.gameObject.AddComponent<ConventionalSpawn>();
            owner.car = candidate;
            if (owner.state.BeginIdentity(candidate.CarGUID)) owner.waitingReported = false;
            return owner;
        }

        private static void Schedule(TrainCar candidate)
        {
            if (MultiplayerSync.DeferAutomatic(candidate)) return;
            var owner = For(candidate);
            if (owner == null) return;
            owner.state.SelectInitial(Main.settings, Random, S282Target.IsNormal(candidate));
            owner.StartPending();
        }

        internal static void RecordApplied(TrainCar candidate, int id)
        {
            var owner = For(candidate);
            if (owner == null || !WheelArrangement.IsSupportedId(id)) return;
            owner.state.RecordApplied(id,candidate.GetComponent<WheelRearranger>()?.LocomotiveTrailingTruckRemoved==true);
            owner.CancelPending();
        }
        internal static int SelectedId(TrainCar candidate)
        {
            var body=candidate.GetComponent<BodyLengthRestoration>();if(body?.Committed==true)return body.Arrangement;
            var state=candidate.GetComponent<ConventionalSpawn>()?.state;
            return state?.PendingId??(int)(candidate.GetComponent<WheelRearranger>()?.currentWA??WheelArrangementType.s282);
        }

        internal static void SelectNative(TrainCar candidate)
        {
            if (MultiplayerSync.DeferAutomatic(candidate)) return;
            var owner = For(candidate);
            if (owner == null) return;
            owner.CancelPending();
            TankHandbrake.Set(candidate, false);
            owner.state.SelectNativeReset();
            owner.StartPending();
        }

        private void StartPending()
        {
            if (MultiplayerSync.DeferAutomatic(car)) { CancelPending(); return; }
            if (!IsS282(car)) return;
            // Newly instantiated/native-pooled stock needs no geometry or sim
            // edit, even if loaded with its regulator open or while derailed.
            if (state.PendingId == (int)WheelArrangementType.s282 && !state.NativeReset && !state.ManagedStockOverride && !WantsSpawnTender((int)WheelArrangementType.s282) &&
                !(Main.settings?.PoweredTenderEnabled((int)WheelArrangementType.s282) ?? false) && car != null &&
                car.GetComponent<BodyLengthRestoration>()?.Committed!=true &&
                (car.GetComponent<WheelRearranger>() == null || car.GetComponent<WheelRearranger>().currentWA == WheelArrangementType.s282))
            {
                state.RecordApplied((int)WheelArrangementType.s282);
                return;
            }
            if (pending == null && state.PendingId.HasValue && isActiveAndEnabled)
                pending = StartCoroutine(ApplyWhenReady());
        }

        private void CancelPending()
        {
            if (pending != null) StopCoroutine(pending);
            pending = null;
        }

        private void OnEnable() { StartPending(); }
        private void OnDisable() { CancelPending(); }

        // Every fresh spawn, not only randomized ones: a stock 2-8-2 spawned with random
        // arrangements off still takes the tender chosen for the 2-8-2.
        private bool WantsSpawnTender(int id) =>
            state.Fresh && !MultiplayerSync.InSession &&
            Main.settings?.TenderFor(id) is Settings.TenderChoice.Short or Settings.TenderChoice.Venti;

        private IEnumerator ApplyWhenReady()
        {
            // Native restore and Mesh Splitter's Start both complete before the
            // first attempt, including loading cars whose logic already exists.
            yield return null;
            float bodyWaitStarted = float.NaN; bool bodyWaitReported = false;
            while (IsS282(car) &&
                string.Equals(state.Guid, car.CarGUID, StringComparison.Ordinal) && state.PendingId.HasValue)
            {
                if (MultiplayerSync.DeferAutomatic(car)) break;
                if (
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
                    !Stage2RuntimeChecks.Running &&
#endif
                    ReadyToSwitch())
                {
                    int id = state.PendingId.Value;
                    var rearranger = car.GetComponent<WheelRearranger>() ?? car.gameObject.AddComponent<WheelRearranger>();
                    if (state.NativeReset)
                    {
                        // Already a native 2-8-2; only a Short or Venti tender is left to exchange.
                        string tender = car.rearCoupler?.coupledTo?.train?.carLivery?.id;
                        if (tender is BodyLengthTender.ShortLivery or BodyLengthTender.LongLivery)
                        {
                            string notReady = MultiplayerSync.InSession ? "swapping the tender vehicle requires single player" : BodyLengthTender.SpawnReadiness(car);
                            if (float.IsNaN(bodyWaitStarted)) bodyWaitStarted = Time.realtimeSinceStartup;
                            if (notReady != null && !MultiplayerSync.InSession && Time.realtimeSinceStartup - bodyWaitStarted < BodyWaitSeconds)
                            {
                                yield return new WaitForSecondsRealtime(.5f);
                                continue;
                            }
                            if (notReady == null && rearranger.TrySwitchNativeTender())
                                Main.Logger.Log($"{car.ID}: the native tender was fitted after its reset to the native 2-8-2.");
                            else
                                Main.Logger.Warning($"{car.ID}: reset to the native 2-8-2 but its {(tender == BodyLengthTender.ShortLivery ? "Short" : "Venti")} tender was kept ({notReady ?? rearranger.LastConventionalError}). Select 2-8-2 with the radio to fit the native tender.");
                        }
                        state.RecordApplied(id);
                        break;
                    }
                    // The native save restores its own tender. Only newly randomized
                    // locomotives apply the current setting to a different tender vehicle.
                    var body = car.GetComponent<BodyLengthRestoration>();
                    bool wantsBody = BodyPhysicsProfile.NeedsBody(id) && !(body?.Committed == true && body.Arrangement == id);
                    bool wantsTender = WantsSpawnTender(id);
                    string bodyReason = wantsBody || wantsTender ? BodyLengthTender.SpawnReadiness(car) : null;
                    string conversion = wantsTender ? (wantsBody ? "body and tender change" : "tender change") : "body change";
                    if (bodyReason != null && float.IsNaN(bodyWaitStarted)) bodyWaitStarted = Time.realtimeSinceStartup;
                    if (bodyReason != null && Time.realtimeSinceStartup - bodyWaitStarted < BodyWaitSeconds)
                    {
                        if (!bodyWaitReported)
                        {
                            Main.Logger.Log($"Arrangement for {car.ID} ({WheelArrangement.WheelArrangementNames[id]}) waits for its tender before the {conversion}: {bodyReason}.");
                            bodyWaitReported = true;
                        }
                        yield return new WaitForSecondsRealtime(.5f);
                        continue;
                    }
                    bool applied = false;
                    if ((wantsBody || wantsTender) && bodyReason == null)
                    {
                        applied = rearranger.TrySwitchBodyLength(id, wantsTender);
                        if (!applied)
                        {
                            Main.Logger.Warning($"{car.ID}: {conversion} for {WheelArrangement.WheelArrangementNames[id]} refused ({rearranger.LastConventionalError}). Reapply with the radio to retry.");
                            if (wantsTender && wantsBody && !rearranger.ConventionalSetupBlocked)
                                applied = rearranger.TrySwitchBodyLength(id);
                        }
                    }
                    else if (bodyReason != null)
                        Main.Logger.Warning($"{car.ID}: skipping the {conversion} because {bodyReason} after {BodyWaitSeconds:0} s. Reapply with the radio to retry.");
                    if (applied || !rearranger.ConventionalSetupBlocked && rearranger.TrySwitchStage2(id))
                    {
                        BodyLengthRestoration.CompletePresentation(car,id);
                        state.RecordApplied(id,rearranger.LocomotiveTrailingTruckRemoved);
                        Main.Logger.Log($"Restored/assigned {car.ID}: {WheelArrangement.WheelArrangementNames[id]}.");
                    }
                    else
                    {
                        // Conversion failures are not initialization waits. Keep
                        // the saved intent but never repeat a failed geometry edit.
                        Main.Logger.Warning($"Automatic arrangement for {car.ID} was refused; keeping the saved choice for reload. Use the radio to select stock or retry.");
                    }
                    break;
                }
                if (!waitingReported && car.entity != null && car.entity.IsConverted)
                {
                    Main.Logger.Log($"Arrangement for {car.ID} is pending: waiting for initialized, stationary running gear and a closed regulator.");
                    waitingReported = true;
                }
                yield return new WaitForSecondsRealtime(.5f);
            }
            pending = null;
        }

        private bool ReadyToSwitch()
        {
            var sim = car.SimController;
            int id = state.PendingId.Value;
            return S282Target.CanModify(car) && !car.derailed && !car.isExploded && car.entity != null && car.entity.IsConverted &&
                car.AreBogiesFullyInitialized() && Mathf.Abs(car.GetForwardSpeed()) <= .01f &&
                sim?.simFlow != null && sim.simFlow.TryGetPort("throttle.EXT_IN", out var throttle) && throttle.Value <= .001f &&
                sim.drivingForce != null && Mathf.Abs(sim.drivingForce.generatedForce) <= 500f &&
                sim.wheelslipController != null && !sim.wheelslipController.IsWheelslipping &&
                car.adhesionController != null && !car.adhesionController.IsWheelSliding &&
                (id == (int)WheelArrangementType.s282 || (car.GetComponent<S282AMeshLoader>() != null &&
                    car.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)") != null));
        }

        [HarmonyPatch(typeof(TrainCar), "Start")]
        private static class TrainCarStarted
        {
            [HarmonyAfter("LocoMeshSplitter", "Gauge")]
            private static void Postfix(TrainCar __instance) { TankExchange.Started(__instance); Schedule(__instance); }
        }

        [HarmonyPatch(typeof(TrainCar), nameof(TrainCar.InitializeNewLogicCar))]
        private static class NewLogicCar
        {
            private static void Postfix(TrainCar __instance) { Schedule(__instance); }
        }

        [HarmonyPatch(typeof(TrainCar), nameof(TrainCar.ReturnCarToPool))]
        private static class ReturningToPool
        {
            private static bool Prefix(TrainCar __instance)
            {
                if (__instance == null) return true;
                if (!S282Target.IsCanonical(__instance) && __instance.GetComponent<ConventionalSpawn>() == null &&
                    __instance.GetComponent<WheelRearranger>() == null && __instance.GetComponent<BodyLengthRestoration>() == null) return true;
                MultiplayerSync.Forget(__instance);
                __instance.GetComponent<TankSupplies>()?.ResetCar();
                TankHandbrake.Set(__instance, false);
                var owner = __instance.GetComponent<ConventionalSpawn>();
                if (owner != null)
                {
                    owner.CancelPending();
                    owner.state.Reset();
                    owner.waitingReported = false;
                }
                var rearranger = __instance.GetComponent<WheelRearranger>();
                if (!PowerBoost.ResetForPool(__instance) || !BoilerWaterUse.ResetForPool(__instance) || !BodyMassPhysics.ResetForPool(__instance) || !BodyBoilerPhysics.ResetForPool(__instance) || !BodyLengthRestoration.ResetForPool(__instance) || rearranger != null && !rearranger.ResetConventionalForPool())
                {
                    // CarSpawner has already removed this car from AllCars and
                    // called InteriorOnDestroy. Follow its unpooled teardown
                    // instead of either reusing faulty gear or orphaning a car.
                    Main.Logger.Error("S282 stock restoration failed; destroying this deleted car instead of returning faulty running gear to the pool.");
                    try
                    {
                        if (__instance.interior != null) UnityEngine.Object.Destroy(__instance.interior.gameObject);
                        __instance.PrepareForDestroy();
                    }
                    catch (Exception ex)
                    {
                        Main.Logger.LogException("Native cleanup failed for the S282 being removed from the pool", ex);
                    }
                    finally { UnityEngine.Object.Destroy(__instance.gameObject); }
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(SimCarStateSave), nameof(SimCarStateSave.GetStateSaveData))]
        private static class SavingCarState
        {
            private static void Postfix(SimCarStateSave __instance, JObject __result)
            {
                if (__result == null) return;
                var candidate = __instance.GetComponent<TrainCar>();
                TankFees.SaveTender(candidate, __result);
                var owner = candidate?.GetComponent<ConventionalSpawn>();
                if (owner == null || !string.Equals(owner.state.Guid, candidate.CarGUID, StringComparison.Ordinal))
                    owner = For(candidate);
                if (owner == null) return;
                JToken saved;
                try { saved = BodyMassPhysics.Save(candidate,BodyBoilerPhysics.Save(candidate,BodyLengthRestoration.SaveApplied(candidate,owner.state.SavePayload()))); }
                catch (Exception ex)
                {
                    // One car's physical identity check must not abort the whole world save.
                    // Still never write a payload for the wrong car: keep the arrangement and
                    // drop all three physical members together, because a boiler or mass
                    // profile without its body recipe makes the load refuse the world.
                    saved = owner.state.SavePayload();
                    if (saved is JObject data)
                    { data.Remove(BodyLengthRecipe.SaveMember); data.Remove(BodyBoilerPhysics.SaveMember); data.Remove(BodyMassPhysics.SaveMember); }
                    Main.Logger.LogException("Saving " + candidate.ID + " without its physical body, boiler and mass profile; it reloads at the legacy body length", ex);
                }
                if(saved is JObject payload) candidate.GetComponent<TankSupplies>()?.Save(payload);
                __result[ConventionalArrangementState.SaveKey] = saved;
            }
        }

        [HarmonyPatch(typeof(CarsSaveManager), nameof(CarsSaveManager.RestoreCarState))]
        private static class LoadingCarState
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(TrainCar spawnedCar,JObject simCarState)
            {
                BodyLengthLoad.RestoreProfiles(spawnedCar,simCarState?[ConventionalArrangementState.SaveKey] as JObject);
                TankHandbrake.Prepare(spawnedCar,simCarState?[ConventionalArrangementState.SaveKey] as JObject);
            }
            private static void Postfix(TrainCar spawnedCar, JObject simCarState)
            {
                TankFees.LoadTender(spawnedCar, simCarState);
                // Synchronous physical stage: no coroutine, sim, bogie or LMS
                // readiness dependency. In a world load a failure resets this car only.
                if(!BodyLengthLoad.RestoreEarly(spawnedCar,simCarState?[ConventionalArrangementState.SaveKey] as JObject))return;
                var saved = simCarState?[ConventionalArrangementState.SaveKey] as JObject;
                if (S282Target.IsCanonical(spawnedCar) && !TankVehicle.Is(spawnedCar) &&
                    saved?["arrangement"]?.Type == JTokenType.Integer && (long)saved["arrangement"] == (int)WheelArrangementType.s264T)
                {
                    if (saved[TankSupplies.Key] is JObject reserves) TankSupplies.For(spawnedCar).Load(reserves);
                    SelectNative(spawnedCar);
                    return;
                }
                if (BodyLengthLoad.IsNative(spawnedCar)) { SelectNative(spawnedCar); return; }
                if (MultiplayerSync.DeferAutomatic(spawnedCar)) return;
                var owner = For(spawnedCar);
                if (owner == null) return;
                owner.CancelPending();
                var stores=simCarState?[ConventionalArrangementState.SaveKey]?[TankSupplies.Key] as JObject;
                if(stores!=null)TankSupplies.For(spawnedCar).Load(stores);
                if (!owner.state.LoadPayload(simCarState?[ConventionalArrangementState.SaveKey]))
                    Main.Logger.Warning($"{owner.car.ID}: unsupported arrangement save data retained; stock running gear will be used until a radio selection replaces it.");
                owner.state.SelectInitial(Main.settings, Random, false);
                owner.StartPending();
            }
        }
    }
}
#endif
