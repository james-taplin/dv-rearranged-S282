# Articulated front clearance · 13 December 2026

## Installed girder trial · replaces the tapered saddle

Arrangement 52 only. BodyLengthMesh.Build0660Girder replaces the support island with a flanged upright, gusseted foot, and two webs around the exhaust boss connecting back to the existing boiler slab. The pump side web is narrower to clear the pump. OpenFrameBoxForSteam limits the generated supports to the rear side of the actual hinge. The moving bars and steering remain intact. ApplyNoLeadingTruckFront uses the existing gearChest path for toolbox, contacts, lid and external reload.

Stage 3 compiled cleanly. Unity 2019 isolated island and girder fixture in build/3.2.2-0660-pump/girder.log exported identical girder geometry for both split levels, player, item and LOD2 camera meshes. Tools/NoseClearance0660.py --girder passed straight plus 776 reconstructed cylinder poses per side per level. Reuses prior unchanged pilot, stud, pump and five steam mesh poses. Only the intended pump lug met the new support. No full moving frame or live control validation. Installed build/3.2.2-0660-girder, all 44 files verified. James to test in game.

## Installed 0-6-6-0 test · supersedes earlier trial dimensions

Fit0660Stud moves the bearing and stays 40 mm inward and the outer end 90 mm inward overall. Unity isolated native body test in build/3.2.2-0660-pump/stud.log selected seven detailed and five coarse islands. FixedChassis keeps their stock z, correcting the shifted preliminary estimate. Tools/NoseClearance0660.py --installed-fit uses those local exports. Minimum separation to the inner wheel plane excluding the axle was 5.85 and 4.18 mm respectively over straight and 776 reconstructed poses.

The older coal lab subtracted a face offset from a socket already recorded at the top, producing a false pump clash and fixed corridor y1.798. The layout 52 fixture in build/3.2.2-0660-nose/LabProgram.cs uses the recorded top directly and reproduces y1.641. Its 34 checks passed. Ten steam meshes on straight and four lateral extremes showed no proper triangle crossings with either split level of the pump, input and output pipes, pilot or support. Keep this socket correction when adapting the fixture. This does not certify all moving gear or runtime interaction.

Stage 3 build had zero errors or warnings. Installed from build/3.2.2-0660-test with all 44 files verified. James to test the original bend, opposite direction, control wheel and return to stock. No fleet rollout yet.

## Checkpoint 4 · pilot and smokebox support in source

BodyLengthPresentation uses its existing mesh replacement and restoration path for the two split pilot and saddle levels on arrangement 52. BodyLengthMesh.Fit0660Nose uses the measured deck, side ribs, braces and support islands, also covering matching LOD2 camera, player and item surfaces. The rear deck edge moves forward 388 mm. The ribs shorten above the lower pilot and the braces move forward 115 mm. The outer saddle webs incline inward from the upper seat. The centre still meets the compressor lug. The beam, coupling, chain, hoses and steering are unchanged. This is a fixed relief, without an added sliding mechanism.

Local build/3.2.2-0660-pump/nose.log records the Unity 2019.4.40f1 edit-mode fixture using the extracted production island grouping and fit on native car-space triangle exports. It changed five islands per pilot, one per support, six per player and item mesh and four on LOD2. Tools/NoseClearance0660.py --nose-fit found no reversed nondegenerate faces or moved vertices from z11.22 forward. Both moved step feet and the compressor lug meet their seats at both split levels. Both reconstructed casings cleared pilot and support on straight and all 776 sampled poses per side and LOD. These are triangle crossing checks, not minimum gap measurements. They exclude the full conversion lifecycle, other steam gear and gameplay. The fixture uses the prior moved pump export. The separate --trial fastener treatment remains unimplemented.

The combined Stage 3 core and MP build succeeded without warnings or errors in build/3.2.2-0660-nose/bin. No ZIP, installation or gameplay. James to assess the deck, support and compressor from the original angles once an installation is requested.

## Checkpoint 3 · inboard compressor candidate

James suggested inboard or horizontal placement with the existing control retained. Horizontal longitudinal poses tried in both orientations at x .405 and z 9.975 put the unit near the swinging exhaust joint, through the outlet or against the body. Other horizontal positions remain possible. The upright trial clears the sampled casing with 160 mm inward and 105 mm down. The 140 mm inward trial still crossed it. No fore/aft move. Retain the original inlet transform, control, label and tank-side geometry. Both native external prefabs locate C_BrakeCompressor at (.90556, 2.45516, 9.91857).

AirLineJoiner now fits the three split meshes for 52 before its usual tank connections. The steam frame cut removes the original inner panel. The forward mounting lug extends to seat on the remaining smokebox support. Preserve that seat when tapering the foot. The delivery run turns in after the last plate and drops past the saddle arm. Geometry only, no new control mover.

Stage 3 core and multiplayer compiled cleanly in build/3.2.2-0660-pump/bin. Local Unity 2019.4.40f1 test.log shows PUMP PASS 0 and 1. Extracted fit method and clipper on native triangle exports, mirrored test transforms and immediate editor disposal. Two fit/restore passes per LOD returned original mesh references. Tools/NoseClearance0660.py --pump-fit checks those local exports. Both ports meet, upper inlet vertices and tank stub stayed fixed, both pump LODs cleared the reconstructed detailed right casing in five poses. Sampled saddle-arm distances are an estimate only. Full steam mesh, final bracket, live control interaction and transitions require further verification. Prior --trial geometry for pilot, saddle and small fitting is still offline only. No package or install.

James's 21:45–21:48 views of the 0-6-6-0 show an exposed outer cylinder and severe interference on the opposite side. An exposed cylinder is plausible. A cylinder passing through a solid deck is a failure. James also reports frame/wheel and compressor contact. Identify the individual mesh faces before cutting anything.

## Prototype guidance

* [B&O Old Maude](https://loco-info.com/locomotive/14523?lng=en&t=) is the truckless 0-6-6-0 compound reference. [ALCO practice, illustrated in 1914](https://familygardentrains.com/primer/prototype/mallets/mallets_science/mallets_science.htm) describes hinged engine frames, larger forward low-pressure cylinders and sliding boiler supports. On some truckless designs the foremost bearing was normally unloaded. A leading carrying truck is unnecessary for articulation.
* [Union Pacific's 4014 reassembly](https://www.up.com/news/heritage/steam-update-1-29-2019) shows the separate front engine of a simple articulated. [Railway Age, 1941](https://www.railwayage.com/wp-content/uploads/2023/11/RailwayAge1941UPBigBoy.pdf) describes its vertical hinge, boiler support and integral pilot/bumper beam. [UP's frame account](https://www.up.com/news/heritage/steam-update-01-03-2018) explains flexible services. Use the mechanical division as guidance. Neither example establishes clearance on DV curves or dictates an S282 compressor mount.

## Baseline

Installed 3.2.2 core 51A8E3D9. Player.log gives pin z 5.52 and cylinder front z 11.08 m. BodyPhysicsProfile and WheelRearranger.BigMallet retain the December truckless changes (+500 mm cylinder, +250 mm drivers). The 50 mm step allowance explicitly permits platform overlap. WheelRearranger.EngineSteer fits both engines relative to the car. Keep that difference from the prototypes and preserve the existing shared pin, axle fit and separate carrying steering.

Peak absolute front-engine centreline displacement relative to the car, in mm, calculated from the [earlier offline sweep](../../evidence/coal-curve-3.2.2/README.md). In build/3.2.2-coal/poses.json layout 52 take max abs(run[6] + z × sin(run[8] in degrees)) over both directions per track, then convert metres to mm.

| Track | Leading driver z 8.68 | Pump region z 10.155 | Cylinder front z 11.08 |
| --- | ---: | ---: | ---: |
| 663 Road 24 | 43 | 116 | 162 |
| 817 CP A-03-L | 56 | 152 | 212 |

These are independent extrema from reconstructed planar poses. They exclude casing width and longitudinal corner sweep. They are neither measured penetration nor identification of the photographed pose.

## Trial order

1. Fit the current 0-6-6-0 on straight track first. Reuse the existing native split-mesh exports and steering poses. Check drawn triangles for casing and valve chest against deck, box, steps and pump, and tyre, counterweight and rods against frame and suspension. Record the offending pair and pose. Separate any neutral overlap from additional curve interference. Check both bends including entry and exit and sample the crank cycle at worst poses.
2. Preserve BindSplitArticulatedFrame, which already splits both side bars at the hinge and assigns them to their engines. Identify the actual wheel contact before editing any frame. Inspect the inner box and fixed pilot structure separately. Keep the smokebox and upper walkways on the body. Trial a sliding saddle with enough engagement at both extremes.
3. Trial a shortened or scalloped rear edge on the fixed pilot deck with a moving apron beneath the cylinders. Keep the step and buffer supports continuous. If the ladder crosses the sweep, move its lower portion with the apron and provide a clear landing at the top. If a whole moving beam is needed, first measure its separation from the native buffers, coupler, chain, hoses, contacts and grab points. WheelRearranger.MoveArrangementPilot explicitly preserves committed mounts. Fat Fellow's longitudinal offset is no proof of dynamic yaw support. Reject a detached visible coupling. Keep physical anchors, saved spans and multiplayer state unchanged in this trial.
4. Distinguish pump casing, bracket and delivery line. Reroute just the fouling line if sufficient. Otherwise raise or move the complete fixed mounting aft to the nearest clear position and refit its connections. Check against the walkway, steam route and smokebox. Only revisit cylinder setback if straight overlap survives the deck changes.
5. Require clear visible surfaces, continuous supports and aligned coupling hardware, unchanged rail fit and pin closure, and clean return to straight and stock. Check relevant LODs. Then transfer the rule to the 0-8-8-0, compact triplex and one representative each with a single axle and paired truck. Derive relief per layout. Reuse existing pose data for remaining layouts. James checks the same bend from above, head-on and low alongside, then the opposite bend and a coupled front end.

## Checkpoint 1 · casing baseline

[Offline witness script](../../Tools/NoseClearance0660.py) uses the native LOD0 car-space triangles, logged 484 mm step shift, source scale, rounded 11.08 m face and earlier reconstructed poses. Both casings cross the pilot frame even straight at y 0.972–1.039 m. At the two lateral extrema on each of Road 24 and CP A-03-L the inside casing also crosses the front boiler support and, on the pump side, the pump itself. No step or toolbox crossing found in these five samples. An initial fixed-bar assumption produced false positives, corrected by applying the existing engine pose. These are proper triangle crossings on reconstructed parts, not a full fitted export, minimum-distance proof or wheel test. Next isolate the wheel contact and distinguish deck from lower pilot bracing. No production change, build, installation or gameplay validation.

## Checkpoint 2 · offline geometry trial

Run Tools/NoseClearance0660.py with and without `--trial`. Replaying the compact barrel correction retains the checkpoint 1 findings. Both long pilot ribs extend back to z9.806 beside the cylinders. The outboard deck also crosses the casings. The split bars have 77.1 mm lateral separation from the three native wheel faces excluding axles. A 72-triangle transverse fitting on the right of s282a_body maps to z8.595–8.647 after the extension. Its outer end crosses the first driver at 28 of 60 samples (five poses × twelve phases). This is a candidate for one clash, not identification of every visible frame issue.

Shortening the shank by 130 mm leaves the heads intact and cleared those samples. Trial outboard deck and rib relief leaving the beam fixed and tapering the saddle foot to 76% width cleared the tested casings. The initial 960 mm aft pump move introduced wheel contact. Adding 230 mm lift cleared both wheel and casing samples and showed no crossing with the native board. These are exploratory dimensions only. The raw body includes a box opened at runtime ahead of z4.362 for this locomotive. Check the actual fitted slab, replacement plates, guide, boiler, pump connections, retained supports and contacts before selecting a mounting. Avoid squashing pilot details in production. No installed or production changes.

### Compressor control and pipe constraints · before production

James flagged prior wheel movement problems. Treat the pump, inlet, delivery pipe, reservoir connections and working valve as one installation. Prefer keeping the valve, label and valve-side inlet at their native position if clear and accessible. Identify the actual valve seat and both pump ports in car space. Keep the inlet transform at its native position if only the pump end is rerouted. If the wheel must move, preserve its seat relative to the valve housing, use the existing UpdateExternalControlPositions / MoveControl / MoveJointed path and derive the label and control from the same captured displacement. Never drive these from engine yaw. The runtime joint count combines lubricator and compressor.

The 2-12-x StretchForward method cannot simply take the trial offset. The output mesh spans 1.074 m longitudinally at both LODs. A 0.960 m setback would leave only 0.114 m and miss the 0.230 m rise. AirLineJoiner addresses tank ends only. Measure the shortest feasible move with the lines fitted, preserve port orientation and pipe bore, and reroute intervening bends before ApplyAirLines. Check the separate left line at LOD0 and the shell stub at LOD1. Check restoration, external reload, repeated switching, wheel off/on, label and interaction alignment. Keep the aft/raised trial provisional. No production changes.
