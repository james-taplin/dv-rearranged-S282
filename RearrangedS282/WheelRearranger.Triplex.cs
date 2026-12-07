#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Wheels;
using UnityEngine;
using UnityEngine.Animations;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // 2-2-2-2-2 triplex: three single-driver engines. Each is a uniformly scaled
    // copy of the 2-4-4-2's engine (Franklin poppet gear, its cylinder carried by
    // the drivetrain, and the duplex short main rod driving the second-driver
    // position) showing only that driver, which keeps the engines short. The
    // front engine swings on the existing pin/aim constraints, its hinge carried
    // by the middle engine; the middle engine pivots ahead of the rear cylinders
    // and turns a fraction of the front bogie's angle (visual only); the rear
    // engine is boiler-fixed. One-axle trailing truck at the 12-coupled position.
    internal partial class WheelRearranger
    {
        // Front cylinders may sit over the leading truck, as on the stock S282.
        private const float TriplexEngineGap = .08f, TriplexMiddleSwing = .4f;
        // Bigger drivers: each engine's cylinder side (Franklin block, crosshead,
        // guide) is drawn this much closer to its driver (native metres; limited by
        // the crosshead clearing the crank boss at back dead centre), with the main
        // rod and middle shaft shortened (DriveRetarget). The front cylinders reach
        // further over the leading truck.
        private const float TriplexShortenNative = .45f, TriplexFrontExtra = .25f;
        // 0-2-2-2-0: the same three Franklin engines without carrying trucks. The
        // front cylinders sit further forward, the engines further apart, and the
        // last driver's rear edge ends where the 2-2-2-2-2's trailing wheel does.
        private const float TrucklessFrontExtra = .6f, TrucklessEngineGap = .25f;
        // James, 22 Nov 2026: at least 5 cm between the front cylinders and the front steps on every 0-x-x.
        // The 0-2-2-2-0's front cylinder block is drawn this much (body metres) closer to its driver on a
        // shorter main rod; drivers, engines and body stay. evidence/step-clearance-tests measures the gap.
        internal const float TrucklessFrontCylinderSetbackM = .16f;
        // James, 3 Dec 2026 (3.1.2): then the front cylinders go TrucklessCylinderForwardM forward and all three engines
        // TrucklessDriverForwardM forward at the same scale; the cab follows (BodyPhysicsProfile.Delta).
        private const float TrucklessCylinderForwardM = BodyPhysicsProfile.ArticulatedZeroCylinderForwardM,
            TrucklessDriverForwardM = BodyPhysicsProfile.ArticulatedZeroDriverForwardM;
        // James, 22 Nov 2026 (2-4-4-4-0): the pony wheel clipped the front Franklin cylinder. Measured
        // window for a .40 m flange radius: axle z10.564 (cylinder) .. z10.788 (cowcatcher); centred
        // at z10.675, 12.5 cm ahead of ShowTwoLeadingWheels' z10.55.
        internal const float CompactTriplexLeadForwardM = .125f;
        // 2-2-2-2-2: at axle height, the Franklin case ends at z10.262 and the
        // cowcatcher starts at z11.194–11.199 across the two detailed LODs.
        internal const float TriplexLeadForwardM = .179f;
        private const string FranklinDriveState = "LocoS282A_AnimationDriveGear";
        // ShowTwoTrailingWheelsFor12Coupled's trailing axle: the rearmost proven
        // position. The triplex's trailing axle sits there, behind its last driver.
        private static readonly Vector3 TriplexTrailingLimit = new Vector3(0f, .36f, -3.1f);
        // The triplex's own trailing axle: the 2-10-4/4-10-4 rear-axle position.
        private static readonly Vector3 TriplexOwnTrailingLimit = new Vector3(0f, .36f, -3.7f);

        private Transform articulatedMiddleFrame, articulatedMiddleRoot, triplexMiddlePin, triplexAimRest;
        private PositionConstraint triplexMiddlePosition;
        private AimConstraint triplexMiddleAim;
        private Transform triplexMiddleL, triplexMiddleR, triplexRearL, triplexRearR;
        private readonly List<Transform> triplexAssets = new List<Transform>();
        private TriplexLayout triplex;
        private float triplexAssetsScale = float.NaN;
        private bool triplexAssetsTwoCoupled;
        private Vector3[] triplexCoupledDriverPositions;

        private sealed class TriplexLayout
        {
            internal bool Trucks, TwoCoupled;
            internal float Scale, Radius, FrontPinZ, MiddlePinZ, TrailingZ;
            internal float Shorten => TwoCoupled ? .10f : TriplexShortenNative;
            // Native metres the cylinder side of one engine is drawn toward its driver.
            internal float ShortenFor(int engine) => Shorten + (engine == 0 && !Trucks && !TwoCoupled ? (TrucklessFrontCylinderSetbackM - TrucklessCylinderForwardM + TrucklessDriverForwardM) / Scale : 0f);
            // James, 7 Dec 2026 (2-2-2-2-2, 0-2-2-2-0): the guides' rear plates cut into the drivers. On the single-driver
            // engines the crosshead (on a longer main rod) and the guide's rear end are drawn only this far toward the
            // driver; the cylinder keeps ShortenFor. Plate rear then stands 6 cm (native) ahead of the tyre and clear of
            // the brake link, and the crosshead still stops 4 cm short of the cylinder.
            internal const float SingleDriverCrossheadShorten = .065f;
            internal float CrossheadShortenFor(int engine) => TwoCoupled ? ShortenFor(engine) : SingleDriverCrossheadShorten;
            // Guide mesh metres its rear end moves forward from the cylinder mapping.
            internal float GuideForwardFor(int engine) => ShortenFor(engine) - CrossheadShortenFor(engine);
            internal readonly float[] Offsets = new float[3], CylinderFronts = new float[3], Drivers = new float[3];
            // Driver side (drives, brakes, springs).
            internal Matrix4x4 Front => EngineMap(Offsets[0], Scale);
            internal Matrix4x4 Middle => EngineMap(Offsets[1], Scale);
            internal Matrix4x4 Rear => EngineMap(Offsets[2], Scale);
            // Cylinder side (guides, cylinder colliders, cylinder outlets).
            internal Matrix4x4 Cylinders(int engine) => EngineMap(Offsets[engine] - Scale * ShortenFor(engine), Scale);
        }

        // Largest uniform scale at which three engines, the gaps between them and
        // the trailing wheel fit between the native Franklin cylinder front and the
        // 12-coupled trailing-axle position. Everything in the body frame.
        // Without trucks (0-2-2-2-0) the span ends at the trailing wheel's rear edge
        // instead of leaving room for that wheel.
        private TriplexLayout MeasureTriplex(bool trucks, bool twoCoupled = false)
        {
            var body = MalletBody;
            float cylinderFront = FranklinCylinderFront();
            float driver = secondLeftDriveWheel.localPosition.z, radius = secondLeftDriveWheel.localPosition.y;
            float engineLength = cylinderFront - driver - (twoCoupled ? .10f : TriplexShortenNative);
            float trailingLimit = body.InverseTransformPoint(rearBogie.TransformPoint(TriplexOwnTrailingLimit)).z;
            float front = cylinderFront + (trucks ? TriplexFrontExtra : TrucklessFrontExtra);
            float gap = trucks ? TriplexEngineGap : TrucklessEngineGap;
            // Body z where the last driver's rear edge (no trucks) or its trailing
            // wheel's front clearance (trucks) may reach.
            float rearLimit = trucks && !twoCoupled ? trailingLimit + MalletTrailingRadius + MalletEngineGap : trailingLimit - MalletTrailingRadius;
            float s = (front - rearLimit - 2f * gap) / (3f * engineLength + 3f * radius);
            if (!(s > .3f && s < 1f)) throw new InvalidOperationException("Triplex S282 engines do not fit the frame (scale " + s + ").");
            var layout = new TriplexLayout { Trucks = trucks, TwoCoupled = twoCoupled, Scale = s, Radius = s * radius };
            float cylinder = front + (!trucks && !twoCoupled ? TrucklessDriverForwardM : 0f);
            for (int e = 0; e < 3; e++)
            {
                layout.CylinderFronts[e] = cylinder;
                layout.Drivers[e] = cylinder - s * engineLength;
                layout.Offsets[e] = layout.Drivers[e] - s * driver;
                cylinder = layout.Drivers[e] - layout.Radius - gap;
            }
            layout.FrontPinZ = (layout.Drivers[0] + layout.CylinderFronts[1]) * .5f;
            layout.MiddlePinZ = (layout.Drivers[1] + layout.CylinderFronts[2]) * .5f;
            layout.TrailingZ = layout.Drivers[2] - layout.Radius - MalletTrailingRadius - MalletTrailingGap;
            return layout;
        }

        // Front face of the duplex Franklin cylinder in the native drive frame.
        private float FranklinCylinderFront()
        {
            var cylinder = frontFranklin[0].Find("cylinder");
            if (cylinder == null) throw new InvalidOperationException("Franklin cylinder asset is missing.");
            float front = float.NegativeInfinity;
            foreach (var filter in cylinder.GetComponentsInChildren<MeshFilter>(true))
            {
                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    front = Mathf.Max(front, driveL.InverseTransformPoint(filter.transform.TransformPoint(corner)).z);
                }
            }
            if (float.IsInfinity(front)) throw new InvalidOperationException("Franklin cylinder has no mesh.");
            return front;
        }

        private void ApplyTriplexGeometry(bool trucks, bool twoCoupled = false)
        {
            // The Franklin engine assets, duplex guide meshes and short main rod
            // are the 2-4-4-2's; the drives are cloned after they exist.
            EnsureArticulatedAssets();
            triplex = MeasureTriplex(trucks, twoCoupled);
            if (twoCoupled) triplexCoupledDriverPositions = new[] { firstLeftDriveWheel.localPosition, secondLeftDriveWheel.localPosition };
            EnsureTriplexAssets();
            float s = triplex.Scale;
            ResetBody(); ResetToFourCoupled(); HideLeadingWheels(); HideTrailingWheels();
            if (trucks)
            {
                ShowTwoLeadingWheels();
                float leadForward = twoCoupled ? CompactTriplexLeadForwardM : TriplexLeadForwardM;
                foreach (var part in new[] { firstFrontAxle, firstFrontAxleSupport, firstFrontAxleSupportLOD })
                    part.localPosition += Vector3.forward * leadForward;
                if (!twoCoupled) {
                ShowTwoTrailingWheelsFor12Coupled();
                float trailingLocal = rearBogie.InverseTransformPoint(MalletBody.TransformPoint(new Vector3(0f, 0f, triplex.TrailingZ))).z;
                float trailingShift = trailingLocal - secondRearAxle.localPosition.z;
                secondRearAxle.localPosition += Vector3.forward * trailingShift;
                secondRearAxleSupport.localPosition += Vector3.forward * trailingShift;
                }
            }
            setWheelRadius(.712f * s);

            driveL.localPosition = driveR.localPosition = new Vector3(0f, 0f, triplex.Offsets[0]);
            driveL.localScale = new Vector3(-1f, s, s); driveR.localScale = new Vector3(1f, s, s);
            SetPairActive(frontFranklin, true); SetPairActive(frontFranklin4444, false);
            foreach (var part in frontFranklin) EnableGeneratedRenderers(part);
            ConfigureTriplexDrive(driveL, false); ConfigureTriplexDrive(driveR, false);
            lfAnimator.runtimeAnimatorController = rfAnimator.runtimeAnimatorController = AssetBundleLoader.FranklinBAnimCtrl;
            leftReachRod.gameObject.SetActive(false); rightReachRod.gameObject.SetActive(false);
            // The Franklin cylinders replace the native ones and Walschaerts supports.
            foreach (var part in new[] { lfCylinder, rfCylinder, cylinderCocks, lDryPipe, rDryPipe, reachRodSupport,
                lubricatorSupport, fOilLines, lLiftingArmSupport, rLiftingArmSupport,
                leftFirstBrakeCaliper, rightFirstBrakeCaliper, leftThirdBrakeCaliper, rightThirdBrakeCaliper,
                leftFourthBrakeCaliper, rightFourthBrakeCaliper, leftFifthBrakeCaliper, rightFifthBrakeCaliper,
                leftSixthBrakeCaliper, rightSixthBrakeCaliper })
                part.gameObject.SetActive(false);
            foreach (string side in new[] { "l", "r" })
                foreach (int i in new[] { 1, 3, 4 })
                    RequireArticulatedPart(splitLoco, "s282a_suspension_" + side + "_" + i).gameObject.SetActive(false);
            PrepareTriplexGuide(lfCrossheadBracket, TriplexGuideMesh(articulatedGuideL, triplex.GuideForwardFor(0)));
            PrepareTriplexGuide(rfCrossheadBracket, TriplexGuideMesh(articulatedGuideR, triplex.GuideForwardFor(0)));

            var frontStatic = TriplexStaticParts();
            foreach (var part in frontStatic) part.gameObject.SetActive(true);
            foreach (var part in frontStatic) MapMalletPart(part, IsTriplexGuide(part) ? triplex.Cylinders(0) : triplex.Front);
            var colliders = MalletColliders.Select(path => transform.Find(path)).Where(t => t != null).ToArray();
            foreach (var collider in colliders) MapMalletPart(collider, triplex.Cylinders(0));

            foreach (var asset in triplexAssets) if (asset != null) asset.gameObject.SetActive(true);
            foreach (var (drive, offset, mirrored) in new[] { (triplexMiddleL, 1, true), (triplexMiddleR, 1, false),
                (triplexRearL, 2, true), (triplexRearR, 2, false) })
            {
                drive.localPosition = new Vector3(0f, 0f, triplex.Offsets[offset]);
                drive.localScale = new Vector3(mirrored ? -1f : 1f, s, s);
                drive.gameObject.SetActive(true);
                ConfigureTriplexDrive(drive, true);
            }
            // Cylinder outlets (cocks, drips) follow the cylinders.
            scaledEngineMaps = new[] { triplex.Cylinders(0), triplex.Cylinders(2), triplex.Cylinders(1) };
            BindFranklinTriplexAnimation();
            BindEngineBrakeHeat(new[] { triplexMiddleL, triplexMiddleR, triplexRearL, triplexRearR }, twoCoupled ? new[] { 1, 2 } : new[] { 2 });

            // One powered axle per engine: front and middle in the native front
            // bogie, rear in the native rear bogie.
            // Native parents remain unchanged:1/2/6 belong to the front
            // bogie,3/4/5 to the rear. Split the middle pair across them.
            var axles = twoCoupled ? new[] { driveAxle1, driveAxle2, driveAxle6, driveAxle3, driveAxle4, driveAxle5 }
                : new[] { driveAxle1, driveAxle2, driveAxle3, driveAxle4, driveAxle5, driveAxle6 };
            var drives = new[] { driveL, triplexMiddleL, triplexRearL };
            var roots = new[] { articulatedFrontRoot, articulatedMiddleRoot, articulatedRearRoot };
            int used = 0;
            for (int e = 0; e < 3; e++)
                foreach (int wheel in twoCoupled ? new[] { 1, 2 } : new[] { 2 })
                {
                    axles[used].gameObject.SetActive(true);
                    AlignNativeAxle(axles[used++], RequireArticulatedPart(drives[e], "s282_wheels_driving_" + wheel), roots[e]);
                }
            for (; used < axles.Length; used++) axles[used].gameObject.SetActive(false);

            foreach (var part in new[] { driveL, driveR }.Concat(frontStatic).Concat(colliders))
                MoveArticulatedPart(part, articulatedFrontRoot);
            UpdateTriplexSparks();
            ConfigureTriplexMiddleArticulation();
            ConfigureNativeArticulation(twoCoupled ? ArticulatedSimulation.SixAxleTriplexId : trucks ? ArticulatedSimulation.TriplexId : ArticulatedSimulation.TrucklessTriplexId, triplex.FrontPinZ);
            // The front engine's hinge rides on the middle engine.
            MoveArticulatedPart(articulatedPin, articulatedMiddleRoot);
            BindArticulatedLods();
            // Cylinder side drawn closer to each driver; main rod and middle shaft shortened.
            var triplexDrives = TriplexDrives();
            for (int i = 0; i < triplexDrives.Length; i++)
                DriveRetarget.Bind(triplexDrives[i], -triplex.ShortenFor(i / 2), DriveRetarget.FranklinRole, transform,
                    crossheadShift: -triplex.CrossheadShortenFor(i / 2));
            Main.Logger.Log($"Articulated S282 {(twoCoupled ? "2-4-4-4-0" : trucks ? "2-2-2-2-2" : "0-2-2-2-0")}: scale {s:0.000}, {2f * triplex.Radius:0.00} m drivers at " +
                $"{triplex.Drivers[0]:0.00}/{triplex.Drivers[1]:0.00}/{triplex.Drivers[2]:0.00}, cylinders {triplex.CylinderFronts[0] - s * (triplex.ShortenFor(0) - triplex.Shorten):0.00}, " +
                $"pins {triplex.FrontPinZ:0.00}/{triplex.MiddlePinZ:0.00}" + (trucks ? $", trailing axle {triplex.TrailingZ:0.00}" : ", no trucks") + " (body z).");
        }

        // LMS static pieces belonging to one single-driver engine: the duplex
        // crosshead guides and the second driver's brake and spring.
        private Transform[] TriplexDrives() => new[] { driveL, driveR, triplexMiddleL, triplexMiddleR, triplexRearL, triplexRearR };

        private bool IsTriplexGuide(Transform part) => part == lfCrossheadBracket || part == rfCrossheadBracket;

        private Transform[] TriplexStaticParts() => new[] { lfCrossheadBracket, rfCrossheadBracket,
            leftSecondBrakeCaliper, rightSecondBrakeCaliper,
            RequireArticulatedPart(splitLoco, "s282a_suspension_l_2"), RequireArticulatedPart(splitLoco, "s282a_suspension_r_2") }.Concat(triplex.TwoCoupled ? new[] { leftFirstBrakeCaliper, rightFirstBrakeCaliper,
            RequireArticulatedPart(splitLoco, "s282a_suspension_l_1"), RequireArticulatedPart(splitLoco, "s282a_suspension_r_1") } : Array.Empty<Transform>()).ToArray();

        private readonly Dictionary<(Mesh, float), Mesh> triplexGuideMeshes = new Dictionary<(Mesh, float), Mesh>();

        // The guide with its rear plate and bar ends (the rearmost .30 m) drawn forward, shortening
        // the slide bars; the cylinder end and the plate's own shape are unchanged.
        private Mesh TriplexGuideMesh(Mesh source, float forward)
        {
            if (forward < 1e-4f) return source;
            if (triplexGuideMeshes.TryGetValue((source, forward), out var mesh) && mesh != null) return mesh;
            if (!DrawnMesh.TryZRange(source, out float rear, out _))
                throw new InvalidOperationException("Triplex crosshead guide has no drawn extent.");
            mesh = Object.Instantiate(source);
            mesh.name = source.name + " (rear end forward)";
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++)
                if (vertices[i].z < rear + .30f) vertices[i].z += forward;
            mesh.vertices = vertices; mesh.RecalculateBounds();
            articulatedMeshes.Add(mesh);
            triplexGuideMeshes[(source, forward)] = mesh;
            return mesh;
        }

        // The 2-4-4-2's front guide: lengthened mesh, as placed for that engine.
        private static void PrepareTriplexGuide(Transform guide, Mesh mesh)
        {
            guide.GetComponent<MeshFilter>().sharedMesh = mesh;
            guide.localPosition = new Vector3(0f, 0f, .065f);
            guide.localScale = new Vector3(-1f, 1f, 1f);
        }

        // Every engine runs the duplex Franklin clip with the native start offsets.
        // That controller has no native cutoff parameters, so the front readers
        // are paused while it is bound, exactly as on the 2-4-4-2.
        private void BindFranklinTriplexAnimation()
        {
            articulatedRotation = loco.GetComponentsInChildren<PoweredWheelRotationViaAnimation>(true)
                .FirstOrDefault(r => r.animatorSetups != null && r.animatorSetups.Any(x => x.animator == lfAnimator));
            if (articulatedRotation == null) throw new InvalidOperationException("Native S282 wheel animation controller was not found.");
            articulatedOriginalAnimators = articulatedRotation.animatorSetups;
            float Offset(Animator a) => articulatedOriginalAnimators.First(x => x.animator == a).startTimeOffset;
            var clones = new[] { triplexMiddleL, triplexMiddleR, triplexRearL, triplexRearR };
            articulatedRotation.animatorSetups = articulatedOriginalAnimators.Concat(clones.Select((clone, i) =>
                new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair
                { animator = clone.GetComponent<Animator>(), startTimeOffset = Offset(i % 2 == 0 ? lfAnimator : rfAnimator) })).ToArray();
            // Final quartering follows activation of the middle/front frames.
            foreach (var drive in new[] { driveL, driveR })
                foreach (var reader in drive.GetComponents<MonoBehaviour>().Where(b => b.GetType().Name == "AnimatorPortReader"))
                { articulatedReaders.Add(new EnabledReaderState { reader = reader, enabled = reader.enabled }); reader.enabled = false; }
        }

        // Lazily builds the middle articulation and clones the middle and rear
        // engines from the prepared (stock) pose, before any front-engine edits.
        private void EnsureTriplexAssets()
        {
            var body = MalletBody;
            if (articulatedMiddleFrame == null)
            {
                articulatedMiddleFrame = NewArticulatedRoot("[Rearranged articulated middle frame]", body);
                articulatedMiddleRoot = NewArticulatedRoot("[Rearranged middle engine]", articulatedMiddleFrame);
                triplexMiddlePin = NewArticulatedRoot("[Rearranged middle articulation pin]", body);
                triplexAimRest = NewArticulatedRoot("[Rearranged middle aim rest]", body);
                triplexMiddlePosition = articulatedMiddleFrame.gameObject.AddComponent<PositionConstraint>();
                triplexMiddleAim = articulatedMiddleFrame.gameObject.AddComponent<AimConstraint>();
                triplexMiddlePosition.constraintActive = false; triplexMiddleAim.constraintActive = false;
                foreach (var t in new[] { articulatedMiddleFrame, triplexMiddlePin, triplexAimRest }) t.gameObject.SetActive(false);
            }
            if (triplexRearR != null && triplexAssetsScale == triplex.Scale && triplexAssetsTwoCoupled == triplex.TwoCoupled) return;
            // The middle and rear guides, brakes and springs are mapped once from the
            // prepared pose; rebuild them when the layout (2-2-2-2-2 or 0-2-2-2-0) changes.
            foreach (var old in triplexAssets.Where(t => t != null)) { old.gameObject.SetActive(false); Object.Destroy(old.gameObject); }
            triplexAssets.Clear();
            var created = new List<Transform>();
            bool creatingDrives = triplexRearR == null;
            try
            {
                if (creatingDrives)
                {
                    triplexMiddleL = CloneEngineDrive(driveL, lfAnimator, "[Rearranged triplex middle drivetrain L]", articulatedMiddleRoot, d => ConfigureSingleDriverDrive(d, true));
                    created.Add(triplexMiddleL);
                    triplexMiddleR = CloneEngineDrive(driveR, rfAnimator, "[Rearranged triplex middle drivetrain R]", articulatedMiddleRoot, d => ConfigureSingleDriverDrive(d, true));
                    created.Add(triplexMiddleR);
                    triplexRearL = CloneEngineDrive(driveL, lfAnimator, "[Rearranged triplex rear drivetrain L]", articulatedRearRoot, d => ConfigureSingleDriverDrive(d, true));
                    created.Add(triplexRearL);
                    triplexRearR = CloneEngineDrive(driveR, rfAnimator, "[Rearranged triplex rear drivetrain R]", articulatedRearRoot, d => ConfigureSingleDriverDrive(d, true));
                    created.Add(triplexRearR);
                }
                foreach (var source in TriplexStaticParts())
                    foreach (var (label, engine, root, map) in new[] {
                        ("middle", 1, articulatedMiddleRoot, IsTriplexGuide(source) ? triplex.Cylinders(1) : triplex.Middle),
                        ("rear", 2, articulatedRearRoot, IsTriplexGuide(source) ? triplex.Cylinders(2) : triplex.Rear) })
                    {
                        var clone = Object.Instantiate(source.gameObject, source.parent).transform;
                        created.Add(clone);
                        clone.name = "[Rearranged triplex " + label + "] " + source.name;
                        if (source == lfCrossheadBracket) PrepareTriplexGuide(clone, TriplexGuideMesh(articulatedGuideL, triplex.GuideForwardFor(engine)));
                        if (source == rfCrossheadBracket) PrepareTriplexGuide(clone, TriplexGuideMesh(articulatedGuideR, triplex.GuideForwardFor(engine)));
                        MapMalletPart(clone, map);
                        clone.SetParent(root, true);
                        clone.gameObject.SetActive(false);
                        triplexAssets.Add(clone);
                    }
                triplexAssetsScale = triplex.Scale; triplexAssetsTwoCoupled = triplex.TwoCoupled;
            }
            catch
            {
                foreach (var t in created.Where(t => t != null)) { t.gameObject.SetActive(false); Object.Destroy(t.gameObject); }
                triplexAssets.Clear(); triplexAssetsScale = float.NaN;
                if (creatingDrives) triplexMiddleL = triplexMiddleR = triplexRearL = triplexRearR = null;
                throw;
            }
        }

        // One single-driver engine in the 2-4-4-2's Franklin form: only driver 2,
        // which the duplex short main rod drives. No coupling rods.
        private void ConfigureSingleDriverDrive(Transform drive, bool clone)
        {
            var wheels = Enumerable.Range(1, 6).Select(i => drive.Find("s282_wheels_driving_" + i)).ToArray();
            if (wheels.Any(w => w == null)) throw new InvalidOperationException("Triplex S282 driver is missing.");
            for (int i = 0; i < 6; i++) wheels[i].gameObject.SetActive(i == 1);
            wheels[1].GetComponent<MeshFilter>().sharedMesh = flangedDriver;
            foreach (string name in new[] { "s282_mech_cutoff_boomerang_high", "s282_mech_cutoff_rail", "s282_mech_cutoff_rod",
                "s282_mech_cutoff_rod_hinge", "s282_mech_cylinder_rod", "LubricatorParts" })
                SetPartActive(drive, name, false);
            SetPartActive(drive, "s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base", false);
            var rod = RequireArticulatedPart(drive, "s282_mech_wheels_connect");
            rod.GetComponent<MeshRenderer>().enabled = false;
            foreach (Transform child in rod) child.gameObject.SetActive(false);
            var main = RequireArticulatedPart(rod, "s282_mech_push_rod_to_connect");
            main.gameObject.SetActive(true);
            main.GetComponent<MeshRenderer>().enabled = true;
            main.GetComponent<MeshFilter>().sharedMesh = MeshFinder.Instance.DuplexMainRodMesh;
            var cutoff = RequireArticulatedPart(rod, "s282_mech_connect_to_cutoff_base");
            cutoff.gameObject.SetActive(true);
            // Preserve the animated source, not the unused Walschaerts crank mesh.
            cutoff.GetComponent<MeshRenderer>().enabled = false;
            var coarseCutoff = cutoff.Find("s282_mech_connect_to_cutoff_base_LOD1");
            if (coarseCutoff != null) coarseCutoff.GetComponent<MeshRenderer>().enabled = false;
            cutoff.localPosition = new Vector3(.15f, 0f, 0f);
            SetPartActive(cutoff, "s282_mech_connect_to_cutoff_rod", false);
            var shoes = drive.Find("s282a_brake_shoes(Clone)");
            if (shoes != null) foreach (Transform shoe in shoes) shoe.gameObject.SetActive(shoe.name == "s282a_brake_shoe_2");
            foreach (Transform child in drive)
            {
                if (child.name == "franklin_type_b(Clone)") { child.gameObject.SetActive(true); EnableGeneratedRenderers(child); }
                else if (child.name == "franklin_type_b_4444(Clone)") child.gameObject.SetActive(false);
            }
            if (clone)
            {
                foreach (var child in drive.GetComponentsInChildren<Transform>(true))
                    if (child.name.EndsWith("LOD1", StringComparison.Ordinal)) child.gameObject.SetActive(false);
                drive.GetComponent<Animator>().runtimeAnimatorController = AssetBundleLoader.FranklinBAnimCtrl;
            }
        }

        private void ConfigureTriplexDrive(Transform drive, bool clone)
        {
            if (!triplex.TwoCoupled) { ConfigureSingleDriverDrive(drive, clone); return; }
            ConfigureEngineDrive(drive, MeshFinder.Instance.DuplexMainRodMesh, true);
            // ResetToFourCoupled rounds native coordinates; retain exact prepared
            // pin positions for all three engines in the new layout.
            for (int i = 0; i < 2; i++)
                RequireArticulatedPart(drive, "s282_wheels_driving_" + (i + 1)).localPosition = triplexCoupledDriverPositions[i];
            RequireArticulatedPart(drive, "s282_wheels_driving_1").gameObject.SetActive(true);
            RequireArticulatedPart(drive, "s282_wheels_driving_2").gameObject.SetActive(true);
            foreach (var child in drive.Cast<Transform>())
                if (child.name == "franklin_type_b(Clone)") { child.gameObject.SetActive(true); EnableGeneratedRenderers(child); }
                else if (child.name == "franklin_type_b_4444(Clone)") child.gameObject.SetActive(false);
        }

        private void UpdateTriplexSparks()
        {
            var axles = triplex.TwoCoupled ? new[] { driveAxle1, driveAxle2, driveAxle6, driveAxle3, driveAxle4, driveAxle5 } : new[] { driveAxle1, driveAxle2, driveAxle3 };
            var roots = new[] { articulatedFrontRoot, articulatedMiddleRoot, articulatedRearRoot };
            var left = new[] { spark1L, spark2L, spark3L, spark4L, spark5L, spark6L };
            var right = new[] { spark1R, spark2R, spark3R, spark4R, spark5R, spark6R };
            for (int i = 0; i < axles.Length; i++)
            {
                var point = transform.InverseTransformPoint(axles[i].position); point.y = 0f;
                left[i].position = transform.TransformPoint(new Vector3(-.75f, 0f, point.z));
                right[i].position = transform.TransformPoint(new Vector3(.75f, 0f, point.z));
                left[i].gameObject.SetActive(true); right[i].gameObject.SetActive(true);
                MoveArticulatedPart(left[i], roots[triplex.TwoCoupled ? i / 2 : i]);
                MoveArticulatedPart(right[i], roots[triplex.TwoCoupled ? i / 2 : i]);
            }
            if (!triplex.TwoCoupled) foreach (var spark in new[] { spark4L, spark4R, spark5L, spark5R, spark6L, spark6R }) spark.gameObject.SetActive(false);
        }

        // The middle engine pivots on a boiler-fixed pin ahead of the rear
        // cylinders and aims at a blend of the front bogie and its rest point.
        private void ConfigureTriplexMiddleArticulation()
        {
            var support = transform.Find("Axle_F");
            if (support == null) throw new InvalidOperationException("Native front articulation support was not found.");
            var body = MalletBody;
            Vector3 supportLocal = body.InverseTransformPoint(support.position);
            var pin = new Vector3(supportLocal.x, supportLocal.y, triplex.MiddlePinZ);
            triplexMiddlePin.localPosition = pin;
            triplexAimRest.localPosition = supportLocal; triplexAimRest.localRotation = Quaternion.identity;
            articulatedMiddleFrame.localPosition = pin; articulatedMiddleFrame.localRotation = Quaternion.identity;
            articulatedMiddleRoot.localPosition = -pin; articulatedMiddleRoot.localRotation = Quaternion.identity;
            triplexMiddlePosition.translationAtRest = pin;
            triplexMiddlePosition.translationOffset = Vector3.zero;
            triplexMiddlePosition.translationAxis = Axis.X | Axis.Y | Axis.Z;
            while (triplexMiddlePosition.sourceCount > 0) triplexMiddlePosition.RemoveSource(0);
            triplexMiddlePosition.AddSource(new ConstraintSource { sourceTransform = triplexMiddlePin, weight = 1f });
            triplexMiddlePosition.weight = 1f; triplexMiddlePosition.locked = true;
            triplexMiddleAim.aimVector = articulatedMiddleFrame.InverseTransformDirection(transform.forward).normalized;
            triplexMiddleAim.upVector = articulatedMiddleFrame.InverseTransformDirection(transform.up).normalized;
            triplexMiddleAim.worldUpType = AimConstraint.WorldUpType.ObjectRotationUp;
            triplexMiddleAim.worldUpObject = transform; triplexMiddleAim.worldUpVector = Vector3.up;
            triplexMiddleAim.rotationAtRest = Vector3.zero; triplexMiddleAim.rotationOffset = Vector3.zero;
            triplexMiddleAim.rotationAxis = Axis.X | Axis.Y | Axis.Z;
            while (triplexMiddleAim.sourceCount > 0) triplexMiddleAim.RemoveSource(0);
            triplexMiddleAim.AddSource(new ConstraintSource { sourceTransform = support, weight = TriplexMiddleSwing });
            triplexMiddleAim.AddSource(new ConstraintSource { sourceTransform = triplexAimRest, weight = 1f - TriplexMiddleSwing });
            triplexMiddleAim.weight = 1f; triplexMiddleAim.locked = true;
            foreach (var t in new[] { triplexMiddlePin, triplexAimRest, articulatedMiddleFrame }) t.gameObject.SetActive(true);
            triplexMiddlePosition.constraintActive = true; triplexMiddleAim.constraintActive = true;
        }

        private void SuspendTriplexGeometry()
        {
            foreach (var drive in TriplexDrives()) DriveRetarget.Unbind(drive);
            if (triplexMiddlePosition != null) triplexMiddlePosition.constraintActive = false;
            if (triplexMiddleAim != null) triplexMiddleAim.constraintActive = false;
            foreach (var asset in triplexAssets) if (asset != null) asset.gameObject.SetActive(false);
            foreach (var drive in new[] { triplexMiddleL, triplexMiddleR, triplexRearL, triplexRearR })
                if (drive != null) drive.gameObject.SetActive(false);
            if (articulatedMiddleFrame != null)
            {
                articulatedMiddleFrame.gameObject.SetActive(false);
                articulatedMiddleFrame.localPosition = Vector3.zero; articulatedMiddleFrame.localRotation = Quaternion.identity;
            }
            if (articulatedMiddleRoot != null) { articulatedMiddleRoot.localPosition = Vector3.zero; articulatedMiddleRoot.localRotation = Quaternion.identity; }
            if (triplexMiddlePin != null) triplexMiddlePin.gameObject.SetActive(false);
            if (triplexAimRest != null) triplexAimRest.gameObject.SetActive(false);
        }
    }
}
#endif
