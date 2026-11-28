#if B99_STIRLING_SINGLE
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CarChanger.Common.Components;
using CarChanger.Game;
using DV;
using DV.Customization.Paint;
using UnityEngine;

namespace RearrangedS282
{
    // One visual lease owned by the existing 2-2-2 arrangement. Original meshes
    // sample measured native body atlas regions and follow the actual car's paint.
    internal sealed class StirlingBodywork : MonoBehaviour, IDisposable
    {
        internal const string PrefabAddress = "assets/stirling/stirling_bodywork.prefab";
        internal const string BundleRelativePath = "assets/Stirling/stirling_bodywork";
        private static AssetBundle bundle;
        private static GameObject prefab;
        // Read-only authored geometry source for the existing physical owner.
        // Callers must never mutate this shared prefab asset.
        internal static GameObject ContactPrefab { get { return LoadPrefab(); } }
        private static Mesh driverMesh;
        internal static Mesh DriverMesh
        {
            get
            {
                LoadPrefab();
                if (driverMesh == null) driverMesh = bundle.LoadAsset<Mesh>("assets/stirling/stirling_driver_right.asset");
                if (driverMesh == null) throw new InvalidOperationException("Stirling authored driver mesh is missing.");
                if (driverMesh.subMeshCount != 1) throw new InvalidOperationException("Stirling driver must use one native body material for complete paint/damage ownership.");
                return driverMesh;
            }
        }
        private static readonly Type Processor = typeof(ChangeObject).Assembly.GetType("CarChanger.Game.ComponentProcessor", true);
        private static readonly MethodInfo Process = Processor.GetMethod("ProcessComponents", BindingFlags.Public | BindingFlags.Static);
        private static readonly Type ExplosionManager = typeof(ChangeObject).Assembly.GetType("CarChanger.Game.Components.CarChangerExplosionManager", true);
        private static readonly MethodInfo PrepareExplosion = ExplosionManager.GetMethod("PrepareExplosionHandler", BindingFlags.Public | BindingFlags.Static);
        private static readonly FieldInfo UsingExploded = typeof(ExplosionModelHandler).GetField("usingExplodedModel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private TrainCar car;
        private Renderer source;
        private Material lastMaterial;
        private MaterialHolder materials;
        private ChangeObject change;
        private ExplosionModelHandler explosion;
        private TrainCarPaint exteriorPaint, interiorPaint;
        private Renderer[] runningGear = Array.Empty<Renderer>();
        private bool lastExploded, pending, disposed;
        internal Transform Root => change?.Instanced != null ? change.Instanced.transform : null;

        internal static StirlingBodywork Attach(TrainCar car)
        {
            if (car == null) throw new ArgumentNullException(nameof(car));
            var body = car.transform.Find("LocoS282A_Body/Static_LOD0/s282_locomotive_body");
            return Attach(car, body != null ? body.GetComponent<Renderer>() : null);
        }

        internal static StirlingBodywork Attach(TrainCar car, Renderer bodySource)
        {
            if (car == null) throw new ArgumentNullException(nameof(car));
            if (bodySource == null || bodySource.sharedMaterial == null)
                throw new InvalidOperationException("Stirling bodywork requires the actual native body renderer/material.");
            if (Process == null || PrepareExplosion == null || UsingExploded == null)
                throw new InvalidOperationException("Installed Car Changer does not expose the verified Stirling bodywork lifecycle.");
            var container = new GameObject("[Stirling Car Changer lease]");
            container.layer = car.gameObject.layer;
            var owner = container.AddComponent<StirlingBodywork>();
            owner.car = car; owner.source = bodySource;
            owner.exteriorPaint = car.PaintExterior; owner.interiorPaint = car.PaintInterior;
            try
            {
                owner.materials = new MaterialHolder(car) { Body = bodySource.sharedMaterial, BodyExploded = owner.ExplodedMaterial() };
                // Keep partially constructed geometry inside our own active parent
                // if the native constructor fails while processing its markers.
                owner.change = new ChangeObject(container.transform, LoadPrefab(), Array.Empty<GameObject>(), false, owner.materials);
                if (owner.Root == null) throw new InvalidOperationException("Car Changer did not instantiate Stirling bodywork.");
                owner.Root.name = "[Stirling single bodywork]";
                owner.CleanPaintPatch();
                if(car.GetComponent<BodyLengthRestoration>()?.Arrangement==(int)WheelArrangementType.s422)
                    owner.CopyBogieSprings();
                container.transform.SetParent(car.transform, false);
                owner.Refresh();
                if (owner.exteriorPaint != null) owner.exteriorPaint.OnThemeChanged += owner.PaintChanged;
                if (owner.interiorPaint != null) owner.interiorPaint.OnThemeChanged += owner.PaintChanged;
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private static GameObject LoadPrefab()
        {
            if (prefab != null) return prefab;
            string path = Path.Combine(Main.ModPath, BundleRelativePath);
            bundle = AssetBundle.LoadFromFile(path);
            if (bundle == null) throw new InvalidOperationException("Stirling bodywork bundle is missing: " + path);
            try
            {
                var candidate = bundle.LoadAsset<GameObject>(PrefabAddress);
                if (candidate == null || !candidate.activeSelf || candidate.GetComponentsInChildren<MeshFilter>(true).Length == 0 ||
                    candidate.GetComponentsInChildren<Collider>(true).Length != 0 || candidate.GetComponentsInChildren<Rigidbody>(true).Length != 0 ||
                    candidate.GetComponentsInChildren<Animator>(true).Length != 0)
                    throw new InvalidOperationException("Stirling bodywork must be an active visual-only prefab with authored meshes.");
                foreach (var component in candidate.GetComponentsInChildren<MonoBehaviour>(true))
                    if (!(component is SwapMaterialOnExplosion) && !(component is UseDefaultMaterial))
                        throw new InvalidOperationException("Stirling native bodywork contains a missing or unsupported marker.");
                foreach (var renderer in candidate.GetComponentsInChildren<Renderer>(true))
                    if (renderer.sharedMaterials.Any(m => m == null))
                        throw new InvalidOperationException("Stirling bodywork has a missing authored material.");
                prefab = candidate;
            }
            catch { bundle.Unload(true); bundle = null; throw; }
            return prefab;
        }

        // The authored "green" role spans native atlas u.225..300 v.270..310.
        // Stretched across the 3.3 m fender that patch shows its diagonal
        // grime bands and vertical streaks (James, 21 Nov 2026). Sample the
        // flattest sub-patch instead: lowest worst-case variation across the
        // base, DVRTNew, Museum New/Abandoned albedos and base/Primer normals.
        private static readonly Rect GreenSource = Rect.MinMaxRect(.225f, .270f, .300f, .310f);
        // James, 22 Nov 2026: that .0117 x .0049 patch left a featureless shaded slab. Use the larger
        // streak-free top band of the role instead (u.2665..2965 v.2958..3098, ~6x the area, aspect
        // near the source's): it keeps the mottled weathering (stock) and rust (Museum Abandoned)
        // above the vertical streaks (v<.2924) and clear of the diagonal grime bands at its sides.
        private static readonly Rect GreenClean = Rect.MinMaxRect(.2665f, .2958f, .2965f, .3098f);
        // Inside the marked right-hand S282 tender panel. The atlas stores the
        // longitudinal axis in V and the downward axis in U.
        private static readonly Rect TenderPanel = Rect.MinMaxRect(.622f, .384f, .704f, .718f);
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private readonly List<(MeshFilter Filter, Mesh Body, Mesh Tender)> fenders = new List<(MeshFilter, Mesh, Mesh)>();
        private void CleanPaintPatch()
        {
            foreach (var filter in Root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var uv = mesh.uv; bool changed = false;
                for (int i = 0; i < uv.Length; i++)
                {
                    var p = uv[i];
                    if (p.x < GreenSource.xMin - 1e-5f || p.x > GreenSource.xMax + 1e-5f || p.y < GreenSource.yMin - 1e-5f || p.y > GreenSource.yMax + 1e-5f) continue;
                    uv[i] = Rect.NormalizedToPoint(GreenClean, Rect.PointToNormalized(GreenSource, p)); changed = true;
                }
                if (!changed) continue;
                // Never mutate the shared bundle mesh: contacts read the prefab.
                var copy = Instantiate(mesh); copy.name = mesh.name + " (clean paint patch)"; copy.uv = uv;
                ownedMeshes.Add(copy); filter.sharedMesh = copy;
                if (!(filter.name.StartsWith("solid_guard_", StringComparison.Ordinal) ||
                    filter.name.StartsWith("guard_cap_", StringComparison.Ordinal))) continue;
                var tender = Instantiate(mesh);
                tender.name = mesh.name + " (tender side paint)";
                var tenderUv = mesh.uv;
                for (int i = 0; i < tenderUv.Length; i++)
                {
                    var p = Rect.PointToNormalized(GreenSource, tenderUv[i]);
                    tenderUv[i] = Rect.NormalizedToPoint(TenderPanel, new Vector2(1f - p.y, p.x));
                }
                tender.uv = tenderUv;
                tender.RecalculateTangents();
                ownedMeshes.Add(tender);
                fenders.Add((filter, copy, tender));
            }
        }

        // The authored lead leaves/eyes/buckle, axlebox and hangers are islands in
        // the joined suspension mesh. Copy those islands; leave its equaliser,
        // driver/rear suspension and the original lead assembly untouched.
        internal static Mesh CopyLeadSpringMesh(Mesh source) => BodyLengthMesh.SelectIslands(source,
            b=>b.min.z>9.74f&&b.max.z<10.68f&&b.min.y>.30f&&b.max.y<.98f);

        private void CopyBogieSprings()
        {
            foreach(string side in new[]{"left","right"})
            {
                var filter=Root.GetComponentsInChildren<MeshFilter>(true).Single(f=>f.name=="chassis_suspension_"+side);
                var mesh=CopyLeadSpringMesh(filter.sharedMesh);
                mesh.name="Stirling second lead suspension "+side;ownedMeshes.Add(mesh);
                var copy=Instantiate(filter.gameObject,filter.transform.parent,false);
                copy.name="[Stirling second lead suspension "+side+"]";
                copy.GetComponent<MeshFilter>().sharedMesh=mesh;
                // The lease is not parented to the car yet. Use its authored frame
                // so parenting applies the car's rotation only once to this offset.
                copy.transform.position+=Root.TransformVector(Vector3.forward*(StirlingLayout.BogieRearZ-StirlingLayout.FrontCarryingZ));
            }
        }

        private Material TenderPanelMaterial()
        {
            var types = Globals.G?.Types;
            if (car.isExploded || types == null || !types.TryGetLivery("LocoS282B", out var tender)) return null;
            var tenderBody = tender.prefab?.transform.Find("LocoS282B_Body/LOD0/s282_tender")?.GetComponent<Renderer>()?.sharedMaterial;
            var locoBody = car.carLivery?.prefab?.transform.Find("LocoS282A_Body/Static_LOD0/s282_locomotive_body")?.GetComponent<Renderer>()?.sharedMaterial;
            if (locoBody == null || tenderBody == null) return null;

            // Resolve the locomotive's own theme. A mismatched coupled tender,
            // or a skin supplied outside the native theme, must not recolour it.
            var theme = exteriorPaint?.CurrentTheme;
            var locoPaint = theme != null && theme.TryGetSubstitute(locoBody, out var loco) && loco.substitute != null
                ? loco.substitute : locoBody;
            if (source.sharedMaterial != locoPaint) return null;
            if (theme != null && theme.Allows(tender) && theme.TryGetSubstitute(tenderBody, out var paint) && paint.substitute != null)
                return paint.substitute;
            return locoPaint == locoBody ? tenderBody : null;
        }

        private void PaintChanged(TrainCarPaint _) => pending = true;

        // These renderers keep their existing native running-gear explosion
        // registration. This lease only follows the source's current paint and
        // keeps that registration's recovery material current after repainting.
        internal void BindRunningGear(IEnumerable<Renderer> renderers)
        {
            if (disposed) throw new ObjectDisposedException(nameof(StirlingBodywork));
            var bindings = renderers.Where(r => r != null).Distinct().ToArray();
            foreach (var renderer in bindings)
                if (!renderer.transform.IsChildOf(car.transform) || renderer.sharedMaterials.Length != 1 ||
                    renderer.GetComponentInParent<StirlingBodywork>() != null)
                    throw new ArgumentException("Stirling running-gear paint requires this car's separately owned single-material renderers.");
            runningGear = bindings;
            RefreshRunningGear();
        }

        private void RefreshRunningGear()
        {
            var handler = car.GetComponent<ExplosionModelHandler>();
            if (car.isExploded || (handler != null && handler.usingExplodedModel)) return;
            var material = source.sharedMaterial;
            var owned = new HashSet<Renderer>(runningGear.Where(r => r != null));
            foreach (var renderer in owned) renderer.sharedMaterial = material;
            foreach (var swap in handler?.materialSwaps ?? Array.Empty<ExplosionModelHandler.MaterialSwapData>())
            {
                var entries = swap?.affectedRenderers;
                if (entries == null) continue;
                for (int i = 0; i < entries.Count; i++)
                    if (owned.Contains(entries[i].renderer)) entries[i] = (entries[i].renderer, material);
            }
        }
        private Material ExplodedMaterial()
        {
            var handler = car.GetComponent<ExplosionModelHandler>();
            var swap = handler?.materialSwaps?.FirstOrDefault(s => s != null && s.swapMaterial != null &&
                ((s.affectedGameObjects ?? Array.Empty<GameObject>()).Any(root => root != null &&
                    (source.transform == root.transform || source.transform.IsChildOf(root.transform))) ||
                 (s.affectedRenderers != null && s.affectedRenderers.Any(pair => pair.renderer == source))));
            if (swap == null) throw new InvalidOperationException("Native S282 body explosion material was not found for Stirling bodywork.");
            return swap.swapMaterial;
        }
        private void LateUpdate()
        {
            if (disposed || car == null || source == null || (!pending && lastExploded == car.isExploded && ReferenceEquals(lastMaterial, source.sharedMaterial))) return;
            try { Refresh(); }
            catch (Exception error)
            {
                Main.Logger.LogException("Stirling Car Changer bodywork refresh failed", error);
                enabled = false;
            }
        }

        internal void Refresh()
        {
            if (disposed) return;
            if (car == null || source == null || Root == null) throw new InvalidOperationException("Stirling bodywork lost its native car/body source.");
            RemoveExplosion();
            materials.Body = source.sharedMaterial;
            materials.BodyExploded = ExplodedMaterial();
            Process.Invoke(null, new object[] { Root.gameObject, materials });
            var tenderPaint = TenderPanelMaterial();
            foreach (var (filter, body, tender) in fenders)
            {
                filter.sharedMesh = tenderPaint != null ? tender : body;
                if (tenderPaint != null) filter.GetComponent<Renderer>().sharedMaterial = tenderPaint;
            }
            explosion = (ExplosionModelHandler)PrepareExplosion.Invoke(null, new object[] { Root.gameObject, materials });
            RefreshRunningGear();
            lastMaterial = source.sharedMaterial; lastExploded = car.isExploded; pending = false;
        }

        private void RemoveExplosion()
        {
            if (explosion == null) return;
            var handler = explosion; var root = handler.gameObject; explosion = null;
            try
            {
                // Native recovery may have already reverted this handler.
                if ((bool)UsingExploded.GetValue(handler)) handler.RevertToUnexplodedModel();
            }
            finally { root.SetActive(false); DestroyOwned(root); }
        }

        private static void DestroyOwned(UnityEngine.Object item)
        {
            if (item == null) return;
            if (Application.isPlaying) Destroy(item); else DestroyImmediate(item);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // Keep managed event owners: native teardown can destroy the car first.
            if (!ReferenceEquals(exteriorPaint, null)) exteriorPaint.OnThemeChanged -= PaintChanged;
            if (!ReferenceEquals(interiorPaint, null)) interiorPaint.OnThemeChanged -= PaintChanged;
            exteriorPaint = interiorPaint = null;
            runningGear = Array.Empty<Renderer>();
            try { RemoveExplosion(); }
            finally
            {
                if (Root != null)
                {
                    Root.gameObject.SetActive(false);
                    if (!Application.isPlaying) DestroyImmediate(Root.gameObject);
                }
                try { change?.Clear(); }
                finally
                {
                    change = null;
                    foreach (var mesh in ownedMeshes) DestroyOwned(mesh);
                    ownedMeshes.Clear();
                    fenders.Clear();
                    if (gameObject != null) { gameObject.SetActive(false); DestroyOwned(gameObject); }
                }
            }
        }
        private void OnDestroy() => Dispose();
    }
}
#endif
