#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    // Metres in the native car frame, measured from B99 LocoS282A and LMS 1.1.9.
    // Front end stays fixed. Extended barrels retain a rigid sand-dome opening.
    internal sealed class BodyLengthLayout
    {
        internal const float RearCut=BoilerStretch.RearCut, FrontCut=BoilerStretch.FrontCut, SandCentre=BoilerStretch.SandCentre;
        internal readonly int Arrangement;
        internal readonly float Delta;
        internal float PilotOffset => BodyPhysicsProfile.PilotOffset(Arrangement);
        internal BodySectionMap Map => new BodySectionMap(RearCut,FrontCut,Delta);
        // The boiler seam is held rigid in both directions (BoilerStretch).
        internal BodySectionMap[] StretchMaps { get; }
        internal float RearShift => -Delta;
        internal float MapZ(float z)
        {foreach(var map in StretchMaps)z=map.MapZ(z);return z-Delta;}
        internal float SandShift => MapZ(SandCentre)-SandCentre;
        // The whistle and safety valves share the rigid span ahead of the rear cuts.
        internal const float WhistleCentre = 4.49f;
        internal float WhistleSectionShift => Delta > 0f ? MapZ(WhistleCentre) - WhistleCentre : RearShift;
        // The bell (s282a_bell z 5.23..5.55) moves with its rigid boiler span.
        // Shortening keeps the native rigid rear move and its extra setback.
        internal const float BellCentre=5.39f;
        internal float BellShift => Delta > 0f ? MapZ(BellCentre)-BellCentre : -Delta+(Delta < -1.5f ? -.3f : 0f);
        internal float StretchFront => BoilerStretch.StretchFront(Delta);
        internal BodyLengthLayout(int arrangement, float delta)
        {
            Arrangement = arrangement;
            Delta = delta;
            StretchMaps = BoilerStretch.Maps(delta);
        }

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
