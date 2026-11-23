param(
 [string]$ProductionCore=(Join-Path $PSScriptRoot 'build/repair-3.0.7.3/compile-candidate/RearrangedS282.dll'),
 [string]$ProductionBridge=(Join-Path $PSScriptRoot 'build/repair-3.0.7.3/compile-candidate/RearrangedS282.Multiplayer.dll'),
 [string]$NativeMultiplayer='B:/SteamLibrary/steamapps/common/Derail Valley/Probes/Multiplayer',
 [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/repair-3.0.7.3/mp-physical')
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$mods='B:/SteamLibrary/steamapps/common/Derail Valley/Mods'
$bin=Join-Path $out 'probe/bin'
New-Item -ItemType Directory -Force -Path $bin|Out-Null
$source=Join-Path $PSScriptRoot 'evidence/multiplayer-physical-tests/NativePhysicalProbe.cs'
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><AssemblyName>NativePhysicalProbe</AssemblyName></PropertyGroup><ItemGroup><Compile Include="$source"/><Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/></ItemGroup></Project>
"@|Set-Content -LiteralPath (Join-Path $out 'probe/Probe.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'probe/Probe.csproj') -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Native multiplayer boundary fixture did not compile'}
@{core=[IO.Path]::GetFullPath($ProductionCore);bridge=[IO.Path]::GetFullPath($ProductionBridge);nativeMp=[IO.Path]::GetFullPath($NativeMultiplayer);managed=$managed;mods=$mods;includeAuthority=$true}|
 ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'mp-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName NativePhysicalProbe.dll -TypeName NativePhysicalProbe -OutputDirectory $run -TimeoutSeconds 120 -MaxWorkingSetMB 2048
$result=Get-Content -LiteralPath (Join-Path $run 'result.json') -Raw|ConvertFrom-Json
$result|Add-Member -NotePropertyName binaryHashes -NotePropertyValue @(Get-FileHash -LiteralPath @($ProductionCore,$ProductionBridge,(Join-Path $NativeMultiplayer 'Multiplayer.dll'),(Join-Path $NativeMultiplayer 'MultiplayerAPI.dll'))|Select-Object Path,Hash)
$result|Add-Member -NotePropertyName fixtureHash -NotePropertyValue (Get-FileHash -LiteralPath $source).Hash
$result|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
if(-not $result.compatibilityPassed){throw 'Native multiplayer boundary checks failed'}
$result|Select-Object passed,compatibilityPassed,checks,scope|ConvertTo-Json -Depth 4
