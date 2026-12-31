#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using DV.ThingTypes;
using DV.Logic.Job;
using DV.Utils;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // The native single-car path consumes its cache before RestoreCarState.
    // Retain the original record until the synchronous restoration has committed.
    internal static class UniqueCarRecall
    {
        private sealed class Recall
        {
            internal Dictionary<TrainCarLivery,JObject> Cache;
            internal TrainCarLivery Livery;
            internal JObject Record;
            internal string Id,Guid;
            internal TrainCar Partial;
            internal BodyLengthLoad.SingleRestore Restore;
            internal Recall Previous;
        }
        [ThreadStatic] private static Recall recalling;
        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(Spawning)).Patch();
            harmony.CreateClassProcessor(typeof(Initializing)).Patch();
        }
        [HarmonyPatch(typeof(CarSpawner),"BaseSpawn")]
        private static class Spawning
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(CarSpawner __instance,GameObject carToSpawn,bool uniqueCar,out Recall __state)
            {
                __state=null;
                if(!uniqueCar)return;
                var livery=carToSpawn?.GetComponentInChildren<TrainCar>(true)?.carLivery;
                var cache=AccessTools.Field(typeof(CarSpawner),"deletedUniqueCarLiveryToLastCarState").GetValue(__instance) as Dictionary<TrainCarLivery,JObject>;
                if(livery==null||cache==null||!cache.TryGetValue(livery,out var record))return;
                var data=new CarsSaveManager.UniqueCarDataToLoad(record);
                if(string.IsNullOrEmpty(data.id)||string.IsNullOrEmpty(data.carGuid))
                    throw new InvalidOperationException("Stored locomotive has no complete reserved identity; keeping its stored record.");
                var state=new Recall {Cache=cache,Livery=livery,Record=record,Id=data.id,Guid=data.carGuid,Previous=recalling};
                // Preflight precedes native consumption/Instantiate, including
                // unknown recipe versions. No partial car exists on refusal.
                // Early 3.3.4 test builds could save a garage engine as the 2-6-4T, which it cannot be: it returns native.
                var arrangement=record["simCarState"]?[ConventionalArrangementState.SaveKey]?["arrangement"];
                bool tank=arrangement?.Type==JTokenType.Integer&&WheelArrangement.IsTank((int)(long)arrangement);
                state.Restore=new BodyLengthLoad.SingleRestore(record,tank?"a garage locomotive cannot be a tank engine":null);
                __state=state;recalling=state;
            }
            private static Exception Finalizer(CarSpawner __instance,TrainCar __result,Exception __exception,Recall __state)
            {
                if(__state==null)return __exception;
                try
                {
                    if(__exception==null)
                    {
                        try
                        {
                            if(__result==null||__result.carLivery!=__state.Livery||__result.CarGUID!=__state.Guid||__result.ID!=__state.Id)
                                throw new InvalidOperationException("Native recall returned a different locomotive identity.");
                            __state.Restore.Verify();
                        }
                        catch(Exception failure){__exception=failure;}
                    }
                    if(__exception!=null)
                    {
                        try
                        {
                            if(__state.Partial!=null)
                            {
                                // Do not let native deletion replace the original
                                // cached JSON with a half-restored locomotive.
                                __state.Partial.uniqueCar=false;
                                if(__state.Partial.logicCar!=null)__instance.DeleteCar(__state.Partial);
                                else
                                {
                                    if(__state.Partial.interior!=null)UnityEngine.Object.Destroy(__state.Partial.interior.gameObject);
                                    UnityEngine.Object.Destroy(__state.Partial.gameObject);
                                }
                            }
                        }
                        catch(Exception cleanup){__exception=new AggregateException("Stored locomotive recall and native partial-car cleanup failed.",__exception,cleanup);}
                        finally
                        {
                            __state.Cache[__state.Livery]=__state.Record;
                            IdGenerator.Instance.ReserveCarId(__state.Id);
                        }
                    }
                    return __exception;
                }
                finally{__state.Restore.Dispose();recalling=__state.Previous;}
            }
        }
        [HarmonyPatch(typeof(TrainCar),nameof(TrainCar.InitializeExistingLogicCar))]
        private static class Initializing
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(TrainCar __instance,string __0,string __1)
            {
                var state=recalling;if(state==null)return;
                if(__instance.carLivery!=state.Livery||__0!=state.Id||__1!=state.Guid)
                    return; // An unrelated reentrant initialization owns itself.
                if(state.Partial!=null&&state.Partial!=__instance)
                    throw new InvalidOperationException("Stored locomotive identity was initialized twice.");
                state.Partial=__instance;
            }
        }
    }
}
#endif
