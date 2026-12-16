#if B99_ALL_STANDARD
using System.Collections;
using System.Collections.Generic;
using System.Text;
using DV.CabControls;
using UnityEngine;
namespace RearrangedS282
{
    // James, 16 Dec 2026: in the 3.3.0 structural run the regulator and cutoff moved during
    // body conversions with nobody in the cab, and players have reported cab controls
    // detaching or wandering on and off for a long time without a cause being found.
    // Record each cab control (value, hinge angle, gap between its joint's two anchors)
    // around body conversions and the cab move, and log only what changed, plus one summary
    // line per conversion. Snapshots are taken at conversions only; the watchdog below is
    // 1 Hz and allocation-free once its buffers exist.
    internal static class CabControlTrace
    {
        internal struct State
        {
            internal ControlImplBase Control;
            internal float Value, Angle, Gap;
        }

        internal sealed class Snapshot
        {
            internal readonly List<ControlImplBase> Controls = new List<ControlImplBase>();
            private readonly List<State> states = new List<State>();
            internal int Count => states.Count;
            internal State this[int i] => states[i];
            internal bool TryGet(ControlImplBase control, out State state)
            {
                for (int i = 0; i < states.Count; i++) if (states[i].Control == control) { state = states[i]; return true; }
                state = default; return false;
            }
            internal void Fill(TrainCar car)
            {
                states.Clear();
                if (car == null) return;
                Add(car.loadedInterior);
                Add(car.loadedExternalInteractables);
            }
            private void Add(GameObject root)
            {
                if (root == null) return;
                root.GetComponentsInChildren(true, Controls);
                foreach (var control in Controls)
                    if (control != null) states.Add(Read(control));
            }
        }

        private static State Read(ControlImplBase control)
        {
            var joint = control.GetComponent<Joint>();
            var hinge = joint as HingeJoint;
            return new State { Control = control, Value = control.Value,
                Angle = hinge != null ? hinge.angle : float.NaN, Gap = Gap(joint) };
        }

        // World distance between the joint's own anchor and its connected anchor: zero for an
        // attached control; it grows when the control has come away from what holds it.
        private static float Gap(Joint joint)
        {
            if (joint == null) return 0f;
            var own = joint.transform.TransformPoint(joint.anchor);
            var other = joint.connectedBody != null ? joint.connectedBody.transform.TransformPoint(joint.connectedAnchor) : joint.connectedAnchor;
            return Vector3.Distance(own, other);
        }

        internal static Snapshot Take(TrainCar car)
        {
            var snapshot = new Snapshot();
            try { snapshot.Fill(car); } catch (System.Exception error) { Main.Logger.Warning("Cab control trace could not read the controls: " + error.Message); }
            return snapshot;
        }

        private static bool Changed(State a, State b) =>
            Mathf.Abs(a.Value - b.Value) > .005f ||
            (!float.IsNaN(a.Angle) && !float.IsNaN(b.Angle) && Mathf.Abs(Mathf.DeltaAngle(a.Angle, b.Angle)) > .5f) ||
            b.Gap - a.Gap > .005f;

        // Compares the controls now with a snapshot. Logs the changed controls; when nothing
        // changed it logs only if always is set (the conversion's summary line).
        internal static void Report(TrainCar car, Snapshot before, string context, bool always)
        {
            if (car == null || before == null) return;
            try
            {
                var now = Take(car);
                var text = new StringBuilder();
                int changed = 0; float largestGap = 0f; string largestName = null;
                for (int i = 0; i < now.Count; i++)
                {
                    var b = now[i];
                    if (b.Gap > largestGap) { largestGap = b.Gap; largestName = b.Control.name; }
                    if (!before.TryGet(b.Control, out var a) || !Changed(a, b)) continue;
                    changed++;
                    text.Append(changed == 1 ? ": " : "; ").Append(b.Control.name)
                        .Append(" value ").Append(a.Value.ToString("F3")).Append(" -> ").Append(b.Value.ToString("F3"));
                    if (!float.IsNaN(b.Angle)) text.Append(", angle ").Append(a.Angle.ToString("F1")).Append(" -> ").Append(b.Angle.ToString("F1"));
                    text.Append(", anchor gap ").Append(a.Gap.ToString("F3")).Append(" -> ").Append(b.Gap.ToString("F3")).Append(" m");
                }
                if (changed == 0 && !always) return;
                if (changed == 0)
                    Main.Logger.Log($"Cab controls on {car.ID}, {context}: {now.Count} checked, none moved; largest anchor gap {largestGap:F3} m{(largestName != null ? " (" + largestName + ")" : "")}.");
                else
                    Main.Logger.Warning($"Cab controls on {car.ID}, {context}: {changed} of {now.Count} moved{text}.");
            }
            catch (System.Exception error) { Main.Logger.Warning("Cab control trace failed: " + error.Message); }
        }

        // After the conversion returns, physics and the levers' own FixedUpdate settle the
        // values; compare again at +1 s (changes only) and +5 s (always, the summary line).
        internal static IEnumerator Follow(TrainCar car, Snapshot before, string context)
        {
            yield return new WaitForSeconds(1f);
            Report(car, before, context + " +1 s", false);
            yield return new WaitForSeconds(4f);
            Report(car, before, context + " +5 s", true);
        }

        // Watchdog state for one car (owned by BodyLengthCab): logs once when a control's
        // anchor gap passes 2 cm and again only after it has come back under 1 cm.
        internal sealed class Watch
        {
            private readonly Snapshot buffer = new Snapshot();
            private readonly HashSet<ControlImplBase> flagged = new HashSet<ControlImplBase>();
            private float next;
            internal float LastConversion = -1f;
            internal void Tick(TrainCar car)
            {
                if (car == null || Time.time < next) return;
                next = Time.time + 1f;
                try
                {
                    buffer.Fill(car);
                    for (int i = 0; i < buffer.Count; i++)
                    {
                        var s = buffer[i];
                        if (s.Gap > .02f && flagged.Add(s.Control))
                            Main.Logger.Warning($"Cab control {s.Control.name} on {car.ID} has come away from its joint: anchor gap {s.Gap:F3} m, value {s.Value:F3}" +
                                $"{(float.IsNaN(s.Angle) ? "" : $", angle {s.Angle:F1}")}; " +
                                (LastConversion < 0f ? "no body conversion this session." : $"{Time.time - LastConversion:F0} s after the last body conversion."));
                        else if (s.Gap < .01f && flagged.Remove(s.Control))
                            Main.Logger.Log($"Cab control {s.Control.name} on {car.ID} is back on its joint (anchor gap {s.Gap:F3} m).");
                    }
                    flagged.RemoveWhere(c => c == null);
                }
                catch (System.Exception error) { next = Time.time + 60f; Main.Logger.Warning("Cab control watchdog failed: " + error.Message); }
            }
        }
    }
}
#endif
