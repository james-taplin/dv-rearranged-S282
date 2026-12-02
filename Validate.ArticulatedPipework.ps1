param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\articulated-pipework-3.2.0'),
    # Pinned 3.1.0 structural capture: the lab seats casings from the 3.1.0
    # socket meaning; a 3.2.0 run records the new route's sockets instead.
    [string]$DiagnosticsPath=(Join-Path $PSScriptRoot 'build\release-3.1.0\runs\stage2-runtime-checks-20261201-1526.json'),
    [string]$Cases='',[switch]$NoRender)
# 3.2.0 articulated steam pipework fit lab: production presentation driven by
# the 3.1.0 structural capture, synthetic yaw sweep, native-ironwork clearance
# and broadside/front-quarter renders. Local evidence only; never shipped.
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$OutputDirectory=(Resolve-Path -LiteralPath $OutputDirectory).Path
$src=Join-Path $PSScriptRoot 'RearrangedS282'
$fixture=Join-Path $PSScriptRoot 'evidence\steam-pipe-tests'
$lab=Join-Path $PSScriptRoot 'evidence\articulated-pipework-tests'
$project=@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><Nullable>disable</Nullable></PropertyGroup>
<ItemGroup><Compile Include="$src\SteamPipeShape.cs"/><Compile Include="$src\SteamDuctMesh.cs"/><Compile Include="$src\SteamPipeNativeFit.cs"/><Compile Include="$src\SteamPipeLowerCollar.cs"/><Compile Include="$src\SteamPipePresentation.cs"/><Compile Include="$src\ArticulatedSteamRoute.cs"/><Compile Include="$src\CylinderCasingShape.cs"/><Compile Include="$fixture\ActorStubs.cs"/><Compile Include="$lab\LabProgram.cs"/></ItemGroup></Project>
"@
$projectPath=Join-Path $OutputDirectory 'ArticulatedPipework.Lab.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding utf8
$labArgs=@((Join-Path $PSScriptRoot 'build\steam-pipes-1.18.0\original-assets.json'),(Join-Path $PSScriptRoot 'evidence\cylinder-casing-tests\native-full-casing-fittings.json'),$DiagnosticsPath,(Join-Path $OutputDirectory 'lab.json'))
if($Cases){$labArgs+=$Cases}
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- @labArgs
if($LASTEXITCODE -ne 0){throw 'Articulated pipework lab failed'}
$py='C:\Users\james\AppData\Local\Python\pythoncore-3.14-64\python.exe'
$pyArgs=@((Join-Path $lab 'lab.py'),$OutputDirectory)
if($NoRender){$pyArgs+='--no-render'}
& $py @pyArgs
if($LASTEXITCODE -ne 0){throw 'Articulated pipework clearance analysis failed'}
