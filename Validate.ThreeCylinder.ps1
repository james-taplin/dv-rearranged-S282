# Three-cylinder layouts, step 1: the in-place three-cylinder rebuild of the native engine.
# Compiles the production ThreeCylinderEngine and TractiveEffortModel against the installed
# game's ReciprocatingSteamEngine and checks it ticks exactly like a game-built 3-cylinder engine.
# Requires a prior Stage 3 build (publicized DV.Simulation.dll under RearrangedS282/obj).
param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/offline-validation/ThreeCylinder'))
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
New-Item -ItemType Directory -Force -Path $OutputDirectory|Out-Null
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$publicized=Get-ChildItem "$root/RearrangedS282/obj/Release/net48/PublicizedAssemblies" -Recurse -Filter DV.Simulation.dll|Select-Object -First 1 -ExpandProperty FullName
if(-not $publicized){throw 'Build Stage 3 first: the publicized DV.Simulation.dll is missing.'}
$compile=@('ThreeCylinderEngine.cs','ThreeCylinderAudio.cs','ThreeCylinderInsideLayout.cs','ThreeCylinderValveGear.cs','ThreeCylinderCasingShape.cs','ThreeCylinderParts.cs','ThreeCylinderBodyCut.cs','S282Atlas.cs','CylinderCasingShape.cs','TractiveEffortModel.cs')|ForEach-Object {'<Compile Include="'+$root+'/RearrangedS282/'+$_+'"/>'}
# ThreeCylinderBodyCut seats its bearing on the production frame clipper's plate (as Validate.BodyLength.ps1 extracts it).
$articulated=Get-Content -LiteralPath "$root/RearrangedS282/WheelRearranger.Articulated.cs" -Raw
$start=$articulated.IndexOf('    internal static class ArticulatedFrameClipper',[StringComparison]::Ordinal)
$end=$articulated.LastIndexOf("`n}",[StringComparison]::Ordinal)
if($start -lt 0 -or $end -le $start){throw 'Production frame clipper not found'}
Set-Content -LiteralPath "$out/ActualFrameClipper.cs" -Encoding utf8 -Value ("using System;`nusing System.Collections.Generic;`nusing UnityEngine;`nusing Object = UnityEngine.Object;`nnamespace RearrangedS282 {`n"+$articulated.Substring($start,$end-$start)+"`n}`n")
$compile+='<Compile Include="'+$out+'/ActualFrameClipper.cs"/>'
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><NoWarn>SYSLIB0050</NoWarn></PropertyGroup><ItemGroup>
$($compile -join "`n")
<Compile Include="$root/evidence/three-cylinder-tests/ThreeCylinderChecks.cs"/><Compile Include="$root/evidence/three-cylinder-tests/ThreeCylinderAudioChecks.cs"/><Compile Include="$root/evidence/three-cylinder-tests/InsideLayoutChecks.cs"/><Compile Include="$root/evidence/three-cylinder-tests/ValveGearChecks.cs"/><Compile Include="$root/evidence/three-cylinder-tests/CasingChecks.cs"/><Compile Include="$root/evidence/three-cylinder-tests/PartsChecks.cs"/>
<Reference Include="DV.Simulation" HintPath="$publicized"/><Reference Include="Assembly-CSharp" HintPath="$managed/Assembly-CSharp.dll"/><Reference Include="DV.LayeredAudio" HintPath="$managed/DV.LayeredAudio.dll"/><Reference Include="UnityEngine.AudioModule" HintPath="$managed/UnityEngine.AudioModule.dll"/><Reference Include="DV.Utils" HintPath="$managed/DV.Utils.dll"/><Reference Include="UnityEngine" HintPath="$managed/UnityEngine.dll"/><Reference Include="UnityEngine.CoreModule" HintPath="$managed/UnityEngine.CoreModule.dll"/><Reference Include="Newtonsoft.Json" HintPath="$managed/Newtonsoft.Json.dll"/>
</ItemGroup></Project>
"@|Set-Content "$out/ThreeCylinder.csproj"
& 'C:/Program Files/dotnet/dotnet.exe' run --project "$out/ThreeCylinder.csproj" -c Release -- "$root/build/b99-power-inspection/ReciprocatingSteamEngineDefinition.json" "$out/behaviour.txt"
if($LASTEXITCODE -ne 0){throw 'Three-cylinder engine validation failed'}

# Step 3: outside crank phasing, on the shared quartering stand-ins (evidence/quartering-tests/Stubs.cs).
$q=Join-Path $out 'Quartering'; New-Item -ItemType Directory -Force -Path $q|Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD;B99_STRUCTURAL_DIAGNOSTICS</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><NoWarn>CS0649</NoWarn><StartupObject>QuarteringThreeCylinder</StartupObject></PropertyGroup><ItemGroup>
$(@('DriveQuartering.cs','WheelRearranger.Quartering.cs','ThreeCylinderPhasing.cs','TenderDriveAnimation.cs','WheelArrangement.cs','PoweredTenderPolicy.cs')|ForEach-Object {'<Compile Include="'+$root+'/RearrangedS282/'+$_+'"/>'})
<Compile Include="$root/evidence/quartering-tests/Stubs.cs"/><Compile Include="$root/evidence/franklin-audit/LinkageReport.cs"/>
<Compile Include="$root/evidence/three-cylinder-tests/QuarteringThreeCylinder.cs"/>
<Reference Include="Newtonsoft.Json" HintPath="$managed/Newtonsoft.Json.dll"/>
</ItemGroup></Project>
"@|Set-Content "$q/ThreeCylinderQuartering.csproj"
& 'C:/Program Files/dotnet/dotnet.exe' run --project "$q/ThreeCylinderQuartering.csproj" -c Release
if($LASTEXITCODE -ne 0){throw 'Three-cylinder quartering validation failed'}
