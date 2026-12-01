param([string]$OutputDirectory=(Join-Path $PSScriptRoot '../../build/audit-fixes-2.1.1/verified/ExportCache'),[string]$SourcePath=(Join-Path $PSScriptRoot '../../RearrangedS282/MeshFinder.cs'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$out=(Resolve-Path $OutputDirectory).Path
$source=Get-Content -LiteralPath $SourcePath -Raw
$start=$source.IndexOf('internal Mesh ReadableRetargetMesh(Mesh mesh)')
$open=$source.IndexOf('{',$start);$depth=1;$end=$open+1
while($depth -gt 0){if($source[$end] -eq '{'){$depth++};if($source[$end] -eq '}'){$depth--};$end++}
$field=[regex]::Match($source,'private readonly HashSet<string> retargetExports[^;]*;').Value
('using System;using System.IO;using System.Collections.Generic;using UnityEngine;using Dummiesman;namespace RearrangedS282 { internal partial class MeshFinder {'+$field+$source.Substring($start,$end-$start)+'}}') | Set-Content "$out/ActualExport.cs"
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup><Compile Include="$out/ActualExport.cs"/><Compile Include="$PSScriptRoot/ExportCache.cs"/></ItemGroup></Project>
"@ | Set-Content "$out/ExportCache.csproj"
& 'C:/Program Files/dotnet/dotnet.exe' run --project "$out/ExportCache.csproj" -c Release -- "$out/cache"
if($LASTEXITCODE -ne 0){throw 'Export cache regression failed'}
