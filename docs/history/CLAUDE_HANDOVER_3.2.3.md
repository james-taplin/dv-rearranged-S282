## 16 December 2026 - compressor cradle of flat welded strap; new meshes textured from the 282 atlas (committed; built; not installed, packaged, pushed or published)

James: change the compressor cradle from round welded pipe to flattened welded steel straps, and make sure all new meshes use proper places in the 282 UV atlas for their textures.

- **Atlas (S282Atlas.cs):** measured on the B99 body (s282_locomotive_body, resources.assets; material LocoS282A_Body on every body LOD and the LMS split parts). Plate = the clean middle of the frame saddle plate, u .4985..5255, v .4365..4655, .0424 per metre. Pipe = the strip every native air pipe wraps, u .9805..9868 round its eight sides, v .4625..5245 along, .039 per metre. Flat faces are planar-mapped at native density; a face bigger than the patch is squeezed onto it, never repeated into a neighbouring island. Tubes wrap the pipe strip (mirrored round the half circumference, no seam vertex), along their run length.
- **Cradle (AirLineRoute.CradleStraps):** 50 x 10 mm flat bar. Sling (bearers, cross bars, side bars) lying flat, its top 2 mm under the pump rim (seated, no face fighting); rear and middle hangers on edge with the wide face fore and aft; front hangers with the wide face outward; ties on edge. Same stations as before. Layout moved from AirLineJoiner into AirLineRoute so the test runs the production straps.
- **Textured from the atlas:** air lines, clips and straps (AirLineRoute); ArticulatedPilotFittings.Builder solids and end caps (sole risers, wear plates, truck pivot, spring hanger clamps, step and post caps); the girder front support (BodyLengthMesh.BuildTrucklessGirder); boiler slab, mid bearing and support plates (ThreeCylinderBodyCut); the closed front-frame beam (WheelRearranger.Articulated BoxFront). Colour and other channels still come from the sampled finish.

Checks: Stage 3 Release build/3.2.3-atlas-straps/bin, 0 errors. Unity pilot rig 25,973 checks; its export (now with UVs) shows atlas UVs on the air lines, girder support, frame-box fittings and pilot posts on all 15 articulated layouts. AirLines 1,610 (straps closed and outward, plate/pipe UV containment, pumps seated 2 mm on the sling; hangers and ties >= .026 from the pumps, inlet .024 and delivery .058 from the cradle). StructuralMatrix, StructuralReadiness, RadioSettings, BodyLength, BodyRestore, BodyDimensions, Multiplayer, MultiplayerPhysical, EqualEngines, ArticulatedPipework, SpawnOwnership pass. Validate.ThreeCylinder does not compile since e455c3a0 (ThreeCylinderBodyCut now uses ArticulatedFrameClipper, which that suite does not build); not fixed here. Renders: build/3.2.3-atlas-straps/renders (31/41 straps views, atlas maps). Not seen in game; livery reskins follow the same atlas layout but were not checked.

## 15 December 2026 - articulated air lines re-routed along the body (committed; built; packaged; installed; not pushed or published)

James (in-game screenshots): the air lines needed to snake along the boiler and body realistically, without long exposed thin sections or clipping through the frames, on every articulated.

Measured first. The pilot rig gained an optional geometry export: S282_AIR_EXPORT in PilotProbe.ExportAirScene writes every LOD0 body and pilot mesh near the compressors, with production air lines applied. That export was combined with the curve lab's front engines posed over all 79 curve poses (scratchpad airscene.py, airsweep.py, airclear.py; renders in build/3.2.3-air-lines/renders).
- The front engine never rises above y1.63 on any layout in any pose.
- The fixed steam runs to the front cylinders keep to |x| >= .7, and the exhaust to |x| <= .2.
- The smokebox underside is y1.86 at |x|.40 and 1.89 at .45. The girder plates end at |x|.385.
- The left web is at x-.355..-.21, y1.69..1.885, z9.57..10.16. The hanging steps start at |x|.84, z10.36.
- The old routes were the problem. The kept native delivery dropped to y1.18 beside the front cylinders (the U at z9.0..9.2), rose diagonally into the open, and the delivery lines then dropped about 80 cm to the pumps' low ports. The steam inlet ran forward at x.906 into the hanging steps.

New routes (AirLineRoute; one set of stations for every articulated):
- **Right delivery:** only the native nipple stub is kept (cut 3 cm past the pipe's rearmost point). The new line crosses inboard in front of the reservoir at z9.02, as the native left pipe does. It then runs forward in the corner between the girder side and the smokebox underside (|x| .42, y1.825), with a clip strap up into the smokebox every .33 m. It steps down under the girder (y1.635), comes in beside the pump at |x| .30, and enters the pump's upper port. The game's delivery used the low port, so the drop is about 40 cm shorter.
- **Left line (tandem rear pump):** tees off the native cross pipe at x-.55 (outside the cut-away frame box), steps in to the run at x-.42 and mirrors the delivery to the rear pump's upper port. The coarse LOD keeps only a stub of that pipe, so there the line starts on the native pipe's axis (AirLineRoute.TeeX/TeeY/TeeZ).
- **Steam inlet:** keeps the stock drop to y2.06 and comes down to 1.855. It turns inboard (x.48) before the steps and runs forward beside the delivery under the smokebox, with a clip. It drops to 1.76 and crosses the slot in front of the pump (z10.415) to the port.
- **Cradle:** the front hangers stop at y1.70, where they meet the front support's cradle beam, so the inlet crosses above them.

Clearances, line axis to surface minus .02:
- To the body, girder and steps: at least .022 on every layout. The inlet is .005 from the single-support cradle beam on 40, 41 and 52.
- To the front engines and steam runs: at least .10 wherever a left line is fitted (tandem: Little Boy, 31).
- To the pumps and cradle (AirLines suite, all six pump heights): at least .015.

Not yet seen in game. The rig ran the production routes on all 15 articulated layouts (Fat Fellow included) on both LODs without a refusal; the coarse LOD was not rendered.

Checks on build/3.2.3-air-routes:
- Core A3EF113A. The build also contains 342d8be9 (narrower two-axle carrying bogie frame) and e6dab120 (spring hanger clamps on the bolt ends), both committed by other sessions.
- Unity pilot rig: 25,973 checks.
- All 12 offline suites pass; AirLines 1,570 checks, including the coarse-LOD tee fallback.

## 15 December 2026 - articulated air lines: left pump connected, inlet clear of the cradle (committed; built; packaged; installed; not pushed or published)

James: fix the air lines on all arrangements. Player.log on Little Boy said "no left pump pipe at the tee; the left pump is not connected", so the tandem rear pump had no line to the left reservoir.
- Cause: AirLineRoute.LeadLeftPump looked for pipe vertices within 3 cm of x-.43. The native pump-to-left-tank pipe is one straight run with rings only at x-.753 and x-.149 (both z9.023, r.021), so nothing was found.
- Fix: the tee is now cut from the pipe's long edges (|dx| > .25) with the plane x = TeeX, inside the pipe's window (stock y1.70..1.90, z8.85..9.10, plus the boiler advance). Native result: (-.43, 1.792, 9.023) on LOD0 and (-.43, 1.79, 9.027) on LOD1.
- The coarse LOD draws that pipe inside s282a_body, so AirLineJoiner now also leads the left pump from the shell on LOD1. Previously the far model never had a left line.
- New offline scenario (evidence/air-line-tests ArticulatedPumps). It copies the pump placement and cradle and runs the production routes on the native meshes at every pump height in use (.80, .85, .95, .965, 1.02, 1.12). It found the right pump's steam inlet passing through the cradle's front right hanger (x.19, z10.44) at every height, overlapping by 1.8 cm.
- The inlet's last leg has to run sideways in the slot between the pump front (to z10.443) and the supports ahead. Moving the hanger back is not possible: at |x|.19 the pump's top bridge reaches every station from z10.30 to 10.42.
- The cradle's front cross bar now runs out to AirLineJoiner.CradleFrontX .29, with the front hangers and ties at its ends. That is still inside the measured clear footprint (|x| <= .32). The inlet drop moves from x.26 to x.24, just outside the port boss.
- Clearances now, axis to surface, at every height: delivery to own pump .011, inlet to own pump .027, inlet to cradle .012, left line to own pump .011, line to line >= .127, pump to cradle bearers .005 (the snug fit).
- Layouts where only one compressor fits (the exhaust ball leaves no room; logged) have no left line, as before.

Checks on build/3.2.3-air-lines (core D8852BE8):
- Unity pilot rig: 25,973 checks.
- All 12 offline suites pass; AirLines 1,396 checks, including the new articulated scenario.

## 15 December 2026 - mid boiler bearing: short risers, low wear plate, tall boiler legs (committed; built; packaged; installed; not pushed or published)

James (in-game screenshot and sketch) said the risers were too tall and the boiler legs could not be seen; 98d98896 had put the plate at y1.63 with 3.5 cm legs.
- The risers (front engine, |x| .405..50) now run from the rail (.905) to y1.40.
- The wear plate (ArticulatedFrameClipper.BearingPlateBottom/Top, 1.40..1.44) runs across the frame, |x| <= .56.
- The boiler legs (ThreeCylinderBodyCut.SlabQuads, |x| .415..485) come down 26 cm from the slab bottom (1.70) onto the plate.
- The plate passes through the gap between the two spring units' inner ends. Along the car it is BearingPlateHalf(half the axle gap) = half gap - .713 spring reach - .012, clamped to .02..05 m (.0475 at native spacing). The riser tops and legs share that length.
- It stays below the lifting arm supports (y1.493) in that gap, and clears the on-bar hanger brackets by about 1.8 cm.
- FrontBearingHalfGap() feeds both FitJoints and AddSlab.
- Scratchpad pedrender3.py scanned every native part, spring unit and bracket at native stations: no vertices inside the new blocks, and all volumes positive. Renders are in build/3.2.3-bearing-legs/renders.
- If an arrangement's axle gap is tighter than native, the plate shortens to 2 cm and may touch the spring ends. This is not yet measured per arrangement in game.
- BearingPlateHalf uses Math, not Mathf, because the BodyLength validator compiles the clipper outside Unity.

Checks on build/3.2.3-bearing-legs (core 101ECCA2):
- Unity pilot rig: 25,973 checks.
- All 12 offline suites pass.

## 15 December 2026 - mid boiler bearing on pedestals, and the UMM cache trap (committed; built; packaged; installed; not pushed or published)

James found that Fat Fellow and the 2882 still showed the long spring plates and the loose compressor cradle.

**Cause: stale UMM cache.** Unity Mod Manager loads `Mods\RearrangedS282\RearrangedS282.dll.<n>.cache`. Its decompiled loader sets n = hash(DLL LastWriteTimeUtc + mod version + UMM version).
- The cradle-trim and hanger-brackets ZIPs were repacked in Python with the old ZipInfo. The new DLL therefore kept the pump-cradle build's 13:40 date.
- On the unchanged version 3.2.3, UMM went on loading the pump-cradle code (3D9AC679) for every arrangement.
- So neither of those builds ever ran in game. The 13:58 structural test also ran on 3D9AC679.
- Fixed in the install: the stale cache was deleted and the DLLs touched.
- New `Package.Iteration.ps1` repackages an iteration build. Each DLL entry takes its build file's own time, and the script refuses a DLL that is not newer than the previous package's.
- End users are not affected by a normal release. A new version or a fresh build time changes n, and UMM then deletes old caches itself.

**Mid boiler bearing (every articulated; James's design and sketch).** The old posts at |x| .32 rose through the inboard spring hangers.
- FitJoints (front engine) now builds:
  - a tapered pedestal on each frame rail: |x| .405..50, y .905..1.63, z bearing +-.20 at the rail and +-.13 at the top;
  - a wear plate across both pedestal tops: |x| <= .56, y1.63..1.665 (ArticulatedFrameClipper.BearingPlateBottom/Top), z +-.15;
  - the cross bar, kept for the on-bar hanger brackets.
- The pedestals sit in the channel between the hangers (|x| <= .37) and the outer springs (|x| >= .52). In that band the native spring units reach only .064 m from their own axle, so the pedestals clear the springs whatever the axle spacing. The plate clears the spring tops (y1.623).
- ThreeCylinderBodyCut.SlabQuads: the boiler's wide wear plate is replaced by two short boiler legs (|x| .415..485, z +-.07) from the slab bottom (1.70) down to the plate top. The plate's width covers about 6 cm of swing at R100.
- James accepts some clipping of the inboard pipes.
- Offline render and solid check (scratchpad pedrender.py, renders in build/3.2.3-bearing-pedestals/renders): every block is closed with positive volume, and there are no spring-unit vertices inside them at native stations.

Checks on build/3.2.3-bearing-pedestals (core A6242B23):
- Unity pilot rig: 25,973 checks.
- All 12 offline suites pass, including AirLines and ArticulatedPipework.
- Not yet seen in game. The first in-game log line should read "spring hanger brackets", not "inner spring frame".

## 15 December 2026 - spring hanger clamps footed on the frame (committed; built; packaged; installed; not pushed or published)

James (renders): the clamps looked like they were floating; they should reach down to the frame.

- ArticulatedPilotFittings.HangerClamp is now a bracket:
  - The inner cheek runs from over the hanger down to a foot web at y.865..905. The web reaches out into the frame rail's inner face (|x| .413).
  - The cap and strap are set from the measured hanger (native y1.349..1.433). Before, the strap hung at y1.065.
  - A bracket within .12 m of FrontBearingZ stands on the bearing cross bar (top y1.01) and has no foot web.
- The log line now reports brackets on the bar, the front frame's z extent, and any brackets past the rail ends.
- In the offline render (native stations, scratchpad springrender.py), every gap between a hanger and the rail is clear. The bearing posts still cross the inner ends of the spring units next to them, which is not new; cut-outs in the posts are still James's decision.
- Checks on build/3.2.3-hanger-brackets (core AC85D19D):
  - Unity pilot rig: 25,973 checks.
  - All 12 offline suites pass.
- Installed with DV closed: [ZIP](<build/3.2.3-hanger-brackets/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 18356a4e2888938419d6fef8056a8ebc1006b7882921c88cbac973d62a75c3cc. 44/44 matched the old package before and the new one after; Settings.xml unchanged.
- First seen in game.

## 15 December 2026 - spring hanger clamps replace the frame plates; compressor cradle fitted to the pumps; two-leg cradle trimmed; solid checks (committed; built; packaged; installed; not pushed or published)

James (screenshots): the spring-hanger plates were massive slabs running the length of the engine and clipping lots of things; build each support round its hanger, moving with it, and make sure the mid boiler sliding supports are clear. Check the structural test and log; fit the compressor cradle snugly to both the one- and two-compressor setups. Remove the outward parts of the two-leg front support's cradle; make sure every mesh winds correctly with no hollow ends or inside-out solids.

- Cause of the slabs: the plates spanned the spring units' mesh bounds, but the split meshes keep the body's vertex list, so the game log showed `inner spring frame z-2.26..11.36` (and similar) on every articulated.
- Spring hanger clamps (ArticulatedPilotFittings.HangerClamp, WheelRearranger.AddSpringFrame):
  - Each inboard hanger is found from the vertices its unit's triangles use in the hanger band (|x| .19..27, y1.09..1.44), clustered along z. On the native mesh that gives two hangers per unit, about 0.085 m long each.
  - Each hanger gets a clamp: an inner cheek (|x| .175..20, y1.065..1.465), a cap over the hanger and a strap under it, out to |x| .255.
  - The clamps are built in the unit's own space as a child of the unit, so they move with it. LOD copies are deduplicated per side and station.
  - The clamps stay clear of the bearing posts (|x| >= .26) and their cross bar (top y1.01), so the sliding supports need no notches.
- Structural test (in-game, 13:58, installed core 3D9AC679): passed, 106 arrangements, 156 body changes, 0 failures. The game log had no mod exceptions.
- Compressor cradle (AirLineJoiner.Cradle), fitted to the placed pump:
  - It is measured from the pump: the cylinder's bottom rim (past the drain plug) and its fore and aft faces. The cylinder is radius .168 about x0, z10.25, body z10.080..10.424 at every squash.
  - A flat frame sits just under the rim, with two bearers (|x| .10) carrying the cylinder, side bars at |x| .19, and cross bars 16 mm fore and aft of the body.
  - In tandem the frame is one piece for both pumps: a cross bar under the 2 cm gap and mid hangers.
  - The hangers keep at least .031 m between their axes and the pump at every height (scratchpad cradlefit.py). The old frame sat 14 cm off at the sides, its sling ran 5 mm inside the pump bottom, and its tandem mid bar crossed both pumps.
  - Ties to the front support are unchanged.
- Cradle pipe ends are capped (AirLineRoute.CradleTubes): flat caps of their own vertices, wound to face outward.
- The two-leg front support's smokebox cradle stops at the leg heads: the outer steps (|x| .46..65) are removed. The single support keeps its steps, which its beams need.
- Solid checks:
  - Pilot rig (PilotProbe.SolidFault): no odd-count welded edges and positive enclosed volume per island under the renderer's winding rule, for the front support, the truck pivot, and the hanger clamps where present.
  - AirLines suite: each capped cradle member is closed and encloses the polygonal tube's volume to within 1%.
- Checks on build/3.2.3-cradle-trim (core 86A68F55):
  - Unity pilot rig: 25,973 checks over 15 layouts. The rig still builds no pumps, cradle or spring units.
  - Offline suites all pass, among them AirLines with 670 checks.
- Installed with DV closed: [ZIP](<build/3.2.3-cradle-trim/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 a83fdb11a844ab9063f45e218fc9dad88a4709547e3219cd6fcf9e36557c2959. 44/44 matched the old package before and the new one after; Settings.xml unchanged (fbc3a856...).
- First seen in game: the clamps, the fitted cradle and the trimmed cradle steps. The log should read `N spring hanger clamps on M front-engine units`.

## 15 December 2026 - compressors lowered per layout in a welded pipe cradle; inner spring frame on the front engine (committed; built; packaged; installed; not pushed or published)

James (screenshots): the one- and two-compressor setups can come down and be unsquashed; a simple cradle of small welded pipe for the unit, tied at the front to the front support legs and at the back to the boiler underside; now that the underside is clear, extend the front engine frame to secure and cover the inboard connections of the leaf-spring units.

- Pump height (AirLineJoiner.PumpBottomFor, top still y1.675): measured on the kept pilot-lab capture with curve.py's own posing (scratchpad pumpdrop.py; every R35..R50 pose, front casings, ironwork and steam parts; no wheels or leading trucks) inside |x|<=.32, z10.06..10.47 (tandem rear to z9.68): highest front-engine point 1.066 on 32 (and 31's tandem rear), .972 on 40, .902 on 38, .896 on 47, nothing on the others. Bottoms: 31/32 1.12, 40 1.02, 38/47 .95, Little Boy/Fat Fellow .965 (truck pivot plate y.915), 41/52 .80, other 2- layouts .85 (pony trucks not modelled). Stock drum .95 m: squash now .58 (31/32) to .92 (41/52), was .61 everywhere. Front driven axles all lie behind z9.0. 40/41/52 pins in that capture are 0.25 m stale.
- Cradle (AirLineJoiner.Cradle, AirLineRoute.Cradle; r .018 tubes in the delivery line's finish, each run a radius past its ends): sling under the pumps at their bottom (|x| .31, z10.06 or 9.68 for tandem..10.46, a cross bar between tandem pumps), four hangers up to y1.75 into the smokebox seat/underside, and at the front a tie at y1.30 from each front hanger to the support - the leaned legs (inner edge BodyLengthMesh.LegInnerAt(1.30) ~.43, from commit 9375c62e) or the single centre leg. Below y1.3 everything stays inside the measured clear footprint; the ties are above the rail risers.
- Inner spring frame (WheelRearranger.AddSpringFrame, ArticulatedPilotFittings.SpringFrame; girder layouts): the spring units' inboard hanger brackets (|x| .20..26, y1.095..1.433) hung from nothing once the frame box was opened. A plate each side at |x| .180..205, y.90..1.46, over the length of the front engine's spring units (their rest bounds under articulatedFrontRoot), with a cover flange |x| .16..255 at y1.435..1.47; frame-box finish, carried on the front engine, retired on release. No cross stays: the compound receiver barrel runs between (|x|<=.12, y1.24..1.46).

Checks: Stage 3 Release build/3.2.3-pump-cradle/bin, 0 warnings/errors (core 3D9AC679...). Unity pilot rig passed, 25,958 checks over 15 layouts; the rig gives its own empty front root, so the spring frame is not built there (checked only if present) and the pumps and cradle are not exercised: all three are first seen in game. Curve lab not run (stale).

Offline suite, all exit 0 (build/3.2.3-pump-cradle/offline-tests): StructuralMatrix 5,992, StructuralReadiness 309, RadioSettings, BodyLength 71,569, BodyRestore 1,946, BodyDimensions 221, Multiplayer 219, MultiplayerPhysical 103, EqualEngines 101, ArticulatedPipework, SpawnOwnership 114, AirLines 662.

Installed with DV closed at James's request while the suite ran: [ZIP](<build/3.2.3-pump-cradle/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 0bbcfb8eba81a39f109832b7d95ffe3ad2ba384c90a001fad1db9437a7bdd9c6 (single-support ZIP with both DLLs and one CHANGELOG line); the installed core was still E1EA0BED (single-support), so this is the first install of 9375c62e and 25d19363 too; before 44/44, after 44/44; Settings.xml unchanged (fbc3a856...).

## 15 December 2026 - single front support on layouts without a leading truck (committed; built; packaged; installed; not pushed or published)

James (screenshot from the deck): on articulateds without leading trucks (UsesTrucklessGirder: 40, 41, 52) remove the two-leg support, sole bar, risers and wear plates; one sturdy front support instead - a cradle under the smokebox nose, two beams down to a main leg, and the wear plate and riser underneath, moved forward. Build, commit and install; run all offline tests except the (now stale) curve lab.

- BodyLengthMesh.BuildTrucklessGirder(single): stepped cradle z10.44..10.56 under the smokebox nose (front ring z10.55, underside y1.754 at the centre; |x|<=.30 from y1.62, .30..46 from 1.64, .46..62 from 1.68, tops buried in the smokebox), centre leg |x|<=.10 z10.50..10.59 from y1.16 to the cradle, a prism beam each side from the cradle's outer end (x.48..62, y1.70) to the leg (y1.24..1.40), and a foot |x|<=.16 z10.49..10.61 y1.12..1.16. FitTrucklessNose passes !keepDeck. Two-leg layouts unchanged.
- ArticulatedPilotFittings.AppendSoleRisers(single): a trapezoid centre riser on the pilot centre box (|x|<=.20, foot z10.51..10.70 at y1.026, head z10.53..10.64 at 1.098) with a wide wear plate |x|<=.50 z10.49..10.70 y1.098..1.118, 2 mm under the foot, wide enough for the ~.34 m nose swing; it starts behind the pump (z10.443). The gear chest is hidden on these layouts (ThreeCylinderFrontSteps gearChest), so the deck centre is free. Their front exhaust (z9.66..9.86) leaves no room for a tandem pump: one compressor.
- This build also compiles and installs the uncompiled checkpoint 6fd43a8c (tandem pumps, rail risers, step cut at y1.265).

Checks: Stage 3 Release build/3.2.3-single-support/bin, 0 warnings/errors (core E1EA0BED..., MP FA6C448A...). Unity pilot rig passed, 25,928 checks over 15 layouts (new: single centre leg, no side legs, foot over the centre plate with .33 m side margin, riser tops). Offline suite, all exit 0 (logs in build/3.2.3-single-support/offline-tests): StructuralMatrix 5,992, StructuralReadiness 309, RadioSettings, BodyLength 71,569, BodyRestore 1,946, BodyDimensions 221, Multiplayer 219, MultiplayerPhysical 103, EqualEngines 101, ArticulatedPipework (its clearance report still lists the stock AirPumpOutputPipe near z9.47 against front steam parts on yaw; production cuts that pipe at z9.12), SpawnOwnership 114, AirLines 662 (native exports from the rig). The curve lab was not run: its pump, girder and riser model is stale. The rig does not exercise air lines, so the tandem pumps and left line are first seen in game.

Installed with DV closed: [ZIP](<build/3.2.3-single-support/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 202448441bf8559c3105b5c27f75600afb3006cb211037f6979b47d70b3090b4 (left-pump ZIP with both DLLs and two CHANGELOG lines); before 44/44, after 44/44; Settings.xml unchanged (fbc3a856...).

## 15 December 2026 - tandem compressors where they fit, sole risers on the frame rails, shorter hanging steps (committed only; NOT built, packaged or installed; not pushed or published)

James (screenshots): raise the wear plate on a riser from the pilot beams to the bottom of the support legs; the compressors in tandem, not side by side (where tandem will not fit, only the foremost one); the ladder still reached below the bottom tread - cut it there for pilot clearance. James asked to hold the build and commit only, so none of this is compiled or tested.

- Compressors (AirLineJoiner): the fitted pump is back on the centreline (no side shift) as the foremost unit, ports right, its delivery and inlet to the right reservoir as before. AddRearPump adds "s282a_air_pump (rear)": the fitted mesh turned half a turn about (x0, z10.25) and set TandemPitch .36 behind (about z9.70..10.06), ports left, with AirLineRoute.LeadLeftPump to the left reservoir. It is fitted only if its rearmost point clears the front exhaust ball (WheelRearranger.FrontExhaustFront: the steam design's "smokebox exhaust ball", centre + ball radius x HousingRatio, as a stock station) by TandemExhaustGap .03; otherwise one pump and a log line. From the kept pilot lab, the exhaust ball is at z9.10 (Little Boy), 9.49 (31), 9.61 (55), 9.66 (32/38/40/47), 9.81 (37/42/43/45/46), 9.86 (41/52): expect tandem on Little Boy and 31 only; Fat Fellow decided at runtime.
- Sole risers (ArticulatedPilotFittings.AppendSoleRisers, appended to the pilot centre box mesh after the truck pivot reads it): per side a trapezoid riser on the bar-frame rail top (x .45..60, foot z10.36..10.63 at y.915, head z10.44..10.55 at y1.075) and a wear plate (x .43..62, y1.075..1.093) 2 mm under the fixed sole bar (y1.095). The two centre-box shoes and AppendBoxes/NoseShoes are gone. Outboard of the gear chest bracket and chest; on an inward swing of ~.34 m the plates stay under the pumps (y1.10).
- Steps: StepUpperBottom 1.265 (the lowest tread plate y1.307..1.322, its brackets from 1.269); the stringers and the walkable contact's stringer feet end there.
- PilotProbe updated (hanging step min y 1.26..1.27; riser top 1.093; sole bar over both riser plates). curve.py step constant updated; its girder, pump and riser model is stale.

Next: build into a new build/3.2.3-<name>/bin, run the Unity pilot rig, package from build/3.2.3-left-pump's ZIP and install when James asks.

## 15 December 2026 - left compressor line, gear chest back on the pilot, sole bar as the wear plate (committed; built; packaged; installed; not pushed or published)

James: lead the left (turned) pump to the left reservoir, the right pump to the right; restore the toolbox and lid to the pilot now that nothing clips that area.

- AirLineRoute.LeadLeftPump: tees off the native s282a_air_pump_to_air_tank_l_pipe (which runs across in front of the left tank into the girder slab) at x-.43, outside the slab, then mirrors the right delivery: up to RunY 1.745, forward, out to x-RiseX and down to the left pump's low port (FitArticulatedPump returns it: the right port turned half a turn about (0, z10.25); Fat Fellow + BodyAdvance). Logged if the pipe is missing at the tee (LOD1 may have no separate left pipe). The left pump has no steam inlet.
- Gear chest and lid: BodyLengthPresentation no longer hides the s282a_toolbox renderers or the lids on girder layouts; BindArticulatedPilot and BindPilotLids carry them with the front engine. The fixed toolbox islands in the body, coarse LOD and colliders are still left out (BodyLengthMesh.Resize), so the chest has no walkable collider of its own.
- The long fixed nose plate (z10.33..10.77, y1.045..1.065) went through the chest (bottom y1.006 from z10.694; its low bracket on the centre box |x|<=.24, y1.022..1.091 from z10.543). Removed: the sole bar under the legs is now the wear plate (|x|<=.67, z10.45..10.54, y1.095..1.13, above the bracket); the legs start at y1.13; the shoes on the centre box are |x| .05..19, z10.505..10.535, y1.026..1.093 (NoseShoe constants).

Checks: Stage 3 Release build/3.2.3-left-pump/bin, 0 warnings/errors (core 47C2C4B5...). Unity pilot rig passed, 25,925 checks over 15 layouts (shoe top 1.093; sole bar over the shoes; legs). The rig runs neither the air lines nor the toolbox, so both are first seen in game. Curve lab not run.

Installed with DV closed: [ZIP](<build/3.2.3-left-pump/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 89750436884bf9e7b9544fa8b72cabd0c2c274eca0ff4dcd9c99c4d46428f199 (front-legs ZIP with both DLLs and one CHANGELOG line); before 44/44, after 44/44; Settings.xml unchanged (fbc3a856...).

## 15 December 2026 - articulated front support legs and twin compressors (committed; built; packaged; installed; not pushed or published)

James: the two tines did not look right; replace them with a version of the mid boiler supports and wear plate, the compressors between the two legs, carried with the boiler; keep the squashed pump size and add a second pump turned to face the opposite way (two pumps for two tanks: the normal one to the right reservoir, the turned one to the left - the left line is still to come).

- BodyLengthMesh.BuildTrucklessGirder: tines (crosshead, gussets, nose sweeps) removed. Head beam |x|<=.65 y1.62..1.76 z10.47..10.535 into the smokebox seat; two legs |x| .54..65 y1.10..1.62 with caps, feet and knees; sole bar |x|<=.67 y1.065..1.10 on the existing fixed wear plate (NosePlate, |x| .42, z10.33..10.77) over the two shoes on the pilot centre box. Nothing of the support runs over the nose now. Legs stay behind the swinging toolbox (z10.543) and ahead of the pumps (to z10.443) and inlet run (z10.42).
- AirLineJoiner: the fitted pump moves PumpShiftX .25 right (drum x.25); AddTurnedPump adds "s282a_air_pump (left)", the fitted mesh turned 180 deg about (x0, z10.25), ports facing left. AirLineRoute RiseX and InletDropX follow the shift, so the right pump keeps its delivery to the right reservoir and its steam inlet. No line on the left pump yet.
- Lateral clearance: the pumps now reach |x| .52-.55 at y1.10..1.675; the curve lab only verified x -.32..+.30 there. Not rerun (James stopped the lab). curve.py still models the old tines and single pump.

Checks: Stage 3 Release build/3.2.3-front-legs/bin, 0 warnings/errors (core 07CB7E82...). Unity pilot rig passed, 25,925 checks over 15 layouts (new: both legs reach sole and head beam; no support above y1.12 ahead of z10.6+advance). The rig does not run the air-line fit, so the pump pair and re-led lines are first seen in game.

Installed with DV closed: [ZIP](<build/3.2.3-front-legs/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 8307452df27d67e2667ebd302f71d833bdcc376dd62e4f68ddbafcbb2afe630a (truck-pivot ZIP with both DLLs and one CHANGELOG line); before 44/44, after 44/44; Settings.xml unchanged (fbc3a856...). Not yet seen in game.

## 15 December 2026 - Fat Fellow frame rails to its pilot, leading-truck pivot, whole step on the boiler (committed; built; packaged; installed; not pushed or published)

James (Fat Fellow screenshot): the pilot was no longer joined by the native frame members; the leading truck's bowl was exposed between them; a ladder stump stayed on the deck on every articulated.

- Frame rails: on girder layouts ArticulatedFrameClipper.BoxFront clips the LMS bar-frame rails (|x| .403..609, y .649..915) and closes them with a crossbeam at stock stations (shoulder z10.80, seat 11.005, beam 11.025). The Fat Fellow's rails are reshaped with its body (nose +2.03 m, footplate stretched), so they stopped ~2.5 m short of its pilot. The stations now go through BodyLengthLayout.MapZ (identity at the nose for every other layout).
- Truck pivot (ArticulatedPilotFittings.TruckPivot, WheelRearranger.AddTruckPivot; Little Boy and Fat Fellow, the four-wheel leading truck): a 12-sided barrel (r .15) from the truck's bowl (native bogie2_LOD0 rim y .692, measured from the Car Creator asset, scaled with the truck) up to a plate flush with the rail tops (y .875..915, |x| .443), stopping at the pilot centre box; six webs (.025) from the barrel to both rails, straight across and +-.30 m diagonally, their feet 40 mm above the bolster. Built from the frame box finish, carried on the front engine, retired on release.
- Steps: the whole native step hangs from the running board (all treads, lowest y1.31); stringer feet slide to y1.10 (61 mm over the deck top). The native step carried with the pilot is hidden; the nose contact carries no steps; contact stringer feet slide to y1.10; small islands below y1.10 are dropped. Ground-to-deck ladder triggers unchanged.

Checks: Stage 3 Release build/3.2.3-truck-pivot/bin, 0 warnings/errors (core EADF7E55..., MP 739A7282...). Unity pilot rig passed, 25,895 checks over 15 layouts (hanging step down to y1.10, native step hidden and restored, nose contact without steps, nose plate over shoes). The rig fits running gear only for 57 and its front truck was not present there, so the truck pivot was not built offline: first sight is in game. Curve lab not run (stopped earlier at James's request); curve.py constants updated to the hanging step.

Installed with DV closed: [ZIP](<build/3.2.3-truck-pivot/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 1f1afa303131857c7484fe8f8a382dbcce101bd71f8c0cbc752bfa7540a2d778 (tines ZIP with both DLLs replaced and two CHANGELOG lines); before 44/44 matched the tines ZIP, after 44/44 the new one; Settings.xml unchanged (fbc3a856...). Not yet seen in game.
## 15 December 2026 - two-tine girder, Little Boy and Fat Fellow girder package, single-pipe compressor delivery, cab window log (committed; built; packaged; installed; not pushed or published)

James: the compressors stayed on the swinging pilot; Little Boy and Fat Fellow kept the old under-boiler structure that clips the front bogie; the front girder should be two strong tines with rear brackets; the cab glass turned white again after Fat Fellow -> 0-6-6-0.

- Compressor: Player.log showed "Missing compressor delivery run at the cut" on every girder conversion (since ba308117), so the whole air-line step was undone and the pump stayed on the pilot. The game's delivery is one pipe (reservoir top down to the low run; checked on both LODs of the 3.2.2 native export); only the LMS copy has an upper run. AirLineRoute.MovePumpDelivery now leads whichever runs cross the cut. The inlet code was checked against the same export (one feed island, 32/16 section edges at y2.06).
- Girder (BodyLengthMesh.BuildTrucklessGirder): the centre web and single sweep become two tines (|x| .20..345, web with proud cheeks), a crosshead (z10.50..10.56, y1.76..1.86) and a gusset behind each tine (z10.455..10.52, falling from y1.80..1.86 to y1.50; clear of the pump to z10.47/y1.675 and of the inlet cross run at z10.42). Soles still bear on the nose plate over the shoes.
- UsesArticulatedGirder now covers every articulated (Little Boy and Fat Fellow included). Fat Fellow: the fitted nose (girder, plate, brace) is translated by BodyAdvance (its pilot stretch begins ahead of the sole's rear), its own moved support is no longer used, its pilot tubes are still fitted, the nose shoes and the compressor fit (AirLineJoiner, advance) work 2.03 m forward.
- Cab windows: not found in code. BodyLengthCab logs "Cab windows on L-..." on each cab entry (trigger, grab pass renderer, interior and glass z, camera inside, interior LOD renderers shown) for the next sighting.
- Lab: curve.py models the tines/crosshead/gussets as fixed parts, Little Boy joins GIRDER_IDS and the forward pump, workers capped (CURVE_LAB_WORKERS, default 4: 14 filled 32 GB). PilotProbe checks the nose plate lies over the shoes.

Checks: Stage 3 Release build/3.2.3-tines/bin, 0 warnings/errors (core 8AD29E79..., MP 4FE99521...). Unity pilot rig passed twice (build/pilot-split/tines 25,880 checks; tines2 with the plate check 25,895, all 15 layouts, Little Boy and Fat Fellow shoe gap 4 mm). The curve lab was NOT completed: the 14-worker run exhausted RAM and was killed by James; a 5-case rerun (40,41,46,50,52) was stopped at James's request. Its reports were deleted at his request (runtime and source kept). Tine and Little Boy clearance on curves is therefore unchecked offline; Fat Fellow was never in the lab.

Installed with DV closed: [ZIP](<build/3.2.3-tines/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 197371b9a466b3a81dbac47d58cd0b61f844e092b1dcbe40de7754911f19da4d (pilot-split ZIP with both DLLs replaced and three CHANGELOG lines); before 44/44 matched the pilot-split ZIP, after 44/44 the new one; Settings.xml unchanged (fbc3a856...). Not yet seen in game.
## 15 December 2026 - swinging pilot: split front steps, pilot posts and smokebox rail, nose shoes on a fixed plate (committed; built; packaged; installed; not pushed or published)

James authorised installation of 34dd8e76. [Installed ZIP](<build/3.2.3-pilot-split/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 4889b3963f722f7723ea8187ad8a6c3f2184f35fa40dc790c3cda509fb3d4239: the smokebox-pump archive (51529116...) with both DLLs from build/3.2.3-pilot-split/final replaced (core cb02f1bb..., MP 5f344a5a...) and one CHANGELOG line added for the divided steps, posts, smokebox rail and nose shoes. Installed with DV closed: before, all 44 files matched the smokebox-pump ZIP; after, all 44 match the new ZIP; Settings.xml unchanged (fbc3a856...). Not yet seen in game.

James: with the pilot now on the front engine (0c1288aa), divide what ran from the deck to the fixed boiler instead of slicing everything above the pilot; keep the ladder colliders; reuse Codex's girder wear plate and shoes rather than inventing a new bearing.

Native LMS measurements (car metres): each front step is two slanted stringers (y1.037..2.192, z10.85 foot to 10.36 top, horizontal ends) and three treads (y1.31, 1.59, 1.90). The front grab rail is an upright on the deck front (z~11.0) to y2.35, a bend, and a top run beside the smokebox (x.87..91, y2.61..2.65; smokebox shell radius .844 about y2.65) hooked into the shell at z9.93, plus a crossbar at y2.06 and small beam fittings. The smokebox door reaches z10.79. Ladders (2)/(3) are ground-to-deck triggers (y.04..1.04, z10.70..11.35) and already ride the pilot. Curve lab nose travel against the boiler: 70-240 mm sideways and up to 150 mm fore-aft (46).

ArticulatedPilotFittings (new) with WheelRearranger.ArticulatedPilot:
- Steps (all 15 layouts): the native step keeps the bottom tread and stringer feet and rides the engine (stringers sliced at y1.42 along their own axis, capped); a copy, "s282a_steps_x (boiler)", stays on the split body with the upper treads, stringers sliced at y1.43, hanging from the running board. The engine only moves in plan, so the 10 mm joint never closes. PilotStep (the 22 mm squash under the board lip and the +95 mm shift) is gone. The player/item contacts split the same way (lower tread and lower stringers in the pilot contact, upper treads and upper stringers stay in the body contact), sliding every vertex past the cut so stretched copies (Fat Fellow) slice cleanly.
- Front rail (where it is still shown, so not 40/41/52, whose 0-x-x front already removes it, and not Fat Fellow, whose widened smokebox would bury the rail): the native renderers stay hidden on both levels; two copies of the LOD0 rail are built: "Rearranged pilot posts" (uprights to y2.13, capped, plus the crossbar; carried with the engine) and "Rearranged smokebox rail" (the top run and rear hook, mirrored about the midpoint so a matching hook enters the shell at z10.455, where the boiler handrails end). The small beam fittings stay hidden: on the engine they would swing through the girder sole. Rail contacts stay removed as in 0c1288aa.
- Nose bearing (13 girder layouts): a second, smaller copy of the 4d28280a boiler bearing. BodyLengthMesh.BuildTrucklessGirder adds a fixed plate x+/-.42, z10.33..10.77, y1.045..1.065 under the smokebox sole (all girder levels and contacts); the pilot centre box gains two shoes x+/-.12, z10.52..10.68, y1.026..1.041, 4 mm under it. The plate clears the deck top (y1.039) by 6 mm.

Checks:
- Stage 3 Release, build/3.2.3-pilot-split/final: 0 warnings, 0 errors. Core cb02f1bb35ea420c145be0b69d63bd64c3637af8750d71a95533a6ce1a579f31, MP 5f344a5a077fe294f394cf5eddbcf3cb8841adb479f64d7aad9e3c7277301539.
- Validate.ArticulatedCurves.ps1: 14 cases, 0 failures, 1162 checks; every existing row unchanged from the compressor run. New per-case "Pilot split" section (straight plus the 8 poses that move the nose furthest; least gap by 1 cm sampling, crossings): no contact for any new part on any layout. Nose shoes stay at least 19 mm inside the plate (2-10-10-2 was -48 mm with a z10.43 rear edge, now 52 mm). Lower/upper steps 10 mm straight, 13-108 mm on curves; deck to plate 6-7 mm; closest new approach front casings to the hanging steps on 40 and 52 at R35, 24-30 mm.
- Validate.BodyRecipes.ps1 -PilotLab (Unity rig, real B99 hierarchy and LMS splits): 25,878 checks over all 15 layouts. Added: upper steps fixed on the boiler and lower steps on the engine with their measured spans, divided rail present exactly where the native rail was shown (and not on 57), posts follow the engine, smokebox rail fixed, shoes on the centre box, nose contact now tops out at the lower steps, and every copy retired on release.

Little Boy and Fat Fellow (no girder): they get the split steps; Little Boy also the posts and smokebox rail. The lab shows Little Boy's pilot frame (the rear extension reaching z9.8 at deck level) crossing its stock compressor's delivery pipe at the low bend (x.60..71, y~1.03, z9.8..10.0) on R45/R35, 6 mm from the stock pump on every pose, and buried in the stock front boiler support's foot (also on straight, as in the native model). Not fixed: these need James's call on Little Boy/Fat Fellow tweaks. Fat Fellow is not in the curve capture.

Not seen in game: finish and normals of the caps, mirrored hook and shoes, the step joint on a tight curve, walking up the split steps. Not packaged or installed.

## 15 December 2026 - compressor hung under the smokebox on articulateds; installed with 0c1288aa (not pushed or published)

James: move the articulated compressor under the smokebox on the centreline, slightly compressed vertically, ahead of the steam pipework and behind the smokebox door, suspended from the smokebox, control wheel unchanged, every air line reconnected; articulated layouts only. (An earlier outboard-and-braced trial was abandoned uncommitted at James's request: the front right casing on 40/41/52 swept to within ~3 cm of the pump's outboard edge.)

Curve lab probes (3.2.3 capture, stretched bodies, R35-R50, all 14 cases): x -.32..+.30, y1.10..1.67, z10.08..10.47 is clear of every moving part and steam run; z<10.05 holds the front exhaust ball and slip sleeve; below y1.10 the 4-4-4-4 casings reach in; lateral runs at z10.36..10.47 are clear from y1.6 up to |x|1.0 (y1.5-1.6 hit on 32/52); |x|.74..86 at y1.68..1.9 meets the right live-steam runs, |x|.30..60 does not.

AirLineJoiner.FitArticulatedPump (same 13 UsesArticulatedGirder layouts; Little Boy and Fat Fellow keep the stock pump): islands reaching inboard of x.30 (feet and flanged return) are dropped; the pump turns -90 deg about y so its stock rear faces right, drum centre (x.569, z10.175) to (0, z10.25), and is scaled in y to 1.10..1.675 (about 0.61) so its top bridge and governor sit on the underside of the girder smokebox seat (y1.675). Normals and tangents follow the turn and squash. Result x-.23..+.27, z10.08..10.44. BodyLengthMesh.BuildTrucklessGirder omits the twin diagonal stays that ran through that bay. AirLineRoute.MovePumpDelivery cuts both stock delivery runs at z9.12 (reservoir ends kept, everything ahead dropped) and leads them up to y1.745 on an inboard corridor (x.41 and .458; girder slab at |x|.385, body bracket at x.487), forward and down beside the pump at x.30 into the turned ports (low x.174 y1.181 z10.262, upper x.172 y1.439 z10.337). MovePumpInlet keeps the stock drop to y1.80, runs forward to z10.42, across, and down beside the pump into the inlet port, now facing forward. The external control and label are untouched; JoinFrontPart still joins the delivery's reservoir stub.

curve.py mirrors this (lab approximations: cut-crossing triangles dropped rather than split, straight tube segments). Validate.ArticulatedCurves.ps1: 14 cases, 0 failures, 1162 checks; every non-pump row unchanged. Pump and inlet: no contacts on any layout. Delivery: only 31 front casing R vs the delivery near its reservoir end (x.76..80, y1.42..1.47, z~9.1) at R50/R45/R35 17/17/34, none straight (before: 31 45-64 including straight, 32 23-58, 40 casing 6-7 and saddle arm 6-11, 41/52 saddle arm 6-7, all gone). The stock reservoir end itself sits in that sweep on 31. Validate.ArticulatedPipework and Validate.SpawnOwnership passed on 0c1288aa before this change.

Stage 3 Release in build/3.2.3-smokebox-pump/bin (with 0c1288aa), zero warnings/errors, core DFC076D4..., MP 8E65ECD1.... [ZIP](<build/3.2.3-smokebox-pump/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 51529116a7de13481274bc0449a593d4ab40809ed05dae43ed08d8016332626e: the demo-restore archive with both DLLs replaced; CHANGELOG compressor line rewritten, the twin-brace and leading-truck compressor wording corrected, and lines added for the swinging pilot (0c1288aa) and the 4-14-4 lead wheels. Not seen in game: the turned pump's finish and normals, tube finish, port fit, and the swinging pilot.

Installed with DV closed: before, all 44 files matched the demo-restore ZIP; after, all 44 match the new ZIP; Settings.xml unchanged (fbc3a856...). James to check in game: the hung compressor and its three lines on several articulateds, the 2-4-4-2 delivery at the right reservoir on a tight curve, and Codex's list for 0c1288aa (step/board transition and boiler swing on a tight curve, front chain and hoses when coupled, then back to stock).

## 14 December 2026 - front engine carries the articulated pilot (3.2.3, local commit, awaiting Claude's install)

All 15 articulated IDs including 50 Little Boy and 57 Fat Fellow use the existing front engine transform, including its pin translation. The independently steering leading wheels retain their own travel. Previously the frame rails turned under a body-fixed pilot. The LMS pilot, centre box, steps, toolbox, buffer stems and front buffer rig now follow the engine. The saddle and boiler remain on the body. The centre box seat is lower, the girder sole clears the deck and the step tops pass under the boards. James asked to remove the front handrails. Both detailed levels and the player/item surfaces omit those rails. Boiler side rails stay. The existing articulated LOD policy hides rigid coarse proxies.

Interior followers carry chain/hose mounts, front ladders and the separated pilot surfaces. Native coupling anchors, collision boxes, chain local offsets, save identity and multiplayer protocol stay unchanged. Release the pilot before unwinding the body and step edits. The other session's compressor, bracket and curve.py edits are outside this commit and build. Claude should rebuild both DLLs if combining commits.

Stage 3 Release built from the Git index in [build/pilot-swing/bin](../../build/pilot-swing/bin), zero warnings/errors. SHA256 core 4094e8d07992e78257530eb0a96c252b459029d75d12b9cccc8f8d9a51f9ce37, bridge 32e764a0e33fe4a43b24ee549c1b6b6ea23685e7322a53392fb2b5a8e1404aea. No ZIP created, no installation or push. The installed core still hashes to `9bc2b472…`.

[Standalone Unity test](../../build/pilot-swing/check/validation.json) using Validate.BodyRecipes.ps1 -PilotLab with the absolute path to build/pilot-swing/baseline/lab.json from Validate.ArticulatedCurves.ps1 -NoRender. The curve lab supplied 79 front poses per captured layout (14 cases, 1,162 checks, 0 route failures). Its existing pipe clearance findings are separate. Fat Fellow is absent from that capture, so the probe uses MeasureBigMallet and ArticulatedRailFit for straight and both hands of steady R35/R45/R50 with its actual body recipe and simulated LMS visual offsets. The rig uses the measured B99 hierarchy and installed-version LMS splits in Unity 2019.4.40f1. 23,726 checks passed over 1,113 poses, including mount tracking, rail removal, physical anchor and recipe assertions, and release. Maximum deck tracking error below 0.01 mm. Centre box to saddle vertical gap at least 7.6 mm. Fat Fellow's deck moved up to 344 mm sideways. LMS emitted its vertex-array messages during template setup before the pilot test. The first rail-contact assertion also counted Fat Fellow's high headlight. The final fixture checks the measured rail heights and verifies that the headlight contact remains.

Awaiting James's gameplay check after Claude installs. Watch the step/board transition and boiler swing on a tight curve, check the front chain and hoses when coupled, then switch back to stock. The fixture drives the engine pose directly. It does not exercise live coupling forces, external interactable reloads, aftermarket fittings, multiplayer peers or rendered appearance.

## 14 December 2026 - 3.2.3 rebuilt at 4f06a9ac and installed (not pushed or published)

James asked to check the latest commits, rebuild and reinstall. Since the extra-lamps install (built 22:51 from 5df38f70's tree, which already held f6b619b6, the 4-14-4 lead wheels) the only new commit is 4f06a9ac (minor-commit session): S282Target.CanModify also accepts an unclaimed unique S282 once the restoration garage is unlocked and the controllers have loaded (MoreDemoLocos takes over the single S282 restoration save key); a controller's own unfinished locomotive is still refused. Reviewed; narrow and fails closed while loading or spawning.

Stage 3 Release in build/3.2.3-demo-restore/bin from 4f06a9ac, zero warnings/errors (core DLL 9bc2b472..., MP ee1cd5a7...). Validate.SpawnOwnership 114 checks, Validate.ArticulatedPipework 14/0/350, Validate.ExporterPaths 44 passed. [Installed ZIP](<build/3.2.3-demo-restore/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 c58c807d7d8f382e6cc02be3d56c6730899322284fa7cc85fc017c577a2c1569: the extra-lamps archive with both DLLs replaced and one changelog line added ("The radio again accepts your restored demonstrator S282 after MoreDemoLocos takes over its restoration record."). The 4-14-4 lead-wheel change has no changelog line yet. DV was closed; 44/44 matched the extra-lamps ZIP before and the new ZIP after; Settings.xml unchanged (fbc3a856...). Gameplay unverified (restored demonstrator with MoreDemoLocos, S282 Extra Lamps fit, 4-14-4 wheels).

## 14 December 2026 - S282 Extra Lamps glass read from its own bundle; installed (not pushed or published)

James's rerun of the structural test on the d8c0a51d install passed (L-029, 3.2.3: 106 running-gear cases, 6 Erie returns and 156 body conversions, all passed; report copied to build/release-3.2.3/runs/stage2-runtime-checks-20261214-2242.json). Player.log showed the lamp-glass fallback 150 times: L-029's S282 Extra Lamps (Wiz, 1.0.0, Car Changer; James's download S282ExtraLamps-1051-v1-0-0-1734219659.zip is byte-identical to the installed change_bundle) ships its own s282_headlight_glass with 294 triangles (plus _centre and _lower variants; buffer-beam and crown lamps), so the native export (98) was refused and the glass stayed unfitted. James asked to fix compatibility.

MeshFinder.ReadableAddOnMesh (used by BodyLengthPresentation.WarpGlass): the game's own mesh first (ReadableBodyMesh), else each installed Mods/<mod>/change_bundle exported with the bundled AssetStudio CLI (MeshExportPaths.CreateStartInfo now takes a source and folder) into assets/add-ons/<mod>/<name>, the single exact <name>.obj found under the container-path folders, accepted only if index count, submesh count and bounds match the loaded mesh. The result (or a miss) is cached per mesh for the session. ReadableBodyMesh's OBJ checks and AssetStudio X-reflection fix moved unchanged into LoadExport. Offline: the CLI with the mod's exact arguments writes one s282_headlight_glass.obj with 294 faces from the kit's bundle; the bounds match can only be confirmed in game (a mismatch falls back to the unfitted glass). Only the Fat Fellow (and wide boilers) actually move front lamp glass; ordinary stretched bodies keep the front fixed.

Stage 3 Release in build/3.2.3-extra-lamps/bin, zero warnings/errors (core DLL 70f25c33..., MP d52f541a...). Validate.ExporterPaths 44 checks passed; Validate.ArticulatedPipework 14/0/350. [Installed ZIP](<build/3.2.3-extra-lamps/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 7161565d059dede62e05b9905e94ac5c13c9497c3084aca3e5e16129c9c12750: the lab-fixes archive with both DLLs replaced and its headlight changelog line now "Body conversion reads S282 Extra Lamps glass from its own bundle to fit it, and no longer stops on lamp kits whose glass it cannot read." DV was closed; 44/44 matched the lab-fixes ZIP before and the new ZIP after; Settings.xml unchanged (fbc3a856...). Gameplay unverified: James to check Player.log for "Read s282_headlight_glass from S282ExtraLamps/change_bundle" and the lamp glass on a Fat Fellow body conversion.

## 14 December 2026 - structural test, lamp glass and pedestal window fixes; installed (not pushed or published)

James authorised fixing the two structural-test failures and the pedestal-window mapping found by the stretched curve lab, then installing. Version stays 3.2.3.
- Stage2RuntimeChecks.ValidatePresentation: on 46/47 at stock length, girder builds now expect one rear frame piece (the left rail carrying the fork, 4d28280a FitJoints donorOnly), not none.
- BodyLengthPresentation.WarpGlass: an unreadable lamp-kit glass (L-029's Car Changer lamp names the native s282_headlight_glass) is read with MeshFinder.ReadableBodyMesh and copied, as the 2-2-2 does, instead of the rod exporter; if it still cannot be read the glass stays unfitted and logged rather than refusing the body conversion.
- ArticulatedSteamRoute.PedestalCrossing: the pedestal windows stay at native car z. The pedestal frame island (|x| .168..45, z2.479..8.724) is FixedChassis in body mode, and on girder layouts it is dropped; mapping the windows moved them up to 2.6 m back. On 46 with its stretched body the HP exhaust arms now cross through the axle slot at z3.21 (receiver ball 0.91 m ahead of the pin, was "no opening fits", 1.15 m). Stock-length routes are unchanged (MapZ was null there).

Stage 3 Release in build/3.2.3-lab-fixes/bin, zero warnings/errors (core DLL 8203a8b5..., MP 8fa2ce07...). Validate.ArticulatedPipework 14 cases, 0 failures, 350 checks; stretched curve lab 14 cases, 0 failures, 1162 checks, 46 contacts unchanged (rear fork and HP exhaust vs frame box end face at R45/R35). [Installed ZIP](<build/3.2.3-lab-fixes/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 9585557f7600703729c92875b2b23e66db1ff926831de0d36c58da3cdac54c45: the hinges archive with both DLLs replaced and two changelog lines ("Body conversion no longer stops on lamp kits that use the original headlight glass." and "On stretched bodies, the compound high-pressure exhaust now passes the axle pedestals where they actually are."). DV was closed; before installation all 44 files matched the hinges ZIP, after it all 44 match the new ZIP; Settings.xml unchanged by the install (fbc3a856..., changed in game since the earlier 424a6496...). Structural rerun and gameplay unverified: James to rerun the running-gear structural test (fresh locos, straight track) and the body suite.

## 14 December 2026 - curve lab: 3.2.3 capture and stretched bodies (lab only, commit only)

James: the lab needs all up-to-date 3.2.3 fixtures, and it did not stretch the bodies, so many results could be false positives. James ran the running-gear structural test on two fresh S282s (L-029/L-084, straight track); the capture is preserved at build/release-3.2.3/runs/stage2-runtime-checks-20261214-2145.json and is the lab default. The run recorded all 14 articulated layouts but failed overall on two checks, both reported to James and not yet fixed:
- 46/47 "Visible bar-frame pieces disagree": the test is stale. 4d28280a deliberately keeps a left-rail rear piece that carries the fork when the stock-length frame ends ahead of the rear hinge, so the rear count is 1, not 0 (Stage2RuntimeChecks.ValidatePresentation).
- Body conversion 10 -> 11 "Unsupported native retarget mesh: s282_headlight_glass": L-029 carried a Car Changer lamp whose config mesh is the native glass. BodyLengthPresentation.WarpGlass asks ReadableRetargetMesh (rods only); ReadableBodyMesh already accepts that glass, and the 2-2-2 leaves unreadable lamp glass unwarped.

Lab changes:
- 3.2.x captures record every chest's top socket (3.1.0 recorded the outboard face port of swinging chests). CurveLabProgram now seats every casing on its socket for 3.2.x captures, with each left/right pair averaged about the centreline (the run sees a few mm of settled yaw); 3.1.0 captures keep the face rule. Without this, 37 and 50 failed and the front casings sat ~0.4 m inboard. Little Boy now reports the same rocker reach as the game log (7.3 of 8 deg).
- Bodies are stretched as the manual body mode: Validate.ArticulatedCurves.ps1 compiles production WheelArrangement.cs, BodyPhysicsProfile.cs and the BodySectionMap/BoilerStretch text extracted from BodySectionResizer.cs. The route gets MapZ as ApplySteamConnections does; the running gear does not move. curve.py applies the exported maps with the BodyLengthMesh.Resize island rules (girder layouts drop the baked pedestal webs, seats and frame rails; rear underframe, domes, bell, short islands and the whistle cord move rigidly or scale as Resize; the rest stretches), the spans stretch, the cab group takes RearShift, and pump, tanks, lubricator, stack, pilot and steps stay. The slab stations are mapped. -StockBody keeps native length. Vertices are mapped without Resize's strip subdivision; the under-cab cover and truckless-girder nose rebuild are not modelled.

Results (build/articulated-curves-3.2.3, 14 cases, 0 failures, 1162 checks, 84 renders; stock-length comparison run separately). Gone with the stretched body (false positives): 31/32 hinge tongue and rear fork vs boiler/body; 38/47 middle casings vs body and frames, 38 rear casings vs frames; 40 middle casings vs body; 41 HP exhaust vs frames; 43 HP exhaust vs front Suspension4 (was even straight), frames and box face; 46 rear fixed runs, feed balls, chest bosses and HP exhaust vs body and frames. New with the stretch: on 43/55 the bearing shoes touch the sand pipes (native z7.2-7.9, y1.65-3.06) that Resize moves back with the sand dome by 1.5-1.6 m; about 1 cm, real per the production rules. Shoe margins unchanged (least 12 mm on 42). Still present: 31/32 rear casings vs low tongue, front Suspension3 and frames; 38/40/47 forks vs Suspension2 (approximate ironwork); bearing posts vs boiler/body on 31/32/41/52; receiver barrel and pin-axis ball vs front crosshead/lifting-arm supports and Suspension on 37/41/42/43/45/52 at curves; front casings vs body on 40/41/52 and vs the pump delivery on 31/32/40; 45/52 left outboard barrel vs body; 46 rear fork and HP exhaust vs the frame box end face at R45/R35; Little Boy front exhaust barrel vs its packed sleeve (even straight).

Production note, not changed: ArticulatedSteamRoute.PedestalCrossing maps the native pedestal windows through MapZ, but in body mode the pedestal frame never moves (FixedChassis) and on girder layouts it is dropped entirely. On 46 the route reports "HP exhaust crosses the native pedestal frame: no opening fits" only because of that mapping.

Limits: axle stations still from the sweep.py layout rules (the capture has axle counts, not positions); no wheels or rods; crossings are a proxy for depth.

## 14 December 2026 - curve lab: girder hinges, bearings, slab and wear plate (lab only, commit only)

James asked to rerun the curve lab on the installed 4d28280a build with the new geometry. curve.py now builds, in the straight car frame, the FitJoints hardware (fork and tongue at each pin, low pin on 31/32, bearing tie, posts and shoes on the front engine at FrontBearingZ) on the 13 UsesArticulatedGirder layouts. It also builds the boiler slab (SlabQuads) on every articulated, and the wear plate (x +-.51, y1.66 to the slab, bearingZ +-.36) on girder layouts. Hardware moves with its engine and is checked against pipes, casings, fixed parts and the other engines' parts; fork and tongue of one pin are not checked against each other. A new per-layout line gives the least shoe-pad margin inside the wear plate edge. Girder frame box: cut kept 0.34 m behind the rearmost pin, no support plates. The native bar frames (s282a_frame_left/right islands) are now counted whole as native main frames rather than boiler/body, because in game they are the split moving rails the hardware is baked into. The plan-from-above view lifts the slab off with the boiler. The lab's C# (production steam route) is unchanged.

Results (build/articulated-curves-3.2.3, 14 cases, 0 failures, 1162 checks, 84 renders): the shoes stay on the plate on every layout at R35. The least margins are 12 mm on 42, 29 on 45, 32 on 37 and 52, and 60-112 elsewhere. Hardware contacts:
- 31/32: rear cylinder casings cross the low tongue (even straight); hinge and bearing post cross boiler/body. On 31, the rear fork crosses front Suspension3.
- 38/40: middle and rear forks cross the front/middle Suspension2 (even straight; ironwork is mapped from the native front engine, so approximate). On 47 the same contacts appear only on curves.
- 41/32/43: the bearing post crosses a small native cross member (x +-.33, y .25-1.20, z6.69-7.64) that the lab treats as fixed body.
- 46: the rear fork crosses the frame box end face at R45/R35. 55: the tongue crosses boiler/body.

Same limits as before: 3.1.0 capture, no wheels or rods, crossings are a proxy for depth.
## 14 December 2026 - visible hinges and sliding boiler bearings installed (not pushed or published)

James authorised bringing in 4d28280a (Codex, already on 3.2.1-dev on top of 591e120d) and reinstalling. Stage 3 Release rebuilt from 4d28280a into build/3.2.3-hinges/bin, zero warnings/errors; Validate.ArticulatedPipework 14 cases, 0 failures, 350 checks. [Installed ZIP](<build/3.2.3-hinges/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 b9fc7f71dc034810b9ae9c07763520580f7638fe1818d3f1f50ed87d00e4eaa2 (core DLL 3f1c713d..., MP 5dab4d6b...): the straight-steam archive with both DLLs replaced and one changelog line added: "Girder articulateds (not Little Boy or Fat Fellow) show a fork-and-tongue hinge at each engine split and a sliding boiler bearing with a wear plate." DV was closed. Before installation all 44 files matched the straight-steam ZIP; after it all 44 match the new ZIP; Settings.xml unchanged (424a6496...). Gameplay unverified.

## 14 December 2026 - straight outboard steam pipes; lab forward compressor; installed (not pushed or published)

James (lab plan of 210102): the expansion sleeves had become articulated. They should only slide; rotation belongs at the smokebox pipes, with a ball at the rear cylinders if needed, never along the pipe; the outboard pipes should not bend in the middle. "Merge all new commits": no other branch had unmerged 3.2.x work (3.X.X-dev's 3.1.2 work is already carried forward), so nothing was merged.

Cause: the rear feed ball sat about 1.2 m ahead of the rear chest (at the old descent bend), and the rear-owned run behind it yawed with the rear engine, so the visible pipe kinked at that ball. Barrel and sleeve themselves stay coaxial (<=0.04 deg in the lab).

ArticulatedSteamRoute.SwingFixedRun now runs one straight line from the collar turn to a rear feed ball at the chest. Manifold inlets above the corridor (37/41/42/43/45/52): the line stays level at the corridor height, and the ball sits 0.30 m ahead of the manifold lead (ChestRiseM) on a short rear-owned stub rising into the original manifold collar. Climbing the whole line to the inlet height met a native body bracket on the left at z7.15 (x -0.95, y 1.67-1.76) on 37/41/42/45/52. On 46 the chest-top boss keeps the ball at the top of the drop. The rear ball uses the cup seat unless straight through. The sleeve rules are unchanged.

Lab: curve.py now applies the 8026ed2a forward compressor (FitArticulatedPump transform, delivery bend and the MovePumpInlet polyline), except on Little Boy (UsesArticulatedGirder). The LMS inlet has no ring at y2.06, so the lab cuts its feed at the y2.166 ring. `--native-pump` compares against the stock pump. With the forward pump, the front right casing clears the pump on every layout that hit it before. Still crossing, and pre-existing with the stock pump: the delivery pipe on 31/32 (also straight) and 40 (R50 and tighter).

Results: Stage 3 Release clean in build/3.2.3-straight-steam/bin. Validate.ArticulatedPipework: 14 cases, 0 failures, 350 checks. Validate.ArticulatedCurves: 14 cases, 0 failures, 1162 checks, with 84 renders. Outboard sleeve insertion margin at worst is 241-569 mm (42 lowest, 46 highest). Outboard barrel contacts with boiler/body are gone on 37/41/42. On 45 and 52 the left barrel still crosses (pre-existing centreline, reduced from 54-70 to 16-54 and from 61-90 to 44-66 crossings). The 46 rear chest-top stub crosses boiler/body at R50 and tighter (7-9, R35 24-40), as the old rear run did.

Installed: [ZIP](<build/3.2.3-straight-steam/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 7635e6d1bcc9101105bc37cfaffc4874b661ae0203264a7c26340185ca28ae00 (core DLL 47467755..., MP e131be11...). It is the steam-swing archive with both DLLs replaced and its changelog line rewritten: "Compound articulateds: the outboard live-steam pipes now run straight from a ball at the smokebox collar to a ball at the rear cylinders, with a sliding expansion sleeve between them, so they stay connected on tight curves." DV was closed. Before installation all 44 files matched the steam-swing ZIP; after it all 44 match the new ZIP; Settings.xml is unchanged (424a6496...). Gameplay unverified. James noted that Codex is building another commit on this branch at the same time.

## 14 December 2026 - steam swing installed; R35 curve lab; sleeve insertion fix, commit only

James authorised installation of d0b31931. [Installed ZIP](<build/3.2.3-steam-swing/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 aefa337326d83150026c0e96493810148ea32425a39ab50954eb2e05fb6e0ea2. It is the forward-pump archive with the two DLLs replaced and one CHANGELOG line added. DV was closed. The forward-pump ZIP matched all 44 files before installation, all 44 matched after, and Settings.xml was unchanged (424a6496...).

New lab: Validate.ArticulatedCurves.ps1 with evidence/articulated-curve-tests (CurveLabProgram.cs, curve.py), output in build/articulated-curves-3.2.3. It runs the production SteamPipePresentation, ArticulatedRailFit, PlaceRear and hinge chain on an analytic straight-to-arc track with no easement: R35, R45 and R50 (James: R35 is the tightest curve in the game, only one; others R45-R50+), both hands, the tangent point stepped across each layout plus steady, 79 poses per layout. The body chord runs between the bogie pivots at z3.2/8.0, with axle stations from the build/3.2.2-coal/sweep.py rules. It uses the 3.1.0 capture at James's choice: 40/41/52 pins are 0.25 m stale and 43 is uncertain. The triplex middle pin now comes from the wheel layout (40: z5.79, against the old estimate of z3.25 behind its rear axle). Outputs are clearance.md (each part pair with crossing counts for straight, R50, R45 and R35) and 84 renders, curve-<id>-<pose>.png: both sides, plan with the boiler removed and the track gauge, and from below, with numbered contacts. Limits: no wheels, rods or valve gear; native air pump at its stock position, not the 3.2.3 forward pump; engine ironwork mapped from the native front engine; crossing counts are a proxy, not depth.

Results: all 14 layouts solve at R35 with zero rocker gap. The 2-10-10-2 rear engine yaws 10.8 deg to the boiler (11.6 deg between engines) with 109 mm rail misfit; Angus and Simple Simon 72 mm. The new outboard sleeve stretched 319 mm on the 2-10-10-2 R35 outer side against 216 mm rest insertion. Fixed: rest insertion is now half the sleeve, giving 763 mm on the 2-10-10-2, and the mouth closing ring is 1.06x the barrel radius (at 1.02x its 13-sided edge cut the barrel corners). The receiver comes within 34-35 mm of bottoming on 41/46 at R35. Contacts that appear only at R35 are mostly the receiver barrel against front lifting-arm and crosshead supports on compounds, and front casings into the boiler on 40/41/52. The simple triplexes 38/47 show the rear casing crossing the boiler-held live-steam run at R35: the unfixed simple-layout counterpart of the compound swing. James to decide what is acceptable from clearance.md and the renders.

Stage 3 Release clean in build/3.2.3-steam-swing-r35/bin. Not packaged or installed. The installed build lacks the insertion and mouth-ring fixes.

## 14 December 2026 - compound outboard steam swing, build and commit only

James held installation. Installed mod remains the forward compressor ZIP (70a63354...). James's 2-10-10-2 (L-040) screenshots on a tight curve showed the outboard live-steam elbow parted from the HP cylinder. Cause: since 3.2.2 EngineSteer.PlaceRear yaws and shifts the rear engine root under the boiler every frame. The rear chest manifold rides on that root while the fixed run was body-owned. The rear engine is unhinged, but it still moves relative to the boiler.

ArticulatedSteamRoute.SwingFixedRun, compound layouts only (37, 41, 42, 43, 45, 46, 52): neck and turn stay on the boiler. A ball just behind the smokebox collar carries the existing swinging slip (as the front exhaust) to a ball on the rear engine, which carries the descent and the original manifold collar. The packed gland (MouthGland, 0.36 m) sits a quarter-span from the rear ball. At mid-span its flange met the front engine LiftingArmSupports at z7.0-7.4 on 37/42/45/52. Simple layouts carry the front link tee on this run and are unchanged. Trial: rear-carried tee and socket made 31/50/55 rockers open 33-67 mm at 8 deg relative yaw, and 32/38/40/47 have the tee within 0.12 m of the descent bend. Not shipped.

Stage 3 Release clean, build/3.2.3-steam-swing/bin. Validate.ArticulatedPipework (front yaw only): 14 cases, 0 failures, 350 checks. A local copy (build/3.2.3-steam-swing/rearlab) also places the rear like PlaceRear (35% opposite yaw about rearmost station plus 90 mm lateral, hinge carried) with 0 failures. Outboard sleeve span change <=0.12 m at +-12 deg, against 0.216 m rest insertion. Remaining crossings: the left barrel on the pre-existing centreline through boiler/body triangles on 45/52 (the old full-radius run crossed them too, previously exempted as body-owned). Barrel against its own sleeve on 41/46 and 52 sleeve against support plates only at 9-12 deg, beyond the 8 deg design. Synthetic poses, not runtime capture. No package or install; gameplay unverified.

Changelog line for the next 3.2.3 package: "Compound articulateds: the outboard live-steam pipes now swing from the smokebox collar through an expansion sleeve, so they stay connected to the rear cylinders on tight curves."

## 14 December 2026 - forward compressor installed

James authorised installation of 8026ed2a after the build-only request below. [Installed 3.2.3 ZIP](<build/3.2.3-forward-pump/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 70a63354e5e8a76487deb8600b8cbb400e80fcb0fb371b5f0e4e3b598b7f1795. All 44 files verified, settings unchanged. Previous braced archive matched prior installation. Await James's gameplay test.

## 14 December 2026 - forward compressor, build and commit only

James requested no installation. Installed DLL remains the braced build below. Release 3.2.3 binaries in build/3.2.3-forward-pump/bin. UsesArticulatedGirder selects 13 layouts, excluding Little Boy and Fat Fellow. Pump translated from native by (-.176,+.015,+.810) m with remounted feet and return. Valve stays fixed. AirLineRoute replaces the inlet below y2.06 with rounded bends inboard of the stock steps. Delivery pipe extends at the pump end.

Unity PumpFit.Test two-pass restore passed. Both .forward LOD exports have both ports connected and retain valve and reservoir ends. Sampled steps in stock and advanced positions, reconstructed door, girder and pilot. LOD0 right casing vs pump and pipes passed straight and 776 reconstructed curve poses each for 52, 41 and 40 (approximate dimensions). Remaining layouts and gameplay unverified. Diagnostic partial assembly in build/3.2.3-forward-pump/pump.png. Earlier .out files describe the previous fit.

## 14 December 2026 - 3.2.3 braced support installed

James authorised installation, superseding the hold below. [Current package](<build/3.2.3-braced/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 dacfe6a8e8fc3b9aacf442445764570a5887d3851c607c028cfea634706885e8. Includes 17b26450 moving crossbeam plus working-tree BodyLengthMesh twin stays and raised shoulder behind the smokebox door. Same 13 layouts. All 44 files verified, settings unchanged. Prior boxed ZIP matched previous install. Unity .braced exports verified both stays intersect their seats, bearing touches barrel and clears reconstructed door. 0660 passed 776 curve and five steam poses. Offline cutaway build/3.2.3-braced/support.png. James to inspect in game.

## 14 December 2026 - moving front frame correction, commit only

James explicitly held installation. The installed boxed pilot ZIP below still has the incorrect fixed beam. No replacement ZIP or install. The previous test checked the pilot instead of the open LMS frame rails exposed when the engine turned. Removed that pilot infill. BindSplitArticulatedFrame now boxes the moving front slice on the same 13 layouts. Both rail tips seat 20 mm inside a closed crossmember carried by the front root. Little Boy and Fat Fellow excluded.

Stage 3 Release passed. Unity offline BoxFront export from native LMS frame triangles confirmed both tips inside the beam and all 12 beam triangles wound outwards with two faces per edge. 776 poses per layout put the forward limit at z11.0854 or less, behind the shortened ribs at z11.101. See build/3.2.3-frame-only/frame.png and below.png. This is an offline geometry check, not in-game acceptance. Await James before installation.

## 14 December 2026 - 3.2.3 boxed pilot installed

[Installed ZIP](<build/3.2.3-boxed/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 66778af9375f63e981d4987a43b6c8b7356cc07e7b802c2efd8d40201409ac16, core 3c2bae6a9c73b9efc747e4016573b514aa303719a40820435b0ba7fbe9194f7b. All 44 files matched. Settings preserved. Prior 3.2.3-articulated archive is the preceding test.

Same 13 IDs, excluding Little Boy and Fat Fellow. BodyLengthMesh steps crown behind door, adds sealed beam and shortens pilot returns on leading-truck layouts too. Removes baked inner suspension via TurbineBodyFit classifier and duplicate rigid frame bars. Driven springs and moving frames retained. DriveRetarget.SeatCabSpan routes the Walschaerts cab span to the animated rear arm with existing link to front. Franklin has separate gear, no native reach rod active. Unity NoseFit .boxed matched 10/48 body islands and 5 pilot islands per level. Prior crown intersected reconstructed native door, new one clear. 0660 passed 776 curves and five pipe poses. James to check linkage motion, pilot and wheel clearance in DV. Preview build/3.2.3-boxed/pilot.png is partial and uses inspection colours.

## 14 December 2026 - superseding 3.2.3 articulated test installed

James requested the same version. [Current ZIP](<build/3.2.3-articulated/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 7c2455cf3e2812b3ca6c85c7b28a6c94bffa082e0630a6ab6698a806729c7843, core ab68076fd02a1423c73059dbbfa5b162bf8bfd3ea493e7fcefe050ecbb2f07f8. Previous build/3.2.3 ZIP matched prior install. Earlier three-layout scope and hashes below are historical.

UsesArticulatedGirder verified in compiled DLL for 31,32,37,38,40,41,42,43,45,46,47,52,55 only. Little Boy and Fat Fellow excluded. Clear fixed trapezoids, keep frame cut and slab, allow drawn wall material fallback for the second LOD. New ten use saddle only with chest and lid removed, preserving native deck, steps and pump. Truckless fitting retained. No axle or steering changes. Build clean, all 44 files verified and settings unchanged. James to inspect Great Northern wheel clearance, pilot seat and leading truck travel. Check logs for zero trapezoids and slab on both LODs. No gameplay acceptance yet.

# Claude handover | Rearranged S282 B99 Fork 3.2.3

14 December 2026 · James Taplin · Derail Valley B99 · Windows

## Start here

**The dated entries above supersede this body.** It describes the first 3.2.3 install (three layouts, uncommitted tree). The 3.2.3 work is now committed on `3.2.1-dev` and applies to 13 articulated layouts. The installed build is the forward compressor ZIP. The sections below remain as design and evidence history.

## Working state

- Repository · `B:\GitHub repo\rearranged-s282-multiplayer`
- Branch · `3.2.1-dev`. Historical: the first 3.2.3 install was built from an uncommitted tree at `f073da27`. That work is now committed. Preserve untracked tools, experiments and ignored build evidence. Do not reset, clean or stage everything.
- Game · `B:\SteamLibrary\steamapps\common\Derail Valley`. Main install in `Mods\RearrangedS282`. ExtendedTender and ShortenedTender retain their own versions.
- [First 3.2.3 ZIP](<build/3.2.3/Rearranged S282 B99 Fork 3.2.3.zip>) · superseded; see dated entries for the installed ZIP. No Nexus upload or Git release.
- [Previous verified 3.2.2 ZIP](<build/3.2.2-0660-girder/Rearranged S282 B99 Fork 3.2.2.zip>) · matched all 44 files before upgrading. Use for authorised rollback. Several 3.2.2 tests exist, so the directory matters. No duplicate backups.
- [Project history](../../CURRENT_HANDOVER.md) and [clearance study](ARTICULATED_CLEARANCE_PLAN.md) cover earlier trials. Older proposed steps and installation holds are historical.

At handover all 44 archive entries again matched disk byte for byte. Only the two DLLs, Info.json, README.txt, CHANGELOG.txt and UMM_OPTIONS.txt needed replacing. Settings.xml stayed outside the package and unchanged. Both DLLs report 3.2.3.0, product version 3.2.3.

| SHA-256 | Value |
|---|---|
| ZIP | `838497061388c1a5e693026f6874f5c898a8ea2f2ea5d7c334dddfa04b693eb9` |
| Core | `9A12CDD594AE4F43A037A3B739F642661DAADB60BEAE9AAF52AA5EE71BD58040` |
| Multiplayer adapter | `3FA7DB539190DF7ADB2568F8C6783D6A3F445EED9AD612DB35FC8465CC3A47A8` |
| Settings at handover | `424a649637e466888666b8415085ed47b1956b94407dfebaa368e28074cc7b52` |

## Design and scope

On the tight curve the front cylinder entered the fixed pilot and toolbox, and supports crossed the drivers. James sketched a narrow rigid backbone from the pilot up to the smokebox and back under the boiler into the rigid machinery. The front engine swings beneath. This work changes visual and contact meshes. Steering, axle layout and propulsion remain unchanged.

| ID | Arrangement | Specific considerations |
|---|---|---|
| 52 · s0660 | 0-6-6-0 | Original test engine. Its shortened leading-driver stud, bearing and stay fit remain exclusive to 52. |
| 41 · s08880 | 0-8-8-0 Angus | Uses the shared front treatment with Angus dimensions. The enum spelling is intentional here. |
| 40 · s02220 | 0-2-2-2-0 compact Triplex | Franklin cylinders and three engine frames. Check the pump separately. |

Only these three share the new treatment. The trapezoids are **temporarily absent for inspection**. Do not automatically restore them or strip the remaining moving frames.

### Source map

Paths relative to `RearrangedS282/`.

- `WheelArrangement.cs` · `UsesTrucklessGirder` selects 40, 41 and 52. Preserve save IDs and radio order.
- `BodyLengthPresentation.cs` · processes pilot and front support on both split detail levels. `BodyLengthMesh.cs` · `FitTrucklessNose` reshapes native deck, ribs and braces and replaces the saddle island. `BuildTrucklessGirder` generates a flanged, recessed curved web in car metres, X lateral, Y up, Z forward. Pickup starts at z8.32 to overlap the different boiler slabs. Twin webs pass around the exhaust boss near z9.86. Rear flange receives the pump lug. Keep `Fit0660Stud` specific to 52.
- Earlier curved toe sat at y1.075 above a deck at y1.0387. In **3.2.3** a continuous 390 mm sole spans x ±0.195, z10.520–11.195 at y0.980. It intentionally intersects the centre box and deck. Both cheeks blend into the bevel. Preserve this overlap. They remain separate meshes.
- `WheelRearranger.ThreeCylinder.cs` · `ApplyNoLeadingTruckFront` uses existing gear chest removal for these three. Retains moved steps, extended boards and associated contact treatment.
- `WheelRearranger.SteamConnections.cs` · `OpenFrameBoxForSteam` clears generated plate spans before `ThreeCylinderBodyCut.Apply`. The frame opening and `AddSlab` still run. Do not skip the whole method. `ArticulatedSteamRoute.cs` supplies opening geometry.
- `AirLineJoiner.cs` · `FitTrucklessPump` moves the vertical pump 160 mm inboard and 105 mm down, retains bracket feet and seats the lug. Delivery line is subdivided and turned around the exhaust. Inlet geometry follows the pump while its valve-side reference stays put. James previously had trouble moving the working control wheel. Treat inlet, outlet, brackets, reservoir ends, control and label as one installation. No horizontal conversion.
- Geometry references · `WheelRearranger.BigMallet.cs`, `WheelRearranger.Triplex.cs`, `WheelRearranger.CylinderCasings.cs` and `CylinderCasingShape.cs`. Avoid copying 0660 offsets across arrangements.
- Version sources · root `Info.json`, `RearrangedS282/RearrangedS282.csproj` Stage 3 and `RearrangedS282.Multiplayer/RearrangedS282.Multiplayer.csproj`.

## Evidence and limits

Release build completed with zero warnings and errors. Unity 2019.4.40f1 ran the isolated NoseFit fixture using the source mesh helper. Replacement girder matched across LOD0, LOD1, coarse LOD2 and player/item contact exports. Triangle crossings confirmed a seat across the full width on both pilot detail levels.

- 0660 · both casing sides against pilot and girder on straight and 776 reconstructed curve poses at both split levels. Five steam poses passed. Minimum measured clearance for **the leading stud only** was 5.85 mm and 4.18 mm at LOD0 and LOD1. This does not cover all tyres, rods or webbing.
- Angus and compact Triplex · both casing sides cleared the final girder on straight and 776 reconstructed poses each. Earlier pilot checks covered straight and two lateral extremes. Approximate face positions and scales. No equivalent full steam or wheel acceptance for these two. Extra sweeps were ad hoc Python checks outside the 0660 script.
- **Open issue** · reconstructed Triplex Franklin transverse bridge crossed the bottom of the compressor on straight and both sampled extremes. Historical scale 0.910. Confirm with current game evidence. Girder clearance does not resolve this separate pair. Raising the whole pump 45 mm crossed the native upper body in a trial. No speculative pump change shipped.
- No post-install gameplay, multiplayer session, save/reload or live control acceptance established by Codex.

### Local evidence

[Final 3.2.3 seated foot](../../build/3.2.3/seat.png) · [Earlier curved front](../../build/3.2.2-truckless/assembly.png) · [Earlier underside cutaway](../../build/3.2.2-truckless/cutaway.png) · [Triplex interference study](../../build/3.2.2-truckless/triplex.png)

Blender used partial assemblies. Orange marks the girder, teal the pump and air lines, copper the steam runs. Earlier renders predate the seated toe. The cutaway deliberately hides parts. James's original curve views under `C:\Users\james\Pictures\Screenshots` dated 2026-12-13 around 21:45–21:49 and 23:42–23:44 predate 3.2.3.

- `build/3.2.2-0660-pump/test/Assets/Editor/NoseFit.cs` and `Pump.cs` are isolated copies. Check against production before reusing after edits. Current girder outputs use **.seated** in the pump directory. Earlier .girder and .rounded files are different versions. Pilot and pump .out exports were reused because their shapes did not change.
- `build/3.2.2-coal/poses.json` contains tracks 663 and 817. Front X, Z and yaw occupy zero-based columns 6–8 for 41/52 and 9–11 for 40. `build/3.2.2-0660-nose/steam.json0` through `steam.json4` are the 0660 pipe exports.
- `build/3.2.3/render.py` generated the final preview. Local ignored assets are required. A fresh clone alone cannot reproduce this evidence.

## Resume with James

1. Check the latest report first. Logs live in `C:\Users\james\AppData\LocalLow\Altfuture\Derail Valley`. At handover the 01:51 session had rotated to `Player-prev.log`. It recorded L-061 as 0660 with four trapezoid supports across two levels and L-030 as Angus. Those are **pre-upgrade** observations. The 09:08 Player.log contained no RearrangedS282 tag or 3.2.3 string. Neither establishes a 3.2.3 run. Check timestamps and loaded version.
2. Search for `Restored/assigned`, `No leading truck`, `frame box opened`, `trapezoid boiler support`, `boiler slab` and relevant exception stacks. Expect zero generated trapezoids on the three layouts when the frame opening succeeds. A missing line alone is inconclusive.
3. James tests in DV. Useful views are the same tight curve from both sides at wheel height, underneath the front engine, then straight. Identify fixed boiler web, moving bar frame, cylinder bridge, stud, air or steam pipe before choosing a fix. Check the seat at different distances and pump connections. Prioritise the Triplex bridge if he sees contact there.
4. Keep changes local to the confirmed part. Preserve rail fit. Avoid fleet-wide changes, new hooks or a validation project. Give regular updates and show renders before installation when requested. Only install subsequent builds when authorised. Do not launch DV, select profiles or automate gameplay. Follow AGENTS.md.

## Reproduction

No rebuild needed for handoff. For future authorised changes use the repo root and a fresh output directory with existing restored dependencies.

```powershell
& 'C:/Program Files/dotnet/dotnet.exe' build RearrangedS282.Multiplayer/RearrangedS282.Multiplayer.csproj -c Release -p:Stage=3 --no-restore -o build/next-candidate/bin
```

To repeat the 0660 check against saved exports, redirect the literal file extension in memory. Keep the command-line switch unchanged.

```powershell
$check = (Get-Content Tools/NoseClearance0660.py -Raw).Replace("'girder'","'seated'")
$check | & 'C:\Users\james\AppData\Local\Python\pythoncore-3.14-64\python.exe' - --girder
```

This checks saved exports, not a newly compiled DLL. The installed ZIP was assembled from the verified previous 44-entry archive with six replacements. The standard Nexus script has separate clean-commit, receipt and release-copy requirements. Do not claim that publication workflow ran. Keep settings, debug symbols, probes and local evidence out of player packages.
