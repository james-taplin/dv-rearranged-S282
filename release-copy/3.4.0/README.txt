Rearranged S282 B99 Fork
Version 3.4.0 for Derail Valley B99 on Windows

Convert a native S282 with the Wheel Rearranger mode on the comms radio.
Choose from 61 layouts, from the 2-2-2 Super Single to the 2-10-10-2
articulated Mallet, the 6-8-6 S2 Turbine Conversion and the 4-8-8-4 Fat
Fellow. Body length, boiler capacity and weight change with a manual
conversion. The locomotive keeps its identity and saved selection.

Installation

1. Close Derail Valley. Install Unity Mod Manager 0.27.3 or later,
   Locomotive Mesh Splitter and DV Car Changer. Custom Car Loader for B99 is optional.
2. Install this ZIP through Unity Mod Manager. For a manual installation,
   place the RearrangedS282 folder directly inside the game's Mods folder.
   Keep the assets, exporter and DLLs together. CCL is needed for the Short
   and Venti tenders and the two tank engines, which are inside this folder.
3. Updating from 3.3.1 or earlier: delete the old folders
   RearrangedS282_ExtendedTender and RearrangedS282_ShortenedTender from
   Mods. Also delete RearrangedS282/ccl_bundle if there is one. Keep your
   existing Settings.xml.
4. Start the game and open Ctrl+F10. Check that Rearranged S282 shows
   version 3.4.0 and is active.

Your first conversion

Stop the locomotive, close the regulator and let the wheels settle. Couple
an S282 tender behind it. Leave the tender's rear uncoupled with space for
it to move, and keep the locomotive's front clear when changing pilot
position. The boiler needs a safe water level for resizing.

Select Wheel Rearranger on the comms radio, point at the S282, choose a
layout and confirm. Follow the radio's message if a conversion is refused.
Allow a few seconds on first use for the included mesh exporter.

ARRANGEMENTS.txt lists the radio choices in order. UMM_OPTIONS.txt covers
tenders, power boost, running gear, oiling, random spawns and multiplayer.
CHANGELOG.txt lists the changes in 3.4.0 and earlier releases.

New in 3.4.0

Two tank engines, the 2-6-4T and the larger 2-8-2T Mikado Tank, with their own
side tanks, coal bunker, cab doors, front window wipers, rear lamps and
handbrake wheel, which run without a tender. They are single player only and
need Custom Car Loader for B99. Their vehicle is inside this mod and only the
comms radio can make one.

To make one, couple an S282 tender, stop on clear track and step off both
vehicles, then convert. Water and coal move aboard, up to 14,000 litres on the
2-6-4T, 15,300 litres on the 2-8-2T and 5,000 kg of coal on either. The
tender is left behind with its handbrake on. Refill at the usual water and
coal stations.

Both tank engines and all compound articulateds use half as much water from
their tanks or tender as other S282 layouts.

Without Custom Car Loader the radio skips both, and one already in a
save loads as the standard 2-8-2.

A 2-6-4 Adriatic tender engine, with an optional third cylinder. Saves on
very large custom maps no longer lose their cars, and a locomotive that
cannot be restored returns to the standard 2-8-2 by itself.

New in 3.3.3

Water and coal service stations now detect the Short and Venti tenders, so
you can refill them. The firebox on the 2-2-2 and 4-2-2 singles is closed, so
the fire no longer shows through its sides.

New in 3.3.2

The Short and Venti tenders are now inside the main mod folder. Updating an
earlier version through Unity Mod Manager could overwrite the Venti tender
with the Short one and leave Venti greyed out. See step 3 above.

New in 3.3.1

The 4-8-8-4 Fat Fellow no longer hits road crossings with its pilot. The
mod now tells mod managers where to find updates.

New in 3.3.0

The articulateds have a new front end: the pilot, steps and buffers swing
with the front engine, a front support with a fixed sliding bearing
carries the boiler, and the compressors hang under the smokebox with
re-routed air lines. Outboard live-steam pipes stay connected on tight
curves, and cab controls no longer wander after body conversions. The
2-12-2 and 4-12-2 trailing axle sits further back, the info boards show
the rearranged class, mass and length, and S282 Model Tweaks and S282
Extra Lamps kits follow rearranged and resized locomotives.

New in 3.2.1 and 3.2.2

With Custom Car Loader absent or disabled, Short and Venti are greyed out.
Saved preferences use Regular while their tender is unavailable. An existing
Short or Long vehicle in a save still needs CCL and its tender pack.

Short and Venti have separate physical and desktop shovel triggers at their cab-facing coal
openings. New single-player random spawns apply Short or Venti when
the tender is ready, and the attached tender follows the locomotive's paint.

New in 3.2.0

Two new layouts: the 6-8-6 S2 Turbine Conversion (single player for now)
and the 4-8-8-4 Fat Fellow with a wide boiler. The Erie runs on larger
Great Northern drivers with a longer body. Short (S282T Short) and Venti
(S282T Long) tenders can be chosen per layout and are swapped by the radio;
a tender supplied this way arrives full of water and coal.

Compound articulateds now have full-size high-pressure cylinders and
larger low-pressure cylinders, so they start harder than a stock 2-8-2 and
use less steam than the simple articulateds. The Erie's tender engine is a
proper low-pressure stage. An optional power boost raises boiler pressure,
firebox and steam flow for about 20 percent more pull, at the cost of a
smaller safety margin on a damaged boiler.

Also new: reworked articulated pipework, Car Changer add-on and ZCouplers
compatibility, and a long list of fixes. See CHANGELOG.txt.

Support

For a problem report, include the mod version, arrangement, tender option,
steps to reproduce and Player.log. For multiplayer, identify the host and
guest and include the log from the affected player.
