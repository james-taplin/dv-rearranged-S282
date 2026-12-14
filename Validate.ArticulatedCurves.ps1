param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\articulated-curves-3.2.3'),
    [string]$DiagnosticsPath=(Join-Path $PSScriptRoot 'build\release-3.2.3\runs\stage2-runtime-checks-20261214-2145.json'),
    [string]$Cases='',[switch]$NoRender,[switch]$StockBody)
# 3.2.3 articulated curve lab: production presentation and ArticulatedRailFit on
# R35-R60 straight-to-arc track, every-pair clearance review and renders of all
# lab parts. Local evidence only; never shipped.
# Default capture: James's 3.2.3 running-gear structural run (14 Dec 2026, L-029).
# Bodies are stretched as the manual body mode does (BodyPhysicsProfile.Delta and
# BoilerStretch, compiled from production); -StockBody keeps the native length.
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$OutputDirectory=(Resolve-Path -LiteralPath $OutputDirectory).Path
$src=Join-Path $PSScriptRoot 'RearrangedS282'
$fixture=Join-Path $PSScriptRoot 'evidence\steam-pipe-tests'
$lab=Join-Path $PSScriptRoot 'evidence\articulated-curve-tests'
# BodySectionMap and BoilerStretch only, verbatim: the rest of BodySectionResizer.cs needs the Unity mesh clipper.
$resizer=Get-Content -LiteralPath (Join-Path $src 'BodySectionResizer.cs')
$first=[Array]::FindIndex($resizer,[Predicate[string]]{param($l)$l -match 'internal sealed class BodySectionMap'})
$last=[Array]::FindIndex($resizer,[Predicate[string]]{param($l)$l -match '// Each result section keeps'})
if($first -lt 0 -or $last -le $first){throw 'BoilerStretch could not be located in BodySectionResizer.cs'}
$stretchPath=Join-Path $OutputDirectory 'BoilerStretch.lab.cs'
Set-Content -LiteralPath $stretchPath -Encoding utf8 -Value (@('// Extracted from RearrangedS282/BodySectionResizer.cs by Validate.ArticulatedCurves.ps1.','using System;','namespace RearrangedS282','{')+$resizer[$first..($last-1)]+@('}'))
$project=@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><Nullable>disable</Nullable><NoWarn>CS0649</NoWarn></PropertyGroup>
<ItemGroup><Compile Include="$src\SteamPipeShape.cs"/><Compile Include="$src\SteamDuctMesh.cs"/><Compile Include="$src\SteamPipeNativeFit.cs"/><Compile Include="$src\SteamPipeLowerCollar.cs"/><Compile Include="$src\SteamPipePresentation.cs"/><Compile Include="$src\ArticulatedSteamRoute.cs"/><Compile Include="$src\ArticulatedRailFit.cs"/><Compile Include="$src\CylinderCasingShape.cs"/><Compile Include="$src\WheelArrangement.cs"/><Compile Include="$src\BodyPhysicsProfile.cs"/><Compile Include="$stretchPath"/><Compile Include="$fixture\ActorStubs.cs"/><Compile Include="$lab\CurveLabProgram.cs"/></ItemGroup></Project>
"@
$projectPath=Join-Path $OutputDirectory 'ArticulatedCurves.Lab.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding utf8
$labArgs=@((Join-Path $PSScriptRoot 'build\steam-pipes-1.18.0\original-assets.json'),(Join-Path $PSScriptRoot 'evidence\cylinder-casing-tests\native-full-casing-fittings.json'),$DiagnosticsPath,(Join-Path $OutputDirectory 'lab.json'))
if($Cases){$labArgs+=$Cases}
Remove-Item -LiteralPath (Join-Path $OutputDirectory 'lab.json') -ErrorAction SilentlyContinue
$env:CURVE_LAB_STOCK_BODY=if($StockBody){'1'}else{''}
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- @labArgs | Tee-Object -FilePath (Join-Path $OutputDirectory 'lab.txt')
# A layout whose production route fails is listed in lab.json; still review the others.
$labFailed=$LASTEXITCODE -ne 0
if(-not (Test-Path -LiteralPath (Join-Path $OutputDirectory 'lab.json'))){throw 'Articulated curve lab failed'}
$py='C:\Users\james\AppData\Local\Python\pythoncore-3.14-64\python.exe'
$pyArgs=@((Join-Path $lab 'curve.py'),$OutputDirectory)
if($NoRender){$pyArgs+='--no-render'}
& $py @pyArgs
if($LASTEXITCODE -ne 0){throw 'Articulated curve clearance analysis failed'}
if($labFailed){throw 'Articulated curve lab: production route failed on at least one layout (see lab.txt)'}
