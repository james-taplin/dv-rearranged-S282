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
                            var filter = root.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == name);
                            owner.Shape(car, filter, layout, name);
                        }
                        const string saddle = "s282a_front_boiler_support";
                        owner.Shape(car, root.Find(saddle).GetComponent<MeshFilter>(), layout, saddle);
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
                foreach (string name in new[] { "[car plate anchor1]", "[car plate anchor2]" })
                {
                    var plate = car.transform.Find(name);
                    if (plate == null) continue;
                    float z = car.transform.InverseTransformPoint(plate.position).z;
                    Move(car, plate, layout.MapZ(z) - z);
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
                foreach (string name in new[] { "[car plate anchor1]", "[car plate anchor2]" })
                {
                    var plate = car.transform.Find(name);
                    if (plate == null) continue;
                    var native = car.transform.InverseTransformPoint(plate.position);
                    if (native.x != 0f)
                        Move(car, plate, TurbineBodyFit.ReservoirPlatePosition(native) - native);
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
            foreach(var part in CruzBodyCompatibility.CarriedParts(car).ToArray())
            {
                if(addOns.Contains(part))continue;
                // Inactive renderers report empty bounds at the origin; measure only visible ones.
                var renderers=part.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
                if(renderers.Length==0)continue;
                var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                float z=car.transform.InverseTransformPoint(bounds.center).z;
                addOns.Add(part);Move(car,part,fitted.MapZ(z)-z);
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
            for(int i=restore.Count-1;i>=0;i--)restore[i]();restore.Clear();addOns.Clear();fitted=null;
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
