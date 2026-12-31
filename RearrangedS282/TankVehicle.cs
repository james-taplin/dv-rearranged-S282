#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DV;
using DV.CabControls;
using DV.Customization;
using DV.HUD;
using DV.Optimizers;
using DV.Rain;
using DV.Simulation.Cars;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using DV.ThingTypes;
using HarmonyLib;
using LocoSim.Definitions;
using UnityEngine;
using UnityEngine.Rendering;
using UnityModManagerNet;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 29 Dec 2026: the 2-6-4T is its own bundled Custom Car Loader vehicle, like the Short and Venti
    // tenders, but only the mod radio hands it out. The bundle (TankVehicle/) carries its identity, name and
    // licence and no game geometry. Here its prefabs are made from the player's own S282, with the S060's front
    // cab windows, wipers and wiper lever added as native parts. Arrangement 59 then fits the tanks and bunker.
    internal static class TankVehicle
    {
        internal const string Id = "RearrangedS282_TankEngine";
        private static readonly string[] OwnFields = { "id", "v1", "localizationKey", "liveries", "audioPrefab", "audioPoolSize" };
        private static GameObject holder;
        private static bool failed;
        private static Harmony patches;
        private static readonly List<Object> made = new List<Object>();

        internal static void Register(Harmony harmony)
        {
            patches = harmony;
            harmony.CreateClassProcessor(typeof(Spawning)).Patch();
            harmony.CreateClassProcessor(typeof(Pooling)).Patch();
        }
        internal static TrainCarLivery Livery
        {
            get
            {
                if (UnityModManager.FindMod("DVCustomCarLoader")?.Active != true) return null;
                var types = Globals.G?.Types;
                return types != null && types.TryGetLivery(Id, out var livery) ? livery : null;
            }
        }
        // True once the bundle is loaded and its prefabs are complete.
        internal static bool Ready => !failed && holder && Livery?.prefab != null;
        internal static bool Available => Ready && !MultiplayerSync.InSession;
        internal static bool Is(TrainCar car) => car != null && car.carLivery != null && car.carLivery.id == Id;

        // After Custom Car Loader and Loco Mesh Splitter have prepared the native prefabs, before any car exists.
        [HarmonyPatch(typeof(CarSpawner), "Awake")]
        private static class Spawning
        {
            [HarmonyPriority(Priority.Last)]
            private static void Prefix() => Prepare();
        }
        // Custom Car Loader stops making sounds for later cars at the first type that already has them, so this
        // one takes the S282's only after it is done.
        [HarmonyPatch(typeof(TrainComponentPool), "GeneratePools")]
        private static class Pooling
        {
            [HarmonyPriority(Priority.Last)]
            private static void Prefix()
            {
                var livery = Livery;
                if (!Ready || !Globals.G.Types.TryGetLivery("LocoS282A", out var native)) return;
                livery.parentType.audioPrefab = native.parentType.audioPrefab;
                livery.parentType.audioPoolSize = 2;
            }
        }

        // Custom Car Loader numbers its cars for each save, but cannot see a template that is held inactive.
        internal static void Number() { var livery = Livery; livery.prefab.GetComponent<TrainCar>().carType = livery.v1; }

        internal static void Prepare()
        {
            var livery = Livery;
            if (livery == null || failed) return;
            // The bundle's own template must never be spawned, by this mod or from the game's list.
            livery.isHidden = true;
            if (holder) return;
            var types = Globals.G.Types;
            try
            {
                if (!types.TryGetLivery("LocoS282A", out var native) || !types.TryGetLivery("LocoS060", out var donor))
                    throw new InvalidOperationException("The native S282 and S060 are required.");
                holder = new GameObject("[Rearranged 2-6-4T prefabs]");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
                Compose(livery, native, donor);
                Main.Logger.Log("2-6-4T vehicle prepared from the native S282 and S060.");
                TankPaint.ShareSkins(patches);
            }
            catch (Exception error)
            {
                failed = true;
                if (holder) Object.Destroy(holder);
                foreach (var item in made) if (item) Object.Destroy(item);
                made.Clear();
                Main.Logger.LogException("The 2-6-4T vehicle could not be prepared; it is not offered on the radio", error);
            }
        }

        private static void Compose(TrainCarLivery livery, TrainCarLivery native, TrainCarLivery donor)
        {
            var car = Clone(native.prefab, Id);
            var interior = Clone(native.interiorPrefab, Id + "_Interior");
            var broken = Clone(native.explodedInteriorPrefab, Id + "Exploded_Interior");
            var external = Clone(native.externalInteractablesPrefab, Id + "_ExternalInteractables");
            var brokenExternal = Clone(native.explodedExternalInteractablesPrefab, Id + "Exploded_ExternalInteractables");

            RearCoupler(car.transform, donor.prefab.transform);
            RearLights(car.transform, donor.prefab.transform);
            Front(car.transform, donor.prefab.transform, donor.interiorPrefab.transform);
            Simulation(car.transform, donor.prefab.transform);
            TankCabLight.Hang(car.transform, donor.prefab.transform, donor.interiorPrefab.transform, Made);
            foreach (var cab in new[] { interior, broken }) if (cab) Cab(cab.transform, donor.interiorPrefab.transform);
            foreach (var outside in new[] { external, brokenExternal }) if (outside) Outside(outside.transform);

            foreach (var field in typeof(TrainCarType_v2).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => !OwnFields.Contains(f.Name)))
                field.SetValue(livery.parentType, field.GetValue(native.parentType));
            livery.icon = native.icon; livery.requiredLicense = native.requiredLicense;
            var train = car.GetComponent<TrainCar>();
            train.carLivery = livery; train.carType = livery.v1;
            livery.prefab = car;
            livery.interiorPrefab = interior; livery.explodedInteriorPrefab = broken;
            livery.externalInteractablesPrefab = external; livery.explodedExternalInteractablesPrefab = brokenExternal;
            Globals.G.Types.RecalculateCaches();
        }
        private static GameObject Clone(GameObject prefab, string name)
        {
            if (!prefab) return null;
            var copy = Object.Instantiate(prefab, holder.transform, false);
            copy.name = name;
            return copy;
        }
        private static T Made<T>(T item) where T : Object { made.Add(item); return item; }
        internal static Transform Need(Transform root, string path) =>
            root.Find(path) ?? throw new InvalidOperationException(root.name + " has no " + path + ".");
        internal static T Need<T>(Transform root, string path) where T : Component =>
            Need(root, path).GetComponent<T>() ?? throw new InvalidOperationException(root.name + "/" + path + " has no " + typeof(T).Name + ".");
        internal static T[] With<T>(T[] list, params T[] more) => (list ?? Array.Empty<T>()).Concat(more).ToArray();

        // S282A and S060 have the same cab decoder, but the A unit leaves all six
        // rear settings dark for its tender. Bind the S060 table to this car's copy.
        private static void RearLights(Transform car, Transform donor)
        {
            var root = Need(car, "LocoS282A_Headlights");
            var source = Need(donor, "LocoS060_Headlights");
            var rear = Object.Instantiate(Need(source, "RearSide"), root, false);
            rear.name = "RearSide";
            rear.localPosition = Vector3.forward * TankBody.BodyOffset;
            var high = Need(rear, "s060_headlight_glass_R_HI");
            var low = Need(rear, "s060_headlight_glass_R_LO");
            foreach (var part in new[] { high, Need(rear, "HeadlightHigh"), Need(rear, "LightHigh") })
                part.localPosition -= Vector3.up * TankBody.LampDrop;
            low.localScale = new Vector3(TankBody.BunkerWidth, 1f, 1f);
            foreach (string side in new[] { "Left", "Right" })
            {
                var lamp = Need(rear, "HeadlightsLow" + side);
                lamp.localPosition += Vector3.right * Need(lamp, "Glare").localPosition.x * (TankBody.BunkerWidth - 1f);
            }

            var setups = AccessTools.Field(typeof(HeadlightsMainController), "headlightSetupsRear");
            var original = (HeadlightsMainController.HeadlightSetup[])setups.GetValue(source.GetComponent<HeadlightsMainController>());
            setups.SetValue(root.GetComponent<HeadlightsMainController>(), original.Select(s =>
                new HeadlightsMainController.HeadlightSetup(s.setting, s.subControllers.Select(c =>
                    Need<HeadlightsSubControllerBase>(rear, "SubControllers/" + c.name)).ToArray(), s.mainOffSetup)).ToArray());
            var optimizer = root.GetComponent<CarLightsOptimizer>();
            var glass = AccessTools.Field(typeof(CarLightsOptimizer), "headLightGlass");
            glass.SetValue(optimizer, With((GameObject[])glass.GetValue(optimizer), high.gameObject, low.gameObject));
        }

        // The S282 tender connection has a physical anchor but no rear visual rig.
        // SetupCouplers assigns the nearest rig and reparents its chain and hoses
        // to the interior. BodyLengthPhysical moves those two detached mounts.
        // Keep the scanner and compressible buffers on the moving anchor itself.
        private static void RearCoupler(Transform car, Transform donor)
        {
            var anchor = Need(car, "[coupler rear]");
            var source = Need(donor, "[coupler rear]");
            var rig = Need(donor, "[buffers]").GetComponentsInChildren<VisualCouplerInit>(true)
                .Single(v => donor.InverseTransformPoint(v.transform.position).z < 0f);

            T Mount<T>(T part) where T : Component
            {
                var copy = Object.Instantiate(part, anchor, false);
                copy.name = part.name;
                copy.transform.localPosition = source.InverseTransformPoint(part.transform.position);
                copy.transform.localRotation = Quaternion.Inverse(source.rotation) * part.transform.rotation;
                return copy;
            }

            var buffers = rig.GetComponent<TrainBufferController>();
            var fitted = Mount(rig).GetComponent<TrainBufferController>();
            // The models are siblings of the donor rig. Rebind both before Awake
            // parents them to the compression anchors, leaving the S060 untouched.
            fitted.bufferModelLeft = Mount(buffers.bufferModelLeft);
            fitted.bufferModelRight = Mount(buffers.bufferModelRight);
        }

        // Glass, frames, wipers and their sound, at the place arrangement 59 gives the cab.
        private static void Front(Transform car, Transform donor, Transform donorCab)
        {
            var shift = Matrix4x4.Translate(Vector3.forward * TankWindow.CabShift);
            foreach (string lod in new[] { "s282_cab_LOD1", "s282_cab_LOD2" })
                Recut(car, Need<MeshFilter>(car, "[interior LOD]/LocoS282A_InteriorLOD/" + lod), shift);

            var front = new GameObject("[264T front windows]").transform;
            front.SetParent(car, false);
            front.gameObject.layer = Need(donor, "LocoS060_Body/windows/s060_cab_window_FL").gameObject.layer;
            var cab = Need<MeshFilter>(donorCab, "Static/s060_cab");
            var body = car.Find("LocoS282A_Body/Static_LOD0").GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "s282_locomotive_body");
            var frames = new GameObject("264T window frames") { layer = body.gameObject.layer };
            frames.transform.SetParent(front, false);
            frames.AddComponent<MeshFilter>().sharedMesh = Made(TankWindow.Frames(cab.sharedMesh, donorCab.worldToLocalMatrix * cab.transform.localToWorldMatrix));
            frames.AddComponent<MeshRenderer>().sharedMaterial = body.sharedMaterial;

            var near = Need(car, "StuffThatCanBeDisabledWhenNotClose");
            var wipers = Object.Instantiate(Need(donor, "StuffThatCanBeDisabledWhenNotClose/Wipers").gameObject, near, false).transform;
            wipers.name = "Wipers";
            foreach (string rear in new[] { "WiperAudioPneumaticRear", "WiperDriver_RL", "WiperDriver_RR" }) Object.DestroyImmediate(Need(wipers, rear).gameObject);
            Settle(Need(wipers, "WiperAudioPneumaticFront"), 1f);
            var windows = new GameObject("Windows") { layer = near.gameObject.layer }.transform;
            windows.SetParent(near, false);
            var controller = wipers.GetComponent<WiperController>();
            controller.wiperDrivers = new WiperDriver[] { Need<WiperDriver>(wipers, "WiperDriver_FR") };
            // Inside the cab the rain glass must draw after DV's second grab pass (order 9), or it samples its own
            // last frame and smears. The S060 raises its glass group for that; the S282 has no such group to raise.
            var panes = new GameObject("windows") { layer = front.gameObject.layer }.transform;
            panes.SetParent(front, false);
            var raised = donor.GetComponent<CabinRenderOrdering>().ordering.First(o => o.group == Need<SortingGroup>(donor, "LocoS060_Body/windows"));
            raised.group = panes.gameObject.AddComponent<SortingGroup>();
            raised.SetState(false);
            car.GetComponent<CabinRenderOrdering>().ordering.Add(raised);
            var glass = new List<Renderer>();
            foreach (string side in new[] { "FL", "FR" })
            {
                Settle(Need(wipers, "WiperDriver_" + side), TankWindow.Size);
                var pane = Object.Instantiate(Need(donor, "LocoS060_Body/windows/s060_cab_window_" + side).gameObject, panes, false);
                pane.name = "264T cab window " + side;
                // The pane's mesh is in the S060's car space, so its own origin carries the move.
                pane.transform.localScale = Vector3.one * TankWindow.Size;
                pane.transform.localPosition = TankWindow.Place(new Vector3(side == "FL" ? -.976f : .976f, 0f, 0f)) - Vector3.right * (side == "FL" ? -.976f : .976f) * TankWindow.Size;
                glass.Add(pane.GetComponent<MeshRenderer>());
                var rain = Object.Instantiate(Need(donor, "StuffThatCanBeDisabledWhenNotClose/Windows/Window" + side).gameObject, windows, false);
                rain.name = "Window" + side;
                Settle(rain.transform, 1f);
                var window = rain.GetComponent<Window>();
                window.visuals = new[] { pane.GetComponent<MeshRenderer>() };
                window.wipers = new[] { Need<WiperDriver>(wipers, "WiperDriver_" + side).wiper };
                window.sizeInMeters *= TankWindow.Size;
            }
            var group = front.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(.02f, glass.Append(frames.GetComponent<Renderer>()).ToArray()) });
            group.RecalculateBounds();

            var control = wipers.GetComponent<WipersSimControlInput>();
            control.wiperController = controller;
            car.GetComponent<SimController>().wipersController = control;
            var optimizer = near.GetComponent<PlayerDistanceMultipleGameObjectsOptimizer>();
            optimizer.gameObjectsToDisable = With(optimizer.gameObjectsToDisable?.ToArray(), wipers.gameObject, windows.gameObject).ToList();
            // An explosion takes the glass and the wiper arms with it, as on the S060.
            var explosion = car.GetComponent<ExplosionModelHandler>();
            explosion.gameObjectsToDisable = With(explosion.gameObjectsToDisable, glass.Select(g => g.gameObject)
                .Concat(new[] { "FL", "FR" }.Select(side => Need(wipers, "WiperDriver_" + side).gameObject)).ToArray());
        }
        // A part whose own origin is its S060 place, taken to the matching place here.
        private static void Settle(Transform part, float size)
        {
            var at = part.localPosition;
            part.localPosition = at.x == 0f ? new Vector3(0f, TankWindow.Place(at + Vector3.right).y, TankWindow.Place(at + Vector3.right).z) : TankWindow.Place(at);
            part.localScale *= size;
        }
        private static void Recut(Transform root, MeshFilter filter, Matrix4x4 shift) =>
            filter.sharedMesh = Made(TankWindow.Cut(filter.sharedMesh, shift * root.worldToLocalMatrix * filter.transform.localToWorldMatrix, TankWindow.Inner, true));

        // The S060's wiper circuit: a saved four-position control, and a fuse the main reservoir closes.
        private static void Simulation(Transform car, Transform donor)
        {
            var sim = Need(car, "[sim]"); var source = Need(donor, "[sim]");
            T Add<T>(string name) where T : Component
            {
                var copy = Object.Instantiate(Need(source, name).gameObject, sim, false);
                copy.name = name;
                return copy.GetComponent<T>();
            }
            var lever = Add<ExternalControlDefinition>("wipers");
            var lamp = Add<ExternalControlDefinition>("cabLight");
            lamp.defaultValue = 0f; lamp.saveState = false; // Off whenever the locomotive loads.
            var supply = Add<FuseControllerDefinition>("wipersFuseController");
            var fuses = Need<IndependentFusesDefinition>(sim, "fuseboxDummy");
            fuses.fuses = With(fuses.fuses, Need<IndependentFusesDefinition>(source, "fuseboxDummy").fuses.Where(f => f.id == "WIPERS_FUSE")
                .Select(f => new FuseDefinition(f.id, f.initialState, f.offValue)).ToArray());
            var wiring = sim.GetComponent<SimConnectionDefinition>();
            var order = wiring.executionOrder.ToList();
            order.Insert(order.FindIndex(c => c.name == "electronicsFuseController") + 1, supply);
            order.Insert(order.FindIndex(c => c.name == "gearsLight") + 1, lever);
            order.Insert(order.IndexOf(lever) + 1, lamp);
            wiring.executionOrder = order.ToArray();
            wiring.portReferenceConnections = With(wiring.portReferenceConnections, source.GetComponent<SimConnectionDefinition>().portReferenceConnections
                .Where(c => c.portReferenceId.StartsWith("wipersFuseController.", StringComparison.Ordinal)).Select(c => new PortReferenceConnection(c.portReferenceId, c.portId)).ToArray());
            var controls = sim.GetComponent<BaseControlsOverrider>();
            controls.wipers = lever.GetComponent<WipersControl>();
            controls.cabLight = lamp.GetComponent<CabLightControl>();
        }

        // Inside: the wall renewed round the windows, and the S060's wiper lever above the lamp switch.
        private static void Cab(Transform cab, Transform donor)
        {
            var shift = Matrix4x4.Translate(Vector3.forward * TankWindow.CabShift);
            foreach (string wall in new[] { "Static/Cab", "Static/Things" })
            {
                var filter = Need<MeshFilter>(cab, wall);
                var old = filter.sharedMesh;
                filter.sharedMesh = wall == "Static/Cab" ? Made(TankWindow.Cut(old, shift * cab.worldToLocalMatrix * filter.transform.localToWorldMatrix, TankWindow.Inner, true))
                    : Made(TankWindow.Clear(old, shift * cab.worldToLocalMatrix * filter.transform.localToWorldMatrix, TankWindow.Inner));
                var contact = filter.GetComponent<MeshCollider>();
                if (contact && contact.sharedMesh == old) contact.sharedMesh = filter.sharedMesh;
            }
            Need(cab, "Right/WhistleRope").localPosition += Vector3.up * TankWindow.CordLift;
            if (cab.name.Contains("Exploded")) return;
            TankCabLight.Switch(cab, donor, Made);

            var lever = Object.Instantiate(Need(donor, "Right/Wipers").gameObject, Need(cab, "Left"), false);
            lever.name = "Wipers";
            lever.transform.localPosition += new Vector3(-1.948f, .506f, 2.287f);
            var label = Object.Instantiate(Need(donor, "LocoS060_Interior_Labels/Wipers").gameObject, Need(cab, "LocoS282A_Interior_Labels"), false);
            label.name = "Wipers";
            label.transform.localPosition += new Vector3(-1.960f, .506f, 2.287f);
            var control = Need(lever.transform, "C_Wipers").gameObject;
            var feeders = cab.GetComponent<InteractablePortFeedersController>();
            feeders.entries = With(feeders.entries, control.GetComponents<InteractablePortFeeder>());
            var keys = cab.GetComponent<InteractablesKeyboardControl>();
            keys.entries = With(keys.entries, control.GetComponents<DV.KeyboardInput.AKeyboardInput>());
            cab.GetComponent<LocoControlsReader>().wipers = control;
        }

        // The S060's front panes do not open: the oval windows and their catches are gone.
        private static void Outside(Transform outside)
        {
            var gone = new[] { "Interactables/WindowL", "Interactables/WindowR" }.Select(path => Need(outside, path)).ToArray();
            bool Stays(Component part) => part && !gone.Any(g => part.transform.IsChildOf(g));
            foreach (var window in gone) window.gameObject.SetActive(false);
            foreach (var feeders in outside.GetComponents<InteractablePortFeedersController>()) feeders.entries = feeders.entries.Where(Stays).ToArray();
            foreach (var keys in outside.GetComponents<InteractablesKeyboardControl>()) keys.entries = keys.entries.Where(Stays).ToArray();
            foreach (var place in outside.GetComponentsInChildren<CustomizationPlacementMeshes>(true))
            {
                place.collisionMeshes = place.collisionMeshes?.Where(Stays).ToArray();
                place.drillDisableMeshes = place.drillDisableMeshes?.Where(Stays).ToArray();
            }
        }
    }
}
#endif
