#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    // Metres in the native car frame, measured from B99 LocoS282A and LMS 1.1.9.
    // Front end stays fixed. Extended barrels retain a rigid sand-dome opening.
    internal sealed class BodyLengthLayout
    {
        internal const float RearCut=5.65f, FrontCut=8.55f, SandCentre=7.1785125f;
        internal readonly int Arrangement;
        internal readonly float Delta;
        internal float PilotOffset => BodyPhysicsProfile.PilotOffset(Arrangement);
        internal BodySectionMap Map => new BodySectionMap(RearCut,FrontCut,Delta);
        internal BodySectionMap[] StretchMaps
        {
            get
            {
                if(Delta<=0f)return new[]{Map};
                // Measured dome footprint in both LMS LODs: z6.4246..7.9375.
                // Share extension between the two adjacent bays, preserving
                // the opening and the dome's existing rigid translation.
                float rearDelta=Delta*((SandCentre-RearCut)/(FrontCut-RearCut));
                return new[]{new BodySectionMap(RearCut,6.40f,rearDelta),
                    new BodySectionMap(7.96f+rearDelta,FrontCut+rearDelta,Delta-rearDelta)};
            }
        }
        internal float RearShift => -Delta;
        internal float MapZ(float z)
        {foreach(var map in StretchMaps)z=map.MapZ(z);return z-Delta;}
        internal float SandShift => MapZ(SandCentre)-SandCentre;
        internal float BellShift => -Delta+(Delta < -1.5f ? -.3f : 0f);
        internal BodyLengthLayout(int arrangement,float delta){Arrangement=arrangement;Delta=delta;}

        internal static Transform Resolve(Transform root,string path)
        {
            var found=root.Find(path);if(found!=null)return found;
            const string prefix="[colliders]/";
            if(!path.StartsWith(prefix,StringComparison.Ordinal))return null;
            var relative=path.Substring(prefix.Length);
            // TrainCarColliders reparents collision/bogies to the car and the
            // player/item/camera groups to its separate interior during Awake.
            return root.Find(relative)??root.GetComponent<TrainCar>()?.interior?.Find(relative);
        }

        internal static BodyLengthRecipe ForManual(int id)
        {
            if(!BodyPhysicsProfile.NeedsBody(id))return null;
            BodyLengthRecipe.EnsureNative();
            return BodyLengthRecipe.Native(id);
        }
    }
}
#endif
