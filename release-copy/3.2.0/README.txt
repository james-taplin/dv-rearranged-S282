Rearranged S282 B99 Fork
Version 3.2.0 (release candidate) for Derail Valley B99 on Windows

Convert a native S282 with the Wheel Rearranger mode on the comms radio.
Choose from 58 layouts, from the 2-2-2 Super Single to the 2-10-10-2
articulated Mallet, the 6-8-6 S2 Turbine Conversion and the 4-8-8-4 Fat Fellow. Body length, boiler capacity and weight change with a
manual conversion. The locomotive keeps its identity and saved selection.

Installation

1. Close Derail Valley. Install Unity Mod Manager 0.27.3 or later,
   Locomotive Mesh Splitter, DV Car Changer and Custom Car Loader for B99.
2. Install this ZIP through Unity Mod Manager. For a manual installation,
   place all three folders (RearrangedS282, RearrangedS282_ExtendedTender
   and RearrangedS282_ShortenedTender) directly inside the game's Mods
   folder. Keep the assets, exporter and DLLs together.
3. Keep your existing Settings.xml when updating. If switching from a
   3.0.9.x development build, select the 3.2.0 package explicitly.
4. Start the game and open Ctrl+F10. Check that Rearranged S282 shows
   version 3.2.0 and is active.

Your first conversion

Stop the locomotive, close the regulator and let the wheels settle. Couple
an S282 tender behind it. Leave the tender's rear uncoupled with
space for it to move, and keep the locomotive's front clear when changing
pilot position. The boiler needs a safe water level for resizing.

Select Wheel Rearranger on the comms radio, point at the S282, choose a
layout and confirm. Follow the radio's message if a conversion is refused.
Allow a few seconds on first use for the included mesh exporter.

ARRANGEMENTS.txt lists the radio choices in order. UMM_OPTIONS.txt covers
tender choice and power, running gear, oiling, random spawns and multiplayer.
CHANGELOG.txt describes the changes in 3.2.0 and 3.2.0.17, 3.2.0.16, 3.2.0.15, 3.2.0.14, 3.2.0.13, 3.2.0.12, 3.2.0.11, 3.2.0.10, 3.2.0.9, 3.1.2, 3.1.1, 3.1.0, 3.0.3,
3.0.2 and the 2.1 series.

New in 3.2.0 (release candidate)

The Fat Fellow's leading bogie sits 300 mm farther back than in 3.2.0.17.
The smokebox door fits the widened shell, and the headlight housing,
lens, and beam move together. In-game verification of this fit is pending.
With ZCouplers 2.4.2, hook and gadget positions follow body changes, and
tender swaps retain the knuckle coupling state. In-game verification is pending.

New in 3.2.0.17 (test build)

Moves the Fat Fellow cylinders and drivers forward to the marked side-view positions and refits the motion and smokebox support.

New in 3.2.0.16 (test build)

Short and Venti tender packs 1.0.3 restore the stock brake-control layout
and give the running gear the stock bogie texture. The Short rear buffer
heads and hook plate move with the shortened body. A coupled Short or
Venti uses the S282 locomotive's exterior theme. The Fat Fellow has both
engines and the body 350 mm farther forward and a fitted smokebox support.

New in 3.2.0.15 (test build)

Fixes the tender sweep failing every swap with "Tender has not come to rest".

New in 3.2.0.14 (test build)

The tender sweep is now its own test with its own button.

New in 3.2.0.13 (test build)

The structural test sweeps every tender choice on every layout.

New in 3.2.0.12 (test build)

Tender swaps to the Short and Venti tenders, second fix.

New in 3.2.0.11 (test build)

Fixes tender swaps to the Short and Venti tenders (S282T packs 1.0.2).

New in 3.2.0.10 (test build)

Fixes the 4-8-8-4 Fat Fellow conversion, which 3.2.0.9 refused.

New in 3.2.0.9 (test build)

Two new layouts: the 6-8-6 S2 Turbine Conversion, with a lengthened body,
wider boiler and its own turbine drive and sound (single player only for
now), and the 4-8-8-4 Fat Fellow, an articulated layout with two simple
four-coupled engines and a wider boiler. Each layout can now take the
Short, Regular or Venti tender, or the powered tender, chosen in the
settings and applied with the radio; the S282T Short and S282T Long tenders
are included as two extra mod folders. Random spawns now get the layout's
body change. The articulated steam pipework is reworked to clear the
frames. See CHANGELOG.txt for details and known issues.

New in 3.1.2

Long rigid wheelbases (ten-, twelve- and fourteen-coupled) now derail at
lower speeds than the stock S282 on tight curves and turnouts, with the
existing curve drag option. The 4-4-4-4 can take the two-axle trailing
bogie frame. Layouts without a leading truck have their cylinders and
drivers further forward, with forward front steps. The brake cylinder
release handle follows the running gear. The 4-6-0 has its stock
cylinders back, the singles' valve gear no longer clips, and the raised
air tanks are turned with their stand-offs into the boiler. See
CHANGELOG.txt for details.

New in 3.1.1

A small update to 3.1.0. The 4-0-4 Drivers not found can now take the
powered tender, which then does all the pulling. On the 2-12-0 and 2-12-2
three-cylinder conversions the air compressor no longer clips through the
valve gear. See CHANGELOG.txt for details.

New in 3.1.0

The 2-8-8-2 Simple Simon joins the radio list as an articulated layout
with two simple engines. Three-cylinder conversions are no longer a test:
17 layouts can be given an inside cylinder with Gresley conjugated valve
gear and a detailed cylinder bay, each ticked separately in the settings.
x-x-4 layouts can take the two-axle trailing bogie frame of the 4-6-6-4.
The generator switch and air compressor valve no longer flip or flicker
after a conversion. See CHANGELOG.txt for details.

Support

For a problem report, include the mod version, arrangement, tender option,
steps to reproduce and Player.log. For multiplayer, identify the host and
guest and include the log from the affected player.
