#if B99_ALL_STANDARD
using System.Linq;
using DV.Wheels;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // These six-coupled layouts scale the native mechanism about the drive group, which
        // carried the cylinders .43-.56 m forward of the native face (rear face z8.84) and left the lead truck's
        // axles tight on them. Draw the cylinder side (cylinders, guides, crossheads, valve gear) back at the
        // native position and shorten the main and radius rods to suit; the drivers do not move.
        internal static bool UsesNativeCylinders(int id) => id == (int)WheelArrangementType.s460 || id == (int)WheelArrangementType.s462 ||
            id == (int)WheelArrangementType.s464 || id == (int)WheelArrangementType.s462Scotch || id == (int)WheelArrangementType.s462Alternate ||
            (id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T);

        // Hudson only: the main rod's wheel end moves back to the rearmost (last driven) axle.
        internal static bool MainRodOnLastAxle(int id) => id == (int)WheelArrangementType.s464;
        internal const float HudsonDriverSizeFactor = 1.07f;

        internal const float FourCoupledLeadWheelScaleFactor = .93f;
        private const float FourCoupledLeadRollingRadiusM = .44375f * FourCoupledLeadWheelScaleFactor;
        // James, 23 Nov 2026 (2-12-0 and 2-12-2): cylinders 10 cm forward on longer rods; drivers and lead axle stay. The cylinder
        // frame carries the casings, guides, crossheads, cocks, dry pipes and outlets; the guide's rear plate is held (guideAdvanceM).
        internal const float TwelveSmallCylinderAdvanceM = .10f;
        internal static bool UsesTwelveSmallCylinderAdvance(int id) => id == (int)WheelArrangementType.s2120 || id == (int)WheelArrangementType.s2122;

        private void ApplyTwelveSmallCylinderAdvance(int id)
        {
            if (!UsesTwelveSmallCylinderAdvance(id)) return;
            guideAdvanceM = TwelveSmallCylinderAdvanceM;
            foreach (var drive in new[] { driveL, driveR })
            {
                float scale = drive.TransformVector(Vector3.forward).magnitude;
                DriveRetarget.Bind(drive, TwelveSmallCylinderAdvanceM / scale, DriveRetarget.NativeWalschaertsRole, transform);
                Move4144CrossheadCup(drive, transform.TransformVector(Vector3.forward * TwelveSmallCylinderAdvanceM));
            }
        }

        // James, 23 Nov 2026 (4-8-0 Twelve-Wheeler, 4-8-2 Mountain): the bogie's lead wheels are 69 cm tread diameter
        // (the proper 4-wheel bogie's native-scaled wheel is .44375 m radius).
        internal const float EightCoupledLeadWheelScaleFactor = .345f / .44375f;
        private const float EightCoupledLeadRollingRadiusM = .345f;
        private static bool UsesSmallerEightCoupledLeadWheels(int id) => id == (int)WheelArrangementType.s480 || id == (int)WheelArrangementType.s482;
        private const float NorthernLeadRollingRadiusM = .31f;

        // James, 23 Nov 2026 (all three high-speed arrangements): the pony wheel is 65 cm tread diameter and sits midway between the
        // cylinders' front face (z10.526) and the cowcatcher's rear cross-member (z11.23, LMS pilot frame, lowest vertices): z10.878,
        // James, 27 Nov 2026: move all three high-speed pony axles and supports back 15 cm
        // from that placement, to z10.728 (.178 m forward of the stock pony).
        internal const float HighSpeedLeadWheelScaleFactor = .325f / .355f;
        internal const float HighSpeedLeadForwardM = .178f;
        private const float HighSpeedLeadRollingRadiusM = .325f;

        private void ApplyHighSpeedLead(int id)
        {
            if (!IsHighSpeed(id)) return;
            ResizeLeadingWheels(HighSpeedLeadWheelScaleFactor);
            foreach (var part in new[] { firstFrontAxle, firstFrontAxleSupport, firstFrontAxleSupportLOD })
                part.localPosition += Vector3.forward * HighSpeedLeadForwardM;
        }

        internal const float SixCoupledLeadWheelScale = .98f;
        // James, 23 Nov 2026: the 4-4-4-4's two lead wheels are 65 cm tread diameter (native small wheel .355 m radius; 69 cm until James's 23 Nov 2026 follow-up).
        internal const float FourFourFourFourLeadWheelScaleFactor = .31f / .355f;
        private const float FourFourFourFourLeadRollingRadiusM = .31f;
        private const float SixCoupledLeadRollingRadiusM = .355f * SixCoupledLeadWheelScale;
        // Midpoint of the drawn native casing (LOD0 Z8.802825..10.220049).
        // Full casing normalization retains this length about the rear datum.
        internal const float NativeCasingMidpointZ = 9.511437f;

        private static bool CentresFourCoupledCylinders(int id) => id == (int)WheelArrangementType.s440 ||
            id == (int)WheelArrangementType.s442 || id == (int)WheelArrangementType.s444;

        private static bool UsesSmallerSixCoupledLeadWheels(int id) => id == (int)WheelArrangementType.s460 ||
            id == (int)WheelArrangementType.s462 || id == (int)WheelArrangementType.s464 || id == (int)WheelArrangementType.s462Alternate;

        private float CentreFourCoupledCylinders(int id)
        {
            if (!CentresFourCoupledCylinders(id)) return 0f;
            float axleMidpoint = transform.InverseTransformPoint((firstFrontAxle.position + secondFrontAxle.position) * .5f).z;
            float face = CylinderCasingShape.NativeRearFaceZ;
            float mappedFace = transform.InverseTransformPoint(driveR.TransformPoint(Vector3.forward * face)).z;
            float advance = axleMidpoint - (mappedFace + NativeCasingMidpointZ - face);
            guideAdvanceM = advance;
            ResizeLeadingWheels(FourCoupledLeadWheelScaleFactor);
            return advance;
        }

        private void ResizeLeadingWheels(float scaleFactor)
        {
            foreach (var axle in new[] { firstFrontAxle, secondFrontAxle })
            {
                axle.localScale = Vector3.Scale(axle.localScale, new Vector3(1f, scaleFactor, scaleFactor));
                var position = axle.localPosition;
                position.y *= scaleFactor;
                axle.localPosition = position;
            }
            // The native rotater also serves carrying wheels that keep their
            // previous radius. GeometryState restores its array on a switch.
            foreach (var rotater in transform.Find("[wheel rotation]").GetComponents<WheelRotationViaCode>())
                rotater.transformsToRotate = rotater.transformsToRotate.Where(t => t != firstFrontAxle && t != secondFrontAxle).ToArray();
        }

        // Metres (world, along the loco) from the scaled mapping of the native cylinder face back to the native face.
        // Read before any driver-group spacing, from the drive group as the layout left it.
        private float NativeCylinderSideShiftM(int id)
        {
            if (!UsesNativeCylinders(id)) return 0f;
            float face = CylinderCasingShape.NativeRearFaceZ;
            return face - (driveR.localPosition.z + driveR.localScale.z * face);
        }

        private void ApplyNativeCylinders(int id)
        {
            // James, 3 Dec 2026 (3.1.2): the DriverLayout guard (21 Nov) was meant for layouts that never use native
            // cylinders; once the 4-6-0 joined DriverLayout (23 Nov, rear driver .5 m back) it silently lost its native
            // cylinders and drew the scaled casings .43-.56 m forward. DriverLayout keeps the native main axle and
            // crosshead motion, so the cylinder-side shift and rod retarget apply to it exactly as on the 4-6-2.
            if (!UsesNativeCylinders(id)) return;
            float shift = NativeCylinderSideShiftM(id);
            // Retract the cylinder end of the guide while holding its rear plate.
            if (id == (int)WheelArrangementType.s460) guideAdvanceM = shift;
            if (MainRodOnLastAxle(id))
            {
                ApplyHudsonDrivers(shift);
                return;
            }
            foreach (var drive in new[] { driveL, driveR })
            {
                float scale = drive.TransformVector(Vector3.forward).magnitude;
                if ((id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T))
                    DriveRetarget.BindSplitLink(drive, shift / scale, (shift + AdriaticLinkForwardM) / scale, transform, MeshFinder.Instance.ReadableRetargetMesh);
                else DriveRetarget.Bind(drive, shift / scale, DriveRetarget.NativeWalschaertsRole, transform);
                Move4144CrossheadCup(drive, transform.TransformVector(Vector3.forward * shift));
            }
            Main.Logger.Log("Native cylinders: " + WheelArrangement.WheelArrangementNames[id] + "; cylinder side " + shift.ToString("F3") +
                " m (native face z" + CylinderCasingShape.NativeRearFaceZ.ToString("F2") + "); drivers unchanged.");
        }

        private void ApplyHudsonDrivers(float cylinderShiftM)
        {
            var drives = new[] { driveL, driveR };
            var cylinderFrames = new Matrix4x4[drives.Length];
            var cups = new Transform[drives.Length];
            var nativeCupPoints = new Vector3[drives.Length];
            for (int i = 0; i < drives.Length; i++)
            {
                var drive = drives[i];
                float worldScale = drive.TransformVector(Vector3.forward).magnitude;
                cylinderFrames[i] = drive.localToWorldMatrix * Matrix4x4.TRS(
                    Vector3.forward * (cylinderShiftM / worldScale), Quaternion.identity, Vector3.one);
                cups[i] = drive.Find("s282_mech_push_rod/Oiling1");
                if (cups[i] != null) nativeCupPoints[i] = drive.InverseTransformPoint(cups[i].position);
            }

            float oldScale = driveR.localScale.z;
            float newScale = oldScale * HudsonDriverSizeFactor;
            // Keep the front driver under its existing space beside the air tanks.
            ScaleSixCoupledDrive(newScale, (oldScale - newScale) * secondRightDriveWheel.localPosition.z);
            AlignAdditionalAxle(driveAxle2, secondRightDriveWheel);
            AlignAdditionalAxle(driveAxle3, thirdRightDriveWheel);
            AlignAdditionalAxle(driveAxle4, fourthRightDriveWheel);
            var force = loco.SimController.drivingForce;
            setWheelRadius(force.wheelRadius * HudsonDriverSizeFactor);

            float pivot = fourthLeftDriveWheel.localPosition.z - thirdLeftDriveWheel.localPosition.z;
            for (int i = 0; i < drives.Length; i++)
            {
                var drive = drives[i];
                DriveRetarget.BindCylinderFrame(drive, drive.worldToLocalMatrix * cylinderFrames[i],
                    transform, pivot, MeshFinder.Instance.ReadableRetargetMesh);
                if (cups[i] != null) cups[i].position = cylinderFrames[i].MultiplyPoint3x4(nativeCupPoints[i]);
            }

            // The body recipe moves the cab front by the same distance.
            var truckShift = Vector3.back * BodyPhysicsProfile.HudsonTrailingSetbackM;
            foreach (var part in new[] { secondRearAxle, thirdRearAxle, secondRearAxleSupport })
                part.localPosition += truckShift;
            Main.Logger.Log($"Hudson driver diameter {2f * force.wheelRadius:F3} m; main rod on the last driven axle; cylinders anchored.");
        }
    }
}
#endif
