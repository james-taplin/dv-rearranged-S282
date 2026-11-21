param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\offline-validation\GuidePlate'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$output=(Resolve-Path -LiteralPath $OutputDirectory).Path
$root=$PSScriptRoot
$exports=Join-Path $root 'build\body-contact-3.0.5\contact-frames\native-player-cde406be59f040e6bc2f7162ea2f1b49'
$native=Join-Path $exports 'lms-lod0.json'
# LOD1 split parts keep the whole LOD1 body buffer; the test must cover that case too.
$nativeLod1=Join-Path $exports 'lms-lod1.json'
foreach($path in @($native,$nativeLod1)){if(-not(Test-Path -LiteralPath $path)){throw 'The native LMS split exports are required (private build output, never packaged).'}}
$project=@"
<Project Sdk="Microsoft.NET.Sdk">
 <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NuGetAudit>false</NuGetAudit></PropertyGroup>
 <ItemGroup>
  <Compile Include="$root\RearrangedS282\GuidePlate.cs" />
  <Compile Include="$root\evidence\guide-plate-tests\Program.cs" />
 </ItemGroup>
</Project>
"@
$projectPath=Join-Path $output 'GuidePlate.Validation.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- $native $nativeLod1
if($LASTEXITCODE -ne 0){throw 'Guide plate validation failed'}
