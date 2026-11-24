#if B99_ALL_STANDARD && B99_STIRLING_SINGLE
using System.Linq;
namespace RearrangedS282
{
    internal partial class WheelRearranger
    {
        private StirlingPresentation stirlingPresentation;
        private StirlingCarryingGeometry stirlingCarrying;
        private StirlingOutlets stirlingOutlets;
        // Invoke after the legacy 2-2-2 selectors, before the existing native
        // Bogie.AxleInfo rebuild in TrySwitchStage2.
        private void ApplyStirlingCarryingGeometry()
        {
            if (!StirlingSingleActive) return;
            stirlingCarrying?.Dispose();
            stirlingCarrying = StirlingCarryingGeometry.Apply(loco, firstFrontAxle, firstRearAxle, secondRearAxle,
                firstFrontAxleSupport, firstFrontAxleSupportLOD, secondRearAxleSupport);
        }
        private void FinishStirlingPresentation()
        {
            if (!StirlingSingleActive) return;
            stirlingPresentation = StirlingPresentation.Attach(loco);
            stirlingPresentation.BindRunningGear(stirlingMotion.Where(m => m != null).SelectMany(m => m.Renderers));
            stirlingOutlets = StirlingOutlets.Attach(loco);
        }
        private void SuspendStirlingPresentation()
        {
            stirlingOutlets?.Dispose();
            stirlingOutlets = null;
            stirlingCarrying?.Dispose();
            stirlingCarrying = null;
            stirlingPresentation?.Dispose();
            stirlingPresentation = null;
        }
    }
}
#endif
