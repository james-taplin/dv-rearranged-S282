#if B99_ALL_STANDARD
using System;
using System.Linq;
using DV.Customization;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace RearrangedS282
{
    // A native network replica rebuild must not turn an installed gadget into
    // a removed item. Reuse native customization persistence/relink callbacks
    // around teardown, retaining the actual objects and their item references.
    internal sealed class ReplicaCustomization
    {
        private sealed class Part
        {
            internal Customization.CustomizerBase Customizer;
            internal JObject Data;
            internal Vector3 Position,Scale;
            internal Quaternion Rotation;
        }
        private TrainCar original;
        private BodyLengthLayout layout;
        private JObject holes;
        private Part[] parts;
        private GameObject holder;
        internal static ReplicaCustomization Capture(TrainCar car)
        {
            var custom=car.GetComponent<TrainCarCustomization>();
            if(custom==null)return null;
            var snapshot=new ReplicaCustomization {original=car,layout=car.GetComponent<BodyLengthRestoration>()?.Layout,
                holes=(JObject)custom.Serialize().DeepClone()};
            var frame=custom.GetParentingTransform();
            snapshot.parts=custom.Customizers.Select(c=>
            {
                var data=new JObject();c.SaveDataRequested(data);
                return new Part {Customizer=c,Data=data,Position=frame.InverseTransformPoint(c.transform.position),
                    Rotation=Quaternion.Inverse(frame.rotation)*c.transform.rotation,Scale=c.transform.localScale};
            }).ToArray();
            snapshot.holder=new GameObject("[Rearranged native replica attachments]");snapshot.holder.SetActive(false);
            try
            {
                foreach(var part in snapshot.parts)
                {part.Customizer.Unlink();part.Customizer.transform.SetParent(snapshot.holder.transform,true);}
                snapshot.original=null;
                return snapshot;
            }
            catch{snapshot.Restore(car);throw;}
        }
        internal void Restore(TrainCar car)
        {
            var custom=car.GetComponent<TrainCarCustomization>();
            if(custom==null)throw new InvalidOperationException("Native replica customization is unavailable.");
            var frame=custom.GetParentingTransform();
            foreach(var part in parts)
            {
                if(part.Customizer==null)throw new InvalidOperationException("An installed customization was destroyed during replica rebuilding.");
                var t=part.Customizer.transform;t.SetParent(frame,false);t.localPosition=part.Position;t.localRotation=part.Rotation;t.localScale=part.Scale;
                if(part.Customizer.Custom!=custom)part.Customizer.Link(custom);
            }
            // Native SaveDataLoaded resolves wires by UID. Establish all UIDs
            // first, then restore components/wires and finally mount references.
            var assign=AccessTools.Method(typeof(TrainCarCustomization.TrainCarCustomizerBase),"AssignUID");
            foreach(var part in parts)
                if(part.Customizer is TrainCarCustomization.TrainCarCustomizerBase&&part.Data["uid"]?.Type==JTokenType.Integer)
                    assign.Invoke(part.Customizer,new object[]{(int)part.Data["uid"]});
            foreach(var part in parts)part.Customizer.SaveDataLoaded(part.Data);
            foreach(var part in parts)part.Customizer.AfterSaveDataLoaded(part.Data);
            custom.Deserialize((JObject)holes.DeepClone());
            var next=car.GetComponent<BodyLengthRestoration>()?.Layout;
            BodyLengthGadgets.Set(car,layout,true);BodyLengthGadgets.Set(car,next);
            UnityEngine.Object.Destroy(holder);holder=null;original=null;
        }
        internal void RecoverOriginal()
        {
            if(original!=null)Restore(original);
            // With a destroyed replica, retain the inactive native objects for
            // world teardown. A failed session must reconnect, never save them
            // as removed gadgets or destroy the retained item references here.
        }
    }
}
#endif
