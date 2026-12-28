param(
    [string]$ProductionCore=(Join-Path $PSScriptRoot 'build/body-physics-3.0.3/super-single-oilcup-final/candidate/RearrangedS282.dll'),
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/body-physics-3.0.3/recipes-validation'),
    [string]$ProductionMod=(Join-Path $PSScriptRoot 'build/body-physics-3.0.3/super-single-oilcup-final/staging/RearrangedS282'),
    [string]$PilotLab,
    [switch]$CompatibilityOnly,
    [switch]$PhysicsOnly,
    [switch]$MassOnly,
    [switch]$TransitionsOnly,
    [switch]$ContactFramesOnly,
    [switch]$LegacyWalkableOnly,
    [switch]$TenderOnly,
    [switch]$LongMapOnly,
    [switch]$AllowOtherVersion
)
$ErrorActionPreference='Stop'
# The defaults above are an old 3.0.3 core and staging folder. Run without -ProductionCore they test that stale build
# and fail inside the probe. Prefer the installed mod, and refuse a core whose version differs from Info.json unless
# -AllowOtherVersion says the mismatch is deliberate (historic baselines).
$installedMod='B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282'
if(-not $PSBoundParameters.ContainsKey('ProductionCore') -and (Test-Path -LiteralPath (Join-Path $installedMod 'RearrangedS282.dll'))){
    $ProductionCore=Join-Path $installedMod 'RearrangedS282.dll'
    if(-not $PSBoundParameters.ContainsKey('ProductionMod')){$ProductionMod=$installedMod}
}
$sourceVersion=(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Info.json') -Raw|ConvertFrom-Json).Version
$coreVersion=[Diagnostics.FileVersionInfo]::GetVersionInfo([IO.Path]::GetFullPath($ProductionCore)).ProductVersion
if(-not $AllowOtherVersion -and $coreVersion -ne $sourceVersion){throw "Production core is $coreVersion but the source is $sourceVersion; pass -ProductionCore with the candidate DLL (or -AllowOtherVersion for a deliberate baseline)."}
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$lms=Join-Path $PSScriptRoot 'build/body-length-physical-0.3.0/lms'
$probe=Join-Path $out 'probe';$bin=Join-Path $probe 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>BodyRecipeProbe</AssemblyName></PropertyGroup><ItemGroup>
<Compile Include="$PSScriptRoot/evidence/body-length-tests/RecipeProbe.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/TenderProbe.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/CruzProbe.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/InspectNative.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/PhysicsProbe.cs"/>
<Compile Include="$PSScriptRoot/evidence/body-length-tests/ContactFrameProbe.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/LegacyWalkableProbe.cs"/>
<Compile Include="$PSScriptRoot/evidence/body-length-tests/PilotProbe.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/LongMapProbe.cs"/>
<Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $probe 'Recipe.csproj') -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' build (Join-Path $probe 'Recipe.csproj') -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Measured recipe fixture did not compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
$mod=if($ProductionMod){[IO.Path]::GetFullPath($ProductionMod)}else{Join-Path $out 'runtime-mod'}
if(-not(Test-Path -LiteralPath $mod)){
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'build/body-length-real-0.3.0/staging/RearrangedS282') -Destination $mod -Recurse
}
@{managed=$managed;lms=$lms} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'inspect-config.json') -Encoding utf8
@{pilotLab=$PilotLab;core=[IO.Path]::GetFullPath($ProductionCore);managed=$managed;lms=$lms;mod=$mod;native=(Join-Path $PSScriptRoot 'build/body-length-real-0.3.0/measurement/native.json');compatibilityOnly=[bool]$CompatibilityOnly;physicsOnly=[bool]$PhysicsOnly;massOnly=[bool]$MassOnly;transitionsOnly=[bool]$TransitionsOnly;contactFramesOnly=[bool]$ContactFramesOnly;legacyWalkableOnly=[bool]$LegacyWalkableOnly;tenderOnly=[bool]$TenderOnly;longMapOnly=[bool]$LongMapOnly;cc='B:/SteamLibrary/steamapps/common/Derail Valley/Mods/DVCarChanger'} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'recipe-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName BodyRecipeProbe.dll -TypeName BodyRecipeProbe -OutputDirectory $run -MaxWorkingSetMB 4096 -TimeoutSeconds $(if($TransitionsOnly){1200}else{900}) # ~160 transitions at 3.5-5.5 s each on this machine; was 600/420 (timed out on slower runs, 23 Nov 2026)
$result=Get-Content -LiteralPath (Join-Path $run 'result.json') -Raw | ConvertFrom-Json
if(-not $result.passed){throw 'Measured recipe fixture failed'}
$result | Add-Member -NotePropertyName productionCoreSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $ProductionCore).Hash
if($ContactFramesOnly){$result.scope='Actual native inactive-source retirement and active generated-clone lifecycle; candidate contact prepare/apply/restore including 10/11/12/13 and repeated generation; native fitted gadget/mount UID transfer, rigid/sloped mount chains and native hole serialize/deserialize; prefab cab placement, current-anchor LO Request spacing; actual Core.Materialize boiler vessel/capacity/native state/readouts; installed LMS bindings and recorded contact frames. Controlled geometry/VR/customization setup, no native world rails/MP peer transport/gameplay acceptance.'}
$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
$result | ConvertTo-Json -Depth 8
