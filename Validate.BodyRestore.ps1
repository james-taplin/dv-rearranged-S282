param(
    [string]$ProductionCore=(Join-Path $PSScriptRoot 'build/body-physics-3.0.3/super-single-oilcup-final/candidate/RearrangedS282.dll'),
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/body-physics-3.0.3/restoration-validation'),
    [switch]$BaselineAvailability,
    [switch]$AllowOtherVersion
)
$ErrorActionPreference='Stop'
# The default core above is an old 3.0.3 build. Run without -ProductionCore it tests that stale DLL and fails inside
# the probe with an InvalidCastException. Prefer the installed mod's core, and refuse a core whose version differs
# from Info.json unless -AllowOtherVersion says the mismatch is deliberate (historic baselines).
$installedCore='B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282\RearrangedS282.dll'
if(-not $PSBoundParameters.ContainsKey('ProductionCore') -and (Test-Path -LiteralPath $installedCore)){$ProductionCore=$installedCore}
$sourceVersion=(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Info.json') -Raw|ConvertFrom-Json).Version
$coreVersion=[Diagnostics.FileVersionInfo]::GetVersionInfo([IO.Path]::GetFullPath($ProductionCore)).ProductVersion
if(-not $AllowOtherVersion -and $coreVersion -ne $sourceVersion){throw "Production core is $coreVersion but the source is $sourceVersion; pass -ProductionCore with the candidate DLL (or -AllowOtherVersion for a deliberate baseline)."}
$root=$PSScriptRoot
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$probe=Join-Path $out 'probe';$bin=Join-Path $probe 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$additional=if($BaselineAvailability){''}else{'<Compile Include="'+$root+'/evidence/body-length-tests/RestoreLoadChecks.cs"/>'}
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>BodyRestoreProbe</AssemblyName></PropertyGroup><ItemGroup>
<Compile Include="$root/evidence/body-length-tests/RestoreProbe.cs"/>$additional
<Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $probe 'Restore.csproj') -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' build (Join-Path $probe 'Restore.csproj') -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Native body restore fixture did not compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
Copy-Item -LiteralPath 'B:\SteamLibrary\steamapps\common\Derail Valley\Mods\LocoMeshSplitter\LocoMeshSplitter.dll' -Destination $bin
@{core=[IO.Path]::GetFullPath($ProductionCore);managed=$managed;baseline=[bool]$BaselineAvailability} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'restore-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $root 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName 'BodyRestoreProbe.dll' -TypeName BodyRestoreProbe -OutputDirectory $run
$data=Get-Content -LiteralPath (Join-Path $run 'result.json') -Raw | ConvertFrom-Json
if(-not $data.passed){throw 'Native body restore fixture failed'}
$data | Add-Member -NotePropertyName productionCoreSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $ProductionCore).Hash
$data | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
Get-Content -LiteralPath (Join-Path $out 'validation.json') -Raw
