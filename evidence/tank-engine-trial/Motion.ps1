# Private geometry fixture. Keep the ID58 production source and installed mod unchanged.
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '../..')
try {
    $dir=(Resolve-Path build/tank).Path
    $source=Get-Content RearrangedS282/WheelRearranger.Adriatic.cs -Raw
    if (!$source.Contains('AdriaticMainDriverZ = 5.60f;')) {throw 'Recheck the source axle layout'}
    $source.Replace('AdriaticMainDriverZ = 5.60f;', 'AdriaticMainDriverZ = 5.25f;') | Set-Content "$dir/ShortMotion.cs"
    # BodyLengthLayout holds the pilot still. The exporter then takes the cab as datum.
    $profile=Get-Content RearrangedS282/BodyPhysicsProfile.cs -Raw
    if (!$profile.Contains('1.05f, // 58:')) {throw 'Recheck the body profile'}
    $profile.Replace('1.05f, // 58:', '.30f, // 58:') | Set-Content "$dir/ShortProfile.cs"
    '<Project><ItemGroup><Compile Remove="WheelRearranger.Adriatic.cs;BodyPhysicsProfile.cs"/><Compile Include="$(MSBuildThisFileDirectory)ShortMotion.cs;$(MSBuildThisFileDirectory)ShortProfile.cs"/></ItemGroup></Project>' | Set-Content "$dir/Motion.targets"
    & 'C:/Program Files/dotnet/dotnet.exe' build RearrangedS282/RearrangedS282.csproj -c Release -p:Stage=3 "-p:CustomAfterMicrosoftCommonTargets=$dir/Motion.targets" -o "$dir/balanced-bin" --nologo -v quiet
    if ($LASTEXITCODE) {throw 'Trial compilation failed'}
    & ./evidence/arrangement-fit/Run.ArrangementFit.ps1 -Core "$dir/balanced-bin/RearrangedS282.dll" -Mod (Resolve-Path build/adriatic/stage/RearrangedS282).Path -Label tank-balanced -CrankFrame 12
} finally {Pop-Location}
