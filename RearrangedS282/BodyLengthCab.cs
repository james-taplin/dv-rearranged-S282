#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
namespace RearrangedS282
{
    // Selective rear-body roots. Never move the separate ECS-owned interior
    // parent: it also carries fixed front controls, contacts and coupling mounts.
    internal sealed class BodyLengthCab : MonoBehaviour
    {
        private TrainCar car;
        private float shift;
        private float bellShift;
        private float whistleSectionShift;
        private float toolboxShift;
#if B99_TURBINE_TRIAL
        private bool fitTurbineFirebox;
        private GameObject fireboxInterior;
        private TurbineFirebox turbineFirebox;
#endif
#if B99_STIRLING_SINGLE
        private bool fitStirlingFirebox;
        private GameObject stirlingInterior;
        private StirlingInnerFirebox stirlingFirebox;
#endif
        private readonly Dictionary<Transform,(Vector3 Position,float Shift)> poses=new Dictionary<Transform,(Vector3,float)>();
        private readonly HashSet<Transform> owned=new HashSet<Transform>();
        private readonly Dictionary<Joint,JointPose> joints=new Dictionary<Joint,JointPose>();
        private readonly HashSet<Joint> ownedJoints=new HashSet<Joint>();
        private sealed class JointPose
        {internal Vector3 Anchor;internal bool Auto;}
        // Scan runs every LateUpdate while the body is lengthened, to catch parts and
        // joints that native controls create later. Keep it allocation-free: fixed path
        // tables, reused buffers and no LINQ or captured lambdas on the per-frame path.
        // B99's WindowDropletsGrabPass enables a separate transparent renderer
        // from the cab trigger. Preserve its stock depth relative to both panes,
        // including when the renderer is inactive during conversion.
        private static readonly string[] BodyPaths={"[internal area]","[grabpass hack]","[interior LOD]","[cab lights] - gearlights",
            "StuffThatCanBeDisabledWhenNotClose/DryVolumeCab","StuffThatCanBeDisabledWhenNotClose/DryVolumeFirebox"};
        private static readonly string[] EngineSounds={"CoalDump","Fire","FireboxWind","Injector","CrownSheetBoiling","Dynamo"};
        private static readonly string[] BellSounds={"Bell_Layered","Bell_Pump"};
        private static readonly string[] ExternalPaths={"Interactables/WindowL","Interactables/WindowR","Interactables/C_Dynamo","LocoS282A_ExternalInteractables_Labels/Dynamo"};
#if B99_ALL_STANDARD
        private bool fitTankFirebox;
        private GameObject tankInterior;
        private TankFirebox tankFirebox;
#endif
        private readonly List<Transform> scanRoots=new List<Transform>(), movedChildren=new List<Transform>();
        private readonly List<Joint> scanJoints=new List<Joint>();
        internal static void Set(TrainCar car,float shift,float bellShift=0f,float whistleSectionShift=0f,float toolboxShift=0f)
        {
            var owner=car.GetComponent<BodyLengthCab>();
            if(owner==null){if(shift==0)return;owner=car.gameObject.AddComponent<BodyLengthCab>();owner.car=car;car.InteriorLoaded+=owner.Loaded;car.ExternalInteractableLoaded+=owner.Loaded;car.OnCarAboutToBeDestroyed+=owner.RestorePoses;}
            // James, 16 Dec 2026: trace the cab controls through each phase of the move (changes only).
            var controls=CabControlTrace.Take(car);float was=owner.shift;
            owner.RestorePoses();
            CabControlTrace.Report(car,controls,$"cab returned to stock (was {was:F3} m)",false);
            controls=CabControlTrace.Take(car);
            owner.shift=shift;owner.bellShift=bellShift;owner.whistleSectionShift=whistleSectionShift;
            owner.toolboxShift=toolboxShift;
#if B99_TURBINE_TRIAL
            owner.fitTurbineFirebox = shift != 0f &&
                car.GetComponent<BodyLengthRestoration>()?.Layout?.Arrangement == (int)WheelArrangementType.s686Turbine;
#endif
#if B99_STIRLING_SINGLE
            var fitted = car.GetComponent<BodyLengthRestoration>()?.Layout;
            owner.fitStirlingFirebox = shift != 0f && fitted != null && StirlingContactGeometry.Applies(fitted);
#endif
#if B99_ALL_STANDARD
            owner.fitTankFirebox = shift != 0f &&
                WheelArrangement.IsTank(car.GetComponent<BodyLengthRestoration>()?.Layout?.Arrangement ?? -1);
#endif
            owner.Scan();
            owner.RebuildInterior();
            CabControlTrace.Report(car,controls,$"cab moved {shift:F3} m",false);
            owner.WatchWindows();
        }
        // James, 16 Dec 2026: players reported cab controls wandering and detaching (one fire door
        // handle re-hinged across the cab, fouling the reverser). Every native cab control is a
        // free rigidbody jointed to car.interior's kinematic body, which never moves. This class
        // used to slide the loaded interior away from that body and rewrite every control's
        // connected anchor on each conversion, then switch auto-configure back on when returning
        // to stock; PhysX re-measures the joint frame from wherever the control is at each write,
        // so any momentary error became the control's new home, cumulatively. Joints here never
        // break, so a "detached" control was hinged at a wrong point.
        // Now the loaded interior is never moved and its joints are never touched: the game builds
        // it already in place (LoadingInterior below offsets the prefab for the instantiation, so
        // controls that build joints in Awake/OnEnable see the final pose too), and a change of
        // shift reloads it the way the game itself reloads interiors (TrainCar.
        // RefreshLoadedPrefabsExplodedState: UnloadInterior; LoadInterior). External interactables
        // (windows, dynamo, toolbox) keep the at-rest joint moves above, unchanged.
        private float interiorShift;
        private void RebuildInterior()
        {
            if(car==null||car.loadedInterior==null||Mathf.Abs(interiorShift-shift)<1e-5f)return;
            if(car.blockInteriorLoading)
            {Main.Logger.Warning($"Cab interior on {car.ID} could not be rebuilt for the {shift:F3} m cab move: interior loading is blocked.");return;}
            float was=interiorShift;
            try{car.UnloadInterior();car.LoadInterior();}
            catch(Exception error){Main.Logger.LogException($"Cab interior on {car.ID} could not be rebuilt for the {shift:F3} m cab move",error);return;}
            Main.Logger.Log($"Cab interior on {car.ID} rebuilt in place for the cab move ({was:F3} -> {shift:F3} m); no control joint edited.");
        }
        internal static void Register(Harmony harmony)=>harmony.CreateClassProcessor(typeof(LoadingInterior)).Patch();
        [HarmonyPatch(typeof(TrainCar),nameof(TrainCar.LoadInterior))]
        private static class LoadingInterior
        {
            private static void Prefix(TrainCar __instance,out (Transform Prefab,Vector3 Local)? __state)
            {
                __state=null;
                var owner=__instance!=null?__instance.GetComponent<BodyLengthCab>():null;
                if(owner==null||__instance.IsInteriorLoaded||__instance.blockInteriorLoading||__instance.interior==null||__instance.carLivery==null)return;
                // Same prefab choice as the native method.
                var prefab=__instance.isExploded&&__instance.carLivery.explodedInteriorPrefab!=null?__instance.carLivery.explodedInteriorPrefab:__instance.carLivery.interiorPrefab;
                if(prefab==null)return;
                owner.interiorShift=owner.shift;
                if(owner.shift==0f)return;
                var root=prefab.transform;
                __state=(root,root.localPosition);
                // Instantiate(prefab,interior) keeps the prefab's local pose under interior.
                root.localPosition+=__instance.interior.InverseTransformVector(__instance.transform.TransformVector(Vector3.forward*owner.shift));
            }
            // The prefab is a shared asset: always put it back, also on an exception.
            private static Exception Finalizer((Transform Prefab,Vector3 Local)? __state,Exception __exception)
            {
                if(__state.HasValue&&__state.Value.Prefab!=null)__state.Value.Prefab.localPosition=__state.Value.Local;
                return __exception;
            }
        }
        private readonly CabControlTrace.Watch watch=new CabControlTrace.Watch();
        internal static void MarkConversion(TrainCar car){var owner=car!=null?car.GetComponent<BodyLengthCab>():null;if(owner!=null)owner.watch.LastConversion=Time.time;}
        // James, 15 Dec 2026: the cab glass turned white again after Fat Fellow -> 0-6-6-0.
        // Record, on each cab entry, where the window grab pass parts are against the cab.
        private DV.VFX.WindowDropletsGrabPass grabPass;private float lastWindowLog=-100f;
        private void WatchWindows()
        {
            if(grabPass!=null||car==null)return;
            grabPass=car.GetComponentInChildren<DV.VFX.WindowDropletsGrabPass>(true);
            if(grabPass?.trigger!=null)grabPass.trigger.OnMainCameraEnter+=LogWindows;
        }
        private void LogWindows()
        {
            if(car==null||grabPass==null||Time.realtimeSinceStartup-lastWindowLog<10f)return;
            lastWindowLog=Time.realtimeSinceStartup;
            string Z(Transform t)=>t==null?"missing":car.transform.InverseTransformPoint(t.position).z.ToString("F3")+(t.gameObject.activeInHierarchy?"":" (inactive)");
            var lod=car.transform.Find("[interior LOD]");
            int shown=lod==null?0:lod.GetComponentsInChildren<Renderer>(true).Count(r=>r.enabled&&r.gameObject.activeInHierarchy);
            Main.Logger.Log($"Cab windows on {car.ID}: shift {shift:F3}; trigger z {Z(grabPass.trigger.transform)}, grab pass renderer z {Z(grabPass.grabPassHackRenderer?.transform)}, "+
                $"interior z {Z(car.loadedInterior?.transform)}, glass z {Z(car.transform.Find("LocoS282A_Body/Static_LOD0/s282_glass"))}; "+
                $"{grabPass.windows.Count} window(s), camera inside {grabPass.trigger.IsMainCameraInside}, interior LOD renderers shown {shown}.");
        }
        internal static bool Owns(TrainCar car,Transform part)
        {var owner=car.GetComponent<BodyLengthCab>();return owner!=null&&owner.owned.Any(t=>t!=null&&(t==part||part.IsChildOf(t)));}
        internal static void Refresh(TrainCar car)=>car.GetComponent<BodyLengthCab>()?.Scan();
        internal static bool OwnsJoint(TrainCar car,Joint joint)
        {var owner=car.GetComponent<BodyLengthCab>();return owner!=null&&owner.ownedJoints.Contains(joint);}
        private void Loaded(GameObject _) {Scan();BodyLengthNativePlacement.Refresh(car);}
        private void LateUpdate(){if(shift!=0){Scan();watch.Tick(car);}}
        private void RestorePoses()
        {
#if B99_TURBINE_TRIAL
            turbineFirebox?.Dispose();turbineFirebox=null;fireboxInterior=null;
#endif
#if B99_STIRLING_SINGLE
            stirlingFirebox?.Dispose();stirlingFirebox=null;stirlingInterior=null;
#endif
#if B99_ALL_STANDARD
            tankFirebox?.Dispose();tankFirebox=null;tankInterior=null;
#endif
            foreach(var pose in poses)if(pose.Key!=null)ShiftRoot(pose.Key,pose.Key.parent.TransformPoint(pose.Value.Position)-pose.Key.position);
            foreach(var entry in joints)if(entry.Key!=null)
            {JointAnchorRestoration.Restore(entry.Key,entry.Key.anchor,entry.Value.Anchor,entry.Value.Auto);}
            joints.Clear();
            // Ownership of live joints is kept through the stock restore; drop destroyed ones
            // so interior reloads over a long session cannot grow the set without bound.
            ownedJoints.RemoveWhere(j=>j==null);
            poses.Clear();shift=0f;bellShift=0f;whistleSectionShift=0f;toolboxShift=0f;
        }
        private static void ShiftRoot(Transform part,Vector3 displacement)
        {
            // Native controls acquire child rigidbodies after loading. Move their
            // physics poses explicitly as well as their coherent parent root.
            var bodies=part.GetComponentsInChildren<Rigidbody>(true).ToDictionary(b=>b,b=>b.position);
            part.position+=displacement;
            foreach(var body in bodies)if(body.Key!=null)body.Key.position=body.Value+displacement;
        }
        private void RememberJoint(Joint joint,Transform root,Vector3 displacement,bool alreadyMoved)
        {
            if(joint==null||joints.ContainsKey(joint)||joint.connectedBody==null||
                joint.connectedBody.transform==root||joint.connectedBody.transform.IsChildOf(root))return;
            var offset=joint.connectedBody.transform.InverseTransformVector(displacement);
            var original=joint.connectedAnchor;bool auto=joint.autoConfigureConnectedAnchor;
            joints.Add(joint,new JointPose{Anchor=alreadyMoved?original-offset:original,Auto=auto});ownedJoints.Add(joint);
            // A joint created after the root moved already has the correct native
            // anchor. Existing joints still point to the fixed interior body.
            // Turn a native rotary (the C_Dynamo switch) to its hinge zero for the write;
            // see JointAnchorRestoration.TurnToRest.
            var rest=JointAnchorRestoration.TurnToRest(joint);
            try
            {
                if(joint.autoConfigureConnectedAnchor)joint.autoConfigureConnectedAnchor=false;
                if(!alreadyMoved)joint.connectedAnchor=original+offset;
                CabControlTrace.Rehome(joint);
            }
            finally{rest.Return();}
        }
        private bool InsideMoved(Transform part)
        {
            foreach(var root in poses.Keys)if(root!=null&&part.IsChildOf(root))return true;
            return false;
        }
        private void Move(Transform part,float? offset=null)
        {
            if(part==null||poses.ContainsKey(part)||InsideMoved(part))return;
            movedChildren.Clear();
            foreach(var root in poses.Keys)if(root!=null&&root.IsChildOf(part))movedChildren.Add(root);
            foreach(var child in movedChildren)
            {child.localPosition=poses[child].Position;poses.Remove(child);}
            poses.Add(part,(part.localPosition,offset??shift));owned.Add(part);
            var displacement=car.transform.TransformVector(Vector3.forward*(offset??shift));
            foreach(var joint in part.GetComponentsInChildren<Joint>(true))RememberJoint(joint,part,displacement,false);
            ShiftRoot(part,displacement);
        }
        private void Scan()
        {
            if(car==null||shift==0)return;
            scanRoots.Clear();
            foreach(var root in poses.Keys)if(root==null)scanRoots.Add(root);
            foreach(var dead in scanRoots)poses.Remove(dead);
            owned.RemoveWhere(t=>t==null);
            foreach(string path in BodyPaths)Move(car.transform.Find(path));
            if(car.interior!=null)
            {
                Move(car.interior.Find("[cab]"));Move(car.interior.Find("[persistent interior]"));
                for(int i=0;i<car.interior.childCount;i++)
                {
                    var audio=car.interior.GetChild(i);
                    if(!audio.name.StartsWith("LocoS282A_Audio",StringComparison.Ordinal))continue;
                    var engine=audio.Find("[sim] Engine");if(engine==null)continue;
                    foreach(string name in EngineSounds)Move(engine.Find(name));
                    foreach(string name in BellSounds)Move(engine.Find(name),bellShift);
                    Move(engine.Find("Whistle"),whistleSectionShift);
                    // Only the Fat Fellow's chimney moves with its body; everywhere else this is zero.
                    float chimney=car.GetComponent<BodyLengthRestoration>()?.Layout?.BodyAdvance??0f;
                    if(chimney!=0f)Move(engine.Find("SteamChuff"),chimney);
                    Move(engine.Find("SteamSafetyRelease"),whistleSectionShift);
                }
            }
            // The loaded interior is built in place by LoadingInterior; never move it here.
#if B99_TURBINE_TRIAL
            if (fitTurbineFirebox && !ReferenceEquals(fireboxInterior, car.loadedInterior))
            {
                turbineFirebox?.Dispose();
                turbineFirebox = null;
                fireboxInterior = car.loadedInterior;
                if (fireboxInterior != null)
                {
                    try { turbineFirebox = TurbineFirebox.Fit(fireboxInterior); }
                    catch (Exception error) { Main.Logger.LogException("Could not fit the turbine inner firebox", error); }
                }
            }
#endif
#if B99_STIRLING_SINGLE
            if (fitStirlingFirebox && !ReferenceEquals(stirlingInterior, car.loadedInterior))
            {
                stirlingFirebox?.Dispose();
                stirlingFirebox = null;
                stirlingInterior = car.loadedInterior;
                if (stirlingInterior != null)
                {
                    try { stirlingFirebox = StirlingInnerFirebox.Fit(stirlingInterior, shift); }
                    catch (Exception error) { Main.Logger.LogException("Could not fit the Stirling inner firebox", error); }
                }
            }
#endif
#if B99_ALL_STANDARD
            if (fitTankFirebox && !ReferenceEquals(tankInterior, car.loadedInterior))
            {
                tankFirebox?.Dispose();
                tankFirebox = null;
                tankInterior = car.loadedInterior;
                if (tankInterior != null)
                {
                    try { tankFirebox = TankFirebox.Fit(tankInterior); }
                    catch (Exception error) { Main.Logger.LogException("Could not fit the 2-6-4T inner firebox", error); }
                }
            }
#endif
            MoveExternal(car.loadedExternalInteractables);
            MoveExternal(car.loadedDummyExternalInteractables);
            scanRoots.Clear();
            foreach(var root in poses.Keys)if(root!=null)scanRoots.Add(root);
            foreach(var root in scanRoots)
            {
                root.GetComponentsInChildren(true,scanJoints);
                if(scanJoints.Count==0)continue;
                // A late-created hinge must undo its own root's offset on restoration.
                var displacement=car.transform.TransformVector(Vector3.forward*poses[root].Shift);
                foreach(var joint in scanJoints)RememberJoint(joint,root,displacement,true);
            }
        }
        private void MoveExternal(GameObject external)
        {
            var root=external!=null?external.transform:null;
            if(root==null)return;
            foreach(string path in ExternalPaths)Move(root.Find(path));
            // The split chest takes BodyAdvance. Keep the animated C_Toolbox
            // and its IA_Toolbox grab collider together under the native pivot.
            if(toolboxShift!=0f)Move(root.Find("Interactables/Toolbox"),toolboxShift);
        }
        private void OnDestroy()
        {RestorePoses();if(grabPass?.trigger!=null)grabPass.trigger.OnMainCameraEnter-=LogWindows;if(car!=null){car.InteriorLoaded-=Loaded;car.ExternalInteractableLoaded-=Loaded;car.OnCarAboutToBeDestroyed-=RestorePoses;}}
    }
}
#endif
