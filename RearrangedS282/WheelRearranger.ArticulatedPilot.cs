#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private readonly List<Action> pilotUndo = new List<Action>();
        private readonly List<(Transform root, Transform frame)> pilotFollowers = new List<(Transform, Transform)>();

        // Bind last, after LMS MovePilot, the body recipe and the truckless step edit.
        // Like the split rails, the complete nose belongs to the leading ENGINE. A
        // steering pony or four-wheel truck has an additional degree of freedom.
        private void BindArticulatedPilot(int id)
        {
            float advance = BodyLayout?.BodyAdvance ?? 0f;
            var level = splitLoco.parent;
            var box = RequireArticulatedPart(splitLoco, "s282a_frame_box_front");
            FitPilotMesh(box, PilotBox);
            // The grab rails used to bridge the moving steps and fixed boiler. Hide both split
            // detail levels, keeping the boiler side rails. Where the rails are still shown
            // (not 0-x-x fronts), rebuild the detailed one as pilot posts and a smokebox rail.
            // The Fat Fellow's widened smokebox would bury that rail, so it keeps none.
            var posts = new List<Transform>();
            foreach (var rail in level.parent.GetComponentsInChildren<MeshRenderer>(true))
                if (rail.name == "s282a_handrail_f" && rail.enabled)
                {
                    if (rail.transform.parent == splitLoco && !WheelArrangement.IsFatFellow(id))
                    {
                        railSource = rail.transform;
                        pilotPosts = DivideFrontRail(rail, true);
                        smokeboxRail = DivideFrontRail(rail, false);
                        posts.Add(pilotPosts);
                    }
                    pilotUndo.Add(() => { if (rail != null) rail.enabled = true; });
                    rail.enabled = false;
                }
            foreach (var name in new[] { "s282a_steps_l", "s282a_steps_r" })
                DivideSteps(splitLoco.Find(name));

            // The articulated LOD policy retains detail to far cull. LMS nests
            // frame and tubes under one root. Leave the slab and saddle on the boiler.
            CarryPilot(RequireArticulatedPart(splitLoco, "s282a_pilot"), articulatedFrontRoot);
            CarryPilot(box, articulatedFrontRoot);
            if (frontTruck?.Frame != null) AddTruckPivot(box, frontTruck.Frame);
            if (WheelArrangement.UsesArticulatedGirder(id)) AddSpringFrame(box);
            // James, 15 Dec 2026: the front support's fixed sole bar (BodyLengthMesh.BuildTrucklessGirder)
            // bears on wear plates raised on the frame rails (after the truck pivot, which reads the box).
            if (WheelArrangement.UsesArticulatedGirder(id) && box.GetComponent<MeshFilter>()?.sharedMesh is Mesh seat)
                ArticulatedPilotFittings.AppendSoleRisers(seat, transform.worldToLocalMatrix * box.localToWorldMatrix, advance,
                    WheelArrangement.UsesTrucklessGirder(id));
            foreach (var part in splitLoco.Cast<Transform>().Where(t => t.name == "s282a_steps_l" ||
                t.name == "s282a_steps_r" ||
                t.name.StartsWith("s282a_toolbox", StringComparison.Ordinal)).ToArray())
                CarryPilot(part, articulatedFrontRoot);
            foreach (var post in posts) CarryPilot(post, articulatedFrontRoot);
            CarryPilot(level.Find("s282_buffer_stems"), articulatedFrontRoot);
            CarryPilot(transform.Find("[buffers]"), articulatedFrontRoot);

            // DV detaches these from BuffersAndChainRig. Keep the native local
            // positions (including Fat Fellow's advance), OnEnable reset and IK.
            // Never steer [coupler front], its joint, or the train collision box.
            var visual = loco.frontCoupler?.visualCoupler;
            if (loco.interior != null)
            {
                var interior = PilotFollower(loco.interior);
                foreach (var mount in new[] { visual?.chain, visual?.hoses })
                    if (mount != null && mount.parent == loco.interior) CarryPilot(mount, interior, false);
            }

            foreach (string group in new[] { "[walkable]", "[items]" })
            {
                var root = BodyLengthLayout.Resolve(transform, "[colliders]/" + group);
                if (root == null) continue;
                var follow = PilotFollower(root);
                if (group == "[walkable]")
                    foreach (string ladder in new[] { "Ladders/Ladder (2)", "Ladders/Ladder (3)" })
                        CarryPilot(root.Find(ladder), follow);
                var source = root.Find("MeshCollider")?.GetComponent<MeshCollider>();
                if (source != null) SplitPilotContact(source, follow, advance);
            }
            pilotLampBody = loco.GetComponent<BodyLengthPresentation>();
            BindPilotLids();
            PosePilotInterior();
        }

        private void CarryPilot(Transform part, Transform parent, bool world = true)
        {
            if (part == null || part.IsChildOf(parent)) return;
            if (world) pilotUndo.Add(new MovedEnginePart(part).Restore);
            else
            {
                // BeforeArrangement can already have restored the stock local
                // offset. Never write the previous recipe's offset over it.
                var original = part.parent;
                int sibling = part.GetSiblingIndex();
                pilotUndo.Add(() =>
                {
                    if (part == null || part.parent != parent) return;
                    part.SetParent(original, false);
                    part.SetSiblingIndex(sibling);
                });
            }
            part.SetParent(parent, world);
        }

        // The lid can arrive after the rest of the locomotive. Keep the hinge
        // animation local to its own pivot and ignore hidden girder lids.
        private void BindPilotLids()
        {
            void Bind(GameObject root)
            {
                if (root == null) return;
                foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh == null || !f.sharedMesh.name.StartsWith("s282_toolbox_lid", StringComparison.Ordinal) ||
                        f.GetComponent<Renderer>()?.enabled != true) continue;
                    var t = f.transform;
                    if (t.IsChildOf(articulatedFrontRoot) || pilotFollowers.Exists(p => p.root != null && t.IsChildOf(p.root))) continue;
                    var frame = loco.interior != null && t.IsChildOf(loco.interior) ? loco.interior : transform;
                    if (!t.IsChildOf(frame)) continue;
                    // Remain under the external prefab so unload also retires
                    // the lid. Express the car frame relative to its parent.
                    var holder = PilotFollower(t.parent, frame);
                    holder.position = frame.position;
                    holder.rotation = frame.rotation;
                    CarryPilot(t, holder);
                }
            }
            Bind(loco.gameObject);
            Bind(loco.interior?.gameObject);
            loco.ExternalInteractableLoaded += Bind;
            pilotUndo.Add(() => { if (loco != null) loco.ExternalInteractableLoaded -= Bind; });
        }

        // These B99 groups and MovingParts_LOD0 share the car's authored
        // coordinates, even when the physics interior lags the rendered body.
        private Transform PilotFollower(Transform parent, Transform frame = null)
        {
            var root = NewArticulatedRoot("[Rearranged pilot]", parent);
            pilotFollowers.Add((root, frame));
            return root;
        }

        // Car Changer toggles the original GameObject for NoFrontRailing. Its renderer
        // stays disabled while the two split pieces follow different moving frames.
        private BodyLengthPresentation pilotLampBody;
        private Transform railSource, pilotPosts, smokeboxRail;
        private void PosePilotInterior()
        {
            if (railSource != null)
            {
                bool visible = railSource.gameObject.activeSelf;
                if (pilotPosts != null && pilotPosts.gameObject.activeSelf != visible) pilotPosts.gameObject.SetActive(visible);
                if (smokeboxRail != null && smokeboxRail.gameObject.activeSelf != visible) smokeboxRail.gameObject.SetActive(visible);
            }
            if (pilotFollowers.Count == 0 && pilotLampBody == null) return;
            var rotation = articulatedFrontFrame.localRotation;
            var position = articulatedFrontFrame.localPosition + rotation * articulatedFrontRoot.localPosition;
            if (pilotLampBody != null) pilotLampBody.PosePilotLamps(position, rotation);
            foreach (var (root, frame) in pilotFollowers)
                if (root != null)
                {
                    if (frame == null)
                    {
                        root.localRotation = rotation;
                        root.localPosition = position;
                    }
                    else root.SetPositionAndRotation(frame.TransformPoint(position), frame.rotation * rotation);
                }
        }

        private void ReleaseArticulatedPilot()
        {
            if (pilotLampBody != null) pilotLampBody.PosePilotLamps(Vector3.zero, Quaternion.identity);
            pilotLampBody = null;
            for (int i = pilotUndo.Count - 1; i >= 0; --i) pilotUndo[i]();
            pilotUndo.Clear();
            railSource = pilotPosts = smokeboxRail = null;
            foreach (var (root, _) in pilotFollowers)
                if (root != null) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            pilotFollowers.Clear();
        }

        // All stations in straight car metres. Keep the box's lower flange,
        // lower its raised rear seat (1.104) under the fixed smokebox support.
        private static Vector3 PilotBox(Vector3 p)
        {
            if (p.y > 1f) p.y = 1f + (p.y - 1f) * .25f;
            return p;
        }

        // The bar-frame rails' frame box carries a pivot barrel, plate and webs over the
        // four-wheel leading truck's bowl (ArticulatedPilotFittings.TruckPivot).
        private void AddTruckPivot(Transform box, Transform truckFrame)
        {
            var boxMesh = box.GetComponent<MeshFilter>()?.sharedMesh;
            if (boxMesh == null || !boxMesh.isReadable) return;
            var toCar = transform.worldToLocalMatrix * box.localToWorldMatrix;
            var v = boxMesh.vertices;
            float boxRear = float.MaxValue, boxBottom = float.MaxValue;
            foreach (int i in boxMesh.triangles)
            {
                var p = toCar.MultiplyPoint3x4(v[i]);
                boxRear = Mathf.Min(boxRear, p.z); boxBottom = Mathf.Min(boxBottom, p.y);
            }
            // The native bogie frame's bowl rim (bogie2_LOD0, y .692 before the truck's scale).
            var bowl = transform.InverseTransformPoint(truckFrame.TransformPoint(new Vector3(0f, .692f, 0f)));
            bowl.x = 0f;
            var mesh = ArticulatedPilotFittings.TruckPivot(boxMesh, toCar, bowl, boxRear, boxBottom);
            var pivot = Object.Instantiate(box.gameObject, box.parent);
            pivot.name = "Rearranged truck pivot";
            foreach (Transform child in pivot.transform) Object.Destroy(child.gameObject);
            pivot.GetComponent<MeshFilter>().sharedMesh = mesh;
            pilotUndo.Add(() => { if (pivot != null) { pivot.SetActive(false); Object.Destroy(pivot); } Object.Destroy(mesh); });
        }

        // James, 15 Dec 2026: with the frame box opened the front engine's leaf-spring units
        // (s282a_suspension_*) hung their hangers from nothing. Plates along the units' mesh bounds
        // ran nearly the whole engine (the split meshes keep the body's vertex list: logged
        // z-2.3..11.4) and clipped the bearing posts and more. Instead each hanger gets its own
        // clamp (ArticulatedPilotFittings.HangerClamp), a child of its unit so it moves with it, found
        // from the vertices the unit's triangles use in the inboard nut band (|x| .19..27, y1.09..1.47;
        // native LMS LOD0 hangers at z7.31..7.40 and 8.62..8.71 for a unit z7.293..8.719) and built on
        // the outer end of the bolt, footed on the frame rail. LOD copies share a station, so one clamp
        // per side and station.
        private void AddSpringFrame(Transform box)
        {
            var boxMesh = box.GetComponent<MeshFilter>()?.sharedMesh;
            if (boxMesh == null || !boxMesh.isReadable) return;
            var seen = new HashSet<(int, int)>();
            int clamps = 0, units = 0;
            // The front engine's own frame rails, to log any bracket whose foot would miss them.
            float railRear = float.MaxValue, railFront = float.MinValue;
            foreach (var rail in articulatedFrontRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                if (rail.name.IndexOf("front frame", StringComparison.Ordinal) < 0 || rail.sharedMesh == null || !rail.sharedMesh.isReadable) continue;
                var w = transform.worldToLocalMatrix * rail.transform.localToWorldMatrix;
                var rv = rail.sharedMesh.vertices;
                foreach (int i in rail.sharedMesh.triangles) { float z = w.MultiplyPoint3x4(rv[i]).z; railRear = Mathf.Min(railRear, z); railFront = Mathf.Max(railFront, z); }
            }
            int offRail = 0;
            foreach (var r in articulatedFrontRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.IndexOf("s282a_suspension_", StringComparison.Ordinal) < 0 || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var f = r.GetComponent<MeshFilter>()?.sharedMesh;
                if (f == null || !f.isReadable) continue;
                var toCar = transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var vertices = f.vertices;
                var used = new HashSet<int>(f.triangles);
                var band = new List<(float z, float x, float y)>();
                foreach (int i in used)
                {
                    var p = toCar.MultiplyPoint3x4(vertices[i]);
                    float ax = Mathf.Abs(p.x);
                    if (ax >= .19f && ax <= .27f && p.y >= 1.09f && p.y <= 1.47f) band.Add((p.z, p.x, p.y));
                }
                if (band.Count == 0) continue;
                band.Sort((u, v) => u.z.CompareTo(v.z));
                var builder = ArticulatedPilotFittings.SpringClampBuilder(boxMesh, toCar);
                int made = 0;
                for (int start = 0; start < band.Count;)
                {
                    int end = start;
                    while (end + 1 < band.Count && band[end + 1].z - band[end].z < .05f) end++;
                    float rear = band[start].z, front = band[end].z, side = Mathf.Sign(band[start].x);
                    if (front - rear > .02f && front - rear < .2f && seen.Add(((int)side, Mathf.RoundToInt((rear + front) * 10f))))
                    {
                        float low = float.MaxValue, high = float.MinValue;
                        for (int k = start; k <= end; k++) { low = Mathf.Min(low, band[k].y); high = Mathf.Max(high, band[k].y); }
                        ArticulatedPilotFittings.HangerClamp(builder, side, rear, front, low, high);
                        made++;
                        if (railRear < railFront && (rear < railRear || front > railFront)) offRail++;
                    }
                    start = end + 1;
                }
                if (made == 0) continue;
                var mesh = builder.Finish();
                var clamp = Object.Instantiate(box.gameObject, r.transform, false);
                clamp.name = "Rearranged spring hanger clamps";
                foreach (Transform child in clamp.transform) Object.Destroy(child.gameObject);
                clamp.transform.localPosition = Vector3.zero; clamp.transform.localRotation = Quaternion.identity; clamp.transform.localScale = Vector3.one;
                clamp.GetComponent<MeshFilter>().sharedMesh = mesh;
                pilotUndo.Add(() => { if (clamp != null) { clamp.SetActive(false); Object.Destroy(clamp); } Object.Destroy(mesh); });
                clamps += made; units++;
            }
            if (clamps == 0) Main.Logger.Log("Articulated pilot: no front-engine spring hangers found to clamp.");
            else Main.Logger.Log($"Articulated pilot: {clamps} spring hanger clamps on {units} front-engine units, footed on the frame rails" +
                (railRear < railFront ? $" z{railRear:F2}..{railFront:F2}" : ", not measured") + (offRail > 0 ? $"; {offRail} past the rail ends" : "") + ").");
        }

        // James, 15 Dec 2026: the whole step hangs from the running board, its stringer feet
        // trimmed clear of the swinging deck; the native step (carried with the pilot) is hidden,
        // so no stump stays on the deck.
        private void DivideSteps(Transform step)
        {
            var filter = step?.GetComponent<MeshFilter>();
            var renderer = step?.GetComponent<MeshRenderer>();
            if (filter == null || filter.sharedMesh == null || renderer == null) return;
            var original = filter.sharedMesh;
            var readable = MeshFinder.Instance.ReadableBodyMesh(original);
            var toCar = transform.worldToLocalMatrix * step.localToWorldMatrix;
            var upper = ArticulatedPilotFittings.UpperSteps(readable, toCar);
            var hanging = Object.Instantiate(step.gameObject, step.parent);
            hanging.name = step.name + " (boiler)";
            hanging.transform.SetSiblingIndex(step.GetSiblingIndex() + 1);
            hanging.GetComponent<MeshFilter>().sharedMesh = upper;
            hanging.GetComponent<MeshRenderer>().enabled = renderer.enabled;
            bool shown = renderer.enabled;
            renderer.enabled = false;
            pilotUndo.Add(() =>
            {
                if (renderer != null) renderer.enabled = shown;
                if (hanging != null) { hanging.SetActive(false); Object.Destroy(hanging); }
                Object.Destroy(upper);
            });
        }

        // A copy of the detailed front rail: the pilot posts with their crossbar (engine) or
        // the smokebox handrail (boiler). The native rail itself stays hidden.
        private Transform DivideFrontRail(MeshRenderer rail, bool engine)
        {
            var filter = rail.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return null;
            var readable = MeshFinder.Instance.ReadableBodyMesh(filter.sharedMesh);
            var toCar = transform.worldToLocalMatrix * rail.transform.localToWorldMatrix;
            var mesh = engine ? ArticulatedPilotFittings.PilotPosts(readable, toCar) : ArticulatedPilotFittings.SmokeboxRail(readable, toCar);
            var copy = Object.Instantiate(rail.gameObject, rail.transform.parent);
            copy.name = engine ? "Rearranged pilot posts" : "Rearranged smokebox rail";
            copy.GetComponent<MeshFilter>().sharedMesh = mesh;
            copy.GetComponent<MeshRenderer>().enabled = true;
            pilotUndo.Add(() => { if (copy != null) { copy.SetActive(false); Object.Destroy(copy); } Object.Destroy(mesh); });
            return copy.transform;
        }

        // Split the measured B99 player/item mesh once per binding. Keep each
        // group in its own layer and hierarchy. Only transforms move per frame.
        private void SplitPilotContact(MeshCollider source, Transform follow, float advance)
        {
            var part = NewArticulatedRoot("[Pilot contact]", follow);
            part.gameObject.layer = source.gameObject.layer;
            var contact = part.gameObject.AddComponent<MeshCollider>();
            contact.sharedMaterial = source.sharedMaterial;
            contact.enabled = source.enabled;
            var toCar = Matrix4x4.TRS(source.transform.localPosition, source.transform.localRotation, source.transform.localScale);
            Mesh moving = null;
            pilotUndo.Add(() => { ContactOverlay.Clear(source); if (moving != null) Object.Destroy(moving); });
            Mesh Split(Mesh mesh)
            {
                var vertices = mesh.vertices;
                var selected = new bool[vertices.Length];
                var removed = new bool[vertices.Length];
                var shared = new bool[vertices.Length];
                var hanging = new Dictionary<int, Vector3>();
                foreach (var island in BodyLengthMesh.Islands(mesh))
                {
                    var min = toCar.MultiplyPoint3x4(island.Item2.min);
                    var max = toCar.MultiplyPoint3x4(island.Item2.max);
                    min.z -= advance; max.z -= advance;
                    float inner = Mathf.Min(Mathf.Abs(min.x), Mathf.Abs(max.x));
                    float outer = Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x));
                    bool step = min.x * max.x > 0f && inner > .82f && outer < 1.18f &&
                        min.y >= 1f && max.y < 2.21f && min.z > 10.34f && max.z < 11.36f;
                    // Uprights and crossbar, including Fat Fellow's stretched
                    // contacts. The truckless step overlay already removes them.
                    bool rail = (inner > .80f && outer < .93f && min.z > 9.91f &&
                        max.z > 10.98f && max.y > 2.6f) || (min.z > 10.98f && min.y > 2.04f && max.y < 2.11f);
                    if (rail)
                    {
                        foreach (int i in island.Item1) removed[i] = true;
                        continue;
                    }
                    bool low = max.y < 1.32f && (min.z > 10.68f ||
                        min.z > 9.79f && min.y < .10f && max.z > 11.34f);
                    if (step)
                    {
                        // As the visible steps (ArticulatedPilotFittings): the whole step stays on
                        // the boiler; stringer feet below the cut slide up onto it.
                        if (max.y - min.y < .5f)
                        {
                            if ((min.y + max.y) * .5f < ArticulatedPilotFittings.StepSplitY)
                                foreach (int i in island.Item1) removed[i] = true;
                            continue;
                        }
                        var car = island.Item1.ToDictionary(i => i, i => toCar.MultiplyPoint3x4(vertices[i]));
                        var stringer = car.Values.ToList();
                        var axis = ArticulatedPilotFittings.StringerAxis(stringer, Enumerable.Range(0, stringer.Count));
                        if (axis.y <= 0f) continue;
                        var toMesh = toCar.inverse;
                        foreach (var c in car)
                            if (c.Value.y < ArticulatedPilotFittings.StepUpperBottom)
                                hanging[c.Key] = toMesh.MultiplyPoint3x4(ArticulatedPilotFittings.Slide(c.Value, axis, ArticulatedPilotFittings.StepUpperBottom));
                        continue;
                    }
                    if (!low) continue;
                    foreach (int i in island.Item1)
                    {
                        selected[i] = true;
                        vertices[i] = toCar.MultiplyPoint3x4(vertices[i]);
                    }
                }
                var body = Object.Instantiate(mesh);
                if (hanging.Count > 0)
                {
                    var stay = mesh.vertices;
                    foreach (var pair in hanging) stay[pair.Key] = pair.Value;
                    body.vertices = stay;
                }
                var nose = new Mesh { name = "Rearranged pilot contact", indexFormat = mesh.indexFormat };
                var points = new List<Vector3>();
                var indices = new List<int>();
                var map = new Dictionary<int, int>();
                for (int s = 0; s < mesh.subMeshCount; ++s)
                {
                    var kept = new List<int>();
                    foreach (int i in mesh.GetTriangles(s))
                    {
                        if (removed[i]) continue;
                        if (!selected[i] || shared[i]) kept.Add(i);
                        if (!selected[i]) continue;
                        if (!map.TryGetValue(i, out int j)) { map.Add(i, j = points.Count); points.Add(vertices[i]); }
                        indices.Add(j);
                    }
                    body.SetTriangles(kept, s);
                }
                // During a body change the old overlay can briefly be given
                // the stock base before it is cleared (notably 57 -> stock).
                if (points.Count == 0)
                {
                    Object.Destroy(nose);
                    Object.Destroy(body);
                    contact.sharedMesh = null;
                    return null;
                }
                nose.SetVertices(points);
                nose.SetTriangles(indices, 0);
                contact.sharedMesh = nose;
                if (moving != null) Object.Destroy(moving);
                moving = nose;
                return body;
            }
            ContactOverlay.Set(source, Split, append: true);
        }

        private void FitPilotMesh(Transform part, Func<Vector3, Vector3> fit)
        {
            var filter = part?.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return;
            var original = filter.sharedMesh;
            var mesh = Object.Instantiate(MeshFinder.Instance.ReadableBodyMesh(original));
            pilotUndo.Add(() => { if (filter != null && filter.sharedMesh == mesh) filter.sharedMesh = original; Object.Destroy(mesh); });
            var toCar = transform.worldToLocalMatrix * part.localToWorldMatrix;
            var local = toCar.inverse;
            var v = mesh.vertices;
            foreach (int i in mesh.triangles.Distinct()) v[i] = local.MultiplyPoint3x4(fit(toCar.MultiplyPoint3x4(v[i])));
            mesh.vertices = v;
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            if (mesh.uv.Length == v.Length) mesh.RecalculateTangents();
            filter.sharedMesh = mesh;
        }
    }
}
#endif
