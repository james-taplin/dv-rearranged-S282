param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/review-repairs-3.0.7.2/managed'))
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $out | Out-Null
function Extract([string]$source,[string]$signature){
    $start=$source.IndexOf($signature);if($start -lt 0){throw "Missing $signature"}
    $body=$source.IndexOf('{',$start);$depth=0
    for($i=$body;$i -lt $source.Length;$i++){
        if($source[$i] -eq '{'){$depth++};if($source[$i] -eq '}'){$depth--;if($depth -eq 0){break}}
    }
    $source.Substring($start,$i-$start+1)
}
$stage=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/Stage2RuntimeChecks.cs') -Raw
$cup=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/WheelRearranger.BigEndOiling.cs') -Raw
$oil=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/BigEndOiling.cs') -Raw
$baseline=Join-Path $PSScriptRoot 'evidence/review-repairs-tests/baseline'
$oldStage=Get-Content (Join-Path $baseline 'RunBodySuite.txt') -Raw
$oldCup=Get-Content (Join-Path $baseline 'BuildBigEndCupsLater.txt') -Raw
$methods=@('private static void WriteReport(', 'private static void StartRun(', 'private static IEnumerator GuardRun(', 'internal static void Cancel(') | ForEach-Object {Extract $stage $_}
$actual='using System;using System.Collections;using System.Collections.Generic;using System.Linq;using Newtonsoft.Json.Linq;using UnityEngine;namespace RearrangedS282 {internal static partial class Stage2RuntimeChecks {internal static string ReportFileName=>"stage2-runtime-checks.json";'+($methods -join "`n")+'}}'
$actual+='namespace RearrangedS282 {internal partial class WheelRearranger {'+(Extract $cup 'private IEnumerator BuildBigEndCupsLater(')+(Extract $cup 'private void FailBigEndCups(')+(Extract $oldCup 'private IEnumerator BuildBigEndCupsLater(').Replace('BuildBigEndCupsLater(','BaselineBuildBigEndCupsLater(')+'}}'
$actual+='namespace RearrangedS282 {internal static partial class BigEndOiling {'+(Extract $oil 'internal static void DeactivateExtras(')+(Extract $oil 'private static void HoldUnusedFull(')+'}}'
$actual+='namespace RearrangedS282 {internal static partial class BaselineStage {'+(Extract $oldStage 'private static IEnumerator RunBodySuite(')+'}}'
$actual | Set-Content (Join-Path $out 'Actual.cs') -Encoding utf8
$oldParser=(Get-Content (Join-Path $baseline 'CharWordReader.cs') -Raw).Replace('namespace Dummiesman {','namespace BaselineDummiesman {')
$oldParser | Set-Content (Join-Path $out 'BaselineParser.cs') -Encoding utf8
$parser=Join-Path $PSScriptRoot 'RearrangedS282/OBJImport/CharWordReader.cs'
$oilPlan=Join-Path $PSScriptRoot 'RearrangedS282/BigEndOilingPlan.cs'
$program=Join-Path $PSScriptRoot 'evidence/review-repairs-tests/Program.cs'
$json='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed/Newtonsoft.Json.dll'
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><DefineConstants>OIL_PLAN_TEST</DefineConstants><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup><ItemGroup><Compile Include="$out/Actual.cs"/><Compile Include="$out/BaselineParser.cs"/><Compile Include="$parser"/><Compile Include="$oilPlan"/><Compile Include="$program"/><Reference Include="Newtonsoft.Json"><HintPath>$json</HintPath></Reference></ItemGroup></Project>
"@ | Set-Content (Join-Path $out 'Checks.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' run --project (Join-Path $out 'Checks.csproj') -c Release -- $out
if($LASTEXITCODE -ne 0){throw 'Review repair managed regression failed'}
$report=Get-Content (Join-Path $out 'validation.json') -Raw | ConvertFrom-Json
$report | Add-Member -NotePropertyName sourceHashes -NotePropertyValue @(@('RearrangedS282/OBJImport/CharWordReader.cs','RearrangedS282/Stage2RuntimeChecks.cs','RearrangedS282/WheelRearranger.BigEndOiling.cs','RearrangedS282/BigEndOiling.cs','RearrangedS282/BigEndOilingPlan.cs','evidence/review-repairs-tests/Program.cs','Validate.ReviewRepairs.ps1') | ForEach-Object {[ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $_)).Hash}})
$report | Add-Member -NotePropertyName baselineSourceCommit -NotePropertyValue '16faa4a'
$report | Add-Member -NotePropertyName baselineHashes -NotePropertyValue @(@('CharWordReader.cs','RunBodySuite.txt','BuildBigEndCupsLater.txt','PROVENANCE.txt') | ForEach-Object {[ordered]@{path=(Join-Path $baseline $_);sha256=(Get-FileHash -LiteralPath (Join-Path $baseline $_)).Hash}})
$report | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $out 'validation.json') -Encoding utf8
$report | Select-Object passed,checks,negativeControls,limitations | ConvertTo-Json -Depth 4
