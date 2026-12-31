using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

// Player report, 28 Dec 2026 (3.3.3, 67.6 km Mapify map): every car was deleted on resuming a save.
// DV creates saved cars before WorldMover.ForceMove, so they are restored at raw map coordinates
// (player at 57018, 202, 38085). World-space float32 rounding there is several mm.
public static partial class BodyRecipeProbe
{
    internal static JObject longMapEvidence;
    static readonly Vector3 reportedPlayer=new Vector3(57018.3f,202.2f,38085f);
    static void Pose(TrainCar car,Vector3 position,Quaternion rotation)
    {
        car.transform.SetPositionAndRotation(position,rotation);
        ((Transform)Get(car,"interior")).SetPositionAndRotation(position,rotation);
    }
    // As native InitializeExistingLogicCar: the length is measured in world space where the car stands.
    static void MeasureNative(TrainCar car)
    {
        Set(car,"_interCouplerDistance",0f);
        typeof(DV.Logic.Job.Car).GetField("length",F).SetValue(car.logicCar,car.InterCouplerDistance);
    }
    static List<KeyValuePair<string,Vector3[]>> Shapes(TrainCar car)
    {
        var result=new List<KeyValuePair<string,Vector3[]>>();
        foreach(var root in new[]{car.transform,(Transform)Get(car,"interior")})
            foreach(var c in root.GetComponentsInChildren<Collider>(true))
            {
                var v=new List<Vector3>{c.transform.localPosition};
                if(c is BoxCollider b){v.Add(b.center);v.Add(b.size);}
                else if(c is CapsuleCollider p){v.Add(p.center);v.Add(new Vector3(p.radius,p.height,0f));}
                else if(c is SphereCollider s){v.Add(s.center);v.Add(Vector3.one*s.radius);}
                else if(c is MeshCollider m&&m.sharedMesh!=null&&m.sharedMesh.isReadable)v.AddRange(m.sharedMesh.vertices);
                result.Add(new KeyValuePair<string,Vector3[]>(c.name,v.ToArray()));
            }
        return result;
    }
    static void Drop(TrainCar car)
    {var interior=(Transform)Get(car,"interior");UnityEngine.Object.DestroyImmediate(car.gameObject);if(interior!=null)UnityEngine.Object.DestroyImmediate(interior.gameObject);}
    static IEnumerator RunLongMapCases(GameObject template)
    {
        var random=new System.Random(28);float Jitter(double scale)=>(float)((random.NextDouble()*2-1)*scale);
        var problems=new List<string>();var bands=new JArray();
        var recipes=Enumerable.Range(0,61).Select(id=>new{id,recipe=Call("BodyLengthRecipe","Native",id)}).Where(r=>r.recipe!=null).ToArray();
        Check(recipes.Length>40,"Body recipes registered: "+recipes.Length);
        Check(recipes.Count(r=>r.id==59||r.id==60)==2,"Both tank engines are part of the large-map check");
        // 1. The dimension transaction alone, over many poses.
        var car=Rig(template);var rear=car.transform.Find("[coupler rear]");var stockRear=rear.localPosition;
        foreach(var band in new[]{new{name="stock map far corner",at=new Vector3(15500f,150f,15500f)},new{name="reported player",at=reportedPlayer},new{name="67.6 km map corner",at=new Vector3(66000f,250f,66000f)}})
        {
            const int poses=3000;int refused=0;string first=null;float worstNative=0f;
            for(int i=0;i<poses;i++)
            {
                Pose(car,band.at+new Vector3(Jitter(400),Jitter(20),Jitter(400)),Quaternion.Euler(Jitter(1.5),Jitter(180),Jitter(1)));
                rear.localPosition=stockRear;MeasureNative(car);
                worstNative=Mathf.Max(worstNative,Mathf.Abs(car.logicCar.length-13.56f));
                float delta=(float)Get(recipes[i%recipes.Length].recipe,"DeltaM");
                // Every third car: DV has since moved the world origin to the player (a radio conversion).
                if(i%3==2)Pose(car,new Vector3(Jitter(50),1f,Jitter(50)),car.transform.rotation);
                try
                {
                    var state=Activator.CreateInstance(T("BodyLengthDimensions"),F,null,new object[]{car},null);
                    Call(state.GetType(),"ApplyRear",state,delta,(Action)(()=>rear.localPosition=stockRear-Vector3.forward*delta),(Action)(()=>rear.localPosition=stockRear));
                    if(Mathf.Abs(car.logicCar.length-(13.56f+delta))>.0001f||car.logicCar.length!=car.InterCouplerDistance)throw new Exception("Published length is not exact: "+car.logicCar.length.ToString("F6"));
                }
                catch(Exception ex){refused++;first=first??(ex.InnerException??ex).Message;}
            }
            bands.Add(new JObject{["band"]=band.name,["poses"]=poses,["refused"]=refused,["worstNativeLengthErrorM"]=worstNative,["first"]=first});
            if(refused>0)problems.Add(band.name+": "+refused+"/"+poses+" refused ("+first+")");
        }
        // A real mismatch is still refused far out.
        Pose(car,reportedPlayer,Quaternion.identity);rear.localPosition=stockRear;MeasureNative(car);
        var strict=Activator.CreateInstance(T("BodyLengthDimensions"),F,null,new object[]{car},null);
        Exception mismatch=null;try{Call(strict.GetType(),"ApplyRear",strict,1f,(Action)(()=>rear.localPosition=stockRear-Vector3.forward*1.002f),(Action)(()=>rear.localPosition=stockRear));}catch(Exception ex){mismatch=ex;}
        if(!(mismatch is InvalidOperationException))problems.Add("a 2 mm wrong rear anchor was accepted far from the origin");
        typeof(DV.Logic.Job.Car).GetField("length",F).SetValue(car.logicCar,13.56f+.109f);
        mismatch=null;try{Activator.CreateInstance(T("BodyLengthDimensions"),F,null,new object[]{car},null);}catch(System.Reflection.TargetInvocationException ex){mismatch=ex.InnerException;}
        if(!(mismatch is InvalidOperationException))problems.Add("an already resized baseline was accepted");
        Drop(car);yield return null;
        // 2. The whole early restoration for every recipe, against the same restoration at the origin.
        float worst=0f;string where=null;int restored=0;
        foreach(var r in recipes)
        {
            var near=Rig(template);Pose(near,Vector3.zero,Quaternion.identity);MeasureNative(near);
            Call("BodyLengthRestoration","RestoreEarly",near,r.recipe);var expected=Shapes(near);
            foreach(int pose in Enumerable.Range(0,2))
            {
                var far=Rig(template);
                Pose(far,reportedPlayer+new Vector3(Jitter(400),Jitter(20),Jitter(400)),Quaternion.Euler(Jitter(1.5),Jitter(180),Jitter(1)));MeasureNative(far);
                try
                {
                    var owner=Call("BodyLengthRestoration","RestoreEarly",far,r.recipe);Call(owner.GetType(),"AssertCommitted",owner);
                    var actual=Shapes(far);Check(actual.Count==expected.Count,"Same contacts restored for "+r.id);
                    for(int i=0;i<actual.Count;i++)
                    {
                        if(actual[i].Value.Length!=expected[i].Value.Length){problems.Add("id "+r.id+" "+actual[i].Key+": vertex count differs");continue;}
                        for(int k=0;k<actual[i].Value.Length;k++)
                        {float e=(actual[i].Value[k]-expected[i].Value[k]).magnitude;if(e>worst){worst=e;where="id "+r.id+" "+actual[i].Key;}}
                    }
                    Call(owner.GetType(),"RestoreStock",owner);restored++;
                }
                catch(Exception ex){problems.Add("id "+r.id+" restore: "+(ex.InnerException??ex).Message);}
                Drop(far);
            }
            Drop(near);yield return null;
        }
        if(worst>.0005f)problems.Add("restored contacts differ from the origin by "+worst.ToString("F5")+" m at "+where);
        longMapEvidence=new JObject{["bands"]=bands,["recipes"]=recipes.Length,["restored"]=restored,["worstContactDifferenceM"]=worst,["at"]=where,["problems"]=new JArray(problems.Take(12))};
        Mark("long map "+longMapEvidence.ToString(Newtonsoft.Json.Formatting.None));
        Check(problems.Count==0,problems.Count+" long-map problems: "+string.Join("; ",problems.Take(4)));
    }
}
