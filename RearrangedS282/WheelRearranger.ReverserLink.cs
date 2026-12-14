#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 22 Nov 2026: a Walschaerts Mallet has a reverse arm on each engine, but only the
    // front engine's was joined to anything (by the reach rod to the cab). Draw a second copy of
    // that native rod from the front arm to the rear engine's arm, so the two arms read as one
    // linked reverser. It reuses the cab reach rod's own machinery (DriveRetarget fixed endpoint):
    // the rod keeps its pin bosses, is re-aimed and re-stretched each frame, follows the arms'
    // native animation (both are the same clip) and the engines' articulation, and adds no
    // simulation, port, save or network state.
    internal partial class WheelRearranger
    {
        private const string ReverserLinkName = "[Rearranged reverser link]";
        private const float ReachRodFarPinZ = -6.07456827f;
        private readonly List<GameObject> reverserLinkObjects = new List<GameObject>();

        // The engine behind the front one on each side, for the Walschaerts articulated layouts
        // that keep their native reach rod (HasHiddenNativeLinkages). Franklin layouts have their
        // own reverse gear and never reach here.
        private Transform ReverserLinkRearDrive(int id, bool left)
        {
            if (IsBigMallet(id) || id == (int)WheelArrangementType.s28882) return CurrentBigMalletRearDrive(left);
            if (id == (int)WheelArrangementType.s2662 || id == (int)WheelArrangementType.s4664LittleBoy)
                return left ? malletRearL : malletRearR;
            return null;
        }

        // Called straight after ApplyHiddenNativeLinkages, which has already bound the front
        // engine's reach rod and listed the drives it owns.
        private void ApplyReverserLinks(int id)
        {
            if (!WheelArrangement.IsArticulatedId(id) || !HasHiddenNativeLinkages(id)) return;
            try
            {
                foreach (bool left in new[] { true, false })
                {
                    var front = left ? driveL : driveR;
                    var rear = ReverserLinkRearDrive(id, left);
                    if (front == null || rear == null || !hiddenLinkageDrives.Contains(front)) continue;
                    var rod = front.Find(ReachPath);
                    var rearArm = rear.Find(ReachPath);
                    var source = rod != null ? rod.GetComponent<MeshRenderer>() : null;
                    if (rod == null || rearArm == null || source == null || !rod.gameObject.activeSelf) continue;
                    // The cab reach rod's renderer already draws through its proxy; take its native mesh.
                    var mesh = front.GetComponent<DriveRetarget>()?.NativeMeshOf(rod) ?? rod.GetComponent<MeshFilter>()?.sharedMesh;
                    if (mesh == null) throw new InvalidOperationException("Reverser link has no native reach rod mesh.");

                    var link = new GameObject(ReverserLinkName);
                    reverserLinkObjects.Add(link);
                    link.layer = rod.gameObject.layer;
                    link.transform.SetParent(rod, false);
                    link.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = link.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = source.sharedMaterials;
                    renderer.shadowCastingMode = source.shadowCastingMode;
                    renderer.receiveShadows = source.receiveShadows;
                    renderer.lightProbeUsage = source.lightProbeUsage;
                    renderer.reflectionProbeUsage = source.reflectionProbeUsage;
                    renderer.enabled = source.enabled;
                    // The cab reach rod is already drawn through its proxy by now, which is what the LODs list.
                    var drawn = rod.GetComponentsInChildren<MeshRenderer>(true).Where(r => r != renderer &&
                        r.name.StartsWith("[Rearranged retarget]", StringComparison.Ordinal) && r.transform.parent == rod).Cast<Renderer>().Concat(new Renderer[] { source }).ToArray();
                    JoinLodsOf(drawn, renderer);

                    // The rod's near end is the front arm pin (its own origin); the far end follows the
                    // origin of the rear engine's own reach-rod transform, which is that engine's arm pin
                    // under its animation and articulation. The native rod mesh points rearwards, as the
                    // link must, so it needs no flip.
                    var owner = DriveRetarget.AddLinkedEndpoint(front, rearArm, ReachPath + "/" + ReverserLinkName,
                        new Vector3(0f, 0f, ReachRodFarPinZ), transform, MeshFinder.Instance.ReadableRetargetMesh);
#if B99_TURBINE_TRIAL
                    // Cab -> rear arm -> front arm. Only the inter-engine link crosses the joint.
                    if (WheelArrangement.UsesArticulatedGirder(id)) owner.SeatCabSpan(rod, rearArm);
#endif
                }
            }
            catch { SuspendHiddenNativeLinkages(); SuspendReverserLinks(); throw; }
        }

        // Put the link's renderer in every LOD the cab reach rod's renderer is in, so it culls as
        // the native rod does. The retarget owner backed those groups up when it bound the cab reach
        // rod (before this runs), so unbinding it restores them without anything of the link's.
        private void JoinLodsOf(Renderer[] originals, Renderer link)
        {
            foreach (var group in GetComponentsInChildren<LODGroup>(true))
            {
                var lods = group.GetLODs();
                bool changed = false;
                var copy = lods.Select(l =>
                {
                    if (l.renderers == null || !l.renderers.Any(r => originals.Contains(r))) return l;
                    changed = true;
                    return new LOD(l.screenRelativeTransitionHeight, l.renderers.Concat(new[] { link }).ToArray())
                        { fadeTransitionWidth = l.fadeTransitionWidth };
                }).ToArray();
                if (!changed) continue;
                group.SetLODs(copy);
            }
        }

        // Call after SuspendHiddenNativeLinkages: the link's entries sit in the same retarget owner
        // as the cab reach rod, so unbinding that owner has already restored every mesh and LOD.
        private void SuspendReverserLinks()
        {
            foreach (var link in reverserLinkObjects)
                if (link != null) { link.SetActive(false); Object.Destroy(link); }
            reverserLinkObjects.Clear();
        }
    }
}
#endif
