# HANDOVER — body lengths (3.x fleet), branch 0.3.0-dev

Session scope: body lengths across the Rearranged S282 3.x fleet. Orientation only so far: **no code changed, nothing committed** (19 Nov 2026). Driver-group geometry belongs to the large-/small-driver sessions; needs there are noted below.

## How lengths work
- `BodyPhysicsProfile.Delta(id)` (RearrangedS282/BodyPhysicsProfile.cs) is the per-arrangement body length change in metres (+ = longer). Saved recipes are keyed on it, so a previously non-zero entry must never become 0 (`NeedsBody` = Delta!=0 or PilotOffset!=0; Program.cs checks every shipped recipe is retained, ids 10,15,31,33,38,40 excepted).
- The cab moves, the drivers do not: **cab front z = 0.9558 − Delta** (car z, front +). Native datums: rear bogie z3.2, front bogie z8.0, tread radius .7121, drivers 8.0019/6.3026/4.7495/3.1960, LMS cylinders z8.803..10.22.
- Trailing trucks are placed relative to the rear driver, not the cab: conventional engines via per-method axle constants in `WheelRearranger*.cs` (`ShowTwoTrailingWheels*`, `ShowFourTrailingWheels*`; Scotch Glider shifted by `ScotchTrailingShiftM` −.12); Mallet/Triplex/Little Boy `TrailingZ = RearLastDriver − Radius − MalletTrailingRadius(.355) − MalletTrailingGap(.41)` (Mallet.cs, BigMallet.cs, Triplex.cs); 4-14-4 `FourteenTrailingLimit` z −3.905 from the rear bogie. Lead bogie pulled forward by `ApplyScaledLeadBogie` on 4-6-0/4-6-2/4-6-4/Scotch.
- Offline model: `evidence/structural-matrix-tests/FleetRules.cs` rebuilds each layout in car z (conventional: regex-reads constants out of `WheelRearranger*.cs`; articulated/bespoke ids 37-43,45-47,50,39: positions logged by the game in 3.0.7.5 Player.log, shifted by later source changes). `Program.cs` calls `FleetRules.Run`, writes `fleet-rules.json`, and **fails** on any fault. `Validate.StructuralMatrix.ps1` runs it (5,687 checks, passes at HEAD). Constants: TrailingGap .40, MaxCabGap .35 (only when no trailing truck), BogieLag .25, SingleAxleUnderCab .30.
- Program.cs also has a hand-written table of "cab sits N m after last driver" targets (ids 6,12,21,28,35,45,0).

## Not covered by the model (`source=unmodelled`, no faults ever reported)
| id | arrangement | Delta | cab front | note |
|---|---|---|---|---|
| 31 | 2-4-4-2 | 0 | .956 | stock cab; ledger pattern B/F (engine contact); Delta 0 now, so any length change needs a recipe not currently shipped |
| 32 | 4-4-4-4 | 1 | −.044 | ledger B/F |
| 36 | 2-2-2 Super Single | −2 | 2.956 | bespoke (Stirling); long empty frame likely |
| 44 | 2-6-2 Prairie | −.5 | 1.456 | ledger "H?" stray-wheel check; model has no layout (FullCasing includes 44) |
Also 33 (4-0-4 "Drivers not found") is modelled but has no drivers, so rear-driver/cab checks are skipped. Needed: logged positions (Player.log layout dump) or measured constants for these four, then add them to `Logged()`.

## Outliers visible in the numbers (from fleet-rules.json, driverCabGap = rear driver rear edge to cab front)
- **Delta hitting 2.0:** ids 39,40,41,42,43,45,46,47,50 are all exactly 2f (and 38 is 1.6). Looks like a ceiling rather than a solved value; check whether the recipe limits Delta to 2 and whether these actually want more or less. 40,41,42,43,45,47 end with rear-driver-to-cab gap .18–.19 only because the cap/targets happen to fit.
- **Trailing truck far behind drivers with a big cab gap:** 2-8-2 / 0-8-2 (stock, Delta 0) trailing gap 1.17–1.45; 2-8-4 / 0-8-4 / High-speed 2-8-4 cab gap ≈2.0 with truck at .40–.44 (truck fine, but check the empty frame look); 4-6-6-4 (50) cab gap 1.84; 4-14-4 (39) 2.2; 2-10-10-2 (46) 1.0. These are inside the rules (the rule only bounds the truck, not the empty frame between truck and drivers) but are candidate "stretched" looks.
- **Passing only by margin:** trailing gaps at .398–.409 (4-8-2 small .398; 2-2-2-2-2 .400; many .405-.409) — no slack against the .40 rule.
- **Lead bogie lag:** 4-10-x (24-26) −.589, 4-12-2 −.897, 4-8-2 Express −.416, i.e. well ahead of cylinder centre (fine under the rule, a long reach).
- **2-4-0 / 4-4-0 / 2-6-0** model clean (dcg .20/.20/.21) but the ledger still lists lifting-arm height (E) and pony-to-driver gap (G): outside the length model.
- **Ledger items the model doesn't test:** articulated engine-to-engine contact (B, MalletEngineGap .10 vs accepted .15), 0-8-4 and 4-6-6-4 trailing-truck overhang (D: model says truck ends at/ahead of cab front; re-check in-game), S060 wheelset clipping.
- **Driver-group needs (not mine):** none yet.

## Next
Wait for James's screenshots/instructions here. Planned approach per outlier: smallest evidenced change; extend FleetRules/Program.cs with a check that fails first; Stage 3 build (0 warnings/errors) plus the affected validators; never zero a non-zero Delta; commit only my own files to this branch (no push, version bump, package, install).

## Work log
### 4-6-4 Hudson (id 5), 19 Nov 2026 - lead bogie widened (committed)
James: both lead axles sat under the cylinder block; wanted them either side of it, with trailing truck, rear driver and cab unchanged.
- Cylinders z9.24..10.65 (model). Lead axles were 9.10 / 10.60; now **8.95 / 10.85** (clear of the block by .29 rear, .20 front). Body Delta (1.0 for id 5, unchanged), drivers, cab and trailing truck untouched (trailing gap .569, cab gap 1.143 as before).
- Change: `ScaledLeadBogieRearAxleZ(s464)` 1.10 -> .95; new `ScaledLeadBogieFrontAxleZ` (s464 only, 2.85 local) applied in `ApplyScaledLeadBogie` with the front axle support frame + LOD. Only the Hudson is affected (4-6-0/4-6-2/Scotch keep their values).
- Model/validator: FleetRules reads the front target; new Hudson-only straddle rule (StraddleClear .15 each end). Failed before (rear .137, front -.054), passes after.
- Validated: Stage 3 build 0 warnings/0 errors (built to scratchpad); StructuralMatrix 5,687; DriverLayouts, ExpressMountain, ScotchGlider/Linkages/Rods, RearDriverFollowers, StructuralReadiness pass. BodyRecipes: native probe failed to launch here (not investigated; no Delta changed).
- Not verified: visual fit vs the pilot (front wheel edge now ~11.3 m, ~.25 m nearer the pilot than before) - in-game check. Same straddle issue may exist on other 4-x layouts; not touched.

## Commits
See git log on this branch for "Widen the Hudson lead bogie".

### 4-6-0 Ten-Wheeler (id 3), 19 Nov 2026 - same lead-bogie fix (committed)
Same defect and numbers as the Hudson (same full-casing cylinders z9.24..10.65; axles 9.10/10.60). Rear axle now .95 local (z8.95), front 2.85 local (z10.85) via `ScaledLeadBogieFrontAxleZ`; straddle rule now covers ids 3 and 5 (failed before: rear .137, front -.054; passes after). Stage 3 0 warnings/0 errors; StructuralMatrix 5,687; DriverLayouts, ExpressMountain, RearDriverFollowers, StructuralReadiness pass. Also fixed the model's front-axle regex to handle several ids. Not game-tested. **Likely same defect on the 4-6-2 Pacific (id 4, rear axle 1.10, same casings) - not changed; awaiting a screenshot.**

### 4-6-6-4 Little Boy (id 50), 19 Nov 2026 - engines set back, body +0.95 m (committed)
James: same issue (lead truck under the front cylinders, first driver hard against them); body to be stretched to accommodate the four-wheel lead truck.
- Cause: lead axles z9.45/10.75 (ShowFourLeadingWheels) vs front-engine cylinders z9.157..10.22 (native front face kept, .75 scale); first driver edge touched the cylinders, so there is no room to put an axle *behind* them (needs ~.9 m between driver and cylinder). So the truck cannot straddle; it is moved to sit **ahead** of the cylinders instead.
- Change: `LittleBoyEngineBackM = .95f` (WheelRearranger.LittleBoy.cs); `MeasureMallet/ApplyMalletGeometry(float engineBackM = 0f)` subtract it from `FrontOffset`, so both engines, pin, rear cylinders and trailing truck move back .95 m together (2-6-6-2 unchanged: default 0). `BodyPhysicsProfile.Delta[50]` 2.0 -> **2.95** so the cab moves back by the same amount: driver-to-cab gap 1.839 and trailing gap .405 unchanged. Rear lead axle now .18 m ahead of the cylinder front (wheel overlaps the footprint a little; raise to ~1.2 m for the wheel edge fully clear).
- Saved recipes: Delta 2.0 -> 2.95 changes the recipe key for id 50 (non-zero stays non-zero). Old saves with the 2.0 recipe: not checked beyond the DeltaCompatibility suite.
- Validator: FleetRules models id 50 (logged layout shifted by the constant, lead truck, cylinders) plus a rule "rear lead axle >= .15 m ahead of the cylinders"; failed before (-.77) and passes after. Validate.LittleBoy updated for the new signature and asserts the shift. Validated: Stage 3 build 0 warnings/0 errors; StructuralMatrix 5,687; LittleBoy, DeltaCompatibility, BodyLength, BodyDimensions, StructuralReadiness pass.
- Not run / failing: Validate.LittleBoyLinkages fails identically at HEAD (pinned to an old Mallet.cs revision, "ID37/50 map provenance"); it was not re-pinned and now covers an even older native map. BodyRecipes/BodyRestore native probes fail to launch here. Needs in-game look: front end, pin articulation, tender gap (body is .95 m longer).
- Driver-group note: id 50 drivers/engine positions moved as a unit; flag to the large-/small-driver sessions that ID50 geometry changed.

#### Little Boy follow-up (James chose option 1): setback 0.95 -> 1.2 m
A real straddle needs the front engine's cylinders moved ~.75 m forward of its drivers (longer main rods, valve gear): not done, overlaps the driver/valve-gear sessions. Instead `LittleBoyEngineBackM` = 1.2 and `Delta[50]` = 3.2 so the lead truck's rear wheel is clear of the cylinders (rear axle .43 m ahead of their front face; rule now needs .41). Cab gap 1.839 and trailing gap .405 unchanged. The earlier .95 values failed this rule (.18). Stage 3 0/0; StructuralMatrix 5,687; LittleBoy, DeltaCompatibility, BodyLength, BodyDimensions, StructuralReadiness pass. Saves recorded at Delta 2.95 never shipped (only 2.0).

### 4-8-2 Express (id 48), 19 Nov 2026 - mechanism set back 1.2 m, body +1.2 m (committed)
Same defect as the Little Boy (rear lead axle z9.45 inside the cylinders z8.98..10.39, first driver hard against them). James approved the same approach.
- New `WheelRearranger.ExpressSetback.cs`, `ExpressSetbackM = 1.2f`, called from the conventional dispatch right after `ApplyLargeDriverClearance`: translates both drive groups, 8 calipers, the 2 first shoes, 8 sparks, `MoveCylinders` (still y .145), both crosshead brackets and the trailing truck (first/second rear axle + support) back by 1.2 m, following the Scotch Glider pattern but as a pure translation. Lead bogie moves forward .2 (`ScaledLeadBogieRearAxleZ` 1.65, `...FrontAxleZ` 2.95 -> z9.65 / 10.95). `Delta[48]` .46 -> **1.66** (cab back by the same amount).
- Result in the model: rear lead axle .458 m ahead of the cylinder front; driver-to-cab gap 1.465 and trailing gaps .761/.931 unchanged. FleetRules models the shift; rule extended to id 48 (axle >= .41 m ahead of the cylinder front). Failed before (-.94 plus trailing-truck faults), passes after.
- Validated: Stage 3 0 warnings/0 errors; StructuralMatrix 5,687; ExpressMountain, DriverLayouts, StructuralReadiness, DeltaCompatibility, BodyLength, BodyDimensions, RearDriverFollowers pass.
- **Not verified offline (game check needed):** which parts I moved is my reading of Show8BigDrivers/Scotch; anything else positioned absolutely for the Express (lubricator, oil lines, reservoir/air-pipe fittings, steam-pipe outlets, other brake shoes) may be left behind. Native drive geometry only translated; physical axles are not realigned (same as other conventional layouts). Overlaps the large-driver session's files: this adds a new file and one call line in WheelRearranger.Conventional.cs, plus 2 lines in ApplyScaledLeadBogie tables in WheelRearranger.cs.

### 2-4-4-2 Articulated (id 31), 19 Nov 2026 - body +1.14 m, rear reverse extension hidden (committed)
James: lengthen so the cab front sits above the rear truck; hide the extra valve-gear piece extending back from the last driver (only the triplexes need it).
- Model (new `case 31` in FleetRules, read from source): rear engine's last driver z1.6526 (native 6.3026 - ArticulatedEngineSeparation 4.65), single trailing truck z-.18 (rear bogie 3.2 + -3.38). Cab was z.956, 1.136 m ahead of the truck (it failed the model once modelled: truck 1.136 m under the cab). `Delta[31]` 0 -> **1.14** puts the cab front at z-.184, over the truck centre; trailing gap .76 and driver-to-cab gap 1.125 unchanged. Delta 0 was an unshipped recipe, so no saved-recipe issue (first non-zero for id 31).
- Hidden piece: the `franklin_type_b_reverse_rear` asset (added once on the rear engine, right side) is now stored as `rearReverseExtension` and deactivated for the 2-4-4-2 in `ApplyArticulatedGeometry`. **My identification of this as the thin rod in the screenshot is from the code, not the asset; confirm in game.** The 4-4-4-4 still shows it (James only named the 2-4-4-2; likely wants the same).
- Validated: Stage 3 0 warnings/0 errors; StructuralMatrix passed with the 2-4-4-2 modelled (5,687) and failed before (Delta 0); StructuralReadiness, DeltaCompatibility, BodyLength, BodyDimensions, ArticulatedGeometry, ArticulatedSimulation, FranklinOutlets pass.
- **Concurrency note:** another session is editing this same worktree/branch at the same time (it committed `faa0530` 4-14-4 and has uncommitted 4-12-2 changes in BodyPhysicsProfile.cs, ExpressSetback.cs, FleetRules.cs). I staged only my own hunks; StructuralMatrix currently fails on its in-progress 4-12-2 rule, not on anything of mine.

### 4-4-4-4 Articulated (id 32), 19 Nov 2026 - reverse extension hidden, lead truck straddles cylinders, trailing truck back, body +0.54 m (committed)
James: hide the extra valve-gear piece on the 4-4-4-4 too, and check its cab front, cylinder and front-bogie positions.
- Real cylinder data: dumped `franklin_type_b` / `_4444` from the s282_drivetrain bundle with UnityPy (mesh AABBs, rotations ignored): front-engine cylinder block z8.894..10.086 (2-4-4-2) and **9.244..10.436 (4-4-4-4)**, i.e. .35 m further forward (matches the collider shift). Front engine drivers z7.76/6.06 (r .712), rear engine -4.65 (last driver z1.41).
- Findings (all newly modelled, `case 32` in FleetRules): lead truck rear axle z9.45 sat **under** the cylinders (first driver's front edge z8.47, so there IS room behind the cylinders, unlike the Little Boy/Express); trailing truck 0.168 m behind the last driver (rule needs .40); cab -.044.
- Fix: rear lead axle to z9.00 (`FourFourFourFourRearLeadAxleZ`: .24 behind the cylinders, .17 clear of the first driver; front axle z10.75 stays, .31 ahead); trailing truck back .25 m (`FourFourFourFourTrailingBackM`, gap .418); `Delta[32]` 1.0 -> **1.54** so the cab front (z-.584) falls between the truck's two axles (front axle ahead of the cab, rear axle under it). All in `ApplyArticulatedGeometry` (fourLeading branch). Rear reverse extension now hidden on 2-4-4-2 and 4-4-4-4.
- Model/validator: failed before (trailing .168; rear lead axle .206 under the cylinders), passes after; new straddle rule for id 32 using the measured cylinder bounds. Stage 3 0/0; StructuralMatrix 5,687; StructuralReadiness, DeltaCompatibility, BodyLength, BodyDimensions, ArticulatedGeometry/Simulation, FranklinOutlets pass.
- Not verified: the cylinder bounds ignore asset rotations (measured axis-aligned); the lead axle support frame moves with the axle but its fit against the pilot/frame is a game check. Not checked: 4-4-4-4 engine-to-engine contact (ledger B/F).

### 4-8-4 Northern (id 17), 20 Nov 2026 - body +0.79 m, cab over the second trailing axle (committed)
James: lengthen so the cab front sits above the second trailing axle. The Northern uses `ShowFourTrailingWheelsFor10Coupled` (axles z.17 and -.83); "second" taken as the rear axle of the pair (-.83), matching the screenshot (cab front was over the front axle). `Delta[17]` 1.0 -> **1.79**: cab front z-.834, 4 mm from the axle. Trailing gap .408 and driver-to-cab gap (now 1.77) otherwise unchanged; the truck's front axle stays ahead of the cab. FleetRules gained a rule for id 17 (cab within 5 cm of the rear trailing axle): failed before (.786 m), passes after. Stage 3 0/0 (built with the other session's uncommitted changes in the tree); StructuralMatrix 5,687; DeltaCompatibility, BodyLength, BodyDimensions, StructuralReadiness pass. Same pattern probably wanted on the other four-wheel-truck x-8-4/x-10-4 engines; not changed. Not game-tested.

#### 4-8-4 Northern (id 17) revised, 21 Nov 2026
James (screenshot after a0093cb): bring the cab forward so its front is over the **midpoint** of the two trailing axles (z-.33), not the rear axle. `Delta[17]` 1.79 -> **1.29** (cab front z-.334, 4 mm off the midpoint; front axle .17 still ahead of the cab, rear axle under it). FleetRules rule changed to the midpoint (the 1.79 value fails it by .50 m). StructuralMatrix 5,687, DeltaCompatibility, BodyLength, BodyDimensions pass. Production code unchanged this time. Not game-tested.
