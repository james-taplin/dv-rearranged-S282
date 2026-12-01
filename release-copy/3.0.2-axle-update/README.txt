Rearranged S282 B99 Fork
Version 3.0.2 for Derail Valley B99 on Windows

Convert a native S282 with the Wheel Rearranger mode on the comms radio.
Choose from 55 layouts, from the 2-2-2 Super Single to the 2-10-10-2
articulated Mallet. Body length, boiler capacity and weight change with a
manual conversion. The locomotive keeps its identity and saved selection.

Installation

1. Close Derail Valley. Install Unity Mod Manager 0.27.3 or later,
   Locomotive Mesh Splitter and DV Car Changer for B99.
2. Install this ZIP through Unity Mod Manager. For a manual installation,
   place the single RearrangedS282 folder directly inside the game's Mods
   folder. Keep the assets, exporter and DLLs together.
3. Keep your existing Settings.xml when updating. If switching from a
   3.0.9.x development build, select the 3.0.2 package explicitly.
4. Start the game and open Ctrl+F10. Check that Rearranged S282 shows
   version 3.0.2 and is active.

Your first conversion

Stop the locomotive, close the regulator and let the wheels settle. Couple
the regular S282 tender behind it. Leave the tender's rear uncoupled with
space for it to move, and keep the locomotive's front clear when changing
pilot position. The boiler needs a safe water level for resizing.

Select Wheel Rearranger on the comms radio, point at the S282, choose a
layout and confirm. Follow the radio's message if a conversion is refused.
Allow a few seconds on first use for the included mesh exporter.

ARRANGEMENTS.txt lists the radio choices in order. UMM_OPTIONS.txt covers
tender power, running gear, oiling, random spawns and multiplayer.
CHANGELOG.txt describes the changes since 3.0.1 and the 2.1 series.

New in 3.0.2

The 4-2-2 Stirling Single joins the catalogue. In Ctrl+F10, expand
"Three cylinders - arrangement options (test)" (shown with a long dash
in game) to enable the optional three-cylinder arrangement separately
for the 2-8-2 Mikado and 2-8-2 High-speed Mikado. Reapply while stopped.
Uncheck and reapply to restore two cylinders. Existing settings are kept.
This option remains experimental; it is off by default for new settings.

Support

For a problem report, include the mod version, arrangement, tender option,
steps to reproduce and Player.log. For multiplayer, identify the host and
guest and include the log from the affected player.

3.0.2 axle placement update - 27 November 2026

- Moves only the 4-2-2 Stirling Single's second lead axle back 1.1 m,
  from Z9.65 to Z8.55. Its front axle stays at Z10.75, driver at Z5.526,
  and trailing axle at Z2.90. Native supports follow the moved axle.
- Copies the existing lead leaf springs, axleboxes and hangers onto both
  sides of that second axle. Existing suspension and the bogie pivot stay
  fixed. The copies retain native material/paint/explosion ownership and
  retire with the existing bodywork lease. No new bundle is needed.
- Moves the lead axle and supports back 15 cm on all three high-speed
  2-8-x variants: Consolidation, Mikado and Berkshire. Wheel sizes and
  the remainder of their geometry are retained.

This package still identifies as 3.0.2. Replace the complete package when
updating; retain Settings.xml. Prepared for release only, not installed.
Offline geometry/native-fixture validation does not replace James's
in-game motion, clearance, curve or conversion checks.
