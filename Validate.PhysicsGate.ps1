# 3.x release physics gate (SIM_REPAIR_LEDGER_3x_2026_11_23.md item 2).
# Run alongside the 26-suite offline release set, after a Stage 3 build
# (both suites compile production sources against the publicized DV.Simulation.dll).
# The release set's `recipes` suite already carries the native live-resource-mass case,
# and Validate.Multiplayer carries the settings/reapply policy; they are not repeated here.
param([string]$OutputDirectory=(Join-Path $PSScriptRoot 'build/offline-validation/PhysicsGate'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $OutputDirectory|Out-Null
$out=[IO.Path]::GetFullPath($OutputDirectory)
$suites=[ordered]@{
    'equal-engines' =@{Script='Validate.EqualEngines.ps1';Pattern='PASS (\d+) equal-engine checks'}
    'fleet-compound'=@{Script='Validate.FleetFeatures.ps1';Pattern='PASS (\d+) native fleet/compound checks'}
    'fleet-truck'   =@{Script='Validate.FleetFeatures.ps1';Pattern='PASS (\d+) actual truck override checks'}
}
$logs=@{};$rows=[ordered]@{};$failed=$false
foreach($name in $suites.Keys)
{
    $suite=$suites[$name];$script=$suite.Script
    if(-not $logs.ContainsKey($script))
    {
        $dir=Join-Path $out ([IO.Path]::GetFileNameWithoutExtension($script))
        $watch=[Diagnostics.Stopwatch]::StartNew()
        $text=(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot $script) -OutputDirectory $dir 2>&1|Out-String)
        $logs[$script]=@{Text=$text;Code=$LASTEXITCODE;Seconds=[int]$watch.Elapsed.TotalSeconds}
        $text|Set-Content -LiteralPath (Join-Path $out ($script+'.log')) -Encoding utf8
    }
    $log=$logs[$script];$match=[regex]::Match($log.Text,$suite.Pattern)
    $passed=$log.Code -eq 0 -and $match.Success
    $checks=if($match.Success){[int]$match.Groups[1].Value}else{0}
    $rows[$name]=[ordered]@{passed=$passed;checks=$checks;exitCode=$log.Code;seconds=$log.Seconds}
    '{0,-20} rc={1,-3} {2,4}s  "passed":{3} "checks":{4}' -f $name,$log.Code,$log.Seconds,$passed.ToString().ToLower(),$checks
    if(-not $passed){$failed=$true}
}
[ordered]@{passed=-not $failed;suites=$rows;
    head=(git -C $PSScriptRoot rev-parse HEAD);
    scope='Production CylinderCalibration (casing sizing, equal simple-articulated engines, compounds, tender) and compound circuit against the installed native ReciprocatingSteamEngine; truck override with stock and body mass. Not a live TrainCar, driving or visual acceptance.'}|
    ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding utf8
if($failed){throw 'Physics gate failed; see logs in '+$out}
