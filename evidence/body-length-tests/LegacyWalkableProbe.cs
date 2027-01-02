using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ZCouplers 2.4.2 with buffer visuals off enables the native [walkable]/[old]
// primitives and disables the body player mesh (1 Dec 2026). This runs the actual
// candidate BodyLengthPhysical against the measured native [old] colliders for every
// body arrangement: no refusal, cab group follows the cab, other shapes follow the
// body map, including the boiler barrel, and the cab stays as clear as stock; exact restore.
public static partial class BodyRecipeProbe
{
    static bool includeLegacyWalkable;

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

    // Where a standing player (20 cm radius) can walk in the cab, on a 5 cm grid in the cab's own
    // frame, starting from the middle of the floor. Old: the [old] primitives ZCouplers turns on.
    // Otherwise DV's body mesh. Also samples every contact for the [old] set.
    static HashSet<Vector2Int> CabFloor(TrainCar car,bool useOld,float cabShift,HashSet<Vector3Int> contacts)
    {
        var walkable=car.interior.Find("[walkable]");walkable.gameObject.SetActive(true);
        var old=walkable.Find("[old]");old.gameObject.SetActive(useOld);
        // The fixture records activity in the hierarchy; only [old] itself is off in the game's own data.
        foreach(var t in old.GetComponentsInChildren<Transform>(true))if(t!=old)t.gameObject.SetActive(true);
        var body=walkable.Find("MeshCollider");body.gameObject.SetActive(!useOld);
        Physics.SyncTransforms();
        var root=useOld?old:body;Vector3 At(float x,float y,float z)=>car.interior.TransformPoint(new Vector3(x,y,z+cabShift));
        bool Hit(Collider[] found){foreach(var f in found)if(f.transform.IsChildOf(root))return true;return false;}
        if(contacts!=null)
            for(int x=-13;x<=13;x++)for(int y=15;y<=32;y++)for(int z=-19;z<=8;z++)
                if(Hit(Physics.OverlapSphere(At(x*.1f,y*.1f,z*.1f),.04f,~0,QueryTriggerInteraction.Ignore)))contacts.Add(new Vector3Int(x,y,z));
        var start=new Vector2Int(0,-16);var seen=new HashSet<Vector2Int>();var next=new Queue<Vector2Int>();next.Enqueue(start);
        while(next.Count>0)
        {
            var cell=next.Dequeue();
            if(seen.Contains(cell)||Mathf.Abs(cell.x)>30||cell.y<-36||cell.y>19)continue;
            float x=cell.x*.05f+.003f,z=cell.y*.05f+.003f; // off the round numbers the native walls sit on
            if(Hit(Physics.OverlapCapsule(At(x,1.66f,z),At(x,2.75f,z),.2f,~0,QueryTriggerInteraction.Ignore)))continue;
            seen.Add(cell);
            foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})next.Enqueue(cell+d);
        }
        return seen;
    }
    static IEnumerator RunCabContactCases(GameObject template,int[] ids)
    {
        var stock=Rig(template);
        var nativeContacts=new HashSet<Vector3Int>();
        var native=new[]{true,false}.ToDictionary(old=>old,old=>CabFloor(stock,old,0f,old?nativeContacts:null));
        Check(nativeContacts.Count>200,"Stock cab contacts sampled: "+nativeContacts.Count);
        foreach(bool old in new[]{true,false})
            Check(native[old].Any(p=>p.x<=-14)&&native[old].Any(p=>p.x>=14),"The player can cross the stock cab, old="+old+": "+native[old].Count+" x "+(native[old].Count==0?"none":native[old].Min(p=>p.x)+".."+native[old].Max(p=>p.x)));
        Mark("stock cab floor cells old="+native[true].Count+" mesh="+native[false].Count);
        stock.interior.gameObject.SetActive(false);yield return null;
        var wrong=new List<string>();
        foreach(int id in ids)
        {
            var car=Rig(template);float delta=(float)Call("BodyPhysicsProfile","Delta",id);
            var layout=Activator.CreateInstance(T("BodyLengthLayout"),F,null,new object[]{id,delta},null);
            Mark("cab contacts id="+id);
            var owner=Call("BodyLengthPhysical","Prepare",car,layout);Call(owner.GetType(),"Apply",owner);
            foreach(bool old in new[]{true,false})
            {
                var contacts=old?new HashSet<Vector3Int>():null;
                var now=CabFloor(car,old,(float)Get(layout,"RearShift"),contacts);
                int lostFloor=native[old].Except(now).Count(),newFloor=now.Except(native[old]).Count();
                int added=old?contacts.Except(nativeContacts).Count():0,lost=old?nativeContacts.Except(contacts).Count():0;
                // Two cells allow for rounding where a sample just touches a surface.
                if(lostFloor>2||newFloor>2||added>4||lost>4)
                    wrong.Add(id+(old?" old":" mesh")+" delta="+delta.ToString("F2")+" floor -"+lostFloor+" +"+newFloor+" contacts +"+added+" -"+lost);
            }
            Call(owner.GetType(),"Restore",owner);((IDisposable)owner).Dispose();
            UnityEngine.Object.Destroy(car.interior.gameObject);UnityEngine.Object.Destroy(car.gameObject);
            yield return null;
        }
        UnityEngine.Object.Destroy(stock.interior.gameObject);UnityEngine.Object.Destroy(stock.gameObject);yield return null;
        Check(wrong.Count==0,"The cab is as clear as stock on all "+ids.Length+" bodies; wrong: "+string.Join("; ",wrong));
    }

    static IEnumerator RunLegacyWalkableCases(GameObject template)
    {
        var ids=Enum.GetValues(T("WheelArrangementType")).Cast<object>().Select(Convert.ToInt32).Distinct()
            .Where(id=>id!=57) // the Fat Fellow's forward body and pilot are not modelled here (CURRENT_HANDOVER, 28-29 Dec 2026)
            .Where(id=>{try{return (bool)Call("BodyPhysicsProfile","NeedsBody",id)&&(float)Call("BodyPhysicsProfile","Delta",id)!=0f;}catch{return false;}}).ToArray();
        Check(ids.Length>10,"Body arrangements found: "+ids.Length);
        Check(template.transform.Find("[colliders]/[walkable]/[old]/Cab/floor")!=null,"Measured [old] cab floor is present in the fixture");
        var cabCases=RunCabContactCases(template,ids);while(cabCases.MoveNext())yield return cabCases.Current;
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
