#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    // Optional integration with S282 Model Tweaks 1.1.0 / DV Car Changer 1.5.4.
    // Keep Car Changer's normal config/body/save lifecycle, replacing only the
    // Delta-specific whole-bogie swap with presentation on our existing axles.
    internal static class DeltaTrailingTruckCompatibility
    {
        private const string DeltaId = "DeltaTrailingTruckAxles";
        private static FieldInfo configField, bodyField, carField;
        [ThreadStatic] private static object applyingDelta;
        internal static string Status { get; private set; }

        internal static void Register(Harmony harmony)
        {
            var tweakPatch = AccessTools.TypeByName("S282ModelTweaks.PatchAppliedChange");
            if (tweakPatch == null) return;
            var change = AccessTools.TypeByName("CarChanger.Game.Components.AppliedChange");
            var processor = AccessTools.TypeByName("CarChanger.Game.ComponentProcessor");
            var apply = AccessTools.Method(tweakPatch, "ApplyS282730A");
            var reset = AccessTools.Method(tweakPatch, "ReturnToDefault");
            var baseApply = AccessTools.Method(change, "ApplyS282730A");
            var baseReset = AccessTools.Method(change, "ReturnToDefault");
            var hide = AccessTools.Method(processor, "ProcessHideTransforms");
            configField = AccessTools.Field(change, "Config");
            bodyField = AccessTools.Field(change, "_body");
            carField = AccessTools.Field(change, "TrainCar");
            if (apply == null || reset == null || baseApply == null || baseReset == null || hide == null ||
                configField == null || bodyField == null || carField == null)
            {
                Disable("this Model Tweaks / Car Changer version is not the supported one", null);
                return;
            }
            // Model Tweaks is optional. A failure here turns off only this integration,
            // not the whole mod, and never leaves part of the hook set behind.
            var patched = new List<KeyValuePair<MethodBase, string>>();
            try
            {
                // Base apply runs first. Suppress only the Delta body's own automatic
                // hiding, so geometry snapshots never inherit temporary hidden flags.
                harmony.Patch(baseApply, prefix: Hook(nameof(BeginApply)), finalizer: Hook(nameof(EndApply)));
                patched.Add(new KeyValuePair<MethodBase, string>(baseApply, nameof(BeginApply)));
                patched.Add(new KeyValuePair<MethodBase, string>(baseApply, nameof(EndApply)));
                harmony.Patch(hide, prefix: Hook(nameof(AllowNativeHiding)));
                patched.Add(new KeyValuePair<MethodBase, string>(hide, nameof(AllowNativeHiding)));
                harmony.Patch(apply, prefix: Hook(nameof(ApplyDelta)));
                patched.Add(new KeyValuePair<MethodBase, string>(apply, nameof(ApplyDelta)));
                harmony.Patch(baseReset, prefix: Hook(nameof(RemoveDelta)));
                patched.Add(new KeyValuePair<MethodBase, string>(baseReset, nameof(RemoveDelta)));
                harmony.Patch(reset, prefix: Hook(nameof(AllowNativeReset)));
            }
            catch (Exception error)
            {
                foreach (var hook in patched)
                {
                    try { harmony.Unpatch(hook.Key, AccessTools.Method(typeof(DeltaTrailingTruckCompatibility), hook.Value)); }
                    catch (Exception undo) { Main.Logger.LogException("Could not remove a Delta compatibility hook", undo); }
                }
                Disable("its hooks could not be installed", error);
                return;
            }
            Status = "Delta trailing truck compatibility enabled (single trailing axle). Model Tweaks expansion links and S060 wheels enabled.";
            Main.Logger.Log(Status);
        }

        private static void Disable(string reason, Exception error)
        {
            configField = bodyField = carField = null;
            Status = "Delta trailing truck compatibility is off: " + reason +
                ". Avoid the Delta truck, S060 wheels and Model Tweaks expansion link on rearranged engines.";
            if (error == null) Main.Logger.Warning(Status);
            else Main.Logger.LogException(Status, error);
        }

        private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(DeltaTrailingTruckCompatibility), name);

        private static bool IsDelta(object config) => ModificationId(config) == DeltaId;

        private static string ModificationId(object config)
        {
            if (config == null) return null;
            var type = config.GetType();
            var field = AccessTools.Field(type, "ModificationId");
            var id = field != null ? field.GetValue(config) : AccessTools.Property(type, "ModificationId")?.GetValue(config, null);
            return id as string;
        }

        private static bool IsDeltaChange(object change) => change != null && configField != null &&
            IsDelta(configField.GetValue(change)) && S282Target.IsCanonical(carField?.GetValue(change) as TrainCar);

        private static void BeginApply(object __instance, object config, out object __state)
        {
            __state = applyingDelta;
            if (IsDelta(config) && S282Target.IsCanonical(carField?.GetValue(__instance) as TrainCar)) applyingDelta = __instance;
        }

        private static Exception EndApply(object __state, Exception __exception)
        {
            applyingDelta = __state;
            return __exception;
        }

        private static bool AllowNativeHiding(GameObject gameObject)
        {
            return applyingDelta == null || (bodyField.GetValue(applyingDelta) as GameObject) != gameObject;
        }

        // These prefixes patch Model Tweaks' static Harmony callbacks, hence __0
        // is AppliedChange, not the instance of the method being patched.
        private static bool ApplyDelta(object __0, object __1)
        {
            var id = ModificationId(__1);
            if (id != DeltaId && id != ExpansionLinkVisuals.Id && id != S060WheelVisuals.Id) return true;
            var owner = __0 as Component;
            var car = carField.GetValue(__0) as TrainCar;
            if (!S282Target.IsCanonical(car)) return true;
            var body = bodyField.GetValue(__0) as GameObject;
            if (id == S060WheelVisuals.Id)
            {
                S060WheelVisuals.Bind(car, owner, body);
                return false;
            }
            if (id == ExpansionLinkVisuals.Id)
            {
                ExpansionLinkVisuals.Bind(car, owner, body);
                return false;
            }
            try
            {
                if (owner == null || car == null || body == null)
                    throw new InvalidOperationException("Delta's applied body or owning S282 was not available.");
                var visuals = car.GetComponent<DeltaTrailingTruckVisuals>() ?? car.gameObject.AddComponent<DeltaTrailingTruckVisuals>();
                visuals.Bind(owner, body);
            }
            catch (Exception error)
            {
                // Never fall back to the incompatible physical bogie replacement.
                Clear(car, owner);
                if (body != null) body.SetActive(false);
                Status = "Delta visuals could not be applied; physical running gear was retained. See game log.";
                Main.Logger.LogException(Status, error);
            }
            return false;
        }

        private static void RemoveDelta(object __instance)
        {
            var id = ModificationId(configField.GetValue(__instance));
            if (id == S060WheelVisuals.Id)
            {
                var loco = carField.GetValue(__instance) as TrainCar;
                if (loco != null) loco.GetComponent<S060WheelVisuals>()?.Clear(__instance as Component);
                return;
            }
            if (id == ExpansionLinkVisuals.Id)
            {
                var loco = carField.GetValue(__instance) as TrainCar;
                if (loco != null) loco.GetComponent<ExpansionLinkVisuals>()?.Clear(__instance as Component);
                return;
            }
            if (!IsDeltaChange(__instance)) return;
            var car = carField.GetValue(__instance) as TrainCar;
            Clear(car, __instance as Component);
            // ResetBody destroys at the end of the frame; hide its temporary
            // template now so reapply/removal cannot briefly show stock axles.
            var body = bodyField.GetValue(__instance) as GameObject;
            if (body != null) body.SetActive(false);
        }

        private static bool AllowNativeReset(object __0) => !IsDeltaChange(__0);

        internal static void Suspend(TrainCar car)
        {
            try { if (car != null) car.GetComponent<DeltaTrailingTruckVisuals>()?.Suspend(); }
            catch (Exception error) { Main.Logger.LogException("Could not suspend Delta visuals", error); }
        }

        internal static void Clear(TrainCar car, Component owner = null)
        {
            try { if (car != null) car.GetComponent<DeltaTrailingTruckVisuals>()?.Clear(owner); }
            catch (Exception error) { Main.Logger.LogException("Could not clean up Delta visuals", error); }
        }

        internal static bool IsPresentation(Transform candidate)
        {
            for (var current = candidate; current != null; current = current.parent)
                if (current.GetComponent<DeltaPresentationMarker>() != null) return true;
            return false;
        }

        internal static void Refresh(TrainCar car)
        {
            if (car == null) return;
            try { car.GetComponent<DeltaTrailingTruckVisuals>()?.Refresh(); }
            catch (Exception error)
            {
                Suspend(car);
                Status = "Delta graphics were suspended after a refresh error. See game log.";
                Main.Logger.LogException(Status, error);
            }
        }
    }

    internal sealed class DeltaPresentationMarker : MonoBehaviour { }
}
#endif
