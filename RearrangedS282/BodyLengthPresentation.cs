#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;
namespace RearrangedS282
{
    internal sealed class BodyLengthPresentation : MonoBehaviour
    {
        private readonly List<Action> restore=new List<Action>();
        private readonly List<Mesh> owned=new List<Mesh>();
        private int arrangement=-1;
        private bool complete;
        private BodyLengthLayout fitted;
        private readonly HashSet<Transform> addOns=new HashSet<Transform>();
        private readonly HashSet<Collider> addOnColliders=new HashSet<Collider>();
        // Each carried add-on mesh unit: its stock car-space bounds, wide-boiler fit and z shift.
        private readonly List<(Bounds Stock,AddOnFit.Fit Fit,float Shift)> unitFits=new List<(Bounds,AddOnFit.Fit,float)>();
        private static readonly string[] spans={"s282a_body","s282a_running_boards","s282a_frame_left","s282a_frame_right",
            "s282a_frame_box_front","s282a_subframe_left","s282a_subframe_right","s282a_handrail_l","s282a_handrail_r",
            "s282a_sand_dome","s282a_bell","s282a_bell_air_line"};
        internal static BodyLengthPresentation Begin(TrainCar car,BodyLengthLayout layout)
        {
            var owner=car.GetComponent<BodyLengthPresentation>()??car.gameObject.AddComponent<BodyLengthPresentation>();
            owner.Suspend();owner.arrangement=layout.Arrangement;
            try
            {
                var body=car.transform.Find("LocoS282A_Body");
                foreach(int lod in new[]{0,1})
                {
                    var root=body.Find("Static_LOD"+lod)?.Cast<Transform>().FirstOrDefault(t=>t.name.StartsWith("s282a_split_body",StringComparison.Ordinal));
                    if(root==null)throw new InvalidOperationException("Measured split body is unavailable.");
                    foreach(string name in spans)
                    {
                        var filter=root.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(f=>f.name==name);
                        if(filter==null){if(lod==1&&name.Contains("frame"))continue;throw new InvalidOperationException("Missing body span: "+name);}
                        owner.Shape(car,filter,layout,name);
                    }
#if B99_TURBINE_TRIAL
                    if (WheelArrangement.IsFatFellow(layout.Arrangement))
                    {
                        foreach (string name in lod == 0
                            ? new[] { "s282a_pilot_frame", "s282a_pilot_tubes" } : new[] { "s282a_pilot" })
                        {
                            var filter = root.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(f => f.name == name);
                            if (filter == null) throw new InvalidOperationException("Missing Fat Fellow pilot fitting: " + name);
                            owner.Shape(car, filter, layout, name);
                        }
                        const string saddle = "s282a_front_boiler_support";
                        var saddleFilter = root.Find(saddle)?.GetComponent<MeshFilter>();
                        if (saddleFilter == null) throw new InvalidOperationException("Missing Fat Fellow front support: " + saddle);
                        owner.Shape(car, saddleFilter, layout, saddle);
                    }
                    if (layout.Arrangement == (int)WheelArrangementType.s686Turbine)
                    {
                        string name = lod == 0 ? "s282a_pilot_frame" : "s282a_pilot";
                        // LOD0 nests the frame under the pilot (s282a_pilot/s282a_pilot_frame); LOD1 has one
                        // s282a_pilot directly under the split body. Search the split body by name.
                        var filter = root.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(f => f.name == name);
                        if (filter == null) throw new InvalidOperationException("Missing turbine pilot fitting: " + name);
                        owner.Shape(car, filter, layout, name);
                        foreach (string reservoir in new[] { "s282a_air_tank_r", "s282a_air_tank_l" })
                        {
                            var tankFilter = root.Find(reservoir)?.GetComponent<MeshFilter>();
                            if (tankFilter == null) throw new InvalidOperationException("Missing turbine air reservoir: " + reservoir);
                            owner.Shape(car, tankFilter, layout, reservoir);
                        }
                        const string stack = "s282a_stack";
                        var stackFilter = root.Find(stack)?.GetComponent<MeshFilter>();
                        if (stackFilter == null) throw new InvalidOperationException("Missing turbine stack fitting.");
                        owner.Shape(car, stackFilter, layout, stack);
                    }
#endif
                }
                foreach(int lod in new[]{2,3})
                {
#if B99_TURBINE_TRIAL
                    // The trial reuses the corrected native LOD2 silhouette at
                    // the last transition. The fused LOD3 includes stock cylinders.
                    // Articulated presentation uses the split body through its far-cull threshold.
                    if (lod == 3 && (layout.Arrangement == (int)WheelArrangementType.s686Turbine ||
                        WheelArrangement.IsFatFellow(layout.Arrangement))) continue;
#endif
                    string name="s282_locomotive_body_LOD"+lod;
                    var filter=body.Find("Static_LOD"+lod+"/"+name)?.GetComponent<MeshFilter>();
                    if(filter==null)throw new InvalidOperationException("Measured coarse body is unavailable.");
                    owner.Shape(car,filter,layout,name);
                }
                return owner;
            }
            catch{owner.Suspend();throw;}
        }
        private void Shape(TrainCar car,MeshFilter filter,BodyLengthLayout layout,string part)
        {
            var original=filter.sharedMesh;
            var mesh=BodyLengthMesh.Resize(original,car.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix,layout,part);
            if(mesh!=original){owned.Add(mesh);restore.Add(()=>{if(filter!=null)filter.sharedMesh=original;});filter.sharedMesh=mesh;}
        }
        // Number plates: absolute placement; restore to the native anchor, never a captured (possibly raised) pose.
        private void SetPlate(TrainCar car,Transform plate,Vector3 carPoint)
        {
            restore.Add(()=>PlateAnchors.RestoreNative(car!=null?car.transform:null,plate));
            PlateAnchors.Set(car.transform,plate,carPoint);
        }
        private void Move(TrainCar car,Transform part,float delta)
            => Move(car, part, Vector3.forward * delta);

        private void Move(TrainCar car,Transform part,Vector3 delta)
        {
            if(part==null)return;
            var original=part.localPosition;restore.Add(()=>{if(part!=null)part.localPosition=original;});
            part.position+=car.transform.TransformVector(delta);
        }
#if B99_TURBINE_TRIAL
        private void FitFatFellowSmokebox(TrainCar car, Transform level, BodyLengthLayout layout)
        {
            // LMS hides the original door and adds the visible assembly beside
            // the split body. Its housing is a separate child of that assembly.
            var front = level.Cast<Transform>().Single(t =>
                t.name.StartsWith("s282a_split_smokebox_door", StringComparison.Ordinal));
            const string door = "s282a_smokebox_door";
            Shape(car, front.Find(door).GetComponent<MeshFilter>(), layout, door);
            Move(car, front, layout.BodyAdvance);
            Move(car, front.Find("s282a_headlight"), Vector3.up * WideBoilerBarrel.RadialGrowth);
        }
#endif
        internal void Finish(TrainCar car,BodyLengthLayout layout)
        {
            if(arrangement!=layout.Arrangement)throw new InvalidOperationException("Body recipe changed during conversion.");
            foreach(int lod in new[]{0,1})
            {
                var container=car.transform.Find("LocoS282A_Body/Static_LOD"+lod);
                var root=container.Cast<Transform>().First(t=>t.name.StartsWith("s282a_split_body",StringComparison.Ordinal));
                foreach(string name in new[]{"s282a_cab","s282a_dynamo","s282a_dynamo_bracket","s282a_mud_ring","s282a_blowdown"})
                    Move(car,root.Find(name),layout.RearShift);
                Move(car,root.Find("s282a_whistle"),layout.WhistleSectionShift);
#if B99_TURBINE_TRIAL
                if (WheelArrangement.IsFatFellow(layout.Arrangement))
                {
                    // ResetBody has now placed the native fittings. Carry them
                    // forward with the boiler and rear end of the footplate.
                    foreach (string name in new[] { "s282a_steps_l", "s282a_steps_r", "s282a_handrail_f",
                        "s282a_air_pump", "s282a_stack", "s282a_air_tank_l",
                        "s282a_air_tank_r", "s282a_air_pump_input_pipe", "s282a_air_pump_output_pipe",
                        "s282a_air_pump_to_air_tank_l_pipe",
                        "s282a_lubricator", "s282a_lubricator_support" })
                        Move(car, root.Find(name), layout.BodyAdvance);
                    foreach (var part in root.Cast<Transform>().Where(t => t.name.StartsWith("s282a_toolbox", StringComparison.Ordinal)))
                        Move(car, part, layout.BodyAdvance);
                    FitFatFellowSmokebox(car, container, layout);
                }
                if (layout.Arrangement == (int)WheelArrangementType.s686Turbine)
                {
                    Move(car, root.Find("s282a_lubricator"), TurbineBodyFit.LubricatorShift);
                    Move(car, root.Find("s282a_lubricator_support"), TurbineBodyFit.LubricatorShift);
                }
#endif
                Move(car,container.Find(lod==0?"s282_glass":"s282_glass_LOD1"),layout.RearShift);
                // The visible gear-light bulb is a separate renderer from its [cab lights] spotlight
                // (which BodyLengthCab already carries with the cab). Its housing is a small island in
                // the body mesh and takes the full cab shift, so the bulb takes it too, keeping its
                // native spacing from the housing. (Measured on the native Mikado, 24 Nov 2026.)
                Move(car,container.Find(lod==0?"s282_valve_gear_light":"s282_valve_gear_light_LOD1"),layout.RearShift);
                Move(car,container.Find(lod==0?"s282_bell_hammer":"s282_bell_hammer_LOD1"),layout.BellShift);
            }
            foreach(string name in new[]{"Blowdown","DynamoSteam","BlowbackParticles"})
                Move(car,car.transform.Find("LocoS282A_Particles/"+name),layout.RearShift);
            Move(car,car.transform.Find("LocoS282A_Particles/Whistle"),layout.WhistleSectionShift);
            Move(car,car.transform.Find("LocoS282A_Particles/SteamSafetyRelease"),layout.WhistleSectionShift);
#if B99_TURBINE_TRIAL
            if (WheelArrangement.IsFatFellow(layout.Arrangement))
            {
                Move(car, car.transform.Find("LocoS282A_Headlights/FrontSide"),
                    new Vector3(0f, WideBoilerBarrel.RadialGrowth, layout.BodyAdvance));
                Move(car, car.transform.Find("LocoS282A_Particles/SteamSmoke"), layout.BodyAdvance);
                Move(car, car.transform.Find("LocoS282A_Body/Static_LOD0/s282_gauge_lubricator_glass"), layout.BodyAdvance);
                foreach (string name in PlateAnchors.Names)
                {
                    var plate = car.transform.Find(name);
                    if (plate == null) continue;
                    var p = PlateAnchors.Current(car.transform, plate);
                    // The boards hang on the air tanks, which travel with the boiler by BodyAdvance (above);
                    // MapZ is the stretch map and left them on the barrel behind the tanks.
                    SetPlate(car, plate, new Vector3(p.x, p.y, PlateAnchors.NativeZ + layout.BodyAdvance));
                }
            }
            if (layout.Arrangement == (int)WheelArrangementType.s686Turbine)
            {
                Move(car, car.transform.Find("LocoS282A_Body/Static_LOD0/s282_gauge_lubricator_glass"),
                    TurbineBodyFit.LubricatorShift);
                var smoke = car.transform.Find("LocoS282A_Particles/SteamSmoke");
                if (smoke != null)
                {
                    var outlet = smoke.TransformPoint(PacificHudsonAffine.EmitterCentreLocal(smoke));
                    float y = car.transform.InverseTransformPoint(outlet).y;
                    Move(car, smoke, Vector3.up * (TurbineBodyFit.StackPlumeY - y));
                }
                foreach (string name in PlateAnchors.Names)
                {
                    var plate = car.transform.Find(name);
                    if (plate == null) continue;
                    SetPlate(car, plate, TurbineBodyFit.ReservoirPlatePosition(PlateAnchors.Native(PlateAnchors.Side(car.transform, plate))));
                }
            }
#endif
            BodyLengthCab.Refresh(car);
            fitted=layout;CarryAddOns(car);
            foreach(var lod in car.GetComponentsInChildren<LODGroup>(true))lod.RecalculateBounds();
            complete=true;
        }
        // Other mods' body add-ons are modelled at the stock stations. Carry each part
        // rigidly to where the recipe maps its centre, as the number plates are.
        internal static void FitAddOns(TrainCar car)
        {
            var owner=car?.GetComponent<BodyLengthPresentation>();
            if(owner==null||!owner.complete||owner.fitted==null)return;
            owner.CarryAddOns(car);
            foreach(var lod in car.GetComponentsInChildren<LODGroup>(true))lod.RecalculateBounds();
        }
        private void CarryAddOns(TrainCar car)
        {
            addOns.RemoveWhere(t=>t==null);
#if B99_TURBINE_TRIAL
            bool fatFellow=WheelArrangement.IsFatFellow(fitted.Arrangement);
            bool wide=fatFellow||fitted.Arrangement==(int)WheelArrangementType.s686Turbine;
#else
            const bool fatFellow=false,wide=false;
#endif
            foreach(var part in CruzBodyCompatibility.CarriedParts(car).ToArray())
            {
                if(addOns.Contains(part))continue;
                // Inactive renderers report empty bounds at the origin; measure only visible ones.
                if(!part.gameObject.activeInHierarchy)continue;
                if(!(CarBounds(car,part) is Bounds bounds))continue;
                addOns.Add(part);
                float unitShift=fitted.MapZ(bounds.center.z)-bounds.center.z;
                Move(car,part,unitShift);
                var fit=AddOnFit.Classify(bounds.min.x,bounds.min.y,bounds.min.z,bounds.max.x,bounds.max.y,bounds.max.z,wide,fatFellow);
                unitFits.Add((bounds,fit,unitShift));
                switch(fit.Kind)
                {
                    case AddOnFit.Kind.Lift:Move(car,part,new Vector3(0f,fit.Y,0f));ScaleAddOn(car,part,Vector3.zero,new Vector3(fit.Scale,1f,1f));break;
                    case AddOnFit.Kind.Radial:Move(car,part,new Vector3(fit.X,fit.Y,0f));break;
                    case AddOnFit.Kind.SpreadX:ScaleAddOn(car,part,new Vector3(0f,0f,0f),new Vector3(fit.Scale,1f,1f));break;
                    case AddOnFit.Kind.ScaleAboutAxis:ScaleAddOn(car,part,new Vector3(0f,AddOnFit.AxisY,0f),new Vector3(fit.Scale,fit.Scale,fit.Scale));break;
                }
            }
            addOnColliders.RemoveWhere(c=>c==null);
            var carried=CruzBodyCompatibility.CarriedColliders(car).Where(c=>c!=null&&addOnColliders.Add(c)).ToArray();
            foreach(var collider in carried)if(!(collider is MeshCollider))CarryPrimitive(car,collider,wide,fatFellow);
            // Loco Tweaks 1.2.2 puts several MeshColliders on one transform (pilot and two step meshes,
            // both firebox shapes). Such a transform moves once, by the bounds of all its meshes, when
            // every collider on and under it is a MeshCollider; otherwise its meshes stay as authored.
            foreach(var t in carried.OfType<MeshCollider>().Select(m=>m.transform).Distinct())
            {
                var all=t.GetComponentsInChildren<Collider>(true);
                if(all.Any(c=>!(c is MeshCollider)||c.transform!=t))continue;
                var frame=Frame(car,t);Bounds? bounds=null;
                foreach(MeshCollider mesh in all)
                    if(mesh.sharedMesh!=null)bounds=Encapsulate(bounds,LocalBounds(frame,t,mesh.sharedMesh.bounds.center,mesh.sharedMesh.bounds.extents));
                if(!(bounds is Bounds b))continue;
                var world=CarryDelta(frame,b,wide,fatFellow);if(world==null)continue;
                var o=t.localPosition;restore.Add(()=>{if(t!=null)t.localPosition=o;});t.position+=world.Value;
            }
        }
        private static Transform Frame(TrainCar car,Transform t)=>car.interior!=null&&t.IsChildOf(car.interior)?car.interior:car.transform;
        private static Bounds LocalBounds(Transform frame,Transform t,Vector3 c,Vector3 e)
        {
            var toFrame=frame.worldToLocalMatrix*t.localToWorldMatrix;
            var bounds=new Bounds(toFrame.MultiplyPoint3x4(c),Vector3.zero);
            for(int i=0;i<8;i++)
                bounds.Encapsulate(toFrame.MultiplyPoint3x4(c+Vector3.Scale(e,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
            return bounds;
        }
        private static Bounds Encapsulate(Bounds? a,Bounds b){if(a is Bounds x){x.Encapsulate(b);return x;}return b;}
        // Primitive add-on colliders move by their centre (their transform may hold others). Sizes are kept.
        private void CarryPrimitive(TrainCar car,Collider collider,bool wide,bool fatFellow)
        {
            var t=collider.transform;var frame=Frame(car,t);
            Vector3 c,e;
            switch(collider)
            {
                case BoxCollider box:c=box.center;e=box.size*.5f;break;
                case CapsuleCollider cap:{c=cap.center;var r=Vector3.one*cap.radius;r[cap.direction]=Mathf.Max(cap.height*.5f,cap.radius);e=r;break;}
                case SphereCollider sph:c=sph.center;e=Vector3.one*sph.radius;break;
                default:return;
            }
            var world=CarryDelta(frame,LocalBounds(frame,t,c,e),wide,fatFellow);
            if(world==null)return;
            var local=t.InverseTransformVector(world.Value);
            switch(collider)
            {
                case BoxCollider box:{var o=box.center;restore.Add(()=>{if(box!=null)box.center=o;});box.center=o+local;break;}
                case CapsuleCollider cap:{var o=cap.center;restore.Add(()=>{if(cap!=null)cap.center=o;});cap.center=o+local;break;}
                case SphereCollider sph:{var o=sph.center;restore.Add(()=>{if(sph!=null)sph.center=o;});sph.center=o+local;break;}
            }
        }
        // An add-on collider goes where its part goes. The carried mesh unit whose stock bounds hold the
        // collider's centre (the smallest, if several) gives its z shift and wide-boiler fit, so a deflector
        // foot box spreads with its plate. With no such unit (mesh hidden or absent) its own centre maps
        // by MapZ and its own bounds are classified. Returns the world move, or null for none.
        private Vector3? CarryDelta(Transform frame,Bounds bounds,bool wide,bool fatFellow)
        {
            AddOnFit.Fit fit;float dz;
            int unit=-1;float volume=float.MaxValue;
            for(int i=0;i<unitFits.Count;i++)
            {
                var b=unitFits[i].Stock;b.Expand(.1f);float v=b.size.x*b.size.y*b.size.z;
                if(b.Contains(bounds.center)&&v<volume){unit=i;volume=v;}
            }
            if(unit>=0){fit=unitFits[unit].Fit;dz=unitFits[unit].Shift;}
            else
            {
                fit=AddOnFit.ClassifyCollider(bounds.min.x,bounds.min.y,bounds.min.z,bounds.max.x,bounds.max.y,bounds.max.z,wide,fatFellow);
                dz=fitted.MapZ(bounds.center.z)-bounds.center.z;
            }
            AddOnFit.PointOffset(fit,bounds.center.x,bounds.center.y,out float dx,out float dy);
            var delta=new Vector3(dx,dy,dz);
            if(delta.sqrMagnitude<1e-10f)return null;
            return frame.TransformVector(delta);
        }
        // Car-space bounds of a part's enabled mesh renderers, from their meshes (not world AABBs).
        private static Bounds? CarBounds(TrainCar car,Transform part)
        {
            Bounds? result=null;
            foreach(var renderer in part.GetComponentsInChildren<Renderer>())
            {
                if(!renderer.enabled)continue;
                var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;
                var local=mesh!=null?mesh.bounds:new Bounds(renderer.transform.InverseTransformPoint(renderer.bounds.center),Vector3.zero);
                var toCar=car.transform.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {
                    var corner=toCar.MultiplyPoint3x4(local.center+Vector3.Scale(local.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    if(result is Bounds b){b.Encapsulate(corner);result=b;}else result=new Bounds(corner,Vector3.zero);
                }
            }
            return result;
        }
        // Scale a carried part about a car-space pivot line (x = 0, y = pivot.y; z is kept). The scale is in
        // car axes; a part whose local axes are not aligned with the car's (beyond a turn about x) keeps its size.
        private void ScaleAddOn(TrainCar car,Transform part,Vector3 pivot,Vector3 carScale)
        {
            var originalScale=part.localScale;var originalPosition=part.localPosition;
            restore.Add(()=>{if(part!=null){part.localScale=originalScale;part.localPosition=originalPosition;}});
            var p=car.transform.InverseTransformPoint(part.position);
            var q=new Vector3(pivot.x+(p.x-pivot.x)*carScale.x,pivot.y+(p.y-pivot.y)*carScale.y,p.z);
            var right=car.transform.InverseTransformDirection(part.right);
            var local=part.localScale;
            if(Mathf.Abs(right.x)>.99f)
            {
                // Local x is car x; the other two local axes span car y/z (Blender's -90 degree turn about x).
                var up=car.transform.InverseTransformDirection(part.up);
                float yScale=Mathf.Abs(up.y)>Mathf.Abs(up.z)?carScale.y:carScale.z;
                float zScale=Mathf.Abs(up.y)>Mathf.Abs(up.z)?carScale.z:carScale.y;
                part.localScale=new Vector3(local.x*carScale.x,local.y*yScale,local.z*zScale);
                part.position=car.transform.TransformPoint(q);
            }
        }
        internal static void RequireComplete(TrainCar car,int id)
        {var owner=car.GetComponent<BodyLengthPresentation>();if(owner==null||!owner.complete||owner.arrangement!=id)throw new InvalidOperationException("Body presentation did not finish.");}
        internal static void Suspend(TrainCar car)=>car?.GetComponent<BodyLengthPresentation>()?.Suspend();
        internal static void RefreshGadgetContacts(TrainCar car)
        {
            BodyLengthNativePlacement.Refresh(car);
            var placement=car?.GetComponent<LocoMeshSplitter.MeshLoaders.LMSCustomizationPlacementMeshes>();
            if(placement==null)return;
            placement.ReloadAllGadgetMeshes();
            placement.ReloadAllGadgetMeshTransforms();
        }
        private void Suspend()=>RestorePresentation(true);
        private void RestorePresentation(bool refreshContacts)
        {
            for(int i=restore.Count-1;i>=0;i--)restore[i]();restore.Clear();addOns.Clear();addOnColliders.Clear();unitFits.Clear();fitted=null;
            // LMS borrows the visible filters' meshes. Rebind those contacts
            // to restored sources before releasing any generated mesh.
            if(refreshContacts&&owned.Count>0)RefreshGadgetContacts(GetComponent<TrainCar>());
            foreach(var mesh in owned)if(mesh!=null)Object.Destroy(mesh);owned.Clear();arrangement=-1;complete=false;
        }
        // Native/LMS gadget colliders can already be destroyed during car teardown.
        // Rebinding is needed for a live conversion, never for the retiring car.
        private void OnDestroy(){RestorePresentation(false);}
    }
}
#endif
