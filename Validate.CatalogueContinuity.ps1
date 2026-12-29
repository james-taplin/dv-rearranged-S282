param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\offline-validation\CatalogueContinuity'))
# Saved arrangement IDs are save data: every ID in the baseline catalogue must keep its enum
# name, display name, wheel groups, carrying-wheel count, classification and powered-tender
# eligibility; new IDs only append. Baseline e0a5fe71 is the 58-ID catalogue (IDs 0-57,
# through the 4-8-8-4 Fat Fellow); this candidate appends the 2-6-4 Adriatic at ID58. Both are
# compiled as the shipped Stage 3 build (B99_TURBINE_TRIAL), which is what holds IDs 56 and up.
# (Previous baseline 1c65795d covered the 2-8-8-2's addition at ID55.)
# 26 Nov 2026: moved from Add-Type (which needs pwsh 7 for -CompilerOptions and C# 6) to a
# small dotnet project, matching the other offline suites.
$ErrorActionPreference='Stop'
$baseline='e0a5fe71'
# git show output is UTF-8 (ID 6's name has an en dash); Windows PowerShell would decode it with the OEM code page.
[Console]::OutputEncoding=[Text.Encoding]::UTF8
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
function PriorSource([string]$path) {
    $source=(& git -C $PSScriptRoot show "${baseline}:$path") -join "`n"
    if ($LASTEXITCODE -ne 0 -or -not $source) { throw "Missing catalogue baseline $baseline for $path" }
    return $source.Replace('namespace RearrangedS282','namespace PriorS282')
}
$prior=Join-Path $OutputDirectory 'Prior.cs'
Set-Content -LiteralPath $prior -Value ((PriorSource 'RearrangedS282/WheelArrangement.cs')+"`n"+(PriorSource 'RearrangedS282/PoweredTenderPolicy.cs')) -Encoding UTF8
$program=Join-Path $OutputDirectory 'Program.cs'
Set-Content -LiteralPath $program -Encoding UTF8 -Value @'
using System;
using System.Linq;
static class Program
{
    static int checks;
    static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
    static int Main(string[] args)
    {
        Check(PriorS282.WheelArrangement.SupportedCount == 58, "Baseline must contain 58 IDs");
        Check(RearrangedS282.WheelArrangement.SupportedCount == 59, "Candidate must contain 59 IDs");
        for (int id = 0; id < PriorS282.WheelArrangement.SupportedCount; id++)
        {
            Check(Enum.IsDefined(typeof(PriorS282.WheelArrangementType), id) && Enum.IsDefined(typeof(RearrangedS282.WheelArrangementType), id), "ID " + id + " is missing");
            Check(((PriorS282.WheelArrangementType)id).ToString() == ((RearrangedS282.WheelArrangementType)id).ToString(), "Saved enum mapping changed for ID " + id);
            Check(PriorS282.WheelArrangement.WheelArrangementNames[id] == RearrangedS282.WheelArrangement.WheelArrangementNames[id], "Saved name changed for ID " + id);
            Check(PriorS282.WheelArrangement.LocomotiveWheels(id).SequenceEqual(RearrangedS282.WheelArrangement.LocomotiveWheels(id)), "Wheel groups changed for ID " + id);
            Check(PriorS282.WheelArrangement.NumOfNondrivenWheels[id] == RearrangedS282.WheelArrangement.NumOfNondrivenWheels[id], "Carrying wheel count changed for ID " + id);
            Check(PriorS282.WheelArrangement.IsConventionalId(id) == RearrangedS282.WheelArrangement.IsConventionalId(id), "Conventional classification changed for ID " + id);
            Check(PriorS282.WheelArrangement.IsArticulatedId(id) == RearrangedS282.WheelArrangement.IsArticulatedId(id), "Articulated classification changed for ID " + id);
            Check(PriorS282.PoweredTenderPolicy.Supports(id) == RearrangedS282.PoweredTenderPolicy.Supports(id), "Powered-tender eligibility changed for ID " + id);
        }
        const int added = 58;
        Check(((RearrangedS282.WheelArrangementType)added).ToString() == "s264", "ID 58 is not the 2-6-4 Adriatic");
        Check(RearrangedS282.WheelArrangement.WheelArrangementNames[added] == "2-6-4 Adriatic", "ID 58 display name");
        Check(string.Join("-", RearrangedS282.WheelArrangement.LocomotiveWheels(added)) == "2-6-4" && RearrangedS282.WheelArrangement.NumOfNondrivenWheels[added] == 6, "ID 58 wheel groups");
        Check(RearrangedS282.WheelArrangement.IsConventionalId(added) && !RearrangedS282.WheelArrangement.IsArticulatedId(added) && RearrangedS282.WheelArrangement.IsSupportedId(added), "ID 58 classification");
        Check(RearrangedS282.PoweredTenderPolicy.Supports(added) == RearrangedS282.PoweredTenderPolicy.Supports(44), "The 2-6-4 takes a powered tender like the 2-6-2");
        Check(Enumerable.Range(0, 59).Count(RearrangedS282.WheelArrangement.IsSingleDriver) == 2, "Only the 2-2-2 and 4-2-2 are single-driver arrangements");
        Check(!RearrangedS282.WheelArrangement.IsSupportedId(59), "Unknown ID 59 rejected");
        System.IO.File.WriteAllText(args[0], "{\"passed\":true,\"checks\":" + checks + ",\"baselineCommit\":\"e0a5fe71\",\"unchangedIds\":\"0-57\",\"newIds\":[58]," +
            "\"limitations\":\"Catalogue source comparison; does not execute physical bogies, save files or Unity gameplay.\"}");
        Console.WriteLine("Catalogue continuity passed: " + checks + " checks");
        return 0;
    }
}
'@
$project=@"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD;B99_TURBINE_TRIAL</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup>
<ItemGroup><Compile Include="$prior"/><Compile Include="$PSScriptRoot\RearrangedS282\WheelArrangement.cs"/><Compile Include="$PSScriptRoot\RearrangedS282\PoweredTenderPolicy.cs"/><Compile Include="$program"/></ItemGroup>
</Project>
"@
$projectPath=Join-Path $OutputDirectory 'CatalogueContinuity.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding UTF8
$report=Join-Path $OutputDirectory 'validation.json'
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- $report
if($LASTEXITCODE -ne 0){throw 'Catalogue continuity validation failed'}
Get-Content -LiteralPath $report -Raw
