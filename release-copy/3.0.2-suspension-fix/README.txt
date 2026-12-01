28 November 2026 - copied suspension placement fix

Fixed the 4-2-2's copied second-axle suspension being offset sideways,
forward or upward on rotated locomotives. The authored bodywork frame
is used before parenting; axle positions and the existing suspension stay
unchanged. Still version 3.0.2. See CHANGELOG.txt for all changes since 3.0.1.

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

