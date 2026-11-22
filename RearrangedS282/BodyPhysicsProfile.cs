using System;

namespace RearrangedS282
{
    // Approved fleet dimensions; geometry/density mass estimates are owned separately.
    internal static class BodyPhysicsProfile
    {
        internal const int Revision = 1;
        internal const float AlternateTrailingAdvanceM = .859f;
        internal const float ZeroLeadingAdvanceM = .50f;
        internal const float HudsonTrailingSetbackM = .345f;
        private static readonly float[] deltas = {
            // 18 Nov 2026 fleet rules (James): set from evidence/structural-matrix-tests
            // FleetRules.cs. Keep previously saved recipes eligible in NeedsBody.
            -1f,.15f,.95f,.10f,.56f,1.79f+HudsonTrailingSetbackM,-1.25f,0f,.5f,-1.23f,0f,.5f,.219f,1.419f,1.919f,.27f, // 0..15
            .7f,1.29f,.32f,1f,1.5f,.32f,1f,1.5f,1.52f,2.2f,2.7f,.67f,.67f,1.25f,2.15f,1.14f, // 16..31 (31: 2-4-4-2, cab above the rear truck)
            1.54f,0f,-2.196f,-1f,-2f,2.145f,1.6f,3.77f,2f,3.461f,3.292f,2f,-1.538f,2f,6.883f,2f,1.66f,.70f,3.769f,.70f-AlternateTrailingAdvanceM,1.572f,2.706f
        };
        internal static float Delta(int id)
        {
            if (!WheelArrangement.IsSupportedId(id) || id >= deltas.Length)
                throw new ArgumentOutOfRangeException(nameof(id));
            return deltas[id] - (WheelArrangement.IsZeroLeadingConventional(id) ? ZeroLeadingAdvanceM : 0f);
        }
        internal static float Diameter(int id,float stockDiameter)
        {
#if B99_STIRLING_SINGLE
            if(id==36)return 2f*StirlingLayout.BoilerRadius;
#endif
            return stockDiameter;
        }
        internal static float VolumeRatio(int id,float stockDiameter,float stockLength)
        {float d=Diameter(id,stockDiameter)/stockDiameter;return d*d*(stockLength+Delta(id))/stockLength;}
        // James, 22 Nov 2026: the 0-x-x pilot, steps and front coupling stay at the stock
        // position (the legacy .47 m setback put the steps inside the advanced cylinders).
        // The offset remains part of the body-recipe layout; every arrangement now uses 0.
        internal static float PilotOffset(int id) => 0f;
        // The seven conventional 0-x-x had a physical body through their pilot setback;
        // keep them eligible so their saved recipes still restore (the 0-8-4's Delta is 0).
        internal static bool NeedsBody(int id) => Delta(id)!=0f || PilotOffset(id)!=0f || WheelArrangement.IsZeroLeadingConventional(id);
        internal static float VolumeLitres(float diameter,float length,float capacityMultiplier)
        {
            Positive(diameter);Positive(length);Positive(capacityMultiplier);
            float radius=diameter*.5f;
            return (float)Math.PI*radius*radius*length*capacityMultiplier*1000f;
        }
        private static void Positive(float value)
        {if(float.IsNaN(value)||float.IsInfinity(value)||value<=0f)throw new ArgumentOutOfRangeException(nameof(value));}
    }
}
