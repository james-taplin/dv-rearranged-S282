#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using L = RearrangedS282.ThreeCylinderInsideLayout;
using P = RearrangedS282.ThreeCylinderParts;

namespace RearrangedS282
{
    // Three-cylinder layouts: the inside cylinder, its motion and the Gresley
    // conjugated gear. Presentation only: the native wheel rotations and valve
    // spindles are the only clocks (no elapsed-time integrator), and nothing here
    // touches a simulation port, the native rods or their Animators. Geometry is
    // ThreeCylinderInsideLayout (native drive metres, mapped through the right
    // drive's matrix each frame) and ThreeCylinderValveGear. The parts live in
    // the drive's unscaled parent: the high-speed drive scales y/z but not x.
    //
    // Detail and finish (27 Nov 2026, James: "don't use shiny default
    // materials, use the existing rod materials"): every part is a detailed
    // ThreeCylinderParts mesh finished with a native material and a measured
    // UV patch of it. Moving gear, bolts and glands use the native connecting
    // rod's material (the presented s282_mech_push_rod_to_connect renderer);
    // the inside cylinder casting and its covers use the outside cylinder
    // casing's own renderer and barrel island. No default or new material.
    [DefaultExecutionOrder(32010)]
    internal sealed class ThreeCylinderInsideMotion : MonoBehaviour, IDisposable
    {
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Transform> parts = new List<Transform>();
        private Transform drive, rightWheel, leftWheel;
        private Transform cylinder, frontCover, rearCover, pistonGland, drainFront, drainRear, guideUpper, guideLower, guideYoke,
            crosshead, pistonRod, rod, axle, pin, webIn, webOut;
        private float scale, scaleX;
        private MeshRenderer rodSource, casingSource;
        private Action<IEnumerable<Renderer>> retire;
        private bool disposed;

        internal IEnumerable<Renderer> Renderers => parts.Where(t => t != null).Select(t => t.GetComponent<Renderer>()).Where(r => r != null);
        internal L.Pose LastPose { get; private set; }

        // Gresley conjugated gear (ThreeCylinderValveGear), present when the native
        // valve spindles and the outside casings' front face are supplied.
        private Transform rightValve, leftValve, carFrame;
        private float casingFrontZ = float.NaN;
        // Gear moved forward of the casings, and the knuckle's drop (ThreeCylinderValveGear.GearAdvance).
        private float gearAdvance, spindleDrop;
        internal float GearAdvanceM => gearAdvance;
        private readonly ThreeCylinderValveGear.MidTracker rightMid = new ThreeCylinderValveGear.MidTracker(),
            leftMid = new ThreeCylinderValveGear.MidTracker();
        private Transform leftExtension, rightExtension, twoToOne, equalLever, link, fulcrumBracket, insideSpindle, insideKnuckle, leftGland, rightGland, insideGland;
        private readonly Transform[] leverPins = new Transform[6];
        internal ThreeCylinderValveGear.Levers LastLevers { get; private set; }
        private const float ExtensionTail = ThreeCylinderValveGear.ExtensionTail,
            SpindleRadius = ThreeCylinderValveGear.SpindleRadius, FrameHalfSpan = ThreeCylinderValveGear.FrameHalfSpan,
            LeverEndRadius = ThreeCylinderValveGear.LeverEndRadius, FulcrumBossRadius = ThreeCylinderValveGear.FulcrumBossRadius, EqualBossRadius = ThreeCylinderValveGear.EqualBossRadius;
        private static readonly Quaternion RodAxis = Quaternion.Euler(15f, 0f, 0f);
        private const float RodSmallEndOffsetX = .084f;

        // rightDrive: the right native drivetrain root. Wheels: the right and left
        // native crank-axle wheels (driver 2), whose rotations set the inside crank.
        // rodMaterial: the presented native connecting rod. casingMaterial: an
        // outside cylinder casing renderer (null: the casting falls back to the rod finish).
        // Valve rods: each drive's s282_mech_cylinder_rod. casingFrontZ: the outside
        // casings' front face in the drive parent's frame (car metres).
        internal static ThreeCylinderInsideMotion Bind(Transform rightDrive, Transform rightCrankWheel, Transform leftCrankWheel,
            MeshRenderer rodMaterial, MeshRenderer casingMaterial, Action<IEnumerable<Renderer>> retirement,
            Transform rightValveRod = null, Transform leftValveRod = null, float casingFrontZ = float.NaN, float driveShift = 0f)
        {
            if (rightDrive == null || rightDrive.parent == null || rightCrankWheel == null || leftCrankWheel == null ||
                rodMaterial == null || rodMaterial.sharedMaterial == null)
                throw new ArgumentException("Inside motion requires the native drive, both crank-axle wheels and the native rod material.");
            var root = new GameObject("[Three-cylinder inside motion]");
            root.layer = rightDrive.gameObject.layer;
            root.transform.SetParent(rightDrive.parent, false);
            var owner = root.AddComponent<ThreeCylinderInsideMotion>();
            owner.enabled = false;
            owner.drive = rightDrive; owner.rightWheel = rightCrankWheel; owner.leftWheel = leftCrankWheel; owner.retire = retirement;
            owner.rodSource = rodMaterial; owner.driveShift = driveShift;
            var car = rightDrive.GetComponentInParent<TrainCar>();
            owner.carFrame = car != null ? car.transform : null;
            owner.casingSource = casingMaterial != null && casingMaterial.sharedMaterial != null ? casingMaterial : null;
            if (rightValveRod != null && leftValveRod != null && !float.IsNaN(casingFrontZ) && !float.IsInfinity(casingFrontZ))
            { owner.rightValve = rightValveRod; owner.leftValve = leftValveRod; owner.casingFrontZ = casingFrontZ; }
            try
            {
                var m = owner.DriveToRoot();
                owner.scale = m.MultiplyVector(Vector3.up).magnitude;
                owner.scaleX = m.MultiplyVector(Vector3.right).magnitude;
                if (!(owner.scale > .1f) || !(owner.scaleX > .1f) || Math.Abs(m.MultiplyVector(Vector3.forward).magnitude - owner.scale) > .001f)
                    throw new InvalidOperationException("Native drive must scale y and z alike.");
                owner.Build();
                owner.Evaluate();
                var lod = root.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.012f, owner.Renderers.ToArray()) });
                var middle = m.MultiplyPoint3x4(new Vector3(0f, L.AxisPoint(L.CylinderFrontS * .5f).Y, L.AxisPoint(L.CylinderFrontS * .5f).Z));
                lod.localReferencePoint = middle;
                lod.size = (L.CylinderFrontS + 2f * L.Throw) * owner.scale + 1f;
                owner.enabled = true;
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        // The crank axle is native driver 2 unless the layout moves the whole inside motion along the drive.
        private float driveShift;
        private Matrix4x4 DriveToRoot() => transform.worldToLocalMatrix * drive.localToWorldMatrix * Matrix4x4.Translate(Vector3.forward * driveShift);
        private float S(float native) => native * scale;
        private float SX(float native) => native * scaleX;

        private void Build()
        {
            float casting = S(L.CylinderFrontS - L.CylinderRearS - 2f * L.CoverThickness), radius = S(L.CylinderRadius);
            cylinder = Show("Inside cylinder", P.InsideCylinderCasting(casting, radius));
            frontCover = Show("Inside cylinder front cover", P.Cover(radius, true));
            rearCover = Show("Inside cylinder rear cover", P.Cover(radius, false));
            pistonGland = Show("Inside piston-rod gland", P.Gland(S(.034f)));
            drainFront = Show("Inside cylinder drain cock", P.DrainCock(S(.10f)));
            drainRear = Show("Inside cylinder drain cock", P.DrainCock(S(.10f)));
            BuildBay();
            float guideLength = S(L.GuideFrontS - L.GuideRearS);
            guideUpper = Show("Inside slidebar", P.SlideBar(guideLength, S(L.CrossheadHalfWidth), S(L.GuideHalfThickness)));
            guideLower = Show("Inside slidebar", P.SlideBar(guideLength, S(L.CrossheadHalfWidth), S(L.GuideHalfThickness)));
            guideYoke = Show("Inside guide yoke", P.GuideYoke(SX(.18f), S(L.CrossheadHalfHeight + 2f * L.GuideHalfThickness) + .02f, S(.05f)));
            crosshead = Show("Inside crosshead", P.Crosshead(S(L.CrossheadHalfLength), S(L.CrossheadHalfHeight), S(L.CrossheadHalfWidth)));
            pistonRod = Show("Inside piston rod", P.Rod(P.Finish.Rod, S(.034f), 0f, S(L.PistonOffset)));
            // FranklinRodMesh is authored on its measured 15-degree bearing axis, with the
            // small end .084 m to +x of the big end; Evaluate turns it back onto the line
            // and centres it (as StirlingMotion does). Same native rod patch as Franklin.
            rod = ShowMesh("Inside connecting rod", FranklinRodMesh.CreateWithSection(RodAxis * Vector3.forward * S(L.RodLength),
                S(L.RodBigEndRadius), S(L.RodSmallEndRadius), S(L.RodWebHalfHeight), SX(.045f), SX(.028f)), P.Finish.Rod);
            float half = SX(L.WheelInnerFaceX), inner = SX(L.PinHalfLength + 2f * L.WebHalfThickness);
            var axlePart = P.Lathe(P.Finish.Rod, new[] { new Vector2(-half, S(L.AxleRadius)), new Vector2(-inner, S(L.AxleRadius)),
                new Vector2(-inner, S(L.AxleRadius) * 1.25f), new Vector2(-inner + .01f, S(L.AxleRadius) * 1.25f) }, 20);
            axlePart.Append(P.Lathe(P.Finish.Rod, new[] { new Vector2(inner - .01f, S(L.AxleRadius) * 1.25f), new Vector2(inner, S(L.AxleRadius) * 1.25f),
                new Vector2(inner, S(L.AxleRadius)), new Vector2(half, S(L.AxleRadius)) }, 20));
            axle = Show("Inside crank axle", axlePart);
            pin = Show("Inside crank pin", P.Lathe(P.Finish.Rod, new[] { new Vector2(-SX(L.PinHalfLength), S(L.PinRadius) * 1.15f),
                new Vector2(-SX(L.PinHalfLength) + .01f, S(L.PinRadius)), new Vector2(SX(L.PinHalfLength) - .01f, S(L.PinRadius)),
                new Vector2(SX(L.PinHalfLength), S(L.PinRadius) * 1.15f) }, 20));
            webIn = Show("Inside crank web", P.CrankWeb(S(L.Throw), S(L.PinRadius) * 1.7f, S(L.AxleRadius) * 1.6f, SX(L.WebHalfThickness)));
            webOut = Show("Inside crank web", P.CrankWeb(S(L.Throw), S(L.PinRadius) * 1.7f, S(L.AxleRadius) * 1.6f, SX(L.WebHalfThickness)));
            if (rightValve != null) BuildValveGear();
        }

        private float ValveX => Mathf.Abs(transform.InverseTransformPoint(rightValve.position).x);
        private float ValveY => transform.InverseTransformPoint(rightValve.position).y;

        private void BuildValveGear()
        {
            const float D = ThreeCylinderValveGear.LeverHalfDepth;
            float x = ValveX, r = S(SpindleRadius);
            // James, 2 Dec 2026: the gear moves forward until the inside spindle has the stock length;
            // the outside extensions lengthen back to their glands; the knuckle drops the spindle's
            // joint onto the inside cylinder's axis line, so the spindle lies at the cylinder's angle.
            gearAdvance = GearAdvance(drive, transform, casingFrontZ, driveShift);
            {
                var mm = DriveToRoot(); var coverC = InsideCoverCentre(mm);
                var axisV = mm.MultiplyVector(new Vector3(0f, L.Axis.Y, L.Axis.Z)).normalized;
                float hingeZ = casingFrontZ + gearAdvance + ThreeCylinderValveGear.EqualLeverAhead - P.UJointHingeBack(r);
                spindleDrop = ThreeCylinderValveGear.SpindleDrop(ValveY, hingeZ, coverC.y, coverC.z, axisV.y, axisV.z);
            }
            leftExtension = Show("Conjugated gear left spindle extension", P.SpindleExtension(ThreeCylinderValveGear.TwoToOneLeverAhead + ExtensionTail + gearAdvance, r));
            rightExtension = Show("Conjugated gear right spindle extension", P.SpindleExtension(ThreeCylinderValveGear.EqualLeverAhead + ExtensionTail + gearAdvance, r));
            // The inside spindle hangs from a universal joint on the equal lever and runs down to the
            // centre of the inside cylinder's front cover.
            var cover = InsideCoverCentre(DriveToRoot());
            var hingeMid = new Vector3(0f, ValveY - spindleDrop, casingFrontZ + gearAdvance + ThreeCylinderValveGear.EqualLeverAhead - P.UJointHingeBack(r));
            insideSpindle = Show("Conjugated gear inside valve spindle", P.UJointSpindle(ThreeCylinderValveGear.InsideSpindleLength((hingeMid - cover).magnitude, scale), r));
            insideKnuckle = Show("Conjugated gear inside spindle universal joint", P.UJointKnuckle(r, spindleDrop));
            // Levers in their own frames: the 2:1 lever about its fulcrum (long arm to -x),
            // the equal lever about its centre (right end +x, inside end -x).
            twoToOne = Show("Conjugated gear 2:1 lever", P.Lever(new Vector2(-x, 0f), new Vector2(x * .5f, 0f), Vector2.zero, D, LeverEndRadius, FulcrumBossRadius));
            equalLever = Show("Conjugated gear equal lever", P.Lever(new Vector2(x * .5f, 0f), new Vector2(-x * .5f, 0f), Vector2.zero, D, LeverEndRadius, EqualBossRadius));
            link = Show("Conjugated gear link", P.LeverLink(ThreeCylinderValveGear.TwoToOneLeverAhead - ThreeCylinderValveGear.EqualLeverAhead, D, .04f));
            // The stretcher rests on the pilot plate and the pedestal reaches up to the lever's fork.
            float deckY = carFrame != null
                ? transform.InverseTransformPoint(carFrame.TransformPoint(new Vector3(0f, ThreeCylinderValveGear.PilotDeckTop, 0f))).y
                : ValveY - ThreeCylinderValveGear.FulcrumRise - ThreeCylinderValveGear.StretcherHalfThickness;
            var bracket = ThreeCylinderValveGear.FulcrumBracketTo(ValveY, deckY);
            fulcrumBracket = Show("Conjugated gear fulcrum bracket", P.FulcrumBracket(SX(FrameHalfSpan), bracket.Rise, D, FulcrumBossRadius,
                bracket.StretcherHalfThickness, bracket.Pedestal > 0f));
            leftGland = Show("Conjugated gear spindle gland", P.Gland(r));
            rightGland = Show("Conjugated gear spindle gland", P.Gland(r));
            insideGland = Show("Conjugated gear inside spindle gland", P.Gland(r));
            for (int i = 0; i < leverPins.Length; i++)
                leverPins[i] = Show("Conjugated gear pin", P.JointPin(ThreeCylinderValveGear.PinRadius, D + .02f));
        }

        private static float NativeTurns(Transform wheel)
        {
            var d = wheel.localRotation * Vector3.down;
            return ThreeCylinderValveGear.Turns(d.y, d.z);
        }

        // Yaw about y that turns local +x onto the x-z direction (dx, dz).
        private static Quaternion Yaw(ThreeCylinderValveGear.XZ d) =>
            Quaternion.AngleAxis(-(float)Math.Atan2(d.Z, d.X) * Mathf.Rad2Deg, Vector3.up);

        private void EvaluateValveGear(Matrix4x4 m)
        {
            if (rightValve == null || leftValve == null || twoToOne == null) return;
            rightMid.Add(NativeTurns(rightWheel), rightValve.localPosition.z);
            leftMid.Add(NativeTurns(leftWheel), leftValve.localPosition.z);
            float Displacement(Transform valve, ThreeCylinderValveGear.MidTracker mid) =>
                m.MultiplyVector(new Vector3(0f, 0f, valve.localPosition.z - mid.Mid(ThreeCylinderValveGear.DefaultMidZ))).z;
            var levers = ThreeCylinderValveGear.Solve(Displacement(leftValve, leftMid), Displacement(rightValve, rightMid), ValveX, casingFrontZ + gearAdvance);
            LastLevers = levers;
            float y = ValveY;
            Vector3 Pt(ThreeCylinderValveGear.XZ p) => new Vector3(p.X, y, p.Z);
            Place(leftExtension, Pt(levers.LeftSpindle), Quaternion.identity);
            Place(rightExtension, Pt(levers.RightSpindle), Quaternion.identity);
            // Universal joint: the knuckle follows the lever end; the spindle swings about its cross
            // pin to the front cover's centre, through a swivel gland that follows it (the lever end
            // travels fore-aft, so the spindle's angle changes: up to about 10 degrees on the high-speed Mikado).
            var tip = Pt(new ThreeCylinderValveGear.XZ(0f, levers.InsideTip.Z));
            float hingeBack = P.UJointHingeBack(S(SpindleRadius));
            var hinge = tip - Vector3.forward * hingeBack - Vector3.up * spindleDrop;
            var cover = InsideCoverCentre(m);
            Place(insideKnuckle, tip, Quaternion.identity);
            Place(insideSpindle, hinge, Quaternion.LookRotation(hinge - cover, Vector3.up));
            Place(insideGland, cover, Quaternion.LookRotation(hinge - cover, Vector3.up));
            Place(twoToOne, Pt(levers.Fulcrum), Yaw(levers.ShortEnd - levers.LeftTip));
            Place(equalLever, Pt(levers.EqualCentre), Yaw(levers.RightTip - levers.EqualCentre));
            Place(link, Pt(levers.EqualCentre), Quaternion.identity);
            Place(fulcrumBracket, Pt(levers.Fulcrum), Quaternion.identity);
            Place(leftGland, new Vector3(-ValveX, y, casingFrontZ), Quaternion.identity);
            Place(rightGland, new Vector3(ValveX, y, casingFrontZ), Quaternion.identity);
            var points = new[] { levers.LeftTip, levers.Fulcrum, levers.ShortEnd, levers.EqualCentre, levers.RightTip, levers.InsideTip };
            for (int i = 0; i < points.Length; i++) Place(leverPins[i], Pt(points[i]), Quaternion.identity);
        }

        // Centre of the inside cylinder's front cover face (its boss), in the root frame:
        // where the angled inside spindle's gland seats.
        private Vector3 InsideCoverCentre(Matrix4x4 m)
        {
            var joint = Point(m, L.AxisPoint(L.CylinderFrontS - L.CoverThickness));
            var axis = m.MultiplyVector(new Vector3(0f, L.Axis.Y, L.Axis.Z)).normalized;
            return joint + axis * P.DomeFront;
        }

        // James, 2 Dec 2026: the inside cylinder bay (ThreeCylinderParts.Bay), built in the car frame
        // from this layout's cylinder placement and shown in place; it does not move.
        private void BuildBay()
        {
            var m = DriveToRoot();
            var rootToCar = carFrame != null ? carFrame.worldToLocalMatrix * transform.localToWorldMatrix : Matrix4x4.identity;
            var rear = rootToCar.MultiplyPoint3x4(Point(m, L.AxisPoint(L.CylinderRearS + L.CoverThickness)));
            var front = rootToCar.MultiplyPoint3x4(Point(m, L.AxisPoint(L.CylinderFrontS - L.CoverThickness)));
            var axis = rootToCar.MultiplyVector(m.MultiplyVector(new Vector3(0f, L.Axis.Y, L.Axis.Z))).normalized;
            var bay = P.Bay(rear, front, axis, S(L.CylinderRadius), scale, SX(FrameHalfSpan), SX(.18f));
            var frame = Show("Inside cylinder bay frames", bay.Frame);
            var plumbing = Show("Inside cylinder bay plumbing", bay.Plumbing);
            var at = carFrame != null ? transform.InverseTransformPoint(carFrame.position) : Vector3.zero;
            var turn = carFrame != null ? Quaternion.Inverse(transform.rotation) * carFrame.rotation : Quaternion.identity;
            Place(frame, at, turn); Place(plumbing, at, turn);
        }

        // How far the conjugated gear moves forward of the outside casings (casingFrontZ, in frame's
        // coordinates) for the inside spindle's stock length; shared with the front steps and plates.
        internal static float GearAdvance(Transform drive, Transform frame, float casingFrontZ, float driveShift = 0f)
        {
            var m = frame.worldToLocalMatrix * drive.localToWorldMatrix * Matrix4x4.Translate(Vector3.forward * driveShift);
            var axis = m.MultiplyVector(new Vector3(0f, L.Axis.Y, L.Axis.Z)).normalized;
            var joint = L.AxisPoint(L.CylinderFrontS - L.CoverThickness);
            var cover = m.MultiplyPoint3x4(new Vector3(0f, joint.Y, joint.Z)) + axis * P.DomeFront;
            float scale = m.MultiplyVector(Vector3.up).magnitude;
            return ThreeCylinderValveGear.GearAdvance(cover.z, axis.z, casingFrontZ, P.UJointHingeBack(ThreeCylinderValveGear.SpindleRadius * scale));
        }

        private Vector3 Point(Matrix4x4 m, L.YZ p, float x = 0f) => m.MultiplyPoint3x4(new Vector3(x, p.Y, p.Z));
        private static L.YZ Crank(Transform wheel)
        {
            var d = wheel.localRotation * Vector3.down;
            return new L.YZ(d.y, d.z);
        }

        internal void Evaluate()
        {
            if (disposed || drive == null || rightWheel == null || leftWheel == null) return;
            var m = DriveToRoot();
            var direction = L.InsideDirection(Crank(rightWheel), Crank(leftWheel));
            var pose = L.Solve(direction);
            LastPose = pose;
            var axisRoot = m.MultiplyVector(new Vector3(0f, L.Axis.Y, L.Axis.Z)).normalized;
            var upRoot = m.MultiplyVector(new Vector3(0f, L.AxisUp.Y, L.AxisUp.Z)).normalized;
            var along = Quaternion.LookRotation(axisRoot, upRoot);
            var alongX = along * Quaternion.Euler(0f, -90f, 0f); // lathe parts run along their local x
            // Fixed casting, covers, glands, cocks and guides.
            float mid = (L.CylinderRearS + L.CylinderFrontS) * .5f;
            Place(cylinder, Point(m, L.AxisPoint(mid)), alongX);
            Place(rearCover, Point(m, L.AxisPoint(L.CylinderRearS + L.CoverThickness)), alongX);
            Place(frontCover, Point(m, L.AxisPoint(L.CylinderFrontS - L.CoverThickness)), alongX);
            Place(pistonGland, Point(m, L.AxisPoint(L.CylinderRearS + L.CoverThickness)) - axisRoot * P.DomeRear, along * Quaternion.Euler(0f, 180f, 0f));
            var down = along * Quaternion.Euler(0f, 0f, -90f);
            float barrel = L.CylinderRadius;
            Place(drainFront, Point(m, L.AxisPoint(L.CylinderFrontS - .12f) - L.AxisUp * barrel), down);
            Place(drainRear, Point(m, L.AxisPoint(L.CylinderRearS + .12f) - L.AxisUp * barrel), down);
            float guideMid = (L.GuideRearS + L.GuideFrontS) * .5f, offset = L.CrossheadHalfHeight + L.GuideHalfThickness;
            Place(guideUpper, Point(m, L.AxisPoint(guideMid) + L.AxisUp * offset), along);
            Place(guideLower, Point(m, L.AxisPoint(guideMid) - L.AxisUp * offset), along);
            Place(guideYoke, Point(m, L.AxisPoint(L.GuideFrontS - .03f)), along);
            // Moving parts.
            var cross = Point(m, pose.Crosshead);
            var pinRoot = Point(m, pose.Pin);
            Place(crosshead, cross, along);
            Place(pistonRod, cross, alongX);
            Place(rod, pinRoot - Vector3.right * (RodSmallEndOffsetX * .5f), Quaternion.LookRotation(cross - pinRoot, upRoot) * Quaternion.Inverse(RodAxis));
            var centre = Point(m, L.CrankCentre);
            Place(axle, centre, Quaternion.identity);
            Place(pin, pinRoot, Quaternion.identity);
            var webRotation = Quaternion.FromToRotation(Vector3.up, (pinRoot - centre).normalized);
            float webX = SX(L.PinHalfLength + L.WebHalfThickness);
            Place(webIn, centre - Vector3.right * webX, webRotation);
            Place(webOut, centre + Vector3.right * webX, webRotation);
            EvaluateValveGear(m);
        }

        private static void Place(Transform part, Vector3 position, Quaternion rotation)
        {
            part.localPosition = position; part.localRotation = rotation;
        }

        // One failure stops the presentation with a single log entry, never a per-frame flood.
        private void LateUpdate()
        {
            try { Evaluate(); }
            catch (Exception ex) { enabled = false; Main.Logger.LogException("Three-cylinder inside motion stopped", ex); }
        }

        private Transform Show(string name, P.Part part)
        {
            var mesh = new Mesh { name = "[Three-cylinder] " + name };
            if (part.Vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(part.Vertices); mesh.SetUVs(0, part.Uv); mesh.SetTriangles(part.Triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return ShowMesh(name, mesh, part.Finish);
        }

        // Native material only: the rod finish samples the native rod face; the casing finish
        // the outside casing's barrel island (falling back to the rod finish if no casing renderer).
        private Transform ShowMesh(string name, Mesh mesh, P.Finish finish)
        {
            meshes.Add(mesh);
            if ((finish == P.Finish.Casing || finish == P.Finish.Frame) && casingSource == null) finish = P.Finish.Rod;
            var patch = P.For(finish);
            var uv = mesh.uv;
            for (int i = 0; i < uv.Length; i++) uv[i] = patch.Map(uv[i]);
            mesh.uv = uv; mesh.RecalculateTangents();
            var source = finish == P.Finish.Casing || finish == P.Finish.Frame ? casingSource : rodSource;
            var go = new GameObject(name); go.layer = gameObject.layer;
            var part = go.transform; part.SetParent(transform, false); parts.Add(part);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.shadowCastingMode = source.shadowCastingMode; renderer.receiveShadows = source.receiveShadows;
            renderer.lightProbeUsage = source.lightProbeUsage; renderer.reflectionProbeUsage = source.reflectionProbeUsage;
            // James, 2 Dec 2026: the inside bay lagged time-of-day lighting by seconds. The car's native
            // NonAABBReflectionProbeSampler (DV.ReflectionProbes) sets every car renderer's probeAnchor
            // to an override that follows the car's current reflection-probe area, once, at Awake; parts
            // made later sampled the probes at their own bounds instead. Share the native part's anchor.
            renderer.probeAnchor = source.probeAnchor;
            return part;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true; enabled = false;
            retire?.Invoke(Renderers.ToArray());
            foreach (var part in parts) if (part != null) { part.gameObject.SetActive(false); Object.Destroy(part.gameObject); }
            parts.Clear();
            foreach (var mesh in meshes) if (mesh != null) Object.Destroy(mesh);
            meshes.Clear();
            gameObject.SetActive(false); Object.Destroy(gameObject);
        }
        private void OnDestroy() => Dispose();
    }
}
#endif
