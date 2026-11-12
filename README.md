**Current 0.3.0-indev:** The -1 m 4-4-0 / 2-6-0 reservoir clashes are resolved in
targeted offline checks. Read the [relocation report](BODY_LENGTH_RELOCATION_0_3_0.md)
for the six-case build, evidence and limits. No installation or DV testing.

# 0.3.0-indev measured body-length prototype

Current branch: `0.3.0-dev`. Six manual single-player layouts now use measured
short, stock and extended bodies. See [implementation/evidence](BODY_LENGTH_RECIPES_0_3_0.md)
and [current handover](CURRENT_HANDOVER.md). Both chains and hoses must be detached
to change length. No installation or DV testing; unique recall and multiplayer
physical resizing are unsupported. The following stable-release material is
retained history.

# REARRANGED S282 B99 FORK 2.1

The first stable release is **2.1**, with UMM/runtime version **2.1.0**. It includes all implemented features and fixes from the original mod and B99 continuation: 51 arrangements, 45 optional powered-tender choices, native articulated engines and independent drive, oiling, owned/restored S282 support, native-compatible oil saves, multiplayer radio/host permissions, restored linkages and the final Franklin pin correction. The manifest, compiled metadata and UMM panel display **REARRANGED S282 B99 FORK 2.1**.

The UMM-ready archive is [REARRANGED S282 B99 FORK 2.1.zip](<release/2.1-stable/REARRANGED S282 B99 FORK 2.1.zip>). Read the [player guide](release-copy/2.1/README.txt), [all 51 arrangements](release-copy/2.1/ARRANGEMENTS.txt), [options](release-copy/2.1/UMM_OPTIONS.md), [cumulative changelog](release-copy/2.1/CHANGELOG.txt) and [credits](release-copy/2.1/CREDITS.txt). Plain-text [Nexus copy](release-copy/2.1/NEXUS_DESCRIPTION.txt) is ready. Packaging does not install or publish the mod.

The stable core retains the validated pin-repair candidate's compiled methods except for its UMM title string; metadata is aligned to 2.1.0. The package passed 80 checks. Scoped offline evidence and the latest James-owned game acceptance are distinguished in [STABLE_2_1_RELEASE.md](STABLE_2_1_RELEASE.md). The older prepared `S282 REARRANGED B99 FORK 2.1.zip` is preserved and superseded by this archive. Current installation status is in the [handover](CURRENT_HANDOVER.md).

The following development notes retain the history leading to 2.1.

The earlier 2.0.9.1-beta corrected independent-slip startup and RPM binding. [Drivetrain investigation](BUGS_2026_10_31.md) · [Multiplayer startup investigation](MULTIPLAYER_STARTUP_REPORT_2026_10_31.md)

This separate `codex/s282-multiplayer` branch uses the complete **2.0.8-slip-test** source (checkpoint `31389e811d0b99fb68b238174fd59b9264f389ef`), including experimental independent wheelslip. It replaces the earlier multiplayer alpha baseline and carries its later fixes and expanded catalogue.

Every player uses their own Wheel Rearranger radio. The host validates changes and shares the layout and relevant settings. Host UMM controls allow all guests or block individuals for the session. Locked guests still see updates. The native multiplayer mod owns transport, train movement and port replication; independent traction runs on the host and guest presentation follows native outputs.

Multiplayer is optional. Absent/inactive Multiplayer and its internal single-player mode retain normal single-player controls with no multiplayer status or permission UI. Online peers need the same complete S282 package and **DV Multiplayer 0.1.16.0-beta**. LocoMeshSplitter remains required. Leave Realistic Firing off.

The source review covers the Stage 3 core and optional bridge. Current corrected-beta tester copy is under [release-copy/2.0.9.9-beta](release-copy/2.0.9.9-beta/README.txt), including the [changelog since 2.0.9.3-beta](release-copy/2.0.9.9-beta/CHANGELOG.txt). Earlier Nexus copy under2.0.9.8-beta is historical. Package hashes and preparation status are recorded in the handover.

See [current handover](CURRENT_HANDOVER.md) and [optional tester checklist](MULTIPLAYER_TESTING.txt). Code and native fixtures do not establish live multiplayer acceptance. Powered-tender independent slip, actual peer audio/visual/driving behavior and live save/reconnect tests remain outside local validation.

The retained base's gameplay reference follows; its version-specific paragraphs describe earlier changes.

Turn the S282 into a small Mogul, a large-wheeled Pacific, a long rigid freight engine or an articulated Mallet. This is JimTaplin's B99 continuation of SatiricRug's Rearranged S282, continued with the original author's permission.

The development catalogue has **51 selectable arrangements**. The original layouts are retained alongside the Prairie, larger Mallets and triplexes. The **2-4-4-4-0** puts three two-axle driver groups under the locomotive, with an ordinary unpowered tender.

The **4-6-2 Scotch Glider** is an express Pacific with enlarged drivers. The **4-6-6-4 Little Boy** has two three-axle powered engines and an ordinary unpowered tender. Both new random-spawn options are off by default; their new geometry still needs James's gameplay testing.

The **4-8-2 Express** uses the existing large-driver express running gear with a four-wheel leading truck. The original Mountain remains available. Its random-spawn option is off by default, and it supports the optional powered tender.

Version 2.0.7-beta restores the complete mesh-exporter package, corrects articulated oilcup mounts and lid bindings, and adds the four missing bearing cups on the 2-10-10-2. The Erie tender's rear supports use the native tender LODs, and its sounds and particles clean up correctly when changing arrangements. Existing saved cup levels and lid states keep their original slots.

Optional automatic oilcup filling and lid closing is available in UMM, off by default. This update retains the earlier quartering, rod alignment, Express oilcup and mechanical lubricator fixes. It adds no arrangements or driving-physics changes.

## What the mod does

- Changes the S282's drivers, carrying wheels and running gear to suit the selected arrangement.
- Uses DV's native bogies and articulation constraints for the articulated layouts.
- Gives modified arrangements different starting pull and adhesion characteristics through driver size, driven weight and cylinder sizing. The stock 2-8-2 keeps its original physics when its powered-tender option is off.
- Adds matching cylinder casings, rods, guides and steam pipes, using the original locomotive and mod assets wherever possible.
- Supports B99 oilcups and refill points, with optional oiling cups on the driven big ends.
- Provides sounds and effects for the additional engines, including the Erie's tender exhaust, cylinder-cock steam, drips and driving-gear clanks.
- Adds optional curve drag and flange squeal for longer rigid wheelbases.
- Remembers manually selected arrangements with each locomotive and can give newly spawned S282s random arrangements from your chosen list.
- Retains explosion materials and compatibility handling for Cruzer's Delta trailing trucks.

## Powered tenders

You can use the Erie powered tender with **45 compatible arrangements**, including Scotch Glider and other rigid locomotives. Open the powered-tender section in UMM and tick the arrangements you want. Erie is the only one enabled by default, and you can untick it to use its locomotive with an ordinary tender. Little Boy uses its ordinary unpowered tender.

For a locomotive already in the world, stop, close the regulator, highlight it with Wheel Rearranger and press **REAPPLY CURRENT ARRANGEMENT** in UMM. The checkboxes also apply when locomotives spawn or their arrangements are restored on loading. They do not change every loaded locomotive immediately.

The powered tender adds pull and draws steam from the same S282 boiler. It needs a regular S282 tender coupled behind the locomotive. Other tender types are not supported. The three-engine locomotive triplexes already use all three engine simulations; the unpowered 4-0-4 and unfinished giant 2-2-2 are also excluded.

## Included arrangements

| Family | Arrangements |
|---|---|
| Four driving wheels | 4-4-0 American, 4-4-2 Atlantic, 4-4-4 Reading, 2-4-0 |
| Six driving wheels | 4-6-0 Ten-wheeler, 4-6-2 Pacific, 4-6-2 Scotch Glider, 4-6-4 Hudson, 2-6-0 Mogul, 2-6-2 Prairie |
| Eight driving wheels | 0-8-0, 0-8-2, 0-8-4, 2-8-0, 2-8-2, 2-8-4, 4-8-0, 4-8-2, 4-8-4, plus high-speed 2-8-0, 2-8-2 and 2-8-4 variants and the 4-8-2 Express |
| Ten driving wheels | 0-10-0, 0-10-2, 0-10-4, 2-10-0, 2-10-2, 2-10-4, 4-10-0, 4-10-2, 4-10-4 |
| Larger rigid layouts | 0-12-0, 2-12-0, 2-12-2, 4-12-2, 4-14-4 |
| Articulated two-engine layouts | 2-4-4-2, 4-4-4-4, 2-6-6-2 Mallet, 4-6-6-4 Little Boy, 0-8-8-0 Angus, 2-6-8-0 Great Northern, 2-6-6-0 Mallet, 2-10-10-2 Mallet |
| Triplexes | 2-2-2-2-2, 0-2-2-2-0, 2-8-8-8-2 Erie with its tender engine, 2-4-4-4-0 |
| Novelty and prototype | Unpowered 4-0-4 Drivers not found; unfinished giant-driver 2-2-2 |

## Requirements and installation

You need **Derail Valley B99 on Windows**, **Unity Mod Manager** and [**Locomotive Mesh Splitter**](https://www.nexusmods.com/derailvalley/mods/867). The mod's manager requirement is UMM 0.27.3 or newer; Mesh Splitter 1.1.9 is the tested version.

Close the game and install the ZIP through UMM. When updating, install it over your existing Rearranged S282 installation. Your saved settings are retained. Custom Car Loader is not required.

Keep the included **AssetStudio** folder. The mod uses it to prepare running-gear meshes from your installed game files; it detects your installation paths automatically.

The mod handles its own extra-engine sounds. **MultiCylinderChuffFix is optional**, not a dependency: its entry in `LoadAfter` only sets load order if it is installed.

## Choosing an arrangement

Select **Wheel Rearranger** on the comms radio, point at a stationary S282 and select it. Cycle through the list and confirm your choice. Close the regulator and let driving force and wheel slip settle before changing layouts.

UMM contains the valve-gear, trailing-truck, curve-effect, oiling and random-spawn options. Reapply the arrangement after appearance changes. If the radio selection gets stuck, use **RESET WHEEL-ARRANGER RADIO SELECTION**.

Some rigid-family valve-gear options are off by default. Hiding the gear is a visual choice and does not remove cylinder power. The Pacific, Hudson and Prairie share the polished Walschaerts option; articulated layouts prepare their own gear.

Random spawning is off by default. Enable its master switch, then tick the arrangements you want in the pool. Saved locomotive choices are kept, and an empty pool falls back to stock. The new triplex is not in the default random pool.

The accepted proportions are built in. The temporary resizing sliders and power recorder have been removed. The **structural test button** remains available for troubleshooting; it is not needed for normal play.

**Automatically fill oilcups and close their lids** is under the expanded arrangement settings. It takes effect immediately and supplies free cup oil while enabled; switch it off for manual filling and lid operation. It applies only to Rearranged S282 oiling components. The central mechanical lubricator still needs its normal oil.

## A few things to know

These are S282 conversions, rather than exact replicas of every historical locomotive named in the list. The giant 2-2-2 is still an unfinished clearance prototype with hidden rods and non-colliding added wheels. The 4-0-4 is deliberately unpowered.

The Mallet and Erie sound profiles have a different character, but **true series compound expansion is not simulated**. Powered-tender grip still uses the existing simplified model with locomotive-linked wheel speed; independent tender slipping is not implemented.

**Realistic Firing is not currently supported alongside this mod.** Please reproduce steam, power or speed problems without it before reporting them. Multiplayer and VR compatibility have not been established.

If something goes wrong, include the arrangement, mod version, whether a powered tender was enabled and what you switched from. A screenshot and `Player.log` are useful. There is no need to run the structural test unless you are helping investigate a problem.

## Credits

**Altfuture** / *Derail Valley;*\
**SatiricRug / Peter Schinske** / *the original Rearranged S282, its custom running gear and assets, and Locomotive Mesh Splitter;*\
**discorddraconequus** / *the Verde stage-specific chuff reference that informed the Mallet and Erie sound tuning;*\
**Dad's Derailroader** / *reference tooling for the B99 driver, wheel-radius and adhesion conversion approach;*\
**thomas404dk** / *detailed testing, videos, logs and bug reports;*\
**SPRINTEREX** / *the independently selectable powered-tender request;*\
**the Nexus testers and bug reporters** / *feedback and help improving the mod;*\
**Derail Valley Modding** / *the original mod template;*\
**Dummiesman** / *Runtime OBJ Importer;*\
**Radu, Perfare, aelurum and contributors** / *AssetStudio and AssetStudioMod;*\
**Milosz Krajewski and Yann Collet** / *K4os.Compression.LZ4 and LZ4;*\
**Jb Evain, Novell and contributors** / *Mono.Cecil;*\
**James Newton-King and contributors** / *Json.NET;*\
**.NET Foundation, Microsoft and contributors** / *the bundled .NET compatibility libraries;*\
**Brotli Authors / Google** / *embedded Brotli decompression;*\
**Matthaus G. Chajdas** / *embedded CSspv shader conversion;*\
**Igor Pavlov** / *the embedded public-domain LZMA SDK;*

**AND:**\
**JimTaplin** / *B99 continuation, arrangement development, physics calibration, integration, testing and releases;*\
**Claude and Codex** / *coding, investigation, geometry tooling and implementation assistance;*

## Licence and source

The original mod is by SatiricRug / Peter Schinske and is distributed under the MIT licence. Its original copyright and licence text are retained in `LICENSE`. Bundled libraries keep their own licences; the complete notices are included in `THIRD_PARTY_NOTICES.txt` and `licenses/`.

The Verde contribution is a reference for the sound-tuning technique; no Verde code, meshes or audio assets are bundled. Derailroader and MultiCylinderChuffFix are not bundled or required at runtime.

Original source: https://github.com/pjschinske/dv-rearranged-S282
Original Nexus mod: https://www.nexusmods.com/derailvalley/mods/752
B99 fork: https://github.com/james-taplin/dv-rearranged-S282

## Building the B99 fork

The runtime targets .NET Framework 4.8 against the installed B99 game and Mesh Splitter assemblies. Select Stage 3 to compile the full arrangement catalogue. The optional bridge references DV Multiplayer API 1.1. The reviewed 2.0.9.5 core, package and offline evidence are identified in the [version audit](VERSION_AUDIT_2_0_9_5.md).

For the first stable 2.1 release, `Validate.Stable21Identity.ps1` verifies candidate method identity and metadata, and `Package.Stable21.ps1` combines that core, the previously validated matching 2.1 bridge, protected assets/licences and the new cumulative player copy. The existing `Validate.MultiplayerPackage.ps1` verifies the resulting archive. The isolated local source checkpoint and hash receipts preserve provenance without changing the active branch/index. Uploading remains James's action.

The current [options guide](release-copy/2.1/UMM_OPTIONS.md) and [changelog](release-copy/2.1/CHANGELOG.txt) describe 2.1 stable. Current development work is tracked in the [handover](CURRENT_HANDOVER.md) and [to-do ledger](TODO.md).
