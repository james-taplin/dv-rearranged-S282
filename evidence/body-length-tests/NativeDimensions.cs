using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using DV.Logic.Job;
using Newtonsoft.Json.Linq;
using RearrangedS282;
using UnityEngine;
#if ACTUAL_CORE
using BodyLengthDimensions = ActualDimensionsAdapter;
#endif

// Exact production helper linked into a private Unity-Mono probe, referencing
// the ORIGINAL installed game assembly. Detached inactive component rig only.
public static class NativeBodyDimensionsProbe
{
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static int checks;
    static void Set(object target,string field,object value)=>target.GetType().GetField(field,Fields).SetValue(target,value);
    static object Get(object target,string field)=>target.GetType().GetField(field,Fields).GetValue(target);
    static void Check(bool value,string text){if(!value)throw new Exception(text);checks++;}
    static void Near(float a,float b,string text)=>Check(Math.Abs(a-b)<1e-4f,text+": "+a+" / "+b);
    static void Refuse(Action action,string text){bool refused=false;try{action();}catch(InvalidOperationException){refused=true;}Check(refused,text);}
    static Transform Child(Transform parent,string name){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    static Car Logic(float length)
    {
        var car=(Car)FormatterServices.GetUninitializedObject(typeof(Car));
        Set(car,"length",length);Set(car,"ID","offline-rig");Set(car,"carGuid",Guid.NewGuid().ToString());return car;
    }
    public static IEnumerator Run(string outputPath)
    {
        var results=new JArray();
        // Geometry-independent dimension transactions. Deltas are test stimuli,
        // not production S282 dimensions or claims of fitted running gear.
        foreach(var item in new[]{(36,-1.7f),(0,-.85f),(34,-.85f),(10,0f),(39,1.75f),(46,1.75f)})
        {
            var go=new GameObject("[offline inactive dimension rig]");go.SetActive(false);
            var car=go.AddComponent<TrainCar>();
            var front=Child(go.transform,"[coupler front]");front.localPosition=new Vector3(0,1,12);
            var rear=Child(go.transform,"[coupler rear]");rear.localPosition=new Vector3(0,1,-2);
            var frontCoupler=front.gameObject.AddComponent<Coupler>();frontCoupler.train=car;
            var rearCoupler=rear.gameObject.AddComponent<Coupler>();rearCoupler.train=car;
            car.couplers=new[]{frontCoupler,rearCoupler};
            var colliders=Child(go.transform,"[colliders]");
            var collision=Child(colliders,"[collision]");var box=collision.gameObject.AddComponent<BoxCollider>();
            box.center=new Vector3(0,2,5);box.size=new Vector3(3,4,14);
            var logic=Logic(14);car.logicCar=logic;
            var track=(Track)FormatterServices.GetUninitializedObject(typeof(Track));
            Set(track,"currentCarsFullyOnTrack",new List<Car>{logic});
            string guid=logic.carGuid,id=logic.ID;
            var originalBounds=new Bounds(new Vector3(0,2,5),new Vector3(3,4,14));
            Set(car,"_bounds",originalBounds);Set(car,"_interCouplerDistance",14f);
            var state=new BodyLengthDimensions(car);
            Check(BodyLengthPresets.TryGetInitialTest(item.Item1,out _),"Only requested test arrangements");
            Check(BodyLengthDimensions.IsUncoupled(car),"Fresh rig uncoupled");
            // Each end is independently refused, with no dimension edit.
            frontCoupler.coupledTo=rearCoupler;
            Refuse(()=>state.Publish(item.Item2),"Front coupling must refuse");frontCoupler.coupledTo=null;
            bool editRan=false;rearCoupler.coupledTo=frontCoupler;
            Refuse(()=>state.Apply(item.Item2,()=>editRan=true,()=>{}),"Coupled transaction must refuse before geometry");
            Check(!editRan,"Refused transition ran geometry callback");rearCoupler.coupledTo=null;
            rearCoupler.coupledTo=frontCoupler;
            Refuse(()=>state.Publish(item.Item2),"Rear coupling must refuse");rearCoupler.coupledTo=null;
            Near(logic.length,14,"Refused transition retained logic length");
            var hoseType=typeof(Coupler).GetProperty("hoseAndCock").PropertyType;
            var hose=FormatterServices.GetUninitializedObject(hoseType);
            Set(hose,"connectedTo",FormatterServices.GetUninitializedObject(hoseType));
            Set(frontCoupler,"_hoseAndCock",hose);
            Refuse(()=>state.Publish(item.Item2),"Independent front hose must refuse");
            Set(frontCoupler,"_hoseAndCock",null);Set(rearCoupler,"_hoseAndCock",hose);
            Refuse(()=>state.Publish(item.Item2),"Independent rear hose must refuse");Set(rearCoupler,"_hoseAndCock",null);
            var joint=go.AddComponent<ConfigurableJoint>();frontCoupler.rigidCJ=joint;
            Refuse(()=>state.Publish(item.Item2),"Residual coupling joint must refuse");frontCoupler.rigidCJ=null;
            Action original=()=>{front.localPosition=new Vector3(0,1,12);box.center=new Vector3(0,2,5);box.size=new Vector3(3,4,14);};
            Action changed=()=>{original();front.localPosition+=Vector3.forward*item.Item2;box.center+=Vector3.forward*(item.Item2/2);box.size+=Vector3.forward*item.Item2;};
            Refuse(()=>state.Apply(item.Item2,()=>{changed();rear.localPosition+=Vector3.forward;},()=>{original();rear.localPosition=new Vector3(0,1,-2);}),"Rear/tender anchor cannot move");
            Refuse(()=>state.Apply(item.Item2,()=>{changed();front.localPosition+=Vector3.up;},original),"Front coupling height cannot change");
            Refuse(()=>state.Apply(item.Item2,()=>{changed();throw new InvalidOperationException("injected geometry failure");},original),"Failed geometry must roll back");
            Near(front.localPosition.z,12,"Geometry rollback restored original anchor");Near(logic.length,14,"Geometry rollback retained dimensions");
            Refuse(()=>state.Apply(99,changed,original),"Mismatching requested geometry must roll back");
            Near(front.localPosition.z,12,"Rejected commit restored original anchor");Near(logic.length,14,"Rejected commit restored dimensions");
            state.Apply(item.Item2,changed,original);
            Near(car.InterCouplerDistance,14+item.Item2,"Coupler cache refreshed");
            Near(logic.length,14+item.Item2,"Original readonly native logic length updated under Mono");
            Near(track.OccupiedLength,14+item.Item2,"Native track occupancy sees new length");
            Near(car.Bounds.size.z,14+item.Item2,"Bounds from edited collision shape and anchors");
            Check(ReferenceEquals(car.logicCar,logic)&&logic.carGuid==guid&&logic.ID==id,"Native identity retained");
            state.Publish(item.Item2);Near(logic.length,14+item.Item2,"Repeated publish does not accumulate");
            Refuse(()=>state.Apply(item.Item2,()=>{original();throw new InvalidOperationException("injected subsequent failure");},changed),"Subsequent failure restores previous resized state");
            Near(logic.length,14+item.Item2,"Previous resized dimensions retained on failure");
            Near(front.localPosition.z,12+item.Item2,"Previous resized anchor retained on failure");Check(state.Changed,"Previous changed state retained");
            frontCoupler.coupledTo=rearCoupler;
            Refuse(state.Restore,"Coupled restoration must refuse");frontCoupler.coupledTo=null;
            if(item.Item2!=0)Refuse(()=>state.Publish(0),"Mismatching geometry must refuse");
            state.RestoreGeometry(original,changed);state.Restore();
            Near(logic.length,14,"Exact original logic length restored");
            Near(track.OccupiedLength,14,"Original occupancy restored");
            Check(((Bounds)Get(car,"_bounds")).Equals(originalBounds)&&!state.Changed,"Exact cached bounds restored");
            Set(car,"_interCouplerDistance",0f);Set(car,"_bounds",default(Bounds));
            var unevaluated=new BodyLengthDimensions(car);unevaluated.Publish(0);unevaluated.Restore();
            Check((float)Get(car,"_interCouplerDistance")==0f&&((Bounds)Get(car,"_bounds")).Equals(default(Bounds)),"Original lazy-cache sentinel restored");
            car.logicCar=Logic(14);Refuse(()=>state.Publish(0),"Pooled/new identity rejected");
            Near(car.logicCar.length,14,"Replacement identity never overwritten");
            Set(car.logicCar,"length",13f);Refuse(()=>new BodyLengthDimensions(car),"Inconsistent pre-existing baseline rejected");
            results.Add(new JObject{["id"]=item.Item1,["deltaStimulusM"]=item.Item2,["passed"]=true});
            UnityEngine.Object.Destroy(go);
        }
        File.WriteAllText(outputPath,new JObject{["passed"]=true,["checks"]=checks,["cases"]=results,
            ["scope"]="Exact production dimension helper, ORIGINAL installed game assembly, actual private Unity Mono runtime. Inactive detached TrainCar components and unregistered logic/track objects; no live locomotive, gameplay, native S282 shape, save/profile or multiplayer test."}.ToString());
        yield break;
    }
}
