# Simple articulated engines share their capacity equally; compounds keep the smaller HP rear engine.
# Compiles the production CylinderCalibration against the installed native ReciprocatingSteamEngine.
# Requires a prior Stage 3 build (publicized DV.Simulation.dll under RearrangedS282/obj).
param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/offline-validation/EqualEngines'))
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
New-Item -ItemType Directory -Force -Path $OutputDirectory|Out-Null
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$publicized=Get-ChildItem "$root/RearrangedS282/obj/Release/net48/PublicizedAssemblies" -Recurse -Filter DV.Simulation.dll|Select-Object -First 1 -ExpandProperty FullName
if(-not $publicized){throw 'Build Stage 3 first: the publicized DV.Simulation.dll is missing.'}
$probe=Get-Content "$root/evidence/articulated-simulation-tests/NativeProbe.cs" -Raw
$header=$probe.Substring(0,$probe.IndexOf('    internal static int Main(')).Replace('internal static class NativeProbe','internal static partial class NativeFeatureProbe')+"`n}"
$header|Set-Content "$out/NativeHelpers.cs"
$source=Get-Content "$root/RearrangedS282/ArticulatedSimulation.cs" -Raw
$a=$source.IndexOf('    internal sealed class ArticulatedRearEngineDefinition');$b=$source.LastIndexOf('#endif')
('using LocoSim.Definitions;using LocoSim.Implementations;using Newtonsoft.Json.Linq;namespace RearrangedS282 {'+$source.Substring($a,$b-$a))|Set-Content "$out/ActualRearEngine.cs"
$compile=@('CompoundSteamCycle.cs','CompoundSteamCircuit.cs','CylinderCalibration.cs','TractiveEffortModel.cs','ConventionalPhysics.cs','WheelArrangement.cs','TruckOptions.cs')|ForEach-Object {'<Compile Include="'+$root+'/RearrangedS282/'+$_+'"/>'}
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><NoWarn>SYSLIB0050</NoWarn></PropertyGroup><ItemGroup>
$($compile -join "`n")
<Compile Include="$out/NativeHelpers.cs"/><Compile Include="$out/ActualRearEngine.cs"/><Compile Include="$root/evidence/equal-engine-tests/EqualChecks.cs"/>
<Reference Include="DV.Simulation" HintPath="$publicized"/><Reference Include="DV.Utils" HintPath="$managed/DV.Utils.dll"/><Reference Include="UnityEngine" HintPath="$managed/UnityEngine.dll"/><Reference Include="UnityEngine.CoreModule" HintPath="$managed/UnityEngine.CoreModule.dll"/><Reference Include="Newtonsoft.Json" HintPath="$managed/Newtonsoft.Json.dll"/>
</ItemGroup></Project>
"@|Set-Content "$out/EqualEngines.csproj"
& 'C:/Program Files/dotnet/dotnet.exe' run --project "$out/EqualEngines.csproj" -c Release -- "$root/build/b99-power-inspection/ReciprocatingSteamEngineDefinition.json"
if($LASTEXITCODE -ne 0){throw 'Equal articulated engine validation failed'}
