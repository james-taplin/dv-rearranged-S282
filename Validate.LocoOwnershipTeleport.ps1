param(
    [string]$SourcePath=(Join-Path $PSScriptRoot 'build/loco-ownership-3.0.7.2/native-lo/LocoOwnership.Shared/CarTeleporter.cs'),
    [string]$LocoOwnershipDll='B:/SteamLibrary/steamapps/common/Derail Valley/Mods/LocoOwnership/LocoOwnership.dll',
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/loco-ownership-3.0.7.2/teleport-contract')
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $out | Out-Null
if(-not(Test-Path -LiteralPath $SourcePath)){
    $decompiled=Join-Path $out 'installed-source'
    & (Join-Path $env:USERPROFILE '.dotnet/tools/ilspycmd.exe') -t 'LocoOwnership.Shared.CarTeleporter' $LocoOwnershipDll -o $decompiled
    if($LASTEXITCODE -ne 0){throw 'Could not inspect the installed LO requesting contract'}
    $SourcePath=Join-Path $decompiled 'LocoOwnership.Shared.CarTeleporter.decompiled.cs'
}
$source=Get-Content -LiteralPath $SourcePath -Raw
$signature='public static IEnumerator TeleportLocomotive('
$start=$source.IndexOf($signature)
if($start -lt 0){throw 'Expected LO TeleportLocomotive coroutine was not found'}
$body=$source.IndexOf('{',$start);$depth=0
for($i=$body;$i -lt $source.Length;$i++){
    if($source[$i] -eq '{'){$depth++}
    if($source[$i] -eq '}'){$depth--;if($depth -eq 0){break}}
}
$method=$source.Substring($start,$i-$start+1)
$method | Set-Content -LiteralPath (Join-Path $out 'ExtractedTeleport.txt') -Encoding utf8
('using System.Collections;using DV.MultipleUnit;using DV.PointSet;using UnityEngine;namespace LocoOwnership.Shared {public partial class CarTeleporter {private static bool isTeleportingTrain;'+$method+'}}') | Set-Content -LiteralPath (Join-Path $out 'Actual.cs') -Encoding utf8
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup><ItemGroup><Compile Include="$out/Actual.cs"/><Compile Include="$PSScriptRoot/evidence/loco-ownership-tests/TeleportContract.cs"/></ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'Checks.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' run --project (Join-Path $out 'Checks.csproj') -c Release -- $out
if($LASTEXITCODE -ne 0){throw 'LO teleport contract fixture failed to complete'}
$report=Get-Content -LiteralPath (Join-Path $out 'validation.json') -Raw | ConvertFrom-Json
$report | Add-Member -NotePropertyName installedLocoOwnershipSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $LocoOwnershipDll).Hash
$report | Add-Member -NotePropertyName extractedMethodSHA256 -NotePropertyValue (Get-FileHash -LiteralPath (Join-Path $out 'ExtractedTeleport.txt')).Hash
$report | Add-Member -NotePropertyName decompiledSourceSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $SourcePath).Hash
$report | Add-Member -NotePropertyName fixtureHashes -NotePropertyValue @(@('Validate.LocoOwnershipTeleport.ps1','evidence/loco-ownership-tests/TeleportContract.cs')|ForEach-Object{[ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $_)).Hash}})
$report | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
$report | Select-Object harnessCompleted,compatibilityPassed,checks,casesTested,failedPairPlacementCases,limitations | ConvertTo-Json -Depth 4
if(-not $report.compatibilityPassed){throw 'LO request placement failed the controlled contract; inspect validation.json and its geometry limitations.'}
