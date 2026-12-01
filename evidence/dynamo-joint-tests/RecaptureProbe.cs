using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

// 1 Dec 2026 follow-up to DynamoJointProbe. James's 11:50 structural report shows
// the external C_Dynamo hinge rest angle creeping ~0.003 deg per body conversion,
// yet the 30 Nov probe found anchor writes keep the frame. Find which operation a
// conversion performs actually re-captures a native-like hinge (gravity, spring,
// 0..90 limits) when written with the switch turned 60 deg. Result (1 Dec 2026):
// none does, so the at-rest wrapper was not shipped. Fails if any op re-captures.
public static class DynamoRecaptureProbe
{
    sealed class Rig{public GameObject Parent;public Rigidbody Body;public HingeJoint Hinge;public Quaternion Rest;public Vector3 RestPosition;public float Turned;}

    static Rig Build()
    {
        var parent=new GameObject("external root");parent.transform.position=new Vector3(3,1,-2);
        parent.transform.rotation=Quaternion.Euler(0,30,0);
        var parentBody=parent.AddComponent<Rigidbody>();parentBody.isKinematic=true;
        var control=new GameObject("C_Dynamo");control.transform.SetParent(parent.transform,false);
        control.transform.localPosition=new Vector3(-.1f,3.5f,2.09f);
        var body=control.AddComponent<Rigidbody>();body.mass=1;
        var hinge=control.AddComponent<HingeJoint>();hinge.connectedBody=parentBody;
        hinge.axis=Vector3.right;hinge.anchor=new Vector3(0,.02f,0);
        hinge.useSpring=true;hinge.spring=new JointSpring{spring=40,damper=4,targetPosition=0};
        hinge.useLimits=true;hinge.limits=new JointLimits{min=0,max=90};
        Physics.SyncTransforms();
        for(int i=0;i<100;i++)Physics.Simulate(.02f);
        return new Rig{Parent=parent,Body=body,Hinge=hinge,Rest=body.rotation,RestPosition=body.position};
    }

    static void Teleport(Rig rig,float degrees)
    {
        var axis=(rig.Rest*rig.Hinge.axis).normalized;
        var pivot=rig.RestPosition+rig.Rest*rig.Hinge.anchor;
        var q=Quaternion.AngleAxis(degrees,axis);
        rig.Body.rotation=q*rig.Rest;rig.Body.position=pivot+q*(rig.RestPosition-pivot);
        rig.Body.velocity=rig.Body.angularVelocity=Vector3.zero;
    }

    public static IEnumerator Run(string output)
    {
        var config=JObject.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(typeof(DynamoRecaptureProbe).Assembly.Location),"joint-config.json")));
        var core=Assembly.LoadFrom((string)config["core"]);
        var type=core.GetType("RearrangedS282.JointAnchorRestoration",true);
        var restore=type.GetMethod("Restore",BindingFlags.Static|BindingFlags.NonPublic);
        bool automatic=Physics.autoSimulation;Physics.autoSimulation=false;
        var rows=new JArray();bool passed=true;string failure=null;
        var ops=new (string name,Action<Rig> act)[]
        {
            ("none",r=>{}),
            ("connectedAnchor same",r=>r.Hinge.connectedAnchor=r.Hinge.connectedAnchor),
            ("connectedAnchor +1mm",r=>{r.Hinge.autoConfigureConnectedAnchor=false;r.Hinge.connectedAnchor+=new Vector3(0,0,.001f);}),
            ("autoConfigure true->false",r=>r.Hinge.autoConfigureConnectedAnchor=false),
            ("autoConfigure false->true",r=>r.Hinge.autoConfigureConnectedAnchor=true),
            ("anchor same",r=>r.Hinge.anchor=r.Hinge.anchor),
            ("axis same",r=>r.Hinge.axis=r.Hinge.axis),
            ("spring same",r=>r.Hinge.spring=r.Hinge.spring),
            ("limits same",r=>r.Hinge.limits=r.Hinge.limits),
            ("connectedBody same",r=>r.Hinge.connectedBody=r.Hinge.connectedBody),
            ("GameObject off/on",r=>{r.Body.gameObject.SetActive(false);r.Body.gameObject.SetActive(true);}),
            ("ShiftRoot 1 m",r=>{var p=r.Body.position;r.Parent.transform.position+=r.Parent.transform.forward;r.Body.position=p+r.Parent.transform.forward;}),
            ("production Restore",r=>restore.Invoke(null,new object[]{r.Hinge,r.Hinge.anchor,r.Hinge.connectedAnchor+new Vector3(0,0,.001f),true})),
        };
        try
        {
            foreach(var op in ops)
            {
                var rig=Build();
                if(op.name=="autoConfigure false->true"){rig.Hinge.autoConfigureConnectedAnchor=false;}
                // Turn inside the 0..90 limits, whichever sign the frame uses.
                Teleport(rig,60);float live=rig.Hinge.angle;
                if(Mathf.Abs(live-60)>5&&Mathf.Abs(live+60)>5){Teleport(rig,-60);live=rig.Hinge.angle;}
                var heldRotation=rig.Body.rotation;
                op.act(rig);
                float heldDrift=Quaternion.Angle(rig.Body.rotation,heldRotation);
                Physics.SyncTransforms();
                // Release from the turned pose: the spring should bring it home.
                rig.Body.velocity=rig.Body.angularVelocity=Vector3.zero;rig.Body.WakeUp();
                for(int i=0;i<250;i++)Physics.Simulate(.02f);
                var parentTurn=rig.Parent.transform.rotation*Quaternion.Inverse(Quaternion.Euler(0,30,0));
                float home=Quaternion.Angle(rig.Body.rotation,parentTurn*rig.Rest);
                rows.Add(new JObject{["op"]=op.name,["liveAngleAfterTurn"]=live,["poseChangedByOp"]=heldDrift,["restDriftDeg"]=home,["finalHingeAngle"]=rig.Hinge.angle});
                if(home>.05f){passed=false;failure=(failure??"")+op.name+" re-captured: drift "+home+"; ";}
                UnityEngine.Object.DestroyImmediate(rig.Parent);
            }
        }
        catch(Exception ex){passed=false;failure=ex.ToString();}
        finally{Physics.autoSimulation=automatic;}
        File.WriteAllText(output,new JObject{["passed"]=passed,["failure"]=failure,["results"]=rows,
            ["scope"]="Native Unity PhysX HingeJoint with gravity, spring and 0..90 limits, switch turned 60 deg when each operation runs. Not the game-loaded C_Dynamo."}.ToString());
        yield break;
    }
}
