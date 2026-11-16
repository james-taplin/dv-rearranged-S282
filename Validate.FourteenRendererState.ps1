param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'build/fourteen-renderers-2.1.2/validation'),
    [string]$SourceRevision,
    [string]$GamePath = 'B:\SteamLibrary\steamapps\common\Derail Valley'
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$OutputDirectory = (Resolve-Path -LiteralPath $OutputDirectory).Path
function Source([string]$path) {
    if (!$SourceRevision) { return Get-Content -LiteralPath (Join-Path $PSScriptRoot $path) -Raw }
    $text = (& git -C $PSScriptRoot show "${SourceRevision}:$path") -join "`n"
    if ($LASTEXITCODE -ne 0) { throw "Cannot read $path at $SourceRevision" }
    return $text
}
function Block([string]$text, [string]$marker) {
    $start = $text.IndexOf($marker, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production block: $marker" }
    $open = $text.IndexOf('{', $start); $end = $open + 1; $depth = 1
    while ($depth -gt 0 -and $end -lt $text.Length) {
        if ($text[$end] -eq '{') { $depth++ }
        if ($text[$end] -eq '}') { $depth-- }
        $end++
    }
    if ($depth -ne 0) { throw "Unbalanced production block: $marker" }
    return $text.Substring($start, $end - $start)
}
$fourteen = Source 'RearrangedS282/WheelRearranger.FourteenCoupled.cs'
$conventional = Source 'RearrangedS282/WheelRearranger.Conventional.cs'
$additional = Source 'RearrangedS282/WheelRearranger.Additional.cs'
$fields = [regex]::Match($fourteen, 'private Transform driveAxle7[\s\S]*?;').Value
$assets = [regex]::Match($fourteen, 'private readonly List<Transform> fourteenAssets[^;]*;').Value
$states = [regex]::Match($fourteen, 'private readonly List<\(Renderer renderer, bool enabled\)> fourteenRendererStates[^;]*;').Value
if (!$fields -or !$assets) { throw 'Missing production 4-14-4 ownership fields' }
$ensure = Block $fourteen 'private void Ensure4144Assets('
$suspend = Block $fourteen 'private void Suspend4144Geometry()'
$rendererCapture = Block $conventional 'foreach (var r in car.GetComponentsInChildren<Renderer>(true))'
$prototypeMembers = ''; $restorePrototype = ''
if ($additional.Contains('private void HideSingleSourceRenderers()')) {
    $prototypeMembers = [regex]::Match($additional, 'private readonly List<\(MeshRenderer Renderer,bool Enabled\)> singleHiddenRenderers[^;]*;').Value
    if (!$prototypeMembers) { throw 'Missing native 3.x prototype renderer ownership' }
    $prototypeMembers += "`n" + (Block $additional 'private void HideSingleSourceRenderers()') + "`n" + (Block $additional 'private void RestoreSingleSourceRenderers()')
    $suspendAdditional = Block $additional 'private void SuspendAdditionalGeometry()'
    if (!$suspendAdditional.Contains('RestoreSingleSourceRenderers();')) { throw 'Native 3.x transition no longer restores prototype renderers' }
    $hide = 'HideSingleSourceRenderers();'; $restorePrototype = 'RestoreSingleSourceRenderers();'
} else {
    $hideStart = $additional.IndexOf('foreach (var drive in new[] {driveL, driveR})', [StringComparison]::Ordinal)
    if ($hideStart -lt 0) { throw 'Missing production prototype renderer hide' }
    $hideEnd = $additional.IndexOf('renderer.enabled = false;', $hideStart, [StringComparison]::Ordinal)
    if ($hideEnd -lt 0) { throw 'Missing production prototype renderer hide' }
    $hide = $additional.Substring($hideStart, $hideEnd + 'renderer.enabled = false;'.Length - $hideStart)
}
$actual = @"
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
namespace RearrangedS282 {
internal partial class WheelRearranger {
$fields
$assets
$states
private sealed class FourteenLayout { internal float Pitch = 1.55f; }
$ensure
$suspend
$prototypeMembers
private void CapturePreparedRenderers() { $rendererCapture }
private void HidePrototypeRenderers() { $hide }
private void RestorePrototypeRenderers() { $restorePrototype }
}}
"@
Set-Content -LiteralPath (Join-Path $OutputDirectory 'ActualFourteen.cs') -Value $actual -Encoding utf8
$stubs = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'evidence/steam-pipe-tests/ActorStubs.cs') -Raw
$stubs = $stubs.Replace('public class MonoBehaviour : Component { }', 'public class MonoBehaviour : Component { public bool enabled = true; }')
$stubs = $stubs.Replace('public static Vector3 zero', 'public static Vector3 back => new Vector3(0,0,-1); public static Vector3 zero')
$stubs = $stubs.Replace('All(transform).Where', 'RendererFixture.Query<T>(All(transform)).Where')
$stubs = $stubs.Replace('public static Mesh Instantiate(Mesh source) => source.Clone();', @'
public static Mesh Instantiate(Mesh source) => source.Clone();
        public static GameObject Instantiate(GameObject source, Transform parent) => RendererFixture.Clone(source.transform, parent).gameObject;
'@)
Set-Content -LiteralPath (Join-Path $OutputDirectory 'ActorStubs.cs') -Value $stubs -Encoding utf8
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
 <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup>
 <ItemGroup><Compile Include="$OutputDirectory/ActualFourteen.cs"/><Compile Include="$OutputDirectory/ActorStubs.cs"/><Compile Include="$PSScriptRoot/RearrangedS282/OilCupSeat.cs"/><Compile Include="$PSScriptRoot/RearrangedS282/PoweredWheelRotater.cs"/><Compile Include="$PSScriptRoot/evidence/fourteen-renderer-tests/Program.cs"/></ItemGroup>
</Project>
"@
$projectPath = Join-Path $OutputDirectory 'FourteenRendererState.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding utf8
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- (Join-Path $GamePath 'Mods/RearrangedS282/assets/s282_mech_wheels_connect.obj') (Join-Path $OutputDirectory 'validation.json')
if ($LASTEXITCODE -ne 0) { throw '4-14-4 renderer lifecycle regression failed' }
