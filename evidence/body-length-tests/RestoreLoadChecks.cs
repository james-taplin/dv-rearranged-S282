using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;
using DV.Utils;
using DV.ThingTypes;
using DV.Simulation.Brake;

public static partial class BodyRestoreProbe
{
    static readonly Dictionary<string,TrainCar> world=new Dictionary<string,TrainCar>();
    static readonly Dictionary<Coupler,Coupler> links=new Dictionary<Coupler,Coupler>();
    static readonly Dictionary<TrainCar,List<object>> snapshots=new Dictionary<TrainCar,List<object>>();
    static readonly Dictionary<int,object> descriptors=new Dictionary<int,object>();
    static readonly Dictionary<string,JObject> wanted=new Dictionary<string,JObject>();
    static readonly List<TrainCar> cars=new List<TrainCar>();
    static readonly int[] ids={36,0,34,10,39,46};
    static string failingCommit,missingRestore,brokenBaseline,failingPresentation;
    static int deletes,connections,brakes,presentations,instantiations,joints;
    static TrainCar pooled;
    static Type T(string name)=>core.GetType("RearrangedS282."+name,true);
    static object Invoke(Type type,string name,object target,params object[] args)
    {try{return type.GetMethod(name,Flags).Invoke(target,args);}catch(TargetInvocationException ex){throw ex.InnerException;}}
    static object Call(string type,string name,params object[] args)=>Invoke(T(type),name,null,args);
    static object Owner(TrainCar car)=>car.GetComponent(T("BodyLengthRestoration"));
    static object Construct(Type type,params object[] args)
    {try{return Activator.CreateInstance(type,Flags,null,args,null);}catch(TargetInvocationException ex){throw ex.InnerException;}}
    static object Snapshot(TrainCar car)=>Construct(core.GetType("RearrangedS282.WheelRearranger+GeometryState",true),car);
    static void RestoreSnapshot(object snapshot)=>Invoke(snapshot.GetType(),"Restore",snapshot);
    static void ExpectFailure(Action action,string message)
    {bool failed=false;try{action();}catch(Exception){failed=true;}Check(failed,message);}
    static Component Singleton(Type type,Type baseType=null)
    {
        var go=new GameObject("[body load world boundary] "+type.Name);go.SetActive(false);
        var component=go.AddComponent(type);
        typeof(SingletonBehaviour<>).MakeGenericType(baseType??type).GetField("_instance",Flags).SetValue(null,component);
        return component;
    }
    static void Patch(Harmony h,MethodBase method,string prefix=null,string postfix=null)
    {Check(method!=null,"Fixture native method exists");h.Patch(method,prefix:prefix==null?null:new HarmonyMethod(typeof(BodyRestoreProbe).GetMethod(prefix,Flags)),postfix:postfix==null?null:new HarmonyMethod(typeof(BodyRestoreProbe).GetMethod(postfix,Flags)));}
    static bool Canonical(TrainCar car,ref bool __result)
    {__result=car!=null&&car.name.StartsWith("[body restore fixture]",StringComparison.Ordinal);return false;}
    static bool SkipCoroutine()=>false;
    static bool SkipBrakes(){brakes++;return false;}
    static bool Lookup(string __0,ref TrainCar __result){world.TryGetValue(__0,out __result);return false;}
    static void Detach(TrainCar car)
    {
        foreach(var coupler in car.couplers)
        {
            if(coupler.rigidCJ!=null)UnityEngine.Object.DestroyImmediate(coupler.rigidCJ);
            coupler.rigidCJ=null;coupler.coupledTo=null;coupler.hoseAndCock.connectedTo=null;
        }
    }
    static bool DeleteWorld()
    {
        deletes++;
        foreach(var car in cars.ToArray())
        {
            Detach(car);
            var pool=T("ConventionalSpawn").GetNestedType("ReturningToPool",Flags);
            Check((bool)Invoke(pool,"Prefix",null,car),"Actual mod pool hook permits detached cleanup");
            UnityEngine.Object.Destroy(car.gameObject);
        }
        cars.Clear();world.Clear();links.Clear();snapshots.Clear();return false;
    }
    static void VerifyCommitted(TrainCar car)
    {
        var payload=wanted[car.CarGUID]["simCarState"]?["RearrangedS282"] as JObject;
        if(payload?["bodyLength"]==null||resetToNative.Contains(car.CarGUID)){Near(car.InterCouplerDistance,14,"Legacy dimensions retained");return;}
        var owner=Owner(car);Check(owner!=null,"All physical endpoints ready before first saved connection");
        Invoke(owner.GetType(),"AssertCommitted",owner);
        Check((bool)Get(owner,"Committed"),"Applied physical recipe committed");
        int id=(int)payload["arrangement"];float delta=Delta(id);
        Near(car.InterCouplerDistance,14+delta,"Early native coupling distance");
        Near(car.logicCar.length,14+delta,"Early native logic length");
        Near(car.Bounds.size.z,14+delta,"Early native collision bounds");
    }
    static readonly HashSet<string> resetToNative=new HashSet<string>();
    static void CheckNative(string guid,string why)
    {
        Check(world.TryGetValue(guid,out var car),"The reset loco still exists: "+why);
        CheckNativeCar(car,why);
    }
    static int failingInstantiations;
    // The vehicle exchange deletes the old locomotive first, so every step of its way back must work.
    static void CheckExchangeRecovery()
    {
        for(int failures=0;failures<=4;failures++)
        {
            string guid=Guid.NewGuid().ToString();var record=Data(guid,36);Save(record);var raw=record.DeepClone();
            foreach(var old in cars.ToArray())UnityEngine.Object.Destroy(old.gameObject);cars.Clear();world.Clear();
            int before=instantiations;failingInstantiations=failures;
            Exception error=null;TrainCar made=null;
            try{made=(TrainCar)Call("TankExchange","Recreate",record,"rig");}catch(Exception ex){error=ex;}
            finally{failingInstantiations=0;}
            Check(instantiations==before+Math.Min(failures+1,4),"Exchange recovery stops at the first success: "+failures);
            Check(JToken.DeepEquals(raw,record),"Exchange recovery leaves its saved record unchanged: "+failures);
            Check(!(bool)T("BodyLengthLoad").GetProperty("Restoring",Flags).GetValue(null),"Exchange recovery leaves no restoration open: "+failures);
            if(failures==4){Check(error!=null&&made==null,"Exchange recovery reports a complete failure");continue;}
            Check(error==null&&made!=null&&made.CarGUID==guid,"The exchanged locomotive always comes back: "+failures);
            if(failures==0)VerifyCommitted(made);
            else
            {
                var owner=Owner(made);Check(owner==null||!(bool)Get(owner,"Committed"),"A recovered locomotive has the native body: "+failures);
                Near(made.InterCouplerDistance,14,"A recovered locomotive has the native coupling distance: "+failures);
            }
        }
    }
    static void CheckNativeCar(TrainCar car,string why)
    {
        Near(car.InterCouplerDistance,14,"Reset loco has the native coupling distance: "+why);
        Near(car.logicCar.length,14,"Reset loco has the native logic length: "+why);
        Near(car.Bounds.size.z,14,"Reset loco has the native bounds: "+why);
        var owner=Owner(car);Check(owner==null||!(bool)Get(owner,"Committed"),"Reset loco holds no converted body: "+why);
        var saved=(JObject)Call("BodyLengthRestoration","SaveApplied",car,
            (JObject)Invoke(T("ConventionalArrangementState"),"SavePayload",Get(car.GetComponent(T("ConventionalSpawn")),"state")));
        Check((int)saved["arrangement"]==10&&saved["bodyLength"]==null&&saved["bodyMass"]==null,"Reset loco saves as a native 2-8-2: "+why);
    }
    static void BeforeConnection(JObject carData)
    {
        connections++;
        foreach(var car in cars)VerifyCommitted(car); // The neighbour may be first.
    }
    static bool InitConnection(Coupler __instance,ChainCouplerInteraction.State savedState)
    {
        __instance.state=savedState;
        if(savedState==ChainCouplerInteraction.State.Parked||!links.TryGetValue(__instance,out var other))return false;
        foreach(var car in cars)VerifyCommitted(car);
        if(__instance.IsCoupled())return false;
        __instance.coupledTo=other;other.coupledTo=__instance;
        foreach(var c in new[]{__instance,other})
        {
            // The native joint constructor, not an emulated anchor calculation.
            typeof(Coupler).GetMethod("CreateRigidJoint",Flags).Invoke(c,null);joints++;
            var expected=c.train.transform.InverseTransformPoint(c.transform.position-c.transform.forward*.1f);
            Check((c.rigidCJ.anchor-expected).sqrMagnitude<1e-8f,"Native chain joint captured final local anchor");
            var connected=c.coupledTo.train.transform.InverseTransformPoint(c.coupledTo.transform.position-c.coupledTo.transform.forward*.1f);
            Check((c.rigidCJ.connectedAnchor-connected).sqrMagnitude<1e-8f,"Native chain joint captured final neighbour anchor");
        }
        return false;
    }
    static void FailPublish(object __instance)
    {var car=(TrainCar)Get(__instance,"car");if(car.CarGUID==failingCommit)throw new InvalidOperationException("Injected native dimension commit failure");}
    static bool SkipRestore(TrainCar car,ref bool __result)
    {if(car?.CarGUID!=missingRestore)return true;__result=true;return false;}
    static bool Instantiate(JObject carData,ref TrainCar __result)
    {
        instantiations++;
        if(failingInstantiations>0){failingInstantiations--;throw new InvalidOperationException("Injected native spawn failure");}
        string guid=(string)carData["carGuid"];
        var car=pooled??Rig(guid);pooled=null;
        if(car.CarGUID!=guid)
        {
            var replacement=Rig(guid);car.logicCar=replacement.logicCar;UnityEngine.Object.Destroy(replacement.gameObject);
        }
        car.transform.position=new Vector3(0,0,(float?)carData["fixtureZ"]??0f);
        var brake=car.GetComponent<BrakeSystem>()??car.gameObject.AddComponent<BrakeSystem>();Set(car,"brakeSystem",brake);
        // A bare BrakeSystem defaults to a handbrake. The stock S282 prefab has none.
        if((int?)carData["simCarState"]?["RearrangedS282"]?["arrangement"]==59)brake.hasHandbrake=false;
        Set(car.couplers[0],"_hoseAndCock",brake.Front);Set(car.couplers[1],"_hoseAndCock",brake.Rear);
        snapshots[car]=new List<object>{Snapshot(car)};
        if(guid==brokenBaseline)car.transform.Find("[colliders]/[collision]").GetComponent<BoxCollider>().center+=Vector3.up;
        world.Add(guid,car);cars.Add(car);
        foreach(var existing in cars)
        {
            string front=(string)wanted[existing.CarGUID]["frontPeer"],rear=(string)wanted[existing.CarGUID]["rearPeer"];
            if(front!=null&&world.TryGetValue(front,out var f)){links[existing.frontCoupler]=f.rearCoupler;links[f.rearCoupler]=existing.frontCoupler;}
            if(rear!=null&&world.TryGetValue(rear,out var r)){links[existing.rearCoupler]=r.frontCoupler;links[r.frontCoupler]=existing.rearCoupler;}
        }
        RestoreNative(car,carData["simCarState"] as JObject);
        snapshots[car].Add(Snapshot(car));
        __result=car;return false;
    }
    static float Delta(int id)=>id==59?.30f:id==36?-1.7f:id==0||id==34?-.85f:id==10?0f:1.75f;
    static object Recipe(int id,int revision=1)
    {
        var template=Rig("template-"+id+"-"+revision);
        var boxType=T("BodyLengthBox");var boxes=Array.CreateInstance(boxType,1);float delta=Delta(id);
        boxes.SetValue(Construct(boxType,"[colliders]/[collision]",new Vector3(0,2,5),new Vector3(3,4,14),
            new Vector3(0,2,5-delta/2),new Vector3(3,4,14+delta)),0);
        Action<TrainCar> present=car=>{
            foreach(var snap in snapshots[car])RestoreSnapshot(snap);
            if(car.CarGUID==failingPresentation)throw new InvalidOperationException("Injected deferred presentation failure");
            presentations++;
        };
        return Construct(T("BodyLengthRecipe"),"fixture-"+id,id,revision,template.gameObject,delta,
            new Vector3(0,1,12),new Vector3(0,1,-2),boxes,present);
    }
    static JObject Data(string guid,int id,bool physical=true,string front=null,string rear=null)
    {
        var arrangement=new JObject{["version"]=1,["arrangement"]=id};
        if(physical)arrangement["bodyLength"]=(JObject)Invoke(T("BodyLengthRecipe"),"Save",descriptors[id]);
        return new JObject{["id"]="rig-"+guid,["carGuid"]=guid,["type"]=(int)TrainCarType.LocoSteamHeavy,
            ["simCarState"]=new JObject{["RearrangedS282"]=arrangement},["frontPeer"]=front,["rearPeer"]=rear,
            ["couplerStateF"]=(int)(front==null?ChainCouplerInteraction.State.Parked:ChainCouplerInteraction.State.Attached_Loose),
            ["couplerStateR"]=(int)(rear==null?ChainCouplerInteraction.State.Parked:ChainCouplerInteraction.State.Attached_Loose),
            ["airHoseF"]=front!=null,["airHoseR"]=rear!=null,["airCockF"]=false,["airCockR"]=false};
    }
    static JObject Save(params JObject[] data)
    {wanted.Clear();foreach(var car in data)wanted.Add((string)car["carGuid"],car);return new JObject{["trackHash"]="body-fixture",["carsData"]=new JArray(data)};}
    static bool Load(JObject save)=>CarsSaveManager.Load(save);
    static JObject AppliedSave(TrainCar car,int intended=10)=>
        (JObject)Call("BodyLengthRestoration","SaveApplied",car,new JObject{["version"]=1,["arrangement"]=intended});
    static void Complete(TrainCar car,int id)=>Call("BodyLengthRestoration","CompletePresentation",car,id);
    static partial void RunRestorationChecks(Harmony harmony)
    {
        var main=T("Main");var logger=main.GetProperty("Logger",Flags);
        logger.GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(logger.PropertyType,new object[]{"BodyRestoreFixture"})});
        main.GetProperty("settings",Flags).GetSetMethod(true).Invoke(null,new[]{Activator.CreateInstance(T("Settings"))});
        var registry=Singleton(typeof(RailTrackRegistry),typeof(RailTrackRegistryBase));Set(registry,"_tracksHash","body-fixture");Set(registry,"_orderedRailtracks",Array.Empty<RailTrack>());
        var spawner=Singleton(typeof(CarSpawner));Set(spawner,"allCars",cars);
        Singleton(typeof(TrainCarRegistry));Singleton(typeof(CoroutineManager));
        Patch(harmony,T("S282Target").GetMethod("IsCanonical",Flags),"Canonical");
        Patch(harmony,T("S282Target").GetMethod("IsNormal",Flags),"Canonical");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("DeleteAllExistingCars",Flags),"DeleteWorld");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("InstantiateCarFromSavegame",Flags),"Instantiate");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("RestoreCarConnections",Flags),"BeforeConnection");
        Patch(harmony,typeof(CarsSaveManager).GetMethod("SetBrakesOnSpawn",Flags),"SkipBrakes");
        Patch(harmony,typeof(TrainCarRegistry).GetMethod("GetTrainCarByCarGuid",Flags),"Lookup");
        Patch(harmony,typeof(Coupler).GetMethod("InitFromSave",Flags),"InitConnection");
        Patch(harmony,typeof(CoroutineManager).GetMethod("Run",Flags),"SkipCoroutine");
        Patch(harmony,T("BodyLengthDimensions").GetMethod("ApplyArrangement",Flags),"FailPublish");
        Patch(harmony,T("BodyLengthLoad").GetMethod("RestoreEarly",Flags),"SkipRestore");
        Call("ConventionalSpawn","RegisterPatches",harmony);
        var catalog=(IDictionary)T("BodyLengthRecipe").GetField("recipes",Flags).GetValue(null);
        foreach(int id in ids){var recipe=Recipe(id);catalog.Add("fixture-"+id,recipe);descriptors.Add(id,recipe);}

        foreach(int id in ids)foreach(bool neighbourFirst in new[]{false,true})
        {
            string a=Guid.NewGuid().ToString(),b=Guid.NewGuid().ToString(),c=Guid.NewGuid().ToString();
            var aa=Data(a,id,true,b,c);var bb=Data(b,id,true,null,a);var cc=Data(c,id,false,a,null);
            bb["fixtureZ"]=14+Delta(id)+.2f;cc["fixtureZ"]=-14.2f-Delta(id);
            var save=neighbourFirst?Save(bb,cc,aa):Save(aa,bb,cc);
            int before=connections;
            Check(Load(save),"Native load succeeds: "+id+" neighbour-first="+neighbourFirst);
            Check(connections-before==3,"All three native connection passes completed");
            foreach(string guid in new[]{a,b})
            {
                var car=world[guid];var identity=car.logicCar;var owner=Owner(car);
                Check(!(bool)Get(owner,"PresentationComplete"),"Physical commit precedes delayed completion");
                foreach(var snapshot in snapshots[car])RestoreSnapshot(snapshot);
                VerifyCommitted(car);
                var anchor=car.FrontCouplerAnchor.localPosition;var rear=car.RearCouplerAnchor.localPosition;
                var bounds=car.Bounds;var chain=car.frontCoupler.rigidCJ;var rearChain=car.rearCoupler.rigidCJ;
                if(id==36&&!neighbourFirst)
                {
                    var joint=car.couplers.Select(c=>c.rigidCJ).First(j=>j!=null);var previous=joint.connectedAnchor;
                    var connectedSnapshot=Snapshot(car);joint.connectedAnchor=previous+Vector3.right*.01f;
                    RestoreSnapshot(connectedSnapshot);
                    Check(joint.connectedAnchor==previous+Vector3.right*.01f,"Wheel snapshot preserves current native connected-joint anchor");
                    joint.connectedAnchor=previous;
                }
                int p=presentations;Complete(car,id);Complete(car,id);
                Check(presentations==p+1,"Deferred presentation completes once");
                Check(car.FrontCouplerAnchor.localPosition==anchor&&car.RearCouplerAnchor.localPosition==rear,"Deferred completion never moves connected anchors");
                Check(ReferenceEquals(car.logicCar,identity)&&car.Bounds.Equals(bounds),"Deferred completion keeps identity and native dimensions");
                Check(car.frontCoupler.rigidCJ==chain&&car.rearCoupler.rigidCJ==rearChain,"Deferred completion keeps native chain joints");
                VerifyCommitted(car);
                var applied=AppliedSave(car);
                Check((int)applied["arrangement"]==id&&(int)applied["bodyLength"]["revision"]==1,"Save records applied recipe rather than other intended arrangement");
            }
            var loco=world[a];
            Check(loco.frontCoupler.hoseAndCock.IsHoseConnected&&loco.rearCoupler.hoseAndCock.IsHoseConnected,"Both native air hoses restored at final couplers");
            Check(loco.frontCoupler.IsCoupled()&&loco.rearCoupler.IsCoupled(),"Both native chains restored");
            observations.Add("Native load: "+id+", neighbour first="+neighbourFirst+", both physical endpoints ready before every connection");
        }

        if(core.GetType("RearrangedS282.TankExchange")!=null)
        {
            var tankRecipe=Recipe(59);
            catalog.Add("fixture-59",tankRecipe);descriptors.Add(59,tankRecipe);
            string guid=Guid.NewGuid().ToString();
            var entry=Data(guid,59);
            entry["customcar"]="RearrangedS282_TankEngine";
            var amounts=new JObject{["water"]=7432f,["coal"]=1750f};
            entry["simCarState"]["RearrangedS282"]["tankSupplies"]=amounts;
            resetToNative.Add(guid);
            Check(Load(Save(entry)),"Tank save without a prepared CCL vehicle loads");
            CheckNative(guid,"CCL unavailable");
            var stores=world[guid].GetComponent(T("TankSupplies"));
            var held=new JObject();
            Invoke(T("TankSupplies"),"Save",stores,held);
            Check((float)held["tankSupplies"]["water"]==7432f && (float)held["tankSupplies"]["coal"]==1750f &&
                !(bool)Get(stores,"active"),"Stock fallback preserves inactive quantities");
            Check(!world[guid].brakeSystem.hasHandbrake && world[guid].GetComponent(T("TankHandbrake"))==null,"Stock fallback does not acquire a tank brake");
            observations.Add("Saved ID59 with physical recipe and no CCL vehicle restored as stock with dormant reserves");
        }

        // James, 28 Dec 2026: a loco whose body cannot be restored loads as the native 2-8-2. It never
        // costs the world, its neighbours or the raw save data.
        int d=deletes;
        var bad=Data(Guid.NewGuid().ToString(),36);bad["simCarState"]["RearrangedS282"]["bodyLength"]["version"]=99;
        var invalid=Save(bad);var original=invalid.DeepClone();resetToNative.Add((string)bad["carGuid"]);
        Check(Load(invalid)&&deletes==d+1,"Unknown recipe no longer refuses the world");
        CheckNative((string)bad["carGuid"],"unknown recipe");
        Check(JToken.DeepEquals(invalid,original),"Unknown physical save payload retained verbatim");
        foreach(string failure in new[]{"revision","id","type"})
        {
            var profile=Data(Guid.NewGuid().ToString(),10,false);
            var selection=(JObject)profile["simCarState"]["RearrangedS282"];
            selection["bodyMass"]=new JObject{["revision"]=failure=="revision"?99:1,["arrangement"]=failure=="id"?5:10};
            if(failure=="type")profile["type"]=(int)TrainCarType.Tender;
            Check(Load(Save(profile)),"Invalid mass-only profile still loads the world: "+failure);
            CheckNative((string)profile["carGuid"],"mass "+failure);
            Check(world[(string)profile["carGuid"]].GetComponent(T("BodyMassPhysics"))==null,"Invalid mass profile is not enabled: "+failure);
        }
        // The saved neighbour stands where the converted rear coupler was: 2.485 m back on the tank engines, 2 m nearer on the 2-2-2.
        foreach(var (id,expected) in new[]{(36,-2f),(59,2.485f),(60,2.485f)})
        {
            var car=Rig(Guid.NewGuid().ToString());
            var args=new object[]{car,new JObject{["arrangement"]=id,["bodyLength"]=new JObject{["version"]=99}},null,null,null};
            T("BodyLengthNativeReset").GetMethod("Apply",Flags).Invoke(null,args);
            Check((bool)args[4],"Reset completes: "+id);Near((float)args[3],expected,"Reset reports the saved coupler offset: "+id);
            UnityEngine.Object.Destroy(car.gameObject);
        }
        var incompatible=Data(Guid.NewGuid().ToString(),36);resetToNative.Add((string)incompatible["carGuid"]);var template=(GameObject)Get(descriptors[36],"StockTemplate");
        var templateBox=template.transform.Find("[colliders]/[collision]").GetComponent<BoxCollider>();var oldCenter=templateBox.center;
        templateBox.center+=Vector3.up;
        Check(Load(Save(incompatible)),"Native template incompatibility still loads the world");
        CheckNative((string)incompatible["carGuid"],"template");
        templateBox.center=oldCenter;

        foreach(string mode in new[]{"commit","missing","baseline"})foreach(bool neighbourFirst in new[]{false,true})
        {
            string a=Guid.NewGuid().ToString(),b=Guid.NewGuid().ToString();
            failingCommit=mode=="commit"?a:null;missingRestore=mode=="missing"?a:null;brokenBaseline=mode=="baseline"?a:null;
            var aa=Data(a,36,true,b,null);var bb=Data(b,36,true,null,a);
            var save=neighbourFirst?Save(bb,aa):Save(aa,bb);int before=connections;int brakeBefore=brakes;d=deletes;
            var raw=save.DeepClone();resetToNative.Add(a);
            Check(Load(save),"One failed body no longer fails the load: "+mode);
            Check(connections==before+2&&brakes>brakeBefore,"Every saved connection and the post-load continuation still run: "+mode);
            Check(cars.Count==2&&deletes==d+1,"Only the old world is deleted: "+mode);
            Check(((string)T("BodyLengthLoad").GetProperty("LastError",Flags).GetValue(null))?.Contains("rig-"+a)==true,"The reset loco is named: "+mode);
            Check(JToken.DeepEquals(save,raw),"Saved data is unchanged by the reset: "+mode);
            CheckNative(a,mode);
            VerifyCommitted(world[b]);
            Check((int)AppliedSave(world[b])["bodyLength"]["revision"]==1,"The neighbour keeps its converted body: "+mode);
        }
        failingCommit=missingRestore=brokenBaseline=null;

        CheckExchangeRecovery();

        // Unique-car recall and multiplayer replicas stay strict: refused, stored record untouched.
        var strict=Data(Guid.NewGuid().ToString(),36);strict["simCarState"]["RearrangedS282"]["bodyLength"]["version"]=99;
        var single=T("BodyLengthLoad").GetNestedType("SingleRestore",Flags);
        ExpectFailure(()=>Construct(single,strict),"Single-car restoration still refuses unknown body data");
        Check(!(bool)T("BodyLengthLoad").GetProperty("Restoring",Flags).GetValue(null),"A refused single restoration leaves no batch open");
        {
            string s=Guid.NewGuid().ToString();var record=Data(s,36);var batch=(IDisposable)Construct(single,record);
            var car=Rig(s);failingCommit=s;bool ok=true;
            try{ok=(bool)Call("BodyLengthLoad","RestoreEarly",car,(JObject)record["simCarState"]["RearrangedS282"]);}catch(Exception){ok=false;}
            Check(!ok,"Single-car restoration still reports a failed body");
            ExpectFailure(()=>Invoke(single,"Verify",batch),"Single-car restoration still fails its final check");
            failingCommit=null;batch.Dispose();UnityEngine.Object.Destroy(car.gameObject);
        }

        var massOnly=Data(Guid.NewGuid().ToString(),10,false);
        var massSelection=(JObject)massOnly["simCarState"]["RearrangedS282"];
        massSelection["bodyMass"]=new JObject{["revision"]=1,["arrangement"]=10};
        Check(Load(Save(massOnly)),"Native mass-only save path loads without a deforming body recipe");
        var massCar=world[(string)massOnly["carGuid"]];
        Check((bool)Get(massCar.GetComponent(T("BodyMassPhysics")),"Enabled"),"Actual early restore hook enables selected mass model");
        Check(Owner(massCar)==null,"Mass-only profile does not invent a physical body recipe");
        ExpectFailure(()=>Call("BodyLengthLoad","RequireProfileBatch",massCar,massSelection),"Standalone mass restoration refuses outside preflighted world batch");

        // Legacy dimensions and ordinary arrangement persistence remain native.
        foreach(int id in ids)
        {
            string guid=Guid.NewGuid().ToString();Check(Load(Save(Data(guid,id,false))),"Legacy load: "+id);
            var car=world[guid];Check(Owner(car)==null,"Missing length payload never opts into a recipe");
            Near(car.InterCouplerDistance,14,"Legacy anchor distance");Near(car.logicCar.length,14,"Legacy logic length");
            Check(AppliedSave(car,id)["bodyLength"]==null,"Legacy save has no physical length payload");
        }
        var state=Construct(T("ConventionalArrangementState"));
        var future=new JObject{["version"]=1,["arrangement"]=36,["bodyLength"]=new JObject{["version"]=89,["opaque"]=new JArray(1,2,3)}};
        Invoke(state.GetType(),"LoadPayload",state,future);
        Check(JToken.DeepEquals(((JObject)Invoke(state.GetType(),"SavePayload",state))["bodyLength"],future["bodyLength"]),"Unknown physical sub-payload round-trips intact in arrangement state");

        // Exercise the shipped decorators, not only the arrangement-state helper.
        // Unknown data uses native stock fallback with absent or dormant owners.
        var fallback=Rig(Guid.NewGuid().ToString());
        foreach(bool dormantOwners in new[]{false,true})
        {
            if(dormantOwners)
            {
                fallback.gameObject.AddComponent(T("BodyLengthRestoration"));
                fallback.gameObject.AddComponent(T("BodyBoilerPhysics"));
                fallback.gameObject.AddComponent(T("BodyMassPhysics"));
            }
            foreach(var payload in new JToken[]{new JValue("future"),new JArray(1,2),JValue.CreateNull(),new JObject{["version"]=999,["arrangement"]=10}})
            {
                Check(!(bool)Invoke(state.GetType(),"LoadPayload",state,payload),"Unknown token selects preserved fallback: "+payload.Type);
                var saved=(JToken)Invoke(state.GetType(),"SavePayload",state);
                saved=(JToken)Call("BodyLengthRestoration","SaveApplied",fallback,saved);
                saved=(JToken)Call("BodyBoilerPhysics","Save",fallback,saved);
                saved=(JToken)Call("BodyMassPhysics","Save",fallback,saved);
                Check(JToken.DeepEquals(payload,saved),"Complete save decorator chain retains "+payload.Type+"; dormant owners="+dormantOwners);
            }
        }
        UnityEngine.Object.Destroy(fallback.gameObject);

        string first=Guid.NewGuid().ToString();Check(Load(Save(Data(first,36))),"Lifecycle initial load");
        var reused=world[first];var oldLogic=reused.logicCar;Detach(reused);
        var poolHook=T("ConventionalSpawn").GetNestedType("ReturningToPool",Flags);
        Check((bool)Invoke(poolHook,"Prefix",null,reused),"Actual pool reset succeeds");
        Near(reused.InterCouplerDistance,14,"Pool restores true stock physical baseline");
        Check(!(bool)Get(Owner(reused),"Committed"),"Pool clears applied recipe");
        cars.Remove(reused);world.Remove(first);pooled=reused;
        string second=Guid.NewGuid().ToString();Check(Load(Save(Data(second,36))),"Pooled object receives new identity and recipe");
        Check(ReferenceEquals(world[second],reused)&&!ReferenceEquals(reused.logicCar,oldLogic),"Native object reused with a different logic identity");
        VerifyCommitted(reused);
        Check((int)AppliedSave(reused)["bodyLength"]["revision"]==1,"New identity owns its applied recipe");
        // Delayed failure runs the actual wheel snapshots without changing the
        // early physical commit, even when presentation cannot finish.
        failingPresentation=second;ExpectFailure(()=>Complete(reused,36),"Deferred presentation failure surfaced");
        VerifyCommitted(reused);Check(!(bool)Get(Owner(reused),"PresentationComplete"),"Failed presentation remains pending");failingPresentation=null;
        var source=new JObject{["version"]=1,["arrangement"]=36,["bodyLength"]=new JObject{["version"]=1,["recipe"]="fixture-36",["revision"]=99}};
        Check((int)((JObject)Call("BodyLengthRestoration","SaveApplied",reused,source))["bodyLength"]["revision"]==1,"Failed/intended future recipe does not replace applied save revision");
        // Separate stock restoration is uncoupled and cannot let an old wheel
        // snapshot reintroduce the early applied length afterwards.
        Invoke(Owner(reused).GetType(),"RestoreStock",Owner(reused));
        foreach(var snapshot in snapshots[reused])RestoreSnapshot(snapshot);
        Near(reused.InterCouplerDistance,14,"Stock restoration does not regain resized length from wheel snapshots");
        Check(((JObject)Call("BodyLengthRestoration","SaveApplied",reused,source))["bodyLength"]==null,"Stock save removes retired physical recipe");
        Check(ids.SequenceEqual(new[]{36,0,34,10,39,46}),"Only six requested arrangement IDs exercised");
        observations.Add("221-check dimension baseline retained; early load, ordering, chains/hoses, deferred snapshots, failure policy, legacy and lifecycle exercised on actual DLL.");
        DeleteWorld();
    }
}
