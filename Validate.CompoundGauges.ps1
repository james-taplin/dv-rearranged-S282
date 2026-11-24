param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\offline-validation\CompoundGauges'))
$ErrorActionPreference='Stop'
# Compound HP/LP cab dials: pure geometry on the native s282_gauges mesh.
# The mesh is a game asset exported locally with AssetStudioModCLI
# (resources.assets, -t mesh --filter-by-name s282_gauge) into
# evidence\compound-gauge-tests\native\s282_gauges.obj; it is not committed.
$fixture=Join-Path $PSScriptRoot 'evidence\compound-gauge-tests'
$mesh=Join-Path $fixture 'native\s282_gauges.obj'
if(!(Test-Path -LiteralPath $mesh)){throw "Missing local native fixture: $mesh"}
# s282_glass (the dials' housings) is exported the same way: --filter-by-name s282_glass.
$glass=Join-Path $fixture 'native\s282_glass.obj'
if(!(Test-Path -LiteralPath $glass)){throw "Missing local native fixture: $glass"}
$source=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'RearrangedS282\WheelRearranger.CompoundGauges.cs') -Raw
$offset=[regex]::Match($source,'LowPressureDialOffset = new Vector3\((-?[\d.]+)f, (-?[\d.]+)f, (-?[\d.]+)f\)')
$range=[regex]::Match($source,'LowPressureDialMin = (-?[\d.]+)f, LowPressureDialMax = (-?[\d.]+)f')
if(!$offset.Success -or !$range.Success){throw 'Could not read the LP dial offset/range from production source'}
$env:LP_OFFSET_X=$offset.Groups[1].Value;$env:LP_OFFSET_Y=$offset.Groups[2].Value;$env:LP_OFFSET_Z=$offset.Groups[3].Value
$env:LP_MIN=$range.Groups[1].Value;$env:LP_MAX=$range.Groups[2].Value
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$OutputDirectory=(Resolve-Path -LiteralPath $OutputDirectory).Path
$project=@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup>
<ItemGroup><Compile Include="$PSScriptRoot\RearrangedS282\CompoundGaugeGeometry.cs"/><Compile Include="$fixture\Stubs.cs"/><Compile Include="$fixture\Program.cs"/></ItemGroup></Project>
"@
$projectPath=Join-Path $OutputDirectory 'CompoundGauges.Validation.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding utf8
$result=& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- $mesh $glass
if($LASTEXITCODE -ne 0){throw 'Compound gauge geometry validation failed'}
$result|Set-Content -LiteralPath (Join-Path $OutputDirectory 'validation.json') -Encoding utf8
$result
