#if B99_ALL_STANDARD
using System;
using UnityEngine;

namespace RearrangedS282
{
    // Metres in the native car frame, measured from B99 LocoS282A and LMS 1.1.9.
    // Cab/firebox/rear anchor stay fixed. The plain barrel bay is 2.90 m long.
    internal sealed class BodyLengthLayout
    {
        internal const float RearCut=5.65f, FrontCut=8.55f, SandCentre=7.1785125f;
        internal readonly int Arrangement;
        internal readonly float Delta;
        internal BodySectionMap Map => new BodySectionMap(RearCut,FrontCut,Delta);
        internal float SandShift => Map.MapZ(SandCentre)-SandCentre;
        internal float BellShift => Delta < -1.5f ? -.3f : 0f;
        internal float GiantDriverShift => Arrangement==36?-.25f:0f;
        internal bool RaisedReservoirs => Arrangement==0||Arrangement==34;
        internal const float ReservoirOut=.40f, ReservoirRise=.75f, ReservoirBack=.1f;
        internal const float ReservoirCentreX=.794964f, ReservoirCentreY=1.834229f;
        internal Vector3 ReservoirOffset(float carX) => RaisedReservoirs
            ? new Vector3(Mathf.Sign(carX)*ReservoirOut,ReservoirRise,-ReservoirBack):Vector3.zero;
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
            if(!BodyLengthPresets.TryGetInitialTest(id,out var preset)||preset==BodyLengthPreset.Stock)return null;
            BodyLengthRecipe.EnsureNative();
            return BodyLengthRecipe.Native(id);
        }
    }
}
#endif
