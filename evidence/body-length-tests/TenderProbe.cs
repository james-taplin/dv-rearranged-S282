using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using DV.PointSet;
using DV.ThingTypes;
using DV.Simulation.Brake;

public static partial class BodyRecipeProbe
{
    static bool SkipOptimization()=>false; // No constructed ECS world in this fixture.
    static void Refused(Action action,string label)
    {bool refused=false;try{action();}catch(Exception){refused=true;}Check(refused,label);}
    static void Brakes(TrainCar car)
    {
        var brake=car.gameObject.AddComponent<BrakeSystem>();Set(car,"brakeSystem",brake);
        foreach(var pair in new[]{Tuple.Create(car.frontCoupler,brake.Front),Tuple.Create(car.rearCoupler,brake.Rear)})
        {Set(pair.Item1,"_hoseAndCock",pair.Item2);Set(pair.Item2,"parentSystem",brake);}
    }
    static RailTrack Track()
    {
        var go=new GameObject("[native tender fixture track]");go.SetActive(false);var track=go.AddComponent<RailTrack>();
        var points=new EquiPointSet{span=200,points=Enumerable.Range(0,201).Select(i=>new EquiPointSet.Point(new Vector3d(0,0,i-100),Vector3.forward,Vector3.up,i){span=i,spanToNextPoint=1}).ToArray()};
        typeof(RailTrack).GetField("pointSet",F).SetValue(track,points);RailTrack.pointSets[track]=points;return track;
    }
    static TrainCar Tender(RailTrack track,float z)
    {
        var go=new GameObject("[native tender fixture]");go.SetActive(false);go.transform.position=Vector3.forward*z;
        var car=go.AddComponent<TrainCar>();car.rb=go.AddComponent<Rigidbody>();car.rb.isKinematic=true;
        car.carLivery=ScriptableObject.CreateInstance<TrainCarLivery>();car.carLivery.id="LocoS282B";
        var front=Child(go.transform,"[coupler front]");front.localPosition=Vector3.forward*5;
        var rear=Child(go.transform,"[coupler rear]");rear.localPosition=Vector3.back*5;rear.localRotation=Quaternion.Euler(0,180,0);
        car.couplers=new[]{front.gameObject.AddComponent<Coupler>(),rear.gameObject.AddComponent<Coupler>()};
        for(int i=0;i<2;i++){car.couplers[i].train=car;car.couplers[i].isFrontCoupler=i==0;}
        Set(car,"_bounds",new Bounds(Vector3.up*2,new Vector3(3,3,10)));
        foreach(bool isFront in new[]{true,false})
        {
            var root=Child(go.transform,isFront?"Axle_F":"Axle_R");root.localPosition=Vector3.forward*(isFront?3:-3);
            var b=root.gameObject.AddComponent<Bogie>();b.rb=root.gameObject.AddComponent<Rigidbody>();b.rb.isKinematic=true;
            b.isFrontBogie=isFront;b.fullyInitialized=true;b.traveller=new PointSetTraveller(track.GetKinkedPointSet());b.traveller.MoveToSpan(z+(isFront?3:-3)+100);
            b.track=track;Set(b,"_car",car);Set(b,"bogiesOnTrack",new HashSet<Bogie>{b});
        }
        Brakes(car);return car;
    }
    static IEnumerator RunTenderCases(GameObject template)
    {
        var harmony=new Harmony("s282.body.tender.fixture");
        harmony.Patch(typeof(TrainCar).GetMethod("ForceOptimizationState",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        var track=Track();
        foreach(bool strengthened in new[]{false,true})
        foreach(int id in new[]{36,0,34,10,39,46})
        {
            float delta=id==36?-2:id==0||id==34?-1:id==10?0:2;
            var loco=Rig(template);Brakes(loco);var tender=Tender(track,-7.135f);
            var a=loco.rearCoupler;var b=tender.frontCoupler;a.coupledTo=b;b.coupledTo=a;
            a.state=ChainCouplerInteraction.State.Attached_Tight;
            a.hoseAndCock.connectedTo=b.hoseAndCock;b.hoseAndCock.connectedTo=a.hoseAndCock;
            typeof(Coupler).GetMethod("CreateRigidJoint",F).Invoke(a,null);
            var joint=a.rigidCJ;
            if(strengthened){joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Locked;joint.autoConfigureConnectedAnchor=true;}
            var originalMotion=joint.xMotion;var originalAuto=joint.autoConfigureConnectedAnchor;var originalLimit=joint.linearLimit.limit;
            var originalJointAnchor=joint.anchor;
            var root=tender.rb.position;var front=loco.FrontCouplerAnchor.localPosition;var originalRear=loco.RearCouplerAnchor.localPosition;
            object scope=Call("BodyLengthTender","Begin",loco,delta);var recipe=Call("BodyLengthRecipe","Native",id);
            if(recipe!=null)Call("BodyLengthRestoration","RestoreEarly",loco,recipe);
            Call(T("BodyLengthTender"),"Commit",scope);
            Near(tender.rb.position.z,root.z-delta,"Attached tender moves by real body delta: "+id);
            Check(loco.FrontCouplerAnchor.localPosition==front&&loco.transform.position==Vector3.zero,"Tender conversion holds locomotive/front fixed");
            Check(a.rigidCJ==joint&&a.coupledTo==b&&b.coupledTo==a,"Native joint identity and coupling partners retained");
            Check(a.GetAirHoseConnectedTo()==b&&b.GetAirHoseConnectedTo()==a,"Native air hose partners retained");
            Check(joint.autoConfigureConnectedAnchor==originalAuto&&joint.xMotion==originalMotion&&joint.yMotion==originalMotion&&joint.zMotion==originalMotion&&joint.linearLimit.limit==originalLimit,"Native limited/strengthened tender joint flags and limit retained");
            Near(joint.anchor.z,originalJointAnchor.z-delta,"Existing joint locomotive endpoint follows rear anchor");
            Check(a.state==ChainCouplerInteraction.State.Attached_Tight,"Native tight chain state retained");
            yield return null;
            if(id==39)
            {
                ((IDisposable)scope).Dispose();scope=Call("BodyLengthTender","Begin",loco,-2f);
                Call(T("BodyLengthRestoration"),"RestoreStock",loco.GetComponent(T("BodyLengthRestoration")));
                Call("BodyLengthRestoration","RestoreEarly",loco,Call("BodyLengthRecipe","Native",36));Call(T("BodyLengthTender"),"Commit",scope);
                Near(tender.rb.position.z,root.z+2f,"Extended-to-very-short transition moves tender 4 m");
                yield return null;
                ((IDisposable)scope).Dispose();scope=Call("BodyLengthTender","Begin",loco,0f);
                Call(T("BodyLengthRestoration"),"RestoreStock",loco.GetComponent(T("BodyLengthRestoration")));Call(T("BodyLengthTender"),"Commit",scope);
                Near(tender.rb.position.z,root.z,"Attached stock conversion restores original tender placement");
                ((IDisposable)scope).Dispose();scope=Call("BodyLengthTender","Begin",loco,0f);
            }
            Call(T("BodyLengthTender"),"Rollback",scope);
            if(recipe!=null)Call(T("BodyLengthRestoration"),"RestoreStock",loco.GetComponent(T("BodyLengthRestoration")));
            Near(tender.rb.position.z,root.z,"Tender rollback restores exact original position");Check(loco.RearCouplerAnchor.localPosition==originalRear,"Physical rollback restores rear anchor");
            ((IDisposable)scope).Dispose();
            tender.rearCoupler.coupledTo=loco.frontCoupler;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Tender far end must be free");tender.rearCoupler.coupledTo=null;
            tender.rearCoupler.hoseAndCock.connectedTo=loco.frontCoupler.hoseAndCock;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Tender far air hose must be detached");tender.rearCoupler.hoseAndCock.connectedTo=null;
            a.coupledTo=null;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Unattached locomotive refuses");a.coupledTo=b;
            joint.zMotion=ConfigurableJointMotion.Free;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Unconstrained tender joint refuses");joint.zMotion=originalMotion;
            var originalConnected=joint.connectedBody;joint.connectedBody=null;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Joint to wrong body refuses");joint.connectedBody=originalConnected;
            b.hoseAndCock.connectedTo=loco.frontCoupler.hoseAndCock;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Wrong air hose partner refuses");b.hoseAndCock.connectedTo=a.hoseAndCock;
            var obstruction=new GameObject("[tender swept-space obstruction]");obstruction.transform.position=new Vector3(0,2,root.z-delta);obstruction.AddComponent<BoxCollider>().size=new Vector3(1,2,1);Physics.SyncTransforms();
            Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Occupied tender movement space refuses before mutation");UnityEngine.Object.DestroyImmediate(obstruction);
            a.coupledTo=b.coupledTo=null;a.hoseAndCock.connectedTo=b.hoseAndCock.connectedTo=null;
            UnityEngine.Object.DestroyImmediate(joint);UnityEngine.Object.Destroy(loco.interior.gameObject);UnityEngine.Object.Destroy(loco.gameObject);UnityEngine.Object.Destroy(tender.gameObject);
            yield return null;
        }
        UnityEngine.Object.Destroy(track.gameObject);
    }

    static IEnumerator RunBodyTransitionCases(GameObject template,Harmony harmony)
    {
        harmony.Patch(typeof(TrainCar).GetMethod("ForceOptimizationState",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        var track=Track();var loco=Rig(template);Brakes(loco);var tender=Tender(track,-7.135f);
        harmony.Patch(T("S282Target").GetMethod("IsNormal",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod("Canonical",F)));
        var boiler=AddSimulation(loco);boiler.SetSaveStateData(new Newtonsoft.Json.Linq.JObject{["pressure"]=8f,["waterLevelNormalized"]=.72f});
        var a=loco.rearCoupler;var b=tender.frontCoupler;a.coupledTo=b;b.coupledTo=a;
        a.state=ChainCouplerInteraction.State.Attached_Tight;
        a.hoseAndCock.connectedTo=b.hoseAndCock;b.hoseAndCock.connectedTo=a.hoseAndCock;
        typeof(Coupler).GetMethod("CreateRigidJoint",F).Invoke(a,null);
        var snapshot=Activator.CreateInstance(core.GetType("RearrangedS282.WheelRearranger+GeometryState",true),F,null,new object[]{loco},null);
        var original=tender.rb.position;
        // No presentation suspension before BeforeArrangement: use the actual
        // production ordering, including a frame boundary between conversions.
        var sequenceMethod=T("Stage2RuntimeChecks").GetMethod("BodyTransitionCases",F);
        var sequence=sequenceMethod==null?new[]{10,11,14,0,36,39,6,10,11,11,46,10}:(int[])sequenceMethod.Invoke(null,null);
        foreach(int id in sequence)
        {
            Mark("transition "+id);float delta=FleetDelta[id];
            using(var scope=(IDisposable)Call("BodyLengthTender","Begin",loco,delta))
            {
                var physics=Call("BodyBoilerPhysics","Prepare",loco,id);
                var args=new object[]{loco,id,null};
                bool accepted=(bool)Call(T("BodyLengthRestoration"),"BeforeArrangement",null,args);
                Check(accepted,"Production body restoration gate: "+id+" / "+args[2]);
                var recipe=Call("BodyLengthRecipe","Native",id);
                if(recipe!=null)
                {
                    Call(snapshot.GetType(),"Restore",snapshot);
                    Call("BodyLengthRestoration","RestoreEarly",loco,recipe);
                }
                Call("BodyLengthPresentation","Suspend",loco);
                Call(snapshot.GetType(),"Restore",snapshot);
                if(recipe!=null)
                {
                    var layout=Get(recipe,"Layout");var presentation=Call("BodyLengthPresentation","Begin",loco,layout);
                    Call(T("BodyLengthPresentation"),"Finish",presentation,loco,layout);
                    Call("BodyLengthRestoration","CompletePresentation",loco,id);
                }
                Call(T("BodyLengthTender"),"Commit",scope);
                if(physics!=null)Call(physics.GetType(),"Apply",physics);
                Near(loco.InterCouplerDistance,13.56f+delta+(new[]{6,7,8,18,19,20,27}.Contains(id)?-.47f:0),"Repeated coupling distance "+id);
                Near(tender.rb.position.z,original.z-delta,"Repeated tender placement "+id);
                Check(a.coupledTo==b&&b.coupledTo==a&&a.GetAirHoseConnectedTo()==b,"Repeated native connections "+id);
                var vessel=(LocoSim.Implementations.WaterPressureVessel)Get(boiler,"vessel");
                Near(vessel.pressure,8f,"Repeated boiler pressure retained "+id);
                Check(Math.Abs(vessel.waterVolume/(float)Get(boiler,"totalVolume")-.72f)<.0001f,"Repeated boiler fill retained "+id);
            }
            yield return null;
        }
        var rotationType=T("Stage2RuntimeChecks");
        if(rotationType.GetMethod("CaptureRotation",F)!=null)
        {
            var baseline=(Newtonsoft.Json.Linq.JObject)Call(rotationType,"CaptureRotation",null,loco);
            Check(baseline["root"]?["joints"] is Newtonsoft.Json.Linq.JArray,"Actual native pose report captures coupling joints");
            loco.transform.rotation=Quaternion.AngleAxis(-3f,Vector3.forward);loco.rb.rotation=loco.transform.rotation;
            Physics.SyncTransforms();
            var row=new Newtonsoft.Json.Linq.JObject{["rotationBefore"]=baseline};
            Refused(()=>Call(rotationType,"RecordRotation",null,loco,baseline,row),"Actual native rigid tilt is reported as failure");
            Check((bool?)row["rotationPassed"]==false&&Math.Abs((double)row["rollFromStartDegrees"]+3)<.001,"Native held left tilt retains signed angle and snapshots");
            loco.transform.rotation=Quaternion.identity;loco.rb.rotation=Quaternion.identity;
            var diagnostic=Rig(template);var recipe=Call("BodyLengthRecipe","Native",11);
            Call("BodyLengthRestoration","RestoreEarly",diagnostic,recipe);
            harmony.Patch(T("BodyLengthRestoration").GetMethod("RestoreStock",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(InjectEmptyRestorationFailure),F)));
            injectRestorationFailure=true;
            try
            {
                var args=new object[]{diagnostic,14,null};
                Check(!(bool)Call(T("BodyLengthRestoration"),"BeforeArrangement",null,args),"Injected native restoration exception refuses conversion");
                Check(((string)args[2]).Contains("InvalidOperationException")&&((string)args[2]).Contains("14"),"Empty restoration exception retains type and destination");
            }
            finally{injectRestorationFailure=false;}
            Call(T("BodyLengthRestoration"),"RestoreStock",diagnostic.GetComponent(T("BodyLengthRestoration")));
            UnityEngine.Object.Destroy(diagnostic.interior.gameObject);UnityEngine.Object.Destroy(diagnostic.gameObject);
        }
        UnityEngine.Object.DestroyImmediate(a.rigidCJ);a.coupledTo=b.coupledTo=null;
        UnityEngine.Object.Destroy(loco.interior.gameObject);UnityEngine.Object.Destroy(loco.gameObject);UnityEngine.Object.Destroy(tender.gameObject);UnityEngine.Object.Destroy(track.gameObject);
    }
    static bool injectRestorationFailure;
    static void InjectEmptyRestorationFailure(){if(injectRestorationFailure)throw new InvalidOperationException("");}
}
