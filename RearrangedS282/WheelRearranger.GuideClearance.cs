#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 19 Nov 2026 (4-4-0): the guide's thin rear plate hung through the
        // front driver. The mapping above keeps the guide at the pre-spacing drive
        // frame, but changes to the coupled spacing can carry the drivers
        // ahead of that plate. Hold the guide's front end at the cylinder and pull
        // only its rear end forward, to GuideDriverClearanceM ahead of the front tyre.
        // A plate already clear of the front driver, or sitting behind it in the
        // gap to the next one, is left untouched.
        internal const float GuideDriverClearanceM = .05f, MinGuideLengthM = 1.4f, GuideRearPlateM = .14f;
        // James, 20 Nov 2026: where the cylinders were drawn forward (ApplyCylinderAdvance) the guide
        // is stretched rearward by the same amount, so its rear plate stays where it was, in the gap
        // between the first two drivers, instead of moving into the front tyre.
        // A negative advance on the Ten-Wheeler shortens the guide at the cylinder end.
        private float guideAdvanceM;

        private void StretchGuidesRearward(IEnumerable<Transform> guides, float advance)
        {
            foreach (var guide in guides)
            {
                var mesh = guide != null ? guide.GetComponent<MeshFilter>()?.sharedMesh : null;
                // Drawn extent, not bounds: LMS LOD1 guides carry the whole LOD1 body buffer
                // (bounds measured 12.00 m and 15.86 m "guides" on the 4-12-2 and 4-8-2 Express).
                if (!DrawnMesh.TryZRange(mesh, out float meshRear, out float meshFront)) continue;
                var frontPoint = new Vector3(0f, 0f, meshFront);
                float rear = transform.InverseTransformPoint(guide.TransformPoint(new Vector3(0f, 0f, meshRear))).z;
                float front = transform.InverseTransformPoint(guide.TransformPoint(frontPoint)).z;
                float length = front - rear;
                if (!(length > .01f)) continue;
                var before = guide.TransformPoint(frontPoint);
                var scale = guide.localScale; scale.z *= (length + advance) / length; guide.localScale = scale;
                guide.position += before - guide.TransformPoint(frontPoint);
                Main.Logger.Log("Crosshead guide " + guide.name + " length adjusted from " + length.ToString("F2") + " to " +
                    (length + advance).ToString("F2") + " m with its rear plate held.");
            }
        }

        private IEnumerable<Transform> NativeCrossheadGuides()
        {
            foreach (string lod in new[] { "Static_LOD0", "Static_LOD1" })
            {
                var container = transform.Find("LocoS282A_Body/" + lod);
                if (container == null) continue;
                foreach (Transform split in container)
                {
                    if (!split.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) continue;
                    foreach (string side in new[] { "l", "r" })
                    {
                        var guide = split.Find("s282a_crosshead_guide_" + side);
                        if (guide != null) yield return guide;
                    }
                }
            }
        }

        // James, 8 Dec 2026 (0-12-0): the rear plate cut the rear half of the lead driver. Draw the
        // plate midway between the first two driver axles. Only the vertices in the plate's end of
        // the guide mesh move, so the plate keeps its thickness, the bars reach back to it and the
        // cylinder end, crosshead and motion stay put. The depth is EasyRider's plate slab.
        private const float GuidePlateSlabM = .25f;

        private void MoveZeroTwelveGuidePlate(int id)
        {
            if (id != (int)WheelArrangementType.s0120) return;
            var axles = new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel,
                    fourthRightDriveWheel, fifthRightDriveWheel, sixthRightDriveWheel }
                .Where(w => w != null && w.gameObject.activeInHierarchy)
                .Select(w => transform.InverseTransformPoint(ResolvePresentedWheel(w).position).z)
                .OrderByDescending(z => z).Take(2).ToArray();
            if (axles.Length != 2) return;
            float target = (axles[0] + axles[1]) * .5f;
            foreach (var guide in NativeCrossheadGuides())
                if (TryGuidePlateZ(guide, out float plateZ)) MoveGuidePlate(guide, target - plateZ);
        }

        // James, 8 Dec 2026 (4-12-2): ShortenCrossheadGuides stops at MinGuideLengthM, which left the
        // rear plate in the lead driver. Move only the plate end forward, GuideDriverClearanceM ahead
        // of the lead tyre; the bars and cylinder end stay. Capped to the plate slab so the moved
        // vertices cannot pass the bar vertices beyond it.
        private void MoveUnionPacificGuidePlate(int id)
        {
            if (id != (int)WheelArrangementType.s4122) return;
            var wheels = new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel,
                    fourthRightDriveWheel, fifthRightDriveWheel, sixthRightDriveWheel }
                .Where(w => w != null && w.gameObject.activeInHierarchy).ToArray();
            if (wheels.Length == 0) return;
            float frontZ = wheels.Max(w => transform.InverseTransformPoint(ResolvePresentedWheel(w).position).z);
            float limit = frontZ + .7121f * driveR.localScale.z + GuideDriverClearanceM;
            foreach (var guide in NativeCrossheadGuides().ToList())
            {
                var filter = guide.GetComponent<MeshFilter>();
                if (!DrawnMesh.TryZRange(filter != null ? filter.sharedMesh : null, out float meshRear, out _)) continue;
                float rear = transform.InverseTransformPoint(guide.TransformPoint(new Vector3(0f, 0f, meshRear))).z;
                if (rear >= limit) continue;
                float slab = (guide.TransformVector(Vector3.forward).magnitude / transform.TransformVector(Vector3.forward).magnitude)
                    * (GuidePlateSlabM - GuideRearPlateM);
                float move = Mathf.Min(limit - rear, slab);
                if (move < limit - rear)
                    Main.Logger.Warning($"4-12-2 guide {guide.name}: plate needs {limit - rear:F3} m to clear the lead driver; moved {move:F3} m (slab limit).");
                MoveGuidePlate(guide, move);
            }
        }

        // The cylinder and driver maps can differ. Measure in each engine's own
        // frame after mapping, so a curve cannot change the result.
        private void ClearDriverGuidePlates(int id)
        {
            if (WheelArrangement.IsTank(id))
            {
                // A tank engine's leading driven axle lies under the rear web. Moving the
                // plate forward would shorten the slide below its working length.
                // Keep the outboard guide beyond the .91 m tyre envelope at both LODs.
                foreach (var guide in NativeCrossheadGuides())
                {
                    var filter = guide.GetComponent<MeshFilter>();
                    var source = filter.sharedMesh;
                    var map = transform.worldToLocalMatrix * guide.localToWorldMatrix;
                    var outward = guide.name.EndsWith("_l", StringComparison.Ordinal) ? Vector3.left : Vector3.right;
                    var copy = ArticulatedFrameClipper.Clip(source, map.inverse.MultiplyPoint3x4(outward * .93f),
                        map.transpose.MultiplyVector(outward), true);
                    copy.name = "[tank engine guide] " + source.name;
                    inspectionRestore.Add(() =>
                    {
                        if (filter && filter.sharedMesh == copy) filter.sharedMesh = source;
                        Destroy(copy);
                    });
                    filter.sharedMesh = copy;
                }
                return;
            }
            if (EasyRiderBogiePlacement.IsSelected(id) || WheelArrangement.IsSingleDriver(id)) return;
#if B99_TURBINE_TRIAL
            if (id == (int)WheelArrangementType.s686Turbine) return;
#endif
            foreach (var group in DescribeDriverGroups())
            {
                var frame = group.EngineRoot;
                if (frame == null || group.Wheels.Length == 0) continue;
                // Native split parts include both LODs. Articulated engines own
                // their own guide copies as direct children (including Franklin).
                var guides = frame == group.Body ? NativeCrossheadGuides() :
                    frame.Cast<Transform>().Where(t => t == rearGuideL || t == rearGuideR ||
                        t.name.EndsWith("s282a_crosshead_guide_l", StringComparison.Ordinal) ||
                        t.name.EndsWith("s282a_crosshead_guide_r", StringComparison.Ordinal));
                foreach (var guide in guides)
                    if (guide.gameObject.activeSelf) ClearDriverGuidePlate(group, guide);
            }
        }

        private void ClearDriverGuidePlate(DriverGroup group, Transform guide)
        {
            var mesh = guide.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null || !mesh.isReadable || !DrawnMesh.TryZRange(mesh, out float rear, out _)) return;
            var frame = group.EngineRoot;
            var map = frame.worldToLocalMatrix * guide.localToWorldMatrix;
            var vertices = mesh.vertices;
            var indices = mesh.triangles;
            // Native swept radii measured at the flange and blind tyre. Both
            // use the actual presentation scale, independent of wheel phase.
            var wheels = group.Wheels.Select(axle => (
                hub: frame.InverseTransformPoint(axle.wheel.position),
                radius: (axle.flanged ? .759f : .718f) *
                    frame.InverseTransformVector(axle.wheel.TransformVector(Vector3.up)).magnitude)).ToArray();
            float back = float.NegativeInfinity, forward = float.PositiveInfinity;
            float centre = map.MultiplyPoint3x4(new Vector3(0, 0, rear + GuideRearPlateM * .5f)).z;
            // Only the upper and lower webs cross the tyre. A bounding box of
            // the complete bracket includes the empty opening at axle height.
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = vertices[indices[i]];
                var b = vertices[indices[i + 1]];
                var c = vertices[indices[i + 2]];
                if (Mathf.Max(a.z, Mathf.Max(b.z, c.z)) > rear + GuidePlateSlabM) continue;
                a = map.MultiplyPoint3x4(a);
                b = map.MultiplyPoint3x4(b);
                c = map.MultiplyPoint3x4(c);
                var lo = Vector3.Min(a, Vector3.Min(b, c));
                var hi = Vector3.Max(a, Vector3.Max(b, c));
                // Native wheel half-width stations, including the inside flange.
                if (lo.x > .91f || hi.x < -.91f || (lo.x > -.68f && hi.x < .68f)) continue;
                foreach (var (hub, radius) in wheels)
                {
                    float dy = hub.y - Mathf.Clamp(hub.y, lo.y, hi.y);
                    if (Mathf.Abs(dy) >= radius) continue;
                    float reach = Mathf.Sqrt(radius * radius - dy * dy);
                    if (hub.z > centre) forward = Mathf.Min(forward, hub.z - reach - hi.z);
                    else back = Mathf.Max(back, hub.z + reach - lo.z);
                }
            }
            if (back <= 0f && forward >= 0f) return;
            if (back > forward)
            {
                Main.Logger.Warning($"No gap for {group.Name} guide {guide.name} between drivers.");
                return;
            }
            float move = float.IsNegativeInfinity(back) ? forward - GuideDriverClearanceM :
                float.IsPositiveInfinity(forward) ? back + GuideDriverClearanceM : (back + forward) * .5f;
            if (move > 0f)
            {
                // Keep the plate behind the first stationary bar section.
                float cut = rear + GuidePlateSlabM;
                float end = indices.Select(i => vertices[i].z).Where(z => z <= cut).Max();
                float next = indices.Select(i => vertices[i].z).Where(z => z > cut).DefaultIfEmpty(end).Min();
                move = Mathf.Min(move, (next - end) * map.MultiplyVector(Vector3.forward).z - .005f);
                if (move <= back)
                {
                    Main.Logger.Warning($"Insufficient slide bar length for {group.Name} guide {guide.name}.");
                    return;
                }
            }
            MoveGuidePlate(guide, move, frame);
        }

        // Car z of the middle of the guide's rear plate.
        private bool TryGuidePlateZ(Transform guide, out float z)
        {
            z = 0f;
            var filter = guide.GetComponent<MeshFilter>();
            if (!DrawnMesh.TryZRange(filter != null ? filter.sharedMesh : null, out float meshRear, out _)) return false;
            z = transform.InverseTransformPoint(guide.TransformPoint(new Vector3(0f, 0f, meshRear + GuideRearPlateM * .5f))).z;
            return true;
        }

        // Moves the plate end of one guide mesh along the car (negative is rearward) on a private copy.
        private void MoveGuidePlate(Transform guide, float move, Transform frame = null)
        {
            var filter = guide.GetComponent<MeshFilter>();
            var source = filter != null ? filter.sharedMesh : null;
            if (!DrawnMesh.TryZRange(source, out float meshRear, out _)) return;
            var offset = guide.InverseTransformVector((frame ?? transform).TransformVector(Vector3.forward * move));
            var vertices = source.vertices;
            // Drawn vertices only: LOD1 guides carry the whole LOD1 body buffer.
            var drawn = new HashSet<int>(Enumerable.Range(0, source.subMeshCount).SelectMany(source.GetTriangles));
            foreach (int i in drawn)
                if (vertices[i].z <= meshRear + GuidePlateSlabM) vertices[i] += offset;
            var copy = Instantiate(source);
            copy.name = "[moved guide plate] " + source.name;
            copy.vertices = vertices;
            copy.RecalculateBounds();
            // Undone with the other guide-plate mesh copies on every switch.
            inspectionRestore.Add(() =>
            {
                if (filter != null && filter.sharedMesh == copy) filter.sharedMesh = source;
                Destroy(copy);
            });
            filter.sharedMesh = copy;
            Main.Logger.Log("Crosshead guide " + guide.name + " rear plate moved " + move.ToString("F3") + " m.");
        }

        private void ShortenCrossheadGuides()
        {
            if (guideAdvanceM != 0f)
                StretchGuidesRearward(pacificHudsonParts.Where(p => p.IsGuide).Select(p => p.Transform), guideAdvanceM);
            bool found = false; float frontZ = float.NegativeInfinity;
            foreach (var wheel in new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel, fourthRightDriveWheel })
            {
                if (wheel == null || !wheel.gameObject.activeInHierarchy) continue;
                frontZ = Mathf.Max(frontZ, transform.InverseTransformPoint(ResolvePresentedWheel(wheel).position).z);
                found = true;
            }
            if (!found) return;
            float radius = .7121f * driveR.localScale.z;
            foreach (var entry in pacificHudsonParts)
            {
                var guide = entry.IsGuide ? entry.Transform : null;
                var mesh = guide != null ? guide.GetComponent<MeshFilter>()?.sharedMesh : null;
                // Drawn extent, not bounds (LOD1 guides were never shortened: their bounds start at z -2.26).
                if (!DrawnMesh.TryZRange(mesh, out float meshRear, out float meshFront)) continue;
                var rearPoint = new Vector3(0f, 0f, meshRear); var frontPoint = new Vector3(0f, 0f, meshFront);
                float rear = transform.InverseTransformPoint(guide.TransformPoint(rearPoint)).z;
                float front = transform.InverseTransformPoint(guide.TransformPoint(frontPoint)).z;
                float length = front - rear;
                if (!(length > .01f)) continue;
                float plate = GuideRearPlateM * length / (meshFront - meshRear);
                float limit = frontZ + radius + GuideDriverClearanceM;
                if (rear >= limit || rear + plate <= frontZ - radius) continue;
                float newLength = Mathf.Max(front - limit, MinGuideLengthM);
                var before = guide.TransformPoint(frontPoint);
                var scale = guide.localScale; scale.z *= newLength / length; guide.localScale = scale;
                guide.position += before - guide.TransformPoint(frontPoint);
                Main.Logger.Log("Crosshead guide " + guide.name + " shortened from " + length.ToString("F2") + " to " +
                    newLength.ToString("F2") + " m, rear plate clear of the front driver.");
            }
        }
    }
}
#endif
