using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using HarmonyLib;
using DV.Simulation.Cars;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static partial class BodyRecipeProbe
{
    static bool EmptyCargo(ref DV.ThingTypes.CargoType __result){__result=DV.ThingTypes.CargoType.None;return false;}
    static bool NoJointSetup()=>false;
    static void AddNativeMovingGeometry(TrainCar car)
    {
        // The older body fixture deliberately omitted moving MeshFilters.
        // Populate their exact native export for mass coverage, without
        // claiming that this constructs the game's animator/simulation rig.
        foreach(JObject n in data["nodes"])
        {
            var part=car.transform.Find((string)n["path"]);
            if(part==null||part.GetComponent<MeshFilter>()!=null)continue;
            var raw=n["parts"].SingleOrDefault(p=>(string)p["type"]=="MeshFilter");
            if(raw==null)continue;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=Native((string)raw["mesh"]);
            part.gameObject.AddComponent<MeshRenderer>();
        }
    }
    static Boiler AddSimulation(TrainCar car)
    {
        var sim=car.gameObject.AddComponent<SimController>();Set(car,"_simController",(sim,true));
        var definition=car.gameObject.AddComponent<BoilerDefinition>();definition.ID="boiler";
        definition.diameter=1.7f;definition.length=8.8f;definition.capacityMultiplier=.85f;definition.thermalInsulance=.04f;
        definition.spawnPressure=1;definition.spawnWaterLevel=13000;definition.safetyValveOpeningPressure=15;definition.safetyValveClosingPressure=14.8f;
        definition.safetyValveSlop=.1f;definition.maxSafetyValveVentRate=5;definition.crownSheetNormalizedWaterLevel=.6f;
        definition.crownSheetTempSmoothTime=60;definition.crownSheetOverheatTemp=600;definition.minimumExplosionPressure=5;
        definition.explosionPressureThreshold=AnimationCurve.Linear(0,1,1,2);
        var graph=car.gameObject.AddComponent<SimConnectionDefinition>();graph.executionOrder=new[]{definition};
        graph.connections=Array.Empty<Connection>();graph.portReferenceConnections=Array.Empty<PortReferenceConnection>();
        sim.connectionsDefinition=graph;sim.simFlow=new SimulationFlow(graph,new SimGameParams(false,false,false,1,1));
        return (Boiler)sim.simFlow.OrderedSimComps.Single();
    }
    static void AddMassController(TrainCar car)
    {
        car.carType=DV.ThingTypes.TrainCarType.LocoSteamHeavy;
        var bogies=new List<Bogie>();
        foreach(float z in new[]{3f,9f})
        {
            var go=Child(car.transform,"[physics fixture bogie]");go.localPosition=Vector3.forward*z;
            var b=go.gameObject.AddComponent<Bogie>();
            // Inactive fixture roots have no live world-centre cache. Use
            // standalone native rigidbodies for this explicit mass boundary.
            b.rb=new GameObject("[mass fixture native bogie body]").AddComponent<Rigidbody>();
            b.rb.isKinematic=true;b.rb.position=go.position;b.rb.centerOfMass=Vector3.zero;
            Set(b,"axles",new[]{new Bogie.AxleInfo(Child(go,"[axle]"))});bogies.Add(b);
        }
        Set(car,"_bogies",bogies.ToArray());Set(car,"numberOfAxles",2);
        var mass=(TrainMassController)FormatterServices.GetUninitializedObject(typeof(TrainMassController));
        Set(mass,"car",car);Set(mass,"CarMass",111000f);Set(mass,"TotalMass",111000f);car.massController=mass;
        car.rb.centerOfMass=new Vector3(0,2,6);mass.UpdateTrainCarMass();
    }
    static void Refuse(Action action,string label)
    {bool refused=false;try{action();}catch(Exception){refused=true;}Check(refused,label);}
    static readonly float[] FleetDelta={-1,-1,-.5f,-1,-.5f,0,-.5f,0,.5f,-.5f,0,.5f,0,.5f,1,0,.5f,1,.5f,1,1.5f,1,1,1.5f,1,1.5f,1.5f,2,2,2,2,0,1,0,-1,-1,-2,1,0,2,0,2,1.5f,2,-.5f,.5f,2,1,1,-.5f,2};
    static IEnumerator RunFleetPhysicsCases(GameObject template,Harmony harmony,JArray rows,bool massOnly=false)
    {
        harmony.Patch(T("S282Target").GetMethod("IsNormal",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Canonical",F)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(TrainCar),"LoadedCargo"),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("EmptyCargo",F)));
        harmony.Patch(AccessTools.Method(typeof(Bogie),"SetupJointSettings"),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("NoJointSetup",F)));
        if(massOnly){rows.Merge(RunMassCases(template));yield break;}
        float stockVolume=Mathf.PI*.85f*.85f*8.8f*.85f*1000;
        foreach(int id in Enumerable.Range(0,51))
        {
            Mark("physics "+id);
            float delta=FleetDelta[id],pilot=new[]{6,7,8,18,19,20,27}.Contains(id)?-.47f:0;
            Near((float)Call("BodyPhysicsProfile","Delta",id),delta,"Approved fleet delta "+id);
            Near((float)Call("BodyPhysicsProfile","PilotOffset",id),pilot,"Existing pilot offset "+id);
            var car=Rig(template);var boiler=AddSimulation(car);var definition=car.GetComponent<BoilerDefinition>();
            float diameter=id==36?1.3f:1.7f;
            float expected=Mathf.PI*diameter*diameter*.25f*(8.8f+delta)*.85f*1000f;
            boiler.SetSaveStateData(new JObject{["pressure"]=8f,["waterLevelNormalized"]=.72f});
            var before=(WaterPressureVessel)Get(boiler,"vessel");float mass=before.mass,energy=before.enthalpy;
            var port=boiler.pressureReadOut;var change=Call("BodyBoilerPhysics","Prepare",car,id);
            if(change!=null)
            {
                Call(change.GetType(),"Apply",change);
                var after=(WaterPressureVessel)Get(boiler,"vessel");
                Check(Math.Abs(after.mass-mass*expected/stockVolume)<.01f,"Live conversion scales total water/steam mass "+id);
                Check(Math.Abs(after.enthalpy-energy*expected/stockVolume)<4f,"Live conversion scales stored heat "+id);
                Check(Math.Abs(after.pressure-before.pressure)<.01f&&Math.Abs(after.waterVolume/expected-before.waterVolume/stockVolume)<.0001f,"Live conversion retains pressure/fill "+id);
                Near(boiler.waterMassReadOut.Value,after.mass,"Native water mass readout updated");
                float heat=((Port)Get(boiler,"enthalpyReadOut")).Value,expectedHeat=after.enthalpy*1000f;
                Check(Math.Abs(heat-expectedHeat)<=Math.Max(1f,Math.Abs(expectedHeat)*.000001f),"Native heat readout updated: "+heat+" expected "+expectedHeat);
                Check(ReferenceEquals(port,boiler.pressureReadOut),"All native engine connections retain the same boiler port");
                Check(Math.Abs((float)Get(boiler,"totalVolume")-expected)<.01,"Derived native volume "+id);
                Near(definition.length,8.8f+delta,"Per-instance definition matches live cache");
                Near(definition.diameter,diameter,"Per-instance radial profile matches live cache");
                Near(definition.spawnWaterLevel,13000f*expected/stockVolume,"Repair fill retains baseline fraction");
                var save=boiler.GetSaveStateData();var loaded=new Boiler(definition);loaded.SetSaveStateData(save);
                Check(Math.Abs(((WaterPressureVessel)Get(loaded,"vessel")).mass-after.mass)<.1f,"Native saved water reconstructs with target capacity");
                Call(change.GetType(),"Rollback",change);
                Check(ReferenceEquals(Get(boiler,"vessel"),before),"Rollback restores original native vessel object");
                Near(definition.length,8.8f,"Rollback restores stock definition");
                Near(definition.diameter,1.7f,"Rollback restores stock diameter");
            }
            var recipe=Call("BodyLengthRecipe","Native",id);
            if(delta!=0||pilot!=0)
            {
                Check(recipe!=null,"Fleet physical recipe exists "+id);
                var originals=car.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f,f=>f.sharedMesh);
                var physical=Call("BodyLengthRestoration","RestoreEarly",car,recipe);var layout=Get(recipe,"Layout");
                yield return null;
                var presentation=Call("BodyLengthPresentation","Begin",car,layout);
                Call(T("BodyLengthPresentation"),"Finish",presentation,car,layout);
                Call("BodyLengthRestoration","CompletePresentation",car,id);
                Near(car.InterCouplerDistance,13.56f+delta+pilot,"Fleet physical anchor distance "+id);
                Near(car.FrontCouplerAnchor.localPosition.z,12.225f+pilot,"Fleet pilot retained "+id);
                Call("BodyLengthPresentation","Suspend",car);Call(T("BodyLengthRestoration"),"RestoreStock",physical);
                Near(car.InterCouplerDistance,13.56f,"Fleet stock dimensions restore "+id);
                foreach(var pair in originals)Check(pair.Key.sharedMesh==pair.Value&&pair.Value!=null,"Native shared mesh remains alive after restore "+id);
            }
            rows.Add(new JObject{["id"]=id,["deltaM"]=delta,["pilotM"]=pilot,["boilerLitres"]=expected});
            UnityEngine.Object.DestroyImmediate(car.interior.gameObject);UnityEngine.Object.DestroyImmediate(car.gameObject);
            yield return null;Mark("physics complete "+id);
        }
        Mark("unsafe fill cases");
        var unsafeCar=Rig(template);var unsafeBoiler=AddSimulation(unsafeCar);var originalVessel=Get(unsafeBoiler,"vessel");
        var cold=(WaterPressureVessel)originalVessel;
        foreach(int targetId in new[]{36,46,36,10})
        {
            var normalized=Call("BodyBoilerPhysics","Prepare",unsafeCar,targetId);
            Call(normalized.GetType(),"Apply",normalized);
            var contents=(WaterPressureVessel)Get(unsafeBoiler,"vessel");
            float capacity=(float)Get(unsafeBoiler,"totalVolume");
            Check(Math.Abs(contents.pressure-cold.pressure)<.01f&&Math.Abs(contents.waterVolume/capacity-cold.waterVolume/stockVolume)<.0001f,"Spawn boiler cold normalization/round trip "+targetId);
        }
        Check(Math.Abs(((WaterPressureVessel)Get(unsafeBoiler,"vessel")).mass-cold.mass)<.1f,"Round trip restores original inventory within native precision");
        unsafeBoiler.SetSaveStateData(new JObject{["pressure"]=8f,["waterLevelNormalized"]=.99f});
        Refuse(()=>Call("BodyBoilerPhysics","Prepare",unsafeCar,36),"Already overfilled boiler still refuses");
        unsafeBoiler.SetSaveStateData(new JObject{["pressure"]=8f,["waterLevelNormalized"]=.55f});
        Refuse(()=>Call("BodyBoilerPhysics","Prepare",unsafeCar,39),"Extension refuses exposed crown sheet");
        UnityEngine.Object.DestroyImmediate(unsafeCar.interior.gameObject);UnityEngine.Object.DestroyImmediate(unsafeCar.gameObject);

        Mark("mass start");rows.Merge(RunMassCases(template));Mark("mass complete");
    }
    static JArray RunMassCases(GameObject template)
    {
        var rows=new JArray();
        Debug.Log("Mass fixture: constructing measured moving geometry");
        var massCar=Rig(template);AddNativeMovingGeometry(massCar);AddSimulation(massCar);AddMassController(massCar);
        Debug.Log("Mass fixture: capturing stock ledger");
        var beforeDetails=Call("BodyMassPhysics","Measure",massCar);
        var bolts=GameObject.CreatePrimitive(PrimitiveType.Cube);bolts.name="s282_locomotive_smokebox_door_nuts";
        bolts.transform.SetParent(massCar.transform,false);
        var boltMesh=UnityEngine.Object.Instantiate(bolts.GetComponent<MeshFilter>().sharedMesh);
        boltMesh.name="s282_locomotive_smokebox_door_nuts";
        bolts.GetComponent<MeshFilter>().sharedMesh=boltMesh;boltMesh.UploadMeshData(true);
        var afterDetails=Call("BodyMassPhysics","Measure",massCar);
        Check((float)Get(beforeDetails,"Mass")== (float)Get(afterDetails,"Mass"),"Unreadable door fasteners remain in stock residual without blocking conversion");
        Check((int)Get(beforeDetails,"Parts")== (int)Get(afterDetails,"Parts"),"Fasteners do not duplicate ledger entries");
        boltMesh.name="s282_unknown_required_component";
        Refuse(()=>Call("BodyMassPhysics","Measure",massCar),"Other unknown unreadable components remain protected");
        bolts.SetActive(false);UnityEngine.Object.Destroy(bolts);UnityEngine.Object.Destroy(boltMesh);
        var owner=Call("BodyMassPhysics","For",massCar);Call(owner.GetType(),"Capture",owner,massCar);Call(owner.GetType(),"Enable",owner);
        var stockCentre=massCar.rb.centerOfMass;float baseline=(float)Get(owner,"stockGeometryMass");
        Debug.Log("Mass fixture: stock component estimate "+baseline);
        Check(baseline>20000&&baseline<111000,"Native moving gear and split frames fit the native dry budget");
        var frame=massCar.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)/s282a_frame_left");
        frame.gameObject.SetActive(false);Call(owner.GetType(),"Apply",owner,5);
        Check(massCar.massController.CarMass<109000,"LMS frame sections are included despite retaining the source body mesh name");
        frame.gameObject.SetActive(true);
        var wheel=massCar.transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain L/s282_wheels_driving_1");
        wheel.gameObject.SetActive(false);Call(owner.GetType(),"Apply",owner,5);
        Check(massCar.massController.CarMass<110000,"Removed native driver subtracts its geometry mass");
        wheel.gameObject.SetActive(true);
        var oldBogies=massCar.Bogies.Select(b=>b.transform.localPosition).ToArray();
        foreach(var bogie in massCar.Bogies){bogie.transform.localPosition+=Vector3.forward;bogie.rb.position+=Vector3.forward;}
        Physics.SyncTransforms();
        Call(owner.GetType(),"Apply",owner,5);
        Near((massCar.rb.centerOfMass.z+massCar.Bogies.Average(b=>massCar.transform.InverseTransformPoint(b.rb.worldCenterOfMass).z))*.5f,6,"Bogie relocation does not invent a stock dry-mass moment");
        for(int i=0;i<oldBogies.Length;i++){massCar.Bogies[i].transform.localPosition=oldBogies[i];massCar.Bogies[i].rb.position=massCar.Bogies[i].transform.position;}
        Call(owner.GetType(),"RestoreStock",owner);
        // A known added 0.1 m cube tests volume, density, native mass routing and
        // restoration independently of the production mesh measurements.
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name="[Rearranged mass test]";cube.transform.SetParent(massCar.transform,false);
        cube.transform.localPosition=new Vector3(0,2,6);cube.transform.localScale=Vector3.one*.1f;
        Call(owner.GetType(),"Apply",owner,5);
        Check(Math.Abs(massCar.massController.CarMass-111007.85f)<.1f,"Geometry volume times density adds 7.85 kg exactly once");
        Check(Math.Abs(massCar.rb.mass-massCar.massController.TotalMass*.5f)<.1f,"Native mass controller assigns half to body");
        Check(massCar.Bogies.All(b=>Math.Abs(b.rb.mass-massCar.massController.TotalMass*.25f)<.1f),"Native mass controller assigns remainder to bogies");
        float first=massCar.massController.CarMass;Call(owner.GetType(),"Apply",owner,5);
        Check(massCar.massController.CarMass==first,"Repeated mass application does not accumulate");
        Call(owner.GetType(),"RestoreStock",owner);
        Check(massCar.massController.CarMass==111000&&massCar.rb.centerOfMass==stockCentre,"Exact native dry mass and centre restored");
        cube.transform.localScale=new Vector3(-.1f,.1f,.1f);Call(owner.GetType(),"Apply",owner,5);
        Check(Math.Abs(massCar.massController.CarMass-first)<.1f,"Mirrored steel volume stays positive");
        cube.SetActive(false);Call(owner.GetType(),"Apply",owner,5);
        Check(Math.Abs(massCar.massController.CarMass-111000)<.1f,"Hidden machinery is not counted");
        foreach(float centre in new[]{2.5f,4f,6f,7.5f})
        {
            var positions=new[]{2f,4f,6f,8f};var shares=(float[])Call("BodyMassPhysics","AxleShares",positions,centre);
            Near(shares.Sum(),1,"Axle reactions balance weight");Near(shares.Select((v,i)=>v*positions[i]).Sum(),centre,"Axle reactions balance moment");
            Check(shares.All(x=>x>=0),"No tensile wheel loads");
        }
        Refuse(()=>Call("BodyMassPhysics","AxleShares",new[]{2f,8f},9f),"Unsupported centre refuses rather than inventing wheel tension");
        rows.Add(new JObject{["stockComponentEstimateKg"]=baseline,["stockResidualKg"]=111000-baseline,["barrelKgPerM"]=(float)Call("BodyMassPhysics","BarrelMassPerMetre",1.7f,.85f)});
        Call("BodyMassPhysics","ResetForPool",massCar);
        foreach(var bogie in massCar.Bogies)UnityEngine.Object.DestroyImmediate(bogie.rb.gameObject);
        UnityEngine.Object.DestroyImmediate(massCar.interior.gameObject);UnityEngine.Object.DestroyImmediate(massCar.gameObject);
        return rows;
    }
}
