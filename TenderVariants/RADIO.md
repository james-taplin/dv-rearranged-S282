# S282 tender selection

The Tender section in Rearranged S282 settings lists every supported
locomotive arrangement. The radio's Apply and Reapply use that arrangement's
choice. Powered tender uses the existing Erie equipment and engine-slot
rules. Regular selects the stock S282 tender. Short and Venti select the CCL
vehicles shown in the standard Car Spawner as S282T Short and S282T Long.
The CCL livery and pack IDs are unchanged from the original releases.

Short and Venti become selectable when Custom Car Loader is active and has
registered the respective tender prefab. Without CCL, the bundled tender
folders stay inert and saved Short or Venti preferences use Regular until
their pack becomes available again. Existing saves with a Short or Venti car
still need CCL and that pack to restore the car.

The radio changes the attached vehicle only when the selected livery differs.
The locomotive must be stopped with the regulator closed, the tender coupled
and its brake hose connected, and the rear of the tender clear and uncoupled.
The existing body conversion checks still apply. The swap also checks the
replacement's rail supports, overhang and occupied space at the planned
position before changing the locomotive. It preserves the front-facing join,
transfers water and coal up to the new capacity, copies tender body health and
brake state, reconnects the native coupler and hose, then retires the old car.
Unique tenders, tenders assigned to jobs and tenders the player is standing on
are refused. Separate vehicle swaps are single-player. Powered tender
selection on an already attached stock tender continues to use the existing
multiplayer arrangement path.

New random spawns in single player also apply the Short or Venti preference
once the attached tender is ready for conversion. The game saves the tender
and its coupling, and reload restores that vehicle. Regular, Short and Venti
tenders take the coupled S282's exterior theme after coupling and paint
changes. With Skin Manager installed, Short and Venti use the corresponding
stock tender textures when available. A loco-only theme uses its base tender
paint.

## Packages

The integration candidate includes the main mod and both CCL packs in
separate mod directories. The main mod requires Custom Car Loader. The packs
also work independently through the native spawner. The Short and Long pack
manifests from the current authoring source are version 1.0.5. Both packs use
the native S282 handbrake placement, bogie material, hinged water hatch and
coal and water load displays. The Short pack uses CCL's custom buffer positions to seat
the original rear heads and hook plate on the shortened body. The exporter
removes Car Creator's placeholder buffer stems and uses the resized B99
player and item contact meshes without the retired primitive boxes.
The authoring sources remain under
[Extended](Extended/README.md) and [Shortened](Shortened/README.md).

## Derail Valley acceptance

James owns the in-game pass. Check Regular to Short to Venti to Regular
on one locomotive, including a three-engine arrangement on Short or Venti,
and return to Powered on a supported arrangement. Check a siding where only
Long is obstructed, a coupled wagon behind the tender, brake pressure and
handover, water and coal transfer, and save/reload. The replacement gets an
ordinary new car identity. Check both S282T names in the standard spawner.

## Offline verification

The 3.2.0.9 core and bridge built with zero warnings and errors. The
radio/settings fixture passed 727 checks. The multiplayer core and bridge
fixtures passed 229 and 219 checks. The offline Unity tender fixture passed
5,146 checks on the shipped core, including the occupied replacement
overhang, both CCL IDs on the attached body path, and the angled stock
collision box used when registering the Fat Fellow's pilot extension.
The previous recipe assumed that box was aligned to the locomotive axis
and threw during registration, blocking body changes before the tender
step. The corrected recipe encloses the extension in the existing pitched
box's axes. Both CCL archives retain their canonical IDs and serialize
their independent spawner titles.

The combined 3.2.0.9 package reuses the 3.2.0.8 turbine archive's unchanged
runtime assets. It is staged locally for James's installation and gameplay
checks. Publication is pending.
