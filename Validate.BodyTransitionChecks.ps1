param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/body-transition-repair-3.0.3/structural-body'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$source=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/Stage2RuntimeChecks.cs') -Raw
function Extract([string]$signature){
 $start=$source.IndexOf($signature);if($start -lt 0){throw "Missing $signature"}
 $body=$source.IndexOf('{',$start);$depth=0
 for($i=$body;$i -lt $source.Length;$i++){if($source[$i] -eq '{'){$depth++};if($source[$i] -eq '}'){$depth--;if($depth -eq 0){break}}}
 $source.Substring($start,$i-$start+1)
}
$cases=[regex]::Match($source,'internal static int\[\] BodyTransitionCases\(\)=>.*?;',[Text.RegularExpressions.RegexOptions]::Singleline).Value
if(-not $cases){throw 'Missing body transition cases'}
$methods=@($cases,(Extract 'private static IEnumerator RunBodyChanges('),(Extract 'private static IEnumerator WaitForConversionReady('),(Extract 'internal static bool InspectRotation('),(Extract 'internal static bool StopForRotation('),(Extract 'internal static bool CanRunBodySuite(')) -join "`n"
$source=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/Stage2RuntimeChecks.Rotation.cs') -Raw
$methods+='internal const double RotationRollLimitDegrees=1.0;'+(Extract 'internal static double RelativeRoll(')+(Extract 'internal static void ValidateRotation(')
$actual='using System;using System.Collections;using System.Collections.Generic;using System.Linq;using UnityEngine;using Newtonsoft.Json.Linq;namespace RearrangedS282 {internal static partial class Stage2RuntimeChecks {internal static bool ArticulatedOnly;internal static bool InRun(int id)=>true;'+$methods+'}}'
$switch=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/WheelRearranger.Conventional.cs') -Raw
$message=[regex]::Match($switch,'internal static string ConversionErrorMessage\(Exception ex\)\s*=>[^\r\n]+').Value
$source=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/WheelRearranger.BodyLength.cs') -Raw
$manual=Extract 'internal bool TrySwitchBodyLength('
$actual+='namespace RearrangedS282 {internal partial class WheelRearranger {'+$message+$manual+'}}'
$actual | Set-Content (Join-Path $out 'Actual.cs') -Encoding utf8
$source=Get-Content (Join-Path $PSScriptRoot 'RearrangedS282/Stage2RuntimeChecks.cs') -Raw
if($switch.IndexOf('CruzBodyCompatibility.Set(loco,true);') -gt $switch.IndexOf('BodyMassPhysics.For(loco).Capture(loco);') -or -not $switch.Contains('CruzBodyCompatibility.Set(loco,true);')){throw 'Native mass baseline must be captured with Cruz suspended'}
if(-not $switch.Contains('try{return TrySwitchBodyLength(id);}')){throw 'Structural body conversion must use actual manual transaction'}
if(-not $source.Contains('yield return RunBodyChanges(runner,subject,control,report);')){throw 'Fleet structural suite must exercise body transitions'}
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup><ItemGroup><Compile Include="$out/Actual.cs"/><Compile Include="$PSScriptRoot/evidence/structural-body-tests/Program.cs"/><Reference Include="Newtonsoft.Json"><HintPath>B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed/Newtonsoft.Json.dll</HintPath></Reference></ItemGroup></Project>
"@ | Set-Content (Join-Path $out 'Checks.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' run --project (Join-Path $out 'Checks.csproj') -c Release -- $out
if($LASTEXITCODE -ne 0){throw 'Structural body coroutine fixture failed'}
