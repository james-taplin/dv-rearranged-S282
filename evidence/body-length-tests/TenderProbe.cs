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
        FitBogies(car,track);
        Brakes(car);return car;
    }
    static void FitBogies(TrainCar car,RailTrack track)
    {
        float z=car.transform.position.z;
        foreach(bool isFront in new[]{true,false})
        {
            var root=Child(car.transform,isFront?"Axle_F":"Axle_R");root.localPosition=Vector3.forward*(isFront?3:-3);
            var b=root.gameObject.AddComponent<Bogie>();b.rb=root.gameObject.AddComponent<Rigidbody>();b.rb.isKinematic=true;
            b.isFrontBogie=isFront;b.fullyInitialized=true;b.traveller=new PointSetTraveller(track.GetKinkedPointSet());b.traveller.MoveToSpan(z+(isFront?3:-3)+100);
            b.track=track;Set(b,"_car",car);Set(b,"bogiesOnTrack",new HashSet<Bogie>{b});
        }
    }
    static void CheckInspectionPivots()
    {
        var track = Track();
        var car = Tender(track, 0f);
        foreach (var bogie in new[] { car.FrontBogie, car.RearBogie })
        {
            float z = bogie.isFrontBogie ? 8f : 3.2f;
            var rest = Vector3.forward * z;
            bogie.transform.localPosition = rest;
            bogie.rb.position = rest;
            bogie.traveller.MoveToSpan(100f + z);
            Set(bogie, "startingLocalPosition", rest);
            Set(bogie, "startingLocalRotation", Quaternion.identity);
            Set(bogie, "initialConnectedAnchor", rest + Vector3.up);
            var joint = bogie.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = car.rb;
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = rest + Vector3.up * .98f;
        }
        Action Move(bool inspection, bool saved = false) =>
            (Action)Call("EasyRiderBogiePlacement", "Prepare", car, inspection, saved, false);
        void Verify(Bogie bogie, float z)
        {
            Near(bogie.transform.localPosition.z, z, "Easy Rider bogie body position");
            Near((float)bogie.traveller.Span, 100f + z, "Easy Rider saved track span");
            Near(bogie.GetComponent<ConfigurableJoint>().connectedAnchor.z, z, "Easy Rider native bogie joint datum");
            Near(bogie.GetComponent<ConfigurableJoint>().connectedAnchor.y, .98f, "Easy Rider preserves native joint preload");
            bogie.ResetBogiesToStartPosition();
            Near(bogie.transform.localPosition.z, z, "Native bogie reset uses the chosen pivot");
        }
        Move(true)();
        Verify(car.FrontBogie, 7.73f); Verify(car.RearBogie, -.88f);
        Check(Move(true) == null, "Easy Rider reapply does not move the bogies again");
        Move(false)();
        Verify(car.FrontBogie, 8f); Verify(car.RearBogie, 3.2f);

        car.FrontBogie.traveller.MoveToSpan(107.73d);
        car.RearBogie.traveller.MoveToSpan(99.12d);
        Move(true, saved: true)();
        Verify(car.FrontBogie, 7.73f); Verify(car.RearBogie, -.88f);
        UnityEngine.Object.DestroyImmediate(car.gameObject);
        UnityEngine.Object.DestroyImmediate(track.gameObject);
    }
    static void CheckFatFellowSmokebox(GameObject template, object layout)
    {
        var car=Rig(template);
        var owner=car.gameObject.AddComponent(T("BodyLengthPresentation"));
        Set(owner,"arrangement",57);
        var front=car.transform.Find("LocoS282A_Headlights/FrontSide");
        var lightStart=front.localPosition;
        var assemblies=new[]{0,1}.Select(lod=>car.transform.Find("LocoS282A_Body/Static_LOD"+lod)
            .Cast<Transform>().Single(t=>t.name.StartsWith("s282a_split_smokebox_door",StringComparison.Ordinal))).ToArray();
        var filters=assemblies.Select(a=>a.Find("s282a_smokebox_door").GetComponent<MeshFilter>()).ToArray();
        var originals=filters.Select(f=>f.sharedMesh).ToArray();
        var nativeWidths=filters.Select(f=>UsedBounds(f.sharedMesh,f.transform,car.transform).size.x).ToArray();
        var doorStarts=filters.Select(f=>car.transform.InverseTransformPoint(f.transform.position)).ToArray();
        var lampHeights=assemblies.Select(a=>car.transform.InverseTransformPoint(a.Find("s282a_headlight").position).y).ToArray();
        var lampStarts=assemblies.Select(a=>a.Find("s282a_headlight").localPosition).ToArray();
        Call(owner.GetType(),"Finish",owner,car,layout);
        Near(front.localPosition.y-lightStart.y,.075f,"Fat Fellow optics rise with lamp");
        Near(front.localPosition.z-lightStart.z,2.03f,"Fat Fellow optics follow smokebox");
        for(int i=0;i<assemblies.Length;i++)
        {
            Near(assemblies[i].localPosition.z-4.88f,2.03f,"Visible LMS smokebox follows shell");
            var lamp=assemblies[i].Find("s282a_headlight");
            Near(car.transform.InverseTransformPoint(lamp.position).y-lampHeights[i],.075f,"Lamp housing rises with optics");
            Check(lamp.localPosition==lampStarts[i],"Car Changer keeps its local lamp pose");
            Near(car.transform.InverseTransformPoint(filters[i].transform.position).y,doorStarts[i].y,"Door stays on boiler axis");
            Check(filters[i].sharedMesh!=originals[i],"Smokebox door uses an owned widened mesh");
            Check(UsedBounds(filters[i].sharedMesh,filters[i].transform,car.transform).size.x>nativeWidths[i]+.14f,
                "Visible door covers the widened shell");
        }
        Call("BodyLengthPresentation","Suspend",car);
        Check(front.localPosition==lightStart,"Stock optics restored");
        for(int i=0;i<assemblies.Length;i++)
        {
            Near(assemblies[i].localPosition.z,4.88f,"Stock door station restored");
            Check(filters[i].sharedMesh==originals[i] && assemblies[i].Find("s282a_headlight").localPosition==lampStarts[i],
                "Stock door mesh and lamp housing restored");
        }
        UnityEngine.Object.DestroyImmediate(car.interior.gameObject);
        UnityEngine.Object.DestroyImmediate(car.gameObject);
    }

    // 3.3.0 report: the 4-8-8-4 front box reached .008 m above the rail and hit road crossings.
    // No layout's collision box may sit lower than the stock box it replaces.
    static void CheckCollisionBottoms(GameObject template)
    {
        int recipes=0;
        for(int id=0;id<61;id++)
        {
            var recipe=Call("BodyLengthRecipe","Native",id);if(recipe==null)continue;recipes++;
            foreach(var plan in ((IEnumerable)recipe.GetType().GetField("Boxes",F).GetValue(recipe)).Cast<object>())
            {
                object Read(string name)=>plan.GetType().GetField(name,F).GetValue(plan);
                var path=(string)Read("Path");
                var toCar=template.transform.worldToLocalMatrix*template.transform.Find(path).localToWorldMatrix;
                float Bottom(Vector3 c,Vector3 s)
                {
                    var half=toCar.MultiplyVector(Vector3.right*s.x*.5f);
                    float y=Mathf.Abs(half.y)+Mathf.Abs(toCar.MultiplyVector(Vector3.up*s.y*.5f).y)+Mathf.Abs(toCar.MultiplyVector(Vector3.forward*s.z*.5f).y);
                    return toCar.MultiplyPoint3x4(c).y-y;
                }
                float stock=Bottom((Vector3)Read("OriginalCenter"),(Vector3)Read("OriginalSize"));
                float now=Bottom((Vector3)Read("Center"),(Vector3)Read("Size"));
                Check(now>=stock-.001f,"Collision box no lower than stock: "+id+" "+path+" "+now.ToString("F3")+" / "+stock.ToString("F3"));
                if(!path.EndsWith("/cabin"))continue;
                // The solid cab box stops as far short of the rear coupling point as stock, or it meets a wagon before the
                // buffers do. The tank engines' box ran .8 m past it until 31 Dec 2026 (a length added in unscaled units).
                float Rear(Vector3 c,Vector3 s)=>toCar.MultiplyPoint3x4(c).z-Mathf.Abs(toCar.MultiplyVector(Vector3.forward*s.z*.5f).z);
                float gap=Rear((Vector3)Read("Center"),(Vector3)Read("Size"))-(((Vector3)recipe.GetType().GetField("OriginalRear",F).GetValue(recipe)).z-(float)recipe.GetType().GetField("DeltaM",F).GetValue(recipe));
                float native=Rear((Vector3)Read("OriginalCenter"),(Vector3)Read("OriginalSize"))-((Vector3)recipe.GetType().GetField("OriginalRear",F).GetValue(recipe)).z;
                Check(Mathf.Abs(gap-native)<.002f,"Solid cab box ends as far from the rear coupling as stock: "+id+" "+gap.ToString("F3")+" / "+native.ToString("F3"));
            }
        }
        Check(recipes>40,"Collision height check covered the body recipes: "+recipes);
    }

    static IEnumerator RunTenderCases(GameObject template)
    {
        var harmony=new Harmony("s282.body.tender.fixture");
        harmony.Patch(typeof(TrainCar).GetMethod("ForceOptimizationState",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        var fat = Call("BodyLengthRecipe","Native",57);
        CheckFatFellowSmokebox(template,Get(fat,"Layout"));
        CheckZCouplersAnchors(template);
        var pilot = ((IEnumerable)fat.GetType().GetField("Boxes",F).GetValue(fat)).Cast<object>()
            .Single(b => (string)b.GetType().GetField("Path",F).GetValue(b) == "[colliders]/[collision]/front");
        var box = template.transform.Find("[colliders]/[collision]/front").GetComponent<BoxCollider>();
        var toBox = box.transform.worldToLocalMatrix * template.transform.localToWorldMatrix;
        Vector3 deltaBox = toBox.MultiplyVector(Vector3.forward * .52f);
        var actualCenter = (Vector3)pilot.GetType().GetField("Center",F).GetValue(pilot);
        var actualSize = (Vector3)pilot.GetType().GetField("Size",F).GetValue(pilot);
        Check(Mathf.Abs(deltaBox.y)>.001f,"Fat Fellow test uses the pitched stock front box");
        Check((actualCenter-box.center-toBox.MultiplyVector(Vector3.forward*2.55f)).magnitude<.0001f,
            "Fat Fellow box is carried to the advanced nose");
        Check((actualSize-box.size).magnitude<.0001f,"Fat Fellow box keeps its stock size");
        CheckCollisionBottoms(template);
        var track=Track();
        foreach(bool strengthened in new[]{false,true})
        foreach(int id in new[]{36,0,34,10,39,46})
        {
            float delta=id==10?0:(float)Call("BodyPhysicsProfile","Delta",id); // production value (fleet rules changed 34 to -.05)
            var loco=Rig(template);Brakes(loco);var tender=Tender(track,-7.135f);
            var a=loco.rearCoupler;var b=tender.frontCoupler;a.coupledTo=b;b.coupledTo=a;
            a.state=ChainCouplerInteraction.State.Attached_Tight;
            a.hoseAndCock.connectedTo=b.hoseAndCock;b.hoseAndCock.connectedTo=a.hoseAndCock;
            CheckTenderReadiness(loco,tender,delta);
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
            joint.xMotion=joint.yMotion=ConfigurableJointMotion.Free;((IDisposable)Call("BodyLengthTender","Begin",loco,delta)).Dispose();joint.xMotion=joint.yMotion=originalMotion;
            var originalConnected=joint.connectedBody;joint.connectedBody=null;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Joint to wrong body refuses");joint.connectedBody=originalConnected;
            b.hoseAndCock.connectedTo=loco.frontCoupler.hoseAndCock;Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Wrong air hose partner refuses");b.hoseAndCock.connectedTo=a.hoseAndCock;
            var obstruction=new GameObject("[tender swept-space obstruction]");obstruction.transform.position=new Vector3(0,2,root.z-delta);obstruction.AddComponent<BoxCollider>().size=new Vector3(1,2,1);Physics.SyncTransforms();
            Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Occupied tender movement space refuses before mutation");UnityEngine.Object.DestroyImmediate(obstruction);
            if(id==10&&!strengthened)
            {
                foreach(string variant in new[]{"RearrangedS282_ShortenedTender","RearrangedS282_ExtendedTender"})
                {
                    tender.carLivery.id=variant;
                    using((IDisposable)Call("BodyLengthTender","Begin",loco,0f)){}
                    Check(Call("BodyLengthTender","SpawnReadiness",loco)==null,"Native attached relocation allows "+variant);
                }
                tender.carLivery.id="LocoS282B";
                var behind=new GameObject("[obstruction past the regular tender]");
                behind.transform.position=root+new Vector3(0,2,-5.9f);
                behind.AddComponent<BoxCollider>().size=Vector3.one*.3f;
                Physics.SyncTransforms();
                using((IDisposable)Call("BodyLengthTender","Begin",loco,0f)){}
                var candidate=tender.Bounds;
                candidate.SetMinMax(candidate.min-Vector3.forward*1.23f,candidate.max);
                Refused(()=>Call("BodyLengthTender","CheckClearance",loco,tender,candidate,root,Quaternion.identity,0f),
                    "Obstacle that clears the regular tender still blocks the long replacement");
                UnityEngine.Object.DestroyImmediate(behind);
            }
            a.coupledTo=b.coupledTo=null;a.hoseAndCock.connectedTo=b.hoseAndCock.connectedTo=null;
            UnityEngine.Object.DestroyImmediate(joint);UnityEngine.Object.Destroy(loco.interior.gameObject);UnityEngine.Object.Destroy(loco.gameObject);UnityEngine.Object.Destroy(tender.gameObject);
            yield return null;
        }
        UnityEngine.Object.Destroy(track.gameObject);
        var curves=RunCurveDriftCases(template);while(curves.MoveNext())yield return curves.Current;
    }

    static void CheckZCouplersAnchors(GameObject template)
    {
        var path = Environment.GetEnvironmentVariable("S282_TEST_ZCOUPLERS_ASSEMBLY");
        if (string.IsNullOrEmpty(path)) return;
        var assembly = Assembly.LoadFrom(path);
        var followerType = assembly.GetType("DvMod.ZCouplers.Visuals.GadgetAnchorFollower", true);
        var car = Rig(template);
        car.interior.rotation = Quaternion.Euler(0, 35, 0);
        foreach (var coupler in car.couplers)
        {
            string end = coupler.isFrontCoupler ? "front" : "rear";
            var pivot = Child(car.interior, "ZCouplers pivot " + end);
            var visual = coupler.visualCoupler ?? coupler.gameObject.AddComponent<VisualCouplerInit>();
            coupler.visualCoupler = visual;
            var snap = Child(car.interior, "fixture snap " + end);
            var snapField = typeof(VisualCouplerInit).GetField("couplerSnapPoint", F);
            snapField.SetValue(visual, snap.gameObject.AddComponent(snapField.FieldType));
            var follower = snap.gameObject.AddComponent(followerType);
            var baseline = new Vector3(.2f, .5f, -.1f);
            Set(follower, "interior", car.interior);
            Set(follower, "vanillaLocalPosition", baseline);
            Set(follower, "atVanillaPose", coupler.isFrontCoupler);
            var old = coupler.transform.position;
            coupler.transform.position += Vector3.forward * (coupler.isFrontCoupler ? 2.55f : -5f);
            Call("ZCouplersCompatibility", "AnchorMoved", coupler, old);
            Check(Vector3.Distance(pivot.position, coupler.transform.TransformPoint(0f, -.067f, -1f)) < .001f,
                "ZCouplers " + end + " pivot follows the real coupler");
            var expected = baseline + car.interior.InverseTransformVector(coupler.transform.position - old);
            Check(Vector3.Distance((Vector3)Get(follower, "vanillaLocalPosition"), expected) < .001f,
                "ZCouplers " + end + " snap fallback follows in interior space");
            if (coupler.isFrontCoupler)
                Check(Vector3.Distance(snap.localPosition, expected) < .001f, "ZCouplers vanilla snap moved immediately");
            else
                Check(snap.localPosition == Vector3.zero, "ZCouplers live knuckle snap retained for LateUpdate");
            var moved = coupler.transform.position;
            coupler.transform.position = old;
            Call("ZCouplersCompatibility", "AnchorMoved", coupler, moved);
            Check(Vector3.Distance((Vector3)Get(follower, "vanillaLocalPosition"), baseline) < .001f,
                "ZCouplers " + end + " fallback returns to stock");
            Check(Vector3.Distance(pivot.position, coupler.transform.TransformPoint(0f, -.067f, -1f)) < .001f,
                "ZCouplers " + end + " pivot returns to stock");
        }
        Check(!(bool)Call("ZCouplersCompatibility", "FinishTenderCoupling", car.rearCoupler, car.frontCoupler),
            "Loaded ZCouplers assembly alone preserves native tender state handling");
        var patch = assembly.GetType("DvMod.ZCouplers.Patches.CouplerPatches+CreateJointsPatch", true);
        var target = typeof(Coupler).GetMethod("CreateJoints", F);
        var harmony = new Harmony("s282.zcouplers.fixture");
        harmony.Patch(target, prefix:new HarmonyMethod(patch.GetMethod("Prefix", F)));
        try
        {
            Check((bool)Call("ZCouplersCompatibility", "FinishTenderCoupling", car.rearCoupler, car.frontCoupler),
                "Active ZCouplers state API is used for a tender swap");
            Check(car.couplers.All(c => c.state == ChainCouplerInteraction.State.Attached_Tight),
                "ZCouplers tender coupling closes both ends");
        }
        finally { harmony.Unpatch(target, HarmonyPatchType.Prefix, harmony.Id); }
        UnityEngine.Object.DestroyImmediate(car.interior.gameObject);
        UnityEngine.Object.DestroyImmediate(car.gameObject);
    }
    // Track straight ahead of zc, then an arc of the given radius behind it.
    // zc=5.6 is the loco centre of mass, so the whole pair is on the curve.
    static RailTrack CurvedTrack(float radius,float zc)
    {
        var go=new GameObject("[native tender curve fixture track]");go.SetActive(false);var track=go.AddComponent<RailTrack>();
        var points=new EquiPointSet{span=200,points=Enumerable.Range(0,201).Select(i=>{
            float u=i-100f;Vector3 p,f;
            if(u>=zc){p=new Vector3(0,0,u);f=Vector3.forward;}
            else{float a=(zc-u)/radius;p=new Vector3(radius*(1f-Mathf.Cos(a)),0,zc-radius*Mathf.Sin(a));f=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));}
            return new EquiPointSet.Point(new Vector3d(p.x,p.y,p.z),f,Vector3.up,i){span=i,spanToNextPoint=1};}).ToArray()};
        typeof(RailTrack).GetField("pointSet",F).SetValue(track,points);RailTrack.pointSets[track]=points;return track;
    }
    // 3.0.7.8: 2-2-2 -> 4-14-4 moved the tender 5.05 m on a ~700 m curve and
    // was refused at the old fixed 5 cm. Long moves on gentle curves must
    // convert; genuinely tight curves must still refuse.
    static IEnumerator RunCurveDriftCases(GameObject template)
    {
        Near((float)Call("BodyLengthTender","CouplingDriftLimit",1f),.05f,"Short tender moves keep the original 5 cm drift limit");
        Near((float)Call("BodyLengthTender","CouplingDriftLimit",-5.05f),.101f,"Long tender moves allow 2 cm per metre");
        int accepted=0,refused=0;
        foreach(var c in new[]{(r:700f,d:5.05f,ok:true),(r:700f,d:3.05f,ok:true),(r:2000f,d:5.05f,ok:true),(r:150f,d:5.05f,ok:false),(r:150f,d:1f,ok:false)})
        {
            var track=CurvedTrack(c.r,5.6f);var loco=Rig(template);Brakes(loco);var tender=Tender(track,-7.135f);
            var bogies=tender.Bogies;var front=bogies.Single(b=>b.isFrontBogie);var rear=bogies.Single(b=>!b.isFrontBogie);
            Vector3 fp=(Vector3)front.traveller.worldPosition,rp=(Vector3)rear.traveller.worldPosition;
            tender.transform.SetPositionAndRotation((fp+rp)*.5f,Quaternion.LookRotation(fp-rp));
            front.transform.position=fp;rear.transform.position=rp;tender.rb.position=tender.transform.position;tender.rb.rotation=tender.transform.rotation;
            var a=loco.rearCoupler;var b=tender.frontCoupler;a.coupledTo=b;b.coupledTo=a;
            a.state=ChainCouplerInteraction.State.Attached_Tight;
            a.hoseAndCock.connectedTo=b.hoseAndCock;b.hoseAndCock.connectedTo=a.hoseAndCock;
            typeof(Coupler).GetMethod("CreateRigidJoint",F).Invoke(a,null);var joint=a.rigidCJ;
            Physics.SyncTransforms();
            string label="R"+c.r+" m, "+c.d+" m move";
            object scope=null;string error=null;
            try{scope=Call("BodyLengthTender","Begin",loco,c.d);}catch(Exception e){error=(e.InnerException??e).Message;}
            if(scope!=null)
            {
                float drift=(float)scope.GetType().GetProperty("MaximumDriftM",F).GetValue(scope);
                Mark("curve drift "+label+": "+drift.ToString("F4")+" m");
                Check(drift>0f&&drift<=(float)Call("BodyLengthTender","CouplingDriftLimit",c.d),"Accepted drift within limit: "+label);
                if(c.r==700f&&c.d==5.05f)Check(drift>.05f,"Fixture reproduces the 3.0.7.8 refusal under the old 5 cm limit ("+drift+" m)");
                Call(T("BodyLengthTender"),"Rollback",scope);((IDisposable)scope).Dispose();accepted++;
            }
            else{Mark("curve refused "+label+": "+error);Check(error!=null&&error.StartsWith("This curve is too tight")&&error.Contains("coupling drift"),"Curve refusal names the measured drift: "+label+": "+error);refused++;}
            Check((scope!=null)==c.ok,(c.ok?"Gentle curve converts: ":"Tight curve still refuses: ")+label+(error!=null?": "+error:""));
            a.coupledTo=b.coupledTo=null;a.hoseAndCock.connectedTo=b.hoseAndCock.connectedTo=null;
            UnityEngine.Object.DestroyImmediate(joint);UnityEngine.Object.Destroy(loco.interior.gameObject);UnityEngine.Object.Destroy(loco.gameObject);UnityEngine.Object.Destroy(tender.gameObject);UnityEngine.Object.Destroy(track.gameObject);
            yield return null;
        }
        Check(accepted==3&&refused==2,"Curve drift cases ran");
    }
    static void CheckTenderReadiness(TrainCar loco,TrainCar tender,float delta)
    {
        bool locoKinematic=loco.rb.isKinematic,tenderKinematic=tender.rb.isKinematic;
        loco.rb.isKinematic=tender.rb.isKinematic=false;
        foreach(var car in new[]{loco,tender})
        {
            foreach(float speed in new[]{-.011f,-.009f,.009f,.011f})
            {
                car.rb.velocity=car.transform.forward*speed;
                Near(car.GetForwardSpeed(),speed,"Native readiness fixture velocity is applied");
                string error=(string)Call("BodyLengthTender","ReadinessError",loco);
                Check((error==null)==(Mathf.Abs(speed)<=.01f),"Native forward-speed threshold unchanged");
                if(error!=null){Check(error.Contains("speed="),"Refusal includes measured speed");Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Manual transaction retains speed refusal");}
            }
            car.rb.velocity=Vector3.zero;
            car.derailed=true;Check(Call("BodyLengthTender","ReadinessError",loco)!=null,"Derailed vehicle refuses");car.derailed=false;
            car.isExploded=true;Check(Call("BodyLengthTender","ReadinessError",loco)!=null,"Exploded vehicle refuses");car.isExploded=false;
        }
        foreach(float angular in new[]{.009f,.011f})
        {
            tender.rb.angularVelocity=Vector3.right*angular;
            Near(tender.rb.angularVelocity.magnitude,angular,"Native angular velocity fixture applied");
            string error=(string)Call("BodyLengthTender","ReadinessError",loco);
            Check((error==null)==(angular<=.01f),"Native angular-speed threshold unchanged");
            if(error!=null){Check(error.Contains("angular speed="),"Refusal includes measured angular speed");Refused(()=>Call("BodyLengthTender","Begin",loco,delta),"Manual transaction retains angular refusal");}
        }
        tender.rb.angularVelocity=Vector3.zero;
        Check(Call("BodyLengthTender","ReadinessError",loco)==null,"Settled healthy pair is ready");
        loco.rb.isKinematic=locoKinematic;tender.rb.isKinematic=tenderKinematic;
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
        var runner=loco.gameObject.AddComponent(T("WheelRearranger"));Set(runner,"loco",loco);Set(runner,"preparedGeometry",snapshot);
        var loaderType=lms.GetType("LocoMeshSplitter.MeshLoaders.S282AMeshLoader",true);
        // Native LMS MovePilot itself runs; constructor/customization setup is
        // replaced by measured hierarchy bindings on the inactive fixture rig.
        harmony.Patch(AccessTools.Constructor(loaderType),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        var loader=loco.gameObject.AddComponent(loaderType);Set(loader,"Car",loco);
        Set(loader,"SplitLocoBodyLOD0",loco.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)"));
        Set(loader,"SplitLocoBodyLOD1",loco.transform.Find("LocoS282A_Body/Static_LOD1/s282a_split_body(Clone)"));
        Child((Transform)Get(loader,"SplitLocoBodyLOD0"),"s282a_pilot");
        var cpmType=loaderType.GetField("cpm",F).FieldType;
        harmony.Patch(AccessTools.Constructor(cpmType),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        harmony.Patch(cpmType.GetMethod("ReloadAllGadgetMeshTransforms",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        // BodyLengthPresentation.RefreshGadgetContacts also reloads LMS gadget
        // meshes; the fixture has no LMS customization data for it.
        harmony.Patch(cpmType.GetMethod("ReloadAllGadgetMeshes",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        Set(loader,"cpm",loco.gameObject.AddComponent(cpmType));Set(runner,"splitS282A",loader);
        var original=tender.rb.position;
        var frontChain=loco.frontCoupler.visualCoupler.chain;var frontHose=loco.frontCoupler.visualCoupler.hoses;
        // DV's ChainCouplerFixPositionBug stores the Awake localPosition and
        // restores it in every OnEnable (visibility optimizer cycles). Native
        // Awake does not run on the inactive fixture, so seed its stored point.
        var chainReset=frontChain.gameObject.AddComponent<ChainCouplerFixPositionBug>();
        var resetPoint=typeof(ChainCouplerFixPositionBug).GetField("initialLocalPosition",F);resetPoint.SetValue(chainReset,frontChain.localPosition);
        var resetOnEnable=typeof(ChainCouplerFixPositionBug).GetMethod("OnEnable",F);bool checkedSaveHeal=false;
        var originalChain=frontChain.position;var originalHose=frontHose.position;bool checkedDiagnostic=false;
        // No presentation suspension before BeforeArrangement: use the actual
        // production ordering, including a frame boundary between conversions.
        var sequenceMethod=T("Stage2RuntimeChecks").GetMethod("BodyTransitionCases",F);
        var sequence=new[]{19,20,20,20,6,6,27,27,10}.Concat((int[])sequenceMethod.Invoke(null,null))
            .Where(i=>i!=57).ToArray(); // the Fat Fellow's forward body and pilot are not modelled by this fixture (CURRENT_HANDOVER, 28-29 Dec 2026)
        foreach(int id in sequence)
        {
            // As production: the rear coupler's own move, which on the 2-6-4T is not the barrel's.
            Mark("transition "+id);var planned=Call("BodyLengthLayout","ForManual",id);float delta=planned==null?0f:(float)Get(planned,"DeltaM");
            using(var scope=(IDisposable)Call("BodyLengthTender","Begin",loco,delta))
            {
                var physics=Call("BodyBoilerPhysics","Prepare",loco,id);
                var args=new object[]{loco,id,null};
                bool accepted=(bool)Call(T("BodyLengthRestoration"),"BeforeArrangement",null,args);
                Check(accepted,"Production body restoration gate: "+id+" / "+args[2]);
                var recipe=Call("BodyLengthRecipe","Native",id);
                if(recipe!=null)
                {
                    Call(runner.GetType(),"PrepareRequestedBody",runner,recipe);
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
                if(recipe!=null)
                {
                    var owner=loco.GetComponent(T("BodyLengthRestoration"));Call(owner.GetType(),"AssertCommitted",owner);
                    Near(loco.FrontCouplerAnchor.localPosition.z,12.225f,"Committed front anchor after actual preparation "+id);
                    var committedChain=frontChain.localPosition;
                    Check(((Vector3)resetPoint.GetValue(chainReset)-committedChain).sqrMagnitude<1e-8f,"Native chain reset point follows the committed mount "+id);
                    resetOnEnable.Invoke(chainReset,null);
                    Check((frontChain.localPosition-committedChain).sqrMagnitude<1e-8f,"Native chain OnEnable keeps the committed mount "+id);
                    if(id==6&&!checkedSaveHeal)
                    {
                        // 3.0.7.9, 0-8-0 L-028: a reset chain made every save throw
                        // "Committed native body surface/mount changed: ChainCoupler".
                        frontChain.localPosition=committedChain+Vector3.forward*.47f;
                        var saved=(Newtonsoft.Json.Linq.JToken)Call("BodyLengthRestoration","SaveApplied",loco,new Newtonsoft.Json.Linq.JObject{["arrangement"]=id});
                        string member=(string)T("BodyLengthRecipe").GetField("SaveMember",F).GetValue(null);
                        Check(saved?[member]!=null&&(int)saved["arrangement"]==6,"Save keeps the 0-8-0 body payload after a moved chain");
                        Check((frontChain.localPosition-committedChain).sqrMagnitude<1e-8f,"Save put the moved chain back at its committed place");
                        Check(((Vector3)resetPoint.GetValue(chainReset)-committedChain).sqrMagnitude<1e-8f,"Save re-follows the native chain reset point");
                        Call(owner.GetType(),"AssertCommitted",owner);checkedSaveHeal=true;
                    }
                    if(id==20&&!checkedDiagnostic){
                        var committed=loco.FrontCouplerAnchor.localPosition;loco.FrontCouplerAnchor.localPosition=committed+Vector3.forward*.47f;
                        string error=null;try{Call(owner.GetType(),"AssertCommitted",owner);}catch(InvalidOperationException ex){error=ex.Message;}
                        finally{loco.FrontCouplerAnchor.localPosition=committed;}
                        Check(error!=null&&error.Contains("front anchor")&&error.Contains("12.695")&&error.Contains("12.225"),"Front-anchor failure names field and actual/expected values");
                        Call(owner.GetType(),"AssertCommitted",owner);checkedDiagnostic=true;
                    }
                }
                if(id==6)Check(checkedSaveHeal,"0-8-0 save heal case ran");
                var pilot=Vector3.zero; // stock pilot on every arrangement (22 Nov 2026)
                Check((frontChain.position-originalChain-pilot).sqrMagnitude<1e-8f,"Repeated chain mount follows pilot without drift "+id);
                Check((frontHose.position-originalHose-pilot).sqrMagnitude<1e-8f,"Repeated hose mount follows pilot without drift "+id);
                Near(loco.InterCouplerDistance,13.56f+delta,"Repeated coupling distance "+id);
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
    // Load-time seating (18 Nov 2026): a save written at an older recipe length
    // restores the loco at its new length while the tender spawns at its old
    // saved place. BodyLengthLoadSeating must move the saved rear group along
    // the track to the native 0.2 m tight joint distance before connections.
    static float SeatGap(Coupler a,Coupler b)
    {
        var pa=a.transform.position-a.transform.forward*.1f;var pb=b.transform.position-b.transform.forward*.1f;
        return Vector3.Dot(pb-pa,a.transform.forward);
    }
    static object Seat(TrainCar loco,Func<TrainCar,bool,int?> saved,params TrainCar[] cars)
        =>Call(T("BodyLengthLoadSeating"),"Seat",null,loco,saved,new List<TrainCar>(cars));
    static IEnumerator RunLoadSeatingCases(GameObject template)
    {
        var harmony=new Harmony("s282.body.seating.fixture");
        harmony.Patch(typeof(TrainCar).GetMethod("ForceOptimizationState",F),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        int tight=(int)ChainCouplerInteraction.State.Attached_Tight;
        Func<TrainCar,bool,int?> attached=(c,front)=>tight;
        var track=Track();
        // (arrangement, length the save was written at): Mogul and Scotch Glider
        // grew (overlap), the 2-8-0 shrank (gap).
        foreach(var (id,oldDelta) in new[]{(34,-1f),(49,-.5f),(9,-.5f)})
        {
            var loco=Rig(template);var recipe=Call("BodyLengthRecipe","Native",id);
            Check(recipe!=null,"Seating recipe exists: "+id);
            Call("BodyLengthRestoration","RestoreEarly",loco,recipe);
            float delta=(float)Call("BodyPhysicsProfile","Delta",id);
            var rear=loco.rearCoupler;Check(Vector3.Dot(rear.transform.forward,Vector3.back)>.99f,"Fixture loco faces +z");
            float stale=.2f-(delta-oldDelta);
            float jointZ=(rear.transform.position-rear.transform.forward*.1f).z;
            var tender=Tender(track,jointZ-stale-4.9f);var wagon=Tender(track,jointZ-stale-4.9f-10.0f);
            // Fixture couplers default to y0; put them at the real loco coupler height.
            foreach(var c in new[]{tender.frontCoupler,tender.rearCoupler,wagon.frontCoupler,wagon.rearCoupler}){var p=c.transform.position;p.x=rear.transform.position.x;p.y=rear.transform.position.y;c.transform.position=p;}
            Near(SeatGap(rear,tender.frontCoupler),stale,"Stale saved gap reproduced for "+id);
            Near(SeatGap(tender.rearCoupler,wagon.frontCoupler),.2f,"Wagon saved tight behind the tender");
            Check(Math.Abs(stale-.2f)>.5f,"Stale gap is far from native coupling for "+id);
            var spans=tender.Bogies.Concat(wagon.Bogies).Select(b=>b.traveller.Span).ToArray();
            // DV saves the chain on one side of a coupled pair only; the other
            // side is Parked (3.0.9.6 save: loco rear 8, tender front 4). The
            // Mogul and 2-8-0 hold the chain on the loco, the Scotch Glider on
            // the tender; the wagon always holds its own chain to the tender.
            int parked=(int)ChainCouplerInteraction.State.Parked;
            bool locoHolds=id!=49;
            Func<TrainCar,bool,int?> native=(c,front)=>c==loco?(front?parked:(locoHolds?tight:parked)):
                c==tender?(front?(locoHolds?parked:tight):parked):c==wagon?(front?tight:parked):(int?)null;
            // Not saved as coupled on either side: nothing moves.
            var untouched=Seat(loco,(c,front)=>parked,loco,tender,wagon);
            Check(!(bool)Get(untouched,"Moved")&&Get(untouched,"Skipped")==null,"Uncoupled save leaves the rear car alone");
            var result=Seat(loco,native,loco,tender,wagon);
            Check((bool)Get(result,"Moved")&&(int)Get(result,"Cars")==2,"Tender and wagon move as one saved group ("+(locoHolds?"loco":"tender")+" holds the chain): "+id+" moved="+Get(result,"Moved")+" cars="+Get(result,"Cars")+" gap="+Get(result,"Gap")+" skipped="+Get(result,"Skipped"));
            float shift=.2f-stale;Near((float)Get(result,"Shift"),shift,"Seating shift for "+id);
            Near(SeatGap(rear,tender.frontCoupler),.2f,"Tender seated at native tight distance: "+id);
            Near(SeatGap(tender.rearCoupler,wagon.frontCoupler),.2f,"Group spacing preserved: "+id);
            var moved=tender.Bogies.Concat(wagon.Bogies).Select(b=>b.traveller.Span).ToArray();
            for(int i=0;i<spans.Length;i++)Near((float)(spans[i]-moved[i]),shift,"Bogie moved along track by the shift: "+id);
            // Re-running is a no-op once seated.
            var again=Seat(loco,native,loco,tender,wagon);
            Check(!(bool)Get(again,"Moved")&&Get(again,"Skipped")==null,"Seated coupling is left alone: "+id);
            UnityEngine.Object.Destroy(loco.interior.gameObject);UnityEngine.Object.Destroy(loco.gameObject);
            UnityEngine.Object.Destroy(tender.gameObject);UnityEngine.Object.Destroy(wagon.gameObject);
            yield return null;
        }
        // Reset to native (28 Dec 2026): the loco is stock again, its tender still stands where the
        // converted body left it. The loco moves to its tender when
        // its front is free; a loco with a saved front coupling stays and the tender comes to it.
        foreach(var (offset,frontHeld) in new[]{(1.75f,false),(-1.7f,false),(4.2f,false),(-5.6f,false),(1.75f,true),(-1.7f,true)})
        {
            var loco=Rig(template);var rear=loco.rearCoupler;float gap=.2f+offset;string label=offset+" m, front held="+frontHeld;
            FitBogies(loco,track);
            float jointZ=(rear.transform.position-rear.transform.forward*.1f).z;
            var tender=Tender(track,jointZ-gap-4.9f);
            foreach(var c in new[]{tender.frontCoupler,tender.rearCoupler}){var p=c.transform.position;p.x=rear.transform.position.x;p.y=rear.transform.position.y;c.transform.position=p;}
            Near(SeatGap(rear,tender.frontCoupler),gap,"Reset loco's saved gap reproduced: "+label);
            int parked=(int)ChainCouplerInteraction.State.Parked;
            Func<TrainCar,bool,int?> saved=(c,front)=>c==loco?(front&&!frontHeld?parked:tight):parked;
            float locoZ=loco.transform.position.z,tenderZ=tender.transform.position.z;
            Call("BodyLengthLoadSeating","Seat",loco,saved,new List<TrainCar>{loco,tender},offset);
            float locoMoved=loco.transform.position.z-locoZ,tenderMoved=tender.transform.position.z-tenderZ;
            Near(SeatGap(rear,tender.frontCoupler),.2f,"Reset loco and tender at the native tight distance: "+label+" loco moved "+locoMoved+", tender moved "+tenderMoved);
            Near(frontHeld?locoMoved:tenderMoved,0f,(frontHeld?"Loco with a saved front coupling":"Tender behind a free loco")+" stays: "+label);
            UnityEngine.Object.Destroy(loco.interior.gameObject);UnityEngine.Object.Destroy(loco.gameObject);UnityEngine.Object.Destroy(tender.gameObject);
            yield return null;
        }
        {
            // Track end: a fixture car near the track start cannot move; native
            // restoration is left in place and the reason reported.
            var head=Tender(track,-80f);var tail=Tender(track,-91.4f);
            var before=tail.Bogies.Select(b=>b.traveller.Span).ToArray();
            var result=Seat(head,attached,head,tail);
            Check(!(bool)Get(result,"Moved")&&((string)Get(result,"Skipped")??"").Contains("track end"),"Track end refuses seating without moving");
            Check(tail.Bogies.Select(b=>b.traveller.Span).SequenceEqual(before),"Refused seating leaves spans untouched");
            UnityEngine.Object.Destroy(head.gameObject);UnityEngine.Object.Destroy(tail.gameObject);
        }
        {
            // Atomic apply (review, 19 Nov 2026): a native SetTrack failure on the
            // second car, after the first has moved, returns the whole group to
            // its saved place instead of leaving it half-moved.
            var loco=Rig(template);var recipe=Call("BodyLengthRecipe","Native",34);
            Call("BodyLengthRestoration","RestoreEarly",loco,recipe);
            float delta=(float)Call("BodyPhysicsProfile","Delta",34);float stale=.2f-(delta+1f);
            var rear=loco.rearCoupler;float jointZ=(rear.transform.position-rear.transform.forward*.1f).z;
            var tender=Tender(track,jointZ-stale-4.9f);var wagon=Tender(track,jointZ-stale-4.9f-10.0f);
            foreach(var c in new[]{tender.frontCoupler,tender.rearCoupler,wagon.frontCoupler,wagon.rearCoupler}){var p=c.transform.position;p.x=rear.transform.position.x;p.y=rear.transform.position.y;c.transform.position=p;}
            var cars=new[]{tender,wagon};
            var spans=cars.SelectMany(t=>t.Bogies).Select(b=>b.traveller.Span).ToArray();
            var poses=cars.Select(t=>(t.transform.position,t.transform.rotation)).ToArray();
            var bogiePoses=cars.SelectMany(t=>t.Bogies).Select(b=>(b.transform.position,b.transform.rotation)).ToArray();
            var setTrack=typeof(Bogie).GetMethods(F).Single(m=>m.Name=="SetTrack"&&m.GetParameters().Length==3);
            harmony.Patch(setTrack,prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(FailThirdSetTrack),F)));
            setTrackCalls=0;failSetTrack=true;Exception thrown=null;
            try{Seat(loco,attached,loco,tender,wagon);}catch(Exception ex){thrown=ex;}
            failSetTrack=false;harmony.Unpatch(setTrack,HarmonyPatchType.Prefix,harmony.Id);
            Check(thrown!=null&&thrown.Message.Contains("Injected SetTrack failure"),"Injected mid-group failure reaches the caller: "+thrown?.Message);
            Check(setTrackCalls>=3,"Failure came after the first car had moved: "+setTrackCalls+" SetTrack calls");
            var after=cars.SelectMany(t=>t.Bogies).Select(b=>b.traveller.Span).ToArray();
            for(int i=0;i<spans.Length;i++)Near((float)(after[i]-spans[i]),0f,"Bogie span returned after failed seating");
            for(int i=0;i<cars.Length;i++)Check((cars[i].transform.position-poses[i].Item1).sqrMagnitude<1e-8f&&Quaternion.Angle(cars[i].transform.rotation,poses[i].Item2)<.01f,"Car returned to its saved pose after failed seating");
            var bogiesAfter=cars.SelectMany(t=>t.Bogies).ToArray();
            for(int i=0;i<bogiesAfter.Length;i++)Check((bogiesAfter[i].transform.position-bogiePoses[i].Item1).sqrMagnitude<1e-8f,"Bogie returned to its saved pose after failed seating");
            Near(SeatGap(rear,tender.frontCoupler),stale,"Stale gap left for native restoration after failed seating");
            var retry=Seat(loco,attached,loco,tender,wagon);
            Check((bool)Get(retry,"Moved"),"Seating succeeds once the failure is gone");
            Near(SeatGap(rear,tender.frontCoupler),.2f,"Tender seated after retry");
            UnityEngine.Object.Destroy(loco.interior.gameObject);UnityEngine.Object.Destroy(loco.gameObject);
            UnityEngine.Object.Destroy(tender.gameObject);UnityEngine.Object.Destroy(wagon.gameObject);
            yield return null;
        }
        UnityEngine.Object.Destroy(track.gameObject);harmony.UnpatchAll(harmony.Id);
        yield return null;
    }
    static bool failSetTrack;static int setTrackCalls;
    static void FailThirdSetTrack(){if(!failSetTrack)return;if(++setTrackCalls==3)throw new InvalidOperationException("Injected SetTrack failure on the second car");}
    static bool injectRestorationFailure;
    static void InjectEmptyRestorationFailure(){if(injectRestorationFailure)throw new InvalidOperationException("");}
}
