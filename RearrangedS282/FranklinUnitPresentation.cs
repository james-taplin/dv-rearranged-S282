#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Util;
using UnityEngine;
using UnityEngine.Animations;
using Object=UnityEngine.Object;

namespace RearrangedS282
{
    // Visible gear only: the native per-engine animator remains the clock.
    // The wheel-driven slider is evaluated after animation/retarget LateUpdate.
    [DefaultExecutionOrder(32000)]
    internal sealed class FranklinUnitPresentation:MonoBehaviour,IDisposable
    {
        private struct FilterState { internal MeshFilter Filter; internal Mesh Mesh; }
        private struct SourceState { internal PositionConstraint Constraint; internal ConstraintSource Source; }
        private struct LodState { internal LODGroup Group; internal LOD[] Lods; internal Vector3 Centre; internal float Size; }
        private readonly List<FilterState> filters=new List<FilterState>();
        private readonly List<SourceState> sources=new List<SourceState>();
        private readonly List<LodState> lods=new List<LodState>();
        private readonly List<GameObject> objects=new List<GameObject>();
        private readonly List<Mesh> meshes=new List<Mesh>();
        private Action<IEnumerable<Renderer>> retire;
        private Transform drive,wheel2,marker2,crosshead,crossVisible,rodRoot,rodOil,crossOil;
        private PositionConstraint couplingConstraint;
        private PositionSyncConsumer rodConsumer,crossConsumer;
        private Vector3 rodOilLocal,crossOilLocal,crossheadLocalBeforeUpdate,crossheadLocalAfterUpdate,far;
        private float length,rodX;
        private bool initialized,disposed,hasCrossheadPose;

        internal static IDisposable Bind(Transform drive,int id,bool front,Transform lodRoot,Action<IEnumerable<Renderer>> retire)
        {
            var unit=drive.gameObject.AddComponent<FranklinUnitPresentation>();unit.enabled=false;
            try{unit.Initialize(drive,id,front,lodRoot,retire);unit.enabled=true;return unit;}
            catch{unit.Dispose();throw;}
        }

        private Transform Part(Transform parent,string path)
        {
            var found=parent.Find(path);if(found==null)throw new InvalidOperationException("Missing Franklin presentation part: "+path);return found;
        }
        private Transform Make(Transform parent,string name)
        {
            var go=new GameObject(name);objects.Add(go);go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);return go.transform;
        }
        private Mesh Own(Mesh mesh){meshes.Add(mesh);return mesh;}
        private MeshRenderer Show(Transform parent,string name,Mesh mesh,MeshRenderer materialSource)
        {
            // The generated meshes use 0..1 UVs, but the native rod material is
            // an atlas. Sample a small patch inside the broad native rod face
            // (measured from s282_mech_push_rod_to_connect.obj), not the atlas.
            var uv=mesh.uv;
            for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(.775f+uv[i].x*.010f,.8374f+uv[i].y*.0006f);
            mesh.uv=uv;mesh.RecalculateTangents();
            var t=Make(parent,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=Own(mesh);var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=materialSource.sharedMaterial;r.shadowCastingMode=materialSource.shadowCastingMode;r.receiveShadows=materialSource.receiveShadows;
            r.lightProbeUsage=materialSource.lightProbeUsage;r.reflectionProbeUsage=materialSource.reflectionProbeUsage;return r;
        }
        private void Hide(MeshFilter filter)
        {
            if(filter==null||filter.sharedMesh==null||filters.Any(x=>x.Filter==filter))return;
            filters.Add(new FilterState{Filter=filter,Mesh=filter.sharedMesh});filter.sharedMesh=null;
        }
        private void Initialize(Transform root,int id,bool front,Transform lodRoot,Action<IEnumerable<Renderer>> retirement)
        {
            drive=root;retire=retirement;wheel2=Part(root,"s282_wheels_driving_2");var coupling=Part(root,"s282_mech_wheels_connect");
            var main=Part(coupling,"s282_mech_push_rod_to_connect");crosshead=Part(root,"s282_mech_push_rod");
            var retarget=root.GetComponent<DriveRetarget>();crossVisible=retarget!=null?retarget.PresentedTransform(crosshead):crosshead;
            var mainVisible=retarget!=null?retarget.PresentedTransform(main):main;
            var mainRenderer=mainVisible.GetComponent<MeshRenderer>();var crossRenderer=crossVisible.GetComponent<MeshRenderer>();
            var wheelRenderer=wheel2.GetComponent<MeshRenderer>();
            if(mainRenderer==null||crossRenderer==null||wheelRenderer==null)throw new InvalidOperationException("Franklin presentation renderers are missing.");
            var crossFilter=crossVisible.GetComponent<MeshFilter>();if(crossFilter==null||crossFilter.sharedMesh==null)throw new InvalidOperationException("Franklin visible crosshead mesh is missing.");
            crossOil=Part(crosshead,"Oiling1");rodOil=Part(main,"Oiling2");crossOilLocal=crossOil.localPosition;rodOilLocal=rodOil.localPosition;
            length=(id==32&&front?1.675f:1.6f)+(retarget!=null?retarget.CrossheadShift:0f);
            far=Quaternion.Euler(15,0,0)*Vector3.forward*length;
            // Measured drive-local main-bearing plane, shared by the standard
            // and 4444 native Franklin units. Never capture the coupling's
            // previous animated X pose during an arrangement switch.
            rodX=1.077f;
            marker2=Make(wheel2,"[Franklin wheel pin datum 2]");marker2.localPosition=new Vector3(0,-.335355f,.000977f);

            // Match the two coupling-rod bearing centres to the actual wheelbase
            // without scaling the bearing shapes. Single-driver layouts have no rod.
            var side=coupling.Find("[Rearranged two-axle rod]");var wheel1=root.Find("s282_wheels_driving_1");
            if(side!=null&&side.gameObject.activeInHierarchy&&wheel1!=null&&wheel1.gameObject.activeInHierarchy)
            {
                var sideFilter=side.GetComponent<MeshFilter>();if(sideFilter==null||sideFilter.sharedMesh==null||!sideFilter.sharedMesh.isReadable)
                    throw new InvalidOperationException("Franklin coupling rod geometry is not readable.");
                var original=sideFilter.sharedMesh;var adjusted=Own(Object.Instantiate(original));
                float wheelbase=root.InverseTransformPoint(wheel1.position).z-root.InverseTransformPoint(wheel2.position).z;
                adjusted.vertices=RodRemesher.Remesh(adjusted.vertices,new[]{.0004199226f,1.69832516f},new[]{0f,wheelbase});adjusted.RecalculateBounds();
                filters.Add(new FilterState{Filter=sideFilter,Mesh=original});sideFilter.sharedMesh=adjusted;
            }
            for(int number=1;number<=2;number++)
            {
                var pin=root.Find("[Rearranged native driver pin] wheel "+number);var wheel=root.Find("s282_wheels_driving_"+number);
                if(pin==null||wheel==null||!wheel.gameObject.activeInHierarchy)continue;
                var constraint=pin.GetComponent<PositionConstraint>();if(constraint==null||constraint.sourceCount!=1)throw new InvalidOperationException("Franklin pin constraint missing.");
                var target=number==2?marker2:Make(wheel,"[Franklin wheel pin datum 1]");if(number==1)target.localPosition=new Vector3(0,-.335355f,.000977f);
                sources.Add(new SourceState{Constraint=constraint,Source=constraint.GetSource(0)});
                constraint.SetSource(0,new ConstraintSource{sourceTransform=target,weight=1});
            }
            couplingConstraint=coupling.gameObject.AddComponent<PositionConstraint>();couplingConstraint.translationAtRest=coupling.localPosition;
            couplingConstraint.translationAxis=Axis.Y|Axis.Z;couplingConstraint.AddSource(new ConstraintSource{sourceTransform=marker2,weight=1});
            couplingConstraint.weight=1;couplingConstraint.locked=true;couplingConstraint.constraintActive=true;

            var oldMainRenderers=main.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.GetComponent<MeshFilter>()!=null).ToArray();
            foreach(var filter in main.GetComponentsInChildren<MeshFilter>(true))Hide(filter);
            rodRoot=Make(root,"[Franklin main rod root]");var rod=Show(rodRoot,"[Franklin connecting rod]",FranklinRodMesh.Create(far),mainRenderer);
            var crank=Show(wheel2,"[Franklin crank]",FranklinGearMesh.Crank(),mainRenderer);
            var shaft=Show(wheel2,"[Franklin gearbox input shaft]",FranklinGearMesh.Cylinder("Franklin input shaft",new Vector3(0,.000048948f,.000427368f),.025f,.025f,1.1451f,1.177f),mainRenderer);
            var sleeve=Show(wheel2,"[Franklin crank sleeve]",FranklinGearMesh.Sleeve(),mainRenderer);
            // Measured candidate boss is a visual design datum, not a historical
            // assertion. Counter-scale the pin for the 4444 crosshead's Z scale.
            var centre=new Vector3(0,.00134148472f,-.921370745f);
            float sy=root.InverseTransformVector(crossVisible.TransformVector(Vector3.up)).magnitude;
            float sz=root.InverseTransformVector(crossVisible.TransformVector(Vector3.forward)).magnitude;
            if(sy<.01f||sz<.01f)throw new InvalidOperationException("Franklin crosshead scale is invalid.");
            var small=Show(crossVisible,"[Franklin crosshead bearing pin]",FranklinGearMesh.Cylinder("Franklin crosshead bearing pin",centre,.025f/sy,.025f/sz,.049f,.087f),mainRenderer);
            var franklin=root.Find(id==32&&front?"franklin_type_b_4444(Clone)":"franklin_type_b(Clone)");
            var box=Part(franklin,"transmission_box/default");var boxFilter=box.GetComponent<MeshFilter>();var boxRenderer=box.GetComponent<MeshRenderer>();
            if(boxFilter==null||boxFilter.sharedMesh==null||boxRenderer==null)throw new InvalidOperationException("Franklin gearbox cover missing.");
            var bounds=boxFilter.sharedMesh.bounds;float face=float.PositiveInfinity;
            for(int i=0;i<8;i++){var p=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,(i&2)==0?bounds.min.y:bounds.max.y,(i&4)==0?bounds.min.z:bounds.max.z);face=Mathf.Min(face,root.InverseTransformPoint(box.TransformPoint(p)).x);}
            var axis=root.InverseTransformPoint(wheel2.position);var collarMesh=FranklinGearMesh.Collar(axis,face-.011f,face);
            var toBox=box.worldToLocalMatrix*root.localToWorldMatrix;var verts=collarMesh.vertices;var norms=collarMesh.normals;var normalMap=toBox.inverse.transpose;
            for(int i=0;i<verts.Length;i++){verts[i]=toBox.MultiplyPoint3x4(verts[i]);norms[i]=normalMap.MultiplyVector(norms[i]).normalized;}
            collarMesh.vertices=verts;collarMesh.normals=norms;collarMesh.RecalculateTangents();collarMesh.RecalculateBounds();
            var collar=Show(box,"[Franklin gearbox bearing collar]",collarMesh,mainRenderer);
            BindLods(lodRoot,oldMainRenderers,rod,wheelRenderer,new[]{crank,shaft,sleeve},crossRenderer,small,boxRenderer,collar);
            initialized=true;
        }

        private void BindLods(Transform root,Renderer[] oldMain,Renderer rod,Renderer wheel,Renderer[] gear,Renderer cross,Renderer pin,Renderer box,Renderer collar)
        {
            if(root==null)return;
            foreach(var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                var original=group.GetLODs();bool changed=false;
                var updated=original.Select(l=>{var list=new List<Renderer>();foreach(var item in l.renderers){
                    if(item!=null&&oldMain.Contains(item)){if(!list.Contains(rod))list.Add(rod);changed=true;continue;}
                    list.Add(item);if(item==wheel){list.AddRange(gear);changed=true;}if(item==cross){list.Add(pin);changed=true;}if(item==box){list.Add(collar);changed=true;}}
                    return new LOD(l.screenRelativeTransitionHeight,list.Where(r=>r!=null).Distinct().ToArray()){fadeTransitionWidth=l.fadeTransitionWidth};}).ToArray();
                if(!changed)continue;
                var state=new LodState{Group=group,Lods=original,Centre=group.localReferencePoint,Size=group.size};lods.Add(state);
                group.SetLODs(updated);group.RecalculateBounds();
                // Keep the original animation envelope as well as the new
                // bind-pose bounds; never shrink a moving LOD to a single pose.
                var oldHalf=Vector3.one*(state.Size*.5f);var newHalf=Vector3.one*(group.size*.5f);
                var min=Vector3.Min(state.Centre-oldHalf,group.localReferencePoint-newHalf);
                var max=Vector3.Max(state.Centre+oldHalf,group.localReferencePoint+newHalf);
                var size=max-min;group.localReferencePoint=(min+max)*.5f;group.size=Mathf.Max(size.x,Mathf.Max(size.y,size.z))+.02f;
            }
        }
        internal static void BindOil(Transform provider,PositionSyncConsumer consumer)
        {
            for(var current=provider;current!=null;current=current.parent)
                foreach(var unit in current.GetComponents<FranklinUnitPresentation>())
                    if(unit!=null&&unit.initialized&&!unit.disposed)unit.BindOilCup(provider,consumer);
        }
        internal void BindOilCup(Transform provider,PositionSyncConsumer consumer)
        {
            if(provider==crossOil)crossConsumer=consumer;else if(provider==rodOil)rodConsumer=consumer;
        }
        private void LateUpdate()
        {
            if(!initialized||disposed||drive==null||marker2==null||crossVisible==null)return;
            // If the Animator did not write this bone since our previous
            // update (for example while culled), avoid capturing our own
            // corrected position as the native pose for disposal.
            if(hasCrossheadPose&&(crosshead.localPosition-crossheadLocalAfterUpdate).sqrMagnitude<1e-12f)
                crosshead.localPosition=crossheadLocalBeforeUpdate;
            var near=drive.InverseTransformPoint(marker2.position);
            var boss=drive.InverseTransformPoint(crossVisible.TransformPoint(new Vector3(-.005242169f,.00134148472f,-.921370745f)));
            float dy=boss.y-near.y,square=length*length-dy*dy;if(square<=0)return;
            float z=near.z+Mathf.Sqrt(square);crossheadLocalBeforeUpdate=crosshead.localPosition;hasCrossheadPose=true;
            crosshead.position+=drive.TransformVector(0,0,z-boss.z);
            crossheadLocalAfterUpdate=crosshead.localPosition;
            rodRoot.localPosition=new Vector3(rodX,near.y,near.z);
            rodRoot.localRotation=Quaternion.AngleAxis(Mathf.Atan2(-dy,z-near.z)*Mathf.Rad2Deg-15f,Vector3.right);
            rodOil.position=rodRoot.TransformPoint(Quaternion.Euler(15,0,0)*rodOilLocal);
            if(crossConsumer!=null)crossConsumer.Sync();if(rodConsumer!=null)rodConsumer.Sync();
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;enabled=false;
            retire?.Invoke(objects.Where(o=>o!=null).SelectMany(o=>o.GetComponentsInChildren<Renderer>(true)).Distinct().ToArray());
            foreach(var state in lods)if(state.Group!=null){state.Group.SetLODs(state.Lods);state.Group.localReferencePoint=state.Centre;state.Group.size=state.Size;}
            foreach(var state in sources)if(state.Constraint!=null&&state.Constraint.sourceCount>0)state.Constraint.SetSource(0,state.Source);
            // Unity permits only one PositionConstraint on this object. Remove
            // the lease synchronously so same-frame arrangement rebind can add
            // its replacement (as DriveRetarget.Unbind already does).
            if(couplingConstraint!=null){couplingConstraint.constraintActive=false;Object.DestroyImmediate(couplingConstraint);}
            foreach(var state in filters)if(state.Filter!=null)state.Filter.sharedMesh=state.Mesh;
            if(crosshead!=null&&hasCrossheadPose)crosshead.localPosition=crossheadLocalBeforeUpdate;
            if(crossOil!=null)crossOil.localPosition=crossOilLocal;if(rodOil!=null)rodOil.localPosition=rodOilLocal;
            foreach(var go in objects)if(go!=null){go.SetActive(false);Object.Destroy(go);}foreach(var mesh in meshes)if(mesh!=null)Object.Destroy(mesh);
            objects.Clear();meshes.Clear();lods.Clear();sources.Clear();filters.Clear();Object.Destroy(this);
        }
        private void OnDestroy(){Dispose();}
#if B99_DIAGNOSTICS || B99_STRUCTURAL_DIAGNOSTICS
        // Expose the owned presentation itself, not the intentionally hidden
        // animated source or an unrelated object with a similar name.
        internal Transform DiagnosticMainRod => initialized && !disposed && rodRoot != null
            ? rodRoot.Find("[Franklin connecting rod]") : null;
#endif
    }
}
#endif
