using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class JointRestPoseProbe
{
    static int checks;
    static void Check(bool ok,string message){if(!ok)throw new InvalidOperationException(message);checks++;}
    static float Roll(Rigidbody body)
    {float z=body.rotation.eulerAngles.z;return z>180?z-360:z;}
    public static IEnumerator Run(string output)
    {
        var config=JObject.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(typeof(JointRestPoseProbe).Assembly.Location),"joint-config.json")));
        var core=Assembly.LoadFrom((string)config["core"]);
        var restore=core.GetType("RearrangedS282.JointAnchorRestoration",true).GetMethod("Restore",BindingFlags.Static|BindingFlags.NonPublic);
        bool automatic=Physics.autoSimulation;Physics.autoSimulation=false;
        var rows=new JArray();
        try
        {
            // Native Bogie.SetupPhysics/SetupJointSettings constants, isolated
            // from rail travel. Fixed bogies represent the observed level rails.
            foreach(string mode in new[]{"untouched","rewrite-connected","restore-triplet","rewrite-auto","compare-before-write","single-native-refresh","production-restore"})
            {
                var root=new GameObject("joint experiment body");var body=root.AddComponent<Rigidbody>();
                body.mass=62039.6f;body.centerOfMass=new Vector3(0,2,0);
                body.inertiaTensor=new Vector3(900000,900000,100000);body.sleepThreshold=0;
                body.solverIterations=12;body.solverVelocityIterations=12;
                var joints=new List<ConfigurableJoint>();var bogies=new List<GameObject>();
                var initial=new List<Vector3>();
                foreach(float z in new[]{-2.4f,2.4f})
                {
                    var go=new GameObject("fixed track bogie");bogies.Add(go);go.transform.position=Vector3.forward*z;
                    var rb=go.AddComponent<Rigidbody>();rb.isKinematic=true;rb.mass=31019.8f;
                    var joint=go.AddComponent<ConfigurableJoint>();joint.anchor=Vector3.up;
                    joint.axis=Vector3.forward;joint.connectedBody=body;joint.autoConfigureConnectedAnchor=false;
                    joint.xMotion=ConfigurableJointMotion.Locked;joint.yMotion=joint.zMotion=ConfigurableJointMotion.Limited;
                    joint.angularXMotion=ConfigurableJointMotion.Limited;joint.angularYMotion=joint.angularZMotion=ConfigurableJointMotion.Free;
                    joint.linearLimit=new SoftJointLimit{limit=.3f};joint.linearLimitSpring=new SoftJointLimitSpring();
                    float multiplier=124079.2f/115000f;
                    joint.yDrive=new JointDrive{positionSpring=9000000*multiplier,positionDamper=900000*multiplier,maximumForce=float.MaxValue};
                    joint.zDrive=joint.angularXDrive=new JointDrive{positionSpring=4500000*multiplier,positionDamper=450000*multiplier,maximumForce=float.MaxValue};
                    joint.lowAngularXLimit=new SoftJointLimit{limit=-5};joint.highAngularXLimit=new SoftJointLimit{limit=5};
                    joint.connectedAnchor=new Vector3(0,1+body.mass*Physics.gravity.y/joint.yDrive.positionSpring,z);
                    initial.Add(joint.connectedAnchor);joints.Add(joint);
                }
                body.rotation=Quaternion.AngleAxis(.05f,Vector3.forward);Physics.SyncTransforms();
                var angles=new JArray(Roll(body));int writes=0;
                for(int n=0;n<60;n++)
                {
                    for(int i=0;i<joints.Count;i++)
                    {
                        var j=joints[i];var anchor=initial[i];
                        if(mode=="rewrite-connected"||mode=="single-native-refresh"&&n==0){j.connectedAnchor=anchor;writes++;}
                        if(mode=="rewrite-auto"){j.autoConfigureConnectedAnchor=false;writes++;}
                        if(mode=="restore-triplet"){j.autoConfigureConnectedAnchor=false;j.connectedAnchor=anchor;j.autoConfigureConnectedAnchor=false;writes+=3;}
                        if(mode=="compare-before-write"&&(j.connectedAnchor-anchor).sqrMagnitude>1e-12f){j.connectedAnchor=anchor;writes++;}
                        if(mode=="production-restore"){
                            restore.Invoke(null,new object[]{j,Vector3.up,anchor,false});
                            Check(j.anchor==Vector3.up&&j.connectedAnchor==anchor&&!j.autoConfigureConnectedAnchor,"No-op restoration preserves native anchors/flag");
                        }
                    }
                    for(int step=0;step<50;step++)Physics.Simulate(.02f);
                    angles.Add(Roll(body));
                }
                rows.Add(new JObject{["mode"]=mode,["writes"]=writes,["finalRoll"]=Roll(body),["samples"]=angles});
                foreach(var go in bogies)UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(root);
            }
            float Final(string mode)=>(float)rows.Single(r=>(string)r["mode"]==mode)["finalRoll"];
            foreach(var mode in new[]{"untouched","rewrite-connected","compare-before-write","single-native-refresh","production-restore"})
                Check(Math.Abs(Final(mode))<=.05f,"Unchanged joint must not accumulate roll: "+mode);
            Check(Math.Abs(Final("restore-triplet"))>.1f,"Negative control must reproduce drift in old restore");
            Check(Math.Abs(Final("rewrite-auto"))>.1f,"Auto-configure setter isolation must reproduce drift");
            var holder=new GameObject("changed joint anchor test");holder.AddComponent<Rigidbody>().isKinematic=true;
            var changed=holder.AddComponent<ConfigurableJoint>();changed.autoConfigureConnectedAnchor=false;
            var expectedLocal=new Vector3(1,2,3);var expectedConnected=new Vector3(4,5,6);
            restore.Invoke(null,new object[]{changed,expectedLocal,expectedConnected,false});
            Check(changed.anchor==expectedLocal&&changed.connectedAnchor==expectedConnected&&!changed.autoConfigureConnectedAnchor,"Changed local and connected anchors restore");
            changed.autoConfigureConnectedAnchor=true;
            restore.Invoke(null,new object[]{changed,expectedLocal,expectedConnected,false});
            Check(changed.anchor==expectedLocal&&changed.connectedAnchor==expectedConnected&&!changed.autoConfigureConnectedAnchor,"Auto-configured joint restores explicit anchors/false flag");
            restore.Invoke(null,new object[]{changed,expectedLocal,expectedConnected,true});
            Check(changed.autoConfigureConnectedAnchor,"Originally automatic mode can be restored");
            UnityEngine.Object.DestroyImmediate(holder);
        }
        finally{Physics.autoSimulation=automatic;}
        File.WriteAllText(output,new JObject{["passed"]=true,["checks"]=checks,["results"]=rows,
            ["scope"]="Private Unity/PhysX experiment, native joint constants with fixed track bodies and explicit inertia. No DV gameplay; assess hypothesis from controls, not an assumed growth factor."}.ToString());
        yield break;
    }
}
