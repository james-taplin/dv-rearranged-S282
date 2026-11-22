param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build\offline-validation\step-clearance'),
      [string]$GamePath='B:\SteamLibrary\steamapps\common\Derail Valley')
# James, 22 Nov 2026: at least 5 cm between the front cylinders and the front steps on every 0-x-x.
$ErrorActionPreference='Stop'
$OutputDirectory=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $OutputDirectory -Force|Out-Null
$result=Join-Path $OutputDirectory 'step-clearance.json'
& 'C:\Users\james\AppData\Local\Python\pythoncore-3.14-64\python.exe' -I (Join-Path $PSScriptRoot 'evidence\step-clearance-tests\step_clearance.py') --game $GamePath --output $result
if($LASTEXITCODE -ne 0){throw '0-x-x front step clearance validation failed'}
Get-Content -LiteralPath $result -Raw
