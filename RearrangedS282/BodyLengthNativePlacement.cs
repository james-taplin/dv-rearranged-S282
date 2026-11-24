#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Customization;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS282
{
    internal sealed class BodyLengthNativePlacement : MonoBehaviour
    {
        private bool generatedInterior,retiredGauge;
        private sealed class Generation
        {internal Action Rebind;internal TrainCar Car;internal bool InactiveGauge;}
        internal static bool GeneratedInterior(TrainCar car)=>car.GetComponent<BodyLengthNativePlacement>()?.generatedInterior==true;
        internal static bool RetiredGauge(TrainCar car)=>car.GetComponent<BodyLengthNativePlacement>()?.retiredGauge==true;
        internal static void Register(Harmony harmony)
        {
            harmony.CreateClassProcessor(typeof(GeneratingInterior)).Patch();
            harmony.CreateClassProcessor(typeof(GeneratingMeshes)).Patch();
        }
        internal static void Refresh(TrainCar car)
        {
            if(!S282Target.IsCanonical(car))return;
            // Unity null checks: during teardown interior is destroyed but not C#-null,
            // so ?. would call Transform.Find on it and throw (9 stacks in the 3.0.0 log).
            if(car==null)return;var interior=car.interior;if(interior==null)return;
            var holder=interior.Find("[GadgetMeshColliders]");if(holder==null)return;
            var sources=new List<MeshFilter>();
            foreach(var root in new[]{car.transform,car.interior})
                if(root!=null)foreach(var placement in root.GetComponentsInChildren<CustomizationPlacementMeshes>(true))
                {if(placement.collisionMeshes!=null)sources.AddRange(placement.collisionMeshes);if(placement.drillDisableMeshes!=null)sources.AddRange(placement.drillDisableMeshes);}
            var prefabSources=new List<(CustomizationPlacementMeshes Placement,MeshFilter Filter)>();
            foreach(var prefab in new[]{car.carLivery.interiorPrefab,car.carLivery.externalInteractablesPrefab})
            {
                var placement=prefab!=null?prefab.GetComponent<CustomizationPlacementMeshes>():null;if(placement==null)continue;
                foreach(var filter in (placement.collisionMeshes??Array.Empty<MeshFilter>()).Concat(placement.drillDisableMeshes??Array.Empty<MeshFilter>()))
                    if(filter!=null)prefabSources.Add((placement,filter));
            }
            foreach(var contact in holder.GetComponentsInChildren<MeshCollider>(true))
            {
                if(!contact.name.StartsWith("[GadgetMeshCollider][",StringComparison.Ordinal))continue;
                var matches=sources.Where(s=>s!=null&&contact.name=="[GadgetMeshCollider]["+s.name+"]").Distinct().ToArray();
                if(matches.Length==0)
                {
                    // Native Setup_ItemsEnvironment also generates contacts
                    // directly from interior/external PREFABS before loading
                    // those objects. Retain their authored frame in that phase.
                    var prefabs=prefabSources.Where(s=>contact.name=="[GadgetMeshCollider]["+s.Filter.name+"]").ToArray();
                    if(prefabs.Length!=1)continue;
                    var prefabSource=prefabs[0];var origin=prefabSource.Placement.transform;
                    var position=origin.InverseTransformPoint(prefabSource.Filter.transform.position);
                    var rotation=Quaternion.Inverse(origin.rotation)*prefabSource.Filter.transform.rotation;
                    var centre=position+rotation*prefabSource.Filter.sharedMesh.bounds.center;
                    var layout=car.GetComponent<BodyLengthRestoration>()?.Layout;
                    if(layout!=null)position.z+=layout.MapZ(centre.z)-centre.z;
                    contact.sharedMesh=prefabSource.Filter.sharedMesh;contact.transform.localPosition=position;contact.transform.localRotation=rotation;
                    continue;
                }
                if(matches.Length!=1)throw new InvalidOperationException("Native placement mesh source is ambiguous: "+contact.name);
                var source=matches[0];
                var frame=source.transform.IsChildOf(car.interior)?car.interior:car.transform;
                contact.sharedMesh=source.sharedMesh;
                contact.transform.position=car.interior.TransformPoint(frame.InverseTransformPoint(source.transform.position));
                contact.transform.rotation=car.interior.rotation*Quaternion.Inverse(frame.rotation)*source.transform.rotation;
            }
        }
        [HarmonyPatch(typeof(CustomizationPlacementMeshes),nameof(CustomizationPlacementMeshes.TryGenerateInteriorCols))]
        private static class GeneratingInterior
        {
            private static void Prefix(CustomizationPlacementMeshes __instance,TrainCar car,out Generation __state)
            {
                __state=null;if(!__instance.generateFromTrainInteriorCols||!S282Target.IsCanonical(car))return;
                var source=BodyLengthLayout.Resolve(car.transform,"[colliders]/[items]/[drilling disablers]/Gauge Glass")?.GetComponent<MeshCollider>();
                __state=new Generation {Car=car,InactiveGauge=source!=null&&source.sharedMesh!=null&&source.sharedMesh.name=="s282_glass"&&!source.gameObject.activeInHierarchy,
                    Rebind=car.GetComponent<BodyLengthRestoration>()?.RegeneratingContacts()};
            }
            private static Exception Finalizer(Generation __state,Exception __exception)
            {
                try
                {
                    if(__state==null)return __exception;
                    if(__exception==null)
                    {
                        var car=__state.Car;var marker=car.GetComponent<BodyLengthNativePlacement>()??car.gameObject.AddComponent<BodyLengthNativePlacement>();
                        marker.generatedInterior=true;
                        var holder=car.interior?.Find("[GadgetMeshColliders]");
                        bool clone=holder!=null&&holder.GetComponentsInChildren<MeshCollider>(true).Any(c=>c.name=="[GadgetCollider][Gauge Glass]");
                        marker.retiredGauge=__state.InactiveGauge&&!clone||marker.retiredGauge&&!clone;
                    }
                    __state.Rebind?.Invoke();return __exception;
                }
                catch(Exception failure){return __exception==null?failure:new AggregateException(__exception,failure);}
            }
        }
        [HarmonyPatch(typeof(CustomizationPlacementMeshes),nameof(CustomizationPlacementMeshes.GenerateCustomizationMeshes))]
        private static class GeneratingMeshes
        {private static void Postfix(TrainCar car){Refresh(car);}}
    }
}
#endif
