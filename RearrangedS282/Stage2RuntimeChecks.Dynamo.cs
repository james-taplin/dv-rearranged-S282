#if B99_ALL_STANDARD
using System;
using System.Collections;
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
                    // The concrete rotary lives outside DV.CabControls; match its base class.
                    foreach(var control in t.GetComponents<DV.CabControls.ControlImplBase>())
                        (part["controls"] as JArray??(JArray)(part["controls"]=new JArray())).Add(new JObject{["type"]=control.GetType().FullName,
                            ["value"]=control.Value});
                    // Native RotaryBase derives the value from this transform angle, not the hinge.
                    var fix=t.GetComponent<HingeJointAngleFix>();
                    if(fix!=null)part["angleFix"]=new JObject{["enabled"]=fix.enabled,["angle"]=fix.Angle,["percentage"]=fix.Percentage};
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

        // Switch-on body conversions (1 Dec 2026). James reproduced the flicker
        // after radio body conversions; the main suites only ever run with the
        // generator off. Turn it to the other end, convert through a short,
        // medium, articulated and long body and back, sampling the switch every
        // physics step for a second after each settle. Evidence only.
        internal static readonly int[] DynamoOnCases={27,46,9,31,10};
        private const float DynamoStableDeg=2f;

        internal static DV.CabControls.ControlImplBase DynamoControl(TrainCar car)
        {
            var root=car.loadedExternalInteractables!=null?car.loadedExternalInteractables.transform.Find(DynamoPath):null;
            return root!=null?root.GetComponent<DV.CabControls.ControlImplBase>():null;
        }

        private static JObject SampleDynamo(TrainCar car)
        {
            var control=DynamoControl(car);
            var hinge=control!=null?control.GetComponent<HingeJoint>():null;
            var fix=control!=null?control.GetComponent<HingeJointAngleFix>():null;
            return new JObject{["value"]=control!=null?(JToken)control.Value:null,["hinge"]=hinge!=null?(JToken)hinge.angle:null,
                ["angleFix"]=fix!=null?(JToken)fix.Angle:null};
        }

        private static JObject Range(JArray samples,string key)
        {
            var values=samples.Select(s=>s[key]).Where(v=>v!=null&&v.Type!=JTokenType.Null).Select(v=>(float)v).ToArray();
            return values.Length==0?null:new JObject{["min"]=values.Min(),["max"]=values.Max(),["span"]=values.Max()-values.Min()};
        }

        private static IEnumerator SampleDynamoSeconds(TrainCar car,JObject row)
        {
            var samples=new JArray();
            for(int i=0;i<50;i++){yield return new WaitForFixedUpdate();samples.Add(SampleDynamo(car));}
            row["samples"]=samples;
            row["valueRange"]=Range(samples,"value");row["hingeRange"]=Range(samples,"hinge");row["angleFixRange"]=Range(samples,"angleFix");
        }

        internal static IEnumerator RunDynamoOn(WheelRearranger runner,TrainCar subject,TrainCar control,JObject report)
        {
            var suite=new JObject{["ran"]=false};report["dynamoOnSuite"]=suite;
            var dynamo=DynamoControl(subject);
            if(dynamo==null){suite["skipReason"]="External C_Dynamo control is not loaded.";yield break;}
            int original=(int)runner.currentWA;bool originalTender=runner.PoweredTenderSelected;
            var originalChoice=CurrentTenderChoice(subject,runner);
            float originalValue=dynamo.Value,target=originalValue<.5f?1f:0f;
            suite["ran"]=true;suite["originalValue"]=originalValue;suite["targetValue"]=target;suite["originalArrangement"]=original;
            var rows=new JArray();suite["changes"]=rows;bool stable=true;
            dynamo.SetValue(target);
            for(int i=0;i<30;i++)yield return new WaitForFixedUpdate();
            var baseline=CaptureDynamo(subject);suite["onBaseline"]=baseline;
            var start=new JObject();yield return SampleDynamoSeconds(subject,start);suite["onBeforeConversions"]=start;
            var dynamoCases=ArticulatedOnly?DynamoOnCases.Where(id=>id==10||WheelArrangement.IsArticulatedId(id)).ToArray():DynamoOnCases;
            foreach(int id in dynamoCases.Concat(new[]{original}))
            {
                Status="Generator-on body conversion "+(rows.Count+1)+"/"+(dynamoCases.Length+1)+": "+WheelArrangement.WheelArrangementNames[id];
                var row=new JObject{["from"]=(int)runner.currentWA,["id"]=id};rows.Add(row);
                var ready=WaitForConversionReady(runner,()=>BodyLengthTender.ReadinessError(subject)==null);
                while(ready.MoveNext())yield return ready.Current;
                bool switched=false;
                try
                {
                    if(AbortForReadiness(report,subject,control))throw new InvalidOperationException((string)report["error"]);
                    row["dynamoBefore"]=CaptureDynamo(subject);
                    bool last=rows.Count==dynamoCases.Length+1;
                    var choice=last?originalChoice:SettingsTender(id);row["tender"]=choice.ToString();
                    switched=runner.TrySwitchStructuralBodyTender(id,choice);
                    if(!switched)throw new InvalidOperationException(runner.LastConventionalError??"Generator-on body conversion refused.");
                }
                catch(Exception ex){row["error"]=ex.ToString();stable=false;}
                if(!switched)break;
                yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                for(int frame=0;frame<120&&StructuralReadinessError(subject,control)==null&&!runner.BigEndCupsReady;frame++)yield return null;
                yield return SettleTender(runner,subject,control,CurrentTenderChoice(subject,runner));
                yield return new WaitForEndOfFrame();
                row["dynamoAfter"]=CaptureDynamo(subject);
                row["dynamoComparison"]=CompareDynamo(baseline,(JObject)row["dynamoAfter"]);
                yield return SampleDynamoSeconds(subject,row);
                float valueSpan=(float?)row["valueRange"]?["span"]??0f,fixSpan=(float?)row["angleFixRange"]?["span"]??0f;
                float rotation=(float?)row["dynamoComparison"]?["maxLocalRotationChangeDeg"]??0f;
                float valueError=Math.Abs(((float?)row["valueRange"]?["max"]??target)-target);
                row["stable"]=valueSpan<.02f&&fixSpan<DynamoStableDeg&&rotation<DynamoStableDeg&&valueError<.02f;
                if((bool)row["stable"]!=true)stable=false;
                WriteReport(report);
            }
            suite["stable"]=stable;
            try{var back=DynamoControl(subject);if(back!=null)back.SetValue(originalValue);}
            catch(Exception ex){suite["restoreValueError"]=ex.ToString();}
            for(int i=0;i<30;i++)yield return new WaitForFixedUpdate();
            suite["restoredValue"]=DynamoControl(subject)?.Value;
            suite["arrangementRestored"]=(int)runner.currentWA==original&&runner.PoweredTenderSelected==originalTender&&CurrentTenderChoice(subject,runner)==originalChoice;
            suite["limitations"]="Evidence only; does not change the structural pass. Generator switched by the native SetValue path, not a hand grab; stationary.";
        }

        internal static string DynamoOnStatus(JObject report)
        {
            var suite=report["dynamoOnSuite"];
            if(suite==null||(bool?)suite["ran"]!=true)return " Generator-on conversions did not run.";
            return (bool?)suite["stable"]==true?" Generator-on conversions: switch stable.":" Generator-on conversions: SWITCH UNSTABLE, see dynamoOnSuite.";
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
