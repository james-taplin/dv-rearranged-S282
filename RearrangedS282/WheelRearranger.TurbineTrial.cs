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

        private void ApplyTurbineTrial()
        {
            var move = transform.TransformVector(Vector3.back);
            foreach (var drive in new[] { driveL, driveR }) drive.position += move;
            foreach (var fitting in prairieDriverFittings) fitting.Transform.position += move;
            foreach (var spark in new[] { spark1L, spark1R, spark2L, spark2R, spark3L, spark3R, spark4L, spark4R })
                spark.position += move;
            ApplyTurbineMotion();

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
                "s282a_oil_lines_f", "s282a_oil_lines_r", "s282a_front_boiler_support", "s282a_reach_rod_support"
            };
            foreach (var renderer in transform.Find("LocoS282A_Body").GetComponentsInChildren<MeshRenderer>(true))
                if (oldParts.Contains(renderer.name)) renderer.enabled = false;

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
                var near = axle.GetComponentsInChildren<MeshRenderer>(true)
                    .FirstOrDefault(r => r.name.EndsWith("_model", StringComparison.Ordinal));
                if (near != null) near.gameObject.SetActive(true);
            }
        }

        private void SpinTurbineTrucks()
        {
            float speed = loco.GetForwardSpeed() * (1f - Mathf.Clamp01(loco.adhesionController?.wheelSlide ?? 0f));
            foreach (var axle in turbineFront) axle.localRotation *= Quaternion.AngleAxis(speed * Mathf.Rad2Deg * Time.deltaTime / .375f, Vector3.right);
            foreach (var axle in turbineRear) axle.localRotation *= Quaternion.AngleAxis(speed * Mathf.Rad2Deg * Time.deltaTime / .44f, Vector3.right);
        }

        private void LoadTurbineMeshes()
        {
            string path = Path.Combine(Main.ModPath, "assets", "Turbine", "trial.mesh");
            var shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("The turbine trial's Standard material is unavailable.");
            using var reader = new BinaryReader(File.OpenRead(path));
            if (reader.ReadInt32() != 0x31543253) throw new InvalidDataException("Invalid turbine geometry header.");
            int count = reader.ReadInt32();
            if (count < 1 || count > 32) throw new InvalidDataException("Invalid turbine geometry part count.");
            for (int part = 0; part < count; part++)
            {
                int owner = reader.ReadInt32();
                if (owner < 0 || owner > 2) throw new InvalidDataException("Invalid turbine geometry owner.");
                var material = new Material(shader) { color = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()) };
                turbineObjects.Add(material);
                material.SetFloat("_Metallic", .45f);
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
                var root = new GameObject("[S282 turbine trial] " + part);
                turbineRoots.Add(root);
                root.transform.SetParent(owner == 1 ? frontBogie : owner == 2 ? rearBogie : transform, false);
                root.AddComponent<MeshFilter>().sharedMesh = geometry;
                root.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException("Trailing turbine mesh data.");
        }

        private void SuspendTurbineTrial()
        {
            if (turbineForce != null) turbineForce.Car = null;
            turbineFront = turbineRear = null;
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
            return trial?.Car == null ? force : Limit(force, trial.Car.GetForwardSpeed());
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
