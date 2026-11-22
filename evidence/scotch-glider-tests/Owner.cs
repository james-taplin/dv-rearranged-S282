using UnityEngine;
namespace RearrangedS282 {
    internal sealed class SplitFixture {
        internal Vector3 Cylinders;
        internal void MoveCylinders(Vector3 p) { Cylinders=p; }
    }
    // Mirrors BodyPhysicsProfile.AlternateTrailingAdvanceM (4-6-2 Alternate).
    internal static class BodyPhysicsProfile { internal const float AlternateTrailingAdvanceM = .859f; }
    internal partial class WheelRearranger {
        internal SplitFixture splitS282A=new SplitFixture();
        internal Transform lfCrossheadBracket,rfCrossheadBracket;
        internal Transform firstRearAxle,secondRearAxle,secondRearAxleSupport;
        internal Transform firstFrontAxle,secondFrontAxle;
        // Mirrors WheelRearranger.LargeDriverClearance.ReservoirClearDriverScale.
        internal const float ReservoirClearDriverScale = 1.11f;
        internal void ApplyScotchFixture()=>ApplyScotchGliderGeometry();
        internal void ApplyAlternateFixture()=>ApplyScotchGliderGeometry(alternate: true);
    }
}
