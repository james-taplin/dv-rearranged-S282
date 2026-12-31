#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.ThingTypes;
using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace RearrangedS282
{
    // Scoped to the native synchronous world-load transaction. Saves without a
    // physical recipe remain on the native legacy-length path.
    // James, 28 Dec 2026: in a world load one locomotive that cannot be restored is reset to the native
    // 2-8-2 (BodyLengthNativeReset) and every other car loads. Only a failure of DV's own load still
    // clears the cars. Single restorations (unique recall, multiplayer replicas) stay strict: they keep
    // their stored record and must match it exactly.
    internal static class BodyLengthLoad
    {
        private sealed class Aborted : Exception { internal Aborted(string message):base(message){} }
        private sealed class Batch
        {
            internal readonly Dictionary<string,BodyLengthRecipe> Expected=new Dictionary<string,BodyLengthRecipe>(StringComparer.Ordinal);
            internal readonly Dictionary<string,BodyLengthRestoration> Ready=new Dictionary<string,BodyLengthRestoration>(StringComparer.Ordinal);
            internal readonly Dictionary<string,JObject> MassExpected=new Dictionary<string,JObject>(StringComparer.Ordinal);
            // Saved couplerStateF/R of every car, for load-time coupling seating.
            internal readonly Dictionary<string,(int? F,int? R)> CouplerStates=new Dictionary<string,(int? F,int? R)>(StringComparer.Ordinal);
            // World loads only: cars reset to the native 2-8-2, with the reason, and the coupling gap their
            // saved rear partner is left at (+ after a lengthened body, - after a shortened one).
            internal readonly Dictionary<string,string> Native=new Dictionary<string,string>(StringComparer.Ordinal);
            internal readonly Dictionary<string,float> NativeGaps=new Dictionary<string,float>(StringComparer.Ordinal);
            internal readonly Dictionary<string,JObject> SimStates=new Dictionary<string,JObject>(StringComparer.Ordinal);
            internal bool Strict;
            internal string Failure;
            internal bool WorldDeleted, ConnectionsStarted, Cleaning;
        }
        private static Batch current;
        internal static bool Restoring => current!=null;
        internal static string LastError {get;private set;}
        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(LoadingAll)).Patch();
            harmony.CreateClassProcessor(typeof(DeletedWorld)).Patch();
            harmony.CreateClassProcessor(typeof(ConnectingSavedCars)).Patch();
        }
        // After a refused or aborted load DV carries on with the saved cars missing
        // ("trains were reset"), and its next saves are written from that world. In
        // single-save mode the second one also replaces previous_N.bak. Keep a dated
        // copy with DV's own backup, as SaveGameManager does before a zero-money save.
        // Also after a load that reset a locomotive: the next save records it as a 2-8-2.
        private static void BackUpLatestSave()
        {
            try
            {
                var latest=DV.Utils.SingletonBehaviour<DV.UserManagement.UserManager>.Instance?.CurrentUser?.CurrentSession?.LatestSave;
                if(latest==null){Main.Logger.Warning("No current save to back up after the failed physical-body load.");return;}
                string prefix="rearranged_failed_load_"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"_";
                if(SaveGameManager.MakeSaveBackup(latest,prefix))
                    Main.Logger.Warning("The latest save was copied beside itself as "+prefix+"N.bak before the game can save over it.");
            }
            catch(Exception ex){Main.Logger.Warning("Could not back up the latest save after the failed physical-body load: "+ex.Message);}
        }
        private static JObject Arrangement(JObject carData) => carData?["simCarState"]?[ConventionalArrangementState.SaveKey] as JObject;
        private static Batch Preflight(JObject saved,bool nativeWorld=true)
        {
            var cars=saved?["carsData"] as JArray;
            if(cars==null)return null; // Retain native handling of malformed legacy data.
            if(!cars.OfType<JObject>().Any(c=>BodyLengthRecipe.HasPayload(BodyLengthRecipe.Payload(Arrangement(c)))||Arrangement(c)?[BodyBoilerPhysics.SaveMember]!=null||Arrangement(c)?[BodyMassPhysics.SaveMember]!=null))return null;
            // A client with a working bridge never reaches here (NativeClientReplacesSavedWorld), and DV
            // Multiplayer itself skips CarsSaveManager.Load on clients. Only refuse a confirmed client,
            // so a Multiplayer install whose bridge failed does not lock single-player saves.
            if(nativeWorld&&MultiplayerSync.IsConfirmedClient)throw new Aborted("Only the host can load a saved world.");
            var batch=new Batch{Strict=!nativeWorld};var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var token in cars)
            {
                var data=token as JObject;
                string guid=data?["carGuid"]?.Type==JTokenType.String?(string)data["carGuid"]:null;
                if(data==null||string.IsNullOrEmpty(guid)||!seen.Add(guid))
                {
                    if(batch.Strict)throw new Aborted("Physical-body save has missing or duplicate car identities.");
                    continue; // Native handles the entry; an S282 body on it is reset when it is restored.
                }
                batch.CouplerStates[guid]=(data["couplerStateF"]?.Type==JTokenType.Integer?(int?)(int)data["couplerStateF"]:null,
                    data["couplerStateR"]?.Type==JTokenType.Integer?(int?)(int)data["couplerStateR"]:null);
                if(data["simCarState"] is JObject sim)batch.SimStates[guid]=sim;
                try
                {
                    BodyBoilerPhysics.ValidatePayload(Arrangement(data));
                    BodyMassPhysics.ValidatePayload(Arrangement(data));
                    var recipe=BodyLengthRecipe.Read(Arrangement(data));
                    bool hasMass=Arrangement(data)?[BodyMassPhysics.SaveMember]!=null;
                    if(recipe==null&&!hasMass)continue;
                    if(data["type"]?.Type!=JTokenType.Integer||(TrainCarType)(int)data["type"]!=TrainCarType.LocoSteamHeavy)
                        throw new Aborted("A physical S282 body recipe belongs to another native vehicle type.");
                    if(recipe!=null)batch.Expected.Add(guid,recipe);
                    if(hasMass)batch.MassExpected.Add(guid,(JObject)Arrangement(data).DeepClone());
                }
                catch(Exception ex) when(!batch.Strict)
                {batch.Native[guid]="its saved body data cannot be used: "+ex.Message;}
            }
            return batch;
        }
        internal sealed class SingleRestore : IDisposable
        {
            private readonly Batch batch,previous;
            internal SingleRestore(JObject data):this(data,null){}
            // native: why this locomotive returns as a native 2-8-2 with its other saved state, or null.
            internal SingleRestore(JObject data,string native)
            {
                if(current!=null)throw new Aborted("Nested saved-car restoration is not supported.");
                previous=current;
                if(native==null)batch=Preflight(new JObject { ["carsData"]=new JArray(data.DeepClone()) },false)??new Batch{Strict=true};
                else
                {
                    batch=new Batch{Strict=true};string guid=(string)data["carGuid"];
                    batch.Native[guid]=native;
                    if(data["simCarState"] is JObject sim)batch.SimStates[guid]=(JObject)sim.DeepClone();
                }
                current=batch;
            }
            internal void Verify(){VerifyAll(batch);}
            public void Dispose(){current=previous;}
        }
        internal static void RequirePhysicsBatch(TrainCar car,JObject arrangement)
        {
            if(current==null||car==null||!current.Expected.TryGetValue(car.CarGUID,out var recipe)||
                !ReferenceEquals(recipe,BodyLengthRecipe.Read(arrangement)))
                throw new Aborted("Boiler profile restoration requires the preflighted native world-load batch.");
        }
        internal static void RequireProfileBatch(TrainCar car,JObject arrangement)
        {
            if(current==null||car==null||!S282Target.IsCanonical(car)||!current.MassExpected.TryGetValue(car.CarGUID,out var expected)||
                !JToken.DeepEquals(expected,arrangement))throw new Aborted("Mass profile restoration requires its preflighted S282 identity and payload.");
        }
        // In a world load, or one restoration that was asked to return the native 2-8-2.
        private static bool MayReset(TrainCar car) => current!=null&&car!=null&&!string.IsNullOrEmpty(car.CarGUID)&&
            (!current.Strict||current.Native.ContainsKey(car.CarGUID));
        internal static bool IsNative(TrainCar car) => MayReset(car)&&current.Native.ContainsKey(car.CarGUID);
        // Boiler and mass selection, before native state is read into them.
        internal static void RestoreProfiles(TrainCar car,JObject arrangement)
        {
            // A saved tank without its registered CCL prefab was instantiated as a stock S282.
            // Use the world-load reset so coupling gaps and moved pivots are restored as well.
            if(MayReset(car) && S282Target.IsCanonical(car) && !TankVehicle.Is(car) &&
                arrangement?["arrangement"]?.Type==JTokenType.Integer && WheelArrangement.IsTank((int)(long)arrangement["arrangement"]))
                current.Native[car.CarGUID]="the tank engine vehicle is unavailable";
            if(IsNative(car))return;
            try{BodyBoilerPhysics.RestoreBeforeNative(car,arrangement);BodyMassPhysics.RestoreSelection(car,arrangement);}
            catch(Exception ex) when(MayReset(car))
            {current.Native[car.CarGUID]="its boiler or mass profile could not be restored: "+ex.Message;}
        }
        // Reset one saved locomotive to the native 2-8-2. False only if its fitted body could not be
        // taken off: it then keeps that body, and is still never deleted.
        private static bool ResetToNative(TrainCar car,string reason)
        {
            string guid=car.CarGUID;
            current.SimStates.TryGetValue(guid,out var sim);
            string was=BodyLengthNativeReset.Apply(car,Arrangement(new JObject{["simCarState"]=sim?.DeepClone()}),sim,out float gap,out bool done);
            LastError=car.ID+": "+reason;
            if(!done)
            {
                current.Native.Remove(guid);
                Main.Logger.Error($"{car.ID} ({was}) could not be reset to the native 2-8-2 ({reason}). It was kept as it stands; use the radio to select an arrangement again.");
                return false;
            }
            current.Native[guid]=reason;current.NativeGaps[guid]=gap;current.Ready.Remove(guid);
            Main.Logger.Warning($"{car.ID} ({was}) was reset to the native 2-8-2 because {reason.TrimEnd('.')}. The rest of the save is unaffected. Use the radio to select the arrangement again.");
            return true;
        }
        internal static bool RestoreEarly(TrainCar car,JObject arrangement)
        {
            if(!MayReset(car))return RestoreStrict(car,arrangement);
            if(!current.Native.TryGetValue(car.CarGUID,out string reason))
            {
                try{if(RestoreStrict(car,arrangement))return true;reason="its body could not be restored.";}
                catch(Exception ex){Main.Logger.LogException("Physical body restoration failed for "+car.ID,ex);reason="its body could not be restored: "+ex.Message;}
            }
            if(S282Target.IsCanonical(car))ResetToNative(car,reason);
            else
            {
                current.Native[car.CarGUID]=reason; // Another vehicle carrying our data: already native.
                Main.Logger.Warning($"{car.ID}: S282 body data on another vehicle was ignored because {reason}");
            }
            return true;
        }
        private static bool RestoreStrict(TrainCar car,JObject arrangement)
        {
            if(!BodyLengthRecipe.HasPayload(BodyLengthRecipe.Payload(arrangement)))
            {
                if(current!=null&&car!=null&&current.Expected.ContainsKey(car.CarGUID))
                {if(current.Strict)current.Failure="A required physical-body payload was not restored.";return false;}
                return current?.Failure==null;
            }
            if(current==null)
                throw new Aborted("Physical body payload requires a validated native world-load batch; standalone/unique/network restoration is not enabled.");
            if(current.Failure!=null)return false;
            try
            {
                if(car==null||!current.Expected.TryGetValue(car.CarGUID,out var recipe)||
                    !ReferenceEquals(recipe,BodyLengthRecipe.Read(arrangement)))
                    throw new Aborted("Physical-body restoration does not match the preflighted identity/recipe.");
                var owner=BodyLengthRestoration.RestoreEarly(car,recipe);
                if (EasyRiderBogiePlacement.UsesMovedPivots(recipe.Arrangement))
                    EasyRiderBogiePlacement.PrepareForArrangement(car, recipe.Arrangement, useSavedSpans: true)?.Invoke();
                current.Ready[car.CarGUID]=owner;
                return true;
            }
            catch(Exception ex) when(current.Strict)
            {
                current.Failure="Early physical-body restoration failed: "+ex.Message;
                LastError=current.Failure;
                Main.Logger.LogException(current.Failure,ex);
                return false;
            }
        }
        // World load, before the first saved connection: reset each body that is not ready. Afterwards the
        // cars are coupled, so a late difference is only reported.
        private static void VerifyWorld(Batch batch)
        {
            foreach(string guid in batch.Expected.Keys.ToArray())
            {
                if(batch.Native.ContainsKey(guid))continue;
                batch.Ready.TryGetValue(guid,out var owner);
                var car=owner!=null?owner.GetComponent<TrainCar>():SavedCar(guid);
                if(car==null)continue; // Native itself skipped this entry.
                try
                {
                    if(owner==null)throw new Aborted("its body was not restored with its saved state.");
                    owner.AssertCommitted();
                    if(!batch.ConnectionsStarted&&!BodyLengthDimensions.IsUncoupled(car))
                        throw new Aborted("saved couplings appeared before its body was ready.");
                }
                catch(Exception ex)
                {
                    if(batch.ConnectionsStarted)Main.Logger.Warning($"{car.ID}: body check after loading reported: {ex.Message} The locomotive was kept.");
                    else if(ResetToNative(car,ex.Message))
                    {
                        try{ConventionalSpawn.SelectNative(car);}
                        catch(Exception select){Main.Logger.LogException("Selecting the native 2-8-2 for "+car.ID+" failed",select);}
                    }
                }
            }
        }
        private static TrainCar SavedCar(string guid) => DV.Utils.SingletonBehaviour<TrainCarRegistry>.Instance?.GetTrainCarByCarGuid(guid);
        private static void VerifyAll(Batch batch)
        {
            if(batch.Failure!=null)throw new Aborted(batch.Failure);
            if(batch.Ready.Count!=batch.Expected.Count)throw new Aborted("Not every required physical body committed before saved connections.");
            foreach(var ready in batch.Ready.Values)ready.AssertCommitted();
            // At the first connection, every required endpoint must still be
            // detached. Subsequent native calls legitimately see connected cars.
            if(!batch.ConnectionsStarted)
                foreach(var guid in batch.Expected.Keys)
                {
                    var owner=batch.Ready[guid];
                    if(!BodyLengthDimensions.IsUncoupled(owner.GetComponent<TrainCar>()))
                        throw new Aborted("Saved couplings appeared before the physical-body readiness barrier.");
                }
        }

        [HarmonyPatch(typeof(CarsSaveManager),nameof(CarsSaveManager.Load))]
        private static class LoadingAll
        {
            private static bool Prefix(JObject savedData,ref bool __result,out Batch __state)
            {
                __state=null;LastError=null;
                try
                {
                    if(current!=null)throw new Aborted("Nested physical-body save loads are not supported.");
                    if(MultiplayerSync.NativeClientReplacesSavedWorld?.Invoke()==true)return true;
                    __state=Preflight(savedData);current=__state;return true;
                }
                catch(Exception ex)
                {LastError=ex.Message;Main.Logger.Error("Save loading refused before deleting existing cars: "+LastError);__result=false;BackUpLatestSave();return false;}
            }
            private static Exception Finalizer(Exception __exception,ref bool __result,Batch __state)
            {
                if(__state==null)return __exception;
                try
                {
                    if(__exception==null&&__result)
                    {
                        VerifyWorld(__state);
                        if(__state.Native.Count>0)
                        {
                            Main.Logger.Warning(__state.Native.Count+" saved S282(s) were reset to the native 2-8-2; every other car was loaded as saved.");
                            BackUpLatestSave();
                        }
                    }
                }
                catch(Exception ex){__exception=ex;}
                try
                {
                    if(__exception!=null||!__result)
                    {
                        __result=false;LastError=__exception?.Message??"Native save loading failed.";
                        if(__state.WorldDeleted)
                        {
                            // The old world has already been deleted by native
                            // Load. Delete the failed new world too, return false,
                            // and leave the save file untouched. Never continue a
                            // partially restored consist or reconstruct its joints.
                            __state.Cleaning=true;CarsSaveManager.DeleteAllExistingCars();
                        }
                        Main.Logger.Error("Physical-body save load aborted: "+LastError);
                        BackUpLatestSave();
                    }
                    return __exception is Aborted?null:__exception;
                }
                catch(Exception cleanup)
                {
                    __result=false;
                    return new AggregateException("Physical-body load failed and native cleanup also failed; loading must not continue.",
                        __exception??new Aborted(LastError),cleanup);
                }
                finally{current=null;}
            }
        }
        [HarmonyPatch(typeof(CarsSaveManager),nameof(CarsSaveManager.DeleteAllExistingCars))]
        private static class DeletedWorld
        {private static void Postfix(){if(current!=null&&!current.Cleaning)current.WorldDeleted=true;}}
        [HarmonyPatch(typeof(CarsSaveManager),"RestoreCarConnections")]
        private static class ConnectingSavedCars
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix()
            {
                if(current==null)return;
                bool first=!current.ConnectionsStarted;
                // Once, while every car is still detached: seat each restored
                // body's saved rear partner at the native coupled distance.
                if(current.Strict)VerifyAll(current);
                else if(first)VerifyWorld(current);
                if(first)
                {
                    var batch=current;
                    Func<TrainCar,bool,int?> saved=(car,front)=>car!=null&&batch.CouplerStates.TryGetValue(car.CarGUID,out var s)?(front?s.F:s.R):null;
                    BodyLengthLoadSeating.SeatAll(batch.Ready.Values.Select(r=>r!=null?r.GetComponent<TrainCar>():null),saved);
                    var reset=new Dictionary<TrainCar,float>();
                    foreach(var g in batch.NativeGaps){var car=SavedCar(g.Key);if(car!=null&&g.Value!=0f)reset[car]=g.Value;}
                    BodyLengthLoadSeating.SeatNative(reset,saved);
                }
                current.ConnectionsStarted=true;
            }
        }
    }
}
#endif
