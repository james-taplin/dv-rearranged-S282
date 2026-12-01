using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Native Unity PhysX check of the 30 Nov 2026 dynamo hypothesis: does
// BodyLengthCab's flag/anchor write (or production Restore) on a runtime rotary
// hinge turned away from rest recapture its spring frame? This generic setup says
// no. 1 Dec 2026: it was misleading. James's 3.1.0 dynamoOnSuite and the
// game-ordered GameSequenceProbe show the re-capture does happen in the game's
// order (switch turned by its transform, separate interior/external roots), and
// production now turns the switch to rest for the write (JointAnchorRestoration).
public static class DynamoJointProbe
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);checks++;}
    public static IEnumerator Run(string output)
    {
        var config=JObject.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(typeof(DynamoJointProbe).Assembly.Location),"joint-config.json")));
        var core=Assembly.LoadFrom((string)config["core"]);
        var type=core.GetType("RearrangedS282.JointAnchorRestoration",true);
                var restore=type.GetMethod("Restore",BindingFlags.Static|BindingFlags.NonPublic);
        bool automatic=Physics.autoSimulation;Physics.autoSimulation=false;
        var rows=new JArray();
        try
        {
            foreach(float turned in new[]{60f,-45f,135f})
            foreach(string mode in new[]{"spring-control","cab-write","production-restore"})
            {
                var parent=new GameObject("external root");parent.transform.position=new Vector3(3,1,-2);
                parent.transform.rotation=Quaternion.Euler(0,30,0);
                var parentBody=parent.AddComponent<Rigidbody>();parentBody.isKinematic=true;
                var control=new GameObject("C_Dynamo");control.transform.SetParent(parent.transform,false);
                control.transform.localPosition=new Vector3(-.1f,3.5f,2.09f);
                var body=control.AddComponent<Rigidbody>();body.useGravity=false;body.mass=1;body.drag=0;body.angularDrag=0;
                var hinge=control.AddComponent<HingeJoint>();hinge.connectedBody=parentBody;
                hinge.axis=Vector3.right;hinge.anchor=new Vector3(0,.02f,0);
                // Native rotaries hold their notches with a spring toward a target.
                hinge.useSpring=true;hinge.spring=new JointSpring{spring=40,damper=4,targetPosition=0};
                Physics.SyncTransforms();Physics.Simulate(.0001f);
                var restRotation=body.rotation;var restPosition=body.position;
                var axis=control.transform.TransformDirection(hinge.axis);
                var pivot=control.transform.TransformPoint(hinge.anchor);
                var turn=Quaternion.AngleAxis(turned,axis);
                body.rotation=turn*restRotation;body.position=pivot+turn*(restPosition-pivot);
                body.velocity=body.angularVelocity=Vector3.zero;
                Physics.SyncTransforms();
                var rotation=body.rotation;var position=body.position;
                var connected=hinge.connectedAnchor;
                Action write=()=>{if(hinge.autoConfigureConnectedAnchor)hinge.autoConfigureConnectedAnchor=false;hinge.connectedAnchor=connected;};
                if(mode!="spring-control")write();
                if(mode=="production-restore")restore.Invoke(null,new object[]{hinge,hinge.anchor,connected+new Vector3(0,0,.001f),true});
                Check(Quaternion.Angle(body.rotation,rotation)<.01f&&(body.position-position).sqrMagnitude<1e-8f,mode+" body pose was not restored");
                // Back at the true rest pose, the spring must keep the valve there.
                // The control is released where it is turned and must spring home.
                if(mode!="spring-control"){body.rotation=restRotation;body.position=restPosition;}
                body.velocity=body.angularVelocity=Vector3.zero;body.sleepThreshold=0;body.WakeUp();
                Physics.SyncTransforms();
                for(int step=0;step<150;step++)Physics.Simulate(.02f);
                float drift=Quaternion.Angle(body.rotation,restRotation);
                rows.Add(new JObject{["turned"]=turned,["mode"]=mode,["restDriftDeg"]=drift,["unityAngle"]=hinge.angle});
                Check(drift<2f,mode+(mode=="spring-control"?" fixture spring did not return the valve: ":" moved the hinge spring frame: drift ")+drift);
                UnityEngine.Object.DestroyImmediate(parent);
            }
            File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["results"]=rows,
                ["scope"]="Native Unity PhysX HingeJoint in a generic setup; BodyLengthCab write pattern and production JointAnchorRestoration.Restore keep the spring frame here. Does not reproduce the in-game fault; see GameSequenceProbe."}.ToString());
        }
        catch(Exception ex)
        {
            File.WriteAllText(output,new JObject{["passed"]=false,["checks"]=checks,["error"]=ex.ToString(),["results"]=rows}.ToString());
        }
        finally{Physics.autoSimulation=automatic;}
        yield break;
    }
}
