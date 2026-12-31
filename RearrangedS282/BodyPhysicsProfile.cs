using System;

namespace RearrangedS282
{
    // Approved fleet dimensions; geometry/density mass estimates are owned separately.
    internal static class BodyPhysicsProfile
    {
        internal const int Revision = 1;
        internal const float AlternateTrailingAdvanceM = .859f;
        internal const float ZeroLeadingAdvanceM = .50f;
        // James, 23 Nov 2026: the 0-x-x switchers' drivers (and everything behind them, with the cab) sit this far
        // back from the advanced cylinders, so the front tyre keeps at least the native S282's .089 m to the casing.
        internal const float ZeroLeadingDriverSetbackM = .18f, ZeroTwelveDriverSetbackM = .124f;
        // James, 3 Dec 2026 (3.1.2): on the conventional 0-x-x the cylinders go further forward, close behind the
        // moved front steps (ThreeCylinderFrontSteps), and the drivers follow part of the way (the motion is
        // retargeted across the difference); the wheelbase is unchanged and the cab keeps its place relative to the
        // rear axle (Delta, through ZeroDriverSetback). First on the 0-8-x, then (same day) the 0-10-x and 0-12-0.
        // Each cylinder advance is the largest that leaves the moved steps at least .05 m clear
        // (evidence/step-clearance-tests); the cylinders clip the outboard pilot platform (rear edge z10.70),
        // accepted for now (James: "clip for now").
        internal const float ZeroEightCylinderForwardM = .50f, ZeroEightDriverForwardM = .25f;
        internal const float ZeroTwelveCylinderForwardM = .50f, ZeroTwelveDriverForwardM = .25f;
        internal static float ZeroCylinderForward(int id) => !WheelArrangement.IsZeroLeadingConventional(id) ? 0f
            : id == (int)WheelArrangementType.s0120 ? ZeroTwelveCylinderForwardM : ZeroEightCylinderForwardM;
        internal static float ZeroDriverForward(int id) => !WheelArrangement.IsZeroLeadingConventional(id) ? 0f
            : id == (int)WheelArrangementType.s0120 ? ZeroTwelveDriverForwardM : ZeroEightDriverForwardM;
        internal static float ZeroDriverSetback(int id) => !WheelArrangement.IsZeroLeadingConventional(id) ? 0f
            : (id == (int)WheelArrangementType.s0120 ? ZeroTwelveDriverSetbackM : ZeroLeadingDriverSetbackM) - ZeroDriverForward(id);
        internal const float HudsonTrailingSetbackM = .345f;
        // James, 16 Dec 2026: on the 2-12-2 and 4-12-2 the Model Tweaks Delta trailing truck's frame reached into
        // the last driver. The trailing axle goes back this far (his side-view mark) and the body stretches by the
        // same amount, so the cab keeps its place relative to the rear axle.
        internal const float TwelveTrailingSetbackM = .55f;
        // The Erie's last driver moves back this far with the Great Northern-size drivers (z-0.35 to -2.32).
        internal const float ErieDriverGrowthM = 1.97f;
        // James, 23 Nov 2026: Mogul and Prairie drivers 4 cm further back (front tyre to casing .057 -> .097 m; the rod spacing rounds to 1 cm); cab follows.
        internal const float MogulDriversBackM = .04f, PrairieDriversBackM = .04f;
        // The 0-8-8-0 and 0-6-6-0 move their engines this far back from the front cylinders (which stay) for the same gap.
        internal const float AngusDriversBackM = .225f, TrucklessMalletDriversBackM = .25f;
        // James, 3 Dec 2026 (3.1.2): the articulated 0-8-8-0, 0-6-6-0 and 0-2-2-2-0 take the conventional 0-x-x's front:
        // front cylinders this far forward toward the moved steps (5 cm kept, the pilot platform may clip), every engine
        // this far forward with wheelset spacing and driver scale unchanged, and the cab following the engines (Delta).
        internal const float ArticulatedZeroCylinderForwardM = .50f, ArticulatedZeroDriverForwardM = .25f;
#if B99_TURBINE_TRIAL
        // 6 December side-view marks: driver rim +.28 m and casing +.68 m
        // from 3.2.0.16. Carry the body with the engines and make room at the truck.
        internal const float FatFellowEngineAdvanceM = .63f;
        internal const float FatFellowCylinderLeadM = .40f;
        internal const float FatFellowBodyAdvanceM = 2.03f;
        internal const float FatFellowPilotAdvanceM = 2.55f;
        internal const float FatFellowBodyDeltaM = 6.422f;
#endif
        private static readonly float[] deltas = {
            // 18 Nov 2026 fleet rules (James): set from evidence/structural-matrix-tests
            // FleetRules.cs. Keep previously saved recipes eligible in NeedsBody.
            -1f,.15f,.95f,.60f,.56f,1.79f+HudsonTrailingSetbackM,-1.25f,0f,.5f,-1.23f,0f,.5f,.219f,1.419f,1.919f,.27f, // 0..15
            .7f,1.29f,.32f,1f,1.5f,.32f,1f,1.5f,1.52f,2.2f,2.7f,.67f,.67f,1.25f+TwelveTrailingSetbackM,2.15f+TwelveTrailingSetbackM,1.14f, // 16..31 (31: 2-4-4-2, cab above the rear truck)
            1.54f,0f,-2.196f+MogulDriversBackM,-1f,-2f,2.145f,1.6f,3.77f,2f-ArticulatedZeroDriverForwardM,3.461f+AngusDriversBackM-ArticulatedZeroDriverForwardM,3.292f,2f+ErieDriverGrowthM,-1.538f+PrairieDriversBackM,2f,6.883f,2f,1.66f,.70f,3.769f,.70f-AlternateTrailingAdvanceM,1.572f+TrucklessMalletDriversBackM-ArticulatedZeroDriverForwardM,2.706f,
            -2f, // 54: 4-2-2 Stirling Single, the Super Single body with a lead bogie
            4.278f, // 55: 2-8-8-2 Simple Simon, cab front at the front of the trailing wheel (as the 2-10-10-2)
#if B99_TURBINE_TRIAL
            2.40f, // 56: 6-8-6 Turbine
            FatFellowBodyDeltaM, // 57: cab face centred over the rear carrying truck
            1.05f, // 58: 2-6-4 Adriatic, cab front over the rear trailing axle
            .30f, // 59: tank barrel only. Bunker has a separate rear anchor.
            .30f, // 60: 2-8-2T Mikado Tank, the same body
#endif
        };
        internal static float Delta(int id)
        {
            if (!WheelArrangement.IsSupportedId(id) || id >= deltas.Length)
                throw new ArgumentOutOfRangeException(nameof(id));
            return deltas[id] - (WheelArrangement.IsZeroLeadingConventional(id) ? ZeroLeadingAdvanceM : 0f) + ZeroDriverSetback(id);
        }
        internal static float Diameter(int id,float stockDiameter)
        {
#if B99_TURBINE_TRIAL
            if(WheelArrangement.IsFatFellow(id))return stockDiameter+2f*WideBoilerBarrel.RadialGrowth;
#endif
#if B99_STIRLING_SINGLE
            if(WheelArrangement.IsSingleDriver(id))return 2f*StirlingLayout.BoilerRadius;
#endif
            return stockDiameter;
        }
        internal static float VolumeRatio(int id,float stockDiameter,float stockLength)
        {float d=Diameter(id,stockDiameter)/stockDiameter;return d*d*(stockLength+Delta(id))/stockLength;}
        // Physical pilot movement is independent of boiler stretch and rear anchoring.
        internal static float PilotOffset(int id) =>
#if B99_TURBINE_TRIAL
            WheelArrangement.IsFatFellow(id) ? FatFellowPilotAdvanceM : 0f;
#else
            0f;
#endif
        internal static float BodyAdvance(int id) =>
#if B99_TURBINE_TRIAL
            WheelArrangement.IsFatFellow(id) ? FatFellowBodyAdvanceM : 0f;
#else
            0f;
#endif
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
