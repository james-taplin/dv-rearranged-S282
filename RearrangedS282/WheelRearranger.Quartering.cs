#if B99_ALL_STANDARD
using System;
using System.Linq;
using DV.Wheels;
using UnityEngine;
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
using Newtonsoft.Json.Linq;
#endif

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private PoweredWheelRotationViaAnimation quarteringRotation;
        private float nativeLeftPhase, nativeRightPhase;

        private void CacheNativeQuartering()
        {
            quarteringRotation = loco.GetComponentsInChildren<PoweredWheelRotationViaAnimation>(true)
                .Single(r => r.animatorSetups != null && r.animatorSetups.Any(s => s.animator == lfAnimator));
            nativeLeftPhase = quarteringRotation.animatorSetups.Single(s => s.animator == lfAnimator).startTimeOffset;
            nativeRightPhase = quarteringRotation.animatorSetups.Single(s => s.animator == rfAnimator).startTimeOffset;
            float gap = DriveQuartering.Cycle(nativeRightPhase - nativeLeftPhase);
            if (Mathf.Abs(gap - .25f) > .001f && Mathf.Abs(gap - .75f) > .001f)
                throw new InvalidOperationException("Native S282 drivetrain offsets are not quartered.");
        }

        // Left drive offset last applied: native, or a third behind the right
        // crank for three cylinders (ThreeCylinderPhasing). The right drive
        // always keeps its native offset, so its wheels never jump on a switch.
        private bool threeCylinderPhased;
        private float AppliedLeftPhase => threeCylinderPhased ?
            ThreeCylinderPhasing.LeftPhase(nativeLeftPhase, nativeRightPhase) : nativeLeftPhase;
        private float AppliedOffset(PoweredWheelRotationViaAnimation.AnimatorStartTimeOffsetPair setup) =>
            setup.animator == lfAnimator ? AppliedLeftPhase : setup.startTimeOffset;

        // Read the cycle from the right drive: its offset never changes, so the
        // value is right even while a just-queued Play has not reached the left
        // Animator yet (the left can be mid-change between native and three-cylinder
        // offsets across FixedUpdate-only waits, which stepped the cranks 30 degrees).
        private float CaptureQuarteringCycle() => DriveQuartering.Capture(rfAnimator, nativeRightPhase);

        private int QuarteringState(Animator animator)
        {
            var controller = animator.runtimeAnimatorController;
            if (controller == lfDefaultAnimatorCtrl || controller == rfDefaultAnimatorCtrl) return DriveQuartering.NativeState;
            if (controller == AssetBundleLoader.FranklinBAnimCtrl) return DriveQuartering.FranklinState;
            if (controller == AssetBundleLoader.FranklinBAnimCtrl4444) return DriveQuartering.Franklin4444State;
            throw new InvalidOperationException("Unknown S282 drivetrain controller for quartering.");
        }

        // Call only after all controller swaps, parenting and frame activation.
        // The existing native registration includes all active locomotive engines.
        // threeCylinder is passed by the caller, not read from currentWA: the
        // return-to-stock path runs this while currentWA still holds the old ID.
        private void ApplyDriverQuartering(float cycle, bool retainOnDisable, bool threeCylinder = false)
        {
            if (quarteringRotation == null) return; // untouched/native-only stock
            threeCylinderPhased = threeCylinder;
            foreach (var setup in quarteringRotation.animatorSetups)
                if (setup.animator != null && setup.animator.isActiveAndEnabled)
                    DriveQuartering.Play(setup.animator, QuarteringState(setup.animator),
                        cycle + AppliedOffset(setup), retainOnDisable);
        }

#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
        internal JArray FranklinLinkageReport()
        {
            var rows = new JArray();
            int id = (int)currentWA;
            if (id != 31 && id != 32 && id != 38 && id != 40 && id != 47)
                return rows;
            var setups = GroupCrankAnimation.DiagnosticSetups(quarteringRotation);
            var groups = GetComponentsInChildren<LODGroup>(true);
            JObject Part(Transform source)
            {
                var presented = source;
                // Retargeting keeps the animated source but deliberately removes
                // its mesh. Validate its active, direct owned proxy in that case.
                if (source != null && source.GetComponent<MeshFilter>()?.sharedMesh == null)
                    presented = source.Cast<Transform>().FirstOrDefault(t =>
                        t.name == "[Rearranged retarget] " + source.name && t.gameObject.activeInHierarchy);
                var renderer = presented != null ? presented.GetComponent<MeshRenderer>() : null;
                return new JObject {
                    ["enabled"] = source != null && source.gameObject.activeInHierarchy &&
                        source.GetComponent<MeshRenderer>()?.enabled == true && presented != null &&
                        presented.gameObject.activeInHierarchy && renderer?.enabled == true,
                    ["mesh"] = presented != null && presented.GetComponent<MeshFilter>()?.sharedMesh != null,
                    ["detailLod"] = renderer != null && groups.Any(g =>
                        g.GetLODs().Length != 0 && g.GetLODs()[0].renderers.Contains(renderer))
                };
            }
            JObject UnusedEccentric(Transform source)
            {
                var renderer = source != null ? source.GetComponent<MeshRenderer>() : null;
                var coarse = source != null ? source.Find("s282_mech_connect_to_cutoff_base_LOD1") : null;
                var rod = source != null ? source.Find("s282_mech_connect_to_cutoff_rod") : null;
                return new JObject {
                    ["boneActive"] = source != null && source.gameObject.activeInHierarchy,
                    ["mesh"] = source != null && source.GetComponent<MeshFilter>()?.sharedMesh != null,
                    ["detailHidden"] = renderer != null && !renderer.enabled,
                    ["coarseHidden"] = coarse == null || !coarse.gameObject.activeInHierarchy ||
                        coarse.GetComponent<MeshRenderer>()?.enabled == false,
                    ["connectingRodHidden"] = rod == null || !rod.gameObject.activeInHierarchy
                };
            }
            JObject MainRod(Animator animator)
            {
                // The source bone and its former retarget proxy are intentionally
                // unmeshed. The active unit owns a sibling rendered rod instead.
                FranklinUnitPresentation active = null;
                foreach (var unit in animator.GetComponents<FranklinUnitPresentation>())
                {
                    if (unit == null || !unit.isActiveAndEnabled) continue;
                    if (active != null) return Part(null);
                    active = unit;
                }
                return Part(active != null ? active.DiagnosticMainRod : null);
            }
            foreach (var animator in setups.Select(s => s.animator)
                .Where(a => a != null && a.isActiveAndEnabled &&
                    (a.runtimeAnimatorController == AssetBundleLoader.FranklinBAnimCtrl ||
                     a.runtimeAnimatorController == AssetBundleLoader.FranklinBAnimCtrl4444)).Distinct())
                rows.Add(new JObject {
                    ["drive"] = animator.name,
                    ["mainRod"] = MainRod(animator),
                    ["unusedEccentric"] = UnusedEccentric(animator.transform.Find("s282_mech_wheels_connect/s282_mech_connect_to_cutoff_base")),
                    ["driverPins"] = new JArray(animator.transform.Cast<Transform>()
                        .Where(t => t.gameObject.activeInHierarchy &&
                            t.name.StartsWith("[Rearranged native driver pin] wheel ", StringComparison.Ordinal))
                        .Select(t => {
                            var pin = Part(t);
                            pin["wheel"] = int.TryParse(t.name.Substring("[Rearranged native driver pin] wheel ".Length), out int wheel) ? wheel : 0;
                            var wheelTransform = animator.transform.Find("s282_wheels_driving_" + wheel);
                            pin["traceDriveInstanceId"] = animator.transform.GetInstanceID();
                            pin["traceWheelRendererEnabled"] = wheelTransform != null && wheelTransform.GetComponent<MeshRenderer>()?.enabled == true;
                            pin["traceWheelActive"] = wheelTransform != null && wheelTransform.gameObject.activeInHierarchy;
                            pin["tracePinRendererEnabled"] = t.GetComponent<MeshRenderer>()?.enabled == true;
                            return pin;
                        }))
                });
            return rows;
        }

        internal JObject QuarteringReport()
        {
            var rows = new JArray();
            if (quarteringRotation != null)
            {
                var active = GroupCrankAnimation.DiagnosticSetups(quarteringRotation)
                    .Where(s => s.animator != null && s.animator.isActiveAndEnabled).ToArray();
                for (int i = 0; i < active.Length; i += 2)
                    rows.Add(QuarteringPairReport("locomotive " + (i / 2 + 1), active[i].animator,
                        i + 1 < active.Length ? active[i + 1].animator : null,
                        AppliedOffset(active[i]), i + 1 < active.Length ? AppliedOffset(active[i + 1]) : nativeRightPhase));
            }
            if (poweredTenderSelected)
                rows.Add(QuarteringPairReport("powered tender", tenderDriveL?.GetComponent<Animator>(),
                    tenderDriveR?.GetComponent<Animator>(), nativeLeftPhase, nativeRightPhase));
            int id = (int)currentWA;
            int engines = id == (int)WheelArrangementType.s404 ? 0 :
                WheelArrangement.IsArticulatedId(id) ? WheelArrangement.LocomotiveWheels(id).Length - 2 : 1;
            int expected = engines + (poweredTenderSelected ? 1 : 0);
            return new JObject { ["expectedPairs"] = expected, ["pairs"] = rows,
                ["passed"] = rows.Count == expected && rows.All(r => (bool)r["passed"]) };
        }

        internal JObject AnimationOwnershipReport()
        {
            JObject Drive(Animator animator, bool tender)
            {
                var row = new JObject { ["drive"] = animator != null ? animator.name : null, ["passed"] = false };
                if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized || animator.runtimeAnimatorController == null)
                { row["error"] = "Missing, inactive or uninitialized Animator."; return row; }
                int speedId = Animator.StringToHash("SpeedMultiplier");
                bool hasSpeed = animator.parameters.Any(p => p.nameHash == speedId);
                float speed = hasSpeed ? animator.GetFloat(speedId) : 0f;
                bool phaseOwned = GroupCrankAnimation.Owns(animator);
                var mirrors = animator.GetComponents<MalletAnimatorMirror>().Where(m => m.isActiveAndEnabled).ToArray();
                var tenderClocks = tender ? animator.GetComponentsInParent<TenderDriveAnimation>(true)
                    .Count(c => c.isActiveAndEnabled && c.Drives(animator)) : 0;
                row["controller"] = animator.runtimeAnimatorController.name;
                row["state"] = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
                row["phaseOwned"] = phaseOwned;
                row["animatorSpeed"] = animator.speed;
                row["hasSpeedParameter"] = hasSpeed;
                row["speedMultiplier"] = speed;
                row["activeMirrors"] = mirrors.Length;
                row["hostSpeedMirrors"] = mirrors.Count(m => m.CopySpeed);
                row["tenderClocks"] = tenderClocks;
                // Zero SpeedMultiplier is correct at rest. Animator.speed must
                // permit the clock to run, unless a native phase reader owns it.
                row["passed"] = (int)row["state"] != 0 && hasSpeed && !float.IsInfinity(animator.speed) &&
                    !float.IsNaN(speed) && !float.IsInfinity(speed) &&
                    (phaseOwned ? animator.speed == 0f && speed == 0f : animator.speed > 0f) &&
                    (!tender || !phaseOwned && mirrors.Length == 1 && !mirrors[0].CopySpeed && tenderClocks == 1);
                return row;
            }
            var locomotive = new JArray(GroupCrankAnimation.DiagnosticSetups(quarteringRotation)
                .Select(s => s.animator).Where(a => a != null && a.isActiveAndEnabled).Distinct().Select(a => Drive(a, false)));
            var tenderRows = poweredTenderSelected ? new JArray(Drive(tenderDriveL?.GetComponent<Animator>(), true),
                Drive(tenderDriveR?.GetComponent<Animator>(), true)) : new JArray();
            return new JObject { ["locomotive"] = locomotive, ["tender"] = tenderRows,
                ["motionVerified"] = false, ["clearanceVerified"] = false,
                ["scope"] = "Stationary animation ownership only; no rotation, crank/piston clearance or driving acceptance is inferred." };
        }

        private static JObject QuarteringPairReport(string name, Animator left, Animator right, float leftOffset, float rightOffset)
        {
            var row = new JObject { ["engine"] = name, ["passed"] = false };
            if (left == null || right == null || !left.isInitialized || !right.isInitialized ||
                !left.isActiveAndEnabled || !right.isActiveAndEnabled) { row["error"] = "Missing or uninitialized drivetrain pair."; return row; }
            var ls = left.GetCurrentAnimatorStateInfo(0); var rs = right.GetCurrentAnimatorStateInfo(0);
            float error = DriveQuartering.ErrorDegrees(ls.normalizedTime, rs.normalizedTime, leftOffset, rightOffset);
            row["leftCycle"] = DriveQuartering.Cycle(ls.normalizedTime);
            row["rightCycle"] = DriveQuartering.Cycle(rs.normalizedTime);
            row["phaseErrorDegrees"] = error;
            row["leftState"] = ls.fullPathHash; row["rightState"] = rs.fullPathHash;
            var wheels = new JArray();
            // 90 degrees for a native quartered pair, 120 for three cylinders.
            float expected = ThreeCylinderPhasing.SeparationDegrees(leftOffset, rightOffset);
            row["expectedSeparationDegrees"] = expected;
            for (int axle = 1; axle <= 7; axle++)
            {
                var l = left.transform.Find("s282_wheels_driving_" + axle);
                var r = right.transform.Find("s282_wheels_driving_" + axle);
                bool la = l != null && l.gameObject.activeInHierarchy;
                bool ra = r != null && r.gameObject.activeInHierarchy;
                if (!la && !ra) continue;
                // Both authored drives rotate about the same LOCAL X axis. The
                // left root mirrors X only, so their Y/Z crank planes agree.
                // World rotations would include different articulation yaw.
                float gap = la && ra ? Quaternion.Angle(l.localRotation, r.localRotation) : 0f;
                wheels.Add(new JObject { ["axle"] = axle, ["bothActive"] = la && ra,
                    ["separationDegrees"] = gap, ["passed"] = la && ra && Mathf.Abs(gap - expected) <= 1f });
            }
            row["wheels"] = wheels;
            row["passed"] = ls.fullPathHash != 0 && ls.fullPathHash == rs.fullPathHash && error <= 1f &&
                wheels.Count > 0 && wheels.All(w => (bool)w["passed"]);
            return row;
        }
#endif
    }
}
#endif
