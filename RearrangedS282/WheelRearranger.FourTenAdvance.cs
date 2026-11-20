#if B99_ALL_STANDARD
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // 4-10-0 / 4-10-2 / 4-10-4 (James, 20 Nov 2026): after the 1.2 m setback the whole
        // lead truck sat ahead of the cylinders. Draw the cylinders, guides and crossheads
        // this far forward again with longer main and radius rods (the drivers stay), and
        // bring the bogie's rear axle back behind them so the truck straddles the block.
        internal const float FourTenCylinderAdvanceM = .9f;
        // Local z of the rear lead axle (native 1.45 = car z9.45); the front axle stays at 2.75.
        internal const float FourTenLeadRearAxleLocalZ = .3f;

        private void ApplyFourTenCylinderAdvance()
        {
            float advance = FourTenCylinderAdvanceM;
            if (advance != 0f)
            {
                splitS282A.MoveCylinders(new Vector3(0f, 0f, advance));
                lfCrossheadBracket.localPosition += Vector3.forward * advance;
                rfCrossheadBracket.localPosition += Vector3.forward * advance;
                foreach (var drive in new[] { driveL, driveR })
                {
                    float scale = drive.TransformVector(Vector3.forward).magnitude;
                    DriveRetarget.Bind(drive, advance / scale, DriveRetarget.NativeWalschaertsRole, transform);
                    Move4144CrossheadCup(drive, transform.TransformVector(Vector3.forward * advance));
                }
            }
            if (secondFrontAxle.gameObject.activeSelf)
            {
                var move = Vector3.forward * (FourTenLeadRearAxleLocalZ - secondFrontAxle.localPosition.z);
                secondFrontAxle.localPosition += move;
                secondFrontAxleSupport.localPosition += move;
                secondFrontAxleSupportLOD.localPosition += move;
            }
        }
    }
}
#endif
