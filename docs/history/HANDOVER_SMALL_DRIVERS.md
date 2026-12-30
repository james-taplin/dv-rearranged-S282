# Small-driver layouts: handover (Rearranged S282 3.x, 0.3.0-dev)

**Scope:** arrangements at native scale or smaller (scale <= 1). Orientation only so far:
no code changed, nothing built, nothing committed. Waiting for James's screenshots.
Baseline: HEAD e27a88c (3.0.7.7-indev + load-seating fix). This worktree is on `0.3.0-dev`; I have
not created or switched a branch. A `small-drivers` branch must be created from a clean index
before the first commit, unless James names one.

## Rules in force (James, 18 Nov 2026)
Rear truck >= 0.40 m behind the drivers ahead; no leading truck behind the cylinders; no drivers
under the cab (half a single axle, or one of two trailing trucks, may sit under it; drivers stop
at the cab front, model `MaxCabGap` .35); fix with rod/gear adjustment, body length, driver scale
and placement; where drivers sit too far ahead of the cab, enlarge the wheels slightly rather than
shorten the body further. `BodyPhysicsProfile.Delta` belongs to the lengths session.

## Source of the numbers
`Validate.StructuralMatrix.ps1` ran clean (5,687 checks). `fleet-rules.json` (in
`build/runtime-trial-1.23.1/structural-matrix/`) reports **zero faults on every modelled
arrangement**. Values are car z (front +), metres. Native datums: rear bogie z 3.2, front bogie
8.0, driver radius .7121, native drive z 8.0019 / 6.3026 / 4.7495 / 3.1960 (5th/6th 1.65 / .1),
cab front .9558, native cylinders z 8.803..10.22. `cabFront` = .9558 - Delta(id).
"Cab gap" = rear driver tread edge minus cab front.

## Conventional, scale 1 (native drive group, no offset)
Rear driver z 3.196 (8-coupled) or 1.65 (10-coupled); radius .7121; cylinders 8.803..10.22.

| Id | Arrangement | cabFront | cab gap | trailing gap (options) | lead bogie lag* |
|----|-------------|----------|---------|------------------------|-----------------|
| 6 | 0-8-0 | 2.206 | .278 | - | - |
| 7 | 0-8-2 | .956 | 1.528 | 1.284 / 1.454 / 1.174 | - |
| 8 | 0-8-4 | .456 | 2.028 | .404 | - |
| 9 | 2-8-0 | 2.186 | .298 | - | pony |
| 10 | 2-8-2 (stock) | .956 | 1.528 | 1.284 / 1.454 / 1.174 | pony |
| 11 | 2-8-4 | .456 | 2.028 | .404 | pony |
| 15 | 4-8-0 | .686 | .252 | - | +.061 |
| 16 | 4-8-2 | .256 | .682 | .408 / .398 | +.061 |
| 17 | 4-8-4 | -.044 | .982 | .408 | +.061 |
| 18 | 0-10-0 | .636 | .302 | - | - |
| 19 | 0-10-2 | -.044 | .982 | .408 / .478 | - |
| 20 | 0-10-4 | -.544 | 1.482 | .408 | - |
| 21 | 2-10-0 | .636 | .302 | - | pony |
| 22 | 2-10-2 | -.044 | .982 | .408 / .478 | pony |
| 23 | 2-10-4 | -.544 | 1.482 | .408 | pony |
| 24 | 4-10-0 | .636 | .302 | - | -.589 |
| 25 | 4-10-2 | -.044 | .982 | .408 / .478 | -.589 |
| 26 | 4-10-4 | -.544 | 1.482 | .408 | -.589 |

*Lag = cylinder centre minus bogie centre; the model only rejects lag above +.25. Negative means
the bogie sits ahead of the cylinder centre.

## Conventional, 12 small (`Show12SmallDrivers`: offset 1.1, scale .84, radius .598)
Drivers z = 1.1 + .84 x {8.0019, 6.3026, 4.7495, 3.196, 1.65, .1} = 7.82 / 6.39 / 5.09 / 3.78 /
2.49 / 1.18. Full casing, so cylinders 8.494..9.911.

| Id | Arrangement | cabFront | cab gap | trailing gap | lead lag |
|----|-------------|----------|---------|--------------|----------|
| 27 | 0-12-0 | .286 | .300 | - | - |
| 28 | 2-12-0 | .286 | .300 | - | pony |
| 29 | 2-12-2 | -.294 | .880 | .406 | pony |
| 30 | 4-12-2 | -.294 | .880 | .406 | -.897 |

## Articulated and bespoke (3.0.7.5 Player.log positions, shifted by later constants)
Constants: MalletScale .75 (driver radius .534), MalletEngineGap .1, MalletCylinderClearanceGap .15
(applied to the Mallet front-engine last driver to rear cylinder), MalletTrailingGap .41,
MalletTrailingRadius .355, TriplexEngineGap .08, TrucklessEngineGap .25, FourteenTruckSpacing 1.1,
FourteenTrailingLimit z -3.905.

| Id | Arrangement | cabFront | cab gap | trailing gap | notes |
|----|-------------|----------|---------|--------------|-------|
| 37 | 2-6-6-2 Mallet | -.044 | .839 | .405 | gap accepted by James |
| 46 | 2-10-10-2 Mallet | -1.044 | .999 | .405 | ledger B: engines touch |
| 38 | 2-2-2-2-2 Triplex | -.644 | .594 | .400 | ledger B, F |
| 40 | 0-2-2-2-0 Triplex | -1.044 | .184 | - | ledger B, F |
| 47 | 2-4-4-4-0 Triplex | -1.044 | .189 | - | ledger B, F |
| 41 | 0-8-8-0 Angus | -1.044 | .189 | - | |
| 42 | 2-6-8-0 Gt. Northern | -1.044 | .194 | - | |
| 43 | 2-8-8-8-2 Erie Triplex | -1.044 | .189 | - | |
| 45 | 2-6-6-0 Mallet | -1.044 | .194 | - | |
| 50 | 4-6-6-4 Little Boy | -1.044 | 1.839 | .405 | ledger B, D |
| 39 | 4-14-4 | -1.044 | 2.199 | .400 | trucks fill the gap |

## Outliers already visible in the numbers
1. **Large cab gaps filled only by trailing trucks** (4-14-4 2.20, 0-8-4 and 2-8-4 2.03, Little Boy
   1.84, 0-10-4 and 2-10-4 1.48). They pass the model because trailing trucks exist, but ledger
   fault D (empty overhang between the truck and the cab) is the visible symptom. These are mostly
   body-length (Delta) questions, so a lengths-session matter; the model has no "overhang" check.
2. **Engine contact (ledger B)** on 2-10-10-2, the Triplexes, Little Boy and the 2-4-4-2 / 4-4-4-4.
   The model has no engine-to-engine clearance check. The accepted 2-6-6-2 uses
   MalletCylinderClearanceGap .15; the others use MalletEngineGap .1 or TriplexEngineGap .08, so
   the smallest candidate change is applying .15 to them (needs measuring first).
3. **4-10-x (-.589) and 4-12-2 (-.897) lead bogie far ahead of the cylinder centre.** Allowed by
   the rule (only "behind" fails) and the ledger shows them clean. Leave unless James flags them.
4. **Cab gaps .18-.19 on 40/41/42/43/45/47** are inside the .35 limit but the rear driver is close
   to the cab front. Tight, not a fault.

## Not covered by the offline model
2-4-4-2 (31), 4-4-4-4 (32), 2-2-2 Stirling (36), 2-6-2 Prairie (44): `FleetRules.Logged` returns
"unmodelled" for these; only runtime/Player.log values exist.
- 31/32 (`WheelRearranger.Articulated.cs`): native-scale engines (driveL scale 1). cabFront .956 /
  -.044. Ledger B (front engine's 2nd driver touches the rear cylinder block) and F.
- 36 Stirling (`StirlingLayout.cs`): driver radius is (3.2596 - .0001) / 2 = 1.63 m (boiler crown
  height), so this is a large-driver layout, not a small one; it may belong to the large-driver
  session. Driver z 5.526, carrying wheels .355 at z 10.20 and 3.10, cylinder z 9.4 length 1.05,
  cabFront 2.956.
- 44 Prairie (`WheelRearranger.PrairieSpacing.cs`): cabFront 1.456. Ledger clean; ledger check H
  (possible stray wheel behind the pony) still open.

## Validators to extend (none touched yet)
- `evidence/structural-matrix-tests/FleetRules.cs` (via `Validate.StructuralMatrix.ps1`): add
  engine-to-cylinder clearance for the articulated rows, an "overhang" check for trailing trucks
  short of the cab (ledger D), and rows for 31, 32, 36, 44.
- `evidence/driver-layout-tests`, `evidence/fourteen-spacing-tests`, `Validate.LittleBoy.ps1`,
  `Validate.CompactTriplex.ps1` for the matching geometry.
- Pre-existing failures to ignore (CURRENT_HANDOVER.md): ScotchDispatch, BodyTransitionChecks,
  RendererLifetime, AllStandard, FrontCouplingMounts (C# 5 Add-Type), and the validators that
  need runtime-trial DLLs.

## Fix log
### 4-14-4 (id 39): engine set back so the lead truck sits ahead of the cylinders (19 Nov 2026)
James's screenshot: the lead bogie's rear axle (z 9.58) sat under the cylinders (9.24..10.22). He chose
"cylinders behind the bogie". `FourteenEngineBackM = 1.05` (WheelRearranger.FourteenCoupled.cs) moves the
whole engine (cylinders, drivers, brakes, colliders, particle holders) and the trailing truck
(`FourteenTrailingLimit` now -3.905 - 1.05) back; the lead truck stays; rear lead axle is now
.41 m ahead of the cylinder front (Little Boy rule). Scale unchanged.
**Delta change (lengths session please note): `BodyPhysicsProfile` deltas[39] 2 -> 3.05**, so the cab gap
is unchanged. Saved 4-14-4 locos restore at the new length (load seating moves the tender).
Validators: FleetRules.cs gains `LeadAheadOfCylinders` (>= .41) for ids 39 and 50 (39 was -.64 before,
.41 now) and models the 4-14-4 cylinders; fourteen-spacing fixture updated for the move and checks
the .41 clearance. Stage 3 build 0 warnings / 0 errors; StructuralMatrix 5,687 (no faults);
FourteenSpacing, FourteenRendererState (312), BodyDimensions pass.
**Not passing:** `Validate.BodyRecipes.ps1` native probe stopped at "2-2-2-2-2 body recipe is
registered" (RunFarFromOriginValidation); not investigated, not obviously related (id 38, not 39).
Not game-tested.

### 4-12-2 Union Pacific (id 30): same fix (19 Nov 2026)
Model: rear lead axle was .462 m *behind* the cylinder front (bogie under the cylinders). `UnionPacificSetbackM = .9`
(in `WheelRearranger.ExpressSetback.cs`, shared with the Express): drive groups, calipers 1-6, first shoes,
sparks 1-6, cylinders (keeps the layout's -.11 lift), crosshead brackets and trailing truck move back; bogie
stays; axle now .438 ahead (rule .41). **`Delta[30]` 1.25 -> 2.15** (lengths session: note). FleetRules
enforces it for id 30 (failed at -.462 before). Stage 3 0/0; StructuralMatrix 5,687; DriverLayouts,
ExpressMountain, RearDriverFollowers, StructuralReadiness, BodyDimensions, FourteenSpacing pass.
Not game-checked; same unverified caveat as the Express (absolutely-positioned fittings may be left behind).
The 4-10-x layouts (24-26) show the same pattern in the model (-.77 m) but James has not flagged them.

### 4-10-4 (id 26) and its family 4-10-0 / 4-10-2 (24, 25): same fix (19 Nov 2026)
James's screenshot of the 4-10-4: lead bogie rear axle under the cylinders (model -.77 m). The three 4-10-x share
the mechanism, so all get `FourTenSetbackM = 1.2` (`WheelRearranger.ExpressSetback.cs`): drive groups, calipers 1-5,
first shoes, sparks 1-5, cylinders (no lift on ten-coupled), crossheads and the trailing truck (now including
`thirdRearAxle`, for the four-wheel truck) move back; bogie stays; axle .43 m ahead (rule .41).
**Delta[24..26] .32/1/1.5 -> 1.52/2.2/2.7** (lengths session: note). FleetRules enforces .41 for 24, 25, 26 (-.77 before).
Stage 3 0/0; StructuralMatrix 5,687; DriverLayouts, ExpressMountain, RearDriverFollowers, StructuralReadiness,
BodyDimensions pass. Not game-checked; fifth-driver shoes and any absolutely placed fittings are assumed to follow the drive.

### 4-6-6-4 Little Boy (id 50): rear-engine cylinders misplaced (20 Nov 2026)
James's screenshot: the second engine's cylinders sit over the front engine's third driver (about 1.2 m too far forward;
the rear drivers were right). Cause: `EnsureMalletAssets` clones the rear engine's static parts (cylinders, crossheads,
calipers, springs) once and maps them with the layout current at creation (`mallet.Rear`), then reuses them for every
later 2-6-6-2 / Little Boy / 3-driver-rear BigMallet switch. After the 1.2 m setback the two layouts differ, so whichever
arrangement was chosen first left the other's clones at its own place (the rear drive clones were repositioned each time,
the statics were not). Fix: `RemapMalletRearStatics()` re-derives each clone from its stock-pose source with the current
`mallet.Rear` whenever the cache is reused (WheelRearranger.Mallet.cs). The same stale-clone problem existed in reverse
for the 2-6-6-2 if a Little Boy was chosen first. Stage 3 0/0; LittleBoy, ArticulatedGeometry, StructuralReadiness pass;
`Validate.LittleBoy.ps1` gains a source check that fails without the remap (offline stubs cannot run the Unity transform
math, so this is structural, not geometric). **Not game-verified**: please switch 2-6-6-2 -> 4-6-6-4 -> 2-6-6-2.
`Validate.LittleBoyLinkages.ps1` already fails at HEAD before this change (its provenance script pins Mallet.cs to 46a9a72
and the wrapper hash, both superseded by the setback work); not touched.

### 1.07 m drivers on 39, 41 and 46 (20 Nov 2026, James: only these three; 37 is already .75, 42 left alone)
- `BigMalletDriverScale = .75` fixes the scale of the 0-8-8-0 (41, was .748) and 2-10-10-2 (46, was .580) in
  WheelRearranger.BigMallet.cs (`UsesFixedDriverScale`); `FourteenScale = .75` does it for the 4-14-4 (39, was .692).
- Running gear: the front cylinder face stays put, so the engines get longer to the rear. 46: rear driver 3.16 m further back
  (trailing truck follows). 39: last driver .72 m further back; `FourteenTrailingLimit` -4.955 -> -5.6766 (.405 m gap exactly);
  `FourteenLeadSpacing` 1.3 -> 1.39 so the bogie still straddles the now longer cylinders (.162 m behind the rear face,
  .165 ahead of the front, rule .15).
- Body Delta: **[39] 3.05 -> 3.77, [46] 2.0 -> 5.16, [41] left at 2.0** (James: the .029 m rear-driver move is absorbed; cab gap
  .189 -> .160). Lengths session: please note.
- Validators: FleetRules models 39/41/46 at the new scale (BigRear helper, lead2 from the formula); fourteen-spacing fixture
  rewritten for the scale change (closed-form positions; retarget comparison at the candidate scale). Stage 3 0/0;
  StructuralMatrix 5,687; FourteenSpacing 1,436; FourteenRendererState, ArticulatedGeometry/Effects, LittleBoy, BodyDimensions,
  BodyLength, StructuralReadiness, ConnectingRods pass. Not game-tested; 46 is now 5.2 m longer than stock.

### High-speed 2-8-0 / 2-8-2 / 2-8-4 (ids 12, 13, 14): drivers 15% bigger (20 Nov 2026)
Scale 1.11 -> 1.2765 (1.58 -> 1.82 m). The 1.11 limit came from the air tanks (z6.94..8.95, y1.61..2.20) above drivers
1 and 2. With the front driver held the native tank/wheel meshes (evidence/wheel-clearance-tests/measure.py) give a
-0.22 m gap, so James chose "drivers back, longer body": `HighSpeedSetbackM = 1.75` moves the whole driver group back
(measured gap +0.052 m, floor .02) while the cylinders keep their place (existing ExpressSetback translation, then a
cylinder advance of the same amount on longer rods). Front driver z 8.086 -> 6.336; the trailing truck follows the rear
driver edge, `HighSpeedTrailingSetbackM = 2.669` (setback plus the bigger wheels' own shift of that edge). Calipers 1-4 are
carried with their wheels through the rescale, sparks are re-mapped. New file WheelRearranger.HighSpeedDrivers.cs (rescale
runs right after ApplyLargeDriverClearance, leaving that method and its provenance text untouched); ExpressSetback and
CylinderAdvance (FourTenAdvance.cs, large-drivers session's file, one-line change) know the three ids. The Express (48) and
Prairie keep 1.11.
**Delta[12..14] -0.7 / 0.5 / 1.0 -> 1.969 / 3.169 / 3.669** (+2.669; lengths session: note). Cab and trailing gaps unchanged
(.305; 1.505 with .761/.931; 2.005 with .441).
Validators: FleetRules models the new scale/setback/advance; the structural-matrix 2-8-0 cab-gap table (Program.cs) updated
(it failed at 2.97 m with the old delta); measure.py gains a high-speed row that fails without the setback (-0.22) and
passes with it. Stage 3 0/0; StructuralMatrix 5,687; DriverLayouts, ExpressMountain, RearDriverFollowers,
StructuralReadiness, BodyDimensions, ConnectingRods, DeltaCompatibility, BodyLength pass.
**Not game-verified**: main rods now run about 3 m (retarget shift 1.37 in drive units); guide stretch and the Pacific/Hudson
valve gear follow the Express path but are untested at this advance. Check all three in game.

### 4-6-6-4 Little Boy (id 50): 1.2 m drivers, cab between the trailing axles (20 Nov 2026)
`LittleBoyDriverScale = .8426` (1.2 m; was `MalletScale` .75 = 1.07 m): `MeasureMallet` / `ApplyMalletGeometry` take a scale
(`MalletLayout.Scale`), so the 2-6-6-2 stays at .75. The front cylinder face still sits at 10.22 - `LittleBoyEngineBackM`
(1.2), so the lead bogie keeps its .43 m to the cylinders. The engines shorten behind that: rear driver z .13 -> -.95,
trailing axles -2.31 / -3.31. **Delta[50] 3.2 -> 3.769** puts the cab front (-2.813) on the midpoint of the two trailing
axles (the rear axle is then under the cab, the front axle ahead of it). Validators: FleetRules models the new scale and a
new cab-between-trailing-axles rule for id 50 (failed by .57 m before); Validate.LittleBoy/little-boy-tests follow the
new `MeasureMallet` signature and check scale and 1.2 m. Stage 3 0/0; StructuralMatrix 5,687; LittleBoy, Articulated
Geometry/Effects, BodyDimensions, StructuralReadiness, DeltaCompatibility, BodyLength, ConnectingRods, FourteenSpacing
pass. Not game-tested.

### 2-10-10-2 (id 46): 1.2 m drivers, stock front cylinders, cab at the trailing wheel (20 Nov 2026)
`TenTenDriverScale = .8426` (1.2 m, was `BigMalletDriverScale` .75) in WheelRearranger.BigMallet.cs; the 0-8-8-0 keeps .75.
`FrontExtra` .6 -> 0 for this arrangement, so the front cylinder face is back at the stock z10.22 (it was .6 forward); the
lead truck is untouched. Rear engine last driver z -.37 -> -4.92; the trailing axle follows at the usual .405 m gap
(z -6.29). **Delta[46] 5.16 -> 6.883** puts the cab front (-5.927) at the front of the trailing wheel (axle + .36), so the
wheel is wholly under the cab; that is .06 m beyond the usual .30 single-axle allowance, which James chose
(FleetRules lets id 46 meet the cab exactly, and fails if the wheel front is off the cab front by more than 2 cm: it was
off before). Stage 3 0/0; StructuralMatrix 5,687; ArticulatedGeometry/Effects, BodyDimensions, StructuralReadiness,
DeltaCompatibility, BodyLength, ConnectingRods, LittleBoy, FourteenSpacing pass. Not game-tested: the body is now 6.9 m
longer than stock.

### 2-6-8-0 Great Northern (id 42): 1.2 m drivers, cab corner 20 mm from the rear driver (20 Nov 2026)
`GreatNorthernDriverScale = .8426` (was the fitted .789); front cylinders and lead truck unchanged (no FrontExtra on this
spec). Rear driver z -.29 -> -1.008. **Delta[42] 2.0 -> 1.918.** Cab geometry from the native LMS mesh: the cab's lower front
corner is at z .8447 (the .9558 in the model is the collision face, .111 further forward), floor y 1.256. The rear driver's
top flange (native radius .7586 vs tread .7121) at 1.2 m reaches y 1.239, so the corner sits 65 mm behind the axle line,
20.0 mm from the flange: the wheel's rear half is tucked under the cab floor. That is deliberately outside the usual "no
driver under the cab" rule (FleetRules exempts id 42 and checks the 20 mm corner clearance instead; it failed before).
Stage 3 0/0; StructuralMatrix 5,687; ArticulatedGeometry/Effects, BodyDimensions, StructuralReadiness, DeltaCompatibility,
BodyLength, ConnectingRods pass. Not game-tested; only the cab mesh and wheel flange were measured, not the cab's other fittings
(steps, sand boxes, rod/hanger clearance under the floor).

### 0-8-8-0 Angus (id 41): 1.2 m drivers (20 Nov 2026)
`AngusDriverScale = .8426` (was `BigMalletDriverScale` .75); the front cylinders keep their .6 m advance. Rear driver z -.35 ->
-1.72. **Delta[41] 2.0 -> 3.461**, which restores the original .19 m rear-driver-to-cab gap (model .188; it was .160 at the 2.0 left
in the 1.07 m pass). Stage 3 0/0; StructuralMatrix 5,687; ArticulatedGeometry/Effects, BodyDimensions, StructuralReadiness,
DeltaCompatibility, BodyLength, ConnectingRods pass. Not game-tested.

### 4-14-4 rework (id 39), 20 Nov 2026 (James's list)
- **Trailing truck back so the cab front sits between its axles:** `FourteenTrailingLimit` -5.6766 -> -6.5642 (axles z -2.264 / -3.364, cab
  front -2.814 midway; gap behind the drivers is now 1.29 m). Drivers, Delta[39] (3.77) and all other wheels unchanged.
- **Cylinders back at the stock position:** `FourteenCylinderAdvanceM` 1.55 -> 1.05 (= the 1.05 m engine back-move), so the cylinder front face
  is z10.22 again (was 10.72) and the drivers have not moved; rods retarget by .5 + 1.05 m (was .5 + 1.55).
- **Main rod drives the middle (fourth) axle:** `DriveRetarget.Bind` gained `mainRodPivotShift` (default 0, so other callers are unchanged): the
  main rod's wheel end is moved 1.5535 drive-units rearward onto axle 4's pin (native crank phase is identical on every axle), its crosshead end
  stays, the mesh is lengthened by the same amount, the oil cup follows. **Not done: the valve gear's own crank/eccentric parts still hang off the
  native third axle**, because they are animated children of the same drive; moving them means moving the whole drive group and re-registering
  the side rods (the native 4-axle side rod is animated absolutely). Needs the valve-gear session or a decision.
- **Lead truck:** front axle 20 mm back (10.885 -> 10.865); rear axle moved to 8.747, .41 m behind the cylinders' rear face (9.157), so the
  bogie spans 2.12 m and the front axle is .645 m ahead of the cylinders.
- Validators: FleetRules (cab midway between the trailing axles, cylinders at stock, rear lead axle .41 behind the cylinders; the 4-14-4's new
  rules failed on the old layout); fourteen-spacing fixture rewritten for the new layout and the main-rod pivot (1,437 checks). Stage 3 0/0;
  StructuralMatrix 5,687; FourteenRendererState, CylinderCasings, RodRemesher, ConnectingRods, StructuralReadiness, BodyDimensions,
  DeltaCompatibility, BodyLength, ArticulatedGeometry pass. Not game-tested.

### 2-6-6-2 Mallet (id 37): 1.2 m drivers (20 Nov 2026)
`Mallet262DriverScale = .8426` (was `MalletScale` .75), passed from the dispatcher to `ApplyMalletGeometry(0f, scale)`; `MalletScale`
stays .75 as the default (the 2-6-6-0's rear-engine statics are mapped with it). Front cylinder face unchanged (z10.22), engines
shorten behind it: rear driver z 1.33 -> .25, trailing axle .03 -> -1.11. **Delta[37] 1.0 -> 2.145** keeps the .84 m driver-to-cab gap and
the trailing axle's place against the cab. FleetRules models the new scale and checks the 1.2 m diameter (failed at 1.07 before).
Stage 3 0/0; StructuralMatrix 5,687; ArticulatedGeometry/Effects/Simulation, BodyDimensions, StructuralReadiness, DeltaCompatibility,
BodyLength, ConnectingRods, LittleBoy, FourteenSpacing pass. Not game-tested.

### 4-12-2 Union Pacific (id 30): cylinders to the stock 12-small position (20 Nov 2026)
`UnionPacificSetbackM` .9 -> .8 (= `UnionPacificCylinderAdvanceM`), so the cylinders net 0 and sit where the 2-12-2 has them
(z8.495..9.912, was .1 m back); the drivers move with them (+.1 m, front driver z 7.02). New `UnionPacificTrailingSetbackM` .9 keeps the
trailing truck where it was; the lead axles (8.2 / 10.75) and Delta[30] 2.15 are unchanged (rear driver to cab .88 -> .98, trailing gap
.406 -> .506). I read "stock" as the 2-12-2 / 12-small position, not the native 10.22 face (that would be a further .41 m move: say if that
is what was meant). FleetRules checks the cylinders against the 12-small base. Stage 3 0/0; StructuralMatrix 5,687; DriverLayouts,
ExpressMountain, RearDriverFollowers, StructuralReadiness, BodyDimensions, DeltaCompatibility, BodyLength, ConnectingRods pass. Not game-tested.

### 4-12-2 Union Pacific (id 30): cylinders to the native face (20 Nov 2026, supersedes the 12-small position above)
James meant native: cylinders z8.803..10.22 (+.3085 m on the 12-small position). `UnionPacificSetbackM` .8 -> .4915 (advance stays .8) so
the cylinders net +.3085 and the drivers go forward with them (front driver z 7.33). That put the rear lead wheel 9 cm into the first driver
tyre, so (James chose) only the lead truck's rear axle moves: `UnionPacificLeadRearAxleLocalZ` .2 -> .45 (z8.45; clearance to the front driver
tyre .162, to the cylinder rear face .353). Front lead axle (10.75), trailing truck (`UnionPacificTrailingSetbackM` .9) and Delta[30] 2.15
unchanged; rear driver to cab .88 -> 1.29, trailing gap .41 -> .81. FleetRules checks the native cylinder position (and the existing lead-wheel
clearance rule keeps the 15 cm). Stage 3 0/0; StructuralMatrix 5,687; DriverLayouts, ExpressMountain, RearDriverFollowers, StructuralReadiness,
BodyDimensions, DeltaCompatibility, BodyLength, ConnectingRods pass. Not game-tested.

### 0-12-0 (id 27): cylinders at the native face, running gear with them (20 Nov 2026)
`ZeroTwelveForwardM = .3085` (ExpressSetback.cs): `ExpressSetback(0-12-0)` is -.3085, so the whole mechanism (drive group, brake gear, sparks,
cylinders, crossheads) translates forward with no cylinder advance and no retarget; cylinders now z8.803..10.22, front driver z8.13.
Body Delta .67 unchanged, so the rear driver sits .609 m from the cab (was .30): the fleet rule "rear driver within .35 m of the cab
front when there is no trailing truck" is relaxed to .62 for this loco in FleetRules (James: no length change; a slightly larger wheel
would be the rule's own remedy). The 2-12-0 (28) is untouched. Stage 3 0/0; StructuralMatrix 5,687; DriverLayouts, ExpressMountain,
RearDriverFollowers, StructuralReadiness, BodyDimensions, DeltaCompatibility, BodyLength, ConnectingRods pass. Not game-tested.

### 4-10-0 / 4-10-2 / 4-10-4: static cylinders to the native position (20 Nov 2026)
James's screenshots: the piston rod is too long for the cylinders on all three. Finding (LocoMeshSplitter.dll IL, `S282AMeshLoader.MoveCylinders`):
it only calls `set_localPosition` (never `get_localPosition`), so it SETS the cylinders' offset. `ExpressSetback`'s `MoveCylinders(.., -back)` was
therefore replaced by `ApplyCylinderAdvance`'s `MoveCylinders(0, 0, +advance)`: on the 4-10-x (no casing: the static cylinder is what you see) the
cylinders sat .9 m ahead of native while the retargeted crosshead/piston rod sits at -.3. Fix: for `IsFourTen` that call sets offset 0, i.e. the native
position (z8.803..10.22); drivers, crossheads, guides, lead bogie, trailing truck and every Delta untouched. FleetRules now models the native
cylinders (straddle .50 behind / .53 ahead of the lead axles) and fails if the source stops setting them to 0 (the earlier model had assumed the
moves added up, -.3). The 4-12-2, Express and 0-12-0 draw their cylinders from the drive-frame casing, so the static offset does not show on them
(their y lift from `MoveCylinders` is overwritten too, harmlessly). Stage 3 0/0; StructuralMatrix 5,687; DriverLayouts, ExpressMountain,
RearDriverFollowers, StructuralReadiness, BodyDimensions, DeltaCompatibility, BodyLength, ConnectingRods pass. Not game-tested: if the piston still
looks long, the next suspect is the crosshead assembly's retarget shift (.9) against the cylinder at 0.

### 2-6-8-0 Great Northern cab gap restored on 21 Nov 2026

`Delta[42]` increases from 1.918 m to 2.992 m, moving the cab back 1.074 m.
The gap is measured longitudinally from the visible lower cab front to the
rearmost driver's swept flange. The native cab datum is Z0.844734 and the
fitted flange edge is Z−1.647, so the new cab front is Z−2.147. The body recipe
owns the adjustment. The articulated engine retains its existing fit.
The structural matrix passed 5,700 checks and reports a 0.500 m visible gap.
The body-length foundation passed 13,096 synthetic geometry assertions. The
native in-game fit awaits James's check.

### 4-14-4 drivers enlarged 7% on 21 Nov 2026

The driven scale increases from 0.75 to 0.8025 for a diameter of about 1.14 m.
The first driver's longitudinal centre stays at Z7.006. The remaining six
drivers spread rearward with the same proportional pitch, and their physical
axles, brake gear and sparks follow the wheels. Body delta stays at +3.77 m.
The cylinder map retains scale 0.75, and the leading and trailing axles retain
their fitted positions. The main rod remains on axle four. The native-motion
retarget fits the main and radius rods to the fixed cylinder frame.

Stage 3 compiled. The structural matrix passed 5,703 checks. The spacing and
motion fixture passed 2,007 checks against the pre-resize source. It measured
0.777 m ahead of the first driver and 0.722 m behind the last driver using
the flange envelopes and nominal carrying-wheel radius. Game acceptance
awaits James's check of rod motion and brake-shoe clearance.

## Status
Committed: see git log (4-14-4 commit). Pushed, packaged, installed, published: no.

### Forward steam branches on the conventional 0-x-x layouts (21 Nov 2026)

The 0-8-0, 0-8-2, 0-8-4, 0-10-0, 0-10-2, 0-10-4 and 0-12-0 move the
cylinders, motion, driver set and carrying wheels 0.50 m forward from
3.0.8.6. The body recipe advances the cab front by the same amount, retaining
each cab-to-rear-driver gap. The 0-12-0 keeps its earlier 0.3085 m correction
relative to the 2-12-0.

The steam presentation reuses the 2-12-0 round elbows, with the horizontal
run directed forward from the native boiler outlet to the moved cylinder.
Both sides seat on the measured native or 12-coupled cylinder sockets.

James specified the existing pilot and step positions. The native mesh
comparison shows cylinder casing overlap there at the requested advance.
Check this fit and the pipe routing in Derail Valley. This is a source commit.
