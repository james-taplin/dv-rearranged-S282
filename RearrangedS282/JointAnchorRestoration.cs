#if B99_ALL_STANDARD
using UnityEngine;
namespace RearrangedS282
{
    internal static class JointAnchorRestoration
    {
        // PhysX recaptures the joint frame even when the auto-configure flag is
        // assigned its current value. Preserve the reference pose on no-op restores.
        internal static void Restore(Joint joint,Vector3 anchor,Vector3 connected,bool auto)
        {
            var rest=TurnToRest(joint);
            try
            {
                bool moveAnchor=(joint.anchor-anchor).sqrMagnitude>1e-12f;
                bool moveConnected=(joint.connectedAnchor-connected).sqrMagnitude>1e-12f;
                if(moveAnchor||moveConnected)
                {
                    if(joint.autoConfigureConnectedAnchor)joint.autoConfigureConnectedAnchor=false;
                    if(moveAnchor)joint.anchor=anchor;
                    if(moveConnected)joint.connectedAnchor=connected;
                    CabControlTrace.Rehome(joint);
                }
                if(joint.autoConfigureConnectedAnchor!=auto)joint.autoConfigureConnectedAnchor=auto;
            }
            finally{rest.Return();}
        }

        // James, 2 Dec 2026: the air compressor valve (external C_BrakeCompressor) seemed to flicker
        // in the structural run. Like the dynamo, it is a native rotary on the external
        // interactables, but WheelRearranger moved it with its air pump by writing its transform
        // alone: a joint to a body outside it kept its old connected anchor and pulled it back.
        // Move a control root as BodyLengthCab moves the dynamo: joints to outside bodies (or to
        // the world) take the displacement in their connected anchor, each written at rest
        // (TurnToRest), then the root and its rigidbodies move together. Returns the joints moved.
        internal static int MoveJointed(Transform part,Vector3 displacement)
        {
            if(part==null||displacement.sqrMagnitude<1e-12f)return 0;
            int moved=0;
            foreach(var joint in part.GetComponentsInChildren<Joint>(true))
            {
                var connected=joint.connectedBody;
                if(connected!=null&&(connected.transform==part||connected.transform.IsChildOf(part)))continue;
                var rest=TurnToRest(joint);
                try
                {
                    if(joint.autoConfigureConnectedAnchor)joint.autoConfigureConnectedAnchor=false;
                    joint.connectedAnchor+=connected!=null?connected.transform.InverseTransformVector(displacement):displacement;
                    CabControlTrace.Rehome(joint);
                    moved++;
                }
                finally{rest.Return();}
            }
            var bodies=part.GetComponentsInChildren<Rigidbody>(true);
            var positions=new Vector3[bodies.Length];
            for(int i=0;i<bodies.Length;i++)positions[i]=bodies[i].position;
            part.position+=displacement;
            for(int i=0;i<bodies.Length;i++)if(bodies[i]!=null)bodies[i].position=positions[i]+displacement;
            return moved;
        }

        // Ghost dynamo (James's 3.1.0 structural run, 1 Dec 2026, dynamoOnSuite): with the
        // external C_Dynamo generator switch ON (hinge 90.6 deg, spring target 90), the first
        // body conversion's hinge write (BodyLengthCab: auto-configure off, connected anchor
        // moved) left the switch at 180 deg: its rest frame was re-captured at the current
        // deflection, so the spring then drove it a further 90 deg past its 0..90 limits, read
        // as "off", and later conversions oscillated (value 0<->1, 38-77 deg within a second).
        // With the switch off the same mechanism only creeps (~0.003 deg per conversion).
        // A plain native PhysX hinge probe (evidence/dynamo-joint-tests/RecaptureProbe.cs) did
        // not reproduce it; the game's rotary (RotaryBase + HingeJointAngleFix) did.
        // Turn a hinged body back to its zero angle about its own axis for the write, then
        // Return() it, so any re-capture happens at rest. Both the rigidbody pose and the
        // transform are turned and restored, since HingeJointAngleFix reads the transform.
        // Allocation-free: BodyLengthCab calls this from its frame scan.
        internal struct RestPose
        {
            internal Rigidbody Body;internal Quaternion Rotation,TransformRotation;internal Vector3 Position,TransformPosition;
            internal void Return()
            {
                if(Body==null)return;
                Body.transform.SetPositionAndRotation(TransformPosition,TransformRotation);
                Body.rotation=Rotation;Body.position=Position;
            }
        }
        internal static RestPose TurnToRest(Joint joint)
        {
            var hinge=joint as HingeJoint;
            var body=hinge!=null?hinge.GetComponent<Rigidbody>():null;
            float angle=body!=null?hinge.angle:0f;
            if(body==null||float.IsNaN(angle)||Mathf.Abs(angle)<1e-3f)return default;
            var pose=new RestPose{Body=body,Rotation=body.rotation,Position=body.position,
                TransformRotation=body.transform.rotation,TransformPosition=body.transform.position};
            Vector3 pivot=body.position+body.rotation*Vector3.Scale(hinge.anchor,body.transform.lossyScale);
            Vector3 axis=(body.rotation*hinge.axis).normalized;
            // Unity's hinge angle sign depends on the joint frame; take whichever
            // turn actually reaches the zero angle.
            Turn(pose,pivot,axis,-angle);
            if(Mathf.Abs(hinge.angle)>Mathf.Abs(angle)*.5f)Turn(pose,pivot,axis,angle);
            return pose;
        }
        // Both poses take the rigidbody's turned pose: the transform can lag the body (a
        // teleported or not yet synced body), and Unity derives the frame from the transform.
        private static void Turn(RestPose pose,Vector3 pivot,Vector3 axis,float degrees)
        {
            var q=Quaternion.AngleAxis(degrees,axis);
            Quaternion rotation=q*pose.Rotation;Vector3 position=pivot+q*(pose.Position-pivot);
            pose.Body.transform.SetPositionAndRotation(position,rotation);
            pose.Body.rotation=rotation;pose.Body.position=position;
        }
    }
}
#endif
