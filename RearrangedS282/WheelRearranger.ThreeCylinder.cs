#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.ModularAudioCar;
using DV.Simulation.Controllers;
using HarmonyLib;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS282
{
    // Three-cylinder option (James, 27 Nov 2026): a per-arrangement list in the
    // UMM arrangement options (Settings.threeCylinderArrangements), like the
    // powered-tender and trailing-truck lists; ThreeCylinderPolicy says which
    // layouts offer it. It travels in each car's multiplayer settings profile.
    //
    // Order within a switch (WheelRearranger.Conventional):
    //   PrepareThreeCylinder  before either branch: undo, then choose the casing
    //                         remodel for the high-speed path's ApplyCylinderCasings.
    //   RestoreConventionalStock calls SuspendThreeCylinder too (stock and failure paths).
    //   ApplyThreeCylinder    after quartering and effects: on the stock 2-8-2 the
    //                         casings and their bore sizing (that path never sizes);
    //                         then the engine count, 120-degree cranks, chuff
    //                         audio and the inside motion with conjugated gear.
    // The live chuff reader (under car.interior) is set up and torn down as the
    // player approaches and leaves; re-apply or release the six-beat banks with it.
    internal static class ThreeCylinderAudioHooks
    {
        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(ClipInit)).Patch();
            harmony.CreateClassProcessor(typeof(ClipDeinit)).Patch();
        }

        [HarmonyPatch(typeof(AudioClipSimReadersController), nameof(AudioClipSimReadersController.Init))]
        private static class ClipInit
        {
            private static void Postfix(TrainCar car)
            {
                try { car?.GetComponent<WheelRearranger>()?.RefreshThreeCylinderAudio(); }
                catch (Exception ex) { Main.Logger.LogException("Three-cylinder chuff audio could not be applied", ex); }
            }
        }

        [HarmonyPatch(typeof(AudioClipSimReadersController), nameof(AudioClipSimReadersController.Deinit))]
        private static class ClipDeinit
        {
            private static void Prefix(AudioClipSimReadersController __instance)
            {
                try
                {
                    // Only rearrangers holding a three-cylinder chuff reader can match, so
                    // no scene-wide search on every car's audio unload.
                    WheelRearranger.ThreeCylinderAudioOwners.RemoveWhere(owner => owner == null);
                    foreach (var owner in WheelRearranger.ThreeCylinderAudioOwners.ToArray())
                        owner.ReleaseThreeCylinderAudio(__instance);
                }
                catch (Exception ex) { Main.Logger.LogException("Three-cylinder chuff audio could not be released", ex); }
            }
        }
    }

    internal partial class WheelRearranger
    {
        private ThreeCylinderEngine threeCylinderEngine;
        private ThreeCylinderAudio threeCylinderAudio;
        private ThreeCylinderInsideMotion threeCylinderMotion;
        internal bool ThreeCylinderActive => threeCylinderEngine?.Active == true;

        // Drive-local z from the native crank axle (driver 2) to the axle the inside rod turns.
        // The Adriatic's hidden native driver 1 leaves driver 2 leading, so its inside crank
        // moves back to the main (third native) axle.
        private float InsideMotionShift(int id) => (id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T)
            ? thirdRightDriveWheel.localPosition.z - secondRightDriveWheel.localPosition.z : 0f;

        internal static bool ThreeCylinderEligible(int id) => ThreeCylinderPolicy.Supports(id);
        // Set only during the structural harness's own returns to native stock.
        private bool structuralNativeStock;
        private bool ThreeCylinderWanted(int id) => ArrangementSettings.ThreeCylinderEnabled(id) && !structuralNativeStock;
        // For the structural harness: whether a normal switch to id applies the option.
        internal bool ThreeCylinderExpected(int id) => ArrangementSettings.ThreeCylinderEnabled(id);

        private ReciprocatingSteamEngine MainSteamEngine() => loco?.SimController?.simFlow?.OrderedSimComps
            .OfType<ReciprocatingSteamEngine>().SingleOrDefault(e => e.id == ArticulatedSimulation.MainEngineId);

        private void PrepareThreeCylinder(int id)
        {
            SuspendThreeCylinder();
            // The stock 2-8-2 restores native casings first; its remodel follows in ApplyThreeCylinder.
            SetThreeCylinderCasings(ThreeCylinderWanted(id) && id != (int)WheelArrangementType.s282);
        }

        // James, 1 Dec 2026: the native front boiler support (a trapezoidal plate across the frames
        // at z10.52, between the two Gresley lever planes) hid the inside cylinder and the levers
        // clipped through it. Its renderers are hidden while the three-cylinder option is active and
        // restored on every switch. Presentation only: colliders, mass and body recipes are unchanged.
        private const string FrontBoilerSupport = "s282a_front_boiler_support";
        private readonly List<(Renderer Renderer, bool Enabled)> threeCylinderHiddenPlates = new List<(Renderer, bool)>();

        private void HideFrontBoilerSupport()
        {
            foreach (var renderer in loco.GetComponentsInChildren<Renderer>(true))
                if (renderer != null && renderer.name.StartsWith(FrontBoilerSupport, StringComparison.Ordinal))
                {
                    threeCylinderHiddenPlates.Add((renderer, renderer.enabled));
                    renderer.enabled = false;
                }
            if (threeCylinderHiddenPlates.Count == 0) Main.Logger.Warning("Three-cylinder test: the native front boiler support plate was not found to hide.");
        }

        private void RestoreFrontBoilerSupport()
        {
            foreach (var (renderer, enabled) in threeCylinderHiddenPlates) if (renderer != null) renderer.enabled = enabled;
            threeCylinderHiddenPlates.Clear();
            threeCylinderBodyCut?.Restore(); threeCylinderBodyCut = null;
            threeCylinderFrontSteps?.Restore(); threeCylinderFrontSteps = null;
            RestoreAirPump();
        }

        // James, 1 Dec 2026: open the native frame box ahead of the inside piston-rod gland and
        // carry the boiler on thin side plates (ThreeCylinderBodyCut). Runs after the body
        // presentation has shaped s282a_body (PrepareThreeCylinder restored it first).
        private ThreeCylinderBodyCut.Result threeCylinderBodyCut;

        private void CutFrameBox(int id)
        {
            var gland = ThreeCylinderInsideLayout.AxisPoint(ThreeCylinderInsideLayout.CrossheadFrontS + ThreeCylinderInsideLayout.CrossheadHalfLength);
            float cutZ = loco.transform.InverseTransformPoint(driveR.TransformPoint(new Vector3(0f, gland.Y, gland.Z + InsideMotionShift(id)))).z;
            // Plates stop ahead of the equal lever's swing and short of the native air pump.
            // threeCylinderCasingFrontZ is in MovingParts_LOD0's frame (ApplyCylinderCasings).
            var moving = transform.Find("LocoS282A_Body/MovingParts_LOD0") ?? driveR.parent;
            float casingFront = loco.transform.InverseTransformPoint(moving.TransformPoint(new Vector3(0f, 0f, threeCylinderCasingFrontZ))).z;
            // The conjugated gear stands this far further forward (ThreeCylinderInsideMotion.GearAdvance).
            float gearFront = casingFront + ThreeCylinderInsideMotion.GearAdvance(driveR, loco.transform, casingFront, InsideMotionShift(id));
            float leverZ = gearFront + ThreeCylinderValveGear.EqualLeverAhead - ThreeCylinderValveGear.LeverHalfDepth - ThreeCylinderValveGear.LeverEndRadius - .02f;
            float plateFront = Mathf.Min(leverZ, ThreeCylinderBodyCut.AirPumpRearZ - .03f);
            threeCylinderBodyCut = ThreeCylinderBodyCut.Apply(loco, cutZ, plateFront);
            if (threeCylinderBodyCut.Cut == 0) Main.Logger.Warning("Three-cylinder test: the native frame box was not found to open.");
            else Main.Logger.Log($"Three-cylinder test: frame box opened ahead of z{cutZ:F3} on {threeCylinderBodyCut.Cut} body LOD(s); {threeCylinderBodyCut.Plates} boiler support plate(s) to z{plateFront:F3}.");

            // James, 1 Dec 2026: steps forward clear of the 2:1 lever, running board to meet them,
            // front grab rails removed (ThreeCylinderFrontSteps); on the high-speed Mikado the running
            // boards, steps and front grab rails are hidden instead. Contacts follow in both cases.
            bool hide = IsHighSpeed(id);
            float twoToOneFront = gearFront + ThreeCylinderValveGear.TwoToOneLeverAhead + ThreeCylinderValveGear.LeverHalfDepth + ThreeCylinderValveGear.LeverEndRadius;
            float leverY = loco.transform.InverseTransformPoint(driveR.TransformPoint(new Vector3(0f, ThreeCylinderValveGear.NativeValveY, 0f))).y;
            float shift = ThreeCylinderFrontSteps.Shift(twoToOneFront, leverY);
            threeCylinderFrontSteps = ThreeCylinderFrontSteps.Apply(loco, shift, hide);
            var steps = threeCylinderFrontSteps; var contacts = steps.Edit;
            string colliders = $"{steps.Contacts} contact mesh(es): {contacts.Steps} step, {contacts.Rails} grab rail, {contacts.Toolboxes} gear chest, {contacts.Boards} board and {contacts.Brackets} bracket island(s); {steps.LegacyStairs} legacy front stair box(es); gear chest lid: {steps.Lids} renderer(s), {steps.LidColliders} collider(s) (and on each interactables reload)";
            if (hide)
                Main.Logger.Log($"Three-cylinder test (high-speed): running boards ({steps.Boards}), front steps ({steps.Steps}), front grab rails ({steps.Rails}) and gear chest ({steps.Toolboxes}) hidden; {colliders} removed or disabled.");
            else
            {
                float clearance = ThreeCylinderFrontSteps.StepFaceZ(leverY) + shift - twoToOneFront;
                Main.Logger.Log($"Three-cylinder test: front steps {steps.Steps} moved {shift:F3} m forward ({clearance * 1000f:F0} mm ahead of the 2:1 lever at y{leverY:F2}); " +
                    $"running board stretched on {steps.Boards} LOD(s); {steps.Rails} front grab rail and {steps.Toolboxes} gear chest renderer(s) hidden; {colliders} moved, stretched or removed.");
            }
            if (steps.Steps == 0) Main.Logger.Warning("Three-cylinder test: the native front steps were not found.");
            if (steps.Contacts == 0) Main.Logger.Warning("Three-cylinder test: the walkable/item contacts could not be edited; the native steps and rails still collide.");
            if (UsesTwelveSmallCylinderAdvance(id)) MoveAirPumpClearOfLevers(twoToOneFront);
        }

        // James, 2 Dec 2026 (3.1.1): the 2-12-x's low conjugated gear passes through the native air
        // pump (ThreeCylinderBodyCut.AirPumpClearOfLevers). Move the pump forward (and up off the pilot
        // plate) with its steam inlet pipe; stretch its outlet pipe forward from its rear end, which
        // stays at the air tank. The compressor valve and label follow the pump.
        private readonly List<(Transform Part, Vector3 Position, Vector3 Scale, Vector3 AppliedPosition, Vector3 AppliedScale)> threeCylinderAirPump =
            new List<(Transform, Vector3, Vector3, Vector3, Vector3)>();
        private readonly List<Renderer> threeCylinderHiddenPumpPipes = new List<Renderer>();

        private void MoveAirPumpClearOfLevers(float leverFrontZ)
        {
            if (airPump == null || airPumpInputPipe == null || airPumpOutputPipe == null) return;
            if (!CarBounds(airPump, out var pumpMin, out var pumpMax)) { Main.Logger.Warning("Three-cylinder: the native air pump's mesh was not found; it was not moved clear of the levers."); return; }
            var (shift, lift) = ThreeCylinderBodyCut.AirPumpClearOfLevers(pumpMin.z, pumpMax.z, pumpMin.y, leverFrontZ);
            if (shift <= 0f) return;
            var car = loco.transform;
            foreach (var part in new[] { airPump, airPumpInputPipe, airPumpOutputPipe })
            {
                var position = part.localPosition; var scale = part.localScale;
                if (part == airPumpOutputPipe) StretchForward(part, shift);
                else part.position += car.TransformVector(Vector3.forward * shift);
                part.position += car.TransformVector(Vector3.up * lift);
                threeCylinderAirPump.Add((part, position, scale, part.localPosition, part.localScale));
            }
            // James, 16 Dec 2026: the stretched delivery pipe's L-bend ends in the air in front of the
            // lifted pump and connects to nothing. Hide it (every LOD) while the pump is moved.
            foreach (var renderer in loco.GetComponentsInChildren<Renderer>(true))
                if (renderer != null && renderer.name.StartsWith("s282a_air_pump_output_pipe", StringComparison.Ordinal) && renderer.enabled)
                {
                    threeCylinderHiddenPumpPipes.Add(renderer);
                    renderer.enabled = false;
                }
            UpdateExternalControlPositions();
            Main.Logger.Log($"Three-cylinder: air pump moved {shift:F3} m forward and {lift:F3} m up, clear of the 2:1 lever (front z{leverFrontZ:F3}; pump rear z{pumpMin.z:F3} -> z{pumpMin.z + shift:F3}); {threeCylinderHiddenPumpPipes.Count} delivery pipe renderer(s) hidden.");
        }

        private void RestoreAirPump()
        {
            bool moved = false;
            for (int i = threeCylinderAirPump.Count - 1; i >= 0; i--)
            {
                var (part, position, scale, applied, appliedScale) = threeCylinderAirPump[i];
                // Only undo our own pose: arrangement code that has placed the part since keeps its placement.
                if (part == null || part.localPosition != applied || part.localScale != appliedScale) continue;
                part.localPosition = position; part.localScale = scale; moved = true;
            }
            threeCylinderAirPump.Clear();
            foreach (var renderer in threeCylinderHiddenPumpPipes) if (renderer != null) renderer.enabled = true;
            threeCylinderHiddenPumpPipes.Clear();
            if (moved) UpdateExternalControlPositions();
        }

        // A part's mesh bounds in the car's frame.
        private bool CarBounds(Transform part, out Vector3 min, out Vector3 max)
        {
            min = Vector3.positiveInfinity; max = Vector3.negativeInfinity;
            var mesh = part.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) return false;
            var b = mesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var p = loco.transform.InverseTransformPoint(part.TransformPoint(corner));
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            return true;
        }

        // Lengthen a part along the car's forward axis by `shift` metres, its rear end held. Falls back
        // to a plain move when its mesh or its own length axis does not lie along the car.
        private void StretchForward(Transform part, float shift)
        {
            var car = loco.transform;
            var mesh = part.GetComponent<MeshFilter>()?.sharedMesh;
            var along = part.TransformVector(Vector3.forward);
            float alignment = along.sqrMagnitude > 0f ? Vector3.Dot(along.normalized, car.forward) : 0f;
            if (mesh == null || Mathf.Abs(alignment) < .99f) { part.position += car.TransformVector(Vector3.forward * shift); return; }
            var b = mesh.bounds;
            var rear = new Vector3(b.center.x, b.center.y, alignment > 0f ? b.min.z : b.max.z);
            float length = Mathf.Abs(car.InverseTransformVector(part.TransformVector(Vector3.forward * b.size.z)).z);
            if (!(length > .05f)) { part.position += car.TransformVector(Vector3.forward * shift); return; }
            var rearWorld = part.TransformPoint(rear);
            var scale = part.localScale; scale.z *= (length + shift) / length; part.localScale = scale;
            part.position += rearWorld - part.TransformPoint(rear);
        }

        private ThreeCylinderFrontSteps.Result threeCylinderFrontSteps;

        // James, 3 Dec 2026 (3.1.2): every layout without a leading truck (0-x-x and 0-x-x-x) gets the
        // three-cylinder front: steps forward by their own depth, running board stretched to meet them and
        // the front vertical grab rails removed, contacts included. The gear chest stays except on the girder layouts. Undone with the
        // rest of the front on every switch (SuspendThreeCylinder > RestoreFrontBoilerSupport).
        internal static bool HasNoLeadingTruck(int id) => WheelArrangement.LocomotiveWheels(id)[0] == 0;
        // James, 3 Dec 2026 (3.1.2): the 4-6-0 briefly took these too; with its cylinders back at the native face it
        // keeps the native steps and grab rails again, like the 4-6-2.
        internal static bool UsesMovedFrontSteps(int id) => HasNoLeadingTruck(id);

        private void ApplyNoLeadingTruckFront(int id)
        {
            if (structuralNativeStock || !WheelArrangement.IsSupportedId(id) || !UsesMovedFrontSteps(id)) return;
            threeCylinderFrontSteps = ThreeCylinderFrontSteps.Apply(loco, ThreeCylinderFrontSteps.StepShiftM,
                hide: false, gearChest: WheelArrangement.UsesTrucklessGirder(id));
            var steps = threeCylinderFrontSteps; var contacts = steps.Edit;
            Main.Logger.Log($"No leading truck ({WheelArrangement.WheelArrangementNames[id]}): front steps {steps.Steps} moved {ThreeCylinderFrontSteps.StepShiftM:F3} m forward; " +
                $"running board stretched on {steps.Boards} LOD(s); {steps.Rails} front grab rail renderer(s) hidden; {steps.Contacts} contact mesh(es): " +
                $"{contacts.Steps} step, {contacts.Rails} grab rail and {contacts.Boards} board island(s); {steps.LegacyStairs} legacy front stair box(es).");
            if (steps.Steps == 0) Main.Logger.Warning("No leading truck: the native front steps were not found.");
            if (steps.Contacts == 0) Main.Logger.Warning("No leading truck: the walkable/item contacts could not be edited; the native steps and rails still collide.");
        }

        private void SuspendThreeCylinder()
        {
            RestoreFrontBoilerSupport();
            if (threeCylinderMotion != null) { threeCylinderMotion.Dispose(); threeCylinderMotion = null; }
            threeCylinderAudio?.Restore(); threeCylinderAudio = null; threeCylinderReader = null; ThreeCylinderAudioOwners.Remove(this);
            threeCylinderEngine?.Restore();
            SetThreeCylinderCasings(false);
        }

        private ChuffClipsSimReader threeCylinderReader;
        internal static readonly HashSet<WheelRearranger> ThreeCylinderAudioOwners = new HashSet<WheelRearranger>();

        // Live native chuff reader for the main engine: car descendants and car.interior
        // (a separate scene root), excluding Rearranged's own cloned readers.
        private ChuffClipsSimReader LiveChuffReader(ReciprocatingSteamEngine engine)
        {
            foreach (var root in new[] { loco != null ? loco.transform : null, loco != null && loco.interior != null ? loco.interior.transform : null })
                if (root != null)
                    foreach (var controller in root.GetComponentsInChildren<AudioClipSimReadersController>(true))
                        foreach (var reader in (controller.entries ?? Array.Empty<AAudioClipSimReader>()).OfType<ChuffClipsSimReader>())
                            if (reader != null && reader.chuffEventPortId == engine.chuffEventReadOut.id && !ArticulatedEffects.IsOwnedPresentation(reader.transform))
                                return reader;
            return null;
        }

        internal void RefreshThreeCylinderAudio()
        {
            if (!ThreeCylinderActive) return;
            var engine = MainSteamEngine();
            var reader = engine != null ? LiveChuffReader(engine) : null;
            if (reader == null || ReferenceEquals(reader, threeCylinderReader)) return;
            threeCylinderAudio?.Restore();
            threeCylinderAudio = ThreeCylinderAudio.Apply(reader, ThreeCylinderEngine.Cylinders * 2, ThreeCylinderEngine.StockCylinders * 2);
            threeCylinderReader = reader;
            ThreeCylinderAudioOwners.Add(this);
            Main.Logger.Log($"Three-cylinder test: six-beat chuff banks on the native reader; {threeCylinderAudio.ExtendedLoopCurves} loop pitch curve(s) lengthened.");
        }

        internal void ReleaseThreeCylinderAudio(AudioClipSimReadersController controller)
        {
            if (threeCylinderReader == null || controller == null || controller.entries == null ||
                !controller.entries.Contains(threeCylinderReader)) return;
            threeCylinderAudio?.Restore(); threeCylinderAudio = null; threeCylinderReader = null; ThreeCylinderAudioOwners.Remove(this);
        }

        private void ApplyThreeCylinder(int id, float quarteringCycle)
        {
            if (!ThreeCylinderWanted(id)) { ApplyNoLeadingTruckFront(id); return; }
            var engine = MainSteamEngine() ?? throw new InvalidOperationException("Native S282 main steam engine is missing.");
            if (id == (int)WheelArrangementType.s282)
            {
                SetThreeCylinderCasings(true);
                ApplyCylinderCasings(id);
                cylinderCalibration.ApplyGeometry(new[] { engine }, WorkingBoreScale);
            }
            if (float.IsNaN(threeCylinderCasingFrontZ))
                throw new InvalidOperationException("Three-cylinder casings were not remodelled.");
            if (threeCylinderEngine == null) threeCylinderEngine = new ThreeCylinderEngine(engine);
            // The remodelled casings already carry the smaller bore (CylinderCalibration).
            threeCylinderEngine.Apply(keepTotalArea: false);
            ApplyDriverQuartering(quarteringCycle, true, threeCylinder: true);

            // The live audio sits under car.interior and may be initialized later; the
            // AudioClipSimReadersController hooks (ThreeCylinderAudioHooks) cover that.
            RefreshThreeCylinderAudio();

            // Native finishes only: the presented main rod (through its retarget proxy, as
            // FranklinUnitPresentation does) and a visible remodelled outside casing.
            var mainRod = driveR.Find("s282_mech_wheels_connect/s282_mech_push_rod_to_connect");
            var retarget = driveR.GetComponent<DriveRetarget>();
            var presentedRod = mainRod != null && retarget != null ? retarget.PresentedTransform(mainRod) : mainRod;
            var rodMaterial = presentedRod != null ? presentedRod.GetComponent<MeshRenderer>() : null;
            if (rodMaterial == null || rodMaterial.sharedMaterial == null) rodMaterial = mainRod?.GetComponent<MeshRenderer>();
            threeCylinderMotion = ThreeCylinderInsideMotion.Bind(driveR, secondRightDriveWheel, secondLeftDriveWheel, rodMaterial,
                ThreeCylinderCasingRenderer(), renderers => explosionMaterials?.Forget(renderers),
                driveR.Find("s282_mech_cylinder_rod"), driveL.Find("s282_mech_cylinder_rod"), threeCylinderCasingFrontZ, InsideMotionShift(id));
            HideFrontBoilerSupport();
            CutFrameBox(id);

            Main.Logger.Log($"Three-cylinder test on {WheelArrangement.WheelArrangementNames[id]}: {engine.numCylinders} cylinders, bore {engine.cylinderBore:F3} m " +
                $"(casing scale x{ThreeCylinderCasingShape.BoreScale:F3}), 120-degree cranks, {(threeCylinderAudio != null ? "six-beat chuffs" : "six-beat chuffs when the audio loads")}, " +
                $"inside cylinder and Gresley gear (casing front z{threeCylinderCasingFrontZ:F3}); {threeCylinderHiddenPlates.Count} front boiler support renderer(s) hidden.");
        }
    }
}
#endif
