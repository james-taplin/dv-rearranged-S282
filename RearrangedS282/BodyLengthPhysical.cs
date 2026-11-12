#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RearrangedS282
{
    // Native modern surfaces and front coupling mounts, prepared without any
    // dependency on the simulation, bogies, Start, or Mesh Splitter's loader.
    internal sealed class BodyLengthPhysical : IDisposable
    {
        private readonly List<Action> apply=new List<Action>(),restore=new List<Action>(),assert=new List<Action>();
        private readonly List<Func<Action>> snapshots=new List<Func<Action>>();
        private readonly List<Mesh> meshes=new List<Mesh>();
        internal readonly HashSet<Transform> Owned=new HashSet<Transform>();
        private void Plan<T>(Transform owner,Func<T> read,Action<T> write,T target,Func<T,T,bool> equal)
        {
            var original=read();restore.Add(()=>write(original));apply.Add(()=>write(target));
            snapshots.Add(()=>{var value=read();return ()=>write(value);});Owned.Add(owner);
            assert.Add(()=>{if(!equal(read(),target))throw new InvalidOperationException("Committed native body surface/mount changed: "+owner.name);});
        }
        internal Action Capture(){var state=snapshots.Select(s=>s()).ToArray();return ()=>{foreach(var action in state)action();};}
        internal void Apply(){foreach(var action in apply)action();}
        internal void Restore(){foreach(var action in restore)action();}
        internal void Assert(){foreach(var action in assert)action();}
        public void Dispose(){foreach(var mesh in meshes)if(mesh!=null)Object.Destroy(mesh);meshes.Clear();}

        internal static BodyLengthPhysical Prepare(TrainCar car,BodyLengthLayout layout)
        {
            var result=new BodyLengthPhysical();
            try{result.PrepareNative(car,layout);return result;}catch{result.Dispose();throw;}
        }
        private void PrepareNative(TrainCar car,BodyLengthLayout layout)
        {
            void Move(Transform t,float delta)
            {
                if(t==null)throw new InvalidOperationException("Native front mount is missing.");
                var target=t.localPosition+t.parent.InverseTransformVector(car.transform.TransformVector(Vector3.forward*delta));
                Plan(t,()=>t.localPosition,v=>t.localPosition=v,target,BodyLengthRecipe.Near);
            }
            Move(car.transform.Find("[buffers]"),layout.Delta);
            Move(car.frontCoupler?.visualCoupler?.chain,layout.Delta);
            Move(car.frontCoupler?.visualCoupler?.hoses,layout.Delta);

            int meshCount=0;
            foreach(string group in new[]{"[walkable]","[items]","[camera dampening]"})
            {
                var root=BodyLengthLayout.Resolve(car.transform,"[colliders]/"+group);
                if(root==null)throw new InvalidOperationException("Native body collision group is missing: "+group);
                var ladders=new HashSet<Transform>();
                if(group=="[walkable]")foreach(string path in new[]{"Ladders/Ladder (2)","Ladders/Ladder (3)"})
                {var ladder=root.Find(path);Move(ladder,layout.Delta);ladders.Add(ladder);}
                foreach(var collider in root.GetComponentsInChildren<Collider>(true))
                {
                    if(Ancestors(collider.transform,root).Any(t=>t.name=="[old]"))continue;
                    if(ladders.Any(t=>collider.transform==t||collider.transform.IsChildOf(t)))continue;
                    var toCar=car.transform.worldToLocalMatrix*collider.transform.localToWorldMatrix;
                    var fromCar=toCar.inverse;
                    if(collider is MeshCollider mesh)
                    {
                        var source=mesh.sharedMesh;
                        if(source==null)throw new InvalidOperationException("Native body contact mesh is missing.");
                        if(source.name!="s282_body_player_collider"&&source.name!="s282_body_item_collider"&&source.name!="s282_locomotive_body_LOD2")continue;
                        var target=BodyLengthMesh.Resize(source,toCar,layout,source.name);meshes.Add(target);meshCount++;
                        Plan(mesh.transform,()=>mesh.sharedMesh,v=>mesh.sharedMesh=v,target,(a,b)=>a==b);
                    }
                    else if(collider is BoxCollider box)
                    {
                        if(box.name=="Res")
                        {
                            if(layout.RaisedReservoirs)
                            {
                                var shift=fromCar.MultiplyVector(new Vector3(0,BodyLengthLayout.ReservoirRise,-BodyLengthLayout.ReservoirBack));
                                var width=fromCar.MultiplyVector(Vector3.right*(2f*BodyLengthLayout.ReservoirOut));
                                if(Mathf.Abs(width.y)+Mathf.Abs(width.z)>.0001f)throw new InvalidOperationException("Reservoir drilling-box axis changed.");
                                Plan(box.transform,()=>box.center,v=>box.center=v,box.center+shift,BodyLengthRecipe.Near);
                                Plan(box.transform,()=>box.size,v=>box.size=v,box.size+Vector3.right*width.x,BodyLengthRecipe.Near);
                            }
                            continue;
                        }
                        var bounds=new Bounds(toCar.MultiplyPoint3x4(box.center),Vector3.zero);
                        foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
                            bounds.Encapsulate(toCar.MultiplyPoint3x4(box.center+Vector3.Scale(box.size,new Vector3(x,y,z))*.5f));
                        if(bounds.max.z<=BodyLengthLayout.RearCut)continue;
                        float rear=layout.Map.MapZ(bounds.min.z)-bounds.min.z,front=layout.Map.MapZ(bounds.max.z)-bounds.max.z;
                        var center=box.center+fromCar.MultiplyVector(Vector3.forward*((front+rear)*.5f));
                        var size=box.size;
                        if(Mathf.Abs(front-rear)>.00001f)
                        {
                            var axis=fromCar.MultiplyVector(Vector3.forward*(front-rear));
                            if(Mathf.Abs(axis.x)+Mathf.Abs(axis.y)>.0001f)throw new InvalidOperationException("An unmeasured rotated body box crosses a length cut: "+box.name);
                            size.z+=axis.z;
                        }
                        if(size.z<=.001f)throw new InvalidOperationException("Body contact box collapsed: "+box.name);
                        Plan(box.transform,()=>box.center,v=>box.center=v,center,BodyLengthRecipe.Near);
                        Plan(box.transform,()=>box.size,v=>box.size=v,size,BodyLengthRecipe.Near);
                    }
                    else if(collider is CapsuleCollider capsule)
                    {
                        if(capsule.name!="Boiler"||capsule.direction!=2)throw new InvalidOperationException("Unmeasured modern body capsule.");
                        var shift=fromCar.MultiplyVector(Vector3.forward*layout.Delta);
                        if(Mathf.Abs(shift.x)+Mathf.Abs(shift.y)>.0001f)throw new InvalidOperationException("Boiler capsule axis changed.");
                        Plan(capsule.transform,()=>capsule.center,v=>capsule.center=v,capsule.center+shift*.5f,BodyLengthRecipe.Near);
                        Plan(capsule.transform,()=>capsule.height,v=>capsule.height=v,capsule.height+shift.z,(a,b)=>Mathf.Abs(a-b)<.0001f);
                    }
                    else if(collider is SphereCollider sphere)
                    {
                        float z=toCar.MultiplyPoint3x4(sphere.center).z;
                        float shift=layout.Map.MapZ(z)-z;
                        if(shift==0)continue;
                        Plan(sphere.transform,()=>sphere.center,v=>sphere.center=v,sphere.center+fromCar.MultiplyVector(Vector3.forward*shift),BodyLengthRecipe.Near);
                    }
                }
            }
            if(meshCount!=3)throw new InvalidOperationException("Expected the measured player, item and camera body surfaces.");
        }
        private static IEnumerable<Transform> Ancestors(Transform node,Transform root)
        {for(var t=node;t!=null&&t!=root;t=t.parent)yield return t;}
    }
}
#endif
