param(
    [string]$GamePath = 'B:\SteamLibrary\steamapps\common\Derail Valley',
    [string]$MultiplayerApiPath = 'B:\GitHub repo\dads-decals\lib\MultiplayerAPI.dll',
    [string]$Seed = 'B:\GitHub repo\rearranged-s282-multiplayer\release\3.0.2-indev\final-reviewed\REARRANGED S282 B99 FORK 3.0.2-indev.zip',
    [string]$OutputDirectory = ''
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$version = '3.0.2-stirling.2'
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repo 'build/stirling-fit/rod-final-reviewed' }
$out = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $out) { throw 'Output already exists; inspect it before building another candidate.' }
$assets = Join-Path $repo 'build/stirling-fit/assets-metal-corrected'
$report = Get-Content -LiteralPath (Join-Path $assets 'authoring-validation.json') -Raw | ConvertFrom-Json
$bundle = Join-Path $assets 'stirling_bodywork'
if (-not $report.passed -or -not $report.originalMeshKitOnly -or -not $report.colliderFree -or
    (Get-FileHash -LiteralPath $bundle).Hash -ne $report.bundleSha256 -or
    (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'models/stirling_bodywork.json')).Hash -ne $report.sourceSha256 -or
    (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'models/stirling_motion.json')).Hash -ne $report.motionSourceSha256) {
    throw 'Build and reopen the current original-only Stirling bundle before staging.'
}
if ((Get-FileHash -LiteralPath $Seed).Hash -ne 'D160A63D006CAED28FC388497224BFF890E839DA8CC36381C6E019B50C7E8472') {
    throw 'Verified 3.0.2 seed changed.'
}
New-Item -ItemType Directory -Path $out -Force | Out-Null
$runtime = Join-Path $out 'runtime'
& 'C:\Program Files\dotnet\dotnet.exe' build (Join-Path $repo 'RearrangedS282.Multiplayer/RearrangedS282.Multiplayer.csproj') `
    -c Release -p:Stage=3 -p:StirlingSingle=true "-p:Version=$version" "-p:InformationalVersion=$version" `
    "-p:GamePath=$GamePath" "-p:MultiplayerApiPath=$MultiplayerApiPath" -o $runtime --nologo --verbosity minimal 2>&1 |
    Tee-Object -FilePath (Join-Path $out 'build.log')
if ($LASTEXITCODE -ne 0) { throw 'Stirling core/bridge compilation failed.' }
$stage = Join-Path $out 'staging'
Expand-Archive -LiteralPath $Seed -DestinationPath $stage
$mod = Join-Path $stage 'RearrangedS282'
Copy-Item -LiteralPath (Join-Path $runtime 'RearrangedS282.dll'),(Join-Path $runtime 'RearrangedS282.Multiplayer.dll') -Destination $mod
$info = Get-Content -LiteralPath (Join-Path $mod 'Info.json') -Raw | ConvertFrom-Json
$info.Version = $version
$info.DisplayName = 'REARRANGED S282 - Stirling modelling checkpoint'
$info.Requirements = @(@($info.Requirements) + 'DVCarChanger' | Select-Object -Unique)
$info | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $mod 'Info.json') -Encoding utf8
$target = Join-Path $mod 'assets/Stirling'
New-Item -ItemType Directory -Path $target -Force | Out-Null
Copy-Item -LiteralPath $bundle -Destination $target
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'HANDOVER.md') -Destination (Join-Path $mod 'STIRLING-CHECKPOINT.md')
@'
STIRLING SINGLE MODELLING CHECKPOINT - STAGED ONLY

Native fitting checkpoint. Read STIRLING-CHECKPOINT.md for scope and gaps.
Not installed, not accepted in Derail Valley, not a release candidate.
Requires separately installed DV Car Changer 1.5.4 and existing dependencies.
Manual shortened 2-2-2 recipe opts into the model; legacy stock-length 222 stays
the existing clearance prototype. The original 222 arrangement/save ID remains.
No game launch, installation, push or publication is performed by this script.
'@ | Set-Content -LiteralPath (Join-Path $mod 'README-STIRLING.txt') -Encoding utf8
if (Get-ChildItem -LiteralPath $mod -Recurse -File | Where-Object Name -in @('Settings.xml','MultiplayerAPI.dll','CarChanger.Common.dll','CarChanger.Game.dll')) {
    throw 'Private settings or dependency assemblies entered the candidate.'
}
$zip = Join-Path $out "RearrangedS282-$version-CHECKPOINT.zip"
Compress-Archive -LiteralPath $mod -DestinationPath $zip
[ordered]@{
    version=$version; status='local modelling checkpoint; staged only'; installed=$false; gameLaunched=$false; pushed=$false; published=$false
    seedSha256=(Get-FileHash -LiteralPath $Seed).Hash; bundleSha256=$report.bundleSha256
    coreSha256=(Get-FileHash -LiteralPath (Join-Path $runtime 'RearrangedS282.dll')).Hash
    bridgeSha256=(Get-FileHash -LiteralPath (Join-Path $runtime 'RearrangedS282.Multiplayer.dll')).Hash
    zipSha256=(Get-FileHash -LiteralPath $zip).Hash
    sources=@(Get-ChildItem -LiteralPath (Join-Path $repo 'RearrangedS282') -Filter '*.cs' -File | Get-FileHash | Select-Object Path,Hash)
    files=@(Get-ChildItem -LiteralPath $mod -Recurse -File | Get-FileHash | Select-Object Path,Hash)
} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $out 'stage-receipt.json') -Encoding utf8
Write-Output "Staged only: $zip"
