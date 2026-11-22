#if B99_ALL_STANDARD
using System.Linq;
using UnityEngine;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        // 4-10-0 / 4-10-2 / 4-10-4, 4-12-2 and 4-8-2 Express (James, 20 Nov 2026): after the
        // setback (ExpressSetbackM and friends) the whole lead truck sat ahead of the cylinders.
        // Draw the cylinders, guides and crossheads this far forward again with longer main and
        // radius rods (the drivers stay), and bring the bogie's rear axle back behind them so the
        // truck straddles the block.
        internal const float FourTenCylinderAdvanceM = .9f;
        internal const float UnionPacificCylinderAdvanceM = .88f; // .8 + .08 (James, 22 Nov 2026: cylinders and rear lead axle forward together)
        // Local z of the rear lead axle (4-10-x/4-12-2 native 1.45 = car z9.45; Express was 1.65).
        internal const float FourTenLeadRearAxleLocalZ = .3f;
        internal const float UnionPacificLeadRearAxleLocalZ = .53f; // .45 + .08 with the cylinders (James, 22 Nov 2026); was .2 before the drivers moved .31 m forward
        internal const float ExpressLeadRearAxleLocalZ = .35f;

        private static float CylinderAdvance(int id) => IsHighSpeed(id) ? HighSpeedSetbackM : IsFourTen(id) ? FourTenCylinderAdvanceM
            : id == (int)WheelArrangementType.s4122 ? UnionPacificCylinderAdvanceM : 0f;

        private static float LeadRearAxleLocalZ(int id) => IsFourTen(id) ? FourTenLeadRearAxleLocalZ
            : id == (int)WheelArrangementType.s4122 ? UnionPacificLeadRearAxleLocalZ : ExpressLeadRearAxleLocalZ;

        private void ApplyCylinderAdvance(int id)
        {
            bool express = id == (int)WheelArrangementType.s482Big;
            // The Express casing is normalized around this face. Seat it at the
            // stock datum and keep the guide rear plate at its pre-advance position.
            float face = CylinderCasingShape.NativeRearFaceZ;
            float advance = express ? face - (driveR.localPosition.z + driveR.localScale.z * face) : CylinderAdvance(id);
            guideAdvanceM = advance;
            if (advance != 0f)
            {
                // MoveCylinders SETS the cylinders' offset (LocoMeshSplitter: set_localPosition, no get), so this call
                // also replaced ExpressSetback's -back. For the 4-10-x (no casing, static cylinders) the advance drew
                // them .9 m ahead of native while their piston rod sat at the crosshead: James, 20 Nov 2026: cylinders
                // at the native position (offset 0), nothing else moved.
                splitS282A.MoveCylinders(new Vector3(0f, 0f, IsFourTen(id) ? 0f : advance));
                // 4-10-x has no Pacific/Hudson mapping to carry the guide, so stretch the native guide here.
                if (IsFourTen(id)) StretchGuidesRearward(NativeCrossheadGuides().ToList(), advance);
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
                var move = Vector3.forward * (LeadRearAxleLocalZ(id) - secondFrontAxle.localPosition.z);
                secondFrontAxle.localPosition += move;
                secondFrontAxleSupport.localPosition += move;
                secondFrontAxleSupportLOD.localPosition += move;
            }
        }
    }
}
#endif
