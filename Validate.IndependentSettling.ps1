param(
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/independent-settling'),
    [string]$DriveSourcePath=(Join-Path $PSScriptRoot 'RearrangedS282/IndependentDrive.cs')
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Force -Path $out | Out-Null
$root=$PSScriptRoot
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup><ItemGroup>
<Compile Include="$DriveSourcePath"/><Compile Include="$root/RearrangedS282/IndependentDriveReplication.cs"/><Compile Include="$root/RearrangedS282/GroupForceRouting.cs"/>
<Compile Include="$root/evidence/independent-multiplayer-tests/DriveStubs.cs"/><Compile Include="$root/evidence/independent-multiplayer-tests/SettlingProbe.cs"/>
<Reference Include="Newtonsoft.Json"><HintPath>B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed/Newtonsoft.Json.dll</HintPath></Reference>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $out 'Settling.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' run --project (Join-Path $out 'Settling.csproj') -c Release
if($LASTEXITCODE -ne 0){throw 'Independent conversion settling regression failed'}
