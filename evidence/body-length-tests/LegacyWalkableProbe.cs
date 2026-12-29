using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ZCouplers 2.4.2 with buffer visuals off enables the native [walkable]/[old]
// primitives and disables the body player mesh (1 Dec 2026). This runs the actual
// candidate BodyLengthPhysical against the measured native [old] colliders for every
// body arrangement: no refusal, cab group follows the cab, other shapes follow the
// body map, arrangement-owned pieces untouched, exact restore.
public static partial class BodyRecipeProbe
{
    static bool includeLegacyWalkable;
    static readonly string[] LegacyArrangementOwned={"Exterior/cylinder","Exterior/cylinder (1)","Exterior/area_big_cylinder"};

    static Bounds LegacyCarBounds(TrainCar car,Collider c)
    {
        var t=c.transform;var m=car.interior.worldToLocalMatrix*t.localToWorldMatrix;
        Vector3 centre,ext;
        if(c is BoxCollider b){centre=b.center;ext=b.size*.5f;}
        else{var k=(CapsuleCollider)c;centre=k.center;ext=Vector3.one*k.radius;ext[k.direction]=k.height*.5f;}
        var r=new Bounds(m.MultiplyPoint3x4(centre),Vector3.zero);
        foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
            r.Encapsulate(m.MultiplyPoint3x4(centre+Vector3.Scale(ext,new Vector3(x,y,z))));
        return r;
    }
    static bool AxisAlongCar(TrainCar car,Collider c)
    {
        var m=car.interior.worldToLocalMatrix*c.transform.localToWorldMatrix;
        var a=Vector3.forward;if(c is CapsuleCollider k){a=Vector3.zero;a[k.direction]=1f;}
        var v=m.MultiplyVector(a);return Mathf.Abs(v.x)+Mathf.Abs(v.y)<=.0001f&&Mathf.Abs(v.z)>.0001f;
    }

    static IEnumerator RunLegacyWalkableCases(GameObject template)
    {
        var ids=Enum.GetValues(T("WheelArrangementType")).Cast<object>().Select(Convert.ToInt32).Distinct()
            .Where(id=>id!=57) // the Fat Fellow's forward body and pilot are not modelled here (CURRENT_HANDOVER, 28-29 Dec 2026)
            .Where(id=>{try{return (bool)Call("BodyPhysicsProfile","NeedsBody",id)&&(float)Call("BodyPhysicsProfile","Delta",id)!=0f;}catch{return false;}}).ToArray();
        Check(ids.Length>10,"Body arrangements found: "+ids.Length);
        Check(template.transform.Find("[colliders]/[walkable]/[old]/Cab/floor")!=null,"Measured [old] cab floor is present in the fixture");
        foreach(int id in ids)
        foreach(bool recordedPose in new[]{false,true})
        {
            var car=Rig(template);
            if(recordedPose)
            {
                car.transform.SetPositionAndRotation(ContactRootPosition,ContactRootRotation);
                car.interior.SetPositionAndRotation(ContactInteriorPosition,ContactInteriorRotation);
            }
            var old=car.interior.Find("[walkable]/[old]");
            var colliders=old.GetComponentsInChildren<Collider>(true);
            Check(colliders.Length>=50&&colliders.All(c=>c is BoxCollider||c is CapsuleCollider),"[old] inventory is primitives only: "+colliders.Length);
            var owned=new HashSet<Transform>(LegacyArrangementOwned.Select(p=>old.Find(p)).Where(t=>t!=null));
            var cab=old.Find("Cab");
            var before=colliders.ToDictionary(c=>c,c=>LegacyCarBounds(car,c));
            var state=ContactState(car);
            float delta=(float)Call("BodyPhysicsProfile","Delta",id);
            var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,delta},null);
            float MapZ(float z)=>(float)Call(layout.GetType(),"MapZ",layout,z);
            Mark("legacy walkable id="+id+" recordedPose="+recordedPose);
            object owner=null;
            try{owner=Call("BodyLengthPhysical","Prepare",car,layout);}
            catch(Exception ex){Check(false,"Prepare must not refuse with [old] present: "+id+" "+ex.Message);}
            Call(owner.GetType(),"Apply",owner);Call(owner.GetType(),"Assert",owner);
            foreach(var c in colliders)
            {
                var a=before[c];var b=LegacyCarBounds(car,c);string name=c.transform.name+" id="+id;
                if(owned.Any(o=>c.transform==o||c.transform.IsChildOf(o)))
                {Check((a.center-b.center).magnitude<.001f&&(a.size-b.size).magnitude<.001f,"Arrangement-owned piece untouched: "+name);continue;}
                if(c.transform.IsChildOf(cab))
                {
                    Near(b.center.z-a.center.z,-delta+(float)Call("BodyPhysicsProfile","BodyAdvance",id),"Cab group follows the cab: "+name);
                    Check(Mathf.Abs(b.center.x-a.center.x)<.001f&&Mathf.Abs(b.center.y-a.center.y)<.001f&&(a.size-b.size).magnitude<.001f,"Cab group moves along the car only: "+name);
                    continue;
                }
                float rear=MapZ(a.min.z)-a.min.z,front=MapZ(a.max.z)-a.max.z;
                if(Mathf.Abs(front-rear)>.00001f&&AxisAlongCar(car,c))
                {Near(b.min.z,MapZ(a.min.z),"Stretched rear end follows body: "+name);Near(b.max.z,MapZ(a.max.z),"Stretched front end follows body: "+name);}
                else
                {
                    Near(b.center.z,a.center.z+(MapZ(a.center.z)-a.center.z),"Shape centre follows body: "+name);
                    Check((a.size-b.size).magnitude<.001f,"Unstretched shape keeps its size: "+name);
                }
                Check(Mathf.Abs(b.center.x-a.center.x)<.001f&&Mathf.Abs(b.center.y-a.center.y)<.001f,"Moves along the car only: "+name);
            }
            Call(owner.GetType(),"Restore",owner);
            SameContactState(state,ContactState(car),"Exact restore including [old]: "+id);
            ((IDisposable)owner).Dispose();
            UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
            yield return null;
        }
    }
}
