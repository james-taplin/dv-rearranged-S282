# Codex brief: S282 3.2.x tender/Fat Fellow fixes (2026-12-05)

Repo: B:\GitHub repo\rearranged-s282-multiplayer, branch 3.2.x-indev, HEAD f7db00e4. Installed: 3.2.0.15.
Read first: CURRENT_HANDOVER.md (top 5 entries), AGENTS.md (B:\GitHub repo\AGENTS.md).
Rules: source version stays 3.2.0; package-only 3.2.0.N (next = 3.2.0.16). Never commit .mcp.json, outputs/, build/, game DLLs. No push/publish. Install only when DerailValley.exe is not running. Report committed/packaged/installed/pushed separately.

## Build/package/install recipe
- Main: "C:/Program Files/dotnet/dotnet.exe" build RearrangedS282/RearrangedS282.csproj -c Release -p:Stage=3 -p:Version=3.2.0.N -p:InformationalVersion=3.2.0.N --no-incremental -o build/release-3.2.0.N-<tag>/main
- Bridge: same for RearrangedS282.Multiplayer/RearrangedS282.Multiplayer.csproj plus -p:MultiplayerApiPath=B:\GitHub repo\rearranged-s282-multiplayer\build\audit-20261029\mp-primary\release-metadata\MultiplayerAPI.dll, -o .../bridge
- Docs: copy release-copy/3.2.0.15 -> 3.2.0.N, sed version, prepend CHANGELOG.txt entry, README "New in" line.
- Stage: copy build/release-3.2.0.15-tender-sweep-check/stage, swap docs/README/DLLs, Info.json Version+DisplayName. Zip with python zipfile (forward slashes), CHECKSUMS.txt, Desktop copy.
- Install: Mods dir B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282. Back up Info.json+2 DLLs to install-backup-<prev>, copy, verify hashes, verify Settings.xml hash unchanged, write install-receipt.json (pattern: build/release-3.2.0.15-tender-sweep-check/install-receipt.json).
- Tender packs (1.0.2): TenderVariants/Extended/ExtendedTenderBuild.cs, Unity 2019.4.40f1 batch `TenderRadioExport.Run`, project build/tender-1.0.2/unity, env S282_TENDER_EXPORT_ROOT=build/tender-radio/input, S282_TENDER_PACKAGE_ROOT=build/tender-1.0.2/ccl. Output Mods/RearrangedS282_ShortenedTender and _ExtendedTender. Bump pack version if prefab changes.
- Validators: Validate.*.ps1 in repo root (RadioSettings, StructuralReadiness, StructuralMatrix, BodyLength, BodyRestore needs -ProductionCore <dll> -AllowOtherVersion). Known pre-existing failures: BodyTransitionChecks, ReviewRepairs, TriplexTenderIntegration.

## Open fixes from James (in-game screenshots, all unstarted)
1. Short+Venti tender: handbrake wheel and brake-release lever are in the wrong places. Expected the stock tender layout: handbrake on the front pillar, release lever low in the middle. Fix the control placement in ExtendedTenderBuild.cs (prefab export). Compare with the stock S282 tender prefab positions; don't hand-guess.
2. Short tender: stray buffer barrels float astern of the rear buffers (duplicate/unmoved buffer meshes after shortening). ExtendedTenderBuild.cs. Check which buffer meshes the shortening offset misses.
3. New tender bogies/wheels render untextured grey. They must use the materials/UVs of the active skin (stock tender bogie material). ExtendedTenderBuild.cs: assign the stock tender bogie material, or route through the CCL skin/livery material. Verify with UnityPy on the bundle.
4. CCL tender should always spawn in the same skin as its loco: radio swap, structural test and world spawns. Code: RearrangedS282/TenderReplacement.cs (SpawnCar path), BodyLengthTender.cs, WheelRearranger.TenderEngine.cs. Investigate the native skin-manager API used by stock loco+tender pairs (native-first rule) before adding a workaround. World spawns: find where the game spawns the S282 tender and apply the same.
5. Fat Fellow arrangement: move the cylinders forward to near the stock position and attach them properly to the smokebox. Drivers, cylinders and body move forward as one. Files: BodyLengthMesh.cs, BodyLengthPresentation.cs, BodyLengthPhysical.cs (box stretch fix 025524c1), BodyPhysicsProfile.cs, arrangement tables in WheelRearranger.*.cs. Run the structural test (full + articulated) afterwards.

## Open, untested in game
- 3.2.0.15 RUN TENDER SWEEP TEST button (report stage2-runtime-checks-tenders.json). Fix f7db00e4 = null-string JValue check.
- Restored Regular tender keeps the Short tender's coal (5000/10000). Accepted for now.
