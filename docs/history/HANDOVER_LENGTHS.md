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

### 4-6-4 Hudson (id 5), 21 Nov 2026 - cab over the last trailing axle (committed); cylinders/rods NOT done
James asked for four things on the Hudson: (1) cab front over the last axle, (2) cylinders back to the native position, (3) rods adjusted so the last driven axle is driven, (4) the two lead axles spaced either side of the cylinders, leading driver fixed.
- Done (1): the Hudson's truck (`ShowFourTrailingWheelsFor10Coupled`) has axles z.17 and -.83; "last" taken as the rear one. `Delta[5]` 1.0 -> **1.79** (cab front z-.834); mirrored in `evidence/body-length-tests/PhysicsProbe.cs` FleetDelta. FleetRules rule for id 5 failed before (.786 m), passes after. Trailing gap .569 unchanged.
- **Not done (2)-(4) - need a decision:** the Hudson's cylinders are at z9.237..10.654 only because the whole native mechanism is scaled 1.2879 about the drive group (offset -2.1): crossheads, main rods and casings ride that frame. Putting them back at the native z8.803..10.22 means moving the cylinder/crosshead relative to the drive group and retargeting the main rod (the existing DriveRetarget / `ApplyConnectingRodSpacing(id, cylinderSideShiftM)` path, as the Prairie does), but `DriverLayout.Supports` covers only ids 0, 34, 35, 44 and its main axle is fixed at native driver 3 (the middle driver on a 4-6-x). Driving the last (rear) axle instead is a rod/crank-phase change, i.e. the large-driver / valve-gear sessions' area. Once the cylinders are native (z8.803..10.22) the lead axles go either side at about z8.65 (rear; front driver edge is z6.93) and z10.6+ (front axle already 10.85), a small change to `ScaledLeadBogieRearAxleZ`.

### Hudson / Pacific / Scotch Glider / Ten-Wheeler: native cylinders, lead axles either side (21 Nov 2026, committed)
James (screenshots of the 4-6-2 Pacific, Scotch Glider and Mogul; the Hudson follow-up): bring the cylinders back to the native position, main rod on the last driven axle (Hudson), lead axles spaced either side of the cylinders with the front driver fixed; Pacific/Scotch cab position is already right.
- Cause: the six-coupled layouts scale the native mechanism 1.2879 (Scotch 1.335) about the drive group; the full casings, guides, crossheads and valve gear follow that frame, so the cylinder face sat at z9.28 (Scotch z9.40) instead of the native 8.84 (casing rear 8.803).
- New `WheelRearranger.NativeCylinders.cs` (ids 3, 4, 5, 49): `NativeCylinderSideShiftM` = 8.84 - (drive offset + scale * 8.84) (-.434 / Scotch -.552), applied as a `DriveRetarget.Bind` shift on both drives (the existing Prairie/4-10-x mechanism). The retarget already feeds `CylinderDriveFrame`, so the casings, guides, cocks, dry pipes, particle outlets and colliders follow in `ApplyPacificHudsonValveGear`/`ApplyCylinderCasings`; the main and radius rods shorten by the same amount; the oil cup follows. Drivers, trailing trucks and every Delta are untouched. Called from the dispatch right after `ApplyConnectingRodSpacing`.
- **Hudson only** (`MainRodOnLastAxle`): the main rod's wheel end moves to the rearmost driver (`mainRodPivotShift` = wheel 4 z - wheel 3 z, drive-local, as the 4-14-4 does). I did not apply this to the Pacific/Scotch/Ten-Wheeler (James only asked it of the Hudson). The valve gear's return crank stays on the native main axle (polish).
- Lead truck: rear axle local .30 (z8.30; wheel edge 8.74, .06 behind the casing) and front axle local 2.80 (z10.80; wheel edge 10.36, .14 ahead) on all four: `ScaledLeadBogieRearAxleZ` and `ScaledLeadBogieFrontAxleZ` (the front function now also covers the Pacific and Scotch). Wheelbase 2.5 m; the first driver's front tyre is 1.0 m clear of the rear lead wheel.
- Validator: FleetRules reads the native-cylinder id set from the source and requires casing rear = native for ids 3/4/5/49 (before the change it listed e.g. Hudson "cylinders .434 m from the native position / front lead wheel reaches .294 m under the cylinders", Scotch ".552 / .412"), plus a wheel-edge clearance rule for the lead axles; Program.cs asserts the Hudson rod-pivot source. Stage 3 0/0; StructuralMatrix 5,696; ConnectingRods, DriverLayouts, Scotch Glider/Rods/Linkages, ExpressMountain, CylinderCasings, PacificHudsonValveGear, RearDriverFollowers, StructuralReadiness, DeltaCompatibility, BodyLength, BodyDimensions pass. Not run: CylinderCasingIntegration (missing DLL). Not game-tested; **rods, guide, crosshead, oil cup and the new rod pivot all need an in-game look**.
- The Mogul needed its first driver to advance through the old guide position. The later native-guide layout below resolves that fit.

#### Ten-Wheeler (id 3) reverted, 21 Nov 2026
James had not asked for it. `UsesNativeCylinders` no longer includes the 4-6-0; its lead axles are back at z8.95/10.85 (`ScaledLeadBogieRearAxleZ` .95, front 2.85) and its cylinders at z9.24, i.e. the state from 7a0acad. The model's straddle rule still covers it (ids 3,5 straddle the scaled cylinders); the native-cylinder and wheel-clear rules now apply to ids 4, 5, 49 only. The front-axle clause parser in FleetRules now reads the ternary chain per arrangement. StructuralMatrix 5,697.

### Crosshead guide rear plate: fleet-wide "hide" setting (21 Nov 2026, committed)
James's screenshots (4-4-4-4 Franklin close-ups, then several locos) show a flat, tall, C-shaped piece standing beside the tyre, either ahead of the first driver or hanging between the first and second drivers, reaching almost to the rail, one per side. Identified from the native LMS split export (build/body-contact-3.0.5 ... lms-lod0.json): it is the **rear plate of `s282a_crosshead_guide_l/r`** - one mesh made of the two slide bars plus a 0.14 m thick, full-height (y .11..1.59) C-shaped plate at z7.07..7.21 (stock: in the gap between native drivers 1 and 2). Every plate vertex is within .15 m of the mesh's rear end; the bars' next vertices are .55 m on, so the split is unambiguous (546 of 622 triangles are plate, 76 are bars). My earlier "calipers/brake shoes/springs" guesses were wrong.
- New setting `hideGuidePlate` (Settings.cs, "Hide the crosshead guide's rear plate on every arrangement (reapply)", default off). `WheelRearranger.GuidePlate.cs` swaps each guide's mesh for a copy without the plate triangles (pure helper `GuidePlate.WithoutPlate`, depth .25 m) after `ApplyCylinderCasings` on every conversion: native guides at both LODs, `lfCrossheadBracket`/`rfCrossheadBracket`, and the articulated rear guide clones. Meshes only (no transforms), restored via `RestoreCylinderCasings` on the next switch. Applies on conversion ("reapply"), like the other settings.
- Validation: new `Validate.GuidePlate.ps1` (needs the private native export): the real guide meshes lose the full-height plate and keep 76 bar triangles; with the strip disabled it fails ("622 of 622 triangles"). Stage 3 0/0; StructuralMatrix, PacificHudsonValveGear, CylinderCasings, DriverLayouts, ExpressMountain, StructuralReadiness pass.
- Caveats: the bars' rear end caps lie in the plate slab and are removed too, so the bars are open at the back (only visible from behind between the wheels). The in-game result and the setting UI are unchecked. The guide-length and plate-vs-driver rules in FleetRules/`ShortenCrossheadGuides` are untouched and still apply when the setting is off.

### 4-6-4 Hudson driver diameter increased 7% on 21 Nov 2026

The Hudson retains its front driving axle centre at Z6.017 and leading axles at
Z8.30 and Z10.80. Both drives use a 1.378053 scale. The simulation radius is
0.978408 m and the native tread envelope is about 1.963 m in diameter. Each
increased by 7% from its own baseline. The rear truck and cab front move back
345 mm together, increasing the body recipe from 1.79 m to 2.135 m and retaining
the cab over the last trailing axle. The model gives about 0.57 m of trailing gap.

The cylinder frame stays at its previous scale and position, with casing Z8.803
to Z10.220. The existing retarget follows that frame for the crosshead and
cylinder-side motion while the main rod keeps its rear driver pivot. The exact
native wheel and reservoir sweep with the chosen front axle datum gives about
85 mm of reservoir clearance. Derail Valley confirmation awaits James, focused
on rod and guide motion and the cab over the rear trailing axle.

Stage 3 compiled. The structural matrix passed 5,700 checks. The retarget
fixture passed 1,527 checks including sampled Hudson rod and crosshead poses.
The shared Pacific/Hudson and Scotch Glider fixtures also passed.

### 2-6-2 Prairie shortened on 21 Nov 2026

The drivers, trailing axle and cab front move forward 1.118 m. The body recipe
changes from −0.50 m to −1.618 m. Both trailing options keep the cab front
255.8 mm ahead of the axle centre. The leading axle stays at Z10.55.

LocoMeshSplitter restores the cylinders and cocks to the native offset. The
Prairie retains the native cylinder, steam pipe and air plumbing meshes at both
LODs. The first driver centre lands at Z8.035, around 40 mm ahead of the native
guide midpoint. The native rear plate sits between drivers 1 and 2, with about
46 mm minimum clearance in the sampled native meshes. The native reservoir
clearance with the existing driver size is about 22 mm.

The native-position expansion link and radius rod retain their shared motion.
Advancing the drivers while carrying the expansion link with them compressed
the radius rod to about 74 mm at low cutoff. The precision retarget now shortens
the eccentric rod from the return crank and fits the main rod to the native
crosshead. James's game check is the guide plate, native pipe seating, and the
main, radius and eccentric rods through a full rotation at both cutoff limits.

Stage 3 compiled. The structural matrix passed 5,700 checks, the connecting
rod fixture passed 1,171,059 checks, and the valve-gear fixture passed 15,739
checks including original pipe mesh bindings. The installed exporter produced
both eccentric rod meshes in an isolated directory. The older PrairieCylinders
fixture still stops at its missing stand-ins before running any checks.

### 2-6-0 Mogul shortened on 21 Nov 2026

The Mogul uses the Prairie's native cylinder, guide and steam pipe placement at
both LODs. The pony axle stays at Z10.55. The first driven axle advances from
Z6.497 to Z8.035 under the guide, and its rear plate sits between the first and
second drivers. The main and eccentric rods retarget to the native gear while
the existing coupling pitch and six-coupled valve gear visibility are retained.

The native-mesh sweep at the new axle position found that the old 1.2879 scale
intersected the rear guide plate by 131 mm, the cylinder casing by 26 mm and the
air reservoirs by 240 mm. At the Prairie's 1.11 scale, the corresponding minimum
clearances are 46 mm, 94 mm and 22 mm across both LODs. The driver tread diameter
is about 1.58 m.

Delta[34] changes from -0.05 to -2.276 m, shortening the locomotive by 2.226 m.
The visible front of the cab stays 0.264 m behind the rear driver flange in the
car frame. Stage 3 compilation, the structural matrix, connecting rods,
valve gear, steam ownership and body fixtures passed. James's DV visual check
of the guide plate, rod travel, pipe joins and cab spacing is pending.

### 4-6-2 Alternate

The new ID 51 uses Scotch Glider geometry at the Prairie driver scale of
1.11 (about 1.58 m diameter). The front driver datum and lead truck are
carried over. Both trailing truck options and the cab move forward 0.859 m,
preserving their relative placement and the trailing gap at the tread.

### 4-8-2 Express native cylinders

The Express cylinder advance now seats the normalized casing at the native
Z8.84 face datum. The existing retarget fits the rods and extends the guide
toward its original rear plate. The driver centres, lead and trailing trucks
and body delta keep their existing values. Stage 3 and the structural matrix
passed. In-game fit is pending.

### 0-6-6-0 articulated Mallet

Radio ID 52 is named 0-6-6-0. It uses the Angus front cylinder datum and
compound steam setup, with the existing three-axle Mallet gear on each
engine. Six powered axles replace the Angus's eight with no carrying
trucks. The 1.07 diameter factor gives approximately 1.284 m drivers.
Delta 1.572 m preserves the Angus's approximately 0.188 m tread-to-cab gap.
Check the front and rear engine motion on curves in Derail Valley.

### 6-8-6 Easy Rider

Radio ID 53 keeps the stock cylinders, steam pipes and 1.424 m drivers.
The driver bank moves aft 2.36 m and body delta is +0.967 m. In car-local
coordinates (+Z forward), the front and rear bogie pivots are at 7.78 m
and -0.88 m. Each uses its own native rail-following bogie and an
unpowered wheel pair. The front pair uses 620 mm treads and the rear pair
uses 710 mm treads. The body-mounted singles swing separately at the
neutral axle positions Z10.80 m and Z-2.45 m.

The rear crosshead guide edge moves forward to Z7.50 m to clear the
front bogie. The installed mesh sweep measured a minimum 27 mm guide
gap through ±6° of bogie yaw. Native fixture coverage includes joint
anchors and preload, saved spans, reapply, stock restoration and native
bogie reset. In-game articulation through turnouts, singlet tracking,
running gear and save/reload after conversion are pending James's DV check.

### 0-x-x front cylinder clearance follow-up

The 3.0.8.8 game log confirms the first fix was loaded. Its mesh check
measured the pilot platform and missed the separately split angled steps.
The revised check replays the LMS split at both LODs and includes the
full-length normalized 0-12-0 casing. All ten layouts fail on the old
placements when the actual steps are included.

Conventional switcher cylinders move aft 180 mm on the 8- and 10-coupled
layouts and 110 mm on the 0-12-0. Total front cylinder setbacks on the
0-8-8-0, 0-6-6-0 and 0-2-2-2-0 are 210, 240 and 160 mm. The existing
retargeting refits the motion. Pilot, steps, driver positions and body
deltas stay at their 3.0.8.8 settings. The revised mesh check measures
71–76 mm of sampled clearance at rest. Stage 3, structural matrix and
Compact Triplex checks passed. Final rendered fit and animated rod travel
are pending James's DV check.

### 4-4-0 American, 4-4-2 Atlantic and 4-4-4 Reading

Centre the normalized cylinder casing at Z9.45 m between the existing
leading axles at Z8.30 and Z10.60 m. This advances the cylinder frame
about 161 mm. The precision retarget refits the main and radius rods and
the guide adjustment holds the rear plate datum. The American's existing
driver advance is included in its rod fit.

Both leading wheelsets use 93% of their former radial scale. The axle
heights and rolling radius follow that scale. Stage 3 compilation, the
structural matrix and 24 connecting rod fixture cases passed. Visual fit
and rolling on track are pending James's DV check.

### Pacific and Hudson lead bogie clearance

Both lead wheelsets use radial scale 0.98 in place of 1.25. Axle height
and rolling radius follow the new size. The front axle and its support
move from Z10.80 m to Z10.723 m. The rear axle stays at Z8.30 m, giving
about 503 mm from each axle centre to the nearest native casing face.

The installed flange and pilot meshes give about 42 mm of minimum
sampled clearance across both pilot LODs at 0°, ±3° and ±6° bogie yaw.
The sample uses the rotating flange envelope and nominal suspension
height. Stage 3 and the structural matrix passed. Live clearance is
pending James's DV check.

The 4-6-2 Alternate uses the same smaller wheels and mirrored front axle.
Its native casing and pilot share the Pacific's clearance datums.

### 4-6-0 Ten-Wheeler cylinder, guide and lead bogie fit

The cylinder frame moves aft about 445 mm to the native rear datum.
The existing retarget shortens the main and radius rods. Both guide LODs
shorten at the cylinder end and hold their rear plate position. The
structural model puts the guide at about 1.94 m, down from 2.38 m.

The lead axles now sit at Z8.30 m and Z10.723 m, 503 mm from their
respective casing faces. Both wheelsets use radial scale 0.98 in place
of 1.25. The setup shares the Pacific's native pilot and wheel envelope.
Visual rod and guide travel is pending James's DV check.

### Easy Rider front bogie and guide rear plate

The front two-axle bogie's pivot moves 50 mm aft to Z7.73 m. Its axles
are at Z8.42 and Z7.04 m. The separately pinned front single remains at
Z10.80 m. Easy Rider removes the rear plates from its own guide meshes
at both LODs, retaining the native guide bars and their four end-cap
faces per guide. The original meshes return on an arrangement switch.

### Front tyre to cylinder casing: native S282 gap enforced (23 Nov 2026, committed)
James (7 screenshots: 0-8-0, 0-6-6-0, 2-6-2, 0-8-8-0, 2-6-0, 0-12-0, 0-10-0): the front drivers clipped the cylinder casings; enforce at least the native S282 gap by moving the motion and drivers back and the cab back by the same amount. Native gap = cylinder rear 8.803 - (8.0019 + .7121) = **.089 m**. Measured with the model before (tyre to casing): 0-8-x and 0-10-x **-.091**, 0-12-0 **-.035**, 0-8-8-0 about **-.135**, 0-6-6-0 about **-.16**, Mogul and Prairie **+.057**. Cause on the switchers/Mallets: the cylinders had been drawn back (ZeroLeadingCylinderSetbackM .18, ZeroTwelveCylinderSetbackM .11, Angus .21, 0-6-6-0 .24) for the 5 cm step clearance while the drivers stayed.
- Fix keeps every cylinder, guide and step clearance exactly where it is and moves the running gear back (rods retargeted longer), with `Delta` growing by the same amount (cab and trailing truck follow):
  - 0-x-x switchers (ids 6,7,8,18,19,20): drivers .18 back (`BodyPhysicsProfile.ZeroLeadingDriverSetbackM`); with the old cylinder setback also .18 the rods need no retarget. 0-12-0: .124 back (`ZeroTwelveDriverSetbackM`), retarget +.014. `ApplyZeroLeadingRunningGear` now moves drivers/brake gear/sparks/carrying wheels by `advance - setback` and the cylinders by their own advance; `Delta(id)` adds the setback. The 0-8-2/0-8-4/0-10-2/0-10-4 share the code and move too, with the same gap; the 0-10-0's effective Delta is now 0 (still a recipe: `NeedsBody` keeps all seven eligible).
  - 0-8-8-0 (.225) and 0-6-6-0 (.25): `MalletSpec.DriversBack`; `FrontOffset` goes back, `FrontCylinders` map and the retarget (`(DriversBack - FrontCylinderSetback)/s`) keep the front cylinders in place; the rear engine, pin and trailing parts follow; Delta[41]/[52] grow by the same.
  - Mogul and Prairie: rod spacing -.22 -> -.18 and .20 -> .24 (the spacing rounds to 1 cm, so 4 cm gives .097 m), Delta +.04, native guide stretch .08 -> .12 and Prairie trailing truck 2.138 -> 2.098 so the plate stays between drivers 1 and 2 and the truck keeps its offset to the cab.
- Validator: FleetRules rule "front tyre >= native gap" for ids 6,7,8,18,19,20,27,34,41,44,52 (all >= .089 now; the new `tyreToCylinder` is reported for every row); it would have flagged the values above. I relaxed the Mogul/Prairie "first driver within 5 cm of the guide midpoint" rule to 8 cm, since moving the drivers back for the gap necessarily leaves it (James's gap instruction wins). Mirrors updated: PhysicsProbe FleetDelta, driver-layout ExpectedRearward, structural Program.cs table. Stage 3 0/0; StructuralMatrix 5,872; ConnectingRods 1,758,067, DriverLayouts, StepClearance, DeltaCompatibility, BodyLength, BodyDimensions, StructuralReadiness, CylinderCasings, RearDriverFollowers pass.
- Not checked: in game; BodyRecipes/BodyRestore native probes (cannot launch here), so the recipe keys for the changed ids (all seven switchers, 34, 41, 44, 52) are not exercised against old saves; the 2-6-6-0 (id 45, not pictured) and other Mallets are untouched.

### 4-6-0 Ten-Wheeler: rear driver and cab 50 cm back (23 Nov 2026, committed)
James: lengthen the Ten-Wheeler by bringing the cab front and rear driver back 50 cm, everything else fixed, connecting rod lengthened to fit; also asked the lead wheel size.
- The existing driver-layout mechanism does the work: `DriverLayout` now supports id 3 (three drivers 2,3,4) with `TenWheelerRearSetbackM = .50`: `DriverOffsetM(4) = -.50`, drivers 2 and 3 stay (`DriverOffsetM(2)` is 0 for this id, unlike the Mogul/Prairie pair). `RequestedDriverPitchM(s460) = .50`, `RequestedDriverRearwardM(s460) = 0`. The rear coupling-rod segment (wheels 3-4) is remeshed longer by the layout's pin logic; the caliper/spring/shoe/spark of driver 4 follow; the physical powered axle follows the displayed wheel (`AlignAdditionalPoweredAxles` now includes s460). `Delta[3]` .10 -> **.60** (cab front z.356). Cylinders, guide, lead truck and drivers 2-3 untouched; the cab-to-rear-driver gap (.243) is unchanged.
- Validators: FleetRules gets a Ten-Wheeler rule (drivers 2-3 at native spacing, driver 4 .50 behind its native place); it fails before (setback 0) and passes now. `Validate.DriverLayouts` now covers id 3 (28 layout cases; enum stub gained s460, the descriptor test has a Ten-Wheeler case, the rod-variant cache limit 6 -> 8). Stage 3 0/0; StructuralMatrix 5,872; ConnectingRods, DeltaCompatibility, BodyLength, BodyDimensions, StructuralReadiness, StepClearance, CylinderCasings, RearDriverFollowers pass. Not game-tested; the in-game structural test (Stage2RuntimeChecks) expectations are generic and should hold (3 coupled drivers, no retarget).
- Lead truck (answer): the Ten-Wheeler's four lead wheels are the 4-6-x bogie wheels at 98% of the native size (`SixCoupledLeadWheelScale` .98): rolling (tread) radius .355 x .98 = .348 m, i.e. **about 69.6 cm diameter** (flange outer about 76 cm).

### 6-8-6 Easy Rider: lead wheel back to mirror the pony wheel (23 Nov 2026, committed)
James: bring the lead truck back until its wheel is as far forward of the cylinder as the near pony-bogie wheel is behind it; nothing else. Pony pivot z7.73 + half wheelbase .69 = near wheel z8.42, .383 m behind the stock cylinder's rear face (8.803); the lead single was at z10.8, .58 m ahead of the front face (10.22). `InspectionLeadZ` 10.8 -> **10.603** (.383 m ahead, centre to face). The wheel, its swing pin and hanger are placed from that one constant, so only the lead single moves; link length, bogies, drivers and cab are unchanged. FleetRules gained the equal-distance rule (fails at 10.8: "0.58 m ... 0.383 m"); the structural Program.cs expectation of the three front axles is now {10.603, 8.42, 7.04}. Stage 3 0/0; StructuralMatrix 5,872; DeltaCompatibility, StructuralReadiness, BodyLength pass. Measured centre to cylinder face, as in the screenshot; not game-tested.

### 2-8-8-8-2 Erie Triplex: lead axle 7 cm forward (23 Nov 2026, committed)
James: bring the lead axle forward 7 cm, nothing else. The Erie's locomotive half is built by `ApplyBigMalletGeometry`; its spec now carries `LeadForward = ErieLeadForwardM` (.07), the same hook the 2-6-6-0 uses, which moves the first front axle and both support LODs together: pony z10.55 -> 10.62. Nothing else changed. FleetRules models the Erie's lead axle and Program.cs asserts z10.62. Stage 3 0/0; StructuralMatrix 5,873; StructuralReadiness, DeltaCompatibility pass. Not game-tested.

### 4-14-4: cylinders midway between the two lead axles (23 Nov 2026, committed)
James: cylinders forward until precisely in the middle of the two leading axles; motion and pipes to fit; nothing else. `Measure4144` now keeps the drivers, trucks and lead axles exactly where they were (axles z8.747 / 10.865, cylinders' stock offset still used to place the drivers and rear lead axle) and sets `layout.Offset = stockOffset + midpoint(Lead1, Lead2) - cylinderMiddle`, i.e. the cylinder block (rear 8.803 .. front 10.22 at the .75 scale) is drawn **.1177 m** forward: rear z9.275, front z10.338, middle 9.806 = the axle middle. Everything on the cylinder side follows the one cylinder map (`layout.Map`): cylinders, cocks, guides and crossheads, colliders, particle outlets, and (via `Bind4144CylinderMotion`) the retargeted main and radius rods (longer by the same amount) and the crosshead cup. The dry pipes and oil lines are hidden on this arrangement, and the steam connections read the placed cylinders. Validators: FleetRules replaces the stock-face check with a middle-of-axles check, Program.cs asserts the production formula and the row value (0.000); `Validate.FourteenSpacing` now expects the cylinder origin at the axle midpoint and the rods/cup at the shifted endpoint (worst endpoint error 0.12 mm). Stage 3 0/0; StructuralMatrix 5,874; FourteenSpacing, FourteenRendererState, StepClearance, StructuralReadiness, DeltaCompatibility pass. Not game-tested; rear axle is now .53 m behind the cylinders (>= the old .41 rule).

### 2-6-6-2 Articulated Mallet: lead axle 5 cm forward (23 Nov 2026, committed)
James: bring the lead axle forward 5 cm, nothing else. In the conventional dispatch, after `ApplyMalletGeometry` for id 37 only (the Little Boy shares that call but not this step), the first front axle and both support LODs move `Mallet262LeadForwardM` (.05) forward: pony z10.55 -> 10.60. FleetRules models the lead axle, Program.cs asserts z10.60. Stage 3 0/0; StructuralMatrix 5,875; LittleBoy, StructuralReadiness, DeltaCompatibility pass. Not game-tested.

### 4-4-4-4: lead wheels to 69 cm tread (23 Nov 2026, committed)
James: reduce the two leading truck wheels to 69 cm tread, nothing else. Read as tread **diameter** (as with the 69.6 cm figure I gave for the Ten-Wheeler); the native small wheel is .355 m radius (71 cm). `FourFourFourFourLeadWheelScaleFactor = .345/.355` (.9718) is applied through the existing `ResizeLeadingWheels` at the end of the 4-4-4-4's lead/trailing truck block: both lead axles scale in y/z and drop to the new rolling radius (height .36 -> .350), supports, positions in z and everything else untouched. The axles leave the native rotater, so `LateUpdate` spins them at the new radius (`FourFourFourFourLeadRollingRadiusM` .345), as for the other resized trucks. FleetRules reads the factor and requires the tread diameter .69 +- 1 mm (it would read .71 without the change). Stage 3 0/0; StructuralMatrix 5,875; ArticulatedGeometry, ArticulatedSimulation, FranklinOutlets, StructuralReadiness, DeltaCompatibility, CompactTriplex pass (ArticulatedIntegration needs a runtime DLL missing here). Not game-tested.

#### 4-4-4-4 lead wheels revised to 65 cm (23 Nov 2026)
James: 65 cm diameter instead of 69. `FourFourFourFourLeadWheelScaleFactor` .325/.355 (.9155), rolling radius .325 m; FleetRules now requires tread diameter .65 +- 1 mm. Stage 3 0/0; StructuralMatrix 5,875.

### 2-12-0 and 2-12-2: cylinders 10 cm forward (23 Nov 2026, committed)
James: bring both arrangements' cylinders forward 10 cm, leave the lead axle and drivers, adjust pipes and motion. `ApplyTwelveSmallCylinderAdvance` (ids 28, 29; before the valve-gear mapping) binds a `DriveRetarget` with shift `TwelveSmallCylinderAdvanceM` (.10): the main and radius rods lengthen by .10, and the cylinder frame (which `ApplyPacificHudsonValveGear` and `ApplyCylinderCasings` read) carries the casings, guides, crossheads, cocks, the bent dry pipes and the steam outlets .10 forward; the crosshead cup follows; `guideAdvanceM` stretches the guide rearward by .10 so its rear plate stays between the drivers. Drivers, lead pony (z10.55), trailing truck and Delta untouched. FleetRules shifts the cylinder frame (tyre-to-casing .075 -> .175) and Program.cs asserts it. Stage 3 0/0; StructuralMatrix 5,877; CylinderCasings, StepClearance, ConnectingRods, StructuralReadiness, DeltaCompatibility, SteamPipes, DriverLayouts pass. Not game-tested; front-step clearance for these two was not re-measured (only the 0-x-x have the 5 cm step rule, and StepClearance passes).

### 4-8-0 Twelve-Wheeler and 4-8-2 Mountain: lead wheels 69 cm tread (23 Nov 2026, committed)
James: reduce the lead axle wheels on both to 69 cm diameter tread, nothing else. They use the proper 4-wheel bogie (`ShowProper4LeadingWheels`, native-scaled wheel radius .44375 m = 88.75 cm). `EightCoupledLeadWheelScaleFactor` = .345/.44375 (.7775) is applied through the existing `ResizeLeadingWheels` (axle scale and height; the axles leave the native rotater) for ids 15 and 16 only, and `LateUpdate` spins them at the new radius (.345). Axle z positions, bogie supports, cylinders and everything else are unchanged (the 4-8-4 Northern shares the bogie but was not asked for). FleetRules checks tread diameter .69 +- 1 mm for these two (the field now carries its own expected value; the 4-4-4-4 stays .65). Stage 3 0/0; StructuralMatrix 5,877; ExpressMountain, StructuralReadiness, DeltaCompatibility, LittleBoy pass. Not game-tested.

### High-speed 2-8-0 / 2-8-2 / 2-8-4: pony wheel smaller and centred (23 Nov 2026, committed)
James: all high-speed arrangements need the lead wheels slightly smaller and brought forward until they no longer clip the cylinders and sit evenly between the cylinders and the cowcatcher. `ApplyHighSpeedLead` (ids 12-14, after `ApplyHighSpeedDriverScale`): the pony axle goes through `ResizeLeadingWheels(HighSpeedLeadWheelScaleFactor)` (.325/.355: **65 cm tread diameter**, the same as the 4-4-4-4's lead wheels; "slightly" read as ~8%) and, with its support frame and LOD, **.328 m forward** (z10.55 -> 10.878). The target is midway between the cylinders' front face (z10.526, model) and the cowcatcher's rear cross-member (z11.23, the lowest vertices of the LMS `s282a_pilot_frame`, z11.23..11.36 at y < .3; the angled slats start at 11.36). Result: tread edges 2.6 cm clear of the cylinder face and of the cross-member on each side; the .035 flange lip is within ~5 mm of the cylinder face (it ends 5 mm behind it in z). Spin radius .325 in `LateUpdate`. FleetRules checks the midpoint (+-4 mm), the tread diameter and records `leadVsCylinderPilotMid`. Stage 3 0/0; StructuralMatrix 5,877; ExpressMountain, StructuralReadiness, DeltaCompatibility, LittleBoy, ConnectingRods pass. **Assumption to confirm in game:** "the cowcatcher" = that rear cross-member; if you mean the slats (z11.36) the wheel moves 6.5 cm further forward.
