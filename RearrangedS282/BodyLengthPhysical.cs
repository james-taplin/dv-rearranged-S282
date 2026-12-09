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
        private readonly List<(MeshCollider Collider,Mesh Source,Mesh Target,Mesh StockFallback)> bindings=
            new List<(MeshCollider,Mesh,Mesh,Mesh)>();
        private readonly List<(Transform Mount,Vector3 Target,string Label)> mounts=new List<(Transform,Vector3,string)>();
        internal readonly HashSet<Transform> Owned=new HashSet<Transform>();
        private void Plan<T>(Transform owner,Func<T> read,Action<T> write,T target,Func<T,T,bool> equal,Action<T> restoreValue=null)
        {
            var original=read();
            restore.Add(()=>{if(owner!=null)(restoreValue??write)(original);});
            apply.Add(()=>{if(owner!=null)write(target);});
            snapshots.Add(()=>{if(owner==null)return ()=>{};var value=read();return ()=>{if(owner!=null)write(value);};});Owned.Add(owner);
            bool generated=owner.name.StartsWith("[Gadget",StringComparison.Ordinal);
            assert.Add(()=>{if(owner==null){if(generated)return;throw new InvalidOperationException("Required native body contact was destroyed.");}if(!equal(read(),target))throw new InvalidOperationException("Committed native body surface/mount changed: "+owner.name);});
        }
        internal Action Capture(){var state=snapshots.Select(s=>s()).ToArray();return ()=>{foreach(var action in state)action();};}
        internal void Apply(){foreach(var action in apply)action();}
        internal void Restore()
        {
            foreach(var action in restore)action();
            foreach(var (collider,source,_,fallback) in bindings)
            {
                if(collider==null||(source!=null&&ContactOverlay.Read(collider)==source))continue;
                var failure=ContactError(collider,"restore","Borrowed source mesh was not restored");
                if(!TryBindFallback(collider,fallback))throw failure;
                Main.Logger.Warning(failure.Message+" Rebound the exact readable stock export for "+fallback.name+".");
            }
        }
        private static bool TryBindFallback(MeshCollider collider,Mesh fallback)
        {
            if(fallback==null)return false;
            ContactOverlay.Write(collider,fallback);
            return ContactOverlay.Read(collider)==fallback;
        }
        internal void Assert(){foreach(var action in assert)action();}
        // Coupler chain/hose mounts are visual only and native code can move
        // them (OnEnable reset, mesh splitter pilot moves). Put any moved mount
        // back at its committed place and report what moved.
        internal List<string> HealMounts()
        {
            var healed=new List<string>();
            foreach(var m in mounts)
            {
                if(m.Mount==null)continue;
                if(!BodyLengthRecipe.Near(m.Mount.localPosition,m.Target))
                {
                    healed.Add(m.Label+" off by "+(m.Mount.localPosition-m.Target).ToString("F3")+" m");
                    m.Mount.localPosition=m.Target;
                }
                NativeChainReset.Follow(m.Mount);
            }
            return healed;
        }
        public void Dispose()
        {
            foreach(var binding in bindings)
            {
                if(binding.Collider!=null&&binding.Source==null&&binding.StockFallback==null)
                    throw ContactError(binding.Collider,"release","Borrowed native source mesh was destroyed");
                if(binding.Collider!=null&&meshes.Contains(ContactOverlay.Read(binding.Collider)))
                    throw ContactError(binding.Collider,"release","Generated mesh is still bound; retained instead of destroying it");
            }
            foreach(var mesh in meshes)if(mesh!=null)Object.Destroy(mesh);meshes.Clear();bindings.Clear();
        }
        internal void DetachForDestroy()
        {
            foreach(var binding in bindings)
            {
                var collider=binding.Collider;
                if(collider==null||ContactOverlay.Read(collider)!=binding.Target||binding.Target==binding.Source)continue;
                if(binding.Source!=null)ContactOverlay.Write(collider,binding.Source);
                if(binding.Source==null||ContactOverlay.Read(collider)!=binding.Source)TryBindFallback(collider,binding.StockFallback);
            }
        }

        // Contact meshes are read and written through ContactOverlay, so a three-cylinder
        // presentation edit layered over them never reads as a changed committed surface.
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
            if(owner?.Committed==true){owner.HealVisualMounts("converting");owner.AssertCommitted();}
            RequiredContacts(car,owner?.Committed!=true,"preflight");
        }
        private static Dictionary<MeshCollider,string> RequiredContacts(TrainCar car,bool stock,string phase)
        {
            var result=new Dictionary<MeshCollider,string>();
            foreach(var role in contacts)
            {
                var part=BodyLengthLayout.Resolve(car.transform,role.Path);
                if(role.Mesh=="s282_glass")
                {
                    var holder=car.interior?.Find("[GadgetMeshColliders]");
                    var generated=holder!=null?holder.GetComponentsInChildren<MeshCollider>(true)
                        .Where(c=>c.name=="[GadgetCollider][Gauge Glass]").ToArray():Array.Empty<MeshCollider>();
                    if(generated.Length>1)throw new InvalidOperationException("Native Gauge Glass gadget contact is ambiguous.");
                    if(generated.Length==1)part=generated[0].transform;
                    else if(BodyLengthNativePlacement.RetiredGauge(car))continue;
                }
                var colliders=part!=null?part.GetComponents<MeshCollider>():Array.Empty<MeshCollider>();
                if(colliders.Length!=1)throw new InvalidOperationException("Native body contact "+phase+" requires one MeshCollider at "+role.Path+"; car="+car.ID+", found="+colliders.Length);
                var collider=colliders[0];var source=ContactOverlay.Read(collider);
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
            void Move(Transform t,float delta,string label=null)
            {
                if(t==null)throw new InvalidOperationException("Native rear body mount is missing.");
                var target=t.localPosition+t.parent.InverseTransformVector(NativeBodyFrame(car,t).TransformVector(Vector3.forward*delta));
                // Every write also moves DV's OnEnable reset point (NativeChainReset).
                Plan(t,()=>t.localPosition,v=>{t.localPosition=v;NativeChainReset.Follow(t);},target,BodyLengthRecipe.Near);
                if(label!=null)mounts.Add((t,target,label)); // coupler mounts only; other parts stay strict
            }
            var rearVisual=car.rearCoupler?.visualCoupler;
            if(rearVisual?.chain!=null)Move(rearVisual.chain,layout.RearShift,"rear chain");
            if(rearVisual?.hoses!=null)Move(rearVisual.hoses,layout.RearShift,"rear hoses");
            var frontVisual=car.frontCoupler?.visualCoupler;
            if(frontVisual?.chain!=null)Move(frontVisual.chain,layout.PilotOffset,"front chain");
            if(frontVisual?.hoses!=null)Move(frontVisual.hoses,layout.PilotOffset,"front hoses");

            int meshCount=0;
            var resized=new Dictionary<(Mesh Source,Matrix4x4 Frame,string Part),Mesh>();
            foreach(string group in new[]{"[walkable]","[items]","[camera dampening]","[GadgetMeshColliders]"})
            {
                bool generated=group=="[GadgetMeshColliders]";
                var root=generated?car.interior?.Find(group):BodyLengthLayout.Resolve(car.transform,"[colliders]/"+group);
                if(generated&&root==null)continue;
                if(root==null)throw new InvalidOperationException("Native body collision group is missing: "+group);
                var ladders=new HashSet<Transform>();
                if(group=="[walkable]")foreach(string path in new[]{"Ladders/Ladder","Ladders/Ladder (1)"})
                {var ladder=root.Find(path);Move(ladder,layout.RearShift);ladders.Add(ladder);}
                foreach(var collider in root.GetComponentsInChildren<Collider>(true))
                {
                    // Car Changer add-ons (Cruzer's Loco Tweaks deflectors, ears, pilots...) are not native
                    // surfaces: BodyLengthPresentation carries them, live or awaiting Car Changer's Destroy.
                    if(CruzBodyCompatibility.IsAddOn(collider.transform))continue;
                    if(generated&&!collider.name.StartsWith("[GadgetCollider][",StringComparison.Ordinal))continue;
                    if(!generated&&BodyLengthNativePlacement.GeneratedInterior(car)&&Ancestors(collider.transform,root).Any(t=>t.name=="[drilling disablers]"))continue;
                    string nativeName=generated?collider.name.Substring("[GadgetCollider][".Length,collider.name.Length-"[GadgetCollider][".Length-1):collider.name;
                    if(Ancestors(collider.transform,root).Any(t=>t.name=="[old]"))continue;
                    if(ladders.Any(t=>collider.transform==t||collider.transform.IsChildOf(t)))continue;
                    var toCar=NativeBodyFrame(car,collider.transform).worldToLocalMatrix*collider.transform.localToWorldMatrix;
                    var fromCar=toCar.inverse;
                    if(collider is MeshCollider mesh)
                    {
                        if(!required.TryGetValue(mesh,out string part))
                        {
                            if(!generated)continue;
                            part=contacts.Select(c=>c.Mesh).FirstOrDefault(name=>mesh.sharedMesh!=null&&mesh.sharedMesh.name==name);
                            if(part==null)throw ContactError(mesh,"prepare","Unrecognized native cloned gadget contact");
                        }
                        var source=ContactOverlay.Read(mesh);
                        if(part=="s282_cab_LOD2"||part=="s282_glass")
                        {Move(mesh.transform,layout.RearShift);continue;}
                        var key=(source,toCar,part);
                        if(!resized.TryGetValue(key,out var target))
                        {
                            target=BodyLengthMesh.Resize(source,toCar,layout,part);if(target!=source)meshes.Add(target);
#if B99_STIRLING_SINGLE
                            if(StirlingContactGeometry.Applies(layout))
                            {target=StirlingContactGeometry.Refine(target,toCar,layout.Arrangement);meshes.Add(target);}
#endif
                            resized.Add(key,target);
                        }
                        if(!generated)meshCount++;
                        // Resize already cached the readable stock geometry for a GPU-only
                        // source. Keep it available if Unity cannot bind the original again.
                        var stockFallback=target!=source&&!source.isReadable?MeshFinder.Instance.ReadableBodyMesh(source):null;
                        Plan(mesh.transform,()=>ContactOverlay.Read(mesh),v=>ContactOverlay.Write(mesh,v),target,(a,b)=>a==b,
                            v=>{if(v!=null)ContactOverlay.Write(mesh,v);});
                        bindings.Add((mesh,source,target,stockFallback));
                    }
                    else if(collider is BoxCollider box)
                    {
                        if(nativeName=="Res")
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
                            if(layout.BodyAdvance!=0f)
                            {
                                var centre=box.center+fromCar.MultiplyVector(Vector3.forward*layout.BodyAdvance);
                                Plan(box.transform,()=>box.center,v=>box.center=v,centre,BodyLengthRecipe.Near);
                            }
                            continue;
                        }
                        var bounds=new Bounds(toCar.MultiplyPoint3x4(box.center),Vector3.zero);
                        foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
                            bounds.Encapsulate(toCar.MultiplyPoint3x4(box.center+Vector3.Scale(box.size,new Vector3(x,y,z))*.5f));
                        if(layout.BodyAdvance==0f && bounds.min.z>=layout.StretchFront)continue;
                        float rear=layout.MapZ(bounds.min.z)-bounds.min.z,front=layout.MapZ(bounds.max.z)-bounds.max.z;
                        var center=box.center+fromCar.MultiplyVector(Vector3.forward*((front+rear)*.5f));
                        var size=box.size;
                        if(Mathf.Abs(front-rear)>.00001f)
                        {
                            var axis=fromCar.MultiplyVector(Vector3.forward*(front-rear));
                            float ax=Mathf.Abs(axis.x),ay=Mathf.Abs(axis.y),az=Mathf.Abs(axis.z);
                            if(ax+ay<=.0001f)size.z+=axis.z;
                            // A box turned a quarter turn (the native front-step ClimbingTriggers,
                            // car Z 10.705..11.345) runs along the car on its own X or Y axis.
                            else if(ay+az<=.0001f)size.x+=Mathf.Sign(front-rear)*ax;
                            else if(ax+az<=.0001f)size.y+=Mathf.Sign(front-rear)*ay;
                            else throw new InvalidOperationException("An unmeasured rotated body box crosses a length cut: "+box.name);
                        }
                        if(size.x<=.001f||size.y<=.001f||size.z<=.001f)throw new InvalidOperationException("Body contact box collapsed: "+box.name);
                        Plan(box.transform,()=>box.center,v=>box.center=v,center,BodyLengthRecipe.Near);
                        Plan(box.transform,()=>box.size,v=>box.size=v,size,BodyLengthRecipe.Near);
                    }
                    else if(collider is CapsuleCollider capsule)
                    {
                        if(nativeName!="Boiler"||capsule.direction!=2)throw new InvalidOperationException("Unmeasured modern body capsule: "+nativeName);
                        var shift=fromCar.MultiplyVector(Vector3.forward*layout.Delta);
                        if(Mathf.Abs(shift.x)+Mathf.Abs(shift.y)>.0001f)throw new InvalidOperationException("Boiler capsule axis changed.");
                        var centre=capsule.center-shift*.5f+fromCar.MultiplyVector(Vector3.forward*layout.BodyAdvance);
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
                        if(StirlingContactGeometry.Applies(layout)&&(nativeName=="Headlight Glass"||nativeName=="Steam Dome"||nativeName=="Dynamo"))
                        {
                            centre=fromCar.MultiplyPoint3x4(StirlingPresentation.NarrowPoint(toCar.MultiplyPoint3x4(centre)));
                            Plan(sphere.transform,()=>sphere.radius,v=>sphere.radius=v,sphere.radius*StirlingLayout.BoilerRadius/.8362085f,(a,b)=>Mathf.Abs(a-b)<.0001f);
                            Plan(sphere.transform,()=>sphere.center,v=>sphere.center=v,centre,BodyLengthRecipe.Near);
                            continue;
                        }
#endif
#if B99_TURBINE_TRIAL
                        // Wide boiler (Fat Fellow, Turbine): the steam dome rides the widened shell and the
                        // Fat Fellow headlight is raised by the full growth, so their sphere contacts follow.
                        bool wide=WheelArrangement.IsFatFellow(layout.Arrangement)||layout.Arrangement==(int)WheelArrangementType.s686Turbine;
                        float lift=!wide?0f:nativeName=="Steam Dome"?WideBoilerBarrel.GrowthAt(z)
                            :nativeName=="Headlight Glass"&&WheelArrangement.IsFatFellow(layout.Arrangement)?WideBoilerBarrel.RadialGrowth:0f;
                        if(lift!=0f)centre+=fromCar.MultiplyVector(Vector3.up*lift);
                        if(shift==0&&lift==0f)continue;
#else
                        if(shift==0)continue;
#endif
                        Plan(sphere.transform,()=>sphere.center,v=>sphere.center=v,centre,BodyLengthRecipe.Near);
                    }
                }
            }
            if(meshCount!=3)throw new InvalidOperationException("Expected the measured player, item and camera body surfaces.");
            PrepareLegacyWalkable(car,layout,Move);
#if B99_TURBINE_TRIAL
            if (layout.Arrangement == (int)WheelArrangementType.s686Turbine)
                foreach (var role in new[] { "[walkable]/[old]/Exterior/cylinder", "[walkable]/[old]/Exterior/cylinder (1)",
                    "[walkable]/[old]/Exterior/area_big_cylinder", "[items]/[old]/Exterior/area_big_cylinder" })
                {
                    var root = BodyLengthLayout.Resolve(car.transform, "[colliders]/" + role);
                    if (root == null) continue;
                    foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                        Plan(collider.transform, () => collider.enabled, value => collider.enabled = value, false, (a, b) => a == b);
                }
#endif
        }

        // Native [walkable]/[old] primitives stay inactive in DV, but ZCouplers (buffer
        // visuals off) enables them and disables the body player mesh. Keep them with
        // the converted body: the whole Cab group slides with the cab; other shapes
        // stretch when axis-aligned across a cut, otherwise move to their mapped centre.
        // Never refuses a conversion. Measured 1 Dec 2026: 59 boxes/capsules, no meshes.
        // Arrangement code (Mallet, Triplex, 4-14-4, articulated) owns these three.
        private static readonly string[] LegacyOwnedElsewhere={"Exterior/cylinder","Exterior/cylinder (1)","Exterior/area_big_cylinder"};
        private void PrepareLegacyWalkable(TrainCar car,BodyLengthLayout layout,Action<Transform,float,string> move)
        {
            var old=BodyLengthLayout.Resolve(car.transform,"[colliders]/[walkable]/[old]");
            if(old==null)return;
            var skipped=new HashSet<Transform>();
            foreach(string path in LegacyOwnedElsewhere){var part=old.Find(path);if(part!=null)skipped.Add(part);}
            bool Skip(Transform t){foreach(var s in skipped)if(t==s||t.IsChildOf(s))return true;return false;}
            float Shift(float z)=>layout.MapZ(z)-z;
            var cab=old.Find("Cab");
            if(cab!=null)
            {
                // Rigid only if every collider in the group maps by the same amount.
                bool rigid=true;
                foreach(var collider in cab.GetComponentsInChildren<Collider>(true))
                {
                    var b=CarBounds(car,collider);
                    if(Mathf.Abs(Shift(b.min.z)-layout.RearShift)>.00001f||Mathf.Abs(Shift(b.max.z)-layout.RearShift)>.00001f){rigid=false;break;}
                }
                if(rigid){if(layout.RearShift!=0f)move(cab,layout.RearShift,null);}
                else cab=null;
            }
            foreach(var collider in old.GetComponentsInChildren<Collider>(true))
            {
                var t=collider.transform;
                if(Skip(t)||(cab!=null&&(t==cab||t.IsChildOf(cab))))continue;
                var toCar=NativeBodyFrame(car,t).worldToLocalMatrix*t.localToWorldMatrix;var fromCar=toCar.inverse;
                if(collider is BoxCollider box)
                {
                    var b=CarBounds(car,box);
                    float rear=Shift(b.min.z),front=Shift(b.max.z);
                    if(Mathf.Abs(rear)<.00001f&&Mathf.Abs(front)<.00001f)continue;
                    var axis=fromCar.MultiplyVector(Vector3.forward*(front-rear));
                    var center=box.center;var size=box.size;
                    if(Mathf.Abs(front-rear)>.00001f&&Mathf.Abs(axis.x)+Mathf.Abs(axis.y)<=.0001f&&size.z+axis.z>.001f)
                    {center+=fromCar.MultiplyVector(Vector3.forward*((front+rear)*.5f));size.z+=axis.z;}
                    else center+=fromCar.MultiplyVector(Vector3.forward*Shift(toCar.MultiplyPoint3x4(box.center).z));
                    Plan(box.transform,()=>box.center,v=>box.center=v,center,BodyLengthRecipe.Near);
                    if(size!=box.size)Plan(box.transform,()=>box.size,v=>box.size=v,size,BodyLengthRecipe.Near);
                }
                else if(collider is CapsuleCollider capsule)
                {
                    var a=Vector3.zero;a[capsule.direction]=1f;
                    var carAxis=toCar.MultiplyVector(a);
                    float half=Mathf.Max(capsule.height*.5f-capsule.radius,0f);
                    float z0=toCar.MultiplyPoint3x4(capsule.center-a*half).z,z1=toCar.MultiplyPoint3x4(capsule.center+a*half).z;
                    float s0=Shift(z0),s1=Shift(z1);
                    if(Mathf.Abs(s0)<.00001f&&Mathf.Abs(s1)<.00001f)continue;
                    var center=capsule.center;float height=capsule.height;
                    if(Mathf.Abs(s1-s0)>.00001f&&Mathf.Abs(carAxis.x)+Mathf.Abs(carAxis.y)<=.0001f&&Mathf.Abs(carAxis.z)>.0001f)
                    {
                        center+=fromCar.MultiplyVector(Vector3.forward*((s0+s1)*.5f));
                        // z1-z0 = 2*half*carAxis.z, so local length changes by (s1-s0)/carAxis.z.
                        height+=(s1-s0)/carAxis.z;
                        if(height<capsule.radius*2f)height=capsule.radius*2f;
                    }
                    else center+=fromCar.MultiplyVector(Vector3.forward*Shift(toCar.MultiplyPoint3x4(capsule.center).z));
                    Plan(capsule.transform,()=>capsule.center,v=>capsule.center=v,center,BodyLengthRecipe.Near);
                    if(Mathf.Abs(height-capsule.height)>.0001f)
                        Plan(capsule.transform,()=>capsule.height,v=>capsule.height=v,height,(x,y)=>Mathf.Abs(x-y)<.0001f);
                }
                else if(collider is SphereCollider sphere)
                {
                    float shift=Shift(toCar.MultiplyPoint3x4(sphere.center).z);
                    if(Mathf.Abs(shift)<.00001f)continue;
                    var center=sphere.center+fromCar.MultiplyVector(Vector3.forward*shift);
                    Plan(sphere.transform,()=>sphere.center,v=>sphere.center=v,center,BodyLengthRecipe.Near);
                }
                // Any other collider type is left as authored rather than refusing.
            }
        }
        private static Bounds CarBounds(TrainCar car,Collider collider)
        {
            var t=collider.transform;var toCar=NativeBodyFrame(car,t).worldToLocalMatrix*t.localToWorldMatrix;
            Vector3 c,e;
            switch(collider)
            {
                case BoxCollider box:c=box.center;e=box.size*.5f;break;
                case CapsuleCollider cap:{c=cap.center;var r=Vector3.one*cap.radius;r[cap.direction]=cap.height*.5f;e=r;break;}
                case SphereCollider sph:c=sph.center;e=Vector3.one*sph.radius;break;
                default:{var w=collider.bounds;var lc=NativeBodyFrame(car,t).InverseTransformPoint(w.center);return new Bounds(lc,Vector3.zero);}
            }
            var bounds=new Bounds(toCar.MultiplyPoint3x4(c),Vector3.zero);
            foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})foreach(int z in new[]{-1,1})
                bounds.Encapsulate(toCar.MultiplyPoint3x4(c+Vector3.Scale(e,new Vector3(x,y,z))));
            return bounds;
        }
        private static IEnumerable<Transform> Ancestors(Transform node,Transform root)
        {for(var t=node;t!=null&&t!=root;t=t.parent)yield return t;}
    }
}
#endif
