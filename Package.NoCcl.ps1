param(
    [string]$GamePath = 'B:\SteamLibrary\steamapps\common\Derail Valley',
    [string]$MultiplayerApiPath = (Join-Path $PSScriptRoot '..\dads-decals\lib\MultiplayerAPI.dll')
)

$ErrorActionPreference = 'Stop'
$info = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Info.json') -Raw | ConvertFrom-Json
$version = '3.2.0.1'
$info.Version = $version
$info.DisplayName = "REARRANGED S282 B99 FORK $version (No CCL)"
$seed = Join-Path $PSScriptRoot 'release\3.2.0\Rearranged S282 B99 Fork 3.2.0.zip'
if ((Get-FileHash -LiteralPath $seed).Hash -ne '6232567C1E2CE079150A2B330A5847269AD9124DA08F6AB050C13554841D42D5') {
    throw 'The verified 3.2.0 release ZIP is required as the source for shared assets and documentation.'
}

$build = Join-Path $PSScriptRoot "build\$version-no-ccl"
$project = Join-Path $PSScriptRoot 'RearrangedS282.Multiplayer\RearrangedS282.Multiplayer.csproj'
# The bridge has a project reference to the core. Build both with the same edition switch.
& 'C:\Program Files\dotnet\dotnet.exe' build $project -c Release --artifacts-path $build `
    '-p:Stage=3' '-p:NoCcl=true' "-p:GamePath=$GamePath" "-p:MultiplayerApiPath=$MultiplayerApiPath" `
    "-p:Version=$version" "-p:InformationalVersion=$version" "-p:AssemblyTitle=$($info.DisplayName)" "-p:Product=$($info.DisplayName)"
if ($LASTEXITCODE -ne 0) { throw 'No-CCL build failed.' }

$info.Requirements = @($info.Requirements | Where-Object { $_ -ne 'DVCustomCarLoader' })
$runtimeFiles = @{
    'RearrangedS282.dll' = Join-Path $build 'bin\RearrangedS282\release\RearrangedS282.dll'
    'RearrangedS282.Multiplayer.dll' = Join-Path $build 'bin\RearrangedS282.Multiplayer\release\RearrangedS282.Multiplayer.dll'
}
foreach ($dll in $runtimeFiles.Values) {
    $versionInfo = [Diagnostics.FileVersionInfo]::GetVersionInfo($dll)
    if ($versionInfo.ProductVersion -ne $version -or $versionInfo.FileVersion -ne $version -or
        [Reflection.AssemblyName]::GetAssemblyName($dll).Version -ne [version]$version) {
        throw "Build version differs from Info.json for $dll."
    }
}

$out = Join-Path $PSScriptRoot "release\$version-no-ccl"
New-Item -ItemType Directory -Path $out -Force | Out-Null
$zip = Join-Path $out "Rearranged S282 B99 Fork $version - No CCL.zip"
$pending = "$zip.$([Guid]::NewGuid().ToString('N')).tmp"
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$source = [IO.Compression.ZipFile]::OpenRead($seed)
try {
    $archive = [IO.Compression.ZipFile]::Open($pending, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($entry in $source.Entries) {
            if (-not $entry.FullName.StartsWith('RearrangedS282/') -or -not $entry.Name) { continue }
            if ($entry.Name -eq 'ccl_bundle') { throw 'A tender bundle was found inside the main mod folder.' }
            $text = switch ($entry.FullName) {
                'RearrangedS282/Info.json' { $info | ConvertTo-Json -Depth 5 }
                'RearrangedS282/README.txt' { Get-Content -LiteralPath (Join-Path $PSScriptRoot 'release-copy\no-ccl\README.txt') -Raw }
                'RearrangedS282/CHANGELOG.txt' {
                    $reader = [IO.StreamReader]::new($entry.Open())
                    try { "Version $version (No CCL)`r`n`r`nShort and Venti are disabled. This download uses the stock S282 tender,`r`nincluding the Powered option where supported. Stock tender paint follows`r`nthe coupled S282 when using a matching Skin Manager theme.`r`n`r`nThe full edition's earlier release notes follow.`r`n`r`n" + $reader.ReadToEnd() }
                    finally { $reader.Dispose() }
                }
                'RearrangedS282/UMM_OPTIONS.txt' {
                    $reader = [IO.StreamReader]::new($entry.Open())
                    try { $options = $reader.ReadToEnd() }
                    finally { $reader.Dispose() }
                    $pattern = '(?ms)^Open "Tender - arrangement options".*?^(?=Powered tender:)'
                    if ($options -notmatch $pattern) { throw 'Could not locate the tender section in UMM_OPTIONS.txt.' }
                    $options = $options -replace 'REARRANGED S282 B99 FORK 3\.2\.0', $info.DisplayName
                    $options -replace $pattern, "Open the Tender - arrangement options section and choose Regular or Powered.`r`nRegular uses the stock S282 tender. Short and Venti are greyed out, and`r`nexisting preferences for them use Regular in this edition.`r`n`r`n"
                }
            }
            if ($null -ne $text) {
                $writer = [IO.StreamWriter]::new($archive.CreateEntry($entry.FullName).Open())
                try { $writer.Write([string]$text) }
                finally { $writer.Dispose() }
            } elseif ($runtimeFiles.ContainsKey($entry.Name)) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $runtimeFiles[$entry.Name], $entry.FullName)
            } else {
                $inputStream = $entry.Open()
                $outputStream = $archive.CreateEntry($entry.FullName).Open()
                try { $inputStream.CopyTo($outputStream) }
                finally { $outputStream.Dispose(); $inputStream.Dispose() }
            }
        }
    } finally { $archive.Dispose() }
    Move-Item -LiteralPath $pending -Destination $zip -Force
} finally {
    $source.Dispose()
    if (Test-Path -LiteralPath $pending) { Remove-Item -LiteralPath $pending }
}
"$((Get-FileHash -LiteralPath $zip).Hash)  $([IO.Path]::GetFileName($zip))" |
    Set-Content -LiteralPath (Join-Path $out 'CHECKSUMS.txt') -Encoding ascii
Write-Output $zip
