param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\offline-validation\CatalogueContinuity'))
# Saved arrangement IDs are save data: every ID in the baseline catalogue must keep its enum
# name, display name, wheel groups, carrying-wheel count, classification and powered-tender
# eligibility; new IDs only append. Baseline d73d618c is the 54-ID catalogue (IDs 0-53,
# through the 6-8-6 Easy Rider); this candidate appends the 4-2-2 Stirling Single at ID54.
# 26 Nov 2026: moved from Add-Type (which needs pwsh 7 for -CompilerOptions and C# 6) to a
# small dotnet project, matching the other offline suites.
$ErrorActionPreference='Stop'
$baseline='d73d618c'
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
        Check(PriorS282.WheelArrangement.SupportedCount == 54, "Baseline must contain 54 IDs");
        Check(RearrangedS282.WheelArrangement.SupportedCount == 55, "Candidate must contain 55 IDs");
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
        const int added = 54;
        Check(((RearrangedS282.WheelArrangementType)added).ToString() == "s422", "ID 54 is not the 4-2-2");
        Check(RearrangedS282.WheelArrangement.WheelArrangementNames[added] == "4-2-2 Stirling Single", "ID 54 display name");
        Check(string.Join("-", RearrangedS282.WheelArrangement.LocomotiveWheels(added)) == "4-2-2" && RearrangedS282.WheelArrangement.NumOfNondrivenWheels[added] == 6, "ID 54 wheel groups");
        Check(RearrangedS282.WheelArrangement.IsConventionalId(added) && !RearrangedS282.WheelArrangement.IsArticulatedId(added) && RearrangedS282.WheelArrangement.IsSupportedId(added), "ID 54 classification");
        Check(!RearrangedS282.PoweredTenderPolicy.Supports(added) && !RearrangedS282.PoweredTenderPolicy.Supports(36), "The 4-2-2, like the 2-2-2, has no powered tender");
        Check(RearrangedS282.WheelArrangement.IsSingleDriver(36) && RearrangedS282.WheelArrangement.IsSingleDriver(added) &&
            Enumerable.Range(0, 55).Count(RearrangedS282.WheelArrangement.IsSingleDriver) == 2, "Only the 2-2-2 and 4-2-2 are single-driver arrangements");
        Check(!RearrangedS282.WheelArrangement.IsSupportedId(55), "Unknown ID 55 rejected");
        System.IO.File.WriteAllText(args[0], "{\"passed\":true,\"checks\":" + checks + ",\"baselineCommit\":\"d73d618c\",\"unchangedIds\":\"0-53\",\"newIds\":[54]," +
            "\"limitations\":\"Catalogue source comparison; does not execute physical bogies, save files or Unity gameplay.\"}");
        Console.WriteLine("Catalogue continuity passed: " + checks + " checks");
        return 0;
    }
}
'@
$project=@"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup>
<ItemGroup><Compile Include="$prior"/><Compile Include="$PSScriptRoot\RearrangedS282\WheelArrangement.cs"/><Compile Include="$PSScriptRoot\RearrangedS282\PoweredTenderPolicy.cs"/><Compile Include="$program"/></ItemGroup>
</Project>
"@
$projectPath=Join-Path $OutputDirectory 'CatalogueContinuity.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding UTF8
$report=Join-Path $OutputDirectory 'validation.json'
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- $report
if($LASTEXITCODE -ne 0){throw 'Catalogue continuity validation failed'}
Get-Content -LiteralPath $report -Raw
