#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using CarChanger.Common;
using CarChanger.Common.Components;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Original mesh-kit importer. Run in Unity 2019.4 with CarChanger.Common and
// Newtonsoft.Json. The game reference model and its textures are not inputs.
public static class StirlingCarChangerAuthoring
{
    private const string Folder = "Assets/Stirling";
    private const string Prefab = Folder + "/stirling_bodywork.prefab";
    private static readonly string[] Roles = { "green", "black", "brass", "steel", "red" };
    [Serializable] private sealed class MeshProof
    {
        public string name, material, role;
        public int vertices, triangles;
    }
    [Serializable] private sealed class Report
    {
        public bool passed, originalMeshKitOnly, nativeMaterialMarkers, nativeTexturesExcluded, colliderFree;
        public bool liveryMapping = true, installed = false, gameLaunched = false;
        public string sourceSha256, motionSourceSha256, bundleSha256, prefabAddress, carChangerCommonSha256;
        public MeshProof[] meshes;
    }

    public static void RunBatch()
    {
        GameObject root = null;
        AssetBundle reopened = null;
        try
        {
            string kit = RequiredEnvironment("STIRLING_MESH_KIT");
            string motionKit = RequiredEnvironment("STIRLING_MOTION_KIT");
            string output = RequiredEnvironment("STIRLING_BODYWORK_OUTPUT");
            Directory.CreateDirectory(output); Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var fixedSource = JObject.Parse(File.ReadAllText(kit)); var motionSource = JObject.Parse(File.ReadAllText(motionKit));
            Require(fixedSource.Value<string>("nativeMaterial") == "LocoS282A_Body" && motionSource.Value<string>("nativeMaterial") == "LocoS282A_Body", "Both kits must declare their measured native body atlas.");
            var fixedEntries = fixedSource["meshes"] as JArray;
            var motionEntries = motionSource["meshes"] as JArray;
            Require(fixedEntries != null && fixedEntries.Count > 0, "Original fixed bodywork mesh kit is empty.");
            Require(motionEntries != null && motionEntries.Count > 0, "Original motion mesh kit is empty.");
            var proof = new List<MeshProof>();
            var assets = new List<string> { Prefab };
            var names = new HashSet<string>(StringComparer.Ordinal);
            var placeholder = new Material(Shader.Find("Standard")) { name = "Stirling native body placeholder", color = Color.white };
            ReplaceAsset(placeholder, Folder + "/native_body_placeholder.mat");
            root = new GameObject("Stirling single original fixed bodywork");
            foreach (JObject entry in fixedEntries.Concat(motionEntries))
            {
                bool fixedPart = entry.Parent == fixedEntries;
                string name = entry.Value<string>("name"), key = entry.Value<string>("material");
                Require(!string.IsNullOrWhiteSpace(name) && name.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '.' || c == '-' || c == ' ') && names.Add(name), "Mesh names must be unique safe asset names: " + name);
                Require(key != null && Roles.Contains(key), "Unknown native atlas role: " + name);
                Mesh mesh = ReadMesh(entry, name);
                string meshPath = Folder + "/" + name + ".asset";
                ReplaceAsset(mesh, meshPath);
                proof.Add(new MeshProof { name = name, material = key, role = fixedPart ? "fixed" : "motion", vertices = mesh.vertexCount, triangles = mesh.triangles.Length / 3 });
                if (!fixedPart) { assets.Add(meshPath); continue; }
                var part = new GameObject(name); part.transform.SetParent(root.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = placeholder;
                var bind = part.AddComponent<UseDefaultMaterial>();
                bind.Material = SourceMaterial.Body; bind.UseForPaint = false; bind.GenerateExplodedMaterialProcedurally = false;
                var marker = part.AddComponent<SwapMaterialOnExplosion>();
                marker.DefaultMaterial = SourceMaterial.BodyExploded; marker.GenerateExplodedMaterialProcedurally = false;
                marker.AffectedGameObjects = new[] { part };
            }
            Require(proof.Any(p => p.name == "stirling_driver_right" && p.role == "motion"), "Original driver motion mesh is missing.");
            // ChangeObject does not activate an inactive source prefab.
            root.SetActive(true); PrefabUtility.SaveAsPrefabAsset(root, Prefab); AssetDatabase.SaveAssets();
            var manifest = BuildPipeline.BuildAssetBundles(output,
                new[] { new AssetBundleBuild { assetBundleName = "stirling_bodywork", assetNames = assets.Distinct().ToArray() } },
                BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
            Require(manifest != null, "Stirling AssetBundle build failed.");
            string bundlePath = Path.Combine(output, "stirling_bodywork");
            reopened = AssetBundle.LoadFromFile(bundlePath); Require(reopened != null, "Stirling bundle did not reopen.");
            var prefab = reopened.LoadAsset<GameObject>(Prefab.ToLowerInvariant());
            int fixedCount = proof.Count(p => p.role == "fixed");
            Require(prefab != null && prefab.activeSelf, "Exact active runtime prefab address is missing.");
            Require(prefab.GetComponentsInChildren<MeshFilter>(true).Length == fixedCount, "Reopened fixed mesh count differs from source.");
            Require(prefab.GetComponentsInChildren<Collider>(true).Length == 0 && prefab.GetComponentsInChildren<Rigidbody>(true).Length == 0 && prefab.GetComponentsInChildren<Animator>(true).Length == 0, "Bodywork prefab must not own physical or animated components.");
            Require(prefab.GetComponentsInChildren<SwapMaterialOnExplosion>(true).Length == fixedCount, "Native explosion markers did not survive serialization.");
            Require(prefab.GetComponentsInChildren<UseDefaultMaterial>(true).Length == fixedCount && prefab.GetComponentsInChildren<MonoBehaviour>(true).All(c => c is SwapMaterialOnExplosion || c is UseDefaultMaterial), "Unexpected or missing native material marker.");
            Require(prefab.GetComponentsInChildren<UseDefaultMaterial>(true).All(m => m.Material == SourceMaterial.Body) && prefab.GetComponentsInChildren<SwapMaterialOnExplosion>(true).All(m => m.Material == null && m.DefaultMaterial == SourceMaterial.BodyExploded), "Material markers must route to the car's native body/damage materials.");
            Require(reopened.LoadAllAssets<Texture>().Length == 0 && reopened.LoadAllAssets<AudioClip>().Length == 0, "Bundle includes texture or audio payload.");
            // Unity can omit non-addressable prefab dependencies from LoadAllAssets.
            // Inspect both actual prefab references and independently addressed meshes.
            var loadedMeshes = reopened.LoadAllAssets<Mesh>().Concat(prefab.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh)).Distinct().ToArray();
            Require(loadedMeshes.Length == proof.Count && loadedMeshes.All(m => proof.Any(p => p.name == m.name && p.vertices == m.vertexCount && p.triangles * 3 == m.triangles.Length)), "Bundle mesh inventory differs from original kits.");
            Require(loadedMeshes.All(m => m.isReadable), "Runtime contacts require readable original mesh geometry.");
            Require(reopened.LoadAsset<Mesh>("assets/stirling/stirling_driver_right.asset") != null, "Exact runtime driver address is missing.");
            Require(reopened.LoadAsset<Mesh>("assets/stirling/stirling_driver_right.asset").subMeshCount == 1, "Driver must retain one native material owner.");
            var report = new Report {
                passed = true, originalMeshKitOnly = true, nativeMaterialMarkers = true, nativeTexturesExcluded = true, colliderFree = true,
                sourceSha256 = Hash(kit), motionSourceSha256 = Hash(motionKit), bundleSha256 = Hash(bundlePath),
                prefabAddress = Prefab.ToLowerInvariant(), carChangerCommonSha256 = Hash(typeof(SwapMaterialOnExplosion).Assembly.Location), meshes = proof.ToArray()
            };
            File.WriteAllText(Path.Combine(output, "authoring-validation.json"), JsonUtility.ToJson(report, true));
            File.WriteAllText(Path.Combine(output, "MATERIAL-LIMITS.txt"), "Original meshes use measured native S282 Body atlas UV regions and native Car Changer Body/BodyExploded markers. The driver uses one material and retains the original native renderer paint/damage owner. No native mesh, texture or audio is bundled. Authoring checks validate data/serialization; live paint/explosion lifecycle and gameplay require separate evidence.");
            Debug.Log("Stirling bundle built and reopened: " + fixedCount + " fixed and " + (proof.Count - fixedCount) + " motion meshes.");
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        finally
        {
            if (reopened != null) reopened.Unload(true);
            if (root != null) Object.DestroyImmediate(root);
        }
    }

    // Fixture-only retry against an existing production bundle: no authoring or
    // rebuild when a validation assumption, rather than geometry, changes.
    public static void ValidateExistingBatch()
    {
        AssetBundle reopened = null;
        try
        {
            string kit = RequiredEnvironment("STIRLING_MESH_KIT"), motionKit = RequiredEnvironment("STIRLING_MOTION_KIT");
            string output = RequiredEnvironment("STIRLING_BODYWORK_OUTPUT"), bundlePath = Path.Combine(output, "stirling_bodywork");
            var fixedSource = JObject.Parse(File.ReadAllText(kit)); var motionSource = JObject.Parse(File.ReadAllText(motionKit));
            Require(fixedSource.Value<string>("nativeMaterial") == "LocoS282A_Body" && motionSource.Value<string>("nativeMaterial") == "LocoS282A_Body", "Both kits must declare their measured native body atlas.");
            var fixedEntries = (JArray)fixedSource["meshes"];
            var motionEntries = (JArray)motionSource["meshes"];
            var proof = fixedEntries.Concat(motionEntries).OfType<JObject>().Select(e => new MeshProof {
                name = e.Value<string>("name"), material = e.Value<string>("material"), role = e.Parent == fixedEntries ? "fixed" : "motion",
                vertices = ((JArray)e["vertices"]).Count, triangles = ((JArray)e["triangles"]).Count / 3 }).ToArray();
            reopened = AssetBundle.LoadFromFile(bundlePath); Require(reopened != null, "Existing bundle did not reopen.");
            var prefab = reopened.LoadAsset<GameObject>(Prefab.ToLowerInvariant());
            Require(prefab != null && prefab.activeSelf, "Exact active runtime prefab is missing.");
            var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
            Require(filters.Length == fixedEntries.Count, "Fixed geometry count differs from kit.");
            Require(prefab.GetComponentsInChildren<Collider>(true).Length == 0 && prefab.GetComponentsInChildren<Rigidbody>(true).Length == 0 && prefab.GetComponentsInChildren<Animator>(true).Length == 0, "Unexpected physical or animated prefab component.");
            Require(prefab.GetComponentsInChildren<SwapMaterialOnExplosion>(true).Length == fixedEntries.Count && prefab.GetComponentsInChildren<UseDefaultMaterial>(true).Length == fixedEntries.Count && prefab.GetComponentsInChildren<MonoBehaviour>(true).All(c => c is SwapMaterialOnExplosion || c is UseDefaultMaterial), "Native material/explosion marker inventory differs.");
            Require(prefab.GetComponentsInChildren<UseDefaultMaterial>(true).All(m => m.Material == SourceMaterial.Body) && prefab.GetComponentsInChildren<SwapMaterialOnExplosion>(true).All(m => m.Material == null && m.DefaultMaterial == SourceMaterial.BodyExploded), "Material markers must route to the car's native body/damage materials.");
            var meshes = reopened.LoadAllAssets<Mesh>().Concat(filters.Select(f => f.sharedMesh)).Distinct().ToArray();
            Require(meshes.Length == proof.Length && meshes.All(m => proof.Any(p => p.name == m.name && p.vertices == m.vertexCount && p.triangles * 3 == m.triangles.Length)), "Reopened mesh inventory differs: expected " + proof.Length + ", found " + meshes.Length);
            Require(meshes.All(m => m.isReadable), "Runtime contacts require readable original mesh geometry.");
            // Compare actual coordinates and per-material index sections against
            // JSON too, not just counts. This validates the exact exported geometry.
            foreach (JObject entry in fixedEntries.Concat(motionEntries))
            {
                var expected = ReadMesh(entry, entry.Value<string>("name"));
                try
                {
                    var actual = meshes.Single(m => m.name == expected.name);
                    Require(actual.vertices.SequenceEqual(expected.vertices) && actual.normals.SequenceEqual(expected.normals) && actual.uv.SequenceEqual(expected.uv), "Export changed vertex attributes: " + actual.name);
                    Require(actual.subMeshCount == expected.subMeshCount && Enumerable.Range(0, actual.subMeshCount).All(i => actual.GetTriangles(i).SequenceEqual(expected.GetTriangles(i))), "Export changed material topology: " + actual.name);
                }
                finally { Object.DestroyImmediate(expected); }
            }
            Require(reopened.LoadAllAssets<Texture>().Length == 0 && reopened.LoadAllAssets<AudioClip>().Length == 0, "Bundle includes texture/audio payload.");
            Require(reopened.LoadAsset<Mesh>("assets/stirling/stirling_driver_right.asset") != null, "Driver address is missing.");
            Require(reopened.LoadAsset<Mesh>("assets/stirling/stirling_driver_right.asset").subMeshCount == 1, "Driver must retain one native material owner.");
            var report = new Report { passed = true, originalMeshKitOnly = true, nativeMaterialMarkers = true, nativeTexturesExcluded = true, colliderFree = true,
                sourceSha256 = Hash(kit), motionSourceSha256 = Hash(motionKit), bundleSha256 = Hash(bundlePath), prefabAddress = Prefab.ToLowerInvariant(),
                carChangerCommonSha256 = Hash(typeof(SwapMaterialOnExplosion).Assembly.Location), meshes = proof };
            File.WriteAllText(Path.Combine(output, "authoring-validation.json"), JsonUtility.ToJson(report, true));
            File.WriteAllText(Path.Combine(output, "MATERIAL-LIMITS.txt"), "Measured native Body atlas UV mapping and Body/BodyExploded markers. One driver material owner. No native geometry/textures/audio bundled. This fixture reads the existing exact bundle without rebuilding; compares positions, normals, UVs and triangle indices to original JSON. Runtime lease lifecycle and gameplay need separate evidence.");
            Debug.Log("Existing Stirling bundle passed: " + fixedEntries.Count + " fixed meshes + " + motionEntries.Count + " motion mesh, exact geometry preserved; no rebuild.");
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        finally { if (reopened != null) reopened.Unload(true); }
    }

    private static Mesh ReadMesh(JObject entry, string name)
    {
        var vertices = ReadVectors(entry["vertices"], name);
        int[] triangles = ((JArray)entry["triangles"]).Values<int>().ToArray();
        Require(triangles.Length > 0 && triangles.Length % 3 == 0 && triangles.All(i => i >= 0 && i < vertices.Length), "Invalid triangle indices: " + name);
        var mesh = new Mesh { name = name, indexFormat = vertices.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.vertices = vertices;
        if (entry["triangleMaterials"] is JArray triangleMaterials && entry["materials"] is JArray materialNames)
        {
            int[] assignments = triangleMaterials.Values<int>().ToArray();
            Require(assignments.Length == triangles.Length / 3 && assignments.All(i => i >= 0 && i < materialNames.Count), "Invalid triangle material assignments: " + name);
            // Material roles determine authored UVs, not renderer ownership.
            // All regions sample the same native body atlas, so one native
            // material handles the entire wheel through paint and explosion.
            mesh.triangles = triangles;
        }
        else mesh.triangles = triangles;
        if (entry["uv"] is JArray uv)
        {
            Require(uv.Count == vertices.Length, "UV count differs from vertices: " + name);
            mesh.uv = uv.Select(v => new Vector2(Finite(v[0]), Finite(v[1]))).ToArray();
        }
        else mesh.uv = vertices.Select(v => new Vector2(v.z, v.y)).ToArray();
        if (entry["normals"] != null)
        {
            var normals = ReadVectors(entry["normals"], name + " normals");
            Require(normals.Length == vertices.Length, "Normal count differs from vertices: " + name);
            mesh.normals = normals;
        }
        else mesh.RecalculateNormals();
        mesh.RecalculateBounds(); mesh.RecalculateTangents(); return mesh;
    }
    private static void ReplaceAsset(Object asset, string path)
    {
        if (AssetDatabase.LoadMainAssetAtPath(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
    }
    private static Vector3[] ReadVectors(JToken token, string name)
    {
        var vectors = token as JArray;
        Require(vectors != null && vectors.Count > 0, "Missing vector array: " + name);
        return vectors.Select(v => new Vector3(Finite(v[0]), Finite(v[1]), Finite(v[2]))).ToArray();
    }
    private static float Finite(JToken token)
    {
        float value = token.Value<float>(); Require(!float.IsNaN(value) && !float.IsInfinity(value), "Non-finite mesh coordinate."); return value;
    }
    private static string RequiredEnvironment(string name)
    {
        string value = Environment.GetEnvironmentVariable(name);
        Require(!string.IsNullOrWhiteSpace(value), "Required environment variable is missing: " + name); return value;
    }
    private static string Hash(string path)
    {
        using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }
    private static void Require(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); }
}
#endif
