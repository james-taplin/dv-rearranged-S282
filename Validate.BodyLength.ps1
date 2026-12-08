param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/body-length-0.3.0/validation'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$sourcePath=Join-Path $PSScriptRoot 'RearrangedS282/WheelRearranger.Articulated.cs'
$source=Get-Content -LiteralPath $sourcePath -Raw
$start=$source.IndexOf('    internal static class ArticulatedFrameClipper',[StringComparison]::Ordinal)
$end=$source.LastIndexOf("`n}",[StringComparison]::Ordinal)
if($start -lt 0 -or $end -le $start){throw 'Production frame clipper not found'}
$helper=Join-Path $out 'ActualFrameClipper.cs'
Set-Content -LiteralPath $helper -Encoding utf8 -Value ("using System;`nusing System.Collections.Generic;`nusing UnityEngine;`nusing Object = UnityEngine.Object;`nnamespace RearrangedS282 {`n"+$source.Substring($start,$end-$start)+"`n}`n")
$project=Join-Path $out 'BodyLength.Validation.csproj'
Set-Content -LiteralPath $project -Encoding utf8 -Value @"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup>
<ItemGroup>
<Compile Include="$PSScriptRoot/RearrangedS282/BodyLengthPresets.cs"/>
<Compile Include="$PSScriptRoot/RearrangedS282/BodySectionResizer.cs"/>
<Compile Include="$PSScriptRoot/RearrangedS282/BodyPhysicsProfile.cs"/>
<Compile Include="$PSScriptRoot/RearrangedS282/WheelArrangement.cs"/>
<Compile Include="$PSScriptRoot/RearrangedS282/AddOnFit.cs"/>
<Compile Include="$PSScriptRoot/evidence/articulated-geometry-tests/Stubs.cs"/>
<Compile Include="$PSScriptRoot/evidence/body-length-tests/Program.cs"/>
<Compile Include="$helper"/>
</ItemGroup></Project>
"@
$report=Join-Path $out 'validation.json'
& 'C:\Program Files\dotnet\dotnet.exe' run --project $project -c Release -- $report
if($LASTEXITCODE -ne 0){throw 'Body length foundation validation failed'}
$result=Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
$result | Add-Member -NotePropertyName sources -NotePropertyValue @(
    Get-FileHash -Algorithm SHA256 -LiteralPath $sourcePath,
        (Join-Path $PSScriptRoot 'RearrangedS282/BodyLengthPresets.cs'),
        (Join-Path $PSScriptRoot 'RearrangedS282/BodySectionResizer.cs'),
        (Join-Path $PSScriptRoot 'RearrangedS282/BodyPhysicsProfile.cs'),
        (Join-Path $PSScriptRoot 'evidence/body-length-tests/Program.cs') | Select-Object Path,Hash
)
$result | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $report -Encoding utf8
Get-Content -LiteralPath $report -Raw
