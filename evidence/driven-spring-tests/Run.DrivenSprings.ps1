param([string]$Core='', [string]$Label='driven-springs')
# James, 24 Nov 2026: native-runtime check of the one-spring-per-driven-axle pass.
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
if(-not $Core){throw 'Pass -Core <Stage 3 RearrangedS282.dll>'}
$out=Join-Path $repo "build/driven-springs/$Label"
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$lms=Join-Path $repo 'build/body-length-physical-0.3.0/lms'
$bin=Join-Path $out 'probe/bin';New-Item -ItemType Directory -Force -Path $bin | Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>DrivenSpringProbe</AssemblyName></PropertyGroup><ItemGroup>
<Compile Include="$repo/evidence/body-length-tests/PhysicsProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/RecipeProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/TenderProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/CruzProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/LongMapProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/PilotProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/LegacyWalkableProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/InspectNative.cs"/><Compile Include="$repo/evidence/body-length-tests/ContactFrameProbe.cs"/><Compile Include="$repo/Stirling/Validation/*.cs"/>
<Compile Include="$PSScriptRoot/DrivenSpringProbe.cs"/>
<Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'probe/Probe.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'probe/Probe.csproj') -c Release -o $bin --nologo -v minimal
if($LASTEXITCODE -ne 0){throw 'Driven spring probe did not compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
@{managed=$managed;lms=$lms}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'inspect-config.json') -Encoding utf8
@{core=[IO.Path]::GetFullPath($Core);managed=$managed;lms=$lms;native=(Join-Path $repo 'build/body-length-real-0.3.0/measurement/native.json')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'recipe-config.json') -Encoding utf8
$run=Join-Path $out ('run-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $repo 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName DrivenSpringProbe.dll -TypeName DrivenSpringNativeProbe -OutputDirectory $run -MaxWorkingSetMB 4096 -TimeoutSeconds 180
foreach($f in 'result.json','bootstrap-error.txt'){ if(Test-Path -LiteralPath (Join-Path $run $f)){ Copy-Item -LiteralPath (Join-Path $run $f) -Destination $out -Force } }
Get-Content -LiteralPath (Join-Path $out 'result.json') -Raw
