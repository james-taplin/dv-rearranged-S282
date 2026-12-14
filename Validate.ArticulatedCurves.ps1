param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\articulated-curves-3.2.3'),
    [string]$DiagnosticsPath=(Join-Path $PSScriptRoot 'build\release-3.1.0\runs\stage2-runtime-checks-20261201-1526.json'),
    [string]$Cases='',[switch]$NoRender)
# 3.2.3 articulated curve lab: production presentation and ArticulatedRailFit on
# R35-R60 straight-to-arc track, every-pair clearance review and renders of all
# lab parts. Local evidence only; never shipped.
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$OutputDirectory=(Resolve-Path -LiteralPath $OutputDirectory).Path
$src=Join-Path $PSScriptRoot 'RearrangedS282'
$fixture=Join-Path $PSScriptRoot 'evidence\steam-pipe-tests'
$lab=Join-Path $PSScriptRoot 'evidence\articulated-curve-tests'
$project=@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><Nullable>disable</Nullable><NoWarn>CS0649</NoWarn></PropertyGroup>
<ItemGroup><Compile Include="$src\SteamPipeShape.cs"/><Compile Include="$src\SteamDuctMesh.cs"/><Compile Include="$src\SteamPipeNativeFit.cs"/><Compile Include="$src\SteamPipeLowerCollar.cs"/><Compile Include="$src\SteamPipePresentation.cs"/><Compile Include="$src\ArticulatedSteamRoute.cs"/><Compile Include="$src\ArticulatedRailFit.cs"/><Compile Include="$src\CylinderCasingShape.cs"/><Compile Include="$fixture\ActorStubs.cs"/><Compile Include="$lab\CurveLabProgram.cs"/></ItemGroup></Project>
"@
$projectPath=Join-Path $OutputDirectory 'ArticulatedCurves.Lab.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding utf8
$labArgs=@((Join-Path $PSScriptRoot 'build\steam-pipes-1.18.0\original-assets.json'),(Join-Path $PSScriptRoot 'evidence\cylinder-casing-tests\native-full-casing-fittings.json'),$DiagnosticsPath,(Join-Path $OutputDirectory 'lab.json'))
if($Cases){$labArgs+=$Cases}
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- @labArgs | Tee-Object -FilePath (Join-Path $OutputDirectory 'lab.txt')
if($LASTEXITCODE -ne 0){throw 'Articulated curve lab failed'}
$py='C:\Users\james\AppData\Local\Python\pythoncore-3.14-64\python.exe'
$pyArgs=@((Join-Path $lab 'curve.py'),$OutputDirectory)
if($NoRender){$pyArgs+='--no-render'}
& $py @pyArgs
if($LASTEXITCODE -ne 0){throw 'Articulated curve clearance analysis failed'}
