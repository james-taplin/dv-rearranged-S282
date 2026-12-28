param([string]$Core='', [string]$Mod='', [string]$Label='baseline')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$nativeRepo='B:/GitHub repo/rearranged-s282-multiplayer'
if(-not $Core){$Core=Join-Path $repo 'build/body-physics-3.0.3/super-single-oilcup-final/candidate/RearrangedS282.dll'}
if(-not $Mod){$Mod=Join-Path $repo 'build/body-physics-3.0.3/super-single-oilcup-final/staging/RearrangedS282'}
$out=Join-Path $repo "build/stirling-fit/$Label"
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$lms=Join-Path $nativeRepo 'build/body-length-physical-0.3.0/lms'
$bin=Join-Path $out 'probe/bin';New-Item -ItemType Directory -Force -Path $bin | Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>StirlingNativeProbe</AssemblyName></PropertyGroup><ItemGroup>
<Compile Include="$repo/evidence/body-length-tests/PhysicsProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/RecipeProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/TenderProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/CruzProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/LongMapProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/InspectNative.cs"/><Compile Include="$PSScriptRoot/*.cs"/>
<Compile Include="$repo/evidence/body-length-tests/ContactFrameProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/LegacyWalkableProbe.cs"/><Compile Include="$repo/evidence/body-length-tests/PilotProbe.cs"/>
<Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'probe/Fit.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'probe/Fit.csproj') -c Release -o $bin --nologo -v minimal
if($LASTEXITCODE -ne 0){throw 'Native fit fixture did not compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
@{managed=$managed;lms=$lms}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'inspect-config.json') -Encoding utf8
@{core=[IO.Path]::GetFullPath($Core);managed=$managed;lms=$lms;mod=[IO.Path]::GetFullPath($Mod);native=(Join-Path $nativeRepo 'build/body-length-real-0.3.0/measurement/native.json');materials=(Join-Path $repo 'build/stirling-fit/native-materials');cc='B:/SteamLibrary/steamapps/common/Derail Valley/Mods/DVCarChanger'}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'recipe-config.json') -Encoding utf8
$run=Join-Path $out ('run-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $nativeRepo 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName StirlingNativeProbe.dll -TypeName StirlingNativeProbe -OutputDirectory $run -MaxWorkingSetMB 4096 -TimeoutSeconds 180
Copy-Item -LiteralPath (Join-Path $run 'native-fit.json'),(Join-Path $run 'result.json') -Destination $out
if(Test-Path -LiteralPath (Join-Path $run 'contact-checks.json')) { Copy-Item -LiteralPath (Join-Path $run 'contact-checks.json') -Destination $out }
