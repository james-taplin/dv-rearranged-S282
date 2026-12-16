# Runs the production air line routing on the native LMS split-body vertices. The two inputs are the
# private native exports (lms-lod0.json, lms-lod1.json) and are not part of the repository.
param(
    [Parameter(Mandatory=$true)][string]$NativeExports,
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/offline-validation/AirLines'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory|Out-Null
$out=[IO.Path]::GetFullPath($OutputDirectory)
$exports=(Resolve-Path -LiteralPath $NativeExports).Path
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup><ItemGroup>
<Compile Include="$PSScriptRoot/RearrangedS282/AirLineRoute.cs"/><Compile Include="$PSScriptRoot/RearrangedS282/S282Atlas.cs"/><Compile Include="$PSScriptRoot/evidence/air-line-tests/Program.cs"/>
<Reference Include="UnityEngine.CoreModule" HintPath="$managed/UnityEngine.CoreModule.dll"/>
</ItemGroup></Project>
"@|Set-Content "$out/AirLines.csproj"
& 'C:/Program Files/dotnet/dotnet.exe' run --project "$out/AirLines.csproj" -c Release -- "$exports/lms-lod0.json" "$exports/lms-lod1.json" "$out/picture.json" "$out/articulated.json"
if($LASTEXITCODE -ne 0){throw 'Air line validation failed'}
