using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CCL.Types;
using CCL.Types.HUD;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Makes the small Custom Car Loader pack that registers the 2-6-4T as its own vehicle: identity, name, licence,
// HUD and an empty template. No game geometry is in it. The mod fits the body from the player's own game when it
// loads (RearrangedS282/TankVehicle.cs), and only the comms radio hands it out: no spawn groups, not a work train.
// Unity -batchmode -quit -projectPath <copy of a CCL Creator project> -executeMethod TankVehicleBuild.Run
public static class TankVehicleBuild
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private const string Id = "RearrangedS282_TankEngine", Name = "S282 2-6-4T";

    private static Type Creator(string name) => AppDomain.CurrentDomain.GetAssemblies()
        .Where(a => a.GetName().Name.StartsWith("CCL", StringComparison.Ordinal)).SelectMany(a => a.GetTypes()).First(t => t.Name == name);
    private static void Set(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, Flags);
        field.SetValue(target, field.FieldType.IsEnum ? Enum.ToObject(field.FieldType, value) : value);
    }

    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("S282_TANK_OUTPUT");
        if (string.IsNullOrWhiteSpace(output)) throw new ArgumentException("Set S282_TANK_OUTPUT.");
        Directory.CreateDirectory(output);
        string folder = "Assets/_CCL_CARS/" + Name;
        if (AssetDatabase.IsValidFolder(folder)) throw new InvalidOperationException("Use a project without this vehicle.");
        var wizard = Creator("CarWizard");
        var settings = Activator.CreateInstance(wizard.GetNestedType("CarSettings", Flags));
        Set(settings, "Kind", (int)DVTrainCarKind.Loco);
        Set(settings, "ID", Id);
        Set(settings, "Name", Name);
        Set(settings, "BaseCarType", (int)BaseTrainCarType.LocoS282);
        var packSettings = Activator.CreateInstance(wizard.GetNestedType("PackSettings", Flags));
        Set(packSettings, "Author", "JimTaplin");
        wizard.GetMethod("CreateNewCar", Flags).Invoke(null, new[] { settings, packSettings });

        var type = AssetDatabase.LoadAssetAtPath<CustomCarType>($"{folder}/{Id}_cartype.asset");
        var livery = AssetDatabase.LoadAssetAtPath<CustomCarVariant>($"{folder}/{Id}_livery.asset");
        var pack = AssetDatabase.LoadAssetAtPath<CustomCarPack>($"{folder}/{Id}_pack.asset");
        pack.Version = "1.0.0";
        type.GeneralLicense = "SH282";
        type.IsSteamLocomotive = true;
        livery.UnlockableAsWorkTrain = false;
        livery.LocoSpawnGroups = new LocoSpawnGroup[0];
        livery.TrainsetLiveries = new string[0];
        livery.CatalogPage = null;
        livery.AllowOnExpressRoutes = livery.AllowOnRegionalRoutes = false;
        // The template stands in until the mod fits the real prefab: only its rig is kept.
        foreach (string field in new[] { "interiorPrefab", "explodedInteriorPrefab", "externalInteractablesPrefab", "explodedExternalInteractablesPrefab" })
            typeof(CustomCarVariant).GetField(field, Flags).SetValue(livery, null);
        var hud = ScriptableObject.CreateInstance<VanillaHUDLayout>();
        hud.HUDType = VanillaHUDLayout.BaseHUD.S282;
        AssetDatabase.CreateAsset(hud, $"{folder}/{Id}_hud.asset");
        type.HUDLayout = hud;
        // The native S282's own values (TrainCarAndCargoDamageProperties, LocoSteamHeavy).
        type.damage.maxHealth = 17920f;
        type.damage.damageResistance = 37.5f; type.damage.damageMultiplier = 1f;
        type.damage.fireResistance = 37.5f; type.damage.fireDamageMultiplier = 1f;
        type.damage.damageTolerance = .04f;
        type.ForceValidation();
        livery.ForceValidation();
        foreach (var asset in new Object[] { type, livery, pack, hud }) EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();

        var exporter = Creator("ExportPackWizard");
        var requirements = (Array)exporter.GetMethod("GetRequirements", Flags).Invoke(null, new object[] { pack });
        exporter.GetMethod("Export", Flags).Invoke(null, new object[] { pack, output, requirements });
        if (!File.Exists(Path.Combine(output, "ccl_bundle"))) throw new InvalidOperationException("The CCL exporter wrote no bundle.");
        Debug.Log("TANK VEHICLE EXPORTED " + new FileInfo(Path.Combine(output, "ccl_bundle")).Length);
    }
}
