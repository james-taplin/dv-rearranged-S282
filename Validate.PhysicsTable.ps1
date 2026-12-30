param(
    [string]$Capture = 'B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282\stage2-runtime-checks.json',
    # layouts.json from evidence/physics-table/OptionsProbe.cs: the 2-6-4T, which in-game captures leave out.
    [string]$Layouts,
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'build/physics-table')
)
# Read-only pre-release physics table: per-layout start/30/60 km/h pull from the production
# CompoundSteamCycle and the cylinder sizes recorded in an in-game structural capture.
$ErrorActionPreference = 'Stop'
$out = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $out | Out-Null
$rows = Join-Path $out 'layouts.csv'
& python -I (Join-Path $PSScriptRoot 'evidence/physics-table/extract.py') $Capture $rows @(if($Layouts){$Layouts})
if ($LASTEXITCODE -ne 0) { throw 'Capture extraction failed.' }
$src = Join-Path $PSScriptRoot 'RearrangedS282'
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><Nullable>disable</Nullable><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup><Compile Include="$src/CompoundSteamCycle.cs"/><Compile Include="$src/TractiveEffortModel.cs"/><Compile Include="$PSScriptRoot/evidence/physics-table/Program.cs"/></ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'PhysicsTable.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' run --project (Join-Path $out 'PhysicsTable.csproj') -c Release -- $rows (Join-Path $out 'physics-table.csv')
if ($LASTEXITCODE -ne 0) { throw 'Physics table run failed.' }
$captureHash = (Get-FileHash -LiteralPath $Capture).Hash
"capture $Capture`nsha256 $captureHash`nwritten $([DateTime]::UtcNow.ToString('o'))" | Set-Content -LiteralPath (Join-Path $out 'provenance.txt') -Encoding utf8
