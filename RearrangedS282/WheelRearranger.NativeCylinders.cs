#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // James, 21 Nov 2026 (4-6-4 Hudson, 4-6-2 Pacific, Scotch Glider; the 4-6-0 Ten-Wheeler shares the layout but was not asked for and is left as it was): these
        // six-coupled layouts scale the whole native mechanism 1.2879 (Scotch 1.335) about the drive group, which
        // carried the cylinders .43-.56 m forward of the native face (rear face z8.84) and left the lead truck's
        // axles tight on them. Draw the cylinder side (cylinders, guides, crossheads, valve gear) back at the
        // native position and shorten the main and radius rods to suit; the drivers do not move.
        internal static bool UsesNativeCylinders(int id) => id == (int)WheelArrangementType.s462 ||
            id == (int)WheelArrangementType.s464 || id == (int)WheelArrangementType.s462Scotch;

        // Hudson only: the main rod's wheel end moves back to the rearmost (last driven) axle.
        internal static bool MainRodOnLastAxle(int id) => id == (int)WheelArrangementType.s464;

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
            if (!UsesNativeCylinders(id) || DriverLayout.Supports(id)) return;
            float shift = NativeCylinderSideShiftM(id);
            // The native main rod drives the third wheel; wheel four is the rearmost of the three coupled drivers.
            float pivot = MainRodOnLastAxle(id) ? fourthLeftDriveWheel.localPosition.z - thirdLeftDriveWheel.localPosition.z : 0f;
            foreach (var drive in new[] { driveL, driveR })
            {
                float scale = drive.TransformVector(Vector3.forward).magnitude;
                DriveRetarget.Bind(drive, shift / scale, DriveRetarget.NativeWalschaertsRole, transform, pivot);
                Move4144CrossheadCup(drive, transform.TransformVector(Vector3.forward * shift));
            }
            Main.Logger.Log("Native cylinders: " + WheelArrangement.WheelArrangementNames[id] + "; cylinder side " + shift.ToString("F3") +
                " m (native face z" + CylinderCasingShape.NativeRearFaceZ.ToString("F2") + ")" +
                (pivot != 0f ? "; main rod on the last driven axle (" + pivot.ToString("F3") + " drive-local)" : "") + "; drivers unchanged.");
        }
    }
}
#endif
