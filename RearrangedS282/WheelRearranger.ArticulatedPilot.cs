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
            bool truckless = WheelArrangement.UsesTrucklessGirder(id);
            float advance = BodyLayout?.BodyAdvance ?? 0f;
            var level = splitLoco.parent;
            var box = RequireArticulatedPart(splitLoco, "s282a_frame_box_front");
            FitPilotMesh(box, PilotBox);
            // The grab rails used to bridge the moving steps and fixed boiler.
            // Hide both split detail levels, keeping the boiler side rails.
            foreach (var rail in level.parent.GetComponentsInChildren<MeshRenderer>(true))
                if (rail.name == "s282a_handrail_f" && rail.enabled)
                {
                    pilotUndo.Add(() => { if (rail != null) rail.enabled = true; });
                    rail.enabled = false;
                }
            foreach (var name in new[] { "s282a_steps_l", "s282a_steps_r" })
                FitPilotMesh(splitLoco.Find(name), p => PilotStep(p, truckless));

            // The articulated LOD policy retains detail to far cull. LMS nests
            // frame and tubes under one root. Leave the slab and saddle on the boiler.
            CarryPilot(RequireArticulatedPart(splitLoco, "s282a_pilot"), articulatedFrontRoot);
            CarryPilot(box, articulatedFrontRoot);
            foreach (var part in splitLoco.Cast<Transform>().Where(t => t.name == "s282a_steps_l" ||
                t.name == "s282a_steps_r" ||
                t.name.StartsWith("s282a_toolbox", StringComparison.Ordinal)).ToArray())
                CarryPilot(part, articulatedFrontRoot);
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
                if (source != null) SplitPilotContact(source, follow, advance, truckless);
            }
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

        private void PosePilotInterior()
        {
            if (pilotFollowers.Count == 0) return;
            var rotation = articulatedFrontFrame.localRotation;
            var position = articulatedFrontFrame.localPosition + rotation * articulatedFrontRoot.localPosition;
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
            for (int i = pilotUndo.Count - 1; i >= 0; --i) pilotUndo[i]();
            pilotUndo.Clear();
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

        private static Vector3 PilotStep(Vector3 p, bool truckless)
        {
            // Let the stringer tops pass under the board lip (y2.187).
            p.y -= .022f * Mathf.InverseLerp(1.04f, 2.192f, p.y);
            if (!truckless) p.z += .095f;
            return p;
        }

        // Split the measured B99 player/item mesh once per binding. Keep each
        // group in its own layer and hierarchy. Only transforms move per frame.
        private void SplitPilotContact(MeshCollider source, Transform follow, float advance, bool truckless)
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
                    if (!step && !low) continue;
                    foreach (int i in island.Item1)
                    {
                        selected[i] = true;
                        var p = toCar.MultiplyPoint3x4(vertices[i]);
                        vertices[i] = step ? PilotStep(p, truckless) : p;
                    }
                }
                var body = Object.Instantiate(mesh);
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
                        if (!selected[i]) { kept.Add(i); continue; }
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
