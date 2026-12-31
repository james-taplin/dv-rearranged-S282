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
        var force=car.gameObject.AddComponent(typeof(SimController).GetField("drivingForce",F).FieldType);
        Set(sim,"drivingForce",force);Set(force,"wheelRadius",.712f);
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
    // James, 16 Dec 2026: this was a hand copy of every arrangement's body delta, last updated 1 Dec and since
    // overtaken by production (fleet rules, Erie drivers, Fat Fellow, x-12-2 setback). The deltas are approved
    // against evidence/structural-matrix-tests/FleetRules.cs by Validate.StructuralMatrix.ps1; here the physics
    // cases take the production delta and check boiler, definition and anchor follow it. Same ids as before.
    const int FleetCount=61; // ids 0..60 (59 and 60: the tank engines)
    static IEnumerator RunFleetPhysicsCases(GameObject template,Harmony harmony,JArray rows,bool massOnly=false)
    {
        harmony.Patch(T("S282Target").GetMethod("IsNormal",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Canonical",F)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(TrainCar),"LoadedCargo"),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("EmptyCargo",F)));
        harmony.Patch(AccessTools.Method(typeof(Bogie),"SetupJointSettings"),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("NoJointSetup",F)));
        if(massOnly){rows.Merge(RunMassCases(template));yield break;}
        Mark("mass start");rows.Merge(RunMassCases(template));Mark("mass complete");
        float stockVolume=Mathf.PI*.85f*.85f*8.8f*.85f*1000;
        foreach(int id in Enumerable.Range(0,FleetCount))
        {
            Mark("physics "+id);
            float delta=(float)Call("BodyPhysicsProfile","Delta",id),pilot=id==57?2.55f:0f; // 22 Nov 2026: every 0-x-x keeps the stock pilot; the Fat Fellow carries it forward
            Near((float)Call("BodyPhysicsProfile","PilotOffset",id),pilot,"Existing pilot offset "+id);
            var car=Rig(template);var boiler=AddSimulation(car);var definition=car.GetComponent<BoilerDefinition>();
            float diameter=id==36||id==54?1.3f:id==57?1.85f:1.7f; // 57: the wide boiler; 54: 4-2-2 Stirling Single, the Super Single boiler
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
                {float fill=13000f*expected/stockVolume;Check(Math.Abs(definition.spawnWaterLevel-fill)<=Math.Max(.001f,fill*1e-6f),"Repair fill retains baseline fraction: "+definition.spawnWaterLevel+" / "+fill);} // relative: ~14,000 L sits one float step (~0.001) from the old absolute limit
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
                Near(car.InterCouplerDistance,13.56f+(id==59||id==60?2.485f:delta)+pilot-(float)Call("BodyPhysicsProfile","BodyAdvance",id),"Fleet physical anchor distance "+id); // a body carried forward leaves its rear end that much further forward; a tank engine couples behind its bunker
                Near(car.FrontCouplerAnchor.localPosition.z,12.225f+pilot,"Fleet pilot retained "+id);
                Call("BodyLengthPresentation","Suspend",car);Call(T("BodyLengthRestoration"),"RestoreStock",physical);
                Near(car.InterCouplerDistance,13.56f,"Fleet stock dimensions restore "+id);
                foreach(var pair in originals)Check(pair.Key.sharedMesh==pair.Value&&pair.Value!=null,"Native shared mesh remains alive after restore "+id);
            }
            rows.Add(new JObject{["id"]=id,["deltaM"]=delta,["pilotM"]=pilot,["boilerLitres"]=expected});
            UnityEngine.Object.DestroyImmediate(car.interior.gameObject);UnityEngine.Object.DestroyImmediate(car.gameObject);
            yield return null;Mark("physics complete "+id);
        }
        Mark("live resource mass cases");
        {
            // Native resource mass sums the boiler water readout only on a 120 s
            // timer. A conversion must refresh it at once, both ways and on rollback.
            var car=Rig(template);var boiler=AddSimulation(car);AddMassController(car);var massCtl=car.massController;
            var reader=car.gameObject.AddComponent<ResourceMassPortReader>();reader.resourceMassPortId=boiler.waterMassReadOut.id;reader.Init(car.SimController.simFlow);
            var rcc=new ResourceContainerController(car.SimController.simFlow,new[]{reader});
            car.SimController.resourceContainerController=rcc;massCtl.SetResourceContainerController(rcc);
            boiler.SetSaveStateData(new JObject{["pressure"]=8f,["waterLevelNormalized"]=.72f});
            // Native load publishes the water readout on the boiler's next tick; run that step.
            AccessTools.Method(typeof(Boiler),"SimulateWaterLevel").Invoke(boiler,new object[]{0f});massCtl.UpdateTrainCarMass();
            float stockWater=((WaterPressureVessel)Get(boiler,"vessel")).mass;
            Near(massCtl.ResourcesMass,stockWater,"Baseline resource mass is the native boiler water");
            foreach(int id in new[]{46,36,5})
            {
                var change=Call("BodyBoilerPhysics","Prepare",car,id);Call(change.GetType(),"Apply",change);
                float water=((WaterPressureVessel)Get(boiler,"vessel")).mass;
                Check(Math.Abs(water-stockWater)>100f,"Conversion changes boiler water "+id);
                Near(massCtl.ResourcesMass,water,"Live resource mass follows converted water at once "+id);
                Near(massCtl.TotalMass,massCtl.CarMass+water,"Live total mass follows converted water at once "+id);
                Call(change.GetType(),"Rollback",change);
                Near(massCtl.ResourcesMass,stockWater,"Rollback restores live resource mass "+id);
            }
            UnityEngine.Object.DestroyImmediate(car.interior.gameObject);UnityEngine.Object.DestroyImmediate(car.gameObject);
            yield return null;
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

    }
    static JArray RunMassCases(GameObject template)
    {
        var rows=new JArray();
        Debug.Log("Mass fixture: stock component formula with native mass controller");
        var massCar=Rig(template);var boiler=AddSimulation(massCar);AddMassController(massCar);
        var stockCentre=massCar.rb.centerOfMass;
        // Reproduce the real radio blocker before initial capture. No geometry
        // or name is permitted to affect the component formula.
        var cosmetic=GameObject.CreatePrimitive(PrimitiveType.Cube);cosmetic.transform.SetParent(massCar.transform,false);
        var mesh=UnityEngine.Object.Instantiate(cosmetic.GetComponent<MeshFilter>().sharedMesh);
        cosmetic.GetComponent<MeshFilter>().sharedMesh=mesh;mesh.name="mod_s282_bunny_ears";mesh.UploadMeshData(true);
        var owner=Call("BodyMassPhysics","For",massCar);Call(owner.GetType(),"Capture",owner,massCar);Call(owner.GetType(),"Enable",owner);
        foreach(string name in new[]{"mod_s282_bunny_ears","mod_s282_belpaire","s282_unknown_component","Stirling custom","[Rearranged cosmetic]"})
        {
            mesh.name=name;cosmetic.name=name;Call(owner.GetType(),"Apply",owner,10);
            Near(massCar.massController.CarMass,111000,"Cosmetics cannot affect stock mass or block conversion: "+name);
        }
        float stockRunning=(float)Call("BodyMassFormula","RunningMass",new[]{2,8,2},.712f);
        Near(stockRunning,21100,"Rounded stock running equipment allowance");
        Near((float)Call("BodyMassFormula","LocomotiveDelta",new[]{2,8,2},.712f,0f),0,"Stock component delta exactly zero");
        Near((float)Call("BodyMassFormula","LocomotiveDelta",new[]{2,10,2},.712f,0f),2500,"One stock driver and rods adds 2500 kg");
        Near((float)Call("BodyMassFormula","LocomotiveDelta",new[]{2,8,4},.712f,0f),1100,"One extra axle on an existing truck adds 1100 kg");
        Near((float)Call("BodyMassFormula","LocomotiveDelta",new[]{2,8,0},.712f,0f),-2300,"Truck removal subtracts axle and frame");
        Near((float)Call("BodyMassFormula","LocomotiveDelta",new[]{2,4,4,2},.712f,0f),6500,"Second engine adds fixed equipment allowance");
        Near((float)Call("BodyMassFormula","LocomotiveDelta",new[]{2,8,2},1.424f,0f),27600,"Double driver diameter changes wheel area, not rod or axle count");
        Near((float)Call("BodyMassFormula","LocomotiveDelta",new[]{4,0,4},.712f,0f),-14300,"Unpowered novelty removes driving gear");
        foreach(int id in Enumerable.Range(0,FleetCount))
        {
            Set(massCar.SimController.drivingForce,"wheelRadius",id==36||id==54?1.4f:.712f);
            Call(owner.GetType(),"Apply",owner,id);float dry=massCar.massController.CarMass,rated=(float)Get(owner,"RatedMass");
            Check(dry>111000*.35f&&dry<111000*3f,"Fleet formula remains within mass budget "+id);
            Check(massCar.rb.centerOfMass==stockCentre,"Native centre of mass retained "+id);
            Check(Math.Abs(massCar.rb.mass-massCar.massController.TotalMass*.5f)<.1f,"Native body mass routing "+id);
            Check(massCar.Bogies.All(b=>Math.Abs(b.rb.mass-massCar.massController.TotalMass*.25f)<.1f),"Native bogie mass routing "+id);
            foreach(float fill in new[]{.65f,.85f})
            {
                boiler.SetSaveStateData(new JObject{["pressure"]=8f,["waterLevelNormalized"]=fill});
                var vessel=(WaterPressureVessel)Get(boiler,"vessel");float water=vessel.mass,enthalpy=vessel.enthalpy;
                Call(owner.GetType(),"Apply",owner,id);
                Check(massCar.massController.CarMass==dry&&(float)Get(owner,"RatedMass")==rated,"Fill does not change dry estimate or design calibration "+id);
                Check(vessel.mass==water&&vessel.enthalpy==enthalpy,"Dry mass does not alter native water/steam inventory "+id);
            }
            rows.Add(new JObject{["arrangement"]=id,["dryMassKg"]=dry,["ratedMassKg"]=rated,["fixtureRadiusM"]=(float)Get(massCar.SimController.drivingForce,"wheelRadius")});
            Call(owner.GetType(),"RestoreStock",owner);Check(massCar.massController.CarMass==111000&&massCar.rb.centerOfMass==stockCentre,"Stock restoration after each profile "+id);
        }
        Set(massCar.SimController.drivingForce,"wheelRadius",.712f);
        foreach(int id in new[]{10,11,14,0,36,39,6,20,4,46,11,10})
        {Call(owner.GetType(),"Apply",owner,id);float dry=massCar.massController.CarMass;Call(owner.GetType(),"Apply",owner,id);Check(massCar.massController.CarMass==dry,"Repeated profile never accumulates "+id);}
        Call(owner.GetType(),"Apply",owner,11);float berkshire=massCar.massController.CarMass;
        float barrel=(float)Call("BodyMassPhysics","BarrelMassPerMetre",1.7f,.85f);
        Check(Math.Abs(berkshire-(111000+barrel*.5f+350+1100))<.1f,"Berkshire dry delta is barrel, frame and trailing axle only");
        cosmetic.SetActive(false);Call(owner.GetType(),"Apply",owner,11);Check(massCar.massController.CarMass==berkshire,"Hiding cosmetics leaves formula unchanged");
        Refuse(()=>Call("BodyMassFormula","RunningMass",new[]{2,8,2},float.NaN),"Invalid radius refuses");
        Refuse(()=>Call("BodyMassFormula","RunningMass",new[]{2,7,2},.712f),"Odd wheel count refuses");
        Call(owner.GetType(),"SetEnabled",owner,false);Check(massCar.massController.CarMass==111000,"Disabling mass restores exact stock");
        // Tender uses its own native baseline and actual engine radius. It must
        // not charge the host locomotive for the Erie's third engine.
        var tender=Rig(template);AddMassController(tender);tender.carType=DV.ThingTypes.TrainCarType.Tender;
        Set(tender.massController,"CarMass",33000f);
        var tenderOwner=Call("BodyMassPhysics","For",tender);Call(tenderOwner.GetType(),"Capture",tenderOwner,tender);Call(tenderOwner.GetType(),"Enable",tenderOwner);
        foreach(float radius in new[]{.356f,.712f})
        {
            Call(tenderOwner.GetType(),"ApplyTender",tenderOwner,43,radius);
            float expected=33000+(float)Call("BodyMassFormula","TenderDelta",radius);
            Near(tender.massController.CarMass,expected,"Tender replacement uses its own dry baseline");
            Call(tenderOwner.GetType(),"ApplyTender",tenderOwner,10,radius);Near(tender.massController.CarMass,expected,"Optional tender power on stock host uses same engine allowance");
        }
        Call("BodyMassPhysics","ResetForPool",tender);Near(tender.massController.CarMass,33000,"Tender pooling restores its original mass");
        foreach(var bogie in tender.Bogies)UnityEngine.Object.DestroyImmediate(bogie.rb.gameObject);
        UnityEngine.Object.DestroyImmediate(tender.interior.gameObject);UnityEngine.Object.DestroyImmediate(tender.gameObject);
        UnityEngine.Object.Destroy(mesh);
        foreach(float centre in new[]{2.5f,4f,6f,7.5f})
        {
            var positions=new[]{2f,4f,6f,8f};var shares=(float[])Call("BodyMassPhysics","AxleShares",positions,centre);
            Near(shares.Sum(),1,"Axle reactions balance weight");Near(shares.Select((v,i)=>v*positions[i]).Sum(),centre,"Axle reactions balance moment");
            Check(shares.All(x=>x>=0),"No tensile wheel loads");
        }
        Refuse(()=>Call("BodyMassPhysics","AxleShares",new[]{2f,8f},9f),"Unsupported centre refuses rather than inventing wheel tension");

        Call("BodyMassPhysics","ResetForPool",massCar);
        foreach(var bogie in massCar.Bogies)UnityEngine.Object.DestroyImmediate(bogie.rb.gameObject);
        UnityEngine.Object.DestroyImmediate(massCar.interior.gameObject);UnityEngine.Object.DestroyImmediate(massCar.gameObject);
        return rows;
    }
}
