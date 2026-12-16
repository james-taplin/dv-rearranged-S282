#if B99_ALL_STANDARD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
namespace RearrangedS282
{
    // Keep Car Changer's selected configs/save lifecycle. Suspend only the
    // installed Cruz body/cab changes while this car has a physical body recipe.
    internal sealed class CruzBodyCompatibility : MonoBehaviour
    {
        private static Type changeType;
        private static FieldInfo configField,carField,applyingField,bodyField,interiorField;
        private static MethodInfo reset,reapply;
        private static readonly HashSet<string> blocked=new HashSet<string>(StringComparer.Ordinal)
            {"FireboxBelpaire","FireboxBoth","FireboxWide","SquareCabWindows"};
        private readonly Dictionary<Transform,Action> nativeState=new Dictionary<Transform,Action>();
        private readonly HashSet<Transform> retired=new HashSet<Transform>();
        private readonly HashSet<Transform> touched=new HashSet<Transform>();
        private TrainCar car;
        private bool suspended;
        internal static void Register(Harmony harmony)
        {
            var type=AccessTools.TypeByName("CarChanger.Game.Components.AppliedChange");if(type==null)return;
            configField=AccessTools.Field(type,"Config");carField=AccessTools.Field(type,"TrainCar");
            applyingField=AccessTools.Field(type,"_applying");bodyField=AccessTools.Field(type,"_body");
            interiorField=AccessTools.Field(type,"_interiorLod");
            reset=AccessTools.Method(type,"ReturnToDefault");reapply=AccessTools.Method(type,"ForceApplyChange");
            var apply=AccessTools.Method(type,"ApplyS282730A");
            // Blocking only ApplyS282730A leaves the enclosing coroutine free
            // to reset native parts, invoke callbacks and reload cab prefabs.
            var routine=AccessTools.Method(type,"ApplyChangeRoutine");
            if(configField==null||carField==null||applyingField==null||bodyField==null||interiorField==null||
                reset==null||reapply==null||apply==null||routine==null)
            {
                // An optional integration: a Car Changer update must not stop the mod loading.
                Main.Logger.Warning("Car Changer compatibility disabled: this Car Changer version does not expose the expected lifecycle. Cruz body add-ons will not follow rearranged bodies.");
                return;
            }
            changeType=type;
            harmony.Patch(apply,prefix:new HarmonyMethod(typeof(CruzBodyCompatibility),nameof(AllowApply)),
                postfix:new HarmonyMethod(typeof(CruzBodyCompatibility),nameof(AfterApply)));
            harmony.Patch(routine,prefix:new HarmonyMethod(typeof(CruzBodyCompatibility),nameof(AllowRoutine)));
            RegisterColliders(harmony,type);
        }
        // Car Changer puts a change's collision/walkable/items prefabs (ColliderHolder) straight into the
        // car's native [collision]/[walkable]/[items] roots, after ApplyS282730A returns, and removes them
        // with a deferred Destroy. They are not native body surfaces: mark them where they are made so
        // body conversion never measures, stretches or refuses on them, and carry them as add-ons.
        private static FieldInfo holderField,holderCollidersField;
        private static FieldInfo[] holderInstanceFields;
        private static void RegisterColliders(Harmony harmony,Type change)
        {
            var holder=AccessTools.TypeByName("CarChanger.Game.ColliderHolder");
            holderField=AccessTools.Field(change,"_colliderHolder");
            holderCollidersField=holder!=null?AccessTools.Field(holder,"_colliders"):null;
            holderInstanceFields=holder==null?null:new[]{"_collisionInstance","_walkableInstance","_itemsInstance"}
                .Select(n=>AccessTools.Field(holder,n)).ToArray();
            var applyColliders=holder!=null?AccessTools.Method(holder,"Apply"):null;
            if(holderField==null||holderCollidersField==null||applyColliders==null||holderInstanceFields.Any(f=>f==null))
            {
                holderInstanceFields=null;
                Main.Logger.Warning("Car Changer collider compatibility disabled: this Car Changer version does not expose ColliderHolder as 1.5.4 does. Add-on colliders may block body conversion.");
                return;
            }
            harmony.Patch(applyColliders,postfix:new HarmonyMethod(typeof(CruzBodyCompatibility),nameof(AfterColliders)));
        }
        private static IEnumerable<GameObject> Instances(object holder)
        {
            if(holder==null||holderInstanceFields==null)yield break;
            foreach(var field in holderInstanceFields)if(field.GetValue(holder) is GameObject instance&&instance!=null)yield return instance;
        }
        private static void AfterColliders(object __instance)
        {
            try
            {
                foreach(var instance in Instances(__instance))
                    if(instance.GetComponent<CarChangerAddOnColliders>()==null)instance.AddComponent<CarChangerAddOnColliders>();
                if(holderCollidersField.GetValue(__instance) is Component colliders&&colliders!=null&&colliders.GetComponent<TrainCar>() is TrainCar car)
                    BodyLengthPresentation.FitAddOns(car);
            }
            catch(Exception e){Main.Logger.Warning("Car Changer add-on colliders were not fitted: "+e.Message);}
        }
        // True for a collider (or any transform) inside a Car Changer collider instance, live or awaiting Destroy.
        internal static bool IsAddOn(Transform part)
        {
            for(var t=part;t!=null;t=t.parent)if(t.GetComponent<CarChangerAddOnColliders>()!=null)return true;
            return false;
        }
        // The colliders of the carried (not suspended) S282 changes, with the same filter as CarriedParts.
        internal static IEnumerable<(Component Owner, Collider Collider)> CarriedColliders(TrainCar car)
        {
            if(changeType==null||holderInstanceFields==null||car==null)yield break;
            foreach(var change in car.GetComponents(changeType))
            {
                if(change==null||Affected(change))continue;
                var config=configField.GetValue(change);
                if(config==null||config.GetType().Name!="LocoS282730AConfig")continue;
                foreach(var instance in Instances(holderField.GetValue(change)))
                    foreach(var collider in instance.GetComponentsInChildren<Collider>(true))yield return (change,collider);
            }
        }
        // The headlight glass meshes the car's carried (not suspended) S282 changes put on the native front
        // headlight (Car Changer LocoS282730AHeadlightChanger swaps ext headlights_glass_F for config.Mesh).
        internal static Dictionary<Mesh,Component> CustomHeadlightMeshes(TrainCar car)
        {
            var meshes=new Dictionary<Mesh,Component>();
            if(changeType==null||car==null)return meshes;
            foreach(var change in car.GetComponents(changeType))
            {
                if(change==null||Affected(change))continue;
                var config=configField.GetValue(change);
                if(config==null||config.GetType().Name!="LocoS282730AConfig")continue;
                if(AccessTools.Field(config.GetType(),"UseCustomHeadlights")?.GetValue(config) is bool custom&&custom&&
                    AccessTools.Field(config.GetType(),"Mesh")?.GetValue(config) is Mesh mesh&&mesh!=null)meshes[mesh]=change;
            }
            return meshes;
        }
        private static bool Affected(object change)
        {
            var config=configField.GetValue(change);if(config==null)return false;
            return blocked.Contains(AccessTools.Field(config.GetType(),"ModificationId")?.GetValue(config) as string??"");
        }
        private static bool AllowApply(object __instance)
        {var car=carField.GetValue(__instance) as TrainCar;return !Affected(__instance)||car==null||car.GetComponent<CruzBodyCompatibility>()?.suspended!=true;}
        // Body add-ons of every other Car Changer change on the S282 loco (Cruzer's Loco Tweaks 1.1.0/1.2.2,
        // S282 Extra Lamps, ...): all are instantiated at the car origin and modelled at the stock stations.
        // Car Changer instantiates the config's BodyPrefab itself as _body, and many prefabs carry their mesh
        // on that root (Loco Tweaks deflectors, smokebox doors), so the root is a candidate too. Each unit is
        // the topmost transform under _body that has a renderer; a lamp set at the pilot and nuts on the
        // smokebox door then move with their own body sections. The suspended (blocked) changes are skipped.
        internal static IEnumerable<(Component Owner, Transform Part)> CarriedParts(TrainCar car)
        {
            if(changeType==null||car==null)yield break;
            foreach(var change in car.GetComponents(changeType))
            {
                if(change==null||Affected(change))continue;
                var config=configField.GetValue(change);
                if(config==null||config.GetType().Name!="LocoS282730AConfig")continue;
                if(!(bodyField.GetValue(change) is GameObject body)||body==null)continue;
                // Car Changer can call AfterApply before Nitro hides its Drivetrain.
                // These are axle/pivot-local templates, never boiler-mounted accessories.
                var id=AccessTools.Field(config.GetType(),"ModificationId")?.GetValue(config) as string;
                if(id==ExpansionLinkVisuals.Id||id=="S060WheelsetDrivetrain")continue;
                var units=new HashSet<Transform>();
                foreach(var renderer in body.GetComponentsInChildren<Renderer>(true))
                {
                    Transform unit=renderer.transform;
                    for(var t=renderer.transform.parent;t!=null&&(t==body.transform||t.IsChildOf(body.transform));t=t.parent)
                    {if(t.GetComponent<Renderer>()!=null)unit=t;if(t==body.transform)break;}
                    units.Add(unit);
                }
                foreach(var unit in units)yield return (change,unit);
            }
        }
        private static void AfterApply(object __instance)
        {if(carField.GetValue(__instance) is TrainCar car&&car!=null)BodyLengthPresentation.FitAddOns(car);}
        private static bool AllowRoutine(object __instance,ref IEnumerator __result)
        {if(AllowApply(__instance))return true;__result=EmptyRoutine();return false;}
        private static IEnumerator EmptyRoutine(){yield break;}
        internal static bool Owns(TrainCar car,Transform part)
        {var owner=car.GetComponent<CruzBodyCompatibility>();return owner!=null&&
            (owner.touched.Contains(part)||owner.retired.Any(t=>t!=null&&(t==part||part.IsChildOf(t))));}
        internal static void Set(TrainCar car,bool suspend)
        {
            if(changeType==null||car==null)return;
            var owner=car.GetComponent<CruzBodyCompatibility>();
            if(owner==null){if(!suspend)return;owner=car.gameObject.AddComponent<CruzBodyCompatibility>();owner.car=car;car.OnCarAboutToBeDestroyed+=owner.Forget;}
            if(owner.suspended==suspend)return;
            owner.suspended=suspend;
            foreach(var change in car.GetComponents(changeType).Where(c=>c!=null&&Affected(c)))
            {
                if(suspend)
                {
                    // Native modifier cleanup normally waits for deferred Destroy.
                    // Restore it synchronously, then empty its native undo lists
                    // so late destruction cannot overwrite the resized body.
                    var roots=new[]{car.transform,car.interior}.Where(t=>t!=null);
                    var modifiers=roots.SelectMany(t=>t.GetComponentsInChildren<MonoBehaviour>(true)).Distinct()
                        .Where(c=>c!=null&&(c.GetType().FullName=="CarChanger.Common.Components.HideTransformsOnChange"||
                            c.GetType().FullName=="CarChanger.Common.Components.MoveTransformsOnChange"))
                        .Where(c=>BelongsTo(change,c.transform)).ToArray();
                    foreach(var modifier in modifiers)owner.RestoreModifier(modifier);
                    ((MonoBehaviour)change).StopAllCoroutines();
                    applyingField.SetValue(change,false);
                    foreach(var field in new[]{bodyField,interiorField})
                        if(field.GetValue(change) is GameObject body&&body!=null){owner.retired.Add(body.transform);body.SetActive(false);}
                    // ReturnToDefault only queues the collider instances for Destroy; the body
                    // conversion that follows runs in this frame. Take them out of play now.
                    if(holderField!=null)
                        foreach(var instance in Instances(holderField.GetValue(change)))
                        {
                            if(instance.GetComponent<CarChangerAddOnColliders>()==null)instance.AddComponent<CarChangerAddOnColliders>();
                            owner.retired.Add(instance.transform);instance.SetActive(false);
                        }
                    reset.Invoke(change,null);
                }
                else reapply.Invoke(change,new object[]{"Rearranged S282 restored stock body",1});
            }
            if(!suspend)owner.nativeState.Clear();
        }
        private static bool BelongsTo(Component change,Transform candidate)
        {
            foreach(var field in new[]{bodyField,interiorField})
                if(field.GetValue(change) is GameObject body&&body!=null&&
                    (candidate==body.transform||candidate.IsChildOf(body.transform)))return true;
            // Window/interior replacements are owned by native ChangeObject
            // handlers and are restored by ReturnToDefault, not globally scanned.
            return false;
        }
        private void RestoreModifier(MonoBehaviour modifier)
        {
            var type=modifier.GetType();var entries=AccessTools.Field(type,"_transforms")?.GetValue(modifier) as IList;
            var cleanup=AccessTools.Method(type,"OnDestroy");
            if(entries==null||cleanup==null)
            {Main.Logger.Warning($"Car Changer {type.Name} has no _transforms/OnDestroy; its parts are left to Car Changer.");return;}
            var targets=new List<Transform>();
            foreach(var entry in entries)
            {if(entry==null)continue;var target=entry as Transform??AccessTools.Field(entry.GetType(),"Transform")?.GetValue(entry) as Transform;if(target!=null)targets.Add(target);}
            cleanup.Invoke(modifier,null);entries.Clear();
            foreach(var target in targets)
            {
                touched.Add(target);
                bool active=target.gameObject.activeSelf;var p=target.localPosition;var q=target.localRotation;var s=target.localScale;
                nativeState[target]=()=>{if(target!=null){target.gameObject.SetActive(active);target.localPosition=p;target.localRotation=q;target.localScale=s;}};
            }
        }
        internal static void RestoreNative(TrainCar car)
        {var owner=car.GetComponent<CruzBodyCompatibility>();if(owner!=null&&owner.suspended)foreach(var restore in owner.nativeState.Values)restore();}
        // Native deletion is fired before our stock/pool snapshot restoration.
        // Retain ownership of touched originals through that restoration.
        private void Forget(){suspended=false;nativeState.Clear();}
        private void OnDestroy(){if(car!=null)car.OnCarAboutToBeDestroyed-=Forget;}
    }
    // Marks a Car Changer collider instance (ColliderHolder) inside the car's native collider roots.
    internal sealed class CarChangerAddOnColliders : MonoBehaviour{}
}
#endif
