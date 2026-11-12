param(
    [string]$ProductionCore=(Join-Path $PSScriptRoot 'build/body-length-physical-0.3.0/candidate/RearrangedS282.dll'),
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/body-length-physical-0.3.0/actual-core-validation'),
    [string]$GamePath='B:\SteamLibrary\steamapps\common\Derail Valley'
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$out=[IO.Path]::GetFullPath($OutputDirectory)
$core=[IO.Path]::GetFullPath($ProductionCore)
if(-not(Test-Path -LiteralPath $core)){throw 'Build the candidate core first'}
$managed=Join-Path $GamePath 'DerailValley_Data/Managed'
$probe=Join-Path $out 'probe'
$bin=Join-Path $probe 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$project=Join-Path $probe 'NativeDimensions.csproj'
@"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>ActualBodyDimensionsProbe</AssemblyName><DefineConstants>ACTUAL_CORE;B99_ALL_STANDARD</DefineConstants></PropertyGroup>
<ItemGroup>
<Compile Include="$root/evidence/body-length-tests/NativeDimensions.cs"/>
<Compile Include="$root/evidence/body-length-tests/ActualDimensionsAdapter.cs"/>
<Compile Include="$root/RearrangedS282/BodyLengthPresets.cs"/>
<Compile Include="$root/RearrangedS282/WheelArrangement.cs"/>
<Reference Include="$managed/*.dll" Private="false"/>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath $project -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' build $project -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Actual-DLL native dimension fixture did not compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
@{core=$core} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'native-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $root 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName 'ActualBodyDimensionsProbe.dll' `
    -TypeName NativeBodyDimensionsProbe -OutputDirectory $run -GamePath $GamePath
$report=Join-Path $run 'result.json'
$data=Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
if(-not $data.passed -or $data.checks -ne 221){throw 'Actual-DLL native dimension checks failed or unexpected test scope'}
$data | Add-Member -NotePropertyName productionCore -NotePropertyValue $core
$data | Add-Member -NotePropertyName productionCoreSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $core).Hash
$data | Add-Member -NotePropertyName helperSourceSHA256 -NotePropertyValue (Get-FileHash -LiteralPath (Join-Path $root 'RearrangedS282/BodyLengthDimensions.cs')).Hash
$data | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
Get-Content -LiteralPath (Join-Path $out 'validation.json') -Raw
