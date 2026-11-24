using System;
using System.Text.Json;
using RearrangedS282;

int checks = 0;
double worstLengthError = 0, smallestGuideMargin = double.PositiveInfinity;
void Require(bool condition, string message)
{
    checks++;
    if (!condition) throw new InvalidOperationException(message);
}
Require(Math.Abs(StirlingLayout.DriverY - StirlingLayout.DriverRadius - StirlingLayout.RailY) < 1e-6, "Tread no longer meets native rail.");
Require(Math.Abs(StirlingLayout.DriverY + StirlingLayout.DriverRadius - StirlingLayout.BoilerCrownY) < 1e-6, "Driver crown differs from boiler crown.");
Require(StirlingLayout.DriverZ - StirlingLayout.DriverRadius > 3.89f, "Trial driver exceeds retained rear clearance envelope.");
Require(StirlingLayout.DriverZ + StirlingLayout.DriverRadius < 7.16f, "Trial driver exceeds retained front clearance envelope.");
// Fit choices against measured native wheel flange and shortened firebox skin.
Require(StirlingLayout.RearCarryingZ > 2.799f && StirlingLayout.RearCarryingZ < 4.893f, "Rear axle is outside the measured short firebox span.");
Require(StirlingLayout.DriverZ - StirlingLayout.DriverRadius - StirlingLayout.RearCarryingZ - StirlingLayout.RearCarryingRadius * StirlingLayout.FlangeRatio > .40f, "Rear carrying flange lacks the selected 400mm longitudinal driver gap.");
Require(StirlingLayout.FrontCarryingZ - (StirlingLayout.CylinderZ + StirlingLayout.CylinderLength * .5f + .016f) > .25f, "Leading axle is not ahead of the new cylinder cover.");
foreach (var (capsule, tread) in new[] { (StirlingLayout.FrontCapsuleRadius, StirlingLayout.FrontCarryingRadius), (StirlingLayout.RearCapsuleRadius, StirlingLayout.RearCarryingRadius) })
    Require(capsule < tread && capsule > tread - .03f, "Carrying capsule no longer fits its spoked wheel tread.");
Require(Math.Abs(StirlingLayout.FrontCarryingRadius - .8f * StirlingLayout.RearCarryingRadius) < 1e-6, "Front carrying wheel is not 80% of the rear (James, 24 Nov 2026).");
Require(StirlingLayout.FrontCarryingZ + StirlingLayout.FrontCarryingRadius * StirlingLayout.FlangeRatio < 11.1f, "Front carrying flange reaches the native cowcatcher.");
Require(Math.Abs(StirlingLayout.CylinderCockY - (StirlingLayout.DriverY - StirlingLayout.CylinderRadius - .03f)) < 1e-6, "Cylinder cock no longer seats beneath its barrel.");
Require(StirlingLayout.DriverY + StirlingLayout.CrankThrow + StirlingLayout.RodBigEndRadius < 2.1581221f - .01f, "Substantial big end reaches the guard's lower bead.");
Require(StirlingLayout.RodSmallEndRadius < .115f - .0275f - .01f, "Substantial small end reaches a slidebar.");
Require(StirlingLayout.CylinderCockRearZ > StirlingLayout.CylinderZ - StirlingLayout.CylinderLength * .5f && StirlingLayout.CylinderCockFrontZ < StirlingLayout.CylinderZ + StirlingLayout.CylinderLength * .5f, "Cylinder cock lies outside the cylinder ends.");
double minSlider = double.PositiveInfinity, maxSlider = double.NegativeInfinity;
for (int side = 0; side < 2; side++)
for (int step = 0; step < 1440; step++)
{
    // The right-side phase leads by a quarter revolution; reversing simply
    // traverses these exact same poses backwards. The runtime reads native
    // quaternions and does not integrate this test clock.
    double phase = 2 * Math.PI * step / 1440 + side * Math.PI / 2;
    float pinY = StirlingLayout.DriverY - (float)Math.Cos(phase) * StirlingLayout.CrankThrow;
    float pinZ = StirlingLayout.DriverZ - (float)Math.Sin(phase) * StirlingLayout.CrankThrow;
    float sliderZ = StirlingLayout.SliderZ(pinY, pinZ);
    double dy = StirlingLayout.DriverY - pinY, dz = sliderZ - pinZ;
    double actualLength = Math.Sqrt(dy * dy + dz * dz);
    double error = Math.Abs(actualLength - StirlingLayout.RodLength);
    worstLengthError = Math.Max(worstLengthError, error);
    Require(error < 1e-6, "Rigid connecting rod changed length.");
    Require(dz > 0, "Slider selected the rearward branch.");
    double rearMargin = sliderZ - .11 - StirlingLayout.GuideRearZ;
    double frontMargin = StirlingLayout.GuideFrontZ - sliderZ - .11;
    smallestGuideMargin = Math.Min(smallestGuideMargin, Math.Min(rearMargin, frontMargin));
    Require(rearMargin > .05 && frontMargin > .05, "Crosshead runs off a slidebar.");
    Require(sliderZ + 1.40 < StirlingLayout.CylinderZ + StirlingLayout.CylinderLength * .5f,
        "Piston rod emerges from front cylinder cover.");
    Require(sliderZ + 1.40 > StirlingLayout.CylinderZ - StirlingLayout.CylinderLength * .5f,
        "Piston rod loses cylinder engagement.");
    minSlider = Math.Min(minSlider, sliderZ); maxSlider = Math.Max(maxSlider, sliderZ);
}
Require(Math.Abs(maxSlider - minSlider - 2 * StirlingLayout.CrankThrow) < 2e-6, "Stroke no longer matches the crank diameter.");
foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, StirlingLayout.DriverY + StirlingLayout.RodLength + .01f })
{
    bool refused = false;
    try { StirlingLayout.SliderZ(invalid, StirlingLayout.DriverZ); }
    catch (ArgumentOutOfRangeException) { refused = true; }
    catch (InvalidOperationException) { refused = true; }
    Require(refused, "Invalid or unreachable crank pin accepted.");
}
Console.WriteLine(JsonSerializer.Serialize(new {
    passed = true, checks, poses = 2880, wheelDiameterM = 2 * StirlingLayout.DriverRadius,
    crownY = StirlingLayout.BoilerCrownY, railY = StirlingLayout.RailY,
    connectingRodLengthM = StirlingLayout.RodLength, strokeM = maxSlider - minSlider,
    worstLengthErrorM = worstLengthError, minimumCrossheadGuideEndMarginM = smallestGuideMargin,
    scope = "Production layout and slider formula, full two-side cycle; no Unity hierarchy, rendered-clearance, save/reload or gameplay acceptance."
}, new JsonSerializerOptions { WriteIndented = true }));
