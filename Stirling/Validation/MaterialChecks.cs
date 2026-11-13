using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using UnityEngine;

// Actual installed Car Changer processing on the inactive native-pose fixture.
// Materials are named native-ID stand-ins in the Unity host; private Blender
// renders separately use the corresponding extracted native atlas images.
public static partial class BodyRecipeProbe
{
    static void RefreshMaterialFixture(object lease, string stage)
    {
        Debug.Log("Stirling material stage: " + stage);
        try
        {
            SeedInactiveMaterialHandler(lease);
            T("StirlingBodywork").GetMethod("Refresh", F).Invoke(lease, null);
            SeedInactiveMaterialHandler(lease);
        }
        catch (Exception error)
        {
            while (error is TargetInvocationException && error.InnerException != null) error = error.InnerException;
            Debug.LogError("Stirling material stage failed: " + stage);
            ExceptionDispatchInfo.Capture(error).Throw();
            throw;
        }
    }

    static void SeedInactiveMaterialHandler(object lease)
    {
        var handler = (ExplosionModelHandler)Get(lease, "explosion");
        // CC activates this new handler after assigning its marker arrays. In
        // this fixture its car parent deliberately stays inactive, so Unity has
        // not called Awake. Run only the installed handler's own bookkeeping;
        // never activate the car or call any TrainCar startup method.
        if (handler != null && Get(handler, "nonExplodedModelGOs") == null)
            typeof(ExplosionModelHandler).GetMethod("Awake", F).Invoke(handler, null);
    }

    static void CheckStirlingMaterials(TrainCar car, object presentation)
    {
        int before = checks;
        var lease = Get(presentation, "bodywork");
        var root = (Transform)Get(lease, "Root");
        var source = (Renderer)Get(lease, "source");
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        var gear = (Renderer[])Get(lease, "runningGear");
        Check(gear.Length > 2, "Exact authored wheel and motion renderers are explicitly paint-bound.");
        var native = car.GetComponent<ExplosionModelHandler>();
        var swaps = (ExplosionModelHandler.MaterialSwapData[])Get(native, "materialSwaps");
        // The reduced inactive fixture omits the full WheelRearranger/B99 setup.
        // Seed only the same native registration shape for these exact renderers.
        var gearSwap = new ExplosionModelHandler.MaterialSwapData {
            swapMaterial = FitMaterial("372"), affectedGameObjects = Array.Empty<GameObject>(),
            affectedRenderers = gear.Select(r => (r, r.sharedMaterial)).ToList()
        };
        Set(native, "materialSwaps", swaps.Concat(new[] { gearSwap }).ToArray());
        Set(native, "gameObjectsToDisable", Array.Empty<GameObject>());
        Set(native, "gameObjectSwaps", Array.Empty<ExplosionModelHandler.GameObjectSwapData>());
        Set(native, "nonExplodedModelGOs", new List<GameObject>());
        Check(source != null && source.transform.IsChildOf(car.transform), "Material lease retains this car's exact native body source.");
        Check(renderers.Length > 0, "Fixed authored bodywork has renderers to validate.");
        var original = source.sharedMaterial;
        bool originallyExploded = car.isExploded;
        Check(ReferenceEquals(original, FitMaterial("380")), "Fixture begins with exact native base-body material identity.");
        try
        {
            foreach (var renderer in renderers)
                Check(renderer.sharedMaterials.Length == 1 && ReferenceEquals(renderer.sharedMaterial, original), "Native CC Body marker binds complete renderer: " + renderer.name);

            source.sharedMaterial = FitMaterial("370");
            RefreshMaterialFixture(lease, "healthy repaint");
            foreach (var renderer in renderers)
                Check(ReferenceEquals(renderer.sharedMaterial, FitMaterial("370")), "Native body refresh follows DVRTNew material identity: " + renderer.name);
            foreach (var renderer in gear)
                Check(renderer.sharedMaterials.Length == 1 && ReferenceEquals(renderer.sharedMaterial, FitMaterial("370")), "Explicit running-gear binding follows current paint: " + renderer.name);
            Check(gearSwap.affectedRenderers.All(p => ReferenceEquals(p.originalMat, FitMaterial("370"))), "Existing native running-gear recovery entries follow the new paint.");

            var handler = (ExplosionModelHandler)Get(lease, "explosion");
            Check(handler != null && handler.transform.IsChildOf(car.transform), "Native CC explosion handler belongs to this car.");
            native.HandleExplosionModelChange();
            handler.HandleExplosionModelChange();
            foreach (var renderer in renderers)
                Check(ReferenceEquals(renderer.sharedMaterial, FitMaterial("372")), "Native explosion covers every fixed material section: " + renderer.name);
            foreach (var renderer in gear)
                Check(ReferenceEquals(renderer.sharedMaterial, FitMaterial("372")), "Existing native explosion owner covers complete running gear: " + renderer.name);
            native.RevertToUnexplodedModel();
            handler.RevertToUnexplodedModel();
            foreach (var renderer in renderers)
                Check(ReferenceEquals(renderer.sharedMaterial, FitMaterial("370")), "Native recovery restores each current paint material: " + renderer.name);
            foreach (var renderer in gear)
                Check(ReferenceEquals(renderer.sharedMaterial, FitMaterial("370")), "Existing native recovery restores current running-gear paint: " + renderer.name);

            // The native PrepareExplosionHandler path explicitly detects an
            // already-exploded car and applies the new handler immediately.
            Set(car, "isExploded", true);
            native.HandleExplosionModelChange();
            RefreshMaterialFixture(lease, "already exploded");
            foreach (var renderer in renderers)
                Check(ReferenceEquals(renderer.sharedMaterial, FitMaterial("372")), "Already-exploded Refresh retains native burned material: " + renderer.name);
            Check(gear.All(r => ReferenceEquals(r.sharedMaterial, FitMaterial("372"))) &&
                gearSwap.affectedRenderers.All(p => ReferenceEquals(p.originalMat, FitMaterial("370"))),
                "Paint refresh preserves native running-gear damage and its healthy recovery material.");
            Set(car, "isExploded", false);
            native.RevertToUnexplodedModel();
            RefreshMaterialFixture(lease, "recovered paint");
            foreach (var renderer in renderers)
                Check(ReferenceEquals(renderer.sharedMaterial, FitMaterial("370")), "Refresh after recovery restores current paint: " + renderer.name);

            var wheel = (Mesh)T("StirlingBodywork").GetProperty("DriverMesh", F).GetValue(null);
            Check(wheel.subMeshCount == 1, "Whole authored driver is one native paint/explosion material section.");
            Check(source.sharedMaterial == FitMaterial("370"), "Owned handler never replaces the native donor source's paint.");
        }
        catch (Exception error)
        {
            Debug.LogError("Stirling material check failed after " + (checks - before) + " checks; original exception follows before cleanup.");
            Debug.LogException(error);
            throw;
        }
        finally
        {
            if (native.usingExplodedModel) native.RevertToUnexplodedModel();
            Set(car, "isExploded", originallyExploded);
            source.sharedMaterial = original;
            RefreshMaterialFixture(lease, "baseline cleanup");
            Set(native, "materialSwaps", swaps);
        }
        foreach (var renderer in renderers)
            Check(ReferenceEquals(renderer.sharedMaterial, original), "Material fixture restores baseline body paint for geometry export: " + renderer.name);
        foreach (var renderer in gear)
            Check(ReferenceEquals(renderer.sharedMaterial, original), "Material fixture restores baseline running-gear paint: " + renderer.name);
        Debug.Log("Stirling native material checks passed: " + (checks - before) + ". No live paint event or game startup was simulated.");
    }
}
