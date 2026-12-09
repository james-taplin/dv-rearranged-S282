#if B99_TURBINE_TRIAL
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DV.Simulation.Cars;
using DV.Wheels;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private const float TurbinePinShoulderX = .921f;
        private const float TurbinePinEndX = 1.01269f;
        private Transform[] turbineFront, turbineRear;
        private TurbineDrive turbineDrive;
        private readonly List<Object> turbineObjects = new List<Object>();
        private readonly List<GameObject> turbineRoots = new List<GameObject>();
        private readonly List<(MeshFilter Filter, Mesh Original)> turbineRods =
            new List<(MeshFilter Filter, Mesh Original)>();
        private readonly List<(LODGroup Group, LOD[] Levels, Vector3 Centre, float Size)> turbineLods =
            new List<(LODGroup, LOD[], Vector3, float)>();
        private readonly List<Renderer> turbinePaint = new List<Renderer>();
        private MeshRenderer turbinePaintSource;
        private Material turbinePaintMaterial;
        private ExplosionModelHandler turbineExplosion;
        private ThreeCylinderFrontSteps.Result turbineToolboxLids;

        private TurbineCylinderCocks turbineCocks;

        private void ApplyTurbine()
        {
            var move = transform.TransformVector(Vector3.back * TurbineBodyFit.DriverSetback);
            foreach (var drive in new[] { driveL, driveR }) drive.position += move;
            foreach (var fitting in prairieDriverFittings) fitting.Transform.position += move;
            foreach (var spark in new[] { spark1L, spark1R, spark2L, spark2R, spark3L, spark3R, spark4L, spark4R })
                spark.position += move;
            // Before anything else binds LODs: its restore must nest outside theirs.
            ApplyTurbineLeadAxle();
            ApplyTurbineMotion();
            turbineCocks = TurbineCylinderCocks.Remove(loco);
            ShapeTurbineCouplingRods();
            HangTurbineBrakeLinks();

            var drivers = new[] { driveAxle1, driveAxle2, driveAxle3, driveAxle4 };
            var wheels = new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel, fourthRightDriveWheel };
            for (int i = 0; i < drivers.Length; i++) AlignAdditionalAxle(drivers[i], ResolvePresentedWheel(wheels[i]));

            PlaceTurbineTrucks();
            LoadTurbineMeshes();
        }

        // The native lead driver is 0.146 m further from the main driver than the other gaps. Set it back so
        // all four are equal: its wheels (renderer siblings, as the pitched layouts do), brake gear, sparks and
        // physical axle move; the rods and native body islands are remeshed to match. Restored by
        // SuspendDriverLayout, which every conversion away from the Turbine already calls.
        // James, 9 Dec 2026: the lead driver is the FRONT axle. Native s282_wheels_driving_1 is at car z
        // 8.0019 (driving_2 6.3026, driving_3 4.7495, driving_4 3.1960; resources.assets), and the mod's
        // First/1 parts are that axle (spark1L is native spark7 at z 7.363; s282a_suspension_*_1 at z 8.005).
        // The 7 Dec version moved driving_4 and its "_4"/Fourth gear, the rear axle, while the rods and
        // body islands were fitted to the front, so both end eyes missed their pins by 0.146 m.
        private void ApplyTurbineLeadAxle()
        {
            if (driverLayoutPreparationError != null) throw new InvalidOperationException(driverLayoutPreparationError);
            if (pitchRestore.Count != 0 || activeDriverLayout != null)
                throw new InvalidOperationException("Restore the previous driver pitch before the Turbine lead axle.");
            var offset = transform.TransformVector(Vector3.back * TurbineBodyFit.LeadAxleBack);
            var replacements = new Dictionary<Renderer, Renderer[]>();
            var ownership = new Dictionary<Transform, (Renderer[] detail, Renderer[] coarse)>();
            curveGroups = null;
            try
            {
                foreach (var drive in new[] { driveL, driveR })
                {
                    var source = drive.Find("s282_wheels_driving_1");
                    if (source == null || !pitchWheels.TryGetValue(source, out var wheel) || !source.gameObject.activeInHierarchy)
                        throw new InvalidOperationException("The native Turbine lead driver is unavailable.");
                    PreparePitchedWheel(wheel, offset);
                    presentedPitchWheels.Add(source, wheel.Presentation);
                    replacements.Add(wheel.SourceDetail.GetComponent<MeshRenderer>(), new Renderer[] { wheel.DetailRenderer });
                    replacements.Add(wheel.SourceCoarse.GetComponent<MeshRenderer>(), new Renderer[] { wheel.CoarseRenderer });
                    ownership.Add(drive, (new Renderer[] { wheel.DetailRenderer }, new Renderer[] { wheel.CoarseRenderer }));
                }
                // Brake gear and anchors belonging to that axle only (the drive roots already took the setback).
                var parts = new List<Transform> { spark1L, spark1R, leftFirstBrakeShoe, rightFirstBrakeShoe,
                    leftFirstBrakeCaliper, rightFirstBrakeCaliper };
                parts.AddRange(prairieDriverFittings.Select(f => f.Transform).Where(t => t != null &&
                    (t.name.StartsWith("s282a_caliper_", StringComparison.Ordinal) ||
                     t.name.StartsWith("s282a_suspension_", StringComparison.Ordinal)) &&
                    t.name.EndsWith("_1", StringComparison.Ordinal)));
                foreach (var part in parts.Where(t => t != null).Distinct())
                {
                    RememberPitchTransform(part);
                    part.position += offset;
                }
                BindPitchedLods(replacements, ownership);
                Main.Logger.Log("Turbine lead driver set back " + TurbineBodyFit.LeadAxleBack.ToString("F3") +
                    " m so all four driver gaps are equal; James's game acceptance pending.");
            }
            catch { SuspendDriverLayout(); throw; }
        }

        private void ApplyTurbineMotion()
        {
            HideValveGear();
            HideReachRod();
            foreach (var t in new[] { leftMainRod, rightMainRod, leftCrosshead, rightCrosshead, lfCylinder, rfCylinder })
                t.gameObject.SetActive(false);
            foreach (var guide in NativeCrossheadGuides()) guide.gameObject.SetActive(false);
            // The native oil pump still reads the animated ratchet. Hide its former
            // linkage at the renderer so the driver and pump continue to run.
            var lubricator = driveR.Find("LubricatorParts");
            if (lubricator != null)
                foreach (var renderer in lubricator.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = false;
            foreach (var path in new[] { "CylCockSteam", "CylCockWaterDrip", "CylinderCrack" })
            {
                var holder = transform.Find("LocoS282A_Particles/" + path);
                if (holder != null)
                    foreach (var renderer in holder.GetComponentsInChildren<ParticleSystemRenderer>(true))
                        renderer.enabled = false;
            }
            var oldParts = new HashSet<string>(StringComparer.Ordinal) {
                "s282a_cylinder_l", "s282a_cylinder_r", "s282a_cylinder_cocks", "s282a_dry_pipe_l", "s282a_dry_pipe_r",
                "s282a_crosshead_guide_l", "s282a_crosshead_guide_r", "s282a_lifting_arm_support_l", "s282a_lifting_arm_support_r",
                "s282a_oil_lines_f", "s282a_oil_lines_r", "s282a_reach_rod_support",
                "s282a_frame_left", "s282a_frame_right", "s282a_subframe_left", "s282a_subframe_right",
                "s282a_trailing_suspension_l", "s282a_trailing_suspension_r",
                "s282a_pilot_tubes", "s282a_steps_l", "s282a_steps_r", "s282a_toolbox"
            };
            foreach (var renderer in transform.Find("LocoS282A_Body").GetComponentsInChildren<MeshRenderer>(true))
                if (oldParts.Contains(renderer.name)) renderer.enabled = false;
            turbineToolboxLids = new ThreeCylinderFrontSteps.Result();
            ThreeCylinderFrontSteps.HideToolboxLids(loco, turbineToolboxLids);

            // Keep the third driver's counterweight and the pin's seat. Only
            // shorten the part that projected through the former main rod.
            var shortPinWheel = blindDriverBigWeight.isReadable ? Instantiate(blindDriverBigWeight) :
                MeshFinder.Instance.ReadableRetargetMesh(blindDriverBigWeight);
            turbineObjects.Add(shortPinWheel);
            var vertices = shortPinWheel.vertices;
            float nativeEnd = vertices.Max(v => v.x);
            if (Mathf.Abs(nativeEnd - 1.1917f) > .002f || vertices.Min(v => v.x) < -.01f)
                throw new InvalidOperationException("The native turbine donor pin does not match the S282 third driver.");
            float scale = (TurbinePinEndX - TurbinePinShoulderX) / (nativeEnd - TurbinePinShoulderX);
            for (int i = 0; i < vertices.Length; i++)
                if (vertices[i].x > TurbinePinShoulderX)
                    vertices[i].x = TurbinePinShoulderX + (vertices[i].x - TurbinePinShoulderX) * scale;
            shortPinWheel.name = "S282 turbine short third-driver crankpin";
            shortPinWheel.vertices = vertices;
            shortPinWheel.RecalculateBounds();

            foreach (var wheel in new[] { thirdLeftDriveWheel, thirdRightDriveWheel })
            {
                // S282ModelTweaks can overlay its own long pin. The existing
                // geometry snapshot restores both renderers and meshes on exit.
                var overlay = wheel.Find(wheel.name + "(Clone)");
                if (overlay != null && overlay.gameObject.activeSelf &&
                    overlay.GetComponent<MeshFilter>()?.sharedMesh?.name == wheel.name + ".001")
                {
                    overlay.gameObject.SetActive(false);
                    wheel.GetComponent<MeshRenderer>().enabled = true;
                }
                wheel.GetComponent<MeshFilter>().sharedMesh = shortPinWheel;
            }
            // The native LOD1 wheel already omits the protruding main-rod pin.
        }

        private void ShapeTurbineCouplingRods()
        {
            var shaped = new Dictionary<Mesh, Mesh>();
            foreach (var rod in new[] { leftSideRod, rightSideRod })
                foreach (var part in new[] { rod, rod.Find("s282_mech_wheels_connect_LOD1") })
                {
                    var filter = part != null ? part.GetComponent<MeshFilter>() : null;
                    var original = filter != null ? filter.sharedMesh : null;
                    if (original == null) throw new InvalidOperationException("Native turbine coupling rod LOD is missing.");
                    if (!shaped.TryGetValue(original, out var copy))
                    {
                        copy = original.isReadable ? Instantiate(original) : MeshFinder.Instance.ReadableRetargetMesh(original);
                        turbineObjects.Add(copy);
                        var vertices = copy.vertices;
                        int narrowed = 0;
                        for (int i = 0; i < vertices.Length; i++)
                        {
                            float y = TurbineRodWebY(vertices[i].y, vertices[i].z);
                            if (y == vertices[i].y) continue;
                            vertices[i].y = y;
                            narrowed++;
                        }
                        if (narrowed == 0) throw new InvalidOperationException("No native turbine coupling rod web vertices matched.");
                        // Bring the lead boss in with its wheel. The bosses stay rigid; only the web is shortened.
                        bool coarse = part != rod;
                        float back = -part.InverseTransformVector(transform.TransformVector(Vector3.back * TurbineBodyFit.LeadAxleBack)).z;
                        var oldPins = coarse ? new[] { -3.1063f, -1.5528f, .0019f, 1.6991f } : new[] { -3.1056f, -1.5528f, 0f, 1.6983f };
                        var newPins = (float[])oldPins.Clone();
                        newPins[3] -= back;
                        vertices = RodRemesher.Remesh(vertices, oldPins, newPins);
                        copy.name = "S282 turbine waisted coupling rod " + original.name;
                        copy.vertices = vertices;
                        copy.RecalculateNormals();
                        if (copy.tangents.Length != 0) copy.RecalculateTangents();
                        copy.RecalculateBounds();
                        shaped.Add(original, copy);
                    }
                    turbineRods.Add((filter, original));
                    filter.sharedMesh = copy;
                }
        }

        // The native brake links end at their top pin (car y .55), where the stock boxed frame carried them.
        // The Turbine's open rails start at y 1.01, so continue each link's apex up to the rail: a tapered
        // plate at |x| .54..63 that laps the rail's side face (outer .55..59) and the inner link (.60..70).
        // Added to the brake mesh itself, so it follows that assembly's position, detail level and damage.
        private void HangTurbineBrakeLinks()
        {
            int hung = 0, found = 0;
            foreach (var part in prairieDriverFittings.Select(f => f.Transform))
            {
                if (part == null || !part.name.StartsWith("s282a_caliper_", StringComparison.Ordinal)) continue;
                found++;
                var filter = part.GetComponent<MeshFilter>();
                var original = filter != null ? filter.sharedMesh : null;
                if (original == null) continue;
                var copy = original.isReadable ? Instantiate(original) : MeshFinder.Instance.ReadableRetargetMesh(original);
                turbineObjects.Add(copy);
                if (!AddBrakeHanger(copy, transform.worldToLocalMatrix * part.localToWorldMatrix)) continue;
                copy.name = "S282 turbine hung brake link " + original.name;
                turbineRods.Add((filter, original));
                filter.sharedMesh = copy;
                hung++;
            }
            if (hung != found || hung == 0)
                Main.Logger.Warning("Turbine brake hangers fitted to " + hung + " of " + found + " brake assemblies.");
        }

        private static bool AddBrakeHanger(Mesh mesh, Matrix4x4 toCar)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.GetTriangles(0);
            float pinMin = float.MaxValue, pinMax = float.MinValue, linkTop = float.MinValue, side = 0f;
            int sample = -1;
            foreach (int i in mesh.triangles)
            {
                var p = toCar.MultiplyPoint3x4(vertices[i]);
                float x = Mathf.Abs(p.x);
                if (x > .74f && p.y > .50f && p.y < .62f)
                {
                    pinMin = Mathf.Min(pinMin, p.z);
                    pinMax = Mathf.Max(pinMax, p.z);
                    side = Mathf.Sign(p.x);
                }
                // Take the hanger's paint from the top of the link it continues.
                if (x > .59f && x < .71f && p.y > linkTop) { linkTop = p.y; sample = i; }
            }
            if (pinMax < pinMin || sample < 0) return false;

            float z = (pinMin + pinMax) * .5f;
            var fromCar = toCar.inverse;
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                bool top = (i & 2) != 0;
                corners[i] = fromCar.MultiplyPoint3x4(new Vector3(side * ((i & 1) != 0 ? .630f : .540f),
                    top ? 1.085f : .545f, z + ((i & 4) != 0 ? 1f : -1f) * (top ? .065f : .045f)));
            }
            var centre = corners.Aggregate(Vector3.zero, (sum, c) => sum + c) / 8f;
            int[][] faces = { new[] { 0, 1, 3, 2 }, new[] { 4, 6, 7, 5 }, new[] { 0, 2, 6, 4 },
                new[] { 1, 5, 7, 3 }, new[] { 0, 4, 5, 1 }, new[] { 2, 3, 7, 6 } };
            var added = new List<Vector3>();
            var normals = new List<Vector3>();
            var indices = new List<int>(triangles);
            foreach (var face in faces)
            {
                var q = face.Select(i => corners[i]).ToArray();
                var normal = Vector3.Cross(q[1] - q[0], q[2] - q[0]).normalized;
                if (Vector3.Dot(normal, (q[0] + q[2]) * .5f - centre) < 0f)
                {
                    Array.Reverse(q);
                    normal = -normal;
                }
                int start = vertices.Length + added.Count;
                added.AddRange(q);
                for (int i = 0; i < 4; i++) normals.Add(normal);
                indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            // Read every channel before the vertex count changes.
            var oldNormals = mesh.normals;
            var tangents = mesh.tangents;
            var uv = mesh.uv;
            var uv2 = mesh.uv2;
            var colours = mesh.colors32;
            int count = vertices.Length;
            T[] Extend<T>(T[] channel) => channel.Concat(Enumerable.Repeat(channel[sample], added.Count)).ToArray();
            mesh.vertices = vertices.Concat(added).ToArray();
            if (oldNormals.Length == count) mesh.normals = oldNormals.Concat(normals).ToArray();
            if (tangents.Length == count) mesh.tangents = Extend(tangents);
            if (uv.Length == count) mesh.uv = Extend(uv);
            if (uv2.Length == count) mesh.uv2 = Extend(uv2);
            if (colours.Length == count) mesh.colors32 = Extend(colours);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return true;
        }

        internal static float TurbineRodWebY(float y, float z)
        {
            // The native web ends at the shoulders of four cast bosses.
            // Keep the pin faces and lateral thickness. Narrow only the web.
            float height = Math.Abs(y);
            if (height < .040f || height > .065f || z < -3.10f || z > 1.70f ||
                Math.Abs(z + 3.10f) < .113f || Math.Abs(z + 1.55f) < .113f ||
                Math.Abs(z) < .113f || Math.Abs(z - 1.70f) < .113f)
                return y;
            // 7 Dec 2026 (James): thicker, to match the reference photo, where the web is about half the boss
            // height (native .5). Was .61, which read as spindly; .90 keeps a visible waist (.45).
            return y * .90f;
        }

        private void PlaceTurbineTrucks()
        {
            turbineFront = new[] { firstFrontAxle, secondFrontAxle, AddTurbineAxle(firstFrontAxle) };
            turbineRear = new[] { firstRearAxle, AddTurbineAxle(firstRearAxle), AddTurbineAxle(firstRearAxle) };
            PlaceTurbineWheels(turbineFront, .375f, .355f, 1.11f);
            PlaceTurbineWheels(turbineRear, .440f, .575f, 1.30f);
            foreach (var rotater in transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>())
                rotater.transformsToRotate = rotater.transformsToRotate.Except(turbineFront).Except(turbineRear).ToArray();

            var housing = BodyLengthLayout.Resolve(transform, "[colliders]/[bogies]");
            var capsules = housing != null ? housing.GetComponents<CapsuleCollider>()
                .OrderBy(c => transform.InverseTransformPoint(c.transform.TransformPoint(c.center)).z).ToArray() : Array.Empty<CapsuleCollider>();
            if (capsules.Length != 2) throw new InvalidOperationException("Native S2 Turbine bogie capsules are unavailable.");
            PlaceInspectionCapsule(capsules[0], -.68f, .44f);
            PlaceInspectionCapsule(capsules[1], 9.51f, .375f);
        }

        private Transform AddTurbineAxle(Transform source)
        {
            var clone = Instantiate(source, source.parent);
            clone.name = "[axle] turbine carrying wheelset";
            turbineRoots.Add(clone.gameObject);
            return clone;
        }

        private static void PlaceTurbineWheels(Transform[] axles, float radius, float donorRadius, float pitch)
        {
            for (int i = 0; i < axles.Length; i++)
            {
                var axle = axles[i];
                axle.localPosition = new Vector3(0, radius, (1-i)*pitch);
                axle.localScale = new Vector3(1, radius/donorRadius, radius/donorRadius);
                axle.gameObject.SetActive(true);
                var near = TurbineWheelRenderer(axle, false);
                if (near != null) near.gameObject.SetActive(true);
            }
        }

        private void SpinTurbineTrucks()
        {
            float speed = loco.GetForwardSpeed() * (1f - Mathf.Clamp01(loco.adhesionController?.wheelSlide ?? 0f));
            foreach (var axle in turbineFront) axle.localRotation *= Quaternion.AngleAxis(speed * Mathf.Rad2Deg * Time.deltaTime / .375f, Vector3.right);
            foreach (var axle in turbineRear) axle.localRotation *= Quaternion.AngleAxis(speed * Mathf.Rad2Deg * Time.deltaTime / .44f, Vector3.right);
            RefreshTurbinePaint();
        }

        private static MeshRenderer TurbineWheelRenderer(Transform axle, bool coarse) =>
            axle.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r =>
                r.name.EndsWith(coarse ? "_modelLOD1" : "_model", StringComparison.Ordinal));

        private void LoadTurbineMeshes()
        {
            string path = Path.Combine(Main.ModPath, "assets", "Turbine", "trial.mesh");
            var body = transform.Find("LocoS282A_Body");
            turbinePaintSource = body.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "s282a_dry_pipe_l");
            turbinePaintMaterial = turbinePaintSource?.sharedMaterial;
            if (turbinePaintMaterial == null) throw new InvalidOperationException("Native turbine paint source is unavailable.");
            turbineExplosion = loco.GetComponent<ExplosionModelHandler>();
            var detail = new List<Renderer>();
            var coarse = new List<Renderer>();
            var batches = new HashSet<(int Owner, int Level)>();
            using var reader = new BinaryReader(File.OpenRead(path));
            if (reader.ReadInt32() != 0x32543253) throw new InvalidDataException("Export the two-level turbine geometry for this build.");
            int count = reader.ReadInt32();
            if (count < 1 || count > 48) throw new InvalidDataException("Invalid turbine geometry part count.");
            for (int part = 0; part < count; part++)
            {
                int owner = reader.ReadInt32();
                int level = reader.ReadInt32(), paint = reader.ReadInt32();
                if (owner < 0 || owner > 2 || level < 0 || level > 1 || paint < 0 || paint > 1)
                    throw new InvalidDataException("Invalid turbine geometry owner, LOD or finish.");
                batches.Add((owner, level));
                // The exported finish colour is unused: every batch takes the native paint material and
                // finish UVs, so no part falls back to a default Unity material.
                reader.ReadSingle(); reader.ReadSingle(); reader.ReadSingle();
                int size = reader.ReadInt32(), indexCount = reader.ReadInt32();
                if (size < 3 || size > 500000 || indexCount < 3 || indexCount > 1500000 || indexCount % 3 != 0)
                    throw new InvalidDataException("Invalid turbine geometry dimensions.");
                var vertices = new Vector3[size];
                for (int i = 0; i < size; i++) vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                var indices = new int[indexCount];
                for (int i = 0; i < indexCount; i++)
                {
                    indices[i] = reader.ReadInt32();
                    if (indices[i] < 0 || indices[i] >= size) throw new InvalidDataException("Invalid turbine mesh index.");
                }
                var geometry = new Mesh { name = "S282 S2 Turbine geometry", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                turbineObjects.Add(geometry);
                geometry.vertices = vertices;
                geometry.triangles = indices;
                geometry.RecalculateNormals();
                geometry.RecalculateBounds();
                {
                    var uv = vertices.Select(v => new Vector2(v.z + v.x * .33f, v.y + v.x * .37f)).ToArray();
                    SteamPipePresentation.MapFinishUV(uv);
                    geometry.uv = uv;
                    geometry.RecalculateTangents();
                }
                var root = new GameObject("[S282 S2 Turbine] " + part);
                root.layer = turbinePaintSource.gameObject.layer;
                turbineRoots.Add(root);
                root.transform.SetParent(owner == 1 ? frontBogie : owner == 2 ? rearBogie : transform, false);
                root.AddComponent<MeshFilter>().sharedMesh = geometry;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = turbinePaintSource.shadowCastingMode;
                renderer.receiveShadows = turbinePaintSource.receiveShadows;
                renderer.lightProbeUsage = turbinePaintSource.lightProbeUsage;
                renderer.reflectionProbeUsage = turbinePaintSource.reflectionProbeUsage;
                renderer.probeAnchor = turbinePaintSource.probeAnchor;
                renderer.sharedMaterial = turbinePaintMaterial;
                turbinePaint.Add(renderer);
                (level == 0 ? detail : coarse).Add(renderer);
            }
            if (batches.Count != 6 || reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException("Incomplete turbine LODs or trailing mesh data.");
            BindTurbineLods(body, detail, coarse);
        }

        private void BindTurbineLods(Transform body, List<Renderer> detail, List<Renderer> coarse)
        {
            var farShell = body.Find("Static_LOD3/s282_locomotive_body_LOD3")?.GetComponent<MeshRenderer>();
            var coarseShell = body.Find("Static_LOD2/s282_locomotive_body_LOD2")?.GetComponent<MeshRenderer>();
            var groups = GetComponentsInChildren<LODGroup>(true);
            var owner = groups.FirstOrDefault(group => group.GetLODs().Any(level => level.renderers.Contains(farShell)) &&
                group.GetLODs().Any(level => level.renderers.Contains(coarseShell)));
            if (farShell == null || coarseShell == null || owner == null)
                throw new InvalidOperationException("Native turbine body LOD owner is unavailable.");

            var wheels = new HashSet<Renderer>();
            foreach (var axle in turbineFront.Concat(turbineRear))
            {
                var nearWheel = TurbineWheelRenderer(axle, false);
                if (nearWheel == null) throw new InvalidOperationException("Native turbine carrying wheel renderer is missing.");
                var farWheel = TurbineWheelRenderer(axle, true) ?? nearWheel;
                farWheel.gameObject.SetActive(true);
                wheels.Add(nearWheel); wheels.Add(farWheel);
                detail.Add(nearWheel); coarse.Add(farWheel);
            }
            // Wheel renderers can be registered by a native bogie LOD. Move
            // their memberships before binding to the body so each has one owner.
            foreach (var group in groups.Where(group => group != owner).Append(owner))
            {
                var levels = group.GetLODs();
                if (group != owner && !levels.Any(level => level.renderers.Any(wheels.Contains))) continue;
                turbineLods.Add((group, levels, group.localReferencePoint, group.size));
                group.SetLODs(levels.Select((level, index) =>
                {
                    var kept = level.renderers.Where(renderer => !wheels.Contains(renderer))
                        .Select(renderer => renderer == farShell ? coarseShell : renderer);
                    if (group == owner && level.renderers.Length != 0)
                        kept = kept.Concat(index == 0 ? detail : coarse);
                    return new LOD(level.screenRelativeTransitionHeight, kept.Distinct().ToArray())
                        { fadeTransitionWidth = level.fadeTransitionWidth };
                }).ToArray());
            }
            farShell.enabled = false;
        }

        private void RefreshTurbinePaint()
        {
            var paint = turbinePaintSource?.sharedMaterial;
            if (paint == null || paint == turbinePaintMaterial || loco.isExploded || turbineExplosion?.usingExplodedModel == true) return;
            foreach (var renderer in turbinePaint) renderer.sharedMaterial = paint;
            turbinePaintMaterial = paint;
            explosionMaterials?.UpdateRecoveryMaterials(turbinePaint);
        }

        private void SuspendTurbine()
        {
            if (turbineCocks != null) turbineCocks.Release();
            turbineCocks = null;
            turbineToolboxLids?.Restore();
            turbineToolboxLids = null;
            turbineDrive?.Release();
            turbineDrive = null;
            turbineFront = turbineRear = null;
            // The body is bound last and must release the wheel renderers first.
            for (int i = turbineLods.Count - 1; i >= 0; i--)
            {
                var (group, levels, centre, size) = turbineLods[i];
                if (group == null) continue;
                group.SetLODs(levels);
                group.localReferencePoint = centre;
                group.size = size;
            }
            turbineLods.Clear();
            turbinePaint.Clear();
            turbinePaintSource = null;
            turbinePaintMaterial = null;
            turbineExplosion = null;
            foreach (var (filter, original) in turbineRods)
                if (filter != null) filter.sharedMesh = original;
            turbineRods.Clear();
            foreach (var root in turbineRoots)
            {
                if (root == null) continue;
                explosionMaterials?.Forget(root.GetComponentsInChildren<MeshRenderer>(true));
                root.SetActive(false);
                Destroy(root);
            }
            turbineRoots.Clear();
            foreach (var obj in turbineObjects) Destroy(obj);
            turbineObjects.Clear();
        }
    }

}
#endif
