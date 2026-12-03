$ErrorActionPreference = 'Stop'
# Offline checks of the Stage 2 curve-drag model (RearrangedS282\CurveDragModel.cs).
# Geometry is the measured driver body z from the 1.7.4 capture
# (power-20261019-182301-729.jsonl). Runtime forces and audio need in-game testing.
$output = Join-Path $PSScriptRoot 'build\curve-drag-validation'
New-Item -ItemType Directory -Force $output | Out-Null
$harness = @'
using System;
using System.Collections.Generic;
using static RearrangedS282.CurveDragModel;
namespace RearrangedS282
{
 public static class CurveDragHarness
 {
  static int checks;
  static void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); checks++; }
  static Axle[] G(double[] z, bool[] f) => WithPlay(z, f);
  public static int Main()
  {
   double weight = 111000 * 9.81;
   var stock = new[] { G(StockZ, StockFlanged) };
   var f4144 = new[] { G(new[] { 8.686, 7.511, 6.436, 5.362, 4.293, 3.221, 2.149 }, new[] { true, false, false, false, false, true, true }) };
   var f4144AllFlanged = new[] { G(new[] { 8.686, 7.511, 6.436, 5.362, 4.293, 3.221, 2.149 }, new[] { true, true, true, true, true, true, true }) };
   var mallet = new[] { G(new[] { 8.443, 7.28, 6.117 }, new[] { true, false, false }), G(new[] { 3.71, 2.545, 1.38 }, new[] { true, false, false }) };
   var duplex = new[] { G(new[] { 8.0, 6.3 }, new[] { true, false }), G(new[] { 4.75, 3.2 }, new[] { true, false }) };
   var triplex = new[] { G(new[] { 7.455 }, new[] { true }), G(new[] { 4.254 }, new[] { true }), G(new[] { 1.05 }, new[] { true }) };
   var radii = new[] { 35.0, 50, 60, 80, 100, 150, 200, 300, 400, 600, 1000, 2500, 5000 };
   foreach (var layout in new[] { stock, f4144, mallet, duplex, triplex })
    Check(ExtraN(layout, 0, weight / 11, weight) == 0 && ExtraN(layout, double.NaN, weight / 11, weight) == 0, "Straight or unmeasured track adds nothing");
   double previous = 0;
   for (int i = radii.Length - 1; i >= 0; i--)
   {
    double k = 1 / radii[i], r = radii[i];
    Check(ExtraN(stock, k, weight / 6, weight) == 0, $"Stock 2-8-2 gets no extra drag at R{r}");
    Check(ExtraN(stock, -k, weight / 6, weight) == 0, $"Curve direction irrelevant for stock at R{r}");
    double x4144 = ExtraN(f4144, k, weight / 11, weight);
    Check(x4144 >= 0 && x4144 == ExtraN(f4144, -k, weight / 11, weight), $"4-14-4 extra non-negative and direction-independent at R{r}");
    Check(x4144 + 1e-9 >= previous, $"4-14-4 extra rises as the curve tightens (R{r})");
    previous = x4144;
    Check(ExtraN(mallet, k, weight / 8, weight) <= x4144 + 1e-9, $"Mallet never drags more than the 4-14-4 at R{r}");
    Check(ExtraN(triplex, k, weight / 5, weight) == 0, $"Triplex single-axle engines self-steer at R{r}");
    Check(ExtraN(duplex, k, weight / 6, weight) == 0, $"2-4-4-2 short engines curve no worse than stock at R{r}");
    Check(Groups(f4144AllFlanged, k, weight / 11).FlangeN + 1e-9 >= Groups(f4144, k, weight / 11).FlangeN, $"Blind drivers never add flange drag at R{r}");
    Check(Groups(stock, k, weight / 6).FlangeN == 0, $"Two flanged drivers always fit the curve at R{r}");
    double rockl = (r >= 300 ? 650 / (r - 55) : 500 / (r - 30)) * weight / 1000;
    Check(x4144 <= 1.5 * rockl + 500, $"4-14-4 extra stays within 1.5x Rockl whole-car resistance at R{r}");
    if (r >= 400) Check(x4144 < 500, $"4-14-4 extra negligible on broad curves (R{r})");
   }
   Check(ExtraN(f4144, 1 / 80.0, weight / 11, weight) > 2500, "4-14-4 pays noticeably on an 80 m curve");
   Check(ExtraN(f4144, 1 / 50.0, weight / 11, weight) > 8000, "4-14-4 pays heavily on a 50 m curve");
   var play = G(new[] { 1.0, 3.0, 2.0, 5.0, 4.0 }, new[] { true, true, true, true, true });
   Check(play[0].Z == 5 && play[4].Z == 1, "Axles ordered front to back");
   Check(Math.Abs(play[0].FreeM - (FlangewayM + SideplayM + LeadDriverExtraM)) < 1e-12 && Math.Abs(play[1].FreeM - (FlangewayM + SideplayM)) < 1e-12, "Lead driver of a long group gets the lateral-motion allowance");
   Check(Math.Abs(G(StockZ, StockFlanged)[0].FreeM - (FlangewayM + SideplayM)) < 1e-12, "Four-coupled lead driver gets no allowance");
   Check(SquealLevel(5000, weight, 0) == 0 && SquealLevel(5000, weight, .4) == 0, "No squeal at standstill or creeping");
   Check(SquealLevel(0, weight, 10) == 0, "No squeal without extra drag");
   Check(SquealLevel(1e9, weight, 10) == 1, "Squeal capped at 1");
   Check(SquealLevel(10000, weight, 10) > SquealLevel(5000, weight, 10), "Squeal rises with extra drag");
   foreach (var r in new[] { 50.0, 80, 100, 150, 200, 400 })
    Console.Error.WriteLine($"R{r,5}: 4-14-4 +{ExtraN(f4144, 1 / r, weight / 11, weight) / 1000:F2} kN, Mallet +{ExtraN(mallet, 1 / r, weight / 8, weight) / 1000:F2} kN, squeal {SquealLevel(ExtraN(f4144, 1 / r, weight / 11, weight), weight, 8):F3}");
   // Long-rigid derail stress (3.1.2 A/B targets). Lateral stress on a fixed curve rises with v^2;
   // the native gate is 0.021 above 10 km/h. Stock onset v0 is where c*v0^2 = 0.021.
   Check(DerailDeltaKmh(4) == 0 && DerailDeltaKmh(3) == 0 && DerailDeltaKmh(2) == 0 && DerailDeltaKmh(1) == 0 && DerailDeltaKmh(0) == 0, "Stock, duplex, articulated short engines and singles keep native derail stress");
   Check(DerailDeltaKmh(5) == 5 && DerailDeltaKmh(6) == 10 && DerailDeltaKmh(7) >= 25, "Targets: 10-coupled 5, 12-coupled 10, 4-14-4 at least 25 km/h");
   Check(DerailCurveRamp(0) == 0 && DerailCurveRamp(double.NaN) == 0 && DerailCurveRamp(1 / 1000.0) == 0 && DerailCurveRamp(1 / 5000.0) == 0, "Tangent and broad curves add nothing");
   Check(DerailCurveRamp(1 / 300.0) == 1 && DerailCurveRamp(1 / 190.0) == 1 && DerailCurveRamp(-1 / 150.0) == 1, "Full effect on tight curves and diverging turnouts, either hand");
   Check(DerailLateralWeight(50, 0, 10) == 1, "No delta, no weight");
   Check(Math.Abs(DerailLateralWeight(3, 25, 10) - DerailLateralWeight(10, 25, 10)) < 1e-12, "Weight floored at the native minimum derail speed");
   foreach (var r in new[] { 300.0, 190, 150 })
    foreach (var v0 in new[] { 40.0, 60, 80, 100 })
     foreach (var axles in new[] { 5, 6, 7 })
     {
      double c = .021 / (v0 * v0), d = DerailDeltaKmh(axles) * DerailCurveRamp(1 / r), onset = v0;
      for (double v = 10.01; v < v0; v += .01) if (c * v * v * DerailLateralWeight(v, d, 10) > .021) { onset = v; break; }
      Check(Math.Abs(v0 - onset - d) < .05, $"{axles}-coupled start gate {d:0} km/h earlier at R{r}, stock onset {v0} km/h (got {v0 - onset:F2})");
      Check(c * (v0 - d) * (v0 - d) * DerailLateralWeight(v0 - d, d, 10) >= c * v0 * v0 * .999, $"{axles}-coupled buildup increment at v0-{d:0} matches stock at v0 (R{r})");
     }
   foreach (var axles in new[] { 5, 6, 7 })
    Console.Error.WriteLine($"Derail: {axles} rigid axles, delta {DerailDeltaKmh(axles):0} km/h at R300 and tighter, {DerailDeltaKmh(axles) * DerailCurveRamp(1 / 500.0):F1} at R500, 0 at R1000+; weight at 40 km/h {DerailLateralWeight(40, DerailDeltaKmh(axles), 10):F2}");
   bool threw = false;
   try { WithPlay(new[] { 1.0 }, new[] { true, false }); } catch (ArgumentException) { threw = true; }
   Check(threw, "Mismatched driver data rejected");
   Console.WriteLine(checks);
   return 0;
  }
 }
}
'@
$harnessPath = Join-Path $output 'CurveDragHarness.cs'
Set-Content -LiteralPath $harnessPath -Value $harness -Encoding utf8
$model = Join-Path $PSScriptRoot 'RearrangedS282\CurveDragModel.cs'
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
 <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>CURVE_MODEL_TEST</DefineConstants><NuGetAudit>false</NuGetAudit><StartupObject>RearrangedS282.CurveDragHarness</StartupObject></PropertyGroup>
 <ItemGroup><Compile Include="$harnessPath"/><Compile Include="$model"/></ItemGroup>
</Project>
"@
$projectPath = Join-Path $output 'CurveDrag.Validation.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding utf8
$result = & 'C:/Program Files/dotnet/dotnet.exe' run --project $projectPath --configuration Release
if ($LASTEXITCODE -ne 0) { $result; throw 'Curve drag validation failed.' }
$count = [int]($result | Select-Object -Last 1)
$report = [ordered]@{ passed=$true;checks=$count;source='RearrangedS282\CurveDragModel.cs with geometry measured in the 1.7.4 capture';limitations='Model maths only; bogie forces, wheelslip gating and squeal audio need in-game testing.' }
$report | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'validation.json') -Encoding utf8
$report | ConvertTo-Json
