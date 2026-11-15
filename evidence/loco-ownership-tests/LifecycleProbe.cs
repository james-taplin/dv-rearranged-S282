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
    static int unreservedIds;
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
    {Set(__instance.logicCar,"ID",carId);Set(__instance.logicCar,"carGuid",carGuid);return false;}
    static bool UnreserveId(){unreservedIds++;return false;}
    static void RunGarageRecallCases(Harmony harmony)
    {
        var spawner=(CarSpawner)SingletonBehaviour<CarSpawner>.Instance;
        Singleton(typeof(IdGenerator));
        Patch(harmony,typeof(CarSpawner).GetMethod("GetFromPool",Flags),"RecallFromPool");
        Patch(harmony,typeof(TrainCar).GetMethod("InitializeExistingLogicCar",Flags),"RecallIdentity");
        Patch(harmony,typeof(IdGenerator).GetMethod("UnReserveCarId",Flags),"UnreserveId");
        Call("S282SpawnScope","Register",harmony);
        var cache=(IDictionary)Get(spawner,"deletedUniqueCarLiveryToLastCarState");
        foreach(string mode in new[]{"legacy","body-only","body-boiler-mass","stock-mass","unknown-body"})
        {
            var guid=Guid.NewGuid().ToString();var saved=Data(guid,mode=="stock-mass"?10:36,mode!="legacy"&&mode!="stock-mass");
            saved["loadedCargo"]=(int)CargoType.None;
            var selection=(JObject)saved["simCarState"]["RearrangedS282"];
            if(mode=="body-boiler-mass"){selection["bodyBoiler"]=new JObject{["revision"]=1,["arrangement"]=36};selection["bodyMass"]=new JObject{["revision"]=1,["arrangement"]=36};}
            if(mode=="stock-mass")selection["bodyMass"]=new JObject{["revision"]=1,["arrangement"]=10};
            if(mode=="unknown-body")selection["bodyLength"]["version"]=99;
            var raw=saved.DeepClone();cache.Clear();cache.Add(loLivery,saved);
            recalledCar=Rig(guid);recalledCar.carLivery=loLivery;recalledCar.carType=TrainCarType.LocoSteamHeavy;
            TrainCar result=null;Exception error=null;int idsBefore=unreservedIds;
            try{result=(TrainCar)Invoke(typeof(CarSpawner),"BaseSpawn",spawner,recalledCar.gameObject,true,true);}
            catch(Exception ex){error=ex;}
            bool retained=cache.Contains(loLivery);
            var serialized=spawner.GetDeletedUniqueCarData();
            Check(JToken.DeepEquals(raw,saved),"Recall does not mutate original cached JSON: "+mode);
            Check(unreservedIds==idsBefore+1,"Actual recall reaches native ID-unreserve boundary: "+mode);
            if(mode=="legacy")
            {
                Check(error==null&&result==recalledCar&&result.CarGUID==guid,"Native legacy cached recall still returns original identity");
                var savedAgain=result.gameObject.AddComponent<SimCarStateSave>().GetStateSaveData();
                Check(JToken.DeepEquals(savedAgain["RearrangedS282"],selection),"Legacy recalled unique car preserves saved arrangement intent for later servicing");
            }
            var row=new JObject{["case"]="native-cache-recall",["mode"]=mode,["returnedCar"]=result!=null,["error"]=error?.Message,
                ["cacheRetained"]=retained,["nextCacheSerializationContainsCar"]=serialized[loLivery.id]!=null,["inputJsonUnchanged"]=true};loRows.Add(row);
            if(mode!="legacy"&&(error!=null||!retained))loFindings.Add("Native "+mode+" cached recall: "+(error?.Message??"no error")+"; original in-memory cache retained="+retained+".");
            UnityEngine.Object.Destroy(recalledCar.gameObject);recalledCar=null;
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
        // Keep failures visible as compatibility failures, even though the
        // fixture successfully records and diagnoses them.
        var live=world.Values.First(c=>c.carType==TrainCarType.LocoSteamHeavy);var liveGuid=live.CarGUID;
        var liveMeta=Metadata();var trackerCount=Trackers.Count;var deleted=deletes;
        var malformed=Data(Guid.NewGuid().ToString(),36);malformed["simCarState"]["RearrangedS282"]["bodyLength"]["version"]=99;
        Check(!LoadOwned(Save(malformed),liveMeta),"Malformed body profile is refused");
        Check(deletes==deleted&&world.ContainsKey(liveGuid),"Rejected body preflight retains current native cars");
        bool ownershipPreserved=Trackers.Count==trackerCount;
        loRows.Add(new JObject{["case"]="rejected-load-retains-current-ownership",["passed"]=ownershipPreserved,["beforeTrackers"]=trackerCount,["afterTrackers"]=Trackers.Count});
        if(!ownershipPreserved)loFindings.Add("Rejected physical load keeps existing cars but LO's independent Load prefix clears their live ownership list.");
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
        if(!historicalLoaded)loFindings.Add("Historical unique=true owned physical saves are refused before LO's late validation clears the flag; ordinary current purchases start unique=false.");
        ClearOwnership();RunGarageRecallCases(harmony);
        File.WriteAllText(output,new JObject{["passed"]=true,["complete"]=true,["compatibilityPassed"]=loFindings.Count==0,["checks"]=checks,["patchOrder"]=coreFirst?"core-before-LO":"LO-before-core (matches preserved startup log)",
            ["cases"]=loRows,["findings"]=loFindings,["ownershipAssignments"]=ownershipAssignments,
            ["scope"]="Actual installed LO1.7.0 and core3.0.7.2 DLL methods with real Harmony/native CarsSaveManager.Load/RestoreCarState/SimCarStateSave, actual LO top-level save prefix, native boiler, synthetic physical recipes and constructed car/connection rigs. Also actual native BaseSpawn cached unique recall; pool/ID registration boundaries controlled. CCL lookup, inactive Awake timing, prices, debt/economy and world spawning/placement are explicit fixture boundaries. No DV gameplay, radio transaction UI, rail teleport physics or native debt lifecycle acceptance."}.ToString());
    }
}
