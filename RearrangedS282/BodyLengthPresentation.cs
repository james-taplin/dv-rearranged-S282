#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;
namespace RearrangedS282
{
    internal sealed partial class BodyLengthPresentation : MonoBehaviour
    {
        private readonly List<Action> restore=new List<Action>();
        private readonly List<Mesh> owned=new List<Mesh>();
        private int arrangement=-1;
        private bool complete;
        private BodyLengthLayout fitted;
        private readonly HashSet<Transform> addOns=new HashSet<Transform>();
        private readonly HashSet<Collider> addOnColliders=new HashSet<Collider>();
        // Each carried add-on mesh unit: its stock car-space bounds, wide-boiler fit and z shift.
        private readonly List<(Component Owner,Transform Part,Bounds Stock,AddOnFit.Fit Fit,float Shift)> unitFits=new List<(Component,Transform,Bounds,AddOnFit.Fit,float)>();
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
                    if (WheelArrangement.IsFatFellow(layout.Arrangement) || WheelArrangement.UsesArticulatedGirder(layout.Arrangement))
                    {
                        // Leading trucks keep their native deck, steps and handrails.
                        // The Fat Fellow's pilot moves forward, so its tubes are fitted too.
                        string[] pilot = lod == 1 ? new[] { "s282a_pilot" } :
                            !WheelArrangement.IsFatFellow(layout.Arrangement) ? new[] { "s282a_pilot_frame" } :
                            new[] { "s282a_pilot_frame", "s282a_pilot_tubes" };
                        foreach (string name in pilot)
                        {
                            var filter = root.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(f => f.name == name);
                            if (filter == null) throw new InvalidOperationException("Missing articulated pilot fitting: " + name);
                            owner.Shape(car, filter, layout, name);
                        }
                        const string saddle = "s282a_front_boiler_support";
                        var saddleFilter = root.Find(saddle)?.GetComponent<MeshFilter>();
                        if (saddleFilter == null) throw new InvalidOperationException("Missing articulated front support: " + saddle);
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
                    if(lod==0)owner.CoverUnderCab(car,root,layout);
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
        // Back the openings from inside the native cradle webs (x ±.54). These
        // stations are behind the first stretch cut, so the same profile can
        // follow the cab on both shortened and lengthened bodies.
        private const float CoverHalfWidth = .20f;
        private static readonly Vector2[] CoverProfile =
        {
            new Vector2(1.29f, 1.43f), new Vector2(.27f, 1.43f),
            new Vector2(.36f, 1.10f), new Vector2(.88f, .72f), new Vector2(1.24f, .72f)
        };
#if B99_ALL_STANDARD
        // James, 31 Dec 2026: on the 2-6-4 and 2-6-4T the open sides between the ashpan's sloping back plate
        // and the cradle webs showed the inner firebox. The recessed filler stands inside that firebox and
        // cannot close them, so these two get the missing side sheets, lapping 12 mm over the back plate's edge.
        // Points are (x, y, native z): the back plate's edge, then the rear edge of the web.
        private static IEnumerable<Vector3[]> AshpanSides(BodyLengthLayout layout)
        {
            bool raised=layout.Arrangement==(int)WheelArrangementType.s264T;
            foreach(float side in new[]{-1f,1f})
            {
                Vector3 P(float x,float y,float z)=>new Vector3(side*x,raised?TankFirebox.PanY(y):y,z+layout.RearShift);
                yield return new[]{P(.440f,1.26f,.845f),P(.434f,1.281f,.232f),P(.434f,.741f,.832f),P(.434f,.446f,1.157f),P(.440f,.446f,1.175f),P(.440f,1.23f,.845f)};
                yield return new[]{P(.434f,1.281f,.232f),P(.440f,1.26f,.845f),P(.535f,1.55f,.845f),P(.535f,1.55f,.232f)};
                yield return new[]{P(.535f,1.55f,.232f),P(.535f,1.55f,.845f),P(.541f,2.08f,.845f),P(.541f,2.08f,.232f)};
            }
        }
#endif
        private void CoverUnderCab(TrainCar car,Transform root,BodyLengthLayout layout)
        {
            if(layout.Delta==0f)return;
#if B99_STIRLING_SINGLE
            if(StirlingContactGeometry.Applies(layout))return;
#endif
#if B99_TURBINE_TRIAL
            if(layout.Arrangement==(int)WheelArrangementType.s686Turbine)return;
#endif
            var bodyFilter=root.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>f.name=="s282a_body");
            var renderer=bodyFilter!=null?bodyFilter.GetComponent<MeshRenderer>():null;
            var mesh=bodyFilter!=null?bodyFilter.sharedMesh:null;
            if(renderer==null||mesh==null||!mesh.isReadable){Main.Logger?.Warning("Under-cab cover skipped: no readable split body.");return;}
            // UV of the body vertex nearest a point on the cradle's side web (stock x .54, y 1.0, z 1.5).
            var toCar=BodyLengthRecipe.RelativePose(car.transform,bodyFilter.transform);
            var probe=new Vector3(.54f,1.0f,1.5f+layout.RearShift);
            var vertices=mesh.vertices;var uvs=mesh.uv;
            if(uvs.Length!=vertices.Length){Main.Logger?.Warning("Under-cab cover skipped: split body has no UVs.");return;}
            int best=0;float bestD=float.MaxValue;
            for(int i=0;i<vertices.Length;i++){float d=(toCar.MultiplyPoint3x4(vertices[i])-probe).sqrMagnitude;if(d<bestD){bestD=d;best=i;}}
            var uv=uvs[best];
            var go=new GameObject("Rearranged under-cab cover");
            go.transform.SetParent(root,false);
            var toLocal=root.worldToLocalMatrix*car.transform.localToWorldMatrix;
            // The convex side profile extruded across the webs. Each face has its own vertices (flat normals);
            // every triangle is wound outward from the prism's centre in car space, then mapped to the root.
            var v=new List<Vector3>();var t=new List<int>();
            bool mirrored=toLocal.determinant<0f;
#if B99_ALL_STANDARD
            if(layout.Arrangement==(int)WheelArrangementType.s264||layout.Arrangement==(int)WheelArrangementType.s264T)
            {
                foreach(var sheet in AshpanSides(layout))
                {
                    int b=v.Count;foreach(var c in sheet)v.Add(toLocal.MultiplyPoint3x4(c));
                    for(int k=1;k<sheet.Length-1;k++)
                    {
                        bool facesOut=Vector3.Cross(sheet[k]-sheet[0],sheet[k+1]-sheet[0]).x*sheet[0].x>0f;
                        if(facesOut!=mirrored)t.AddRange(new[]{b,b+k,b+k+1});else t.AddRange(new[]{b,b+k+1,b+k});
                    }
                }
            }
            else
#endif
            {
            int n=CoverProfile.Length;
            Vector3 P(int i,float x)=>new Vector3(x,CoverProfile[i].y,CoverProfile[i].x+layout.RearShift);
            var faces=new List<Vector3[]>();
            var left=new Vector3[n];var right=new Vector3[n];
            for(int i=0;i<n;i++){left[i]=P(i,-CoverHalfWidth);right[i]=P(i,CoverHalfWidth);}
            faces.Add(left);faces.Add(right);
            for(int i=0;i<n;i++){int j=(i+1)%n;faces.Add(new[]{left[i],left[j],right[j],right[i]});}
            var centre=Vector3.zero;foreach(var p in left)centre+=p;centre/=n;centre.x=0f;
            foreach(var f in faces)
            {
                int b=v.Count;foreach(var c in f)v.Add(toLocal.MultiplyPoint3x4(c));
                for(int k=1;k<f.Length-1;k++)
                {
                    // As the old box: a triangle faces out when (b-a)x(c-a) points away from the centre.
                    bool facesOut=Vector3.Dot(Vector3.Cross(f[k]-f[0],f[k+1]-f[0]),f[0]-centre)>0f;
                    if(facesOut!=mirrored)t.AddRange(new[]{b,b+k,b+k+1});else t.AddRange(new[]{b,b+k+1,b+k});
                }
            }
            }
            var cover=new Mesh{name="Rearranged under-cab cover"};
            cover.SetVertices(v);cover.SetTriangles(t,0);cover.SetUVs(0,Enumerable.Repeat(uv,v.Count).ToList());
            cover.RecalculateNormals();cover.RecalculateTangents();cover.RecalculateBounds();
            owned.Add(cover);
            go.AddComponent<MeshFilter>().sharedMesh=cover;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=renderer.sharedMaterials.Take(1).ToArray();
            r.shadowCastingMode=renderer.shadowCastingMode;r.receiveShadows=renderer.receiveShadows;
            go.layer=renderer.gameObject.layer;
            restore.Add(()=>{if(go!=null)Object.Destroy(go);});
        }
        private void Shape(TrainCar car,MeshFilter filter,BodyLengthLayout layout,string part)
        {
            var original=filter.sharedMesh;
            var mesh=BodyLengthMesh.Resize(original,BodyLengthRecipe.RelativePose(car.transform,filter.transform),layout,part);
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
            // Extra Lamps saves and later restores the housing's absolute local pose.
            // Lift its parent like FrontSide, keeping all non-lamp pieces on the door axis.
            var lift = Vector3.up * WideBoilerBarrel.RadialGrowth;
            Move(car, front, Vector3.forward * layout.BodyAdvance + lift);
            foreach (Transform part in front)
                if (part.name != "s282a_headlight") Move(car, part, -lift);
        }
#endif
        internal void Finish(TrainCar car,BodyLengthLayout layout)
        {
            if(arrangement!=layout.Arrangement)throw new InvalidOperationException("Body recipe changed during conversion.");
#if B99_TURBINE_TRIAL
            // James, 15 Dec 2026: the front box (gear chest) and its lid are hidden again on every
            // articulated layout; the support legs and compressors take that room.
            bool girderChest = WheelArrangement.UsesArticulatedGirder(layout.Arrangement);
            if (girderChest)
            {
                var lids = new ThreeCylinderFrontSteps.Result();
                restore.Add(lids.Restore);
                ThreeCylinderFrontSteps.HideToolboxLids(car, lids);
            }
#endif
            foreach(int lod in new[]{0,1})
            {
                var container=car.transform.Find("LocoS282A_Body/Static_LOD"+lod);
                var root=container.Cast<Transform>().First(t=>t.name.StartsWith("s282a_split_body",StringComparison.Ordinal));
                foreach(string name in new[]{"s282a_cab","s282a_dynamo","s282a_dynamo_bracket","s282a_mud_ring","s282a_blowdown"})
                    Move(car,root.Find(name),layout.RearShift);
                Move(car,root.Find("s282a_whistle"),layout.WhistleSectionShift);
#if B99_TURBINE_TRIAL
                if (girderChest)
                    foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!renderer.name.StartsWith("s282a_toolbox", StringComparison.Ordinal)) continue;
                        bool enabled = renderer.enabled;
                        restore.Add(() => { if (renderer != null) renderer.enabled = enabled; });
                        renderer.enabled = false;
                    }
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
                headlightMove = new Vector3(0f, WideBoilerBarrel.RadialGrowth, layout.BodyAdvance);
                Move(car, car.transform.Find("LocoS282A_Headlights/FrontSide"), headlightMove);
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
            ResetPilotLamps();
            addOns.RemoveWhere(t=>t==null);
#if B99_TURBINE_TRIAL
            bool fatFellow=WheelArrangement.IsFatFellow(fitted.Arrangement);
            bool wide=fatFellow||fitted.Arrangement==(int)WheelArrangementType.s686Turbine;
#else
            const bool fatFellow=false,wide=false;
#endif
            // A reapply can replace _body on the same AppliedChange before Unity destroys
            // the old meshes. Only current units can lend their fit to a collider or lens.
            var parts=CruzBodyCompatibility.CarriedParts(car).ToArray();
            unitFits.RemoveAll(u=>u.Part==null||!parts.Any(p=>p.Owner==u.Owner&&p.Part==u.Part));
            foreach(var (owner,part) in parts)
            {
                if(addOns.Contains(part))continue;
                // Inactive renderers report empty bounds at the origin; measure only visible ones.
                if(!part.gameObject.activeInHierarchy)continue;
                if(!(CarBounds(car,part) is Bounds bounds))continue;
                addOns.Add(part);
                float unitShift=CarryShift(bounds);
                Move(car,part,unitShift);
                var fit=AddOnFit.Classify(bounds.min.x,bounds.min.y,bounds.min.z,bounds.max.x,bounds.max.y,bounds.max.z,wide,fatFellow);
                unitFits.Add((owner,part,bounds,fit,unitShift));
                switch(fit.Kind)
                {
                    case AddOnFit.Kind.Lift:Move(car,part,new Vector3(0f,fit.Y,0f));ScaleAddOn(car,part,Vector3.zero,new Vector3(fit.Scale,1f,1f));break;
                    case AddOnFit.Kind.Radial:Move(car,part,new Vector3(fit.X,fit.Y,0f));break;
                    case AddOnFit.Kind.SpreadX:ScaleAddOn(car,part,new Vector3(0f,0f,0f),new Vector3(fit.Scale,1f,1f));break;
                    // Across the car only: a door widens about the boiler axis and keeps its face station. Add-on
                    // roots sit at the car origin, so a scale along the car would push a door at z 10.9 ~0.9 m out.
                    case AddOnFit.Kind.ScaleAboutAxis:ScaleAddOn(car,part,new Vector3(0f,AddOnFit.AxisY,0f),new Vector3(fit.Scale,fit.Scale,1f));break;
                }
            }
            addOnColliders.RemoveWhere(c=>c==null);
            var contacts=CruzBodyCompatibility.CarriedColliders(car).Where(c=>c.Collider!=null).ToArray();
            var carried=contacts.Where(c=>addOnColliders.Add(c.Collider)).ToArray();
            foreach(var (owner,collider) in carried)if(!(collider is MeshCollider))CarryPrimitive(car,owner,collider,wide,fatFellow);
            // Loco Tweaks 1.2.2 puts several MeshColliders on one transform (pilot and two step meshes,
            // both firebox shapes). Such a transform moves once, by the bounds of all its meshes, when
            // every collider on and under it is a MeshCollider; otherwise its meshes stay as authored.
            foreach(var (owner,t) in carried.Where(c=>c.Collider is MeshCollider).Select(c=>(c.Owner,c.Collider.transform)).Distinct())
            {
                var all=t.GetComponentsInChildren<Collider>(true);
                if(all.Any(c=>!(c is MeshCollider)||c.transform!=t))continue;
                var frame=Frame(car,t);Bounds? bounds=null;
                foreach(MeshCollider mesh in all)
                    if(mesh.sharedMesh!=null)bounds=Encapsulate(bounds,LocalBounds(frame,t,mesh.sharedMesh.bounds.center,mesh.sharedMesh.bounds.extents));
                if(!(bounds is Bounds b))continue;
                var world=CarryDelta(owner,frame,b,wide,fatFellow);if(world==null)continue;
                var o=t.localPosition;restore.Add(()=>{if(t!=null)t.localPosition=o;});t.position+=world.Value;
            }
            if(WheelArrangement.IsArticulatedId(fitted.Arrangement))
            {
                var kits=new HashSet<Component>();
                foreach(var u in unitFits)
                    if(LowerHousing(u.Part)){kits.Add(u.Owner);TrackLamp(car,u.Part);}
                // The pack has one child box per lamp in each of the walkable and item roots.
                foreach(var t in contacts.Where(c=>kits.Contains(c.Owner)&&c.Collider is BoxCollider)
                    .Select(c=>c.Collider.transform).Distinct())TrackLamp(car,t);
            }
            FitHeadlights(car,wide,fatFellow);
        }
        private static Transform Frame(TrainCar car,Transform t)=>car.interior!=null&&t.IsChildOf(car.interior)?car.interior:car.transform;
        private static Bounds LocalBounds(Transform frame,Transform t,Vector3 c,Vector3 e)
        {
            var toFrame=BodyLengthRecipe.RelativePose(frame,t);
            var bounds=new Bounds(toFrame.MultiplyPoint3x4(c),Vector3.zero);
            for(int i=0;i<8;i++)
                bounds.Encapsulate(toFrame.MultiplyPoint3x4(c+Vector3.Scale(e,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
            return bounds;
        }
        private static Bounds Encapsulate(Bounds? a,Bounds b){if(a is Bounds x){x.Encapsulate(b);return x;}return b;}
        // Primitive add-on colliders move by their centre (their transform may hold others). Sizes are kept.
        private void CarryPrimitive(TrainCar car,Component owner,Collider collider,bool wide,bool fatFellow)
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
            var world=CarryDelta(owner,frame,LocalBounds(frame,t,c,e),wide,fatFellow);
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
        private Vector3? CarryDelta(Component owner,Transform frame,Bounds bounds,bool wide,bool fatFellow)
        {
            var delta=CarDelta(owner,bounds,wide,fatFellow,out _);
            if(delta.sqrMagnitude<1e-10f)return null;
            return frame.TransformVector(delta);
        }
        // The car-space move of an add-on point/box: from the carried unit holding its centre, else its own fit.
        private Vector3 CarDelta(Component owner,Bounds bounds,bool wide,bool fatFellow,out bool matched)
        {
            AddOnFit.Fit fit;float dz;
            int unit=-1;float volume=float.MaxValue;
            for(int i=0;i<unitFits.Count;i++)
            {
                if(unitFits[i].Owner!=owner||!unitFits[i].Part.gameObject.activeInHierarchy)continue;
                var b=unitFits[i].Stock;b.Expand(.1f);float v=b.size.x*b.size.y*b.size.z;
                if(b.Contains(bounds.center)&&v<volume){unit=i;volume=v;}
            }
            matched=unit>=0;
            if(matched){fit=unitFits[unit].Fit;dz=unitFits[unit].Shift;}
            else
            {
                fit=AddOnFit.ClassifyCollider(bounds.min.x,bounds.min.y,bounds.min.z,bounds.max.x,bounds.max.y,bounds.max.z,wide,fatFellow);
                dz=CarryShift(bounds);
            }
            AddOnFit.PointOffset(fit,bounds.center.x,bounds.center.y,out float dx,out float dy);
            return new Vector3(dx,dy,dz);
        }
        // James, 9 Dec 2026: on the Fat Fellow the pilot stretch (stock z 10.70..11.35, +0.52 m) overlaps the
        // smokebox front, so a Loco Tweaks door (z 10.9) or door lamp (11.15) mapped with it went up to 0.36 m
        // ahead of the native door, which moves rigidly with the body. Parts on the boiler and smokebox take
        // the body map; only low parts (pilot, buffer-beam lamps, steps) take the pilot stretch.
        internal const float BoilerBandY=1.9f;
        private float CarryShift(Bounds bounds)
        {
            float z=bounds.center.z;
            return (bounds.center.y>BoilerBandY?fitted.MapBodyZ(z):fitted.MapZ(z))-z;
        }
        // Car Changer's custom headlights (Loco Tweaks door lamps, S282 Extra Lamps) swap the native front glass
        // mesh for one modelled at the stock stations, and put the glares at the config's BeamPosition. That glass
        // rides on LocoS282A_Headlights/FrontSide (moved here only on the Fat Fellow, with the native crown lamp),
        // while the lamp bodies are carried as add-ons: a buffer-beam lamp's glass was left 75 mm high and behind
        // its lamp, and looked dark. Each glass island (and glare) in a carried lamp unit takes that unit's move;
        // the rest (in the native housing) stays with FrontSide. Rebuilt from the config mesh on every fit.
        private Vector3 headlightMove;
        private MeshFilter glassFilter;private Mesh glassSource,glassWarp;
        private readonly Dictionary<Transform,(Vector3 Base,Vector3 Set)> beams=new Dictionary<Transform,(Vector3,Vector3)>();
        private void FitHeadlights(TrainCar car,bool wide,bool fatFellow)
        {
            var front=car.transform.Find("LocoS282A_Headlights/FrontSide");
            if(front==null)return;
            var custom=CruzBodyCompatibility.CustomHeadlightMeshes(car);
            if(custom.Count==0)return;
            var filter=front.Find("ext headlights_glass_F")?.GetComponent<MeshFilter>();
            var current=filter!=null?filter.sharedMesh:null;
            var source=current!=null&&current==glassWarp?glassSource:current;
            if(filter==null||source==null||!custom.TryGetValue(source,out var owner))return;
            {
                var warped=WarpGlass(car,owner,filter,source,wide,fatFellow);
                if(glassFilter==null)restore.Add(()=>
                {
                    if(glassFilter!=null&&glassWarp!=null&&glassFilter.sharedMesh==glassWarp)glassFilter.sharedMesh=glassSource;
                    glassFilter=null;glassSource=null;glassWarp=null;
                });
                if(glassWarp!=null&&glassWarp!=warped){owned.Remove(glassWarp);Object.Destroy(glassWarp);}
                glassFilter=filter;glassSource=source;glassWarp=warped;
                filter.sharedMesh=warped??source;
                if(warped!=null)owned.Add(warped);
            }
            foreach(var light in front.GetComponentsInChildren<DV.Simulation.Cars.Headlight>(true))
            {
                var glare=light.glare!=null?light.glare.transform:null;
                if(glare==null)continue;
                var glareBase=Base(glare);
                var stock=car.transform.InverseTransformPoint(glare.parent.TransformPoint(glareBase))-headlightMove;
                var d=CarDelta(owner,new Bounds(stock,Vector3.zero),wide,fatFellow,out bool matched);
                var carMove=matched?d-headlightMove:Vector3.zero;
                SetBeam(glare,glareBase+glare.parent.InverseTransformVector(car.transform.TransformVector(carMove)));
                var beam=light.beamData.beam!=null?light.beamData.beam.transform:null;
                if(beam!=null){var beamBase=Base(beam);SetBeam(beam,beamBase+beam.parent.InverseTransformVector(car.transform.TransformVector(carMove)));}
            }
        }
        private Vector3 Base(Transform t)=>beams.TryGetValue(t,out var s)&&(t.localPosition-s.Set).sqrMagnitude<1e-10f?s.Base:t.localPosition;
        private void SetBeam(Transform t,Vector3 position)
        {
            var basePosition=Base(t);
            if(!beams.ContainsKey(t))restore.Add(()=>
            {
                if(t!=null&&beams.TryGetValue(t,out var s)&&(t.localPosition-s.Set).sqrMagnitude<1e-10f)t.localPosition=s.Base;
                beams.Remove(t);
            });
            beams[t]=(basePosition,position);
            t.localPosition=position;
        }
        private Mesh WarpGlass(TrainCar car,Component owner,MeshFilter filter,Mesh source,bool wide,bool fatFellow)
        {
            // Lamp kits load GPU-only glass: S282 Extra Lamps ships its own 294-triangle mesh under the
            // native name s282_headlight_glass. Read it from the game or the kit's change_bundle
            // (MeshFinder.ReadableAddOnMesh) and copy the cached result. Glass is presentation only: an
            // unreadable one stays unfitted rather than refusing the whole body conversion (James's
            // 3.2.3 structural run, L-029, 14 Dec 2026).
            Mesh mesh;
            if(source.isReadable)mesh=Object.Instantiate(source);
            else
            {
                try{mesh=Object.Instantiate(MeshFinder.Instance.ReadableAddOnMesh(source));}
                catch(InvalidOperationException error)
                {
                    Main.Logger?.Log("Body length: headlight glass "+source.name+" left at its stock place ("+error.Message+").");
                    return null;
                }
            }
            var vertices=mesh.vertices;
            var toCar=BodyLengthRecipe.RelativePose(car.transform,filter.transform);
            var toLocal=toCar.inverse;
            // Glass islands: vertices welded by position, joined by triangles.
            var parent=new int[vertices.Length];
            for(int i=0;i<parent.Length;i++)parent[i]=i;
            int Root(int i){while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i;}
            void Join(int a,int b){a=Root(a);b=Root(b);if(a!=b)parent[a]=b;}
            var welded=new Dictionary<Vector3Int,int>();
            for(int i=0;i<vertices.Length;i++)
            {
                var key=Vector3Int.RoundToInt(vertices[i]*10000f);
                if(welded.TryGetValue(key,out int first))Join(i,first);else welded.Add(key,i);
            }
            var triangles=mesh.triangles;
            for(int i=0;i+2<triangles.Length;i+=3){Join(triangles[i],triangles[i+1]);Join(triangles[i+1],triangles[i+2]);}
            var lower=pilotLamps.Count>0&&unitFits.Any(u=>u.Owner==owner&&LowerHousing(u.Part))?new List<int>():null;
            bool changed=false;
            foreach(var island in Enumerable.Range(0,vertices.Length).GroupBy(Root))
            {
                Bounds? stock=null;
                foreach(int i in island){var p=toCar.MultiplyPoint3x4(vertices[i])-headlightMove;stock=Encapsulate(stock,new Bounds(p,Vector3.zero));}
                var d=CarDelta(owner,stock.Value,wide,fatFellow,out bool matched);
                if(!matched)continue;
                if(lower!=null&&stock.Value.center.y<BoilerBandY)lower.AddRange(island);
                var local=toLocal.MultiplyVector(d-headlightMove);
                if(local.sqrMagnitude<1e-12f)continue;
                foreach(int i in island)vertices[i]+=local;
                changed=true;
            }
            if(!changed&&!(lower?.Count>0)){Object.Destroy(mesh);return null;}
            mesh.name="Rearranged S282 fitted "+source.name;
            mesh.vertices=vertices;
            mesh.RecalculateBounds();
            if(lower?.Count>0)TrackLenses(mesh,toCar,lower);
            return mesh;
        }
        // Car-space bounds of a part's enabled mesh renderers, from their meshes (not world AABBs).
        private static Bounds? CarBounds(TrainCar car,Transform part)
        {
            Bounds? result=null;
            foreach(var renderer in part.GetComponentsInChildren<Renderer>())
            {
                if(!renderer.enabled&&!LowerHousing(renderer.transform))continue;
                var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;
                var local=mesh!=null?mesh.bounds:new Bounds(renderer.transform.InverseTransformPoint(renderer.bounds.center),Vector3.zero);
                var toCar=BodyLengthRecipe.RelativePose(car.transform,renderer.transform);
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
            ResetPilotLamps();
            for(int i=restore.Count-1;i>=0;i--)restore[i]();restore.Clear();addOns.Clear();addOnColliders.Clear();unitFits.Clear();fitted=null;headlightMove=Vector3.zero;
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
