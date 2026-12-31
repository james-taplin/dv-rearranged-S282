param([Parameter(Mandatory=$true)][string]$Core, [Parameter(Mandatory=$true)][string]$Mod, [int]$Arrangement=58,
    [switch]$ThreeCylinder, [switch]$RemoveTruck, [int]$CrankFrame=0, [string]$Clip='Low', [string]$Label='adriatic',
    [string]$Lms='build/body-length-physical-0.3.0/lms')
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$out=Join-Path $repo "build/arrangement-fit/$Label"
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
# Two runs at once need a copy of this folder each.
$lms=Join-Path $repo $Lms
$bin=Join-Path $out 'probe/bin';New-Item -ItemType Directory -Force -Path $bin | Out-Null
$shared=@('PhysicsProbe','RecipeProbe','TenderProbe','CruzProbe','InspectNative','ContactFrameProbe','LegacyWalkableProbe','PilotProbe','LongMapProbe')|
    ForEach-Object {Join-Path $repo "evidence/body-length-tests/$_.cs"}|Where-Object {Test-Path -LiteralPath $_}
$compile=(@($shared)+"$repo/evidence/arrangement-fit/ArrangementFitProbe.cs"+"$bin/../NativeVisuals.cs"|ForEach-Object {"<Compile Include=""$_""/>"}) -join ''
# Share the Stirling fixture's native materials, visuals and exporter without its own run.
$fixture=[IO.File]::ReadAllText((Join-Path $repo 'Stirling/Validation/NativeFitProbe.cs'))
$fixture=$fixture.Substring(0,$fixture.IndexOf('    public static IEnumerator RunStirling('))+'}'
$fixture=[regex]::Replace($fixture,'(?s)public static class StirlingNativeProbe\s*\{.*?\n\}','',1)
[IO.File]::WriteAllText((Join-Path $out 'probe/NativeVisuals.cs'),$fixture)
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>ArrangementFitProbe</AssemblyName></PropertyGroup><ItemGroup>$compile
<Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'probe/Fit.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'probe/Fit.csproj') -c Release -o $bin --nologo -v quiet
if($LASTEXITCODE -ne 0){throw 'Arrangement fit fixture did not compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
@{managed=$managed;lms=$lms}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'inspect-config.json') -Encoding utf8
@{core=[IO.Path]::GetFullPath($Core);managed=$managed;lms=$lms;mod=[IO.Path]::GetFullPath($Mod);native=(Join-Path $repo 'build/body-length-real-0.3.0/measurement/native.json')
materials=(Join-Path $repo 'build/stirling-fit/native-materials');cc='B:/SteamLibrary/steamapps/common/Derail Valley/Mods/DVCarChanger'
tankDonor=(Join-Path $repo 'build/tank/s060-fit.bin');firebox=(Join-Path $repo 'build/tank/firebox.json');arrangement=$Arrangement;threeCylinder=[bool]$ThreeCylinder;removeTruck=[bool]$RemoveTruck;crankFrame=$CrankFrame;clip=$Clip;animation=(Join-Path $repo 'evidence/pacific-hudson-valve-gear/native-animation.json')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'recipe-config.json') -Encoding utf8
$run=Join-Path $out ('run-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $repo 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName ArrangementFitProbe.dll -TypeName ArrangementFitProbe -OutputDirectory $run -MaxWorkingSetMB 4096 -TimeoutSeconds 300
Copy-Item -LiteralPath (Join-Path $run 'native-fit.json'),(Join-Path $run 'result.json') -Destination $out -Force
