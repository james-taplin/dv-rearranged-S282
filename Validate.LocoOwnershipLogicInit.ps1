param(
    [string]$SourcePath=(Join-Path $PSScriptRoot 'build/loco-ownership-3.0.7.2/native-lo/LocoOwnership.Patches/OnLogicCarInitializedPatch.cs'),
    [string]$LocoOwnershipDll='B:/SteamLibrary/steamapps/common/Derail Valley/Mods/LocoOwnership/LocoOwnership.dll',
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/loco-ownership-3.0.7.2/logic-init-contract')
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $out | Out-Null
if(-not(Test-Path -LiteralPath $SourcePath)){
    $decompiled=Join-Path $out 'installed-source'
    & (Join-Path $env:USERPROFILE '.dotnet/tools/ilspycmd.exe') -t 'LocoOwnership.Patches.OnLogicCarInitializedPatch' $LocoOwnershipDll -o $decompiled
    if($LASTEXITCODE -ne 0){throw 'Could not inspect the installed LO logic-init contract'}
    $SourcePath=Join-Path $decompiled 'LocoOwnership.Patches.OnLogicCarInitializedPatch.decompiled.cs'
}
$source=Get-Content -LiteralPath $SourcePath -Raw
$signature='private static bool Prefix(SimController __instance)'
$start=$source.IndexOf($signature)
if($start -lt 0){throw 'Expected LO logic-initialization Prefix was not found'}
$body=$source.IndexOf('{',$start);$depth=0
for($i=$body;$i -lt $source.Length;$i++){
    if($source[$i] -eq '{'){$depth++}
    if($source[$i] -eq '}'){$depth--;if($depth -eq 0){break}}
}
$method=$source.Substring($start,$i-$start+1).Replace('((Component)__instance)','__instance')
$method | Set-Content -LiteralPath (Join-Path $out 'ExtractedPrefix.txt') -Encoding utf8
('using DV.Damage;using DV.PitStops;using DV.ServicePenalty;using DV.Simulation.Cars;using DV.Utils;using LocoOwnership.OwnershipHandler;namespace LocoOwnership.Patches {internal static partial class OnLogicCarInitializedPatch {'+$method+'}}') | Set-Content -LiteralPath (Join-Path $out 'Actual.cs') -Encoding utf8
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup><ItemGroup><Compile Include="$out/Actual.cs"/><Compile Include="$PSScriptRoot/evidence/loco-ownership-tests/LogicInitContract.cs"/></ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'Checks.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' run --project (Join-Path $out 'Checks.csproj') -c Release -- $out
if($LASTEXITCODE -ne 0){throw 'LO logic initialization contract fixture failed'}
$report=Get-Content -LiteralPath (Join-Path $out 'validation.json') -Raw | ConvertFrom-Json
$report | Add-Member -NotePropertyName installedLocoOwnershipSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $LocoOwnershipDll).Hash
$report | Add-Member -NotePropertyName extractedMethodSHA256 -NotePropertyValue (Get-FileHash -LiteralPath (Join-Path $out 'ExtractedPrefix.txt')).Hash
$report | Add-Member -NotePropertyName decompiledSourceSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $SourcePath).Hash
$report | Add-Member -NotePropertyName fixtureHashes -NotePropertyValue @(@('Validate.LocoOwnershipLogicInit.ps1','evidence/loco-ownership-tests/LogicInitContract.cs')|ForEach-Object{[ordered]@{path=$_;sha256=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $_)).Hash}})
$report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
$report | Select-Object passed,checks,installedLocoOwnershipSHA256,extractedMethodSHA256,limitations | ConvertTo-Json -Depth 4
