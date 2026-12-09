param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/turbine-control/validation'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$out=(Resolve-Path -LiteralPath $OutputDirectory).Path
$project=Join-Path $out 'TurbineControl.Validation.csproj'
Set-Content -LiteralPath $project -Encoding utf8 -Value @"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_TURBINE_TRIAL</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup>
<ItemGroup>
<Compile Include="$PSScriptRoot/RearrangedS282/TurbineControlRules.cs"/>
<Compile Include="$PSScriptRoot/evidence/turbine-control-tests/Program.cs"/>
</ItemGroup></Project>
"@
$report=Join-Path $out 'validation.json'
& 'C:\Program Files\dotnet\dotnet.exe' run --project $project -c Release -- $report
if($LASTEXITCODE -ne 0){throw 'Turbine control validation failed'}
