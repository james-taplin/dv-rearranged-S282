#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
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
        private readonly Dictionary<Transform,Vector3> poses=new Dictionary<Transform,Vector3>();
        private readonly HashSet<Transform> owned=new HashSet<Transform>();
        internal static void Set(TrainCar car,float shift,float bellShift=0f)
        {
            var owner=car.GetComponent<BodyLengthCab>();
            if(owner==null){if(shift==0)return;owner=car.gameObject.AddComponent<BodyLengthCab>();owner.car=car;car.InteriorLoaded+=owner.Loaded;car.ExternalInteractableLoaded+=owner.Loaded;car.OnCarAboutToBeDestroyed+=owner.RestorePoses;}
            owner.RestorePoses();owner.shift=shift;owner.bellShift=bellShift;owner.Scan();
        }
        internal static bool Owns(TrainCar car,Transform part)
        {var owner=car.GetComponent<BodyLengthCab>();return owner!=null&&owner.owned.Any(t=>t!=null&&(t==part||part.IsChildOf(t)));}
        internal static void Refresh(TrainCar car)=>car.GetComponent<BodyLengthCab>()?.Scan();
        private void Loaded(GameObject _) => Scan();
        private void LateUpdate(){if(shift!=0)Scan();}
        private void RestorePoses()
        {
            foreach(var pose in poses)if(pose.Key!=null)pose.Key.localPosition=pose.Value;
            poses.Clear();shift=0f;bellShift=0f;
        }
        private void Move(Transform part,float? offset=null)
        {
            if(part==null||poses.ContainsKey(part)||poses.Keys.Any(t=>t!=null&&part.IsChildOf(t)))return;
            foreach(var child in poses.Keys.Where(t=>t!=null&&t.IsChildOf(part)).ToArray())
            {child.localPosition=poses[child];poses.Remove(child);}
            poses.Add(part,part.localPosition);owned.Add(part);
            part.position+=car.transform.TransformVector(Vector3.forward*(offset??shift));
        }
        private void Scan()
        {
            if(car==null||shift==0)return;
            foreach(var dead in poses.Keys.Where(t=>t==null).ToArray())poses.Remove(dead);
            owned.RemoveWhere(t=>t==null);
            foreach(string path in new[]{"[internal area]","[interior LOD]","[cab lights] - gearlights",
                "StuffThatCanBeDisabledWhenNotClose/DryVolumeCab","StuffThatCanBeDisabledWhenNotClose/DryVolumeFirebox"})Move(car.transform.Find(path));
            if(car.interior!=null)
            {
                Move(car.interior.Find("[cab]"));Move(car.interior.Find("[persistent interior]"));
                foreach(var audio in car.interior.Cast<Transform>().Where(t=>t.name.StartsWith("LocoS282A_Audio",StringComparison.Ordinal)))
                {
                    var engine=audio.Find("[sim] Engine");if(engine==null)continue;
                    foreach(string name in new[]{"CoalDump","Fire","FireboxWind","Injector","CrownSheetBoiling","Dynamo","Whistle","SteamSafetyRelease"})Move(engine.Find(name));
                    foreach(string name in new[]{"Bell_Layered","Bell_Pump"})Move(engine.Find(name),bellShift);
                }
            }
            Move(car.loadedInterior!=null?car.loadedInterior.transform:null);
            foreach(var external in new[]{car.loadedExternalInteractables,car.loadedDummyExternalInteractables})
            {
                var root=external!=null?external.transform:null;
                if(root==null)continue;
                foreach(string path in new[]{"Interactables/WindowL","Interactables/WindowR","Interactables/C_Dynamo","LocoS282A_ExternalInteractables_Labels/Dynamo"})Move(root.Find(path));
            }
        }
        private void OnDestroy()
        {RestorePoses();if(car!=null){car.InteriorLoaded-=Loaded;car.ExternalInteractableLoaded-=Loaded;car.OnCarAboutToBeDestroyed-=RestorePoses;}}
    }
}
#endif
