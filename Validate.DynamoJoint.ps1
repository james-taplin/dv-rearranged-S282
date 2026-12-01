param(
    [Parameter(Mandatory=$true)][string]$ProductionCore,
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/dynamo-joint-3.x')
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
$bin=Join-Path $out 'bin'
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>DynamoJoint</AssemblyName></PropertyGroup><ItemGroup><Compile Include="$PSScriptRoot/evidence/dynamo-joint-tests/Probe.cs"/><Compile Include="$PSScriptRoot/evidence/dynamo-joint-tests/RecaptureProbe.cs"/><Compile Include="$PSScriptRoot/evidence/dynamo-joint-tests/GameSequenceProbe.cs"/><Reference Include="$managed/*.dll" Private="false"/></ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'DynamoJoint.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'DynamoJoint.csproj') -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Dynamo joint fixture did not compile'}
@{core=[IO.Path]::GetFullPath($ProductionCore)} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'joint-config.json') -Encoding utf8
# Three native probes (1 Dec 2026): the generic hinge writes (Probe), each joint operation with
# the switch turned (RecaptureProbe), and the game-ordered C_Dynamo sequence that reproduces
# James's 3.1.0 dynamoOnSuite fault and proves the production at-rest turn (GameSequenceProbe).
$results=[ordered]@{}
foreach($type in 'DynamoJointProbe','DynamoRecaptureProbe','DynamoGameSequenceProbe'){
    $run=Join-Path $out ($type+'-'+[Guid]::NewGuid().ToString('N'))
    & (Join-Path $PSScriptRoot 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName DynamoJoint.dll -TypeName $type -OutputDirectory $run -MaxWorkingSetMB 512 -TimeoutSeconds 90 | Out-Null
    $r=Get-Content -LiteralPath (Join-Path $run 'result.json') -Raw | ConvertFrom-Json
    if(-not $r.passed){throw "$type failed: $($r.failure)$($r.error)"}
    $results[$type]=$r
}
$result=[pscustomobject]@{passed=$true;probes=$results;productionCoreSHA256=(Get-FileHash -LiteralPath $ProductionCore).Hash}
$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
$results.Keys | ForEach-Object { "$_ passed" }
$results['DynamoGameSequenceProbe'].results | ForEach-Object { '{0,-28} switchOn={1,-5} drift {2:N2} deg' -f $_.variant,$_.switchOn,$_.driftDeg }
