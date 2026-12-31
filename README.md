# Rearranged S282 B99 Fork

Turn Derail Valley's S282 into a small Mogul, a giant-wheeled single, a long rigid freight engine, an articulated Mallet or a steam turbine. This is JimTaplin's B99 continuation of SatiricRug's [Rearranged S282](https://github.com/pjschinske/dv-rearranged-S282), made with the original author's permission.

**Current version: 3.4.0** for Derail Valley B99 on Windows · [Download](https://github.com/james-taplin/dv-rearranged-S282/releases/latest) · [Nexus page](https://www.nexusmods.com/derailvalley/mods/1777) · [Changelog](release-copy/3.4.0/CHANGELOG.txt)

## Requirements

- [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) 0.27.3 or later
- [Locomotive Mesh Splitter](https://www.nexusmods.com/derailvalley/mods/867)
- DV Car Changer
- Optional: Custom Car Loader for B99, which enables the included Short and Venti tenders and the two tank engines
- Optional: DV Multiplayer 0.1.16.0-beta

## Installation

1. Close the game and install the requirements above.
2. Install the release ZIP through Unity Mod Manager. To install by hand, put the `RearrangedS282` folder directly inside the game's `Mods` folder.
3. When updating, keep your existing `Settings.xml`. From 3.3.1 or earlier, also delete the old `RearrangedS282_ExtendedTender` and `RearrangedS282_ShortenedTender` folders from `Mods`, and `RearrangedS282/ccl_bundle` if there is one. The tenders are now inside the main mod.
4. Start the game, press Ctrl+F10 and check that Rearranged S282 shows version 3.4.0 and is active.

From 3.3.1, mod managers that read a mod's repository file, such as [DV Mod Manager](https://github.com/Fuggschen/DVModManager), can find updates through [repository.json](repository.json).

## Changing a locomotive

1. Stop the S282, close the regulator and let the wheels settle.
2. Couple an S282 tender behind it. Leave the tender's rear uncoupled with room to move, and keep the front of the locomotive clear.
3. Make sure the boiler has a safe water level.
4. Select **Wheel Rearranger** on the comms radio, point at the S282, choose a layout and confirm.

If a conversion is refused, the radio says why. The first conversion takes a few extra seconds while the included exporter prepares meshes from your game files. Each locomotive's layout is saved with it.

## Arrangements

There are 61 to choose from. The [full radio list](release-copy/3.4.0/ARRANGEMENTS.txt) shows which ones can take the powered tender or a third cylinder.

| Family | Arrangements |
|---|---|
| Singles | 2-2-2 Super Single, 4-2-2 Stirling Single |
| Four driving wheels | 2-4-0, 4-4-0 American, 4-4-2 Atlantic, 4-4-4 Reading |
| Six driving wheels | 2-6-0 Mogul, 2-6-2 Prairie, 2-6-4 Adriatic, 4-6-0 Ten-wheeler, 4-6-2 Pacific, 4-6-2 Scotch Glider, 4-6-2 Alternate, 4-6-4 Hudson |
| Eight driving wheels | 0-8-0, 0-8-2, 0-8-4, 2-8-0, 2-8-2, 2-8-4 (and high-speed versions of those three), 4-8-0, 4-8-2 Mountain, 4-8-2 Express, 4-8-4 Northern, 6-8-6 Easy Rider |
| Ten driving wheels | 0-10-0, 0-10-2, 0-10-4, 2-10-0, 2-10-2, 2-10-4, 4-10-0, 4-10-2, 4-10-4 |
| Twelve and fourteen driving wheels | 0-12-0, 2-12-0, 2-12-2, 4-12-2, 4-14-4 |
| Articulated, two engines | 2-4-4-2, 4-4-4-4, 0-6-6-0, 2-6-6-0, 2-6-6-2, 4-6-6-4 Little Boy, 2-6-8-0 Great Northern, 0-8-8-0 Angus, 2-8-8-2 Simple Simon, 4-8-8-4 Fat Fellow, 2-10-10-2 |
| Triplexes | 2-2-2-2-2, 0-2-2-2-0, 2-4-4-4-0, 2-8-8-8-2 Erie |
| Tank engines (single player only, need Custom Car Loader) | 2-6-4T Tank Engine, 2-8-2T Mikado Tank |
| Turbine and novelty | 6-8-6 S2 Turbine Conversion (single player only), 4-0-4 Drivers not found |

## What it does

- **Running gear:** matching cylinders, rods, guides and steam pipes, reusing the original locomotive and mod assets wherever possible.
- **Bodies:** body length, boiler capacity and weight change to suit the layout.
- **Articulated engines:** these use the game's own bogies and articulation, with extra steam engines, sounds and effects. Compound layouts feed the front engine from the rear engine's exhaust.
- **Tenders:** choose Powered, Short, Regular or Venti for each layout. 51 layouts can take the powered tender, and the Erie uses it by default.
- **Three cylinders:** 17 layouts can have a third cylinder with Gresley conjugated valve gear and a six-beat exhaust.
- **Power boost:** optional, for about 20% more pull with a smaller boiler safety margin.
- **Long wheelbases:** extra curve drag, flange squeal and derailment stress on tight curves. This can be turned off.
- **Random spawns:** new S282s can take random layouts from a pool you choose.

The settings are in Unity Mod Manager (Ctrl+F10). See the [options guide](release-copy/3.4.0/UMM_OPTIONS.txt) for all of them.

## Other mods

- **Car Changer add-ons:** most of Cruzer's Loco Tweaks and the S282 Extra Lamps are fitted to resized bodies. Replacement fireboxes and square cab windows are suspended on them.
- **S282 Model Tweaks and S060 wheel and hub kits** follow the rearranged running gear.
- **ZCouplers 2.4.2** is kept in step with body and tender changes.
- **Realistic Firing:** if an articulated conversion falls back to stock, turn off its Realistic Cylinders option and try again.

## Multiplayer

Multiplayer is optional. Everyone needs the same complete 3.4.0 package and DV Multiplayer 0.1.16.0-beta. Each player uses their own radio, the host validates changes, and the host's settings apply. The S2 Turbine Conversion, the two tank engines and tender vehicle swaps are single player only.

## Reporting a problem

Please include the mod version, the arrangement and what you switched from, the tender, any related mods, the steps to reproduce it and your `Player.log`. For multiplayer, say who was host and send the affected player's log. Reports are welcome on the [Nexus page](https://www.nexusmods.com/derailvalley/mods/1777?tab=posts).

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

**AMacro and DV Multiplayer contributors** / *the optional native multiplayer mod and public packet API (not bundled).*

## Licence and source

The original mod is by SatiricRug / Peter Schinske and is distributed under the MIT licence. Its original copyright and licence text are retained in [LICENSE](LICENSE). Bundled libraries keep their own licences; the complete notices are included in the download as `THIRD_PARTY_NOTICES.txt` ([copy here](release-copy/3.4.0/THIRD_PARTY_NOTICES.txt)) and `licenses/`.

The Verde contribution is a reference for the sound-tuning technique; no Verde code, meshes or audio assets are bundled. Derailroader and MultiCylinderChuffFix are not bundled or required at runtime.

Original source: https://github.com/pjschinske/dv-rearranged-S282  
Original Nexus mod: https://www.nexusmods.com/derailvalley/mods/752  
B99 fork: https://github.com/james-taplin/dv-rearranged-S282  
B99 fork on Nexus: https://www.nexusmods.com/derailvalley/mods/1777

## Building from source

You need the .NET SDK, Derail Valley B99, and Locomotive Mesh Splitter and DV Car Changer installed in the game's `Mods` folder. From the repository root:

```powershell
dotnet build RearrangedS282\RearrangedS282.csproj -c Release -p:Stage=3 "-p:GamePath=C:\path\to\Derail Valley" -o build\bin
```

`Stage=3` builds the full arrangement list. The multiplayer bridge is a separate project, `RearrangedS282.Multiplayer`, and also needs `-p:MultiplayerApiPath=` set to your copy of `MultiplayerAPI.dll`.

The `Validate.*.ps1` scripts are the offline checks; [VALIDATION.md](VALIDATION.md) says which still count. Many contain paths for the maintainer's machine. Development notes are in [CURRENT_HANDOVER.md](CURRENT_HANDOVER.md), newest first, with open reports in [TODO.md](TODO.md). The other reports in this folder and in `docs/history` are kept as history and describe the version they name.
