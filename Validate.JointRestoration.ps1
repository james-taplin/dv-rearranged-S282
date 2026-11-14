param(
    [Parameter(Mandatory=$true)][string]$ProductionCore,
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/pilot-roll-3.0.3/joints')
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
$bin=Join-Path $out 'bin'
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>Joint</AssemblyName></PropertyGroup><ItemGroup><Compile Include="$PSScriptRoot/evidence/joint-rest-pose-tests/Probe.cs"/><Reference Include="$managed/*.dll" Private="false"/></ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'Joint.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'Joint.csproj') -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Joint restoration fixture did not compile'}
@{core=[IO.Path]::GetFullPath($ProductionCore)} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'joint-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName Joint.dll -TypeName JointRestPoseProbe -OutputDirectory $run -MaxWorkingSetMB 512 -TimeoutSeconds 60
$result=Get-Content -LiteralPath (Join-Path $run 'result.json') -Raw | ConvertFrom-Json
if(-not $result.passed){throw 'Joint restoration fixture failed'}
$result | Add-Member -NotePropertyName productionCoreSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $ProductionCore).Hash
$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
$result | Select-Object passed,checks,scope,productionCoreSHA256 | ConvertTo-Json
