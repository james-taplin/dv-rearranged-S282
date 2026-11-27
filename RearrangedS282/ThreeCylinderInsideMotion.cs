#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using L = RearrangedS282.ThreeCylinderInsideLayout;

namespace RearrangedS282
{
    // Three-cylinder layouts, step 4 (27 Nov 2026): the inside cylinder, guides,
    // crosshead, piston rod, connecting rod and crank axle. Presentation only:
    // the native wheel rotations are the only clock (no elapsed-time integrator),
    // and nothing here touches a simulation port, the native rods or their
    // Animators. Geometry is ThreeCylinderInsideLayout in native drive metres,
    // mapped through the right drive's matrix each frame. The parts live in the
    // drive's unscaled parent: the high-speed drive scales y/z but not x, which
    // would squash round sections if they were children of the drive.
    [DefaultExecutionOrder(32010)]
    internal sealed class ThreeCylinderInsideMotion : MonoBehaviour, IDisposable
    {
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Transform> parts = new List<Transform>();
        private Transform drive, rightWheel, leftWheel;
        private Transform cylinder, frontCover, rearCover, guideUpper, guideLower, guideYoke, crosshead, pistonRod, rod, axle, pin, webIn, webOut;
        private float scale, scaleX;
        private Action<IEnumerable<Renderer>> retire;
        private bool disposed;

        internal IEnumerable<Renderer> Renderers => parts.Where(t => t != null).Select(t => t.GetComponent<Renderer>()).Where(r => r != null);
        internal L.Pose LastPose { get; private set; }

        // Step 5: Gresley conjugated gear (ThreeCylinderValveGear), present when the
        // native valve spindles and the outside casings' front face are supplied.
        private Transform rightValve, leftValve;
        private float casingFrontZ = float.NaN;
        private readonly ThreeCylinderValveGear.MidTracker rightMid = new ThreeCylinderValveGear.MidTracker(),
            leftMid = new ThreeCylinderValveGear.MidTracker();
        private Transform leftExtension, rightExtension, twoToOne, equalLever, link, fulcrumBracket, insideSpindle, leftGland, rightGland;
        private readonly Transform[] leverPins = new Transform[6];
        internal ThreeCylinderValveGear.Levers LastLevers { get; private set; }
        private const float ExtensionTail = .25f;
        private static readonly Quaternion RodAxis = Quaternion.Euler(15f, 0f, 0f);
        private const float RodSmallEndOffsetX = .084f;

        // rightDrive: the right native drivetrain root. Wheels: the right and left
        // native crank-axle wheels (driver 2), whose rotations set the inside crank.
        // Valve rods: each drive's s282_mech_cylinder_rod. casingFrontZ: the outside
        // casings' front face in the drive parent's frame (car metres).
        internal static ThreeCylinderInsideMotion Bind(Transform rightDrive, Transform rightCrankWheel, Transform leftCrankWheel,
            MeshRenderer metalSource, Action<IEnumerable<Renderer>> retirement,
            Transform rightValveRod = null, Transform leftValveRod = null, float casingFrontZ = float.NaN)
        {
            if (rightDrive == null || rightDrive.parent == null || rightCrankWheel == null || leftCrankWheel == null ||
                metalSource == null || metalSource.sharedMaterial == null)
                throw new ArgumentException("Inside motion requires the native drive, both crank-axle wheels and a material source.");
            var root = new GameObject("[Three-cylinder inside motion]");
            root.layer = rightDrive.gameObject.layer;
            root.transform.SetParent(rightDrive.parent, false);
            var owner = root.AddComponent<ThreeCylinderInsideMotion>();
            owner.enabled = false;
            owner.drive = rightDrive; owner.rightWheel = rightCrankWheel; owner.leftWheel = leftCrankWheel; owner.retire = retirement;
            if (rightValveRod != null && leftValveRod != null && !float.IsNaN(casingFrontZ) && !float.IsInfinity(casingFrontZ))
            { owner.rightValve = rightValveRod; owner.leftValve = leftValveRod; owner.casingFrontZ = casingFrontZ; }
            try
            {
                var m = owner.DriveToRoot();
                owner.scale = m.MultiplyVector(Vector3.up).magnitude;
                owner.scaleX = m.MultiplyVector(Vector3.right).magnitude;
                if (!(owner.scale > .1f) || !(owner.scaleX > .1f) || Math.Abs(m.MultiplyVector(Vector3.forward).magnitude - owner.scale) > .001f)
                    throw new InvalidOperationException("Native drive must scale y and z alike.");
                owner.Build(metalSource);
                owner.Evaluate();
                var lod = root.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.012f, owner.Renderers.ToArray()) });
                // Whole inside engine, independent of the first sampled pose.
                var middle = m.MultiplyPoint3x4(new Vector3(0f, L.AxisPoint(L.CylinderFrontS * .5f).Y, L.AxisPoint(L.CylinderFrontS * .5f).Z));
                lod.localReferencePoint = middle;
                lod.size = (L.CylinderFrontS + 2f * L.Throw) * owner.scale;
                owner.enabled = true;
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private Matrix4x4 DriveToRoot() => transform.worldToLocalMatrix * drive.localToWorldMatrix;
        private float S(float native) => native * scale;
        private float SX(float native) => native * scaleX;

        private void Build(MeshRenderer metal)
        {
            float cylinderLength = S(L.CylinderFrontS - L.CylinderRearS - 2f * L.CoverThickness);
            cylinder = Show("Inside cylinder", FranklinGearMesh.Cylinder("Inside cylinder", Vector3.zero, S(L.CylinderRadius), S(L.CylinderRadius),
                -cylinderLength * .5f, cylinderLength * .5f), metal, true);
            float cover = S(L.CylinderRadius + .012f), coverHalf = S(L.CoverThickness) * .5f;
            frontCover = Show("Inside cylinder front cover", FranklinGearMesh.Cylinder("Inside cylinder cover", Vector3.zero, cover, cover, -coverHalf, coverHalf), metal);
            rearCover = Show("Inside cylinder rear cover", FranklinGearMesh.Cylinder("Inside cylinder cover", Vector3.zero, cover, cover, -coverHalf, coverHalf), metal);
            float guideLength = S(L.GuideFrontS - L.GuideRearS);
            guideUpper = Show("Inside slidebar", Box(new Vector3(S(2f * L.CrossheadHalfWidth), S(2f * L.GuideHalfThickness), guideLength)), metal);
            guideLower = Show("Inside slidebar", Box(new Vector3(S(2f * L.CrossheadHalfWidth), S(2f * L.GuideHalfThickness), guideLength)), metal);
            guideYoke = Show("Inside guide yoke", Box(new Vector3(SX(.36f), S(2f * (L.CrossheadHalfHeight + 2f * L.GuideHalfThickness) + .04f), S(.05f))), metal);
            crosshead = Show("Inside crosshead", Box(new Vector3(S(2f * L.CrossheadHalfWidth), S(2f * L.CrossheadHalfHeight), S(2f * L.CrossheadHalfLength))), metal);
            float rodRadius = S(.034f);
            pistonRod = Show("Inside piston rod", FranklinGearMesh.Cylinder("Inside piston rod", Vector3.zero, rodRadius, rodRadius, 0f, S(L.PistonOffset)), metal);
            // FranklinRodMesh is authored on its measured 15-degree bearing axis, with the
            // small end .084 m to +x of the big end; Evaluate turns it back onto the line
            // and centres it (as StirlingMotion does).
            rod = Show("Inside connecting rod", FranklinRodMesh.CreateWithSection(RodAxis * Vector3.forward * S(L.RodLength),
                S(L.RodBigEndRadius), S(L.RodSmallEndRadius), S(L.RodWebHalfHeight), SX(.045f), SX(.028f)), metal);
            float half = SX(L.WheelInnerFaceX);
            axle = Show("Inside crank axle", FranklinGearMesh.Cylinder("Inside crank axle", Vector3.zero, S(L.AxleRadius), S(L.AxleRadius), -half, -SX(L.PinHalfLength + 2f * L.WebHalfThickness)), metal);
            Show(axle, "Inside crank axle", FranklinGearMesh.Cylinder("Inside crank axle", Vector3.zero, S(L.AxleRadius), S(L.AxleRadius), SX(L.PinHalfLength + 2f * L.WebHalfThickness), half), metal);
            pin = Show("Inside crank pin", FranklinGearMesh.Cylinder("Inside crank pin", Vector3.zero, S(L.PinRadius), S(L.PinRadius), -SX(L.PinHalfLength), SX(L.PinHalfLength)), metal);
            var web = new Vector3(SX(2f * L.WebHalfThickness), S(L.Throw + L.AxleRadius + L.PinRadius), S(2f * L.WebHalfWidth));
            webIn = Show("Inside crank web", Box(web), metal);
            webOut = Show("Inside crank web", Box(web), metal);
            if (rightValve != null) BuildValveGear(metal);
        }

        private float ValveX => Mathf.Abs(transform.InverseTransformPoint(rightValve.position).x);
        private float ValveY => transform.InverseTransformPoint(rightValve.position).y;

        private void BuildValveGear(MeshRenderer metal)
        {
            const float G = ThreeCylinderValveGear.LeverHalfWidth, D = ThreeCylinderValveGear.LeverHalfDepth;
            float x = ValveX, spindle = S(.03f);
            Mesh Rod(string name, float length) => FranklinGearMesh.Cylinder(name, Vector3.zero, spindle, spindle, -length, 0f);
            leftExtension = Show("Conjugated gear left spindle extension", Rod("Spindle extension", ThreeCylinderValveGear.TwoToOneLeverAhead + ExtensionTail), metal);
            rightExtension = Show("Conjugated gear right spindle extension", Rod("Spindle extension", ThreeCylinderValveGear.EqualLeverAhead + ExtensionTail), metal);
            insideSpindle = Show("Conjugated gear inside valve spindle", Rod("Inside valve spindle", ThreeCylinderValveGear.EqualLeverAhead + 1f), metal);
            twoToOne = Show("Conjugated gear 2:1 lever", Box(new Vector3(2f * G, 2f * D, 1.5f * x + .12f)), metal);
            equalLever = Show("Conjugated gear equal lever", Box(new Vector3(2f * G, 2f * D, x + .12f)), metal);
            link = Show("Conjugated gear link", Box(new Vector3(.04f, .06f, ThreeCylinderValveGear.TwoToOneLeverAhead - ThreeCylinderValveGear.EqualLeverAhead + .06f)), metal);
            fulcrumBracket = Show("Conjugated gear fulcrum bracket", Box(new Vector3(.14f, .24f, .10f)), metal);
            // Step 6: tail-rod glands on the outside valve chest fronts, where the extensions leave the casings.
            float gland = S(.055f);
            leftGland = Show("Conjugated gear spindle gland", FranklinGearMesh.Cylinder("Spindle gland", Vector3.zero, gland, gland, 0f, .07f), metal);
            rightGland = Show("Conjugated gear spindle gland", FranklinGearMesh.Cylinder("Spindle gland", Vector3.zero, gland, gland, 0f, .07f), metal);
            for (int i = 0; i < leverPins.Length; i++)
            {
                float r = ThreeCylinderValveGear.PinRadius;
                leverPins[i] = Show("Conjugated gear pin", FranklinGearMesh.Cylinder("Lever pin", Vector3.zero, r, r, -D - .015f, D + .015f), metal);
            }
        }

        private static float NativeTurns(Transform wheel)
        {
            var d = wheel.localRotation * Vector3.down;
            return ThreeCylinderValveGear.Turns(d.y, d.z);
        }

        private void EvaluateValveGear(Matrix4x4 m)
        {
            if (rightValve == null || leftValve == null || twoToOne == null) return;
            rightMid.Add(NativeTurns(rightWheel), rightValve.localPosition.z);
            leftMid.Add(NativeTurns(leftWheel), leftValve.localPosition.z);
            float Displacement(Transform valve, ThreeCylinderValveGear.MidTracker mid) =>
                m.MultiplyVector(new Vector3(0f, 0f, valve.localPosition.z - mid.Mid(ThreeCylinderValveGear.DefaultMidZ))).z;
            var levers = ThreeCylinderValveGear.Solve(Displacement(leftValve, leftMid), Displacement(rightValve, rightMid), ValveX, casingFrontZ);
            LastLevers = levers;
            float y = ValveY;
            Vector3 P(ThreeCylinderValveGear.XZ p) => new Vector3(p.X, y, p.Z);
            Quaternion Along(ThreeCylinderValveGear.XZ a, ThreeCylinderValveGear.XZ b) => Quaternion.LookRotation(P(b) - P(a), Vector3.up);
            var forwardX = Quaternion.Euler(0f, -90f, 0f); // FranklinGearMesh cylinders run along x
            Place(leftExtension, P(levers.LeftSpindle), forwardX);
            Place(rightExtension, P(levers.RightSpindle), forwardX);
            Place(insideSpindle, P(new ThreeCylinderValveGear.XZ(0f, levers.InsideTip.Z)), forwardX);
            Place(twoToOne, Vector3.Lerp(P(levers.LeftTip), P(levers.ShortEnd), .5f), Along(levers.LeftTip, levers.ShortEnd));
            Place(equalLever, Vector3.Lerp(P(levers.RightTip), P(levers.InsideTip), .5f), Along(levers.RightTip, levers.InsideTip));
            Place(link, Vector3.Lerp(P(levers.ShortEnd), P(levers.EqualCentre), .5f), Quaternion.identity);
            Place(fulcrumBracket, P(levers.Fulcrum) + Vector3.down * .07f, Quaternion.identity);
            Place(leftGland, new Vector3(-ValveX, y, casingFrontZ), forwardX * Quaternion.Euler(0f, 180f, 0f));
            Place(rightGland, new Vector3(ValveX, y, casingFrontZ), forwardX * Quaternion.Euler(0f, 180f, 0f));
            var pinUp = Quaternion.Euler(0f, 0f, 90f);
            var points = new[] { levers.LeftTip, levers.Fulcrum, levers.ShortEnd, levers.EqualCentre, levers.RightTip, levers.InsideTip };
            for (int i = 0; i < points.Length; i++) Place(leverPins[i], P(points[i]), pinUp);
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
            var alongX = along * Quaternion.Euler(0f, -90f, 0f); // FranklinGearMesh cylinders run along x
            // Fixed casting, covers and guides.
            float mid = (L.CylinderRearS + L.CylinderFrontS) * .5f;
            Place(cylinder, Point(m, L.AxisPoint(mid)), alongX);
            Place(rearCover, Point(m, L.AxisPoint(L.CylinderRearS + L.CoverThickness * .5f)), alongX);
            Place(frontCover, Point(m, L.AxisPoint(L.CylinderFrontS - L.CoverThickness * .5f)), alongX);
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
            var dirRoot = (pinRoot - centre).normalized;
            var webRotation = Quaternion.FromToRotation(Vector3.up, dirRoot);
            var webCentre = Vector3.Lerp(centre, pinRoot, .5f);
            float webX = SX(L.PinHalfLength + L.WebHalfThickness);
            Place(webIn, webCentre - Vector3.right * webX, webRotation);
            Place(webOut, webCentre + Vector3.right * webX, webRotation);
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

        private Transform Show(string name, Mesh mesh, MeshRenderer source, bool bodyPaint = false) => Show(transform, name, mesh, source, bodyPaint);

        // Same native texture islands as StirlingMotion: the measured bare-steel
        // tyre strip for gear, the boiler skin inset for the cylinder casting.
        private Transform Show(Transform parent, string name, Mesh mesh, MeshRenderer source, bool bodyPaint = false)
        {
            meshes.Add(mesh);
            var uv = mesh.uv;
            for (int i = 0; i < uv.Length; i++) uv[i] = bodyPaint
                ? new Vector2(.225f + uv[i].x * .075f, .270f + uv[i].y * .040f)
                : new Vector2(.155f + uv[i].x * .040f, .917f + uv[i].y * .002f);
            mesh.uv = uv;
            mesh.RecalculateTangents();
            var go = new GameObject(name); go.layer = parent.gameObject.layer;
            var part = go.transform; part.SetParent(parent, false); parts.Add(part);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.shadowCastingMode = source.shadowCastingMode; renderer.receiveShadows = source.receiveShadows;
            renderer.lightProbeUsage = source.lightProbeUsage; renderer.reflectionProbeUsage = source.reflectionProbeUsage;
            return part;
        }

        private static Mesh Box(Vector3 size)
        {
            var h = size * .5f;
            var corners = new[] {
                new Vector3(-h.x,-h.y,-h.z),new Vector3(h.x,-h.y,-h.z),new Vector3(h.x,h.y,-h.z),new Vector3(-h.x,h.y,-h.z),
                new Vector3(-h.x,-h.y,h.z),new Vector3(h.x,-h.y,h.z),new Vector3(h.x,h.y,h.z),new Vector3(-h.x,h.y,h.z) };
            var faces = new[] { new[] {0,3,2,1},new[] {4,5,6,7},new[] {0,1,5,4},new[] {3,7,6,2},new[] {0,4,7,3},new[] {1,2,6,5} };
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            foreach (var face in faces)
            {
                int start = vertices.Count;
                foreach (int i in face) vertices.Add(corners[i]);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
                triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 3);
            }
            var mesh = new Mesh { name = "Inside motion block" };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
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
