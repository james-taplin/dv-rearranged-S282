using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public static partial class BodyRecipeProbe
{
    // L-015, 3.0.4 report, first resizing case (ID11), 14 November 2026.
    // Native collider groups are parented to the separate interior. Its pose
    // differs slightly from the root even though the authored geometry is aligned.
    static readonly Vector3 ContactRootPosition=new Vector3(157.853668f,113.301888f,667.7283f);
    static readonly Vector3 ContactInteriorPosition=new Vector3(157.853683f,113.30072f,667.7284f);
    static readonly Quaternion ContactRootRotation=new Quaternion(9.77727759E-05f,-.08500714f,-.00181274163f,-.9963787f);
    static readonly Quaternion ContactInteriorRotation=new Quaternion(.000180265415f,-.085008204f,-.00181884086f,-.9963786f);

    static Vector3[] ContactState(TrainCar car)
    {
        var values=new List<Vector3>();
        foreach(var collider in car.interior.GetComponentsInChildren<Collider>(true))
        {
            values.Add(collider.transform.localPosition);
            if(collider is BoxCollider box){values.Add(box.center);values.Add(box.size);}
            else if(collider is MeshCollider mesh){values.Add(mesh.sharedMesh.bounds.center);values.Add(mesh.sharedMesh.bounds.size);}
            else if(collider is CapsuleCollider capsule){values.Add(capsule.center);values.Add(new Vector3(capsule.radius,capsule.height,capsule.direction));}
            else if(collider is SphereCollider sphere){values.Add(sphere.center);values.Add(Vector3.one*sphere.radius);}
        }
        return values.ToArray();
    }
    static void SameContactState(Vector3[] expected,Vector3[] actual,string label)
    {
        Check(expected.Length==actual.Length,label+" inventory");
        for(int i=0;i<expected.Length;i++)Check((expected[i]-actual[i]).magnitude<.001f,label+" field "+i);
    }
    static IEnumerator RunContactFrameCases(GameObject template)
    {
        var lifecycle=RunReviewContactCases(template);
        while(lifecycle.MoveNext())yield return lifecycle.Current;
        foreach(int id in new[]{11,34,39})
        {
            Vector3[] aligned=null;
            foreach(bool recordedPose in new[]{false,true})
            {
                var car=Rig(template);
                if(recordedPose)
                {
                    car.transform.SetPositionAndRotation(ContactRootPosition,ContactRootRotation);
                    car.interior.SetPositionAndRotation(ContactInteriorPosition,ContactInteriorRotation);
                }
                var before=ContactState(car);
                var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,(float)Call("BodyPhysicsProfile","Delta",id)},null);
                Mark("contact frame id="+id+" recordedPose="+recordedPose);
                var owner=Call("BodyLengthPhysical","Prepare",car,layout);
                Call(owner.GetType(),"Apply",owner);Call(owner.GetType(),"Assert",owner);
                var after=ContactState(car);
                Check(before.Where((v,i)=>(v-after[i]).magnitude>.001f).Any(),"Contact geometry actually changes: "+id);
                if(aligned==null)aligned=after;else SameContactState(aligned,after,"Body contact shape is independent of recorded native pose: "+id);
                Call(owner.GetType(),"Restore",owner);
                SameContactState(before,ContactState(car),"Contact restoration: "+id);
                ((IDisposable)owner).Dispose();
                if(recordedPose)
                {
                    var box=car.interior.GetComponentsInChildren<BoxCollider>(true).First(b=>b.name=="[fall safety]"&&b.transform.localScale.z>10f);
                    box.transform.localRotation=Quaternion.Euler(10f,0f,0f);
                    bool refused=false;
                    try{var rotated=Call("BodyLengthPhysical","Prepare",car,layout);((IDisposable)rotated).Dispose();}
                    catch(InvalidOperationException ex){refused=ex.Message.Contains("rotated body box");}
                    Check(refused,"Truly rotated collider is still refused: "+id);
                }
                UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
                yield return null;
            }
        }
    }

    static IEnumerator RunReviewContactCases(GameObject template)
    {
        var car=Rig(template);
        var contacts=new[]{car.interior.Find("[walkable]/MeshCollider"),car.interior.Find("[items]/MeshCollider"),
            car.interior.Find("[camera dampening]/Exterior")}.Select(t=>t.GetComponent<MeshCollider>()).ToArray();
        var sources=contacts.Select(c=>c.sharedMesh).ToArray();var ids=contacts.Select(c=>c.GetInstanceID()).ToArray();
        var optional=Child(car.interior.Find("[walkable]"),"[optional empty contact]").gameObject.AddComponent<MeshCollider>();
        foreach(int id in new[]{10,11,12,13,10,11,12,13,10})
        {
            var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,(float)Call("BodyPhysicsProfile","Delta",id)},null);
            Mark("required contacts with optional empty mesh, id="+id);
            var owner=Call("BodyLengthPhysical","Prepare",car,layout);
            Call(owner.GetType(),"Apply",owner);Call(owner.GetType(),"Assert",owner);
            var generated=contacts.Select(c=>c.sharedMesh).ToArray();
            if(generated.Where((mesh,i)=>mesh!=sources[i]).Any())
            {
                bool refused=false;try{((IDisposable)owner).Dispose();}catch(InvalidOperationException ex){refused=ex.Message.Contains("still bound");}
                Check(refused,"Cannot release a generated mesh while native contacts borrow it");
            }
            Call(owner.GetType(),"Restore",owner);((IDisposable)owner).Dispose();yield return null;
            for(int i=0;i<contacts.Length;i++)
            {
                Check(contacts[i].GetInstanceID()==ids[i]&&sources[i]!=null&&contacts[i].sharedMesh==sources[i],"Native identity/source survives deferred release: "+id+"/"+i);
                if(generated[i]!=sources[i])Check(generated[i]==null,"Generated contact mesh destroyed after rebinding: "+id+"/"+i);
            }
        }
        for(int i=0;i<contacts.Length;i++)
        {
            // Unity 2019's inactive MeshCollider retains its previous getter
            // value after assigning null. Inject a genuinely destroyed borrowed
            // mesh at the deferred-destruction boundary instead.
            var missing=UnityEngine.Object.Instantiate(sources[i]);contacts[i].sharedMesh=missing;
            UnityEngine.Object.Destroy(missing);yield return null;
            Check(contacts[i].sharedMesh==null,"Fixture removed required mesh: "+i);
            bool refused=false;try{Call("BodyLengthPhysical","Preflight",car);}catch(InvalidOperationException ex){Mark("required refusal: "+ex.Message);refused=ex.Message.Contains("preflight")&&ex.Message.Contains("colliderID=")&&ex.Message.Contains("null/destroyed");}
            Check(refused,"Missing required role is identified before conversion: "+i);
            Check(contacts.Where((c,n)=>n!=i).All(c=>c.sharedMesh!=null),"Refusal leaves other native roles untouched");
            contacts[i].sharedMesh=sources[i];
        }
        UnityEngine.Object.Destroy(optional.gameObject);

        // Execute the installed LMS mesh/transform refresh methods. Only its
        // constructor's world lookup is replaced with this explicit fixture holder.
        var cpmType=lms.GetType("LocoMeshSplitter.MeshLoaders.LMSCustomizationPlacementMeshes",true);
        var harmony=new Harmony("s282.review.gadget.bindings");
        harmony.Patch(AccessTools.Constructor(cpmType),prefix:new HarmonyMethod(typeof(BodyRecipeProbe).GetMethod(nameof(SkipOptimization),F)));
        var cpm=car.gameObject.AddComponent(cpmType);var holder=Child(null,"[review gadget holder]");
        Set(cpm,"gadgetColliderHolder",holder);
        var gadgetBindings=new Dictionary<MeshFilter,MeshCollider>();Set(cpm,"gadgetMeshes",gadgetBindings);
        var filter=car.transform.Find("LocoS282A_Body/Static_LOD0/s282a_split_body(Clone)/s282a_body").GetComponent<MeshFilter>();
        var gadget=Child(holder,"[review gadget collider]").gameObject.AddComponent<MeshCollider>();
        var original=filter.sharedMesh;gadget.sharedMesh=original;gadgetBindings.Add(filter,gadget);
        var bodyLayout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{11,(float)Call("BodyPhysicsProfile","Delta",11)},null);
        var presentation=Call("BodyLengthPresentation","Begin",car,bodyLayout);
        Call("BodyLengthPresentation","RefreshGadgetContacts",car);
        var resized=filter.sharedMesh;
        Check(resized!=original&&gadget.sharedMesh==resized,"LMS gadget contact borrows current resized visible mesh");
        Call("BodyLengthPresentation","Suspend",car);yield return null;
        Check(filter.sharedMesh==original&&gadget.sharedMesh==original&&original!=null&&resized==null,"Visible and gadget bindings restore before deferred mesh destruction");
        harmony.UnpatchAll(harmony.Id);

        // ModelTweaks adds matching-name paint descendants under each native
        // wheel. The real group discovery must count only the native roots.
        var runner=car.gameObject.AddComponent(T("WheelRearranger"));
        var drive=Child(car.transform,"[review drive L]");Set(runner,"driveL",drive);
        var wa=T("WheelArrangementType");Set(runner,"currentWA",Enum.ToObject(wa,11));
        var wheels=new List<Transform>();
        for(int i=0;i<4;i++)
        {
            var wheel=Child(drive,"s282_wheels_driving_"+(i+1));wheels.Add(wheel);
            wheel.gameObject.AddComponent<MeshFilter>().sharedMesh=original;
            Child(wheel,"s282_wheels_driving_paint");Child(wheel,"s282_wheels_driving_replacement");
        }
        foreach(int expected in new[]{4,3})
        {
            wheels[3].gameObject.SetActive(expected==4);
            // The rig itself remains inactive to avoid DV Start/simulation.
            // Temporarily isolate the drive so activeInHierarchy is meaningful.
            drive.SetParent(null,false);drive.gameObject.SetActive(true);
            var groups=((IEnumerable)Call(runner.GetType(),"DescribeDriverGroups",runner)).Cast<object>().ToArray();
            Check(groups.Length==1&&((Array)Get(groups[0],"Wheels")).Length==expected,"Cosmetic descendants do not multiply "+expected+" driven axles");
            drive.SetParent(car.transform,false);
        }
        // Do not invoke unrelated WheelRearranger teardown with this minimal rig.
        Set(runner,"loco",null);
        UnityEngine.Object.Destroy(holder.gameObject);UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
        yield return null;
    }
}
