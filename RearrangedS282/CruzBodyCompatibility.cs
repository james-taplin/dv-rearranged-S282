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
        internal static IEnumerable<Transform> CarriedParts(TrainCar car)
        {
            if(changeType==null||car==null)yield break;
            foreach(var change in car.GetComponents(changeType))
            {
                if(change==null||Affected(change))continue;
                var config=configField.GetValue(change);
                if(config==null||config.GetType().Name!="LocoS282730AConfig")continue;
                if(!(bodyField.GetValue(change) is GameObject body)||body==null)continue;
                var units=new HashSet<Transform>();
                foreach(var renderer in body.GetComponentsInChildren<Renderer>(true))
                {
                    Transform unit=renderer.transform;
                    for(var t=renderer.transform.parent;t!=null&&(t==body.transform||t.IsChildOf(body.transform));t=t.parent)
                    {if(t.GetComponent<Renderer>()!=null)unit=t;if(t==body.transform)break;}
                    units.Add(unit);
                }
                foreach(var unit in units)yield return unit;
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
}
#endif
