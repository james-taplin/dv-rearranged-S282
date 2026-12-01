#if B99_ALL_STANDARD
using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace RearrangedS282
{
    // Ghost-dynamo evidence (Nexus, 1 Dec 2026): after some conversions the
    // external generator switch sits handle-down when off and turns the other way.
    // Record the C_Dynamo hierarchy, rigidbodies and hinge before and after each
    // structural conversion. Diagnostic only: it never fails or alters a case.
    internal static partial class Stage2RuntimeChecks
    {
        private const string DynamoPath="Interactables/C_Dynamo";

        internal static JObject CaptureDynamo(TrainCar car)
        {
            var row=new JObject{["time"]=Time.realtimeSinceStartup};
            try
            {
                var external=car.loadedExternalInteractables;
                row["externalLoaded"]=external!=null;
                if(external==null)return row;
                row["externalInstance"]=external.GetInstanceID();
                var root=external.transform.Find(DynamoPath);
                row["found"]=root!=null;
                if(root==null)return row;
                row["ownedByBodyLengthCab"]=BodyLengthCab.Owns(car,root);
                row["rootBody"]=Vector(car.transform.InverseTransformPoint(root.position));
                var parts=new JArray();row["parts"]=parts;
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                {
                    var part=new JObject{["path"]=RelativePath(root,t),["active"]=t.gameObject.activeSelf,
                        ["localPosition"]=Vector(t.localPosition),["localRotation"]=Rotation(t.localRotation),
                        ["localEuler"]=Vector(t.localEulerAngles),
                        ["carRotation"]=Rotation(Quaternion.Inverse(car.transform.rotation)*t.rotation)};
                    var body=t.GetComponent<Rigidbody>();
                    if(body!=null)part["rigidbody"]=new JObject{["kinematic"]=body.isKinematic,["sleeping"]=body.IsSleeping(),
                        ["carPosition"]=Vector(car.transform.InverseTransformPoint(body.position)),
                        ["carRotation"]=Rotation(Quaternion.Inverse(car.transform.rotation)*body.rotation),
                        ["transformMatchesBody"]=Quaternion.Angle(body.rotation,t.rotation)<.01f&&(body.position-t.position).sqrMagnitude<1e-8f};
                    foreach(var joint in t.GetComponents<Joint>())
                    {
                        var j=new JObject{["type"]=joint.GetType().Name,["enableCollision"]=joint.enableCollision,["anchor"]=Vector(joint.anchor),
                            ["connectedAnchor"]=Vector(joint.connectedAnchor),["autoConfigure"]=joint.autoConfigureConnectedAnchor,
                            ["axis"]=Vector(joint.axis),["connectedBody"]=joint.connectedBody!=null?RelativePath(car.transform,joint.connectedBody.transform):null,
                            ["ownedByBodyLengthCab"]=BodyLengthCab.OwnsJoint(car,joint)};
                        if(joint is HingeJoint hinge)
                        {
                            j["angle"]=hinge.angle;j["useSpring"]=hinge.useSpring;j["springTarget"]=hinge.spring.targetPosition;
                            j["useLimits"]=hinge.useLimits;j["limits"]=new JArray(hinge.limits.min,hinge.limits.max);
                        }
                        (part["joints"] as JArray??(JArray)(part["joints"]=new JArray())).Add(j);
                    }
                    foreach(var control in t.GetComponents<MonoBehaviour>().Where(c=>c!=null&&c.GetType().Namespace=="DV.CabControls"))
                    {
                        var value=control.GetType().GetProperty("Value")?.GetValue(control,null);
                        (part["controls"] as JArray??(JArray)(part["controls"]=new JArray())).Add(new JObject{["type"]=control.GetType().Name,
                            ["value"]=value is float f?(JToken)f:null});
                    }
                    parts.Add(part);
                }
            }
            catch(Exception ex){row["error"]=ex.ToString();}
            return row;
        }

        // Compare the after capture with the stock baseline: report the largest
        // car-frame rotation change of any part and of any hinge's own angle.
        internal static JObject CompareDynamo(JObject baseline,JObject current)
        {
            var result=new JObject();
            try
            {
                if(baseline?["parts"]==null||current?["parts"]==null){result["comparable"]=false;return result;}
                result["comparable"]=true;
                result["sameExternalInstance"]=(int?)baseline["externalInstance"]==(int?)current["externalInstance"];
                float worst=0f;string worstPath=null;
                foreach(JObject part in current["parts"])
                {
                    var before=baseline["parts"].FirstOrDefault(p=>(string)p["path"]==(string)part["path"]);
                    if(before==null)continue;
                    float angle=Quaternion.Angle(Q((JArray)before["localRotation"]),Q((JArray)part["localRotation"]));
                    if(angle>worst){worst=angle;worstPath=(string)part["path"];}
                }
                result["maxLocalRotationChangeDeg"]=worst;result["maxLocalRotationChangePath"]=worstPath;
                var hinges=current["parts"].SelectMany(p=>p["joints"]?.Children()??Enumerable.Empty<JToken>()).Where(j=>j["angle"]!=null).ToArray();
                result["hingeAngles"]=new JArray(hinges.Select(j=>j["angle"]));
            }
            catch(Exception ex){result["error"]=ex.ToString();}
            return result;
        }

        private static Quaternion Q(JArray q)=>new Quaternion((float)q[0],(float)q[1],(float)q[2],(float)q[3]);

        private static string RelativePath(Transform root,Transform t)
        {
            if(t==root)return ".";
            string path=t.name;
            for(var p=t.parent;p!=null&&p!=root;p=p.parent)path=p.name+"/"+path;
            return path;
        }
    }
}
#endif
