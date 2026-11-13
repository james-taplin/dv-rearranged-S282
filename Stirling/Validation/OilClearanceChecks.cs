using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DV.Util;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static partial class BodyRecipeProbe
{
    // Exact authored bundle triangles and the production motion/provider binding.
    // Native cup dimensions include the entire continuous lid-opening envelope.
    // The cup's native Sync copies position only, leaving its orientation upright.
    static void CheckStirlingOil(TrainCar car, IEnumerable<object> motions, Transform kit, string output)
    {
        float cy=(float)T("StirlingLayout").GetField("DriverY",F).GetValue(null);
        float cz=(float)T("StirlingLayout").GetField("DriverZ",F).GetValue(null);
        float clearRadius=float.PositiveInfinity;
        foreach(var filter in kit.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!filter.name.StartsWith("solid_guard_")&&!filter.name.StartsWith("guard_lower_bead_"))continue;
            var matrix=car.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var points=filter.sharedMesh.vertices.Select(matrix.MultiplyPoint3x4).Select(v=>new Vector2(v.y-cy,v.z-cz)).ToArray();
            var triangles=filter.sharedMesh.triangles;
            for(int i=0;i<triangles.Length;i+=3)
                clearRadius=Mathf.Min(clearRadius,OilTriangleRadius(points[triangles[i]],points[triangles[i+1]],points[triangles[i+2]]));
        }
        Check(!float.IsInfinity(clearRadius)&&clearRadius>.6369f,"Actual bundle contains the full circular oilcup relief");
        float maxSweep=0,railGap=float.PositiveInfinity;int poses=0;
        foreach(var motion in motions)
        {
            var component=(Component)motion;var drive=component.transform.parent;
            var source=(Transform)Get(motion,"sourceWheel");var phase=source.localRotation;
            var providerTransform=drive.Find("s282_mech_wheels_connect/s282_mech_push_rod_to_connect/Oiling2");
            Check(providerTransform!=null,"Native big-end oil provider survives Single presentation");
            var original=providerTransform.localPosition;
            var provider=providerTransform.gameObject.AddComponent<PositionSyncProvider>();provider.syncTag="fixture rod "+drive.name;
            var consumerTransform=Child(car.transform,"[fixture native big-end cup]");
            var consumer=consumerTransform.gameObject.AddComponent<PositionSyncConsumer>();consumer.syncTag=provider.syncTag;consumer.SetProviderTransform(provider);
            Call(T("StirlingMotion"),"BindOil",motion,provider,consumer);
            var crossTransform=drive.Find("s282_mech_push_rod/Oiling1");
            var crossOriginal=crossTransform.localPosition;
            var crossProvider=crossTransform.gameObject.AddComponent<PositionSyncProvider>();crossProvider.syncTag="fixture crosshead "+drive.name;
            var crossExternal=Child(car.transform,"[fixture native crosshead cup]");
            // Both native consumer roots are identity. Only the right long-cup
            // body mesh is rotated180deg; the recorded bounds include that handedness.
            crossExternal.localRotation=Quaternion.identity;
            var crossRotation=crossExternal.rotation;
            var crossConsumer=crossExternal.gameObject.AddComponent<PositionSyncConsumer>();crossConsumer.syncTag=crossProvider.syncTag;crossConsumer.SetProviderTransform(crossProvider);
            Call(T("StirlingMotion"),"BindOil",motion,crossProvider,crossConsumer);
            var crosshead=(Transform)Get(motion,"crosshead");
            for(int step=0;step<2880;step++)
            {
                source.localRotation=Quaternion.Euler(step*.125f,0,0);
                Call(T("StirlingMotion"),"Evaluate",motion);
                Check((consumer.transform.position-provider.transform.position).sqrMagnitude<1e-10f,"Native consumer follows the production big-end provider");
                Check(Quaternion.Angle(consumer.transform.rotation,car.transform.rotation)<.001f,"Native cup stays upright through rod rocking");
                var mount=car.transform.InverseTransformPoint(consumer.transform.position);
                foreach(float y in new[]{-.01751515f,.10603917f})foreach(float z in new[]{-.03660891f,.03585136f})
                    maxSweep=Mathf.Max(maxSweep,new Vector2(mount.y+y-cy,mount.z+z-cz).magnitude);
                Check((crossConsumer.transform.position-crossProvider.transform.position).sqrMagnitude<1e-10f,"Native consumer follows crosshead provider");
                Check(Quaternion.Angle(crossExternal.rotation,crossRotation)<.001f,"Native long-cup root retains its original orientation");
                var seat=crosshead.InverseTransformPoint(crossExternal.position);
                Check(Mathf.Abs(seat.x-.105f)<1e-6f&&Mathf.Abs(seat.y-.07f)<1e-6f&&Mathf.Abs(seat.z)<1e-6f,"Native angled stem seats through crosshead side");
                float upper=seat.x-.02935830f-.065f;
                float lower=seat.y-.13153755f+.0875f;
                railGap=Mathf.Min(railGap,Mathf.Min(upper,lower));
                Check(upper>.010f&&lower>.025f,"Long cup body/lid clears upper rail and stem clears lower rail");
                // Measured stem intersects x=.09 bearing face at y[-.040121,-.027721],
                // z±.005001; its tip remains within the bearing. Original sizes only.
                Check(seat.x-.041786f>0&&seat.x-.035664f<.09f&&seat.y-.131538f>-.07f,"Native stem tip remains inside bearing volume");
                float bracketRear=(float)T("StirlingLayout").GetField("GuideFrontZ",F).GetValue(null)-.02f-.0325f;
                Check(bracketRear-(crosshead.localPosition.z+.035852f)>.095f,"Open-lid envelope stays behind fixed guide brackets");
                poses++;
            }
            source.localRotation=phase;Call(T("StirlingMotion"),"Evaluate",motion);
            // The owner retains the native original for its ordinary Dispose.
            OilRestoreChecks.Add(()=>Check((providerTransform.localPosition-original).sqrMagnitude<1e-10f,"Single oil provider restores its exact original local pose"));
            OilRestoreChecks.Add(()=>Check((crossTransform.localPosition-crossOriginal).sqrMagnitude<1e-10f,"Crosshead oil provider restores its exact original local pose"));
            UnityEngine.Object.Destroy(consumerTransform.gameObject);UnityEngine.Object.Destroy(crossExternal.gameObject);
        }
        // Radius changes at <= .00018m per .025deg step; this .125deg fixture
        // uses the corresponding .0009m conservative allowance.
        float clearance=clearRadius-maxSweep-.0009f;
        Check(clearance>.010f,"Production native cup/lid swept envelope clears both authored fenders");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(output),"oilcup-clearance.json"),new JObject {
            ["passed"]=true,["poses"]=poses,["minimumFenderRadiusM"]=clearRadius,["maximumCupEnvelopeRadiusM"]=maxSweep,
            ["crossheadMinimumRailGapM"]=railGap,["nativeCups"]=4,
            ["samplingAllowanceM"]=.0009f,["minimumClearanceM"]=clearance,
            ["scope"]="Actual compiled motion, native position sync and exact bundle triangles; conservative full-opening cup bounds. No refill interaction or gameplay acceptance."
        }.ToString());
    }
    static readonly List<Action> OilRestoreChecks=new List<Action>();
    static float OilSegmentRadius(Vector2 a,Vector2 b)
    {var d=b-a;float t=Mathf.Clamp01(-Vector2.Dot(a,d)/Mathf.Max(d.sqrMagnitude,1e-30f));return (a+t*d).magnitude;}
    static float OilCross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    static float OilTriangleRadius(Vector2 a,Vector2 b,Vector2 c)
    {
        float x=OilCross(a,b),y=OilCross(b,c),z=OilCross(c,a);
        if(Mathf.Abs(OilCross(b-a,c-a))>1e-14f&&((x>=0&&y>=0&&z>=0)||(x<=0&&y<=0&&z<=0)))return 0;
        return Mathf.Min(OilSegmentRadius(a,b),Mathf.Min(OilSegmentRadius(b,c),OilSegmentRadius(c,a)));
    }
}
