param(
    [string]$BuildDirectory=(Join-Path $PSScriptRoot 'build/repair-3.0.7.3/final-package'),
    [string]$ValidationReceipt=(Join-Path $PSScriptRoot 'release/3.0.7.3-indev/native-lifecycle/validation-receipt.json'),
    [string]$ExpectedVersion='3.0.7.3-indev',
    [string]$BackupDirectory=(Join-Path $PSScriptRoot 'build/repair-3.0.7.3/install-backups')
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$build=[IO.Path]::GetFullPath($BuildDirectory)
$modRoot='B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282'
$backupRoot=Join-Path ([IO.Path]::GetFullPath($BackupDirectory)) ('RearrangedS282 before '+$ExpectedVersion+' '+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))
$backup=Join-Path $backupRoot 'RearrangedS282'
$receipt=Get-Content -LiteralPath (Join-Path $build 'build-receipt.json') -Raw|ConvertFrom-Json
$version=$ExpectedVersion
function AssertGameClosed {
    if(@(Get-Process -ErrorAction SilentlyContinue|Where-Object {$_.ProcessName -match '^Derail.?Valley(?:64)?$'}).Count){throw 'Close Derail Valley before installation'}
}
AssertGameClosed
if($receipt.version -ne $version){throw 'Unexpected development package'}
foreach($zip in @($receipt.zip,$receipt.desktop)){
    if((Get-FileHash -LiteralPath $zip).Hash -ne $receipt.zipSHA256){throw 'Development archive changed'}
}
$validation=Get-Content -LiteralPath $ValidationReceipt -Raw|ConvertFrom-Json
if(-not $validation.passed -or $validation.version -ne $version -or
   $validation.coreSHA256 -ne $receipt.coreSHA256 -or $validation.bridgeSHA256 -ne $receipt.bridgeSHA256 -or
   $validation.zipSHA256 -ne $receipt.zipSHA256){throw 'Candidate validation receipt mismatch'}
# Preserve the current installation, including legitimate settings/diagnostics
# changes since the offline package was built.
$baseline=@(Get-ChildItem -LiteralPath $modRoot -Recurse -File|Get-FileHash|Sort-Object Path|Select-Object Path,Hash)
if(Test-Path -LiteralPath $backupRoot){throw 'Use a fresh backup destination'}
New-Item -ItemType Directory -Path $backupRoot|Out-Null
Copy-Item -LiteralPath $modRoot -Destination $backup -Recurse
$filesBefore=@(foreach($file in $baseline){
    $relative=$file.Path.Substring($modRoot.Length+1)
    if((Get-FileHash -LiteralPath (Join-Path $backup $relative)).Hash -ne $file.Hash){throw "Backup mismatch: $relative"}
    [pscustomobject]@{path=$relative;sha256=$file.Hash}
})
if(@(Get-ChildItem -LiteralPath $backup -Recurse -File).Count -ne $filesBefore.Count){throw 'Backup inventory mismatch'}
$saved=[pscustomobject]@{verified=$true;source=$modRoot;version=(Get-Content -LiteralPath (Join-Path $modRoot 'Info.json') -Raw|ConvertFrom-Json).Version;files=$filesBefore}
$saved|ConvertTo-Json -Depth 5|Set-Content -LiteralPath (Join-Path $backupRoot 'backup-receipt.json') -Encoding utf8
$stage=Join-Path $build ('install-stage-'+[Guid]::NewGuid().ToString('N'))
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::OpenRead($receipt.zip)
try{
    foreach($entry in $archive.Entries){
        if(-not $entry.FullName.StartsWith('RearrangedS282/') -or $entry.FullName -match '\\|(^|/)\.\.(/|$)|:'){throw 'Unsafe archive member'}
    }
}finally{$archive.Dispose()}
Expand-Archive -LiteralPath $receipt.zip -DestinationPath $stage
$source=Join-Path $stage 'RearrangedS282'
$files=@(Get-ChildItem -LiteralPath $source -Recurse -File|ForEach-Object {
    [pscustomobject]@{path=$_.FullName.Substring($source.Length+1);sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}
})
if($files.Count -ne $receipt.packageFiles -or $files.path -contains 'Settings.xml'){throw 'Package inventory mismatch'}
foreach($entry in @(@('RearrangedS282.dll',$receipt.coreSHA256),@('RearrangedS282.Multiplayer.dll',$receipt.bridgeSHA256))){
    if((Get-FileHash -LiteralPath (Join-Path $source $entry[0])).Hash -ne $entry[1]){throw 'Archive DLL differs from candidate'}
}
if((Get-Content -LiteralPath (Join-Path $source 'Info.json') -Raw|ConvertFrom-Json).Version -ne $version){throw 'Staged metadata mismatch'}
$old=@{};foreach($file in $saved.files){$old[$file.path]=$file.sha256}
$packaged=@($files.path);$new=@($files|Where-Object {-not $old.ContainsKey($_.path)})
AssertGameClosed
foreach($file in $baseline){if((Get-FileHash -LiteralPath $file.Path).Hash -ne $file.Hash){throw "Installed baseline changed during backup: $($file.Path)"}}
if(@(Get-ChildItem -LiteralPath $modRoot -Recurse -File).Count -ne $baseline.Count){throw 'Installed inventory changed during backup'}
try{
    foreach($file in $files){
        $target=Join-Path $modRoot $file.path
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target)|Out-Null
        Copy-Item -LiteralPath (Join-Path $source $file.path) -Destination $target -Force
    }
    foreach($file in $files){
        if((Get-FileHash -LiteralPath (Join-Path $modRoot $file.path)).Hash -ne $file.sha256){throw "Installed mismatch: $($file.path)"}
    }
    foreach($file in $saved.files|Where-Object {$_.path -notin $packaged}){
        if((Get-FileHash -LiteralPath (Join-Path $modRoot $file.path)).Hash -ne $file.sha256){throw "Unrelated file changed: $($file.path)"}
    }
    if(@(Get-ChildItem -LiteralPath $modRoot -Recurse -File).Count -ne $saved.files.Count+$new.Count){throw 'Installed inventory mismatch'}
}catch{
    foreach($file in $files){
        $target=Join-Path $modRoot $file.path
        if($old.ContainsKey($file.path)){Copy-Item -LiteralPath (Join-Path $backup $file.path) -Destination $target -Force}
        elseif(Test-Path -LiteralPath $target -PathType Leaf){Remove-Item -LiteralPath $target -Force}
    }
    throw
}
$installed=[ordered]@{
    installed=$true;version=$version;timeUtc=[DateTime]::UtcNow.ToString('o');modRoot=$modRoot
    backup=$backup;backupFilesVerified=$saved.files.Count;zip=$receipt.zip;zipSHA256=$receipt.zipSHA256
    coreSHA256=$receipt.coreSHA256;bridgeSHA256=$receipt.bridgeSHA256;packageFilesVerified=$files.Count
    settingsPreserved=$true;unrelatedFilesPreserved=$true;files=$files;gameLaunched=$false
    gameplayAcceptance='Awaiting James';published=$false
}
foreach($directory in @($build,(Split-Path -Parent $receipt.zip),(Split-Path -Parent $receipt.desktop))){
    $installed|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $directory 'install-receipt.json') -Encoding utf8
}
[pscustomobject]$installed|Select-Object installed,version,backup,backupFilesVerified,packageFilesVerified,settingsPreserved,coreSHA256|ConvertTo-Json
