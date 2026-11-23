#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DV.Util;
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
        private Transform eccentricRod, link, die, radiusRod, lever, unionLink, unionArm, valveSpindle, lubricatorArm, lubricatorLink;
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

        private void ValveGear(Transform presentedWheel, MeshRenderer metalSource)
        {
            // Return crank on the crank pin's outer end, turning with the wheel.
            var pinEnd = new Vector3(StirlingLayout.ReturnCrankX, -StirlingLayout.CrankThrow, 0f);
            var returnPin = new Vector3(StirlingLayout.ReturnCrankX, StirlingLayout.ReturnCrankPinY, StirlingLayout.ReturnCrankPinZ);
            var arm = Show(presentedWheel, "Stirling return crank", Box(new Vector3(.05f, .09f, 1f)), metalSource);
            Pose(arm, pinEnd, returnPin);
            var boss = Show(presentedWheel, "Stirling return crank pin",
                FranklinGearMesh.Cylinder("Stirling return crank pin", Vector3.zero, .045f, .045f,
                    StirlingLayout.ReturnCrankX - .03f, StirlingLayout.EccentricRodX + .03f), metalSource);
            boss.localPosition = new Vector3(0f, returnPin.y, returnPin.z);
            eccentricRod = Show(transform, "Stirling eccentric rod", Box(new Vector3(.035f, .055f, 1f)), metalSource);
            link = Show(transform, "Stirling expansion link", Box(new Vector3(.05f, 2f * StirlingLayout.LinkHalfLength, .07f)), metalSource);
            die = Show(transform, "Stirling die block", Box(new Vector3(.06f, .06f, .09f)), metalSource);
            radiusRod = Show(transform, "Stirling radius rod", Box(new Vector3(.03f, .055f, 1f)), metalSource);
            lever = Show(transform, "Stirling combination lever", Box(new Vector3(.035f, .06f, 1f)), metalSource);
            unionArm = Show(transform, "Stirling crosshead drop arm", Box(new Vector3(.035f, .06f, 1f)), metalSource);
            unionLink = Show(transform, "Stirling union link", Box(new Vector3(.03f, .045f, 1f)), metalSource);
            valveSpindle = Show(transform, "Stirling valve spindle", Box(new Vector3(.04f, .04f, 1f)), metalSource);
            lubricatorArm = Show(transform, "Stirling lubricator drive arm", Box(new Vector3(.03f, .04f, 1f)), metalSource);
            lubricatorLink = Show(transform, "Stirling lubricator drive link", Box(new Vector3(.025f, .025f, 1f)), metalSource);
        }

        // Unit-length box (local z) posed between two drive-local points.
        private static void Pose(Transform part, Vector3 a, Vector3 b)
        {
            var d = b - a; float length = d.magnitude;
            part.localPosition = (a + b) * .5f;
            if (length > 1e-5f) part.localRotation = Quaternion.LookRotation(d / length, Vector3.up);
            part.localScale = new Vector3(1f, 1f, Mathf.Max(length, 1e-4f));
        }

        // Link angle (radians, about x) whose foot keeps the eccentric rod's rest length to the return pin.
        private static float SolveLink(Vector3 returnPin)
        {
            float rest = Vector2.Distance(new Vector2(StirlingLayout.LinkPivotY - StirlingLayout.LinkFoot, StirlingLayout.LinkPivotZ),
                new Vector2(StirlingLayout.DriverY, StirlingLayout.DriverZ));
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

        private void PoseValveGear(Quaternion rotation, float sliderZ)
        {
            if (eccentricRod == null) return;
            var centre = new Vector3(0f, StirlingLayout.DriverY, StirlingLayout.DriverZ);
            var returnPin = centre + rotation * new Vector3(0f, StirlingLayout.ReturnCrankPinY, StirlingLayout.ReturnCrankPinZ);
            returnPin.x = StirlingLayout.EccentricRodX;
            float phi = SolveLink(returnPin);
            var pivot = new Vector3(StirlingLayout.LinkX, StirlingLayout.LinkPivotY, StirlingLayout.LinkPivotZ);
            var down = new Vector3(0f, -Mathf.Cos(phi), -Mathf.Sin(phi));
            var foot = pivot + down * StirlingLayout.LinkFoot; foot.x = StirlingLayout.EccentricRodX;
            Pose(eccentricRod, returnPin, foot);
            link.localPosition = pivot;
            link.localRotation = Quaternion.AngleAxis(phi * Mathf.Rad2Deg, Vector3.right);
            var diePoint = pivot - down * StirlingLayout.DieOffset;
            die.localPosition = diePoint; die.localRotation = link.localRotation;
            // Radius rod keeps its length to the lever pin; the lever hangs to the union link.
            var start = new Vector3(StirlingLayout.RadiusRodX, diePoint.y, diePoint.z);
            float dy = StirlingLayout.RadiusRodPinY - start.y;
            var pin = new Vector3(StirlingLayout.LeverX, StirlingLayout.RadiusRodPinY,
                start.z + Mathf.Sqrt(Mathf.Max(StirlingLayout.RadiusRodLength * StirlingLayout.RadiusRodLength - dy * dy, 0f)));
            Pose(radiusRod, start, new Vector3(StirlingLayout.RadiusRodX, pin.y, pin.z));
            var armPoint = new Vector3(StirlingLayout.LeverX, StirlingLayout.UnionArmY, sliderZ + StirlingLayout.UnionArmAhead);
            Pose(unionArm, new Vector3(StirlingLayout.LeverX, StirlingLayout.DriverY, armPoint.z), armPoint);
            float bz = Mathf.Clamp(armPoint.z + StirlingLayout.UnionLinkLength - pin.z, -.9f * StirlingLayout.LeverBelowPin, .9f * StirlingLayout.LeverBelowPin);
            var u = new Vector3(0f, -Mathf.Sqrt(StirlingLayout.LeverBelowPin * StirlingLayout.LeverBelowPin - bz * bz), bz).normalized;
            var bottom = pin + u * StirlingLayout.LeverBelowPin;
            var top = pin - u * StirlingLayout.LeverAbovePin;
            Pose(lever, top, bottom);
            Pose(unionLink, armPoint, bottom);
            // Valve spindle from the lever top into the chest's rear gland.
            var gland = new Vector3(StirlingLayout.LeverX, top.y, Mathf.Max(StirlingLayout.ValveChestRearZ + .02f, top.z + .03f));
            Pose(valveSpindle, top, gland);
            // Lubricator: short arm at the box, linked to the lever just below its pin.
            var q = pin + u * .10f;
            var lp = new Vector3(StirlingLayout.LubricatorArmX, StirlingLayout.LubricatorArmY, StirlingLayout.LubricatorArmZ);
            float swing = Mathf.Clamp((q.z - lp.z) / StirlingLayout.LubricatorArmLength, -.9f, .9f);
            var armEnd = lp + new Vector3(0f, -Mathf.Sqrt(1f - swing * swing), swing) * StirlingLayout.LubricatorArmLength;
            Pose(lubricatorArm, lp, armEnd);
            Pose(lubricatorLink, armEnd, q);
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
            if(crossOil!=null){crossOil.position=crosshead.TransformPoint(StirlingLayout.CrossheadOilOutboard,StirlingLayout.CrossheadOilHeight,0);crossConsumer?.Sync();}
            if(rodOil!=null){rodOil.position=rod.TransformPoint(Quaternion.Euler(15,0,0)*new Vector3(0,StirlingLayout.RodBigEndRadius,0));rodConsumer?.Sync();}
        }

        private void LateUpdate() => Evaluate();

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
