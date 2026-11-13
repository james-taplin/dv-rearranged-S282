#if B99_ALL_STANDARD
using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace RearrangedS282
{
    internal static partial class Stage2RuntimeChecks
    {
        internal const double RotationRollLimitDegrees=1.0;
        private static JArray Vector(Vector3 v)=>new JArray(v.x,v.y,v.z);
        private static JArray Rotation(Quaternion q)=>new JArray(q.x,q.y,q.z,q.w);
        private static JObject CaptureRotation(TrainCar car)
        {
            JObject Body(Rigidbody rb)=>rb==null?new JObject{["missing"]=true}:new JObject{
                ["instance"]=rb.GetInstanceID(),["position"]=Vector(rb.position),["rotation"]=Rotation(rb.rotation),
                ["velocity"]=Vector(rb.velocity),["angularVelocityRadPerSec"]=Vector(rb.angularVelocity),
                ["localCentreOfMass"]=Vector(rb.centerOfMass),["massKg"]=rb.mass,["constraints"]=rb.constraints.ToString(),
                ["kinematic"]=rb.isKinematic,["sleeping"]=rb.IsSleeping(),
                ["joints"]=new JArray(rb.GetComponents<Joint>().Select(j=>{
                    var data=new JObject{["type"]=j.GetType().Name,["instance"]=j.GetInstanceID(),
                        ["connectedBody"]=j.connectedBody!=null?(int?)j.connectedBody.GetInstanceID():null,
                        ["anchor"]=Vector(j.anchor),["connectedAnchor"]=Vector(j.connectedAnchor),
                        ["autoAnchor"]=j.autoConfigureConnectedAnchor,["axis"]=Vector(j.axis)};
                    if(j is ConfigurableJoint c){data["linearMotion"]=new JArray(c.xMotion.ToString(),c.yMotion.ToString(),c.zMotion.ToString());
                        data["angularMotion"]=new JArray(c.angularXMotion.ToString(),c.angularYMotion.ToString(),c.angularZMotion.ToString());
                        data["secondaryAxis"]=Vector(c.secondaryAxis);data["targetRotation"]=Rotation(c.targetRotation);}
                    return data;
                }))};
            return new JObject{["time"]=Time.realtimeSinceStartup,["rootRotation"]=Rotation(car.transform.rotation),
                ["root"]=Body(car.rb),["interiorRotation"]=car.interior!=null?Rotation(car.interior.rotation):null,
                ["interior"]=Body(car.interior!=null?car.interior.GetComponent<Rigidbody>():null),
                ["bogies"]=new JArray(car.Bogies.Select(b=>new JObject{["front"]=b.isFrontBogie,
                    ["track"]=b.track!=null?b.track.name:null,["span"]=b.traveller?.Span,["body"]=Body(b.rb)}))};
        }
        internal static double RelativeRoll(JArray reference,JArray current)
        {
            double[] Unit(JArray q)
            {
                if(q==null||q.Count!=4)throw new InvalidOperationException("Rotation quaternion is missing.");
                var a=q.Select(x=>(double)x).ToArray();double n=Math.Sqrt(a.Sum(x=>x*x));
                if(a.Any(x=>double.IsNaN(x)||double.IsInfinity(x))||n<1e-9)throw new InvalidOperationException("Rotation quaternion is invalid.");
                return a.Select(x=>x/n).ToArray();
            }
            var a=Unit(reference);var b=Unit(current);
            // Inverse(reference) * current; project its up direction into the
            // reference right/up plane. World heading/cant is not assumed zero.
            double x=a[3]*b[0]-a[0]*b[3]-a[1]*b[2]+a[2]*b[1];
            double y=a[3]*b[1]+a[0]*b[2]-a[1]*b[3]-a[2]*b[0];
            double z=a[3]*b[2]-a[0]*b[1]+a[1]*b[0]-a[2]*b[3];
            double w=a[3]*b[3]+a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
            return Math.Atan2(-2*(x*y-z*w),1-2*(x*x+z*z))*180/Math.PI;
        }
        internal static void ValidateRotation(JObject baseline,JObject before,JObject after,JObject result)
        {
            double cumulative=RelativeRoll((JArray)baseline?["rootRotation"],(JArray)after?["rootRotation"]);
            double step=RelativeRoll((JArray)before?["rootRotation"],(JArray)after?["rootRotation"]);
            result["rollFromStartDegrees"]=cumulative;result["rollThisChangeDegrees"]=step;
            result["rollLimitDegrees"]=RotationRollLimitDegrees;
            result["rotationPassed"]=Math.Abs(cumulative)<=RotationRollLimitDegrees&&Math.Abs(step)<=RotationRollLimitDegrees;
            if((bool)result["rotationPassed"]!=true)throw new InvalidOperationException(
                "Locomotive roll changed: "+cumulative.ToString("F3")+" degrees from test start, "+step.ToString("F3")+" this change (limit "+RotationRollLimitDegrees+" degree). Inspect rotation snapshots; this does not identify the cause.");
        }
        private static void RecordRotation(TrainCar car,JObject baseline,JObject row)
        {
            var after=CaptureRotation(car);row["rotationAfter"]=after;
            ValidateRotation(baseline,(JObject)row["rotationBefore"],after,row);
        }
    }
}
#endif
