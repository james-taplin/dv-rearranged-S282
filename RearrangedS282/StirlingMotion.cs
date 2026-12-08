#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DV.Util;
using DV.Simulation.Ports;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // The existing native wheel quaternion is the only clock. A larger axle
    // cannot use the stock crosshead height/stroke unchanged; use the same
    // fixed-length slider construction already proven by FranklinUnitPresentation.
    [DefaultExecutionOrder(32010)]
    internal sealed class StirlingMotion : MonoBehaviour, IDisposable
    {
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<Transform> parts = new List<Transform>();
        private Transform sourceWheel, wheel, rod, crosshead;
        private Action<IEnumerable<Renderer>> retire;
        private bool disposed;
        private readonly Dictionary<Transform,Vector3> oilOriginal=new Dictionary<Transform,Vector3>();
        private Transform crossOil,rodOil;
        // Walschaerts-style gear and lubricator drive (James, 23 Nov 2026 polish).
        private PositionSyncConsumer crossConsumer,rodConsumer;
        internal void BindOil(PositionSyncProvider provider,PositionSyncConsumer consumer)
        {
            if(provider.transform.parent==null||!provider.transform.IsChildOf(transform.parent))return;
            if(provider.name!="Oiling1"&&provider.name!="Oiling2")return;
            if(!oilOriginal.ContainsKey(provider.transform))oilOriginal.Add(provider.transform,provider.transform.localPosition);
            if(provider.name=="Oiling1"){crossOil=provider.transform;crossConsumer=consumer;}
            else {rodOil=provider.transform;rodConsumer=consumer;}
            Evaluate();
        }
        internal IEnumerable<Renderer> Renderers => parts.Where(t => t != null).Select(t => t.GetComponent<Renderer>())
            .Concat(new[] { wheel != null ? wheel.GetComponent<Renderer>() : null }).Where(r => r != null).Distinct();

        internal static StirlingMotion Bind(Transform drive, Transform nativeWheel, Transform presentedWheel,
            MeshRenderer metalSource, bool showAxle, Action<IEnumerable<Renderer>> retirement)
        {
            if (drive == null || nativeWheel == null || presentedWheel == null || metalSource == null || metalSource.sharedMaterial == null)
                throw new ArgumentException("Stirling motion requires its native phase and material sources.");
            var root = new GameObject("[Stirling fixed motion]");
            root.layer = drive.gameObject.layer;
            root.transform.SetParent(drive, false);
            var owner = root.AddComponent<StirlingMotion>();
            owner.enabled = false;
            owner.sourceWheel = nativeWheel;
            owner.wheel = presentedWheel;
            owner.retire = retirement;
            try
            {
                var far = Quaternion.Euler(15f, 0f, 0f) * Vector3.forward * StirlingLayout.RodLength;
                owner.rod = owner.Show(owner.transform, "Stirling rigid connecting rod",
                    FranklinRodMesh.CreateWithSection(far, StirlingLayout.RodBigEndRadius, StirlingLayout.RodSmallEndRadius,
                        StirlingLayout.RodWebHalfHeight, .045f, .025f), metalSource);
                owner.FixedGear(metalSource);
                owner.ValveGear(presentedWheel, metalSource);
                owner.crosshead = owner.Show(owner.transform, "Stirling crosshead", Box(new Vector3(.18f, .14f, .22f)), metalSource);
                var piston = owner.Show(owner.crosshead, "Stirling piston rod",
                    FranklinGearMesh.Cylinder("Stirling piston rod", Vector3.zero, .027f, .027f, .08f, 1.40f), metalSource);
                piston.localRotation = Quaternion.Euler(0f, -90f, 0f);
                var pin = owner.Show(presentedWheel, "Stirling crank pin",
                    FranklinGearMesh.Cylinder("Stirling crank pin", new Vector3(0f, -StirlingLayout.CrankThrow, 0f), .0595f, .0595f, .89f, 1.12f), metalSource);
                if (showAxle)
                    owner.Show(presentedWheel, "Stirling single rigid axle",
                        FranklinGearMesh.Cylinder("Stirling single rigid axle", Vector3.zero, .105f, .105f, -.80f, .80f), metalSource);
                owner.Evaluate();
                // Include the persistent wheel and its pin in one coherent
                // presentation LOD; no native LOD array is overwritten.
                var lod = root.AddComponent<LODGroup>();
                var renderers = owner.parts.Where(t => t != null).Select(t => t.GetComponent<Renderer>())
                    .Concat(new[] { presentedWheel.GetComponent<Renderer>() }).Where(r => r != null).Distinct().ToArray();
                lod.SetLODs(new[] { new LOD(.012f, renderers) });
                // Full wheel envelope and full .68m crosshead travel. Bounds do
                // not depend on whichever native animation pose was sampled first.
                lod.localReferencePoint = new Vector3(.75f, StirlingLayout.DriverY, 7.02f);
                lod.size = 6.8f;
                owner.enabled = true;
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private void FixedGear(MeshRenderer metalSource)
        {
            var cylinder = Show(transform, "Stirling fixed cylinder",
                FranklinGearMesh.Cylinder("Stirling cylinder", Vector3.zero, StirlingLayout.CylinderRadius,
                    StirlingLayout.CylinderRadius, -StirlingLayout.CylinderLength * .5f, StirlingLayout.CylinderLength * .5f), metalSource, true);
            cylinder.localPosition = new Vector3(StirlingLayout.CrossheadPlaneX, StirlingLayout.DriverY, StirlingLayout.CylinderZ);
            cylinder.localRotation = Quaternion.Euler(0f, -90f, 0f);
            foreach (float end in new[] { -.5f, .5f })
            {
                float z = end * StirlingLayout.CylinderLength;
                var cover = Show(cylinder, "Stirling cylinder end cover",
                    FranklinGearMesh.Cylinder("Stirling cylinder cover", Vector3.zero,
                        StirlingLayout.CylinderRadius + .008f, StirlingLayout.CylinderRadius + .008f, z - .016f, z + .016f), metalSource);
            }
            foreach (float z in new[] { StirlingLayout.CylinderCockFrontZ, StirlingLayout.CylinderCockRearZ })
            {
                var outlet = Show(transform, "Stirling cylinder cock outlet",
                    FranklinGearMesh.Cylinder("Stirling cock spigot", Vector3.zero, .028f, .028f, 0f, .075f), metalSource);
                outlet.localPosition = new Vector3(StirlingLayout.CrossheadPlaneX, StirlingLayout.CylinderCockY, z);
                outlet.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Show(outlet, "Stirling cylinder cock flange",
                    FranklinGearMesh.Cylinder("Stirling cock flange", Vector3.zero, .045f, .045f, .058f, .075f), metalSource);
            }
            float guideLength = StirlingLayout.GuideFrontZ - StirlingLayout.GuideRearZ;
            float guideZ = (StirlingLayout.GuideFrontZ + StirlingLayout.GuideRearZ) * .5f;
            foreach (float y in new[] { -.115f, .115f })
            {
                var rail = Show(transform, "Stirling fixed slidebar", Box(new Vector3(.13f, .055f, guideLength)), metalSource);
                rail.localPosition = new Vector3(StirlingLayout.CrossheadPlaneX, StirlingLayout.DriverY + y, guideZ);
            }
            foreach (float x in new[] { -.14f, .14f })
            {
                var bracket = Show(transform, "Stirling fixed guide bracket", Box(new Vector3(.04f, .31f, .065f)), metalSource);
                bracket.localPosition = new Vector3(StirlingLayout.CrossheadPlaneX + x, StirlingLayout.DriverY, StirlingLayout.GuideFrontZ - .02f);
            }
        }

        // James, 23 Nov 2026: chunky gear. Each link is a forged rod: bossed eyes at both
        // pins joined by a deep web; every joint carries a pin with a washer and nut.
        private struct Link { internal Transform Part; internal float Length; }
        private Link eccentric, radius, combination, drop, union, lubLink, lubArm, liftArm, liftLink, reachRod;
        private Transform liftShaftPin, liftLinkPin, reachPin;
        // Native reverser: the drive Animator's Cutoff parameter and the reader that maps the port into it.
        private Animator cutoffAnimator; private AnimatorPortReader cutoffReader; private bool rightHand;
        private Transform cheekIn, cheekOut, die, valveRod, valveCrosshead;
        private readonly List<Transform> pins = new List<Transform>();
        private Transform footPin, diePin, leverPin, leverTopPin, leverBottomPin, armPin, lubArmPin, lubLinkPin;

        private static Mesh LinkMesh(string name, float length, float r0, float r1, float web, float half)
        {
            var parts = new List<CombineInstance>();
            void Add(Mesh m) => parts.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
            Add(FranklinGearMesh.Cylinder(name + " eye", Vector3.zero, r0, r0, -half, half));
            Add(FranklinGearMesh.Cylinder(name + " eye", new Vector3(0f, 0f, length), r1, r1, -half, half));
            // Boss faces stand proud of the web; the web tapers from eye to eye.
            Add(FranklinGearMesh.Cylinder(name + " boss", Vector3.zero, r0 * .62f, r0 * .62f, -half - .012f, half + .012f));
            Add(FranklinGearMesh.Cylinder(name + " boss", new Vector3(0f, 0f, length), r1 * .62f, r1 * .62f, -half - .012f, half + .012f));
            var web0 = Box(new Vector3(half * 1.4f, web * 2f, length));
            var v = web0.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                float t = v[i].z / length + .5f; // 0 at the first eye, 1 at the second
                v[i] = new Vector3(v[i].x, v[i].y * Mathf.Lerp(1f, .78f, t), v[i].z + length * .5f);
            }
            web0.vertices = v; web0.RecalculateNormals(); web0.RecalculateBounds();
            Add(web0);
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            mesh.RecalculateBounds();
            foreach (var part in parts) Object.Destroy(part.mesh);
            return mesh;
        }

        private Link MakeLink(Transform parent, string name, float length, float r0, float r1, float web, float half, MeshRenderer source)
            => new Link { Part = Show(parent, name, LinkMesh(name, length, r0, r1, web, half), source), Length = length };

        private Transform MakePin(Transform parent, string name, float x, float radius, float span, MeshRenderer source)
        {
            var pin = Show(parent, name, FranklinGearMesh.Cylinder(name, Vector3.zero, radius, radius, x - span, x + span), source);
            Show(pin, name + " washer", FranklinGearMesh.Cylinder(name + " washer", Vector3.zero, radius * 1.7f, radius * 1.7f, x + span - .012f, x + span), source);
            Show(pin, name + " nut", FranklinGearMesh.Cylinder(name + " nut", Vector3.zero, radius * 1.25f, radius * 1.25f, x + span, x + span + .022f), source);
            pins.Add(pin);
            return pin;
        }

        private void ValveGear(Transform presentedWheel, MeshRenderer metalSource)
        {
            // Return crank on the crank pin's outer end, turning with the wheel.
            var pinEnd = new Vector3(StirlingLayout.ReturnCrankX, -StirlingLayout.CrankThrow, 0f);
            var returnPin = new Vector3(StirlingLayout.ReturnCrankX, StirlingLayout.ReturnCrankPinY, StirlingLayout.ReturnCrankPinZ);
            var crank = MakeLink(presentedWheel, "Stirling return crank", Vector3.Distance(pinEnd, returnPin), .10f, .075f, .06f, .04f, metalSource);
            crank.Part.localPosition = pinEnd;
            crank.Part.localRotation = Quaternion.LookRotation(returnPin - pinEnd, Vector3.up);
            var rp = MakePin(presentedWheel, "Stirling return crank pin", StirlingLayout.EccentricRodX, .04f, .055f, metalSource);
            rp.localPosition = new Vector3(0f, returnPin.y, returnPin.z);

            float eccentricLength = Vector2.Distance(new Vector2(StirlingLayout.LinkPivotY - StirlingLayout.LinkFoot, StirlingLayout.LinkPivotZ),
                new Vector2(StirlingLayout.DriverY, StirlingLayout.DriverZ));
            eccentric = MakeLink(transform, "Stirling eccentric rod", eccentricLength, .085f, .06f, .045f, .03f, metalSource);
            // Expansion link: two curved-faced cheeks either side of the die.
            cheekIn = Show(transform, "Stirling expansion link cheek", LinkMesh("Stirling expansion link cheek", 2f * StirlingLayout.LinkHalfLength, .06f, .06f, .055f, .015f), metalSource);
            cheekOut = Show(transform, "Stirling expansion link cheek", LinkMesh("Stirling expansion link cheek", 2f * StirlingLayout.LinkHalfLength, .06f, .06f, .055f, .015f), metalSource);
            die = Show(transform, "Stirling die block", Box(new Vector3(.05f, .075f, .11f)), metalSource);
            radius = MakeLink(transform, "Stirling radius rod", StirlingLayout.RadiusRodLength, .065f, .06f, .045f, .028f, metalSource);
            combination = MakeLink(transform, "Stirling combination lever", StirlingLayout.LeverAbovePin + StirlingLayout.LeverBelowPin, .06f, .065f, .05f, .03f, metalSource);
            drop = MakeLink(transform, "Stirling crosshead drop arm", StirlingLayout.DriverY - StirlingLayout.UnionArmY, .075f, .06f, .055f, .032f, metalSource);
            union = MakeLink(transform, "Stirling union link", StirlingLayout.UnionLinkLength, .055f, .055f, .04f, .025f, metalSource);
            valveRod = Show(transform, "Stirling valve spindle", FranklinGearMesh.Cylinder("Stirling valve spindle", Vector3.zero, .03f, .03f, -.5f, .5f), metalSource);
            valveCrosshead = Show(transform, "Stirling valve crosshead", Box(new Vector3(.08f, .10f, .13f)), metalSource);
            lubArm = MakeLink(transform, "Stirling lubricator drive arm", StirlingLayout.LubricatorArmLength, .04f, .032f, .025f, .018f, metalSource);
            lubLink = MakeLink(transform, "Stirling lubricator drive link", .30f, .032f, .032f, .02f, .015f, metalSource);
            footPin = MakePin(transform, "Stirling link foot pin", StirlingLayout.EccentricRodX, .035f, .05f, metalSource);
            diePin = MakePin(transform, "Stirling die pin", StirlingLayout.RadiusRodX, .035f, .05f, metalSource);
            leverPin = MakePin(transform, "Stirling lever pin", StirlingLayout.LeverX, .035f, .05f, metalSource);
            leverTopPin = MakePin(transform, "Stirling lever top pin", StirlingLayout.LeverX, .03f, .045f, metalSource);
            leverBottomPin = MakePin(transform, "Stirling lever bottom pin", StirlingLayout.LeverX, .035f, .05f, metalSource);
            armPin = MakePin(transform, "Stirling union arm pin", StirlingLayout.LeverX, .035f, .05f, metalSource);
            lubArmPin = MakePin(transform, "Stirling lubricator arm pin", StirlingLayout.LubricatorArmX, .022f, .035f, metalSource);
            lubLinkPin = MakePin(transform, "Stirling lubricator link pin", StirlingLayout.LeverX, .022f, .035f, metalSource);
            // Reverser: lifting arm (with its upper reach-rod arm) on the weighshaft, lifting link to the radius rod.
            liftArm = MakeLink(transform, "Stirling lifting arm", StirlingLayout.LiftArmLength + StirlingLayout.ReachArmLength, .06f, .05f, .045f, .028f, metalSource);
            liftLink = MakeLink(transform, "Stirling lifting link", .20f, .045f, .045f, .035f, .022f, metalSource);
            liftShaftPin = MakePin(transform, "Stirling lifting arm boss", StirlingLayout.LiftArmX, .045f, .04f, metalSource);
            liftLinkPin = MakePin(transform, "Stirling lifting link pin", StirlingLayout.LiftLinkX, .03f, .05f, metalSource);
            var drive = transform.parent;
            rightHand = drive != null && drive.localScale.x > 0f;
            if (rightHand)
            {
                reachRod = MakeLink(transform, "Stirling reach rod", StirlingLayout.LiftShaftZ - StirlingLayout.ReachRodRearZ, .045f, .05f, .03f, .02f, metalSource);
                reachPin = MakePin(transform, "Stirling reach rod pin", (StirlingLayout.ReachRodX + StirlingLayout.LiftArmX) * .5f, .028f, .08f, metalSource);
            }
            cutoffAnimator = drive != null ? drive.GetComponent<Animator>() : null;
            cutoffReader = drive != null ? drive.GetComponents<AnimatorPortReader>().FirstOrDefault(r => r.parameterName == "Cutoff") : null;
        }

        // A link built along +z from its first eye, aimed from a to b (stretched only by any small length drift).
        private static void Aim(Link link, Vector3 a, Vector3 b, Vector3 up)
        {
            var d = b - a; float length = d.magnitude;
            link.Part.localPosition = a;
            if (length > 1e-5f) link.Part.localRotation = Quaternion.LookRotation(d / length, up);
            link.Part.localScale = new Vector3(1f, 1f, length > 1e-5f ? length / link.Length : 1f);
        }

        // Link angle (radians, about x) whose foot keeps the eccentric rod's rest length to the return pin.
        private float SolveLink(Vector3 returnPin)
        {
            float rest = eccentric.Length;
            float F(float phi)
            {
                float y = StirlingLayout.LinkPivotY - StirlingLayout.LinkFoot * Mathf.Cos(phi);
                float z = StirlingLayout.LinkPivotZ - StirlingLayout.LinkFoot * Mathf.Sin(phi);
                return Vector2.Distance(new Vector2(y, z), new Vector2(returnPin.y, returnPin.z)) - rest;
            }
            float lo = -1.2f, hi = 1.2f, flo = F(lo);
            for (int i = 0; i < 30; i++)
            {
                float mid = (lo + hi) * .5f, fm = F(mid);
                if (Mathf.Sign(fm) == Mathf.Sign(flo)) { lo = mid; flo = fm; } else hi = mid;
            }
            return (lo + hi) * .5f;
        }

        // -1 full back .. 1 full forward; forward full gear when no native reader exists.
        private float Reverser()
        {
            if (cutoffAnimator == null || cutoffReader == null || Mathf.Abs(cutoffReader.valueMultiplier) < 1e-6f) return 1f;
            float value = (cutoffAnimator.GetFloat("Cutoff") - cutoffReader.valueOffset) / cutoffReader.valueMultiplier;
            return float.IsNaN(value) ? 1f : Mathf.Clamp(value, -1f, 1f);
        }

        private void PoseValveGear(Quaternion rotation, float sliderZ)
        {
            if (eccentric.Part == null) return;
            float reverser = Reverser();
            var centre = new Vector3(0f, StirlingLayout.DriverY, StirlingLayout.DriverZ);
            var returnPin = centre + rotation * new Vector3(0f, StirlingLayout.ReturnCrankPinY, StirlingLayout.ReturnCrankPinZ);
            returnPin.x = StirlingLayout.EccentricRodX;
            float phi = SolveLink(returnPin);
            var pivot = new Vector3(StirlingLayout.LinkX, StirlingLayout.LinkPivotY, StirlingLayout.LinkPivotZ);
            var down = new Vector3(0f, -Mathf.Cos(phi), -Mathf.Sin(phi));
            var foot = pivot + down * StirlingLayout.LinkFoot; foot.x = StirlingLayout.EccentricRodX;
            Aim(eccentric, returnPin, foot, Vector3.up);
            footPin.localPosition = new Vector3(0f, foot.y, foot.z);
            // Cheeks run from the link's top to its foot end, either side of the die.
            var linkTop = pivot - down * StirlingLayout.LinkHalfLength;
            foreach (var (cheek, x) in new[] { (cheekIn, StirlingLayout.LinkX - .04f), (cheekOut, StirlingLayout.LinkX + .04f) })
            {
                cheek.localPosition = new Vector3(x, linkTop.y, linkTop.z);
                cheek.localRotation = Quaternion.LookRotation(down, Vector3.forward);
            }
            var diePoint = pivot - down * (StirlingLayout.DieTravel * reverser);
            die.localPosition = diePoint; die.localRotation = Quaternion.LookRotation(Vector3.forward, -down);
            diePin.localPosition = new Vector3(0f, diePoint.y, diePoint.z);
            // Radius rod keeps its length to the lever pin; the lever hangs to the union link.
            var start = new Vector3(StirlingLayout.RadiusRodX, diePoint.y, diePoint.z);
            float dy = StirlingLayout.RadiusRodPinY - start.y;
            var pin = new Vector3(StirlingLayout.LeverX, StirlingLayout.RadiusRodPinY,
                start.z + Mathf.Sqrt(Mathf.Max(StirlingLayout.RadiusRodLength * StirlingLayout.RadiusRodLength - dy * dy, 0f)));
            Aim(radius, start, new Vector3(StirlingLayout.RadiusRodX, pin.y, pin.z), Vector3.up);
            leverPin.localPosition = new Vector3(0f, pin.y, pin.z);
            // Lifting arm turns with the reverser; its link hangs to the radius rod near the die.
            float swing = StirlingLayout.LiftArmSwingDeg * Mathf.Deg2Rad * reverser;
            var shaft = new Vector3(StirlingLayout.LiftArmX, StirlingLayout.LiftShaftY, StirlingLayout.LiftShaftZ);
            var armDir = new Vector3(0f, -Mathf.Cos(swing), Mathf.Sin(swing));
            var armLow = shaft + armDir * StirlingLayout.LiftArmLength;
            var armHigh = shaft - armDir * StirlingLayout.ReachArmLength;
            Aim(liftArm, armHigh, armLow, Vector3.forward);
            liftShaftPin.localPosition = new Vector3(0f, shaft.y, shaft.z);
            var radiusDir = (new Vector3(StirlingLayout.RadiusRodX, pin.y, pin.z) - start).normalized;
            var hanger = start + radiusDir * StirlingLayout.RadiusRodHanger; hanger.x = StirlingLayout.LiftLinkX;
            var liftTop = new Vector3(StirlingLayout.LiftLinkX, armLow.y, armLow.z);
            Aim(liftLink, liftTop, hanger, Vector3.forward);
            liftLinkPin.localPosition = new Vector3(0f, liftTop.y, liftTop.z);
            if (reachRod.Part != null)
            {
                // The reach rod runs back from the arm's upper end to its cab guide, moving with it.
                var front = new Vector3(StirlingLayout.ReachRodX, armHigh.y, armHigh.z);
                var rear = new Vector3(StirlingLayout.ReachRodX, StirlingLayout.ReachRodY, armHigh.z - reachRod.Length);
                Aim(reachRod, rear, front, Vector3.up);
                reachPin.localPosition = new Vector3(0f, armHigh.y, armHigh.z);
            }
            var armPoint = new Vector3(StirlingLayout.LeverX, StirlingLayout.UnionArmY, sliderZ + StirlingLayout.UnionArmAhead);
            Aim(drop, new Vector3(StirlingLayout.LeverX, StirlingLayout.DriverY, armPoint.z), armPoint, Vector3.forward);
            armPin.localPosition = new Vector3(0f, armPoint.y, armPoint.z);
            float bz = Mathf.Clamp(armPoint.z + StirlingLayout.UnionLinkLength - pin.z, -.9f * StirlingLayout.LeverBelowPin, .9f * StirlingLayout.LeverBelowPin);
            var u = new Vector3(0f, -Mathf.Sqrt(StirlingLayout.LeverBelowPin * StirlingLayout.LeverBelowPin - bz * bz), bz).normalized;
            var bottom = pin + u * StirlingLayout.LeverBelowPin;
            var top = pin - u * StirlingLayout.LeverAbovePin;
            Aim(combination, top, bottom, Vector3.forward);
            leverTopPin.localPosition = new Vector3(0f, top.y, top.z);
            leverBottomPin.localPosition = new Vector3(0f, bottom.y, bottom.z);
            Aim(union, armPoint, bottom, Vector3.up);
            // Valve crosshead on the lever top; spindle into the chest's rear gland.
            valveCrosshead.localPosition = top;
            var gland = new Vector3(StirlingLayout.LeverX, top.y, Mathf.Max(StirlingLayout.ValveChestRearZ + .02f, top.z + .07f));
            valveRod.localPosition = new Vector3(0f, top.y, (top.z + gland.z) * .5f);
            valveRod.localRotation = Quaternion.Euler(0f, -90f, 0f);
            valveRod.localScale = new Vector3(Mathf.Max(gland.z - top.z, .02f), 1f, 1f);
            valveRod.localPosition = new Vector3(StirlingLayout.LeverX, top.y, (top.z + gland.z) * .5f);
            // Lubricator: short arm at the box, linked to the lever just below its pin.
            var q = pin + u * .10f;
            var lp = new Vector3(StirlingLayout.LubricatorArmX, StirlingLayout.LubricatorArmY, StirlingLayout.LubricatorArmZ);
            float lubSwing = Mathf.Clamp((q.z - lp.z) / StirlingLayout.LubricatorArmLength, -.9f, .9f);
            var armEnd = lp + new Vector3(0f, -Mathf.Sqrt(1f - lubSwing * lubSwing), lubSwing) * StirlingLayout.LubricatorArmLength;
            Aim(lubArm, lp, armEnd, Vector3.forward);
            Aim(lubLink, armEnd, q, Vector3.up);
            lubArmPin.localPosition = new Vector3(0f, lp.y, lp.z);
            lubLinkPin.localPosition = new Vector3(0f, q.y, q.z);
        }

        private Transform Show(Transform parent, string name, Mesh mesh, MeshRenderer source, bool bodyPaint = false)
        {
            meshes.Add(mesh);
            // Measured native wheel tyre strip. The inherited Franklin patch
            // is painted red on DVRTNew, not bare steel; stay inside this island.
            // Cylinder paint samples an inset of the measured native boiler
            // skin (mesh4717 triangles1120/1136..1154). It follows the same native
            // livery material as the steel gear, rather than a fixed green swatch.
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

        internal void Evaluate()
        {
            if (disposed || sourceWheel == null || wheel == null) return;
            // Retain each native side's own phase, including its quartering and
            // network/slip updates. There is no elapsed-time integrator here.
            var rotation = sourceWheel.localRotation;
            wheel.localRotation = rotation;
            var crank = rotation * new Vector3(0f, -StirlingLayout.CrankThrow, 0f);
            float pinY = StirlingLayout.DriverY + crank.y;
            float pinZ = StirlingLayout.DriverZ + crank.z;
            float sliderZ = StirlingLayout.SliderZ(pinY, pinZ);
            float dy = StirlingLayout.DriverY - pinY, dz = sliderZ - pinZ;
            rod.localPosition = new Vector3(StirlingLayout.RodPlaneX, pinY, pinZ);
            rod.localRotation = Quaternion.AngleAxis(Mathf.Atan2(-dy, dz) * Mathf.Rad2Deg - 15f, Vector3.right);
            crosshead.localPosition = new Vector3(StirlingLayout.CrossheadPlaneX, StirlingLayout.DriverY, sliderZ);
            PoseValveGear(rotation, sliderZ);
            // Oil cups can be rebuilt (destroying their consumers) while this motion runs.
            // C# ?. does not see a destroyed Unity object as null: use Unity's own check
            // and forget the dead consumer until BindOil supplies the new one.
            if(crossOil!=null){crossOil.position=crosshead.TransformPoint(StirlingLayout.CrossheadOilOutboard,StirlingLayout.CrossheadOilHeight,0);if(crossConsumer!=null)crossConsumer.Sync();else crossConsumer=null;}
            if(rodOil!=null){rodOil.position=rod.TransformPoint(Quaternion.Euler(15,0,0)*new Vector3(0,StirlingLayout.RodBigEndRadius,0));if(rodConsumer!=null)rodConsumer.Sync();else rodConsumer=null;}
        }

        // One failure stops the presentation with a single log entry, never a per-frame flood.
        private void LateUpdate()
        {
            try { Evaluate(); }
            catch (Exception ex) { enabled = false; Main.Logger.LogException("Stirling motion stopped", ex); }
        }

        internal Vector3 CrankCentre => rod != null ? rod.position : Vector3.zero;
        internal Vector3 CrossheadCentre => crosshead != null ? crosshead.position : Vector3.zero;

        public void Dispose()
        {
            if (disposed) return;
            disposed = true; enabled = false;
            foreach(var pose in oilOriginal)if(pose.Key!=null)pose.Key.localPosition=pose.Value;
            oilOriginal.Clear();crossConsumer=rodConsumer=null;
            retire?.Invoke(parts.Where(t => t != null).Select(t => t.GetComponent<Renderer>()).Where(r => r != null).ToArray());
            foreach (var part in parts) if (part != null) { part.gameObject.SetActive(false); Object.Destroy(part.gameObject); }
            parts.Clear();
            foreach (var mesh in meshes) if (mesh != null) Object.Destroy(mesh);
            meshes.Clear();
            gameObject.SetActive(false); Object.Destroy(gameObject);
        }
        private void OnDestroy() => Dispose();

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
            var mesh = new Mesh { name = "Stirling crosshead block" };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
    }
}
#endif
