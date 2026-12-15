param(
    [Parameter(Mandatory)][string]$PreviousZip,
    [Parameter(Mandatory)][string]$Bin,
    [Parameter(Mandatory)][string]$OutZip,
    [string[]]$ChangelogLine = @()
)
# Repackages an iteration build on the same version: the previous package with
# both DLLs replaced from $Bin and optional CHANGELOG lines added.
#
# Unity Mod Manager names its pre-processed copy RearrangedS282.dll.<n>.cache,
# where n hashes the DLL's last-write time, the mod version and the UMM version.
# On the same version, a DLL that keeps an earlier package's timestamp reuses
# the old cache and the game runs the old code. Each DLL entry therefore takes
# its build file's own time, and the package is refused unless that time is
# later than the previous package's.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$dlls = 'RearrangedS282.dll', 'RearrangedS282.Multiplayer.dll'
$previous = [IO.Path]::GetFullPath($PreviousZip)
$out = [IO.Path]::GetFullPath($OutZip)
if ($previous -eq $out) { throw 'Write the new package to a new build folder.' }
foreach ($dll in $dlls) { if (-not (Test-Path -LiteralPath (Join-Path $Bin $dll) -PathType Leaf)) { throw "Missing build output: $dll" } }
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $out) | Out-Null
$tmp = "$out.tmp"
if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp }
$src = [IO.Compression.ZipFile]::OpenRead($previous)
$dst = [IO.Compression.ZipFile]::Open($tmp, 'Create')
$replaced = @{}
try {
    foreach ($entry in $src.Entries) {
        $name = $entry.FullName
        $dll = $dlls | Where-Object { $name -eq "RearrangedS282/$_" }
        if ($dll) {
            $file = Get-Item -LiteralPath (Join-Path $Bin $dll)
            # ZIP times have 2 s resolution; compare at that grain.
            if ($file.LastWriteTime -le $entry.LastWriteTime.LocalDateTime.AddSeconds(2)) {
                throw "$dll is not newer than the previous package's ($($entry.LastWriteTime)); UMM would keep its old cache."
            }
            $new = $dst.CreateEntry($name, 'Optimal')
            $new.LastWriteTime = $file.LastWriteTime
            $w = $new.Open(); try { $r = $file.OpenRead(); try { $r.CopyTo($w) } finally { $r.Dispose() } } finally { $w.Dispose() }
            $replaced[$dll] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            continue
        }
        $new = $dst.CreateEntry($name, 'Optimal')
        $new.LastWriteTime = $entry.LastWriteTime
        if ($name.EndsWith('/')) { continue }
        $r = $entry.Open()
        try {
            if ($name -eq 'RearrangedS282/CHANGELOG.txt' -and $ChangelogLine.Count) {
                $text = (New-Object IO.StreamReader($r)).ReadToEnd()
                $lines = [Collections.Generic.List[string]]($text -split "`r?`n")
                $at = $lines.IndexOf('') + 1   # after the version and date header
                if ($at -le 0) { throw 'CHANGELOG has no header.' }
                $lines.InsertRange($at, [string[]]($ChangelogLine | ForEach-Object { "- $_" }))
                $new.LastWriteTime = [DateTimeOffset]::Now
                $w = New-Object IO.StreamWriter($new.Open(), (New-Object Text.UTF8Encoding($false)))
                try { $w.Write(($lines -join "`r`n")) } finally { $w.Dispose() }
            } else {
                $w = $new.Open(); try { $r.CopyTo($w) } finally { $w.Dispose() }
            }
        } finally { $r.Dispose() }
    }
} finally { $src.Dispose(); $dst.Dispose() }
if ($replaced.Count -ne $dlls.Count) { Remove-Item -LiteralPath $tmp; throw 'The previous package lacks a runtime DLL.' }
Move-Item -LiteralPath $tmp -Destination $out -Force
$check = [IO.Compression.ZipFile]::OpenRead($out)
try {
    foreach ($dll in $dlls) {
        $e = $check.GetEntry("RearrangedS282/$dll"); $s = $e.Open()
        try { $h = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($s)).Replace('-', '') } finally { $s.Dispose() }
        if ($h -ne $replaced[$dll]) { throw "Packaged $dll differs from the build." }
    }
} finally { $check.Dispose() }
[pscustomobject]@{
    zip = $out
    zipSHA256 = (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash
    coreSHA256 = $replaced['RearrangedS282.dll']
    bridgeSHA256 = $replaced['RearrangedS282.Multiplayer.dll']
}
