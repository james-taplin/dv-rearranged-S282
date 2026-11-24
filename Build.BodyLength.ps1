param(
    [string]$GamePath='B:\SteamLibrary\steamapps\common\Derail Valley',
    [string]$MultiplayerApiPath='B:\GitHub repo\dads-decals\lib\MultiplayerAPI.dll',
    [string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/candidate-3.0.9.9/final-build'),
    [string]$PackageDirectory=(Join-Path $PSScriptRoot 'release/3.0.9.9-indev/candidate'),
    [string]$DesktopDirectory='C:\Users\james\Desktop\Derail Valley Mods\REARRANGED S282 3.0.9.9-indev',
    [string]$CompiledCandidate
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$version='3.0.9.9-indev'
$seed=Join-Path $root 'release/2.1.1/REARRANGED S282 B99 FORK 2.1.1.zip'
if((Get-FileHash -LiteralPath $seed).Hash -ne 'D0CAB5F3B762E23BE32EA2A37BB6EE82D5B63B44780B50A48B912B7309C100F4'){
    throw 'Verified final 2.1.1 seed changed'
}
$assets=Join-Path $root 'build/stirling-fit/assets-polish-20261124d'
$assetReport=Get-Content -LiteralPath (Join-Path $assets 'authoring-validation.json') -Raw | ConvertFrom-Json
$bundle=Join-Path $assets 'stirling_bodywork'
if(-not $assetReport.passed -or -not $assetReport.originalMeshKitOnly -or (Get-FileHash -LiteralPath $bundle).Hash -ne $assetReport.bundleSha256 -or
    (Get-FileHash -LiteralPath (Join-Path $root 'Stirling/models/stirling_bodywork.json')).Hash -ne $assetReport.sourceSha256 -or
    (Get-FileHash -LiteralPath (Join-Path $root 'Stirling/models/stirling_motion.json')).Hash -ne $assetReport.motionSourceSha256){throw 'Super Single bundle/source provenance mismatch'}
$info=Get-Content -LiteralPath (Join-Path $root 'Info.json') -Raw | ConvertFrom-Json
if($info.Version -ne $version){throw "Source manifest is not $version"}
$out=[IO.Path]::GetFullPath($OutputDirectory)
$candidate=Join-Path $out 'candidate'
if(Test-Path -LiteralPath $candidate){throw 'Candidate exists; inspect it before starting another production build'}
New-Item -ItemType Directory -Force -Path $out | Out-Null
$installed=Join-Path $GamePath 'Mods/RearrangedS282'
function InstalledHashes {
    # The running game rewrites its own report and UMM settings; the build never touches the install.
    @(Get-ChildItem -LiteralPath $installed -File -Recurse | Where-Object { $_.Name -notin @('stage2-runtime-checks.json','Settings.xml') } |
        Get-FileHash -Algorithm SHA256 | Sort-Object Path | Select-Object Path,Hash)
}
$installedBefore=InstalledHashes
$installedBefore | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'installed-before.json') -Encoding utf8

# One integrated build: the bridge's project reference builds the core with the
# same Stage/version/output properties. No second unchanged core build is needed.
$log=Join-Path $out 'build.log'
if($CompiledCandidate){
    $compiled=[IO.Path]::GetFullPath($CompiledCandidate)
    $provenance=Get-Content -LiteralPath (Join-Path $compiled 'authoring.json') -Raw|ConvertFrom-Json
    foreach($source in $provenance.sources){if((Get-FileHash -LiteralPath (Join-Path $root $source.path)).Hash -ne $source.sha256){throw "Compiled authoring changed: $($source.path)"}}
    New-Item -ItemType Directory -Path $candidate|Out-Null
    foreach($binary in $provenance.binaries){
        $path=Join-Path $compiled $binary.name
        if((Get-FileHash -LiteralPath $path).Hash -ne $binary.sha256){throw "Compiled binary changed: $($binary.name)"}
        Copy-Item -LiteralPath $path -Destination $candidate
    }
    Copy-Item -LiteralPath $provenance.buildLog -Destination $log
}else{
& 'C:\Program Files\dotnet\dotnet.exe' build (Join-Path $root 'RearrangedS282.Multiplayer/RearrangedS282.Multiplayer.csproj') `
    -c Release '-p:Stage=3' "-p:Version=$version" "-p:InformationalVersion=$version" `
    "-p:GamePath=$GamePath" "-p:MultiplayerApiPath=$MultiplayerApiPath" -o $candidate 2>&1 | Tee-Object -FilePath $log
if($LASTEXITCODE -ne 0){throw "$version integrated core/bridge build failed"}
}
foreach($name in @('RearrangedS282.dll','RearrangedS282.Multiplayer.dll')){
    $dll=Join-Path $candidate $name
    if(-not(Test-Path -LiteralPath $dll)){throw "Missing build artifact: $name"}
    if([Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString() -ne $version.Split('-')[0]){
        throw "Incorrect assembly version: $name"
    }
    if([Diagnostics.FileVersionInfo]::GetVersionInfo($dll).ProductVersion -ne $version){
        throw "Incorrect informational version: $name"
    }
}
$stage=Join-Path $out 'staging'
if(Test-Path -LiteralPath $stage){throw 'Package staging exists; inspect before replacing'}
Expand-Archive -LiteralPath $seed -DestinationPath $stage
$mod=Join-Path $stage 'RearrangedS282'
$kit=Join-Path $mod 'assets/Stirling'
New-Item -ItemType Directory -Force -Path $kit | Out-Null
Copy-Item -LiteralPath $bundle -Destination $kit
[IO.File]::WriteAllText((Join-Path $mod 'SUPER_SINGLE_SOURCE.md'),[IO.File]::ReadAllText((Join-Path $root 'Stirling/HANDOVER.md')).Replace('../SUPER_SINGLE_3_0_3.md','SUPER_SINGLE_3_0_3.md'))
Copy-Item -LiteralPath (Join-Path $candidate 'RearrangedS282.dll'),(Join-Path $candidate 'RearrangedS282.Multiplayer.dll'),
    (Join-Path $root 'Info.json'),(Join-Path $root 'BODY_LENGTH_TEST_3_0_3.txt'),
    (Join-Path $root 'BODY_PHYSICS_FLEET_PLAN.md'),(Join-Path $root 'BODY_PHYSICS_3_0_3.md'),(Join-Path $root 'SIMPLE_MASS_3_0_3.md'),
    (Join-Path $root 'SUPER_SINGLE_3_0_3.md'),(Join-Path $root 'REVIEW_FIXES_3_0_4.txt'),
    (Join-Path $root 'BODY_CONTACT_FRAME_3_0_5.txt'),(Join-Path $root 'TENDER_READINESS_3_0_6.txt'),(Join-Path $root 'SINGLE_MESH_3_0_7.txt'),(Join-Path $root 'TENDER_TIMING_3_0_7_1.txt'),(Join-Path $root 'REVIEW_REPAIRS_3_0_7_2.txt'),(Join-Path $root 'OWNERSHIP_STORAGE_MP_3_0_7_3.txt'),(Join-Path $root 'CANDIDATE_3_0_7_4.txt'),(Join-Path $root 'CANDIDATE_3_0_7_5.txt'),(Join-Path $root 'CANDIDATE_3_0_7_6.txt'),(Join-Path $root 'CANDIDATE_3_0_7_7.txt'),(Join-Path $root 'CANDIDATE_3_0_7_8.txt'),(Join-Path $root 'CANDIDATE_3_0_7_9.txt'),(Join-Path $root 'CANDIDATE_3_0_9_7.txt'),(Join-Path $root 'CANDIDATE_3_0_9_8.txt'),(Join-Path $root 'CANDIDATE_3_0_9_9.txt'),(Join-Path $root 'CANDIDATE_3_0_9_6.txt'),(Join-Path $root 'CANDIDATE_3_0_9_5.txt'),(Join-Path $root 'CANDIDATE_3_0_9_4.txt'),(Join-Path $root 'CANDIDATE_3_0_9_3.txt'),(Join-Path $root 'CANDIDATE_3_0_9_2.txt'),(Join-Path $root 'CANDIDATE_3_0_9_1.txt'),(Join-Path $root 'CANDIDATE_3_0_9_0.txt'),(Join-Path $root 'CANDIDATE_3_0_8_9.txt'),(Join-Path $root 'CANDIDATE_3_0_8_8.txt'),(Join-Path $root 'CANDIDATE_3_0_8_7.txt'),(Join-Path $root 'CANDIDATE_3_0_8_6.txt'),(Join-Path $root 'CANDIDATE_3_0_8_5.txt'),(Join-Path $root 'CANDIDATE_3_0_8_4.txt'),(Join-Path $root 'CANDIDATE_3_0_8_3.txt'),(Join-Path $root 'CANDIDATE_3_0_8_2.txt'),(Join-Path $root 'CANDIDATE_3_0_8_1.txt'),(Join-Path $root 'CANDIDATE_3_0_8_0.txt') -Destination $mod
foreach($name in @('README.txt','CHANGELOG.txt')){
    $path=Join-Path $mod $name
    $baseline=Get-Content -LiteralPath $path -Raw
    $header=@"
REARRANGED S282 B99 FORK $version — 24 November 2026
3.0.9.9 reads its asset files read-only, so another program reading them cannot break a conversion.
Read CANDIDATE_3_0_9_9.txt.
3.0.9.8 seats saved tenders on load when only one side of the coupling holds the chain.
Read CANDIDATE_3_0_9_8.txt.
3.0.9.7 moves the visible gear-light bulb with the cab, and keeps its housing on the Super Single.
Read CANDIDATE_3_0_9_7.txt.
3.0.9.4 stops a per-frame 2-2-2 error that led to an out-of-memory crash.
Read CANDIDATE_3_0_9_4.txt.
3.0.9.3 rebuilds the 2-2-2's running gear, reverser, carrying wheels and suspension.
Read CANDIDATE_3_0_9_3.txt.
3.0.9.2 refits lead wheels, cylinders and drivers on a dozen arrangements.
Read CANDIDATE_3_0_9_2.txt.
3.0.9.1 fixes the structural test's 4-4-2/4-4-4 rod check. Read CANDIDATE_3_0_9_1.txt.
3.0.9.0 repairs the steam simulation: equal engines on the simple articulateds,
live weight after a body change, and cylinders always sized from their casings
(the cylinder-capacity checkbox is removed). Read CANDIDATE_3_0_9_0.txt.
3.0.8.9 stretches long boilers across nine measured strips and refits the
lead trucks, cylinders and steps on a dozen arrangements. Read CANDIDATE_3_0_8_9.txt.
3.0.8.8 stretches long boilers in four slices clear of the handrails and
refits a dozen arrangements' axles, cabs and cylinders. Read CANDIDATE_3_0_8_8.txt.
3.0.8.7 adds the 4-6-2 Alternate, 0-6-6-0 and 6-8-6 Easy Rider, restores
the high-speed 2-8-x and removes the guide-plate option. Read CANDIDATE_3_0_8_7.txt.
3.0.8.6 updates the Mogul, Prairie, Hudson, 4-14-4, Great Northern,
Atlantic, Reading and Super Single. Read CANDIDATE_3_0_8_6.txt.
3.0.8.5 puts the 4-6-2 / Scotch Glider / 4-6-4 cylinders back at the stock
position and adds an option to hide the crosshead guide's rear plate.
Read CANDIDATE_3_0_8_5.txt.
3.0.8.4 lets the structural test accept the stock-body 2-10-10-2 frame.
Read CANDIDATE_3_0_8_4.txt.
3.0.8.3 shows why a body change was refused on the radio and logs what
each tender check measured. Read CANDIDATE_3_0_8_3.txt.
3.0.8.2 hides the high-speed 2-8-x on the radio, keeps the boiler seam
rigid at every body length and lets the 2-10-10-2 apply without a body
change. Read CANDIDATE_3_0_8_2.txt.
3.0.8.1 is the small-driver ledger pass: bigger drivers and new cab/cylinder
placement on a dozen arrangements. Read CANDIDATE_3_0_8_1.txt.
3.0.8.0 stops moved coupler chains blocking saves and adds the fleet
repair sessions' latest layout changes. Read CANDIDATE_3_0_8_0.txt.
3.0.7.9 fixes the 3.0.7.8 structural failures (steam pipes on the set-back
4-10-x and 4-8-2 Express; long tender moves on gentle curves). Read
CANDIDATE_3_0_7_9.txt, then CANDIDATE_3_0_7_8.txt.
3.0.7.7 seats saved tenders at the new body length on load and stops far-
from-origin body conversions being refused. Read CANDIDATE_3_0_7_7.txt.
3.0.7.6 applies the fleet appearance rules (drivers clear of the cab, trailing
trucks 40 cm behind the drivers, no lead truck behind the cylinders). Read
CANDIDATE_3_0_7_6.txt.
3.0.7.5 corrects the structural body test for the stretched 2-4-4-4-0 and
includes arrangement appearance fixes. Read CANDIDATE_3_0_7_5.txt.
3.0.7.4 adds the recent 2.x fixes: Mountain 4-8-2 trailing axle, steam-pipe
livery finish and repainting, and Loco Ownership load safeguards. Read
CANDIDATE_3_0_7_4.txt. It otherwise matches 3.0.7.3.
3.0.7.3 repairs native storage/recall and failed-load ownership preservation,
native generated contacts and fitted gadgets, and adds protocol3 physical
profiles to the existing multiplayer bridge. Read OWNERSHIP_STORAGE_MP_3_0_7_3.txt.
3.0.7.2 addresses Astra's contact identity, curve-axle, gadget binding, oilcup
failure cleanup, OBJ parsing and diagnostic lifecycle findings. Read
REVIEW_REPAIRS_3_0_7_2.txt for exact scope and gameplay limitations.
3.0.7.1 removes the scheduler handoff between body-test readiness and conversion.
Read TENDER_TIMING_3_0_7_1.txt. The normal two-locomotive test remains unchanged.
3.0.7 repairs the unreadable native fitting meshes blocking Super Single
conversion. Read SINGLE_MESH_3_0_7.txt.
3.0.6 repairs structural-test tender readiness sequencing and adds measured
refusal details. Read TENDER_READINESS_3_0_6.txt. Run the normal full test with
two newly spawned S282 locomotives, each with a tender, close together.
3.0.5 repairs body contact conversion when the separate native interior pose
differs slightly from the locomotive root. Read BODY_CONTACT_FRAME_3_0_5.txt.
It retains the 3.0.4 repairs to automatic cylinder reapply, unknown save-payload preservation,
crosshead mesh ownership and version display, and excludes inactive B98 hooks.
Read REVIEW_FIXES_3_0_4.txt for the repair scope and testing limits.
Rearward fleet body-length and stock-based component mass prototype. Manual
single-player selections use the approved 51-arrangement map; 2-8-2 is stock.
Body recipes preserve arrangement running gear; Super Single integrates its
authored wheels/motion and moved carrying axles. Cab/firebox and rear
coupling follow body length. Convert with the tender attached and its rear clear.
Saved dimensions restore before native connections and boiler capacity before
native water/pressure restoration. Legacy saves retain prior physics until
deliberately converted. No DV testing has been performed.
Requires DV Car Changer 1.5.4 alongside Loco Mesh Splitter. Oilcups are always
enabled: one per driven bearing and crosshead on each side, including the powered
tender. Read BODY_LENGTH_TEST_3_0_3.txt for scope and validation limits.

The following is the retained 2.1.1 baseline reference/history:

"@
    Set-Content -LiteralPath $path -Value ($header+$baseline) -Encoding utf8
}
$changed=@('RearrangedS282/RearrangedS282.dll','RearrangedS282/RearrangedS282.Multiplayer.dll',
    'RearrangedS282/Info.json','RearrangedS282/README.txt','RearrangedS282/CHANGELOG.txt')
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead($seed)
$unchanged=0
try{
    foreach($entry in $archive.Entries){
        if(-not $entry.Name -or $entry.FullName.Replace('\','/') -in $changed){continue}
        $stream=$entry.Open(); $sha=[Security.Cryptography.SHA256]::Create()
        try{$expected=[BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}
        finally{$sha.Dispose();$stream.Dispose()}
        if((Get-FileHash -LiteralPath (Join-Path $stage $entry.FullName)).Hash -ne $expected){
            throw "Protected seed member changed: $($entry.FullName)"
        }
        $unchanged++
    }
}finally{$archive.Dispose()}
if(Get-ChildItem -LiteralPath $mod -Recurse -File | Where-Object Name -in @('Settings.xml','MultiplayerAPI.dll','CarChanger.Common.dll','CarChanger.Game.dll')){
    throw 'Private settings or build-only multiplayer API in package'
}
$release=[IO.Path]::GetFullPath($PackageDirectory)
New-Item -ItemType Directory -Force -Path $release | Out-Null
$zip=Join-Path $release "REARRANGED S282 B99 FORK $version.zip"
if(Test-Path -LiteralPath $zip){throw 'Development ZIP already exists; inspect before replacing'}
# Windows PowerShell 5.1's Compress-Archive writes backslash entry names, which
# Install.BodyLength.ps1 refuses. Write standard forward-slash names explicitly.
Add-Type -AssemblyName System.IO.Compression
$stream=[IO.File]::Open($zip,[IO.FileMode]::CreateNew)
try{
    $writer=New-Object IO.Compression.ZipArchive($stream,[IO.Compression.ZipArchiveMode]::Create)
    try{
        foreach($file in @(Get-ChildItem -LiteralPath $mod -Recurse -File|Sort-Object FullName)){
            $entryName='RearrangedS282/'+$file.FullName.Substring($mod.Length+1).Replace('\','/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($writer,$file.FullName,$entryName,[IO.Compression.CompressionLevel]::Optimal)
        }
    }finally{$writer.Dispose()}
}finally{$stream.Dispose()}
$check=[IO.Compression.ZipFile]::OpenRead($zip)
try{
    if(@($check.Entries|Where-Object {$_.FullName.Contains('\') -or -not $_.FullName.StartsWith('RearrangedS282/')}).Count){throw 'Non-standard ZIP entry names'}
    if($check.Entries.Count -ne @(Get-ChildItem -LiteralPath $mod -Recurse -File).Count){throw 'ZIP inventory differs from staging'}
}finally{$check.Dispose()}
$hash=(Get-FileHash -LiteralPath $zip).Hash
$desktopZip=$null
if($DesktopDirectory){
    New-Item -ItemType Directory -Force -Path $DesktopDirectory | Out-Null
    $desktopZip=Join-Path $DesktopDirectory (Split-Path -Leaf $zip)
    Copy-Item -LiteralPath $zip -Destination $desktopZip
    Copy-Item -LiteralPath (Join-Path $root 'BODY_LENGTH_TEST_3_0_3.txt') -Destination $DesktopDirectory
    if((Get-FileHash -LiteralPath $desktopZip).Hash -ne $hash){throw 'Desktop ZIP differs'}
}
$snapshot=Join-Path $out 'source-snapshot'
New-Item -ItemType Directory -Force -Path $snapshot | Out-Null
$sources=@(Get-ChildItem -LiteralPath (Join-Path $root 'RearrangedS282'),(Join-Path $root 'RearrangedS282.Multiplayer') -Recurse -File |
    Where-Object {$_.Extension -in @('.cs','.csproj','.json') -and $_.FullName -notmatch '\\(obj|bin)\\'})
$sourceHashes=@(foreach($sourceFile in $sources){
    $relative=$sourceFile.FullName.Substring($root.Length+1)
    $target=Join-Path $snapshot $relative
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target) | Out-Null
    Copy-Item -LiteralPath $sourceFile.FullName -Destination $target
    [ordered]@{path=$relative;sha256=(Get-FileHash -LiteralPath $target).Hash}
})
foreach($name in @('Info.json','Build.BodyLength.ps1','Validate.BodyLength.ps1','BODY_LENGTH_0_3_0.md','BODY_LENGTH_PHYSICAL_0_3_0.md','BODY_LENGTH_RESTORE_0_3_0.md','BODY_LENGTH_RECIPES_0_3_0.md','BODY_LENGTH_RELOCATION_0_3_0.md','BODY_LENGTH_REAR_3_0_1.md','BODY_POLISH_3_0_2.md','BODY_PHYSICS_FLEET_PLAN.md','BODY_PHYSICS_3_0_3.md','BODY_LENGTH_TEST_3_0_3.txt','Validate.BodyRestore.ps1','Validate.BodyRecipes.ps1')){
    Copy-Item -LiteralPath (Join-Path $root $name) -Destination $snapshot
}
$fixtureSnapshot=Join-Path $snapshot 'evidence/body-length-tests'
New-Item -ItemType Directory -Force -Path $fixtureSnapshot | Out-Null
Get-ChildItem -LiteralPath (Join-Path $root 'evidence/body-length-tests') -File -Filter '*.cs' | Copy-Item -Destination $fixtureSnapshot
Get-ChildItem -LiteralPath (Join-Path $root 'evidence/body-length-tests') -File -Filter '*.py' | Copy-Item -Destination $fixtureSnapshot
Copy-Item -LiteralPath (Join-Path $root 'Validate.BodyDimensions.ps1') -Destination $snapshot
$installedAfter=InstalledHashes
if(($installedBefore | ConvertTo-Json -Compress) -ne ($installedAfter | ConvertTo-Json -Compress)){
    throw 'Installed mod changed during the offline build'
}
$receipt=[ordered]@{
    version=$version;branch=(& git -C $root branch --show-current);head=(& git -C $root rev-parse HEAD)
    inheritedDirtyBaseline=(Join-Path $root 'build/body-length-0.3.0/baseline/working-tree.txt');sourceSnapshot=$snapshot;sourceHashes=$sourceHashes
    buildLog=$log;reusedCompiledCandidate=$CompiledCandidate;liveBodyResizingActive=$true;status='3.0.9.9 candidate; validation recorded separately'
    superSingleBundleSHA256=$assetReport.bundleSha256
    coreSHA256=(Get-FileHash -LiteralPath (Join-Path $candidate 'RearrangedS282.dll')).Hash
    bridgeSHA256=(Get-FileHash -LiteralPath (Join-Path $candidate 'RearrangedS282.Multiplayer.dll')).Hash
    nativeAssemblies=@(Get-FileHash -LiteralPath (Join-Path $GamePath 'DerailValley_Data/Managed/Assembly-CSharp.dll'),
        (Join-Path $GamePath 'Mods/LocoMeshSplitter/LocoMeshSplitter.dll') | Select-Object Path,Hash)
    zip=$zip;desktop=$desktopZip;zipSHA256=$hash
    packageFiles=@(Get-ChildItem -LiteralPath $mod -Recurse -File).Count;unchangedSeedMembers=$unchanged
    installed=$false;installedFilesVerifiedUnchanged=$installedAfter.Count;gameLaunched=$false;published=$false
    validation='Targeted candidate checks are recorded in validation-receipt.json. Earlier pilot, geometry and physics checks retain their original source/DLL provenance; they are not fresh candidate runs or gameplay acceptance.'
}
$receipt | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $out 'build-receipt.json') -Encoding utf8
$receipt | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $release 'build-receipt.json') -Encoding utf8
Set-Content -LiteralPath (Join-Path $release 'CHECKSUMS.txt') -Value ($hash+'  '+(Split-Path -Leaf $zip)) -Encoding ascii
Write-Output "Packaged $zip ($hash); no installation; candidate validation recorded separately."
