param([string]$OutputDirectory=(Join-Path $PSScriptRoot '..\..\build\offline-validation\ReverserLink'))
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$OutputDirectory=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
# Same Unity stand-ins as the hidden-linkage fixture (see its validate.ps1 for why each patch exists).
$stubs=Get-Content -LiteralPath (Join-Path $root 'evidence\fourteen-spacing-tests\Stubs.cs') -Raw
$stubs=$stubs.Replace('public sealed class Transform :','public sealed partial class Transform :')
$stubs=$stubs.Replace('public struct Matrix4x4','public partial struct Matrix4x4')
$stubs=$stubs.Replace('public struct Quaternion','public partial struct Quaternion')
$stubs=$stubs.Replace('public struct Vector3','public partial struct Vector3')
$stubs=$stubs.Replace('public sealed class Mesh :','public sealed partial class Mesh :')
foreach($member in @('public bool IsChildOf\(Transform t\)','public static Vector3 Min\(Vector3 a,Vector3 b\)','public static Vector3 Max\(Vector3 a,Vector3 b\)','public static Quaternion Inverse\(Quaternion q\)','public static Quaternion operator \*\(Quaternion a,Quaternion b\)','public static Vector3 operator \*\(Quaternion q,Vector3 v\)')) {
    $stubs=[regex]::Replace($stubs,'(?m)^\s*'+$member+'[^\r\n]*(?:\r?\n|$)','')
}
$stubs=$stubs.Replace('public Vector3[] vertices=Array.Empty<Vector3>();','private Vector3[] data=Array.Empty<Vector3>(); public Vector3[] FixturePositions=>data.ToArray(); public Vector3[] vertices {get {if(!isReadable)throw new InvalidOperationException("Native mesh is CPU-unreadable");return data.ToArray();}set{data=value.ToArray();}}')
$stubs=$stubs.Replace('public int vertexCount=>vertices.Length;','public int vertexCount=>data.Length;')
$stubs=$stubs.Replace('set{data=value.ToArray();}','set{VertexUploads++;data=value.ToArray();}')
$stubs=$stubs.Replace('public void RecalculateBounds()=>throw new InvalidOperationException("Legacy retarget must retain its existing LOD bounds policy");','public void RecalculateBounds(){}')
$stubCopy=Join-Path $OutputDirectory 'Fixture.Stubs.cs'
Set-Content -LiteralPath $stubCopy -Value $stubs -Encoding UTF8
$production=@('DriveRetarget.cs','RodRemesher.cs','WheelRearranger.HiddenLinkages.cs','WheelRearranger.ReverserLink.cs','WheelArrangement.cs') | ForEach-Object { '<Compile Include="'+(Join-Path $root ('RearrangedS282\'+$_))+'"/>' }
$project=@"
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>B99_ALL_STANDARD</DefineConstants><NuGetAudit>false</NuGetAudit><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources></PropertyGroup><ItemGroup>$($production -join '')<Compile Include="$stubCopy"/><Compile Include="$PSScriptRoot\Program.cs"/><Compile Include="$PSScriptRoot\Owner.cs"/><Compile Include="$root\evidence\hidden-linkages\Stubs.cs"/></ItemGroup></Project>
"@
$projectPath=Join-Path $OutputDirectory 'ReverserLink.Validation.csproj'
Set-Content -LiteralPath $projectPath -Value $project -Encoding UTF8
& 'C:\Program Files\dotnet\dotnet.exe' run --project $projectPath -c Release -- (Join-Path $OutputDirectory 'validation.json')
if($LASTEXITCODE -ne 0){throw 'Reverser link geometry validation failed'}
