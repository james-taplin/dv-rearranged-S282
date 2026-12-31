#if B99_ALL_STANDARD
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private const string ReachPath = "s282_mech_cutoff_rod";
        private const string LubricatorRodPath = "s282_mech_cutoff_rail/s282_mech_lubricator_rod";
        private readonly Matrix4x4[] nativeLinkageBodyFrames = new Matrix4x4[2];
        private readonly Dictionary<MeshRenderer, bool> nativeLinkageVisibility = new Dictionary<MeshRenderer, bool>();
        private readonly List<Transform> hiddenLinkageDrives = new List<Transform>();
        private Matrix4x4 nativeLinkageOilerFrame;
        private readonly List<GameObject> reachPinObjects = new List<GameObject>();
        private const string ReachPinName = "[Rearranged reach rod pin]";
        // Native boiler barrel (loco frame), as StirlingPresentation.NarrowPoint measures it.
        private const float NativeBoilerAxisY = 2.6096185f, NativeBoilerRadius = .8362085f;
        private const float ReachRodFarPin = -6.07456827f;
        internal const float NativeReachPinTopY = 1.95f;

        // Called before any arrangement edits. All coordinates below are native
        // mesh datums; each car/arrangement supplies its own actual moving frame.
        private void CacheHiddenLinkageFrames()
        {
            int side = 0;
            foreach (var drive in new[] { driveL, driveR })
            {
                nativeLinkageBodyFrames[side++] = transform.worldToLocalMatrix * drive.localToWorldMatrix;
                foreach (var path in new[] { ReachPath, LubricatorRodPath, "LubricatorParts" })
                {
                    var part = drive.Find(path);
                    if (part == null) continue;
                    foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>(true))
                        nativeLinkageVisibility[renderer] = renderer.enabled;
                }
            }
            nativeLinkageOilerFrame = lubricator.worldToLocalMatrix * driveR.localToWorldMatrix;
        }

        internal static bool HasHiddenNativeLinkages(int id)
        {
            switch (id)
            {
                case 0: case 1: case 2: case 3: case 4: case 5:
                case 12: case 13: case 14: case 27: case 28: case 29: case 30:
                // James, 22 Nov 2026: the 0-x-x running-gear advance (.5 m forward) and the 4-10-x setback
                // (1.2 m back) carried the lubricator crank and reach rod away from the box and cab.
                case 6: case 7: case 8: case 18: case 19: case 20: case 24: case 25: case 26:
                case 34: case 35: case 39: case 44: case 48: case 49: case (int)WheelArrangementType.s264: case (int)WheelArrangementType.s264T: case (int)WheelArrangementType.s282T: case (int)WheelArrangementType.s462Alternate: case (int)WheelArrangementType.s686:
                case 37: case 41: case 42: case 43: case 45: case 46: case 50: case (int)WheelArrangementType.s0660: case (int)WheelArrangementType.s2882Simple:
                    return true;
                default: return WheelArrangement.IsFatFellow(id);
            }
        }

        // Nexus report, 25 Nov 2026: the reach rod's cab end stayed at the native cab while a longer or
        // shorter boiler moved the cab (BodyLengthCab: the cab and its fittings take layout.RearShift).
        // Its far pin is captured in the loco frame, so carry that frame by the same rear shift.
        // Supplied by WheelRearranger.BodyLength.cs (left out of the offline linkage fixtures, which keep the native cab).
        partial void ReadCabShift(ref float shift);

        private Matrix4x4 CabLinkageFrame(int index, float cabShift)
            => Matrix4x4.TRS(new Vector3(0f, 0f, cabShift), Quaternion.identity, Vector3.one) * nativeLinkageBodyFrames[index];

        private void ApplyHiddenNativeLinkages(int id)
        {
            float cabShift = 0f;
            ReadCabShift(ref cabShift);
            bool full = HasHiddenNativeLinkages(id);
            // Layouts that keep the native drive (2-8-0, 2-8-4, 4-8-x, 2-10-x...) still draw the native
            // reach rod; on a changed boiler only its cab end needs to follow the moved cab.
            if (!full && Mathf.Abs(cabShift) < 1e-4f) return;
            bool articulated = WheelArrangement.IsArticulatedId(id);
            int side = 0;
            foreach (var drive in new[] { driveL, driveR })
            {
                int index = side++;
                // Use the effective geometry visibility after its existing UMM
                // policy, including polished Pacific/Hudson/Prairie settings.
                if (!drive.Find("s282_mech_cutoff_rail").gameObject.activeSelf) continue;
                var rod = drive.Find(ReachPath);
                if (!full && (rod == null || !rod.gameObject.activeSelf)) continue;
                hiddenLinkageDrives.Add(drive);
                if (full) ShowNativeLinkage(rod, articulated);
                var frame = CabLinkageFrame(index, cabShift);
                DriveRetarget.AddFixedEndpoint(drive, transform, frame, ReachPath,
                    -6.07456827f, transform, MeshFinder.Instance.ReadableRetargetMesh);
                DriveRetarget.AddFixedEndpoint(drive, transform, frame, ReachPath + "/s282_mech_cutoff_rod_LOD1",
                    -5.74456787f, transform, MeshFinder.Instance.ReadableRetargetMesh);
                DriveRetarget.CarryNearPin(drive, ReachPath);
                DriveRetarget.CarryNearPin(drive, ReachPath + "/s282_mech_cutoff_rod_LOD1");
                // Articulated layouts keep the rod in place: their reverser link starts on the native pin.
                if (full && !articulated) SlideReachRodClear(drive, frame);
            }
            // The lubricator linkage stays on the oiler, which the boiler length does not move.
            if (!full) return;
            if (!driveR.Find("s282_mech_cutoff_rail").gameObject.activeSelf) return;
            ShowNativeLinkage(driveR.Find(LubricatorRodPath), articulated);
            ShowNativeLinkage(driveR.Find("LubricatorParts"), articulated);
            // Native rod/lever trajectory fit: stock's authored residual is at
            // most 2.60 mm over the three native cutoff clips. Preserve it rather
            // than impose a different motion or drive the native ratchet twice.
            DriveRetarget.AddFixedEndpoint(driveR, lubricator, nativeLinkageOilerFrame, LubricatorRodPath,
                1.9299124f, transform, MeshFinder.Instance.ReadableRetargetMesh);
            DriveRetarget.AddFixedEndpoint(driveR, lubricator, nativeLinkageOilerFrame, LubricatorRodPath + "/s282_mech_lubricator_rod_LOD1",
                new Vector3(.001080511f, -.000262856f, 1.92260874f), transform, MeshFinder.Instance.ReadableRetargetMesh);
            DriveRetarget.CarryNearPin(driveR, LubricatorRodPath);
            DriveRetarget.CarryNearPin(driveR, LubricatorRodPath + "/s282_mech_lubricator_rod_LOD1");
            DriveRetarget.AddAnchoredPart(driveR, lubricator, nativeLinkageOilerFrame, "LubricatorParts",
                transform, MeshFinder.Instance.ReadableRetargetMesh);
            // The old fixed mid-shaft guide does not meet the changed straight
            // span. Keep the existing resized-gear exclusion at both body LODs.
            foreach (var support in pacificHudsonReachSupports)
                if (support != null) support.gameObject.SetActive(false);
        }

        // James, 24 Nov 2026: the big-driver layouts (4-, 6- and big 8-coupled) scale the drive up, which
        // lifts the reverse arm and the reach rod's front pin to 2.3-2.8 m, where the boiler barrel is
        // wider than the native rod line (0.72 m off centre), so the rod ran inside the boiler with only
        // its pin end showing. Slide the whole rod outboard along the arm's cross-shaft pin just far
        // enough to clear the barrel, and draw that pin as long as the gap. The rod stays parallel to its
        // native line (both ends slide), so its span, aim and the cab end's height are unchanged.
        internal static float ReachRodClearance(Vector3 front, Vector3 rear)
        {
            const float clearance = .03f; // rod half-thickness .015 plus .015 air
            float need = 0f;
            for (int i = 0; i <= 64; i++)
            {
                float t = i / 64f, x = front.x + (rear.x - front.x) * t, dy = front.y + (rear.y - front.y) * t - NativeBoilerAxisY;
                if (System.Math.Abs(dy) >= NativeBoilerRadius) continue;
                need = System.Math.Max(need, (float)System.Math.Sqrt(NativeBoilerRadius * NativeBoilerRadius - dy * dy) + clearance - System.Math.Abs(x));
            }
            return need <= 0f ? 0f : (float)System.Math.Ceiling(need * 100f) / 100f; // whole centimetres
        }

        private void SlideReachRodClear(Transform drive, Matrix4x4 cabFrame)
        {
            var rod = drive.Find(ReachPath);
            // The arm swings the pin through the cutoff range (native rod ends span y 1.866-1.937 m); test
            // the top of that swing so the result does not depend on the pose at bind time.
            var pin = new Vector3(rod.localPosition.x, NativeReachPinTopY, rod.localPosition.z);
            var front = (transform.worldToLocalMatrix * drive.localToWorldMatrix).MultiplyPoint3x4(pin + Vector3.forward * DriveRetarget.LinkShiftOf(drive));
            var rear = cabFrame.MultiplyPoint3x4(pin + new Vector3(0f, 0f, ReachRodFarPin));
            float outboard = ReachRodClearance(front, rear);
            if (outboard <= 0f) return;
            DriveRetarget.SetOutboard(drive, ReachPath, outboard);
            DriveRetarget.SetOutboard(drive, ReachPath + "/s282_mech_cutoff_rod_LOD1", outboard);

            AddReachRodPin(drive, rod, outboard, front.y);
        }

        // Drawn in WheelRearranger.ReachRodPin.cs (left out of the offline linkage validators).
        partial void AddReachRodPin(Transform drive, Transform rod, float outboard, float frontY);

        private void ShowNativeLinkage(Transform part, bool articulated)
        {
            part.gameObject.SetActive(true);
            foreach (var renderer in part.GetComponentsInChildren<MeshRenderer>(true))
                if (nativeLinkageVisibility.TryGetValue(renderer, out bool enabled))
                    // Articulated engines retain their existing detail-through-
                    // far-cull LOD policy; do not revive the rigid coarse copies.
                    renderer.enabled = enabled && (!articulated || !renderer.name.EndsWith("_LOD1"));
        }

        private void SuspendHiddenNativeLinkages()
        {
            // Both owners can replace entries in one native LOD group. Unwind
            // the last owner first, before any geometry/LOD snapshots restore.
            for (int i = hiddenLinkageDrives.Count - 1; i >= 0; i--)
                DriveRetarget.Unbind(hiddenLinkageDrives[i]);
            hiddenLinkageDrives.Clear();
            foreach (var pin in reachPinObjects)
                if (pin != null) { pin.SetActive(false); Object.Destroy(pin); }
            reachPinObjects.Clear();
        }
    }
}
#endif
