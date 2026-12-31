using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using RearrangedS282;

// James's fleet appearance rules (18 Nov 2026), checked on a side-view model of
// every arrangement in car z (front +). Conventional layouts are rebuilt from
// the constants read back out of WheelRearranger*.cs; articulated and bespoke
// layouts use the positions the game logs for them (Player.log, 3.0.7.5).
// Native datums (build/body-length-real-0.3.0/measurement, LMS split export):
// rear bogie z3.2, front bogie z8.0, driver tread radius .7121 and native
// drive-local wheel z 8.0019/6.3026/4.7495/3.1960 (fifth/sixth clones 1.65/.1),
// cab collision front z.9558, LMS cylinder z8.803..10.22.
internal static class FleetRules
{
    internal sealed class Wheel { internal float Z, R; internal Wheel(float z, float r) { Z = z; R = r; } }
    internal sealed class Layout
    {
        internal int Id; internal string Source = "source";
        internal List<Wheel> Lead = new(), Drivers = new();
        internal List<(string Option, List<Wheel> Wheels)> Trailing = new();
        internal float? CylRear, CylFront;
        internal float GuideAdvance;
        internal bool LeadAheadOfCylinders, CabBetweenTrailingAxles, WheelFrontAtCab, CylinderAtStock, CylindersMidAxles, TrailingUnderBunker;
        internal float FrontLeadSetBack;
        internal bool LeadCentredOnPilot; internal float ExpectDriverDiameter; internal float? LeadTreadDiameter; internal float ExpectLeadTread = .65f;
        internal float? ExpectCylRear, ShortGapAllowed;
        internal float Off, Scale = 1; internal bool GuideMapped;
    }

    internal const float NativeTyreGap = 8.803f - (8.0019f + .7121f);
    static readonly int[] TyreGapIds = { 6, 7, 8, 18, 19, 20, 27, 34, 44, 41, 52, 58, 59, 60 };
    internal const float PilotBeamRearZ = 11.23f; // lowest vertices of the LMS s282a_pilot_frame (z11.23..11.36, y < .3)
    const float RearBogie = 3.2f, FrontBogie = 8.0f, Tread = .7121f, CabFront = .9558f, CylNativeRear = 8.803f, CylLength = 1.417f;
    static readonly float[] Native = { 8.0019f, 6.3026f, 4.7495f, 3.1960f, 1.65f, .1f };
    // Single trailing axle: no deeper under the cab than the stock 2-8-2 (0.286 m).
    const float GuideRearZ = 7.07f, GuideFrontZ = 8.92f, GuidePlate = .14f, GuideDriverClearance = .05f, MinGuideLength = 1.4f;
    internal const float TrailingGap = .40f, MaxCabGap = .35f, BogieLag = .25f, StraddleClear = .15f, SingleAxleUnderCab = .30f;

    static string src;
    static Match Method(string name, string parameters = "")
    {
        var head = Regex.Match(src, "void " + name + @"\(" + Regex.Escape(parameters) + @"\)\s*\{");
        if (!head.Success) throw new Exception("Fleet model cannot find " + name);
        int depth = 1, i = head.Index + head.Length;
        for (; i < src.Length && depth > 0; i++) { if (src[i] == '{') depth++; else if (src[i] == '}') depth--; }
        string body = src.Substring(head.Index + head.Length, i - 1 - (head.Index + head.Length));
        return Regex.Match(body, @"^(?<b>[\s\S]*)$");
    }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    // Last assignment wins, as at runtime.
    static (float z, float y)? Axle(string body, string axle)
    {
        var all = Regex.Matches(body, axle + @"(?:\.transform)?\.localPosition = new Vector3\(\s*[^,]+,\s*(?<y>-?[0-9.]+)f,\s*(?<z>-?[0-9.]+)f\)");
        if (all.Count == 0) return null;
        var m = all[all.Count - 1];
        return (F(m.Groups["z"].Value), F(m.Groups["y"].Value));
    }
    static float AxleScale(string body, string axle)
    {
        var m = Regex.Match(body, axle + @"(?:\.transform)?\.localScale = new Vector3\(1, (?<s>[0-9.]+)f");
        return m.Success ? F(m.Groups["s"].Value) : 1f;
    }
    static (float off, float scale) Drive(string method)
    {
        string b = Method(method).Groups["b"].Value;
        var p = Regex.Match(b, @"driveR\.localPosition = new Vector3\(0, 0, (?<z>-?[0-9.]+)f\)");
        var s = Regex.Match(b, @"driveR\.localScale = new Vector3\(1, (?<s>[0-9.]+)f");
        return (p.Success ? F(p.Groups["z"].Value) : 0f, s.Success ? F(s.Groups["s"].Value) : 1f);
    }
    static List<Wheel> Trail(string method)
    {
        string b = Method(method).Groups["b"].Value;
        var list = new List<Wheel>();
        foreach (var axle in new[] { "firstRearAxle", "secondRearAxle", "thirdRearAxle" })
        {
            var a = Axle(b, axle); if (a == null) continue;
            float r = a.Value.y * (axle == "firstRearAxle" ? 1f : AxleScale(b, axle)) / (axle == "firstRearAxle" ? 1f : 1f);
            // Axle y on the rail is its tread radius (scaled pony wheels set y with their scale).
            list.Add(new Wheel(RearBogie + a.Value.z, a.Value.y));
        }
        return list;
    }
    static float Switch(string method, string kind)
    {
        var head = Regex.Match(src, @"float " + method + @"\(int id\)\s*\{[\s\S]*?\n\s*\}\s*\n");
        if (!head.Success) throw new Exception("Fleet model cannot find " + method);
        // A literal, optionally plus a BodyPhysicsProfile constant (the same constant that moves the cab).
        var m = Regex.Match(head.Value, @"case WheelArrangementType\." + kind + @": return (?<v>-?[0-9.]+)f(?:\s*\+\s*BodyPhysicsProfile\.(?<k>\w+))?;");
        if (!m.Success) throw new Exception("Fleet model cannot read " + method + " for " + kind);
        float v = F(m.Groups["v"].Value);
        if (m.Groups["k"].Success)
            v += (float)typeof(BodyPhysicsProfile).GetField(m.Groups["k"].Value, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public).GetRawConstantValue();
        return v;
    }

    // Rear-engine last-driver z of a BigMallet layout at BigMalletDriverScale, from the native datums
    // (MeasureBigMallet): front cylinder face fixed at 10.22 + extra, 0.1 m engine gap.
    static float BigRear(int front, int rear, float extra, bool trailing, string scaleName = "BigMalletDriverScale", float back = 0f)
    {
        float s = Const(scaleName), r = Tread * s;
        float FO = 10.22f + extra - s * 10.22f - back, FL = FO + s * Native[front - 1];
        float RCF = FL - r - .1f, RO = RCF - s * 10.22f;
        return RO + s * Native[rear - 1];
    }
    static float Const(string name)
    {
        var m = Regex.Match(src, @"\b" + name + @"\s*=\s*(?<v>-?[0-9.]+)f");
        if (!m.Success) throw new Exception("Fleet model cannot read " + name);
        return F(m.Groups["v"].Value);
    }

    static Layout Conventional(int id)
    {
        var t = (WheelArrangementType)id; string n = t.ToString();
        var L = new Layout { Id = id };
        // Leading trucks (ApplyLegacyGeometry dispatcher).
        string[] pony = { "s260", "s262", "s240", "s280", "s282", "s284", "s280Big", "s282Big", "s284Big", "s2100", "s2102", "s2104", "s2120", "s2122" };
        string[] four = { "s4100", "s4102", "s4104", "s4122", "s482Big" };
        string[] proper = { "s404", "s440", "s442", "s444", "s460", "s462", "s462Scotch", "s462Alternate", "s464", "s480", "s482", "s484" };
        bool centredFourCoupled = n == "s440" || n == "s442" || n == "s444";
        var hide = Method("HideLeadingWheels").Groups["b"].Value;
        var firstLead = Axle(hide, "firstFrontAxle").Value;
        if (pony.Contains(n)) L.Lead.Add(new Wheel(FrontBogie + firstLead.z, firstLead.y));
        if (n == "s280Big" || n == "s282Big" || n == "s284Big")
        {   // James, 23 Nov 2026: 65 cm tread pony wheel, midway between the cylinders' front face and the cowcatcher's rear cross-member.
            var hsf = Regex.Match(src, @"HighSpeedLeadWheelScaleFactor = (?<a>[0-9.]+)f / (?<b>[0-9.]+)f");
            float factor = hsf.Success ? F(hsf.Groups["a"].Value) / F(hsf.Groups["b"].Value) : 1f;
            var m = Regex.Match(src, @"HighSpeedLeadForwardM = (?<v>[0-9.]+)f");
            L.Lead[0].Z += m.Success ? F(m.Groups["v"].Value) : 0f; L.Lead[0].R *= factor;
            L.LeadTreadDiameter = 2f * .355f * factor; L.ExpectLeadTread = .65f; L.LeadCentredOnPilot = true;
        }
        foreach (var (list, method) in new[] { (four, "ShowFourLeadingWheels"), (proper, "ShowProper4LeadingWheels") })
        {
            if (!list.Contains(n)) continue;
            var b = Method(method).Groups["b"].Value;
            var a1 = Axle(b, "firstFrontAxle") ?? firstLead;
            var a2 = Axle(b, "secondFrontAxle");
            float second = a2?.z ?? ProperSecond(method), secondY = a2?.y ?? .36f;
            var explicitSecond = Regex.Matches(b, @"secondFrontAxle\.localPosition = new Vector3\(secondFrontAxle\.localPosition\.x, secondFrontAxle\.localPosition\.y, (?<z>-?[0-9.]+)f\)");
            if (a2 == null && explicitSecond.Count > 0) second = F(explicitSecond[explicitSecond.Count - 1].Groups["z"].Value);
            // ApplyScaledLeadBogie pulls the rear bogie axle forward afterwards.
            // 3 Dec 2026: search only ScaledLeadBogieRearAxleZ itself. The first "case ...: return" in the combined
            // source used to be another file's switch, so these layouts silently kept their .30 default.
            int rearStart = src.IndexOf("float ScaledLeadBogieRearAxleZ(int id)", StringComparison.Ordinal);
            int rearEnd = rearStart < 0 ? -1 : src.IndexOf("private void ApplyScaledLeadBogie", rearStart, StringComparison.Ordinal);
            var scaled = rearEnd < 0 ? Match.Empty : Regex.Match(src.Substring(rearStart, rearEnd - rearStart),
                @"case WheelArrangementType\." + n + @": return (?<v>-?[0-9.]+)f;");
            if (scaled.Success) second = F(scaled.Groups["v"].Value);
            // ApplyScaledLeadBogie also moves the front axle where a target is set (Hudson).
            float firstZ = a1.z;
            // The clause of the ternary chain that names this arrangement: "id == T.a || id == T.b ? v".
            var frontFn = Regex.Match(src, @"ScaledLeadBogieFrontAxleZ\(int id\)\s*=>[^;]*;").Value;
            var fm = Regex.Match(frontFn, @"(?:id == \(int\)WheelArrangementType\.\w+\s*\|\|\s*)*id == \(int\)WheelArrangementType\." + n + @"\b(?:\s*\|\|\s*id == \(int\)WheelArrangementType\.\w+)*\s*\?\s*(?<v>-?[0-9.]+)f");
            if (fm.Success) firstZ = F(fm.Groups["v"].Value);
            if (n == "s482Big") { var f2 = Regex.Match(src, @"ScaledLeadBogieFrontAxleZ[\s\S]*?WheelArrangementType\.s482Big \? (?<v>-?[0-9.]+)f"); if (f2.Success) firstZ = F(f2.Groups["v"].Value); }
            L.Lead.Add(new Wheel(FrontBogie + firstZ, a1.y));
            L.Lead.Add(new Wheel(FrontBogie + second, secondY));
            if (n == "s462Scotch") foreach (var w in L.Lead) w.R = .352f * Const("ScotchLeadWheelScale"); // ApplyScotchGliderGeometry
            if (n == "s460" || n == "s462" || n == "s464" || n == "s462Alternate")
                foreach (var w in L.Lead) w.R *= Const("SixCoupledLeadWheelScale") / 1.25f;
            if (centredFourCoupled) foreach (var w in L.Lead) w.R *= Const("FourCoupledLeadWheelScaleFactor");
        }
        // Drivers.
        string group; int[] wheels;
        switch (n)
        {
            case "s440": case "s442": case "s444": case "s240": group = "Show4Drivers"; wheels = new[] { 2, 3 }; break;
            case "s460": case "s462": case "s464": case "s260": case "s262": case "s462Scotch": case "s462Alternate": group = "Show6Drivers"; wheels = new[] { 2, 3, 4 }; break;
            case "s280Big": case "s282Big": case "s284Big": case "s482Big": group = "Show8BigDrivers"; wheels = new[] { 1, 2, 3, 4 }; break;
            case "s480": case "s482": case "s484": group = null; wheels = new[] { 2, 3, 4, 5 }; break;
            case "s0100": case "s0102": case "s0104": case "s2100": case "s2102": case "s2104": case "s4100": case "s4102": case "s4104": group = null; wheels = new[] { 1, 2, 3, 4, 5 }; break;
            case "s0120": case "s2120": case "s2122": case "s4122": group = "Show12SmallDrivers"; wheels = new[] { 1, 2, 3, 4, 5, 6 }; break;
            case "s404": group = null; wheels = new int[0]; break;
            default: group = null; wheels = new[] { 1, 2, 3, 4 }; break; // native 8-coupled
        }
        var (off, scale) = group != null ? Drive(group) : (0f, 1f);
        float baseOffForCyl = off, baseScaleForCyl = scale;
        float local2 = Native[1];
        if (group == "Show4Drivers")
        {
            var m = Regex.Match(Method("Show4Drivers").Groups["b"].Value, @"secondRightDriveWheel\.localPosition = new Vector3\(0, 0\.71f, (?<z>[0-9.]+)f\)");
            local2 = F(m.Groups["z"].Value);
        }
        if (group == "Show8BigDrivers")
        {   // ApplyLargeDriverClearance: rescale to 1.11 holding the front driver.
            float s2 = WheelRearrangerConstants.ReservoirClearDriverScale;
            off += (scale - s2) * Native[0]; scale = s2;
        }
        bool highSpeed = n == "s280Big" || n == "s282Big" || n == "s284Big";
        if (highSpeed)
        {   // ApplyHighSpeedDriverScale: from 1.11 to HighSpeedDriverScale, still holding the front driver.
            float s3 = Const("HighSpeedDriverScale");
            off += (scale - s3) * Native[0]; scale = s3;
        }
        float expressBack = 0f;
        float zeroLeadingCylinderBack = 0f;
        if (highSpeed) { expressBack = Const("HighSpeedSetbackM"); off -= expressBack; }
        if (WheelArrangement.IsZeroLeadingConventional(id))
        {
            float driverSetback = BodyPhysicsProfile.ZeroDriverSetback(id); // 23 Nov 2026: drivers behind the cylinders' advance
            expressBack = -(BodyPhysicsProfile.ZeroLeadingAdvanceM - driverSetback);
            if (n == "s0120") { expressBack -= Const("ZeroTwelveForwardM"); L.ShortGapAllowed = .62f; }
            off -= expressBack;
            float rawCylinderBack = Const(n == "s0120" ? "ZeroTwelveCylinderSetbackM" : "ZeroLeadingCylinderSetbackM") - BodyPhysicsProfile.ZeroCylinderForward(id);
            zeroLeadingCylinderBack = rawCylinderBack - driverSetback; // cylinders keep their place while the drivers sit back
            L.ExpectCylRear = CylNativeRear + BodyPhysicsProfile.ZeroLeadingAdvanceM - rawCylinderBack;
        }
        if (n == "s482Big" || n == "s4122" || n == "s4100" || n == "s4102" || n == "s4104")
        {   // ExpressSetbackM / UnionPacificSetbackM: mechanism, cylinders and trailing truck move back together.
            var eb = Regex.Match(src, (n == "s4122" ? "UnionPacificSetbackM" : n == "s482Big" ? "ExpressSetbackM" : "FourTenSetbackM") + @" = (?<v>[0-9.]+)f");
            expressBack = eb.Success ? F(eb.Groups["v"].Value) : 0f;
            off -= expressBack;
        }
        if (WheelArrangement.IsScotchGliderVariant(id))
        {   // ApplyScotchGliderGeometry rescales to ScotchDriverScale holding driver 2.
            float s2 = n == "s462Alternate" ? WheelRearrangerConstants.ReservoirClearDriverScale : WheelRearrangerConstants.ScotchDriverScale;
            off = off + scale * Native[1] - s2 * Native[1]; scale = s2;
        }
        if (n == "s464")
        {
            float enlarged = scale * Const("HudsonDriverSizeFactor");
            off += (scale - enlarged) * Native[1];
            scale = enlarged;
            L.ExpectDriverDiameter = 1.9626f;
        }
        bool stockThreeDriverCylinders = n == "s262" || n == "s260";
        if (stockThreeDriverCylinders)
        {   // ApplyLargeDriverClearance (scale 1.11 holding driver 2), then advance the drivers.
            // Drivers advance under the native guide. The cylinder frame is stock.
            float s2 = WheelRearrangerConstants.ReservoirClearDriverScale;
            L.Off = 0f; L.Scale = 1f;
            off = off + scale * Native[1] - s2 * Native[1] + Const(n == "s262" ? "PrairieDriverForward" : "MogulDriverForward"); scale = s2;
        }
        else if (n == "s464") { L.Off = baseOffForCyl; L.Scale = baseScaleForCyl; }
        else { L.Off = off; L.Scale = scale; }
        // WheelRearranger.NativeCylinders: the cylinder side is drawn back at the native face (rear face z8.84),
        // so the mapping z -> Off + Scale * z moves by (8.84 - (Off + Scale * 8.84)). Read the id set from the source.
        var nativeCyl = Regex.Match(src, @"UsesNativeCylinders\(int id\) =>[^;]*;");
        bool nativeCylinders = nativeCyl.Success && Regex.IsMatch(nativeCyl.Value, @"WheelArrangementType\." + n + @"\b");
        if (id == 3 || id == 4 || id == 5 || stockThreeDriverCylinders || WheelArrangement.IsScotchGliderVariant(id)) L.ExpectCylRear = CylNativeRear;
        if (nativeCylinders)
        {
            float nativeShift = 8.84f - (L.Off + L.Scale * 8.84f);
            L.Off += nativeShift;
            if (id == 3) L.GuideAdvance = nativeShift;
        }
        if (id >= 24 && id <= 26 && !Regex.IsMatch(src, @"MoveCylinders\(new Vector3\(0f, 0f, IsFourTen\(id\) \? 0f : advance\)\)"))
            throw new Exception("Fleet model: the 4-10-x cylinders are no longer set to the native offset in ApplyCylinderAdvance");
        if (id == 30) L.ExpectCylRear = CylNativeRear + .08f; // James, 22 Nov 2026: 4-12-2 cylinders (and rear lead axle) 8 cm ahead of the native face
        if (id == 30) { L.GuideAdvance = Const("UnionPacificCylinderAdvanceM"); L.Off += L.GuideAdvance; }
        if (id == 28 || id == 29) { L.GuideAdvance = Const("TwelveSmallCylinderAdvanceM"); L.Off += L.GuideAdvance; } // James, 23 Nov 2026: cylinders 10 cm forward
        if (id == 48) { L.ExpectCylRear = CylNativeRear; L.GuideAdvance = 8.84f - (L.Off + L.Scale * 8.84f); L.Off += L.GuideAdvance; }
        if (highSpeed) L.Off += Const("HighSpeedSetbackM"); // cylinders advance by the setback: they keep their place
        L.GuideMapped = group != null && !stockThreeDriverCylinders;
        float pitch = 0f, rearward = 0f;
        if (n == "s260" || n == "s240" || n == "s440" || n == "s262" || n == "s460")
        {
            pitch = Switch("RequestedDriverPitchM", n) is float p ? p : 0f;
            rearward = Switch("RequestedDriverRearwardM", n);
        }
        foreach (int w in wheels)
        {
            float local = w == 2 ? local2 : Native[w - 1];
            float z = off + scale * local - rearward;
            if (w == 2 && n != "s460") z += pitch;
            if (w == 4 && (n == "s260" || n == "s262" || n == "s460")) z -= pitch; // three-driver pitch: driver 4 moves back (Ten-Wheeler: only driver 4)
            L.Drivers.Add(new Wheel(z, scale * Tread));
        }
        if (n == "s480" || n == "s482")
        {   // James, 23 Nov 2026: 69 cm tread lead wheels (proper bogie .44375 m radius x EightCoupledLeadWheelScaleFactor).
            var wsf8 = Regex.Match(src, @"EightCoupledLeadWheelScaleFactor = (?<a>[0-9.]+)f / (?<b>[0-9.]+)f");
            L.LeadTreadDiameter = 2f * .44375f * (wsf8.Success ? F(wsf8.Groups["a"].Value) / F(wsf8.Groups["b"].Value) : 1f); L.ExpectLeadTread = .69f;
        }
        if (n == "s484")
        {
            float radius = Const("NorthernLeadRollingRadiusM");
            foreach (var wheel in L.Lead) wheel.R *= radius / .44375f;
            L.LeadTreadDiameter = 2f * radius;
            L.ExpectLeadTread = .62f;
        }
        bool full = WheelRearrangerConstants.FullCasing(id);
        if (wheels.Length > 0)
        {
            L.CylRear = (full ? L.Off + L.Scale * CylNativeRear : CylNativeRear - (id >= 24 && id <= 26 ? 0f : expressBack)) - zeroLeadingCylinderBack;
            L.CylFront = L.CylRear + CylLength;
        }
        // The casing normalises about the native face, so its rear lands on the native cylinder (z8.803) exactly.
        if (nativeCylinders && wheels.Length > 0) { L.CylRear = CylNativeRear; L.CylFront = CylNativeRear + CylLength; }
        if (centredFourCoupled)
        {
            const float normalizeAbout = 8.84f;
            float target = L.Lead.Average(w => w.Z);
            float mappedFace = L.Off + L.Scale * normalizeAbout;
            L.GuideAdvance = target - (mappedFace + Const("NativeCasingMidpointZ") - normalizeAbout);
            L.CylRear = mappedFace + CylNativeRear - normalizeAbout + L.GuideAdvance;
            L.CylFront = L.CylRear + CylLength;
            L.Off += L.GuideAdvance;
        }
        // 4-10-x: the 19 Nov "truck ahead of the cylinders" rule became "straddle them" on 20 Nov (FourTenAdvance).
        string leadKey = id >= 24 && id <= 26 ? "FourTen" : id == 30 ? "UnionPacific" : id == 48 ? "Express" : null;
        if (leadKey != null && L.Lead.Count == 2) L.Lead.OrderBy(w => w.Z).First().Z = FrontBogie + Const(leadKey + "LeadRearAxleLocalZ");
        // 4-12-2 and 4-8-2 Express: the 19 Nov "truck ahead of the cylinders" rule became "straddle them" on 20 Nov.
        // Trailing trucks for every player option.
        void Opt(string name, string method) => L.Trailing.Add((name, Trail(method)));
        switch (n)
        {
            case "s442": Opt("vanilla", "ShowTwoTrailingWheelsFor4CoupledVanilla"); Opt("small", "ShowTwoTrailingWheelsFor4Coupled"); Opt("alternate", "ShowTwoTrailingWheelsFor4CoupledAlternate"); break;
            case "s462": case "s462Scotch": case "s462Alternate": case "s262": Opt("vanilla", "ShowTwoTrailingWheelsFor6CoupledVanilla"); Opt("small", "ShowTwoTrailingWheelsFor6Coupled"); break;
            case "s082": case "s282": Opt("vanilla", "ShowTwoTrailingWheelsVanilla"); Opt("small", "ShowTwoTrailingWheels"); Opt("alternate", "ShowTwoTrailingWheelsAlternate"); break;
            case "s482Big": case "s282Big": Opt("vanilla", "ShowTwoTrailingWheelsVanilla"); Opt("small", "ShowTwoTrailingWheels"); break;
            case "s482": Opt("vanilla", "ShowTwoTrailingWheelsFor10CoupledVanilla"); Opt("small", "ShowTwoTrailingWheelsFor482"); break;
            case "s0102": case "s2102": case "s4102": Opt("vanilla", "ShowTwoTrailingWheelsFor10CoupledVanilla"); Opt("small", "ShowTwoTrailingWheelsFor10Coupled"); break;
            case "s2122": case "s4122": Opt("only", "ShowTwoTrailingWheelsFor12Coupled"); break;
            case "s444": Opt("only", "ShowFourTrailingWheelsFor4Coupled"); break;
            case "s404": case "s084": case "s284": Opt("only", "ShowFourTrailingWheels"); break;
            case "s284Big": Opt("only", "ShowFourTrailingWheelsForBig8Coupled"); break;
            case "s464": case "s484": case "s0104": case "s2104": case "s4104": Opt("only", "ShowFourTrailingWheelsFor10Coupled"); break;
        }
        float trailBack = highSpeed ? Const("HighSpeedTrailingSetbackM") : n == "s4122" ? Const("UnionPacificTrailingSetbackM")
            : n == "s464" ? BodyPhysicsProfile.HudsonTrailingSetbackM : expressBack;
        // James, 16 Dec 2026: the x-12-2 trailing axle goes back with the body stretch (Delta grows by the same).
        if (n == "s2122" || n == "s4122") trailBack += BodyPhysicsProfile.TwelveTrailingSetbackM;
        if (trailBack != 0f)
            foreach (var opt in L.Trailing) foreach (var w in opt.Wheels) w.Z -= trailBack;
        if (n == "s262")
        {   // ApplyPrairieTrailingTruck moves whichever truck option is shown.
            foreach (var opt in L.Trailing) foreach (var w in opt.Wheels) w.Z += Const("PrairieTrailingForwardM");
        }
        if (WheelArrangement.IsScotchGliderVariant(id))
        {   // ApplyScotchGliderGeometry moves whichever truck option is shown.
            var m = Regex.Match(src, @"ScotchTrailingShiftM = (?<v>-?[0-9.]+)f;");
            float shift = m.Success ? F(m.Groups["v"].Value) : 0f;
            foreach (var opt in L.Trailing) foreach (var w in opt.Wheels) w.Z += shift + (n == "s462Alternate" ? BodyPhysicsProfile.AlternateTrailingAdvanceM : 0f);
        }
        return L;
    }
    static float ProperSecond(string method)
    {
        var m = Regex.Match(Method(method).Groups["b"].Value, @"secondFrontAxle\.localPosition = new Vector3\(secondFrontAxle\.localPosition\.x, secondFrontAxle\.localPosition\.y, (?<z>-?[0-9.]+)f\)");
        if (!m.Success) throw new Exception("Fleet model cannot read the second lead axle in " + method);
        return F(m.Groups["z"].Value);
    }

    // 2-6-4 Adriatic (James, 28 Dec 2026), from the constants ApplyAdriaticGeometry and DriverLayout place it by.
    // The 2-6-4T is the same drive further back, with a longer truck under its bunker.
    static Layout Adriatic(int id)
    {
        bool tank = id == (int)WheelArrangementType.s264T;
        float r = Const("AdriaticDriverRadiusM"), scale = r / Tread, main = Const(tank ? "TankMainDriverZ" : "AdriaticMainDriverZ"), pitch = RearrangedS282.DriverLayout.AdriaticExtraPitchM;
        float carrying = Const("AdriaticCarryingRadiusM");
        var L = new Layout { Id = id, Scale = scale, CylRear = CylNativeRear, CylFront = CylNativeRear + CylLength, ExpectCylRear = CylNativeRear, ExpectDriverDiameter = 1.7272f };
        L.Drivers.Add(new Wheel(main + scale * (Native[1] - Native[2]) + pitch, r));
        L.Drivers.Add(new Wheel(main, r));
        L.Drivers.Add(new Wheel(main - scale * (Native[2] - Native[3]) - pitch, r));
        L.Lead.Add(new Wheel(Const("AdriaticLeadZ"), carrying));
        L.Trailing.Add(("only", new List<Wheel> { new Wheel(Const(tank ? "TankTrailingFrontZ" : "AdriaticTrailingFrontZ"), carrying), new Wheel(Const(tank ? "TankTrailingRearZ" : "AdriaticTrailingRearZ"), carrying) }));
        return L;
    }

    // 2-8-2T Mikado Tank (James, 31 Dec 2026), as he marked it on the side view: native drivers 1.80 m apart with
    // the main rod on the second, and one trailing axle under the back of the cab instead of beside the firebox.
    static Layout MikadoTank()
    {
        float main = Const("MikadoTankMainDriverZ"), pitch = Const("MikadoTankPitchM"), carrying = Const("AdriaticCarryingRadiusM");
        var L = new Layout { Id = 60, CylRear = CylNativeRear, CylFront = CylNativeRear + CylLength, ExpectCylRear = CylNativeRear, ExpectDriverDiameter = 2 * Tread, TrailingUnderBunker = true };
        for (int n = 1; n >= -2; n--) L.Drivers.Add(new Wheel(main + n * pitch, Tread));
        L.Lead.Add(new Wheel(Const("AdriaticLeadZ"), carrying));
        L.Trailing.Add(("only", new List<Wheel> { new Wheel(Const("MikadoTankTrailingZ"), carrying) }));
        return L;
    }

    // Bespoke layouts: positions logged by the game (3.0.7.5 Player.log, 18 Nov 2026).
    static Layout Logged(int id)
    {
        var L = new Layout { Id = id, Source = "logged" };
        // The log predates the fleet trailing gap: shift the logged trucks by
        // the source change (TrailingZ uses MalletTrailingGap instead of the
        // 0.1 m MalletEngineGap; the 4-14-4 limit moved from -3.7).
        var gap = Regex.Match(src, @"MalletTrailingGap = (?<v>[0-9.]+)f");
        float malletShift = gap.Success ? -(F(gap.Groups["v"].Value) - .1f) : 0f;
        var limit = Regex.Match(src, @"FourteenTrailingLimit = new Vector3\(0f, \.36f, (?<v>-?[0-9.]+)f(?<back> - FourteenEngineBackM)?\)");
        var engineBack = Regex.Match(src, @"FourteenEngineBackM = (?<v>[0-9.]+)f");
        float fourteenShift = limit.Success ? F(limit.Groups["v"].Value) + 3.7f - (limit.Groups["back"].Success && engineBack.Success ? F(engineBack.Groups["v"].Value) : 0f) : 0f;
        float tShift = id == 39 ? fourteenShift : malletShift;
        void D(float r, params float[] z) { foreach (var v in z) L.Drivers.Add(new Wheel(v, r)); }
        void T(params float[] z) { L.Trailing.Add(("only", z.Select(v => new Wheel(v + tShift, .36f)).ToList())); }
        switch (id)
        {
            case 39:
            {   // 4-14-4: logged 3.0.7.5 layout; the engine (cylinders, drivers) and trailing truck then
                // move back by FourteenEngineBackM (source) while the leading truck stays put. The
                // trailing truck follows through FourteenTrailingLimit (fourteenShift).
                var eb = Regex.Match(src, @"FourteenEngineBackM = (?<v>[0-9.]+)f");
                float back = eb.Success ? F(eb.Groups["v"].Value) : 0f;
                // The cylinders and trucks keep the fitted scale and datums. The
                // larger drive scales around the first driver's centre.
                float fs = Const("FourteenScale"), ds = fs * Const("FourteenDriverSizeFactor");
                float driveOffset = 10.22f * (1f - fs) - back - Const("FourteenDriverShift") + (fs - ds) * Native[0];
                D(Tread * ds, Native.Append(2f * Native[5] - Native[4]).Select(z => driveOffset + ds * z).ToArray());
                L.ExpectDriverDiameter = 1.143f;
                T(.60f, -.50f);
                // 20 Nov 2026: the cylinders advance FourteenCylinderAdvanceM on longer rods (= the engine back-move, so
                // they are at the stock z10.22). The lead truck: front axle where the 1.39 m wheelbase put it, moved back
                // FourteenLeadBackM; rear axle FourteenLeadBehindCylinderM behind the cylinders' rear face.
                float adv = Const("FourteenCylinderAdvanceM"), spacing = Const("FourteenLeadSpacing");
                float lead2Old = 10.22f * (1f - fs) + fs * Native[0] + .7121f * fs + .355f + .05f; // Measure4144's former rear axle
                L.CylFront = 10.22f - back + adv; L.CylRear = L.CylFront - fs * CylLength;
                L.Lead.Add(new Wheel(lead2Old + spacing - Const("FourteenLeadBackM"), .36f));
                L.Lead.Add(new Wheel(L.CylRear.Value - Const("FourteenLeadBehindCylinderM"), .36f));
                L.CabBetweenTrailingAxles = true; L.CylinderAtStock = true;
                // 23 Nov 2026: the cylinders then advance until their middle is midway between the two lead axles.
                float mid = (L.Lead[0].Z + L.Lead[1].Z) * .5f, cylMid = (L.CylRear.Value + L.CylFront.Value) * .5f;
                L.CylRear += mid - cylMid; L.CylFront += mid - cylMid; L.CylindersMidAxles = true;
                // 14 Dec 2026: then only the front lead axle shrinks and moves back; the cylinders stay.
                L.FrontLeadSetBack = Const("FourteenFrontLeadBackM");
                L.Lead[0] = new Wheel(L.Lead[0].Z - L.FrontLeadSetBack, .36f * Const("FourteenFrontLeadWheelScale"));
                break;
            }
            case 31:
                // 2-4-4-2: rear engine's last driver is native wheel 2 (z6.3026) moved back by
                // ArticulatedEngineSeparation 4.65; single truck ShowTwoTrailingWheelsFor12Coupled at
                // rear bogie z3.2 + (-3.38). Read from source so a change is seen.
                {
                    var sep = Regex.Match(src, @"ArticulatedEngineSeparation = (?<v>[0-9.]+)f");
                    var tr = Axle(Method("ShowTwoTrailingWheelsFor12Coupled").Groups["b"].Value, "secondRearAxle").Value;
                    D(Tread, Native[1] - F(sep.Groups["v"].Value));
                    L.Trailing.Add(("only", new List<Wheel> { new Wheel(RearBogie + tr.z, tr.y) }));
                    L.Source = "source";
                }
                break;
            case 32:
            {   // 4-4-4-4: front engine drivers z7.76/6.06; rear engine -ArticulatedEngineSeparation.
                // Lead truck ShowFourLeadingWheels (rear axle moved to FourFourFourFourRearLeadAxleZ);
                // trailing truck ShowFourTrailingWheelsFor10Coupled moved back FourFourFourFourTrailingBackM.
                // Front cylinders z9.244..10.436: franklin_type_b_4444 mesh bounds (UnityPy, 19 Nov 2026).
                float sep = F(Regex.Match(src, @"ArticulatedEngineSeparation = (?<v>[0-9.]+)f").Groups["v"].Value);
                float backT = F(Regex.Match(src, @"FourFourFourFourTrailingBackM = (?<v>[0-9.]+)f").Groups["v"].Value);
                float leadRear = F(Regex.Match(src, @"FourFourFourFourRearLeadAxleZ = (?<v>[0-9.]+)f").Groups["v"].Value);
                D(Tread, 6.06f - sep);
                string tb = Method("ShowFourTrailingWheelsFor10Coupled").Groups["b"].Value;
                var t2 = Axle(tb, "secondRearAxle").Value; var t3 = Axle(tb, "thirdRearAxle").Value;
                L.Trailing.Add(("only", new List<Wheel> { new Wheel(RearBogie + t2.z - backT, t2.y), new Wheel(RearBogie + t3.z - backT, t3.y) }));
                L.Lead.Add(new Wheel(FrontBogie + 2.75f, .36f)); L.Lead.Add(new Wheel(FrontBogie + leadRear, .36f));
                L.CylRear = 9.244f; L.CylFront = 10.436f;
                // Lead wheels use the native .355 m radius times the 4-4-4-4 scale factor.
                var wsf = Regex.Match(src, @"FourFourFourFourLeadWheelScaleFactor = (?<a>[0-9.]+)f / (?<b>[0-9.]+)f");
                L.LeadTreadDiameter = 2f * .355f * (wsf.Success ? F(wsf.Groups["a"].Value) / F(wsf.Groups["b"].Value) : 1f);
                L.ExpectLeadTread = .62f;
                L.Source = "source";
                break;
            }
            case 37:
            {   // 1.2 m drivers (Mallet262DriverScale): MeasureMallet at that scale, front cylinder face at the native z10.22.
                float ms = Const("Mallet262DriverScale"), mr = Tread * ms;
                float mFO = 10.22f * (1f - ms), mFL = mFO + ms * Native[2], mRCF = mFL - mr - .15f, mRO = mRCF - ms * 10.22f, mRL = mRO + ms * Native[2];
                D(mr, mRL); T(mRL - mr - .355f - .41f - tShift); L.ExpectDriverDiameter = 1.2f;
                L.Lead.Add(new Wheel(10.55f + Const("Mallet262LeadForwardM"), .36f)); // 23 Nov 2026: lead axle 5 cm forward of ShowTwoLeadingWheels' 10.55
                break;
            }
            case 50:
            {   // Little Boy: logged 3.0.7.5 layout, then both engines (and the trucks hung off them)
                // move back by LittleBoyEngineBackM (source). Front-engine cylinders keep their
                // native front face (z10.22) before that move; lead truck is ShowFourLeadingWheels.
                var lb = Regex.Match(src, @"LittleBoyEngineBackM = (?<v>[0-9.]+)f");
                float back = lb.Success ? F(lb.Groups["v"].Value) : 0f;
                // 20 Nov 2026: 1.2 m drivers (LittleBoyDriverScale). Same derivation as MeasureMallet: front cylinder face
                // fixed at 10.22 - back, rear cylinder .15 m behind the front engine's last driver, trailing truck
                // 0.41 m behind the rear engine's last tyre; the pair of axles is 1.0 m apart.
                float ls = Const("LittleBoyDriverScale"), lr = Tread * ls;
                float lFO = 10.22f * (1f - ls) - back, lFL = lFO + ls * Native[2], lRCF = lFL - lr - .15f, lRO = lRCF - ls * 10.22f, lRL = lRO + ls * Native[2];
                float tz = lRL - lr - .355f - .41f;
                D(lr, lRL); T(tz - tShift, tz - 1f - tShift);
                L.CabBetweenTrailingAxles = true;
                L.Lead.Add(new Wheel(FrontBogie + 2.75f, .36f)); L.Lead.Add(new Wheel(FrontBogie + 1.45f, .36f));
                L.CylFront = 10.22f - back; L.CylRear = L.CylFront - ls * CylLength; L.LeadAheadOfCylinders = true;
                break;
            }
            case 45:
                D(.63f, -.22f);
                // James, 22 Nov 2026: pony 5 cm forward of ShowTwoLeadingWheels' 10.55, front cylinder face 3 cm
                // ahead of the native 10.22 (logged scale .63/.7121); checked against those values below.
                L.Lead.Add(new Wheel(10.55f + Const("SixSixLeadForwardM"), .36f));
                L.CylFront = 10.22f + Const("SixSixFrontCylinderAdvanceM"); L.CylRear = L.CylFront - .63f / Tread * CylLength;
                break;
            case 41:
            {   // 1.2 m drivers. 23 Nov 2026: engines AngusDriversBackM behind the (unmoved) front cylinders, front tyre at the native gap.
                // 3 Dec 2026 (3.1.2): engines ArticulatedZeroDriverForwardM and front cylinders ArticulatedZeroCylinderForwardM forward.
                float s41 = Const("AngusDriverScale"), back41 = BodyPhysicsProfile.AngusDriversBackM - BodyPhysicsProfile.ArticulatedZeroDriverForwardM;
                D(.7121f * s41, 10.82f - s41 * 10.22f - back41 + s41 * Native[0], BigRear(4, 4, .6f, false, "AngusDriverScale", back41));
                L.CylFront = 10.82f - Const("AngusFrontCylinderSetbackM") + BodyPhysicsProfile.ArticulatedZeroCylinderForwardM; L.CylRear = L.CylFront - s41 * CylLength;
                break;
            }
            case 52:
            {
                float scale = Const("AngusDriverScale") * Const("TrucklessMalletDriverSizeFactor");
                float radius = Tread * scale;
                float pitch = Native[1] - Native[2];
                float frontOffset = 10.82f - scale * 10.22f - BodyPhysicsProfile.TrucklessMalletDriversBackM + BodyPhysicsProfile.ArticulatedZeroDriverForwardM;
                float rearOffset = frontOffset + scale * Native[2] - radius - .1f - scale * 10.22f;
                foreach (float offset in new[] { frontOffset, rearOffset })
                    D(radius, offset + scale * (Native[1] + pitch), offset + scale * Native[1], offset + scale * Native[2]);
                D(radius, frontOffset + scale * Native[0]); // front engine's first driver
                // 22 Nov 2026: front cylinders drawn back on shorter rods for the front-step clearance (drivers unchanged).
                L.CylFront = 10.82f - Const("TrucklessMalletFrontCylinderSetbackM") + BodyPhysicsProfile.ArticulatedZeroCylinderForwardM;
                L.CylRear = L.CylFront - scale * CylLength;
                L.ExpectDriverDiameter = 1.284f;
                L.Source = "source";
                break;
            }
            case 42:
            {   // The Great Northern has an 80 cm visible gap without a trailing truck (50 cm + 30 cm, James 22 Nov 2026).
                float gs = Const("GreatNorthernDriverScale");
                D(.7121f * gs, BigRear(3, 4, 0f, false, "GreatNorthernDriverScale")); L.ShortGapAllowed = .80f; break;
            }
            case 43: D(.7121f * Const("GreatNorthernDriverScale"), -.35f - RearrangedS282.BodyPhysicsProfile.ErieDriverGrowthM); L.Lead.Add(new Wheel(10.55f + Const("ErieLeadForwardM"), .36f)); break; // 23 Nov 2026: lead axle 7 cm forward of ShowTwoLeadingWheels' 10.55; 8 Dec 2026 (929cf9b5): Great Northern drivers, last driver back by ErieDriverGrowthM with the body
            case 46:
            {   // 1.2 m drivers (TenTenDriverScale), front cylinders at the stock face (no FrontExtra), rear engine and
                // trailing truck following; the cab front meets the front of the trailing wheel (James, 20 Nov 2026).
                float bs = Const("TenTenDriverScale"), rz = BigRear(5, 5, 0f, true, "TenTenDriverScale");
                L.WheelFrontAtCab = true;
                D(.7121f * bs, rz); T(rz - .7121f * bs - .355f - .41f - tShift); break;
            }
            case 55:
            {   // 2-8-8-2 Simple Simon (James, 1 Dec 2026): the 2-10-10-2 rule with four-coupled engines; simple
                // engines change nothing here. 1.2 m drivers, front cylinders at the stock face, cab front at the
                // front of the trailing wheel.
                float bs = Const("SimpleSimonDriverScale"), rz = BigRear(4, 4, 0f, true, "SimpleSimonDriverScale");
                L.WheelFrontAtCab = true;
                D(.7121f * bs, rz); T(rz - .7121f * bs - .355f - .41f - tShift); break;
            }
            case 38:
            {
                D(.60f, 7.53f, 4.04f, .55f); T(-.50f);
                var pony = Axle(Method("HideLeadingWheels").Groups["b"].Value, "firstFrontAxle").Value;
                L.Lead.Add(new Wheel(FrontBogie + pony.z + Const("TriplexLeadForwardM"), .386589f));
                break;
            }
            case 40:
            {   // 3 Dec 2026 (3.1.2): all three engines ArticulatedZeroDriverForwardM forward at the same scale.
                float f40 = BodyPhysicsProfile.ArticulatedZeroDriverForwardM;
                D(.65f, 7.65f + f40, 3.72f + f40, -.21f + f40); break;
            }
            case 47:
                D(.595f, 7.25f, 3.50f, -.26f);
                L.Lead.Add(new Wheel(10.55f + Const("CompactTriplexLeadForwardM"), .36f));
                break;
            default: L.Source = "unmodelled"; break; // 2-4-4-2, 4-4-4-4, 2-2-2, 2-6-2: runtime report only
        }
        return L;
    }

    internal static JObject Evaluate(Layout L)
    {
        var faults = new JArray();
        float cab = CabFront - BodyPhysicsProfile.Delta(L.Id);
        var row = new JObject { ["id"] = L.Id, ["name"] = WheelArrangement.WheelArrangementNames[L.Id], ["source"] = L.Source, ["cabFront"] = R3(cab) };
        if (L.Source == "unmodelled") { row["faults"] = faults; return row; }
        Wheel rear = L.Drivers.Count > 0 ? L.Drivers.OrderBy(w => w.Z).First() : null;
        if (rear != null)
        {
            float gap = rear.Z - rear.R - cab;
            row["driverCabGap"] = R3(gap);
            if (gap < -.005f) faults.Add($"rear driver {R3(-gap)} m under the cab");
            if (L.Trailing.Count == 0 && gap > (L.ShortGapAllowed ?? MaxCabGap)) faults.Add($"rear driver stops {R3(gap)} m short of the cab front");
        }
        foreach (var (opt, wheels) in L.Trailing)
        {
            var w = wheels.OrderByDescending(x => x.Z).ToList();
            if (rear != null)
            {
                float tg = rear.Z - rear.R - (w[0].Z + w[0].R);
                row["trailingGap_" + opt] = R3(tg);
                if (tg < TrailingGap - .005f) faults.Add($"{opt} trailing truck {R3(tg)} m behind the drivers (needs {TrailingGap})");
            }
            float allowed = w.Count == 1 ? (L.WheelFrontAtCab ? w[0].R + .005f : SingleAxleUnderCab) : 0f;
            if (L.WheelFrontAtCab) { row["trailingWheelFrontVsCab"] = R3(w[0].Z + w[0].R - cab); if (Math.Abs(w[0].Z + w[0].R - cab) > .02f) faults.Add($"trailing wheel front {R3(w[0].Z + w[0].R - cab)} m from the cab front (needs to meet it)"); }
            if (!L.TrailingUnderBunker && w[0].Z < cab - allowed - .005f) faults.Add($"{opt} trailing truck: front axle {R3(cab - w[0].Z)} m under the cab");
            var last = w[w.Count - 1];
            // James 21 Nov 2026: the 4-8-4 Northern's cab front sits over the midpoint of its two trailing axles.
            if ((L.Id == 5 || L.Id == 58) && w.Count == 2)
            {   // James 21 Nov 2026: the 4-6-4 Hudson's cab front sits over its last trailing axle; the 2-6-4 follows it.
                row["cabOverLastTrailingAxle"] = R3(cab - last.Z);
                if (Math.Abs(cab - last.Z) > .05f) faults.Add($"cab front {R3(cab - last.Z)} m from the last trailing axle (needs it above the axle)");
            }
            if (L.Id == 17 && w.Count == 2)
            {
                float mid = (w[0].Z + last.Z) * .5f;
                row["cabOverTrailingMidpoint"] = R3(cab - mid);
                if (Math.Abs(cab - mid) > .05f) faults.Add($"cab front {R3(cab - mid)} m from the midpoint of the trailing axles (needs it above the midpoint)");
            }
            if (last.Z - last.R > cab + .005f) faults.Add($"{opt} trailing truck ends {R3(last.Z - last.R - cab)} m ahead of the cab front");
        }
        if (L.CylFront is float cf0 && L.Lead.Count == 2) row["leadRearAxleVsCylFront"] = R3(L.Lead.Min(w => w.Z) - cf0);
        if (L.CylRear is float crd && L.CylFront is float cfd) { row["cylRear"] = R3(crd); row["cylFront"] = R3(cfd); }
        if (L.Drivers.Count > 0) row["frontDriverZ"] = R3(L.Drivers.Max(w => w.Z));
        if (L.Drivers.Count > 0 && L.CylRear is float crT)
        {   var fdT = L.Drivers.OrderByDescending(w => w.Z).First(); row["frontDriverR"] = R3(fdT.R); row["tyreToCylinder"] = R3(crT - (fdT.Z + fdT.R)); }
        if (L.Lead.Count > 0) row["leadZ"] = new JArray(L.Lead.OrderBy(w => w.Z).Select(w => (object)R3(w.Z)));
        if (L.Id == 0 || L.Id == 1 || L.Id == 2)
        {
            row["leadRadius"] = new JArray(L.Lead.Select(w => (object)R3(w.R)));
            if (L.Lead.Count != 2 || Math.Abs(L.Lead.Average(w => w.Z) - (L.CylFront.Value + L.CylRear.Value) * .5f) > .001f)
                faults.Add("the cylinder casing is off-centre between the two leading axles");
            if (L.Lead.Any(w => Math.Abs(w.R - .4092f) > .0001f))
                faults.Add("the lead wheel radius is not 93% of its original size");
        }
        if (L.Id == 3 && L.Drivers.Count == 3)
        {   // James, 23 Nov 2026: the Ten-Wheeler's rear driver is DriverLayout.TenWheelerRearSetbackM behind its native place; the other drivers stay.
            var d = L.Drivers.OrderByDescending(w => w.Z).ToArray();
            float nativeFront = L.Scale * (Native[1] - Native[2]), nativeRear = L.Scale * (Native[2] - Native[3]);
            row["rearDriverSetback"] = R3((d[1].Z - d[2].Z) - nativeRear);
            if (Math.Abs((d[0].Z - d[1].Z) - nativeFront) > .005f) faults.Add("the first two drivers moved from their native spacing");
            if (Math.Abs((d[1].Z - d[2].Z) - nativeRear - .50f) > .005f) faults.Add($"rear driver is {R3((d[1].Z - d[2].Z) - nativeRear)} m behind its native place (needs .50)");
        }
        if (L.Id == 58 || L.Id == 59 || L.Id == 60)
        {   // Equally spaced drivers, and matching carrying wheels with the lead axle midway between cylinders and pilot.
            var d = L.Drivers.OrderByDescending(w => w.Z).ToArray();
            var pitches = d.Zip(d.Skip(1), (a, b) => a.Z - b.Z).ToArray();
            row["coupledPitch"] = new JArray(pitches.Select(p => R3(p)));
            if (pitches.Max() - pitches.Min() > .005f) faults.Add("the drivers are not equally spaced");
            if (Math.Abs(L.Lead[0].Z - (L.CylFront.Value + PilotBeamRearZ) * .5f) > .005f) faults.Add("the lead axle is not midway between the cylinders and the pilot cross-member");
            if (L.Trailing[0].Wheels.Any(w => w.R != L.Lead[0].R)) faults.Add("the lead and trailing wheels differ in size");
        }
        // James, 23 Nov 2026: the front driver's tyre keeps at least the native S282's gap to the casing (8.803 - (8.0019 + .7121)).
        if (TyreGapIds.Contains(L.Id) && L.Drivers.Count > 0 && L.CylRear is float crG)
        {
            var fdG = L.Drivers.OrderByDescending(w => w.Z).First();
            float tg = crG - (fdG.Z + fdG.R);
            row["tyreToCylinder"] = R3(tg);
            if (tg < NativeTyreGap - .002f) faults.Add($"front tyre only {R3(tg)} m from the cylinder casing (native {R3(NativeTyreGap)})");
        }
        if (WheelArrangement.IsZeroLeadingConventional(L.Id) && rear != null)
        {
            float baselineGap = L.Id switch { 6 => .278f, 7 => 1.528f, 8 => 2.028f, 18 => .302f, 19 => .982f, 20 => 1.482f, _ => .609f };
            if (Math.Abs(rear.Z - rear.R - cab - baselineGap) > .003f)
                faults.Add("cab lost its original gap to the last driver");
        }
        if (L.Id == 34 || L.Id == 44)
        {
            var ordered = L.Drivers.OrderByDescending(w => w.Z).ToArray();
            float front = ordered[0].Z, middle = ordered[1].Z;
            if (Math.Abs(front - (GuideRearZ + GuideFrontZ) * .5f) > .08f) // 23 Nov 2026: .05 -> .08, the native tyre-to-casing gap comes first
                faults.Add("first driver is more than 8 cm from the native guide midpoint");
            // 22 Nov 2026: the Mogul's native guide is stretched rearward by MogulGuideRearStretchM with its drivers.
            float stretch = L.Id == 34 ? Const("MogulGuideRearStretchM") : L.Id == 44 ? Const("PrairieGuideRearStretchM") : 0f;
            float plateRear = GuideRearZ - stretch, plateFront = plateRear + GuidePlate * (GuideFrontZ - plateRear) / (GuideFrontZ - GuideRearZ);
            row["guidePlateRear"] = R3(plateRear); row["guidePlateToFrontTyre"] = R3(front - ordered[0].R - plateFront); row["guidePlateToSecondTyre"] = R3(plateRear - middle - ordered[1].R);
            if (front - ordered[0].R < plateFront || middle + ordered[1].R >= plateRear)
                faults.Add("native guide plate is outside the space between drivers 1 and 2");
            if (L.Lead.Count != 1 || Math.Abs(L.Lead[0].Z - 10.55f) > .001f)
                faults.Add("lead axle moved from Z10.55");
            foreach (var opt in L.Trailing)
                if (Math.Abs(cab - opt.Wheels.Single().Z - .2558f) > .001f)
                    faults.Add("cab front lost its original offset to the trailing axle");
        }
        if (L.ExpectCylRear is float ecr && L.CylRear is float acr)
        {
            row["cylRearVsStock12"] = R3(acr - ecr);
            if (Math.Abs(acr - ecr) > .005f) faults.Add($"cylinders {R3(acr - ecr)} m from the native position");
        }
        if (L.ExpectDriverDiameter > 0f && rear != null)
        {   // James, 20 Nov 2026: driver diameter as set (tread radius 2x), within 2 mm.
            row["driverDiameter"] = R3(2f * rear.R);
            if (Math.Abs(2f * rear.R - L.ExpectDriverDiameter) > .002f) faults.Add($"drivers are {R3(2f * rear.R)} m, not {L.ExpectDriverDiameter}");
        }
        if (L.Id == 50)
        {   // James, 22 Nov 2026: Little Boy trucks are the 6-8-6's two-axle bogie frames over both axle pairs.
            var lb = Method("ApplyLittleBoyGeometry").Groups["b"].Value;
            var trucks = Method("ApplyArticulatedFourWheelTrucks", "float trailingZ, float leadAdvance = 0f").Groups["b"].Value;
            if (!lb.Contains("ApplyArticulatedFourWheelTrucks(mallet.TrailingZ)") ||
                !trucks.Contains("AddLittleBoyTruckFrame(frontBogie, firstFrontAxle, secondFrontAxle)") ||
                !trucks.Contains("AddLittleBoyTruckFrame(rearBogie, secondRearAxle, thirdRearAxle)"))
                faults.Add("Little Boy lead and trailing trucks must use the two-axle bogie frames");
        }
        if (WheelArrangement.IsZeroLeadingConventional(L.Id) && L.Id != 27 || L.Id >= 24 && L.Id <= 26)
        {   // James, 22 Nov 2026: layouts that move the drivetrain keep the lubricator crank and reach rod on their
            // body anchors (HiddenLinkages fixed endpoints), not on the moved drive.
            var hl = Regex.Match(src, @"bool HasHiddenNativeLinkages\(int id\)[\s\S]*?return true;").Value;
            if (!Regex.IsMatch(hl, @"case " + L.Id + @":")) faults.Add("lubricator crank and reach rod ride on the moved drive instead of the box and cab");
        }
        if (L.Id == 49 && L.Lead.Count == 2)
        {   // James, 22 Nov 2026: Scotch Glider front lead wheel clear of the cowcatcher. Measured (native pilot
            // below its beam, wheel on the rail at z10.80, flange ~1.09x tread): clear for a tread radius <= .354 m.
            var front = L.Lead.OrderByDescending(w => w.Z).First(); row["leadWheelRadiusFront"] = R3(front.R);
            if (front.Z > 10.795f && front.R > .354f) faults.Add($"Scotch Glider lead wheel radius {R3(front.R)} clips the cowcatcher (max .354)");
        }
        if (L.Id == 48 && L.Lead.Count == 2 && L.CylRear is float r48 && L.CylFront is float f48)
        {   // James, 22 Nov 2026: the Express front axle as far ahead of the cylinders as the rear axle is behind.
            float ahead = L.Lead.Max(w => w.Z) - f48, behind = r48 - L.Lead.Min(w => w.Z);
            if (Math.Abs(ahead - behind) > .005f) faults.Add($"Express lead axles {R3(behind)} m behind / {R3(ahead)} m ahead of the cylinders (must match)");
        }
        if (L.Id == 38)
        {
            if (L.Lead.Count != 1) faults.Add("the Triplex needs one leading axle");
            else
            {
                // Straight side elevation at axle height, from the Franklin casing
                // in its Triplex frame and both native cowcatcher mesh LODs.
                var wheel = L.Lead[0];
                float cylinderGap = wheel.Z - wheel.R - 10.261855f;
                row["ponyToCylinder"] = R3(cylinderGap);
                foreach (var (lod, pilotRear) in new[] { (0, 11.193876f), (1, 11.198876f) })
                {
                    float pilotGap = pilotRear - wheel.Z - wheel.R;
                    row["ponyToCowcatcherLOD" + lod] = R3(pilotGap);
                    if (Math.Min(cylinderGap, pilotGap) <= 0f || Math.Abs(cylinderGap - pilotGap) > .005f)
                        faults.Add($"Triplex lead wheel gaps are {R3(cylinderGap)} m at the cylinder and {R3(pilotGap)} m at the LOD{lod} cowcatcher");
                }
            }
        }
        if (L.Id == 47 && L.Lead.Count == 1)
        {   // James, 22 Nov 2026: pony clear of the front Franklin cylinder and the cowcatcher. Measured axle
            // window (.40 m flange radius; native Franklin and pilot meshes at the compact-triplex scale .8366).
            float az = L.Lead[0].Z; row["ponyToCylinder"] = R3(az - 10.564f); row["ponyToCowcatcher"] = R3(10.788f - az);
            if (az < 10.564f + .05f || az > 10.788f - .05f) faults.Add($"pony axle z{R3(az)} is within 5 cm of the cylinder (10.564) or cowcatcher (10.788) limit");
        }
        if (L.Id == 45 && (L.Lead.Count != 1 || Math.Abs(L.Lead[0].Z - 10.60f) > .001f || L.CylFront is not float c45 || Math.Abs(c45 - 10.25f) > .001f))
            faults.Add("2-6-6-0 lead axle must sit at z10.60 and the front cylinder face at z10.25 (James, 22 Nov 2026)");
        if (L.Id == 0 || L.Id == 1 || L.Id == 2 || L.Id == 35)
        {   // James, 22 Nov 2026: the Show4Drivers lubricator box clear of the raised four-coupled casing.
            // Native box (LMS lubricatorLimit, car frame): y1.79..2.01, z8.66..8.95. Casing top y2.264
            // (fourcoupled-full casing, build/cylinder-casing-validation preview geometry).
            var lm = Regex.Match(Method("Show4Drivers").Groups["b"].Value, @"lubricator\.localPosition = new Vector3\((?<x>-?[0-9.]+)f, (?<y>-?[0-9.]+)f, (?<z>-?[0-9.]+)f\)");
            float boxFront = 8.95f + F(lm.Groups["z"].Value), boxBottom = 1.79f + F(lm.Groups["y"].Value);
            row["lubricatorBoxFront"] = R3(boxFront);
            // James, 22 Nov 2026: it sits on the running board (top y2.224, z4.77..9.33); native box base y1.7978.
            float seat = 1.7978f + F(lm.Groups["y"].Value) - 2.224f, boxRear = 8.6672f + F(lm.Groups["z"].Value);
            row["lubricatorSeat"] = R3(seat);
            if (Math.Abs(seat) > .003f || boxRear < 4.77f || boxFront > 9.33f)
                faults.Add($"lubricator box base is {R3(seat)} m from the running board top or off its length");
            if (L.CylRear is float lcr && boxFront > lcr - .02f && boxBottom < 2.264f + .02f)
                faults.Add($"lubricator box front z{R3(boxFront)} sits over the casing (rear face z{R3(lcr)}) below its top");
        }
        if ((L.Id == 34 || L.Id == 42) && rear != null)
        {   // The visible cab side ends at native Z.844734, and the native driver 4 flange radius is .758579 m.
            float cabFace = .844734f - BodyPhysicsProfile.Delta(L.Id);
            float flangeRadius = rear.R * .758579f / Tread;
            float gap = rear.Z - flangeRadius - cabFace;
            row["visibleCabToFlangeGap"] = R3(gap);
            float expectedGap = L.Id == 34 ? .26445f : .80f;
            if (Math.Abs(gap - expectedGap) > .003f) faults.Add($"visible cab-to-flange gap is {R3(gap)} m (needs {R3(expectedGap)} m)");
        }
        if (L.CabBetweenTrailingAxles && L.Trailing.Count == 1 && L.Trailing[0].Wheels.Count == 2)
        {   // James, 20 Nov 2026: the Little Boy cab front sits midway between its two trailing axles.
            var axles = L.Trailing[0].Wheels; float mid = (axles[0].Z + axles[1].Z) * .5f;
            row["cabVsTrailingMid"] = R3(cab - mid);
            if (Math.Abs(cab - mid) > .05f) faults.Add($"cab front {R3(cab - mid)} m from the midpoint of the trailing axles (needs within .05)");
        }
        if (L.LeadAheadOfCylinders && L.CylFront is float cf && L.Lead.Count == 2)
        {   // James, 19 Nov 2026: the rear lead axle sits 0.41 m ahead of the cylinder front.
            float ahead = L.Lead.Min(w => w.Z) - cf;
            row["leadAheadOfCylinders"] = R3(ahead);
            if (ahead < .41f - .005f) faults.Add($"lead truck rear axle only {R3(ahead)} m ahead of the cylinder front (needs .41)");
        }
        if (L.LeadCentredOnPilot && L.CylFront is float cfP && L.Lead.Count == 1)
        {   float mid = (cfP + PilotBeamRearZ) * .5f; row["leadVsCylinderPilotMid"] = R3(L.Lead[0].Z - mid);
            if (Math.Abs(L.Lead[0].Z - (mid - .15f)) > .004f) faults.Add($"lead wheel is {R3(L.Lead[0].Z - (mid - .15f))} m from its requested 150 mm setback behind the cylinder/pilot midpoint"); }
        if (L.LeadTreadDiameter is float ltd)
        {   row["leadTreadDiameter"] = R3(ltd);
            if (Math.Abs(ltd - L.ExpectLeadTread) > .001f) faults.Add($"lead wheels are {R3(ltd)} m tread diameter, not {L.ExpectLeadTread}"); }
        if (L.Id == 32 && L.CylRear is float cr32 && L.CylFront is float cf32 && L.Lead.Count == 2)
        {   // James 19 Nov 2026: the 4-4-4-4's lead bogie straddles the front cylinders (axle centres clear of each end).
            float rearAx = L.Lead.Min(w => w.Z), frontAx = L.Lead.Max(w => w.Z);
            row["straddleRear"] = R3(cr32 - rearAx); row["straddleFront"] = R3(frontAx - cf32);
            if (rearAx > cr32 - StraddleClear - .005f) faults.Add($"rear lead axle {R3(cr32 - rearAx)} m behind the cylinders (needs {StraddleClear})");
            if (frontAx < cf32 + StraddleClear - .005f) faults.Add($"front lead axle {R3(frontAx - cf32)} m ahead of the cylinders (needs {StraddleClear})");
        }
        if (L.Id >= 12 && L.Id <= 14 && L.Drivers.Count > 0)
        {   // James 22 Nov 2026: the high-speed front driver sits under the crosshead guide; its tank sits on the board.
            float guideRear = L.Off + L.Scale * GuideRearZ, frontZ = L.Drivers.Max(w => w.Z), radius = L.Drivers[0].R;
            row["frontDriverUnderGuide"] = R3(frontZ - guideRear);
            if (frontZ < guideRear - .005f) faults.Add($"front driver z{R3(frontZ)} is {R3(guideRear - frontZ)} m behind the crosshead guide's rear plate (z{R3(guideRear)}); it should sit under the guide");
            float tankBottom = 1.61f + Const("HighSpeedTankLiftM");
            bool overlap = L.Drivers.Any(w => w.Z - w.R < 8.948f && w.Z + w.R > 6.935f);
            row["tankBottomOverWheelTop"] = R3(tankBottom - 2f * radius);
            if (overlap && tankBottom < 2f * radius + .10f) faults.Add($"air tank bottom (Y{R3(tankBottom)}) is {R3(tankBottom - 2f * radius)} m over the wheel tops under it (needs .10): raise it onto the running board");
        }        if (L.GuideMapped && L.Drivers.Count > 0 && L.Source == "source")
        {   // The native crosshead guide has a 0.14 m rear plate at z7.07 (front z8.92). The Hudson
            // mapping carries it to Off + Scale * z, so on the 4-coupled layouts, whose drivers sit
            // ahead of it, the plate lands inside the front driver. ShortenCrossheadGuides holds the
            // guide's front end and pulls its rear end forward to clear the front tyre.
            float rearPlate = L.Off + L.Scale * GuideRearZ, frontEnd = L.Off + L.Scale * GuideFrontZ, plate = L.Scale * GuidePlate;
            if (L.GuideAdvance != 0f)
            {
                plate *= (frontEnd - rearPlate + L.GuideAdvance) / (frontEnd - rearPlate);
                rearPlate -= L.GuideAdvance;
            }
            var fd = L.Drivers.OrderByDescending(w => w.Z).First();
            float limit = fd.Z + fd.R + GuideDriverClearance;
            if (src.Contains("ShortenCrossheadGuides") && rearPlate < limit && rearPlate + plate > fd.Z - fd.R)
            {
                float newRear = Math.Min(limit, frontEnd - MinGuideLength);
                plate *= (frontEnd - newRear) / (frontEnd - rearPlate); rearPlate = newRear;
            }
            row["guideRear"] = R3(rearPlate); row["guideLength"] = R3(frontEnd - rearPlate);
            if (rearPlate < limit - .005f && rearPlate + plate > fd.Z - fd.R + .005f)
                faults.Add($"crosshead guide rear plate z{R3(rearPlate)} is inside the front driver (tyre front z{R3(fd.Z + fd.R)}; needs {GuideDriverClearance} m clear)");
            if (frontEnd - rearPlate < MinGuideLength - .005f) faults.Add($"crosshead guide only {R3(frontEnd - rearPlate)} m long (minimum {MinGuideLength})");
        }
        if (L.CylRear is float cr && L.Lead.Count > 0)
        {
            float centre = cr + CylLength * .5f;
            if (L.Lead.Count == 1 && L.Lead[0].Z < centre - .005f) faults.Add($"pony axle {R3(centre - L.Lead[0].Z)} m behind the cylinder centre");
            if (L.Lead.Count == 2)
            {
                float bogie = (L.Lead[0].Z + L.Lead[1].Z) * .5f;
                row["bogieLag"] = R3(centre - bogie);
                if (bogie < centre - BogieLag - .005f) faults.Add($"lead bogie {R3(centre - bogie)} m behind the cylinder centre");
                // James 19 Nov 2026: the Hudson's and Ten-Wheeler's bogie must straddle the cylinder block,
                // one axle centre clear of each end (not both under it).
                if (L.Id == 50)
                {   // James 19 Nov 2026: the truck belongs ahead of the Little Boy's cylinders, not under them.
                    float rearAxle = Math.Min(L.Lead[0].Z, L.Lead[1].Z), cylFront = L.Id == 50 ? L.CylFront.Value : cr + CylLength; // Little Boy: actual front face (cylinders scale with LittleBoyDriverScale)
                    row["leadAheadOfCylinders"] = R3(rearAxle - cylFront);
                    if (rearAxle < cylFront + .41f - .005f) faults.Add($"lead truck rear axle only {R3(rearAxle - cylFront)} m ahead of the cylinders (needs .41: wheel clear)");
                }
                if (L.Id == 5 || L.Id == 3 || L.Id == 4 || WheelArrangement.IsScotchGliderVariant(L.Id) || L.Id == 39 || L.Id == 30 || L.Id == 48 || (L.Id >= 24 && L.Id <= 26))
                {
                    float rearAxle = Math.Min(L.Lead[0].Z, L.Lead[1].Z), frontAxle = Math.Max(L.Lead[0].Z, L.Lead[1].Z);
                    if (L.Drivers.Count > 0 && L.Id != 39)
                    {   // The straddling bogie's rear wheel (r .36) must also clear the front driver tyre.
                        var fdr = L.Drivers.OrderByDescending(w => w.Z).First();
                        float lg = rearAxle - .36f - (fdr.Z + fdr.R);
                        row["leadToDriverGap"] = R3(lg);
                        if (lg < .15f - .005f) faults.Add($"rear lead wheel only {R3(lg)} m ahead of the front driver tyre (needs .15)");
                    }
                    if (L.CylinderAtStock && L.CylFront is float cfs)
                    {   // James, 20 Nov 2026: lead truck rear axle .41 m behind the 4-14-4 cylinders' rear face. 23 Nov 2026: the cylinders
                        // sit midway between the two lead axles (they were at the stock face, z10.22).
                        float cmid = (cfs + cr) * .5f, amid = (L.Lead[0].Z + L.Lead[1].Z + L.FrontLeadSetBack) * .5f;
                        row["cylMiddleVsAxleMiddle"] = R3(cmid - amid);
                        if (L.CylindersMidAxles && Math.Abs(cmid - amid) > .003f) faults.Add($"cylinder middle is {R3(cmid - amid)} m from the middle of the lead axles");
                        if (cr - rearAxle < .41f - .005f) faults.Add($"rear lead axle only {R3(cr - rearAxle)} m behind the cylinders (needs .41)");
                    }
                    if (L.Id == 3 || L.Id == 4 || L.Id == 5 || WheelArrangement.IsScotchGliderVariant(L.Id))
                    {   // James, 21 Nov 2026: native cylinders; each lead wheel's edge (radius of the bogie axle) clears the casing.
                        float wr = L.Lead.Max(w => w.R);
                        row["leadWheelRadius"] = R3(wr);
                        if (rearAxle + wr > cr + .005f) faults.Add($"rear lead wheel reaches {R3(rearAxle + wr - cr)} m under the cylinders");
                        if (frontAxle - wr < (L.CylFront ?? cr + CylLength) - .005f) faults.Add($"front lead wheel reaches {R3((L.CylFront ?? cr + CylLength) - (frontAxle - wr))} m under the cylinders");
                    }
                    row["straddleRear"] = R3(cr - rearAxle); row["straddleFront"] = R3(frontAxle - (L.CylFront ?? cr + CylLength));
                    if (L.Id == 3 || L.Id == 4 || L.Id == 5 || L.Id == (int)WheelArrangementType.s462Alternate)
                    {
                        // James, 3 Dec 2026 (3.1.2): the 4-6-0's rear lead axle goes forward to the casing rear face; it no
                        // longer mirrors the front axle (its wheel edge still clears the casing, checked above).
                        if (L.Id != 3 && Math.Abs(cr - rearAxle - (frontAxle - L.CylFront.Value)) > .005f)
                            faults.Add("the lead axles have unequal clearances to the native casing");
                        // Installed pilot/tyre mesh sweep at the corrected axle datum.
                        if (frontAxle > 10.725f || L.Lead.Max(w => w.R) > .352f)
                            faults.Add("the leading wheel exceeds the measured cowcatcher clearance");
                    }
                    if (rearAxle > cr - StraddleClear - .005f) faults.Add($"rear lead axle {R3(cr - rearAxle)} m behind the cylinders (needs {StraddleClear})");
                    if (frontAxle < (L.CylFront ?? cr + CylLength) + StraddleClear - .005f) faults.Add($"front lead axle {R3(frontAxle - (L.CylFront ?? cr + CylLength))} m ahead of the cylinders (needs {StraddleClear})");
                }
            }
        }
        row["faults"] = faults;
        return row;
    }
    static float R3(float v) => (float)Math.Round(v, 3);

    // James, 26 Nov 2026: 4-2-2 Stirling Single = the Super Single (fitted kit, single driver, trailing axle)
    // with a lead bogie centred on its former front axle. Constants are read from StirlingLayout.cs.
    internal static string StirlingSource;
    private static JObject StirlingBogie(int id)
    {
        float S(string name)
        {
            var m = Regex.Match(StirlingSource ?? "", @"\b" + name + @"\s*=\s*(?<v>-?[0-9.]+)f");
            if (!m.Success) throw new Exception("Fleet model cannot read Stirling " + name);
            return F(m.Groups["v"].Value);
        }
        float centre = S("FrontCarryingZ"), half = S("BogieHalfWheelbase"), driverZ = S("DriverZ"), trailZ = S("RearCarryingZ");
        float radius = S("RearCarryingRadius") * .8f, flange = radius * .38681f / .355f; // FrontCarryingRadius, FlangeRatio
        float rail = S("RailY"), driverR = (S("BoilerAxisY") + S("BoilerRadius") - rail) * .5f;
        float cylinderBottom = rail + driverR - S("CylinderRadius");
        // 3 Dec 2026 (3.1.2): the front axle sits under the authored front axle box (FrontCarryingZ).
        float front = centre, rear = centre - half - S("BogieRearSetbackM");
        var faults = new JArray();
        if (front - rear < 2f * flange + .1f) faults.Add("Bogie wheel flanges are less than 100 mm apart.");
        // At the pilot frame's lowest height (y.3) the front flange stays 20 mm behind it.
        if (front + (float)Math.Sqrt(flange * flange - (radius - .3f) * (radius - .3f)) > PilotBeamRearZ - .02f) faults.Add("Front bogie wheel reaches the pilot frame.");
        if (radius + flange > cylinderBottom - .1f) faults.Add("Bogie wheel tops are within 100 mm of the outside cylinders.");
        if (rear - flange < driverZ + driverR + .028f + .4f) faults.Add("Rear bogie flange is within 400 mm of the driver.");
        // James, 3 Dec 2026 (3.1.2): each bogie axle sits under its own suspension's axle box (the authored front
        // spring at z10.20, its copy moved to the rear axle). Formerly the front spring sat between the two axles.
        if (Math.Abs(front - centre) > .001f) faults.Add("The front bogie axle is not under the authored front axle box.");
        return new JObject {
            ["id"] = id, ["name"] = WheelArrangement.WheelArrangementNames[id], ["source"] = "source",
            ["axles"] = new JArray(new[] { front, rear, driverZ, trailZ }.Select(v => (object)R3(v))),
            ["leadTreadDiameter"] = R3(2f * radius), ["driverDiameter"] = R3(2f * driverR), ["faults"] = faults
        };
    }

    private static JObject Inspection(int id)
    {
        float f = Const("FrontPivotZ"), r = Const("RearPivotZ");
        float frontHalf = Const("InspectionFrontHalfWheelbaseM"), rearHalf = Const("InspectionRearHalfWheelbaseM");
        float setback = Const("InspectionDriverSetbackM"), pony = Const("InspectionPonyRadiusM"), small = Const("InspectionSmallRadiusM");
        float lead = Const("InspectionLeadZ"), tail = Const("InspectionTailZ");
        var z = new[] { lead, f + frontHalf, f - frontHalf }
            .Concat(Native.Take(4).Select(v => v - setback)).Concat(new[] { r + rearHalf, r - rearHalf, tail }).ToArray();
        var radius = new[] { small, pony, pony, .75858f, Tread, Tread, .75858f, small, small, small };
        var faults = new JArray();
        for (int i = 1; i < z.Length; i++)
            if (z[i - 1] - radius[i - 1] < z[i] + radius[i] + .04f) faults.Add("Axles " + i + " and " + (i + 1) + " lack clearance.");
        if (lead - small <= 10.22f || f + frontHalf + pony >= CylNativeRear) faults.Add("Carrying wheels do not straddle the stock cylinders.");
        float leadAhead = lead - 10.22f, ponyBehind = CylNativeRear - (f + frontHalf);
        if (Math.Abs(leadAhead - ponyBehind) > .005f) faults.Add($"Lead wheel is {R3(leadAhead)} m ahead of the cylinders but the near pony wheel is {R3(ponyBehind)} m behind them (James, 23 Nov 2026: equal).");
        float delta = BodyPhysicsProfile.Delta(id);
        if (tail >= .844734f - delta || tail <= -2.258f - delta) faults.Add("Rear single is outside the cab roof.");
        // James, 22 Nov 2026: the rear single sits under the front half of the cab (visible side .844734 .. rear wall
        // -1.04, less delta) and the rear bogie's wheels stay ahead of the cab front, under the firebox.
        float cabFace = .844734f - delta, cabHalf = (.844734f + 1.04f) * .5f;
        if (tail > cabFace || tail < cabFace - cabHalf) faults.Add("Rear single is not under the front half of the cab.");
        if (r - rearHalf - small < CabFront - delta + .05f) faults.Add("Rear bogie wheel is not ahead of the cab front (under the firebox).");
        return new JObject {
            ["id"] = id, ["name"] = WheelArrangement.WheelArrangementNames[id], ["source"] = "source",
            ["axles"] = new JArray(z.Select(v => (object)R3(v))),
            ["bogiePivots"] = new JArray(f, r), ["cabFront"] = R3(CabFront - delta),
            ["driverDiameter"] = R3(2f * Tread), ["faults"] = faults
        };
    }

    internal static JArray Run(string source)
    {
        src = source;
        var rows = new JArray();
        for (int id = 0; id < WheelArrangement.SupportedCount; id++)
        {
            bool bespoke = WheelArrangement.IsArticulatedId(id) || id == 36 || id == 39;
            rows.Add(id == (int)WheelArrangementType.s686 ? Inspection(id) : id == (int)WheelArrangementType.s422 ? StirlingBogie(id)
                // 56 is the 6-8-6's chassis under the Turbine; its own placement is runtime-checked.
                : Evaluate(id == (int)WheelArrangementType.s686Turbine ? new Layout { Id = id, Source = "unmodelled" }
                : id == (int)WheelArrangementType.s264 || id == (int)WheelArrangementType.s264T ? Adriatic(id) : id == (int)WheelArrangementType.s282T ? MikadoTank() : bespoke ? Logged(id) : Conventional(id)));
        }
        return rows;
    }
}

// Values the model reads from compiled-out production files (kept in sync by
// the validator script, which checks these literals in the source).
internal static class WheelRearrangerConstants
{
    internal const float ReservoirClearDriverScale = 1.11f, ScotchDriverScale = 1.335f;
    internal static bool FullCasing(int id) => id == 12 || id == 13 || id == 14 || id == 48 || id == 4 || id == 5 || WheelArrangement.IsScotchGliderVariant(id) ||
        id == 0 || id == 1 || id == 2 || id == 35 || id == 3 || (id >= 27 && id <= 30);
}
