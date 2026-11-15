#if B99_ALL_STANDARD
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Customization;
using DV.Customization.Gadgets;
using UnityEngine;

namespace RearrangedS282
{
    // Customization already persists gadgets/holes in the separate interior
    // frame. Keep its objects, identities, mount links and serialization intact.
    internal sealed class BodyLengthGadgets : MonoBehaviour
    {
        private BodyLengthLayout layout;
        private static float Unmap(BodyLengthLayout map,float z)
        {
            if(map==null)return z;
            float low=z-100f-Mathf.Abs(map.Delta),high=z+100f+Mathf.Abs(map.Delta);
            for(int i=0;i<40;i++){float mid=(low+high)*.5f;if(map.MapZ(mid)<z)low=mid;else high=mid;}
            return (low+high)*.5f;
        }
        private static float Slope(BodyLengthLayout map,float z)
            => map==null?1f:Mathf.Max(.001f,(map.MapZ(z+.001f)-map.MapZ(z-.001f))/.002f);
        internal static void Set(TrainCar car,BodyLengthLayout next,bool adoptSaved=false)
        {
            var owner=car.GetComponent<BodyLengthGadgets>();
            if(owner==null){if(next==null)return;owner=car.gameObject.AddComponent<BodyLengthGadgets>();}
            if(adoptSaved){owner.layout=next;return;}
            var custom=car.GetComponent<TrainCarCustomization>();
            if(custom==null){owner.layout=next;return;}
            var parent=custom.GetParentingTransform();
            if(parent==null)throw new InvalidOperationException("Native gadget parenting frame is unavailable.");
            var undo=new List<Action>();var apply=new List<Action>();
            var gadgets=custom.Customizers.OfType<GadgetBase>().Where(g=>g!=null).ToArray();
            foreach(var gadget in gadgets)
            {
                var part=gadget.transform;
                if(gadgets.Any(other=>other!=gadget&&part.IsChildOf(other.transform)))continue;
                // Mounted gadgets may be separate registered roots. Translate
                // the whole mount chain by its surface attachment displacement.
                var anchor=gadget;var visited=new HashSet<GadgetBase>();
                while(anchor.MountedOn!=null&&visited.Add(anchor))
                {var mount=anchor.MountedOn.GetComponent<GadgetBase>();if(mount==null)break;anchor=mount;}
                var point=parent.InverseTransformPoint(anchor.transform.position);
                float stock=Unmap(owner.layout,point.z);
                var mapped=point;mapped.z=next?.MapZ(stock)??stock;
                // Native Drillable produces holes along -gadget.forward. Map
                // that surface normal, then move/rotate the mount chain rigidly.
                var normal=parent.InverseTransformDirection(-anchor.transform.forward).normalized;
                var nextNormal=normal;nextNormal.z*=Slope(owner.layout,stock)/Slope(next,stock);nextNormal.Normalize();
                var turn=Quaternion.FromToRotation(normal,nextNormal);
                var original=part.localPosition;var rotation=part.localRotation;
                var targetPoint=mapped+turn*(parent.InverseTransformPoint(part.position)-point);
                var target=part.parent.InverseTransformPoint(parent.TransformPoint(targetPoint));
                var targetRotation=Quaternion.Inverse(part.parent.rotation)*parent.rotation*turn*Quaternion.Inverse(parent.rotation)*part.rotation;
                undo.Add(()=>{if(part!=null){part.localPosition=original;part.localRotation=rotation;}});
                apply.Add(()=>{part.localPosition=target;part.localRotation=targetRotation;});
            }
            foreach(var hole in custom.Holes.Where(h=>h!=null).ToArray())
            {
                var position=hole.transform.localPosition;var normal=hole.transform.localRotation*Vector3.forward;
                float stock=Unmap(owner.layout,position.z);
                var target=position;target.z=next?.MapZ(stock)??stock;
                var targetNormal=normal;targetNormal.z*=Slope(owner.layout,stock)/Slope(next,stock);targetNormal.Normalize();
                undo.Add(()=>custom.MoveHole(hole,position,normal));
                apply.Add(()=>custom.MoveHole(hole,target,targetNormal));
            }
            try{foreach(var action in apply)action();owner.layout=next;}
            catch{for(int i=undo.Count-1;i>=0;i--)undo[i]();throw;}
        }
    }
}
#endif
