using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
}
