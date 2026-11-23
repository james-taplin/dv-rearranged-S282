#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using DV.Wheels;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        internal const float InspectionDriverSetbackM = 2.36f;
        internal const float InspectionFrontHalfWheelbaseM = .69f;
        internal const float InspectionRearHalfWheelbaseM = .45f;
        internal const float InspectionPonyRadiusM = .31f, InspectionSmallRadiusM = .355f;
        internal const float InspectionLeadZ = 10.8f, InspectionTailZ = -2.45f;
        internal const float InspectionGuideRearZ = 7.50f;

        private readonly List<GameObject> inspectionOwned = new List<GameObject>();
        private readonly List<Action> inspectionRestore = new List<Action>();
        private bool inspectionDriveBound;
        private Transform inspectionLeadPin, inspectionTailPin;
        private const float InspectionLeadLinkM = 1.30f, InspectionTailLinkM = -1.16f;

        private void ApplyEasyRiderGeometry()
        {
            var move = Vector3.back * InspectionDriverSetbackM;
            var world = transform.TransformVector(move);
            foreach (var drive in new[] { driveL, driveR }) drive.position += world;
            foreach (var fitting in prairieDriverFittings) fitting.Transform.position += world;
            foreach (var spark in new[] { spark1L, spark1R, spark2L, spark2R, spark3L, spark3R, spark4L, spark4R })
                spark.position += world;

            if (!ArrangementSettings.show8CoupledValveGear) HideValveGear();
            inspectionDriveBound = true;
            foreach (var drive in new[] { driveL, driveR })
                DriveRetarget.BindCylinderFrame(drive, drive.worldToLocalMatrix * StockCylinderFrame(drive),
                    transform, 0f, MeshFinder.Instance.ReadableRetargetMesh, DriveRetarget.StockGuideWalschaertsRole);
            // Keep the native front guide end at the cylinder. The carrying
            // bogie's aft wheel needs clearance behind the shortened plate.
            foreach (var guide in NativeCrossheadGuides())
            {
                var mesh = guide.GetComponent<MeshFilter>()?.sharedMesh;
                if (!DrawnMesh.TryZRange(mesh, out float min, out float max)) continue;
                var end = new Vector3(0f, 0f, max);
                float rear = transform.InverseTransformPoint(guide.TransformPoint(new Vector3(0f, 0f, min))).z;
                float front = transform.InverseTransformPoint(guide.TransformPoint(end)).z;
                var point = guide.TransformPoint(end);
                var scale = guide.localScale;
                scale.z *= (front - InspectionGuideRearZ) / (front - rear);
                guide.localScale = scale;
                guide.position += point - guide.TransformPoint(end);
            }

            var axles = new[] { driveAxle1, driveAxle2, driveAxle3, driveAxle4 };
            var wheels = new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel, fourthRightDriveWheel };
            for (int i = 0; i < axles.Length; i++) AlignAdditionalAxle(axles[i], wheels[i]);

            TruckWheel(firstFrontAxle, InspectionFrontHalfWheelbaseM, InspectionPonyRadiusM);
            TruckWheel(secondFrontAxle, -InspectionFrontHalfWheelbaseM, InspectionPonyRadiusM);
            TruckWheel(secondRearAxle, InspectionRearHalfWheelbaseM, InspectionSmallRadiusM);
            TruckWheel(thirdRearAxle, -InspectionRearHalfWheelbaseM, InspectionSmallRadiusM);
            AddInspectionTruckFrame(frontBogie, InspectionFrontHalfWheelbaseM, InspectionPonyRadiusM);
            AddInspectionTruckFrame(rearBogie, InspectionRearHalfWheelbaseM, InspectionSmallRadiusM);

            var lead = AddInspectionSingle(frontBogie, InspectionLeadZ, EasyRiderBogiePlacement.FrontPivotZ, InspectionLeadLinkM, out inspectionLeadPin);
            var tail = AddInspectionSingle(rearBogie, InspectionTailZ, EasyRiderBogiePlacement.RearPivotZ, InspectionTailLinkM, out inspectionTailPin);
            foreach (var rotater in transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>())
                if (rotater.wheelRadius == InspectionSmallRadiusM)
                    rotater.transformsToRotate = rotater.transformsToRotate.Where(t => t != firstFrontAxle && t != secondFrontAxle)
                        .Concat(new[] { lead, tail }).ToArray();

            var housing = BodyLengthLayout.Resolve(transform, "[colliders]/[bogies]");
            var capsules = housing != null ? housing.GetComponents<CapsuleCollider>()
                .OrderBy(c => transform.InverseTransformPoint(c.transform.TransformPoint(c.center)).z).ToArray() : Array.Empty<CapsuleCollider>();
            if (capsules.Length != 2) throw new InvalidOperationException("The two native Easy Rider bogie capsules are unavailable.");
            PlaceInspectionCapsule(capsules[0], EasyRiderBogiePlacement.RearPivotZ, InspectionSmallRadiusM);
            PlaceInspectionCapsule(capsules[1], EasyRiderBogiePlacement.FrontPivotZ, InspectionPonyRadiusM);
        }

        private static void TruckWheel(Transform wheel, float z, float radius)
        {
            float scale = radius / InspectionSmallRadiusM;
            wheel.localPosition = new Vector3(0f, radius, z);
            wheel.localScale = new Vector3(1f, scale, scale);
            wheel.gameObject.SetActive(true);
        }

        private void AddInspectionTruckFrame(Transform bogie, float halfWheelbase, float radius, float centreZ = 0f)
        {
            if (!Globals.G.Types.TryGetLivery("LocoS282B", out var tender) || tender.prefab == null)
                throw new InvalidOperationException("The native S282 tender bogie frame is unavailable.");
            var frame = tender.prefab.transform.Find("BogieF/bogie_car/bogie2/bogie2_LOD0");
            if (frame == null) throw new InvalidOperationException("The native two-axle bogie frame is unavailable.");
            var clone = Instantiate(frame, bogie, false);
            inspectionOwned.Add(clone.gameObject);
            clone.name = "[Rearranged Easy Rider bogie frame]";
            clone.localScale = new Vector3(1f, radius / .456f, halfWheelbase / .995f);
            // Centred between its axle pair (bogie-local z); the Easy Rider's sits on the pivot.
            clone.localPosition += Vector3.forward * centreZ;
            clone.gameObject.SetActive(true);
        }

        private Transform AddInspectionSingle(Transform bogie, float axleZ, float bogieZ, float link, out Transform pivot)
        {
            // Native rolling audio counts this axle at its neutral bogie offset.
            // The spinning wheel and hanger live on the separate body-mounted pin.
            var axle = new GameObject("[axle] Easy Rider single");
            inspectionOwned.Add(axle);
            axle.transform.SetParent(bogie, false);
            axle.transform.localPosition = new Vector3(0f, InspectionSmallRadiusM, axleZ - bogieZ);
            var pin = new GameObject("[Rearranged Easy Rider swing pin]");
            inspectionOwned.Add(pin);
            pivot = pin.transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(0f, 0f, axleZ - link);
            var wheel = Instantiate(firstFrontAxle, pivot, false);
            TruckWheel(wheel, link, InspectionSmallRadiusM);
            var hanger = Instantiate(firstFrontAxleSupport, pivot, false);
            hanger.localPosition = new Vector3(0f, .38f, link - .01f);
            hanger.gameObject.SetActive(true);
            return wheel;
        }

        private void PlaceInspectionCapsule(CapsuleCollider capsule, float pivotZ, float radius)
        {
            var centre = capsule.center;
            float oldRadius = capsule.radius, height = capsule.height;
            inspectionRestore.Add(() => { if (capsule != null) { capsule.center = centre; capsule.radius = oldRadius; capsule.height = height; } });
            capsule.center = capsule.transform.InverseTransformPoint(transform.TransformPoint(new Vector3(0f, radius, pivotZ)));
            capsule.radius = radius;
            capsule.height = 2.13f;
        }

        private void LateUpdate()
        {
            if (loco == null || loco.derailed) return;
            if (inspectionLeadPin != null)
            {
                SteerInspectionSingle(inspectionLeadPin, loco.FrontBogie, InspectionLeadLinkM);
                SteerInspectionSingle(inspectionTailPin, loco.RearBogie, InspectionTailLinkM);
                SpinLeadingWheels(InspectionPonyRadiusM);
            }
            else if (CentresFourCoupledCylinders((int)currentWA)) SpinLeadingWheels(FourCoupledLeadRollingRadiusM);
            else if (UsesSmallerPacificHudsonLeadWheels((int)currentWA)) SpinLeadingWheels(PacificHudsonLeadRollingRadiusM);
        }

        private void SpinLeadingWheels(float radius)
        {
            float slide = loco.adhesionController?.wheelSlide ?? 0f;
            float spin = loco.GetForwardSpeed() * (1f - Mathf.Clamp01(slide)) * Mathf.Rad2Deg * Time.deltaTime / radius;
            var rotation = Quaternion.AngleAxis(spin, Vector3.right);
            firstFrontAxle.localRotation *= rotation;
            secondFrontAxle.localRotation *= rotation;
        }

        private void SteerInspectionSingle(Transform pin, Bogie reference, float link)
        {
            var neutral = transform.TransformPoint(pin.localPosition + Vector3.forward * link);
            if (EasyRiderBogiePlacement.Project(reference, neutral, transform.up, out _, out _, out var rail) == float.PositiveInfinity) return;
            float correction = transform.InverseTransformVector(rail - neutral).x;
            float angle = Mathf.Asin(Mathf.Clamp(correction / link, -.342f, .342f)) * Mathf.Rad2Deg;
            pin.localRotation = Quaternion.AngleAxis(angle, Vector3.up);
        }

        private void SuspendEasyRiderGeometry()
        {
            if (inspectionDriveBound)
            {
                DriveRetarget.Unbind(driveR);
                DriveRetarget.Unbind(driveL);
                inspectionDriveBound = false;
            }
            for (int i = inspectionRestore.Count - 1; i >= 0; i--) inspectionRestore[i]();
            inspectionRestore.Clear();
            foreach (var root in inspectionOwned)
            {
                if (root == null) continue;
                explosionMaterials?.Forget(root.GetComponentsInChildren<Renderer>(true));
                root.SetActive(false);
                Destroy(root);
            }
            inspectionOwned.Clear();
            inspectionLeadPin = inspectionTailPin = null;
        }
    }
}
#endif
