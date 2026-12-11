param(
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\radio-settings-validation'),
    [switch]$NoCcl
)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$fixture=Join-Path $PSScriptRoot 'evidence\radio-settings-tests'
$editionDefine = if ($NoCcl) { ';B99_NO_CCL' } else { '' }
$project=@"
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD;B99_STRUCTURAL_DIAGNOSTICS$editionDefine</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup>
<ItemGroup><Compile Include="$PSScriptRoot\RearrangedS282\Main.cs"/><Compile Include="$PSScriptRoot\RearrangedS282\CommsRadioS282Rearranger.cs"/><Compile Include="$PSScriptRoot\RearrangedS282\WheelArrangement.cs"/><Compile Include="$PSScriptRoot\RearrangedS282\PoweredTenderPolicy.cs"/><Compile Include="$PSScriptRoot\RearrangedS282\S282Target.cs"/><Compile Include="$PSScriptRoot\RearrangedS282\S282Target.Restoration.cs"/><Compile Include="$PSScriptRoot\evidence\spawn-ownership-tests\Restoration.cs"/><Reference Include="Newtonsoft.Json"><HintPath>B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed\Newtonsoft.Json.dll</HintPath></Reference><Compile Include="$fixture\Stubs.cs"/><Compile Include="$fixture\Program.cs"/></ItemGroup>
</Project>
"@
$project=$project.Replace('<Compile Include="'+$fixture+'\Stubs.cs"/>','<Compile Include="'+$PSScriptRoot+'\RearrangedS282\Settings.cs"/><Compile Include="'+$fixture+'\Stubs.cs"/>')
$project=$project.Replace('<Compile Include="'+$fixture+'\Stubs.cs"/>','<Compile Include="'+$PSScriptRoot+'\RearrangedS282\TruckOptions.cs"/><Compile Include="'+$PSScriptRoot+'\RearrangedS282\TrailingBogieFrameOptions.cs"/><Compile Include="'+$fixture+'\Stubs.cs"/>')
$project=$project.Replace('<Compile Include="'+$fixture+'\Stubs.cs"/>','<Compile Include="'+$PSScriptRoot+'\RearrangedS282\ThreeCylinderPolicy.cs"/><Compile Include="'+$fixture+'\Stubs.cs"/>')
$projectPath=Join-Path $OutputDirectory 'RadioSettings.Validation.csproj'
$report=Join-Path $OutputDirectory 'validation.json'
Set-Content -LiteralPath $projectPath -Value $project -Encoding UTF8
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- $report
if($LASTEXITCODE -ne 0){throw 'Radio/settings integration validation failed'}
Get-Content -LiteralPath $report -Raw
