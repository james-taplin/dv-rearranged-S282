#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Wheels;
using DV.Simulation.Brake;
using LocoSim.Implementations.Wheels;
using UnityEngine;
using UnityEngine.Animations;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        internal const float ArticulatedEngineSeparation = 4.65f;
        private static readonly string[] ArticulatedSplitFrames = { "s282a_frame_left", "s282a_frame_right" };
        private Transform articulatedFrontFrame, articulatedFrontRoot, articulatedRearRoot, articulatedPin;
        private PositionConstraint articulatedPosition;
        private AimConstraint articulatedAim;
        private Transform articulatedRearL, articulatedRearR;
        private readonly List<Transform> articulatedAssets = new List<Transform>();
        private readonly List<MovedEnginePart> articulatedMoved = new List<MovedEnginePart>();
        private readonly List<Mesh> articulatedMeshes = new List<Mesh>();
        private readonly List<RendererState> articulatedCoarseRenderers = new List<RendererState>();
        private readonly List<ArticulatedLodState> articulatedLods = new List<ArticulatedLodState>();
        private readonly List<PoweredAnchorState> articulatedPoweredAnchors = new List<PoweredAnchorState>();
        private readonly List<EnabledReaderState> articulatedReaders = new List<EnabledReaderState>();
        private readonly Dictionary<int, Transform[]> articulatedFrameMeshes = new Dictionary<int, Transform[]>();
        private PoweredWheelRotationViaAnimation articulatedRotation;
        private PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair[] articulatedOriginalAnimators;
        private Mesh articulatedSideRod, articulatedGuideL, articulatedGuideR;
        private Transform rearGuideL, rearGuideR;
        private Transform[] frontFranklin, frontFranklin4444, rearFranklin, rearBranches, rearBranches4444, rearReverse, rearReverse4444;
        private bool articulatedAssetsReady;
        // Franklin reverse-gear extension reaching back from the rear engine: only the triplexes need it.
        private Transform rearReverseExtension;
        internal const float FourFourFourFourRearLeadAxleZ = 1.0f, FourFourFourFourTrailingBackM = .25f;
        private Action restoreArticulatedBrakeRenderers;

        internal Transform ArticulatedFrontFrame => articulatedFrontFrame;
        internal Transform ArticulatedRearFrame => articulatedRearRoot;
        // These two anchors have the original body coordinate system at rest.
        // Particles/audio can preserve their native world pose when attached.
        internal Transform ArticulatedFrontRoot => articulatedFrontRoot;
        internal Transform ArticulatedRearRoot => articulatedRearRoot;
        // Triplex only: the swinging middle engine. Null for other arrangements.
        internal Transform ArticulatedMiddleRoot => articulatedMiddleRoot != null && articulatedMiddleRoot.gameObject.activeInHierarchy ? articulatedMiddleRoot : null;
        internal bool ArticulatedGeometryActive => articulatedFrontFrame != null &&
            articulatedFrontFrame.gameObject.activeInHierarchy && articulatedPosition != null &&
            (railSteering || (articulatedPosition.constraintActive && articulatedAim != null && articulatedAim.constraintActive)) &&
            articulatedRearRoot != null && articulatedRearRoot.gameObject.activeInHierarchy;

        // Skeleton only: a missing optional asset must never prevent a standard
        // conversion. Native bogies and axle components remain where DV finds them.
        private void SetupArticulatedGeometry()
        {
            if (articulatedFrontFrame != null) return;
            var parent = driveL.parent;
            articulatedFrontFrame = NewArticulatedRoot("[Rearranged articulated front frame]", parent);
            articulatedFrontRoot = NewArticulatedRoot("[Rearranged front engine]", articulatedFrontFrame);
            articulatedRearRoot = NewArticulatedRoot("[Rearranged rear engine]", parent);
            articulatedPin = NewArticulatedRoot("[Rearranged articulation pin]", parent);
            articulatedPosition = articulatedFrontFrame.gameObject.AddComponent<PositionConstraint>();
            articulatedAim = articulatedFrontFrame.gameObject.AddComponent<AimConstraint>();
            articulatedPosition.constraintActive = false;
            articulatedAim.constraintActive = false;
            articulatedFrontFrame.gameObject.SetActive(false);
            articulatedRearRoot.gameObject.SetActive(false);
            articulatedPin.gameObject.SetActive(false);
        }

        private static Transform NewArticulatedRoot(string name, Transform parent)
        {
            var result = new GameObject(name).transform;
            result.SetParent(parent, false);
            return result;
        }

        private void EnsureArticulatedAssets()
        {
            if (articulatedAssetsReady) return;
            AssetBundleLoader.ValidateArticulatedAssets();
            // Complete mesh validation before touching any original drivetrain.
            var shortRod = MeshFinder.Instance.DuplexMainRodMesh;
            articulatedSideRod = CreateArticulatedSideRod();
            articulatedGuideL = MeshFinder.alterCrossheadGuideLMesh(lCrossheadGuide);
            articulatedGuideR = MeshFinder.alterCrossheadGuideRMesh(rCrossheadGuide);
            articulatedGuideL.RecalculateBounds(); articulatedGuideR.RecalculateBounds();
            articulatedMeshes.Add(articulatedGuideL); articulatedMeshes.Add(articulatedGuideR);
            try
            {
                articulatedRearL = CloneRearDrive(driveL, "[Rearranged rear drivetrain L]");
                articulatedRearR = CloneRearDrive(driveR, "[Rearranged rear drivetrain R]");
                var material = firstRightDriveWheel.GetComponent<MeshRenderer>().sharedMaterial;
                frontFranklin = AddPair(AssetBundleLoader.FranklinBValveGear, driveL, driveR, material);
                frontFranklin4444 = AddPair(AssetBundleLoader.FranklinBValveGear4444, driveL, driveR, material);
                rearFranklin = AddPair(AssetBundleLoader.FranklinBValveGear, articulatedRearL, articulatedRearR, material);
                rearBranches = AddPair(AssetBundleLoader.BranchPipe, articulatedRearL, articulatedRearR, material);
                rearBranches4444 = AddPair(AssetBundleLoader.BranchPipe4444, articulatedRearL, articulatedRearR, material);
                rearReverse = AddPair(AssetBundleLoader.FranklinBReverseGear, articulatedRearL, articulatedRearR, material);
                rearReverse4444 = AddPair(AssetBundleLoader.FranklinBReverseGear4444, articulatedRearL, articulatedRearR, material);
                rearReverseExtension = AddAsset(AssetBundleLoader.FranklinBReverseGearRear, articulatedRearR, material);
                rearGuideL = CloneRearPart(lfCrossheadBracket, "[Rearranged rear crosshead guide L]");
                rearGuideR = CloneRearPart(rfCrossheadBracket, "[Rearranged rear crosshead guide R]");
                rearGuideL.GetComponent<MeshFilter>().sharedMesh = articulatedGuideL;
                rearGuideR.GetComponent<MeshFilter>().sharedMesh = articulatedGuideR;
                foreach (var source in new[] { leftFirstBrakeCaliper, rightFirstBrakeCaliper,
                    leftSecondBrakeCaliper, rightSecondBrakeCaliper })
                {
                    var brake = CloneRearPart(source, "[Rearranged rear brake] " + source.name);
                    // Upstream zeroed the height in the split body's frame.
                    brake.localPosition = new Vector3(brake.localPosition.x, SplitBodyOffsetInRearRoot().y, brake.localPosition.z);
                }
                foreach (string side in new[] { "l", "r" })
                    for (int i = 1; i <= 2; i++)
                    {
                        var suspension = RequireArticulatedPart(splitLoco, "s282a_suspension_" + side + "_" + i);
                        CloneRearPart(suspension, "[Rearranged rear suspension] " + suspension.name);
                    }
                ConfigureEngineDrive(articulatedRearL, shortRod, true);
                ConfigureEngineDrive(articulatedRearR, shortRod, true);
                articulatedAssetsReady = true;
            }
            catch
            {
                // Deferred destruction is safe because every incomplete clone is
                // disabled first, and originals have not yet been reparented.
                foreach (var asset in articulatedAssets.Where(t => t != null).ToArray())
                { asset.gameObject.SetActive(false); Object.Destroy(asset.gameObject); }
                articulatedAssets.Clear();
                if (articulatedRearL != null) { articulatedRearL.gameObject.SetActive(false); Object.Destroy(articulatedRearL.gameObject); }
                if (articulatedRearR != null) { articulatedRearR.gameObject.SetActive(false); Object.Destroy(articulatedRearR.gameObject); }
                articulatedRearL = null; articulatedRearR = null;
                throw;
            }
        }

        private Transform CloneRearDrive(Transform source, string name)
        {
            var clone = Object.Instantiate(source.gameObject, articulatedRearRoot).transform;
            clone.name = name;
            clone.gameObject.SetActive(false);
            clone.localPosition = new Vector3(0f, 0f, -ArticulatedEngineSeparation);
            // Rear copies are presentation only. In particular their copied oil
            // providers/port readers must not create duplicate native circuits.
            foreach (var behaviour in clone.GetComponentsInChildren<MonoBehaviour>(true))
            { behaviour.enabled = false; Object.Destroy(behaviour); }
            return clone;
        }

        // The rear root never moves, so this is the split body origin at rest.
        private Vector3 SplitBodyOffsetInRearRoot() => articulatedRearRoot.InverseTransformPoint(splitLoco.position);

        private Transform CloneRearPart(Transform source, string name)
        {
            var clone = Object.Instantiate(source.gameObject, articulatedRearRoot).transform;
            clone.name = name;
            clone.position = source.position - transform.forward * ArticulatedEngineSeparation;
            clone.rotation = source.rotation;
            articulatedAssets.Add(clone);
            return clone;
        }

        private Transform[] AddPair(GameObject prefab, Transform left, Transform right, Material material)
            => new[] { AddAsset(prefab, left, material), AddAsset(prefab, right, material) };

        private Transform AddAsset(GameObject prefab, Transform parent, Material material)
        {
            var part = Object.Instantiate(prefab, parent).transform;
            // The original animation clips bind to these authored Clone names.
            foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterial = material;
            articulatedAssets.Add(part);
            return part;
        }

        private Mesh CreateArticulatedSideRod()
        {
            var mesh = Object.Instantiate(MeshFinder.Instance.TwoAxleSideRodMesh);
            var vertices = mesh.vertices;
            if (vertices.Length <= 475) { Object.Destroy(mesh); throw new InvalidOperationException("Articulated side rod topology is unsupported."); }
            int[,] ranges = { {34,68}, {269,270}, {349,380}, {413,445}, {471,473}, {475,476}, {312,314}, {316,317} };
            for (int range = 0; range < ranges.GetLength(0); range++)
                for (int i = ranges[range, 0]; i < ranges[range, 1]; i++) vertices[i].z += .17f;
            for (int i = 152; i < 211; i += 2) vertices[i].z += .17f;
            foreach (int i in new[] {173,175,237,239}) vertices[i].z += .17f;
            mesh.name = "Rearranged articulated two-axle side rod";
            mesh.vertices = vertices; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            articulatedMeshes.Add(mesh);
            return mesh;
        }

        private void ConfigureEngineDrive(Transform drive, Mesh shortRod, bool rear)
        {
            foreach (var child in drive.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.EndsWith("LOD1", StringComparison.Ordinal)) child.gameObject.SetActive(false);
                if (child.name == "s282_wheels_driving_3" || child.name == "s282_wheels_driving_4" ||
                    child.name == "s282_wheels_driving_5" || child.name == "s282_wheels_driving_6") child.gameObject.SetActive(false);
            }
            foreach (string name in new[] { "s282_mech_cutoff_boomerang_high", "s282_mech_cutoff_rail",
                "s282_mech_cutoff_rod", "s282_mech_cutoff_rod_hinge", "s282_mech_cylinder_rod", "LubricatorParts" })
                SetPartActive(drive, name, false);
            SetPartActive(drive, "s282_mech_push_rod/s282_mech_push_rod_to_cutoff_base", false);
            var rod = RequireArticulatedPart(drive, "s282_mech_wheels_connect");
            rod.GetComponent<MeshRenderer>().enabled = false;
            // Every prepared conventional rod copy stays hidden. A separate
            // short rod follows the same animated parent, as in the original.
            foreach (Transform child in rod) child.gameObject.SetActive(false);
            var main = RequireArticulatedPart(rod, "s282_mech_push_rod_to_connect");
            main.gameObject.SetActive(true);
            // Earlier presentation setup can leave these native renderers hidden.
            // Keep the main rod visible; its bearing is the separate native pin.
            main.GetComponent<MeshRenderer>().enabled = true;
            main.GetComponent<MeshFilter>().sharedMesh = shortRod;
            var cutoff = RequireArticulatedPart(rod, "s282_mech_connect_to_cutoff_base");
            cutoff.gameObject.SetActive(true);
            // The stock Walschaerts return crank has no modeled Franklin joint.
            // Retain its animated source bone while suppressing both presentations.
            cutoff.GetComponent<MeshRenderer>().enabled = false;
            var coarseCutoff = cutoff.Find("s282_mech_connect_to_cutoff_base_LOD1");
            if (coarseCutoff != null) coarseCutoff.GetComponent<MeshRenderer>().enabled = false;
            cutoff.localPosition = new Vector3(.15f, 0, 0);
            SetPartActive(cutoff, "s282_mech_connect_to_cutoff_rod", false);
            var shortSide = rod.Find("[Rearranged two-axle rod]");
            if (shortSide == null)
            {
                shortSide = NewArticulatedRoot("[Rearranged two-axle rod]", rod);
                shortSide.localEulerAngles = new Vector3(0, 0, 180);
                shortSide.gameObject.AddComponent<MeshFilter>().sharedMesh = articulatedSideRod;
                shortSide.gameObject.AddComponent<MeshRenderer>().sharedMaterials = rod.GetComponent<MeshRenderer>().sharedMaterials;
                articulatedAssets.Add(shortSide);
            }
            shortSide.gameObject.SetActive(true);
            shortSide.GetComponent<MeshRenderer>().enabled = true;
            var shoes = drive.Find("s282a_brake_shoes(Clone)");
            if (shoes != null)
                foreach (Transform shoe in shoes)
                    shoe.gameObject.SetActive(shoe.name == "s282a_brake_shoe_1" || shoe.name == "s282a_brake_shoe_2");
            if (rear)
            {
                RequireArticulatedPart(drive, "s282_wheels_driving_1").GetComponent<MeshFilter>().sharedMesh = blindDriver;
                RequireArticulatedPart(drive, "s282_wheels_driving_2").GetComponent<MeshFilter>().sharedMesh = flangedDriver;
                drive.GetComponent<Animator>().runtimeAnimatorController = AssetBundleLoader.FranklinBAnimCtrl;
            }
        }

        private static Transform RequireArticulatedPart(Transform root, string path)
        {
            var result = root.Find(path);
            if (result == null) throw new InvalidOperationException("Articulated S282 part is missing: " + path);
            return result;
        }
        private static void SetPartActive(Transform root, string path, bool active)
        { var part = root.Find(path); if (part != null) part.gameObject.SetActive(active); }
        private static void SetPairActive(Transform[] parts, bool active)
        { if (parts != null) foreach (var part in parts) if (part != null) part.gameObject.SetActive(active); }

        private void ApplyArticulatedGeometry(int id)
        {
            if (id != 31 && id != 32) throw new ArgumentOutOfRangeException(nameof(id));
            EnsureArticulatedAssets();
            bool fourLeading = id == 32;
            foreach (var asset in articulatedAssets) if (asset != null) asset.gameObject.SetActive(true);
            // James, 19 Nov 2026: the 2-4-4-2 does not use the rear reverse-gear extension.
            if ((id == (int)WheelArrangementType.s2442 || id == (int)WheelArrangementType.s4444) && rearReverseExtension != null) rearReverseExtension.gameObject.SetActive(false);
            ResetBody(); ResetToFourCoupled(); HideLeadingWheels(); HideTrailingWheels();
            if (fourLeading)
            {
                ShowFourLeadingWheels(); ShowFourTrailingWheelsFor10Coupled();
                // James, 19 Nov 2026: the lead truck's rear axle (z9.45) sat under the front cylinders
                // (z9.244..10.436 in the 4-4-4-4 Franklin asset) and the trailing truck was 0.17 m behind
                // the last driver. Rear lead axle to z9.00 (behind the cylinders, clear of the first
                // driver); trailing truck back 0.25 m (0.42 m behind the drivers).
                var leadShift = Vector3.forward * (FourFourFourFourRearLeadAxleZ - secondFrontAxle.localPosition.z);
                secondFrontAxle.localPosition += leadShift;
                secondFrontAxleSupport.localPosition += leadShift;
                secondFrontAxleSupportLOD.localPosition += leadShift;
                var trailBack = Vector3.back * FourFourFourFourTrailingBackM;
                foreach (var part in new[] { secondRearAxle, thirdRearAxle, secondRearAxleSupport }) part.localPosition += trailBack;
                ResizeLeadingWheels(FourFourFourFourLeadWheelScaleFactor);
            }
            else { ShowTwoLeadingWheels(); ShowTwoTrailingWheelsFor12Coupled(); }
            driveAxle1.gameObject.SetActive(true); driveAxle2.gameObject.SetActive(true);
            driveAxle3.gameObject.SetActive(true); driveAxle4.gameObject.SetActive(true);
            driveAxle5.gameObject.SetActive(false); driveAxle6.gameObject.SetActive(false);
            lfCylinder.gameObject.SetActive(false); rfCylinder.gameObject.SetActive(false);
            cylinderCocks.gameObject.SetActive(false); lDryPipe.gameObject.SetActive(false); rDryPipe.gameObject.SetActive(false);
            lLiftingArmSupport.gameObject.SetActive(false); rLiftingArmSupport.gameObject.SetActive(false);
            reachRodSupport.gameObject.SetActive(false); lubricatorSupport.gameObject.SetActive(false);
            driveL.localPosition = driveR.localPosition = Vector3.zero;
            driveL.localScale = new Vector3(-1, 1, 1); driveR.localScale = Vector3.one;
            articulatedRearL.localPosition = articulatedRearR.localPosition = new Vector3(0, 0, -ArticulatedEngineSeparation);
            articulatedRearL.localScale = new Vector3(-1, 1, 1); articulatedRearR.localScale = Vector3.one;
            ConfigureEngineDrive(driveL, MeshFinder.Instance.DuplexMainRodMesh, false);
            ConfigureEngineDrive(driveR, MeshFinder.Instance.DuplexMainRodMesh, false);
            if (fourLeading)
            {
                firstLeftDriveWheel.localPosition = firstRightDriveWheel.localPosition = new Vector3(0, .71f, 7.76f);
                secondLeftDriveWheel.localPosition = secondRightDriveWheel.localPosition = new Vector3(0, .71f, 6.06f);
                leftCrosshead.localScale = rightCrosshead.localScale = new Vector3(1, 1, 1.35f);
                leftFirstBrakeCaliper.localPosition = rightFirstBrakeCaliper.localPosition = new Vector3(0, 0, -.21f);
                leftSecondBrakeCaliper.localPosition = rightSecondBrakeCaliper.localPosition = new Vector3(0, 0, -1.91f);
                leftFirstBrakeShoe.localPosition = rightFirstBrakeShoe.localPosition = new Vector3(0, 0, 7.92f);
                leftSecondBrakeShoe.localPosition = rightSecondBrakeShoe.localPosition = new Vector3(0, 0, 6.21f);
            }
            lfCrossheadBracket.GetComponent<MeshFilter>().sharedMesh = articulatedGuideL;
            rfCrossheadBracket.GetComponent<MeshFilter>().sharedMesh = articulatedGuideR;
            lfCrossheadBracket.localPosition = rfCrossheadBracket.localPosition = new Vector3(0, 0, fourLeading ? -.92f : .065f);
            lfCrossheadBracket.localScale = rfCrossheadBracket.localScale = new Vector3(-1, 1, fourLeading ? 1.33f : 1f);
            // Upstream authored -4.58 in the split body's frame; these clones live
            // under the rear root, which is offset from it by the split body origin.
            rearGuideL.localPosition = rearGuideR.localPosition = SplitBodyOffsetInRearRoot() + new Vector3(0, 0, -4.58f);
            rearGuideL.localScale = rearGuideR.localScale = new Vector3(-1, 1, 1);
            SetPairActive(frontFranklin, !fourLeading); SetPairActive(frontFranklin4444, fourLeading);
            foreach (var pair in new[] {fourLeading ? frontFranklin4444 : frontFranklin, fourLeading ? rearBranches4444 : rearBranches,
                fourLeading ? rearReverse4444 : rearReverse}) foreach (var part in pair) EnableGeneratedRenderers(part);
            foreach (var part in rearFranklin) EnableGeneratedRenderers(part);
            SetPairActive(rearBranches, !fourLeading); SetPairActive(rearBranches4444, fourLeading);
            SetPairActive(rearReverse, !fourLeading); SetPairActive(rearReverse4444, fourLeading);
            // All other rear components were explicitly authored as active.
            articulatedRearL.gameObject.SetActive(true); articulatedRearR.gameObject.SetActive(true);
            lfAnimator.runtimeAnimatorController = rfAnimator.runtimeAnimatorController = fourLeading
                ? AssetBundleLoader.FranklinBAnimCtrl4444 : AssetBundleLoader.FranklinBAnimCtrl;
            BindArticulatedAnimation();
            BindArticulatedBrakeHeat();
            AlignNativeAxle(driveAxle1, firstLeftDriveWheel, true);
            AlignNativeAxle(driveAxle2, secondLeftDriveWheel, true);
            AlignNativeAxle(driveAxle3, RequireArticulatedPart(articulatedRearL, "s282_wheels_driving_1"), false);
            AlignNativeAxle(driveAxle4, RequireArticulatedPart(articulatedRearL, "s282_wheels_driving_2"), false);
            foreach (var part in new[] {driveL, driveR, lfCrossheadBracket, rfCrossheadBracket,
                leftFirstBrakeCaliper, rightFirstBrakeCaliper, leftSecondBrakeCaliper, rightSecondBrakeCaliper,
                fOilLines, rOilLines}) MoveArticulatedPart(part, articulatedFrontRoot);
            MoveFrontBranchFittings(fourLeading ? rearBranches4444 : rearBranches);
            foreach (string side in new[] { "l", "r" })
                for (int i=1; i<=4; i++)
                {
                    var suspension=RequireArticulatedPart(splitLoco, "s282a_suspension_"+side+"_"+i);
                    if(i<=2)
                    {
                        MoveArticulatedPart(suspension,articulatedFrontRoot);
                        if(fourLeading) suspension.localPosition += Vector3.back*.24f;
                    }
                    else suspension.gameObject.SetActive(false);
                }
            foreach (var part in new[] {leftThirdBrakeCaliper, rightThirdBrakeCaliper, leftFourthBrakeCaliper, rightFourthBrakeCaliper,
                leftFifthBrakeCaliper, rightFifthBrakeCaliper, leftSixthBrakeCaliper, rightSixthBrakeCaliper}) part.gameObject.SetActive(false);
            MoveNativeCylinderColliders(fourLeading);
            ConfigureNativeArticulation(id);
            BindArticulatedLods();
            UpdateArticulatedSparks();
            Main.Logger.Log("Articulated S282 " + (fourLeading ? "4-4-4-4" : "2-4-4-2") +
                ": native pin/aim constraints; four physical powered axles retained in two native bogies.");
        }

        private void AlignNativeAxle(Transform axle, Transform wheel, bool front) =>
            AlignNativeAxle(axle, wheel, front ? articulatedFrontRoot : articulatedRearRoot);

        private void AlignNativeAxle(Transform axle, Transform wheel, Transform engineRoot)
        {
            axle.position = wheel.position;
            var powered = axle.GetComponent<PoweredWheel>();
            if (powered == null) throw new InvalidOperationException("Native articulated powered axle is missing its component.");
            var anchor = NewArticulatedRoot("[powered axle anchor]", engineRoot);
            anchor.position = wheel.position;
            anchor.rotation = transform.rotation;
            articulatedPoweredAnchors.Add(new PoweredAnchorState {wheel=powered, original=powered.wheelTransform, generated=anchor});
            powered.wheelTransform = anchor;
        }

        private void BindArticulatedAnimation()
        {
            articulatedRotation = loco.GetComponentsInChildren<PoweredWheelRotationViaAnimation>(true)
                .FirstOrDefault(r => r.animatorSetups != null && r.animatorSetups.Any(s => s.animator == lfAnimator));
            if (articulatedRotation == null) throw new InvalidOperationException("Native S282 wheel animation controller was not found.");
            articulatedOriginalAnimators = articulatedRotation.animatorSetups;
            var rearLeft = articulatedRearL.GetComponent<Animator>(); var rearRight = articulatedRearR.GetComponent<Animator>();
            articulatedRotation.animatorSetups = articulatedOriginalAnimators.Concat(new[] {
                new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair {animator=rearLeft, startTimeOffset=nativeLeftPhase},
                new PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair {animator=rearRight, startTimeOffset=nativeRightPhase}
            }).ToArray();
            // ApplyDriverQuartering samples these only after frame activation.
            foreach (var drive in new[] {driveL, driveR})
                foreach (var reader in drive.GetComponents<MonoBehaviour>().Where(b => b.GetType().Name == "AnimatorPortReader"))
                { articulatedReaders.Add(new EnabledReaderState {reader=reader, enabled=reader.enabled}); reader.enabled=false; }
        }

        private void BindArticulatedBrakeHeat()
        {
            var controller=GetComponent<BrakesOverheatingController>();
            if(controller==null) return;
            var original=controller.brakeRenderers;
            var rearShoes=new[] {articulatedRearL,articulatedRearR}
                .SelectMany(d=>new[] {
                    RequireArticulatedPart(d,"s282a_brake_shoes(Clone)/s282a_brake_shoe_1").GetComponent<MeshRenderer>(),
                    RequireArticulatedPart(d,"s282a_brake_shoes(Clone)/s282a_brake_shoe_2").GetComponent<MeshRenderer>()
                });
            restoreArticulatedBrakeRenderers=()=>{if(controller!=null) controller.brakeRenderers=original;};
            controller.brakeRenderers=original.Concat(rearShoes).Distinct().ToArray();
        }

        private void ConfigureNativeArticulation(int id)
        {
            var support = transform.Find("Axle_F");
            if (support == null) throw new InvalidOperationException("Native front articulation support was not found.");
            var parent = articulatedFrontFrame.parent;
            Vector3 supportLocal = parent.InverseTransformPoint(support.position);
            Vector3 lastFront = parent.InverseTransformPoint(secondLeftDriveWheel.position);
            Vector3 firstRear = parent.InverseTransformPoint(RequireArticulatedPart(articulatedRearL, "s282_wheels_driving_1").position);
            ConfigureNativeArticulation(id, (lastFront.z + firstRear.z) * .5f);
        }

        // pinZ is in the drivetrain parent's coordinates, i.e. the body frame.
        private void ConfigureNativeArticulation(int id, float pinZ)
        {
            var support = transform.Find("Axle_F");
            if (support == null) throw new InvalidOperationException("Native front articulation support was not found.");
            var parent = articulatedFrontFrame.parent;
            Vector3 supportLocal = parent.InverseTransformPoint(support.position);
            Vector3 pin = new Vector3(supportLocal.x, supportLocal.y, pinZ);
            BindSplitArticulatedFrame(id, parent.TransformPoint(pin));
            articulatedPin.localPosition = pin;
            articulatedFrontFrame.localPosition = pin;
            articulatedFrontFrame.localRotation = Quaternion.identity;
            // Keep every previously moved original at its authored straight-track
            // world pose while relocating the parent's pivot to its rear pin.
            articulatedFrontRoot.localPosition = -pin;
            articulatedFrontRoot.localRotation = Quaternion.identity;
            articulatedPosition.translationAtRest = pin;
            articulatedPosition.translationOffset = Vector3.zero;
            articulatedPosition.translationAxis = Axis.X | Axis.Y | Axis.Z;
            while (articulatedPosition.sourceCount > 0) articulatedPosition.RemoveSource(0);
            articulatedPosition.AddSource(new ConstraintSource {sourceTransform=articulatedPin, weight=1f});
            articulatedPosition.weight=1f; articulatedPosition.locked=true;
            articulatedAim.aimVector = articulatedFrontFrame.InverseTransformDirection(transform.forward).normalized;
            articulatedAim.upVector = articulatedFrontFrame.InverseTransformDirection(transform.up).normalized;
            articulatedAim.worldUpType = AimConstraint.WorldUpType.ObjectRotationUp;
            articulatedAim.worldUpObject = transform; articulatedAim.worldUpVector=Vector3.up;
            articulatedAim.rotationAtRest=Vector3.zero; articulatedAim.rotationOffset=Vector3.zero;
            articulatedAim.rotationAxis=Axis.X | Axis.Y | Axis.Z;
            while (articulatedAim.sourceCount > 0) articulatedAim.RemoveSource(0);
            articulatedAim.AddSource(new ConstraintSource {sourceTransform=support, weight=1f});
            articulatedAim.weight=1f; articulatedAim.locked=true;
            articulatedPin.gameObject.SetActive(true);
            articulatedRearRoot.gameObject.SetActive(true); articulatedFrontFrame.gameObject.SetActive(true);
            articulatedPosition.constraintActive=true; articulatedAim.constraintActive=true;
        }

        // Anchor locals stay in the straight body frame even when refreshing steam on a bend.
        private float FrontBearingZ()
        {
            var axles = articulatedPoweredAnchors.Where(a => a.generated.parent == articulatedFrontRoot)
                .Select(a => a.generated.localPosition.z).OrderBy(z => z).ToArray();
            int gap = axles.Length / 2;
            float station = gap == 0 ? axles[0] + .39f : (axles[gap - 1] + axles[gap]) * .5f;
            return BodyStationInCar(station);
        }

        // Half the car-metre gap between the two front-engine axles either side of the bearing
        // (a single-axle engine: its .39 m lead).
        private float FrontBearingHalfGap()
        {
            var axles = articulatedPoweredAnchors.Where(a => a.generated.parent == articulatedFrontRoot)
                .Select(a => a.generated.localPosition.z).OrderBy(z => z).ToArray();
            int gap = axles.Length / 2;
            return gap == 0 ? .39f : .5f * (BodyStationInCar(axles[gap]) - BodyStationInCar(axles[gap - 1]));
        }

        private float BodyStationInCar(float z) =>
            transform.InverseTransformPoint(articulatedFrontFrame.parent.TransformPoint(Vector3.forward * z)).z;

        private void BindSplitArticulatedFrame(int id, Vector3 worldPin)
        {
            int key=id+(BodyLayout!=null?1000:0);
            if(!articulatedFrameMeshes.ContainsKey(key))
            {
                var parts=new List<Transform>();
                try
                {
                    // LMS frame_* is the main bar frame (z -1.67..6.48) which spans
                    // the pin. subframe_* is only the firebox section behind it
                    // (z -4.29..-1.60), so it stays boiler-fixed and uncut.
                    // Cut front to back: one cut per pin, one piece per engine. The
                    // triplex adds its middle hinge as a second cut.
                    var pins=new List<Vector3> {worldPin};
                    var owners=new List<(Transform root,string label)> {(articulatedFrontRoot,"front")};
                    if(ArticulatedSimulation.IsTriplexId(id) && triplex!=null)
                    { pins.Add(articulatedFrontFrame.parent.TransformPoint(new Vector3(0f,0f,triplex.MiddlePinZ))); owners.Add((articulatedMiddleRoot,"middle")); }
                    owners.Add((articulatedRearRoot,"rear"));
                    bool bearing = WheelArrangement.UsesArticulatedGirder(id);
                    var pinStations = pins.Select(p => transform.InverseTransformPoint(p).z).ToArray();
                    float bearingZ = bearing ? FrontBearingZ() : 0f;
                    float bearingHalf = bearing ? ArticulatedFrameClipper.BearingPlateHalf(FrontBearingHalfGap()) : 0f;
                    foreach(string name in ArticulatedSplitFrames)
                    {
                        var source=RequireArticulatedPart(splitLoco,name);
                        var mesh=source.GetComponent<MeshFilter>().sharedMesh;
                        var normal=source.localToWorldMatrix.transpose.MultiplyVector(transform.forward).normalized;
                        var remaining=mesh;
                        for(int piece=0;piece<owners.Count;piece++)
                        {
                            Mesh split;
                            if(piece<pins.Count)
                            {
                                var point=source.InverseTransformPoint(pins[piece]);
                                split=ArticulatedFrameClipper.Clip(remaining,point,normal,true);
                                var rest=ArticulatedFrameClipper.Clip(remaining,point,normal,false);
                                articulatedMeshes.Add(split); articulatedMeshes.Add(rest);
                                // Some hinges sit behind the native bar-frame end
                                // (ArticulatedFrameClipper.AllowedFrameEndGap). The
                                // rear engine then has no bar-frame slice; the
                                // separate firebox subframe remains in place.
                                // Keep the measured hinge and wheel positions.
                                float frameEndGap = ArticulatedFrameClipper.AllowedFrameEndGap(id);
                                bool shortRearEnd = frameEndGap > 0f &&
                                    piece == pins.Count - 1 && split.triangles.Length != 0 && rest.triangles.Length == 0 &&
                                    ArticulatedFrameClipper.EndsJustAheadOfPin(remaining, point, normal, frameEndGap);
                                if(split.triangles.Length==0 || rest.triangles.Length==0 && !shortRearEnd)
                                    throw new InvalidOperationException("S282 frame does not span its measured articulation pin: "+name+
                                        " (local pin "+point.ToString("F3")+", mesh bounds "+mesh.bounds.min.ToString("F3")+".."+mesh.bounds.max.ToString("F3")+")");
                                remaining=rest;
                            }
                            else split=remaining;
#if B99_TURBINE_TRIAL
                            if (bearing)
                            {
                                var toCar = transform.worldToLocalMatrix * source.localToWorldMatrix;
                                bool left = name == ArticulatedSplitFrames[0];
                                if (piece == 0)
                                {
                                    split = ArticulatedFrameClipper.BoxFront(split, toCar, left, z => BodyLayout?.MapZ(z) ?? z);
                                    articulatedMeshes.Add(split);
                                }
                                // A short rear slice still needs its fork. Use the native rail
                                // only as a material donor in that case.
                                bool empty = split.triangles.Length == 0;
                                if (empty && !left) continue;
                                split = ArticulatedFrameClipper.FitJoints(empty ? mesh : split, toCar,
                                    pinStations, piece, bearingZ, bearingHalf, left, empty,
                                    id == (int)WheelArrangementType.s2442 || id == (int)WheelArrangementType.s4444);
                                articulatedMeshes.Add(split);
                            }
#endif
                            if(split.triangles.Length==0) continue;
                            var part=Object.Instantiate(source.gameObject,source.parent).transform;
                            part.name="[Rearranged "+owners[piece].label+" frame "+id+"] "+name;
                            part.GetComponent<MeshFilter>().sharedMesh=split;
                            part.SetParent(owners[piece].root,true);
                            parts.Add(part); articulatedAssets.Add(part);
                        }
                    }
                    articulatedFrameMeshes.Add(key,parts.ToArray());
                }
                catch
                {
                    foreach(var part in parts) if(part!=null) {part.gameObject.SetActive(false);Object.Destroy(part.gameObject);}
                    throw;
                }
            }
            foreach(var pair in articulatedFrameMeshes)
                foreach(var part in pair.Value) part.gameObject.SetActive(pair.Key==key);
            foreach(string name in ArticulatedSplitFrames)
                RequireArticulatedPart(splitLoco,name).gameObject.SetActive(false);
        }

        private void MoveArticulatedPart(Transform part, Transform destination)
        {
            if (part == null) return;
            articulatedMoved.Add(new MovedEnginePart(part));
            part.SetParent(destination, true);
        }

        private void MoveNativeCylinderColliders(bool fourLeading)
        {
            // These are the native walk/item cylinder shells, not the single
            // boiler/body collision mesh. Preserve their active state and layers.
            foreach (string path in new[] {
                "[colliders]/[walkable]/[old]/Exterior/cylinder",
                "[colliders]/[walkable]/[old]/Exterior/cylinder (1)",
                "[colliders]/[walkable]/[old]/Exterior/area_big_cylinder",
                "[colliders]/[items]/[old]/Exterior/area_big_cylinder" })
            {
                var part = transform.Find(path);
                MoveArticulatedPart(part, articulatedFrontRoot);
                if (part != null && fourLeading) part.localPosition += Vector3.forward * .35f;
            }
        }

        private void MoveFrontBranchFittings(Transform[] branches)
        {
            // Original rigid duplexes put both manifolds in a rear-owned prefab.
            // Only its front manifold/dry-pipe pieces belong to the swinging
            // front assembly; the authored rear manifold remains boiler-fixed.
            foreach (var branch in branches)
                foreach (var child in branch.Cast<Transform>().ToArray())
                    if (child.name.StartsWith("intake_manifold_f", StringComparison.Ordinal) ||
                        child.name.StartsWith("dry_pipe_new", StringComparison.Ordinal))
                        MoveArticulatedPart(child, articulatedFrontRoot);
        }

        private void UpdateArticulatedSparks()
        {
            var axles = new[] {driveAxle1, driveAxle2, driveAxle3, driveAxle4};
            var left = new[] {spark1L,spark2L,spark3L,spark4L};
            var right = new[] {spark1R,spark2R,spark3R,spark4R};
            for (int i=0;i<4;i++)
            {
                var point = transform.InverseTransformPoint(axles[i].position); point.y=0f;
                left[i].position=transform.TransformPoint(new Vector3(-.75f,0f,point.z));
                right[i].position=transform.TransformPoint(new Vector3(.75f,0f,point.z));
                MoveArticulatedPart(left[i], i<2 ? articulatedFrontRoot : articulatedRearRoot);
                MoveArticulatedPart(right[i], i<2 ? articulatedFrontRoot : articulatedRearRoot);
            }
        }

        private void BindArticulatedLods()
        {
            var body=transform.Find("LocoS282A_Body");
            if (body == null) return;
            var groups=body.GetComponentsInChildren<LODGroup>(true).Select(g=>(group:g, lods:g.GetLODs())).Where(g=>g.lods.Length!=0).ToArray();
            // A renderer must belong to exactly one LODGroup (Unity rejects and
            // unpredictably culls duplicates). Keep native membership; otherwise
            // use the nearest enclosing group (each drivetrain and rear clone has
            // its own), falling back to the body group.
            var owner=new Dictionary<Renderer,LODGroup>();
            foreach(var g in groups) foreach(var r in g.lods.SelectMany(l=>l.renderers)) if(r!=null && !owner.ContainsKey(r)) owner[r]=g.group;
            var bodyGroup=body.GetComponent<LODGroup>() ?? groups.Select(g=>g.group).FirstOrDefault();
            // Native coarse proxies stay coarse: promoting them would draw them
            // on top of the detailed parts they stand in for. Our own generated
            // parts are never coarse, whatever LOD list a clone copied them into.
            var generated=GeneratedPresentationRoots();
            bool IsGenerated(Renderer r){for(var t=r.transform;t!=null;t=t.parent) if(generated.Contains(t)) return true; return false;}
            var coarse=new HashSet<Renderer>(groups.SelectMany(g=>g.lods.Skip(1).SelectMany(l=>l.renderers)).Where(r=>r!=null && !IsGenerated(r)));
            coarse.ExceptWith(groups.SelectMany(g=>g.lods[0].renderers).Where(r=>r!=null));
            var extras=articulatedFrontRoot.GetComponentsInChildren<Renderer>(true).Concat(articulatedRearRoot.GetComponentsInChildren<Renderer>(true))
                .Concat(articulatedMiddleRoot!=null ? articulatedMiddleRoot.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>())
                .Where(r=>r!=null && !(r is ParticleSystemRenderer) && r.gameObject.activeInHierarchy && r.enabled && !coarse.Contains(r)).Distinct().ToArray();
            foreach(var r in extras)
                if(!owner.ContainsKey(r)) owner[r]=r.GetComponentsInParent<LODGroup>(true).FirstOrDefault(g=>groups.Any(x=>x.group==g)) ?? bodyGroup;
            // Two passes: every group's detail first, so a renderer drawn as detail
            // anywhere is never hidden as another group's coarse proxy.
            var details=groups.Select(g=>g.lods[0].renderers.Where(r=>r!=null && owner[r]==g.group)
                .Concat(extras.Where(r=>owner[r]==g.group)).Distinct().ToArray()).ToArray();
            var shown=new HashSet<Renderer>(details.SelectMany(d=>d));
            var hidden=new HashSet<Renderer>();
            for (int i=0;i<groups.Length;i++)
            {
                var (group, lods)=groups[i];
                articulatedLods.Add(new ArticulatedLodState {group=group, lods=lods});
                foreach(var renderer in lods.Skip(1).SelectMany(l=>l.renderers).Where(r=>r!=null && coarse.Contains(r) && !shown.Contains(r)))
                    if(hidden.Add(renderer)) { articulatedCoarseRenderers.Add(new RendererState {renderer=renderer, enabled=renderer.enabled}); renderer.enabled=false; }
                // As in L74, retain the detailed, correctly articulated engine
                // through the native far-cull threshold instead of rigid proxies.
                group.SetLODs(new[] {new LOD(lods[lods.Length-1].screenRelativeTransitionHeight, details[i])});
                group.RecalculateBounds();
            }
            LogArticulatedRenderReport();
        }

        // Everything Rearranged instantiated for articulated, Mallet, triplex and
        // 4-14-4 presentation, including whole cloned drivetrains.
        private HashSet<Transform> GeneratedPresentationRoots()
        {
            var roots=new HashSet<Transform>(articulatedAssets.Concat(malletAssets).Concat(triplexAssets).Concat(fourteenAssets).Concat(BigMalletPresentationRoots()).Where(t=>t!=null));
            foreach(var t in new[] {articulatedRearL,articulatedRearR,malletRearL,malletRearR,triplexMiddleL,triplexMiddleR,triplexRearL,triplexRearR})
                if(t!=null) roots.Add(t);
            return roots;
        }

        // Re-enables every renderer of a generated part being shown, healing any
        // state left by an older or interrupted LOD binding.
        private static void EnableGeneratedRenderers(Transform part)
        {
            if(part==null) return;
            foreach(var renderer in part.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled=true;
        }

        // Test-build diagnostic: name every visible part reaching behind the cab
        // (the native firebox subframe's rear end), and the front engine's
        // cylinders, so in-game reports can be traced to an object.
        private void LogArticulatedRenderReport()
        {
            try
            {
                var body=articulatedFrontFrame.parent;
                float BodyZ(Bounds b, bool min)
                {
                    float best=min?float.PositiveInfinity:float.NegativeInfinity;
                    for(int i=0;i<8;i++)
                    {
                        var corner=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);
                        float z=body.InverseTransformPoint(corner).z; best=min?Mathf.Min(best,z):Mathf.Max(best,z);
                    }
                    return best;
                }
                string Path(Transform t){var names=new List<string>();for(;t!=null&&t!=transform;t=t.parent)names.Add(t.name);names.Reverse();return string.Join("/",names);}
                // LocoMeshSplitter pieces keep the whole body's vertex buffer, so
                // renderer bounds span the whole loco. Measure drawn triangles.
                (float min,float max) DrawnZ(Renderer r)
                {
                    var mesh=r.GetComponent<MeshFilter>()?.sharedMesh;
                    if(mesh==null || !mesh.isReadable) return (BodyZ(r.bounds,true),BodyZ(r.bounds,false));
                    var vertices=mesh.vertices; float lo=float.PositiveInfinity, hi=float.NegativeInfinity;
                    foreach(int index in mesh.triangles)
                    { float z=body.InverseTransformPoint(r.transform.TransformPoint(vertices[index])).z; lo=Mathf.Min(lo,z); hi=Mathf.Max(hi,z); }
                    return lo<=hi ? (lo,hi) : (0f,0f);
                }
                var subframe=splitLoco.Find("s282a_subframe_left")?.GetComponent<Renderer>();
                float cabRear=subframe!=null?DrawnZ(subframe).min:0f;
                var lines=new List<string>();
                var roots=new[] {articulatedFrontRoot,articulatedMiddleRoot,articulatedRearRoot}.Where(t=>t!=null);
                foreach(var r in roots.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).Distinct())
                {
                    if(r is ParticleSystemRenderer || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var (min,max)=DrawnZ(r);
                    if(min<cabRear-.5f && lines.Count<40)
                        lines.Add($"  behind cab {min:0.00}..{max:0.00}: {Path(r.transform)} [{r.GetComponent<MeshFilter>()?.sharedMesh?.name}]");
                }
                foreach(var pair in new[] {frontFranklin, frontFranklin4444})
                    if(pair!=null) foreach(var part in pair)
                        if(part!=null && part.gameObject.activeInHierarchy)
                            foreach(var r in part.GetComponentsInChildren<Renderer>(true).Where(r=>r.transform.parent!=null && r.transform.parent.name=="cylinder"))
                                lines.Add($"  front cylinder {Path(r.transform)} active={r.gameObject.activeInHierarchy} enabled={r.enabled} z={BodyZ(r.bounds,true):0.00}..{BodyZ(r.bounds,false):0.00} lodGroups={GetComponentsInChildren<LODGroup>(true).Count(g=>g.GetLODs().Any(l=>l.renderers.Contains(r)))}");
                Main.Logger.Log($"Articulated render report (cab rear {cabRear:0.00} body z):\n"+string.Join("\n",lines));
            }
            catch(Exception ex){Main.Logger.Log("Articulated render report failed: "+ex.Message);}
        }

        private void SuspendArticulatedGeometry()
        {
            ReleaseArticulatedPilot();
            RestoreEngineSteering();
            engineRail = null;
            SuspendFranklinDriverPins();
            ReleaseMalletDriverPitch();
            // Rod retargeting saved the articulated LOD layout when it was bound;
            // undo it before that layout is restored, or it would be put back after.
            foreach (var drive in TriplexDrives()) DriveRetarget.Unbind(drive);
            if (articulatedPosition != null) articulatedPosition.constraintActive=false;
            if (articulatedAim != null) articulatedAim.constraintActive=false;
            if (articulatedRotation != null && articulatedOriginalAnimators != null)
                articulatedRotation.animatorSetups=articulatedOriginalAnimators;
            articulatedOriginalAnimators=null;
            restoreArticulatedBrakeRenderers?.Invoke(); restoreArticulatedBrakeRenderers=null;
            foreach (var entry in articulatedReaders) if(entry.reader!=null) entry.reader.enabled=entry.enabled;
            articulatedReaders.Clear();
            foreach (var entry in articulatedLods) if(entry.group!=null) {entry.group.SetLODs(entry.lods); entry.group.RecalculateBounds();}
            articulatedLods.Clear();
            for (int i=articulatedCoarseRenderers.Count-1;i>=0;i--)
                if(articulatedCoarseRenderers[i].renderer!=null) articulatedCoarseRenderers[i].renderer.enabled=articulatedCoarseRenderers[i].enabled;
            articulatedCoarseRenderers.Clear();
            foreach (var entry in articulatedPoweredAnchors)
            {
                if(entry.wheel!=null) entry.wheel.wheelTransform=entry.original;
                if(entry.generated!=null) {entry.generated.gameObject.SetActive(false); Object.Destroy(entry.generated.gameObject);}
            }
            articulatedPoweredAnchors.Clear();
            for(int i=articulatedMoved.Count-1;i>=0;i--) articulatedMoved[i].Restore();
            articulatedMoved.Clear();
            SetOilCupRayPassThrough(false);
            foreach (var asset in articulatedAssets) if(asset!=null) asset.gameObject.SetActive(false);
            SuspendMalletGeometry();
            if(articulatedRearL!=null) articulatedRearL.gameObject.SetActive(false);
            if(articulatedRearR!=null) articulatedRearR.gameObject.SetActive(false);
            if(articulatedFrontFrame!=null) {articulatedFrontFrame.gameObject.SetActive(false); articulatedFrontFrame.localPosition=Vector3.zero; articulatedFrontFrame.localRotation=Quaternion.identity;}
            if(articulatedFrontRoot!=null) {articulatedFrontRoot.localPosition=Vector3.zero; articulatedFrontRoot.localRotation=Quaternion.identity;}
            if(articulatedRearRoot!=null) articulatedRearRoot.gameObject.SetActive(false);
            if(articulatedPin!=null) articulatedPin.gameObject.SetActive(false);
        }

        private void DisposeArticulatedGeometry()
        {
            SuspendArticulatedGeometry();
            foreach(var mesh in articulatedMeshes) if(mesh!=null) Object.Destroy(mesh);
            articulatedMeshes.Clear();
        }

        private sealed class MovedEnginePart
        {
            private readonly Transform part,parent;
            private readonly Vector3 position,scale;
            private readonly Quaternion rotation;
            private readonly int sibling;
            internal MovedEnginePart(Transform part)
            {this.part=part;parent=part.parent;position=part.localPosition;rotation=part.localRotation;scale=part.localScale;sibling=part.GetSiblingIndex();}
            internal void Restore()
            {if(part==null)return;part.SetParent(parent,false);part.localPosition=position;part.localRotation=rotation;part.localScale=scale;part.SetSiblingIndex(sibling);}
        }
        private sealed class RendererState {internal Renderer renderer;internal bool enabled;}
        private sealed class ArticulatedLodState {internal LODGroup group;internal LOD[] lods;}
        private sealed class PoweredAnchorState {internal PoweredWheel wheel;internal Transform original,generated;}
        private sealed class EnabledReaderState {internal MonoBehaviour reader;internal bool enabled;}
    }

    // LMS provides whole rigid subframes, whereas the native Heavy Mallet/L74
    // already has separate engine-frame meshes. Clip only this missing visual
    // subdivision. The hidden joint cut is uncapped; collision remains native.
    internal static class ArticulatedFrameClipper
    {
        // How far a hinge may sit behind the native bar-frame end (z -1.67) before
        // the split is refused. 47, compact six-axle triplex: its second hinge is
        // 51 mm behind (runtime 1.23.0). 46, 2-10-10-2 without a body conversion:
        // 561 mm behind since 10bab5e put its front cylinders back at the stock face
        // (3.0.8.1 structural run, 20 Nov 2026); a lengthened body spans the pin.
        // Ids are literal so this class stays testable on its own.
        internal static float AllowedFrameEndGap(int id) => id == 47 ? .10f : id == 46 ? .60f : 0f;

        // A visual bar may finish just before a hinge. This does not move the
        // native articulation or create a synthetic length of chassis.
        internal static bool EndsJustAheadOfPin(Mesh source, Vector3 point, Vector3 normal, float maximumGap)
        {
            if(source == null || !source.isReadable || normal.sqrMagnitude < 1e-12f || maximumGap < 0f) return false;
            normal = normal.normalized;
            var vertices = source.vertices;
            if(vertices.Length == 0) return false;
            float nearest = float.PositiveInfinity;
            foreach(var vertex in vertices)
            {
                float distance = Vector3.Dot(vertex - point, normal);
                if(float.IsNaN(distance) || float.IsInfinity(distance) || distance < -1e-5f) return false;
                nearest = Math.Min(nearest, distance);
            }
            return nearest <= maximumGap;
        }

        private struct Vertex
        {
            internal Vector3 position, normal;
            internal Vector4 tangent;
            internal Color color;
            internal Vector4[] uv;
        }

        internal static Mesh Clip(Mesh source, Vector3 point, Vector3 normal, bool keepForward)
        {
            if(normal.sqrMagnitude<1e-12f)
                throw new ArgumentException("Articulation frame cut requires a non-zero plane normal.");
            normal=normal.normalized*(keepForward?1f:-1f);
            return Rewrite(source, (triangle, emit) => emit(ClipPolygon(triangle, point, normal)),
                keepForward ? " articulated front" : " articulated rear");
        }

        // Mid boiler bearing (James, 15 Dec 2026): short risers on the front engine's rails carry a
        // wear plate across the frame; the boiler's two legs (ThreeCylinderBodyCut.SlabQuads) come
        // down onto it. The plate runs across the frame through the gap between the two spring
        // units' inner ends, which reach SpringReach from their own axles (native y1.33..1.623 inboard).
        // It stays below the lifting arm supports (y1.493) that sit in that gap.
        internal const float BearingPlateBottom = 1.40f, BearingPlateTop = 1.44f, SpringReach = .713f;

        // Half the plate's length along the car: what the spring gap leaves, at most .05 m.
        internal static float BearingPlateHalf(float halfGap) => Math.Max(.02f, Math.Min(.05f, halfGap - SpringReach - .012f));

#if B99_TURBINE_TRIAL
        // The LMS bar frames are open at the pilot end. Terminate both inside
        // a closed transverse beam below the fixed centre box (bottom y .852).
        // Car metres, straight pose. The original rail section is y .649..915.
        // map: stock nose station to car z (BodyLengthLayout.MapZ; the Fat Fellow's nose is 2.03 m
        // forward and its footplate stretched), so the rails reach that engine's own pilot.
        internal static Mesh BoxFront(Mesh rail, Matrix4x4 toCar, bool addBeam, Func<float, float> map)
        {
            float shoulder = map(10.80f), seat = map(11.005f);
            var local = toCar.inverse;
            var forward = toCar.transpose.MultiplyVector(Vector3.forward).normalized;
            var start = local.MultiplyPoint3x4(Vector3.forward * shoulder);
            var end = local.MultiplyPoint3x4(Vector3.forward * seat);
            return Rewrite(rail, (triangle, emit) =>
            {
                emit(ClipPolygon(triangle, start, -forward));
                var tip = ClipPolygon(ClipPolygon(triangle, start, forward), end, -forward);
                for (int i = 0; i < tip.Count; i++)
                {
                    var v = tip[i];
                    var p = toCar.MultiplyPoint3x4(v.position);
                    // Drop the upper flange into the beam without lowering the bottom.
                    p.y -= .085f * Mathf.InverseLerp(shoulder, seat, p.z) *
                        Mathf.InverseLerp(.649f, .915f, p.y);
                    v.position = local.MultiplyPoint3x4(p);
                    tip[i] = v;
                }
                emit(tip);
                if (!addBeam) return;
                addBeam = false;
                // Reuse the rail material, UV channels and vertex colour.
                var centre = new Vector3(0f, .741f, map(11.025f));
                var x = Vector3.right * .615f;
                var y = Vector3.up * .099f;
                var z = Vector3.forward * .040f;
                void Face(Vector3 offset, Vector3 u, Vector3 v)
                {
                    var normal = toCar.transpose.MultiplyVector(offset).normalized;
                    var tangent = local.MultiplyVector(u).normalized;
                    bool mirrored = toCar.determinant < 0f;
                    Vertex Corner(Vector3 delta)
                    {
                        var vertex = triangle[0];
                        vertex.position = local.MultiplyPoint3x4(centre + offset + delta);
                        vertex.normal = normal;
                        vertex.tangent = new Vector4(tangent.x,tangent.y,tangent.z,mirrored ? -1f : 1f);
                        return vertex;
                    }
                    if (mirrored) v = -v;
                    emit(new[] { Corner(-u-v), Corner(u-v), Corner(u+v), Corner(-u+v) });
                }
                Face(x,y,z); Face(-x,-y,z);
                Face(y,z,x); Face(-y,-z,x);
                Face(z,x,y); Face(-z,-x,y);
            }, " closed front frame");
        }

        // Bake into the cached split rails, so LOD, paint, steering and disposal
        // follow the engine that owns each half. Pin stations run front to rear.
        internal static Mesh FitJoints(Mesh rail, Matrix4x4 toCar, float[] pins, int piece,
            float bearingZ, float bearingHalf, bool addHardware, bool donorOnly, bool lowPin)
        {
            var local = toCar.inverse;
            var forward = toCar.transpose.MultiplyVector(Vector3.forward).normalized;
            bool mirrored = toCar.determinant < 0f;
            bool tongue = piece < pins.Length, fork = piece > 0;
            var aft = local.MultiplyPoint3x4(Vector3.forward * (tongue ? pins[piece] + .115f : 0f));
            var fore = local.MultiplyPoint3x4(Vector3.forward * (fork ? pins[piece - 1] - .115f : 0f));
            return Rewrite(rail, (triangle, emit) =>
            {
                if (!donorOnly)
                {
                    IReadOnlyList<Vertex> section = triangle;
                    if (tongue) section = ClipPolygon(section, aft, forward);
                    if (fork && section.Count >= 3) section = ClipPolygon(section, fore, -forward);
                    emit(section);
                }
                if (!addHardware) return;
                addHardware = false;
                void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
                {
                    var normal = toCar.transpose.MultiplyVector(Vector3.Cross(b-a, c-a).normalized).normalized;
                    var t = local.MultiplyVector(b-a).normalized;
                    Vertex V(Vector3 p)
                    {
                        var v = triangle[0];
                        v.position = local.MultiplyPoint3x4(p);
                        v.normal = normal;
                        v.tangent = new Vector4(t.x, t.y, t.z, mirrored ? -1f : 1f);
                        return v;
                    }
                    emit(mirrored ? new[] { V(a), V(d), V(c), V(b) } : new[] { V(a), V(b), V(c), V(d) });
                }
                void Box(float x, float y, float z, float width, float height, float depth)
                {
                    var p = new Vector3(x,y,z);
                    var u = Vector3.right * (.5f * width);
                    var v = Vector3.up * (.5f * height);
                    var w = Vector3.forward * (.5f * depth);
                    void Pair(Vector3 a, Vector3 b, Vector3 c)
                    {
                        Face(p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c);
                        Face(p-a-b-c,p-a-b+c,p-a+b+c,p-a+b-c);
                    }
                    Pair(u,v,w); Pair(v,w,u); Pair(w,u,v);
                }
                void Boss(float y, float z, float radius, float height)
                {
                    var p = new Vector3(0f,y,z);
                    var h = Vector3.up * (.5f * height);
                    var a = Vector3.right * radius;
                    for (int i=1; i<=16; i++)
                    {
                        double angle = Math.PI * i / 8;
                        var b = new Vector3((float)Math.Cos(angle),0f,(float)Math.Sin(angle)) * radius;
                        Face(p+a-h,p+a+h,p+b+h,p+b-h);
                        Face(p+h,p+b+h,p+a+h,p+h);
                        Face(p-h,p+a-h,p+b-h,p-h);
                        a = b;
                    }
                }
                void Hinge(float z, bool isFork)
                {
                    float sign = isFork ? -1f : 1f;
                    // The duplex rear cylinder bridge occupies y .659..1.066.
                    float y = lowPin ? .475f : .78f;
                    float seat = z + sign * .145f;
                    Box(0f,y,seat,1.035f,.218f,.08f);
                    foreach (float side in new[] { -.506f,.506f })
                        Box(side,lowPin ? .644f : .782f,seat,.217f,lowPin ? .56f : .278f,.084f);
                    void Lug(float level)
                    {
                        Box(0f,level,z+sign*.071f,.184f,.062f,.144f);
                        // Recess the circular cheek slightly so its caps don't
                        // fight the flat tongue where the two surfaces overlap.
                        Boss(level,z,.092f,.060f);
                    }
                    if (isFork) { Lug(y-.074f); Lug(y+.074f); }
                    else
                    {
                        Lug(y);
                        Boss(y,z,.052f,.235f);
                        foreach (float dy in new[] { -.128f,.128f })
                            Boss(y+dy,z,.079f,.036f);
                    }
                }
                if (fork) Hinge(pins[piece-1],true);
                if (tongue) Hinge(pins[piece],false);
                // Six faces of a block whose x/y extents are fixed and whose z half-length runs from
                // bottom to top (a tapered pedestal when they differ); outward by Face's cross product.
                void Block(float x0, float x1, float y0, float y1, float bottomHalf, float topHalf)
                {
                    Vector3 C(int ix, int iy, int iz) => new Vector3(ix == 0 ? x0 : x1, iy == 0 ? y0 : y1,
                        bearingZ + (iz == 0 ? -1f : 1f) * (iy == 0 ? bottomHalf : topHalf));
                    Face(C(0,0,0),C(0,0,1),C(0,1,1),C(0,1,0)); Face(C(1,0,0),C(1,1,0),C(1,1,1),C(1,0,1));
                    Face(C(0,0,0),C(1,0,0),C(1,0,1),C(0,0,1)); Face(C(0,1,0),C(0,1,1),C(1,1,1),C(1,1,0));
                    Face(C(0,0,0),C(0,1,0),C(1,1,0),C(1,0,0)); Face(C(0,0,1),C(1,0,1),C(1,1,1),C(0,1,1));
                }
                if (piece != 0) return;
                // Leave a clear 520 mm centre passage for the swinging receiver. The cross bar
                // ties the rails and carries the spring hanger brackets beside it.
                Box(0f,.94f,bearingZ,.99f,.14f,.23f);
                // James, 15 Dec 2026: the old posts at |x|.32 rose through the inboard spring
                // hangers. Each side now has a short tapered riser on the frame rail in the channel
                // between the hangers (|x| <= .37) and the outer springs (|x| >= .52). In that band
                // the spring units only reach .064 m from their own axle. The wear plate runs across
                // both riser tops (BearingPlateBottom/Top). The boiler's legs rest on it. Its |x| .56
                // covers their sideways travel as the engine swings (about 6 cm at R100).
                foreach (float s in new[] { -1f,1f })
                    Block(Math.Min(s * .405f, s * .50f), Math.Max(s * .405f, s * .50f), .905f, BearingPlateBottom, .20f, bearingHalf);
                Block(-.56f, .56f, BearingPlateBottom, BearingPlateTop, bearingHalf, bearingHalf);
            }, " articulated bearings");
        }

        internal static Mesh SubdivideAtZ(Mesh source, IReadOnlyList<float> stations)
        {
            // Keep both sides, cutting before the radial deformation so long
            // native triangles follow the taper with matching UVs at the seams.
            return Rewrite(source, (triangle, emit) =>
            {
                IReadOnlyList<Vertex> polygon = triangle;
                foreach (float z in stations)
                {
                    bool behind = false, ahead = false;
                    foreach (var v in polygon)
                    {
                        behind |= v.position.z < z;
                        ahead |= v.position.z > z;
                    }
                    if (!behind || !ahead) continue;
                    var plane = Vector3.forward * z;
                    emit(ClipPolygon(polygon, plane, Vector3.back));
                    polygon = ClipPolygon(polygon, plane, Vector3.forward);
                }
                emit(polygon);
            }, " boiler taper stations");
        }

        internal static Mesh OpenBoardRisers(Mesh source, IReadOnlyList<Bounds> openings)
        {
            return Rewrite(source, (triangle, emit) => Cut(triangle, 0, emit), " turbine riser openings");

            // Pass each exterior strip on to the remaining openings. The part
            // inside all six planes is the only part discarded.
            void Cut(IReadOnlyList<Vertex> polygon, int opening, Action<IReadOnlyList<Vertex>> emit)
            {
                if (polygon.Count < 3) return;
                var bounds = new Bounds(polygon[0].position, Vector3.zero);
                for (int i = 1; i < polygon.Count; i++) bounds.Encapsulate(polygon[i].position);
                while (opening < openings.Count && !bounds.Intersects(openings[opening])) opening++;
                if (opening == openings.Count) { emit(polygon); return; }
                var box = openings[opening];
                foreach (var plane in new[] { (box.min, Vector3.right), (box.max, Vector3.left),
                    (box.min, Vector3.up), (box.max, Vector3.down), (box.min, Vector3.forward), (box.max, Vector3.back) })
                {
                    // A polygon coplanar with a box boundary belongs to the
                    // exterior once, so it cannot create doubled contact faces.
                    bool inside = false, outside = false;
                    foreach (var v in polygon)
                    {
                        float d = Vector3.Dot(v.position - plane.Item1, plane.Item2);
                        inside |= d > 0f; outside |= d < 0f;
                    }
                    if (!inside) { Cut(polygon, opening + 1, emit); return; }
                    if (!outside) continue;
                    Cut(ClipPolygon(polygon, plane.Item1, -plane.Item2), opening + 1, emit);
                    polygon = ClipPolygon(polygon, plane.Item1, plane.Item2);
                    if (polygon.Count < 3) return;
                }
            }
        }
#endif

        private static List<Vertex> ClipPolygon(IReadOnlyList<Vertex> input, Vector3 point, Vector3 normal)
        {
            var polygon = new List<Vertex>(input.Count + 1);
            for (int edge = 0; edge < input.Count; edge++)
            {
                var from = input[edge]; var to = input[(edge + 1) % input.Count];
                float fromDistance = Vector3.Dot(from.position - point, normal);
                float toDistance = Vector3.Dot(to.position - point, normal);
                bool fromInside = fromDistance >= 0f, toInside = toDistance >= 0f;
                if (fromInside) polygon.Add(from);
                if (fromInside != toInside)
                    polygon.Add(Interpolate(from, to, fromDistance / (fromDistance - toDistance)));
            }
            return polygon;
        }

        private static Mesh Rewrite(Mesh source, Action<Vertex[], Action<IReadOnlyList<Vertex>>> edit, string suffix)
        {
            if(source==null || !source.isReadable)
                throw new InvalidOperationException("Articulated S282 frame mesh is not CPU readable.");
            var positions=source.vertices; var normals=source.normals; var tangents=source.tangents; var colors=source.colors;
            bool hasNormals=normals.Length!=0, hasTangents=tangents.Length!=0, hasColors=colors.Length!=0;
            if((hasNormals&&normals.Length!=positions.Length)||(hasTangents&&tangents.Length!=positions.Length)||
                (hasColors&&colors.Length!=positions.Length)||source.blendShapeCount!=0||source.boneWeights.Length!=0)
                throw new InvalidOperationException("Unsupported articulated frame vertex attributes.");
            var channels=new List<Vector4>[8];
            var resultChannels=new List<Vector4>[8];
            for(int channel=0;channel<8;channel++)
            {
                channels[channel]=new List<Vector4>(); source.GetUVs(channel,channels[channel]);
                if(channels[channel].Count!=0&&channels[channel].Count!=positions.Length)
                    throw new InvalidOperationException("Articulated frame UV channel has an invalid vertex count.");
                if(channels[channel].Count!=0) resultChannels[channel]=new List<Vector4>();
            }
            var resultPositions=new List<Vector3>(); var resultNormals=new List<Vector3>();
            var resultTangents=new List<Vector4>(); var resultColors=new List<Color>();
            var triangles=new List<int>[source.subMeshCount];
            Vertex Read(int index)
            {
                if(index<0||index>=positions.Length) throw new InvalidOperationException("Articulated frame triangle index is invalid.");
                var vertex=new Vertex {position=positions[index],normal=hasNormals?normals[index]:Vector3.zero,
                    tangent=hasTangents?tangents[index]:Vector4.zero,color=hasColors?colors[index]:Color.white,uv=new Vector4[8]};
                for(int channel=0;channel<8;channel++)
                    if(channels[channel].Count!=0) vertex.uv[channel]=channels[channel][index];
                return vertex;
            }
            void Emit(Vertex vertex,List<int> indices)
            {
                indices.Add(resultPositions.Count); resultPositions.Add(vertex.position);
                if(hasNormals) resultNormals.Add(vertex.normal);
                if(hasTangents) resultTangents.Add(vertex.tangent);
                if(hasColors) resultColors.Add(vertex.color);
                for(int channel=0;channel<8;channel++)
                    if(resultChannels[channel]!=null) resultChannels[channel].Add(vertex.uv[channel]);
            }
            for(int submesh=0;submesh<source.subMeshCount;submesh++)
            {
                if(source.GetTopology(submesh)!=MeshTopology.Triangles)
                    throw new InvalidOperationException("Articulated frame submesh does not contain triangles.");
                var indices=source.GetTriangles(submesh); triangles[submesh]=new List<int>();
                if(indices.Length%3!=0) throw new InvalidOperationException("Articulated frame triangle data is incomplete.");
                var output = triangles[submesh];
                void EmitPolygon(IReadOnlyList<Vertex> polygon)
                {
                    for(int vertex=1;vertex+1<polygon.Count;vertex++)
                    {
                        var a=polygon[0];var b=polygon[vertex];var c=polygon[vertex+1];
                        if(Vector3.Cross(b.position-a.position,c.position-a.position).sqrMagnitude<=1e-12f) continue;
                        Emit(a,output);Emit(b,output);Emit(c,output);
                    }
                }
                Action<IReadOnlyList<Vertex>> emit = EmitPolygon;
                for(int i=0;i<indices.Length;i+=3)
                    edit(new[] { Read(indices[i]), Read(indices[i+1]), Read(indices[i+2]) }, emit);
            }
            var result=new Mesh {name=source.name + suffix};
            try
            {
                if(resultPositions.Count>65535) result.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                result.SetVertices(resultPositions);
                if(hasNormals) result.SetNormals(resultNormals);
                if(hasTangents) result.SetTangents(resultTangents);
                if(hasColors) result.SetColors(resultColors);
                for(int channel=0;channel<8;channel++)
                    if(resultChannels[channel]!=null) result.SetUVs(channel,resultChannels[channel]);
                result.subMeshCount=source.subMeshCount;
                for(int submesh=0;submesh<triangles.Length;submesh++) result.SetTriangles(triangles[submesh],submesh);
                if(!hasNormals && resultPositions.Count>0) result.RecalculateNormals();
                result.RecalculateBounds();
                return result;
            }
            catch {Object.Destroy(result);throw;}
        }

        private static Vertex Interpolate(Vertex from,Vertex to,float t)
        {
            var tangent=Vector4.LerpUnclamped(from.tangent,to.tangent,t);
            var direction=new Vector3(tangent.x,tangent.y,tangent.z).normalized;
            var result=new Vertex {position=Vector3.LerpUnclamped(from.position,to.position,t),
                normal=Vector3.LerpUnclamped(from.normal,to.normal,t).normalized,
                tangent=new Vector4(direction.x,direction.y,direction.z,tangent.w<0f?-1f:1f),
                color=Color.LerpUnclamped(from.color,to.color,t),uv=new Vector4[8]};
            for(int channel=0;channel<8;channel++) result.uv[channel]=Vector4.LerpUnclamped(from.uv[channel],to.uv[channel],t);
            return result;
        }
    }
}
#endif
