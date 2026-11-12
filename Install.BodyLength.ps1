$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$build=Join-Path $root 'build/body-length-rear-3.0.1'
$modRoot='B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282'
$backupRoot='C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 2.1.1 before 3.0.1-indev'
$backup=Join-Path $backupRoot 'RearrangedS282'
$receipt=Get-Content -LiteralPath (Join-Path $build 'build-receipt.json') -Raw|ConvertFrom-Json
function AssertGameClosed {
    if(@(Get-Process -ErrorAction SilentlyContinue|Where-Object {$_.ProcessName -match '^Derail.?Valley(?:64)?$'}).Count){throw 'Close Derail Valley before installation'}
}
AssertGameClosed
if($receipt.version -ne '3.0.1-indev' -or $receipt.zipSHA256 -ne 'B99564DBB8B43F346E1DCF5FA6624609E2160DCD19DB00DF5A773B234F49D33B'){throw 'Unexpected development package'}
foreach($zip in @($receipt.zip,$receipt.desktop)){
    if((Get-FileHash -LiteralPath $zip).Hash -ne $receipt.zipSHA256){throw 'Development archive changed'}
}
foreach($fixture in @('recipes-validation','restore-validation')){
    $result=Get-Content -LiteralPath (Join-Path $build "$fixture/validation.json") -Raw|ConvertFrom-Json
    if(-not $result.passed -or $result.productionCoreSHA256 -ne $receipt.coreSHA256){throw "Candidate not validated: $fixture"}
}
$saved=Get-Content -LiteralPath (Join-Path $backupRoot 'backup-receipt.json') -Raw|ConvertFrom-Json
if(-not $saved.verified -or $saved.version -ne '2.1.1' -or $saved.source -ne $modRoot){throw 'Unexpected backup receipt'}
if((Get-Content -LiteralPath (Join-Path $modRoot 'Info.json') -Raw|ConvertFrom-Json).Version -ne '2.1.1'){throw 'Installed version changed; reassess before overlay'}
foreach($file in $saved.files){
    foreach($base in @($backup,$modRoot)){
        if((Get-FileHash -LiteralPath (Join-Path $base $file.path)).Hash -ne $file.sha256){throw "Backup/live baseline mismatch: $($file.path)"}
    }
}
if(@(Get-ChildItem -LiteralPath $modRoot -Recurse -File).Count -ne $saved.files.Count -or
   @(Get-ChildItem -LiteralPath $backup -Recurse -File).Count -ne $saved.files.Count){throw 'Backup/live inventory changed'}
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
if((Get-Content -LiteralPath (Join-Path $source 'Info.json') -Raw|ConvertFrom-Json).Version -ne '3.0.1-indev'){throw 'Staged metadata mismatch'}
$old=@{};foreach($file in $saved.files){$old[$file.path]=$file.sha256}
$packaged=@($files.path);$new=@($files|Where-Object {-not $old.ContainsKey($_.path)})
AssertGameClosed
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
    installed=$true;version='3.0.1-indev';timeUtc=[DateTime]::UtcNow.ToString('o');modRoot=$modRoot
    backup=$backup;backupFilesVerified=$saved.files.Count;zip=$receipt.zip;zipSHA256=$receipt.zipSHA256
    coreSHA256=$receipt.coreSHA256;bridgeSHA256=$receipt.bridgeSHA256;packageFilesVerified=$files.Count
    settingsPreserved=$true;unrelatedFilesPreserved=$true;files=$files;gameLaunched=$false
    gameplayAcceptance='Awaiting James';published=$false
}
foreach($directory in @($build,(Split-Path -Parent $receipt.zip),(Split-Path -Parent $receipt.desktop))){
    $installed|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $directory 'install-receipt.json') -Encoding utf8
}
[pscustomobject]$installed|Select-Object installed,version,backup,backupFilesVerified,packageFilesVerified,settingsPreserved,coreSHA256|ConvertTo-Json
