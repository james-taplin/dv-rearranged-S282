using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using DV.Utils;
using DV.Logic.Job;
using DV.ThingTypes;
using DV.Simulation.Cars;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Executes the installed LO/core DLLs in the proven isolated native load rig.
// World spawning/rail placement and economy are explicit fixture boundaries.
public static class LocoOwnershipLifecycleProbe
{
    public static IEnumerator Run(string output)=>BodyRestoreProbe.RunOwnership(output);
}

public static partial class BodyRestoreProbe
{
    static Assembly ownership;
    static Component loManager,gameSave;
    static TrainCarLivery loLivery,tenderLivery;
    static readonly JArray loRows=new JArray(),loFindings=new JArray();
    static readonly List<string> debtTransfers=new List<string>();
    static int ownershipAssignments;
    static float refunded;
    static TrainCar recalledCar;
    static TrainCar unrelatedRecallCar;
    static bool initializeUnrelatedDuringRecall;
    static int unrelatedCleanupCalls;
    static int unreservedIds,reservedIdCalls,partialCleanups;
    static readonly HashSet<string> reservedIdentities=new HashSet<string>();
    static bool failRecallVerification;
    static bool HasRecallRepair=>core.GetType("RearrangedS282.UniqueCarRecall")!=null;
    static bool HasOwnershipRepair=>core.GetType("RearrangedS282.LocoOwnershipCompatibility")!=null;
    static Type LO(string name)=>ownership.GetType("LocoOwnership."+name,true);
    static object LOCall(string type,string method,object instance,params object[] args)=>Invoke(LO(type),method,instance,args);
    static bool LoCanonical(TrainCar car,ref bool __result)
    {__result=car!=null&&ReferenceEquals(car.carLivery,loLivery);return false;}
    static bool NoCCL(TrainCar car,ref List<TrainCar> __result){__result=new List<TrainCar>();return false;}
    static bool Price(TrainCar selectedCar,ref float __result){__result=selectedCar.carType==TrainCarType.Tender?23456f:123456f;return false;}
    static bool TransferOwned(TrainCar car){debtTransfers.Add("owned:"+car.CarGUID);return false;}
    static bool TransferUnowned(TrainCar car){debtTransfers.Add("unowned:"+car.CarGUID);return false;}
    static bool EmptyOwnedCargo(ref CargoType __result){__result=CargoType.None;return false;}
    static bool NoBogieJointSetup()=>false;
    static void OwnershipAwake(Component __instance)
    {
        // Inactive constructed cars do not execute Awake automatically. Run the
        // actual LO controller's Awake before its actual Initialize method.
        Invoke(__instance.GetType(),"Awake",__instance);
        ownershipAssignments++;
    }
    static TrainCarLivery Livery(string id,string kindName)
    {
        var livery=ScriptableObject.CreateInstance<TrainCarLivery>();livery.id=id;
        var parent=ScriptableObject.CreateInstance(typeof(TrainCarLivery).GetField("parentType",Flags).FieldType);
        var kind=ScriptableObject.CreateInstance(parent.GetType().GetField("kind",Flags).FieldType);
        Set(kind,"id",kindName);Set(parent,"kind",kind);Set(livery,"parentType",parent);return livery;
    }
    static void PrepareOwnedRig(TrainCar car,JObject sim)
    {
        var saved=wanted[car.CarGUID];car.carType=(TrainCarType)(int)saved["type"];
        car.carLivery=car.carType==TrainCarType.Tender?tenderLivery:loLivery;
        car.uniqueCar=(bool?)saved["fixtureUnique"]==true;
        car.playerSpawnedCar=(bool?)saved["fixturePlayerSpawned"]==true;
        // The native LO logic-init assignment runs before per-car state restore.
        LOCall("OwnershipHandler.OwnedLocosManager","AssignOwnershipComponent",loManager,car);
        if(car.carType!=TrainCarType.Tender)AddOwnershipSimulation(car);
    }
    static void AddOwnershipSimulation(TrainCar car)
    {
        var controller=car.gameObject.AddComponent<SimController>();Set(car,"_simController",(controller,true));Set(controller,"train",car);
        var definition=car.gameObject.AddComponent<BoilerDefinition>();definition.ID="boiler";
        definition.diameter=1.7f;definition.length=8.8f;definition.capacityMultiplier=.85f;definition.thermalInsulance=.04f;
        definition.spawnPressure=1;definition.spawnWaterLevel=13000;definition.safetyValveOpeningPressure=15;definition.safetyValveClosingPressure=14.8f;
        definition.safetyValveSlop=.1f;definition.maxSafetyValveVentRate=5;definition.crownSheetNormalizedWaterLevel=.6f;
        definition.crownSheetTempSmoothTime=60;definition.crownSheetOverheatTemp=600;definition.minimumExplosionPressure=5;
        definition.explosionPressureThreshold=AnimationCurve.Linear(0,1,1,2);
        var graph=car.gameObject.AddComponent<SimConnectionDefinition>();graph.executionOrder=new[]{definition};
        graph.connections=Array.Empty<Connection>();graph.portReferenceConnections=Array.Empty<PortReferenceConnection>();
        controller.connectionsDefinition=graph;controller.simFlow=new SimulationFlow(graph,new SimGameParams(false,false,false,1,1));
        var force=car.gameObject.AddComponent(typeof(SimController).GetField("drivingForce",Flags).FieldType);
        Set(controller,"drivingForce",force);Set(force,"wheelRadius",.712f);
        var state=car.gameObject.AddComponent<SimCarStateSave>();state.Initialize(controller.simFlow,null,null);
    }
    static IList Trackers=>(IList)Get(loManager,"OwnedLocosTrackers");
    static JObject Metadata()=> (JObject)LOCall("OwnershipHandler.OwnedLocosManager","OnGameSaved",loManager);
    static void ClearOwnership()=>LOCall("OwnershipHandler.OwnedLocosManager","ClearTracker",loManager);
    static void ValidateOwnership()=>LOCall("OwnershipHandler.OwnedLocosManager","ValidateOwnedCars",loManager);
    static JObject OwnershipMeta(params (string Guid,float Value)[] items)=>new JObject{
        ["ownedLocosTrackerObject"]=new JArray(items.Select(i=>new JObject{["locoGuid"]=i.Guid,["purchaseValue"]=i.Value}))};
    static bool LoadOwned(JObject save,JObject metadata)
    {
        Set(gameSave,"data",new SaveGameData(new JObject{["MOD_LOCOOWNERSHIP"]=metadata.DeepClone()}));
        return Load(save);
    }
    static JObject CaptureOwnershipRoot()
    {
        var root=new SaveGameData(new JObject{["fixtureSentinel"]=123});Set(gameSave,"data",root);
        LOCall("Patches.SaveOwnedCars","Prefix",null,gameSave);
        Check((int)((JObject)Get(root,"dataObject"))["fixtureSentinel"]==123,"LO save prefix preserves unrelated root data");
        var saved=root.GetJObject("MOD_LOCOOWNERSHIP");
        Check(JToken.DeepEquals(saved,Metadata()),"Actual LO save prefix writes exact ownership metadata under its native root key");
        return (JObject)saved.DeepClone();
    }
    static JObject CurrentData(TrainCar car,JObject original)
    {
        var copy=(JObject)original.DeepClone();copy["simCarState"]=car.GetComponent<SimCarStateSave>()?.GetStateSaveData()??new JObject();
        copy["fixtureUnique"]=car.uniqueCar;copy["fixturePlayerSpawned"]=car.playerSpawnedCar;return copy;
    }
    static void AssertPair(string loco,string tender,JObject expected,string label)
    {
        Check(Trackers.Count==2,label+" exactly two ownership trackers");
        Check(JToken.DeepEquals(Metadata(),expected),label+" GUIDs and purchase values retained");
        Check(world[loco].carLivery==loLivery&&world[tender].carLivery==tenderLivery,label+" exact livery objects retained");
        Check(world[loco].CarGUID==loco&&world[tender].CarGUID==tender,label+" car identities retained");
        Check(!world[loco].uniqueCar&&!world[tender].uniqueCar,label+" normal ownership is not a unique-car conversion");
    }
    static bool InterceptRefund(object[] __args){refunded+=Convert.ToSingle(__args[0]);return false;}
    static bool RecallFromPool(ref GameObject __result){__result=recalledCar.gameObject;return false;}
    static bool RecallIdentity(TrainCar __instance,string carId,string carGuid)
    {
        if(initializeUnrelatedDuringRecall&&ReferenceEquals(__instance,recalledCar))
        {
            initializeUnrelatedDuringRecall=false;
            unrelatedRecallCar.InitializeExistingLogicCar(unrelatedRecallCar.ID,unrelatedRecallCar.CarGUID);
        }
        Set(__instance.logicCar,"ID",carId);Set(__instance.logicCar,"carGuid",carGuid);return false;
    }
    static bool UnreserveId(string __0){unreservedIds++;reservedIdentities.Remove(__0);return false;}
    static bool ReserveId(string __0){reservedIdCalls++;reservedIdentities.Add(__0);return false;}
    static bool DeleteRecallPartial(TrainCar trainCar)
    {
        if(ReferenceEquals(trainCar,unrelatedRecallCar)){unrelatedCleanupCalls++;return false;}
        if(!ReferenceEquals(trainCar,recalledCar))return true;
        Check(!trainCar.uniqueCar,"Failed recall cleanup disables native recaching of partial state");
        partialCleanups++;UnityEngine.Object.Destroy(trainCar.gameObject);return false;
    }
    static void FailRecallVerification(){if(failRecallVerification)throw new InvalidOperationException("Injected recall verification failure after native restoration");}
    static void RunGarageRecallCases(Harmony harmony)
    {
        var spawner=(CarSpawner)SingletonBehaviour<CarSpawner>.Instance;
        Singleton(typeof(IdGenerator));
        Patch(harmony,typeof(CarSpawner).GetMethod("GetFromPool",Flags),"RecallFromPool");
        Patch(harmony,typeof(TrainCar).GetMethod("InitializeExistingLogicCar",Flags),"RecallIdentity");
        Patch(harmony,typeof(IdGenerator).GetMethod("UnReserveCarId",Flags),"UnreserveId");
        Patch(harmony,typeof(IdGenerator).GetMethod("ReserveCarId",Flags),"ReserveId");
        Patch(harmony,typeof(CarSpawner).GetMethod("DeleteCar",Flags),"DeleteRecallPartial");
        Call("S282SpawnScope","Register",harmony);
        if(HasRecallRepair)Patch(harmony,T("BodyLengthLoad").GetNestedType("SingleRestore",Flags).GetMethod("Verify",Flags),"FailRecallVerification");
        var cache=(IDictionary)Get(spawner,"deletedUniqueCarLiveryToLastCarState");
        if(!descriptors.ContainsKey(59))
        {
            var tank=Recipe(59);descriptors.Add(59,tank);
            ((IDictionary)T("BodyLengthRecipe").GetField("recipes",Flags).GetValue(null)).Add("fixture-59",tank);
        }
        foreach(string mode in HasRecallRepair?new[]{"legacy","body-only","body-boiler-mass","stock-mass","unknown-body","verification-failure","reentrant-unrelated","after-failure-success","garage-264t"}:new[]{"legacy","body-only","body-boiler-mass","stock-mass","unknown-body"})
        {
            var guid=Guid.NewGuid().ToString();var saved=Data(guid,mode=="stock-mass"?10:mode=="garage-264t"?59:36,mode!="legacy"&&mode!="stock-mass");
            saved["loadedCargo"]=(int)CargoType.None;
            var selection=(JObject)saved["simCarState"]["RearrangedS282"];
            if(mode=="body-boiler-mass"){selection["bodyBoiler"]=new JObject{["revision"]=(int)T("BodyPhysicsProfile").GetField("Revision",Flags).GetRawConstantValue(),["arrangement"]=36};selection["bodyMass"]=new JObject{["revision"]=1,["arrangement"]=36};}
            if(mode=="stock-mass")selection["bodyMass"]=new JObject{["revision"]=1,["arrangement"]=10};
            if(mode=="garage-264t"){saved["unique"]=true;selection["tankSupplies"]=new JObject{["water"]=7432f,["coal"]=1750f};}
            if(mode=="unknown-body")selection["bodyLength"]["version"]=99;
            var raw=saved.DeepClone();cache.Clear();cache.Add(loLivery,saved);
            recalledCar=Rig(guid);recalledCar.carLivery=loLivery;recalledCar.carType=TrainCarType.LocoSteamHeavy;
            // Native prefab Awake supplies the graph before BaseSpawn's cached
            // restore. Construct that graph at the explicit fixture boundary.
            if(HasRecallRepair)AddOwnershipSimulation(recalledCar);
            wanted[guid]=saved;
            if(mode=="reentrant-unrelated")
            {
                unrelatedRecallCar=Rig(Guid.NewGuid().ToString());unrelatedRecallCar.carLivery=tenderLivery;
                initializeUnrelatedDuringRecall=true;
            }
            string identity=(string)saved["id"];reservedIdentities.Clear();reservedIdentities.Add(identity);
            TrainCar result=null;Exception error=null;int idsBefore=unreservedIds,reservesBefore=reservedIdCalls,cleanupsBefore=partialCleanups;
            failRecallVerification=mode=="verification-failure";
            try{result=(TrainCar)Invoke(typeof(CarSpawner),"BaseSpawn",spawner,recalledCar.gameObject,true,true);}
            catch(Exception ex){error=ex;}
            finally{failRecallVerification=false;initializeUnrelatedDuringRecall=false;}
            bool retained=cache.Contains(loLivery);
            var serialized=spawner.GetDeletedUniqueCarData();
            Check(JToken.DeepEquals(raw,saved),"Recall does not mutate original cached JSON: "+mode);
            bool expectedRefusal=HasRecallRepair&&(mode=="unknown-body"||mode=="verification-failure");
            Check(unreservedIds==idsBefore+(HasRecallRepair&&mode=="unknown-body"?0:1),"Recall reaches ID consumption only after accepted preflight: "+mode);
            if(HasRecallRepair)
            {
                if(expectedRefusal)
                {
                    Check(error!=null&&result==null&&retained,"Unsupported/failed recall refuses and retains its native cache: "+mode);
                    Check(ReferenceEquals(cache[loLivery],saved)&&reservedIdentities.Contains(identity),"Recall refusal retains exact cached object and reserved ID: "+mode);
                    Check(partialCleanups==cleanupsBefore+(mode=="verification-failure"?1:0),"Only instantiated failed recall is cleaned up: "+mode);
                    if(mode=="verification-failure")Check(reservedIdCalls==reservesBefore+1,"Failed post-consumption recall restores native ID reservation");
                }
                else
                {
                    Check(error==null&&result==recalledCar&&result.CarGUID==guid&&result.ID==identity,"Repaired native recall returns same reserved identity: "+mode);
                    Check(!retained&&!reservedIdentities.Contains(identity),"Successful recall consumes cached state and reservation: "+mode);
                    var savedAgain=result.GetComponent<SimCarStateSave>().GetStateSaveData();
                    if(mode=="garage-264t")
                    {
                        // Saved by an early 3.3.4 test build; a garage engine can never be the 2-6-4T.
                        CheckNativeCar(result,mode);
                        Check((float)savedAgain["RearrangedS282"]["tankSupplies"]["water"]==7432f,"The garage engine keeps its unused tank contents");
                    }
                    else Check(JToken.DeepEquals(savedAgain["RearrangedS282"],selection),"Recalled physical/legacy profile payload retains exact saved intent: "+mode);
                    if(mode!="legacy"&&mode!="stock-mass"&&mode!="garage-264t")VerifyCommitted(result);
                    if(mode=="reentrant-unrelated")Check(unrelatedRecallCar!=null&&unrelatedCleanupCalls==0,"Scoped recall never claims or deletes unrelated reentrant initialization");
                }
            }
            else if(mode=="legacy")
            {
                Check(error==null&&result==recalledCar&&result.CarGUID==guid,"Native legacy cached recall still returns original identity");
                var savedAgain=result.gameObject.AddComponent<SimCarStateSave>().GetStateSaveData();
                Check(JToken.DeepEquals(savedAgain["RearrangedS282"],selection),"Legacy recalled unique car preserves saved arrangement intent for later servicing");
            }
            var row=new JObject{["case"]="native-cache-recall",["mode"]=mode,["returnedCar"]=result!=null,["error"]=error?.Message,
                ["cacheRetained"]=retained,["nextCacheSerializationContainsCar"]=serialized[loLivery.id]!=null,["inputJsonUnchanged"]=true};loRows.Add(row);
            if(!HasRecallRepair&&mode!="legacy"&&(error!=null||!retained))loFindings.Add("Native "+mode+" cached recall: "+(error?.Message??"no error")+"; original in-memory cache retained="+retained+".");
            if(recalledCar!=null)UnityEngine.Object.Destroy(recalledCar.gameObject);recalledCar=null;
            if(unrelatedRecallCar!=null)UnityEngine.Object.Destroy(unrelatedRecallCar.gameObject);unrelatedRecallCar=null;
        }
    }
    static void CheckStoredSaveSerialization(TrainCar car,string mode,string directory)
    {
        bool wasUnique=car.uniqueCar;JObject stored;
        try{car.uniqueCar=true;stored=CarsSaveManager.GetCarSaveData(car,null,false);}
        finally{car.uniqueCar=wasUnique;}
        Check((string)stored["carGuid"]==car.CarGUID&&(bool?)stored["unique"]==true,"Native stored-car capture retains unique identity: "+mode);
        Check(JToken.DeepEquals(stored["simCarState"],car.GetComponent<SimCarStateSave>().GetStateSaveData()),"Native storage capture includes complete current sim/profile payload: "+mode);
        var spawner=SingletonBehaviour<CarSpawner>.Instance;
        var cache=(IDictionary)Get(spawner,"deletedUniqueCarLiveryToLastCarState");cache.Clear();cache.Add(loLivery,stored);
        var payload=spawner.GetDeletedUniqueCarData();
        var save=new SaveGameData(new JObject{["Unique_cars"]=payload,["MOD_LOCOOWNERSHIP"]=Metadata()});
        string path=Path.Combine(directory,"synthetic-stored-"+mode+".json");
        Check(SaveGameData.SaveToFile(save,path),"Native SaveGameData writes a fresh isolated stored-car fixture");
        var loaded=SaveGameData.LoadFromFile(path);
        // Native JSON serializes float values as round-trippable decimal text;
        // compare the serialized projection, rather than float-backed JValues
        // against the parsed double-backed JValues.
        var jsonProjection=JObject.Parse(payload.ToString(Newtonsoft.Json.Formatting.None));
        Check(JToken.DeepEquals(jsonProjection,loaded.GetJObject("Unique_cars")),"Native stored-car save/load preserves physical/unknown fields: "+mode);
        Check(JToken.DeepEquals(Metadata(),loaded.GetJObject("MOD_LOCOOWNERSHIP")),"Ownership metadata survives alongside stored-car JSON: "+mode);
        cache.Clear();
    }
    static void ApplyLocoMass(TrainCar car,int id)
    {
        if(car.massController!=null){var existing=Call("BodyMassPhysics","For",car);Invoke(existing.GetType(),"Apply",existing,id);return;}
        var bogies=new List<Bogie>();
        foreach(float z in new[]{3f,9f})
        {
            var root=Child(car.transform,"[ownership mass fixture bogie]");root.localPosition=Vector3.forward*z;
            var bogie=root.gameObject.AddComponent<Bogie>();bogie.rb=new GameObject("[ownership mass body]").AddComponent<Rigidbody>();
            bogie.rb.isKinematic=true;bogie.rb.position=root.position;
            Set(bogie,"axles",new[]{new Bogie.AxleInfo(Child(root,"[axle]"))});bogies.Add(bogie);
        }
        Set(car,"_bogies",bogies.ToArray());Set(car,"numberOfAxles",2);
        var mass=(TrainMassController)FormatterServices.GetUninitializedObject(typeof(TrainMassController));
        Set(mass,"car",car);Set(mass,"CarMass",111000f);Set(mass,"TotalMass",111000f);car.massController=mass;
        car.rb.centerOfMass=new Vector3(0,2,5);
        var owner=Call("BodyMassPhysics","For",car);Invoke(owner.GetType(),"Apply",owner,id);
    }
    static JObject CompositeData(string guid,int id,string tender,bool physical,bool mass)
    {
        var saved=Data(guid,id,physical,null,tender);var state=(JObject)saved["simCarState"]["RearrangedS282"];
        if(physical)state["bodyBoiler"]=new JObject{["revision"]=(int)T("BodyPhysicsProfile").GetField("Revision",Flags).GetRawConstantValue(),["arrangement"]=id};
        if(mass)state["bodyMass"]=new JObject{["revision"]=1,["arrangement"]=id};
        saved["simCarState"]["sim"]=new JObject{["boiler"]=new JObject{["pressure"]=8f,["waterLevelNormalized"]=.72f}};return saved;
    }
    static JObject PendingPrices()
    {
        var pending=(IDictionary)Get(loManager,"ownedLocosGuidsAndValuesTemp");var json=new JObject();
        foreach(var key in pending.Keys.Cast<object>().OrderBy(k=>k.ToString()))json[key.ToString()]=Convert.ToSingle(pending[key]);
        return json;
    }
    // Keep negative controls reviewable: compatibility failures are recorded
    // separately from fixture completion, just like the existing lifecycle rows.
    static bool OwnershipContract(bool passed,string label)
    {checks++;if(!passed)loFindings.Add(label);return passed;}
    static void RunColdOwnershipCapture()
    {
        var managerType=LO("OwnershipHandler.OwnedLocosManager");
        var instance=AccessTools.Field(managerType,"_instance");
        Check(instance!=null,"Native LO inherited singleton field is available");
        var previous=instance.GetValue(null);Component created=null;object snapshot=null;
        try
        {
            // The constructed previous manager is inactive. Native Instance
            // would auto-create an active manager if Capture invokes its getter.
            instance.SetValue(null,null);
            snapshot=Call("LocoOwnershipCompatibility","Capture");
            created=instance.GetValue(null) as Component;
            bool passed=OwnershipContract(created==null&&snapshot==null,
                "Cold LO Capture must not create the optional manager or snapshot nonexistent ownership.");
            Check((bool)T("LocoOwnershipCompatibility").GetField("requestPatched",Flags).GetValue(null),
                "Existing early Request hook registration survives a cold singleton capture");
            loRows.Add(new JObject{["case"]="cold-optional-manager-capture",["passed"]=passed,
                ["managerCreated"]=created!=null,["snapshotCreated"]=snapshot!=null});
        }
        finally
        {
            if(created!=null&&!ReferenceEquals(created,previous))UnityEngine.Object.DestroyImmediate(created.gameObject);
            instance.SetValue(null,previous);
        }
        Check(ReferenceEquals(instance.GetValue(null),previous),"Cold capture control restores exact prior singleton reference");
    }
    static object BeginOwnershipState()
    {
        var type=T("LocoOwnershipCompatibility").GetNestedType("Loading",Flags);
        var args=new object[]{null};Invoke(type,"Prefix",null,args);return args[0];
    }
    static void FinishOwnershipState(object state)
    {
        var type=T("LocoOwnershipCompatibility").GetNestedType("Loading",Flags);
        Check(Invoke(type,"Finalizer",null,false,null,state)==null,"Actual LO rollback finalizer preserves a false native-load result");
    }
    static void StageOwnership(JObject saved,JObject metadata)
    {
        Set(gameSave,"data",new SaveGameData(new JObject{["MOD_LOCOOWNERSHIP"]=metadata.DeepClone()}));
        LOCall("Patches.LoadOwnedCars","Prefix",null,saved);
    }
    static void RunNestedOwnershipDeletion()
    {
        var live=world.Values.First(c=>c.carType==TrainCarType.LocoSteamHeavy);
        var tender=world.Values.First(c=>c.carType==TrainCarType.Tender);
        var a=CurrentData(live,wanted[live.CarGUID]);var b=CurrentData(tender,wanted[tender.CarGUID]);var metadata=Metadata();
        foreach(bool outerPhysical in new[]{false,true})
        {
            Check(LoadOwned(Save(a,b),metadata),"Fresh owned pair before nested deletion control");ValidateOwnership();
            var oldTrackers=Trackers.Cast<object>().ToArray();
            var pending=(IDictionary)Get(loManager,"ownedLocosGuidsAndValuesTemp");pending["nested-old-pending-price"]=7123f;
            var oldPending=PendingPrices();var saved=Save(a,b);var input=saved.DeepClone();
            var physical=Data(a.Value<string>("carGuid"),36);var physicalInput=physical.DeepClone();
            object outer=null,inner=null;IDisposable physicalScope=null;int beforeDelete=deletes;
            try
            {
                // Compose the actual LO Prefix/Finalizer states directly: the
                // physical loader intentionally rejects full recursive batches.
                // A real SingleRestore supplies the controlled physical scope;
                // native DeleteAllExistingCars still executes its patched hook.
                if(outerPhysical)physicalScope=(IDisposable)Construct(T("BodyLengthLoad").GetNestedType("SingleRestore",Flags),physical);
                outer=BeginOwnershipState();Check(outer!=null,"Outer LO state captures existing manager");
                StageOwnership(saved,OwnershipMeta((a.Value<string>("carGuid"),111f)));
                if(!outerPhysical)physicalScope=(IDisposable)Construct(T("BodyLengthLoad").GetNestedType("SingleRestore",Flags),physical);
                inner=BeginOwnershipState();Check(inner!=null&&ReferenceEquals(Get(inner,"Previous"),outer),"Inner LO state links to exact outer state");
                StageOwnership(saved,OwnershipMeta((b.Value<string>("carGuid"),222f)));
                CarsSaveManager.DeleteAllExistingCars();
                Check(deletes==beforeDelete+1&&world.Count==0,"One actual patched native teardown removes the constructed old world");
                bool both=OwnershipContract((bool)Get(outer,"Deleting")&&(bool)Get(inner,"Deleting"),
                    "Nested native teardown must mark both outer and inner ownership snapshots as destroyed.");
                FinishOwnershipState(inner);inner=null;
                Check(Trackers.Count==0&&PendingPrices().Count==0,"Failed inner load discards staged new ownership");
                FinishOwnershipState(outer);outer=null;
                bool empty=OwnershipContract(Trackers.Count==0&&PendingPrices().Count==0,
                    "Failed outer load after nested teardown must not resurrect old controllers or pending prices.");
                Check(JToken.DeepEquals(input,saved)&&JToken.DeepEquals(physicalInput,physical),"Nested ownership hooks leave legacy/physical input JSON unchanged");
                loRows.Add(new JObject{["case"]="nested-ownership-teardown",["outer"]=outerPhysical?"physical":"legacy",
                    ["inner"]=outerPhysical?"legacy":"physical",["passed"]=both&&empty,
                    ["bothStatesMarked"]=both,["remainingTrackers"]=Trackers.Count,["remainingPendingPrices"]=PendingPrices().Count,
                    ["oldTrackerCount"]=oldTrackers.Length,["oldPendingPriceCount"]=oldPending.Count,
                    ["boundary"]="Actual LO state hooks and native teardown; directly composed nesting with one controlled SingleRestore, not recursive full-world load acceptance."});
            }
            finally
            {
                if(inner!=null)FinishOwnershipState(inner);
                if(outer!=null)FinishOwnershipState(outer);
                physicalScope?.Dispose();
            }
            Check(T("LocoOwnershipCompatibility").GetField("loading",Flags).GetValue(null)==null,
                "Nested ownership rollback releases the complete thread-local stack");
            Check(!(bool)T("BodyLengthLoad").GetProperty("Restoring",Flags).GetValue(null),"Controlled physical scope is released after nested teardown");
        }
        Check(LoadOwned(Save(a,b),metadata),"Recreate owned pair after bounded nested deletion controls");ValidateOwnership();
    }
    static void RunOwnershipRejectionCases(Harmony harmony)
    {
        var live=world.Values.First(c=>c.carType==TrainCarType.LocoSteamHeavy);string guid=live.CarGUID;
        var tender=world.Values.First(c=>c.carType==TrainCarType.Tender);string tenderGuid=tender.CarGUID;
        var pairA=CurrentData(live,wanted[guid]);var pairB=CurrentData(tender,wanted[tenderGuid]);var metadata=Metadata();
        foreach(string mode in new[]{"null-control","missing-track-hash","missing-car-list","track-hash-mismatch","ownership-prefix-exception"})
        {
            Check(LoadOwned(Save(pairA,pairB),metadata),"Fresh owned pair before rejected load: "+mode);ValidateOwnership();
            var oldCars=world.Values.ToArray();var oldTrackers=Trackers.Cast<object>().ToArray();var oldMetadata=Metadata();
            var pending=(IDictionary)Get(loManager,"ownedLocosGuidsAndValuesTemp");pending["independent-pending-price"]=4321f;
            var oldPending=PendingPrices();int beforeDelete=deletes;
            JObject invalid=mode=="null-control"?null:new JObject{["trackHash"]="body-fixture",["carsData"]=new JArray()};
            if(mode=="missing-track-hash")invalid.Remove("trackHash");
            if(mode=="missing-car-list")invalid.Remove("carsData");
            if(mode=="track-hash-mismatch")invalid["trackHash"]="wrong-track-hash";
            var incoming=mode=="ownership-prefix-exception"?OwnershipMeta((guid,1f),(guid,2f)):metadata;
            var raw=invalid?.DeepClone();bool loaded=false;Exception error=null;
            try{loaded=LoadOwned(invalid,incoming);}catch(Exception ex){error=ex;}
            Check(!loaded,"Invalid native/physical/ownership load refuses: "+mode);
            Check(deletes==beforeDelete&&oldCars.All(c=>world.TryGetValue(c.CarGUID,out var existing)&&ReferenceEquals(c,existing)),"Pre-deletion refusal preserves exact old car objects: "+mode);
            Check(JToken.DeepEquals(raw,invalid),"Refused input JSON remains unchanged: "+mode);
            bool preserved=Trackers.Cast<object>().SequenceEqual(oldTrackers)&&JToken.DeepEquals(Metadata(),oldMetadata)&&JToken.DeepEquals(PendingPrices(),oldPending);
            loRows.Add(new JObject{["case"]="transactional-rejected-load",["mode"]=mode,["passed"]=preserved,["oldCarObjectsRetained"]=true,["liveTrackersRetained"]=Trackers.Count,["pendingPriceRecordsRetained"]=(PendingPrices().Count==oldPending.Count),["error"]=error?.Message});
            if(HasOwnershipRepair)Check(preserved,"LO transaction preserves both live controller refs and pending purchase prices: "+mode);
            if(!preserved)loFindings.Add("Rejected "+mode+" load did not preserve live LO trackers and pending purchase prices.");
            Check(JToken.DeepEquals(CaptureOwnershipRoot(),oldMetadata),"Next LO root save retains current-world purchase records: "+mode);
        }
        if(!HasOwnershipRepair)return;
        // James, 28 Dec 2026: an owned loco whose body cannot be restored becomes the native 2-8-2 and
        // stays owned, with its saved boiler contents in the native boiler. Its tender is unaffected.
        Patch(harmony,T("BodyLengthDimensions").GetMethod("ApplyArrangement",Flags),"FailPublish");
        foreach(string mode in new[]{"body","payload"})foreach(int id in new[]{36,39})
        {
            string label="reset owned loco, "+mode+" "+id;
            var a=CompositeData(guid,id,tenderGuid,true,true);var b=Data(tenderGuid,10,false,guid,null);
            b["type"]=(int)TrainCarType.Tender;b["fixtureZ"]=-14.2f-Delta(id);
            if(mode=="payload")a["simCarState"]["RearrangedS282"]["bodyLength"]["version"]=99;else failingCommit=guid;
            resetToNative.Add(guid);var save=Save(a,b);var before=save.DeepClone();int d=deletes;
            var record=OwnershipMeta((guid,123456f),(tenderGuid,23456f));bool ok;
            try{ok=LoadOwned(save,record);}finally{failingCommit=null;}
            Check(ok&&deletes==d+1&&world.Count==2,"World loads complete: "+label);
            Check(JToken.DeepEquals(before,save),"Saved data unchanged: "+label);
            ValidateOwnership();Check(Trackers.Count==2,"Loco and tender stay owned: "+label);
            Check(JToken.DeepEquals(Metadata(),record),"Purchase records unchanged: "+label);
            CheckNative(guid,label);var car=world[guid];
            Near(car.GetComponent<BoilerDefinition>().length,8.8f,"Native boiler length: "+label);
            var boiler=car.SimController.simFlow.OrderedSimComps.OfType<Boiler>().Single().GetSaveStateData();
            Near((float)boiler["pressure"],8f,"Saved boiler pressure kept: "+label);
            Near((float)boiler["waterLevelNormalized"],.72f,"Saved water level kept: "+label);
            var state=car.GetComponent<SimCarStateSave>().GetStateSaveData()["RearrangedS282"];
            Check((int)state["arrangement"]==10&&state["bodyLength"]==null&&state["bodyBoiler"]==null&&state["bodyMass"]==null,"Next save records a plain 2-8-2: "+label+" "+state);
            resetToNative.Remove(guid);
            loRows.Add(new JObject{["case"]="owned-loco-reset-to-native",["mode"]=mode,["arrangement"]=id,["passed"]=true});
        }
        // Once deletion starts, never resurrect old controllers even when the incoming world reuses the
        // same GUID. This failure is in DV's own car creation, which still clears the new world.
        Check(LoadOwned(Save(pairA,pairB),metadata),"Owned pair before a native failure");ValidateOwnership();
        var oldRefs=Trackers.Cast<object>().ToArray();int priorDeletes=deletes;
        var failed=Data(guid,36);var broken=Data(Guid.NewGuid().ToString(),36);broken["fixtureZ"]="not a number";bool replacementLoaded=false;
        try{replacementLoaded=LoadOwned(Save(failed,broken),OwnershipMeta((guid,9999f)));}catch(Exception){}
        Check(!replacementLoaded&&deletes>priorDeletes&&world.Count==0,"Failed same-GUID replacement cleans failed new world after native deletion");
        Check(Trackers.Count==0&&PendingPrices().Count==0&&!Trackers.Cast<object>().Any(oldRefs.Contains),"Post-deletion failure cannot resurrect old LO controllers or prices");
        loRows.Add(new JObject{["case"]="failed-same-guid-replacement-after-deletion",["passed"]=true,["remainingLiveTrackers"]=Trackers.Count,["remainingPendingPrices"]=PendingPrices().Count});
    }
    public static IEnumerator RunOwnership(string output)
    {
        var directory=Path.GetDirectoryName(typeof(LocoOwnershipLifecycleProbe).Assembly.Location);
        config=JObject.Parse(File.ReadAllText(Path.Combine(directory,"restore-config.json")));
        var modRoot=(string)config["mods"];
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,args)=>{
            string name=new AssemblyName(args.Name).Name+".dll";
            foreach(string sub in new[]{"LocoOwnership","CommsRadioAPI","DVLangHelper","DVCustomCarLoader"}){
                var file=Path.Combine(modRoot,sub,name);if(File.Exists(file))return Assembly.LoadFrom(file);}
            return null;};
        Assembly.LoadFrom(Path.Combine(directory,"0Harmony.dll"));
        Assembly.LoadFrom(Path.Combine((string)config["managed"],"UnityModManager/UnityModManager.dll"));
        core=Assembly.LoadFrom((string)config["core"]);ownership=Assembly.LoadFrom((string)config["ownership"]);
        var harmony=new Harmony("s282.locoownership.installed.lifecycle");
        var main=T("Main");var logger=main.GetProperty("Logger",Flags);
        logger.GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(logger.PropertyType,new object[]{"LocoOwnershipFixture"})});
        main.GetProperty("settings",Flags).GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(T("Settings"))});
        LO("Main").GetProperty("Settings",Flags).SetValue(null,Activator.CreateInstance(LO("Settings")));
        loLivery=Livery("LocoS282A","locomotive");tenderLivery=Livery("LocoS282B","tender");
        var registry=Singleton(typeof(RailTrackRegistry),typeof(RailTrackRegistryBase));Set(registry,"_tracksHash","body-fixture");Set(registry,"_orderedRailtracks",Array.Empty<RailTrack>());
        var spawner=Singleton(typeof(CarSpawner));Set(spawner,"allCars",cars);Singleton(typeof(TrainCarRegistry));Singleton(typeof(CoroutineManager));
        gameSave=Singleton(typeof(SaveGameManager));loManager=Singleton(LO("OwnershipHandler.OwnedLocosManager"));
        Patch(harmony,T("S282Target").GetMethod("IsCanonical",Flags),"LoCanonical");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("DeleteAllExistingCars",Flags),"DeleteWorld");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("InstantiateCarFromSavegame",Flags),"Instantiate");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("RestoreCarConnections",Flags),"BeforeConnection");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("SetBrakesOnSpawn",Flags),"SkipBrakes");
        Patch(harmony,typeof(TrainCarRegistry).GetMethod("GetTrainCarByCarGuid",Flags),"Lookup");
        Patch(harmony,typeof(Coupler).GetMethod("InitFromSave",Flags),"InitConnection");
        Patch(harmony,typeof(CoroutineManager).GetMethod("Run",Flags),"SkipCoroutine");
        Patch(harmony,typeof(BodyRestoreProbe).GetMethod("RestoreNative",Flags),"PrepareOwnedRig");
        Patch(harmony,LO("Shared.CarUtils").GetMethod("GetCCLTrainset",Flags),"NoCCL");
        Patch(harmony,LO("Shared.PricesCalc").GetMethod("CalculateBuyPrice",Flags),"Price");
        Patch(harmony,LO("OwnershipHandler.DebtHandling").GetMethod("RegisterDebtToWorkTrain",Flags),"TransferOwned");
        Patch(harmony,LO("OwnershipHandler.DebtHandling").GetMethod("RegisterDebtToDVRT",Flags),"TransferUnowned");
        Patch(harmony,LO("OwnershipHandler.LocoOwnershipController").GetMethod("Initialize",Flags),"OwnershipAwake");
        Patch(harmony,AccessTools.PropertyGetter(typeof(TrainCar),"LoadedCargo"),"EmptyOwnedCargo");
        Patch(harmony,AccessTools.Method(typeof(Bogie),"SetupJointSettings"),"NoBogieJointSetup");
        // James's preserved startup log loads LO before Rearranged. Retain a
        // reverse-order fixture switch to expose order-sensitive integration.
        bool coreFirst=(bool?)config["coreFirst"]==true;
        if(coreFirst){Call("ConventionalSpawn","RegisterPatches",harmony);harmony.CreateClassProcessor(LO("Patches.LoadOwnedCars")).Patch();}
        else{harmony.CreateClassProcessor(LO("Patches.LoadOwnedCars")).Patch();Call("ConventionalSpawn","RegisterPatches",harmony);}
        RunColdOwnershipCapture();
        var catalog=(IDictionary)T("BodyLengthRecipe").GetField("recipes",Flags).GetValue(null);
        foreach(int id in new[]{36,39}){var recipe=Recipe(id);catalog.Add("fixture-"+id,recipe);descriptors.Add(id,recipe);}
        foreach(var mode in new[]{("legacy",31,false,false),("stock-mass",10,false,true),("short",36,true,true),("long",39,true,true)})
        {
            var guid=Guid.NewGuid().ToString();var tender=Guid.NewGuid().ToString();
            var a=CompositeData(guid,mode.Item2,tender,mode.Item3,mode.Item4);var b=Data(tender,10,false,guid,null);b["type"]=(int)TrainCarType.Tender;b["fixtureZ"]=-14.2f-(mode.Item3?Delta(mode.Item2):0);
            Check(LoadOwned(Save(a,b),OwnershipMeta()),mode.Item1+" unowned initial load");
            var car=world[guid];var identity=car.logicCar;
            LOCall("OwnershipHandler.OwnedLocosManager","SetLocoToOwned",loManager,car);
            var owned=CaptureOwnershipRoot();AssertPair(guid,tender,owned,mode.Item1+" purchase");
            Check(ReferenceEquals(identity,car.logicCar),"Purchase does not replace native logic identity");
            Check(debtTransfers.Skip(debtTransfers.Count-2).SequenceEqual(new[]{"owned:"+guid,"owned:"+tender}),"Purchase requests debt transfer for loco and tender");
            Check(!car.playerSpawnedCar&&!world[tender].playerSpawnedCar,"Purchase retains LO player-spawned policy");
            for(int cycle=0;cycle<2;cycle++)
            {
                if(mode.Item4)ApplyLocoMass(car,mode.Item2);
                a=CurrentData(car,a);b=CurrentData(world[tender],b);
                var before=a.DeepClone();var save=Save(a,b);var raw=save.DeepClone();
                Check(LoadOwned(save,owned),mode.Item1+" native/LO reload cycle "+cycle);
                Check(JToken.DeepEquals(raw,save),"Load leaves supplied saved car JSON unchanged");
                car=world[guid];ValidateOwnership();AssertPair(guid,tender,owned,mode.Item1+" reload "+cycle);
                var actual=car.GetComponent<SimCarStateSave>().GetStateSaveData();
                Check(JToken.DeepEquals(actual["RearrangedS282"],before["simCarState"]["RearrangedS282"]),"Body/mass/boiler/arrangement payload survives reload");
                var boiler=car.SimController.simFlow.OrderedSimComps.OfType<Boiler>().Single();
                Near((float)boiler.GetSaveStateData()["pressure"],8f,"Native boiler pressure restored");
                if(mode.Item3){VerifyCommitted(car);Near(car.GetComponent<BoilerDefinition>().length,8.8f+(float)Call("BodyPhysicsProfile","Delta",mode.Item2),"Target native boiler cache restores before its saved contents");}
            }
            CheckStoredSaveSerialization(car,mode.Item1,directory);
            var geometry=car.Bounds;var anchors=car.RearCouplerAnchor.localPosition;var savedState=car.GetComponent<SimCarStateSave>().GetStateSaveData();
            LOCall("OwnershipHandler.OwnedLocosManager","UnsetLocoFromOwned",loManager,car);yield return null;
            Check(Trackers.Count==0,"Sale removes both LO membership entries");
            Check(car.Bounds.Equals(geometry)&&car.RearCouplerAnchor.localPosition==anchors,"Sale preserves selected body geometry");
            Check(JToken.DeepEquals(savedState,car.GetComponent<SimCarStateSave>().GetStateSaveData()),"Sale preserves arrangement and native simulation save");
            Check(debtTransfers.Skip(debtTransfers.Count-2).SequenceEqual(new[]{"unowned:"+guid,"unowned:"+tender}),"Sale requests native debt re-registration for both vehicles");
            a=CurrentData(car,a);b=CurrentData(world[tender],b);Check(LoadOwned(Save(a,b),Metadata()),"Sold resized vehicles reload without ownership");
            ValidateOwnership();Check(Trackers.Count==0,"Sold cars stay unowned after reload");
            car=world[guid];LOCall("OwnershipHandler.OwnedLocosManager","SetLocoToOwned",loManager,car);AssertPair(guid,tender,owned,"Re-purchase same GUID pair");
            loRows.Add(new JObject{["mode"]=mode.Item1,["arrangement"]=mode.Item2,["saveReloadCycles"]=2,["purchaseSaleRebuy"]=true});
        }
        RunNestedOwnershipDeletion();
        RunOwnershipRejectionCases(harmony);
        ClearOwnership();
        var legacyGuid=Guid.NewGuid().ToString();var legacyTender=Guid.NewGuid().ToString();
        var legacyOwned=Data(legacyGuid,31,false,null,legacyTender);legacyOwned["fixtureUnique"]=true;
        var legacyOwnedTender=Data(legacyTender,10,false,legacyGuid,null);legacyOwnedTender["type"]=(int)TrainCarType.Tender;
        Check(LoadOwned(Save(legacyOwned,legacyOwnedTender),OwnershipMeta((legacyGuid,123456f),(legacyTender,23456f))),"Historical unique LO legacy running-gear save still loads");
        ValidateOwnership();Check(!world[legacyGuid].uniqueCar,"LO late validation clears historical unique flag after legacy restoration");
        Check((int)world[legacyGuid].GetComponent<SimCarStateSave>().GetStateSaveData()["RearrangedS282"]["arrangement"]==31,"Historical legacy ownership validation preserves arrangement intent");
        ClearOwnership();
        // Historical unique=true LO records are separate from normal purchases.
        var oldGuid=Guid.NewGuid().ToString();var oldTender=Guid.NewGuid().ToString();
        var historic=CompositeData(oldGuid,36,oldTender,true,true);historic["fixtureUnique"]=true;
        var historicTender=Data(oldTender,10,false,oldGuid,null);historicTender["type"]=(int)TrainCarType.Tender;
        bool historicalLoaded=LoadOwned(Save(historic,historicTender),OwnershipMeta((oldGuid,123456f),(oldTender,23456f)));
        loRows.Add(new JObject{["case"]="historical-owned-unique-flag-physical-load",["passed"]=historicalLoaded,["error"]=(string)T("BodyLengthLoad").GetProperty("LastError",Flags).GetValue(null)});
        if(HasOwnershipRepair)
        {
            Check(historicalLoaded,"Historical LO unique flag no longer blocks exact saved physical profile restoration");
            ValidateOwnership();Check(!world[oldGuid].uniqueCar,"Actual LO late validation retains historical physical profile while clearing its own flag");
            VerifyCommitted(world[oldGuid]);
        }
        if(!historicalLoaded)loFindings.Add("Historical unique=true owned physical saves are refused before LO's late validation clears the flag; ordinary current purchases start unique=false.");
        ClearOwnership();RunGarageRecallCases(harmony);
        File.WriteAllText(output,new JObject{["passed"]=true,["complete"]=true,["compatibilityPassed"]=loFindings.Count==0,["checks"]=checks,["patchOrder"]=coreFirst?"core-before-LO":"LO-before-core (matches preserved startup log)",
            ["cases"]=loRows,["findings"]=loFindings,["ownershipAssignments"]=ownershipAssignments,
            ["scope"]="Exact configured LO1.7.0 and core DLL methods with real Harmony/native CarsSaveManager.Load/RestoreCarState/SimCarStateSave, actual LO top-level save prefix, native boiler, synthetic physical recipes and constructed car/connection rigs. Also cold optional-manager Capture and directly composed nested LO Prefix/Finalizer states around one actual native teardown in controlled physical/legacy scopes; no full recursive physical-world load acceptance. Actual native BaseSpawn cached unique recall and failed-recall cache/ID transaction; pool/ID registration/partial deletion boundaries controlled. CCL lookup, inactive Awake timing, prices, debt/economy and world spawning/placement are explicit fixture boundaries. No DV gameplay, radio transaction UI, rail teleport physics or full native debt/deletion lifecycle acceptance."}.ToString());
    }
}
