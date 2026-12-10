#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Linq;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // Compound cab pressure dials (James, 22 Nov 2026). On the compounds the
    // native CHEST dial read the LP stage and confused players. While a compound
    // is active the native CHEST dial (0-18 bar, label kept) reads the HP chests,
    // and a native-style 0-8 bar dial above it on the same copper line reads the
    // LP receiver. Native readers and needles only: the LP dial body is the
    // cab's own 0-8 bar brake dial print, copied from s282_gauges.
    internal partial class WheelRearranger
    {
        internal const string NativeChestPortId = ArticulatedSimulation.MainEngineId + ".STEAM_CHEST_PRESSURE";
        internal const string HighPressureChestPortId = ArticulatedSimulation.RearEngineId + ".STEAM_CHEST_PRESSURE";
        private const string LowPressureDialName = "[Rearranged LP receiver dial]";
        private const string LowPressureNeedleName = "[Rearranged LP receiver needle]";
        private const string LowPressureHousingName = "[Rearranged LP receiver housing]";
        // Above the CHEST dial in its own frame (right, up, out), on the copper
        // line: the two radii (41 + 44 mm) plus about 10 mm. Tune after an in-game look.
        internal static readonly Vector3 LowPressureDialOffset = new Vector3(-.012f, .095f, 0f);
        // Absolute bar, like the native CHEST dial (1..19 for its 0-18 print).
        internal const float LowPressureDialMin = 1f, LowPressureDialMax = 9f;

        private IndicatorPortReader nativeChestReader;
        private GameObject lowPressureDial, lowPressureGauge, lowPressureNeedle, lowPressureHousing, lowPressureCan;
        private Mesh lowPressureMesh, lowPressureHousingMesh, lowPressureCanMesh;
        private int compoundGaugeGeneration;

        private void OnInteriorLoadedForGauges(GameObject interior) => RefreshCompoundGauges();
        private void OnInteriorUnloadingForGauges(GameObject interior) { compoundGaugeGeneration++; ClearCompoundGauges(); }

        // After every switch and every interior load. Built a few frames later,
        // once the native IndicatorPortReadersController.Start has bound readers.
        private void RefreshCompoundGauges()
        {
            compoundGaugeGeneration++;
            ClearCompoundGauges();
            if (loco == null || loco.loadedInterior == null || articulatedSimulation?.CompoundActive != true) return;
            if (isActiveAndEnabled) StartCoroutine(BuildCompoundGaugesLater(compoundGaugeGeneration));
        }

        private IEnumerator BuildCompoundGaugesLater(int generation)
        {
            yield return null; yield return null; yield return null;
            if (generation != compoundGaugeGeneration || loco == null || loco.loadedInterior == null ||
                articulatedSimulation?.CompoundActive != true || loco.SimController?.simFlow == null) yield break;
            try { BuildCompoundGauges(loco.loadedInterior); }
            catch (Exception ex)
            {
                ClearCompoundGauges();
                Main.Logger.Warning("Compound cab dials unavailable; the native CHEST dial is unchanged: " + ex.Message);
            }
        }

        private void BuildCompoundGauges(GameObject interior)
        {
            var flow = loco.SimController.simFlow;
            var readers = interior.GetComponentsInChildren<IndicatorPortReader>(true).Where(r => r.portId == NativeChestPortId).ToArray();
            if (readers.Length != 1) throw new InvalidOperationException("Expected one native CHEST dial, found " + readers.Length + ".");
            var chest = readers[0];
            var chestGauge = chest.GetComponent<IndicatorGaugeLagging>();
            if (chestGauge == null || chestGauge.needle == null) throw new InvalidOperationException("The native CHEST dial has no needle.");
            if (!flow.TryGetPort(HighPressureChestPortId, out var high) || !flow.TryGetPort(NativeChestPortId, out var low))
                throw new InvalidOperationException("Compound chest ports are missing.");
            var controller = interior.GetComponentInChildren<IndicatorPortReadersController>(true);
            if (controller == null) throw new InvalidOperationException("The cab indicator controller is missing.");

            var source = interior.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(f => f.sharedMesh != null && f.sharedMesh.name.StartsWith("s282_gauges", StringComparison.Ordinal));
            var sourceRenderer = source != null ? source.GetComponent<MeshRenderer>() : null;
            if (source == null || sourceRenderer == null) throw new InvalidOperationException("The cab dial mesh s282_gauges is missing.");
            var mesh = source.sharedMesh;
            if (!mesh.isReadable) throw new InvalidOperationException("The cab dial mesh is not readable.");
            var vertices = mesh.vertices; var uv = mesh.uv; var normals = mesh.normals;
            var triangles = Enumerable.Range(0, mesh.subMeshCount).Select(s => mesh.GetTriangles(s)).ToArray();
            var pieces = CompoundGaugeGeometry.Pieces(vertices, uv, triangles);
            var chestDial = CompoundGaugeGeometry.DialNear(pieces, vertices, uv, source.transform.InverseTransformPoint(chestGauge.needle.position));
            var brakeDial = CompoundGaugeGeometry.DialWithFace(pieces, vertices, uv, CompoundGaugeGeometry.LowPressureFaceUv);
            var copy = CompoundGaugeGeometry.Place(brakeDial, chestDial, LowPressureDialOffset, vertices, normals, uv, mesh.subMeshCount);

            lowPressureMesh = new Mesh { name = LowPressureDialName };
            lowPressureMesh.vertices = copy.Vertices; lowPressureMesh.normals = copy.Normals; lowPressureMesh.uv = copy.Uv;
            lowPressureMesh.subMeshCount = mesh.subMeshCount;
            for (int s = 0; s < mesh.subMeshCount; s++) lowPressureMesh.SetTriangles(copy.SubMeshTriangles[s], s);
            lowPressureMesh.RecalculateBounds();
            lowPressureDial = new GameObject(LowPressureDialName);
            lowPressureDial.layer = source.gameObject.layer;
            lowPressureDial.transform.SetParent(source.transform, false);
            lowPressureDial.AddComponent<MeshFilter>().sharedMesh = lowPressureMesh;
            lowPressureDial.AddComponent<MeshRenderer>().sharedMaterials = sourceRenderer.sharedMaterials;

            BuildLowPressureHousing(interior, source, chestDial, copy.Centre - chestDial.Frame.Centre);
            try { BuildLowPressureCan(interior, source, chestDial, copy.Centre - chestDial.Frame.Centre); }
            catch (Exception error) { Main.Logger.Warning("Compound cab dials: the brass dial housing could not be copied (" + error.Message + "); the LP dial keeps its glass only."); }

            // LP needle: the native CHEST reader/gauge and needle, cloned and
            // moved by the same displacement as the dial.
            var shift = source.transform.TransformPoint(copy.Centre) - source.transform.TransformPoint(chestDial.Frame.Centre);
            lowPressureGauge = Object.Instantiate(chest.gameObject, chest.transform.parent);
            lowPressureGauge.name = LowPressureNeedleName;
            lowPressureGauge.transform.position += shift;
            var lpGauge = lowPressureGauge.GetComponent<IndicatorGaugeLagging>();
            if (!lpGauge.needle.IsChildOf(lowPressureGauge.transform))
            {
                lowPressureNeedle = Object.Instantiate(chestGauge.needle.gameObject, chestGauge.needle.parent);
                lowPressureNeedle.name = LowPressureNeedleName + " needle";
                lowPressureNeedle.transform.position = chestGauge.needle.position + shift;
                lpGauge.needle = lowPressureNeedle.transform;
            }
            lpGauge.minValue = LowPressureDialMin; lpGauge.maxValue = LowPressureDialMax;
            var lpReader = lowPressureGauge.GetComponent<IndicatorPortReader>();
            lpReader.portId = NativeChestPortId;
            lpReader.Init(low, null, null);
            Append(controller, lpReader);

            // HP on the native CHEST dial.
            chest.Deinit(); chest.portId = HighPressureChestPortId; chest.Init(high, null, null);
            nativeChestReader = chest;
            Main.Logger.Log($"Compound cab dials on {currentWA}: CHEST reads the HP chests, a 0-8 bar dial above it reads the LP receiver.");
        }

        // James, 24 Nov 2026: the LP dial looked right but sat in no housing. The native dials' cans
        // are drawn by the cab mesh s282_glass (one piece per dial); copy the CHEST dial's piece to the
        // LP position. A missing or unreadable mesh leaves the dial as it was.
        private void BuildLowPressureHousing(GameObject interior, MeshFilter dialSource, CompoundGaugeGeometry.Dial chestDial, Vector3 shift)
        {
            // 10 Dec 2026: the exact name never matched in game, and the first prefix match was a different glass
            // mesh with no can at the chest dial (that threw and took the whole compound dial setup with it).
            // Try every s282_glass* mesh; use the first with a housing at the chest dial. Any failure here leaves
            // the LP dial without a housing but never undoes the dials.
            MeshFilter glass = null; MeshRenderer glassRenderer = null; Mesh mesh = null;
            Vector3[] vertices = null, normals = null; CompoundGaugeGeometry.Copy copy = null;
            var tried = new System.Collections.Generic.List<string>();
            // The dial cans are in s282_glass, which is not under the cab interior (only the _pressuremeter and
            // _temperature glass are); search the locomotive too, the plain s282_glass first.
            var candidates = interior.GetComponentsInChildren<MeshFilter>(true)
                .Concat(loco != null ? loco.GetComponentsInChildren<MeshFilter>(true) : Enumerable.Empty<MeshFilter>())
                .Where(f => f.sharedMesh != null && f.sharedMesh.name.StartsWith("s282_glass", StringComparison.Ordinal))
                .Distinct()
                .OrderBy(f => f.sharedMesh.name.StartsWith("s282_glass_", StringComparison.Ordinal) ? 1 : 0)
                .ToArray();
            foreach (var candidate in candidates)
            {
                var renderer = candidate.GetComponent<MeshRenderer>();
                var m = candidate.sharedMesh;
                if (renderer == null || !m.isReadable) { tried.Add(m.name + " (unreadable or no renderer)"); continue; }
                try
                {
                    var toDial = dialSource.transform.worldToLocalMatrix * candidate.transform.localToWorldMatrix;
                    var v = m.vertices.Select(p => toDial.MultiplyPoint3x4(p)).ToArray();
                    var n = m.normals.Select(p => toDial.MultiplyVector(p).normalized).ToArray();
                    var t = Enumerable.Range(0, m.subMeshCount).Select(s => m.GetTriangles(s)).ToArray();
                    var housing = CompoundGaugeGeometry.HousingNear(CompoundGaugeGeometry.Pieces(v, m.uv, t), chestDial.Frame.Centre);
                    copy = CompoundGaugeGeometry.PlaceHousing(housing, shift, v, n, m.uv, m.subMeshCount);
                    glass = candidate; glassRenderer = renderer; mesh = m; vertices = v; normals = n;
                    break;
                }
                catch (Exception error) { tried.Add(m.name + " (" + error.Message + ")"); }
            }
            if (glass == null)
            {
                Main.Logger.Warning("Compound cab dials: no dial housing found (" + (tried.Count == 0 ? "no s282_glass mesh in the cab" : string.Join("; ", tried)) + "); the LP dial has no housing.");
                return;
            }
            Main.Logger.Log("Compound cab dials: LP dial housing copied from " + mesh.name + ".");
            lowPressureHousingMesh = new Mesh { name = LowPressureHousingName };
            lowPressureHousingMesh.vertices = copy.Vertices; lowPressureHousingMesh.normals = copy.Normals; lowPressureHousingMesh.uv = copy.Uv;
            lowPressureHousingMesh.subMeshCount = mesh.subMeshCount;
            for (int s = 0; s < mesh.subMeshCount; s++) lowPressureHousingMesh.SetTriangles(copy.SubMeshTriangles[s], s);
            lowPressureHousingMesh.RecalculateBounds();
            lowPressureHousing = new GameObject(LowPressureHousingName);
            lowPressureHousing.layer = glass.gameObject.layer;
            lowPressureHousing.transform.SetParent(dialSource.transform, false);
            lowPressureHousing.AddComponent<MeshFilter>().sharedMesh = lowPressureHousingMesh;
            lowPressureHousing.AddComponent<MeshRenderer>().sharedMaterials = glassRenderer.sharedMaterials;
        }

        // James, 10 Dec 2026: s282_glass holds only the dial's glass lens; the brass can around the CHEST dial is
        // a separate piece of another cab mesh. Find it by position: among readable meshes (not the dials, the
        // glass or our own copies) whose bounds reach the CHEST dial, the piece centred within 6 cm of the dial
        // and 5-20 cm across. Copy it, with its materials, by the same shift as the LP dial.
        private void BuildLowPressureCan(GameObject interior, MeshFilter dialSource, CompoundGaugeGeometry.Dial chestDial, Vector3 shift)
        {
            var centreWorld = dialSource.transform.TransformPoint(chestDial.Frame.Centre);
            var tried = new System.Collections.Generic.List<string>();
            var filters = interior.GetComponentsInChildren<MeshFilter>(true)
                .Concat(loco != null ? loco.GetComponentsInChildren<MeshFilter>(true) : Enumerable.Empty<MeshFilter>())
                .Where(f => f.sharedMesh != null && !f.sharedMesh.name.StartsWith("s282_gauges", StringComparison.Ordinal) &&
                    !f.sharedMesh.name.StartsWith("s282_glass", StringComparison.Ordinal) && !f.name.StartsWith("[Rearranged", StringComparison.Ordinal))
                .Distinct();
            foreach (var candidate in filters)
            {
                var renderer = candidate.GetComponent<MeshRenderer>();
                if (renderer == null) continue;
                var bounds = renderer.bounds; bounds.Expand(.04f);
                if (!bounds.Contains(centreWorld)) continue;
                var m = candidate.sharedMesh;
                if (!m.isReadable) { tried.Add(m.name + " (unreadable)"); continue; }
                var toDial = dialSource.transform.worldToLocalMatrix * candidate.transform.localToWorldMatrix;
                var v = m.vertices.Select(p => toDial.MultiplyPoint3x4(p)).ToArray();
                var n = m.normals.Select(p => toDial.MultiplyVector(p).normalized).ToArray();
                var t = Enumerable.Range(0, m.subMeshCount).Select(s => m.GetTriangles(s)).ToArray();
                var can = CompoundGaugeGeometry.Pieces(v, m.uv, t)
                    .Where(p => (p.Centroid - chestDial.Frame.Centre).magnitude < .06f && p.Extent > .05f && p.Extent < .20f)
                    .OrderBy(p => (p.Centroid - chestDial.Frame.Centre).magnitude).FirstOrDefault();
                if (can == null) { tried.Add(m.name + " (no piece at the dial)"); continue; }
                var copy = CompoundGaugeGeometry.PlaceHousing(can, shift, v, n, m.uv, m.subMeshCount);
                lowPressureCanMesh = new Mesh { name = LowPressureHousingName + " can" };
                lowPressureCanMesh.vertices = copy.Vertices; lowPressureCanMesh.normals = copy.Normals; lowPressureCanMesh.uv = copy.Uv;
                lowPressureCanMesh.subMeshCount = m.subMeshCount;
                for (int s = 0; s < m.subMeshCount; s++) lowPressureCanMesh.SetTriangles(copy.SubMeshTriangles[s], s);
                lowPressureCanMesh.RecalculateBounds();
                lowPressureCan = new GameObject(LowPressureHousingName + " can");
                lowPressureCan.layer = candidate.gameObject.layer;
                lowPressureCan.transform.SetParent(dialSource.transform, false);
                lowPressureCan.AddComponent<MeshFilter>().sharedMesh = lowPressureCanMesh;
                lowPressureCan.AddComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
                Main.Logger.Log("Compound cab dials: LP dial brass housing copied from " + m.name + " on " + candidate.name + " (" + can.Extent.ToString("F3") + " m).");
                return;
            }
            Main.Logger.Warning("Compound cab dials: no brass housing found at the chest dial (" + (tried.Count == 0 ? "no mesh reaches it" : string.Join("; ", tried)) + ").");
        }

        private void ClearCompoundGauges()
        {
            if (nativeChestReader != null)
            {
                nativeChestReader.Deinit(); nativeChestReader.portId = NativeChestPortId;
                if (loco?.SimController?.simFlow != null && loco.SimController.simFlow.TryGetPort(NativeChestPortId, out var native))
                    nativeChestReader.Init(native, null, null);
            }
            nativeChestReader = null;
            if (lowPressureGauge != null)
            {
                var reader = lowPressureGauge.GetComponent<IndicatorPortReader>();
                reader?.Deinit();
                var controller = lowPressureGauge.transform.root.GetComponentInChildren<IndicatorPortReadersController>(true);
                if (controller?.entries != null) controller.entries = controller.entries.Where(e => e != null && e != reader).ToArray();
                lowPressureGauge.SetActive(false); Object.Destroy(lowPressureGauge);
            }
            if (lowPressureNeedle != null) { lowPressureNeedle.SetActive(false); Object.Destroy(lowPressureNeedle); }
            if (lowPressureDial != null) { lowPressureDial.SetActive(false); Object.Destroy(lowPressureDial); }
            if (lowPressureMesh != null) Object.Destroy(lowPressureMesh);
            if (lowPressureHousing != null) { lowPressureHousing.SetActive(false); Object.Destroy(lowPressureHousing); }
            if (lowPressureCan != null) { lowPressureCan.SetActive(false); Object.Destroy(lowPressureCan); }
            if (lowPressureCanMesh != null) Object.Destroy(lowPressureCanMesh);
            lowPressureCan = null; lowPressureCanMesh = null;
            if (lowPressureHousingMesh != null) Object.Destroy(lowPressureHousingMesh);
            lowPressureGauge = lowPressureNeedle = lowPressureDial = lowPressureHousing = null; lowPressureMesh = lowPressureHousingMesh = null;
        }
    }
}
#endif
