#if B99_TURBINE_TRIAL
using System.Collections.Generic;
using System.Reflection;
using DV.HUD;
using DV.Utils;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    // James, 8 Dec 2026: a turbine has no cylinders, so the turbine conversion takes the cylinder
    // cock control away: the cab lever and the HUD slider are hidden, the native controls manager
    // forgets the control (HUD input), and the port is held closed, which also covers keyboard
    // commands. Release puts all of it back. Interiors load and unload at any time, hence LateUpdate.
    internal sealed class TurbineCylinderCocks : MonoBehaviour
    {
        private const string PortId = "cylinderCock.EXT_IN";
        private static GameObject hiddenHudControl;
        private readonly List<GameObject> hiddenLevers = new List<GameObject>();
        private readonly List<InteriorControlsManager> strippedManagers = new List<InteriorControlsManager>();
        private TrainCar car;
        // Re-scan the cab only when its loaded roots change, plus a slow safety sweep,
        // not every frame: GetComponentsInChildren over the car allocates and walks it all.
        private const float SweepSeconds = 1f;
        private GameObject scannedInterior, scannedExternal;
        private float nextSweep;
        private static int hudFrame = -1;
        private static LocoHUDProvider hudProvider;
        private static FieldInfo hudManagerField;
        private static Component hudSlider;

        internal static TurbineCylinderCocks Remove(TrainCar car)
        {
            var owner = car.gameObject.AddComponent<TurbineCylinderCocks>();
            owner.car = car;
            return owner;
        }

        private void LateUpdate()
        {
            if (car == null) return;
            var flow = car.SimController?.simFlow;
            if (flow != null && flow.TryGetPort(PortId, out var port) && port.Value != 0f) port.ExternalValueUpdate(0f);
            var interior = car.loadedInterior;
            var external = car.loadedExternalInteractables;
            if (interior != scannedInterior || external != scannedExternal || Time.unscaledTime >= nextSweep)
            {
                scannedInterior = interior; scannedExternal = external;
                nextSweep = Time.unscaledTime + SweepSeconds;
                foreach (var manager in car.GetComponentsInChildren<InteriorControlsManager>(true)) Strip(manager);
                Hide(interior);
                Hide(external);
            }
            RefreshHud();
        }

        private void Hide(GameObject root)
        {
            if (root == null) return;
            foreach (var reader in root.GetComponentsInChildren<LocoControlsReader>(true))
                if (reader.cylCock != null && reader.cylCock.activeSelf)
                {
                    reader.cylCock.SetActive(false);
                    if (!hiddenLevers.Contains(reader.cylCock)) hiddenLevers.Add(reader.cylCock);
                }
            foreach (var manager in root.GetComponentsInChildren<InteriorControlsManager>(true)) Strip(manager);
        }

        private void Strip(InteriorControlsManager manager)
        {
            if (!manager.TryGetControl(InteriorControlsManager.ControlType.CylCock, out _)) return;
            manager.RemoveControl(InteriorControlsManager.ControlType.CylCock);
            if (!strippedManagers.Contains(manager)) strippedManagers.Add(manager);
        }

        // One HUD serves every loco of the type: hide its slider only while it shows a turbine.
        // Once per frame for all turbines; the provider's reflected fields are resolved once per provider.
        private static void RefreshHud()
        {
            if (hudFrame == Time.frameCount) return;
            hudFrame = Time.frameCount;
            var interfacer = SingletonBehaviour<HUDInterfacer>.Instance;
            var provider = interfacer != null ? interfacer.GetComponent<LocoHUDProvider>() : null;
            if (provider == null) return;
            if (provider != hudProvider || hudSlider == null)
            {
                hudProvider = provider;
                hudManagerField = AccessTools.Field(provider.GetType(), "controlsManager");
                // By name: the HUD layout types live in an assembly the mod does not otherwise need.
                hudSlider = Traverse.Create(provider).Field("locoControls").Field("steam").Field("cylCock").GetValue<Component>();
            }
            var manager = hudManagerField?.GetValue(provider) as InteriorControlsManager;
            var element = hudSlider;
            var owner = manager != null && manager.Car != null ? manager.Car.GetComponent<TurbineCylinderCocks>() : null;
            var slider = element != null ? element.gameObject : null;
            if (owner != null && owner.enabled)
            {
                if (slider != null && slider.activeSelf) { slider.SetActive(false); hiddenHudControl = slider; }
            }
            else ShowHud();
        }

        private static void ShowHud()
        {
            if (hiddenHudControl != null) hiddenHudControl.SetActive(true);
            hiddenHudControl = null;
        }

        internal void Release()
        {
            enabled = false;
            foreach (var lever in hiddenLevers)
            {
                if (lever == null) continue;
                lever.SetActive(true);
                foreach (var manager in strippedManagers)
                    if (manager != null) manager.SetupControl(lever, InteriorControlsManager.ControlType.CylCock);
            }
            hiddenLevers.Clear();
            strippedManagers.Clear();
            ShowHud();
            Destroy(this);
        }
    }
}
#endif
