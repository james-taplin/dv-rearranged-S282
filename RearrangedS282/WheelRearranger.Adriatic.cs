#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Wheels;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 28 Dec 2026: the 2-6-4 Adriatic, proportioned from the BR Standard 4 and LMS
        // Fairburn 2-6-4s: 5 ft 8 in drivers equally spaced over about 15 ft, the main rod on the
        // middle axle, and matching spoked carrying wheels. Cylinders keep the native position.
        // Car z: drivers 7.85 / 5.60 / 3.35, cylinders 8.80..10.22, lead axle 10.725.
        internal const float AdriaticDriverRadiusM = .8636f;
        internal const float AdriaticMainDriverZ = 5.60f;
        internal const float AdriaticCarryingRadiusM = .423f;
        // Midway between the cylinders' front face (z10.22) and the pilot cross-member (z11.23).
        internal const float AdriaticLeadZ = 10.725f;
        // .40 m from the rear driver's tread to the first trailing wheel's tread.
        internal const float AdriaticTrailingFrontZ = 1.66f, AdriaticTrailingRearZ = -.09f;
        // 2-6-4T: the same drive .35 m further back, with its truck under the bunker.
        internal const float TankMainDriverZ = 5.25f;
        internal const float TankTrailingFrontZ = 1.20f, TankTrailingRearZ = -1.50f;
        // The expansion link stands this far ahead of the cylinder side's own shift, which
        // shares the shortened span between the eccentric and radius rods.
        internal const float AdriaticLinkForwardM = .55f;
        internal const float NativeSpokedWheelRadiusM = .575f;

        private void ApplyAdriaticGeometry(int id)
        {
            if (id != (int)WheelArrangementType.s264 && id != (int)WheelArrangementType.s264T) return;
            float scale = AdriaticDriverRadiusM / ScotchNativeTreadRadiusM;
            bool tank = id == (int)WheelArrangementType.s264T;
            float z = (tank ? TankMainDriverZ : AdriaticMainDriverZ) - scale * thirdRightDriveWheel.localPosition.z;
            ScaleSixCoupledDrive(scale, z - driveR.localPosition.z);
            setWheelRadius(AdriaticDriverRadiusM);
            // Native air plumbing, with the reservoirs on the running board clear of the drivers.
            RestoreStockCylinderFittings();
            RaiseReservoirsOntoBoard();
            ApplyAdriaticCarryingWheels(tank);
        }

        // ApplyDriverLayout moves these parts from their native-size places. Put each on the
        // enlarged drive at its own displayed driver instead.
        private void SeatAdriaticDriverFittings(int id)
        {
            if (id != (int)WheelArrangementType.s264 && id != (int)WheelArrangementType.s264T) return;
            var axis = transform.TransformVector(Vector3.forward);
            foreach (var part in prairieDriverFittings)
            {
                int driver = part.Transform.name[part.Transform.name.Length - 1] - '0';
                if (!activeDriverLayout.Drivers.Contains(driver)) continue;
                part.Apply(driveR);
                part.Transform.position += axis * activeDriverLayout.DriverOffsetM(driver);
            }
        }

        private void ApplyAdriaticCarryingWheels(bool tank)
        {
            DressSpokedCarryingAxle(firstFrontAxle, AdriaticLeadZ);
            DressSpokedCarryingAxle(secondRearAxle, tank ? TankTrailingFrontZ : AdriaticTrailingFrontZ);
            DressSpokedCarryingAxle(thirdRearAxle, tank ? TankTrailingRearZ : AdriaticTrailingRearZ);
            // Spun at their own radius in UpdateMethod; GeometryState restores the native arrays.
            foreach (var rotater in transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>())
                rotater.transformsToRotate = rotater.transformsToRotate
                    .Where(t => t != firstFrontAxle && t != secondRearAxle && t != thirdRearAxle).ToArray();

            float size = AdriaticCarryingRadiusM / .355f;
            foreach (var support in new[] { firstFrontAxleSupport, firstFrontAxleSupportLOD })
            {
                var position = support.localPosition;
                position.y += AdriaticCarryingRadiusM - .36f;
                position.z = AdriaticLeadZ;
                support.localPosition = position;
                support.localScale = Vector3.Scale(support.localScale, new Vector3(1f, size, size));
            }
            // One two-axle truck frame carries the pair, as on the prototypes.
            secondRearAxleSupport.gameObject.SetActive(false);
            AddLittleBoyTruckFrame(rearBogie, secondRearAxle, thirdRearAxle);
        }

        // The native spoked trailing wheel, drawn on a small carrying axle at this layout's size.
        private void DressSpokedCarryingAxle(Transform axle, float carZ)
        {
            var hidden = new List<GameObject>();
            foreach (Transform child in axle)
                if (child.gameObject.activeSelf && child.GetComponentInChildren<Renderer>(true) != null) hidden.Add(child.gameObject);
            int drawn = 0;
            foreach (Transform child in firstRearAxle)
            {
                // The clone is outside the native LOD group, so only the detailed wheel may be drawn.
                if (child.GetComponentInChildren<Renderer>(true) == null || child.name.EndsWith("LOD1", StringComparison.Ordinal)) continue;
                var clone = Instantiate(child.gameObject, axle, false);
                inspectionOwned.Add(clone);
                clone.name = child.name + " [Rearranged spoked carrying wheel]";
                clone.SetActive(true);
                drawn++;
            }
            if (drawn == 0) throw new InvalidOperationException("The native S282 spoked trailing wheel is unavailable.");
            foreach (var part in hidden)
            {
                part.SetActive(false);
                inspectionRestore.Add(() => { if (part != null) part.SetActive(true); });
            }
            float k = AdriaticCarryingRadiusM / NativeSpokedWheelRadiusM;
            axle.localScale = new Vector3(1f, k, k);
            var point = axle.parent.InverseTransformPoint(transform.TransformPoint(new Vector3(0f, AdriaticCarryingRadiusM, carZ)));
            axle.localPosition = new Vector3(0f, point.y, point.z);
        }

        private void SpinAdriaticCarryingWheels()
        {
            SpinWheel(firstFrontAxle, AdriaticCarryingRadiusM);
            SpinWheel(secondRearAxle, AdriaticCarryingRadiusM);
            SpinWheel(thirdRearAxle, AdriaticCarryingRadiusM);
        }
    }
}
#endif
