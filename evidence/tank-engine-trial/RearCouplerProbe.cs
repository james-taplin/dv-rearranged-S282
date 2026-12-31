using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using DV;
using DV.ThingTypes;

// Private Unity prefab fixture. Invoke Vehicle.Run with the local game resources and candidate core.
// Inactive car: reproduce SetupCouplers' nearest-anchor selection, then use native Init.
public static class Vehicle
{
    static StreamWriter log;
    static void Say(string message) => log.WriteLine(message);
    static Bounds Box(Transform root,Transform t)
    {
        var mesh=t.GetComponent<MeshFilter>().sharedMesh.bounds;var m=root.worldToLocalMatrix*t.localToWorldMatrix;
        var b=new Bounds(m.MultiplyPoint3x4(mesh.center),Vector3.zero);
        for(int i=0;i<8;i++)b.Encapsulate(m.MultiplyPoint3x4(mesh.center+Vector3.Scale(mesh.extents,new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1))));
        return b;
    }
    // Every rear part must stand to the coupling point as it does on the S060, the drawn body .75 m forward of the
    // S060's must meet it there, and the solid box must end as far short of it as on the stock S282 (.291 m).
    static void Fit(int id,Transform car,Transform donor,Transform rear,VisualCouplerInit rig,TrainBufferController buf,object recipe)
    {
        const BindingFlags Any=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
        void Check(bool ok,string what){if(!ok)throw new Exception(id+": "+what);Say("  "+id+" ok: "+what);}
        float body=(float)recipe.GetType().Assembly.GetType("RearrangedS282.TankBody").GetField("BodyOffset",Any).GetValue(null);
        var native=donor.Find("[coupler rear]");var place=Vector3.forward*body;
        Check((rear.localPosition-native.localPosition-place).magnitude<.001f,"coupling point "+rear.localPosition.ToString("F3")+", on the bunker's own beam");
        var theirs=donor.Find("[buffers]").GetComponentsInChildren<VisualCouplerInit>(true).Single(v=>v.transform.position.z<donor.position.z);
        foreach(var pair in new[]{(rig.transform,theirs.transform),(rig.chain,theirs.chain),(rig.hoses,theirs.hoses),(rig.couplerSnapPoint.transform,theirs.couplerSnapPoint.transform)})
            Check((car.InverseTransformPoint(pair.Item1.position)-donor.InverseTransformPoint(pair.Item2.position)-place).magnitude<.002f,pair.Item1.name+" "+car.InverseTransformPoint(pair.Item1.position).ToString("F3"));
        var stems=donor.Find("LocoS060_Body/Static/s060_buffer_stems");
        float stemEnd=Box(donor,stems).min.z+body;
        foreach(var name in new[]{"Buffer_RL","Buffer_RR"})
        {
            var model=new[]{buf.bufferModelLeft,buf.bufferModelRight}.Single(t=>t.name==name);
            var b=Box(car,model);var n=Box(donor,donor.Find("[buffers]/"+name));
            Check((b.center-n.center-place).magnitude<.002f&&(b.size-n.size).magnitude<.002f&&Mathf.Sign(b.center.x)==(name=="Buffer_RL"?-1:1),name+" head to z "+b.min.z.ToString("F3")+", y "+b.center.y.ToString("F3"));
            Check(b.min.z<stemEnd&&stemEnd<b.max.z,name+" is on its stem (stem ends z "+stemEnd.ToString("F3")+")");
        }
        foreach(var plan in (Array)recipe.GetType().GetField("Boxes",Any).GetValue(recipe))
        {
            string path=(string)plan.GetType().GetField("Path",Any).GetValue(plan);
            if(!path.EndsWith("/cabin"))continue;
            var box=car.Find(path);
            Vector3 centre=(Vector3)plan.GetType().GetField("Center",Any).GetValue(plan),size=(Vector3)plan.GetType().GetField("Size",Any).GetValue(plan);
            float back=Enumerable.Range(0,8).Min(i=>car.InverseTransformPoint(box.TransformPoint(centre+Vector3.Scale(size,new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1))*.5f)).z);
            Check(Mathf.Abs(back-rear.localPosition.z-.291f)<.003f,"solid box ends at z "+back.ToString("F3")+", behind the bunker's back at "+(-4.165f+body).ToString("F3"));
            Check(back<-4.165f+body,"bunker stands inside the solid box");
        }
    }
    public static IEnumerator Run(string root)
    {
        log=new StreamWriter(Path.Combine(root,"out.txt")){AutoFlush=true};
        var types=Globals.G.Types;types.TryGetLivery("LocoS282A",out var native);types.TryGetLivery("LocoS060",out var donor);
        var type=typeof(RearrangedS282.Main).Assembly.GetType("RearrangedS282.TankVehicle");const BindingFlags All=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
        var holder=new GameObject("holder");holder.SetActive(false);type.GetField("holder",All).SetValue(null,holder);
        var before=new[]{native.prefab,native.interiorPrefab,donor.prefab,donor.interiorPrefab}.Select(p=>p.GetComponentsInChildren<Component>(true).Length).ToArray();
        var own=ScriptableObject.CreateInstance<TrainCarType_v2>();own.id=own.name="RearrangedS282_TankEngine";var livery=ScriptableObject.CreateInstance<TrainCarLivery>();livery.id=livery.name=own.id;livery.parentType=own;livery.v1=(TrainCarType)(-1500);own.liveries=new List<TrainCarLivery>{livery};
        types.carTypes.Add(own);types.RecalculateCaches();
        var clock=System.Diagnostics.Stopwatch.StartNew();
        try{type.GetMethod("Compose",All).Invoke(null,new object[]{livery,native,donor});}catch(TargetInvocationException x){Say("COMPOSE FAILED "+x.InnerException);yield break;}
        Say("composed in "+clock.ElapsedMilliseconds+" ms");
        var after=new[]{native.prefab,native.interiorPrefab,donor.prefab,donor.interiorPrefab}.Select(p=>p.GetComponentsInChildren<Component>(true).Length).ToArray();
        Say("native prefabs unchanged: "+before.SequenceEqual(after));
        foreach(var g in new[]{livery.prefab,livery.interiorPrefab,livery.explodedInteriorPrefab,livery.externalInteractablesPrefab,livery.explodedExternalInteractablesPrefab})Say("  "+(g?g.name+" missing scripts "+g.GetComponentsInChildren<MonoBehaviour>(true).Count(m=>m==null):"none"));
        var go=UnityEngine.Object.Instantiate(livery.prefab,holder.transform,false);
        var car=go.GetComponent<TrainCar>();
        var rear=go.transform.Find("[coupler rear]");
        var rig=rear.GetComponentInChildren<VisualCouplerInit>(true);
        var buf=rig.GetComponent<TrainBufferController>();
        if(!buf.bufferModelLeft.IsChildOf(rear)||!buf.bufferModelRight.IsChildOf(rear))throw new Exception("shared buffer");
        var inside=new GameObject("inside").transform;inside.gameObject.AddComponent<TrainCarInteriorObject>().actualTrainCar=car;
        typeof(TrainCar).GetField("interior",All|BindingFlags.Instance).SetValue(car,inside);
        Say("buffer models owned by tank");
        var rigs=go.GetComponentsInChildren<VisualCouplerInit>(true);
        var front=go.transform.Find("[coupler front]");
        car.couplers=new[]{front.gameObject.AddComponent<Coupler>(),rear.gameObject.AddComponent<Coupler>()};
        car.couplers[0].isFrontCoupler=true;
        foreach(var c in car.couplers)c.train=car;
        foreach(var v in rigs) {
            var c=car.couplers.OrderBy(q=>(q.transform.position-v.transform.position).sqrMagnitude).First();
            c.visualCoupler=v;
            typeof(VisualCouplerInit).GetMethod("Init",All|BindingFlags.Instance).Invoke(v,new object[]{c});
        }
        if(car.rearCoupler.visualCoupler!=rig||!car.frontCoupler.visualCoupler||rig.chain.parent!=inside||rig.hoses.parent!=inside)throw new Exception("binding");
        Say("VisualCouplerInit rear and front OK");
        typeof(TrainBufferController).GetMethod("Awake",All|BindingFlags.Instance).Invoke(buf,null);
        var follow=type.Assembly.GetType("RearrangedS282.ZCouplersCompatibility").GetMethod("AnchorMoved",All);
        var snap=rig.couplerSnapPoint.transform;
        Vector3 offset=snap.position-rear.position;
        var recipes=type.Assembly.GetType("RearrangedS282.BodyLengthRecipe");const BindingFlags Any=All|BindingFlags.Instance;
        recipes.GetMethod("EnsureNative",All).Invoke(null,null);
        // Both tank engines in turn, each out, back and out again, by its own recipe.
        foreach(int id in new[]{59,60})
        {
            var recipe=recipes.GetMethod("Native",All).Invoke(null,new object[]{id});
            var layout=recipes.GetProperty("Layout",Any).GetValue(recipe);
            float shift=(float)layout.GetType().GetProperty("CouplingShift",Any).GetValue(layout);
            foreach(float move in new[]{shift,-shift,shift}){
                var old=rear.position;
                foreach(var part in new[]{rear,rig.chain,rig.hoses})part.localPosition+=Vector3.forward*move;
                follow.Invoke(null,new object[]{car.rearCoupler,old});
                if((snap.position-rear.position-offset).magnitude>.001f)throw new Exception(id+": snap drift");
            }
            Fit(id,go.transform,donor.prefab.transform,rear,rig,buf,recipe);
            var from=rear.position;
            foreach(var part in new[]{rear,rig.chain,rig.hoses})part.localPosition-=Vector3.forward*shift;
            follow.Invoke(null,new object[]{car.rearCoupler,from});
        }
        Say("PASS");
        yield break;
    }
}
