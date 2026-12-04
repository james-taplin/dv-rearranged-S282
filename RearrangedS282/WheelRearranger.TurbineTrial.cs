#if B99_TURBINE_TRIAL
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DV.Simulation.Cars;
using DV.Wheels;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private const float TurbinePinShoulderX = .921f;
        private const float TurbinePinEndX = 1.01269f;
        private Transform[] turbineFront, turbineRear;
        private TurbineTrialForce turbineForce;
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

        private void ApplyTurbineTrial()
        {
            var move = transform.TransformVector(Vector3.back * TurbineBodyFit.DriverSetback);
            foreach (var drive in new[] { driveL, driveR }) drive.position += move;
            foreach (var fitting in prairieDriverFittings) fitting.Transform.position += move;
            foreach (var spark in new[] { spark1L, spark1R, spark2L, spark2R, spark3L, spark3R, spark4L, spark4R })
                spark.position += move;
            ApplyTurbineMotion();
            ShapeTurbineCouplingRods();

            var drivers = new[] { driveAxle1, driveAxle2, driveAxle3, driveAxle4 };
            var wheels = new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel, fourthRightDriveWheel };
            for (int i = 0; i < drivers.Length; i++) AlignAdditionalAxle(drivers[i], wheels[i]);

            PlaceTurbineTrucks();
            LoadTurbineMeshes();
            turbineForce = loco.SimController.drivingForce.gameObject.GetComponent<TurbineTrialForce>() ??
                loco.SimController.drivingForce.gameObject.AddComponent<TurbineTrialForce>();
            turbineForce.Car = loco;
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

        internal static float TurbineRodWebY(float y, float z)
        {
            // The native web ends at the shoulders of four cast bosses.
            // Keep the pin faces and lateral thickness. Narrow only the web.
            float height = Math.Abs(y);
            if (height < .040f || height > .065f || z < -3.10f || z > 1.70f ||
                Math.Abs(z + 3.10f) < .113f || Math.Abs(z + 1.55f) < .113f ||
                Math.Abs(z) < .113f || Math.Abs(z - 1.70f) < .113f)
                return y;
            return y * .61f;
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
            if (capsules.Length != 2) throw new InvalidOperationException("Native turbine-trial bogie capsules are unavailable.");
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
            var shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("The turbine trial's Standard material is unavailable.");
            var body = transform.Find("LocoS282A_Body");
            turbinePaintSource = body.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "s282a_dry_pipe_l");
            turbinePaintMaterial = turbinePaintSource?.sharedMaterial;
            if (turbinePaintMaterial == null) throw new InvalidOperationException("Native turbine paint source is unavailable.");
            turbineExplosion = loco.GetComponent<ExplosionModelHandler>();
            var detail = new List<Renderer>();
            var coarse = new List<Renderer>();
            var batches = new HashSet<(int Owner, int Level)>();
            var bareMetal = new Dictionary<Color, Material>();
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
                var color = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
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
                var geometry = new Mesh { name = "S282 turbine trial geometry", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                turbineObjects.Add(geometry);
                geometry.vertices = vertices;
                geometry.triangles = indices;
                geometry.RecalculateNormals();
                geometry.RecalculateBounds();
                if (paint == 1)
                {
                    var uv = vertices.Select(v => new Vector2(v.z + v.x * .33f, v.y + v.x * .37f)).ToArray();
                    SteamPipePresentation.MapFinishUV(uv);
                    geometry.uv = uv;
                    geometry.RecalculateTangents();
                }
                var root = new GameObject("[S282 turbine trial] " + part);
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
                if (paint == 1)
                {
                    renderer.sharedMaterial = turbinePaintMaterial;
                    turbinePaint.Add(renderer);
                }
                else
                {
                    if (!bareMetal.TryGetValue(color, out var material))
                    {
                        material = new Material(shader) { color = color };
                        material.SetFloat("_Metallic", .45f);
                        turbineObjects.Add(material);
                        bareMetal.Add(color, material);
                    }
                    renderer.sharedMaterial = material;
                }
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

        private void SuspendTurbineTrial()
        {
            turbineToolboxLids?.Restore();
            turbineToolboxLids = null;
            if (turbineForce != null) turbineForce.Unbind();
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
                explosionMaterials?.Forget(root.GetComponentsInChildren<MeshRenderer>(true));
                root.SetActive(false);
                Destroy(root);
            }
            turbineRoots.Clear();
            foreach (var obj in turbineObjects) Destroy(obj);
            turbineObjects.Clear();
        }
    }

    // Retain native steam demand and brakes. Apply the trial force envelope
    // before the game's own slip, slide and adhesion limits and bogie forces.
    internal sealed class TurbineTrialForce : MonoBehaviour
    {
        internal TrainCar Car;
        private TurbineDrive drive;
        internal TurbineAudio ActiveAudio => drive?.CanDrive == true ? drive.Audio : null;

        internal void BindDrive(LocoSim.Implementations.ReciprocatingSteamEngine engine)
        {
            drive?.Release();
            drive = null;
            if (!Main.settings.turbineDriveAndSound || MultiplayerSync.InSession) return;
            if (!(engine is CompoundMainEngine main))
            {
                Main.Logger.Warning("Arrangement 56 turbine engine is unavailable. Using the original force trial.");
                return;
            }
            try
            {
                drive = new TurbineDrive(Car, GetComponent<DrivingForce>(), main);
                drive.Audio = TurbineAudio.Create(Car, drive, main.chuffEventReadOut.id);
                main.Turbine = drive;
                ArticulatedEffects.StopTurbineChuffs(Car, drive.Audio);
            }
            catch (Exception ex)
            {
                drive?.Release();
                drive = null;
                Main.Logger.LogException("Turbine sound setup failed. Using the original arrangement 56 trial", ex);
            }
        }

        internal void Unbind()
        {
            OnDisable();
            Car = null;
        }

        private void OnDisable()
        {
            drive?.Release();
            drive = null;
        }

        internal static float Limit(float native, float speed)
        {
            float velocity = Math.Abs(speed);
            float limit = native < 0 ? Math.Min(125000f, 650000f / Math.Max(velocity, 1f)) :
                Math.Min(180000f, 2400000f / Math.Max(velocity, 1f));
            if (native < 0 && speed < 0f) limit *= Math.Max(0f, Math.Min(1f, (12f - velocity) / 2f));
            return native < 0 ? -Math.Min(-native, limit) : Math.Min(native, limit);
        }

        private static float LimitSelected(float force, DrivingForce component)
        {
            var trial = component.GetComponent<TurbineTrialForce>();
            return trial?.Car == null || trial.drive?.OwnsTorque == true ? force :
                Limit(force, trial.Car.GetForwardSpeed());
        }

        internal static void Register(Harmony harmony) => harmony.CreateClassProcessor(typeof(ForcePatch)).Patch();

        [HarmonyPatch(typeof(DrivingForce), "FixedUpdate")]
        private static class ForcePatch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var field = AccessTools.Field(typeof(DrivingForce), nameof(DrivingForce.generatedForce));
                int index = code.FindIndex(i => i.StoresField(field));
                if (index < 0 || code.Skip(index + 1).Any(i => i.StoresField(field)))
                    throw new InvalidOperationException("Unexpected native DrivingForce force assignment.");
                code.Insert(index, new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_0));
                code.Insert(index + 1, CodeInstruction.Call(typeof(TurbineTrialForce), nameof(LimitSelected)));
                return code;
            }
        }
    }
}
#endif
