param(
    [string]$ProductionCore=(Join-Path $PSScriptRoot 'build/body-length-relocation-0.3.0/final/candidate/RearrangedS282.dll'),
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/body-length-relocation-0.3.0/final/recipes-validation')
)
$ErrorActionPreference='Stop'
$out=[IO.Path]::GetFullPath($OutputDirectory)
$managed='B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/Managed'
$lms=Join-Path $PSScriptRoot 'build/body-length-physical-0.3.0/lms'
$probe=Join-Path $out 'probe';$bin=Join-Path $probe 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net48</TargetFramework><EnableDefaultItems>false</EnableDefaultItems><LangVersion>9.0</LangVersion><NuGetAudit>false</NuGetAudit><AssemblyName>BodyRecipeProbe</AssemblyName></PropertyGroup><ItemGroup>
<Compile Include="$PSScriptRoot/evidence/body-length-tests/RecipeProbe.cs"/><Compile Include="$PSScriptRoot/evidence/body-length-tests/InspectNative.cs"/>
<Reference Include="$managed/*.dll" Private="false"/><Reference Include="$managed/UnityModManager/0Harmony.dll" Private="false"/>
</ItemGroup></Project>
"@ | Set-Content -LiteralPath (Join-Path $probe 'Recipe.csproj') -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' build (Join-Path $probe 'Recipe.csproj') -c Release -o $bin
if($LASTEXITCODE -ne 0){throw 'Measured recipe fixture did not compile'}
Copy-Item -LiteralPath (Join-Path $managed 'UnityModManager/0Harmony.dll') -Destination $bin
$mod=Join-Path $out 'runtime-mod'
if(-not(Test-Path -LiteralPath $mod)){
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'build/body-length-real-0.3.0/staging/RearrangedS282') -Destination $mod -Recurse
}
@{managed=$managed;lms=$lms} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'inspect-config.json') -Encoding utf8
@{core=[IO.Path]::GetFullPath($ProductionCore);managed=$managed;lms=$lms;mod=$mod;native=(Join-Path $PSScriptRoot 'build/body-length-real-0.3.0/measurement/native.json')} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bin 'recipe-config.json') -Encoding utf8
$run=Join-Path $out ('native-player-'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'Run.NativeRuntimeProbe.ps1') -ProbeDirectory $bin -AssemblyName BodyRecipeProbe.dll -TypeName BodyRecipeProbe -OutputDirectory $run
$result=Get-Content -LiteralPath (Join-Path $run 'result.json') -Raw | ConvertFrom-Json
if(-not $result.passed){throw 'Measured recipe fixture failed'}
& 'C:\Users\james\AppData\Local\Python\pythoncore-3.14-64\python.exe' (Join-Path $PSScriptRoot 'evidence/body-length-tests/validate_reservoir_relocation.py') $run
if($LASTEXITCODE -ne 0){throw 'Assembled short-layout reservoir/pipe clearance failed'}
$result | Add-Member -NotePropertyName reservoirClearance -NotePropertyValue (Get-Content -LiteralPath (Join-Path $run 'reservoir-clearance.json') -Raw | ConvertFrom-Json)
$result | Add-Member -NotePropertyName productionCoreSHA256 -NotePropertyValue (Get-FileHash -LiteralPath $ProductionCore).Hash
$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
$result | ConvertTo-Json -Depth 8
