using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using DV.Simulation.Brake;
using DV.Simulation.Cars;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using DV.Wheels;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using LocoSim.Implementations.Wheels;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Runs the production conversion's own geometry methods, in TrySwitchStage2's order, on the
// exact native S282 hierarchy and meshes, then exports what is drawn. Simulation, audio and
// controls are inert stand-ins: this shows geometry, not running behaviour or acceptance.
public static class ArrangementFitProbe
{
    public static IEnumerator Run(string output) => BodyRecipeProbe.RunArrangement(output);
}
// The shared native fixture file names the probe type whose folder holds the configuration.
public static class StirlingNativeProbe { }

public static partial class BodyRecipeProbe
{
    static void TankFit(TrainCar car,object runner,string donorPath)
    {
        var donor=new GameObject("S060 donor").transform;
        donor.gameObject.SetActive(false);
        using(var r=new BinaryReader(File.OpenRead(donorPath)))
        while(r.BaseStream.Position<r.BaseStream.Length)
        {
            var path=r.ReadString();var parent=donor;
            foreach(string name in path.Split('/'))parent=parent.Find(name)??Child(parent,name);
            int mat=r.ReadInt32(),count=r.ReadInt32(),indices=r.ReadInt32();
            var matrix=Matrix4x4.identity;
            for(int row=0;row<3;row++)for(int col=0;col<4;col++)matrix[row,col]=r.ReadSingle();
            parent.localPosition=matrix.GetColumn(3);parent.localRotation=matrix.rotation;parent.localScale=matrix.lossyScale;
            var v=new Vector3[count];var n=new Vector3[count];var uv=new Vector2[count];var t=new int[indices];
            Vector3 V()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int j=0;j<count;j++){v[j]=V();n[j]=V();uv[j]=new Vector2(r.ReadSingle(),r.ReadSingle());}
            for(int j=0;j<indices;j++)t[j]=r.ReadInt32();
            var mesh=new Mesh{name=parent.name,vertices=v,normals=n,uv=uv,triangles=t};
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            parent.gameObject.AddComponent<MeshRenderer>().sharedMaterial=FitMaterial(mat.ToString());
        }
        foreach(string name in new[]{"WaterRefillTargetL","WaterRefillTargetR","CoalRefillTarget","coal pile trigger"})
        {
            var obj=Child(donor,name).gameObject;
            obj.AddComponent<BoxCollider>().isTrigger=true;
            if(name=="coal pile trigger")obj.AddComponent<ShovelCoalPile>();
            else obj.AddComponent<LocoResourceReceiver>();
        }
        Do(runner,"FitTankBody",donor,donor);
        Check(Math.Abs(car.RearCouplerAnchor.localPosition.z+3.82f)<.001f,"264T rear anchor");
        Check(car.GetComponentsInChildren<LocoResourceReceiver>(true).Length>=3,"264T refill targets");
        var sim=car.SimController;
        var ports=new Dictionary<string,Port>();
        var consumers=new List<BroadcastPortValueConsumer>();
        foreach(var id in new[]{"tenderWater.AMOUNT","tenderWater.NORMALIZED","tenderWater.CAPACITY","tenderCoal.NORMALIZED","tenderCoal.CAPACITY","tenderWater.CONSUME_EXT_IN"})
        {
            var pair=id.Split('.');
            var def=new PortDefinition(PortType.EXTERNAL_IN,id.StartsWith("tenderCoal")?PortValueType.COAL:PortValueType.WATER,pair[1]);
            ports.Add(id,new Port(pair[0],def));
            if(!id.EndsWith("CONSUME_EXT_IN"))
            {
                var c=car.gameObject.AddComponent<BroadcastPortValueConsumer>();
                c.consumerPortId=id;consumers.Add(c);
            }
        }
        Set(sim.simFlow,"fullPortIdToPort",new System.Collections.ObjectModel.ReadOnlyDictionary<string,Port>(ports));
        sim.broadcastPortController=car.gameObject.AddComponent<BroadcastPortController>();
        sim.broadcastPortController.consumers=consumers.ToArray();
        foreach(var c in consumers)c.Init(car,sim.simFlow);
        sim.resourceContainerController=new ResourceContainerController(sim.simFlow,new ResourceMassPortReader[0]);
        var stores=car.GetComponent(T("TankSupplies"));
        void Invoke(string name,object arg)=>T("TankSupplies").GetMethod(name,F).Invoke(stores,new[]{arg});
        Invoke("Load",new JObject{["water"]=8500f,["coal"]=3100f});
        Invoke("Activate",null);
        var bins=sim.resourceContainerController.resourceContainers;
        Check(bins.Count==2&&sim.coalPile!=null,"two native containers and a shovel controller");
        var water=bins.Single(c=>c.resourceType==LocoSim.Resources.ResourceContainerType.WATER);
        var coal=bins.Single(c=>c.resourceType==LocoSim.Resources.ResourceContainerType.COAL);
        ports["tenderWater.CONSUME_EXT_IN"].Value=5;
        ports["tenderWater.CONSUME_EXT_IN"].Value=5;
        Check(ports["tenderWater.AMOUNT"].Value==8490,"consecutive boiler withdrawals");
        coal.consumeExtIn.ExternalValueUpdate(10);
        Check(Math.Abs(ports["tenderCoal.NORMALIZED"].Value-3090f/3500f)<.0001f,"coal meter");
        coal.refillExtIn.ExternalValueUpdate(500);
        water.refillExtIn.ExternalValueUpdate(4000);
        var saved=new JObject();Invoke("Save",saved);
        Invoke("Load",saved["tankSupplies"]);
        Check(bins.Count==0&&sim.coalPile==null,"clean tank removal");
        Invoke("Activate",null);
        Check(ports["tenderWater.AMOUNT"].Value==12000 && ports["tenderCoal.NORMALIZED"].Value==1,"onboard save and refill");
        // A failed conversion returns to the 2-8-2: links and stores let go, amounts kept for a rollback.
        T("TankSupplies").GetMethod("Suspend",F).Invoke(stores,null);
        Check(bins.Count==0&&sim.coalPile==null&&ports["tenderWater.AMOUNT"].Value==0,"stock 2-8-2 no longer draws on the tanks");
        ports["tenderWater.CONSUME_EXT_IN"].Value=5;ports["tenderWater.CONSUME_EXT_IN"].Value=0;
        Invoke("Activate",null);
        Check(ports["tenderWater.AMOUNT"].Value==12000&&sim.coalPile!=null,"rollback rebinds the same supplies");
        T("TankBody").GetMethod("LateUpdate",F).Invoke(car.GetComponentInChildren(T("TankBody"),true),null);
        Check(car.GetComponentInChildren<ShovelCoalPile>()!=null,"shovel trigger active");
    }

    static Mesh truckMesh;
    static bool TruckFrame(object __instance, Transform bogie, float halfWheelbase, float radius, float centreZ, ref Transform __result)
    {
        var clone = Child(bogie, "[Rearranged Easy Rider bogie frame]");
        clone.gameObject.AddComponent<MeshFilter>().sharedMesh = truckMesh;
        clone.gameObject.AddComponent<MeshRenderer>().sharedMaterial = FitMaterial("black");
        ((List<GameObject>)Get(__instance, "inspectionOwned")).Add(clone.gameObject);
        float width = (float)T("WheelRearranger").GetField("InspectionTruckFrameWidthScale", F).GetValue(null);
        clone.localScale = new Vector3(width, radius / .456f, halfWheelbase / .995f);
        clone.localPosition += Vector3.forward * centreZ;
        __result = clone;
        return false;
    }
    static bool Skip() => false;

    static T Blank<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

    // The inert components the setup reads. The car object stays inactive, so none wakes.
    static void AddStandIns(TrainCar car)
    {
        var root = car.transform;
        var engine = Blank<ReciprocatingSteamEngine>();
        typeof(SimComponent).GetField("id", F).SetValue(engine, T("ArticulatedSimulation").GetField("MainEngineId", F).GetValue(null));
        engine.numCylinders = 2; engine.cylinderBore = .66f; engine.pistonStroke = .76f;
        // The native constructor's derived two-cylinder state.
        var cylinder = typeof(ReciprocatingSteamEngine).GetNestedType("CylinderData", F); var pair = Array.CreateInstance(cylinder, 2);
        for (int i = 0; i < 2; i++) pair.SetValue(FormatterServices.GetUninitializedObject(cylinder), i);
        foreach (var (name, value) in new (string, object)[] { ("cylinderData", pair), ("pistonRotationLead", .25f), ("chuffsPerCycle", 4), ("pistonArea", .342f), ("cylinderVolume", .26f) })
            typeof(ReciprocatingSteamEngine).GetField(name, F).SetValue(engine, value);
        var flow = Blank<SimulationFlow>();
        typeof(SimulationFlow).GetField("OrderedSimComps", F).SetValue(flow, new List<SimComponent> { engine });
        var controller = car.gameObject.AddComponent<SimController>();
        controller.simFlow = flow;
        car.gameObject.AddComponent<BrakesOverheatingController>().brakeRenderers = new Renderer[0];

        var animators = new List<PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair>();
        foreach (var side in new[] { "L", "R" })
        {
            var drive = root.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain " + side);
            animators.Add(new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair
                { animator = drive.gameObject.GetComponent<Animator>() ?? drive.gameObject.AddComponent<Animator>(), startTimeOffset = side == "L" ? 0f : .25f });
        }
        var rotation = root.Find("[wheel rotation]").gameObject;
        rotation.AddComponent<PoweredWheelRotationViaAnimation>().animatorSetups = animators.ToArray();
        var axles = new[] { "Axle_F", "Axle_R" }.SelectMany(a => root.Find(a + "/bogie_car").Cast<Transform>()).ToArray();
        var powered = new List<PoweredWheel>();
        foreach (var axle in axles)
        {
            if (axle.Find("axleF_model") != null || axle.Find("axleR_model") != null) continue;
            powered.Add(axle.gameObject.AddComponent<PoweredWheel>());
        }
        foreach (var (model, radius) in new[] { ("axleF_model", .355f), ("axleR_model", .575f) })
        {
            var spin = rotation.AddComponent<WheelRotationViaCode>();
            spin.wheelRadius = radius; spin.transformsToRotate = axles.Where(a => a.Find(model) != null).ToArray();
        }
        var sparks = root.Find("LocoS282A_Particles/[wheel sparks]").gameObject;
        sparks.AddComponent<WheelslipSparksController>().wheelSparks = new WheelslipSparksController.WheelSparksDefinition[0];
        sparks.AddComponent<WheelSlideSparksController>().sparkAnchors = new Transform[0];
        var traction = root.Find("[sim]/traction").gameObject;
        controller.tractionPortsFeeder = traction.AddComponent<TractionPortsFeeder>();
        controller.drivingForce = traction.AddComponent<DrivingForce>();
        controller.wheelslipController = traction.AddComponent<WheelslipController>();
        Set(controller.wheelslipController, "numberOfPoweredAxlesPort", Blank<Port>());
        foreach (string axle in new[] { "Axle_F", "Axle_R" }) if (root.Find(axle).GetComponent<Bogie>() == null) root.Find(axle).gameObject.AddComponent<Bogie>();
        root.Find("[sim]/poweredAxles").gameObject.AddComponent<ConfigurablePortDefinition>();
        var body = root.Find("LocoS282A_Body");
        if (body.GetComponent<LODGroup>() == null)
        {
            var group = body.gameObject.AddComponent<LODGroup>();
            int Level(Transform part)
            {
                for (var t = part; t != body; t = t.parent) if (t.name.StartsWith("Static_LOD")) return t.name[10] - '0';
                return part.name.EndsWith("_LOD1") ? 1 : 0;
            }
            var levels = body.GetComponentsInChildren<Renderer>(true).ToLookup(r => Level(r.transform));
            group.SetLODs(Enumerable.Range(0, 4).Select(i => new LOD(.6f / (i + 1) / (i + 1), levels[i].ToArray())).ToArray());
        }
    }

    static void AddBrakeShoes(TrainCar car)
    {
        var splitter = lms.GetType("LocoMeshSplitter.MeshSplitters.S282A.S282ABrakeShoeMeshSplitter", true);
        var init = splitter.GetMethod("Init", F);
        if (init != null) init.Invoke(null, null);
        var shoes = (GameObject)splitter.GetProperty("BrakeShoes", F).GetValue(null);
        foreach (var side in new[] { "L", "R" })
        {
            var copy = UnityEngine.Object.Instantiate(shoes, car.transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain " + side));
            foreach (var r in copy.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = FitMaterial("380");
            copy.SetActive(true);
        }
        car.transform.Find("LocoS282A_Body/Static_LOD0/s282_brake_shoes").gameObject.SetActive(false);
    }

    // One native keyframe (fifteen per turn) on both drives, a quarter turn apart, then the
    // production retargets' own frame update.
    static void Pose(TrainCar car, JObject animation, string clipName, int frame)
    {
        var clip = animation["clips"].First(c => (string)c["name"] == "LocoS282A_Drivetrain" + clipName);
        foreach (var (side, offset) in new[] { ("R", 0), ("L", 11) })
        {
            var drive = car.transform.Find("LocoS282A_Body/MovingParts_LOD0/LocoS282A_Drivetrain " + side);
            var values = clip["frames"][(frame + offset) % 15]["values"];
            foreach (var bind in clip["bindings"])
            {
                var part = drive.Find((string)bind["path"]); if (part == null) continue;
                var keys = bind["indices"].Select((i, k) => (float?)values[(string)i] ?? (float)bind["first"][k]).ToArray();
                if ((int)bind["attribute"] == 1) part.localPosition = new Vector3(keys[0], keys[1], keys[2]);
                else if ((int)bind["attribute"] == 2) part.localRotation = new Quaternion(keys[0], keys[1], keys[2], keys[3]).normalized;
                else part.localScale = new Vector3(keys[0], keys[1], keys[2]);
            }
        }
        foreach (string name in new[] { "PoweredWheelRotater", "DriveRetarget", "ThreeCylinderInsideMotion" })
        {
            var type = core.GetType("RearrangedS282." + name); if (type == null || !typeof(Component).IsAssignableFrom(type)) continue;
            foreach (var item in car.GetComponentsInChildren(type, false)) type.GetMethod("LateUpdate", F).Invoke(item, null);
        }
    }

    static object Do(object runner, string name, params object[] args)
    {
        Mark(name); return Call(T("WheelRearranger"), name, runner, args);
    }

    static JArray Point(Vector3 p) => new JArray(Math.Round(p.x, 4), Math.Round(p.y, 4), Math.Round(p.z, 4));

    // Every drawn detailed part with its car-space bounds, for clearances and link stations.
    static JArray Parts(TrainCar car)
    {
        var list = new JArray();
        foreach (var filter in car.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer = filter.GetComponent<Renderer>();
            if (renderer == null || !renderer.enabled || filter.sharedMesh == null || !filter.sharedMesh.isReadable || filter.sharedMesh.triangles.Length == 0) continue;
            bool active = true; string path = filter.name;
            for (var t = filter.transform; t != car.transform && t != null; t = t.parent) { if (!t.gameObject.activeSelf) active = false; if (t != filter.transform) path = t.name + "/" + path; }
            if (!active || path.Contains("_LOD1") || path.Contains("_LOD2") || path.Contains("_LOD3") || path.Contains("modelLOD1")) continue;
            var bounds = UsedBounds(filter.sharedMesh, filter.transform, car.transform);
            list.Add(new JObject { ["path"] = path, ["at"] = Point(car.transform.InverseTransformPoint(filter.transform.position)), ["min"] = Point(bounds.min), ["max"] = Point(bounds.max) });
        }
        return list;
    }

    public static IEnumerator RunArrangement(string output)
    {
        progressPath = Path.Combine(Path.GetDirectoryName(output), "progress.txt");
        string dir = Path.GetDirectoryName(typeof(ArrangementFitProbe).Assembly.Location);
        var config = JObject.Parse(File.ReadAllText(Path.Combine(dir, "recipe-config.json")));
        int id = (int)config["arrangement"]; bool three = (bool)config["threeCylinder"];
        var inspect = InspectBodyNative.Run(Path.Combine(Path.GetDirectoryName(output), "inspect.json")); while (inspect.MoveNext()) yield return inspect.Current;
        foreach (string dependency in new[] { "DVLangHelper.Data.dll", "DVLangHelper.Runtime.dll" }) Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName((string)config["cc"]), "DVLangHelper", dependency));
        Assembly.LoadFrom(Path.Combine((string)config["cc"], "CarChanger.Common.dll"));
        var cc = Assembly.LoadFrom(Path.Combine((string)config["cc"], "CarChanger.Game.dll"));
        core = Assembly.LoadFrom((string)config["core"]); lms = Assembly.LoadFrom(Path.Combine((string)config["lms"], "LocoMeshSplitter.dll"));
        data = JObject.Parse(File.ReadAllText((string)config["native"]));
        fitMaterialData = JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"], "native-materials.json")));
        T("Main").GetProperty("ModPath", F).GetSetMethod(true).Invoke(null, new object[] { (string)config["mod"] + Path.DirectorySeparatorChar });
        var logger = T("Main").GetProperty("Logger", F); logger.GetSetMethod(true).Invoke(null, new[] { Activator.CreateInstance(logger.PropertyType, new object[] { "ArrangementFit" }) });
        var paths = Activator.CreateInstance(T("MeshExportPaths"), F, null, new object[] { (string)config["mod"], Directory.GetParent((string)config["managed"]).FullName }, null);
        T("MeshFinder").GetField("exportPaths", F).SetValue(null, paths);
        var harmony = new Harmony("s282.arrangement.fit.fixture");
        harmony.Patch(T("S282Target").GetMethod("IsCanonical", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Canonical", F)));
        harmony.Patch(T("WheelRearranger").GetMethod("AddInspectionTruckFrame", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("TruckFrame", F)));
        harmony.Patch(T("WheelRearranger").GetMethod("ApplyDriverQuartering", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        harmony.Patch(typeof(WheelslipSparksController.WheelSparksDefinition).GetMethod("Init", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        var template = Template(); AddNativeVisuals(template, JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"], "native-mesh-attributes.json"))));
        foreach (var path in JObject.Parse(File.ReadAllText(Path.Combine((string)config["materials"], "native-particle-paths.json")))["paths"])
        {
            var particle = template.transform.Find((string)path).gameObject.AddComponent<ParticleSystem>(); var main = particle.main; main.playOnAwake = false;
            var emission = particle.emission; emission.enabled = false;
        }
        Call("BodyLengthRecipe", "RegisterNative", template); var car = Rig(template); car.carLivery.prefab = template; SeedExplosion(car, cc);
        AddStandIns(car); AddBrakeShoes(car);
        var finder = T("MeshFinder").GetProperty("Instance", F).GetValue(null);
        truckMesh = (Mesh)Call(T("MeshFinder"), "ReadableRetargetMesh", finder, new Mesh { name = "bogie2_LOD0" });
        yield return null;

        var runner = car.gameObject.AddComponent(T("WheelRearranger")); Set(runner, "loco", car);
        // The layout code reads what is shown, so the car must be active. Its stand-ins never wake.
        foreach (var type in car.GetComponentsInChildren<MonoBehaviour>(true).Concat(car.interior.GetComponentsInChildren<MonoBehaviour>(true))
            .Where(c => c != null).Select(c => c.GetType()).Append(T("WheelRearranger")).Distinct())
            for (var t = type; t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                foreach (string message in new[] { "Awake", "OnEnable", "Start", "OnDisable", "Update", "FixedUpdate", "LateUpdate", "OnDestroy" })
                {
                    var method = t.GetMethod(message, F | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                    if (method != null && !method.IsAbstract && method.ReturnType == typeof(void) && !t.IsGenericType)
                        harmony.Patch(method, prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
                }
        // Loco Mesh Splitter's own component, without its game-only constructor, so it moves its parts itself.
        var loader = lms.GetType("LocoMeshSplitter.MeshLoaders.S282AMeshLoader", true);
        harmony.Patch(loader.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).Single(), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        var gadgets = loader.GetField("cpm", F).FieldType;
        harmony.Patch(gadgets.GetMethod("ReloadAllGadgetMeshTransforms", F), prefix: new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Skip", F)));
        var splitter = car.gameObject.AddComponent(loader); Set(splitter, "Car", car); Set(splitter, "cpm", car.gameObject.AddComponent(gadgets));
        foreach (int lod in new[] { 0, 1 }) Set(splitter, "SplitLocoBodyLOD" + lod, car.transform.Find("LocoS282A_Body/Static_LOD" + lod + "/s282a_split_body(Clone)"));
        Set(runner, "splitS282A", splitter);
        Mark("activate"); car.gameObject.SetActive(true);
        var field = T("Main").GetField("settings", F);
        var options = Activator.CreateInstance(field != null ? field.FieldType : T("Main").GetProperty("settings", F).PropertyType, true);
        if (field != null) field.SetValue(null, options); else T("Main").GetProperty("settings", F).GetSetMethod(true).Invoke(null, new[] { options });
        options = T("WheelRearranger").GetProperty("ArrangementSettings", F).GetValue(runner);
        Check(options != null, "Default arrangement settings exist");
        if (three) Set(options, "threeCylinderArrangements", new[] { id });
        foreach (string step in new[] { "SetupBody", "SetupLubrication", "SetupAir", "SetupFrontBogie", "SetupRearBogie", "SetupDrivers", "CacheDriverLayouts",
            "CacheDrivenSprings", "CacheConnectingRodSpacing", "CacheOilCupMounts", "CacheCylinderCasings", "CacheSteamConnections",
            "SetupPacificHudsonValveGear", "SetupArticulatedGeometry" }) Do(runner, step);
        yield return null;

        var recipe = Call("BodyLengthRecipe", "Native", id); object layout = null, body = null;
        if (recipe != null)
        {
            Call("BodyLengthRestoration", "RestoreEarly", car, recipe); yield return null;
            layout = Get(recipe, "Layout"); body = Call("BodyLengthPresentation", "Begin", car, layout);
        }
        Do(runner, "PrepareThreeCylinder", id);
        Do(runner, "ApplyLegacyGeometry", id);
        float radius = (float)Get(car.SimController.drivingForce, "wheelRadius");
        Do(runner, "ApplyScaledLeadBogie", id);
        Do(runner, "ApplyLargeDriverClearance", id, radius);
        Do(runner, "ApplyHighSpeedDriverScale", id, radius);
        Do(runner, "ApplyHighSpeedLead", id);
        Do(runner, "ApplyExpressSetback", id);
        Do(runner, "ApplyAdriaticGeometry", id);
        Do(runner, "ApplyDriverLayout", id);
        Do(runner, "SeatAdriaticDriverFittings", id);
        Do(runner, "ApplyConnectingRodSpacing", id, Do(runner, "CentreFourCoupledCylinders", id));
        Do(runner, "ApplyNativeCylinders", id);
        Do(runner, "ApplyTwelveSmallCylinderAdvance", id);
        Mark("ApplyPacificHudsonValveGear");
        T("WheelRearranger").GetMethod("ApplyPacificHudsonValveGear", F).Invoke(runner, new object[] { true, false });
        Do(runner, "AlignAdditionalPoweredAxles", id);
        Do(runner, "ApplyCylinderCasings", id);
        Do(runner, "ApplyFranklinDriverPins", id);
        Do(runner, "ApplySteamConnections", id);
        if (body != null) Do(runner, "FinishBodyFittings", body, layout);

        Do(runner, "ApplyDrivenSprings", id);
        Set(runner, "currentWA", Enum.ToObject(T("WheelArrangementType"), id));
        Do(runner, "ClearDriverGuidePlates", id);
        Do(runner, "ApplyHiddenNativeLinkages", id);
        Do(runner, "ApplyReverserLinks", id);
        if (three) Do(runner, "ApplyThreeCylinder", id, 0f);
        int frame = (int)config["crankFrame"];
        if (frame >= 0)
        {
            var animation = JObject.Parse(File.ReadAllText((string)config["animation"]));
            // All fifteen positions must solve; the last one is drawn.
            for (int i = 1; i <= 15; i++) { Mark("Pose " + (frame + i) % 15); Pose(car, animation, (string)config["clip"], (frame + i) % 15); }
        }
        if(id==59)TankFit(car,runner,(string)config["tankDonor"]);
        ExportFit(car, Path.Combine(Path.GetDirectoryName(output), "native-fit.json"));
        File.WriteAllText(output, new JObject { ["passed"] = true, ["arrangement"] = id, ["threeCylinder"] = three, ["checks"] = checks, ["crankFrame"] = frame,
            ["driverRadius"] = (float)Get(car.SimController.drivingForce, "wheelRadius"),
            ["scope"] = "Production geometry methods on the exact native mesh hierarchy; inert simulation. Not gameplay.", ["parts"] = Parts(car) }.ToString());
    }
}
