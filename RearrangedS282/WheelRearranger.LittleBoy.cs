#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // The 4-6-6-4 shares the 2-6-6-2's measured 3+3 native engines and
        // articulation pin. Keep the complete native setup and its lifetime;
        // only the carrying trucks differ.
        // James, 19 Nov 2026: the four-wheel leading truck (axles z9.45/10.75) sat
        // under the front cylinders (z9.157..10.22) with the first driver hard
        // against them. Both engines, the pin and the trailing truck move back
        // together by this much (body Delta grows by the same amount so the cab
        // gap is unchanged), leaving the truck wheel clear of the cylinders (rear axle .41 m ahead of their front face).
        internal const float LittleBoyEngineBackM = 1.2f;
        // James, 20 Nov 2026: 1.2 m drivers (.6 m radius), smaller than the 2-6-6-2's .75. The
        // front cylinder face stays put (FrontOffset keeps cylinderFront - LittleBoyEngineBackM), so the
        // lead truck keeps its .43 m to the cylinders; the engines shorten behind it, and Delta[50]
        // puts the cab front midway between the two trailing axles.
        internal const float LittleBoyDriverScale = .8426f;

        private void ApplyLittleBoyGeometry()
        {
            ApplyMalletGeometry(LittleBoyEngineBackM, LittleBoyDriverScale);
            ApplyArticulatedFourWheelTrucks(mallet.TrailingZ);
        }

        private void ApplyArticulatedFourWheelTrucks(float trailingZ, float leadAdvance = 0f)
        {
            ShowFourLeadingWheels();
            ShowFourTrailingWheelsFor10Coupled();
            Vector3 leadShift = Vector3.forward * leadAdvance;
            firstFrontAxle.localPosition += leadShift;
            secondFrontAxle.localPosition += leadShift;

            // Put the leading trailing axle at the measured Mallet clearance,
            // while retaining the working four-wheel truck's axle spacing and
            // moving its native support with the entire truck.
            float target = rearBogie.InverseTransformPoint(
                MalletBody.TransformPoint(new Vector3(0f, 0f, trailingZ))).z;
            float shift = target - secondRearAxle.localPosition.z;
            Vector3 delta = Vector3.forward * shift;
            secondRearAxle.localPosition += delta;
            thirdRearAxle.localPosition += delta;
            secondRearAxleSupport.localPosition += delta;

            // James, 22 Nov 2026: the lead and trailing trucks become the 6-8-6's proper two-axle
            // bogies: the native tender bogie frame, scaled to each axle pair's wheelbase and wheel
            // radius and centred between them, in place of the pony-style supports. Frames are owned like the Easy
            // Rider's (removed by SuspendEasyRiderGeometry on every switch).
            foreach (var support in new[] { firstFrontAxleSupport, firstFrontAxleSupportLOD, secondFrontAxleSupport,
                secondFrontAxleSupportLOD, secondRearAxleSupport })
                support.gameObject.SetActive(false);
            AddLittleBoyTruckFrame(frontBogie, firstFrontAxle, secondFrontAxle);
            AddLittleBoyTruckFrame(rearBogie, secondRearAxle, thirdRearAxle);
        }

        // James, 1 Dec 2026 (per-arrangement option, TrailingBogieFrameOptions): an x-x-4's
        // four-wheel trailing truck can take this same frame.
        // Presentation only, after every geometry pass has placed the trailing axles: the
        // Little Boy's frame (native tender bogie frame scaled to the axle pair) replaces the
        // pony-style support. Owned by inspectionOwned, so every switch removes it.
        private void ApplyTrailingBogieFrame(int id)
        {
            if(!secondRearAxle.gameObject.activeInHierarchy||!thirdRearAxle.gameObject.activeInHierarchy)
            {Main.Logger.Warning($"Two-axle trailing bogie frame skipped for {WheelArrangement.WheelArrangementNames[id]}: no active four-wheel trailing truck.");return;}
            secondRearAxleSupport.gameObject.SetActive(false);
            AddLittleBoyTruckFrame(rearBogie,secondRearAxle,thirdRearAxle);
            Main.Logger.Log($"Two-axle trailing bogie frame on {WheelArrangement.WheelArrangementNames[id]}.");
        }

        private void AddLittleBoyTruckFrame(Transform bogie, Transform a, Transform b)
        {
            float half = System.Math.Abs(a.localPosition.z - b.localPosition.z) * .5f;
            var frame = AddInspectionTruckFrame(bogie, half, a.localPosition.y, (a.localPosition.z + b.localPosition.z) * .5f);
            var truck = new CarryingTruck(frame, a, b);
            if (bogie == frontBogie) frontTruck = truck;
            else rearTruck = truck;
        }
    }
}
#endif
