using System;using System.Collections;using System.Collections.Generic;using System.IO;using System.Linq;using System.Reflection;using DV;using DV.Simulation.Cars;using DV.Simulation.Controllers;using DV.Simulation.Ports;using DV.ThingTypes;using HarmonyLib;using LocoSim.Definitions;using LocoSim.Implementations;using Newtonsoft.Json.Linq;using UnityEngine;
// Production mass, boiler, power boost, cylinder, grip and supply code for the 2-6-4 (58), 2-6-4T (59) and 2-8-2T (60) on the game's own S282
// and the composed tank engine, each with its complete native simulation. 58 must match the 3.3.4 in-game capture. No rails, no driving.
public static class Options
{
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
    static readonly Assembly core=typeof(RearrangedS282.Main).Assembly;static StreamWriter log;static int good,bad;static GameObject holder;static readonly JArray rows=new JArray();
    static void Say(string s)=>log.WriteLine(s);static void Check(bool ok,string s){if(ok)good++;else bad++;Say((ok?"ok   ":"FAIL ")+s);}
    static Type T(string n)=>core.GetType("RearrangedS282."+n,true);
    static FieldInfo Fd(Type t,string n){for(;t!=null;t=t.BaseType){var f=t.GetField(n,F|BindingFlags.DeclaredOnly)??t.GetField("<"+n+">k__BackingField",F|BindingFlags.DeclaredOnly);if(f!=null)return f;}throw new MissingFieldException(n);}
    static object Get(object o,string n)=>Fd(o.GetType(),n).GetValue(o);static void Set(object o,string n,object v)=>Fd(o.GetType(),n).SetValue(o,v);
    static object Call(string t,string m,params object[] a)=>T(t).GetMethods(F).First(x=>x.Name==m&&x.GetParameters().Length==a.Length&&x.IsStatic).Invoke(null,a);
    static object Do(object o,string m,params object[] a)=>o.GetType().GetMethods(F).First(x=>x.Name==m&&x.GetParameters().Length==a.Length).Invoke(o,a);
    static float Const(string t,string n)=>(float)T(t).GetField(n,F).GetValue(null);
    static bool Skip()=>false;static bool Zero(ref float __result){__result=0;return false;}static bool NoCargo(ref CargoType __result){__result=CargoType.None;return false;}
    static bool Near(double a,double b,double t)=>Math.Abs(a-b)<=t;
    public static IEnumerator Run(string root)
    {
        log=new StreamWriter(Path.Combine(root,"out.txt")){AutoFlush=true};var s=Steps(root);
        while(true){bool more;try{more=s.MoveNext();}catch(Exception x){bad++;Say("FAIL "+x);break;}if(!more)break;yield return s.Current;}
        File.WriteAllText(Path.Combine(root,"layouts.json"),rows.ToString());Say("RESULT "+good+" ok, "+bad+" failed");yield return null;
    }
    static IEnumerator Steps(string root)
    {
        var h=new Harmony("options");HarmonyMethod P(string n)=>new HarmonyMethod(typeof(Options).GetMethod(n,F));
        h.Patch(AccessTools.PropertyGetter(typeof(TrainCar),"LoadedCargo"),prefix:P("NoCargo"));h.Patch(AccessTools.Method(typeof(Bogie),"SetupJointSettings"),prefix:P("Skip"));
        T("Main").GetProperty("Logger").SetValue(null,new UnityModManagerNet.UnityModManager.ModEntry.ModLogger("Options"));
        var settings=Activator.CreateInstance(T("Settings"),true);var sf=T("Main").GetField("settings",F);if(sf!=null)sf.SetValue(null,settings);else T("Main").GetProperty("settings",F).GetSetMethod(true).Invoke(null,new[]{settings});
        holder=new GameObject("cars");holder.SetActive(false);var types=Globals.G.Types;types.TryGetLivery("LocoS282A",out var native);types.TryGetLivery("LocoS060",out var donor);
        // The composed vehicle, as TankVehicle makes it from the player's own prefabs.
        const string id="RearrangedS282_TankEngine";var own=ScriptableObject.CreateInstance<TrainCarType_v2>();own.id=own.name=id;var livery=ScriptableObject.CreateInstance<TrainCarLivery>();livery.id=livery.name=id;livery.parentType=own;livery.v1=(TrainCarType)(-1500);own.liveries=new List<TrainCarLivery>{livery};types.carTypes.Add(own);types.RecalculateCaches();
        T("TankVehicle").GetField("holder",F).SetValue(null,holder);Call("TankVehicle","Compose",livery,native,donor);yield return null;

        // 1. What the settings page offers.
        bool Offers(string t,int n)=>(bool)Call(t,"Supports",n);bool Tender(int n,int c)=>(bool)T("Settings").GetMethod("IsTenderAvailable",F).Invoke(null,new[]{n,Enum.ToObject(T("Settings").GetNestedType("TenderChoice",F),c)});
        foreach(int n in new[]{58,59,60})
        {
            Check(Offers("TruckOptions",n),n+": trailing truck can be removed");Check(Offers("ThreeCylinderPolicy",n),n+": three cylinders");
            Check(!Offers("TrailingBogieFrameOptions",n),n+": the two-axle bogie frame is already its own");
            Check(Tender(n,0)==(n==58)&&Tender(n,2)==(n==58),n+": tender choices "+(n==58?"offered":"none, it carries its own supplies"));
            foreach(bool on in new[]{false,true}){Set(settings,"powerBoostConventional",on);Check((bool)Call("PowerBoost","Wanted",n,settings)==on,n+": the conventional boost setting "+(on?"boosts":"leaves")+" it");}
            Set(settings,"removedTrailingTruckArrangements",new[]{n});Check((bool)Do(settings,"RemoveTrailingTruck",n)&&((int[])Call("TruckOptions","Wheels",n,true)).SequenceEqual(new[]{2,n==60?8:6,0}),n+": the saved choice takes the trailing wheels off");
        }
        Set(settings,"spawnRandomWA",true);
        foreach(bool on in new[]{false,true})
        {
            foreach(var f in T("Settings").GetFields(F).Where(f=>f.FieldType==typeof(bool)&&f.Name.StartsWith("spawn")&&f.Name!="spawnRandomWA"))f.SetValue(settings,false);
            Set(settings,"spawn264",on);Set(settings,"spawn440",true);Do(settings,"OnChange");var pool=((IEnumerable)T("Settings").GetFields(F).First(f=>f.Name.Contains("RandomWAs")).GetValue(settings)).Cast<object>().Select(o=>(int)o).ToList();
            Check(pool.Contains(58)==on&&!pool.Contains(59)&&!pool.Contains(60),"random pool with its toggle "+(on?"on":"off")+": "+string.Join(",",pool));
        }
        var saving=Enumerable.Range(0,(int)T("WheelArrangement").GetField("SupportedCount",F).GetValue(null)).Where(n=>(bool)Call("BoilerWaterUse","Wanted",n)).ToArray();
        Check(saving.SequenceEqual(new[]{37,41,42,43,45,46,52,59,60}),"reduced water use on the compounds and the tank engines only: "+string.Join(",",saving));
        // 2. The machinery.
        yield return null;Machine(native,58,false);yield return null;Machine(livery,59,false);yield return null;Machine(native,58,true);yield return null;Machine(livery,59,true);yield return null;Machine(livery,60,false);yield return null;Machine(livery,60,true);
    }
    static void Machine(TrainCarLivery livery,int id,bool noTruck)
    {
        string tag=id+(noTruck?" without its trailing truck":"")+": ";
        var car=UnityEngine.Object.Instantiate(livery.prefab,holder.transform).GetComponent<TrainCar>();car.carLivery=livery;car.rb=car.GetComponent<Rigidbody>()??car.gameObject.AddComponent<Rigidbody>();car.rb.isKinematic=true;car.rb.centerOfMass=new Vector3(0,2,5.6f);
        var sim=car.GetComponent<SimController>();var graph=sim.connectionsDefinition??car.GetComponentInChildren<SimConnectionDefinition>(true);sim.connectionsDefinition=graph;
        var flow=new SimulationFlow(graph,new SimGameParams(false,false,false,1,1));sim.simFlow=flow;Set(car,"_simController",(sim,true));
        var readers=car.GetComponentsInChildren<ResourceMassPortReader>(true);foreach(var r in readers)r.Init(flow);sim.resourceContainerController=new ResourceContainerController(flow,readers);
        
        // Bogie bodies at their native pivots, axles where the arrangement puts them.
        string W="WheelRearranger";bool tank=id>=59,four=id==60;int coupled=four?4:3;float main=Const(W,four?"MikadoTankMainDriverZ":tank?"TankMainDriverZ":"AdriaticMainDriverZ"),pitch=four?Const(W,"MikadoTankPitchM"):2.25f;
        var z=new List<float>{Const(W,"AdriaticLeadZ"),main+pitch,main,main-pitch};if(four)z.Add(main-2*pitch);if(!noTruck&&four)z.Add(Const(W,"MikadoTankTrailingZ"));else if(!noTruck){z.Add(Const(W,tank?"TankTrailingFrontZ":"AdriaticTrailingFrontZ"));z.Add(Const(W,tank?"TankTrailingRearZ":"AdriaticTrailingRearZ"));}
        var bogies=car.GetComponentsInChildren<Bogie>(true);var pivots=bogies.Select(b=>car.transform.InverseTransformPoint(b.transform.position).z).ToArray();
        var axles=z.Select(v=>{var t=new GameObject("[axle]").transform;t.SetParent(car.transform,false);t.localPosition=Vector3.forward*v;return t;}).ToArray();
        for(int i=0;i<bogies.Length;i++){var body=new GameObject("bogie body").AddComponent<Rigidbody>();body.isKinematic=true;body.position=car.transform.TransformPoint(Vector3.forward*pivots[i]);body.centerOfMass=Vector3.zero;bogies[i].rb=body;Set(bogies[i],"axles",i==0?axles.Select(a=>new Bogie.AxleInfo(a)).ToArray():new Bogie.AxleInfo[0]);}
        Set(car,"_bogies",bogies);Set(car,"numberOfAxles",z.Count);var mass=new TrainMassController(car);mass.SetResourceContainerController(sim.resourceContainerController);car.massController=mass;mass.UpdateTrainCarMass();
        float stock=mass.CarMass,radius=Const(W,four?"ScotchNativeTreadRadiusM":"AdriaticDriverRadiusM");
        var boiler=flow.OrderedSimComps.OfType<Boiler>().Single();var firebox=flow.OrderedSimComps.OfType<Firebox>().Single();var engine=flow.OrderedSimComps.OfType<ReciprocatingSteamEngine>().Single();
        var settings=T("Main").GetField("settings",F)?.GetValue(null)??T("Main").GetProperty("settings",F).GetValue(null);Set(settings,"removedTrailingTruckArrangements",noTruck?new[]{id}:new int[0]);
        // Exactly TrySwitchStage2's order: capture, boiler, mass, share, cylinders, boost.
        var owner=(MonoBehaviour)Call("BodyMassPhysics","For",car);Do(owner,"Capture",car);Do(owner,"Enable");
        var vessel=Call("BodyBoilerPhysics","Prepare",car,id);if(vessel!=null)Do(vessel,"Apply");Set(sim.drivingForce,"wheelRadius",radius);
        Do(owner,"Apply",id);var wheels=(int[])Call("TruckOptions","Wheels",id,noTruck);
        if(noTruck)
        {   // No WheelRearranger here, so Apply weighed the authored wheels: take the truck off through the same formula.
            float with=(float)Call("BodyMassFormula","RunningMass",new[]{2,2*coupled,four?2:4},radius),without=(float)Call("BodyMassFormula","RunningMass",wheels,radius);
            Do(owner,"ApplyDelta",id,(float)Get(owner,"GeometryDeltaKg")+without-with);
        }
        float rated=(float)Get(owner,"RatedMass"),dry=mass.CarMass;
        Component[] powered=axles.Skip(1).Take(coupled).Cast<Component>().ToArray();float cap=coupled*(float)Call("ConventionalPhysics","MaxDrivenAxleLoadKg",coupled)/rated;
        float wish=(float)Call("ConventionalPhysics","TargetDriverWeightFraction",wheels,rated,false),share=(float)Call("BodyMassPhysics","DriverShare",car,powered,wish,Mathf.Min(1f,cap));
        float coefficient=(float)Call("ConventionalPhysics","FrictionForDriverWeight",.24f,share,coupled,z.Count);
        var loads=(float[])Call("BodyMassPhysics","AxleShares",z.ToArray(),(5.6f+pivots.Average())*.5f);
        Say(tag+$"dry {dry/1000:F1} t (stock {stock/1000:F1}), rated {rated/1000:F1} t, spring shares {string.Join(" ",loads.Select(l=>l.ToString("F3")))}, driver share {share:F3}, slip coefficient {coefficient:F4}");
        if(id==58&&!noTruck)
        {   // stage2-runtime-checks.json, 3.3.4 in game, James's save.
            Check(Near(dry,115004.99,2)&&Near(rated,129556.13,3),"58: dry and rated mass match the game: "+dry+" "+rated);Check(Near(coefficient,.222297475,.00001),"58: grip matches the game: "+coefficient);
        }
        Check(loads.All(l=>l>=0)&&share>.3f&&share<=cap+.0001f,tag+"every axle carries weight and no driver is rated above its limit");
        var calibration=Activator.CreateInstance(T("CylinderCalibration"),F,null,new object[]{new[]{engine},.712f,.24f,4,6},null);
        float Bore(){Do(calibration,"ApplyGeometry",new[]{engine},(Func<ReciprocatingSteamEngine,float>)(_=>1f),false,false,1f,(bool)Call("PowerBoost","Wanted",id,settings)?Const("PowerBoost","FlowScale"):1f);return engine.cylinderBore;}
        double Pull(double bar)=>((double?)T("TractiveEffortModel").GetMethod("MeanForceN",F).Invoke(null,new object[]{2,Math.PI/4*engine.cylinderBore*engine.cylinderBore,(double)engine.pistonStroke,(double)radius,bar,.75,300.0})).Value;
        float mult(){Do(calibration,"Restore");return (float)Get(engine,"throttleMaxFlow");}
        Set(settings,"powerBoostConventional",false);Bore();Call("PowerBoost","Set",car,false);float flow0=(float)Get(engine,"throttleMaxFlow"),open0=(float)Get(boiler,"safetyValveOpeningPressure"),coal0=(float)Get(firebox,"maxCoalCapacity");
        double pull=Pull(15);
        Set(settings,"powerBoostConventional",true);Bore();Call("PowerBoost","Set",car,true);double boosted=Pull((float)Get(boiler,"safetyValveOpeningPressure"));
        Check(Near((float)Get(boiler,"safetyValveOpeningPressure"),open0+2.8,.001)&&Near((float)Get(firebox,"maxCoalCapacity"),coal0*1.2,.01)&&Near((float)Get(engine,"throttleMaxFlow"),flow0*1.2,.001),tag+$"boost: valve {open0}>{Get(boiler,"safetyValveOpeningPressure")} bar, firebox {coal0}>{Get(firebox,"maxCoalCapacity")} kg, steam flow {flow0}>{Get(engine,"throttleMaxFlow")} kg/s");
        Set(settings,"powerBoostConventional",false);Bore();Call("PowerBoost","Set",car,false);
        Check((float)Get(boiler,"safetyValveOpeningPressure")==open0&&(float)Get(firebox,"maxCoalCapacity")==coal0&&(float)Get(engine,"throttleMaxFlow")==flow0,tag+"boost off restores the native boiler, firebox and steam flow");
        boiler.SetSaveStateData(new JObject{["pressure"]=15f,["waterLevelNormalized"]=.75f});mass.UpdateTrainCarMass();float empty=mass.TotalMass;
        float full=empty;
        // The native injector itself, one step: supply drawn for each litre into the boiler.
        Port P(string n)=>(Port)Get(Get(boiler,n),"port");
        float Drawn(){P("injectorControl").Value=1f;P("water").Value=5000f;P("waterConsumption").Value=0f;var v=Get(boiler,"vessel");float m0=(float)Get(v,"mass");Do(boiler,"SimulateInjector",.5f);return P("waterConsumption").Value/((float)Get(v,"mass")-m0);}
        float d0=Drawn();Call("BoilerWaterUse","Set",car,true);Call("BoilerWaterUse","Set",car,true);float d1=Drawn();Check((bool)Call("BoilerWaterUse","ResetForPool",car),tag+"water use resets for pooling");float d2=Drawn();
        Check(Near(d0,4,.02)&&Near(d1,2,.02)&&Near(d2,4,.02),tag+$"injector draws {d0:F2} L per litre natively, {d1:F2} reduced, {d2:F2} after pooling");
        if(tank)Call("BoilerWaterUse","Set",car,(bool)Call("BoilerWaterUse","Wanted",id));
        if(tank)
        {
            // Its real containers on its real ports, filled as a refill fills them.
            foreach(var c in sim.broadcastPortController.consumers)c.Init(car,flow);
            var body=car.GetComponent(T("BodyLengthRestoration"))??car.gameObject.AddComponent(T("BodyLengthRestoration"));var fitted=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(T("BodyLengthRecipe"));Set(fitted,"Arrangement",id);Set(body,"applied",fitted); // the ID is all the stores read
            var stores=Call("TankSupplies","For",car);Do(stores,"Load",new JObject{["water"]=0f,["coal"]=0f});Do(stores,"Activate",new object[]{null});mass.UpdateTrainCarMass();
            Check(Near(mass.TotalMass,empty,1),id+": empty tanks weigh nothing extra");
            float water=Const("TankSupplies",four?"MikadoWaterCapacity":"WaterCapacity"),coal=Const("TankSupplies","CoalCapacity");
            foreach(var b in sim.resourceContainerController.resourceContainers.Where(b=>b.id.StartsWith("tank")).ToArray())b.refillExtIn.ExternalValueUpdate(99999f);
            mass.UpdateTrainCarMass();full=mass.TotalMass;Check(Near(full-empty,water+coal,2),$"{id}: {water} L and {coal} kg aboard add {full-empty:F0} kg to the engine");
            Check(flow.TryGetPort("tenderWater.AMOUNT",out var amount)&&amount.Value==water,id+": the boiler sees the tank water");
            Do(stores,"Release");mass.UpdateTrainCarMass();Check(Near(mass.TotalMass,empty,2),id+": supplies leave with the conversion");
        }
        foreach(float m in tank?new[]{empty,full}:new[]{empty})
        {
            double grip=coefficient*m/z.Count*9.81*coupled;Say(tag+$"{m/1000:F1} t {(m==full&&tank?"full":tank?"empty tanks":"working order")}: driven axle {share*m/1000/coupled:F1} t, dry grip {grip/1000:F0} kN, starting pull {pull/1000:F0} kN ({boosted/1000:F0} boosted), weight on drivers / pull {share*m*9.81/pull:F2}");
            rows.Add(new JObject{["id"]=id,["noTruck"]=noTruck,["radius"]=radius,["powered"]=coupled,["total"]=z.Count,["massKg"]=m,["dryKg"]=dry,["slipCoefficient"]=coefficient,["full"]=m==full,["boreM"]=engine.cylinderBore,["strokeM"]=engine.pistonStroke});
        }
        UnityEngine.Object.Destroy(car.gameObject);
    }
}
