#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RearrangedS282
{
    // Native modern surfaces and optional rear coupling mounts, prepared without any
    // dependency on the simulation, bogies, Start, or Mesh Splitter's loader.
    internal sealed class BodyLengthPhysical : IDisposable
    {
        private readonly List<Action> apply=new List<Action>(),restore=new List<Action>(),assert=new List<Action>();
        private readonly List<Func<Action>> snapshots=new List<Func<Action>>();
        private readonly List<Mesh> meshes=new List<Mesh>();
        private readonly List<(MeshCollider Collider,Mesh Source,Mesh Target)> bindings=new List<(MeshCollider,Mesh,Mesh)>();
        internal readonly HashSet<Transform> Owned=new HashSet<Transform>();
        private void Plan<T>(Transform owner,Func<T> read,Action<T> write,T target,Func<T,T,bool> equal)
        {
            var original=read();restore.Add(()=>write(original));apply.Add(()=>write(target));
            snapshots.Add(()=>{var value=read();return ()=>write(value);});Owned.Add(owner);
            assert.Add(()=>{if(!equal(read(),target))throw new InvalidOperationException("Committed native body surface/mount changed: "+owner.name);});
        }
        internal Action Capture(){var state=snapshots.Select(s=>s()).ToArray();return ()=>{foreach(var action in state)action();};}
        internal void Apply(){foreach(var action in apply)action();}
        internal void Restore()
        {
            foreach(var action in restore)action();
            foreach(var binding in bindings)
                if(binding.Collider!=null&&(binding.Source==null||binding.Collider.sharedMesh!=binding.Source))
                    throw ContactError(binding.Collider,"restore","Borrowed source mesh was not restored");
        }
        internal void Assert(){foreach(var action in assert)action();}
        public void Dispose()
        {
            foreach(var binding in bindings)
            {
                if(binding.Collider!=null&&binding.Source==null)
                    throw ContactError(binding.Collider,"release","Borrowed native source mesh was destroyed");
                if(binding.Collider!=null&&meshes.Contains(binding.Collider.sharedMesh))
                    throw ContactError(binding.Collider,"release","Generated mesh is still bound; retained instead of destroying it");
            }
            foreach(var mesh in meshes)if(mesh!=null)Object.Destroy(mesh);meshes.Clear();bindings.Clear();
        }
        internal void DetachForDestroy()
        {
            foreach(var binding in bindings)
                if(binding.Collider!=null&&binding.Collider.sharedMesh==binding.Target)binding.Collider.sharedMesh=binding.Source;
        }

        // Exact native roles, independent of optional integrations' colliders
        // and of the names assigned to our generated replacement meshes.
        private static readonly (string Path,string Mesh)[] contacts={
            ("[colliders]/[walkable]/MeshCollider","s282_body_player_collider"),
            ("[colliders]/[items]/MeshCollider","s282_body_item_collider"),
            ("[colliders]/[camera dampening]/Exterior","s282_locomotive_body_LOD2"),
            ("[colliders]/[items]/[drilling disablers]/Gauge Glass","s282_glass"),
            ("[colliders]/[camera dampening]/Interior","s282_cab_LOD2")};

        internal static void Preflight(TrainCar car)
        {
            var owner=car?.GetComponent<BodyLengthRestoration>();
            if(owner?.Committed==true)owner.AssertCommitted();
            RequiredContacts(car,owner?.Committed!=true,"preflight");
        }
        private static Dictionary<MeshCollider,string> RequiredContacts(TrainCar car,bool stock,string phase)
        {
            var result=new Dictionary<MeshCollider,string>();
            foreach(var role in contacts)
            {
                var part=BodyLengthLayout.Resolve(car.transform,role.Path);
                var colliders=part!=null?part.GetComponents<MeshCollider>():Array.Empty<MeshCollider>();
                if(colliders.Length!=1)throw new InvalidOperationException("Native body contact "+phase+" requires one MeshCollider at "+role.Path+"; car="+car.ID+", found="+colliders.Length);
                var collider=colliders[0];var source=collider.sharedMesh;
                if(source==null||stock&&source.name!=role.Mesh)
                    throw ContactError(collider,phase,"Required "+role.Mesh+" at "+role.Path+" is missing or replaced");
                result.Add(collider,role.Mesh);
            }
            return result;
        }
        private static Exception ContactError(MeshCollider collider,string phase,string message)
        {
            var path=new List<string>();for(var t=collider.transform;t!=null;t=t.parent)path.Add(t.name);path.Reverse();
            var mesh=collider.sharedMesh;
            return new InvalidOperationException(message+"; phase="+phase+", path="+string.Join("/",path)+
                ", colliderID="+collider.GetInstanceID()+", mesh="+(mesh!=null?mesh.name+"#"+mesh.GetInstanceID():"null/destroyed")+".");
        }

        internal static BodyLengthPhysical Prepare(TrainCar car,BodyLengthLayout layout)
        {
            var result=new BodyLengthPhysical();
            try{result.PrepareNative(car,layout);return result;}catch{result.Dispose();throw;}
        }
        private static Transform NativeBodyFrame(TrainCar car,Transform part)
            // Native Awake reparents these surfaces/mounts to a separate interior
            // with the same authored car frame. Its live physics pose can lag the
            // root; that pose difference is not a rotation of the collider itself.
            => car.interior!=null&&part.IsChildOf(car.interior)?car.interior:car.transform;
        private void PrepareNative(TrainCar car,BodyLengthLayout layout)
        {
            var required=RequiredContacts(car,true,"prepare");
            void Move(Transform t,float delta)
            {
                if(t==null)throw new InvalidOperationException("Native rear body mount is missing.");
                var target=t.localPosition+t.parent.InverseTransformVector(NativeBodyFrame(car,t).TransformVector(Vector3.forward*delta));
                Plan(t,()=>t.localPosition,v=>t.localPosition=v,target,BodyLengthRecipe.Near);
            }
            var rearVisual=car.rearCoupler?.visualCoupler;
            if(rearVisual?.chain!=null)Move(rearVisual.chain,layout.RearShift);
            if(rearVisual?.hoses!=null)Move(rearVisual.hoses,layout.RearShift);
            var frontVisual=car.frontCoupler?.visualCoupler;
            if(frontVisual?.chain!=null)Move(frontVisual.chain,layout.PilotOffset);
            if(frontVisual?.hoses!=null)Move(frontVisual.hoses,layout.PilotOffset);

            int meshCount=0;
            foreach(string group in new[]{"[walkable]","[items]","[camera dampening]"})
            {
                var root=BodyLengthLayout.Resolve(car.transform,"[colliders]/"+group);
                if(root==null)throw new InvalidOperationException("Native body collision group is missing: "+group);
                var ladders=new HashSet<Transform>();
                if(group=="[walkable]")foreach(string path in new[]{"Ladders/Ladder","Ladders/Ladder (1)"})
                {var ladder=root.Find(path);Move(ladder,layout.RearShift);ladders.Add(ladder);}
                foreach(var collider in root.GetComponentsInChildren<Collider>(true))
                {
                    if(Ancestors(collider.transform,root).Any(t=>t.name=="[old]"))continue;
                    if(ladders.Any(t=>collider.transform==t||collider.transform.IsChildOf(t)))continue;
                    var toCar=NativeBodyFrame(car,collider.transform).worldToLocalMatrix*collider.transform.localToWorldMatrix;
                    var fromCar=toCar.inverse;
                    if(collider is MeshCollider mesh)
                    {
                        if(!required.TryGetValue(mesh,out string part))continue;
                        var source=mesh.sharedMesh;
                        if(part=="s282_cab_LOD2"||part=="s282_glass")
                        {Move(mesh.transform,layout.RearShift);continue;}
                        var target=BodyLengthMesh.Resize(source,toCar,layout,part);if(target!=source)meshes.Add(target);meshCount++;
#if B99_STIRLING_SINGLE
                        if(StirlingContactGeometry.Applies(layout))
                        {target=StirlingContactGeometry.Refine(target,toCar);meshes.Add(target);}
#endif
                        Plan(mesh.transform,()=>mesh.sharedMesh,v=>mesh.sharedMesh=v,target,(a,b)=>a==b);
                        bindings.Add((mesh,source,target));
                    }
                    else if(collider is BoxCollider box)
                    {
                        if(box.name=="Res")
                        {
#if B99_STIRLING_SINGLE
                            if(StirlingContactGeometry.Applies(layout))
                            {
                                var centre=toCar.MultiplyPoint3x4(box.center);
                                var targetCentre=fromCar.MultiplyPoint3x4(StirlingPresentation.FitReservoirPoint(centre));
                                var targetSize=box.size;targetSize.z*=1.2f/(8.948493f-6.934819f);
                                Plan(box.transform,()=>box.center,v=>box.center=v,targetCentre,BodyLengthRecipe.Near);
                                Plan(box.transform,()=>box.size,v=>box.size=v,targetSize,BodyLengthRecipe.Near);
                            }
#endif
                            continue;
                        }
                        var bounds=new Bounds(toCar.MultiplyPoint3x4(box.center),Vector3.zero);
                        foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
                            bounds.Encapsulate(toCar.MultiplyPoint3x4(box.center+Vector3.Scale(box.size,new Vector3(x,y,z))*.5f));
                        if(bounds.min.z>=BodyLengthLayout.FrontCut)continue;
                        float rear=layout.MapZ(bounds.min.z)-bounds.min.z,front=layout.MapZ(bounds.max.z)-bounds.max.z;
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
                        var centre=capsule.center-shift*.5f;
#if B99_STIRLING_SINGLE
                        if(StirlingContactGeometry.Applies(layout))
                        {
                            var carCentre=toCar.MultiplyPoint3x4(centre);carCentre.x=0f;carCentre.y=StirlingLayout.BoilerAxisY;
                            centre=fromCar.MultiplyPoint3x4(carCentre);
                            Plan(capsule.transform,()=>capsule.radius,v=>capsule.radius=v,StirlingLayout.BoilerRadius,(a,b)=>Mathf.Abs(a-b)<.0001f);
                        }
#endif
                        Plan(capsule.transform,()=>capsule.center,v=>capsule.center=v,centre,BodyLengthRecipe.Near);
                        Plan(capsule.transform,()=>capsule.height,v=>capsule.height=v,capsule.height+shift.z,(a,b)=>Mathf.Abs(a-b)<.0001f);
                    }
                    else if(collider is SphereCollider sphere)
                    {
                        float z=toCar.MultiplyPoint3x4(sphere.center).z;
                        float shift=layout.MapZ(z)-z;
                        var centre=sphere.center+fromCar.MultiplyVector(Vector3.forward*shift);
#if B99_STIRLING_SINGLE
                        if(StirlingContactGeometry.Applies(layout)&&(sphere.name=="Headlight Glass"||sphere.name=="Steam Dome"||sphere.name=="Dynamo"))
                        {
                            centre=fromCar.MultiplyPoint3x4(StirlingPresentation.NarrowPoint(toCar.MultiplyPoint3x4(centre)));
                            Plan(sphere.transform,()=>sphere.radius,v=>sphere.radius=v,sphere.radius*StirlingLayout.BoilerRadius/.8362085f,(a,b)=>Mathf.Abs(a-b)<.0001f);
                            Plan(sphere.transform,()=>sphere.center,v=>sphere.center=v,centre,BodyLengthRecipe.Near);
                            continue;
                        }
#endif
                        if(shift==0)continue;
                        Plan(sphere.transform,()=>sphere.center,v=>sphere.center=v,centre,BodyLengthRecipe.Near);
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
