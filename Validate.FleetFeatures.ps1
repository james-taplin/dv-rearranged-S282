param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/features-2.1.1/native-tests'))
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
New-Item -ItemType Directory -Force -Path $OutputDirectory|Out-Null
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$publicized=Get-ChildItem "$root/RearrangedS282/obj/Release/net48/PublicizedAssemblies" -Recurse -Filter DV.Simulation.dll|Select-Object -First 1 -ExpandProperty FullName
$probe=Get-Content "$root/evidence/articulated-simulation-tests/NativeProbe.cs" -Raw
$header=$probe.Substring(0,$probe.IndexOf('    internal static int Main(')).Replace('internal static class NativeProbe','internal static partial class NativeFeatureProbe')+"`n}"
$header|Set-Content "$out/NativeHelpers.cs"
$source=Get-Content "$root/RearrangedS282/ArticulatedSimulation.cs" -Raw
$a=$source.IndexOf('    internal sealed class ArticulatedRearEngineDefinition');$b=$source.LastIndexOf('#endif')
('using LocoSim.Definitions;using LocoSim.Implementations;using Newtonsoft.Json.Linq;namespace RearrangedS282 {'+$source.Substring($a,$b-$a))|Set-Content "$out/ActualRearEngine.cs"
$compile=@('CompoundSteamCycle.cs','CompoundSteamCircuit.cs','CylinderCalibration.cs','TruckOptions.cs','WheelArrangement.cs','TractiveEffortModel.cs','ConventionalPhysics.cs')|ForEach-Object {'<Compile Include="'+$root+'/RearrangedS282/'+$_+'"/>'}
$project=@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><NoWarn>SYSLIB0050</NoWarn></PropertyGroup><ItemGroup>
$($compile -join "`n")
<Compile Include="$out/NativeHelpers.cs"/><Compile Include="$out/ActualRearEngine.cs"/><Compile Include="$root/evidence/fleet-feature-tests/NativeChecks.cs"/>
<Reference Include="DV.Simulation" HintPath="$publicized"/><Reference Include="DV.Utils" HintPath="$managed/DV.Utils.dll"/><Reference Include="UnityEngine" HintPath="$managed/UnityEngine.dll"/><Reference Include="UnityEngine.CoreModule" HintPath="$managed/UnityEngine.CoreModule.dll"/><Reference Include="Newtonsoft.Json" HintPath="$managed/Newtonsoft.Json.dll"/>
</ItemGroup></Project>
"@
$project|Set-Content "$out/Features.csproj"
& 'C:/Program Files/dotnet/dotnet.exe' run --project "$out/Features.csproj" -c Release -- "$out" "$root/build/b99-power-inspection/ReciprocatingSteamEngineDefinition.json"
if($LASTEXITCODE -ne 0){throw 'Native fleet/compound validation failed'}
$truckOut=Join-Path $out 'truck'
New-Item -ItemType Directory -Force -Path $truckOut|Out-Null
$truckCompile=@('WheelRearranger.TruckOptions.cs','TruckOptions.cs','WheelArrangement.cs','ConventionalPhysics.cs')|ForEach-Object {'<Compile Include="'+$root+'/RearrangedS282/'+$_+'"/>'}
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><DefineConstants>B99_ALL_STANDARD</DefineConstants><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup>
$($truckCompile -join "`n")
<Compile Include="$root/evidence/fleet-feature-tests/TruckChecks.cs"/>
</ItemGroup></Project>
"@|Set-Content (Join-Path $truckOut 'Truck.csproj')
& 'C:/Program Files/dotnet/dotnet.exe' run --project (Join-Path $truckOut 'Truck.csproj') -c Release
if($LASTEXITCODE -ne 0){throw 'Truck native-boundary validation failed'}
