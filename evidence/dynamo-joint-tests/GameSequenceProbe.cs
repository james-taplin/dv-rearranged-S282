using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

// 1 Dec 2026: reproduce James's 3.1.0 dynamoOnSuite fault natively, following the game's
// own order instead of a generic hinge write:
//  - the interior is a separate kinematic rigidbody; C_Dynamo is a child of a separate
//    external-interactables root (not of its connected body), as in DV;
//  - RotaryBase adds Rigidbody (no gravity) + HingeJoint at runtime, then HingeJointAngleFix;
//  - the switch is turned ON by RotaryBase.AcceptSetValue: transform.localRotation =
//    initial * AngleAxis(90, axis) and spring target 90 (a transform write, not physics);
//  - a body conversion then runs BodyLengthCab.RememberJoint (auto-configure off,
//    connectedAnchor += offset) BEFORE ShiftRoot (transform.position += d; rb.position = p + d).
// Each variant then settles; the switch should stay at its 90 target. Variants: no wrapper,
// a rigidbody-only at-rest turn, and the production JointAnchorRestoration.TurnToRest.
public static class DynamoGameSequenceProbe
{
    sealed class Rig { public GameObject Interior, External; public Transform Control; public Rigidbody Body; public HingeJoint Hinge; public Quaternion Initial; }

    static Rig Build()
    {
        var interior = new GameObject("[interior]"); interior.transform.SetPositionAndRotation(new Vector3(3, 1, -2), Quaternion.Euler(0, 30, 0));
        var ib = interior.AddComponent<Rigidbody>(); ib.isKinematic = true;
        var external = new GameObject("external interactables"); external.transform.SetPositionAndRotation(interior.transform.position, interior.transform.rotation);
        var holder = new GameObject("Interactables"); holder.transform.SetParent(external.transform, false);
        var control = new GameObject("C_Dynamo").transform; control.SetParent(holder.transform, false);
        control.localPosition = new Vector3(-.102f, 3.505f, 2.087f); control.localRotation = Quaternion.Euler(0, 180, 180);
        var rig = new Rig { Interior = interior, External = external, Control = control, Initial = control.localRotation };
        rig.Body = control.gameObject.AddComponent<Rigidbody>(); rig.Body.mass = 1; rig.Body.angularDrag = 5; rig.Body.useGravity = false;
        rig.Hinge = control.gameObject.AddComponent<HingeJoint>(); rig.Hinge.connectedBody = ib;
        rig.Hinge.spring = new JointSpring { spring = 40, damper = 4, targetPosition = 0 }; rig.Hinge.useSpring = true;
        rig.Hinge.limits = new JointLimits { min = 0, max = 90 }; rig.Hinge.useLimits = true; rig.Hinge.axis = Vector3.right;
        Physics.SyncTransforms(); Settle(100);
        return rig;
    }
    static void Settle(int steps) { for (int i = 0; i < steps; i++) Physics.Simulate(.02f); }
    // Angle the way HingeJointAngleFix reads it: transform local rotation against the initial one.
    static float FixAngle(Rig r) { (Quaternion.Inverse(r.Initial) * r.Control.localRotation).ToAngleAxis(out float a, out Vector3 axis); return a * Mathf.Sign(Vector3.Dot(Vector3.right, axis)); }

    static void TurnOn(Rig r)
    {   // RotaryBase.AcceptSetValue
        r.Control.localRotation = r.Initial * Quaternion.AngleAxis(90f, r.Hinge.axis);
        var s = r.Hinge.spring; s.targetPosition = 90f; r.Hinge.spring = s;
        Settle(50);
    }

    static void Convert(Rig r, Func<Joint, Action> wrap)
    {   // BodyLengthCab.Move: RememberJoint, then ShiftRoot
        var displacement = r.Interior.transform.TransformVector(Vector3.forward * -.294f);
        var offset = r.Hinge.connectedBody.transform.InverseTransformVector(displacement);
        var original = r.Hinge.connectedAnchor;
        var undo = wrap(r.Hinge);
        try { if (r.Hinge.autoConfigureConnectedAnchor) r.Hinge.autoConfigureConnectedAnchor = false; r.Hinge.connectedAnchor = original + offset; }
        finally { undo(); }
        var p = r.Body.position; r.Control.position += displacement; r.Body.position = p + displacement;
        Settle(250);
    }

    static Action None(Joint j) => () => { };
    static Action RigidbodyOnly(Joint j)
    {
        var h = (HingeJoint)j; var b = h.GetComponent<Rigidbody>(); float a = h.angle;
        if (Mathf.Abs(a) < 1e-3f) return () => { };
        var rot = b.rotation; var pos = b.position; var pivot = pos + rot * h.anchor; var axis = (rot * h.axis).normalized;
        void Turn(float d) { var q = Quaternion.AngleAxis(d, axis); b.rotation = q * rot; b.position = pivot + q * (pos - pivot); }
        Turn(-a); if (Mathf.Abs(h.angle) > Mathf.Abs(a) * .5f) Turn(a);
        return () => { b.rotation = rot; b.position = pos; };
    }

    public static IEnumerator Run(string output)
    {
        var config = JObject.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(typeof(DynamoGameSequenceProbe).Assembly.Location), "joint-config.json")));
        var core = Assembly.LoadFrom((string)config["core"]);
        var type = core.GetType("RearrangedS282.JointAnchorRestoration", true);
        var turnToRest = type.GetMethod("TurnToRest", BindingFlags.Static | BindingFlags.NonPublic);
        Func<Joint, Action> production = j =>
        {
            if (turnToRest == null) return () => { };
            object pose = turnToRest.Invoke(null, new object[] { j });
            var ret = pose.GetType().GetMethod("Return", BindingFlags.Instance | BindingFlags.NonPublic);
            return () => ret.Invoke(pose, null);
        };
        bool automatic = Physics.autoSimulation; Physics.autoSimulation = false;
        var rows = new JArray();
        try
        {
            foreach (var (name, wrap) in new (string, Func<Joint, Action>)[] { ("no wrapper", None), ("rigidbody-only at-rest turn", RigidbodyOnly), ("production TurnToRest", production) })
            foreach (bool on in new[] { false, true })
            {
                var r = Build();
                if (on) TurnOn(r);
                float before = FixAngle(r), hingeBefore = r.Hinge.angle;
                Convert(r, wrap);
                float after = FixAngle(r);
                Convert(r, wrap); // a second conversion, as the suite does
                rows.Add(new JObject { ["variant"] = name, ["switchOn"] = on, ["angleBefore"] = before, ["hingeBefore"] = hingeBefore,
                    ["angleAfterFirst"] = after, ["angleAfterSecond"] = FixAngle(r), ["hingeAfterSecond"] = r.Hinge.angle,
                    ["driftDeg"] = Mathf.Abs(Mathf.DeltaAngle(before, FixAngle(r))) });
                UnityEngine.Object.DestroyImmediate(r.Interior); UnityEngine.Object.DestroyImmediate(r.External);
            }
            // James, 2 Dec 2026: the air compressor valve (C_BrakeCompressor) seemed to flicker. It
            // moved with its air pump by a transform write alone (WheelRearranger before this date);
            // production now uses JointAnchorRestoration.MoveJointed. The same jointed rotary is
            // moved both ways, three times as the suite's arrangement changes do, off and on.
            var moveJointed = type.GetMethod("MoveJointed", BindingFlags.Static | BindingFlags.NonPublic);
            var moves = new JArray();
            foreach (string name in new[] { "transform-only move (old)", "production MoveJointed" })
            foreach (bool on in new[] { false, true })
            {
                var r = Build();
                if (on) TurnOn(r);
                float before = FixAngle(r);
                var start = r.Control.position; var displacement = Vector3.zero;
                foreach (float z in new[] { .07f, -.12f, .07f })
                {
                    var d = r.External.transform.TransformVector(new Vector3(0f, 0f, z)); displacement += d;
                    if (name.StartsWith("production")) { if (moveJointed != null) moveJointed.Invoke(null, new object[] { r.Control, d }); }
                    else r.Control.localPosition += r.Control.parent.InverseTransformVector(d);
                    Settle(150);
                }
                float error = (r.Control.position - (start + displacement)).magnitude;
                moves.Add(new JObject { ["variant"] = name, ["switchOn"] = on, ["positionErrorM"] = error,
                    ["driftDeg"] = Mathf.Abs(Mathf.DeltaAngle(before, FixAngle(r))) });
                UnityEngine.Object.DestroyImmediate(r.Interior); UnityEngine.Object.DestroyImmediate(r.External);
            }
            // The fixture: the production at-rest turn must hold the switch in both states, and
            // the unwrapped control must still show the fault (so the probe keeps reproducing it).
            bool passed = turnToRest != null && moveJointed != null;
            foreach (JObject row in rows)
            {
                float drift = (float)row["driftDeg"];
                if ((string)row["variant"] == "production TurnToRest" && drift > .5f) passed = false;
                if ((string)row["variant"] == "no wrapper" && (bool)row["switchOn"] && drift < 45f) passed = false;
            }
            foreach (JObject row in moves)
                if ((string)row["variant"] == "production MoveJointed" && ((float)row["positionErrorM"] > .002f || (float)row["driftDeg"] > .5f)) passed = false;
            File.WriteAllText(output, new JObject { ["passed"] = passed, ["productionHasTurnToRest"] = turnToRest != null, ["results"] = rows, ["controlMoves"] = moves,
                ["scope"] = "Native Unity PhysX, game-ordered C_Dynamo setup (separate interior/external roots, AcceptSetValue transform turn, RememberJoint then ShiftRoot). The production at-rest turn must keep the switch within 0.5 deg; the unwrapped control must still reproduce the fault." }.ToString());
        }
        catch (Exception ex) { File.WriteAllText(output, new JObject { ["passed"] = false, ["error"] = ex.ToString(), ["results"] = rows }.ToString()); }
        finally { Physics.autoSimulation = automatic; }
        yield break;
    }
}
