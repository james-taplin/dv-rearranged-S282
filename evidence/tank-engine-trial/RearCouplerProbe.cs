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
        foreach(float shift in new[]{-2.485f,2.485f,-2.485f}){
            var old=rear.position;
            foreach(var part in new[]{rear,rig.chain,rig.hoses})part.localPosition+=Vector3.forward*shift;
            follow.Invoke(null,new object[]{car.rearCoupler,old});
            if((snap.position-rear.position-offset).magnitude>.001f)throw new Exception("snap drift");
        }
        if(Mathf.Abs(rear.position.z+3.82f)>.001f||Mathf.Abs(buf.bufferModelLeft.position.z+3.83f)>.002f||
           Mathf.Abs(rig.chain.position.z+3.258f)>.002f||Mathf.Abs(rig.hoses.position.z+3.558f)>.002f)throw new Exception("mount drift");
        foreach(var t in new[]{rear,rig.transform,rig.chain,rig.hoses,rig.couplerSnapPoint.transform,buf.bufferModelLeft,buf.bufferModelRight})
            Say(t.name+" "+go.transform.InverseTransformPoint(t.position).ToString("F4"));
        Say("PASS");
        yield break;
    }
}
