// Three-cylinder layouts, step 4 fixture: inside cylinder kinematics and clearances.
// Runs the production ThreeCylinderInsideLayout (pure geometry) through full
// revolutions in both directions. Clearances are checked in car metres for the
// high-speed Mikado, whose drive is scaled 1.2765 in y/z about driver 1
// (WheelRearranger.HighSpeedDrivers). Native references: drive transforms in
// evidence/pacific-hudson-valve-gear/native-animation.json, boiler BoilerAxisY 2.6096
// radius .65 (StirlingLayout), high-speed casing front z10.526 and pony at z10.878
// radius .325 (WheelRearranger.NativeCylinders). Rendering is not checked here.
using System;
using System.Collections.Generic;
using RearrangedS282;
using L = RearrangedS282.ThreeCylinderInsideLayout;

internal static class InsideLayoutChecks
{
    const float Anchor = 8.0018787f;
    // Each eight-coupled drive placement: car z = Offset + Scale * drive z, car y = Scale * drive y.
    // Stock 2-8-2 (native drive) and high-speed 2-8-2 (1.2765 about driver 1) as measured in game.
    // 1 Dec 2026 expansion to the conventional x-8-x whose cylinders follow the drive (ThreeCylinderPolicy;
    // the 6-8-6 and the 4-8-2 Express, at 1.11 set back from stock cylinders, are excluded):
    // drive frames from James's 11:50 structural report (linkageFrames), cylinder fronts and lead
    // axles from FleetRules, lead radii from WheelRearranger.NativeCylinders (4-8-0/2 .345, 4-8-4
    // .31). In the 4-8-x the lead bogie takes driver 1's place and driver 2
    // stays the crank axle. Casing fronts follow FleetRules' cylinder front for each placement.
    const float AdriaticScale = .8636f / .7121f;
    internal static readonly (string Name, float Scale, float Offset, float CasingFrontZ, (float Z, float R)[] Lead)[] Layouts =
    {
        ("stock Mikado", 1f, 0f, 10.22f, new[] { (10.55f, .355f) }),
        ("high-speed Mikado", 1.2765f, Anchor * (1f - 1.2765f), 10.526f, new[] { (10.878f, .325f) }),
        ("0-8-0 / 0-8-2 / 0-8-4", 1f, .32f, 10.54f, new (float, float)[0]),
        ("4-8-0 / 4-8-2", 1f, 0f, 10.22f, new[] { (8.30f, .345f), (10.60f, .345f) }),
        ("4-8-4 Northern", 1f, 0f, 10.22f, new[] { (8.30f, .31f), (10.60f, .31f) }),
        // James, 2 Dec 2026: full coverage will be 2-6-x, 2-8-x, 2-10-x and 2-12-x; these two are offered
        // since the same day (ThreeCylinderPolicy). Drive frames from the 3.1.0 structural report (linkageFrames): 2-10-x the native
        // drive with the native cylinders (steam connections z9.497, as the 2-8-x); 2-12-x the drive at z+1.1,
        // scale .84 (y and z), cylinder side a further TwelveSmallCylinderAdvanceM (.10) forward, so its casing
        // front is 1.1 + .84 x 10.22 + .10 (derived, not measured). Lead pony assumed at the stock place.
        // The 2-6-x (drive 1.11 about .7 m forward, cylinders at stock) cannot follow its drive: the inside
        // front cover would stand near z11.64, ahead of the buffer beam (z11.354); it waits for its own placement.
        ("2-10-0 / 2-10-2 / 2-10-4", 1f, 0f, 10.22f, new[] { (10.55f, .355f) }),
        ("2-12-0 / 2-12-2", .84f, 1.1f, 1.1f + .84f * 10.22f + .10f, new[] { (10.55f, .355f) }),
        // 28 Dec 2026: the 2-6-4 Adriatic draws the whole inside motion with its crank on the middle driver
        // (z5.60), one driver behind the drive frame's own, so the cylinder stays behind the outside casings.
        ("2-6-4 Adriatic", AdriaticScale, 5.60f - AdriaticScale * L.CrankAxleZ, 10.22f, new[] { (10.725f, .423f) }),
        ("2-6-4T Tank Engine", AdriaticScale, 5.25f - AdriaticScale * L.CrankAxleZ, 10.22f, new[] { (10.725f, .423f) }),
        // 31 Dec 2026: the 2-8-2T Mikado Tank, native size, its crank on the second driver (z5.30).
        ("2-8-2T Mikado Tank", 1f, 5.30f - L.CrankAxleZ, 10.22f, new[] { (10.725f, .423f) }),
    };
    // The two layouts the detailed-part solids were logged on (PartsChecks).
    internal static (string Name, float Scale, float Offset, float CasingFrontZ, (float Z, float R)[] Lead)[] Mikados => new[] { Layouts[0], Layouts[1] };
    static float Scale, Offset;
    internal static float CarY(float y) => y * Scale;
    internal static float CarZ(float z) => Offset + z * Scale;
    internal static float Car(float length) => length * Scale;
    static L.YZ Dir(float turns) { double a = 2 * Math.PI * turns; return new L.YZ(-(float)Math.Cos(a), (float)Math.Sin(a)); }

    internal static void Run(List<string> report)
    {
        foreach (var m in Layouts) Run(report, m.Name, m.Scale, m.Offset, m.CasingFrontZ, m.Lead);
    }

    static void Run(List<string> report, string name, float scale, float offset, float casingFrontZ, (float Z, float R)[] lead)
    {
        Offset = offset;
        Scale = scale;
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;
        void Near(float a, float b, string why, float tol) => C(Math.Abs(a - b) <= tol, why + $" ({a:G6} vs {b:G6})");

        // 1. Inside crank direction from the two outside cranks, both senses of rotation.
        foreach (float sense in new[] { 1f, -1f })
            for (int k = 0; k < 360; k++)
            {
                float right = sense * k / 360f, left = right + sense * 2f / 3f;
                var inside = L.InsideDirection(Dir(right), Dir(left));
                var expected = Dir(right + sense / 3f);
                Near(inside.Y, expected.Y, "Inside crank a third from both outside cranks (y)", 1e-4f);
                Near(inside.Z, expected.Z, "Inside crank a third from both outside cranks (z)", 1e-4f);
            }
        bool refused = false; try { L.InsideDirection(Dir(.1f), Dir(.6f)); } catch (InvalidOperationException) { refused = true; }
        C(refused, "Opposed (non three-cylinder) outside cranks refused");

        // 2. Kinematics over a revolution.
        float minS = float.MaxValue, maxS = float.MinValue;
        float rodOverAxle = float.MaxValue, pinToCrosshead = float.MaxValue;
        for (int k = 0; k < 3600; k++)
        {
            var pose = L.Solve(Dir(k / 3600f));
            var d = pose.Crosshead - pose.Pin;
            Near(d.Length, L.RodLength, "Rod keeps its length", 1e-4f);
            var off = pose.Crosshead - L.CrankCentre;
            Near(off.Y * L.Axis.Z - off.Z * L.Axis.Y, 0f, "Crosshead stays on the cylinder axis", 1e-5f);
            Near((pose.Pin - L.CrankCentre).Length, L.Throw, "Pin on the crank circle", 1e-5f);
            minS = Math.Min(minS, pose.S); maxS = Math.Max(maxS, pose.S);
            float y = L.RodHeightAt(pose, L.LeadingAxleZ);
            if (!float.IsNaN(y)) rodOverAxle = Math.Min(rodOverAxle, y - L.AxleY);
            pinToCrosshead = Math.Min(pinToCrosshead, pose.Crosshead.Z - pose.Pin.Z);
        }
        Near(minS, L.CrossheadRearS, "Crosshead rear limit is rod minus throw", 2e-4f);
        Near(maxS, L.CrossheadFrontS, "Crosshead front limit is rod plus throw", 2e-4f);
        Near(maxS - minS, 2f * L.Throw, "Crosshead travel equals the native stroke", 4e-4f);

        // 3. Fit: crosshead inside its guides, piston inside its cylinder, nothing past the cover.
        C(L.CrossheadRearS - L.CrossheadHalfLength >= L.GuideRearS + .02f, "Crosshead stays on the guides at back stroke");
        C(L.CrossheadFrontS + L.CrossheadHalfLength + .05f <= L.GuideFrontS, "Crosshead stops short of the rear cover");
        float pistonRear = L.CrossheadRearS + L.PistonOffset - L.PistonHalfThickness, pistonFront = L.CrossheadFrontS + L.PistonOffset + L.PistonHalfThickness;
        Near(pistonRear, L.CylinderRearS + L.CoverThickness, "Piston meets the rear cover face at back stroke", 1e-5f);
        Near(pistonFront, L.CylinderFrontS - L.CoverThickness, "Piston meets the front cover face at fore stroke", 1e-5f);

        if (name.StartsWith("2-6-4"))
        {   // Its leading coupled axle stands 2.25 m ahead of the crank axle, not at the native spacing.
            float axle = (5.60f + 2.25f - offset) / scale, lowest = float.MaxValue;
            for (int k = 0; k < 3600; k++) { float y = L.RodHeightAt(L.Solve(Dir(k / 3600f)), axle); if (!float.IsNaN(y)) lowest = Math.Min(lowest, y); }
            float bar = L.AxisHeightAt(axle) - (L.CrossheadHalfHeight + 2f * L.GuideHalfThickness) / L.Axis.Z;
            C(lowest - L.AxleY - L.AxleRadius - L.RodWebHalfHeight >= .02f / scale, $"{name}: inside rod passes over its own leading axle ({(lowest - L.AxleY - L.AxleRadius - L.RodWebHalfHeight) * scale * 1000:F0} mm)");
            C(bar - L.AxleY - L.AxleRadius >= .02f / scale, $"{name}: lower slidebar clears its own leading axle ({(bar - L.AxleY - L.AxleRadius) * scale * 1000:F0} mm)");
        }

        // 4. Clearances in car metres (high-speed Mikado).
        float rodAllowance = L.AxleRadius + L.RodWebHalfHeight + .02f / Scale;   // axle, rod web, 20 mm margin
        float rodClear = Car(rodOverAxle) - Car(L.AxleRadius + L.RodWebHalfHeight);
        C(rodOverAxle >= rodAllowance, $"Inside rod passes over the leading coupled axle ({rodClear * 1000:F0} mm)");
        float guideBottomAtAxle = L.AxisHeightAt(L.LeadingAxleZ) - (L.CrossheadHalfHeight + 2f * L.GuideHalfThickness) / L.Axis.Z;
        float guideClear = Car(guideBottomAtAxle - (L.AxleY + L.AxleRadius));
        bool guideOverAxle = L.AlongAxisAt(L.LeadingAxleZ) >= L.GuideRearS;
        C(!guideOverAxle || guideClear >= .02f, $"Lower slidebar clears the leading axle ({guideClear * 1000:F0} mm)");
        float bigEndGap = Car(pinToCrosshead) - Car(L.RodBigEndRadius + L.CrossheadHalfLength);
        C(bigEndGap >= .05f, $"Big end never reaches the crosshead ({bigEndGap * 1000:F0} mm)");
        var front = L.AxisPoint(L.CylinderFrontS);
        float coverTop = CarY(front.Y) + (Car(L.CylinderRadius) + .035f) * L.Axis.Z;   // cover flange (ThreeCylinderParts)
        float boilerBottom = 2.6096185f - .65f;
        C(coverTop <= boilerBottom - .05f, $"Cylinder stays below the boiler ({(boilerBottom - coverTop) * 1000:F0} mm)");
        float frontZ = CarZ(front.Z + (L.CylinderRadius + .012f) * L.Axis.Y);
        C(frontZ <= casingFrontZ, $"{name}: inside cylinder ends behind the outside casings' front (z{frontZ:F3})");
        foreach (var (ponyZ, ponyRadius) in lead)
        {
            float bottomAtPony = CarY(L.AxisHeightAt((ponyZ - Offset) / Scale) - L.CylinderRadius / L.Axis.Z);
            C(frontZ < ponyZ - ponyRadius || bottomAtPony >= ponyRadius + .1f, $"{name}: inside cylinder clears the lead axle at z{ponyZ:F2}");
        }
        float casingHalf = (L.CylinderRadius + .012f);
        C(casingHalf < L.WheelInnerFaceX - .2f, "Inside cylinder fits between the frames");
        float rearZ = CarZ(L.AxisPoint(L.CylinderRearS).Z), crossFront = CarZ(L.AxisPoint(L.CrossheadFrontS).Z), crossRear = CarZ(L.AxisPoint(L.CrossheadRearS).Z);
        C(crossRear > CarZ(7.6f) && crossFront < CarZ(9.0f), $"{name}: inside crosshead runs in line with the outside crossheads");

        report.Add("");
        report.Add($"Inside motion ({name}, car metres):");
        report.Add($"  crank axle 2 z{CarZ(L.CrankAxleZ):F3} y{CarY(L.AxleY):F3}, throw {Car(L.Throw):F3}, rod {Car(L.RodLength):F3}, incline 1 in {1f / L.Incline:F0}");
        report.Add($"  crosshead z{crossRear:F3}..{crossFront:F3}; cylinder z{rearZ:F3}..{frontZ:F3}, radius {Car(L.CylinderRadius):F3}");
        report.Add($"  clearances: rod over axle 1 {rodClear * 1000:F0} mm, slidebar over axle 1 {guideClear * 1000:F0} mm, big end to crosshead {bigEndGap * 1000:F0} mm, cylinder below boiler {(boilerBottom - coverTop) * 1000:F0} mm");
    }
}
