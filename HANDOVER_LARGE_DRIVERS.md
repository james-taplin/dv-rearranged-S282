# Large-driver layouts (3.x fleet) — handover

Session: large-driver layouts. Started 19 November 2026 on 3.0.7.7-indev
(source `e27a88c`, `0.3.0-dev`). **Status: orientation only. No code changed,
nothing committed.** Waiting for James's screenshots and instructions.

Branch: `large-drivers`, worktree `B:\GitHub repoearranged-s282-large-drivers` (cut from 7a0acad, since the lengths session committed 4-6-4/4-6-0 lead-bogie widening to `0.3.0-dev`, which changes the 4-6-x lead rows below: rear axle .95/.95, front axle 2.85 on ids 3 and 5).

## How the numbers below were made

`evidence/structural-matrix-tests/FleetRules.cs` models every arrangement in
car z (front +). I ran a scratch copy of it (scratchpad, not in the repo) that
also prints driver, lead and cylinder positions, against current source.
Result: matrix passes, 5,687 checks, **0 fleet faults**. All values are metres in
car z; `cab` = cab collision front z after `BodyPhysicsProfile.Delta`
(`0.9558 - Delta`). Driver radius = scale x 0.7121 tread radius.

Gap definitions (same as `FleetRules.Evaluate`):
- cab gap = rear driver axle z - radius - cab front (must be >= 0, <= 0.35 when no trailing truck)
- trailing gap = rear driver axle z - radius - (truck axle z + truck radius) (needs >= 0.40)
- lead lag = cylinder centre z - bogie mid z (rule: <= 0.25 behind; negative = bogie ahead of centre)
- cylinders: rear..front span z; lead axles z listed front, rear

## Large-driver arrangements

Scale groups: `Show4Drivers` 1.42, `Show6Drivers` 1.2879, `Show8BigDrivers`
1.198 rescaled to 1.11 by `ApplyLargeDriverClearance`, Scotch 1.335,
Prairie 1.2879 rescaled to 1.11. Every other `driveR.localScale` in
`WheelRearranger.cs` is 0.84 (small drivers, not mine). Articulated bodies
(Mallet/Triplex/Little Boy/4-14-4) use their own geometry files and were not
audited here (see Gaps).

| id | Arrangement | Scale | Drivers (axle z, front to rear) | Cylinders rear..front | Lead axles z | Lead lag | Trailing (axle z; gap behind drivers) | cab | Cab gap | Delta |
|----|-------------|-------|--------------------------------|-----------------------|--------------|----------|----------------------------------------|-----|---------|-------|
| 0 | 4-4-0 American | 1.42 | 5.825, 3.169 | 8.565..9.982 | 10.60, 8.30 | -0.176 | none | 1.956 | 0.202 | -1.00 |
| 1 | 4-4-2 Atlantic | 1.42 | 5.465, 2.809 | 8.565..9.982 | 10.60, 8.30 | -0.176 | vanilla .67 (.598); small .67 (.688); alt .95 (.408) | 0.806 | 0.992 | +0.15 |
| 2 | 4-4-4 Reading | 1.42 | 5.465, 2.809 | 8.565..9.982 | 10.60, 8.30 | -0.176 | .95 / -.50 (.408) | 0.006 | 1.792 | +0.95 |
| 3 | 4-6-0 Ten-wheeler | 1.2879 | 6.017, 4.017, 2.016 | 9.237..10.654 | 10.60, 9.10 | +0.096 | none | 0.856 | 0.243 | +0.10 |
| 4 | 4-6-2 Pacific | 1.2879 | 6.017, 4.017, 2.016 | 9.237..10.654 | 10.60, 9.10 | +0.096 | vanilla .10 (.469); small .10 (.559) | 0.396 | 0.703 | +0.56 |
| 5 | 4-6-4 Hudson | 1.2879 | 6.017, 4.017, 2.016 | 9.237..10.654 | 10.60, 9.10 | +0.096 | .17 / -.83 (.569) | -0.044 | 1.143 | +1.00 |
| 12 | 2-8-0 High-speed Consolidation | 1.11 | 8.086, 6.200, 4.476, 2.752 | 8.975..10.392 | 10.55 | n/a (pony) | none | 1.656 | 0.305 | -0.70 |
| 13 | 2-8-2 High-speed Mikado | 1.11 | same | same | 10.55 | n/a | vanilla .67 (.761); small .67 (.931) | 0.456 | 1.505 | +0.50 |
| 14 | 2-8-4 High-speed Berkshire | 1.11 | same | same | 10.55 | n/a | 1.16 / -.02 (.441) | -0.044 | 2.005 | +1.00 |
| 48 | 4-8-2 Express | 1.11 | same | same | 10.75, 9.45 | -0.416 | vanilla .67 (.761); small .67 (.931) | 0.496 | 1.465 | +0.46 |
| 34 | 2-6-0 Mogul | 1.2879 | 6.497, 4.317, 2.136 (rod -0.30, pitch .18) | 9.237..10.654 | pony 10.55 | n/a | none | 1.006 | 0.213 | -0.05 |
| 35 | 2-4-0 | 1.42 | 6.025, 3.169 (rod -0.36, pitch .20) | 8.565..9.982 | pony 10.55 | n/a | none | 1.956 | 0.202 | -1.00 |
| 49 | 4-6-2 Scotch Glider | 1.335 | 6.017, 3.944, 1.870 | 9.355..10.772 | 10.60, 9.32 | +0.104 | vanilla -.02 (.409); small -.02 (.499) | 0.256 | 0.663 | +0.70 |
| 44 | 2-6-2 Prairie | 1.2879 to 1.11 | **not modelled** (hand estimate: 6.90, 4.97, 3.00 from the formulas in `FleetRules.Conventional`; cab gap about 0.75) | not modelled | pony | n/a | not modelled | 1.456 | est. 0.75 | -0.50 |

Delta column is `BodyPhysicsProfile.deltas[id]` (lengths session owns it); each value is cross-checked against the validator's `cab` (0.9558 - Delta).

Notes on levers per arrangement (what code can move what):
- Rod/drive retarget (`RequestedDriverRearwardM`, clamp -0.40..+0.25) exists only
  for ids 34, 35, 0, 44 (`DriverLayout.Supports`). It is **not available** to
  4-4-2/4-4-4 (1, 2), the 4-6-x family (3, 4, 5, 49), or the 2-8-x/4-8-2 big
  group (12, 13, 14, 48). Current values: Mogul -0.30, 2-4-0 and 4-4-0 -0.36
  (margin 0.04-0.10 m to the clamp), Prairie +0.12.
- `ScaledLeadBogieRearAxleZ`: 4-6-0/4-6-2/4-6-4 1.10, Scotch 1.32 (comment says
  only the rear axle and its frame move).
- Scotch trailing shift `ScotchTrailingShiftM` -0.12.

## Clearance checks, all against James's fleet rules

All 14 modelled arrangements above pass the model today. Margins that matter:

- Trailing truck under the cab (single axle limit 0.30, stock 2-8-2 depth):
  Pacific vanilla 0.296 (margin 4 mm), Scotch 0.276 (margin 24 mm). Tight but
  legal; any further cab move forward on these two breaks the rule.
- Trailing gap to drivers (limit 0.40): Scotch vanilla 0.409, Atlantic alternate
  0.408, 4-4-4 0.408, 4-8-2 vanilla/small 0.761/0.931. Scotch vanilla has 9 mm
  of margin.
- Cab gap with no trailing truck (limit 0.35): 2-8-0 HS 0.305, 4-6-0 0.243,
  Mogul 0.213, 4-4-0/2-4-0 0.202. All inside, none needs a wheel increase yet.

## Outliers already visible in the numbers

1. **Prairie (44) is not modelled** by `FleetRules`, so none of its rules are
   enforced. The estimate above looks fine for drivers; its trailing truck,
   pony and lead-to-cylinder relation are unchecked. First candidate to add
   to the model (it has all three scale steps: 1.2879 -> 1.11, +0.8 forward
   spacing, rod +0.12).
2. **4-6-0 (3), Pacific (4), Hudson (5), Scotch (49): lead bogie rear axle
   sits behind the cylinder rear face** (9.10 vs 9.237, i.e. 0.137 m behind;
   Scotch 9.32 vs 9.355, 0.035 m). They pass only because the model judges the
   bogie midpoint (lag +0.096/+0.104 against a 0.25 allowance). James's
   wording is "no leading truck behind the cylinders"; if he reads a single
   axle as the truck, the 4-6-x family is the outlier, not the 4-4-x (rear
   axle 0.265 behind the rear face there but lag negative) or 4-8-2 (rear axle
   inside the span).
3. **4-6-x family has no rod retarget**, so a driver/cab fix there can only
   use body delta (lengths session), wheel scale, or extending
   `DriverLayout.Supports` (touches the Walschaerts/rod mesh code; large).
4. **Mogul and 2-4-0 use 75-90% of the rod clamp** (-0.30, -0.36 of -0.40).
   Little room left if the screenshots show they need to go further forward.
5. **Pony-to-first-driver spans** (ledger pattern G): 2-4-0 4.53 m, Mogul 4.05 m,
   2-8-x about 2.5 m. Mogul/2-4-0 fronts read stretched. The existing
   -0.30/-0.36 already pulled drivers forward 0.30/0.36 m; they still have the
   longest spans in the fleet.
6. **Wide cab gaps with trailing trucks** (Reading 1.79, HS Berkshire 2.0,
   Express 1.47, Pacific 0.70) are intended: a trailing truck fills them. Not
   treated as faults.
7. **Scotch trailing gap 0.409 and Pacific under-cab depth 0.296** are within
   9 mm / 4 mm of their limits (see above).

## Validators and where each rule lives

- `evidence/structural-matrix-tests/FleetRules.cs`: fleet rules model; run by
  `Validate.StructuralMatrix.ps1` (enforced in `Program.cs`, writes
  `fleet-rules.json`). Unmodelled: 31, 32, 36, 44. Native datums are
  hard-coded there; scale constants are checked against source by string match.
- `Validate.DriverLayouts.ps1` / `evidence/driver-layout-tests`: pitch layout
  and rod geometry for ids 34/35/0/44.
- `Validate.ConnectingRods.ps1`: main-rod spacing (1.18 M checks; includes
  `RequestedDriverRearwardM` and the retarget).
- `Validate.ScotchGlider.ps1`, `ScotchLinkages`, `ScotchRods`, `evidence/scotch-glider-tests`:
  Scotch geometry. `ScotchDispatch` already fails (missing
  `MoveArrangementPilot` stub since 5f0d33e).
- Already failing or cannot run on this machine (from `CURRENT_HANDOVER.md`):
  ScotchDispatch, BodyTransitionChecks, RendererLifetime, AllStandard,
  FrontCouplingMounts, and validators that need runtime-trial DLLs.

## Known gaps in this orientation

- Did not yet read `Validate.DriverLayouts.ps1`, `Validate.ConnectingRods.ps1`
  or the Scotch fixtures line by line; only the model and production code.
- Articulated/bespoke big-driver geometry (Mallet, Triplex, Little Boy, 4-14-4)
  not audited for scale > 1.
- Cylinder-versus-cab and pilot clearances beyond "cylinder span vs lead axles"
  are not in the model.
- No in-game evidence yet; the 29-shot ledger (`REPAIR_LEDGER_3x_2026_11_18.md`)
  predates the 3.0.7.6/3.0.7.7 fleet-rule pass, so its faults A, C, E, G
  (rear driver in cab, lead truck behind cylinders, lifting arm, pony gap) are
  stale. Its pattern E (tall lifting arm on 2-4-0/2-6-0/4-4-2) and G are not
  addressed by any change yet.

## Progress log

- 2026-11-19: orientation. Read the fleet rules, ledger, handover, layout code,
  model. No commits.

- 2026-11-19: James reports 4-4-0 (id 0): a large grey hanging part clips the lead bogie's rear wheel (screenshot). Working hypothesis: `s282a_crosshead_guide` (native z7.07..8.92, y0.11..1.59; Show4Drivers places it at (0,.3,-1) scale z1.25) against the bogie rear axle z8.30. Awaiting confirmation of which part and the intended fix.

## 19 Nov 2026: crosshead guide rear plate through the front driver (4-4-0, also 4-4-2, 4-4-4, 2-4-0, 2-6-0)

James's screenshot (4-4-0, magenta mark): a tall thin dark plate hangs through the front driver. It is the
rear end plate (0.14 m thick, y 0.1..1.6, native z7.07..7.21) of `s282a_crosshead_guide_l/r`.
`ApplyPacificHudsonValveGear` maps the guides to the pre-spacing drive frame
(`z = off + scale * zNative`; guide z7.07..8.92 -> 6.10..8.73 on the 4-coupled, scale 1.42), but the rod
spacing (-0.36) then carries the drivers forward: front tyre front z6.84 against the plate at 6.10..6.30. The
fleet model puts the plate inside the front driver on ids 0, 1, 2 (Atlantic/Reading drivers 6.48), 34 Mogul
(plate 7.00, tyre front 7.41) and 35 2-4-0 (6.10 vs 7.04). 4-6-x, the big-8 group, 12-coupled and the Scotch
Glider clear (plate sits in the gap between drivers or ahead of the front driver); Prairie unmodelled.

Fix (`WheelRearranger.GuideClearance.cs`, `ShortenCrossheadGuides`, called from `ApplyPacificHudsonValveGear`):
hold the guide's front end at the cylinder and scale its z so the rear plate sits 0.05 m ahead of the
front driver tyre; floor 1.4 m guide length; guides already clear are untouched. Resulting guide rear/length:
4-4-0 6.89/1.85; 4-4-2 and 4-4-4 6.53/2.21; Mogul 7.46/1.92; 2-4-0 7.09/1.65 (native 1.85 x scale).
Nothing else moved. Not game-tested: check the crosshead's rear stroke stays inside the shortened guide
on the 2-4-0 and 4-4-0 (shortest at 1.65/1.85 m against a ~1.0 m stroke), and that the plate no longer
touches the wheel on all five.

Validation: `FleetRules.cs` gains a guide-plate-vs-front-driver check plus a minimum-length check. It failed
before the fix (4-4-0 6.104 inside tyre front 6.837; Mogul; 2-4-0; 4-4-2; 4-4-4) and passes after
(StructuralMatrix 5,687). Stage 3 core build 0 warnings 0 errors. PacificHudsonValveGear 15,717;
DriverLayouts 26,181; ConnectingRods 1,183,315; ScotchGlider 96; RearDriverFollowers 126;
CylinderCasings 697,522; ExpressMountain 40. Could not run here (missing untracked payloads or unrelated
compile errors, same as before): ScotchLinkages, ScotchRods, Quartering. No version bump, package or install.
Lengths session: no `BodyPhysicsProfile.Delta` change needed.

## 19 Nov 2026: Prairie trailing wheel and cylinder set-back

James (screenshot of the 2-6-2): move the trailing wheel forward until it sits under the cab front, keep the
drivers, and shorten the front rods and guides about 20 cm to free the lead truck.

- Trailing wheel: new `WheelRearranger.PrairieTrailing.cs` (`PrairieTrailingForwardM` 1.10, applied to whichever
  truck option is visible, same pattern as the Scotch Glider). Axle moves from z0.10 to z1.20 (cab front 1.456),
  gap behind the rear driver 0.51 m (vanilla) / 0.60 m (small), so the 0.40 m rule holds. The wheel previously sat
  1.356 m behind the cab front, which the fleet rule (single axle at most 0.30 m under the cab) rejected.
- Rods/guides/cylinders: `PrairieCylinderForward` -0.10 to -0.30. Drivers are untouched; the retarget shortens the
  main and radius rods by 0.20 m and the cylinders, casings and guides (mapped through the same drive frame) sit 0.20 m
  further back, so the cylinder block is 8.94..10.35 and the pony axle (10.55) is about 0.20 m clear of its front.
- Validator: `FleetRules.cs` now models the Prairie (id 44 moved from the logged list to the conventional model:
  Show6 datum, 1.11 rescale holding driver 2, +0.80 forward, pitch .22, rearward .12, cylinder datum, trailing shift).
  Before the change it faulted: trailing truck front axle 1.356 m under the cab (both options). After: no faults
  (driver-cab gap 0.783; trailing gap 0.508/0.598). StructuralMatrix 5,687, ConnectingRods 1,183,315,
  PacificHudsonValveGear 15,717, DriverLayouts 26,181, CylinderCasings 697,522, Stage 3 build 0 warnings 0 errors.
  PrairieCylinders and PrairieMotion fail to compile in this worktree on missing stubs unrelated to this change
  (workingBoreScales etc.); not run.
- Not game-tested. Check in game: crosshead stays in its guide (guide rear is clamped by the same
  `ShortenCrossheadGuides` rule), rods read correctly 20 cm shorter, pony clear of the cylinder casing.

## 20 Nov 2026: 4-10-x and 4-14-4 lead bogie straddles the cylinders

James: stretch the rods, put the cylinders further forward, and move the last lead axle back so the
bogie straddles them (the third axle is the driven one on these, so the main rod is long enough).
Commits c7b270c (4-10-x) and 120f944 (4-14-4), both on `3.X.X-dev`.

- 4-10-0/4-10-2/4-10-4 (`WheelRearranger.FourTenAdvance.cs`, called at the end of `ApplyExpressSetback`):
  the 1.2 m setback is unchanged (drivers, trailing truck, Delta). Cylinders, guides and crossheads are then
  moved `FourTenCylinderAdvanceM` .9 m forward and the drives get the 4-14-4's `DriveRetarget.Bind`
  (+.9 m, rods longer, oil cup follows). The bogie's rear axle moves to local z .30 (car z8.30, was 9.45);
  front axle stays at z10.75. Model: cylinders 8.50..9.92; rear lead axle 0.20 m behind the rear face, front axle
  0.83 m ahead of the front face, rear lead wheel 0.43 m ahead of the front driver tyre.
- 4-14-4 (`WheelRearranger.FourteenCoupled.cs`): `FourteenCylinderAdvanceM` 1.55 moves the cylinder-side map
  (`layout.Offset`) forward while `DriveOffset` is unchanged, so drivers do not move; retarget shift and oil cup
  use driver shift + advance (2.05 m of added rod in all). `FourteenLeadSpacing` 1.3 (was the 1.1 shared with the
  trailing truck) widens the bogie: 0.16 m clear at both ends of the cylinder block (z9.74..10.72, axles 9.58 and
  10.88). The front axle is 0.03 m beyond the 10.85 the Hudson bogie uses: check it against the pilot.
- Validators: `FleetRules.cs` replaces the 19 Nov "truck ahead of the cylinders" rule on ids 24-26 and 39 with
  straddle clearance (0.15 m each end) and, for 24-26, a 0.15 m lead-wheel-to-front-driver gap. It failed before
  (4-10-x rear lead axle 1.85 m behind the cylinders; 4-14-4 1.39 m) and passes after (StructuralMatrix 5,687).
  `evidence/fourteen-spacing-tests/Program.cs` had the old .41 m check swapped for straddle checks and shifted
  expectations (1,454 checks pass, rod endpoint error 3.4e-5 m). Stage 3 build 0 warnings 0 errors; ExpressMountain 40,
  PacificHudsonValveGear 15,717, CylinderCasings 697,522, FourteenRendererState 312.
- Not covered offline: no validator runs the 4-10-x path (`ApplyFourTenCylinderAdvance`) through Unity, so the
  rod stretch on a ten-coupled drive, the guide/crosshead mapping and the casings at the new position are unchecked.
  Not game-tested. Look at: rod and crosshead against the guide on the 4-10-x (rods about .9 m longer) and 4-14-4
  (about 2 m longer than native), cylinder front against the pilot/smokebox, front lead axle against the pilot.
- 4-12-2 Union Pacific and the 4-8-2 Express still have the truck ahead of the cylinders; not asked.

### Same change for the 4-12-2 and 4-8-2 Express (20 Nov 2026, later)

James: "4-12-2 and the 4-8-2 Express change those too". `WheelRearranger.FourTenAdvance.cs` is now generic
(`CylinderAdvance(id)`, `LeadRearAxleLocalZ(id)`, `ApplyCylinderAdvance`, called at the end of `ApplyExpressSetback`).

| arrangement | advance | cylinders | rear lead axle | front lead axle | rear lead wheel to front tyre |
|-------------|---------|-----------|----------------|-----------------|-------------------------------|
| 4-10-x (24-26) | 0.9 | 8.50..9.92 | z8.30 (0.20 behind) | z10.75 (0.83 ahead) | 0.43 |
| 4-12-2 UP (30) | 0.8 | 8.40..9.81 | z8.20 (0.195 behind) | z10.75 (0.94 ahead) | 0.32 |
| 4-8-2 Express (48) | 0.8 | 8.58..9.99 | z8.35 (0.225 behind) | z10.95 (0.96 ahead) | 0.31 |
| 4-14-4 (39) | 1.55 | 9.74..10.72 | z9.58 (0.16 behind) | z10.88 (0.16 ahead) | n/a |

- **Guide plate (new, applies to all but the 4-14-4):** the native guide's 0.14 m rear plate sits in the gap between
  the first two drivers. Moving the cylinders forward alone would have carried it into the front tyre (the same
  defect as the 4-4-0), so the guide is stretched rearward by the advance and its rear end stays where it was.
  Mapped groups (Express, 4-12-2): `ShortenCrossheadGuides` first calls `StretchGuidesRearward` using
  `guideAdvanceM` (reset to 0 at the top of `ApplyExpressSetback`). 4-10-x has no Pacific/Hudson mapping, so
  `ApplyCylinderAdvance` stretches the native `s282a_crosshead_guide_l/r` by name. Guide lengths become 2.35 m
  (4-12-2) and 2.85 m (Express), about 2.75 m on the 4-10-x. The 4-14-4's static guides are not in its
  `MapMalletPart` list, so I left them alone: check them in game.
- The model rows now carry `cylRear`, `cylFront`, `frontDriverZ` and `leadZ`. `FleetRules.cs` also reads the
  Express's true front axle (z10.95, which the nested ternary used to hide).
- Failed before / passes after (StructuralMatrix 5,687): 4-12-2 rear lead axle 1.855 m and Express 1.875 m behind
  the cylinders.
- Assumption to check in game: `MoveCylinders` carries the guide, casing and cocks with the cylinders (the 4-10-x
  guide stretch assumes it does).

## 21 Nov 2026: 4-4-2 Atlantic first-driver crank pins

The native low, medium and high cutoff clips write driver 2 back to Z6.30257 in
the drivetrain frame. `Show4Drivers` puts it at Z6.62 to meet the front coupling
eye. The 1.42× scale makes the animation reset about 45 cm at the locomotive.
The installed native wheel mesh already contains the crank pin. The Atlantic
now uses the American's existing wheel and coupling-rod presentation with zero
extra pitch and zero group translation. Both sides follow native rotation at
the intended wheel centres. Physical axle binding stays on the native wheels.
The driver-layout fixture passed 30,771 checks with the Atlantic included. Game
acceptance awaits James's check of the first crank pin through a full rotation.

## 21 Nov 2026: 4-4-4 Reading first-driver crank pins

The Reading uses the same `Show4Drivers` wheel centre and native animation as
the Atlantic. It now uses the same zero-pitch wheel and coupling-rod presentation
on both sides, with zero group translation and its native physical axle binding.
The driver-layout fixture passed 35,361 checks with both layouts included.
James's in-game check is the front pin seated in its rod eye through a full
rotation on both sides.

## 22 Nov 2026: high-speed 2-8-0 / 2-8-2 / 2-8-4 tanks on the running board, drivers back under the guide

James: the three high-speed variants were too long because the front driver no longer sat under the crosshead
guide (the 1.75 m setback that cleared the air tanks). Move the air tank and info board onto the running board,
then move the drivers forward and the cab front and trailing axle forward in proportion.

- `WheelRearranger.HighSpeedTanks.cs` (new, called from `ApplyExpressSetback`): both LODs' `s282a_air_tank_l/_r`
  and `[car plate anchor1/2]` (the number plates) go up `HighSpeedTankLiftM` .49 and out `HighSpeedTankOutboardM` .14,
  the 2-2-2's seating (`StirlingPresentation.FitReservoirPoint`: native tank bottom Y1.61 to the board top Y2.10).
  Pump pipes keep their native height beneath the board.
- `HighSpeedSetbackM` 1.75 to 0: the driver group is back with its front driver held (z8.086), under the guide
  (rear plate z6.9..7.05, in the gap between drivers 1 and 2); the cylinder advance that compensated the setback
  is 0 too, so the rods are back to normal length. `HighSpeedTrailingSetbackM` 2.669 to .919: the trailing truck keeps
  only the shift of the rear driver's edge from the bigger wheels. `BodyPhysicsProfile.Delta[12..14]` fall 1.75
  (1.969/3.169/3.669 to .219/1.419/1.919), so the cab front moves 1.75 m forward with the drivers and the cab and
  trailing gaps stay .306 / 1.506 / 2.006 and .762/.932 (2-8-2), .442 (2-8-4). Lengths session: this edits their table.
- Validators: `FleetRules.cs` gains two rules for ids 12-14: the front driver axle must be at or ahead of the guide's rear
  plate, and the tank bottom must be at least .10 m over the wheel tops under it. Both failed before (front driver
  0.56 m behind the guide plate; tank bottom -0.208 m over the wheel tops) and pass after (1.19 m under the guide;
  tank 0.282 m over the wheel tops). `evidence/wheel-clearance-tests/measure.py` now measures the native tank with the
  lift: gap -0.223 m held, +0.267 m lifted (lift only; the outboard move is not counted, so it is conservative).
  `Program.cs` hsBack is 0. 
- Not game-tested. Look at: the lifted tank against the boiler barrel (the standard barrel is wider than the
  2-2-2's, so the tank's inner edge sits about .13 m inside it), the pump pipes under the raised tanks, the number
  plates on the tank's outer face, the cylinders .11 m ahead of the front tyre, and the guide with its plate in the gap.

## 24 Nov 2026: LP receiver dial takes the native chest dial's housing

James (screenshots of the compound cab): the top LP receiver dial looks good but has no housing; copy it from the
native chest gauge. (Not a large-driver item; recorded here because this session was asked to do it.)

- Cause: `CompoundGaugeGeometry.Place` copies only the brake dial's face-and-bezel fan and hub from `s282_gauges`. The
  native dials' cans are not in that mesh: they are drawn by the cab mesh `s282_glass`, one 160-triangle piece per dial
  (exported with AssetStudioModCLI from resources.assets; five pieces, the chest's centroid 0.018 m from its needle hub).
- Fix (`WheelRearranger.CompoundGauges.cs` `BuildLowPressureHousing`, `CompoundGaugeGeometry.HousingNear/PlaceHousing`):
  take the `s282_glass` piece nearest the CHEST dial (vertices converted into the dial mesh's space), copy it moved by
  the same shift as the LP dial, and draw it as `[Rearranged LP receiver housing]` with the glass mesh's own materials.
  Cleared with the rest in `ClearCompoundGauges`. If `s282_glass` is missing or unreadable it logs a warning and the dial
  stays as before.
- Offline: `Validate.CompoundGauges.ps1` now also loads `evidence/compound-gauge-tests/native/s282_glass.obj` (local
  fixture, excluded from git like `s282_gauges.obj`; export with `--filter-by-name s282_glass`). 22 checks pass: five
  160-triangle housings, the chest's is nearest (next more than 15 cm away), the copy is the chest housing moved by exactly
  the LP offset, no overlap with the chest housing, wide enough for the LP print. It could not fail before: the new
  functions did not exist. Stage 3 build 0 warnings, 0 errors.
- Not game-tested. Look at: the housing in the right place and facing the right way (the offset is in the chest dial's own
  frame and the glass mesh is assumed to share the dial mesh's parent, or at least a fixed transform, which the code
  corrects for), its material (glass sheen) over the LP face, and the LP dial against the copper line.
