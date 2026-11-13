# 3.0.3 rotation report — 13 November 2026 evening test

Investigation only. Production and installed files unchanged; no DV launch.
Installed core verified as 57EA68095B55193B0254EBA73FBEFC06B178210E9F9C2089D019479DE71A9623
(local implementation commit 1cde1ce).

## Observed evidence

James reports accumulating locomotive rotation during successive conversions.
The supplied 20261113-2150-40.0299765.mp4 shows the running-gear matrix cycling
beside the platform. Extracted contact frames are preserved privately under
build/rotation-3.0.3/contact.png. Do not derive physical rotation angles from
this perspective video or claim it identifies the responsible transform.

Player.log captured from the session ending 21:51:58 and structural JSON written
21:51:37 are preserved under build/rotation-3.0.3, with compact summary.json.
Latest report subject L-015, control L-083: 93/96 primary cases pass, 3 fail;
all six return-to-Erie cases pass. The report says finalStockRestored=true,
tenderPreferencesUnchanged=true, manualBodyConversionVerified=false.

Failures:
- Powered-tender 0-8-0: conversion refused. Nearby Player.log line 9933 gives the
  generic native-readiness warning. The guard combines speed, derail/explosion,
  throttle, driving force, wheel slip and wheel slide; current evidence does not
  identify the rejected value. Do not interpret this as James moving the loco
  or leaving the regulator open. Test timing/physics disturbance remains possible.
- 4-14-4 with ordinary AND powered tender: oilcup initialization fails. Log lines
  10476 and 10487 identify CreateBigEndCup -> SeatBigEndMarker refusing because
  no visible coupling-rod bearing was found. The generic report timeout is a
  consequence of this explicit construction failure, not evidence that more
  waiting would repair it. The failing side/pin/mesh is not recorded.

## Rotation: established limits and next narrow investigation

This run uses TrySwitchStructural -> TrySwitchStage2, not TrySwitchBodyLength.
It therefore does not call the new normalized-boiler transaction or attached
body-length tender relocation. That narrows this reproduction to the shared
gear-conversion/restoration path, native dynamics and any active mod interaction.
It does not prove which subsystem introduces the rotation.

The structural Capture/stock-restoration comparison records mechanical bindings,
counts, dimensions and presentation, but NOT root/body/bogie quaternion poses,
angular velocity, joint frame drift or suspension error. Its finalStockRestored
result cannot establish restored physical attitude. This is a confirmed coverage
gap. Neither the JSON nor log supplies enough pose data to name a rotation cause.

Reviewed native Bogie.SetupJointSettings and TrainMassController.UpdateTrainCarMass,
GeometryState restoration, stock-mass restoration, and oilcup mesh intersection.
No source-only hypothesis has been promoted to a confirmed physical cause.
In particular, do not blindly lock/reset the car rotation, force native joints,
relax the oilcup bearing validation, or blame boiler normalization.

Next bounded repair work should capture car/bogie poses and angular velocities,
joint anchors/axes and centre of mass before/after each switch and fixed tick;
abort the matrix on accumulating attitude drift. Report the exact readiness
predicate and failing oilcup side/pin/rod mesh. Use those measurements to isolate
repeated restore versus conversion, and extend the existing offline fixture at
that boundary. Do not turn this into a fleet audit. James owns any DV retry.

No fix or new acceptance is claimed from this inspection.
