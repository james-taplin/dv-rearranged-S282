#if B99_ALL_STANDARD
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 20 Nov 2026: the high-speed 2-8-0 / 2-8-2 / 2-8-4 drivers are 15% bigger than the
        // 1.11 scale (1.58 m) that the air tanks forced: 1.2765, 1.82 m. The tank sits above drivers
        // 1 and 2 (z6.94..8.95), so the whole driver group goes back HighSpeedSetbackM while the
        // cylinders keep their place (the ExpressSetback translation, then a cylinder advance of the
        // same amount on longer rods). evidence/wheel-clearance-tests/measure.py on the native tank
        // and wheel meshes: gap -0.22 m with the group held, 0.05 m at 1.75 m back (accepted floor .02).
        // The trailing truck follows the rear driver's edge: setback plus the bigger wheels' own
        // shift of that edge (BodyPhysicsProfile.Delta grows by HighSpeedTrailingSetbackM).
        internal const float HighSpeedDriverScale = 1.2765f;
        internal const float HighSpeedSetbackM = 1.75f;
        internal const float HighSpeedTrailingSetbackM = 2.669f;

        internal static bool IsHighSpeed(int id) => id == (int)WheelArrangementType.s280Big ||
            id == (int)WheelArrangementType.s282Big || id == (int)WheelArrangementType.s284Big;

        // Runs after ApplyLargeDriverClearance (scale 1.11 holding the front driver): rescales the
        // native mechanism from there to HighSpeedDriverScale, still holding the front driver.
        private void ApplyHighSpeedDriverScale(int id, float radius)
        {
            if (!IsHighSpeed(id)) return;
            float oldScale = driveR.localScale.z;
            float ratio = HighSpeedDriverScale / oldScale;
            float anchor = firstRightDriveWheel.localPosition.z;
            var wheels = new[] { firstRightDriveWheel, secondRightDriveWheel, thirdRightDriveWheel, fourthRightDriveWheel };
            var wheelBefore = wheels.Select(w => w.position).ToArray();
            var before = driveR.worldToLocalMatrix;
            foreach (var drive in new[] { driveL, driveR })
            {
                drive.localPosition += Vector3.forward * ((oldScale - HighSpeedDriverScale) * anchor);
                drive.localScale = new Vector3(drive.localScale.x, drive.localScale.y * ratio, HighSpeedDriverScale);
            }
            var sparkMap = driveR.localToWorldMatrix * before;
            foreach (var spark in new[] { spark1L, spark1R, spark2L, spark2R, spark3L, spark3R, spark4L, spark4R })
                if (spark != null) spark.position = sparkMap.MultiplyPoint3x4(spark.position);
            // Calipers hang off the frame, not the drive: carry each with its wheel.
            var calipers = new[] { new[] { leftFirstBrakeCaliper, rightFirstBrakeCaliper }, new[] { leftSecondBrakeCaliper, rightSecondBrakeCaliper },
                new[] { leftThirdBrakeCaliper, rightThirdBrakeCaliper }, new[] { leftFourthBrakeCaliper, rightFourthBrakeCaliper } };
            for (int i = 0; i < 4; i++)
                foreach (var caliper in calipers[i]) if (caliper != null) caliper.position += wheels[i].position - wheelBefore[i];
            setWheelRadius(radius * ratio);
            Main.Logger.Log("High-speed drivers: " + WheelArrangement.WheelArrangementNames[id] + "; driver diameter " +
                (2f * radius * ratio).ToString("F3") + " m; native mechanism scale " + HighSpeedDriverScale.ToString("F4") +
                "; front driver held, then set back " + HighSpeedSetbackM.ToString("F2") + " m.");
        }
    }
}
#endif
