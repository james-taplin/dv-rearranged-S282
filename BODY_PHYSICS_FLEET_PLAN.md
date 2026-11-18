# Body length and native physics plan — 13 November 2026

James approved implementation of the complete table below after the initial
read-only plan. Stage the next build only; do not install it. James is testing
installed 3.0.2-indev. All lengths below are design targets, not claims of visual
or gameplay acceptance. The six original cases remain the comparison baseline.

James subsequently authorised geometry-derived engineering estimates for the
boiler, gear, rods, frames, boxes, axles and wheels in this build, superseding
his earlier instruction to wait for component reference weights. Use explicit
material/wall assumptions and preserve the stock mass anchor; do not label
estimated construction as measured historical data. Implementation, extracted
native values and validation are in BODY_PHYSICS_3_0_3.md.

## Fleet map

**Superseded on 18 November 2026 (fleet appearance rules):** about 25 deltas
below changed when James's fleet rules were applied (commits 4bca6d6,
b144009). `RearrangedS282/BodyPhysicsProfile.cs` is now the authority, and
`evidence/structural-matrix-tests/FleetRules.cs` explains each value. The
table and dated notes below are kept as history.

IDs are stable `WheelArrangementType` values. All 51 occur exactly once: 12
shortened, 8 retaining their existing length, and 31 lengthened (13/7/31
after the high-speed 2-8-0 change below).

18 November 2026: the 4-6-4 Hudson moved from 0 m to +1 m. In game at 0 m
its four-wheel trailing truck sat under the cab. It shares the 4-8-4
Northern's truck (`ShowFourTrailingWheelsFor10Coupled`, axles z -2.7/-3.7),
so it now takes the Northern's stretch. `Validate.StructuralMatrix.ps1`
checks that truck's rear axle against the native trailing-axle seat.

18 November 2026: the 0-8-0 switcher moved from -0.5 m to -1.25 m. James
found it too long and asked for the cab just behind the last driver. Measured
native rear driver z3.200 (r .712) and cab front z.956 give a 1.03 m gap at
-0.5 m and 0.28 m at -1.25 m. -1.5 m was rejected: low firebox/ashpan
geometry then enters the rear tyre by about 0.27 m.

18 November 2026: the high-speed 2-8-0 moved from 0 m to -0.7 m, so the cab
sits about 30 cm behind the rear driver as James asked. After
Show8BigDrivers and the 1.11 reservoir-clearance scale, the rear driver is
at z2.752 with radius .790, so the gap was 1.01 m and is now 0.31 m. The
reservoirs are shortened lengthwise only, so their clearance above the
drivers does not change.

18 November 2026: the 2-10-0 Decapod moved from +1 m to +0.32 m so the cab
sits 30 cm behind the rear driver, as James asked. Its fifth driver
(cloned fourth wheel) is at z1.650, radius .712; the gap was 0.98 m and is
now 0.30 m.

18 November 2026: the 2-12-0 moved from +2 m to +0.67 m (James: the same
30 cm cab gap). Show12SmallDrivers puts the sixth driver at z1.184, radius
.598; the gap was 1.63 m and is now 0.30 m. The low ashpan point
(native z1.371, y1.00) clears the smaller tyre by about 3 cm (native-mesh
estimate).

18 November 2026: the 2-4-0 moved from -1 m to -0.5 m. At -1 m the cab
clipped the rear driver: Show4Drivers (scale 1.42 at z-3.935) plus the
.14 m rearward main-rod spacing put driver 3 at z2.669, radius 1.011, so the
tyre ends at z1.658 while the cab front was at z1.956 (0.30 m overlap). At
-0.5 m the cab front sits 0.20 m behind the tyre, as James asked.
Superseded the same day at James's request: the 2-4-0 is back at the approved
-1 m. Its driver group now sits 0.36 m forward of the native rod length
(main-rod spacing -0.36, shortened main and radius rods), which gives the
same 0.20 m cab gap.

18 November 2026: the 2-6-6-0 Mallet moved from +0.5 m to +1.71 m, so the cab
overlaps the rearmost driver by only 10 cm, as James asked. MeasureBigMallet
puts that tyre's rear edge at z-0.855 (logged in game: last driver -0.22,
1.26 m drivers); the cab front moves from z0.456 (1.31 m overlap) to z-0.754.

18 November 2026: the 4-4-4 Reading moved from -0.5 m to +0.95 m. James wanted
only the rear trailing axle just under the front of the cab; the whole truck
(axles z1.15/-0.30, radius .442) was under it. The truck cannot move forward
(0.21 m to the rear driver tyre at z1.798), so the cab moves back by the
1.45 m truck wheelbase. The rear axle now sits 0.31 m behind the cab front,
where the front axle was, and the front wheel clears the cab by 0.70 m.

18 November 2026: the 4-6-2 Pacific moved from -0.5 m to +0.55 m. James wanted
the cab moved back so the trailing truck is just under its front. Both truck
options put the axle at car z0.10, which was 1.36 m behind the -0.5 m cab
front; it is now 0.31 m behind it, as on the Reading.

| Body delta | IDs and arrangements |
|---|---|
| -2 m | 36: 2-2-2 Stirling Single prototype |
| -1.25 m | 6: 0-8-0 switcher |
| -0.7 m | 12: high-speed 2-8-0 |
| -1 m | 0: 4-4-0 American; 1: 4-4-2 Atlantic; 3: 4-6-0 Ten-wheeler; 34: 2-6-0 Mogul; 35: 2-4-0 |
| -0.5 m | 9: 2-8-0 Consolidation; 44: 2-6-2 Prairie; 49: 4-6-2 Scotch Glider |
| 0 m | 7: 0-8-2; 10: 2-8-2 Mikado; 15: 4-8-0 Twelve-wheeler; 31: 2-4-4-2 articulated; 33: unpowered 4-0-4; 38: 2-2-2-2-2 triplex; 40: 0-2-2-2-0 triplex |
| +0.32 m | 21: 2-10-0 Decapod |
| +0.67 m | 28: 2-12-0 |
| +0.5 m | 8: 0-8-4; 11: 2-8-4 Berkshire; 13: high-speed 2-8-2; 16: 4-8-2 Mountain; 18: 0-10-0 switcher |
| +1.71 m | 45: 2-6-6-0 Mallet |
| +0.95 m | 2: 4-4-4 Reading |
| +0.55 m | 4: 4-6-2 Pacific |
| +1 m | 5: 4-6-4 Hudson; 14: high-speed 2-8-4; 17: 4-8-4 Northern; 19: 0-10-2 Union; 22: 2-10-2 Santa Fe; 24: 4-10-0 Mastodon; 32: 4-4-4-4 articulated; 37: 2-6-6-2 Mallet; 47: 2-4-4-4-0 triplex; 48: 4-8-2 Express |
| +1.5 m | 20: 0-10-4; 23: 2-10-4 Texas; 25: 4-10-2 Southern Pacific; 26: 4-10-4; 42: 2-6-8-0 Great Northern |
| +2 m | 27: 0-12-0; 29: 2-12-2; 30: 4-12-2 Union Pacific; 39: 4-14-4; 41: 0-8-8-0 Angus; 43: 2-8-8-8-2 Erie; 46: 2-10-10-2 Mallet; 50: 4-6-6-4 Little Boy |

## Geometry and conversion contract

Preserve each arrangement's running gear, wheel radii/spacing, rods and bogie
positions. Hold its front end at its existing arrangement baseline. Resize the
barrel and move cab/firebox, controls, collision and rear coupling coherently.
Do not scale running gear to follow the body. Any later wheelbase alteration is
a separately justified movement of complete groups or bogies.

Check firebox support, rear overhang, LODs, dome opening, rear frame and tender.
Seven existing no-leading layouts (6, 7, 8, 18, 19, 20, 27) move the pilot/front
anchor -0.47 m. Their recipe metadata must account for that existing movement;
do not force every arrangement to the stock 12.225 m front anchor or assume
every final coupling distance is 13.56 m plus the body delta. Other articulated
arrangements have separate existing baselines.

Manual conversions require a normal fully assembled S282 and its tender,
closed regulator, stationary/repaired/settled condition, free tender far end,
and clear movement space. Retain the native joint and hose partners. Do not
reposition wagons. Current supported movement stays wholly within one native
track segment and rejects ends/junction crossings and incompatible curves.
Physical multiplayer and standalone unique recall remain unsupported.

The 2-2-2 still has the existing 2.8 m driver and unfinished hidden rod mechanism.
An authored Stirling body/cab/mechanism is a later asset project. Optional Car
Changer can supply authored visuals; it does not replace axle/motion, physical
length or boiler simulation ownership. No new dependency is justified here.

## Native physics design

1. Add versioned per-arrangement physical profiles. Keep the stock Mikado an
   exact baseline; distinguish body dimensions, boiler parameters, machinery,
   dry mass and rated working mass. Zero body delta does not imply identical
   machinery mass. Keep the unpowered novelty's established policy explicit.
2. Derive boiler storage from native cylinder dimensions and capacity multiplier:
   `V_litres = pi * (D/2)^2 * L * capacityMultiplier * 1000`. Add the measured
   barrel delta to native boiler length; never scale by coupling distance.
   Update volume, length/diameter aspect ratio, thermal loss area, spawn water
   quantity and the native pressure vessel coherently. Extract actual S282
   prefab values before assigning litres; class defaults are not measurements.
3. Separate stored steam/water reserve from continuous steam production. The
   same firebox/grate retains native heat input, fuel consumption, airflow and
   pressure/safety limits. A longer boiler alone is not evidence for more coal
   burn or sustained output. Future firebox/heating-surface upgrades need their
   own dimensions and heat/air/vent calibration.
4. Use a component mass ledger anchored to the native 111 t dry baseline and
   existing approximately 124 t rated working reference. Account for shell,
   tubes, frame, wheels/engines and fixed cab/firebox; count resource mass once
   through the native controller. Tender machinery belongs to the tender. A
   whole-vehicle length multiplier or Whyte notation is not a measured mass.
   Obtain defensible dry mass per metre and machinery data, recording estimates
   and uncertainty. Set per-instance `TrainMassController.CarMass` through the
   verified private setter and call public `UpdateTrainCarMass`; do not edit
   shared vehicle types. Respect native body/bogie mass distribution when
   deriving centre of mass and axle-group loads.
5. Separate fixed rated design mass at a documented fill from current native
   mass as water/coal change. Replace the common 124 t reference in adhesion,
   cylinder calibration and reporting only when profiles are calibrated.
   Preserve native rails/sanding/slip/slide. Boiler length does not multiply
   cylinder force. Existing visible bore/stroke/count and compound accounting
   remain authoritative; every engine draws from one finite native boiler.
6. Live conversion conserves water/steam mass, enthalpy, firebed coal, damage and
   controls. Solve equilibrium using the new native vessel volume. Reject a
   shortened vessel that cannot contain the existing contents safely. Restoring
   stock restores parameters, not earlier consumables. Roll back atomically.
7. Restore profile capacity before native boiler save restoration, dimensions
   before saved couplings, then presentation. Native saves reconstruct mass from
   pressure and normalized water level, making ordering essential. Version and
   validate physics metadata. A 3.0.2 body save without physics metadata retains
   legacy physics until deliberate conversion; never silently create water.

## Implementation and validation sequence

The initial recommendation was to finish James's six-case polish acceptance,
extract the native baseline once, implement physics on those six, then expand
body families. James subsequently requested the entire table in the next staged
build. Implement the same foundations first and cover every table entry; pause
for concrete missing measurements or incompatible native behavior rather than
guessing values to satisfy the wider scope.

Use existing exact-export readers and native fixtures. Validate the measured
baseline once. Include the seven no-leading pilot cases, intermediate and extreme
lengths, powered tender/compound accounting, old/new saves, conservation,
failure rollback, stock restoration and second-car isolation. Run inexpensive
51-profile numeric checks and bounded representative native integration checks.
Keep offline numerical/geometry evidence distinct from James's gameplay and
visual acceptance. One integrated repair build; rebuild only for a concrete
source correction or failed build. Stage only; no installation or DV control.

## Evidence and limits at plan approval

Read installed native `Boiler`, `WaterPressureVessel`, `BoilerDefinition`,
`Firebox`, `FireboxDefinition`, `TrainMassController` and current mod physics.
Read-only decompiles are retained privately under
`build/physics-plan-20261113/native` and existing native validation directories.
Native boiler caches volume, aspect ratio and thermal conductance at construction;
native saves contain pressure and normalized water. Firebox caches fuel/heat
limits. Native mass controller adds resources to per-instance dry mass and
distributes half to the body and half to bogies while on track.

At approval, actual S282 prefab boiler values and a component dry-mass ledger
had not been extracted. No accurate new litre/tonnage figures were claimed.
Installed 3.0.2-indev still uses previous mass and boiler physics.
