#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    // Metres in the native car frame, measured from B99 LocoS282A and LMS 1.1.9.
    // Extended barrels retain a rigid sand-dome opening.
    internal sealed class BodyLengthLayout
    {
        internal const float RearCut=BoilerStretch.RearCut, FrontCut=BoilerStretch.FrontCut, SandCentre=BoilerStretch.SandCentre;
        internal readonly int Arrangement;
        internal readonly float Delta;
        internal float PilotOffset => BodyPhysicsProfile.PilotOffset(Arrangement);
        internal float BodyAdvance => BodyPhysicsProfile.BodyAdvance(Arrangement);
        internal BodySectionMap PilotStretch { get; }
        internal BodySectionMap Map => new BodySectionMap(RearCut,FrontCut,Delta);
        // The boiler seam is held rigid in both directions (BoilerStretch).
        internal BodySectionMap[] StretchMaps { get; }
        internal float CouplingShift => Arrangement == (int)WheelArrangementType.s264T ? -2.485f : RearShift;
        internal float RearShift => BodyAdvance - Delta;
        internal float MapBodyZ(float z)
        {
            foreach (var map in StretchMaps) z = map.MapZ(z);
            return z + RearShift;
        }
        internal float MapZ(float z)
        {
            z = MapBodyZ(z);
            return PilotStretch?.MapZ(z) ?? z;
        }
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
            // Stretch the measured footplate up to the rear of the buffer beam.
            if (PilotOffset != BodyAdvance)
                PilotStretch = new BodySectionMap(10.70f + BodyAdvance, 11.35f + BodyAdvance, PilotOffset - BodyAdvance);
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
