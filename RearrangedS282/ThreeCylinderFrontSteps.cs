#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS282
{
    // James, 1 Dec 2026: on three-cylinder conversions the Gresley levers swing through the
    // native angled front steps. Move both steps forward so their top lands over the old
    // bottom (the step's own depth, z10.364..10.848 measured on the LOD0 split), stretch the
    // running board's front end forward to meet them, and remove the front vertical grab rails
    // (s282a_handrail_f). Where the levers stand further forward the steps go far enough to
    // clear them, short of the buffer beam. On the high-speed Mikado (James, same evening) the
    // running boards, steps and front grab rails are hidden instead. James, same night: the
    // gear chest (s282a_toolbox) on the pilot deck is hidden on every three-cylinder conversion.
    //
    // The walkable and item contacts follow (ContactOverlay, layered over whatever
    // BodyLengthPhysical bound): step islands move (or go), the front grab rail islands go, the
    // board walk surface's front end stretches (or the boards and their brackets go). The legacy
    // ZCouplers "front stairs" boxes move with the steps (or are disabled).
    internal static class ThreeCylinderFrontSteps
    {
        internal const float StepTopZ = 10.364f, StepBottomZ = 10.848f, StepShiftM = StepBottomZ - StepTopZ;
        // Rear face of the step plate at height y (LOD0 split, measured 10.628 at y1.347, 10.496 at y1.77).
        internal static float StepFaceZ(float y) => 10.628f - .313f * (y - 1.347f);
        // Pilot deck / buffer beam rear face (z11.354); the step's foot may reach it but not pass.
        internal const float BeamRearZ = 11.354f, MaxShiftM = BeamRearZ + .02f - StepBottomZ;
        // Running board front end: the only board vertices ahead of z10.30 at the steps (y2.19..2.23).
        private const float BoardMinX = .75f, BoardMaxX = 1.22f, BoardMinY = 2.10f, BoardMaxY = 2.30f, BoardFrom = 10.30f, BoardTo = 10.52f;
        private static readonly string[] ContactPaths = { "[colliders]/[walkable]/MeshCollider", "[colliders]/[items]/MeshCollider" };
        private static readonly string[] LegacyStairs = { "[colliders]/[walkable]/[old]/Exterior/front stairs", "[colliders]/[walkable]/[old]/Exterior/front stairs (1)" };

        internal static float Shift(float leverFrontZ, float leverY) =>
            Mathf.Clamp(Mathf.Max(StepShiftM, leverFrontZ + .02f - StepFaceZ(leverY)), StepShiftM, MaxShiftM);

        internal sealed class Result
        {
            internal int Steps, Boards, Rails, Toolboxes, Contacts, LegacyStairs, Lids, LidColliders;
            internal ContactEdit Edit;
            private readonly List<Action> undo = new List<Action>();
            internal void Add(Action action) => undo.Add(action);
            internal void Restore() { for (int i = undo.Count - 1; i >= 0; i--) undo[i](); undo.Clear(); }
        }

        internal sealed class ContactEdit { internal int Steps, Rails, Boards, Brackets, Toolboxes; }

        // hide: the high-speed Mikado (boards, steps and rails go); otherwise steps move by shift.
        internal static Result Apply(TrainCar car, float shift, bool hide, bool gearChest = true)
        {
            var result = new Result { Edit = new ContactEdit() };
            var body = car != null ? car.transform.Find("LocoS282A_Body") : null;
            if (body == null) return result;
            var forward = car.transform.TransformVector(Vector3.forward * shift);
            foreach (int lod in new[] { 0, 1 })
            {
                var level = body.Find("Static_LOD" + lod);
                var root = level != null ? level.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("s282a_split_body", StringComparison.Ordinal)) : null;
                if (root == null) continue;
                foreach (var part in root.GetComponentsInChildren<Transform>(true))
                {
                    bool step = part.name == "s282a_steps_l" || part.name == "s282a_steps_r";
                    bool rail = part.name.StartsWith("s282a_handrail_f", StringComparison.Ordinal);
                    bool board = part.name == "s282a_running_boards";
                    bool toolbox = gearChest && part.name.StartsWith("s282a_toolbox", StringComparison.Ordinal);
                    if (step && !hide)
                    {
                        var local = part.localPosition;
                        result.Add(() => { if (part != null) part.localPosition = local; });
                        part.position += forward;
                        result.Steps++;
                    }
                    else if (rail || toolbox || hide && (step || board))
                        foreach (var renderer in part.GetComponents<Renderer>())
                        {
                            bool enabled = renderer.enabled;
                            result.Add(() => { if (renderer != null) renderer.enabled = enabled; });
                            renderer.enabled = false;
                            if (rail) result.Rails++; else if (toolbox) result.Toolboxes++; else if (step) result.Steps++; else result.Boards++;
                        }
                }
                if (hide) continue;
                var filter = root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "s282a_running_boards");
                var original = filter != null ? filter.sharedMesh : null;
                if (original == null || !original.isReadable) continue;
                var copy = Stretch(original, car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix, shift);
                if (copy == null) continue;
                filter.sharedMesh = copy;
                result.Boards++;
                // Only put the original back while this copy is still shown (BodyLengthPresentation
                // may have replaced the board since).
                result.Add(() => { if (filter != null && filter.sharedMesh == copy) filter.sharedMesh = original; Object.Destroy(copy); });
            }

            foreach (string path in ContactPaths)
            {
                var collider = BodyLengthLayout.Resolve(car.transform, path)?.GetComponent<MeshCollider>();
                if (collider == null) continue;
                var stats = result.Edit;
                if (ContactOverlay.Set(collider, mesh => EditContacts(mesh, ContactFrame(car, collider.transform), shift, hide, stats, gearChest)))
                {
                    result.Contacts++;
                    result.Add(() => ContactOverlay.Clear(collider));
                }
            }
            foreach (string path in LegacyStairs)
            {
                var stairs = BodyLengthLayout.Resolve(car.transform, path);
                if (stairs == null) continue;
                if (hide)
                    foreach (var collider in stairs.GetComponents<Collider>())
                    {
                        bool enabled = collider.enabled;
                        result.Add(() => { if (collider != null) collider.enabled = enabled; });
                        collider.enabled = false;
                    }
                else
                {
                    var local = stairs.localPosition;
                    result.Add(() => { if (stairs != null) stairs.localPosition = local; });
                    stairs.position += forward;
                }
                result.LegacyStairs++;
            }
            if (!gearChest) return result;
            HideToolboxLids(car, result);
            return result;
        }

        // James, 2 Dec 2026: the gear chest's lid (native mesh s282_toolbox_lid, pivoted at its
        // hinge) is a separate part from s282a_toolbox. Hide it wherever it lives, with the small
        // colliders around it, and again whenever DV reloads the external interactables.
        internal static void HideToolboxLids(TrainCar car, Result result)
        {
            foreach (var root in new[] { car.transform, car.interior, car.loadedExternalInteractables != null ? car.loadedExternalInteractables.transform : null,
                car.loadedDummyExternalInteractables != null ? car.loadedDummyExternalInteractables.transform : null })
                HideLids(car, root, result);
            Action<GameObject> reloaded = loaded => { if (loaded != null) HideLids(car, loaded.transform, result); };
            car.ExternalInteractableLoaded += reloaded;
            result.Add(() => { if (car != null) car.ExternalInteractableLoaded -= reloaded; });
        }

        private const string LidMesh = "s282_toolbox_lid";

        private static void HideLids(TrainCar car, Transform root, Result result)
        {
            if (root == null) return;
            var lids = root.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh != null && f.sharedMesh.name.StartsWith(LidMesh, StringComparison.Ordinal)).ToArray();
            if (lids.Length == 0) return;
            var bounds = new List<Bounds>();
            foreach (var filter in lids)
                foreach (var renderer in filter.GetComponents<Renderer>())
                {
                    bounds.Add(renderer.bounds);
                    if (!renderer.enabled) continue;
                    result.Add(() => { if (renderer != null) renderer.enabled = true; });
                    renderer.enabled = false;
                    result.Lids++;
                }
            // Grab and contact colliders of the lid itself: small, and overlapping it. Under the car
            // body only the lid's own parent is searched (the body contacts are handled by island).
            var search = root == car.transform ? lids.Select(f => f.transform.parent ?? f.transform).Distinct() : new[] { root };
            foreach (var holder in search)
                foreach (var collider in holder.GetComponentsInChildren<Collider>(true))
                {
                    if (!collider.enabled || collider is MeshCollider mesh && mesh.sharedMesh != null && mesh.sharedMesh.name.EndsWith("_collider", StringComparison.Ordinal)) continue;
                    var b = collider.bounds;
                    if (b.size.x > 1f || b.size.y > 1f || b.size.z > 1f) continue;
                    if (!bounds.Any(l => { var grown = l; grown.Expand(.05f); return grown.Intersects(b); })) continue;
                    result.Add(() => { if (collider != null) collider.enabled = true; });
                    collider.enabled = false;
                    result.LidColliders++;
                }
        }

        // BodyLengthPhysical.NativeBodyFrame: the contact groups live under the separate interior.
        private static Matrix4x4 ContactFrame(TrainCar car, Transform part)
        {
            var frame = car.interior != null && part.IsChildOf(car.interior) ? car.interior : car.transform;
            return frame.worldToLocalMatrix * part.localToWorldMatrix;
        }

        private static Mesh Stretch(Mesh source, Matrix4x4 toCar, float shift)
        {
            var vertices = source.vertices;
            var toMesh = toCar.inverse;
            int moved = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = toCar.MultiplyPoint3x4(vertices[i]);
                float x = Mathf.Abs(p.x);
                if (x < BoardMinX || x > BoardMaxX || p.y < BoardMinY || p.y > BoardMaxY || p.z <= BoardFrom || p.z > BoardTo) continue;
                p.z += shift; vertices[i] = toMesh.MultiplyPoint3x4(p); moved++;
            }
            if (moved == 0) return null;
            var copy = Object.Instantiate(source);
            copy.name = "Three-cylinder " + source.name;
            copy.vertices = vertices;
            copy.RecalculateBounds();
            return copy;
        }

        // Native contact islands (s282_body_player_collider and _item_collider share them; car
        // metres, measured from the exported colliders 1 Dec 2026, collider z = car z - 4.88):
        //   steps    stringers and treads, |x| .84..1.16, y 1.04..2.19, z 10.36..10.85
        //   rails    vertical grab rails |x| .82..92, y 1.03..2.65, z 9.93..11.04; cross bar |x|<.89, y 2.06..2.10, z 11.00..11.04
        //   toolbox  gear chest on the pilot deck, |x| < .37, y 1.005..1.301, z 10.708..11.056 (38 triangles)
        //   boards   walk surface |x| .705..1.17, y 2.18..2.23, z .86..10.50; brackets |x| .61..1.10, y 2.00..2.20, under .2 m long
        internal enum Island { Other, Step, Rail, Board, Bracket, Toolbox }
        internal static bool IsToolboxIsland(Vector3 min, Vector3 max) =>
            Mathf.Max(Mathf.Abs(min.x), Mathf.Abs(max.x)) <= .37f &&
            min.y >= .99f && max.y <= 1.31f && min.z >= 10.69f && max.z <= 11.07f;

        internal static Island Classify(Vector3 min, Vector3 max, float absMin, float absMax)
        {
            const float e = .02f;
            if (absMin >= .83f && absMax <= 1.17f && min.y >= 1.0f && max.y <= 2.2f + e && min.z >= 10.35f && max.z <= 10.86f) return Island.Step;
            if (absMin >= .80f && absMax <= .93f && min.y >= 1.0f && max.y <= 2.66f && max.y - min.y > 1f && min.z >= 9.92f && max.z <= 11.05f) return Island.Rail;
            if (absMax <= .9f && min.y >= 2.05f && max.y <= 2.10f && min.z >= 10.99f && max.z <= 11.05f) return Island.Rail;
            if (IsToolboxIsland(min, max)) return Island.Toolbox;
            if (absMin >= .70f && absMax <= 1.18f && min.y >= 2.17f && max.y <= 2.24f && max.z - min.z > 5f) return Island.Board;
            // The board runs from z.86; small cab-front pieces in the item contact (z -.2...64) are not brackets.
            if (absMin >= .60f && absMax <= 1.11f && min.y >= 1.99f && max.y <= 2.20f && max.z - min.z < .2f && min.z >= .8f) return Island.Bracket;
            return Island.Other;
        }

        private static Mesh EditContacts(Mesh source, Matrix4x4 toCar, float shift, bool hide, ContactEdit stats, bool gearChest)
        {
            var vertices = source.vertices;
            int n = vertices.Length;
            var car = new Vector3[n];
            for (int i = 0; i < n; i++) car[i] = toCar.MultiplyPoint3x4(vertices[i]);
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            var triangles = new int[source.subMeshCount][];
            for (int s = 0; s < triangles.Length; s++)
            {
                triangles[s] = source.GetTriangles(s);
                for (int i = 0; i + 2 < triangles[s].Length; i += 3) { Union(triangles[s][i], triangles[s][i + 1]); Union(triangles[s][i], triangles[s][i + 2]); }
            }
            var welded = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < n; i++)
            {
                var key = Vector3Int.RoundToInt(vertices[i] * 10000f);
                if (welded.TryGetValue(key, out int other)) Union(i, other); else welded.Add(key, i);
            }
            var min = new Dictionary<int, Vector3>(); var max = new Dictionary<int, Vector3>();
            var absMin = new Dictionary<int, float>(); var absMax = new Dictionary<int, float>();
            for (int i = 0; i < n; i++)
            {
                int r = Find(i); var p = car[i]; float ax = Mathf.Abs(p.x);
                if (min.TryGetValue(r, out var lo)) { min[r] = Vector3.Min(lo, p); max[r] = Vector3.Max(max[r], p); absMin[r] = Mathf.Min(absMin[r], ax); absMax[r] = Mathf.Max(absMax[r], ax); }
                else { min[r] = p; max[r] = p; absMin[r] = ax; absMax[r] = ax; }
            }
            var kind = new Dictionary<int, Island>();
            int steps = 0, rails = 0, boards = 0, brackets = 0, toolboxes = 0;
            foreach (int r in min.Keys)
            {
                var k = Classify(min[r], max[r], absMin[r], absMax[r]);
                if (k == Island.Bracket && !hide || k == Island.Toolbox && !gearChest) k = Island.Other;
                kind[r] = k;
                if (k == Island.Step) steps++; else if (k == Island.Rail) rails++; else if (k == Island.Board) boards++; else if (k == Island.Bracket) brackets++; else if (k == Island.Toolbox) toolboxes++;
            }
            if (steps == 0 && rails == 0 && boards == 0 && toolboxes == 0) return null;
            stats.Steps = steps; stats.Rails = rails; stats.Boards = boards; stats.Brackets = brackets; stats.Toolboxes = toolboxes;

            var toMesh = toCar.inverse;
            if (!hide)
                for (int i = 0; i < n; i++)
                {
                    var k = kind[Find(i)];
                    if (k == Island.Step || k == Island.Board && car[i].z > BoardFrom)
                        vertices[i] = toMesh.MultiplyPoint3x4(car[i] + Vector3.forward * shift);
                }
            var copy = Object.Instantiate(source);
            copy.vertices = vertices;
            for (int s = 0; s < triangles.Length; s++)
            {
                var kept = new List<int>(triangles[s].Length);
                for (int i = 0; i + 2 < triangles[s].Length; i += 3)
                {
                    var k = kind[Find(triangles[s][i])];
                    if (k == Island.Rail || k == Island.Toolbox || hide && k != Island.Other) continue;
                    kept.Add(triangles[s][i]); kept.Add(triangles[s][i + 1]); kept.Add(triangles[s][i + 2]);
                }
                copy.SetTriangles(kept, s);
            }
            copy.RecalculateBounds();
            return copy;
        }
    }
}
#endif
