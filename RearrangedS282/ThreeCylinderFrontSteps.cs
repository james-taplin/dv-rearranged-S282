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
    // (s282a_handrail_f). Where the levers stand further forward (the high-speed drive) the
    // steps go far enough to clear them, short of the buffer beam.
    //
    // Presentation only. The walkable and item colliders still carry the native steps and
    // front grab rails: they are bound and asserted by BodyLengthPhysical on committed bodies,
    // so they are not swapped here.
    internal static class ThreeCylinderFrontSteps
    {
        internal const float StepTopZ = 10.364f, StepBottomZ = 10.848f, StepShiftM = StepBottomZ - StepTopZ;
        // Rear face of the step plate at height y (LOD0 split, measured 10.628 at y1.347, 10.496 at y1.77).
        internal static float StepFaceZ(float y) => 10.628f - .313f * (y - 1.347f);
        // Pilot deck / buffer beam rear face (z11.354); the step's foot may reach it but not pass.
        internal const float BeamRearZ = 11.354f, MaxShiftM = BeamRearZ + .02f - StepBottomZ;
        // Running board front end: the only board vertices ahead of z10.30 at the steps (y2.19..2.23).
        private const float BoardMinX = .75f, BoardMaxX = 1.22f, BoardMinY = 2.10f, BoardMaxY = 2.30f, BoardFrom = 10.30f, BoardTo = 10.52f;

        internal static float Shift(float leverFrontZ, float leverY) =>
            Mathf.Clamp(Mathf.Max(StepShiftM, leverFrontZ + .02f - StepFaceZ(leverY)), StepShiftM, MaxShiftM);

        internal sealed class Result
        {
            internal int Steps, Boards, Rails;
            private readonly List<Action> undo = new List<Action>();
            internal void Add(Action action) => undo.Add(action);
            internal void Restore() { for (int i = undo.Count - 1; i >= 0; i--) undo[i](); undo.Clear(); }
        }

        internal static Result Apply(TrainCar car, float shift)
        {
            var result = new Result();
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
                    if (part.name == "s282a_steps_l" || part.name == "s282a_steps_r")
                    {
                        var local = part.localPosition;
                        result.Add(() => { if (part != null) part.localPosition = local; });
                        part.position += forward;
                        result.Steps++;
                    }
                    else if (part.name.StartsWith("s282a_handrail_f", StringComparison.Ordinal))
                        foreach (var renderer in part.GetComponents<Renderer>())
                        {
                            bool enabled = renderer.enabled;
                            result.Add(() => { if (renderer != null) renderer.enabled = enabled; });
                            renderer.enabled = false;
                            result.Rails++;
                        }
                }
                var board = root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "s282a_running_boards");
                var original = board != null ? board.sharedMesh : null;
                if (original == null || !original.isReadable) continue;
                var copy = Stretch(original, car.transform.worldToLocalMatrix * board.transform.localToWorldMatrix, shift);
                if (copy == null) continue;
                board.sharedMesh = copy;
                result.Boards++;
                // Only put the original back while this copy is still shown (BodyLengthPresentation
                // may have replaced the board since).
                result.Add(() => { if (board != null && board.sharedMesh == copy) board.sharedMesh = original; Object.Destroy(copy); });
            }
            return result;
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
    }
}
#endif
