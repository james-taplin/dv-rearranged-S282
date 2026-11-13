param(
    [Parameter(Mandatory=$true)][string]$ProductionCore,
    [string]$OutputDirectory=(Join-Path $PSScriptRoot '../../build/conversion-repair-3.0.3/native-visibility')
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$out=[IO.Path]::GetFullPath($OutputDirectory)
$bin=Join-Path $out 'bin'
New-Item -ItemType Directory -Force -Path $bin|Out-Null
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>NativeVisibilityProbe</AssemblyName></PropertyGroup><ItemGroup><Compile Include="$PSScriptRoot/NativeVisibilityProbe.cs"/><Reference Include="$managed/*.dll" Private="false"/></ItemGroup></Project>
"@|Set-Content -LiteralPath (Join-Path $out 'Visibility.csproj') -Encoding utf8
& 'C:/Program Files/dotnet/dotnet.exe' build (Join-Path $out 'Visibility.csproj') -c Release -o $bin
if($LASTEXITCODE-ne0){throw 'Native visibility probe compilation failed'}
@{core=[IO.Path]::GetFullPath($ProductionCore);harmony="$managed/UnityModManager/0Harmony.dll";mods='B:/SteamLibrary/steamapps/common/Derail Valley/Mods';rods=(Join-Path $root 'build/geometry-audit/coupling/native-rods.json')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $bin 'visibility-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $root 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName NativeVisibilityProbe.dll -TypeName NativeVisibilityProbe -OutputDirectory $run -MaxWorkingSetMB 1024 -TimeoutSeconds 60
$result=Get-Content -LiteralPath (Join-Path $run 'result.json') -Raw|ConvertFrom-Json
$result|Add-Member -NotePropertyName productionCoreSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $ProductionCore).Hash
$result|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
$result|ConvertTo-Json -Depth 6
