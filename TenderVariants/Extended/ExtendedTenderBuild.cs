using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CCL.Types;
using CCL.Types.Components;
using CCL.Types.Proxies;
using CCL.Types.Proxies.Controls;
using CCL.Types.Proxies.Indicators;
using CCL.Types.Proxies.Interaction;
using CCL.Types.Proxies.Resources;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class ExtendedTenderBuild
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.Instance | BindingFlags.Static;

    [Serializable] private class Geometry
    {
        public bool shortened;
        public float front, rear, frontTruck, rearTruck, radius, pitch, waterTarget;
        public string Id => shortened ? "RearrangedS282_ShortenedTender" : "RearrangedS282_ExtendedTender";
        public string Name => shortened ? "S282T Short" : "S282T Long";
        public string Generated => shortened ? "Assets/ShortenedTenderGeometry" : "Assets/ExtendedTenderGeometry";
        public int AxlesPerBogie => shortened ? 1 : 3;
        public float WaterCapacity => shortened ? 30000f : 36000f;
        public float CoalCapacity => shortened ? 5000f : 10000f;
        public float[] lamp;
        public float[] leftBufferAnchor, rightBufferAnchor;
        public ControlPose handbrake, brakeRelease;
        public float[] waterOrigin, hatchPosition, hatchRotation;
        public BoxPose[] hatchBoxes;
        public BoxPose hatchBlocker, shovelTrigger;
        public Part[] meshes;
        public Surface[] materials;
        public CollisionBox[] collisionBoxes;
    }

    [Serializable] private class Part
    {
        public string file, name, group;
        public int lod;
        public int[] materials;
    }

    [Serializable] private class ControlPose { public float[] position, rotation; }
    [Serializable] private class Surface { public int id; public string main, metal; }
    [Serializable] private class CollisionBox { public string name; public float[] center, size; }
    [Serializable] private class BoxPose { public string name; public float[] position, rotation, center, size; }
    private static readonly Dictionary<int, string> NativeMaterials = new Dictionary<int, string> {
        { 7, "Coal" }, { 382, "LocoS282A_Interior" }, { 389, "LocoS282B_Body" },
        { 390, "LocoS282B_TenderWater" }, { 398, "bogie2" }, { 408, "headlights" }
    };

    public static void Run()
    {
        string input = Environment.GetEnvironmentVariable("S282_TENDER_INPUT");
        string output = Environment.GetEnvironmentVariable("S282_TENDER_OUTPUT");
        if (!Directory.Exists(input) || string.IsNullOrWhiteSpace(output))
            throw new ArgumentException("Set S282_TENDER_INPUT and S282_TENDER_OUTPUT.");
        Directory.CreateDirectory(output);
        var geometry = JsonUtility.FromJson<Geometry>(File.ReadAllText(Path.Combine(input, "geometry.json")));
        var wizard = Creator("CarWizard");
        string folder = $"Assets/_CCL_CARS/{geometry.Name}";
        string generated = geometry.Generated;
        string id = geometry.Id;
        if (AssetDatabase.IsValidFolder(folder) || AssetDatabase.IsValidFolder(generated))
            throw new InvalidOperationException("Use an authoring project without existing assets for this tender variant.");
        var settings = Activator.CreateInstance(wizard.GetNestedType("CarSettings", Flags));
        Set(settings, "Kind", 3);
        Set(settings, "ID", id);
        Set(settings, "Name", geometry.Name);
        Set(settings, "BaseCarType", 8);
        var packSettings = Activator.CreateInstance(wizard.GetNestedType("PackSettings", Flags));
        Set(packSettings, "Author", "JimTaplin");
        wizard.GetMethod("CreateNewCar", Flags).Invoke(null, new[] { settings, packSettings });

        AssetDatabase.CreateFolder("Assets", Path.GetFileName(generated));
        var type = AssetDatabase.LoadAssetAtPath<CustomCarType>($"{folder}/{id}_cartype.asset");
        var livery = AssetDatabase.LoadAssetAtPath<CustomCarVariant>($"{folder}/{id}_livery.asset");
        var pack = AssetDatabase.LoadAssetAtPath<CustomCarPack>($"{folder}/{id}_pack.asset");
        pack.Version = "1.0.8";
        EditorUtility.SetDirty(pack);
        type.wheelRadius = geometry.radius;
        type.mass = geometry.shortened ? 22000f : 31000f;
        livery.FrontBogie = livery.RearBogie = BogieType.Custom;
        livery.HideFrontCoupler = true;
        if (geometry.shortened) livery.BufferType = BufferType.Custom;

        string template = $"{folder}/{id}_template.prefab";
        var placeholder = SaveMaterial(generated, "Native tender material placeholder", new Color(.19f, .18f, .17f), 0);
        var root = PrefabUtility.LoadPrefabContents(template);
        Dictionary<Part, Mesh> meshes;
        try
        {
            meshes = geometry.meshes.Where(p => p.group != "preview").ToDictionary(p => p, p => ReadMesh(input, p, generated));
            var model = root.transform.Find("Model");
            Clear(model);
            // Car Creator adds stock-length cylinders here. Both bodies
            // already include the positioned native rear stems in their LODs.
            var placeholderStems = root.transform.Find("[BufferStems]");
            if (placeholderStems != null) Object.DestroyImmediate(placeholderStems.gameObject);
            var bodyParts = new Dictionary<Part, MeshRenderer>();
            foreach (var p in meshes.Keys.Where(p => p.group == "body"))
            {
                var renderer = DrawNative(model, p.name, p, meshes[p], placeholder);
                bodyParts.Add(p, renderer);
            }
            SetLods(model.gameObject, bodyParts.Select(p => (p.Key.lod, (Renderer)p.Value)), .48f, .18f, .075f, .025f);
            BuildTruck(root.transform.Find("BogieF"), geometry.frontTruck, geometry, meshes, placeholder);
            BuildTruck(root.transform.Find("BogieR"), geometry.rearTruck, geometry, meshes, placeholder);
            ConfigureColliders(root.transform, geometry, meshes);

            // CCL places its actual S282B coupling components .249 m outside
            // these rigs. Keep the stock S282 cab connection in car space.
            var frontRig = root.transform.Find("[coupler_rig_front]");
            var rearRig = root.transform.Find("[coupler_rig_rear]");
            frontRig.localPosition = new Vector3(0, 1.05f, geometry.front - .249f);
            rearRig.localPosition = new Vector3(0, 1.05f, geometry.rear + .249f);
            if (geometry.shortened)
            {
                // CCL's default branch does not recognize the S282B's plain
                // HookPlate and positions the heads using a generic offset.
                // Its custom branch moves the plate and installs our shifted
                // stock heads on its moving buffers, replacing the donor heads.
                Clear(rearRig);
                var rig = Child(rearRig, "BuffersAndChainRig", Vector3.zero);
                Child(rig, "buffer anchor left", Vec(geometry.leftBufferAnchor));
                Child(rig, "buffer anchor right", Vec(geometry.rightBufferAnchor));
                foreach (var part in meshes.Where(p => p.Key.group == "buffer"))
                {
                    var head = DrawNative(rearRig, part.Key.name, part.Key, part.Value, placeholder);
                    head.transform.SetPositionAndRotation(root.transform.position, root.transform.rotation);
                }
            }
            var shadow = root.transform.Find("AOShadow");
            shadow.localPosition = new Vector3(0, shadow.localPosition.y, (geometry.front + geometry.rear) * .5f);
            shadow.localScale = new Vector3(3.2f, shadow.localScale.y, geometry.front - geometry.rear + 1);
            foreach (var side in new[] { 1, 2 })
            {
                var plate = root.transform.Find("[car plate anchor" + side + "]");
                Clear(plate);
                plate.localPosition = new Vector3(side == 1 ? 1.51f : -1.51f, 1.507f, geometry.shortened ? -3.271f : -6.511f);
                plate.localRotation = Quaternion.Euler(0, side == 1 ? 0 : 180, 0);
            }

            BuildSimulation(root, geometry);
            var lens = bodyParts.Single(p => p.Key.name == "s282_tender_light_glass" ||
                                             p.Key.name == "ext headlights_glass_R").Value;
            BuildLamp(root.transform, Vec(geometry.lamp), lens, placeholder);
            AssertPrefab(root, geometry);
            PrefabUtility.SaveAsPrefabAsset(root, template);


        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        ConfigureServicing(livery.externalInteractablesPrefab, geometry, meshes, placeholder);
        type.ForceValidation();
        livery.ForceValidation();
        EditorUtility.SetDirty(type);
        EditorUtility.SetDirty(livery);
        AssetDatabase.SaveAssets();

        var exporter = Creator("ExportPackWizard");
        var requirements = (Array)exporter.GetMethod("GetRequirements", Flags).Invoke(null, new object[] { pack });
        foreach (var dependency in requirements)
        {
            var dependencyType = dependency.GetType();
            if ((string)dependencyType.GetField("Id", Flags).GetValue(dependency) != "DVCustomCarLoader") continue;
            // UMM can activate this data-only folder with no CCL installed.
            // With CCL active, LoadAfter ensures its importer sees activation.
            var kind = dependencyType.GetField("Type", Flags);
            kind.SetValue(dependency, Enum.Parse(kind.FieldType, "Optional"));
        }
        exporter.GetMethod("Export", Flags).Invoke(null, new object[] { pack, output, requirements });
        if (!File.Exists(Path.Combine(output, "ccl_bundle")) ||
            !File.ReadAllText(Path.Combine(output, "Info.json")).Contains("DVCustomCarLoader"))
            throw new InvalidOperationException("The CCL exporter did not write the bundle and loader requirement.");
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            RenderExisting();
        Debug.Log($"{geometry.Name} validated and exported. {2 * geometry.AxlesPerBogie} axles, " +
                  $"{geometry.WaterCapacity:F0} L water, {geometry.CoalCapacity:F0} kg coal.");
    }

    public static void RenderExisting()
    {
        string input = Environment.GetEnvironmentVariable("S282_TENDER_INPUT");
        string output = Environment.GetEnvironmentVariable("S282_TENDER_OUTPUT");
        var geometry = JsonUtility.FromJson<Geometry>(File.ReadAllText(Path.Combine(input, "geometry.json")));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_CCL_CARS/{geometry.Name}/{geometry.Id}_template.prefab");
        var preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var body = geometry.meshes.Where(p => p.group == "body").ToDictionary(p => p,
            p => preview.transform.Find("Model/" + p.name).GetComponent<MeshRenderer>());
        foreach (var renderer in preview.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            var part = geometry.meshes.FirstOrDefault(p => (p.group == "truck" || p.group == "wheel") &&
                mesh == AssetDatabase.LoadAssetAtPath<Mesh>($"{geometry.Generated}/{p.file}.asset"));
            if (part != null) body.Add(new Part { materials = part.materials }, renderer);
        }
        var fittings = geometry.meshes.Where(p => p.group == "preview")
            .ToDictionary(p => p, p => ReadMesh(input, p));
        Preview(preview, geometry, input, output, fittings,
            geometry.materials.ToDictionary(m => m.id), body);
    }

    private static void BuildTruck(Transform truck, float z, Geometry spec, Dictionary<Part, Mesh> meshes,
                                   Material placeholder)
    {
        truck.localPosition = new Vector3(0, 0, z);
        var carrier = truck.Find("bogie_car");
        carrier.localPosition = Vector3.zero;
        var axles = carrier.Cast<Transform>().Where(t => t.name == "[axle]").ToList();
        while (axles.Count < spec.AxlesPerBogie)
            axles.Add(Object.Instantiate(axles[0].gameObject, carrier).transform);
        axles = axles.Take(spec.AxlesPerBogie).ToList();
        var contact = carrier.Find("ContactPoints");
        foreach (Transform point in contact)
        {
            var p = point.localPosition;
            point.localPosition = new Vector3(p.x, p.y, point.name.StartsWith("F") ? spec.pitch : -spec.pitch);
        }
        foreach (Transform child in carrier.Cast<Transform>().Where(t => t != contact && !axles.Contains(t)).ToArray())
            Object.DestroyImmediate(child.gameObject);
        var renderers = new List<(int, Renderer)>();
        foreach (var part in meshes.Where(p => p.Key.group == "truck"))
            renderers.Add((part.Key.lod, DrawNative(carrier, part.Key.name, part.Key, part.Value, placeholder)));
        for (int i = 0; i < axles.Count; i++)
        {
            var axle = axles[i];
            axle.name = "[axle]";
            axle.localPosition = new Vector3(0, spec.radius, ((spec.AxlesPerBogie - 1) * .5f - i) * spec.pitch);
            axle.localRotation = Quaternion.identity;
            axle.localScale = Vector3.one;
            Clear(axle);
            foreach (var p in meshes.Keys.Where(p => p.group == "wheel"))
                renderers.Add((p.lod, DrawNative(axle, "Spoked wheelset " + p.lod, p, meshes[p], placeholder)));
        }
        SetLods(carrier.gameObject, renderers, .32f, .025f);
    }

    private static MeshRenderer DrawNative(Transform parent, string name, Part part, Mesh mesh, Material placeholder)
    {
        var renderer = Draw(parent, name, mesh, part.materials.Select(_ => placeholder).ToArray());
        var grabber = renderer.gameObject.AddComponent<MaterialGrabberRenderer>();
        grabber.RenderersToAffect = new Renderer[] { renderer };
        grabber.Replacements = part.materials.Select((id, index) => new MaterialGrabberRenderer.IndexToName {
            RendererIndex = index, ReplacementName = NativeMaterials[id]
        }).ToArray();
        grabber.OnValidate();
        return renderer;
    }

    private static void ConfigureColliders(Transform root, Geometry spec, Dictionary<Part, Mesh> meshes)
    {
        var groups = root.Find("[colliders]");
        foreach (Transform group in groups) Clear(group);
        foreach (var box in spec.collisionBoxes)
        {
            var size = Vec(box.size);
            if (!(size.x > 0f && size.y > 0f && size.z > 0f))
                throw new InvalidOperationException($"Non-positive {box.name} box size: {size}.");
            var target = Child(groups.Find($"[{box.name}]"), box.name, Vec(box.center)).gameObject;
            target.AddComponent<BoxCollider>().size = size;
            // Service stations only detect colliders tagged MainTriggerCollider, as on
            // the stock tender. CCL's component applies that game tag at spawn.
            if (box.name == "collision") target.AddComponent<ServiceCollider>();
        }
        foreach (var part in meshes.Where(p => p.Key.group == "contact"))
            Child(groups.Find($"[{part.Key.name}]"), part.Key.name, Vector3.zero).gameObject
                .AddComponent<MeshCollider>().sharedMesh = part.Value;
        var bogies = groups.Find("[bogies]");
        foreach (var c in bogies.GetComponents<Collider>()) Object.DestroyImmediate(c);
        foreach (float z in new[] { spec.frontTruck, spec.rearTruck })
        {
            var collider = bogies.gameObject.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0, spec.shortened ? spec.radius : .48f, z);
            collider.direction = 2;
            collider.radius = spec.shortened ? .49f : .58f;
            collider.height = 2 * Mathf.Max(collider.radius, spec.pitch + spec.radius);
        }
    }

    private static void BuildSimulation(GameObject root, Geometry spec)
    {
        var creator = Activator.CreateInstance(Creator("SimSetup.TenderSimCreator"), Flags, null, new object[] { root }, null);
        creator.GetType().GetMethod("CreateSimForBasis", Flags).Invoke(creator, new object[] { 0 });
        var sim = root.transform.Find("[sim]");
        var water = sim.Find("water").GetComponent<ResourceContainerProxy>();
        var coal = sim.Find("coal").GetComponent<ResourceContainerProxy>();
        if (water.capacity != 30000f || coal.capacity != 10000f)
            throw new InvalidOperationException("The Car Creator tender simulation no longer matches the S282 baseline.");
        water.defaultValue = water.capacity = spec.WaterCapacity;
        coal.defaultValue = coal.capacity = spec.CoalCapacity;
        var hatch = Child(sim, "hatch", Vector3.zero).gameObject.AddComponent<ExternalControlDefinitionProxy>();
        hatch.ID = "hatch";
        hatch.saveState = true;

        // Car Creator 3.1.9 writes this particular port reference backwards.
        var connections = new SerializedObject(sim.GetComponent("SimConnectionsDefinitionProxy"));
        var references = connections.FindProperty("portReferenceConnections");
        for (int i = 0; i < references.arraySize; i++)
        {
            var entry = references.GetArrayElementAtIndex(i);
            var reference = entry.FindPropertyRelative("portReferenceId");
            var port = entry.FindPropertyRelative("portId");
            if (reference.stringValue == "dynamoFlowDummy.DYNAMO_FLOW_NORMALIZED" &&
                port.stringValue == "electronicsFuseControllerDummy.CONTROLLING_PORT")
                (reference.stringValue, port.stringValue) = (port.stringValue, reference.stringValue);
        }
        connections.ApplyModifiedPropertiesWithoutUndo();
        var loader = root.AddComponent<KeepCoupledInteriorLoaded>();
        loader.KeepFrontCoupledLoaded = true;
    }

    private static void ConfigureServicing(GameObject prefab, Geometry spec, Dictionary<Part, Mesh> meshes, Material placeholder)
    {
        string path = AssetDatabase.GetAssetPath(prefab);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (Transform marker in root.transform.Cast<Transform>()
                .Where(t => t.name.StartsWith("[brake ", StringComparison.Ordinal)).ToArray())
                Object.DestroyImmediate(marker.gameObject);
            PlaceControl("[brake s282]", spec.handbrake);
            PlaceControl("[brake release]", spec.brakeRelease);
            AddResource("Water target", new Vector3(0, 2.87f, spec.waterTarget), new Vector3(1.60f, .05f, .55f), 20);
            AddResource("Coal target", new Vector3(0, 2.28f, spec.shortened ? -1.60f : -2.65f),
                new Vector3(2.80f, .05f, spec.shortened ? 1.45f : 2.70f), 21);
            var shovelTrigger = AddBox(root.transform, spec.shovelTrigger);
            shovelTrigger.isTrigger = true;
            var coal = shovelTrigger.gameObject;
            coal.layer = (int)DVLayer.Train_Interior;
            coal.AddComponent<InteriorNonStandardLayerProxy>().Layer = DVLayer.Train_Interior;
            // Desktop item use raycasts Inventory, skipping the physical Train_Interior trigger.
            var desktop = Child(coal.transform, "coal pile trigger interactablelayer", Vector3.zero).gameObject;
            desktop.layer = (int)DVLayer.Inventory;
            desktop.AddComponent<InteriorNonStandardLayerProxy>().Layer = DVLayer.Inventory;
            var desktopTrigger = desktop.AddComponent<BoxCollider>();
            desktopTrigger.center = shovelTrigger.center;
            desktopTrigger.size = shovelTrigger.size;
            desktopTrigger.isTrigger = true;
            coal.AddComponent<ItemUseTargetProxy>().targetColliders = new Collider[] { shovelTrigger, desktopTrigger };
            Set(AddProxy(coal, "Controls.ShovelCoalPileProxy"), "coalChunkMass", 48f);
            BuildResourceIndicators(root.transform, spec, meshes, placeholder);
            BuildWaterHatch(root.transform, spec, meshes, placeholder);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        void PlaceControl(string name, ControlPose pose)
        {
            var marker = Child(root.transform, name, Vec(pose.position));
            marker.localRotation = Rotation(pose.rotation);
        }

        void AddResource(string name, Vector3 position, Vector3 size, int type)
        {
            var target = Child(root.transform, name, position).gameObject;
            SetRefillLayer(target);
            var trigger = target.AddComponent<BoxCollider>();
            trigger.size = size;
            trigger.isTrigger = true;
            Set(target.AddComponent<LocoResourceReceiverProxy>(), "resourceType", type);
        }
    }

    private static void BuildResourceIndicators(Transform root, Geometry spec, Dictionary<Part, Mesh> meshes, Material placeholder)
    {
        var coal = Child(root, "Coal load", Vector3.zero);
        var stages = meshes.Where(p => p.Key.group == "coal").OrderBy(p => p.Key.lod)
            .Select(p => DrawNative(coal, p.Key.name, p.Key, p.Value, placeholder).gameObject).ToArray();
        foreach (var stage in stages) stage.SetActive(false);
        var modelChanger = coal.gameObject.AddComponent<IndicatorModelChangerProxy>();
        modelChanger.indicatorModels = stages;
        modelChanger.switchPercentage = new[] { .2f, .4f, .6f, .8f };
        coal.gameObject.AddComponent<IndicatorPortReaderProxy>().portId = "coal.NORMALIZED";

        var water = Child(root, "Water load", Vec(spec.waterOrigin));
        var surface = Child(water, "Water scaler", Vector3.zero);
        var part = meshes.Single(p => p.Key.group == "water");
        DrawNative(surface, part.Key.name, part.Key, part.Value, placeholder);
        var scaler = water.gameObject.AddComponent<IndicatorScalerProxy>();
        scaler.indicatorToScale = surface;
        scaler.startScale = surface.localScale = new Vector3(1f, 0f, 1f);
        scaler.endScale = new Vector3(1f, 145f, 1f);
        water.gameObject.AddComponent<IndicatorPortReaderProxy>().portId = "water.NORMALIZED";
    }

    private static void BuildWaterHatch(Transform root, Geometry spec, Dictionary<Part, Mesh> meshes, Material placeholder)
    {
        var door = Child(root, "Water hatch", Vec(spec.hatchPosition));
        door.localRotation = Rotation(spec.hatchRotation);
        SetLods(door.gameObject, meshes.Where(p => p.Key.group == "hatch")
            .Select(p => (p.Key.lod, (Renderer)DrawNative(door, p.Key.name, p.Key, p.Value, placeholder))),
            .10f, .025f);

        var colliders = Child(door, "Colliders", Vector3.zero);
        var handle = Child(colliders, "handle", new Vector3(0f, .0553f, -.5f)).gameObject;
        var grip = handle.AddComponent<CapsuleCollider>();
        grip.direction = 0;
        grip.radius = .035f;
        grip.height = .25f;
        var lever = door.gameObject.AddComponent<LeverProxy>();
        lever.colliderGameObjects = new[] { handle }
            .Concat(spec.hatchBoxes.Select(box => AddBox(colliders, box).gameObject)).ToArray();
        lever.interactionPoint = Child(door, "Interaction point", new Vector3(0f, .08f, -.5f));
        lever.rigidbodyDrag = 4f;
        lever.notches = 2;
        lever.jointAxis = Vector3.right;
        lever.jointLimitMax = 125f;
        lever.jointSpring = 175f;
        lever.jointDamper = 17.5f;
        lever.scrollWheelHoverScroll = 80f;

        var area = Child(root, "Water hatch interaction area", new Vector3(0f, 3f, spec.waterTarget)).gameObject;
        var trigger = area.AddComponent<BoxCollider>();
        trigger.size = new Vector3(1.6f, .025f, .6f);
        trigger.isTrigger = true;
        area.SetActive(false);
        lever.nonVrStaticInteractionArea = area.AddComponent<StaticInteractionAreaProxy>();
        door.gameObject.AddComponent<InteractablePortFeederProxy>().portId = "hatch.EXT_IN";

        var blocker = AddBox(door, spec.hatchBlocker);
        blocker.isTrigger = true;
        SetRefillLayer(blocker.gameObject);
    }

    private static void SetRefillLayer(GameObject target)
    {
        target.layer = (int)DVLayer.Laser_Pointer_Target;
        target.AddComponent<InteriorNonStandardLayerProxy>().Layer = DVLayer.Laser_Pointer_Target;
    }

    private static BoxCollider AddBox(Transform parent, BoxPose spec)
    {
        var child = Child(parent, spec.name, Vec(spec.position));
        child.localRotation = Rotation(spec.rotation);
        var box = child.gameObject.AddComponent<BoxCollider>();
        box.center = Vec(spec.center);
        box.size = Vec(spec.size);
        return box;
    }

    private static void BuildLamp(Transform root, Vector3 position, MeshRenderer lens, Material unlit)
    {
        var lights = Child(root, "[headlights]", Vector3.zero).gameObject;
        var controller = AddProxy(lights, "Headlights.HeadlightsMainControllerProxy");
        Set(controller, "headlightControlFrontId", "headlightsControlFront.EXT_IN");
        Set(controller, "headlightControlRearId", "headlightsControlRear.EXT_IN");
        Set(controller, "powerFuseId", "fusebox.ELECTRONICS_MAIN");
        // HeadlightsMainController.Init calls GetComponentInParent<CarLightsOptimizer>().Initialize()
        // without a null check; CCL only creates one from this proxy. Without it the spawned tender
        // stops in TrainCar.Awake (1.0.1, James's 3.2.0.10 tender swaps).
        var optimizer = AddProxy(lights, "Headlights.CarLightsOptimizerProxy");
        SetList(optimizer, "headLightGlass", lens.gameObject);

        var lamp = Child(lights.transform, "Rear lamp", position);
        lamp.localRotation = Quaternion.Euler(3, 180, 0);
        var light = lamp.gameObject.AddComponent<Light>();
        light.type = LightType.Spot;
        light.range = 90;
        light.spotAngle = 32;
        light.intensity = 2.4f;
        light.enabled = false;
        var lensProxy = AddProxy(lamp.gameObject, "Headlights.HeadlightProxy");
        Set(lensProxy, "headlightRenderer", lens);
        Set(lensProxy, "emissionMaterialUnlit", unlit);
        Set(lensProxy, "emissionMaterialLit", unlit);
        var grab = lamp.gameObject.AddComponent<MaterialGrabber>();
        grab.ScriptToAffect = lensProxy;
        grab.Replacements = new[] {
            new ResourceReplacement { FieldName = "emissionMaterialLit", ReplacementName = "headlights_lit" },
            new ResourceReplacement { FieldName = "emissionMaterialUnlit", ReplacementName = "headlights" }
        };
        grab.OnValidate();
        var sub = AddProxy(Child(lights.transform, "Rear white light", Vector3.zero).gameObject,
                           "Headlights.HeadlightsSubControllerStandardProxy");
        Set(sub, "isFront", false);
        SetList(sub, "headlights", lensProxy);
        SetList(sub, "lightSources", light);

        foreach (bool front in new[] { true, false })
        {
            var side = Child(lights.transform, front ? "FrontSide" : "RearSide", Vector3.zero);
            var setups = new Component[6];
            for (int i = 0; i < setups.Length; i++)
            {
                var setup = setups[i] = AddProxy(side.gameObject, "Headlights.HeadlightSetup");
                bool on = !front && i >= 3;
                Set(setup, "setting", on ? i - 2 : 0);
                Set(setup, "mainOffSetup", i == 0);
                SetList(setup, "subControllers", on ? new[] { sub } : Array.Empty<Component>());
            }
            SetList(controller, front ? "headlightSetupsFront" : "headlightSetupsRear", setups);
        }
    }

    private static void AssertPrefab(GameObject root, Geometry spec)
    {
        var proxies = typeof(CustomCarType).Assembly;
        var headlights = root.GetComponentInChildren(proxies.GetType("CCL.Types.Proxies.Headlights.HeadlightsMainControllerProxy", true), true);
        if (headlights == null || headlights.GetComponentInParent(proxies.GetType("CCL.Types.Proxies.Headlights.CarLightsOptimizerProxy", true)) == null)
            throw new InvalidOperationException("The tender headlights need a CarLightsOptimizerProxy on or above their controller.");
        foreach (string name in new[] { "BogieF", "BogieR" })
        {
            var axles = root.transform.Find(name + "/bogie_car").Cast<Transform>()
                .Where(t => t.name == "[axle]").ToArray();
            if (axles.Length != spec.AxlesPerBogie || axles.Any(a => Mathf.Abs(a.localPosition.y - spec.radius) > .001f) ||
                axles.Select(a => a.localPosition.z).Distinct().Count() != spec.AxlesPerBogie)
                throw new InvalidDataException(name + " does not match the specified wheelsets.");
        }
        var service = root.GetComponentsInChildren<ServiceCollider>(true);
        if (service.Length != 1 || service[0].transform.parent != root.transform.Find("[colliders]/[collision]"))
            throw new InvalidOperationException("The tender needs one ServiceCollider on its collision box to be seen by service stations.");
        var water = root.transform.Find("[sim]/water").GetComponent<ResourceContainerProxy>();
        var coal = root.transform.Find("[sim]/coal").GetComponent<ResourceContainerProxy>();
        if (water.capacity != spec.WaterCapacity || water.defaultValue != spec.WaterCapacity ||
            coal.capacity != spec.CoalCapacity || coal.defaultValue != spec.CoalCapacity ||
            Mathf.Abs(root.transform.Find("[coupler_rig_rear]").localPosition.z - (spec.rear + .249f)) > .002f)
            throw new InvalidDataException("The exported tender capacities or rear coupling moved away from the design.");
    }

    private static Mesh ReadMesh(string input, Part part, string generated = null)
    {
        using (var stream = new BinaryReader(File.OpenRead(Path.Combine(input, part.file))))
        {
            int count = stream.ReadInt32(), sections = stream.ReadInt32();
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = new Vector3(stream.ReadSingle(), stream.ReadSingle(), stream.ReadSingle());
                normals[i] = new Vector3(stream.ReadSingle(), stream.ReadSingle(), stream.ReadSingle()).normalized;
                uv[i] = new Vector2(stream.ReadSingle(), stream.ReadSingle());
            }
            var mesh = new Mesh { name = part.name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.subMeshCount = sections;
            for (int section = 0; section < sections; section++)
            {
                int[] triangles = new int[stream.ReadInt32()];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = stream.ReadInt32();
                mesh.SetTriangles(triangles, section);
            }
            if (normals.All(n => n == Vector3.zero)) mesh.RecalculateNormals();
            else mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            // Preview buffer meshes are read from the game locally and never enter the bundle.
            if (generated != null) AssetDatabase.CreateAsset(mesh, $"{generated}/{part.file}.asset");
            return mesh;
        }
    }

    private static void Preview(GameObject root, Geometry geometry, string input, string output,
                                Dictionary<Part, Mesh> meshes, Dictionary<int, Surface> surfaces,
                                Dictionary<Part, MeshRenderer> body)
    {
        var material = surfaces.ToDictionary(p => p.Key, p =>
        {
            var m = new Material(Shader.Find("Standard")) { color = Color.white };
            if (!string.IsNullOrEmpty(p.Value.main)) m.mainTexture = LoadTexture(p.Value.main, false);
            if (!string.IsNullOrEmpty(p.Value.metal))
            {
                m.SetTexture("_MetallicGlossMap", LoadTexture(p.Value.metal, true));
                m.EnableKeyword("_METALLICGLOSSMAP");
            }
            return m;
        });
        foreach (var p in body) p.Value.sharedMaterials = p.Key.materials.Select(id => material[id]).ToArray();
        foreach (var p in meshes.Where(p => p.Key.group == "preview"))
            Draw(root.transform, p.Key.name, p.Value, p.Key.materials.Select(id => material[id]).ToArray());
        foreach (var rig in new[] { "[coupler_rig_front]", "[coupler_rig_rear]" })
            root.transform.Find(rig).gameObject.SetActive(false);
        foreach (var group in root.GetComponentsInChildren<LODGroup>()) group.ForceLOD(0);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.54f, .55f, .57f);
        var sun = Child(root.transform, "Preview key", Vector3.zero).gameObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.transform.rotation = Quaternion.LookRotation(new Vector3(-1, -.6f, .32f));
        var camera = Child(root.transform, "Side camera", new Vector3(20, 1.70f, (geometry.front + geometry.rear) / 2))
            .gameObject.AddComponent<Camera>();
        camera.transform.rotation = Quaternion.LookRotation(Vector3.left);
        camera.orthographic = true;
        camera.orthographicSize = 2.7f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(228, 227, 224, 255);
        int width = geometry.shortened ? 1760 : 2400;
        var target = new RenderTexture(width, 1150, 24) { antiAliasing = 4 };
        var rendered = new Texture2D(width, 1150, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            rendered.ReadPixels(new Rect(0, 0, rendered.width, rendered.height), 0, 0);
            File.WriteAllBytes(Path.Combine(output, "side.png"), rendered.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(rendered);
        }

        Texture2D LoadTexture(string file, bool linear)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
            texture.LoadImage(File.ReadAllBytes(Path.Combine(input, file)));
            return texture;
        }
    }

    private static void SetLods(GameObject go, IEnumerable<(int Level, Renderer Renderer)> parts, params float[] distances)
    {
        var renderers = parts.ToArray();
        var lod = go.GetComponent<LODGroup>();
        if (!lod) lod = go.AddComponent<LODGroup>();
        lod.SetLODs(distances.Select((distance, level) => new LOD(distance, renderers
            .Where(p => p.Level == level || p.Level < 0).Select(p => p.Renderer).ToArray())).ToArray());
        lod.RecalculateBounds();
    }

    private static Material SaveMaterial(string generated, string name, Color color, float metallic)
    {
        var material = new Material(Shader.Find("Standard")) { color = color };
        material.SetFloat("_Metallic", metallic);
        AssetDatabase.CreateAsset(material, $"{generated}/{name}.mat");
        return material;
    }

    private static MeshRenderer Draw(Transform parent, string name, Mesh mesh, Material[] materials)
    {
        var part = Child(parent, name, Vector3.zero).gameObject;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        return renderer;
    }

    private static Vector3 Vec(float[] v) => new Vector3(v[0], v[1], v[2]);
    private static Quaternion Rotation(float[] v) => new Quaternion(v[0], v[1], v[2], v[3]);
    private static Transform Child(Transform parent, string name, Vector3 position)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    private static void Clear(Transform parent)
    {
        foreach (Transform child in parent.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
    }

    private static Type Creator(string name) =>
        Type.GetType("CCL.Creator.Wizards." + name + ", CCL.Creator", true);

    private static Component AddProxy(GameObject go, string name) =>
        go.AddComponent(typeof(CustomCarType).Assembly.GetType("CCL.Types.Proxies." + name, true));

    private static void Set(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, Flags) ?? throw new MissingFieldException(target.GetType().Name, name);
        field.SetValue(target, field.FieldType.IsEnum ? Enum.ToObject(field.FieldType, value) : value);
    }

    private static void SetList(object target, string name, params Object[] values)
    {
        var field = target.GetType().GetField(name, Flags) ?? throw new MissingFieldException(target.GetType().Name, name);
        if (field.FieldType.IsArray)
        {
            var array = Array.CreateInstance(field.FieldType.GetElementType(), values.Length);
            Array.Copy(values, array, values.Length);
            field.SetValue(target, array);
            return;
        }
        var list = (IList)Activator.CreateInstance(field.FieldType);
        foreach (var value in values) list.Add(value);
        field.SetValue(target, list);
    }
}
