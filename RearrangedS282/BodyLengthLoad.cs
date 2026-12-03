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
            harmony.CreateClassProcessor(typeof(SpawningSavedCar)).Patch();
            harmony.CreateClassProcessor(typeof(ConnectingSavedCars)).Patch();
        }
        // After a refused or aborted load DV carries on with the saved cars missing
        // ("trains were reset"), and its next saves are written from that world. In
        // single-save mode the second one also replaces previous_N.bak. Keep a dated
        // copy with DV's own backup, as SaveGameManager does before a zero-money save.
        private static void BackUpLatestSave()
        {
            try
            {
                var latest=DV.Utils.SingletonBehaviour<DV.UserManagement.UserManager>.Instance?.CurrentUser?.CurrentSession?.LatestSave;
                if(latest==null){Main.Logger.Warning("No current save to back up after the failed physical-body load.");return;}
                string prefix="rearranged_failed_load_"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"_";
                if(SaveGameManager.MakeSaveBackup(latest,prefix))
                    Main.Logger.Warning("The latest save was copied beside itself as "+prefix+"N.bak before the game can save over the reset world.");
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
            var batch=new Batch();var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach(var token in cars)
            {
                var data=token as JObject;
                string guid=data?["carGuid"]?.Type==JTokenType.String?(string)data["carGuid"]:null;
                if(data==null||string.IsNullOrEmpty(guid)||!seen.Add(guid))throw new Aborted("Physical-body save has missing or duplicate car identities.");
                batch.CouplerStates[guid]=(data["couplerStateF"]?.Type==JTokenType.Integer?(int?)(int)data["couplerStateF"]:null,
                    data["couplerStateR"]?.Type==JTokenType.Integer?(int?)(int)data["couplerStateR"]:null);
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
            return batch;
        }
        internal sealed class SingleRestore : IDisposable
        {
            private readonly Batch batch,previous;
            internal SingleRestore(JObject data)
            {
                if(current!=null)throw new Aborted("Nested saved-car restoration is not supported.");
                previous=current;batch=Preflight(new JObject { ["carsData"]=new JArray(data.DeepClone()) },false)??new Batch();current=batch;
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
        internal static bool RestoreEarly(TrainCar car,JObject arrangement)
        {
            if(!BodyLengthRecipe.HasPayload(BodyLengthRecipe.Payload(arrangement)))
            {
                if(current!=null&&car!=null&&current.Expected.ContainsKey(car.CarGUID))
                {current.Failure="A required physical-body payload was not restored.";return false;}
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
            catch(Exception ex)
            {
                current.Failure="Early physical-body restoration failed: "+ex.Message;
                LastError=current.Failure;
                Main.Logger.LogException(current.Failure,ex);
                return false;
            }
        }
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
                    {VerifyAll(__state);if(!__state.ConnectionsStarted)throw new Aborted("Native saved connections did not reach the readiness barrier.");}
                }
                catch(Exception ex){__exception=ex;}
                try
                {
                    if(__exception!=null||__state.Failure!=null||!__result)
                    {
                        __result=false;LastError=__state.Failure??__exception?.Message??"Native save loading failed.";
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
        [HarmonyPatch(typeof(CarsSaveManager),"InstantiateCarFromSavegame")]
        private static class SpawningSavedCar
        {[HarmonyPriority(Priority.First)] private static void Prefix(){if(current?.Failure!=null)throw new Aborted(current.Failure);}}
        [HarmonyPatch(typeof(CarsSaveManager),"RestoreCarConnections")]
        private static class ConnectingSavedCars
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix()
            {
                if(current==null)return;
                bool first=!current.ConnectionsStarted;
                VerifyAll(current);
                // Once, while every car is still detached: seat each restored
                // body's saved rear partner at the native coupled distance.
                if(first)
                {
                    var batch=current;
                    BodyLengthLoadSeating.SeatAll(batch.Ready.Values.Select(r=>r!=null?r.GetComponent<TrainCar>():null),
                        (car,front)=>car!=null&&batch.CouplerStates.TryGetValue(car.CarGUID,out var s)?(front?s.F:s.R):null);
                }
                current.ConnectionsStarted=true;
            }
        }
    }
}
#endif
