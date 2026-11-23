param(
 [string]$ProductionCore='B:/SteamLibrary/steamapps/common/Derail Valley/Mods/RearrangedS282/RearrangedS282.dll',
 [string]$OwnershipDll='B:/SteamLibrary/steamapps/common/Derail Valley/Mods/LocoOwnership/LocoOwnership.dll',
 [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/loco-ownership-3.0.7.2/lifecycle'),
 [switch]$CoreFirst
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$mods='B:/SteamLibrary/steamapps/common/Derail Valley/Mods'
$bin=Join-Path $out 'probe/bin'
New-Item -ItemType Directory -Force -Path $bin|Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><AssemblyName>LocoOwnershipLifecycleProbe</AssemblyName></PropertyGroup><ItemGroup>
<Compile Include="$PSScriptRoot/evidence/body-length-tests/RestoreProbe.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/RestoreLoadChecks.cs"/><Compile Include="$PSScriptRoot/evidence/loco-ownership-tests/LifecycleProbe.cs"/>
<Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/>
</ItemGroup></Project>
"@|Set-Content (Join-Path $out 'probe/Probe.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'probe/Probe.csproj') -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Ownership lifecycle fixture failed to compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
Copy-Item -LiteralPath (Join-Path $mods 'LocoMeshSplitter/LocoMeshSplitter.dll') -Destination $bin
@{core=[IO.Path]::GetFullPath($ProductionCore);ownership=[IO.Path]::GetFullPath($OwnershipDll);managed=$managed;mods=$mods;coreFirst=[bool]$CoreFirst}|
 ConvertTo-Json|Set-Content (Join-Path $bin 'restore-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName LocoOwnershipLifecycleProbe.dll -TypeName LocoOwnershipLifecycleProbe -OutputDirectory $run -TimeoutSeconds 180 -MaxWorkingSetMB 2048
$result=Get-Content (Join-Path $run 'result.json') -Raw|ConvertFrom-Json
$result|Add-Member -NotePropertyName binaryHashes -NotePropertyValue @(Get-FileHash -LiteralPath @($ProductionCore,$OwnershipDll,(Join-Path $managed 'Assembly-CSharp.dll'))|Select-Object Path,Hash)
$result|Add-Member -NotePropertyName fixtureHashes -NotePropertyValue @(@('Validate.LocoOwnershipLifecycle.ps1','evidence/body-length-tests/RestoreProbe.cs','evidence/body-length-tests/RestoreLoadChecks.cs','evidence/loco-ownership-tests/LifecycleProbe.cs')|ForEach-Object {[ordered]@{path=$_;sha256=(Get-FileHash (Join-Path $PSScriptRoot $_)).Hash}})
$result|ConvertTo-Json -Depth 10|Set-Content (Join-Path $out 'validation.json') -Encoding utf8
$result|Select-Object passed,compatibilityPassed,checks,findings,scope|ConvertTo-Json -Depth 5
if(-not $result.compatibilityPassed){throw 'Installed build failed ownership/storage compatibility; inspect validation.json for the completed reproduction.'}
