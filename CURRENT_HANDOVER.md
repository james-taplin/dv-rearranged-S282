## 31 December 2026 - 3.4.0: the 2-6-4T's tanks meet the boiler, 14,000 litres (committed locally; not pushed, packaged, installed or published)

James saw open space at the front of the side tanks and between tanks and boiler after the under-tank running boards went, and asked for the lost water to be added.

- Cause: only a thin top lip reached the boiler. The inner half stopped at |x| .975 and ended at z 5.27, above a 2.40 floor.
- TankShape: the inner side now stands at |x| .865 and runs down to the outer leg's floor as far as z 6.44. Above and below the reach rod the tank goes on to |x| .60, inside the boiler skin, for its whole length. What stays open is the slot for the reach rod and a 45 cm recess at the front where the reversing levers swing.
- Clearance through a full wheel turn at every cutoff: 20 mm at the reach rod, the closest part; the check asks for 10.
- Volume by integration: both side tanks 6,914 to 9,046 L. WaterCapacity 12,000 to 14,000 L. A saved engine keeps the water it had. Full tanks weigh 2 t more.
- Build: Stage 3 build/3.4.0/tankfill1, 0 warnings, core 0641262B, bridge 9A73C948.
- Passed on that core: arrangement-fit 59 with two and three cylinders (234) and without the front truck (236); all 57 quick suites; Skin Manager check 78; AirLines 1,610; BodyRecipes default, 6,330 transitions, tender, 45,830 walkable, 119 long map and 5,089 mass; BodyRestore 2,417; LocoOwnershipLifecycle 1,159; JointRestoration 130; MultiplayerPhysical 103; BodyDimensions, DynamoJoint, LmsStaticGeometry and NativeSlipWorld.
- Offline renders: build/3.4.0/tankskin/fronts.png. Not seen in game.

## 31 December 2026 - 3.4.0: body paint on the 2-6-4T's tanks, bunker and doors (committed locally; not pushed, packaged, installed or published)

James saw odd textures on the cab doors and smokebox-looking tanks in every skin, and suggested the tender's large flat areas.

- Cause: side tanks, rear panniers, bunker and upper rear lamp sampled the smokebox plate of the engine texture. The doors and kick plates sampled the cab side through the painted number.
- The four sheet parts now wear the tender's paint, from a plain strip high on its side (u .207-.241, v .37-.59). It is clear of lining, crests and lettering in the five standard paints and in all of James's S282 skins with a tender half.
- TenderPaint.Panel finds the tender paint that goes with what the engine wears: the game's theme, or Skin Manager's S282B skin on an owned copy of the stock material. NativePanel holds the lookup that StirlingBodywork had; the Stirling's result is unchanged.
- A skin that paints the engine body but has no tender half, and the exploded body, use the plain middle of the engine's cab roof instead. An interior-only skin (S282_sweeped) gets the standard tender paint. The UVs switch with the material.
- Doors and kick plates use the cab side just past the number, at the cab's own height scale (.076 per metre), so lining such as DVRT Pinstripes' runs on across the door. Frames, edging and handles are unchanged.
- The tanks carry no crest or lettering by design. The strip is stretched about five times in height, so the standard weathered paint shows long vertical streaks.
- Build: Stage 3 build/3.4.0/tankskin2, 0 warnings, core 0B972FAB, bridge 54B7CF11.
- Passed on that core: arrangement-fit 58 (98) and 59 (229, six new paint checks), each with two and three cylinders, and with the front truck removed (100 and 231); firebox rays unchanged (24 and 0); the Skin Manager check with the real Skin Manager and James's six packs (78, private, build/ccl264/skin.sh); all 57 quick suites; AirLines 1,610; BodyRecipes 6,330 transitions, 45,830 walkable, 119 long map, 5,089 mass, plus the default and tender runs; BodyRestore 2,417; LocoOwnershipLifecycle 1,159; JointRestoration 130; MultiplayerPhysical 103; BodyDimensions, DynamoJoint and NativeSlipWorld. LmsStaticGeometry failed once on player files left in its shared output folder and passed in a clean one (build/lms-static-tankskin2).
- Offline renders of the skins: build/3.4.0/tankskin/looks.png (look.py). Not seen in game. Not rerun: options probe.

## 31 December 2026 - 3.4.0: closed firebox on the 2-6-4 (58) and 2-6-4T (59) (committed locally; not pushed, packaged, installed or published)

James saw open fireboxes from the side and rear on both new layouts. Two causes, both measured on the native meshes.

- 59: TankBody.Adapt raises the ashpan floor from y .15 to .64 over the truck axle, but the inner firebox is a separate mesh in the cab interior and stayed at y .155, so it hung .48 m out of the ashpan. New TankFirebox raises its lower part by the same rule (TankFirebox.PanY, now shared with Adapt) after each interior load, and restores it on return to stock, like TurbineFirebox. The coal bed, fire door, shovel target and simulation are untouched.
- Both: the sides between the ashpan's sloping back plate and the cradle webs (native z .24..1.17) are open. The stock trailing suspension hides them. The recessed filler stands inside the inner firebox, so it cannot. BodyLengthPresentation.AshpanSides gives 58 and 59 fitted side sheets instead of that filler, in the same body material, lapping 12 mm over the back plate.
- The other resized layouts keep the filler unchanged. The Berkshire (ID 14) shows the same side opening offline. James considers those layouts settled, so it was left; ask before extending the sheets.
- Rays from low side, rear and front viewpoints that reach the inner firebox, of 419,250: 58 from 1,378 to 24 (all from the rear, at seams or through the cab), 59 from 12,056 to 0. Script build/3.4.0/firebox/see.py, before and after pictures compare58.png and compare59.png. The final 12 mm lap came after an earlier run of the same check and is included in these figures.
- arrangement-fit now loads the native inner firebox through BodyLengthCab for 58 and 59 and checks its floor against the drawn ashpan, that nothing above moved, and that stock comes back. Its private input comes from evidence/arrangement-fit/firebox_input.py.
- Build: Stage 3 build/3.4.0/firebox-fix2, 0 warnings, core 79182D11, bridge 6FEA401E.
- Passed on that core: arrangement-fit 58 (98) and 59 (223), each with two and three cylinders, and with the front truck removed (100 and 225); all 57 quick suites in VALIDATION.md; AirLines 1,610; BodyDimensions; LocoOwnershipLifecycle 1,159; JointRestoration 130; MultiplayerPhysical 103; BodyRestore 2,417; DynamoJoint; LmsStaticGeometry; NativeSlipWorld; BodyRecipes default, -TransitionsOnly 6,330, -LegacyWalkableOnly 45,830, -TenderOnly, -LongMapOnly and -MassOnly.
- ScotchGlider, ScotchRods and StepClearance first failed because the private LMS_LOD1.reference.txt was missing here; they pass with the identical copy from the sibling worktrees (ignored by Git).
- Not seen in game, including the fire lit and the view through the fire door. Not rerun: Skin Manager check, options probe.

## 30 December 2026 - 3.4.0: fixes from the full code review (committed; pushed to james/main; installed; tester ZIP only; not published)

James asked for a review of the 3.4.0 source and both DLLs, then for everything it found to be fixed. The version stays 3.4.0.

- Multiplayer add-on failure: if RearrangedS282.Multiplayer.dll could not start beside DV Multiplayer (for example after its update), single player was locked too: extra engines, compounds and the Turbine made no power and arrangements were refused. MultiplayerSync now reads the session kind from the MPAPI itself. Single player keeps everything, a host keeps engine power, and an online session keeps arrangements locked. The reason is shown in the settings.
- 2-6-4T swap: TankExchange.Recreate tries four ways to put a locomotive back if the spawn fails: as saved, native 2-8-2 with its data and tank contents, native without the arrangement data, then a new native 2-8-2 with the same number. Before, a failed second spawn lost the car.
- Garage S282 saved as ID59: it now comes back as the native 2-8-2. This closes the known gap in the version-bump entry below.
- BodyLengthLoad.SingleRestore can return a single restored S282 to native, as world loading already did.
- Wording: "test", "prototype" and "trial" are gone from finished features in the settings, multiplayer messages and log. The button that halves the first engine's grip is now only in B99_DIAGNOSTICS builds. The structural test buttons still ship. The trailing-truck list hides the 2-6-4T without CCL.
- Nexus page for 3.4.0: version, 16 three-cylinder layouts, 51 powered-tender layouts, 2-6-4T single-player note. CHANGELOG has the multiplayer fix.
- Unused code removed: the OBJ importer's material and texture loaders, its material overloads, WriteStructuralCsv and six uncalled members. The rod-recipe guard was reviewed and its value updated: every other guarded fragment is token-identical.
- Folder: 52 old notes that no script names moved to docs/history with their links corrected; the 17 tracked .blend1 backups are untracked but still on disk. The project now builds Stage 3 when no stage is given (it was Stage 1).
- VALIDATION.md lists which offline suites count and which are retired. Repaired: BigEndOiling, BigEndOilingOwnership, DeltaCompatibility, EriePresentation, LocoOwnershipLogicInit, LubricationPolish, ObjMesh, ReviewRepairs, StepClearance, TenderSourceLifecycle, TractiveDiagnostics.
- Build: Stage 3, 0 warnings, core 8F41667B, bridge 2A0DD472 (the message of commit cba7670a has these two swapped). No broken references in either DLL.
- Passed on that core: all 56 quick suites in VALIDATION.md, StepClearance (5.6 to 6.0 cm on ten layouts), AirLines 1,610, Multiplayer 219 and 249, BodyRestore 2,417, LocoOwnershipLifecycle 1,159, MultiplayerPhysical 103, BodyDimensions 221, BodyRecipes 926,831, DynamoJoint, JointRestoration, LmsStaticGeometry and NativeSlipWorld.
- Passed on core 8403BDDA, which differs only in message text in eight methods: BodyRecipes -TransitionsOnly 6,330, -LegacyWalkableOnly 45,830, -TenderOnly 5,337, -MassOnly 5,089, -LongMapOnly 119.
- Not rerun: the arrangement fit and options probes for 58 and 59 and the Skin Manager check. The code they exercise did not change.
- Not seen in game: any of it. The add-on failure was tested against a stand-in for DV Multiplayer, not a real session.
- Installed for James's test on 30 December 16:01 with the game closed and verified: both DLLs and CHANGELOG.txt. The other 176 files, including Settings.xml, are unchanged. No backup, at James's request; the build it replaced is build/3.4.0/water (core D472BCA5).
- Pushed to james/main on 30 December at James's request. repository.json still lists 3.3.3, so mod managers are not offered 3.4.0. No tag, release or Nexus upload.
- Tester ZIP 7D28D2D6: rearranged-s282-multiplayer/release/3.4.0-test, 38 entries, every one identical to the install, no readmes, licence files kept (build/3.4.0/tester.py). Validate.PackageLayout.py passes clean, over itself and over 3.3.0, 3.3.3 and both 3.3.4 tester ZIPs. Not the release package.
- Test in game: swap an S282 to the 2-6-4T and back, save and reload, then drive a compound, an articulated and the Turbine under power.

## 30 December 2026 - 3.4.0: half the water use on the 2-6-4T and the compounds

James asked for 2 L per litre on the tank engine and all compounds, built and reinstalled under 3.4.0.

- BoilerWaterUse sets the native Boiler.waterConsumptionMultiplier from the S282's 4 to 2 (the S060's own value) on 59 and on every CompoundSteamCircuit layout: 37, 41, 42, 43, 45, 46, 52. All others keep 4. Only the supply drawn changes. Injector rate, steam and coal are the same.
- Set after each conversion beside PowerBoost, restored on any other layout, on a failed conversion and before pooling. Not saved: a loaded engine gets it when its layout is reapplied.
- OptionsProbe runs the native injector on the real 58 and 59 boilers: 4.00, 2.00, then 4.00 again after the pool reset. 47 checks. The compounds were checked by ID only, not on a compound engine.
- Build: Stage 3 build/3.4.0/water, core D472BCA5, bridge E68DBA15. Every suite that passed in the entry below was rerun on it and passes, with the same two known fixture failures not rerun.
- Not seen in game: how long the supplies last.

## 30 December 2026 - 3.4.0: options, physics and capacity of the 2-6-4 (58) and 2-6-4T (59)

James asked for every UMM option and the driving physics of both layouts to be checked, the tank engine's water and coal rechecked against its deeper tanks and panniers, then 3.4.0 built, committed, pushed to main and installed for testing.

- Options. Both: power boost (conventional), three cylinders, trailing truck removal. 58 also has all tender choices and its random spawn toggle (off by default). The two-axle bogie frame is not listed for either because both already have it. 59 has no tender choice, and is never spawned at random (James: radio only).
- Fixed: 59 refused trailing truck removal. It now becomes a 2-6-0T; nothing is left floating (rendered).
- Fixed: 59 weighed 113.5 t dry, with no steel for its tanks, bunker or longer frame. BodyMassFormula.TankStructureKg adds an estimated 7.9 t. Dry 121.4 t, about 135 t with empty tanks, about 152 t full. Its supplies were already weighed by the game.
- Capacity, measured from the drawn plates: side tanks 6.85 m3, about 5 m3 in the panniers and under the coal. 12,000 L is already all of it, so water is unchanged. Coal space is about 5.9 m3, so coal goes from 3,500 to 5,000 kg. The native S282 boiler draws 4 L from the tank for each litre it injects, so 12,000 L goes quickly (native tender 30,000 L).
- Physics, both: starting pull about 200 kN (240 boosted), 130 at 30 km/h, 85 at 60 km/h. Dry grip 141 kN on 58; on 59 about 141 with empty tanks and 159 full. Driven axles are rated at 20 t as on every six-coupled layout. 59 exceeds that when full (22.5 t). Six-coupled layouts here can all slip at full regulator.
- Physics table setup was broken and is repaired: its default capture is now a body-only run with no rows (it crashed); it took grip from liveGripPerAxleN, which held the stock value for every layout; and 56-59 were missing. extract.py now reads either kind of capture, works grip out from slip coefficient and mass, and takes 59 from OptionsProbe (-Layouts). The table assumes an endless boiler.
- evidence/physics-table/OptionsProbe.cs runs the production option, mass, boiler, boost, cylinder, grip and supply code on the game's S282 and the composed vehicle: 38 checks. For 58 it gives exactly the dry mass, rated mass and slip coefficient of the 3.3.4 in-game capture. It needs the private shell (build/ccl264/options.sh).
- Multiplayer fixture repaired: it had not compiled since 30498b0e and lacked the shipped build's B99_TURBINE_TRIAL. 219 and 233 pass.
- Build: Stage 3 build/3.4.0/options, core 01A7D90F, bridge 8DFF8107. Also passed: arrangement fit 59 (two and three cylinders 126, truck removed 128) and 58 (two, three, truck removed), BodyRestore 2,368, JointRestoration, LocoOwnershipLifecycle, BodyRecipes -MassOnly, SpawnOwnership, RadioSettings, RandomLifecycle, CatalogueContinuity, FleetFeatures, AdditionalArrangements, StructuralReadiness, StructuralMatrix, ThreeCylinder, Skin Manager 42.
- Failing in their own fixtures, not touched: PowerDiagnostics (missing stand-ins), TractiveDiagnostics (missing path).
- Not seen in game: boosted or truckless running of either layout, slipping, water and coal endurance.

## 30 December 2026 - 3.4.0 held open: the 2-6-4T takes S282 paints and skins

James asked that the 2-6-4T accept S282 skins, through the game's own repaint and Skin Manager, before the next test install.

- Native paint cans already worked: the vehicle is a clone and wears the S282's own materials.
- Skin Manager 4.4.1 did not. It files skins, material names and "themeable" by livery ID and reads them before TankVehicle.Prepare composes the prefab. With it installed the 2-6-4T was offered 0 of 6 S282 skins and only DVRT of the standard paints.
- TankPaint.ShareSkins runs once after the composition. It gives the vehicle's ID the S282A's material data and skins, and follows AddSkin/RemoveSkin so packs switched or reloaded later stay in step. A skin made for RearrangedS282_TankEngine itself wins. Reflection only; Skin Manager stays optional and a failure is one log warning.
- Known limit: after Skin Manager's reload-all button, a 2-6-4T already wearing that skin keeps the old textures until repainted or respawned.
- Check: build/ccl264/skin.sh runs the real Skin Manager and six installed S282 packs on the composed vehicle in the private shell. 42 of 42: same list as the S282, same textures on all 24 shared materials for every skin and standard paint, native paints too. The arrangement fit still proves a repaint reaches tanks, bunker and doors. Not seen in game.
- Stage 3 build build/3.4.0/paint, core 315E2028, bridge CF1D7032. Fit ID59 126 in each cylinder mode, ID58, and the same suites as the entry below pass.

## 30 December 2026 - 3.4.0 held open: window glass, cab door edges (committed locally, not installed)

James's requests after 3.4.0 was installed: smearing on the square windows as on the Fell and Class 150, the gap above the cab doors, and pictures of the windows, wipers and lever. 3.4.0 stays open for more commits. The installed build is still d340e459's.

- Glass: inside a cab DV's rain glass must draw after the second grab pass (order 9). The S060 raises its "windows" SortingGroup from 0 to 10 through CabinRenderOrdering. TankVehicle.Front copied the panes but not the group, and the S282's own ordering list is empty, so the glass sampled its last frame. The panes now sit in their own group and the donor's 0 -> 10 entry is added to the vehicle's native CabinRenderOrdering. No patch needed: the prefab is composed after CCL's import, so CCL cannot empty the list. A private prefab dump confirms the entry. The smearing itself has not been reproduced or seen fixed: the private render of the pane came out black either way.
- Doors: besides the 8 mm at the head, 8 mm at the sill and 10 mm at the hinge were open too. Three stops outside the leaf now close them. build/ccl264/door-gap.py: rays getting through per edge fell from 46-108 of 2,400 to 0 on all edges, both sides.
- Fixture: arrangement-fit dressed a plain S282, so its cab front kept the old arched openings. All fit runs and renders since 30498b0e showed that, not the vehicle. It now wears the tank livery like the game and checks that both square windows are open (126 checks).
- Stage 3 build build/3.4.0/glass, core 367F2246, not installed. Passed: arrangement fit ID59 126 in each cylinder mode and ID58, BodyRestore 2,368, LocoOwnershipLifecycle, JointRestoration, SpawnOwnership, RadioSettings, CatalogueContinuity, StructuralReadiness, StructuralMatrix, AdditionalArrangements. Both door leaves clear the new stops over the full 85 degree swing. James to check in game: no smearing from inside the cab in rain and dry, door edges, doors still opening freely.

## 30 December 2026 - 3.4.0: review of the 2-6-4T vehicle work, version bump, local test install

James asked for a review of 30498b0e..f6ebca3d, then a bump to 3.4.0 and an install for testing if it held up. It did. No code change from f6ebca3d, only the version. 3.4.0 replaces the unreleased 3.3.4. release-copy/3.4.0 is new. Validate.PackageLayout.py now also expects assets/TankEngine/ccl_bundle.

- Build: Stage 3, 0 warnings, build/3.4.0/bin. Core B27AF428, bridge 749E4028. Pack: 3f80fa59/pack, C76E4714 (SH282).
- Game evidence, build 30498b0e only: James's session of 30 December 00:25-00:32 converted L-015 and the autosave holds it correctly (native type, customcar, arrangement 59, supplies). Everything after 30498b0e is offline only.
- Offline: on the f6ebca3d build (B7CF8FBE), BodyRecipes 926,831, ThreeCylinder, RandomLifecycle, DriverLayouts, ConnectingRods, CylinderCasings, RodRemesher, NativeSlipWorld and LmsStaticGeometry passed. On the 3.4.0 core, arrangement fit ID59 passed 125 in each cylinder mode and ID58 passed; BodyRestore 2,368, LocoOwnershipLifecycle, PhysicsGate, BodyDimensions, JointRestoration, DynamoJoint, MultiplayerPhysical, NativeSlipWorld, SpawnOwnership, RadioSettings, CatalogueContinuity, StructuralReadiness, StructuralMatrix and AdditionalArrangements passed. BodyRecipes -TransitionsOnly 6,330, -TenderOnly 5,337, -LegacyWalkableOnly 45,830 and -LongMapOnly 119 passed. The private prefab run (runs/v340) had no missing scripts and working wiper wiring.
- Blender views of the couplers, rear lamps, tank tops, hatches, shut door, bunker and roof joint and cab back look right. An 8 mm gap remains above each shut cab door (door top y 3.262, header 3.270).
- Known gap (fixed later the same day, see the review entry above): a garage S282 saved as ID59 by an earlier 3.3.4 test build. A strict recall commits the 59 body, then LoadingCarState calls SelectNative, which expects a native body. ID59 is no longer offered for garage engines and James's latest autosave has none.
- 30498b0e was already on james/main (pushed 30 December 00:00). f6ebca3d and this commit are not pushed. No 3.4.0 package made and nothing published. repository.json still lists 3.3.3.
- Installed for James's test on 30 December 09:58 with the game closed and verified by hash: both DLLs, Info.json, the six text files and assets/TankEngine/ccl_bundle. Settings.xml and all other files unchanged. Full previous install: build/tank/install-backup-20261230-5fdd78b6.
- Test in game: rear chain, brake hose and buffers on a train; rear lamps on the cab switch; doors shut; roof joint from both sides; wipers; water and coal fill; save and reload as the tank; change back with a tender.

## 30 December 2026 - 3.3.4 bunker to cab roof joint

TankBody.CabArch replaces the six steps with one shaped rear panel and an underside return to the S282 cab lining. The roof edge stays at car z -1.5204, ahead of the coal (-1.5342) and refill target (-1.60). Keep the top open for coaling.
Local Stage 3 build/ccl264/arch-final/RearrangedS282.dll (C89D317C), no push or install. Arrangement 59 two-cylinder cab-arch-final passed 125 offline checks. Against rear-lights, open rays through the joint fell from 806 to 0 of 18,536 each way, and lining openings from 7,560 to zero. Roof and platework obstructed none of 32,361 vertical samples across the refill target. James to check both views and a live coal fill.

## 30 December 2026 - 3.3.4 tank rear lamps

S282A and S060 have matching headlight decoder values and rear port IDs. All six S282A rear setups are off because the tender carries the lights. TankVehicle copies the S060 RearSide and binds its setup table to the tank's own subcontrollers and optimizer. Front and tender equipment unchanged. TankBody cuts the upper housing and visor out before bunker scaling and drops housing and optics together by 100 mm for rim clearance.
Stage 3 build/ccl264/lamps/RearrangedS282.dll (71F8AB8A), local only. Offline arrangement 59 two-cylinder rear-lights passed 125 checks. Bunker lost exactly 396 triangles and the separate 396-triangle lamp matches translated S060 vertices within 0.001 mm.
Private prefab run build/ccl264/runs/lights2 exercised the native rear callback with decoder port values on a cloned tank with disconnected hoses. 0/.2/.4 dark, .6 lower emission only, .8 both lower beams, 1 all three beams. James to confirm actual cab switch, dynamo brightness and rear view in game. Automatic direction and coupled operation untested.

## 30 December 2026 - 3.3.4 tank cab door stops

Both latch posts now overlap the shut doors by 25 mm outside the inward swing, covering the 8 mm gap without changing the live doors. Stage 3 build/ccl264/door-stop/RearrangedS282.dll (5B6E52CF) built locally. No install or push.
Offline arrangement 59, two cylinders, frame 12 passed 125 checks (build/arrangement-fit/door-stop). Per side, platework blocked 1448/1448 perpendicular rays across the gap versus 0/1448 in tops-front2. James to confirm the closed view and opening in game.

## 30 December 2026 - 3.3.4 rear coupler, local build

The S282A tender socket has no rear BuffersAndChainRig. TankVehicle now mounts the S060 rear rig at the existing rear anchor before native setup, with its own buffer heads. The scanner follows the anchor. BodyLengthPhysical moves the detached chain and hoses. The separate native snap follows anchor changes unless a ZCouplers follower owns it.
Stage 3 build/ccl264/rear/RearrangedS282.dll (FE11B17D) includes the pending tank tops, front returns and hatch corrections. No install or push. Earlier tank fit ZIP lacks this coupler change.
Private prefab check build/ccl264/runs/rear4 passed. It mimics nearest-anchor selection on inactive prefabs, invokes native VisualCouplerInit.Init and TrainBufferController.Awake, then moves the mounts out/back/out and calls the production snap update. Relative snap drift below 1 mm. Check actual rear chaining, brake hose, buffer compression and reload in game. ZCouplers not exercised.

## 30 December 2026 - 3.3.4 open, tank fit in progress

Built 3f80fa59 in build/ccl264/3f80fa59 with a clean Creator export, SH282 verified. Separate working build and tester in build/ccl264/tops-front include that bundle and the tank corrections. Neither installed or pushed.
Top sheets and their colliders extend to absolute x .80 and return down the front 40 mm to y 2.40. Both hatches use the left donor with opposite turns and centres at x +/-1.20, z 5.742. Previous offline hatch exports already looked symmetric despite the right-hand offset in game, so verify in game. Arrangement fit tops-front2 and tops-front3 each passed 125 checks. build/ccl264/check-top.py measured at least 16 mm overlap at 636 stations per side and checked both front returns.

## 30 December 2026 - tank licence correction, local only

Native LocoS282A livery 297027 references GeneralLicenseType_SH282 (296943). Use SH282 in the CCL pack. S282 failed at import, although TankVehicle.Compose later copies native.requiredLicense. Career enforcement unverified.
The local pack-sh282 export verifies the new key. Reusing the existing Unity project also serialized empty default brake curves instead of null. Use the corrected builder in a clean Creator project for distribution. Installed pack and tester 30498b0e still use S282.

## 29 December 2026 - 3.3.4 dev, optional 2-6-4T vehicle, local branch 264t-tank-engine

James requested a bundled, radio-only CCL tank engine and a safe fallback for players who opt out of CCL. See TankVehicle/README.md for build and operating details. Earlier checkpoints eb18e103, 4c6e6f27 and 3cb50a34 cover the revised side tanks without running boards, tank fronts and native S060 window/wiper controls.

Installed with DV closed and verified against the build. The core is build/ccl264/final/RearrangedS282.dll (SHA256 5FDD78B640670E8E4CD461DD7DF1D6462E50B46CA12EEB7629A583306ECC3731). The pack is build/ccl264/pack2/ccl_bundle (431DFF06D79B55853E5F5AC65AEDABC8EA0B18CEAF86D28B77A9D0213BCC27A7), installed under RearrangedS282/assets/TankEngine. No standalone pack Info.json. Settings, root metadata and multiplayer bridge unchanged. Include the bundle explicitly in the next package. Existing tester and release ZIPs predate this revision.

- The installed CCL importer reads customcar for type zero. TankExchange keeps the stock type on disk and chooses the CCL prefab at creation only for a prepared, non-unique, single-player ID59. The existing native body reset handles an unavailable tank before couplings are restored. Quantities are preserved inactive. Saving the reset records stock. A tender is not automatically supplied.
- Stage 3 clean. Offline CCL radio/settings scenarios missing, disabled, loader only, Short only and Venti only passed 782 checks each. Both tender packs with the tank passed 784. Includes stale confirmation after loader loss. SpawnOwnership passed 131. BodyRestore passed 2,368 against the installed core including a physical ID59 save without CCL. Bare BrakeSystem in the inactive fixture needed the native S282 initial hasHandbrake=false. No production change for that fixture.
- Arrangement fit ID59 passed 125 checks per cylinder mode in build/arrangement-fit/ccl-ready-two59 and ccl-ready59. ID58 smoke passed in ccl-final58. Earlier isolated compose run build/ccl264/runs/veh5 reported zero missing scripts, untouched donors, air fuse switching and wiper lever output. The vehicle builder matches the successful Unity 2019.4.40f1 export.
- BodyRecipes -TransitionsOnly passed 6,330 offline checks against core 5FDD78B6, including ID59 in both directions. The fixture excludes ID57.
- Awaiting James's game tests. Offline checks replace live spawning and do not prove CCL registration in a world, end-to-end radio deletion/respawn, identity, fees, ownership, gadgets, cab controls or live coupling. Test a normal locomotive, save and reload as tank, then free both ends and change back. Use a separate tender for the return to service.

## 29 December 2026 - 3.3.4 dev: 2-6-4T supplies, fees, collision, handbrake and cab doors (committed locally on 264t-tank-engine; built; installed; tester ZIP only; not pushed or published)

James asked for all the points of the release review to be fixed, "give it the s060 handbrake", the large-map fix to be in, and cab doors that "animate with full native grabbing, scrolling and highlighting".

- Tender link (TankLinks): DV couples the saved tender before the tanks are loaded, and blanked the engine's supply gauges when that tender was later uncoupled. While coupled, the boiler could also draw from both. The TENDER_* broadcast links are now refused when either vehicle is ID59. Headlamp and dynamo links are untouched. A conversion that falls back to the 2-8-2 gets the native links back.
- Career fees (TankFees): each tank is billed for what the engine burns. Moving supplies moves the starting amount too, so nobody pays for the transfer. Starting amounts are saved (tankSupplies waterStart/coalStart, and rearrangedS282TankTransfer on the tender). Paying the tender's fee refills it to full as DV always does, so that refill is slightly cheap after a transfer.
- Paint: the added bodywork wears whatever material the locomotive's own body has, including a theme applied later.
- Collision (TankBody.Contacts): side tanks, bunker, rear panniers and cab back are solid; the coal opening is not. It is a separate group beside [walkable], so body resizing and ZCouplers leave it alone.
- Handbrake (TankHandbrake): the S060's own wheel, label and feeder on the bunker wall at car (-.522, 2.79, -1.496), working the locomotive's own brake. Saved by DV. The driving panel's handbrake works it as well. Removed on changing back.
- Cab doors (TankDoors): the S060's own C_DoorL/R controls wearing S282 platework, so hinge, notches, grab, scroll, highlight and sounds are DV's. They swing in to 85 degrees (80 on the S060, which left the player almost no room). Solid when shut. From a distance a static panel stands in at the same angle. Not saved: doors are shut after a reload.
- Large maps: e0a5fe71 is an ancestor of this branch, and -LongMapOnly now covers ID59.
- arrangement-fit for 59 runs DV's own control, broadcast, fee and brake code on the fitted parts, with DV's layer rules and player size (radius .15, height 1.48, skin .08), and walks that player through the doorway. probe_inputs.py also exports the handwheel and materials.py its material.

Checks (core AA3C0BBE, bridge 7E970229, build/rc/bin, Stage 3, 0 warnings):

- arrangement-fit 59 with two and three cylinders (81 each) and 58 with two and three; 21 managed suites including SpawnOwnership 129.
- BodyRecipes default 926,831, -LongMapOnly 119, -TransitionsOnly 6,330, -TenderOnly 5,337, -LegacyWalkableOnly 45,830. BodyRestore 2,280, BodyDimensions 221, MultiplayerPhysical 103, LocoOwnershipLifecycle 1,149, JointRestoration 130.
- BodyRestore and LocoOwnershipLifecycle caught the handbrake clean-up relying on the car's livery during a world load; it now undoes only what the mod gave.
- Failing before this work and not rerun: the ten suites listed in the review-fix entry below. ScotchRods and ScotchLinkages need private inputs this worktree lacks.
- Cab renders reviewed (build/tank/doors). A stray native effect quad crosses the cab in them; it is not part of the bodywork.
- Not covered: anything in game, VR grabbing, multiplayer (ID59 stays single player only), and paying a fee at a real office.
- Installed at James's request on 29 December 2026 with the game closed: core AA3C0BBE and bridge 7E970229; no other file changed. The complete previous install (core D277DE28) is in build/tank/install-backup-20261229-d277de28.
- Tester ZIP 69E2734A: rearranged-s282-multiplayer/release/3.3.4-test, 37 entries, no readmes, licence files kept (build/rc/tester.py). Not the release package; the 3.3.4 release ZIP still predates ID59.

## 29 December 2026 - 3.3.4 dev: one Multiplayer lookup (committed locally on 264t-tank-engine; not built for release, installed, pushed, packaged or published)

With DV Multiplayer absent or switched off, MultiplayerSync.TryLoadBridge searched UMM's whole mod list on every frame. Found by reading Acegi's Derail Valley Performance 0.1.1, which patches the same call. It now searches once at startup, keeps the entry and reads only its Active flag. UMM fills the list before loading any mod and never adds to it. S060 has the same fix (ef716c7a).

- The installed core D277DE28 and the release ZIP still have the per-frame search. rearranged-s282-multiplayer (3.2.1-dev) has it too, until this branch is merged there.
- Keep the single FindMod("Multiplayer") call inside TryLoadBridge. That mod expects exactly one there and otherwise drops its S282 and S060 patches.
- Checks: Multiplayer 219 and 231, including one search across 600 ticks; that check fails on the old code. The Stage 3 core compiles with no warnings.
- Not covered: anything in game, the two mods running together, and the frame-time saving, which is unmeasured.

## 29 December 2026 - 3.3.4 dev: 2-6-4T review fixes (committed locally on 264t-tank-engine; built; installed; not pushed, packaged or published)

James asked for a check of 2ce0bfde, then for its problems to be fixed.

- Structural and tender-sweep buttons: InRun leaves out ID59, because it parks its tender and every suite needs one attached. A 2-6-4T is never picked as the test locomotive. Reports say it is not covered, so test it by hand.
- Failed conversion: once stock is restored, TankSupplies.Suspend releases the onboard links, so the 2-8-2 can draw on a tender. The radio path rebinds them if it rolls back to the 2-6-4T.
- Failed load: BodyLengthNativeReset reports CouplingShift (2.485 m on ID59), not RearShift (.30 m). The seating code measures the real gap, so this only corrects where it looks.
- ApplyAdriaticGeometry's tank positions are named constants. The drawn result is identical to 2ce0bfde with two and three cylinders.
- Fixtures updated for ID59: AdditionalArrangements, RandomLifecycle, SpawnOwnership, StructuralMatrix (FleetRules models it: tyre to casing .440, trailing gap .513), StructuralReadiness, DriverLayouts and ConnectingRods. All pass. 2ce0bfde had broken the first four, plus DriverLayouts and ConnectingRods where their private fixtures are present.
- New checks: supplies save, reload, pooling and native reset (SpawnOwnership); release and rebind (arrangement-fit); reset coupler offset (BodyRestore); in-game test coverage (StructuralMatrix, StructuralReadiness).
- BodyRecipes -TransitionsOnly also failed on ID59, but only in the fixture: it planned the tender move from the barrel length instead of the recipe's coupler move, which production uses. Corrected; 6,330 checks pass, including the 2-6-4T converted with its tender coupled. It still skips the Fat Fellow.
- Build core D277DE28, bridge 4DA3D0AF (build/review/bin2, Stage 3, 3.3.4). BodyRecipes 926,831, -TenderOnly 5,337, BodyRestore 2,280, BodyDimensions 221, JointRestoration 130, MultiplayerPhysical 103, LocoOwnershipLifecycle 1,149, DynamoJoint, PhysicsGate, LmsStaticGeometry, and arrangement-fit for 59 (two and three cylinders) and 58 pass, as does every offline suite that passed on 2ce0bfde.
- Failing here on the parent 75c6061b too, and not touched: BigEndOiling, BodyTransitionChecks, CylinderCasingIntegration, DuctPresentation, LittleBoy, PipeClearance, PrairieCylinders, PrairieMotion, ScotchGlider, StepClearance.
- Installed at James's request on 29 December 2026 with the game closed: core D277DE28 and bridge 4DA3D0AF, both matching the build and newer than the UMM cache. No other file changed, including Settings.xml. The complete previous install (core F5A84DC0) is in build/tank/install-backup-20261229-f5a84dc0.
- Native probes given the installed mod folder (-ProductionMod, or -Mod for arrangement-fit) re-export meshes into it. Four generated OBJs there were rewritten this way; all are byte-identical to the earlier copies. Use a staged copy of the mod instead.
- Not covered: the failed-load path as a whole, live tender transactions, curves, and anything in game.

## 29 December 2026 - 3.3.4 dev on 264t-tank-engine

ID59 is now 2-6-4T Tank Engine on the Wheel Rearranger, with the per-layout three-cylinder option.
ID58 remains the tender Adriatic. James approved the balanced stance. Single player only for ID59.
Installed and SHA256-verified build/tank/pannier-fit/RearrangedS282.dll on 29 December 2026.
F5A84DC05702B5197A358D5B790FABF99F6EFCBCB14DB5AF5A0AE51A1CA0CF94
12,000 L water and 3,500 kg coal. Settings untouched. Awaiting James's gameplay testing.
See evidence/tank-engine-trial/README.md and build/tank/final-views. Release ZIP predates ID59.

Stop on clear track with regulator closed, stock tender attached and its rear clear. Step off tender.
Conversion transfers available supplies up to capacity and parks the tender handbraked. Pull forward.
Check firing, both water targets, coal refill, save/reload and both cylinder choices. Free both ends
and hoses before changing away from ID59, then return to the tender manually.

## 29 December 2026 - 3.3.4 open: 2-6-4 Adriatic (ID58), two or three cylinders (committed; built; packaged; installed; not pushed or published)

James: a 2-6-4 that looks balanced and well stanced, with suitably sized drivers, possibly spoked lead wheels, and the existing three-cylinder option. Two radio entries were asked for: this tender engine, and a later "2-6-4T" tank engine (not started; next free ID is 59).

- Proportions follow the BR Standard 4 and LMS Fairburn 2-6-4Ts (5 ft 8 in / 5 ft 9 in drivers, 15 ft 4 in coupled wheelbase, 3 ft / 3 ft 3.5 in carrying wheels). Both are tank engines; the Duke of Gloucester is a 4-6-2.
- Car z: drivers 7.850 / 5.600 / 3.350 (radius .8636, 2.25 m apart), main rod on the middle axle, cylinders at the native place, lead axle 10.725 midway between cylinders and pilot, trailing axles 1.66 / -.09 in the Little Boy's two-axle frame. Body delta 1.05, cab front over the rear trailing axle. Carrying wheels are the native spoked trailing wheel at radius .423. Reservoirs sit on the running board.
- WheelRearranger.Adriatic.cs holds the layout. DriveRetarget.BindSplitLink is new: with the main axle this far back the expansion link needs its own shift (.55 m ahead of the cylinder side), and the lifting gear, reach rod and lubricator rod follow it (CarryNearPin).
- Three cylinders: the inside crank is on the middle axle (InsideMotionShift); the inside rod passes 58 mm and the slidebar 74 mm over the leading axle. Off by default, like the others.
- Takes the powered tender and all tender options. Random spawn defaults off. The bogie frame option is not offered because the truck already has that frame.
- RemoveSelectedTrailingTruck now hides a two-axle truck frame too. The Little Boy left its frame behind.

Checks (core 2C0E0B61, bridge 7261A5B5, build/adriatic/bin, 0 warnings):

- New evidence/arrangement-fit (Run.ArrangementFit.ps1): runs the production conversion on the native meshes in a private Unity player, poses all 15 native animation keys and exports the drawn result. 58 with two and three cylinders and the 4-6-2 as control pass; renders reviewed. It caught carrying wheels drawn twice and a lubricator rod .45 m too long, both fixed. Animator quartering, live physics, bogies and couplers are stand-ins there.
- 23 offline suites, the reverser-link fixture, AirLines, BodyRestore 2,276, BodyDimensions 221, MultiplayerPhysical 103, LocoOwnershipLifecycle 1,149, BodyRecipes default 926,831, -PhysicsOnly 14,889, -TenderOnly 5,337, -ContactFramesOnly 5,562, -LongMapOnly (114 of 114 restored) and Stirling native fit pass.
- StructuralMatrix, RadioSettings, RandomLifecycle and CatalogueContinuity now compile as the shipped build (B99_TURBINE_TRIAL), so IDs 56-58 are covered. FleetRules models 58: tyre to casing .090, trailing gap .403.
- BodyRecipes physics now covers IDs 56-58. -TransitionsOnly (6,308) and -LegacyWalkableOnly (45,026) pass and cover 58, but skip the Fat Fellow (57), where they already failed on 3.3.3. In -LegacyWalkableOnly the probe ignored its forward body (2.03 m). In -TransitionsOnly production refuses with "Unexpected rear-coupling change during conversion"; not investigated, so 57 converted while coupled is unproven offline.
- Stale fixtures repaired: ThreeCylinder (missing ArticulatedFrameClipper) and FleetFeatures' truck stub.
- Failing before this work and not touched: PrairieMotion, PrairieCylinders, ScotchDispatch, ExpressMountain, RendererLifetime, LittleBoy (missing stubs). evidence/hidden-linkages/validate.ps1 and LittleBoyLinkages reject the installed structural report (ID37's drive is .119 degrees off straight in it), so those checks need a fresh report. PreliminaryPhysics is retired.
- Packaged: release/3.3.4 ZIP 046892E4, 42 entries (build/adriatic/package.py, from the 3.3.3 ZIP); Validate.PackageLayout.py passes clean, over itself and over 3.3.3. An in-progress 3.3.4: more commits are expected, so README.md and repository.json stay at 3.3.3 until release.
- Installed over 3.3.3 with the game closed: 42 files match the ZIP, Settings.xml unchanged, DLLs newer than the UMM cache. This also installs the large-map save fix below. The complete previous install is in build/adriatic/install-backup.
- Nothing has been seen in game. To check there: 2-6-4 with two and three cylinders at speed and in both directions, tight curves (lead wheel against pilot, truck against ashpan), reverser and lubricator rods, powered tender, trailing truck removed, save and reload, return to stock, and a structural run (110 running-gear cases).

## 28 December 2026 - 3.3.4 open: saves on very large maps, and a failed loco no longer costs the save (committed; built; installed with the 2-6-4 build above; not pushed or published)

3.3.4 stays open for more commits (James). README, repository.json and release-copy still describe 3.3.3 and are updated when it is packaged.

Player report: every car was deleted on resuming a save on a 67.6 km Mapify map. The log is from 3.3.3, not 3.3.0. The second S282 (L-035) failed with "Coupler anchors do not match the requested body-length change", and our load handler then deleted all cars.

- Cause: BodyLengthDimensions measured the coupler distance from world positions with a 1 mm tolerance. DV creates saved cars at raw map coordinates (player at 57018, 202, 38085) before WorldMover.ForceMove, where float positions round to 4-8 mm. Nothing was wrong with the loco, its length or the map. The stock map is mostly spared because its coordinates stay under about 16 km (0.14% of simulated poses at the far corner).
- Fix: the distance uses the anchors' local positions. DV's own cached length is still measured in world space, so the baseline check allows 20 mm (smallest body change: 109 mm). Physical and Presentation matrices use RelativePose for the same reason.
- James: a failing loco must not be deleted but reset to the native 2-8-2 and native tender. BodyLengthNativeReset undoes body, boiler, mass, gadgets and moved bogie pivots of that loco only; saved pressure and water are kept. Everything else loads as saved. A Short or Venti tender is exchanged for the native one once it is ready.
- The loco (or, if its front is coupled, the cars behind) is moved to close the coupling gap left by the old body length.
- The save file is copied to rearranged_failed_load_*.bak whenever a loco is reset, and the log names the loco and reason.
- Limits: the Short/Venti tender is kept, with a log warning, in multiplayer or when it cannot be exchanged within 30 s (for example cars behind it). If a body cannot be taken off, the loco keeps it. A failure of DV's own load still clears the cars, as before. Unique-car recall and multiplayer replicas still refuse a bad body and delete nothing.
- The player's save: our handler had already copied it beside the original as rearranged_failed_load_20261229-050138_N.bak. That copy should load on 3.3.4; it has not been tried.

Checks (core 80D3512C, 0 warnings, build/3.3.4/release-candidate; items marked * ran on A4EA6AD2, which differs only in one log message):

- New Validate.BodyRecipes.ps1 -LongMapOnly*: three positions up to 66 km, then all 56 body recipes twice at the player's position. 3.3.3 restores 64 of 112; the fix restores 112 of 112, contacts within 0.002 mm of the same restore at the origin.
- BodyRestore 2,276, LocoOwnershipLifecycle 1,149 in both orders, SpawnOwnership* 125, all with new reset cases (ownership, price, pressure and water kept; neighbours keep their bodies). BodyRecipes default* 926,288, including seating a reset loco.
- BodyDimensions 221, -TenderOnly 5,334, -ContactFramesOnly* 5,562, MultiplayerPhysical 103, and the other offline suites* pass. Stirling native fit* passes.
- Failing, and identical on 3.3.3: -TransitionsOnly and -LegacyWalkableOnly, both at layout 57 after every earlier layout passes, and Run.DrivenSprings.ps1 (null reference in its own probe). Not investigated. LocoOwnershipTeleport (6 cases) tests only LO's own code, as noted earlier.
- Run.DrivenSprings.ps1 and Run.NativeFit.ps1 were missing probe files in their compile lists; added.
- Not tested in game: a real load on a large map, and the reset with its tender exchange.

Draft player text: "Fixed every car being deleted when resuming a save on very large custom maps. If one S282 cannot be restored, only that locomotive now returns to the standard 2-8-2 and tender; everything else loads normally."

## 19 December 2026 - 3.3.3 rebuilt: Stirling firebox closed (committed; built; packaged; installed; not pushed or published)

James confirmed Short and Venti servicing in game, then reported that the 4-2-2 firebox still shows the fire bed and inner surfaces through both sides. f073da27 was in the build, with two faults:

- The casing was inside out. StirlingPresentation wrote car-space winding into s282a_body, which hangs under a mirrored transform. It now reverses the triangles when toCar.determinant < 0, as CoverUnderCab already did.
- The native chamber and coal bed (cab interior, 2 m shift) are wider, longer and deeper (y .16) than the casing (y 1.33). New StirlingInnerFirebox refits both after the interior loads and restores them on return to stock, like TurbineFirebox. Simulation, fire door and shovel target are untouched.
- The drawn casing (StirlingFirebox.VisibleShape) now runs back to the backhead, has no rear wall or lid (they would block the fire door view once facing out), and its rim runs forward to z 5.16 over the opening under the boiler. The contact shape is unchanged.
- Why December missed it: its winding check ignored the mirrored transform, and the Blender preview turned faces by their normals. NativeFitProbe.CheckFirebox now judges facing as Unity draws it and checks the chamber corners fit. It fails on a build without the flip. Run.NativeFit.ps1 was missing PilotProbe.cs.
- Checks: build/3.3.3-firebox/bin core FED952C8, 0 warnings; Stirling native fit 47,688; 11 offline suites and BodyRecipes -TenderOnly; package layout and tender service checks pass. Culled offline renders show no chamber from outside and a clear fire door view. Flame particles and the fitted interior were not exercised offline.
- Packaged: release/3.3.3 ZIP FA9F4426, replacing AA64ABFB (kept in build/3.3.3/superseded-zip).
- To check in game on the 2-2-2 and 4-2-2: both sides with the fire lit, the coal bed and flames through the fire door, shovelling, and return to stock.

## 19 December 2026 - 3.3.3: serviceable Short and Venti tenders (committed; built; packaged; installed; not pushed or published)

- 3.3.2 plus the 1.0.8 tender packs from the entry below. No code change apart from the version.
- Checks: build/3.3.3/bin core and bridge, 0 warnings; 11 offline suites and BodyRecipes -TenderOnly (5,334) pass. Validate.PackageLayout.py passes clean, over itself and over clean and mixed-up 3.3.0 to 3.3.2. check_service.py passes on the packaged bundles.
- Packaged: release/3.3.3 ZIP AA64ABFB, 42 entries (build/3.3.3/package.py).
- Installed over 3.3.1 with the game closed: 42 files match the ZIP, Settings.xml unchanged, DLLs newer than the UMM cache. The old RearrangedS282_ExtendedTender and RearrangedS282_ShortenedTender folders were moved out of Mods. The complete previous install is in build/3.3.3/install-backup.
- repository.json lists 3.3.3 first: publish the release before pushing main.
- James confirmed in game on 19 December 2026 that the tenders work.

## 19 December 2026 - Short and Venti tenders could not be serviced (source fixed; tender bundles built; not packaged, installed or published)

Player report on 3.3.2: neither water nor coal service stations register the Venti tender, spawned or not.

- Cause: PitStop.OnTriggerEnter ignores any collider not tagged MainTriggerCollider. The stock LocoS282B collision box has the tag. CCL cars get it from CCL's ServiceCollider component, which both tender packs have always lacked. The 3.3.2 folder change did not cause it: its bundles are byte-identical to 3.2.2's.
- Fix: ExtendedTenderBuild.cs adds ServiceCollider to the [collision] box and refuses to export without it. Packs are 1.0.8. Object dumps of old and new bundles differ only by that component.
- Checks: new TenderVariants/Extended/check_service.py fails on 1.0.7 and passes on both 1.0.8 bundles; check_shovel.py and the broader serialized tender checks pass.
- Bundles: build/tender-service-1.0.8/ccl (Venti 90ecc359, Short a432a612). Filling water and coal in game is not yet tested.

## 18 December 2026 - 3.3.2: one-folder package so UMM updates keep the Venti tender (committed; built; packaged; not pushed or published)

Report (logs from James's B:\Steam install): Venti greyed out, CCL "car ID already ingame" for RearrangedS282_ShortenedTender.

- Cause: UMM's installer (UnityModManagerApp/Mods.cs InstallMod) takes the first Info.json in the ZIP as the mod and, if it is installed, replaces the first folder of every entry with that mod's folder. Our three-folder ZIPs (3.2.0 to 3.3.1) were flattened on update: Short's Info.json and ccl_bundle overwrote the others. 3.3.1 listed the Venti Info.json first, so an update went into the Venti folder. Clean installs and DV Mod Manager 0.2.0 are not affected.
- Fix: the bundles ship unchanged at RearrangedS282/assets/Tenders/Short and Venti (as the S060 does); CCL searches all subfolders of an active mod. There is one Info.json and one top-level folder. Livery IDs are unchanged, so saved tenders keep their type.
- Old tender folders left in Mods, or a stray RearrangedS282/ccl_bundle, only repeat the CCL "already ingame" error. README and changelog tell players to delete them.
- Validate.PackageLayout.py replays UMM's steps. Run it on every release ZIP. 3.3.2 passes clean, over itself, and over clean and mixed-up 3.2.2, 3.3.0 and 3.3.1.
- No code change from 3.3.1 apart from the version. Player texts have corrected version labels.
- Checks: build/3.3.2/bin, 0 warnings; 11 offline suites and BodyRecipes -TenderOnly pass. CCL loading the nested packs was not seen in game.
- Packaged: release/3.3.2 ZIP 5FEC8DE9, 42 entries. repository.json lists 3.3.2 first: publish the release before pushing main.

## 18 December 2026 - 3.3.1 published on GitHub; repository docs refreshed (docs only; no build)

- v3.3.1 tagged on a6111bda and released on james-taplin/dv-rearranged-S282 with ZIP CD05457A, then main pushed. repository.json on main lists 3.3.1 and 3.3.0; both downloads answer. Nexus upload remains James's.
- README.md rewritten for 3.3.1. It still opened with 0.3.0-indev and 2.1 text; that history is in Git and STABLE_2_1_RELEASE.md.
- release-copy/3.3.1 now also holds ARRANGEMENTS, UMM_OPTIONS, CREDITS and THIRD_PARTY_NOTICES with the version labels corrected. The published 3.3.1 ZIP still has the old labels (3.2.0, 3.2.3, 3.2.0, 3.1.2); use these copies in the next package.

## 18 December 2026 - 3.3.1: Fat Fellow pilot collision box, mod manager repository (committed; built; packaged; not pushed or published)

Player report on 3.3.0: the 4-8-8-4 pilot hits road crossings and damages the locomotive.

- Cause (calculated from the native LocoS282A prefab; the hit itself was not reproduced in game): [collision]/front is pitched about 55 degrees. BodyLengthRecipe grew it along its own axes for the .52 m nose stretch, which dropped its lowest corner from .253 to .008 m above the rail. Only id 57 has a PilotStretch.
- Fix: the stock-sized box is carried by PilotOffset (2.55 m), so the front edge stays at z14.329 and the bottom at .253. It leaves about .34 m between this box and the body box.
- TenderProbe's old assertion required the stretch. It now requires the stock size, and CheckCollisionBottoms checks that no recipe's collision box sits lower than stock.
- Info.json has a Repository line to repository.json on james/main. That file now lists 3.3.1 and 3.3.0 (the inherited upstream 1.x entries are removed). Its 3.3.1 link works only once the v3.3.1 GitHub release exists with the asset name Rearranged.S282.B99.Fork.3.3.1.zip. Publish the release before pushing main, or managers will be offered a missing download.
- Checks: build/3.3.1/bin core 6E026FF1, bridge 59F2E423, 0 warnings. 11 offline suites pass (BodyRestore needs -ProductionCore with the candidate while the installed version differs). BodyRecipes -TenderOnly passes, 5,334 checks. Not seen in game.
- Packaged: release/3.3.1 ZIP CD05457A, 44 entries.

## 17 December 2026 - 3.3 Nexus description refreshed

- [Paste-ready Nexus description](release-copy/3.3.0/NEXUS_DESCRIPTION.txt) keeps James's page layout, skin credits and request list. Checked against the 3.3.0 source, cumulative changelog and packaged arrangement list. The Stage 3 radio has 58 layouts, with 50 eligible for Powered and 14 for three cylinders. The tender settings now select Powered, Short, Regular or Venti per layout. Short and Venti need CCL, and swapping the tender vehicle is single-player only. The Realistic Firing wording reflects multiplayer support for its extra boiler data and the earlier reports involving Realistic Cylinders.
- Page copy only. The 3.3.0 ZIP and installation were untouched, and the Nexus description is ready for James to paste.

## 16 December 2026 - cab trace no longer reports the mod's own control moves (committed; built; packaged; installed; not pushed or published)

The trace's pivot drift is measured from the first home it saw. The external C_Dynamo (moved with the cab by BodyLengthCab.RememberJoint) and C_BrakeCompressor (moved with its pump by JointAnchorRestoration.MoveJointed) have their connected anchors rewritten on purpose. So every conversion logged drift equal to the move (the 20:14 run had 256 lines, all from these two; no interior control was ever flagged).
- New CabControlTrace.Rehome(joint), called at each of the mod's deliberate connected-anchor writes: BodyLengthCab.RememberJoint, JointAnchorRestoration.MoveJointed, and JointAnchorRestoration.Restore when it moves a joint. The trace then re-records the home after the move, so only drift the mod did not make is reported. Interior joints are never written since 4c99901b, so they keep their first-seen homes.
- Checks: build/3.3.0-final/bin core D7ACB5EF, bridge 54A655AF, 0 warnings. 11 offline suites pass (lab skipped). Not seen in game.
- Packaged: release/3.3.0 ZIP 9A7EEA86 (44 entries, DLLs restamped). Installed with the game closed; Settings.xml unchanged; no stale cache.

## 16 December 2026 - UMM tenders out of the structural test, tender sweep waits for rest, 2-12-x three-cylinder delivery pipe hidden; 3.3.0 repackaged (committed; built; packaged; installed; not pushed or published)

James's structural run on b10d13b1 (stage2-runtime-checks.json, 20:14) passed 106/106 running gear, then stopped at body row 81 (41 -> 42 with Venti): "Visible oilcup has drifted away from its provider", 2.68 mm against the 2 mm limit. Only Venti rows had a gap, and their rows recorded the train still rolling at 3-6 cm/s: WaitForConversionReady gives up after 3 s. Player.log also had three native TrainsOptimizer.FindCloseStationaryCarAndForceStateViaCoupler NREs, each just after a tender replacement.
- James: take the UMM tenders out of the structural test again (the b10d13b1 hunks in Stage2RuntimeChecks.cs and .Dynamo.cs are reversed; the unused SettingsTender went with them). Fresh-spawn and radio tenders are unchanged. Articulated and tender sweep tests otherwise untouched.
- Tender sweep: WaitForTenderRest after every swap and after the restore. The loco and tender must stay inside ReadinessError's limits, with no coupler joint adaptation, for 0.5 s (30 s timeout) before anything is measured.
- 2-12-x three-cylinder (MoveAirPumpClearOfLevers): every s282a_air_pump_output_pipe renderer is hidden while the pump is moved and restored with it. James: the pipe ends in the air in front of the lifted pump. AirLineJoiner writes its tubes into that pipe's own mesh, so they hide with it. b10d13b1's x-4-x/x-6-x refit is kept.
- Checks: build/3.3.0-final/bin core 458AB599, bridge C5C81A0F, 0 warnings. 11 offline suites pass; ArticulatedPipework (lab) skipped per James's rule. Not seen in game.
- Packaged: release/3.3.0/Rearranged S282 B99 Fork 3.3.0.zip BE4BC895, 44 entries, DLLs and docs restamped. Installed from it with the game closed: 44 files, Settings.xml unchanged, stale RearrangedS282.dll.38853.cache removed. The previous ZIP and DLLs (b10d13b1) are in the session scratchpad.

## 16 December 2026 - info boards wired in, settings tenders on fresh spawns and in the structural body sweep, x-4-x/x-6-x delivery pipe refitted (committed; built; installed; not packaged or pushed)

James, three pre-release fixes: the info boards never show the rearranged name and mass; fresh spawns and tests must use the tender chosen per arrangement in the settings (the radio already does); a stray L-bend pipe hangs off the front on some conventional and three-cylinder layouts with a moved air compressor.
- Info boards: InfoBoard (30dcc403/2dea4026) was never active. The B99 build registers each patch by hand (no PatchAll), and its CreateTrainCarPlates postfix and HUD patch were never registered, so no board was rewritten on any path. InfoBoard.Register now patches both from Main.Load beside TenderPlates; both targets were checked in the installed Assembly-CSharp. The board takes its car and plates controller from the patch.
- Fresh spawns: the spawn tender was applied only when random arrangements were on. ConventionalArrangementState.Fresh now marks every newly spawned normal S282 (not saves, unique cars or multiplayer sessions), and WantsSpawnTender uses it, so a stock 2-8-2 spawned with random off also takes its chosen Short/Venti tender. Powered was already applied from the settings on every switch.
- Structural test: the body sweep and the generator-on walk now fit each layout with SettingsTender(id) (its settings choice) through the radio's tender path, wait for a swapped tender to settle, fail a row whose fitted tender differs from the choice, validate presentation with the powered flag, and restore the starting arrangement and tender choice. The running-gear stage keeps the stock body and tender car (its powered/ordinary matrix is unchanged; the tender vehicle can only be swapped on the body path). The generator-on walk's last-row test now counts its own (articulated-only) case list.
- Delivery pipe: Show4Drivers/Show6Drivers set s282a_air_pump_output_pipe to z -0.58 and length x1.12. The split body's pipe pivots at the car origin, so that pose put the pump end and its L-bend about 0.55 m ahead of the pump (native pipe z8.93..10.00 -> 9.42..10.62; pump rear port z10.07 after its 7 cm move). FitAirPumpOutputPipe measures the native pipe and stretches it so the tank end moves with the tanks (-0.10) and the pump end with the pump (+0.07). RecipeProbe's fixture mirrors it.
- Checks: Stage 3 Release build/3.3.0-boards-tenders/bin core 93C06BB9, bridge 5ADAD268, 0 warnings/errors. 11 offline suites pass (ArticulatedPipework skipped per James's no-lab rule); RadioSettings needed an InfoBoard stub in its fixture. The full BodyRecipes probe was not rerun for the fixture change.
- Installed for James to test before packaging: both DLLs copied to Mods/RearrangedS282, the stale RearrangedS282.dll.2286.cache deleted, the game closed. Previous DLLs (core ACD45264) are in the session scratchpad (installed-before-boards-tenders). The release copy and Nexus ZIP are not updated. Not yet seen in game: boards on all conversions, fresh-spawn tenders, the structural sweep with non-regular tender choices, and the refitted pipe.

## 16 December 2026 - 3.3.0 Nexus package rebuilt from HEAD (packaged; installed; not pushed or published)

- release/3.3.0/Rearranged S282 B99 Fork 3.3.0.zip (CF973098, 44 entries) now carries core ACD45264 and bridge D24AA797 (f2b1e2ac source), plus the release copy updated with the coupler hook, cab interior rebuild, simple articulated steam swing, cast single support on the pilot bearing block, both-end hanger clamps, the Car Changer trailing-separator path fix and the brake handle clearance log. The previous ZIP is in the session scratchpad. The installed DLLs already match; the installed README and CHANGELOG were refreshed.

## 16 December 2026 - no-truck front support: cradle on the boiler, bearing block on the pilot (checked; HEAD installed)

James asked for 13cf9470's support to be split so the cradle and leg ride the boiler and the bearing block rides the pilot. It already is: the cradle, arms, leg and foot are built into `s282a_front_boiler_support` (BodyLengthMesh.CastCradle), which stays under `Static_LOD0/s282a_split_body` on the boiler. The bearing block is added to `s282a_frame_box_front` (ArticulatedPilotFittings.AppendSoleRisers), which CarryPilot moves under the front engine (`MovingParts_LOD0/pin/front`). The 3.2.3 air-lines scene dumps show these parents on all three no-truck layouts (40, 41, 52) and on every other girder layout. 13cf9470 changed only the shapes, not these parents. In the native LOD0 and LOD1 exports, only `s282a_front_boiler_support` holds a saddle island, so no pilot part gets a cradle copy. No code change.
- Installed HEAD f2b1e2ac: build/3.3.0-support-check/bin core ACD45264, bridge D24AA797 (built in its own output folder, so the hashes differ from the fork's identical-source 92DD2A50). 12 offline suites pass. Derail Valley was closed; Settings.xml unchanged; there was no stale cache. The previous DLLs (656488fb) are kept in the session scratchpad. Release copy and Nexus ZIP not yet updated.

## 16 December 2026 - simple articulateds: outboard steam run swings to the rear engine like the compounds (committed; built; not installed)

James: on the simple Fat Fellow the rear cylinders part from the outboard steam pipe at high articulation angles. d0b31931/591e120d (14 Dec) fixed this for compounds only. On simple layouts the run stayed on the boiler while PlaceRear yaws and shifts the rear engine (see the rear-engine-root-moves note).
- ArticulatedSteamRoute: simple layouts now take the compound pattern. The neck and turn stay on the boiler, a ball sits on the smokebox collar, and a packed swinging sleeve runs straight aft to a ball just ahead of the front link's tee. From that ball aft, the run, the tee, the link feed and socket, and the rear chest ride on the rear engine together (first rocker fixed owner = rear chest owner). If there is no room for a 1 m sleeve, the run, tee and socket stay on the boiler (KeepTeeOnBoiler) with a route note. Compounds are unchanged.
- Checks: Stage 3 Release build/3.3.0-simple-swing/bin core 92DD2A50, 0 warnings/errors. By James's instruction no lab was used. A lab run during development, before he stopped it, showed every simple layout (31, 32, 38, 40, 47, 50, 55) swinging with no route notes. It also showed the new left barrel crossing a body part near z7.13, as the compound barrels already do (37/42/45/52); worth a look in game. The Fat Fellow (57) itself is not in any capture: first seen in game.

## 16 December 2026 - full body-recipe probe brought up to date with the articulated girder and the fleet deltas (committed; probe-only, no mod change)

James: look into the arrangement 46 failure. The full Validate.BodyRecipes.ps1 (no pilot or section flag) had been failing on the installed 3.3.0 as well. The mod was right; the probe was stale in three places:
- Since 17b26450 (14 Dec), every articulated layout replaces the native s282a_front_boiler_support plate with the built girder (BodyLengthMesh.BuildTrucklessGirder: top girder from 8.32 m, sole cap to SoleFront+.01 = 10.55 m, sole 2 x .67 m). On girder layouts the probe now checks that extent (plus BodyAdvance), the 1.34 m width and the 1.095-1.89 m height, instead of the native plate's rigid move, width and height. 2-10-10-2 measured 8.32 / 10.55 / 1.34.
- FitTrucklessNose shortens the pilot rib's rear return on girder layouts, so the pilot parts' rear edge is the deck (10.70 m), not the native 9.81 m. That one rear check is skipped for s282a_pilot* on girder layouts; their front, width and height checks remain, and PilotProbe covers the pilot against the swinging engine.
- PhysicsProbe kept a hand copy of every body delta (FleetDelta), last updated 1 Dec; production has changed since (id 6: -1.82 vs the copy's -1.57, among others). The deltas are approved against FleetRules.cs by StructuralMatrix, so PhysicsProbe and TenderProbe now take BodyPhysicsProfile.Delta and check the boiler, definition and anchor distance follow it, over the same ids 0..55.
- Result: full BodyRecipes on core 72C10123 passed, 926,101 checks (build/3.3.0-interior-reload/recipes-girder5). This also runs the cab interior rebuild assertions on all five body arrangements.

## 16 December 2026 - wandering cab controls: the cab interior is rebuilt in place instead of having its joints rewritten (committed; built; not packaged or installed)

James: players report cab controls detaching and wandering; one fire door handle came off the door and moved across the cab until it blocked the reverser. Find the cause.
- Cause (decompiled DV control code plus our BodyLengthCab): every cab control is a free rigidbody jointed to car.interior's kinematic body, which never moves. On a lengthened or shortened body, BodyLengthCab slid the loaded interior away from that body and rewrote every control's connected anchor twice per conversion (back to stock, then to the new shift). Returning to stock also switched lever auto-anchor back on. Each write makes PhysX re-measure the joint from wherever the control is at that instant, so a momentary error became the control's permanent new home, cumulatively. Cab control joints have no break force, so a "detached" control is hinged at a wrong point.
- Rule-out (James's condition), proven from the installed assets (evidence/body-length-tests/interior_joint_inventory.py, output build/3.3.0-interior-reload/interior-joint-inventory.json): every S282 cab control is inside the LocoS282A_Interior prefab (10 Lever, 4 Rotary, 1 Button, 1 Puller, 1 Wheel specs plus the Obi whistle rope), all now on the rebuild path. The interior-side roots BodyLengthCab still moves with joint edits ([cab], [internal area], [grabpass hack], [interior LOD], [cab lights] - gearlights, StuffThatCanBeDisabledWhenNotClose dry volumes, audio [sim] Engine) carry no control spec, rigidbody or joint, and native TrainCarColliders only re-parents [cab] into the interior. [persistent interior] does not exist on the S282. So on the interior side the at-rest code (JointAnchorRestoration.TurnToRest) now handles no joints; it is used only by the external controls, as James asked. Native WheelBase builds its hinge in Awake, and RotaryBase in OnEnable when the parent already has a body, both inside Instantiate before InteriorLoaded fires, hence the prefab offset rather than a move in the loaded event. No conversion code edits the loaded interior apart from interior-loaded handlers (compound gauges, turbine trial scans), so a reload loses nothing.
- Fix: a Harmony patch on TrainCar.LoadInterior offsets the interior prefab by the cab shift for the instantiation and restores the shared prefab in a finalizer. Every control is therefore built by the game already in place, with native anchors. A change of shift reloads the interior the way the game does in RefreshLoadedPrefabsExplodedState (UnloadInterior; LoadInterior). BodyLengthCab never moves the loaded interior or remembers its joints. A blocked or failed reload is logged and the conversion continues.
- Unchanged by James's instruction: the external controls (windows, dynamo, toolbox via BodyLengthCab; brake release, oil cups, compressor valve, lubricator via MoveJointed), JointAnchorRestoration and the tender. The windows' one-notch flick after conversions is therefore still open.
- Trace: CabControlTrace now measures pivot drift, meaning how far a joint's connected anchor has moved in its mount's frame since first seen. The watchdog flags drift above 1 cm. The old anchor gap gave false alarms for button and puller travel (brake release, damper) and could not see a control already pulled onto a wrong anchor.
- Checks: Stage 3 Release build/3.3.0-interior-reload/bin core 72C10123, 0 warnings/errors. 12 offline suites pass; SpawnOwnership needed a BodyLengthCab.Register stub. BodyRestore on 72C10123: 1,946 passed. Pilot rig on 72C10123: 26,006 passed. The full BodyRecipes probe passed arrangements 36, 0, 34 and 39 in full, including the new cab assertions (cab not slid; reloaded cab not slid; interior joint keeps its native anchor and is never edited or owned; prefab built at the moved place and put back). It then fails on arrangement 46 at "Native body part rear envelope: s282a_front_boiler_support 8.32 / 10.48287". HEAD's probe on the installed 3.3.0 core fails identically, so this predates the change (with that check skipped locally, the same part's front envelope fails next: 10.55 / 10.55277). Still open.
- Not seen in game: a structural run plus manual conversions with the cab occupied, checking that no control's pivot drifts; the multiplayer reload path; holding a control during a conversion (the reload makes the player let go).

## 16 December 2026 - Fat Fellow front coupler hook lost after a drive (committed; built; not installed)

James spawned a Fat Fellow, drove a loop with an overhead camera, and at the end the front hook was gone; the air hose and cock stayed. ZCouplers is not installed, so this is the native chain.
- Native (decompiled): ChainCouplerVisibilityOptimizer on BuffersAndChainRig disables only the chain (not hoses) when its probe is out of view and the camera is over 50 m away, and re-enables chain and hoses on OnBecameVisible. Native prefab: ChainCoupler root -> drawgear pivot (ChainCouplerFixPositionBug) -> CarHook mesh. ChainCouplerInteraction is on the ChainCoupler root (VisualCouplerInit reads visualCoupler.chain.GetComponent<ChainCouplerInteraction>()); it records localPosition in Awake and writes it back in Entry_Enabled on every enable.
- NativeChainReset.Follow only updated FixPositionBug on the mount, which is on the child, so it never did anything for the chain. If the chain woke before the mod moved the mount (Fat Fellow pilot advance, body length), every optimiser disable/enable put the whole coupler back at its stock place inside the advanced pilot. Follow now also sets ChainCouplerInteraction.originalLocalPosition on the mount to its current place. All existing callers (MoveArrangementPilot, body-length mounts and heal, restore) already call Follow.
- An earlier idea (BindArticulatedLods adopting the optimiser probe renderer) was ruled out: the pilot is carried after the LOD bind.
- Checks: Stage 3 Release build/3.3.0-chain-hook/bin core 03B58C00, bridge 9F633957, 0 warnings/errors; 12 offline suites pass. Not seen in game: repeat the drive, view from over 50 m, come back and check the hook is on the beam.

## 16 December 2026 - 3.3.0 held open; structural run on the release build; handle clearance logged (committed; built; not packaged or installed)

James: check the struct test and logs, and keep 3.3.0 open for a couple more tweaks. The release/3.3.0 ZIP (8E3E5BEF...) is now a candidate, not final.
- stage2-runtime-checks.json 10:44, version 3.3.0 on the installed release build: passed, 106/106 running gear, 6/6 Erie, 156/156 body conversions, mechanical/attitude/stock/arrangement all restored. Player.log: no mod exceptions (the one NRE is native TouchscreenBase), Extra Lamps glass read from its bundle, no "left at stock". Control trace again: C_WindowL/R one notch (0.167) after several conversions, C_Dynamo = generator-on suite, brake_cylinder_release 2 cm off its joint right after a conversion on both L-029 and L-084, C_Damper 7 cm off on L-084 148 s and 170 s after one.
- The brake release driver check never slid the handle on any arrangement (no "clear the drivers" line, no warning), but its silent paths (no drivers found, no handle mesh) could not be told apart from "already clear". The placement line now adds "nearest of N driver(s) X m clear", "N driver(s), none beside it" or "handle mesh not found for the driver check". Build build/3.3.0-handle-log/bin core 3EC5A686, bridge FE536A93, 0 warnings/errors. Logging only; no suites rerun.

## 16 December 2026 - 3.3.0 release package (committed; built; packaged; installed; not pushed or published)

James: merge the other session's commits, package 3.3.0 for Nexus and install after validation.
- Source: 9b3805ae on 3.2.1-dev, including the other session's 30dcc403 and 2dea4026 (info boards). No other branch has unmerged work for this line: the 3.X.X-dev commits are already here (cherry or re-applied, e.g. 7312f367) or obsolete 3.1.x version documents.
- Package: release/3.3.0/Rearranged S282 B99 Fork 3.3.0.zip, 44 entries, forward slashes, the same entry list as release/3.2.2. SHA256 8E3E5BEF57E07AC83015EF08B7C27ED8426E8F67C7E631B9F4A033262D003738. Core 7F4582F1 (7F4582F132A88465916437A42CFFD56ECABCE43D3AE0F55E883513FDC4875149), bridge F3C5B158 (F3C5B158BF3F704C5236190C7896C1F15A9894BDAB4C1632EBBA951F1900F39F), both 3.3.0. Info.json 3.3.0. Other entries carried from the 3.3.0 iteration package (assets, exporter, licences, tender bundles).
- Release copy: release-copy/3.3.0. CHANGELOG has one 3.3.0 section describing the final state since 3.2.2 (3.2.3 was never published; its superseded iteration lines dropped), then the published history from 3.2.2. README version lines 3.2.3 -> 3.3.0, a new "New in 3.3.0" paragraph, and the old block relabelled "New in 3.2.1 and 3.2.2". CREDITS unchanged (3.2.0 heading, as in the 3.2.2 package).
- Validation on the release DLLs: 13 offline suites, pilot rig 26,006, CompatibilityOnly 4,843, ExporterPaths 52; James's 02:02 structural run passed on the build before the last two fixes and the info boards.
- Installed with DV closed: 44/44 matched, Settings.xml unchanged; the stale same-version UMM cache removed.
- Not yet seen in game: the brake handle clearance slides, the x-12-2 setback and the info boards. Not pushed; no GitHub release, tag or Nexus upload.

## 16 December 2026 - brake release handle clear of the drivers; x-12-2 trailing axle back with the body (committed; built; see the 3.3.0 release entry)

James's 3.3.0 structural rerun (02:02) passed: 106/106 running gear, 6/6 Erie, 156/156 body conversions, all restored. Extra Lamps glass read from its bundle. Regulator and cutoff did not move. The trace caught both cab windows opening one notch (0.167) during several later conversions with nobody touching them, C brake_cylinder_release 2.0 cm off its joint right after a conversion (L-029 and L-084), and C_Damper 7 cm off 19 s after one: for after the release. The C_Dynamo lines are the generator-on suite.
- Brake release handle (James first asked for it slung under the cab, then: keep the mod's place but never clip a driver). Read from resources.assets: pivot (.673, 1.110, 8.754), static BrakeCylinderRelease mesh x +-.05, y -.05..+.33, z 0..+.875 from the pivot, across the drivers' inner faces (|x| .686). ApplyBrakeReleaseMount now measures the visible handle against every active s282_wheels_driving* renderer (discs in y-z over their x span, 2 cm margin) and slides it along the car to the nearest clear place (1 cm steps, 2 m reach), logging the slide. Stock 2-8-2 untouched. Not proven per arrangement offline (the report has no wheel positions); the structural log shows which layouts slide.
- x-12-2: BodyPhysicsProfile.TwelveTrailingSetbackM .55 (James's side-view mark; the Delta frame reached ~.19 m into the last driver) moves secondRearAxle and its support back on the 2-12-2 and 4-12-2, and Delta[29]/[30] grow by the same, so the cab keeps its place over the rear axle (James: stretch the body more). ShowTwoTrailingWheelsFor12Coupled is unchanged, so the 2-10-10-2 is unaffected. FleetRules mirrors the setback; StructuralMatrix 5,992 passes.
- Checks on the merged tree (with 30dcc403 and 2dea4026, another session's info boards): Stage 3 Release build/3.3.0-release/bin, 0 warnings/errors, core 7F4582F1, bridge F3C5B158. 13 offline suites, pilot rig 26,006, CompatibilityOnly 4,843, ExporterPaths pass. Not seen in game.

## 16 December 2026 - tender names on the info boards (committed; built; not packaged, installed, pushed or published)

James: the same on our custom tenders, named -730BS / -730BV / -730BP.
- InfoBoard.TenderName: the stock tender's label plus S (RearrangedS282_ShortenedTender), V (RearrangedS282_ExtendedTender, the Venti choice) or P (a tender carrying the tender engine, whatever its size); regular unpowered stays -730B. Mass and length were already covered for all three liveries. Tender digits stay 282.
- Checks: Stage 3 Release build/3.3.0-tender-names/bin. Not seen in game.

## 16 December 2026 - info boards follow the rearrangement (committed; built; not packaged, installed, pushed or published)

James: name the board S080-730 / S4884-730 / ST686-730 etc and reflect the body's mass.
- New RearrangedS282/InfoBoard.cs: added with each S282 locomotive and tender's plates; once a second writes the class name (locomotive only: the game's own label with 282 replaced by the wheel digits, keeping -730A; turbine ST686), CarMass and InterCouplerDistance to both car plates and, through ValueChanged, the HUD panel. The cab HUD's loco type gets a LocoHUDProvider.HUDChanged postfix.
- Comms radio spawn menu and fee booklets name the type and are unchanged. Variants sharing digits read the same.
- Checks: Stage 3 Release build/3.3.0-info-boards/bin, 0 warnings/errors (the tree also held another session's uncommitted BrakeReleaseHandle work). No automated test covers it; not seen in game or in multiplayer.

## 16 December 2026 - front saddle arms enter the T on its axis (committed; built; see the install entry for packaging)

James (Fat Fellow screenshot): a gap at the bottom of the T under the smokebox; branch pipes must seat in their sockets, on every arrangement.
- The T is the front saddle centre casting (ArticulatedSteamRoute.AddFrontExhaust, a boss along x); the branches are the two front saddle arms. Measured from the curve lab's production geometry step (3.2.3 capture, 14 articulated layouts, no Fat Fellow): every arm enters level on the axis except Little Boy (50), whose chests sit behind the saddle window. Its high routing dropped straight to the centre: 29 deg down, crossing the boss end face 94.5 mm above the axis (one boss radius), so the socket was open below the pipe. Fat Fellow takes the same branch.
- Every other pipe ending at a casting was checked: link-feed and middle branch tees, compound receiver neck and exhaust nozzle, rear chest feed bosses and triplex branch flanges all enter on axis or as a side tee.
- Fix: the high arm drops just outside the boss (|x| = SaddleBossLength/2 + 1.6 rc, .321 on Little Boy) and runs level into it. Inboard of the frame rails (.407 against .413) and above their tops; the saddle is ~.19 m behind the right-hand bracket on Little Boy.
- CurveLabProgram now checks each arm's last leg is along x with its elbow outside the boss: 1,218 checks on 14 layouts (1,162 before; fails on the old geometry). Only the lab's C# geometry step was run; its Python clearance review is stale and slow and was not run.
- Checks: Stage 3 Release build/3.3.0-saddle-arms/bin, 0 errors, core CBF5FDA1 (with the trace and lamp fixes). 13 offline suites pass; pilot rig 26,006. Fat Fellow not measured (not in any capture).

## 16 December 2026 - Extra Lamps glass left behind its housings: Mods folder resolved to our own folder (committed; built; not installed, packaged, pushed or published)

James (screenshots, L-084 with S282 Extra Lamps Triple Lamps Classic): on Fat Fellow and the 4-2-2 Stirling the lamp glass stood apart from the housings.
- Player.log on every lengthened conversion: "headlight glass s282_headlight_glass left at its stock place (No installed mesh source matches s282_headlight_glass: Native body export ... 98 triangles; the game mesh has 294)". The refusal list held only the native reason, so the change_bundle search never ran (the 3.2.3 run's 150 fallbacks were the same).
- Cause: MeshExportPaths.ModsDirectory took Directory.GetParent of UMM's mod path, which ends in a separator; GetParent of "...\Mods\RearrangedS282\" is the mod folder itself, so no other mod's change_bundle was ever found. The glass-from-bundle path (5df38f70) only ever ran in the offline fixtures, which supply the path.
- Fix: trim the separator before GetParent. evidence/exporter-paths checks ModsDirectory with and without the trailing separator (fails on the old line, naming the mod folder; 52 checks pass).
- The installed exporter on S282ExtraLamps/change_bundle gives exactly one s282_headlight_glass.obj (171 vertices, 294 faces), with _centre and _lower as separate names. The bounds comparison against the loaded mesh only runs in game.
- Checks: Stage 3 Release build/3.3.0-lamp-glass/bin, 0 warnings/errors, core FB9804A4 (includes the cab control trace). 13 offline suites pass; pilot rig 26,006; CompatibilityOnly 4,843. Not installed (James asked to hold).
- In game, expect "Read s282_headlight_glass from S282ExtraLamps/change_bundle for body fitting." once per session and no more "left at its stock place" lines; James to check the glass on Fat Fellow, 4-2-2 and a conventional stretch.

## 16 December 2026 - inboard spring hanger clamps (committed; built; not packaged, installed, pushed or published)

James (sketch): the same clamp on the other side of each suspension hanger, facing the other way.
- ArticulatedPilotFittings.HangerClamp: upright |x| .246..276 on the inner nut, cap and lower strap out to .313, straight from the foot (no wheel to joggle round), foot y.905..950 out to .505 where it meets the outboard foot. PilotProbe clamp bounds widened to match.
- Checks: Stage 3 Release build/3.3.0-inboard-clamps/bin, 0 warnings/errors (the tree also held another session's uncommitted MeshExportPaths work). Render build/3.3.0-inboard-clamps/clamps.png from a native spring unit. Rig not run: it carries no suspension, so builds no clamps. Not seen in game. Stations beside the mid bearing may overlap its risers (|x| .15..30).

## 16 December 2026 - no-lead-truck front support: thick bearing block and one-piece cradle (committed; built; not packaged, installed, pushed or published)

James (screenshot): keep the design; the bearing plate on the pilot thicker, from its top down to the pilot low deck, and a little longer at each end; the cradle under the smokebox nose one cast steel piece, not blocks.
- ArticulatedPilotFittings (single): the thin plate and centre riser are one block |x| .60 (was .50), y1.006..1.118, z10.49..10.70, top edges chamfered.
- BodyLengthMesh.CastCradle: cradle, arms, centre leg and flared foot are one closed casting with chamfered outline, curved underside and seat, two filleted openings; depth tapers from z10.44..10.56 at the cradle to 10.49..10.61 at the foot.
- PilotProbe "Single centre leg" now checks the casting from foot to seat.
- Checks: Stage 3 Release build/3.3.0-cast-cradle/bin, 0 warnings/errors. Pilot rig 26,006 checks. Renders build/3.3.0-cast-cradle/front.png, quarter.png. Other offline suites not re-run. Not seen in game.

## 16 December 2026 - cab control trace after the 3.3.0 structural failure (committed; built; packaged; not installed, pushed or published)

James's 3.3.0 structural run: running gear 106/106 and Erie 6/6 passed. Body conversions stopped at 44 of the ascending catalogue because conversion 5 -> 6 (4-6-4 onward) was refused: regulator 0.214 (limit 0.001). James: both the regulator and the cutoff had moved, nobody was in the cab, and players have reported cab controls detaching and moving on and off without a cause being found.
- The regulator had moved during 4 -> 5 (4-6-2 to 4-6-4) or its settle. That conversion moves the cab back 1.575 m. The 14 Dec 3.2.3 run made the same sequence with identical cab shifts and passed all 156 conversions. Only the RearrangedS282 DLL changed in Mods since then.
- Reading every conventional-path change since ffa3d073 (merge, atlas, cradle) found nothing touching cab controls, joints or the interior. Cab levers are LeverBase: HingeJoint + HingeJointAngleFix + SteppedJoint notches. BodyLengthCab moves car.loadedInterior and rewrites each control joint's connected anchor (RememberJoint, at rest via TurnToRest). Cause not established.
- New CabControlTrace: snapshot of every ControlImplBase in the interior and external interactables (value, hinge angle, joint anchor gap). ApplyBodyLength logs changed controls right after the conversion, at +1 s, and always a summary line at +5 s. BodyLengthCab.Set logs changed controls after the stock restore and after the cab move. A 1 Hz watchdog in BodyLengthCab.LateUpdate (lengthened bodies only) logs once when a control's anchor gap passes 2 cm and when it returns under 1 cm.
- Logging audit: about 290 log calls in source; no log on a normal frame (per-frame files log only on errors, events or the 10 s rate-limited cab-window line). The 3.3.0 structural session wrote 3,450 lines (425 KB) over 229 conversions, about 15 per conversion; the trace adds one summary line per body conversion unless something moves.
- Checks: Stage 3 Release build/3.3.0-control-trace/bin, 0 warnings/errors, core 3E397082. 13 offline suites pass (AirLines 1,610). Pilot rig 26,006 checks on this core. Package (iteration on the 3.3.0 ZIP, one CHANGELOG line): build/3.3.0-control-trace, SHA256 F938C67A6AF8669789C80ACB9132B2E2A622CF5272786026945332C835223C2C. Not installed: DV was running.
- Next: install with DV closed, rerun the structural test or convert 4-6-2 -> 4-6-4 by radio with nobody in the cab, and read the "Cab controls on" lines.

## 16 December 2026 - 3.3.0 release build: tweak compatibility merged, version bumped (committed; built; packaged; installed; not pushed or published)

James: merge codex/s282-tweak-compatibility into the live branch, bump to 3.3.0, build and install.

- Merge 9bb9d095 brings in ae652344..49943fc6 (Car Changer bounds, Cruzer rails, lamps, expansion links, S060 wheels). Only this handover conflicted; both sets of entries kept.
- Version 3.3.0 in Info.json and both csproj files.
- Stage 3 Release build/3.3.0/bin, 0 warnings/errors; core 55ADFC2E, bridge 8AB36DCD, both report 3.3.0.
- [ZIP](<build/3.3.0/Rearranged S282 B99 Fork 3.3.0.zip>) SHA256 204E933EE4C7EE74034B9789688D85234FE2A438BC459A419797943D0B4F2D10, from the 3.2.3-air-routes package with the new DLLs, Info.json and a 3.3.0 CHANGELOG section above 3.2.3.
- Installed with DV closed: 44/44 matched; Settings.xml unchanged. The old .cache is left for UMM to replace (the version change gives a new cache name).
- Validation on the installed 3.3.0 core (55ADFC2E), logs in build/3.3.0/offline-tests: StructuralMatrix, StructuralReadiness (309), RadioSettings, BodyLength, BodyRestore, BodyDimensions, Multiplayer, MultiplayerPhysical (103), EqualEngines (101), ArticulatedPipework, SpawnOwnership (114), DeltaCompatibility and AirLines (1,610; native exports from build/3.2.3-fixed-bearing/pilot2, -OutputDirectory must be passed when run through powershell -File) all pass. Unity pilot rig (BodyRecipes -PilotLab build/pilot-swing/baseline/lab.json) 26,006 checks over 15 layouts (25,973 plus the tweak branch's rail-toggle checks). BodyRecipes -CompatibilityOnly 4,843, matching the tweak branch's S060 fixture. ThreeCylinder still not run (does not compile since e455c3a0). The tweak-compatibility work is still awaiting James's in-game checks (see its entries below). Not seen in game.

## 16 December 2026 - compressor cradle of flat welded strap; new meshes textured from the 282 atlas (committed; built; not installed, packaged, pushed or published)

James: change the compressor cradle from round welded pipe to flattened welded steel straps, and make sure all new meshes use proper places in the 282 UV atlas for their textures.

- **Atlas (S282Atlas.cs):** measured on the B99 body (s282_locomotive_body, resources.assets; material LocoS282A_Body on every body LOD and the LMS split parts). Plate = the clean middle of the frame saddle plate, u .4985..5255, v .4365..4655, .0424 per metre. Pipe = the strip every native air pipe wraps, u .9805..9868 round its eight sides, v .4625..5245 along, .039 per metre. Flat faces are planar-mapped at native density; a face bigger than the patch is squeezed onto it, never repeated into a neighbouring island. Tubes wrap the pipe strip (mirrored round the half circumference, no seam vertex), along their run length.
- **Cradle (AirLineRoute.CradleStraps):** 50 x 10 mm flat bar. Sling (bearers, cross bars, side bars) lying flat, its top 2 mm under the pump rim (seated, no face fighting); rear and middle hangers on edge with the wide face fore and aft; front hangers with the wide face outward; ties on edge. Same stations as before. Layout moved from AirLineJoiner into AirLineRoute so the test runs the production straps.
- **Textured from the atlas:** air lines, clips and straps (AirLineRoute); ArticulatedPilotFittings.Builder solids and end caps (sole risers, wear plates, truck pivot, spring hanger clamps, step and post caps); the girder front support (BodyLengthMesh.BuildTrucklessGirder); boiler slab, mid bearing and support plates (ThreeCylinderBodyCut); the closed front-frame beam (WheelRearranger.Articulated BoxFront). Colour and other channels still come from the sampled finish.

Checks: Stage 3 Release build/3.2.3-atlas-straps/bin, 0 errors. Unity pilot rig 25,973 checks; its export (now with UVs) shows atlas UVs on the air lines, girder support, frame-box fittings and pilot posts on all 15 articulated layouts. AirLines 1,610 (straps closed and outward, plate/pipe UV containment, pumps seated 2 mm on the sling; hangers and ties >= .026 from the pumps, inlet .024 and delivery .058 from the cradle). StructuralMatrix, StructuralReadiness, RadioSettings, BodyLength, BodyRestore, BodyDimensions, Multiplayer, MultiplayerPhysical, EqualEngines, ArticulatedPipework, SpawnOwnership pass. Validate.ThreeCylinder does not compile since e455c3a0 (ThreeCylinderBodyCut now uses ArticulatedFrameClipper, which that suite does not build); not fixed here. Renders: build/3.2.3-atlas-straps/renders (31/41 straps views, atlas maps). Not seen in game; livery reskins follow the same atlas layout but were not checked.

## 15 December 2026 - mid boiler bearing rebuilt as a fixed feature to James's mark-up (committed; built; not installed, packaged, pushed or published)

James: the mid bearing must not be fitted or squashed to the arrangement: a riser either side of the receiver pipe, a wear plate along the top, the boiler legs resting on it and free to slide as the engine swings.

- Fixed car-metre sizes (ArticulatedFrameClipper.BearingPlate*/BearingRiser*): risers |x|.15..30 from the cross bar, one trapezoid each, .40 m long at the foot and .24 m at the plate (James: no pinch for the hangers; the hanger bolt ends at |x|.21..30 pass into them), plate |x|<=.67 y1.625..1.665 x .24 m, above the hanger tops (1.623). Gap fitting (BearingPlateHalf, FrontBearingHalfGap) removed.
- ThreeCylinderBodyCut.SlabQuads: short legs |x|.175..31 from the slab onto shoes |x|.155..33 on the plate.

Checks: Stage 3 Release build/3.2.3-fixed-bearing/bin, 0 warnings/errors. Unity pilot rig passed (it does not draw this bearing). End-on render against native spring units: build/3.2.3-fixed-bearing/renders. Single-axle engines and closer axle spacings not checked. First seen in game.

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

## 15 December 2026 - spring hanger clamps turned round onto the outer end of each bolt (committed; built; not installed, packaged, pushed or published)

James (screenshot): the clamps' stations are right but each must be turned 180 degrees and moved out, with the hanger bolt through the middle of its top, firmly on the top of the frame; no allowance for the mid bearing any more.

- Native LOD0 hanger (s282a_suspension, end-on): legs |x|.276..319 and .624..667, bolt .211..730 at y1.391, nuts .242..276 and .667..699. Driver back faces |x|.686.
- ArticulatedPilotFittings.HangerClamp: upright |x|.667..697 from y1.22 with the outer nut through it, cap and strap inward to .63 over the outer leg, a stepped lower upright |x|.635..675 (inside the wheel backs) and a foot |x|.505..675, y.905..95 on the rail top (y.915), clear of the mid bearing pedestals. Clamp z lap .012 -> .024 so it wraps the leg.
- AddSpringFrame: the cross-bar landing case is gone. Detection is unchanged (inboard nut band).
- PilotProbe clamp bounds updated to match (the rig carries no suspension, so they only run when clamps exist).

Checks: Stage 3 Release build/3.2.3-hanger-outboard/bin, 0 warnings/errors (built with another session's uncommitted air-line work in the tree). End-on render against the native hanger. Rig and offline suite not run; first seen in game.

## 15 December 2026 - two-axle carrying bogie frame narrowed to its wheels (committed; built; not installed, packaged, pushed or published)

James (screenshots): a gap between the wheels and the frame on the two-axle carrying bogie; narrow the frame to meet the wheels.

- Read from the game meshes: the borrowed tender frame's side frames start at |x|.913 over the wheel discs (bogie2_LOD0) and tender axle_LOD0 journals reach 1.216; the locomotive wheelsets stop at .807 (s282_wheels_front) and .830 (s282_wheels_rear).
- WheelRearranger.EasyRider.AddInspectionTruckFrame: frame x scale 1 -> .89 (side frame inner .813). Applies to every user of the frame: Little Boy, Fat Fellow, Easy Rider and the x-x-4 trailing bogie option. Wheels, pivots and physics unchanged; frame and wheels already swing about one pin.

Checks: Stage 3 Release build/3.2.3-narrow-bogie/bin, 0 warnings/errors. No rig or offline suite run; the fit is first seen in game.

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
## 16 December 2026 - S060 wheel checkpoint

59590c15 on codex/s282-tweak-compatibility. Local Stage 3 release 5E6044DB built cleanly, no installation, package, push or gameplay. S060WheelVisuals uses Nitro's processed paired wheel and paintable templates on active native and pitched driver meshes by role. Extra engines and powered tender use the same presentation. Both native detail levels are suppressed while fitted. Detach before snapshot and reapply after conversion. Native presentation on explosion. Leave nonstandard meshes such as separated Franklin pins, Turbine short pin and Stirling custom singles intact.

Offline Delta harness 135 checks passed. build/s060pack/validation.json passed 4,843 in the Unity fixture. Load the installed change_bundle via CarChangePack.PackConfigs and BodyPrefab (mesh assets are nested). Real eight meshes and installed Nitro apply callback, constructed applied change, measured drives, synthetic extra slots through seven, pitched wheel, second engine and controlled tender. No rendering, live paint, damage, real arrangement switching or game acceptance. Measured outer pin ends on Nitro are about 25 mm shorter for ordinary pins and 39 mm shorter on the main driver than native. Check rod seating before further pin edits.

James to check both sides, motion, near/far visibility, skins, removal and save reload. The kit uses one visual detail like Nitro. Check custom pin exceptions, live repaint and explosion/repair before claiming full fleet support.

## 16 December 2026 - tweak compatibility, expansion link checkpoint

Local codex/s282-tweak-compatibility only. No package, install, push or DV session. The main checkout remains separate.

- f5b4e19b reuses the existing Model Tweaks 1.1.0 callback interception. The supplied ExpansionLinkDrivetrain has an identity-local rail with body material. Borrow the kit mesh on the animated rail and LOD1 or their DriveRetarget proxies. Keep renderer visibility, materials, animation and axle registrations. Skip hidden gear. Suspend before arrangement snapshots, refresh afterwards, handle later tender attachment and restore owned filters on removal.
- Exclude ExpansionLinkDrivetrain and S060WheelsetDrivetrain templates from body fitting even if Car Changer runs its callback before Model Tweaks hides Drivetrain. Wheel presentation still belongs to Nitro. Next map S060 wheel and paintable pin roles to the actual presented axles. Preserve Franklin and Turbine pin handling. Do not assume all wheel roots are active or that every layout has four drivers.
- Stage 3 Release 51C1FECD, zero warnings/errors. build/link/validation.json passed 4,830 checks vs 4,817. The offline Unity rig uses the installed Model Tweaks apply callback and Harmony, B99 native rail filters, a constructed config and substitute mesh. Checks include two LODs, a proxy, a cloned drive, controlled tender attach/detach, hidden rail, suspend/refresh, reapply, direct removal prefix and template exclusion. Canonical identity is supplied by the rig. The managed Delta harness passed 135 before and after. The separate -ActualHarmony .NET 8 mode failed during HarmonySharedState initialization on the unchanged baseline. Use the Unity rig for callback evidence.
- Awaiting James's visual checks of both sides, LOD transitions, paint and moving link clearance on conventional and articulated Walschaerts, changing arrangements, removing the option and returning from hidden gear. The rig does not establish gameplay or rendered appearance.

## 16 December 2026 - tweak compatibility, lamp checkpoint

Local codex/s282-tweak-compatibility only. No install, package, push or DV session.

- 144321a4 preserves Car Changer's live Centre/Low offsets, front glass and hidden S118 door across geometry snapshots. Fat Fellow lifts the split assembly and compensates its non-lamp children so the lamp's local position remains Car Changer's. CentreLamp uses native glass and needs no new mesh. The previous crown sighting still needs visual confirmation.
- Extra Lamps 1.0.0 supplies 171 vertices in each triple glass, 57 per lens. Use the existing pilot pose for both lower housing LODs, the kit's item/walkable boxes and only the lower islands of the owned glass copy. The original renderer retains lighting control. Restore from straight coordinates on release. This targets articulated layouts with a body presentation. No changes to the three installed packs.
- Stage 3 Release 4D0412E9, zero warnings/errors. Offline Unity fixtures in build/lampdoor (5,165 vs 5,161 baseline), build/lampcurve (26,006 checks, 15 articulated layouts), build/lampall (4,817 vs 4,563). RecipeProbe now includes the measured front glass filter, previously omitted outside static LODs. Installed MoveTransformsOnChange used for CentreLamp. S118 hide/glass swap simulated. Three measured triple-lamp stations tested with synthetic triangles, housings and item box on 31 and 57, both turns, straightening and removal on curve. The pilot rig does not render the packs. The lamp fixture exercises pose separately.
- James to check all three triples on curves, distance changes, lit/dim/off, CentreLamp and S118 removal and return to stock. Remaining work includes alternative pilots and steps, running gear, fireboxes, cab windows and tenders. Original checkout continues independently.

## 15 December 2026 - tweak compatibility, first checkpoint (local branch only)

codex/s282-tweak-compatibility started at 59b773e9 in an isolated worktree. The original checkout has ongoing pilot edits. Merge those deliberately when integrating. No install, package, push or DV session.

- ae652344 scopes the carried mesh bounds used for colliders, replacement headlight glass and glare to the same Car Changer AppliedChange. Reapplying a kit drops the old body's bounds even before deferred destruction. Keep Car Changer in charge of configuration and saves.
- Cruzer's NoFrontRailing toggles activeSelf on the original front rail. Preserve that flag through geometry snapshots and mirror it on both the articulated pilot posts and fixed smokebox rail during the existing pilot update. Arrangements without divided rails still create none.
- Baselines used installed core AC85D19D and the original checkout's measured inputs. BodyLength 71,569 synthetic checks, CompatibilityOnly 4,558 and PilotLab 25,973. Stage 3 Release 8D896C89, zero warnings/errors. Candidate build/kits/validation.json passed 4,563 checks including five synthetic kit ownership/reapply checks with installed Car Changer. build/rails/validation.json passed 26,006 checks over 15 layouts, including 33 new source rail toggle checks. The isolated worktree's four ignored build junctions point to existing fixture inputs in the main checkout. Do not clean their targets.
- James to check the actual radio toggle before/after conversion, side rails, removal and stock return, and changing lamp kits with nearby accessories. No real pack rendering or gameplay acceptance yet. Next inspect single CentreLamp with original glass and moving lower pilot lights. Fireboxes and square windows are still suspended on resized bodies. Wheelset, link and tender changes remain outstanding.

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

## 15 December 2026 - beefier rail risers and wear plates; inside-out new solids fixed (committed; built; not installed, packaged, pushed or published)

James (screenshot): make the risers and the bearing surfaces on top beefier and more believable, and check the winding of all new meshes because parts were see-through.

- Cause of the see-through parts: ArticulatedPilotFittings.Builder.FixWinding set the winding outward in car space only. On a mesh whose transform is mirrored (negative determinant) Unity culls the other way, so the risers, wear plates (and any other Builder solid or cap: truck pivot, post caps) showed their insides. FixWinding now reverses the target when toCar.determinant < 0. BodyLengthMesh's support mesh already handled mirroring itself.
- Rail risers: |x| .41..605 over the rail top (rail .403..609), foot z10.33..10.66, head z10.42..10.58, top 1.055; wear plate |x| .395..625, z10.41..10.59, 38 mm thick, top chamfered 8 mm, top still y1.093 (2 mm under the sole bar). Centre riser (no leading truck) unchanged.
- PilotProbe: every welded island of the support mesh and of the riser solids on the centre box must enclose positive volume under the renderer's winding rule. Before the fix this failed for the risers on layout 31 (volumes -0.0046 and -0.0004); after it passes.

Checks: Stage 3 Release build/3.2.3-support-triangle/bin, 0 warnings/errors. Unity pilot rig passed, 25,958 checks over 15 layouts. Winding is checked numerically, the look is first seen in game. Offline suite and curve lab not re-run.

## 15 December 2026 - gear chest hidden again and triangular two-leg front support (committed; built; not installed, packaged, pushed or published)

James (screenshot from the deck): hide the front boxes (gear chest and its lid) again on all articulated layouts, and reshape the two-leg support into a triangle that angles in upwards to meet the smokebox underside, whose cradle is sturdy, with a more substantial plate at the bottom.

- BodyLengthPresentation.Finish: the chest renderers (s282a_toolbox*) and lid (HideToolboxLids, reloads included) are hidden on every UsesArticulatedGirder layout again, as before d6124c82 (which had restricted it to the two-leg ones). The pilot still carries the hidden parts, so nothing else changed.
- BodyLengthMesh.BuildTrucklessGirder (two-leg branch): stepped cradle under the smokebox (centre |x|<=.30 y1.62..1.78, then .30..46 to y1.84 and .46..65 to y1.88, as the single support's), two legs as slanted prisms from a foot at |x| .48..665 (y1.15) up to |x| .28..46 at y1.70 inside the cradle, a gusset block at each foot, and the sole bar kept at SoleBottom 1.095 with a 50 mm raised top plate (|x|<=.65) over it. Sole bar, risers and wear plates are unchanged, so the 2 mm clearance holds.
- evidence/body-length-tests/PilotProbe.cs: the two-leg check now expects the leaning legs (foot |x|>.6 low, head |x| .28 at y1.70).

Checks: Stage 3 Release build/3.2.3-support-triangle/bin, 0 warnings/errors. Unity pilot rig (Validate.BodyRecipes.ps1 -PilotLab build/pilot-swing/baseline/lab.json) passed, 25,928 checks over 15 layouts. The rig neither draws the shape nor runs the chest hiding, so both are first seen in game. Offline suite and curve lab not re-run.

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

Stage 3 Release built from the Git index in [build/pilot-swing/bin](build/pilot-swing/bin), zero warnings/errors. SHA256 core 4094e8d07992e78257530eb0a96c252b459029d75d12b9cccc8f8d9a51f9ce37, bridge 32e764a0e33fe4a43b24ee549c1b6b6ea23685e7322a53392fb2b5a8e1404aea. No ZIP created, no installation or push. The installed core still hashes to `9bc2b472…`.

[Standalone Unity test](build/pilot-swing/check/validation.json) using Validate.BodyRecipes.ps1 -PilotLab with the absolute path to build/pilot-swing/baseline/lab.json from Validate.ArticulatedCurves.ps1 -NoRender. The curve lab supplied 79 front poses per captured layout (14 cases, 1,162 checks, 0 route failures). Its existing pipe clearance findings are separate. Fat Fellow is absent from that capture, so the probe uses MeasureBigMallet and ArticulatedRailFit for straight and both hands of steady R35/R45/R50 with its actual body recipe and simulated LMS visual offsets. The rig uses the measured B99 hierarchy and installed-version LMS splits in Unity 2019.4.40f1. 23,726 checks passed over 1,113 poses, including mount tracking, rail removal, physical anchor and recipe assertions, and release. Maximum deck tracking error below 0.01 mm. Centre box to saddle vertical gap at least 7.6 mm. Fat Fellow's deck moved up to 344 mm sideways. LMS emitted its vertex-array messages during template setup before the pilot test. The first rail-contact assertion also counted Fat Fellow's high headlight. The final fixture checks the measured rail heights and verifies that the headlight contact remains.

Awaiting James's gameplay check after Claude installs. Watch the step/board transition and boiler swing on a tight curve, check the front chain and hoses when coupled, then switch back to stock. The fixture drives the engine pose directly. It does not exercise live coupling forces, external interactable reloads, aftermarket fittings, multiplayer peers or rendered appearance.

## 14 December 2026 - 3.2.3 rebuilt at 4f06a9ac and installed (not pushed or published)

James asked to check the latest commits, rebuild and reinstall. Since the extra-lamps install (built 22:51 from 5df38f70's tree, which already held f6b619b6, the 4-14-4 lead wheels) the only new commit is 4f06a9ac (minor-commit session): S282Target.CanModify also accepts an unclaimed unique S282 once the restoration garage is unlocked and the controllers have loaded (MoreDemoLocos takes over the single S282 restoration save key); a controller's own unfinished locomotive is still refused. Reviewed; narrow and fails closed while loading or spawning.

Stage 3 Release in build/3.2.3-demo-restore/bin from 4f06a9ac, zero warnings/errors (core DLL 9bc2b472..., MP ee1cd5a7...). Validate.SpawnOwnership 114 checks, Validate.ArticulatedPipework 14/0/350, Validate.ExporterPaths 44 passed. [Installed ZIP](<build/3.2.3-demo-restore/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 c58c807d7d8f382e6cc02be3d56c6730899322284fa7cc85fc017c577a2c1569: the extra-lamps archive with both DLLs replaced and one changelog line added ("The radio again accepts your restored demonstrator S282 after MoreDemoLocos takes over its restoration record."). The 4-14-4 lead-wheel change has no changelog line yet. DV was closed; 44/44 matched the extra-lamps ZIP before and the new ZIP after; Settings.xml unchanged (fbc3a856...). Gameplay unverified (restored demonstrator with MoreDemoLocos, S282 Extra Lamps fit, 4-14-4 wheels).

## 14 December 2026 - demonstrator S282 refused by the rearranger with MoreDemoLocos (commit only; not installed)

Bug report on 3.2.2: the radio would not target any demonstrator S282; naturally spawned ones worked. MoreDemoLocos 1.02.2 copies the S282 LocoRestorationController, the game saves restoration state under the livery id (one slot), and the copy wins. After a reload the only controller tracks the unfinished copy and the serviced demonstrator is a unique car with no record. The reporter's logs match: S282Relic (also S060/DE6/DE2) garages unlocked, which the game does only at S9, yet those restorations load at S1-S3.

S282Target.CanModify now also accepts an unclaimed unique S282 when the S282 restoration garage is unlocked and every matching controller has loaded. A controller's own locomotive still needs S9, so unfinished demonstrators (including a fresh save's wreck) stay refused by design. With more than one S282 copy (slider above 1), unclaimed copies are accepted too once that garage is unlocked, as the game already treats them as ordinary locos. Not fixed here: MoreDemoLocos still loses the original's restoration record and switches off a copy's cab controls when making it without switching them back on; report to its author.

Spawn ownership 114 checks and radio/settings 736 per CCL state passed; Stage 3 Release in build/3.2.3-orphan-demonstrator/bin, zero warnings/errors. Gameplay unverified; version stays 3.2.3.

## 14 December 2026 - S282 Extra Lamps glass read from its own bundle; installed (not pushed or published)

James's rerun of the structural test on the d8c0a51d install passed (L-029, 3.2.3: 106 running-gear cases, 6 Erie returns and 156 body conversions, all passed; report copied to build/release-3.2.3/runs/stage2-runtime-checks-20261214-2242.json). Player.log showed the lamp-glass fallback 150 times: L-029's S282 Extra Lamps (Wiz, 1.0.0, Car Changer; James's download S282ExtraLamps-1051-v1-0-0-1734219659.zip is byte-identical to the installed change_bundle) ships its own s282_headlight_glass with 294 triangles (plus _centre and _lower variants; buffer-beam and crown lamps), so the native export (98) was refused and the glass stayed unfitted. James asked to fix compatibility.

MeshFinder.ReadableAddOnMesh (used by BodyLengthPresentation.WarpGlass): the game's own mesh first (ReadableBodyMesh), else each installed Mods/<mod>/change_bundle exported with the bundled AssetStudio CLI (MeshExportPaths.CreateStartInfo now takes a source and folder) into assets/add-ons/<mod>/<name>, the single exact <name>.obj found under the container-path folders, accepted only if index count, submesh count and bounds match the loaded mesh. The result (or a miss) is cached per mesh for the session. ReadableBodyMesh's OBJ checks and AssetStudio X-reflection fix moved unchanged into LoadExport. Offline: the CLI with the mod's exact arguments writes one s282_headlight_glass.obj with 294 faces from the kit's bundle; the bounds match can only be confirmed in game (a mismatch falls back to the unfitted glass). Only the Fat Fellow (and wide boilers) actually move front lamp glass; ordinary stretched bodies keep the front fixed.

Stage 3 Release in build/3.2.3-extra-lamps/bin, zero warnings/errors (core DLL 70f25c33..., MP d52f541a...). Validate.ExporterPaths 44 checks passed; Validate.ArticulatedPipework 14/0/350. [Installed ZIP](<build/3.2.3-extra-lamps/Rearranged S282 B99 Fork 3.2.3.zip>) SHA256 7161565d059dede62e05b9905e94ac5c13c9497c3084aca3e5e16129c9c12750: the lab-fixes archive with both DLLs replaced and its headlight changelog line now "Body conversion reads S282 Extra Lamps glass from its own bundle to fit it, and no longer stops on lamp kits whose glass it cannot read." DV was closed; 44/44 matched the lab-fixes ZIP before and the new ZIP after; Settings.xml unchanged (fbc3a856...). Gameplay unverified: James to check Player.log for "Read s282_headlight_glass from S282ExtraLamps/change_bundle" and the lamp glass on a Fat Fellow body conversion.

## 14 December 2026 - 4-14-4 front lead axle smaller and further back (commit only; not installed)

James asked for 8% smaller wheels on the lead axle, 7 cm further back, and chose the front axle only with the cylinders unmoved. The front lead axle is at z10.795 (was 10.865) at 0.92 wheel scale, lowered to stay on the rail and spun at its own radius; its support frames move back with it. Rear lead axle, cylinders, drivers and trailing truck unchanged. Stage 3 Release in build/3.2.3-fourteen-lead/bin, zero warnings/errors; structural matrix 106 cases / 5992 checks passed. Gameplay unverified; version stays 3.2.3.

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

## 14 December 2026 - 3.2.3 visible hinges and sliding boiler supports, build and commit only

Built on 591e120d. Installed build remains straight-steam. The 13 UsesArticulatedGirder arrangements use a fork and tongue at each existing locomotive engine split, with a lower pin under the rear cylinder bridge on 31/32. Little Boy and Fat Fellow excluded. Both engine roots steer in this rig. Keep the hinge between the split frames and the plate on the boiler. FitJoints bakes the cross ties, posts and shoes into the moving rail meshes with the native finish. FrontBearingZ uses straight powered anchors, between drivers or 390 mm ahead of a single driver. The rigid box ends at least 340 mm behind the rearmost locomotive pin. The slab carries a 1020 by 720 mm wear plate. No steering or axle changes.

Stage 3 Release DLLs in build/3.2.3-articulated-bearings/bin, zero warnings/errors. Validate.ArticulatedGeometry passed 4003 assertions. Separate local joints fixture exercised the extracted FitJoints hardware with identity and mirrored transforms, 14 pieces and 4584 face normals. Local check-clearance.py used the existing 3.2.3 curve lab. Across 13 x 79 poses, pad corners stayed within 498 mm transverse and 235 mm longitudinal of plate centre. No sampled pipe or casing triangles intersected the tested post, shoe, tie, plate or central hinge envelopes. This is a partial check with the older captured stations (40/41/52 stale, 43 uncertain), not full mesh or gameplay acceptance. James to check visibility and moving clearances on R35 after a separately authorised install, particularly duplex low pins, triplex joints and the 2-6-8-0 outer shoe near the plate edge.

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

[Claude handover for the installed 3.2.3 build](docs/history/CLAUDE_HANDOVER_3.2.3.md)

## 14 December 2026 - 3.2.3 installed

James approved installation after seating the girder. Supersedes the hold below. Continuous 390 mm foot reaches y0.980 and z11.195. Unity .seated exports intersect both the centre box and pilot deck at both split levels. Matching contact and coarse geometry. Stage 3 Release clean. Straight plus 776 offline curve poses per layout cleared casings against the girder (40 and 41 reconstructed with approximate dimensions). 52 also passed pilot and five steam poses. Preview in build/3.2.3/seat.png.

Installed from build/3.2.3/Rearranged S282 B99 Fork 3.2.3.zip (SHA256 838497061388c1a5e693026f6874f5c898a8ea2f2ea5d7c334dddfa04b693eb9). All 44 files verified. Settings unchanged. Previous 3.2.2 girder ZIP matched prior install. James to test exposed wheel webbing and potential Triplex pump contact. DV not launched.

## 14 December 2026 · Truckless girder inspection build

James liked the installed 0660. Player.log recorded L-061 as 0-6-6-0 and four trapezoids over two LODs. No tagged mod failure found. Installed build remains the 13 Dec girder ZIP below. Hold installation for James's render review.

Stage 3 Release build/3.2.2-truckless/bin passed cleanly. IDs 40/41/52 share the curved recessed pilot web, slab overlap, pump fit and chest removal. Empty plate spans deliberately retain the frame cut and slab for wheel inspection. The stud adjustment remains 52 only. No wheel or steering changes. Unity NoseFit exported .rounded meshes, identical across both detail levels, LOD2 and player/item contacts. NoseClearance0660.py with 'girder' extension redirected to 'rounded' passed 776 poses plus straight and five pipe poses. Blender previews in build/3.2.2-truckless use diagnostic colours and partial assemblies.

Angus and Triplex straight and two lateral extrema showed no casing crossings with pilot or girder in approximate offline checks. Triplex Franklin bridge crosses the pump base in that reconstruction (.910 historical scale, not a runtime capture). Raising the entire pump 45 mm also hits the native upper body. Leave control and pipes alone pending review. Inspect inboard webbing and wheel sweep in DV after approval. James owns gameplay testing.

## 13 December 2026 · Articulated nose clearance study

Latest installed 0-6-6-0 girder test supersedes the tapered saddle below. DV closed, all 44 files verified and Settings.xml unchanged. build/3.2.2-0660-girder ZIP 1A22663C…, core DE8D1A18…, MP 0A2F719B…. Prior build/3.2.2-0660-test ZIP matched the prior install. [Girder notes](docs/history/ARTICULATED_CLEARANCE_PLAN.md). Await James's view of web clearance, toolbox/lid, support continuity, pipes and control on the same curve before any fleet work.

James's 23:42–23:44 gameplay views show improvement but remaining driver/web interference. The stud check only covered that fitting. Inspect the fixed trapezoids separately from the moving bar frames. Proposed 0-6-6-0 study only, no replacement built. Extend the existing upper slab to a narrow pilot upright, leave a passage around the front exhaust connection at z9.86, keep the pump seat and consider the existing gearChest removal path. Preserve engine steering. See the red side-view markup. Installed test remains 26F14ECD.

Installed cumulative 3.2.2 0-6-6-0 test with DV closed. ZIP build/3.2.2-0660-test/Rearranged S282 B99 Fork 3.2.2.zip A979B06F…, core 26F14ECD…, MP 2EE7EC64…. Both DLLs and CHANGELOG changed. Verified all 44 files and unchanged Settings.xml. Includes the Stirling firebox. Previous installation matched build/3.2.2-undercab. See the [final offline checks](docs/history/ARTICULATED_CLEARANCE_PLAN.md). Await James's curve and compressor control test before fleet changes.

Checkpoint 4 supersedes the earlier pilot and saddle studies. 0-6-6-0 only. The fixed beam now has a recessed outboard deck and shorter returns. The support webs incline inward around the unchanged compressor seat. Stage 3 core and MP in build/3.2.2-0660-nose/bin compiled cleanly. Native export fixture and Tools/NoseClearance0660.py --nose-fit passed both sides and split detail levels on straight and 776 reconstructed poses. See the [clearance plan](docs/history/ARTICULATED_CLEARANCE_PLAN.md) for limits. No package or install. The separate leading-driver fastener correction is still an offline trial.

Checkpoint 3 supersedes the aft pump trial. Working source AirLineJoiner fits only the 0-6-6-0 pump 160 mm inboard and 105 mm down, upright. Keeps the modded control reference and tank ends. Stage 3 compiled and the isolated Unity fit and restore passed. See [trial evidence and limits](docs/history/ARTICULATED_CLEARANCE_PLAN.md). No install. Next implement the pilot and saddle while retaining the forward mounting seat and check the complete steam route. Deck, saddle and fitting edits remain offline only.

James flagged the modelled lines and control wheel. See the compressor section of the plan before moving the pump. First check whether the existing valve and control can stay fixed with only the pump ends rerouted. The 2-12-x outlet stretch does not fit this trial displacement.

Checkpoint 2 in the plan records the first offline clearance trial. Preserve the split bars. A small transverse body fitting intersects the right front driver in reconstruction. Aft-only pump movement hits that driver too. Validate the raised pump against the fitted boiler, steam supports, guide and lines before adopting any geometry. Paused for James before production edits.

James accepts the wheel alignment and reports pilot, frame and compressor clipping on the 0-6-6-0 and related layouts. [Clearance plan and prototype references](docs/history/ARTICULATED_CLEARANCE_PLAN.md). Preserve the fitted running gear. Measure straight overlap separately from curve sweep, then trial a front-engine lower frame and relieved deck around the native coupling. Full beam movement depends on coupling and contact alignment. Planning only, installed 3.2.2 core 51A8E3D9 unchanged.

## 13 December 2026 · Shared Stirling lower firebox and ashpan

James reported the recessed standard filler suits the Mogul, Fat Fellow and other normal arrangements. Both Singles still showed openings and a bulky donor firebox. The fitted 2-2-2 native export confirmed that the old S282 ashpan still had 38 open boundary edges after being lifted, with the stock pieces that normally cover it removed.

Both Stirling layouts now replace the donor cradle with one closed, tapered lower firebox and ashpan. Its upper rim fits inside the existing rounded wrapper. Its y1.33 floor clears the rear wheel flange envelope by 224 mm. Both detailed split meshes use the native body material and frame atlas. The player/item/camera contacts derive from the same shape. The generic recessed filler is bypassed for the two Stirling layouts. The original upper wrapper, cab backhead and firebox simulation are retained.

The rebuilt Stirling fixture first needed its missing LegacyWalkableProbe include. The installed-build 2-2-2 baseline and first candidate each passed 47,615 checks, including contact and restoration. The detached 4-2-2 rear-body fixture passed 294 checks. Both candidate exports contain the same 44 outward-facing triangles and 66 paired welded edges. The first 4-2-2 fixture attempt fell through to a Mallet helper, so the rear-body fixture calls the native presentation directly. The Blender before/after previews use the initial candidate geometry. The final build releases intermediate meshes immediately, compiled with zero warnings or errors, and passed the same 47,615 2-2-2 checks. The final fixture exported byte-identical visible geometry to the rendered candidate.

Cumulative test ZIP build/3.2.2-stirling-firebox/Rearranged S282 B99 Fork 3.2.2.zip SHA256 323DEBB7…, core C328BED0…, all 44 files verified. Installed core remains 51A8E3D9…. Awaiting low side and front-quarter gameplay checks on the 2-2-2 and 4-2-2, including with the fire lit.

## 13 December 2026 · Recessed under-cab filler installed

James authorized installing the cumulative 3.2.2 build with the smaller filler. A live process check confirmed Derail Valley was closed. Installed from build/3.2.2-undercab (ZIP 2D4CCD35…). Updated both DLLs and the changelog, verified all 44 installed files, and confirmed Settings.xml stayed byte-identical (424A6496…). Installed core 51A8E3D9…. Previous cumulative fixes are included. Awaiting James's low-angle gap check on the Mogul and one lengthened layout.

## 13 December 2026 · Recessed under-cab filler for both length directions

James reported that the earlier filler was too large and that the openings looked the same on short and long bodies. Refit the existing one-piece cab-relative mesh from the drawn native LMS LOD0 geometry. Its half-width is .20 m (old .52 m), its stock z extent .27..1.29 and its lower edge y .72 (old .17). It backs the sightlines inside the cradle instead of following the ashpan outline. The entire profile lies behind the earliest extension cut at z2.16. The Mogul, Berkshire and Fat Fellow all take the same mesh with their own RearShift of +2.156, −.50 and −4.392 m respectively. Zero-length conversions and the Turbine with its authored ashpan do not get a filler.

Offline fit used the native B99 LMS split triangles, with the stock trailing suspension absent to expose the cradle. The three-view comparison in build/3.2.2-undercab/fit.png shows the exposed native reference, prior filler, and new filler. It uses bare geometry and approximate cameras and cannot certify the screenshot sightline, the final material or running-gear occlusion. The standard synthetic BodyLength checks passed (71,569). The first build with structural diagnostics disabled hit existing missing members in the diagnostic partials. The normal Stage 3 build of both DLLs passed with zero warnings and errors. Package build/3.2.2-undercab/Rearranged S282 B99 Fork 3.2.2.zip SHA256 2D4CCD35… contains 44 verified files. Installed core remains 3019D5E2…. James to check the low under-cab view on the Mogul and a longer layout, then return to the stock Mikado.

## 13 December 2026 · Rear firebox openings on resized bodies

James reported the same triangular openings on the BR Green 2-6-0 Mogul as on stretched layouts. Player-prev.log records L-069 changing from s686 to s260. The installed 3.2.2 core SHA256 3019D5E2… matches build/3.2.2-windows, and its decompiled CoverUnderCab skips nonpositive Delta and the Turbine.

Native LMS LOD0 drawn triangles put the trailing suspension at car z −.041..1.390, the cradle at .236..2.758 and the stepped firebox skirt at .823..2.296. BodyLengthPresentation leaves the separate suspension meshes out of both the span and cab moves. The Mogul has Delta −2.156 m: its cab, skirt and cradle all travel forward 2.156 m because the first shortening cut is at z5.65. The shifted cradle begins at z2.392, over 1 m ahead of the rear suspension's forward end. The Mogul also leaves the stock trailing axle disabled. Stock Mikado retains the native overlap and can show the original trailing axle. The Berkshire instead shifts the rear body back .50 m and uses two replacement axles. The Fat Fellow shifts its rear back 4.392 m and has its existing cradle transition treatment.

The leading cause is exposed space between the native under-cab pieces after their stock overlap is lost. The Mogul's rear section translates rigidly, and the old filler never runs on it. The filler is attached under LOD0 and covers its marked profile only, at native z −.18..1.17, x ±.52, following the cab. Which drawn edges outline each opening and whether that profile covers both sightlines on positive Delta remain unverified. Investigation only. No code, assets or install changed. For a future repair verify the sightlines on a stock Mikado, Mogul and a lengthened layout before changing the filler gate or profile.

## 13 December 2026 · Cumulative 3.2.2 installed

James released the install hold. Installed 08e6757c from build/3.2.2-windows after checking Steam exit and live processes. Only both DLLs and CHANGELOG.txt differed. All 44 installed files matched the ZIP and Settings.xml stayed byte-identical (424A6496…). Awaiting James's gameplay checks.

## 13 December 2026 · Cab window capture · stage only

Latest cumulative ZIP in build/3.2.2-windows (13D3AD75…, 44 entries verified). Stage 3 built cleanly. BodyLengthCab already moved WindowL/R including WindowSim and the internal area trigger. B99 WindowDropletsGrabPass uses that trigger at RainQualityIndex >= 2 and enables the separate [grabpass hack] renderer at stock car origin. It now follows RearShift to keep native transparent sorting distances. No material or weather changes. Offline Unity transform fixture passed across stock, extension, shortening and restore. This does not prove the cause of the haze. James to compare the same view after stock → Simple Simon → stock at unchanged weather and quality. If still opaque check rain quality and glass reflections before further changes. Install held.

## 13 December 2026 · Rigid slides and front exhaust · stage only

James held installation. Latest 3.2.2 ZIP in build/3.2.2-slides (83009AB1…, all 44 entries verified) includes both Fat Fellow commits and the new articulated visual fixes. Stage 3 built cleanly. See REPAIR_LEDGER_3_2_2.md for offline validation and remaining gameplay checks. Installed DLL still matches b3d3fa7a and settings remain 424A6496…. No calibration change.

## 13 December 2026 · Fat Fellow toolbox lid · next install

Use build/3.2.2-lid (ZIP 15A9F56D…, 44 entries verified). Includes 7f29385f exhaust. No install during live testing. Native Interactables/Toolbox holds C_Toolbox, both lid meshes, the interaction point and IA_Toolbox. BodyLengthCab moves that parent by the same 2.03 m BodyAdvance as the split box and tracks each root's shift for late joint restoration. Stage 3 release clean. Offline Unity fixture with simulated external roots passed repeated fit, reload, preserved opening angle and restore to Simple Simon and stock. First fixture run could not attach an Editor component, corrected by moving fixture scripts to the runtime assembly. James to check actual grab and closure after reload.

## 13 December 2026 · Fat Fellow front exhaust · built, awaiting next install

The 13:49 Fat Fellow and 17:02 Simple Simon screenshots show different front exhaust positions. Both had a riser. Fat Fellow used the stock window at z9.66 despite the 2.03 m smokebox advance. SteamPipePresentation now passes that advance to ArticulatedSteamRoute for the frame opening, saddle, chest arms and upper ball. Both native welded shell LODs measure y1.8177 at native z9.10 before 75 mm widening. The reconstructed lower and upper exhaust joints now sit at z10.98 and 11.13. Retain the separate body and front engine owners.

Local build/3.2.2-fat-exhaust contains baseline and revised pipe lab results, native measurements and the verified 44-entry Stage 3 ZIP (67535948…). Four sampled bends in both directions, 776 poses per layout, 9,320 checks passed. Simple Simon result unchanged. Fat Fellow minimum modelled slip margin 54.8 mm. Reconstructed geometry cannot certify live mesh clearance. James to check the riser, both branches and frame on straight and curved track after the next install. Live build remains b3d3fa7a.

## 13 December 2026 · 3.2.2 engine-mounted carriers and stress telemetry installed

Latest package in build/3.2.2-mounts (ZIP SHA256 20B3FDC7…). Steam exit 17:42:38 and a live process check confirmed DV closed. All 44 entries matched after install. Settings.xml unchanged (424A6496…). Stage 3 release built with zero warnings/errors. Includes the earlier receiver and carrier work. See [repair ledger](docs/history/REPAIR_LEDGER_3_2_2.md) for fixture limits. James to compare L-040 on CP A-03-L before and after reload, including RigidStress read lines. Leave calibration unchanged pending those results. Angus firebox control remains queued.

## 13 December 2026 · 2-10-10-2 low-speed derailment and upper support

See [L-040 gameplay findings](docs/history/REPAIR_LEDGER_3_2_2.md). Confirmed stress event at 10.2 km/h in Player-prev.log. Both sessions registered the long-rigid patch. No live stress samples to prove a reload failure or identify visual geometry as a trigger. The on-rail upper mount remains open. Evaluate travel from the actual engine attachment before changing physical supports. No production change in this investigation.

## 13 December 2026 · Single carrying axle and receiver build installed

James requested installation. Steam recorded exit at 16:51:13 and the unsandboxed process check confirmed DV closed immediately before copying both DLLs and CHANGELOG.txt. All 44 files matched build/3.2.2-single/Rearranged S282 B99 Fork 3.2.2.zip (SHA256 67155813…). Settings.xml remained byte-identical (424A6496…). Source remains uncommitted. Awaiting James's curve test.

## 13 December 2026 · Local single carrying axle and receiver changes

Follow the [ordered repair ledger](docs/history/REPAIR_LEDGER_3_2_2.md). Articulated singles now carry their supports through a lateral slide and the 2-10-10-2 has more receiver compression travel. The paired truck solver is unchanged. Stage 3, the offline Unity fixture and pipe sweep passed in build/3.2.2-single. Largest measured slide 1.362 m, so verify chassis clearance in game. Local changes only. No install. James confirmed the previous paired trucks and pilot on reload. Keep the animated control follow-up queued.

## 13 December 2026 · Coal curve geometry measured offline

[Fleet results](evidence/coal-curve-3.2.2/README.md) supersede the screenshot radius estimate. Likely L-040 bend at CP Road 24 has R42.94 locally. CP A-03-L has R31.95, CME A-03-L R57.55 and CMS A-01-S R77.33. The 2-10-10-2 rear carrying axle and receiver compression need priority, followed by Simple Simon single axle travel and support alignment. Preserve paired truck pivots. These are offline estimates from installed splines and reconstructed geometry. No code change or install.

## 13 December 2026 · Simple Simon single carrying axles

James reports pilot fine on reload and two-axle boxes working well. Preserve that path. The overhead screenshot ending 47f9.png gives an estimated 50 m minimum local radius. Sampled both rail heads, compensated for changing apparent spacing, assumed 1.50 m rail centre spacing and fitted local circles. Plausible camera corrections put the apex around 48–52 m and the gentler section around 70–75 m. Use 50 m plus a 45 m margin case and transitions in both directions. No exact game spline or valley-wide minimum established. Local analysis script build/3.2.2-curve-review/image_radius.py.

On s2882Simple the single axle steering moves the wheelset while the front support and its LOD stay on the body. At R50 expect about 0.19 m rail offset relative to the body at z10.54. Rear axle z−3.68 is 6.88 m behind its bogie and demands about 0.47 m of correction from the tangent, beyond the 0.40 m cap. Evaluate both attachments separately with wheel spin preserved. No install during paused session.

## 13 December 2026 · Two-axle carrying bogies first

Correction for c381b77f. I installed both DLLs and CHANGELOG.txt while DV WAS RUNNING. The sandbox process check missed it. Steam logs/gameprocess_log.txt records AppID 588030 PID 18356 from 12:51:05 to 13:52:05 on 13 December. Before future installs check Steam's latest process history and verify the process outside the sandbox. Hold installation if DV is running or status is unclear. Direct ZIP comparison after exit verified all 44 files across the main mod and two tender folders. Settings.xml SHA256 at installation remained 424A6496… . James owns the same-curve test after a fresh launch.

Open pilot report on L-040. Player.log 9892 and UMM 6531 record Fat Fellow to Simple Simon, no conversion exception. The screenshot shows a missing pilot deck with buffers and chain still visible. One 3.2.2 load in the session, no logged reload. Do not attribute to the new pivots or assume the live install caused it. Earlier saves show PilotAlt1 at 13:15:56 and no Car Changer selection at 13:26:01. Compare a fresh Fat Fellow to Simple Simon switch against one after reverting the alternate pilot. Inspect native pilot parent, frame and tubes active states, renderers and mesh restoration around GeometryState.Restore. The earlier front chain offset is separate evidence.

See [3.2.2 repair ledger](docs/history/REPAIR_LEDGER_3_2_2.md). Fat Fellow, Little Boy and optional framed trailing pairs now swing together around a virtual pin derived from both axle stations. Easy Rider already pivots on its native supports. The Unity steering fixture passed. Stage 3 built cleanly in build/3.2.2-pivots. Check the truck and white engine bar separately on James's curve. Animated firebox control follows this work.

## 13 December 2026 · L-025 Angus firebox handle report

Tester excerpt “angus cab control shifted Player.log” has the earlier fixed −0.060 m guide signature (9–12, 91–94), no startup version/hash. Cab and joint code unchanged between 858ea11d and 64f11a31. Multiplayer server, Realistic Firing and AI Engineer present. Fat Fellow → Angus (8), RF door 0 → 7.32 (37), Angus → Angus (90), RF 0 requested and −5.42 read (123), then Forest Central (350) and back (1142). Door control anomaly predates travel. RF 1.32.1 reference FiremanHand reads Port.Value. Its fitted firehole plane can come from livery data, so line 1172 does not prove a displaced handle.

No measured handle pose or responsible writer in excerpt. Native Center/Firebox/C_FireboxHandle has a runtime rotary hinge separate from FireboxDoor_animated. Next compare handle pose, hinge anchor error and door port before/after each conversion, after physics and InteriorLoaded on return. Do not add a second cab translation based on this log. Investigation only.

## 13 December 2026 · 3.2.2 crosshead guide plates

Installed 64f11a31 after staging, with DV closed. Both DLLs and CHANGELOG.txt updated. All 44 installed files matched the guide build ZIP and Settings.xml remained byte-identical (424A6496…). James will test in game.

Replaced three estimated front plate moves with a conversion-time check in each engine frame. It checks the drawn plate webs against the swept driver radii after cylinder and pitch mapping, including conventional guides and articulated clones. Easy Rider removes its plates, the singles use custom slidebars and the turbine has no reciprocating drivers. Only private guide meshes change. Existing restoration handles switches.

Unity 2019 fixture in build/3.2.2-guides used native split guide vertices and representative driver transforms. All 36 cases passed including both sides, both mesh detail levels, restoration and unchanged wheel/frame poses. The Angus example moved 292 mm back from the uncorrected position. All seven synthetic steering checks passed again. Stage 3 built cleanly and all 44 ZIP entries verified in build/3.2.2-guides (SHA256 519D50A6…). Staged only. Full in-game fleet coverage and moving linkage clearance await James.

## 13 December 2026 · 3.2.2 articulated engine alignment

The Angus and other articulated layouts now fit complete engine frames to the projected rail at their powered axle stations. The fit shares a lateral coordinate at each hinge and carries each physical hinge position forward through the chain. The Erie powered tender fits separately. DV retains its physical bogies, joints and travellers. The original constraints resume if projection fails or the locomotive derails. Switching layouts clears the fit.

Stage 3 compiled cleanly. In build/3.2.2-articulation/test.log the Unity 2019 fixture ran the steering source with synthetic rail samples and seven representative layouts. Angus peak lateral error at 250 m radius fell from 94.85 to 9.75 mm. Both curve directions, straightening, hinge continuity, projection failure and derailment fallback passed. The new 44-file ZIP in build/3.2.2-articulation (SHA256 6A13839F…) supersedes the earlier shovel-only 3.2.2. Both shovel checks still pass. James owns DV testing, especially turnouts, triplex hinges and arrangement changes.

## 13 December 2026 · Angus curve alignment investigation

Installed DLL matches 858ea11d. The two native supports remain at body Z 8.0 and 3.2 m. Bogie.UpdateRotation follows each traveller tangent, but the rear driver frame is body-fixed, and the front AimConstraint looks from a body pin at about 4.58 m to Axle_F position. Rotating that support in place cannot turn the frame. CarryingSteer excludes drivers. The BigMallet family shares this setup. Triplex has additional hinge logic.

Offline estimate from native driver positions and LMS cylinder bounds (build/shovel-trace/angus*.py). With the body on the support chord and no joint play, the rearmost driver at about Z −1.69 m misses the centreline by about 95 mm at 250 m radius or 47 mm at 500 m. These are illustrative radii, not measurements from the report. No Angus pose trace for those screenshots. Next evaluate a rigid rail fit per complete engine using existing track projection and check pin continuity, rods and powered anchors before considering physical support changes. Investigation only, no build or install.

## 13 December 2026 · 3.2.2 desktop coal pickup

Short and Venti 1.0.7 now pair the physical layer 12 shovel trigger with the stock layer 22 child for desktop aiming. Both colliders are registered on the parent item-use target. The previous check incorrectly required only one collider. The revised check rejects the old Venti bundle and verifies both targets on both new exports against the stock tender.

Unity export and the broader serialized tender checks passed. Both Stage 3 DLLs compiled without warnings or errors. Installed build/3.2.2/Rearranged S282 B99 Fork 3.2.2.zip (SHA256 CD99020E…) with all 44 files verified and Settings.xml unchanged. James will test desktop pickup and firebox transfer on both tenders.

## 13 December 2026 · 3.2.1 desktop coal pickup diagnosis

The previous shovel check was incomplete. It explicitly expected one collider. The stock LocoS282B external coal pile has two enabled triggers with identical geometry, parent layer 12 and identity child layer 22. ItemUseTarget references both (166724 and 166765). Installed Short and Venti 1.0.6 each have only the correct layer 12 parent and a single reference. DV.Interaction.InsertItemIntoTargetHandler.DoRaycastLogic uses the mask on sharedassets4.assets object 3435 (layers 13, 22, 26 and 27) and requires the hit collider in targetColliders. Desktop aiming therefore misses the only authored target. The separate physical overlap path does not establish desktop pickup. The 12 December logs show both packs loaded successfully.

For the repair, retain layer 12 and mirror the stock layer 22 child with InteriorNonStandardLayerProxy and both collider references, as in the LLW CclLocoBuild coal pile. Replace the single-reference assertion with stock parity for both targets. Offline evidence in build/shovel-trace. Diagnosis only, no new build or installation. James to verify desktop pickup after repair. VR gameplay unverified.

## 11 December 2026 · 3.2.1 unified build with optional CCL

The main mod and both 1.0.6 tender manifests use optional UMM load ordering for CCL. With the loader absent the data-only packs remain unread and UMM can activate the main mod. The runtime enables Short and Venti independently only when CCL is active and the corresponding prefab is registered. Existing preferences resolve to Regular while their tender is unavailable, and the stored choices remain available when CCL and the pack return. Saved Short or Long vehicles still need CCL and their respective pack.

Stage 3 core and bridge compiled with zero warnings or errors. The same radio/settings fixture passed 736 checks in each of six CCL states. Multiplayer bridge and core passed 219 and 229 checks, and the private native BodyRestore fixture passed 1,946. Both re-exported bundles passed the native shovel trigger check. Gameplay awaits James.

The complete ZIP is `build/3.2.1-optional-ccl/Rearranged S282 B99 Fork 3.2.1.zip`, SHA256 `91276397…`. All 44 entries were checked against the stage, including both data-only tender folders. The optional dependency is in the export source so later builds retain it.

Installed commit `2dea41bf` with Derail Valley closed. All 44 package files match the installed copies. Settings.xml remains byte-identical (424A6496…). CCL remains active in James's existing setup when the game next starts. The no-CCL configuration was exercised offline and has no new gameplay log yet.

## 11 December 2026 · 3.2.1 coal shovelling fix staged

The 3.2.0 release exported the same approximate solid shovel collider on laser-target layer 15 for both new tenders, about 20 cm aft of the native trigger's centre. The native shovel uses trigger overlap. Both tender cuts leave the cab-facing coal opening intact. The 1.0.6 Short and Long packs now copy the native trigger's pose and collider offset at that opening, on the train-interior layer with the item-use reference.

Unity 2019.4.40f1 exported Short and Long. The shovel check fails against both released 1.0.5 bundles and passes against both 1.0.6 exports. The existing serialized body, water hatch, coal stages, controls and resource checks passed for both. The full Stage 3 core and bridge built as 3.2.1 with zero warnings and errors.

`build/3.2.1-coal-shovelling/Rearranged S282 B99 Fork 3.2.1.zip` is staged, SHA256 `FCE4BC3E…`. All 44 ZIP entries were checked against the staging files. The two CCL bundles are in their standalone sibling folders. Local installed core, settings and tender bundle hashes still match the earlier installation. James will verify drawing coal through both front openings in Derail Valley once he chooses to install this stage.

## 11 December 2026 · 3.2.0.1 No CCL edition packaged for offline handover

`Package.NoCcl.ps1` builds a separate Stage 3 core and bridge with `NoCcl=true` from the `3.2.1-dev` line, using the verified 3.2.0 ZIP for shared assets. The no-CCL implementation, player README and tests are in `6b9c4f47`. The requested 3.2.0.1 version is in `3b953ef0` and supersedes the earlier 3.2.1 No CCL candidate. The 3.2.0 ZIP retains SHA256 `6232567C…`. The no-CCL UMM manifest requires LocoMeshSplitter and DVCarChanger. The installed Car Changer requires DVLangHelper. Neither candidate DLL references a CCL assembly.

The no-CCL UMM panel greys out Short and Venti and omits the CCL tender sweep. The radio and automatic spawns resolve older Short/Venti preferences to Regular without rewriting them on load. The native Regular and supported Powered choices remain available. An existing Short or Venti vehicle in a world save retains its custom ID. Replace or remove every such vehicle with the full edition active and save before dropping the packs and CCL. Multiplayer peers should use the same edition and version. The existing runtime fingerprint distinguishes these builds by their core DLL hashes.

`release/3.2.0.1-no-ccl/Rearranged S282 B99 Fork 3.2.0.1 - No CCL.zip`, SHA256 `4205B03109CA9ED9230BAA60C0B9805E7274203EC741B9D4AE8C637B3BCA144A`. All 40 entries are under `RearrangedS282/`, including core `65C456ED…` and bridge `673F9EA4…`. Both DLLs and the UMM manifest report 3.2.0.1. Version, options and archive contents were checked against the preceding candidate. The renumbered build compiled with zero warnings and errors. The tender code is unchanged since both editions passed 736 radio/settings checks. The pre-change SpawnOwnership baseline passed 108 checks. No-CCL gameplay awaits James. On a save with a stock tender and CCL absent, confirm UMM activation, Short/Venti disabled, radio reapply with Regular and a supported Powered layout, then save and reload. The ZIP is local and awaits any install or publication instruction.

The packaged 3.2.0.1 core passed all 1,946 checks in the private native BodyRestore fixture.

## 11 December 2026 · 3.2.0 CCL Short tender duplicate registration

The supplied `Player.log ccl tender error.log` records CCL 3.1.12 successfully registering `RearrangedS282_ShortenedTender` during activation of the main `RearrangedS282` mod (1127–1129), then refusing the standalone Short bundle's registration because the car ID is already in game (1145–1148). Long imports successfully (1135–1139). CCL scans recursively for `ccl_bundle` under each active mod's folder, and the generic failure dialog uses “exception thrown” even for this duplicate-ID refusal. A Short bundle under the affected installation's main mod folder is the leading explanation. The log omits the first bundle's path.

James's downloaded 3.2.0 archive matches the local release (6232567C…) and contains exactly two CCL bundles, one in each standalone tender folder and none below the main mod folder. Keep the three folders as siblings directly below Mods and move the extra bundle outside Mods after identifying it. Preserve the Short car/livery ID for saves. Diagnosis only.

Rechecked against the installed CCL 3.1.12 and UMM 0.32.4 implementations, matching the versions in the report. UMM logs Active, then synchronously calls CCL with that specific mod entry. CCL searches that entry's directory recursively. The two attempts therefore occurred during scans of two sibling paths. That establishes duplicate discovery through those paths, but the log does not establish whether the disk has two physical files or a linked path, or how they got there. The first release ZIP offers no evidence of an older pack left behind. Verify the affected player's paths before asking them to move files.

## 11 December 2026 · 3.2.1 installed for James's tender test

Installed `3.2.1-dev` commit `d2cfe890` with Derail Valley closed. Both DLLs and Info.json match the candidate build by SHA256. Settings.xml is byte-identical before and after (424A6496…). The existing 3.2.0 release ZIP was verified against the three previous installed files and remains the reinstall source. James will test the Maroon Short spawn and save/reload.

## 11 December 2026 · 3.2.1-dev tender fix built from a2020a81

New random S282 spawns in single player apply Short or Venti through the existing attached-tender transaction once the native tender is ready. If the swap is refused, the existing body and running-gear fallbacks still apply. Saved tenders retain their vehicle identity on reload. The clearance query excludes the PostProcessing layer that blocked L-079 at Machine Factory.

Regular, Short and Venti now follow the actual coupled S282's exterior theme when either vehicle's exterior paint changes or the pair couples. When a stock tender has its own matching Skin Manager theme, it uses that theme directly. Short and Venti keep the existing stock-texture adaptation. Paint changes log both car IDs and the tender's livery ID.

Both Stage 3 DLLs and the matching 3.2.1 manifest are in `build/3.2.1-dev/tender-fix/bin`. Core SHA256 DE12CFF7…, bridge 6AB4F691…. The build had zero warnings and errors. SpawnOwnership passed 108 checks, including a new check that reproduced the missing Short path against a2020a81 after repairing the fixture's missing PowerBoost stub. RadioSettings passed 730 checks and the standalone native BodyRestore fixture passed 1,946 against the candidate core. Gameplay awaits James. Check a newly spawned Maroon random arrangement set to Short at the Machine Factory roundhouse, then save and reload and check the same tender ID and paint. The game installation remains on 3.2.0.

## 11 December 2026 · Live 3.2.0 random S282 tender paint mismatch

James reported a BR(W) S282-730 Maroon locomotive coupled to a BR Green tender marked C-214. UMM and Player.log show RearrangedS282 3.2.0, Skin Manager 4.4.1 and both 1.0.5 tender packs loading. The installed core hash is 65FB816C… (cc6f621f) and its decompiled `TenderPaint` includes the 531ff352 pairing change. The installed Maroon pack already uses the exact same theme name for `LocoS282A` and `LocoS282B` and includes the tender body texture.

The photo appears to show the stock twin-axle bogies at both ends. The installed Short bundle hashes to the export that has one axle at each end (DF182138…). The available logs do not identify C-214's runtime livery ID or final theme. The automatic arrangement path calls `TrySwitchBodyLength` with tender selection disabled. Radio Apply/Reapply is the path that consults the per-arrangement tender setting for a vehicle swap. The couple and paint hooks in `TenderPaint` only reconcile the Short and Long CCL IDs, so a stock tender remains under Skin Manager's spawn/restore selection, which is based on the last chosen skin or the tender's saved theme rather than its actual coupled locomotive.

The BR Green exceptions in both logs come from Skin Manager's shop paint-can label palette generation. The same run logs an L-079 4-4-4 Reading body conversion refused by the roundhouse PostProcessing collider, followed by a running-gear-only assignment. The logs do not tie L-079 to C-214. The stock-tender coverage gap is confirmed in source. The pictured pair's runtime IDs and the exact paint assignment event remain unverified. Investigation only.

## 10 December 2026 · 3.2.0 release package rebuilt with cc6f621f (packaged locally; not uploaded, pushed or published)

`release/3.2.0/Rearranged S282 B99 Fork 3.2.0.zip`: 44 entries, forward slashes, SHA256 6232567C..., byte-identical to `build/release-3.2.0-final4/stage`. Core 65FB816C (cc6f621f), the build James ran: CHEST reads HP, the 0-8 bar LP dial has its glass and brass can. Every staged binary matches the installed game; docs unchanged from 100e7917. Superseded ZIP (4335683D) at `build/release-3.2.0-final3/superseded-...zip`. The structural test failures in that run were the curve-drift refusal on Road 66 (1.78 deg), not a regression; rerun on straight track.

## 10 December 2026 · Installed cc6f621f (brass can for the LP dial)

90d86dec copied only the glass lens (s282_glass) to the LP dial. cc6f621f also copies the brass can, found by position in another cab mesh. Installed with the game closed: core 65FB816C (hash-verified); previous 5515A687 in `build/install-cc6f621f/backup`. The 3.2.0 ZIP still carries 4ABAE95B. Not seen in game; not packaged, pushed or published.

## 10 December 2026 · Installed 90d86dec (LP dial housing searched on the whole locomotive)

Installed with the game closed: core 5515A687 (hash-verified); previous 4ABAE95B in `build/install-90d86dec/backup`. The 3.2.0 ZIP still carries 4ABAE95B: repackage once the housing is seen in game. Not packaged, pushed or published.

## 10 December 2026 · 3.2.0 release package rebuilt with c12efeff (packaged locally; not uploaded, pushed or published)

`release/3.2.0/Rearranged S282 B99 Fork 3.2.0.zip`: 44 entries, forward slashes, SHA256 4335683D..., byte-identical to `build/release-3.2.0-final3/stage`. Core 4ABAE95B (c12efeff); every staged binary matches the installed game. CHANGELOG: date, the under-cab plate line corrected, carrying-wheel steering and the LP dial housing added. Superseded ZIP (48C44210) at `build/release-3.2.0-final2/superseded-...zip`. The c12efeff dial fix has not run in game yet (last Player.log predates its install).

## 10 December 2026 · Installed c12efeff (compound dials restored after the c0cff920 regression)

c0cff920 picked the wrong s282_glass* mesh; the housing search threw and undid the compound dials (CHEST read LP, no 0-8 bar dial). c12efeff tries every glass mesh and contains housing failures. Installed with the game closed: core 4ABAE95B (hash-verified); previous A11D01A1 in `build/install-4abae95b/backup`. Not seen in game; not packaged, pushed or published.

## 10 December 2026 · Installed c0cff920 (compound dial housing, carrying-axle steering, under-cab filler)

Installed at James's request with the game closed: core A11D01A1 (hash-verified). The previous 6F8AB4B6 is in `build/install-c0cff920/backup`. Bridge, settings, Info.json (3.2.0) and the Turbine mesh are unchanged. Not seen in game yet; not packaged, pushed or published.

## 10 December 2026 · Carrying axles steered onto the track on curves (committed; not installed, packaged, pushed or published)

James (2-10-10-2, both ends): carrying wheels slew the wrong way and ride off the rail on curves. Cause, fleet-wide: every axle is a child of one of the two native bogies, and `Bogie.UpdateRotation` turns each bogie to the track tangent at its own traveller point. An axle d m from that point keeps the pivot's heading and sits on the tangent, outside the curve by about d²/2R and turned d/R the wrong way for its own station (the rear axle points into the curve when it should point out). Rearranged layouts put carrying axles metres from the pivots. No code of ours steers them, so nothing was inverted; they were never steered. New `WheelRearranger.CarryingSteer.cs`, run first in `LateUpdate`: for each active direct `[axle]` child of both bogie_car transforms that is not a driver (`drive` in the name) and stands ≥ .5 m from the pivot, project its centreline station onto the bogie's track (`EasyRiderBogiePlacement.Project`), move it sideways onto the centreline (clamped ±.4 m) and turn it to the local tangent (±20°). The yaw is read back from the axle's own x axis, so the native and our right-multiplied wheel spin are unaffected. Easy Rider (own pin steering), the Turbine's framed trucks and derailed cars get their carrying axles straightened instead. `ProjectPoints` now searches at least 12 m of track either way (was 48 points). Visual only; drivers are not steered. Stage 3, 0 warnings, core 50F3DACB. No offline test covers it; not seen in game. Open: the Turbine's three-axle trucks need steering as whole trucks (frame plus axles).

## 10 December 2026 · Under-cab filler moved under the cab and reshaped to James's outline (committed; not installed, packaged, pushed or published)

The 9 Dec cover box sat ahead of the cab, at the firebox front (stock z 2.30..2.49); every render then was framed there too, not where James's gaps are. Rendering under the cab (stock vs 2-10-10-2) shows the body there is identical: everything behind z 2.16 just slides back with the cab. The gaps open because the stock trailing axle's plate and webbing (separate parts) no longer sit there once the wheels are rearranged. `CoverUnderCab` now extrudes James's marked side profile across x ±.52, rigid with the cab (stock z + RearShift): (z, y) 1.17/1.25, −.18/1.25, −.18/1.01, .90/.17, 1.17/.17, i.e. down from under the cab to the ash pan's lowest point (z 1.17, y .15), back along it, sloping up under the cab floor. Same gates (Delta > 0, not the Turbine), material and texel colour as before. Points were read off his marked render (scale from the spring seat and the filler's front edge), so expect small trims. Stage 3, 0 warnings, core 7F6A9153. Not installed; not seen in game. The release ZIP still carries the old box.

## 9 December 2026 · 3.2.0 release package rebuilt with today's fixes (committed docs; packaged locally; not uploaded, pushed or published)

The unuploaded 3.2.0 package is replaced; the version stays 3.2.0. `release/3.2.0/Rearranged S282 B99 Fork 3.2.0.zip`: 44 entries, forward-slash paths, SHA256 48C44210..., byte-identical to `build/release-3.2.0-final2/stage`. Core 6F8AB4B6 (5aa61575), bridge 71FCE80C (unchanged), Turbine trial.mesh 8975C050 (the old stage carried the stale 59F1473C), tender packs 1.0.5 unchanged. Every staged binary matches the installed game files. Docs: today's changes added to CHANGELOG (selector, covers and plume, under-cab plate, Car Changer colliders, door and lamp glass, Turbine rods) and one Turbine reverser line in UMM_OPTIONS; CHECKSUMS.txt and release-manifest.json refreshed. The superseded ZIP (2EF8F11E) is at `build/release-3.2.0-final/superseded-...zip`.

## 9 December 2026 · Under-cab cover plate on lengthened bodies (committed and installed; not packaged, pushed or published)

James found the under-cab gaps on every lengthened arrangement (Fat Fellow, Berkshire). Our under-cab geometry is fine. The parts that ride with the cab (firebox skirt, stock z to 2.30) and the chassis plates that ride with the frame (from 2.49) separate, which exposes the cradle's open top that the native flat plate and axle webbing hid. At his request, a quick fix: `BodyLengthPresentation.CoverUnderCab` adds a chassis-coloured box under LOD0 of the split body, only when Delta > 0 and not on the Turbine. It sits at x ±.52 (between the cradle webs), y 1.30..1.70 (plate height, below the firebox), from MapBodyZ(2.30) to the later of MapBodyZ(2.49) and 2.49 + BodyAdvance, + 5 cm. Its UVs are all the body texel of the vertex nearest the cradle side web, on the body's own material. It is destroyed on Suspend. On the Fat Fellow it is about 8.7 m long, inside the frame box. Stage 3, 0 warnings; BodyLength passes. Installed core 6F8AB4B6 (hash-verified; the previous B9AF16C6 is in `build/install-undercab-cover/backup`). Not seen in game.

## 9 December 2026 · Fat Fellow: Car Changer lamps and smokebox door, firebox cradle under the cab (committed and installed; not packaged, pushed or published)

Installed at James's request, with the game closed: core DLL B9AF16C6... (d7639746, hash-verified). The previous 6AFC63C1 is in `build/install-d7639746/backup`. Bridge, settings, Info.json (3.2.0) and the Turbine mesh are unchanged. This install also brings the Turbine rod fix (0dc6742e) into the game for the first time.

From James's Fat Fellow test (L-027; screenshots of the front and under the cab).

- **Log and save.** The latest Player.log (Car Changer 1.5.4, CruzLocoTweaks 1.2.2, S282ExtraLamps 1.0.0, Rearranged 3.2.0) has no Car Changer or Loco Tweaks errors, and none of our "compatibility disabled" warnings. Save 00117 lists for L-027: SmokeDeflectorWitte, DeltaTrailingTruckAxles, SmokeboxDoorAlt3, CylinderMounts, CatEars, FunnelShort, plus FireboxWide x3, FireboxBoth x2 and FireboxBelpaire x3. Those firebox options are blocked on resized bodies. `CruzBodyCompatibility.Set` suspends every copy of them (duplicates included), and `AllowApply` stops new ones applying while suspended, which matches the radio. TripleLampClassic (L-033) and TripleLampCentre (L-046) come from **S282ExtraLamps**, not Loco Tweaks.
- **Smokebox door (Loco Tweaks SmokeboxDoorAlt3, door z 10.91, lamp 11.15).** It is the Fat Fellow's only door-wide add-on (`ScaleAboutAxis`). Two errors pushed it ahead of the native door: (1) the scale was applied along the car as well, about an add-on root at the car origin, which moved a z 10.9 door about 0.9 m forward; (2) its z came from `MapZ`, which includes the pilot stretch (stock 10.70..11.35 + BodyAdvance, +0.52 m) that overlaps the smokebox front. Now the door scales across the car only, and add-ons above y 1.9 (boiler and smokebox) take `MapBodyZ`. Low parts (pilot, buffer-beam lamps, steps) still take the pilot stretch (`CarryShift`).
- **Lamps.** Car Changer's custom headlights (Loco Tweaks door lamp and S282 Extra Lamps) replace the native front glass `ext headlights_glass_F` with a mesh modelled at stock stations, and set the glares to the config's BeamPosition. The glass rides on `LocoS282A_Headlights/FrontSide`, which the Fat Fellow moves by (0, RadialGrowth, BodyAdvance). The lamp bodies, though, are carried as add-ons, so the lower lamps' glass ended up 75 mm high and behind its housings, and the door lamp's glass did not follow the door. `FitHeadlights` now:
  - moves each glass island that sits in a carried lamp unit by that unit's move (taking off the FrontSide move), on a copy of the config mesh that is rebuilt on every fit and restored on Suspend;
  - moves each glare and beam the same way.
  - **Open: the crown lamp on L-027.** SmokeboxDoorAlt3 hides the whole LMS split door assembly, including its `s282a_headlight`, through `HideTransformsOnChange`, and none of our code sets it active again. So the crown lamp James saw lit on the Fat Fellow is not explained. Next run: check whether `Static_LOD0/s282a_split_smokebox_door(Clone)` is active, and which renderer the lit top lamp is. (TripleLampCentre, on L-046, lowers that crown lamp by 0.97 m by design.)
- **Under the cab.** The native trailing frame cradle (x ±.54, y .15..2.08, z .24..2.76, in every LOD and both contact shells), its two low bars (z .59..3.28) and the bolt heads on its sloping sides crossed strips 2.16–2.30 and 2.50–2.79. The Fat Fellow's 6.42 m stretch (about 5.9x per strip) sheared them steep–rigid–steep into a wedge under the boiler ahead of the cab. Carried rigidly instead, they left a gap under the boiler (James saw it in the render). Now `FatFellowCabUnderframe` / `EvenCabStretch` keep each piece rigid with the cab behind z 2.16, then stretch it evenly to the same front station (bolts by their centre on the cradle's line). This was rendered offline from the LMS body OBJ (untextured; the scratchpad scripts `ff_stretch*.py` and `ff_render*.py`). It is not seen in game, so whether this is all of the under-cab "tearing" James saw is unconfirmed.
- **Probe fix.** `RecipeProbe` called `MeasureBigMallet` with one argument. The method has had an optional `tenderEngine` parameter since 929cf9b5 (8 Dec), so the reflective lookup failed; it now passes `false`. The probe then stops at a stale fixture: `FleetDelta[6]` expects -1.57, but `BodyPhysicsProfile.Delta(6)` is -1.82. That table needs a deliberate update and was left alone. Note: `Validate.BodyRecipes` tests the *installed* DLL unless `-ProductionCore` is given.
- Checks: Stage 3, 0 warnings; core DLL B9AF16C6... BodyLength (71,569) and TurbineControl pass. LmsStaticGeometry stops on a pip "update" notice written to stderr, which is unrelated. Not seen in game.

## 9 December 2026 · Turbine coupling rods: the 7 Dec lead-axle setback moved the wrong axle (committed and built only; not packaged, installed, pushed or published)

James's screenshot: on the Turbine, both end eyes of the coupling rod missed their crank pins. The native transforms (resources.assets) put `s282_wheels_driving_1` at car z 8.0019 (front), driving_2 at 6.3026, driving_3 at 4.7495 (main, long pin) and driving_4 at 3.1960 (rear). The mod's First/1 parts are the front axle: `spark1L` is native spark7 at z 7.363, and `s282a_suspension_*_1` is at z 8.005. The long 1.6993 m gap is at the front. On 7 Dec, `ApplyTurbineLeadAxle` set back driving_4 and its Fourth/"_4" sparks, shoes, calipers and springs, which is the rear axle. The rod's front end (pin +1.699, whose native eyes measure -3.10 / -1.55 / 0 / +1.70) and the front body islands (`IsLeadAxleIsland`, z > 7.2) were shortened and moved for the front. So the front eye fell 0.146 m short of its unmoved pin, and the rear pin sat 0.146 m behind its eye.

The fix moves the front axle instead (driving_1 and spark1, First shoes and calipers, "_1" caliper and suspension fittings). Its physical axle follows the presented wheel as before. The rod and body islands already match the front, so no rod stretch is needed, and all four gaps are 1.553 m as intended on 7 Dec. Caliper `_1` follows the mod's index convention; its exact placement is not measured offline. Stage 3 built with 0 warnings. RodRemesher, DriverLayouts, TurbineControl, StructuralMatrix, StructuralReadiness, BodyLength, BodyRestore and Multiplayer pass, but none runs the Turbine path. Not seen in game.

## 9 December 2026 · Turbine three-notch reverser and plume remap; test ZIP 4 (committed, packaged and installed; not pushed or published)

Installed later at James's request, with the game closed: core DLL 6AFC63C1... (hash-verified against the ZIP 4 stage). The previous ABA3467A is in `build/install-87d10281/backup`. Bridge, settings and the Turbine mesh (8975C050) are unchanged.

From James's test and request. Both are Turbine-only and single player, like TurbineDrive.

- **Reverser selector** (`TurbineReverser`, rules in `TurbineControlRules`). The native ReverserControl runs 0 (reverse) / .5 (neutral) / 1 (forward), port = control x 2 - 1, as decompiled from `ReverserControl` and LocoSim `Reverser`. Once the reverser has been left still for 0.25 s, it snaps to a notch, whatever moved it (cab lever, HUD, keyboard, scroll). It is never snapped while the cab lever is grabbed. A nudge moves one notch; a drag goes to the nearest. A change into the other direction is refused unless `TurbineDrive.AtRest` holds (regulator closed, road and driver speed at or below 0.5 km/h, the drive's existing rule). The selector then goes to neutral, which closes admission, and the native NotificationManager shows "Turbine: stop and close the regulator before changing direction." for 4 s (also logged; at most every 2 s). Neutral is always allowed.
- **Plume** (`TurbinePlume`). The native S282 plume has chuff puffs (`SteamSmokeParticlePortReader`, which a turbine never feeds) plus two generic particle readers on `exhaust.TOTAL_FLOW_NORMALIZED` (and `firebox.SMOKE_DENSITY`). The port IDs were read from resources.assets, and the native S282 figures are throttleMaxFlow 6 kg/s, passive 0.6, entrainment 1.95. The Turbine's 5.9 kg/s at full admission held that reading at 0.98 from a standstill. Only this car's curves for that port are remapped: unchanged up to the stationary level (0.033), then a square-root rise to `PlumeCap` .65 at full flow. Low flows are lifted: at 5% regulator 0.08 becomes 0.17, at 20% 0.22 becomes 0.31. The draft (AIR_FLOW), the ports and smoke density are untouched, and the original curves are restored on release.
- Checks: new `Validate.TurbineControl.ps1` (evidence/turbine-control-tests) runs 14,749 checks, 0 failures, including a 3,618-case selector sweep in which every result is a notch the drive reads the same way and no refused direction is ever selected. Stage 3 built with 0 warnings. BodyLength 71,569, StructuralMatrix, StructuralReadiness, BodyRestore, RadioSettings, Multiplayer and BodyDimensions pass. Not seen in game: lever feel, the HUD slider while dragging, the note and the plume all need James's test. `PlumeCap` is the one knob for the plume.
- Test ZIP 4: `outputs/Rearranged S282 B99 Fork 3.2.0 test 4 (turbine selector and plume).zip` (ZIP 3 with only the core DLL replaced, 6AFC63C1...; 45 entries; SHA256 F32BD042...). **Not installed**: the installed core is still ABA3467A.

## 9 December 2026 · Turbine bogie covers, pivot drums and lowered ducts never shipped: trial.mesh re-exported and installed; test ZIP 3 (installed and packaged; not pushed or published)

James saw neither the 7 Dec truck top covers nor the wide pivot drums in game. Both commits (4c99e946 covers and drums, 7ac986ed lowered exhaust ducts) are in 3.2.x-indev, but they change only Blender sources. They show in game only through a re-exported `assets/Turbine/trial.mesh`, and that export was an ignored build file (`build/turbine-bogie`, `build/turbine-pipes`) that was later removed. The 3.2.0 release stage, every later test ZIP and the install all copied the older 5 Dec mesh forward (59F1473C), so no code or commit was lost; the export never reached a package.

- Sweep of everything else: every 3.1.x commit not in 3.2.x-indev by hash has a 3.2 port (the 2-12-x air pump fix is present as `AirPumpClearOfLevers`). There are no resets or rebases on this branch, and the other worktrees are clean. The other shipped assets match their sources: the tracked OBJs and drivetrain bundle are byte-identical, and the Stirling bundle EE3E41D2 was built just before the last commit that changed its sources (04fae1f9). Only the Turbine mesh was behind.
- Re-exported with `Turbine/export_trial.py` (Blender 5.3 at `B:\SteamLibrary\steamapps\common\Blender\blender.exe`): 28 batches, 280,058 triangles, SHA256 8975C050..., byte-identical to the hash recorded on 7 Dec, so the committed sources are the reviewed geometry. The export is at `build/turbine-bogie/trial.mesh`.
- Installed with the game closed (hash-verified). The previous 59F1473C mesh is in `build/install-trialmesh-8975c050/backup-59f1473c`. DLLs, settings and other assets are unchanged.
- Test ZIP 3: `outputs/Rearranged S282 B99 Fork 3.2.0 test 3 (turbine covers).zip` (ZIP 2 with only trial.mesh replaced; 45 entries; SHA256 558B1057...).
- Release rule from now on: any commit that changes `Turbine/models` or `Turbine/build_*.py` needs a fresh `export_trial.py` run when staging; never copy `trial.mesh` forward from an older stage. Not seen in game yet.

## 9 December 2026 · Loco Tweaks 1.2.2 installed; multi-mesh add-on colliders carried; test ZIP 2 (installed and packaged; not pushed or published)

- At James's request, installed CruzLocoTweaks 1.2.2 from Downloads (both copies SHA256 C2D6B437...; Info.json and change_bundle only) over the installed 1.1.0. The 1.1.0 files are in `build/install-ac140aaa/CruzLocoTweaks-1.1.0-backup`.
- The 1.2.2 re-inventory found 22 configs (FunnelS118, SmokeboxDoorAlt3 and CylinderMounts are new) and many MeshColliders, often several on one transform (high pilot plus two step meshes; Firebox Both's two firebox shapes). The ac140aaa carry moved only a lone MeshCollider. Now a transform whose colliders (own and below) are all MeshColliders moves once, by the combined bounds of its meshes; primitives are unchanged (`CarryPrimitive`, `CarryDelta`).
- Stage 3, 0 warnings; BodyLength, StructuralMatrix, StructuralReadiness, BodyRestore, RadioSettings, Multiplayer and BodyDimensions pass. Installed core DLL ABA3467A... (hash-verified; bridge, Settings.xml and Info.json unchanged).
- Test ZIP 2: `outputs/Rearranged S282 B99 Fork 3.2.0 test 2 (mesh colliders).zip` (45 entries, SHA256 52A61AD0...). The first ZIP is now `outputs/Rearranged S282 B99 Fork 3.2.0 test.zip` (renamed outside this session) and holds the older ac140aaa DLL.

## 9 December 2026 · ac140aaa installed; test ZIP (installed and packaged; not pushed or published)

- Installed with the game closed: core DLL only (2F4A0485...), hash-verified; bridge unchanged (71FCE80C...); Settings.xml unchanged; Info.json stays 3.2.0. Previous DLL, Info.json and Settings.xml are in `build/install-ac140aaa/install-backup`. README-3.2.0-cruz-colliders.txt added.
- Test ZIP: `outputs/Rearranged S282 B99 Fork 3.2.0 test cruz-colliders ac140aaa.zip` (45 entries, SHA256 D22E1037...). It is the 3.2.0 release ZIP with the new core DLL and README.
- James is updating to the latest Cruz Loco Tweaks for the next run; re-run `car_changer_collider_inventory.py` on it if anything looks wrong.

## 9 December 2026 · Car Changer add-on colliders no longer block body conversion (3.2.x-indev; committed only; built, not installed, pushed or published)

User report (3.1.2, multiplayer): body 52 -> 14 refused with `An unmeasured rotated body box crosses a length cut: GameObject (5)`. The same refusal ("GameObject") was in James's 3.0.3 log and was never followed up.

Cause (log, Car Changer 1.5.4 decompile, UnityPy inventory of the installed CruzLocoTweaks 1.2.2, S282ModelTweaks and S282ExtraLamps bundles):
- Car Changer's `ColliderHolder` instantiates each change's Collision/Walkable/Items prefab straight into the car's native `[collision]`/`[walkable]`/`[items]` roots, after `ApplyS282730A` returns, and removes them with a deferred `Object.Destroy`.
- `BodyLengthPhysical.PrepareNative` treated them as native surfaces. It refuses capsules not named Boiler (Witte/Wagner deflectors, Cat Ears all have capsules) and boxes not aligned with car forward across a cut (Wagner pitched boxes, Firebox Both/Wide, TramEngine). Aligned ones were stretched while their meshes were carried rigidly.
- Suspending Belpaire/Both/Wide/SquareCabWindows called ReturnToDefault, but the collider instances stayed until the end of the frame, so the conversion in that frame still measured them. That is the reported case: `belpaire_items`/`fireboxboth_items` `GameObject (5)`, a box rolled about car forward, refused on float noise against the 0.0001 axis tolerance.
- `RegeneratingContacts` reruns `Prepare` on a committed body, so an add-on applied after conversion would also have broken later contact regeneration. The Pilot Alt 1/3 collision box also entered the native car bounds.

Now:
- `CruzBodyCompatibility` patches `ColliderHolder.Apply` (postfix) and marks each instance with `CarChangerAddOnColliders`, then calls `FitAddOns`. On suspend it marks and deactivates a change's collider instances before ReturnToDefault, so they are gone from the conversion frame. If Car Changer lacks these members, a warning is logged and only this part is disabled.
- `PrepareNative` skips marked colliders (live or awaiting Destroy); `BodyLengthDimensions` leaves them out of the native bounds, as stock DV does.
- `BodyLengthPresentation.CarryAddOns` carries the carried changes' colliders: each takes the z shift and wide-boiler fit of the carried mesh unit whose stock bounds hold its centre (smallest one), so a deflector foot box spreads with its plate. With no such unit it maps its own centre and uses `AddOnFit.ClassifyCollider` (the crown test uses the centre, since the short-funnel box reaches y 3.079). Primitives move by centre, lone MeshColliders by transform; sizes kept; restored on Suspend.
- `evidence/body-length-tests/car_changer_collider_inventory.py` re-measures any change bundle.

Validation: Stage 3 core built, 0 warnings (`build/stage3`, new types confirmed in the DLL). BodyLength (71,569 checks, new collider-fit checks), StructuralMatrix, StructuralReadiness, BodyRestore, RadioSettings, Multiplayer (229) and BodyDimensions pass.

Not covered offline and not seen in game: the Harmony patch on ColliderHolder.Apply, marker exclusion, and collider placement. Check in game with Belpaire, Firebox Both, Witte, Wagner, Cat/Bunny Ears, Pilot Alt 1-3, Front Steps and Extra Lamps fitted: convert stock -> stretched/shortened -> Fat Fellow -> stock, apply a change after conversion, then stand on and drop items on the deflectors, pilots and funnels. The four suspended changes (Belpaire/Both/Wide, SquareCabWindows) are still suspended on resized bodies; making them follow is separate work. Workaround for 3.1.2/3.2.0 users: remove Car Changer collider add-ons before converting.

## 9 December 2026 · 3.2.0 Nexus release package (committed docs; packaged locally; not uploaded, pushed or published)

- Docs: release-copy/3.2.0 rewritten for release (23c44ea2): README, CHANGELOG (3.2.0 since 3.1.2, then the 3.1.2 history), UMM_OPTIONS (full tenders, compound sizing, power boost), ARRANGEMENTS, CREDITS, THIRD_PARTY_NOTICES, NEXUS_RELEASE_COPY. Test-build sections, TENDER-SELECTION, S2-TURBINE and the commit list were dropped.
- Package: `release/3.2.0/Rearranged S282 B99 Fork 3.2.0.zip`, 44 entries, SHA256 2EF8F11EE61497286C0D74B5EBB457D0775FE5AEB2D3A75FC9CF86BDF3FCF8BA. Three folders: RearrangedS282 (core 748A3713..., bridge 71FCE80C..., the rc7 build of 7d7f40d3), RearrangedS282_ExtendedTender and RearrangedS282_ShortenedTender (packs 1.0.5). Staged in `build/release-3.2.0-final/stage`.
- Info.json: Version 3.2.0, DisplayName REARRANGED S282 B99 FORK 3.2.0, HomePage https://www.nexusmods.com/derailvalley/mods/1777. The tender packs keep an empty HomePage, so they do not compare their 1.0.5 against the Nexus 3.2.0.
- Every DLL, asset and tender pack in the ZIP matches the installed 3.2.0-rc7 files by hash. The ZIP was reread and compared byte for byte.
- Next to the ZIP: CHECKSUMS.txt, release-manifest.json and the plain-text docs including NEXUS_RELEASE_COPY.txt.
## 8 December 2026 · Mod-supplied tenders arrive full; installed as 3.2.0-rc7 (committed and installed; not pushed, packaged or published)

- TenderReplacement.FillResource: a tender swapped in through the mod (radio choice of stock, short or long CCL tender) is filled to its own water and coal capacity. The old tender's contents are no longer carried over, so going from a larger to a smaller tender simply drops the excess with no refusal (the previous transfer already clamped and never refused). The tender sweep check now expects a full tender after a swap.
- Built Stage 3, 0 warnings: core 748A3713..., bridge 71FCE80C... (`build/3.2.0-rc7`). StructuralMatrix, RadioSettings, StructuralReadiness, BodyLength, Multiplayer, EqualEngines, BodyRestore and MultiplayerPhysical pass. No offline validator covers the tender swap; the in-game tender sweep does.
- Installed with the game closed; hashes verified 748A3713/71FCE80C. The previous rc6 (F10B50C9/3AD0CA9E), Settings.xml and Info.json are in `build/install-3.2.0-rc7/install-backup`. Info.json is unchanged at 3.2.0.
## 8 December 2026 · Boost raises steam flow; installed as 3.2.0-rc6 (committed and installed; not pushed, packaged or published)

- PowerBoost also scales throttleMaxFlow by CylinderCalibration.BoostFlowScale (1.2) through ApplyGeometry. Compound LP and tender intakes follow, since they use 2x HP flow.
- Physics table, boosted against unboosted: about +20% at the start everywhere and +22-30% at 60 km/h. The boosted Erie tender gives 111 kN at the start, inside its about 115 kN grip limit.
- Built Stage 3, 0 warnings: core F10B50C9..., bridge 3AD0CA9E... (`build/3.2.0-rc6`).
- Validators: StructuralMatrix, RadioSettings, StructuralReadiness, CompoundPrototype, EqualEngines, BodyLength, Multiplayer, BodyRestore and MultiplayerPhysical pass.
- Installed core and bridge with the game closed; hashes verified F10B50C9/3AD0CA9E. The previous rc2 (D25B49C3/0E6FAD10), Settings.xml and Info.json are in `build/install-3.2.0-rc6/install-backup`. Info.json is unchanged at 3.2.0.

## 8 December 2026 · Erie tender LP stage and boost-aware tender sizing (committed; built to `build/3.2.0-rc5`; not installed, pushed, packaged or published)

James asked that the steam fixes also reach the Erie tender and that it work with a boosted loco.

- Before: the Erie tender LP was sized from the old 48% auxiliary bore and its adhesion was checked at 15 bar boiler pressure, but it is fed from the receiver at about 4.4 bar.
  - It gave 24 kN at the start.
  - It drew receiver steam from the main LP, so the Erie with its tender was weaker at 60 km/h (77 kN) than without it (90 kN).
- CylinderCalibration:
  - On the Erie (ErieMainLowPressureShare 0.5), the main LP takes half the 2.4x LP area. ApplyTender gives the tender LP the other half, from the live full-size HP bore. This follows the real Erie's matched LP engines.
  - Tender adhesion is checked at its admission pressure, boiler / (1 + 2.4): 4.4 bar, against the cycle's 4.57.
  - All tender sizing now takes the loco's working pressure, 17.8 bar when PowerBoost is wanted, so a boosted loco's tender (Erie or powered) keeps its design factor of adhesion.
- WheelRearranger.SizeTenderEngine serves both call sites and logs the bore and pressure.
- Physics table, Erie with tender:
  - Start 382 kN (tender 90), 60 km/h 95 kN.
  - Boosted: start 455 kN (tender 109, inside its grip by about 115 kN reference), 60 km/h 105 kN.
- Erie with an unpowered or reversed tender: start 306 kN, 60 km/h 93 kN, with the receiver at 9.1 bar.
- Boost gains across the table: about +19% at the start, but only +8-11% at 60 km/h. The steam flow limits (regulator throttleMaxFlow, LP intake) are not raised.
- Harness: the Erie LP split is modelled, and boosted (17.8 bar) columns plus receiver and tender-stage outputs were added.
- Built Stage 3, 0 warnings: core 6945396A..., bridge 6D6F530A...
- Validators: StructuralMatrix, RadioSettings, StructuralReadiness, CompoundPrototype, EqualEngines, BodyLength, Multiplayer, BodyRestore and MultiplayerPhysical pass. PreliminaryPhysics is retired in 3.x.
- Not yet run in game.

## 8 December 2026 · Optional power boost (committed; built to `build/3.2.0-rc4`; not installed, pushed, packaged or published)

James asked for one checkbox each for conventional, compound and simple layouts, using boiler pressure (B) plus firebox (C) and the explosion margin "option 2". Exclusions: the native 2-8-2, the singles, the Turbine and the unpowered 4-0-4. All three are off by default.

- Native facts, read from DV.Simulation IL and resources.assets:
  - Explosion: `Boiler.SimulateDamage` explodes above safetyValveOpeningPressure x explosionPressureThreshold(body health). The S282 curve runs linearly from 0.5 at 0% to 3.0 at 100%. Separately, an overheated crown sheet explodes above 5 bar.
  - Firebox: maximum burn is maxCoalCapacity / burnTime (150 kg / 120 s) x 32 MJ x 0.5, about 20 MW, and is also limited by draught.
  - Gauge: I_BoilerPressure reads 1-19 bar over -135 to 135 degrees.
- PowerBoost.cs, per loco. It changes the instance-owned BoilerDefinition and FireboxDefinition plus the live components' copies:
  - Safety valve +2.8 bar: open 17.8, close 17.6.
  - The explosion curve's climb with health is halved (0.5 to 1.75), so a boiler at working pressure explodes below 40% health instead of 20%.
  - Coal capacity x1.2 (180 kg), with maxCombustionRate, maxHeatOutput and the capacity readout updated.
  - Restore puts back the exact originals and spills any coal above 150 kg.
- It runs on every arrangement apply (so going to stock or an excluded layout removes it), on failed-conversion rollback and on pool reset. It reads ArrangementSettings, so in multiplayer the host's replicated profile decides.
- Built Stage 3, 0 warnings: core 94EEEA10..., bridge F2E9C9F6...
- Validators: StructuralMatrix, RadioSettings, StructuralReadiness, CompoundPrototype, EqualEngines, BodyLength and Multiplayer pass; BodyRestore and MultiplayerPhysical pass against rc4.
- Not yet run in game:
  - Gauge needle at 17.8 bar.
  - Safety-valve lift and its effects.
  - Firebox HUD capacity.
  - Behaviour with Realistic Firing, which also patches the boiler and firebox.
  - Explosion at low health.
  - Whether guests' boilers honour the replicated values.
  - Switching the boost off with pressure above 15 bar vents through the native valve. A loco under about 27% health could explode while it does.

## 8 December 2026 · Full-size compound HP (committed; built to `build/3.2.0-rc3`; not installed, pushed, packaged or published)

James chose full-size HP after the physics table showed compounds at 0.67-0.75x stock at the start.

- CylinderCalibration.CompoundBases: in compound layouts (37, 41, 42, 43, 45, 46, 52):
  - The HP rear pair takes the native main bore, flow (6 kg/s) and chest (1000 L) instead of RearCapacityFraction (0.484).
  - The LP front pair takes `CompoundSteamCycle.LowPressureAreaRatio` (2.4) times that area and chest, and keeps the native flow.
  - Casing scales still apply. Simple layouts are unchanged. The Erie tender LP keeps its adhesion-limited ApplyTender size.
- CompoundSteamCircuit.Configure: LP intake capacity is at least 2x HP flow.
- Physics table:
  - Compounds start at 1.42-1.57x stock, close to the simple twins.
  - At 60 km/h, at 0.3 cutoff, they reach 0.97x stock on 3.6-3.8 kg/s (stock uses 3.5; Simple Simon 5.5).
  - Start pull is now 1.0-1.47x grip, so they can slip.
  - With its tender LP, the Erie at 0.3 cutoff loses 15% at 60 km/h, because both LPs share the one cutoff and over-expand. Longer cutoff avoids this.
- Built Stage 3, 0 warnings: core 5E118E74..., bridge 8FA7DF4F...
- Validators:
  - Pass: CompoundPrototype, CompoundGauges, EqualEngines, StructuralMatrix, CylinderCasings, StructuralReadiness.
  - Fail on fixtures this change does not touch: ArticulatedSimulation's graph probe (`WheelArrangement` missing since dc2f4d3d; its gate probe passed) and PowerDiagnostics (missing `IndependentDrive` / `EffectiveCrankRpm` stubs).
  - Not applicable: CylinderCasingIntegration and ArticulatedIntegration, which are pinned to 1.x builds.
- Not yet run in game: the start and slip feel, the compound gauges and the receiver pressure at the new sizes.

## 8 December 2026 · Pre-release physics table (read-only diagnostic; committed, not pushed)

`Validate.PhysicsTable.ps1` runs the production CompoundSteamCycle for every layout in a structural capture (default: installed stage2-runtime-checks.json, the 14:36 batch A capture). It assumes 15 bar abs, 300 C, an infinite boiler, and fixed speeds of 5, 30 and 60 km/h at cutoffs 0.75, 0.5 and 0.3. Simple engines exhaust into the open; compounds use the real HP, receiver and LP circuit. Output: `build/physics-table/physics-table.csv`. No physics code changed.

- Cross-check: one stage at 0.75 cutoff gives 247.8 kN against native MeanForceN 250.6 kN (0.989).
- Stock 2-8-2: 240 kN at start, 145 kN at 30 km/h, 92 kN at 60 km/h, 3.5 kg/s.
- Three-cylinder 3x498 equals stock area. Conventionals scale with 1/driver radius (stroke is fixed).
- Simple duplexes run at 1.48-1.66x stock and use 5.2-5.5 kg/s. Simple triplexes run at 2.0-2.2x and use 7.1-7.3 kg/s, beyond stock evaporation.
- Compounds are weak: 0.67-0.75x stock at start, 0.45x at 60 km/h, 1.8 kg/s, and start pull is under 0.7x grip. HP is the 48% rear pair; LP:HP is 2.07; there is no simpling valve. The Erie tender LP adds about 3%.
- Gaps:
  - Turbine (56) and Fat Fellow (57) are missing from the capture.
  - The Erie row predates its new drivers.
  - The boiler's pressure drop is not modelled.
  - The simple-engine model uses the compound cycle, not the native DV engine sim, so only the start pull was cross-checked.

## 8 December 2026 · Final layout polish: 4-12-2 guide plate, wide-boiler contacts; installed (3.2.x-indev; committed and installed; not pushed, packaged or published)

James's screenshot: the 4-12-2's guide rear plate stood in the lead driver.

- 4-12-2 (e696caa5): ShortenCrossheadGuides pulls the plate toward the lead tyre but stops at MinGuideLengthM (2.43 to 1.40 m in the 15:18 log), leaving the plate in the tyre. MoveUnionPacificGuidePlate then moves only the plate end forward to GuideDriverClearanceM ahead of the lead tyre. It is capped to the plate slab and logs a warning if it cannot clear fully. The crosshead's rearmost travel against the moved plate was not measured offline.
- Collider audit (James: invisible colliders, especially cab controls, with all body scaling), from code:
  - Length changes are covered: player, item and camera body meshes, boxes (including quarter-turned), the boiler capsule, spheres, ladders, gadget contacts and drilling disablers; the whole loaded cab interior (every cab control, its colliders and grab areas, the whistle rope) with its rigidbodies and joint anchors, rescanned on reload; windows, dynamo valve and label; lubricator, compressor valve and brake release handle by their own movers.
  - The wide boiler (Fat Fellow, Turbine) does not change the cab. The player and item meshes were already widened, but the Steam Dome sphere contact and the Fat Fellow Headlight Glass contact stayed low under their raised visuals. They now rise by WideBoilerBarrel.GrowthAt(z) and RadialGrowth.
  - Left as is: the boiler capsule radius (the widened meshes cover the barrel, and a wider capsule would stand out at the rear taper); the visual dynamo, which is not lifted on the wide boiler, so its contact still matches.
- Built Stage 3, version 3.2.0, 0 warnings: core D25B49C3..., bridge 0E6FAD10... (`build/3.2.0-rc2`). BodyLength, StructuralMatrix, RadioSettings, StructuralReadiness, ArticulatedPipework pass; BodyRestore and MultiplayerPhysical pass against these DLLs.
- Installed both DLLs with the game closed. Previous 57823EB7/7A200399, Settings.xml and Info.json in `build/install-3.2.0-rc2/install-backup`; Info.json unchanged at 3.2.0.

Not seen in game. Check: the 4-12-2 plate clear of the lead tyre with the crosshead clear of the plate at full back stroke (and no slab-limit warning in the log); whistle, regulator and reverser on a long and a short layout; items resting on the Fat Fellow/Turbine steam dome and the Fat Fellow headlight.

## 8 December 2026 · 3.2.0-rc installed (3.2.x-indev; committed and installed; not pushed, packaged or published)

James: merge the new commits and install as 3.2.0-rc, with the version strictly 3.2.0 in the JSON and metadata. "rc" is only this install's label: Info.json (Version 3.2.0, DisplayName "REARRANGED S282 B99 FORK 3.2.0"), both assemblies (3.2.0.0 / 3.2.0) and the installed Info.json are unchanged at 3.2.0.

- Merged `3.2.x-indev-from-3.1.2` (3e9841dc, ddfda275, 8409869d guide plates back; 929cf9b5 Erie with Great Northern drivers) as 0d53cee3, with no conflicts. Contents: review batches A, E, B, D, C plus those four.
- 929cf9b5 had not run StructuralMatrix, which failed ("Erie: rear driver stops 2.159 m short of the cab front"): the fixture still modelled the old 1.01 m Erie driver at -0.35 while the body grew 1.97 m. 0dba1a06 models the new driver (GreatNorthernDriverScale, -0.35 - ErieDriverGrowthM = -2.32 m, as 929cf9b5's handover states). Fixture change only; the Erie in game is unverified.
- Built from 0dba1a06, Stage 3, 0 warnings: core 57823EB7..., bridge 7A200399... (`build/3.2.0-rc`). BodyLength, StructuralMatrix, RadioSettings, StructuralReadiness, ArticulatedPipework, Multiplayer pass; BodyRestore and MultiplayerPhysical pass against these DLLs.
- Installed both DLLs together with the game closed (required since batch C). Previous core 11FD3518, bridge CF0DA892, Settings.xml and Info.json in `build/install-3.2.0-rc/install-backup`; Settings.xml and tender packs unchanged.

Not seen in game. In-game checks: the A/B/C/D lists above, plus the Erie (new drivers, cab gap, tender engine) and the three moved guide plates.

## 8 December 2026 · Review batch C: multiplayer bridge ordering and startup (3.2.x-indev; committed only; not installed, pushed or published)

From the release-viability review. Bridge only; core unchanged.

- **Core and bridge must be installed together from now on.** Batch E removed `ReplicaCustomization.RecoverOriginal` (a no-op), but `Bridge.Physical.ClearNativeSpawns` still called it, and the core-only builds don't compile the bridge. An E/B/D core with the installed `cf0da892` bridge would throw MissingMethodException when a multiplayer session's native spawns are cleared. The call is removed. Retained native attachments still stay for world teardown, as before.
- Guest ordering: while an S282 spawn set is held for its host profile, later spawn sets (S282 or not) queue behind it, and deletes of cars not yet spawned wait until the held sets have replayed. Before, such a delete reached native first and was dropped as unknown, and the replayed spawn then created a car the host had already removed (ghost replica). Later sets could also spawn and auto-couple out of host order.
- Startup: every reflected native member (delete handler, `TryGet`, `GetTrainCarFromTrainId`, writable `SpawnParts`/`AutoCouple`/`NetId`) is resolved and checked before any patch is applied, and checked against the Multiplayer.dll in `Probes/Multiplayer`. A patch failure unpatches the physical set, and `Bridge.Init`'s failure path removes it too, so the loader's retries cannot stack patches.
- Fixture: `evidence/multiplayer-tests/BridgePhysicalBoundary.cs` stubs the new `RemovePhysicalPatches`.

Core Stage 3 and bridge both 0 warnings (core 7BA9B95D..., bridge 1721C846... in `build/batch-c/bridge-bin`). MultiplayerPhysical (against both new DLLs), Multiplayer, SpawnOwnership and IndependentMultiplayer pass. DV Multiplayer is not currently installed as a mod. Not installed or seen in game.

Check with host + guest: spawn an S282 set and delete one of its cars before the guest has the profile (no ghost car); spawn a plain set straight after an S282 set (same order, same couplings on the guest); a normal session start and reconnect.

## 8 December 2026 · Review batch D: per-frame cost (3.2.x-indev; committed only; not installed, pushed or published)

From the release-viability review. No visible change expected.

- TurbineCylinderCocks: the cab scan (GetComponentsInChildren over car, interior and external interactables) now runs when the loaded interior/external root changes, plus a 1 s safety sweep, instead of every frame. The cylinder-cock port is still held closed every frame. The HUD check runs once per frame for all turbines and resolves its reflected fields once per HUD provider (re-resolved if the slider is destroyed), instead of a Traverse chain each frame per turbine.
- CurveSquealPatch: cars with curve squeal are registered by WheelRearranger (`Squealing`), so the rolling-audio postfix no longer calls GetComponent on every rolling car every frame.
- ClipDeinit: only rearrangers holding a three-cylinder chuff reader are checked (`ThreeCylinderAudioOwners`), instead of FindObjectsOfType on every car's audio unload.
- BodyLengthCab: destroyed joints are pruned from `ownedJoints` on restore. Live joints stay owned through the stock restore (deliberate, as Cruz). The per-frame Scan was left as is: it is already allocation-free by design, to catch joints that native controls create later.
- WheelRearranger.OnDestroy unregisters from both new registries.

Stage 3, 0 warnings (core 4C4A4522...). BodyLength, StructuralMatrix, RadioSettings, StructuralReadiness, ArticulatedPipework, CurveDrag, ThreeCylinder, IndependentMultiplayer pass; BodyRestore passes against the new DLL. Not installed or seen in game.

Check in game: Turbine cab lever and HUD cylinder-cock slider stay hidden (and come back after converting away), including after the cab unloads and reloads; curve squeal still sounds on a long rigid layout; three-cylinder six-beat chuffs survive the audio unloading and reloading.

## 8 December 2026 · Review batch B: carrying-wheel radii, mesh exports, reversed tender, slip state (3.2.x-indev; committed only; not installed, pushed or published)

From the release-viability review. Behaviour fixes; each needs an in-game look.

- Carrying-wheel radii: SetupRearBogie (trailing 0.575 -> 0.529) and ShowFourLeadingWheels (pony 0.355 -> 0.44375) edit `WheelRotationViaCode.wheelRadius` in place, and the geometry snapshots did not record it. Converting back to stock left the stock trailing wheel spinning ~9% fast for the session (and, via a 4-x-x, the pony ~20% slow until a layout hid the leading wheels). `GeometryState` now records and restores every carrying-wheel radius (presentations excluded; powered radii stay with B99PhysicsState). Stock restores 0.575; conversions restore the prepared 0.529/0.355 baseline before reshaping, as before.
- Mesh exports: the earlier `name.obj`/`name_#N.obj` cleanup now runs inside `generateMeshFromGameFiles`, so every export (rods, retarget, duplex main rod, body) reads the file made now instead of the first ever exported, and `name_#N.obj` no longer piles up in the assets folder each launch. A locked old file logs a warning and is left (old behaviour) instead of failing the conversion.
- Erie tender engine: attaches only when the tender's front coupler is the one coupled to the loco. A tender coupled rear-first runs unpowered, with one warning per tender, until turned (before: the engine was drawn and the wrong wheelset kept at the wrong end).
- IndependentDrive.Release: releases the static slip-effect state even when the car is already destroyed.

Stage 3, 0 warnings (core 607554B3...). BodyLength, StructuralMatrix, RadioSettings, StructuralReadiness, ArticulatedPipework, ExporterPaths, IndependentMultiplayer, IndependentSettling pass; BodyRestore passes against the new DLL. TriplexTenderIntegration could not run: its fixture points at removed build/runtime-trial-1.22.x DLLs. Not installed or seen in game.

Check in game: stock 2-8-2 trailing wheel speed after converting away and back; a 4-x-x then stock, pony wheel speed; asset-folder `*_#*.obj` count across two launches; an Erie with its tender turned.

## 8 December 2026 · Review batch E: hygiene (3.2.x-indev; committed only; not installed, pushed or published)

From the release-viability review. No behaviour change except log text and one picker label.

- WheelArrangement: "0-8-0 Eight-wheel switcher" uses a hyphen like the other labels (was an en-dash). Saves use ids, so no save effect.
- BodyLengthMesh: the bell air-line comment said "Lengthened" on the shortened branch; it now describes both branches (d959f658 intent: shortened keeps the two-bay squash, lengthened follows the slices).
- BrakeReleaseHandle: no-guide conversions no longer also log "follows the guide: offset +0.000".
- WheelRearranger: duplicated cutoff_rail SetActive lines removed from Hide/ShowValveGear.
- StirlingMotion: dead first valveRod.localPosition assignment removed.
- Main.cs OnGUI: the space-indented block re-indented with tabs.
- ReplicaCustomization: dead RecoverOriginal and its write-only field removed.
- AnimationCurveManager (unreferenced, `using UnityEditor`) excluded from the Stage 3 DLL; source kept.

Left as is: the firstFrontAxleSupportLOD x/y copy (changing it could move the part if the native values differ; not measured), the always-true articulated 2-4-4-2/4-4-4-4 check (harmless, readable), and the large WheelRearranger switch/legacy cleanup (deferred until after release).

Stage 3, 0 warnings (core A8D1BF70...). BodyLength, StructuralMatrix, RadioSettings, StructuralReadiness, ArticulatedPipework pass; BodyRestore passes against the new DLL. Not installed or seen in game.

## 8 December 2026 · Review batch A: failure-path guards (3.2.x-indev; committed and installed; not pushed or published)

From the release-viability review of the installed 59bdedce build. Guards only: no change to normal behaviour.

- CruzBodyCompatibility: a Car Changer version without the expected members now logs a warning and disables only this integration (before: Register threw inside Main.Load, which unpatched everything and the whole mod failed to load). All reflected fields are resolved and checked once; RestoreModifier skips a modifier without _transforms/OnDestroy.
- CommsRadioS282Rearranger: `ExplosionModelHandler` lookup null-safe (NRE every frame on a car without one); Awake no longer dereferences a null highlighter when the deleter is missing.
- IndependentDrive: an exception in ApplyForce (e.g. a non-finite force) logs once, releases the group drive and hands back to native force, instead of throwing every physics step.
- WheelRearranger.Turbine: SuspendTurbine skips destroyed roots, so OnDestroy cleanup is not cut short.
- LocoOwnershipCompatibility: CurrentRequestSpacing falls back to LO's 1.4 m gap on any failure instead of killing LO's teleport coroutine.
- StirlingMotion: LateUpdate stops with one log entry on failure (as ThreeCylinderInsideMotion).
- TenderPaint: no Skin Manager base theme → warning and the tender keeps its paint (before: NRE, logged only once per session).
- BodyLengthPresentation: Fat Fellow pilot/front support lookups give named "Missing ..." errors.

Stage 3, 0 warnings (core 11FD3518...). BodyLength, StructuralMatrix, RadioSettings, StructuralReadiness pass; BodyRestore and LocoOwnershipLifecycle pass against the new DLL. LocoOwnershipTeleport fails, but it only exercises LO's own unmodified placement formula (no Rearranged code), so it is not caused by this change. Installed the core DLL only with the game closed; previous core (886C2232) and Settings.xml in `build/install-f66aa743/install-backup`; bridge unchanged. Not seen in game.

## 8 December 2026 · Fat Fellow info boards follow the air tanks; installed (3.2.x-indev; committed and installed; not pushed or published)

James's screenshot: on the Fat Fellow the boards sat on the barrel behind the sand dome. Its air tanks move by BodyAdvance (2.03 m) with the boiler fittings, but the boards used the stretch map MapZ(7.946), which moves less there. Boards now take NativeZ + BodyAdvance, as the tanks do. A pre-existing Fat Fellow fault, separate from the 10779eff stacking fix.

Stage 3 0 warnings; BodyLength, StructuralMatrix, BodyRestore, StructuralReadiness pass. Installed the core DLL only with the game closed (core 886c2232...); previous core in `build/install-ffplates/install-backup`; Settings.xml unchanged. Not seen in game.

## 8 December 2026 · 10779eff installed (3.2.x-indev; committed and installed; not pushed or published)

Built both DLLs from 10779eff (Stage 3, 3.2.0, 0 warnings) and installed with the game closed (core AE8ECC43..., bridge CF0DA892...). Previous DLLs in `build/install-10779eff/install-backup`; Settings.xml unchanged; tender packs unchanged. New since eca57f39: 3fc3bd9f (Car Changer add-ons), 1080b7d3 (Turbine cylinder cocks), 059c6dbc (Fat Fellow front support, crown widening), 10779eff (info boards). Not seen in game.

## 8 December 2026 · Info boards placed absolutely (3.2.x-indev; committed)

James saw one or two arrangements in the sweeps with their info boards floating mid-boiler. Cause (from code, not reproduced): every plate placement was relative to the current anchor pose, and the body-length (Fat Fellow z, Turbine) and Stirling presentations restored the anchors to the pose captured when they ran, which could already include the multiplex/high-speed raise. A following conversion could restore that stale raised pose and raise again (+0.49 m each time), or leave a non-raising layout with a raised board.

New `PlateAnchors` (native anchor X±1.004 Y1.995 Z7.946). The raise sets x/y absolutely (native +0.14 out, +0.49 up) and keeps z; the Fat Fellow sets z = MapZ(native z) and keeps x/y; the Turbine and Stirling fits start from the native anchor. Their restores now return to the native anchor, never a captured pose. Order-independent and idempotent.

Stage 3 0 warnings (Stirling variant also builds). BodyLength, StructuralMatrix, RadioSettings, StructuralReadiness, BodyRestore, ArticulatedPipework, SteamPipes, ExpressMountain pass. No fixture drives repeated conversions over the plates; check in a sweep.

## 8 December 2026 · Fat Fellow front support under the smokebox; Car Changer crown parts widen (3.2.x-indev; committed only; not installed, pushed or published)

- James: the native front support plate (s282a_front_boiler_support, native centre z 10.52, y 1.41, 1.39 x 0.89 x 0.07 m) had not moved forward with the smokebox front; the 91f82ed6/115a5495 fit rebuilt it 0.35 m deep and 1.5x wide at car z 11.10, inside the front cylinder bay, clipping the casings. It now keeps its native size and moves by `BodyAdvance` (2.03 m), as the smokebox door does.
- Cruzer short funnel on wide boilers left a ring: the shell opening widens by 1 + g/R. `AddOnFit` crown parts (funnels, ears, door nuts) now also scale across the car by (0.87 + g)/0.87 after the 3fc3bd9f lift. Deflectors keep their outward spread only; doors keep their axis scale.

Stage 3, 0 warnings. BodyLength (funnel scale check added), StructuralMatrix, RadioSettings, StructuralReadiness, BodyRestore, ArticulatedPipework pass. Plate clearance to the lead truck and pilot not measured offline. Not installed or seen in game.

## 8 December 2026 · Car Changer add-ons carried generically; wide-boiler fit (3.2.x-indev; committed only; not installed, pushed or published)

Cause (code and bundle inspection): Car Changer instantiates the config BodyPrefab itself as `_body`; `CarriedParts` only yielded its children. Loco Tweaks (installed 1.1.0 and 1.2.2) puts the mesh on that root for both smoke deflectors and smokebox doors 1/2, so they never moved. S282 Extra Lamps (triple/centre lamps, door nuts) is also Car Changer but was not on the 16-ID whitelist, so its housings stayed at the stock station. On the Fat Fellow/Turbine nothing followed the 75 mm barrel growth.

Now:
- `CruzBodyCompatibility.CarriedParts` yields, for every `LocoS282730AConfig` change except the suspended four, each topmost renderer-bearing transform under `_body` (root included). No per-mod list.
- `CarryAddOns` measures each unit's car-space mesh bounds, moves it by `MapZ`, then applies `AddOnFit` on wide boilers: crown parts lift by the growth, two-sided deflector meshes spread in x, one-sided barrel fittings move radially, and Fat Fellow smokebox doors scale about the boiler axis with the native door. Pilots, low lamps, steps, cylinder mounts stay.

Validation: BodyLength (now with AddOnFit checks from the measured bundles), StructuralMatrix, RadioSettings, StructuralReadiness, BodyRestore pass; Stage 3 0 warnings. The Unity-side unit discovery and scaling are not covered offline (the native BodyRecipes probe already failed before this). Stage 2 build fails in Stage2RuntimeChecks.cs, as before. Not installed. Check in game: Witte/Wagner deflectors, doors 1-3, funnels, ears, pilots and Extra Lamps on a stretched, a shortened, the Fat Fellow and the Turbine.

## 8 December 2026 · Generic loco/tender skin pairing; polish commits merged; eca57f39 installed (3.2.x-indev; committed and installed; not pushed or published)

- 531ff352: SteamerCleanSkins names its halves S282BlackClean (LocoS282A) and TenderBlackClean (LocoS282B); Skin Manager pairs only by exact theme name, so the Short and Long tenders got base paint. `TenderPaint` now falls back to the single stock-tender skin whose name matches once vehicle words (S282, Loco, Tender, Engine...) are stripped (`SkinStem`), and logs the pairing. Generic, no per-pack code. Two or more candidates: no pairing (unchanged behaviour).
- eca57f39 merges c18847ec/1838f5f0 (0-12-0 guide plate) and 4fe5b627 (reconnect a missing loco-tender hose before conversion).

Both DLLs Stage 3, 3.2.0, 0 warnings. StructuralMatrix, BodyLength, RadioSettings, StructuralReadiness, ArticulatedPipework and BodyRestore pass. Installed both DLLs with the game closed; previous in `build/merge-eca57f39/install-backup`; Settings.xml unchanged. Not seen in game: check a SteamerCleanSkins loco with Short/Long tenders and the log pairing line.

## 8 December 2026 · Boiler slab commits merged; d9a80325 installed (3.2.x-indev; committed and installed; not pushed or published)

Merged 05696595 (slab under the multiplex boilers) and 3aeea4c5 (slab seated against the firebox front) as d9a80325; handover conflict, both sides kept; the 6b67fec1 frame box match survived the auto-merge. Core Stage 3, 3.2.0, 0 warnings; StructuralMatrix, BodyLength, RadioSettings, StructuralReadiness and ArticulatedPipework pass. Installed the core DLL only with the game closed; previous core in `build/merge-d9a80325/install-backup`; Settings.xml unchanged. Not seen in game.

## 7 December 2026 · 6dfbd155 tender info boards merged; installed (3.2.x-indev; committed and installed; not pushed or published)

Merged 6dfbd155 (5a569979; handover conflict, both sides kept) and stubbed `TenderPlates` in the radio settings fixture (5e26c654). Core built from 5e26c654, Stage 3, 3.2.0, 0 warnings; StructuralMatrix, BodyLength, RadioSettings and StructuralReadiness pass. Installed the core DLL only with the game closed (F061F614...); previous core in `build/merge-6dfbd155/install-backup`; Settings.xml unchanged; bridge and tender packs unchanged. Not seen in game.

## 7 December 2026 · Frame box fix and sub-session commits merged; 386a7add installed (3.2.x-indev; committed and installed; not pushed or published)

- 6b67fec1: every Fat Fellow conversion logged "native frame box was not found to open for the articulated pipework". `ThreeCylinderBodyCut` matched the box front at the stock z 10.505 ±0.2, and the Fat Fellow carries its front end forward. It now keeps the x/y match and only bounds the front from below. Inferred cause; not seen in game.
- 386a7add merges `3.2.x-indev-from-3.1.2`: 8166e4bb, 7ac986ed, 4c99e946 (Turbine brake links, exhaust ducts, truck covers), e31b03f8 (multiplex boiler supports), 2bbe1477 (single-driver triplex guide plates), a1713863 (air lines to the moved reservoirs), 30b8679a (4-4-4-4 rear manifold). The only conflict was this handover; both sides were kept.

Built Stage 3, Version 3.2.0, both DLLs 0 warnings. ArticulatedPipework, PipeClearance, SteamPipes, StructuralMatrix, BodyLength, RadioSettings and StructuralReadiness pass. Installed both DLLs with the game closed (core EF82EC96..., bridge 0D923122...); previous DLLs in `build/merge-386a7add/install-backup`; Settings.xml unchanged. Not packaged. Check in game: the Fat Fellow log has no frame box warning and its frame box opens cleanly, plus the seven merged commits.

## 7 December 2026 · Fat Fellow joins the raised tanks and inboard steam run; installed (3.2.x-indev; committed and installed; not pushed or published)

a09519cd had excluded the Fat Fellow (wide boiler) from `RaisesReservoirs`, so its tanks, lubricator and steam pipes looked unchanged. Fit check from constants (not a mesh render):
- Widened barrel: r about 0.711. Derived from the native stand-off ends at x 0.57, y 2.325 on the axis y 2.607, plus the 0.075 growth.
- Raised, rolled tank: axis (0.935, 2.325), r 0.225. Axis distance 0.976 against 0.936 combined, so about 4 cm clear.
- Only the stand-offs reach about 8 cm into the barrel; the tank stays inside the board edge.

The Fat Fellow is now included, which also gives it `BoardClear`: fixed run at 1.0 and lubricator on the board.

The pipework lab has no Fat Fellow case, so its run is unvalidated offline. StructuralMatrix, BodyLength and ArticulatedPipework (other layouts) pass. Built 0 warnings. Installed the core DLL with the game closed (5CC93575...); previous core in `build/fatfellow-board/install-backup`; settings unchanged. Check in game: tank and barrel contact, the lubricator against the wider barrel, and pipe clearance.

## 7 December 2026 · Merged 3.2.x-indev-from-3.1.2; d4d3942f installed (3.2.x-indev; committed and installed; not pushed or published)

Merged `refs/heads/3.2.x-indev-from-3.1.2` into `3.2.x-indev` as `d4d3942f`, bringing in:
- 0cf98e1f: firebox-side skirt;
- 9122c30a: side pipework widens with the barrel;
- fa8d114d: Turbine LOD1 springs.

The only conflict was this handover; both sides' entries were kept.

Since the previous install (81bc5b97, core E7144AE9) the installed build adds those three plus:
- 8a223aed: Cruz add-ons follow the body; 29c35a83 reverted;
- a09519cd: multiplex tanks and lubricator on the boards; steam run inboard.

Built Stage 3, Version 3.2.0 (0 warnings, 0 errors). Validators ArticulatedPipework, StructuralMatrix, BodyLength, RadioSettings and StructuralReadiness pass.

Installed both DLLs with the game closed (core A06C5331...). Previous DLLs are in `build/merge-d4d3942f/install-backup`. Settings are unchanged; tender packs unchanged. Not packaged. None of these five changes has been seen in game.

## 7 December 2026 · Multiplex air tanks and lubricator on the running boards; steam run inboard (3.2.x-indev; committed only; not installed, pushed or published)

James wanted the articulated live-steam pipework further inboard.

Measured with a temporary probe in the pipework lab:
- The fixed body run sat at |x| 1.13, outside the air tanks (outer x 1.02). On 2-4-4-2, 4-4-4-4 and 0-2-2-2-0 it sat at 1.28, past the board edge, because of the lubricator.
- The swinging link sits at 1.56–1.59. Its knuckle is stacked outboard of the front cylinder's chest face (about 1.41).

Tried and reverted, none committed:
- tightening the link margin;
- setting the ball into the chest face;
- an inboard rocker lean on every layout;
- a cranked rocker.
All clipped the casing or broke the bends: the knuckle sits only one pipe radius above the casing top, and the arm is about 0.30 m, of which the knuckle cup takes 0.23 m.

Committed:
- `WheelRearranger.RaiseReservoirsOntoBoard`: the 22 Nov high-speed tank raise (+0.49 m up, +0.14 m out, `ReservoirRoll` legs into the boiler, plates raised on the outboard edge, pump pipes kept at native height beneath the board) now also runs on every multiplex layout (`RaisesReservoirs`: `IsArticulatedId` except Fat Fellow), after the articulated geometry.
- `SeatLubricatorOnBoard` lifts the lubricator to y +0.426, flush on the board, as the raised x-4-x casing does. The support is hidden; the sight glass, oil lines, controls and hidden drive rod follow `lubricator.localPosition`. Keeps its x and z.
- `SteamPipePresentation.Articulation.BoardClear` → route `Input.BoardClear`: the whole fixed run (tees and rear-chest drops included) now sits at `BoardClearRunX` = 1.0. It can't go further in: the native air-pump pipes under the board reach |x| about 0.87, and 0.85 clipped them.
- `RockerLeanM` 0.06 on Simple Simon only. Its link goes 1.589 → 1.469 with no new findings. Little Boy took one extra worst-pose finding, so it has no lean.

Lab (`evidence/articulated-pipework-tests/lab.py`) obstacles now model the raised tanks and lubricator. The ArticulatedPipework result matches the pre-change baseline on all 14 layouts: the same clear poses and worst-pose counts, and Little Boy has the same single neutral finding as before.

Validators pass: ArticulatedPipework, PipeClearance, SteamPipes, ArticulatedGeometry, StructuralMatrix, BodyLength and RadioSettings. ArticulatedIntegration and SteamPipeIntegration fail before they run any checks: they read missing old build outputs (`build/runtime-trial-1.4.4/bin`).

Not checked in game:
- tank and lubricator seating on every multiplex body length (domes, handrails, steps, the board extent near the lubricator);
- coarse LOD2/3 still show the tanks low;
- the lubricator drive rod reaching its raised box;
- the articulated structural test.

## 7 December 2026 · Cruz Loco Tweaks add-ons follow length-changed bodies; lamp-housing fix reverted (3.2.x-indev; committed only; not built for install, installed, pushed or published)

James found that the floating lower lamp housings came from Cruzer's Loco Tweaks, which was still active, not from S282ExtraLamps. This commit reverts 29c35a83 (the S282ExtraLamps housing/nut carry and its TenderProbe checks). The handover entry for 29c35a83 is kept as history.

Inspected CruzLocoTweaks 1.2.2 `change_bundle` (UnityPy). It is a DVCarChanger pack of 21 S282 `LocoS282730AConfig` changes plus EuroTender (S282B) and TramEngine (DM3540). Every body prefab sits at the car origin with its geometry at the stock stations. `CruzBodyCompatibility` already suspends FireboxBelpaire/Both/Wide and SquareCabWindows on resized bodies. All the others stayed at the stock station and floated on length-changed bodies.

Now `CruzBodyCompatibility.CarriedParts` lists the active `_body` children of the remaining S282A changes: smoke deflectors, smokebox seat, ears, funnels, pilots, smokebox doors (including Alt3 with custom headlights), cylinder mounts, front steps and the railing hider. `BodyLengthPresentation.CarryAddOns` moves each part rigidly to `layout.MapZ` of its visible-renderer centre, as it does for the number plates. It runs at Finish and, through a postfix on `AppliedChange.ApplyS282730A`, when Car Changer applies a change later. Suspend restores the parts.

Limits:
- Rigid move only: no Fat Fellow radial growth and no mesh warp.
- EuroTender is untouched.
- Turbine front geometry differs from stock, so Cruz pilot and smokebox parts may still sit wrongly there.

Build: Stage 3, 0 warnings. Validators BodyLength, StructuralReadiness, StructuralMatrix and BodyRestore pass. BodyRecipes native probe still fails, as before. Not installed or seen in game.
## 8 December 2026 · Slab under the boiler on all multiplex layouts (3.2.x-indev; committed only; not installed, pushed or published)

From James's outlined screenshots: a slab the width of the frame box (1.03 m), .22 m deep (y 1.70..1.92), in the boiler supports' finish, from the leaning front face of the firebox (rear end native z 2.50 to 2.62, just inside it) to z 9.05, its front end sloping up over .28 m; the ends follow the boiler length (`ThreeCylinderBodyCut.AddSlab`). Sizes are estimated from the screenshots, and the slope is up under the smokebox, as James confirmed. Stage 3 built (`build/slab/RearrangedS282.dll`); not seen in game.

## 8 December 2026 · Erie locomotive with Great Northern drivers (3.2.x-indev; committed only; not installed, pushed or published)

Requested by James: the Erie (2-8-8-8-2) locomotive engines use scale .8426 (1.20 m, was 1.01 m) and the body Delta grows 1.97 m (2.00 to 3.97), keeping the cab's place relative to the last driver. Front cylinder face and lead axle unchanged; tender engine keeps 1.01 m (RPM ratio follows). Pipes and motion are derived from the engine layout. Not seen in game. A saved Erie from an earlier build loads with the longer body against a tender saved at the old position: switch it to stock before installing.

## 8 December 2026 · 0-8-8-0 front guide plate back 6 cm (3.2.x-indev; committed only; not installed, pushed or published)

James: the front plate clips the first driver, less than on the 0-6-6-0. Same plate-only move, 0.06 m (estimate). Rear engine unchanged. Stage 3 built (0 warnings; `build/guide0880/RearrangedS282.dll`). Not seen in game.

## 8 December 2026 · 0-6-6-0 front guide plate back 10 cm (3.2.x-indev; committed only; not installed, pushed or published)

Same fix as the Fat Fellow, requested from James's screenshot: `MoveFrontEngineGuidePlate` (renamed) now covers both. Rear engine unchanged. Stage 3 built (0 warnings; `build/guide0660/RearrangedS282.dll`). Not seen in game.

## 8 December 2026 · Fat Fellow front guide plate back 10 cm (3.2.x-indev; committed only; not installed, pushed or published)

James's screenshot: the front engine's rear guide plate clipped its lead driver. `MoveFatFellowFrontGuidePlate` moves only the plate end of the front guide meshes 0.10 m rearward (shares `MoveGuidePlate` with the 0-12-0). Rear engine unchanged. Stage 3 built (0 warnings; `build/fatguide/RearrangedS282.dll`). Not seen in game.

## 8 December 2026 · No cylinder cock control on the turbine (3.2.x-indev; committed only; not installed, pushed or published)

The turbine has no cylinders. `TurbineCylinderCocks` hides the cab lever and F4 HUD slider, removes the control from the native `InteriorControlsManager` and holds `cylinderCock.EXT_IN` closed (covers keyboard commands); all restored on leaving the arrangement. Stage 3 built (0 warnings; `build/cocks/RearrangedS282.dll`). Not tested in game: check lever, F4 slider, key command, and that another S282 still has them.

## 8 December 2026 · Reconnect a missing loco–tender air hose before conversion (3.2.x-indev; committed only; not installed, pushed or published)

James was refused with "Connect the air hoses directly between this locomotive and its attached tender", which a player cannot do. `RepairTenderHose` (BodyLengthTender.cs) now calls native `ConnectAirHose` and opens both cocks, only when the pair is coupled to each other and both hose ends are free; used by the manual conversion and the spawn readiness check. What dropped the hose is unknown. Stage 3 built (0 warnings; `build/tenderhose/RearrangedS282.dll`). Not tested in game or in multiplayer.

## 8 December 2026 · 0-12-0 guide plate between the first two drivers (3.2.x-indev; committed only; not installed, pushed or published)

James's screenshot: the rear guide plate cut the rear half of the lead driver. `MoveZeroTwelveGuidePlate` now draws only the plate end of the four 0-12-0 guide meshes midway between the first two driver axles; the slide bars lengthen to meet it and the cylinder end, crosshead and motion are unchanged. Stage 3 built (0 warnings; `build/guideplate0120/RearrangedS282.dll`). Not tested or seen in game.

## 7 December 2026 · Short and Long tender info boards in the stock position (3.2.x-indev; committed only; not installed, pushed or published)

The boards now sit low and toward the rear, as on the stock tender. The mod moves the anchors when a Short or Long tender starts (`TenderPlates`), so the installed 1.0.5 packs need no change; the pack build source has the same numbers for the next export (not re-exported: no Unity 2019 project here). Stage 3 built (`build/plates/RearrangedS282.dll`); not seen in game.

## 7 December 2026 · 4-4-4-4 rear steam manifold shortened onto its casings (3.2.x-indev; committed only; not installed, pushed or published)

James's screenshot: the pipe over the rear cylinders was too long and its front branch hung off the casing. The 4-4-4-4 shortens those casings' noses by .12 m but kept the full-length manifold; it is now shortened by the same amount in its straight middle (`SteamPipeShape.ShortenManifold`), and the feed pipe meets the moved inlet. Other layouts unchanged. From the mesh measurements the front flange now ends level with the casing nose. Stage 3 built (`build/manifold/RearrangedS282.dll`); not seen in game.

## 7 December 2026 · Air lines joined to moved air reservoirs (3.2.x-indev; committed only; not installed, pushed or published)

James: every arrangement that moves an air tank had a broken air line. After each conversion `AirLineJoiner` now measures, per side and per detail level, where the line ends and where the tank end is, and draws a plain tube with rounded 90 degree bends between them (`AirLineRoute`). The cab-side line is cut short of its old S bend; the pump lines are kept whole and the tube leaves their tank-end stub. Where a tank sits on the running board the upright goes straight through the board, as agreed. Ends within 4 cm are left alone, so stock is unchanged. It is taken off before every arrangement change and adds no contacts. Only the tank ends are handled, not the pump ends.

Stage 3 built (0 warnings; `build/airlines/RearrangedS282.dll`). `Validate.AirLines.ps1 -NativeExports <folder with lms-lod0.json and lms-lod1.json>` passed 662 checks on native vertices with high-speed, Turbine, 2-2-2, tank-back and tank-forward placements (the movers are copied into the test, not run from production). Not seen in game: finish of the new tube, routes on each arrangement, and switching between arrangements. `Validate.RendererLifetime.ps1` was already stale and now also lacks a stub for `SuspendAirLines`.

## 7 December 2026 · Single-driver triplex guide plates clear of the drivers (3.2.x-indev; committed only; not installed, pushed or published)

James's screenshots of the 2-2-2-2-2 and 0-2-2-2-0: each engine's rear guide plate cut into its driver (plate .35 to .44 m ahead of an axle with a .60 m radius). On all three engines of both, the guide's rear end is now drawn forward (about .32 m on the 2-2-2-2-2, .35 m on the 0-2-2-2-0; less on the 0-2-2-2-0's front engine), shortening the slide bars. The crosshead moves forward with it on a longer main rod (`SingleDriverCrossheadShorten`), otherwise it would run off the bar ends. Cylinders, drivers, valve gear and the 2-4-4-4-0 are unchanged.

Calculated margins, native S282 metres: plate .087 ahead of the tyre and .006 ahead of the brake link; crosshead .047 short of the cylinder at front dead centre and .022 ahead of the plate at back dead centre (as before); piston tip .062 inside the cylinder. Cylinder faces measured from the shipped Franklin bundle. Stage 3 built (0 warnings; `build/guides/RearrangedS282.dll`); `Validate.CompactTriplex.ps1` passed with these checks, as did CompactTriplexPins, ConnectingRods and FourteenSpacing. Six other validators that touch these files stop on stale fixtures or missing private inputs, none with errors in the edited files. Not seen moving in game.

## 7 December 2026 · Multiplex boiler support plates reshaped to narrow trapezoids (3.2.x-indev; committed only; not installed, pushed or published)

From James's sketch on the 4-6-6-4: the articulated layouts' full-length side plates are now trapezoid supports, .74 m at the foot and .42 m at the head, one per 1.6 m or so of each plate span (`ThreeCylinderBodyCut.Supports`; `trapezoids: true` from `OpenFrameBoxForSteam`). Going by the logged spans: the 4-6-6-4 gets one each side; the Mallets and Erie three or four; the 2-4-4-2 and 0-2-2-2-0 have very short spans and get a thin one. Three-cylinder conversions keep their plain plates. Multiple supports on the long Mallet spans is my choice, not something James drew. Stage 3 built (0 warnings; `build/supports/RearrangedS282.dll`) and `Validate.ThreeCylinder.ps1` passed with new support-shape checks; not seen in game.

## 7 December 2026 · Turbine bogie top covers and wide pivots (3.2.x-indev; committed only; not installed, pushed or published)

From James's marked screenshot, both three-axle trucks: a broad flat top plate, a sloped plate fore and aft down onto the side frames, and a 720 mm pivot drum in place of the thin-looking pin, as wide as the flat plate is long (details in `Turbine/EXTERIOR-LEDGER.md`). **Installing needs the new `trial.mesh`**: `build/turbine-bogie/trial.mesh` (8975c050, ignored; regenerate with `Turbine/export_trial.py`), which also holds the lowered exhaust ducts. Checked with Blender solidity and pose tests and before/after renders (`build/turbine-bogie/compare.png`, `compare-low.png`); not seen in game.

## 7 December 2026 · Turbine exhaust ducts lowered clear of the boiler (3.2.x-indev; committed only; not installed, pushed or published)

From James's marked side view. Source `Turbine/build_steam_route.py` and its blend (details in `Turbine/EXTERIOR-LEDGER.md`). **Installing needs the new `trial.mesh`**, not a DLL: the export is at `build/turbine-pipes/trial.mesh` (ignored; regenerate with `Turbine/export_trial.py`). Before the edit, the export reproduced the installed 3.2.0 mesh byte for byte (59f1473c), so only the ducts, clamps, collector and plenum differ. Checked by Blender intersection tests and a before/after side render (`build/turbine-pipes/compare.png`); not seen in game.

## 7 December 2026 · Turbine brake links hung from the open frame rails (3.2.x-indev; committed only; not installed, pushed or published)

James's side view identified the pieces: the triangular brake links ahead of each driver (`s282a_caliper_*`), not the spring parts. Their top pin (car y .55) was carried by the stock boxed frame; the Turbine's open rails start at y 1.013. `HangTurbineBrakeLinks` adds a tapered plate (|x| .54..63, y .545..1.085) to each of the 16 brake meshes at that pin, restored with the other Turbine meshes on conversion away. The pin matches the link apex on all 16 in the LMS exports, and the installed trial.mesh has the rail underside at 1.013..1.027 over every pin with nothing in the column below. Built Stage 3 (0 warnings); no Turbine runtime test, not seen in game.

Wheel spacing: James asked to leave it. For the record, `s282_wheels_driving_1` is the LEAD axle (z 8.0) and `_4` the rear (z 3.2), so the earlier "lead axle set back" entry moved the rear axle's wheels, brake gear, spring and sparks by 0.146 m, while the rods and body/contact islands were changed at the front. Unchanged here.

## 7 December 2026 · Turbine LOD1 spring leaves and hangers follow the drivers (3.2.x-indev; committed only; not installed, pushed or published)

James reported unfinished-looking pieces under the Turbine frame, on the meshes the brakes and sanders attach to at each driver. In the native LOD1 body each driver's spring pack is baked from four islands. `IsInboardDriverSuspension` moved the cheeks (36 v, x .30..35) and seats (24 v, y .63..0.97) back with the drivers, but not the leaf (42 v, x .366..582, y 1.239..1.541, z-length 1.417) or its two end hangers (36 v, y 1.341..1.611, z .12), so those stayed at the stock axle stations. Both now match and take the 1.0 m setback, plus the lead-axle shift on the fourth. Measured from the LMS LOD1 export; the contact-frame fixture passes (5,562) but does not run the Turbine path.

Not confirmed as the cause of the circled pieces: I could not identify them from the screenshots alone. If they are unchanged in game, send a wider side shot with the frame; a centred hanger (native z 6.69..7.64, y .25..1.20, x +-.33) is the next suspect. Not seen in game.

## 7 December 2026 · Side pipework grows with the widened boiler (3.2.x-indev; committed only; not installed, pushed or published)

On Fat Fellow and Turbine the barrel gains .075 m radius from z .95 to 2.68, but only the shell and domes were widened, so the side pipe (native island z .81..7.38, y 1.96..2.53, x .66..95) and its clamps were swallowed from the taper onward. `WideBoilerBarrel.IsSidePipework` picks the pipe and clamps (stanchions, handrails and the low skirt are excluded); they are cut at the taper stations and widened with the shell, in every part the shell is widened in. Contact-frame fixture passes (5,562); not seen in game. Check the pipe along the full barrel on both locos and its clamps, and that handrails still meet their stanchions.

## 7 December 2026 · Firebox-side skirt held native on every length change (3.2.x-indev; committed only; not installed, pushed or published)

The stepped firebox-side skirt (native z .82..2.30, y 1.28..1.50) is one island spanning both sides (x -.82..+.82). The earlier rear-underframe test needed each island on one side of centre, so it missed this one and stretch strip 1 (z 2.16..2.30) smeared its steps. `RearUnderframe` now also accepts that centred skirt, so it rides rigidly with the cab on every stretch and squash (Turbine excluded, as before). The boiler slices are unchanged. The bare frame piece beneath it (native z .59..3.28) still stretches across the strips, so it spans the gap to the engine frame. Contact-frame fixture passes (5,562); not seen in game. Check the step line between skirt and frame on Fat Fellow, and a squashed layout.

## 7 December 2026 · Turbine lead axle set back so all four driver gaps are equal (3.2.x-indev; committed only; not installed, pushed or published)

Native axle centres are 3.196, 4.7495, 6.3026 and 8.0019 (gaps 1.5535, 1.5531, 1.6993; rod bores -3.1056, -1.5528, 0, 1.6983, all measured from the native assets). `TurbineBodyFit.LeadAxleBack` = 0.146 m sets the lead axle back so every gap is 1.553 m. The rear three drivers, cab clearance and the drive roots are unchanged.

What moves with the lead axle: both lead wheels (renderer siblings via `PreparePitchedWheel`, the same mechanism the pitched layouts use, so rotation still follows the native clip), the physical axle (`AlignAdditionalAxle` now takes the presented wheel), spark 4 L/R, the fourth brake shoes and calipers, the split-body caliper and suspension parts ending `_4`, both rod LODs (`RodRemesher` keeps the bosses rigid and shortens only the web; the waist is applied first), and the native lead-driver islands in the body and contact meshes (spring seats, cheeks, springs, calipers; `IsLeadAxleIsland`, min z above 7.2). `ApplyTurbineLeadAxle` runs first in `ApplyTurbine` so its LOD capture nests outside the turbine's; `SuspendDriverLayout` restores it on every conversion away.

Built Stage 3 (0 warnings, 0 errors). RodRemesher (452,776), DriverLayouts (43,496) and the native contact-frame fixture (5,562) pass, but none of them runs the Turbine path, so the new code is untested at runtime. Known gaps: the linked inboard web (native z 2.48..8.73) spans all four axles and keeps its native lead end, now 0.146 m past the lead axle (inboard, mostly hidden); the authored turbine frame and gearbox kit was fitted to stock pitch (the gearbox drives the middle two axles, which did not move) and was not re-exported. In game: check the lead wheels against the rods, brake gear and springs at LOD0 and LOD1, the sparks, the drive under power, and clearance to the leading truck.

## 7 December 2026 · Turbine coupling rod thickness; driver pitch finding (3.2.x-indev; committed only; not installed, pushed or published)

Rods: `TurbineRodWebY` scaled the native web height by .61 (web .035 against a .114 boss, a ratio of .31). James's reference photo shows a web about half the boss height (native is .5), so the factor is now .90 (ratio .45; still waisted, bosses and lateral thickness unchanged). Both LODs share the function. Built Stage 3 cleanly; not installed or seen in game.

Driver pitch (finding only, nothing changed): the native S282 is not equidistant. Spark anchors and rod bores give driver centres at car z 2.561, 4.113, 5.669 and 7.363 (gaps 1.552, 1.556 and 1.694 m), so the lead (front) driver is 0.14 m further from the main driver than the rest. The Turbine keeps this pitch and applies only the uniform 1.0 m setback. Equalising needs the lead axle 0.145 m back (all gaps 1.553) or a spread (1.60 each, which moves the middle drivers). It touches the lead wheels, sim axle, brake gear, sparks, both rod meshes (RodRemesher can keep the bosses rigid), the native suspension and caliper islands for that axle in the body and contact meshes, and the authored turbine frame/gearbox kit, which was fitted to stock pitch (the gearbox drives the middle two axles only).

## 7 December 2026 · Rear under-boiler gaps on stretched bodies (3.2.x-indev; committed only; not installed, pushed or published)

Cause (inferred from the native body mesh run through the Fat Fellow layout; not seen in game): `FixedChassis` clause 2 has no lower z limit, so it also caught 28 LOD0 and 12 LOD1 rear under-boiler islands (ash-pan plates and flaps, frame rails, brackets; native z -0.05..1.39, every one wholly behind the first driver at 2.48). Those took the engine-side `BodyAdvance` move (+2.03 on the Fat Fellow) while the cab, firebox and ash-pan casing took `RearShift` (-4.39), so the firebox underside lost its plates and the firebox glow showed through. The same split applied to every length change; the gap equals the change.

Fix: `RearUnderframe` (same bounds as clause 2 but wholly behind z 2.40) now moves each such island rigidly by `MapBodyZ(centre) - centre`, so it follows the cab and the ash pan when the body is stretched or squashed, and is never itself stretched. The Turbine is excluded: it authors its own rear frame and ash pan. Wheel-side parts (z >= 2.48) are unchanged.

Built Stage 3 (0 warnings, 0 errors). Contact-frame native fixture passes 5,562 checks (real native meshes); BodyLength and StructuralMatrix pass but are synthetic. The native physics fixture still stops on the stale `Approved fleet delta 6` before any mesh check. Open: ash-pan clearance over the Fat Fellow's rear truck, LOD2 and collider meshes (same code path, not inspected), and every arrangement's look in game.

## 7 December 2026 · Tender sweep waits for the coupling to settle; installed (3.2.x-indev; committed and installed; not pushed or published)

The tender sweep run on 6 Dec stopped at change 10/224: arrangement 2, Short to Venti, refused with "Keep the locomotive and tender attached, with the tender's rear end disconnected and clear." The recorded state before the swap was clean (attached, coupled, hose connected, rear free, bogies ready). The one unreported condition was native `Coupler.IsJointAdaptationActive` on the freshly coupled loco/tender joint. `RequireConnections` folded it into the generic message.
- `BodyLengthTender.CouplingSettling(loco)` now checks adaptation on the loco rear and tender front couplers. It is refused separately with "coupling is still settling; wait a few seconds". Adaptation on the tender's rear (far) coupler still uses the old message.
- `RunTenderSweep` waits up to 15 s realtime for the coupling to settle after each swap.
Diagnosis inferred, not reproduced. Validators StructuralReadiness, BodyLength, RadioSettings and StructuralMatrix pass. Built Stage 3, Version 3.2.0 (0 warnings). Installed both DLLs with the game closed (core 5B3A2BC7...); previous DLLs in `build/tender-settle/install-backup`; settings unchanged. Rerun RUN TENDER SWEEP TEST.

## 7 December 2026 · Fat Fellow lower lamp housings (3.2.x-indev; committed only; not installed, pushed or published)

The lower front lamps on the Fat Fellow showed lit meshes moved forward and up with the shell while their metal housings stayed at the stock station. S282ExtraLamps (via DVCarChanger) adds the housings as separate renderers, `s282_bottom_lights` and `s282_bottom_lights_LOD1`, at the stock smokebox station (z 4.881, read from its `change_bundle`), plus `s282_locomotive_smokebox_door_nuts`. `Finish` only moved the `FrontSide` lit objects and the LMS door assembly. `FitLampKitFront` now carries the housings forward with the smokebox and up 75 mm with the optics, and the nuts forward with the door; it runs once per LOD container, and Suspend restores them.

Stage 3 built cleanly. The native tender-scope fixture (`Validate.BodyRecipes.ps1 -TenderOnly`, candidate core) passed 5,173 checks, 12 of them new for the kit parts moved and restored (synthetic parts at the kit's station; the real kit is not loaded in that fixture). Not installed. Not seen in game: check the lower lamps with S282ExtraLamps selected, at LOD0 and LOD1. The nuts keep the stock door radius (not widened); a gap or buried nuts would be a separate fix.

## 7 December 2026 · Dome gap and turbine materials; installed (3.2.x-indev; committed and installed; not pushed or published)

Dome gap on the Fat Fellow and Turbine: the sand and steam domes share 58 base vertices with the boiler shell's footprint (native LOD0 check), but only the shell took the 75 mm radial growth, leaving up to a 75 mm ring gap at each base. `BodyLengthMesh.Resize` now widens the separate `s282a_sand_dome` part and the dome islands above the shell (the islands the sand shift already selects) with the same `WideBoilerBarrel.Widen`. After identical widening the shared base vertices coincide (0 mismatches). The neck islands under the shell are left alone: their vertices cross the boiler axis.

Turbine materials: every turbine batch in trial.mesh that was not flagged painted got a new Unity Standard material with a flat, teal-tinted colour (the greenish default look). `LoadTurbineMeshes` now puts every batch on the native paint material (`s282a_dry_pipe_l`) with the native finish UVs. No re-export; the colour field in the file is ignored. Machined and copper parts therefore all read as charcoal.

Built Stage 3, Version 3.2.0 (0 warnings, 0 errors) and installed with the game closed: both DLLs only (core 982E4E5B...); settings unchanged; the previous DLLs are in `build/domes-mat/install-backup`.

Verified offline: the installed core contains both changes; the dome geometry check above. The native body-recipe fixture cannot verify this: it already fails before this change with `Approved fleet delta 6: -1.82 / -1.57` (same with the previous installed core), so its approved deltas are stale for 3.2. Not seen in game: check both domes on the Fat Fellow and Turbine at LOD0 and LOD1, and the turbine's colours against the rest of the loco.

## 6 December 2026 · One 3.2.0 line; 9ef7b7bd installed

`3.2.x-indev` already contained every commit from `3.2.x-indev-from-3.1.2`
(the 3.1.2 carry-forward, the 9ceb5d17 pilot lookup fix, the c2d9438b
ZCouplers tender-joint check and the 74089279 spawn body change). That
branch was only behind it, and is now fast-forwarded to the same commit, so
the two names point at one line. Use `3.2.x-indev`.

Built from 9ef7b7bd in a detached worktree (core and bridge, Stage 3,
Version 3.2.0, 0 warnings and errors) and installed with the game closed:
both DLLs, TENDER-SELECTION.txt and the Short and Long tender packs 1.0.5,
replacing the 3.2.0 RC's 1.0.3 packs. Hashes match the stage and Settings.xml
is unchanged. The 1.0.5 bundles are the 22:54 offline export from the main
checkout, one minute before this source was committed; they were not
re-exported. The replaced files are in
`build/release-3.2.0-tenders-1.0.5/install-backup` of the worktree
`rearranged-s282-3.2-9ef7b7bd` (local). Not game-tested; local only.

## 6 December 2026 · Native tender hatch and load displays

The 1.0.5 authoring source on `3.2.x-indev` restores the B99 tender's
hinged water hatch, five coal load meshes and water surface to Short and
Long. These live in the stock external-interactables prefab, separate
from the tank shell and resource simulation. The Long export stretches
a clear deck section ahead of the hatch. The aft deck, hatch and water
receiver move together, leaving one opening. Short fits the coal mesh
stages to its bunker, and Long extends the water surface along the tank.
The display controllers read the live coal and water ports. Refill
targets and the hatch blocker retain the stock laser-target layer.

Unity 2019.4.40f1 and UnityPy evidence is under
`build/tender-1.0.5-offline`. The checks cover serialized hatch placement,
hinge and interaction references, the Long deck at the former opening,
and the native material, UV and resource-port bindings on both variants.
The current RC still has the installed 1.0.3 bundles. James's gameplay
check is pending for hatch opening and refill, and for coal and water
appearance at full, partial and empty levels on both tenders.

## 6 December 2026 · Tender contact geometry and floating stems

Source-only change on `3.2.x-indev` for tender packs 1.0.4. The installed
1.0.3 bundles from the current 3.2.0 RC still contain Car Creator's four
`[BufferStems]/Cylinder` placeholders at car Z ±8.642 m. The rear pair
is well behind the Short tender. The real stock stems are already
exported with the moved body in LOD0 and LOD1. The builder now removes the
placeholder group from both packs.

The stock tender uses its player and item contact meshes. The extractor
also copied the retired `[old]` boxes and ladder trigger boxes into active
solid colliders, and applied the full cut to each box. The installed Short
has 37 boxes with negative depth, including a full-width walkable box
centred ahead of the front coupling. The exporter now retains the resized
native contact meshes and the body and camera boxes, excludes retired
boxes and unbound ladder triggers, and refuses non-positive box sizes.

Unity 2019.4.40f1 exported both variants for offline inspection. UnityPy
confirmed that the placeholder cylinders and walkable/item boxes are gone,
the two native buffer-stem LODs remain, and the Short player/item meshes
match the measured stock meshes after the cut. Evidence is under
`build/tender-1.0.4-offline`.

The fix awaits James's in-game check of the locomotive-to-Short passage
and rear buffers. The tender packs have no new release or installation
from this checkpoint.

## 6 December 2026 · 3.2.0 RC updated for ZCouplers 2.4.2

Built and installed source commit `64cd7b9d` on `3.2.x-indev` as 3.2.0.
ZCouplers' existing hook pivots and cached vanilla snap positions now
follow S282 anchor edits and restoration. A radio tender swap uses the
active ZCouplers state API after successful coupling and preserves its
both-ends-tight convention. The native save-load ordering and joint
placement remain the authority for seating. The ZCouplers front-coupler
visibility option is respected.

The fixture used James's ZCouplers 2.4.2 DLL (SHA256 beginning 299A3FE9).
It passed 5,174 checks, including front and rear pivot/follower moves
and reversal, inactive API fallback, and active tender state handling.
The native BodyRestore fixture without ZCouplers passed 1,946 checks.
Both Stage 3 release builds compiled cleanly.

The 48-file ZIP and install receipt are in `build/release-3.2.0-rc-zcouplers`.
The manifest and both DLLs were installed with the game closed and their
hashes verified. Settings were preserved. The preceding 3.2.0 RC ZIP is
the verified rollback. ZCouplers was used as an offline reference.
Awaiting James's gameplay check with ZCouplers enabled, including apply,
return to stock, a tender swap and save/reload. Local only.

## 6 December 2026 · 3.2.0 release candidate installed

Built source commit `4347e18e` as version 3.2.0 on `3.2.x-indev`. The
candidate includes the 300 mm leading bogie setback and the Fat Fellow
smokebox door and headlight fixes. Both Stage 3 DLLs compiled cleanly.
Verified the 48-file ZIP and installed the manifest and both DLLs with
Derail Valley closed. The installed hashes match and settings were
preserved. Tender packs remain at 1.0.3.

The ZIP, checksum and install receipt are under `build/release-3.2.0-rc`.
The verified 3.2.0.17 ZIP is the rollback. The candidate is local and
awaits James's in-game check of the Fat Fellow front and curve clearance.

## 6 December 2026 · Fat Fellow smokebox door and headlight

Source-only checkpoint. LocoMeshSplitter hides the stock door and creates
the visible door and headlight housing in a separate sibling assembly at
both split LODs. The Fat Fellow moved the hidden door and the live
headlight optics while leaving the visible assembly at its stock station.
The Turbine keeps the native front station and did not show this separation.
The Fat Fellow now moves the visible assembly with the shell, widens its
door to the barrel radius, and raises the intact headlight housing and
optics together by 75 mm. The native stock pose and mesh return on restore.

Stage 3 built cleanly. The native Unity fixture passed 5,161 checks,
including both door LODs, the optics offset, and stock restoration using
the installed splitter version. Evidence is in `build/fat-fellow-smokebox`.
The assembled appearance and lighting await James's in-game check.

## 6 December 2026 · Fat Fellow leading bogie setback

Source-only checkpoint. The Fat Fellow's two leading axles and their frame
move aft 0.30 m relative to 3.2.0.17, estimated from the white arrow against
the 1.30 m axle spacing in James's screenshot. The pilot retains its 2.55 m
advance. The smaller cylinder-to-wheel gap awaits gameplay verification on
curves.

## 6 December 2026 · Fat Fellow fit from James's marked side view

Source commit `115a5495` on `3.2.x-indev`. Packaged and installed as 3.2.0.17
with the game closed. Both release DLLs built without warnings. The installed
manifest and DLL hashes match the package, and the settings hash was preserved.
The tender packs are 1.0.3. The existing 3.2.0.16 ZIP is the verified rollback.
The ZIP and receipt are under `build/release-3.2.0.17-fat-fellow-fit`.

Relative to 3.2.0.16, the screenshot fit moves the first driver rim and
both driver banks 0.28 m forward, and the front cylinders 0.68 m forward.
The body and trailing truck follow the drivers. The native smokebox support
follows the cylinders, and the existing Walschaerts retarget shifts the
cylinder-side motion and stretches the connecting links by the relative
offset. The wheel diameters and coupled pitch are retained. The lead truck
and pilot advance 0.45 m for clearance. The geometry sample on both split
LODs found at least 0.12 m longitudinal clearance from the rear lead wheel
at 0°, ±3°, ±6° and ±8° yaw.

Installed 3.2.0.16 evidence from the 6 December session: full structural
passed 106 running-gear cases and 156 body changes, and the tender sweep
passed 224/224 and restored the starting choice. The standalone articulated
report is still 3.2.0.1. The log and previous session both contain native
`TrainsOptimizer.FindCloseStationaryCarAndForceStateViaCoupler` null
references and Skin Manager shop-theme errors. Their causes remain open.

Stage 3 candidate compilation, StructuralMatrix, StructuralReadiness,
the native tender fixture and the connecting-rod fixture passed. Offline
evidence is under `build/fat-fellow-marked-fit`. The revised visual fit
and its complete motion cycle await gameplay verification.

## 5 December 2026 · S282 tender and Fat Fellow fixes in 3.2.0.16

Source commit `91f82ed6` on `3.2.x-indev`. Source version remains 3.2.0.
Package 3.2.0.16 and both 1.0.3 tender packs are installed. The build is local.

- Short and Venti use the stock S282 handbrake on the front pillar and the low brake release pose measured from the native external-interactables prefab. The Short release follows the 2.01 m cut. CCL's generic controls had placed two small wheels and the release at their wagon-template coordinates.
- Short uses CCL's custom-buffer path with one pair of relocated native buffer heads and the native compression anchors. This lets CCL position the donor hook plate at the new rig and fit the heads without the default branch's generic pad offset. Both packs map their custom truck and wheel surfaces onto the stock `bogie2` atlas and ask CCL for the installed material.
- Tender paint follows the actual S282 after native coupling or locomotive paint changes. This covers the radio and tender sweep through the same swap path, plus spawn and save-load couplings. Vanilla stations still choose tenders from their configured locomotive groups. Skin Manager's stock chooser uses the last spawned steamer's theme, and its texture assets are keyed by livery ID. The mod reuses a matching stock tender skin on the CCL IDs when a theme has one. Loco-only schemes use their base tender paint.
- Fat Fellow advances both engines, body and trailing truck 350 mm from the prior build. Its cylinder face is about Z 10.570 m on the measured B99 donor. The widened stock boiler support fits between the cylinder bay and smokebox in both split LODs. The lead truck and buffers retain the earlier position. The measured lead-wheel clearance is at least 0.40 m longitudinally in the sampled yaw positions.

Both Stage 3 DLLs built with zero warnings and errors. Unity 2019.4.40f1 exported both packs. UnityPy checked the control poses, axle counts, Short buffer heads and anchors, and the stock material references and UVs on 26 running-gear renderers. RadioSettings (730), StructuralReadiness (309), StructuralMatrix (5,992), BodyLength (70,038), SpawnOwnership (102), BodyRestore (1,946) and the native tender fixture (5,146) passed. The source and fixture evidence are in `build/s282-3.2.0.16-evidence`. These checks cover the serialized bundles and controlled Unity fixtures. They leave the live CCL importer, appearance, Skin Manager application and game structural coroutines for gameplay acceptance.

The verified 48-file ZIP is in `build/release-3.2.0.16-tender-fat-fellow` and on the Desktop. SHA256 `13cbd8bcf51c67493616b0b2bd8722aa19d326443b220a670e8d246ebcaa4b21`. Installed with Derail Valley closed. All seven replacement files match the package, and `Settings.xml` kept its original hash. See `install-receipt.json`. The verified 3.2.0.15 ZIP is the rollback.

Awaiting James's full and articulated structural runs and the separate **RUN TENDER SWEEP TEST**. On a painted S282, check Short and Venti swaps, a separately spawned tender after coupling, and save/reload. Check both controls and rear buffer compression. The restored Regular tender retaining 5,000 kg coal remains accepted.

## 5 December 2026: tender sweep rest-check fix; 3.2.0.15 installed (3.2.x-indev; committed, packaged and installed; not pushed or published)

James's structural run on 3.2.0.13 failed in the tender sweep at its first change (arrangement 10 to Short), with "Tender has not come to rest: " and no reason after it. All body conversions passed, and the swap itself was good: the Short tender was attached, front-coupled with its hose connected, its bogies were ready, it held 5000 coal, and it was not derailed. The fault was in the test. It stored `BodyLengthTender.ReadinessError` in the report and then tested `Type != JTokenType.Null`. Newtonsoft keeps a null string as a String-typed JValue, so that check could never pass. `RunTenderSweep` now tests the string itself (`Stage2RuntimeChecks.Tenders.cs`). No other code uses this pattern.

Noted, unchanged: after the sweep the restored Regular tender held 5000 of 10000 coal, carried over from the Short tender. The sweep restores the layout and tender choice, not their contents.

3.2.0.15 also carries the 3.2.0.14 split, so the sweep now runs from the RUN TENDER SWEEP TEST button and writes `stage2-runtime-checks-tenders.json`. The full structural test no longer includes it. Packaged in `build/release-3.2.0.15-tender-sweep-check` (48 files, SHA256 1FD87527...) with a copy on the Desktop. Installed with the game closed: Info.json and both DLLs were replaced, with the 3.2.0.13 copies in `install-backup-3.2.0.13`. The DLL hashes match, Settings.xml was preserved and the tender packs stay at 1.0.2. Receipt: `install-receipt.json`. The new button and the fix have not yet been run in game.

## 5 December 2026: tender sweep split into its own test; 3.2.0.14 staged (3.2.x-indev; committed and packaged; not installed, pushed or published)

The tender sweep added in 3.2.0.13 no longer runs inside the full structural test. `Stage2RuntimeChecks.BeginTenderSweep` runs it alone (`RunTenderSuite` in `Stage2RuntimeChecks.Tenders.cs`) and writes `stage2-runtime-checks-tenders.json`. The UMM settings show a RUN TENDER SWEEP TEST button under the articulated-body button. `RunAll` and `RunBodySuite` are back to their 3.2.0.12 pass and status logic.

Validators: RadioSettings (730 checks, including the new button), StructuralReadiness (309; harness given the `TenderSweepOnly` flag and a `RunTenderSuite` stub), Multiplayer, StructuralMatrix, SpawnOwnership, RandomLifecycle, BodyLength, CatalogueContinuity and BodyRestore pass. BodyTransitionChecks, ReviewRepairs and TriplexTenderIntegration still fail for the earlier reasons recorded in this handover.

Packaged in `build/release-3.2.0.14-tender-sweep-button` (48 files, SHA256 041544277F...) with a copy on the Desktop. **Not installed**: 3.2.0.13 is still the installed build. The new button has not been run in game.

## 5 December 2026: structural tender sweep; 3.2.0.13 installed (3.2.x-indev; committed and installed; not pushed or published)

James asked for the structural test to sweep every tender option per arrangement alongside the powered tender. The running-gear matrix keeps a stock body, and tender swaps only happen on the radio body path, so the sweep is a new stage after the body suite (`Stage2RuntimeChecks.Tenders.cs`).
- For every arrangement in the run (ascending): Short, Venti, Powered where `PoweredTenderPolicy.Supports`, then Regular, via the new `WheelRearranger.TrySwitchStructuralBodyTender`. It runs `TrySwitchRadioArrangement` with a call-only tender choice; settings are never written.
- Each change waits for the new tender's bogies and checks: arrangement, attached livery, front coupling, hoses, free rear, bogies initialised and on track, a new vehicle exactly when the livery changes, water and coal = min(old, new capacity) within 1%, the tender at rest, `ValidateBodyPhysics`, `ValidatePresentation` (powered or not) and the control loco.
- It stops at the first failure, then restores the starting arrangement and tender choice. The tender car keeps a new ID. The report has `tenderSweep` (changes, expectedChanges, restoredStart, verified); overall `passed` now needs `tenderSweep.verified`. The status line adds "Tender sweep: n/m". It needs both S282T packs, and fails clearly if they are missing. Full runs take about 200 more conversions.
- Offline: core and bridge build with 0 warnings. StructuralMatrix, StructuralReadiness, RadioSettings, Multiplayer, SpawnOwnership, RandomLifecycle, BodyLength, CatalogueContinuity and BodyRestore pass. BodyTransitionChecks (its stubs lack `TenderReplacement`, since 326d2185), ReviewRepairs (old 3.0.7.2 extract lacks `ReportFileName`) and TriplexTenderIntegration (missing local input) fail for reasons that predate this change.

Packaged in `build/release-3.2.0.13-tender-sweep` (48 files, SHA256 545CDDDF...) with a copy on the Desktop. Installed with the game closed: main mod Info.json and both DLLs replaced (3.2.0.12 copies in `install-backup-3.2.0.12`); tender packs stay 1.0.2. Settings.xml was preserved. Receipt: `install-receipt.json`.

Pending in game: a full structural run including the sweep. The 3.2.0.12 tender swap fix is itself still unconfirmed in game, and the sweep is the first test of it.

## 5 December 2026: 3.2.0.12 tender spawn fix installed (3.2.x-indev; committed and installed; not pushed or published)

On 3.2.0.11 the 1.0.2 tenders spawned without the headlight exception, but the radio refused: `The game did not finish setting up the selected tender` (33 -> 34, 33 -> 35).
- Cause: `Bogie.rb` is only created in `Bogie.Start` (`SetupPhysics`), on the frame after `CarSpawner.SpawnCar`. The 3.2.0.11 guard required bogie rigidbodies, and the original `TrainCar.StopMovement` call (which sets every bogie's `rb.velocity`) would throw for the same reason on any freshly spawned tender.
- Fix: `TenderReplacement.Apply` zeroes only the car rigidbody. `FinishedSetup` checks the car rigidbody, couplers, SimController, CarDamage, two bogies and `Customization`, which `TrainCar.Awake` sets straight after `SimController.Initialize` (where 1.0.1 stopped). Nothing after `Apply` in `ApplyBodyLength` touches the new tender's bogie rigidbodies.
- Offline: builds with 0 warnings; RadioSettings, Multiplayer, StructuralMatrix, SpawnOwnership, RandomLifecycle, BodyLength and BodyRestore pass. None of them runs the native spawn path.

Packaged in `build/release-3.2.0.12-tender-spawn-fix` (48 files, SHA256 CFFF1C8C...) with a copy on the Desktop. Installed with the game closed: main mod Info.json and both DLLs replaced (3.2.0.11 copies in `install-backup-3.2.0.11`); the tender packs stay 1.0.2. Settings.xml was preserved. Receipt: `install-receipt.json`.

Pending in game: Regular -> Short -> Venti -> Regular swaps (including a coupled train behind the tender, water/coal transfer and save/reload), the rear lamp, Car Spawner spawns, and the full structural run.

## 5 December 2026: 3.2.0.11 tender swap fix installed (3.2.x-indev; committed and installed; not pushed or published)

James's tender swaps on 3.2.0.10 were refused with `Object reference not set to an instance of an object` (10 -> 54, 50, 44 and others).
- Cause: S282T Short/Long 1.0.1 had no `CarLightsOptimizerProxy`. The native `HeadlightsMainController.Init` calls `GetComponentInParent<CarLightsOptimizer>().Initialize()` without a null check, so `TrainCar.Awake` stopped part-way when `TenderReplacement.Apply` spawned the tender ("initializeCoro wasn't finished"). `StopMovement` then threw on the half-built car. The same failure is expected when these packs are spawned from the Car Spawner.
- Builder: `ExtendedTenderBuild.cs` adds `CarLightsOptimizerProxy` on `[headlights]` (lamp glass as headLightGlass), asserts it in `AssertPrefab`, and sets pack version 1.0.2.
- Packs re-exported with Unity 2019.4.40f1 (batch `TenderRadioExport.Run`) in a fresh copy of the project, `build/tender-1.0.2/unity`, from the existing `build/tender-radio/input`. A UnityPy read confirms both bundles now carry the proxy on `[headlights]` with one glass; 1.0.1 had none.
- `TenderReplacement.Apply` now checks the spawned car finished setting up (rigidbody, couplers, simulation, two bogies with rigidbodies). If not, it deletes the car and refuses before the old tender is uncoupled.
- Offline: core and bridge build with 0 warnings. RadioSettings, Multiplayer, StructuralMatrix, SpawnOwnership, RandomLifecycle, BodyLength and BodyRestore pass. The offline tender probe in `build/tender-radio` was not rerun and could not catch this (it does not run TrainCar.Awake).

Packaged in `build/release-3.2.0.11-tender-fix` (48 files, SHA256 C9453F3B...) with a copy on the Desktop. Installed with the game closed: main mod Info.json and both DLLs plus both tender packs' Info.json and ccl_bundle replaced (3.2.0.10 copies in `install-backup-3.2.0.10`). Settings.xml was preserved. Receipt: `install-receipt.json`. The 3.2.0.10 ZIP is the rollback.

Pending in game: Regular -> Short -> Venti -> Regular swaps, the rear lamp on both tenders, spawning both from the Car Spawner, and the full structural run.

## 5 December 2026: 3.2.0.10 Fat Fellow fix installed (3.2.x-indev 025524c1; committed and installed; not pushed or published)

James's 3.2.0.9 structural run failed at body case 56 -> 57: `An unmeasured rotated body box crosses a length cut: ClimbingTrigger`. All 106 running-gear cases and the first 95 body changes passed, and the suite stopped there.
- Cause: since `38435f36` the Fat Fellow stretches car Z 10.70..11.35 (pilot footplate), the exact span of the native front-step ClimbingTriggers (`[walkable]/Ladders/Ladder (2)` and `(3)`). They are turned 90 degrees, so the car's forward axis is their local X, and BodyLengthPhysical only stretched local Z.
- Fix (`025524c1`): stretch whichever local axis is aligned with car forward. Other rotations still refuse; Z-aligned boxes are unchanged.
- Offline: StructuralMatrix, BodyLength, BodyRestore (1,946 on the new core, `-AllowOtherVersion`), RadioSettings, Multiplayer, SpawnOwnership, RandomLifecycle and CatalogueContinuity pass. No offline check runs this box path on the native colliders.

Packaged in `build/release-3.2.0.10-fat-fellow-fix`: the 3.2.0.9 package with the new DLLs, Info.json 3.2.0.10, `docs/3.2.0.10` and `README-3.2.0.10.txt` (48 files, SHA256 59DCAE9D...). A copy is on the Desktop. Installed with the game closed: only Info.json and both DLLs were overwritten (3.2.0.9 copies in `install-backup-3.2.0.9`). Settings.xml was preserved. Receipt: `install-receipt.json`. The 3.2.0.9 ZIP is the rollback.

A full structural run is pending (including 56 -> 57 and the rest of the body suite), along with the tender swaps, S2 Turbine drive and sound, and the Fat Fellow in game.

## 5 December 2026: 3.2.0.9 Tender Selection installed for testing (3.2.x-indev 326d2185; committed docs; installed; not pushed or published)

The 3.2.0.9 ZIP was built from `326d2185` (tender choices wired into radio reapply) with the Stage 3 build, and left in `outputs/` without a handover entry or receipt. Review on 5 December:
- Both DLLs are IL-identical to a clean rebuild of `326d2185` (8,440 core and 218 bridge members). Every other main-mod file matched the installed 3.2.0.8.
- The S282T Long and S282T Short packs (1.0.1) come from `build/tender-radio/ccl`, built with the committed `TenderVariants/Extended/ExtendedTenderBuild.cs`. Their layout matches the other installed CCL cars.
- The builder's checks in `build/tender-radio` passed: multiplayer 229/219, radio settings 727, tender probe 5,146. On a clean checkout StructuralMatrix (5,992), CatalogueContinuity (449), RandomLifecycle (1,566) and SpawnOwnership (102) also pass.
- The main mod's Info.json now requires DVCustomCarLoader. The DLL does not reference it; the requirement is by design (TenderVariants/RADIO.md) and is listed as a known issue.

Docs fixed: new `release-copy/3.2.0.9/` (README, CHANGELOG with a 3.2.0.9 section ahead of 3.1.2, ARRANGEMENTS with IDs 56 and 57 and the tender choice, UMM_OPTIONS with the tender, S2 Turbine and Fat Fellow sections, COMMITS_SINCE_3.1.2, CREDITS, THIRD_PARTY_NOTICES).
Repackaged in `build/release-3.2.0.9-tender-selection`: `docs/3.2.0.9` and `README-3.2.0.9.txt` replace the 3.1.0 docs, and the display name is back to REARRANGED S282 B99 FORK 3.2.0.9. DLLs and tender packs are unchanged. ZIP SHA256 76131F5A..., 48 files; CHECKSUMS.txt is alongside, with a copy on the Desktop. The original `outputs/` ZIP is left as it was.
Installed with the game closed: 48 files across RearrangedS282 and the two new tender folders. Only Info.json and both DLLs were overwritten (3.2.0.8 copies in `install-backup-3.2.0.8`). Settings.xml was preserved. Receipt: `install-receipt.json`. The 3.2.0.8 ZIP is the rollback.

James's in-game checks are pending: a full structural run, Regular to Short to Venti to Regular tender swaps (see TenderVariants/RADIO.md), the S2 Turbine drive and sound, and the Fat Fellow.

## 5 December 2026: 3.2.0.8 installed with the S2 Turbine Conversion

Built commit `a73021d5` on `3.2.x-indev` in ordinary Stage 3. The radio shows
“6-8-6 S2 Turbine Conversion” for ID 56. It binds turbine drive and sound on
conversion, including when the former toggle was off. The installation
contains the straight 330 mm risers from `f24ced72` and replaces
`TURBINE-TRIAL.txt` with `S2-TURBINE.txt`. Settings were preserved.

The 3.2.0.7 game report passed 106 running-gear cases and 156 body changes,
including two transitions onto each of IDs 56 and 57, and restored stock.
For 3.2.0.8 both DLLs compiled cleanly. The executable inspection confirmed
both radio IDs, the automatic drive and audio binding, and removal of the
old toggle and force fallback. The offline matrix and radio fixtures passed.
The ZIP and install receipt are under `build/release-3.2.0.8-s2-turbine`.
James's test of the new drive, audio and straight risers is pending.

## 5 December 2026: 3.1.2 carry-forward merged into 3.2.x-indev

3.2.0.6 was built at `dc2f4d3d`, the turbine development line, while the
installed 3.2.0.5 used `6d80e0f7`, the sibling with the 3.1.2 carry-forward.
James's 3.2.0.6 report passed all 105 running-gear cases and 94 body changes.
Body change 95 (55 → 56) failed at the nested turbine pilot frame. Final
stock restoration passed. Fat Fellow was never reached.

Merged the full 3.2.0.5 source line into 3.2.x-indev, preserving the later
Turbine and Fat Fellow commits. This restores `9ceb5d17`'s pilot lookup and
`c20e7c3a`'s cylinder advance, ladder move, and running-board stretch for the
0-8-2, 0-8-4 and related truckless layouts. It also restores the carry-forward
brake release, 4-6-0 and Singles work, reservoir rolls, 4-4-4-4 trailing frame,
4-0-4 powered tender, derail A/B switch, ZCouplers constraint compatibility
and random-spawn physical-body path. Fat Fellow retains ID 57 and its wider
boiler capacity and mass profile.

Installed 3.2.0.7 from merge `1fbbc58c`. Both Stage 3 trial DLLs built with
zero warnings and errors. The audited .6 Turbine mesh is byte-identical to the
.7 package entry because the mesh authoring inputs did not change. Settings
were preserved. The ZIP and install receipt are under
`build/release-3.2.0.7-integrated-trial`. The existing .6 ZIP is the rollback
source.

Offline checks passed: StructuralMatrix (5,992 checks, 106 non-trial cases),
StepClearance (10 layouts, 57 mm on both 0-8-2 and 0-8-4),
CatalogueContinuity (449), RadioSettings (615), RandomLifecycle (1,566)
and SpawnOwnership (102). StructuralMatrix initially looked for the native
bogie calls inside Little Boy's old wrapper rather than the shared helper.
The fixture correction followed the existing call and retained both axle-pair
assertions. Runtime acceptance awaits James's full structural rerun, including
55 → 56 and the first Fat Fellow body conversion.

## 3 December 2026 • Arrangement 56 drive and long-rigid derail investigation

[B99 integration points, calibration and James's A/B runs](Turbine/B99-drive-and-derail-trials.md). The proposed turbine uses the existing engine torque, boiler-demand and exhaust contracts. The long-rigid experiment weights lateral stress only at B99's accumulation gate and increment. Each has its own off switch. The current game-folder manifest is 3.1.1 and the installed core lacks the turbine type. The earlier 3.2.0.1 trial archive remains available. This investigation changed documentation only. Rebuild is on hold and gameplay acceptance awaits James.

## 4 December 2026: turbine work to dc9e1309 merged; 3.2.0.5 Turbine Trial installed (branch 3.2.x-indev-from-3.1.2; committed and installed; not pushed or published)

- Merged 3.2.x-indev at dc9e1309 (13 turbine commits: chassis supports, pilot toolbox removed, grille, rear frame, saddle, steam manifold and inlets, arrangement 56 steam metering and drive torque, turbine audio, left reservoir and reverse pipe) as 708f05dc.
- One conflict, in ThreeCylinderFrontSteps: kept the 3.1.2 gearChest guard (the 4-6-0 keeps its gear chest) and the turbine's HideToolboxLids split. The 9ceb5d17 pilot lookup fix is kept.
- Turbine audio is generated in code (TurbineAudio.MakeLoop), so the package needs no new asset files.
- trial.mesh re-exported: 28 batches, 278,824 triangles.
- Offline: RadioSettings, Multiplayer, StructuralMatrix, SpawnOwnership and RandomLifecycle pass.
- Built with Stage=3, EnableTurbineTrial=true and Version 3.2.0.5 (0 warnings, 0 errors). Staged in build/release-3.2.0.5-turbine-trial, with a copy at Desktop RearrangedS282-3.2.0.5-TurbineTrial.zip (SHA256 5715F918...).
- Installed with the game closed; the five replaced files match the stage (core DLL 32E3A695...). The 3.2.0.4 files are in build/install-backup-3.2.0.4.
- An in-game structural run is pending, along with driving the turbine (new drive torque and audio) and a visual check.

## 4 December 2026: random spawns take the layout's body change, from 3.1.x 58b43a20 (3.2.0 source, branch 3.2.x-indev-from-3.1.2; committed; not packaged, installed, pushed or published)

Code from 58b43a20 (ConventionalSpawn.cs, BodyLengthTender.SpawnReadiness) applied without conflicts. The release-copy/3.1.2 documents were not taken.

Checked: Stage=3 builds with the turbine trial off and on (0 warnings, 0 errors); SpawnOwnership 102, RandomLifecycle 1566, Multiplayer, StructuralMatrix 5992 and BodyLength 70038 pass.

SpawnOwnership first failed to compile against the new code. Its stubs now include the new members, with no layout needing a body change, so the body spawn path is not tested. The 3.1.x fixture has the same stubs as before the change and its build folder has no result file, so 58b43a20's SpawnOwnership pass claim looks wrong.

3.2 note: a random 6-8-6 Turbine now goes through the body conversion in single player. If that is refused or the tender is not ready, the stock-body fallback is refused for the turbine, although the preceding warning says the running gear will be applied.

Not checked: nothing drives the spawn coroutine; untested in game.

## 4 December 2026: 7c9d7da3 turbine bogie hardware merged; 3.2.0.4 Turbine Trial installed (branch 3.2.x-indev-from-3.1.2; committed and installed; not pushed or published)

- Merged 3.2.x-indev at 7c9d7da3 (Seat turbine bogie hardware and clean up chassis pipework) as f6d5abfd, with no conflicts. The 9ceb5d17 pilot lookup fix is kept; 3.2.x-indev itself still lacks it.
- trial.mesh re-exported with Turbine/export_trial.py: 26 batches, 219,110 triangles.
- Built with Stage=3, EnableTurbineTrial=true and Version 3.2.0.4 (0 warnings, 0 errors). Staged in build/release-3.2.0.4-turbine-trial, with a copy at Desktop RearrangedS282-3.2.0.4-TurbineTrial.zip (SHA256 96F90545...).
- Installed with the game closed: Info.json, both DLLs (core A1984BD3...), TURBINE-TRIAL.txt and trial.mesh; hashes match the stage. The 3.2.0.3 files are in build/install-backup-3.2.0.3.
- No offline test covers the turbine body fit. An in-game structural run and a visual check are pending.

## 4 December 2026: ZCouplers tender conversion compatibility (3.2.0 source; committed; not packaged, installed, pushed or published)

The attached body-length conversion refused any coupling joint with a free linear axis. It now requires limited or locked movement only on the joint axis nearest the coupling direction; the bogies on the rails hold the tender sideways and vertically. A refusal logs each coupling joint's settings (motions, axes, anchors, limit, bodies) and repeats them in the error.

Anchor moving is unchanged: James expects ZCouplers' joint, anchored at the couplers like the game's, to work with it.

Checked: build with Stage=3 and EnableTurbineTrial=true (0 warnings, 0 errors); Validate.BodyRecipes.ps1 -TenderOnly passed 5140 checks, including a new case with the two cross axes free. The fixture's local inputs were copied into this worktree's ignored build folder from the main checkout.

Not checked: ZCouplers is not installed here, so its actual joint and an in-game conversion with it are untested.

## 3 December 2026: James's 3.2.0.3 Turbine Trial structural run passed (evidence committed; installed build unchanged; not pushed or published)

Reports are in evidence/runtime-runs/3.2.0.3-turbine-trial: the report written 23:10 and the Player.log written 23:18, with the Steam ID redacted. Subject L-033, control L-060.

- 106/106 running-gear cases and 154/154 body cases passed; final stock restored.
- Turbine cases 55 -> 56, 56 -> 10, 10 -> 56 and 56 -> 55 passed. This covers the 3.2.0.2 pilot lookup failure.
- The 6 generator-on changes were stable.
- No exceptions from the mod. The logged exceptions all follow the quit request, while unloading, with no mod stack frames.
- Not verified: motion and clearance (motionVerified and clearanceVerified are false). Check them while driving.

## 3 December 2026: turbine pilot lookup fixed; 3.2.0.3 Turbine Trial installed (branch 3.2.x-indev-from-3.1.2; committed and installed; not pushed or published)

James's structural run on the installed 3.2.0.2 failed its last body case, 55 -> 56 (2-8-8-2 Simple Simon to 6-8-6 Turbine). All 106 running-gear cases and the 94 body conversions before it passed; the suite stopped there, so 56 -> 10, 10 -> 56, 56 -> 55, 55 -> 54 and the generator-on conversions did not run.
- Error: `Missing turbine pilot fitting: s282a_pilot_frame` in BodyLengthPresentation.Begin. The conversion refused and restored stock; a retry from stock failed the same way, so the turbine could not be selected at all in 3.2.0.2.
- Cause (from 646f414f): the lookup used `root.Find(name)`, one level only. At LOD0 the native split body nests the frame as `s282a_pilot/s282a_pilot_frame` (native inspect dump in build/offline-validation/easy-rider/native-final). LOD1's `s282a_pilot`, the reservoir and the stack sit directly under the split body.
- Fix: search the split body by name, as the body spans already do. 3.2.0.1 never had this code, so its pass did not cover it.

Built with Stage=3, EnableTurbineTrial=true and Version 3.2.0.3 (0 warnings, 0 errors), staged in build/release-3.2.0.3-turbine-trial from the 3.2.0.2 stage, with a copy at Desktop RearrangedS282-3.2.0.3-TurbineTrial.zip (SHA256 A0965A3B...). trial.mesh is unchanged from 3.2.0.2.
Installed with the game closed: Info.json, both DLLs (core 1F5F4A25...) and TURBINE-TRIAL.txt replaced; hashes match the stage. The 3.2.0.2 files are in build/install-backup-3.2.0.2.

Not checked offline: the body recipe fixture needs the native player bootstrap. In-game acceptance (a full structural run including the turbine cases) is pending.

## 3 December 2026: 3.1.2 work brought into 3.2; 3.2.0.2 Turbine Trial staged (branch 3.2.x-indev-from-3.1.2; not installed, pushed or published)

Branch `3.2.x-indev-from-3.1.2` lives in worktree `B:\GitHub repo\rearranged-s282-3.2-from-3.1.2`. It was cut from 3.2.x-indev cb971987, kept apart because a turbine session was committing in the main checkout.

Cherry-picked from 3.X.X-dev, all 16 commits after af88ce7c (which was already here):
- the 3.1.1 4-0-4 powered tender;
- the 3.1.1 and 3.1.2 release documents;
- every 3.1.2 checkpoint: 0-x-x fronts, brake release handle, 4-6-0 steps, cylinders and axle, rolled tanks, singles' valve gear and 4-2-2 bogie, 4-4-4-4 trailing bogie frame, and long-rigid derail weighting.

Conflicts:
- PowerTenderPolicy keeps the 4-0-4 and excludes the turbine.
- Handover entries are both kept.
- The 3.1.2 version change is dropped; the source identity stays 3.2.0.

Radio settings fixture fixed: it now expects both structural buttons. It had failed to compile since the articulated-only button.

3.2.x-indev (76095e4b, turbine hood, ashpan and services) is merged in.

Validation at the merge 1e4ab209: StructuralMatrix, CurveDrag, RadioSettings, Multiplayer, RandomLifecycle, CatalogueContinuity, StructuralReadiness, CompactTriplex, ThreeCylinder, SteamPipes, SteamDuctMeshes, PipeClearance, DuctPresentation and ArticulatedPipework all pass. The articulated fit lab is identical to before the merge.

Staged 3.2.0.2 Turbine Trial in build/release-3.2.0.2-turbine-trial (local), with a copy on the Desktop:
- Built with Stage=3, EnableTurbineTrial=true and Version 3.2.0.2.
- trial.mesh was re-exported with Turbine/export_trial.py: 26 batches, 192,600 triangles.
- Packed on the 3.2.0.1 ZIP layout, 43 files. ZIP SHA256 8FE4C622…; CHECKSUMS.txt has the rest.

Not installed. The game currently holds 3.1.2 from the 3.1.x session.

To do: fast-forward 3.2.x-indev to this branch once the turbine session is idle. Its uncommitted CURRENT_HANDOVER.md edit will need merging.

## 3 December 2026: compound HP exhaust arms clear of the native pedestal frame (3.2.0 source; committed; built and installed as 3.2.0.1 trial; not pushed or published)

James asked to fix the rear pipes clipping the main frames.

What the pipes hit: the stock axle-pedestal structure between the bar frames, at |x| .168..45 and z2.48..8.72. It is part of s282a_body, so it stays on the boiler in every articulated layout; this was confirmed in the runtime LOD0 dump in build/body-contact-3.0.5. Body-length layouts stretch it. It is not the LMS frame_left/right that the articulated code splits at the pin.

Below its top rail (y1.53) it is open between the stock pedestal pairs:
- openings z3.65-4.30, 5.20-5.85 and 6.75-7.55;
- axle slots 3.090-3.307, 4.645-4.863, 6.191-6.408 and 7.898-8.115.

On the six compounds (37, 41, 42, 43, 46, 52) the HP exhaust arms ran diagonally through the solid legs.

Fix in `ArticulatedSteamRoute.AddReceiver` and `PedestalCrossing`:
- The arms turn in square through the nearest opening into a cross "rear saddle" boss on the centreline. The receiver root runs forward from there.
- Openings are mapped through the body layout's MapZ, passed via `Articulation.MapZ` and `Input.MapZ`; identity on the stock body.
- The crossing stays behind the front engine's gear (pin + 0.75 m). The 2-10-10-2 therefore uses the axle slot at z3.21, about 1 cm clear each side, and its receiver ball is now 0.91 m ahead of the pin instead of 1.15 m.

Fit lab: no rear-pipe contact with the main frames at any pose. No new contact of any kind. Also gone: the 2-10-10-2's body pipes against the front Suspension4 at +/-6 deg, and its receiver against CrossheadSupportR at -6.

Still open:
- the compound receiver barrel against the pedestal frame at +/-3 deg near z8.1-8.4 on 41 and 46;
- Little Boy's front castings at z8.4.

Validators pass: SteamPipes, SteamDuctMeshes, StructuralMatrix, StructuralReadiness, PipeClearance, DuctPresentation, ThreeCylinder.

## 3 December 2026: James's 3.2.0.1 Turbine Trial runs reviewed (reports committed; installed build unchanged; not pushed or published)

Installed at 3 Dec ~00:15 from James's Desktop ZIP RearrangedS282-3.2.0.1-TurbineTrial.zip (SHA256 DA2ED250…):
- Core RearrangedS282.dll 528E3B90…, bridge 4726BA4F…, Info.json 3.2.0.1, plus TURBINE-TRIAL.txt and assets/Turbine/trial.mesh.
- Checked first against HEAD 6de5f11f, rebuilt with Stage=3, EnableTurbineTrial=true and Version/InformationalVersion 3.2.0.1. The DLLs are the same size and differ only in 72 bytes each: PE timestamp, module ID and debug-ID fields.
- Only those five files were copied. Settings.xml and the other installed files were kept.
- The replaced 3.1.1 files are in build/install-backup-3.1.1 (local).

Reports are committed in evidence/runtime-runs/3.2.0.1-turbine-trial. The Player.log copy there has James's Steam ID redacted. Unredacted originals are in build/release-3.2.0.1-turbine-trial/runs (local).

Full test (00:36, subject L-033, control L-060): passed.
- 105/105 running-gear cases (layouts 0-55); all restored.
- 154 body changes passed, plus the final stock restore and 6 dynamo-on changes.
- The 6-8-6 Turbine (id 56) is not in the running-gear matrix. It was exercised in the body suite: 55->56, 56->10, 10->56, 56->55, all passing mechanically, with roll at most 0.07 deg.
- All 14 articulated routes reported:
  - span gap about 1e-6;
  - glands engaged 49-95 mm;
  - rocker margin about 0.21;
  - only the known rocker-reach and receiver-ball notes.

Articulated-only test (00:39): passed with 38 body changes and 4 dynamo-on changes. Body mode was already on, so it ran the body suite only.

Player.log:
- No RearrangedS282 exceptions.
- The frame-box opening applied 113 times with no "not found" warnings, at the offline cut values.
- Both the articulated and three-cylinder cuts report 1 body LOD. LOD1 keeps the uncut box at distance; this is a known shared limitation.
- Other exceptions come from SkinManagerMod (paint on LOD change), DoubleTrack (settings save at exit) and the Bolt shutdown.

Not tested: turbine driving, load, slip and curves, which are manual tests per TURBINE-TRIAL.txt.

## 2 December 2026: frame-box opening re-check (fix committed; 3.2.0 built and staged, not installed)

The re-check found a real gap in 3eed920a. The cut leaves an end face across the box at the cut line. On the compounds and Mallets, static body and rear pipes inside the box (rear saddle and receiver feed) ran back through that face. The fit lab had not modelled the face.

Fix:
- Any pipe inside the box now sets the cut, not only front-engine pipes.
- Only front-engine pipes get the plates' swing allowance.
- The lab models the end face.

Openings now:
- 2-6-6-2 z4.11; 0-8-8-0 z3.23; 2-6-8-0 z4.16; Erie z3.98; 2-6-6-0 z3.85; 2-10-10-2 z2.99; 0-6-6-0 z4.10.
- Simple layouts and triplexes unchanged at about z9.2-9.4. Little Boy z8.16.

No layout has box, plate or end-face contact at 0 or +/-3 deg. The main-frame contacts listed below are unchanged.

## 2 December 2026: articulated frame-box opening (3.2.0 source; committed only; not built for install, installed, pushed or published)

James's in-game look showed steam pipes passing through the long native frame box under the boiler. James chose option 1: open the box.

The front saddle arms ran through the box's walls (s282a_body island, x +/-.517 with inner walls at |x| .219). On curves the exhaust slip and receiver barrels did too. The fit lab had treated these walls as an "intended straddle", which was wrong.

`ArticulatedSteamRoute.FrameBoxOpening(design)` reuses the three-cylinder cut (`ThreeCylinderBodyCut`, which now accepts several plate spans):
- The box opens from 0.10 m behind the first front-engine or moving pipe inside it.
- Thin outer boiler support plates (x .492..517) are kept from the cut to z9.88. They stop wherever a front pipe could cross them, allowing for its sweep at 3 deg about the front pin.
- `WheelRearranger.OpenFrameBoxForSteam` applies the cut after the articulated pipework and restores it in `SuspendSteamConnections`.
- Opening per layout:
  - Simple layouts open from about z9.2-9.4 and the triplexes from z9.4. Most have no plate ahead of the saddle; the 2-4-4-2 and Little Boy keep one.
  - Compounds open from z3.5-5.0, because of the receiver barrel at the centreline. Their plates run to z~9.45.

The fit lab now models the cut box and plates per case. Contacts with the remaining native frames are no longer exempt.

Results:
- No layout has box or plate contact at 0 or +/-3 deg.
- At +/-6 deg the saddle and receiver sleeves touch the plates. The air-pump pipe touch is unchanged.
- Still present and not addressed:
  - Rear static pipes cross the native main frames (x .35) on 37, 41, 42, 43, 46 and 52.
  - The compound receiver barrel crosses them at +/-3 deg on 41 and 46.
  - Little Boy's front castings cross them at z8.4.

Validators: ThreeCylinder, SteamPipes, SteamDuctMeshes, StructuralMatrix, StructuralReadiness, PipeClearance and DuctPresentation pass. BodyTransitionChecks still fails to compile its harness (missing CaptureDynamo/MultiplayerSync stubs), as it did before this change. Core build: 0 warnings, 0 errors.

Not checked in game:
- how the opened frames look;
- whether a later body-length presentation replaces the cut mesh (the cut then stays off until the pipework is reapplied).

Note: the 3.1.0 release session installed a 3.1.1 test build over the 3.2.0 install. Reinstall 3.2.0 before testing this branch.

## 2 December 2026: 3.1.1 air-pump fix carried into 3.2.x-indev (version stays 3.2.0)

James asked for af88ce7c (the 3.1.1 2-12-x air-pump move) on this branch, followed by a new build and install. The code, fixture and handover note were cherry-picked. The 3.1.1 version identity was dropped: Info.json and both projects remain at 3.2.0. The original 3.1.1 entry follows below.

## 2 December 2026: James's 3.2.0 structural runs reviewed (source fixes committed; installed build unchanged; not pushed or published)

James ran the full test and then the articulated-only test on the installed 3.2.0 build (core FBB2A774…). The reports and Player.log are copied to build/release-3.2.0-indev/runs.

Full test, 20:28, subject L-021 with control L-070: passed.
- 105/105 running-gear cases.
- 152 body changes, plus the Erie return sequence.
- Generator-on conversions stable.
- Final stock, attitude and mechanical state restored.

All 14 articulated layouts reported the new route:
- span-length error ≈ 1e-6 m;
- every gland engaged by 49–95 mm;
- rocker margin ≈ 0.20 m;
- no colliders.

Yaw stays at ~0°, as expected for a stationary test.

Articulated-only test, 20:31: passed, 38 body changes. The subject already had body/mass mode on after the full run, so Begin chose its existing body-only suite. To run the articulated running-gear matrix, start this button from a stock subject (body mode off).

Player.log has no RearrangedS282 exceptions, and all articulated layouts logged their routes. The exceptions present come from other mods or game shutdown (DoubleTrack OnSaveGUI, GlobalShopController.OnDestroy, AITraffic despawn).

Fixes from the review:
- **"Tight" note.** The note on 31/32 was a float-equality false alarm (1 mm tolerance added).
- **Report wording.** The articulated-only report's bodySequence text now describes the articulated sequence.
- **Lab input pinned.** Validate.ArticulatedPipework now defaults to the 3.1.0 capture at build/release-3.1.0/runs/stage2-runtime-checks-20261201-1526.json. A 3.2.0 run records the new route's sockets, which made the lab seat casings wrongly (it showed false detachments and casings on the centreline).

On the pinned capture: 14 layouts, 350 checks, 0 findings within ±3°.

A parallel 3.1.0 release session reported that it briefly edited ThreeCylinderBodyCut.cs, WheelRearranger.ThreeCylinder.cs and WheelRearranger.cs in this checkout (21:12–21:14) and restored them; all three match HEAD. It also ran Validate.ThreeCylinder here between 20:50 and 21:10. The installed build predates that window.

## 2 December 2026: articulated pipework clipping pass and articulated-only structural test (3.2.0 source; committed; rebuilt and reinstalled for James's full test; not pushed or published)

James: fix all clipping if possible; add a structural test that runs as normal but only for the articulated layouts; rebuild and reinstall 3.2.0 (he will run the full test).

Fit lab: every articulated layout is clear at rest and through ±3° of synthetic yaw, apart from the intended frame-plate straddles. Details are in ARTICULATED_PIPEWORK_3_2_0.md, "As built":
- exhaust ball sunk into the saddle;
- receiver gland behind the saddle shoulders;
- Little Boy saddle at its chests;
- 2-10-10-2 HP fork rerouted and chest-top drop feeds replacing its original rear casting.

At ±6° the swinging front end still reaches the air-pump pipe, as the native front cylinders would.

New button: articulated-only structural test (`Stage2RuntimeChecks.BeginArticulatedOnly`; the full button calls `BeginFull`, and `Begin()` itself is unchanged). The report goes to `stage2-runtime-checks-articulated.json`. The full test button and its report are unchanged.

Validation:
- Passing: Validate.ArticulatedPipework (14 layouts, 350 checks), StructuralMatrix, StructuralReadiness (its stub header gains the two new members), SteamDuctMeshes, SteamPipes, DuctPresentation and PipeClearance. Stage 3 core and the multiplayer bridge build with 0 warnings.
- Not passing: BodyTransitionChecks. It was already failing before this work: its fixture lacks CaptureDynamo/CompareDynamo and several MultiplayerSync/S282Target members. I only added stubs for the new members.
- Validate.DynamoJoint needs a -ProductionCore argument and was not run.

Reinstalled with the game closed: RearrangedS282.dll FBB2A774…9BBB, RearrangedS282.Multiplayer.dll D67009E8…0332, Info.json 3.2.0. The 3.1.0 originals are still in build/install-backup-3.1.0.

## 2 December 2026: articulated steam pipework rework (3.2.0 source; committed; built and installed for James's test; not pushed or published)

James: implement the articulated steam pipework design doc (low feeds, link and rocker crossings, centreline receiver, exhaust slip) so it looks good, articulates and doesn't clip.

See ARTICULATED_PIPEWORK_3_2_0.md, "As built":
- Geometry: `ArticulatedSteamRoute.cs`.
- Posing: `SteamPipePresentation` articulated branch.
- Lab: Validate.ArticulatedPipework.ps1.

All 14 articulated layouts pass the fit lab (350 checks). Little Boy bracket fixed. On the 2-10-10-2 the HP fork is rerouted clear of the firebox brackets and front springs; its original 3.1.0 rear manifolds still touch the injector pipes. On curves the swinging engines still cross native frame faces. Installed as a 3.2.0 test build over 3.1.0, with the game closed. Only RearrangedS282.dll (SHA256 940DA8B0…AA25A), RearrangedS282.Multiplayer.dll (3EC8F163…48198) and Info.json (3.2.0) were replaced. The previous three files are backed up in build/install-backup-3.1.0 (local, not committed). In game, check 55 and 42 first: straight track and both bends, broadside and low front-quarter views.

## 3 December 2026: 3.1.2 release package (committed on 3.X.X-dev; built, installed and packaged locally; not pushed, tagged, uploaded or published)

James asked for the remaining 3.1.2 fixes, then: "build as 3.1.2, install for me, make sure docs are clean and package the clean nexus release for me to see".

The 3.1.2 changes, all on 3.X.X-dev in the rearranged-s282-3.1.x worktree since the 3.1.1 documents (a614ba46):

- f73f5ddb: forward fronts on layouts without a leading truck. Conventional 0-x-x: cylinders 0.50 m forward, drivers 0.25 m forward. Articulated 0-8-8-0, 0-6-6-0 and 0-2-2-2-0: every engine 0.25 m forward. All of them get the forward steps and longer running board, and lose the front grab rails. The 0-8-x leave ThreeCylinderPolicy, which now offers 14 layouts. The pilot platform may clip the steps ("clip for now").
- 8c02416a: the brake cylinder release handle follows the right-hand guide front end (MoveJointed).
- f450788b, then 80b3f5f3: 4-6-0 rear lead axle to z8.455. The 4-6-0 now really gets ApplyNativeCylinders: since 23 Nov the DriverLayout guard had skipped it. It keeps its native steps.
- 8035a396: the raised air tanks are rolled 90 degrees (ReservoirRoll) on the high-speed 2-8-x and the singles.
- 90a61ed0 and bd546d96: the 4-2-2 bogie supports are centred, and its front axle sits under the authored box at z10.20.
- e635d1cc and bd546d96: the singles' valve gear is refitted (radius rod 1.14, lever 0.90 below its pin, union arm y0.97).
- 84e55679: the 4-4-4-4 can take the two-axle trailing bogie frame.
- 03539a4c: long-rigid derailment.
  - A transpiler on TrainStress.FixedUpdate replaces its two `ldarg.0; ldfld stress` reads, the start gate and the buildup increment. The IL was checked against the installed Assembly-CSharp. Any other IL shape leaves the method native.
  - The replacement weights only the lateral component, by ((v+d)/v)^2.
  - d is 5, 10 or 25 km/h for a longest rigid group of 5, 6 or 7+ axles. It ramps in by curvature, from none at R1000 to full at R300 and tighter.
  - It follows the curveDrag option and applies on the simulation authority only.
  - The rigid wheelbase is measured and logged. CurveDragReport has rigidAxles, rigidWheelbaseM, derailDeltaKmh and derailLateralWeight.
  - These are James's A/B targets and are not game-tested.
- 53887127: radio fixture stub.
- 014169b2: version 3.1.2 (Info.json, core, bridge) and the release-copy/3.1.2 documents.

Release build:

- Built from 014169b2 with 0 warnings and 0 errors (build/release-3.1.2-nexus).
- Core 0530651A924CCD78BAC29FCD9B28FC70061C8E00DD937B26CBFDB370ED342DCB, bridge E0ABCA0364BDAC880ADFF572384D6A8509838B702F88CE6B8EC06E83F400E664.
- Package: release/3.1.2/nexus-20261203/Rearranged S282 B99 Fork 3.1.2.zip, ZIP SHA256 780DDB88015336F706EB57A23351933821BF142FFE5A0C5A7D9BDD7D55C95149.
  - 41 files: seeded from the tested 3.1.1 package, with docs/3.1.2 and README-3.1.2.txt.
  - Next to the ZIP: build-receipt.json, CHECKSUMS.txt and the plain-text documents, including NEXUS_RELEASE_COPY.

Installed: the 41 package files were copied into the game's Mods\RearrangedS282 and hash-checked.

- Settings.xml is kept.
- The full previous folder (core A92574FC, bd546d96) is in build/release-3.1.2-nexus/backup-installed-pre-3.1.2.
- Receipt: install-receipt.json.

Validation at 014169b2: StructuralMatrix 5,992, CurveDrag 228, RadioSettings 610, Multiplayer, RandomLifecycle and CatalogueContinuity pass. MultiplayerPackage still points at the old 2.0.9.8 ZIP by default.

Gaps:

- In-game coverage: James's structural test and visual checks reached bd546d96 only. The 4-6-0 native cylinders, the 4-4-4-4 bogie frame and the derail margins still need in-game runs: the selected curve and diverging turnout, against stock, articulated and tangent controls.
- Multiplayer is untested with these changes.

## 2 December 2026: 3.1.1 — powered tender on the 4-0-4 (committed on 3.X.X-dev in the rearranged-s282-3.1.x worktree; not built, installed, pushed or published)

James asked for a read-only feasibility report, then to do it on 3.1.x.

- PoweredTenderPolicy: ID 33 (4-0-4 "Drivers not found") is no longer excluded. The exclusion was a scope choice from 1.23.0, not a technical limit. The tender engine is the articulated middle engine in TenderMode on the locomotive's own boiler and controls. Its pull goes straight to the tender bogies (ApplyTenderForce), bypassing the 4-0-4's disabled DrivingForce. Its crank speed comes from TractionPortsFeeder (speedMsToWheelRpmConst, from car speed), which keeps running without powered axles.
- B99PhysicsState: while the locomotive has no powered axles, the native main engine's crankRpm reference is leased to a port held at zero (the same pattern as IndependentDrive) and restored with traction. Before this, the driverless 4-0-4's main engine took steam and chuffed for nothing. It applies to the 4-0-4 with or without the tender, and the middle/tender engine keeps its own reference.
- Fixtures updated for the intended change: quartering (one pair on the 4-0-4 with a tender), structural matrix (106 cases, 50 powered), catalogue continuity (ID 33 alone gains eligibility) and random lifecycle. These pass: RadioSettings 610, Multiplayer 225, Quartering 2084, StructuralMatrix 5991, CatalogueContinuity 449, RandomLifecycle 1566 and ThreeCylinder.
- Pre-existing failures unrelated to this change:
  - Stage2: old-compiler `nameof` error.
  - Preliminary physics (both scripts): retired.
  - ArticulatedIntegration and TriplexTenderIntegration: their old runtime-trial build folders are missing.
  - RestoredFeatures: tool-version message.

Unverified until the game: that a zero crank speed really stops the native main engine taking steam and chuffing; the tender's pull, slip and endurance as the only drive; and the cylinder calibration baseline on a zero-driver host. ARRANGEMENTS/CHANGELOG are not yet updated for 3.1.1.

## 2 December 2026: 3.1.1 — air pump clear of the 2-12-x three-cylinder gear (committed on 3.X.X-dev in the rearranged-s282-3.1.x worktree; built and installed for James to test; not pushed or published)

James reported a bug in the 3.1.0 release: on the 2-12-x three-cylinder conversions the air compressor clips. Everything else looked good. He asked for the repair as 3.1.1.

Cause: the 2-12-x scales the whole front end by .84, so the conjugated gear runs low and narrow: lever plane y1.132, swept levers z9.898..10.292. Those levers pass straight through the native air pump (s282a_air_pump, car x-.85..-.30, y1.02..1.96, z9.89..10.46, from NativeMassMetrics). On every other three-cylinder layout the levers are at y1.347 or above and further forward, and James saw no clipping there.

Fix:
- `ThreeCylinderBodyCut.AirPumpClearOfLevers` gives the move: forward until the pump's rear is 40 mm ahead of the 2:1 lever's front, then up 10 mm clear of the pilot plate (top y1.039 from z10.70) where the pump then stands over it.
- `WheelRearranger.CutFrameBox` applies it on the 2-12-0 and 2-12-2 only (UsesTwelveSmallCylinderAdvance). It measures the pump's mesh bounds at runtime in the car frame, moves the pump and its inlet pipe, and stretches the outlet pipe forward with its rear end, at the air tank, held. The compressor valve and label follow through the existing inlet-pipe offset in UpdateExternalControlPositions (MoveJointed).
- RestoreFrontBoilerSupport undoes the move, but only where the part still holds the applied pose.
- Fixture (ValveGearChecks): on the 2-12-x the pump moves 452 mm forward and 30 mm up, to z10.340..10.912 and y1.049..1.985. That puts its rear 48 mm ahead of the swept levers and fulcrum boss, behind the buffer beam, on the plate and under the running board. Validate.ThreeCylinder: 128,036 checks and quartering 166 pass.

Not verified offline:
- the pump's real mesh against the moved left front step's corner (bounding boxes overlap by 14 mm in x at z10.85..10.91);
- the stretched outlet pipe's route under the levers.

James's in-game look is the acceptance.

Version identity is 3.1.1 (Info.json and both projects). The work is on 3.X.X-dev in its own worktree (B:\GitHub repo\rearranged-s282-3.1.x), because the main checkout is on 3.2.x-indev, where another session is working.

## 2 December 2026: 3.1.0 release documents (committed; release package built locally; not uploaded, pushed or published)

James: after a good run and a passing structural test on the installed compressor-joint build (core 10998658, from 4511ed69), make a clean 3.1.0 Nexus UMM release with updated documents and the Info.json HomePage that DVModManager uses.

DVModManager's wiki (Repository-Updates, Info-json-Reference) has two update routes:
- GitHub: `Repository` points to a repository.json.
- Nexus: `HomePage` matches `nexusmods.com/derailvalley/mods/<id>`, and `Version` must parse as System.Version.

Info.json already has `HomePage` https://www.nexusmods.com/derailvalley/mods/1777 (245c7dc6) and `Version` 3.1.0, so it needs no change. The Nexus route works only if both the mod version and the file version on Nexus are set to 3.1.0 at upload; NEXUS_RELEASE_COPY.txt carries that note. The GitHub route is not used, because it would mean publishing a GitHub release.

Structural evidence for the release: the 13:27 run (L-021, 105 cases, 152 body changes) passed. Every three-cylinder layout (17) and every trailing bogie frame (9) was enabled, and the dynamo-on suite was stable. It was stationary only; multiplayer was not tested with these options.

release-copy/3.1.0 has the player documents: README, CHANGELOG, UMM_OPTIONS, ARRANGEMENTS (56 layouts, with a 3 marker on the 17 three-cylinder layouts), CREDITS, THIRD_PARTY_NOTICES, COMMITS_SINCE_3.0.3 and NEXUS_RELEASE_COPY. The CHANGELOG lists the Simple Simon, three-cylinder coverage and details, the bogie frame, the dynamo and compressor fixes, and the 2-2-2/4-2-2 grab rails.

The package is seeded from the 3.0.3 ZIP in the same way as 3.0.3. It replaces docs/3.0.3 and README-3.0.3.txt with the 3.1.0 set and uses binaries built from this commit: build/release-3.1.0, release/3.1.0/nexus-20261202.

## 2 December 2026: air compressor valve moved with its joint, as the dynamo (3.1.0 source; committed; not built for release, installed, pushed or published)

James: apply the dynamo fix to the other body-mounted control, the air compressor wheel, which he may have seen flicker a few times in the last structural run. `WheelRearranger.UpdateExternalControlPositions` moved the external `Interactables/C_BrakeCompressor` (and the lubricator pivot) with the air pump/lubricator by writing their transforms alone, on every arrangement change. A joint to a body outside the control keeps its old connected anchor and pulls it back. `BodyLengthCab` already moves the C_Dynamo correctly.

`JointAnchorRestoration.MoveJointed` now does the same for these controls. The connected anchors of joints to outside bodies (or the world) take the displacement, each written at rest (TurnToRest). The root and its rigidbodies then move together. Labels and gauges still move by transform. When joints were moved, a log line reports the count.

Validate.DynamoJoint (native PhysX) passes; GameSequenceProbe adds `controlMoves`, three moves on the jointed rotary, off and on:
- old transform-only move: the joint pulled it back to its start, 20 mm off target;
- MoveJointed: 0.0003 mm off, 0.00 deg drift.

The original dynamo variants are unchanged: production 0.00 deg, unwrapped 90 deg on. Not observed in game whether C_BrakeCompressor actually carries a joint: the "External controls: ... joint anchor(s)" log line will say. Builds with 0 warnings.

## 2 December 2026: three-cylinder option on the 2-10-x and 2-12-x; settings label no longer says test (3.1.0 source; committed; not built for release, installed, pushed or published)

James: expand coverage to the arrangements discussed (2-6-x, 2-8-x, 2-10-x, 2-12-x) and exclude the incompatible ones, and drop "(test)" from the UMM text. `ThreeCylinderPolicy` now also offers the 2-10-0/2-10-2/2-10-4 and 2-12-0/2-12-2; the 0-8-x and 4-8-x stay (James, earlier the same day). Both new families were already in the fixture's layouts:
- 2-10-x: native drive and cylinders.
- 2-12-x: drive .84 at z+1.1, cylinders +.10, casing front derived; no fulcrum pedestal; gear not moved; spindle drop 36 mm.

Their casing remodel (full-casing path for the 12-coupled), 120-degree phasing (per drive Animator), frame cut, steps and bay are generic. The UMM foldout reads "Three cylinders — arrangement options"; log lines still say "Three-cylinder test".

Excluded as incompatible: the 2-6-0 and 2-6-2. They keep only axles 2..4 of the native drive, scaled 1.11 about .7 m forward; the outside cylinders stay at stock and are not remodelled (ApplyCylinderCasings returns early). An inside cylinder following the drive would stand ahead of the buffer beam. One at the stock position driving the leading coupled axle (car z about 7.7) would need about a .48 m rod. Driving the middle axle (as a Gresley K3) needs about a 2.4 m rod and per-layout inside geometry, which is not built.

Validate.ThreeCylinder: 128,032 checks; builds with 0 warnings. Not checked in game on the new layouts.

## 2 December 2026: inside cylinder lighting follows the car's reflection probe (3.1.0 source; committed; not built for release, installed, pushed or published)

James (video): the inside cylinder and bay responded to time-of-day changes seconds late, staying dark into midday and slowly fading back at night. Every car renderer gets a `probeAnchor` from the game's `NonAABBReflectionProbeSampler` (DV.ReflectionProbes: an "anchor override" that follows the car's current reflection-probe area, set once at Awake). `ThreeCylinderInsideMotion` makes its parts later and copied only the probe usage, so they sampled the reflection probes at their own bounds. `ShowMesh` now shares the native source renderer's anchor (rod or casing). StirlingMotion, DriveRetarget proxies, WheelRearranger.DriverLayouts and ReverserLink copy the usage without the anchor in the same way; they are not changed here. Builds with 0 warnings. Not checked in game.

## 2 December 2026: no front grab rails on the 2-2-2 and 4-2-2 (3.1.0 source; committed; built and installed with the next 3.1.0 package)

James: hide the front vertical grab rails on the 2-2-2 Super Single and 4-2-2 Stirling Single. `StirlingPresentation` hides the `s282a_handrail_f` split renderers on both LODs, where it used to narrow them. It is restored with the rest of the presentation. `StirlingContactGeometry.Refine` drops the matching contact islands (both verticals and the cross bar) through the same measured classification the three-cylinder front uses (`ThreeCylinderFrontSteps.Classify` == Rail, car-frame bounds before narrowing). Builds with 0 warnings. There is no offline Stirling fixture, so this is not checked in game.

## 2 December 2026: inside spindle on the cylinder's axis; high-speed gear moved forward (3.1.0 source; committed; not built for release, installed, pushed or published)

James: on the three high-speed conversions the inside spindle was too steep (33 deg against the cylinder's 8.1) and too short. Move the conjugated gear forward and lengthen the rods back to the cylinders. The inside spindle must always lie at the cylinder's angle, with its length normalised across conversions.

- `ThreeCylinderValveGear.GearAdvance` moves the whole gear (both lever planes, fulcrum bracket, link, pins, knuckle) forward of the outside casings. It stops where the universal joint's cross pin is `InsideSpindleReach` (.477 m) from the inside cover centre along the axis, which is the stock drive's existing length, so the advance is zero there. The result is 202 mm on the high-speed 2-8-x and 0 elsewhere; the 2-12-x is clamped at 0 (.517 m).
- The outside spindle extensions lengthen by the advance; their glands stay on the casings.
- `SpindleDrop` hangs the cross pin below the lever on a drop arm in the knuckle (`UJointKnuckle(r, drop)`), onto the cylinder's axis line: 65 mm on the native drive, 106 mm on the high-speed 2-8-x, 36 mm on the 2-12-x. The spindle is on the axis at mid travel and within 1.8 deg of it over the stroke; the swivel gland follows that.
- `WheelRearranger` uses the same advance for the front-step clearance and the plate stop.
- ValveGearChecks, every layout:
  - spindle on the axis at mid travel, within 3 deg over the stroke;
  - stock length wherever the gear moves;
  - advance only on the high-speed layouts;
  - knuckle drop within limits;
  - levers clear of the buffer beam's rear face (z11.354): the high-speed bosses reach z11.33, 57 cm above the beam's top. Only the beam is ahead at that height on a three-cylinder conversion (steps, rails and gear chest moved or hidden); the old 11.13 pilot cross-member limit was conservative.
- Validate.ThreeCylinder: 128,032 checks; builds with 0 warnings. Not checked in game.

## 2 December 2026: inside cylinder bay detail (3.1.0 source; committed; built, packaged and installed as 3.1.0 - see below; not pushed or published)

James: fill the open bay around the inside cylinder. `ThreeCylinderParts.Bay` is pure and works in the car frame from each layout's cylinder placement. `ThreeCylinderInsideMotion.BuildBay` shows its two meshes.

Frame finish: new `Finish.Frame`, the native frame box's strip on the body material (u .590-.854, v .776-.790; the casing renderer's material, as the boiler support plates use).
- Two gussets behind the rear cover flange, from the flange (inner x .20) out to the side plates (inner x .492) and up to y1.35 on the stock drive.
- A bottom plate running forward from inside the cut frame box (top y.850, 2 mm under the box bottom to avoid z-fighting) to the gussets.
- A crossmember (100 x 140 mm, scaled) just under the front of the barrel, with two brackets up to it. It narrows to x+-.38 where it would reach the native air pump (z9.91 onward: high-speed Mikado, 0-8-x).

Rod finish:
- Drain cocks now have jets angled 45 deg forward and down.
- A live steam pipe (front, left) and an exhaust pipe (rear, right, larger) run from the barrel top to the smokebox underside (`SmokeboxUnderside` y1.879, the lowest s282a_body surface over the bay), flanged at both ends and ending 3 cm inside it. A pipe with less than 80 mm to rise is left out.
- Relief valves on the barrel top at each end.
- A lubricator atomiser with an oil pipe from the left side plate.
- The drain cocks' operating rod running back along the frames.

PartsChecks section 8 builds the bay for every fixture layout and checks:
- Both meshes are valid outward solids.
- The gussets span cylinder to plate.
- Both pipes reach the smokebox: 539/591 mm on the stock drive, 157/224 mm on the high-speed Mikado, 760/803 mm on the 2-12-x.
- Track and lead-wheel clearance.
- Air pump clearance.

The Frame patch is checked inside its native island. Validate.ThreeCylinder: 127,997 checks; builds with 0 warnings. Not checked in game: colours, the smokebox underside over the pipes, and whether the side plates are there to meet the gussets on every layout.

## 2 December 2026: no fulcrum pedestal where the lever sits too low (3.1.0 source; committed; not built for release, installed, pushed or published)

James: on the 2-12-x, get rid of the pedestal or shorten it. `ThreeCylinderValveGear.FulcrumBracketTo` drops the pedestal when it would be under 30 mm. A thinner stretcher then fills the gap from the pilot plate (y1.039) to the 2:1 lever's lower fork cheek, so the fork rests on it. On the 2-12-x (lever plane y1.132) that is a 19 mm stretcher. The other layouts are unchanged: 213 mm pedestal on the native drive, 586 mm on the high-speed Mikado. The stretcher's frame feet grow with it. ValveGearChecks checks the stretcher is on the plate for every layout, and on the 2-12-x that the fork cheek rests on it; PartsChecks validates the pedestal-less solid. Validate.ThreeCylinder passes; builds with 0 warnings. Not checked in game (the 2-12-x is not yet offered).

## 2 December 2026: fulcrum pedestal brought back up to the lever (3.1.0 source; committed; not built for release, installed, pushed or published)

James: with the stretcher fixed on the pilot plate, bring the fulcrum pedestal up to meet the bottom of the 2:1 lever's joint again. `ThreeCylinderValveGear.FulcrumRiseTo(leverY, deckY)` sets the bracket's rise (lever plane to stretcher centre) per layout so the stretcher's underside is on the plate (y1.039, through the TrainCar frame) and the pedestal reaches the lower fork cheek; the bracket is again placed at the fulcrum. Pedestal (plate to fork): 213 mm on the native-drive layouts (2-8-x, 2-10-x, 0-8-x, 4-8-x); 586 mm on the high-speed Mikado (lever plane y1.720). The 2-12-x lever plane (y1.132) leaves no room: the minimum pedestal (30 mm, `MinFulcrumRise`) puts the stretcher 3 cm into the plate; reported, not checked, awaiting the normalised gear placement. If the car frame is missing, the bracket falls back to the old .25 m rise. Validate.ThreeCylinder: 127,850 checks; builds with 0 warnings. Not checked in game.

## 2 December 2026: inside spindle angled to the cover centre on a universal joint (3.1.0 source; committed; not built for release, installed, pushed or published)

James: angle the inside valve spindle to meet the centre of the inside cylinder's front face, replace the fork joint at the equal lever's inside end with a universal joint, and make it align on every arrangement the conversion will cover: 2-6-x, 2-8-x, 2-10-x and 2-12-x (not 0-x-x or 4-x-x). The spindle used to run level at the outside valve height into a gland near the top of the cover. Now a knuckle (`ThreeCylinderParts.UJointKnuckle`) rides the lever end's vertical pin; the spindle (`UJointSpindle`) hangs from its horizontal cross pin 4.33 spindle radii behind, and every frame points at the cover's centre boss (`InsideCoverCentre`: front cover joint plus `DomeFront` along the cylinder axis), through a gland seated there that swivels with it. The lever end travels fore-aft, so the angle changes: 2.4 deg of swing on the stock drive, 10.5 deg on the high-speed Mikado, too much for a fixed gland. Spindle length = joint-to-cover at mid travel + .25 m (scaled) inside the cylinder (`ThreeCylinderValveGear.InsideSpindleLength`), so it never leaves the bore; a fixed 1 m tail went 429 mm off the axis on the high-speed Mikado. Joint shapes are sized so they clear at any pitch.

All of this comes from each layout's own drive and casing placement. ValveGearChecks now checks, for every fixture layout: the joint stays ahead of the cover, yoke-to-gland clearance, engagement at full travel, and that the spindle end stays inside the bore and short of the rear cover. It reports pitch and swing. Results:
- Stock 2-8-x, 0-8-x and 4-8-x: 15.7 deg (swing 2.4).
- High-speed Mikado: 32.8 deg (swing 10.5, up to 43 at closest).
- 2-10-x and 2-12-x, added as not-yet-offered layouts from the 3.1.0 structural report:
  - 2-10-x: native drive and cylinders; 15.7 deg.
  - 2-12-x: drive .84 at z+1.1, cylinders +.10; casing front derived, not measured; 12.0 deg. Its lever plane (y1.132) is only 9 cm above the pilot plate, so the seated fulcrum bracket stands above its lever; that needs the normalised gear placement.
- 2-6-x: not added. Its drive is 1.11 about .7 m forward with stock cylinders, so a drive-following inside cover would sit near z11.64, ahead of the buffer beam (z11.354). It needs its own placement.

Lead ponies for 2-10-x/2-12-x are assumed at the stock place. Validate.ThreeCylinder: 127,838 checks; builds with 0 warnings. Not checked in game.

## 2 December 2026: conjugated gear fulcrum bracket on the pilot plate (3.1.0 source; committed; not built for release, installed, pushed or published)

James: the fulcrum bracket's bottom bar should attach to the pilot plate; move it down without stretching the pedestal up to the motion yet. The bracket (`ThreeCylinderParts.FulcrumBracket`: frame stretcher, pedestal, fork cheeks) was placed at the 2:1 lever's fulcrum with its stretcher `FulcrumRise` (.25 m) below the outside valve spindle height, about 3 cm above the plate. `ThreeCylinderInsideMotion` now sets its height so the stretcher's underside rests on `ThreeCylinderValveGear.PilotDeckTop` (car y1.039, the top of native `s282a_pilot_frame` over z10.70..11.35, measured in build/body-contact-3.0.5 LOD0), converted through the TrainCar transform; x and z still follow the fulcrum. The bracket keeps its own height, so its fork no longer reaches the 2:1 lever (the next step). On the 2-8-2 (casing front z10.220) the 12 cm stretcher spans z about 10.58..10.70, at the plate's rear edge; on the high-speed 2-8-0 (z10.536) it is over the plate. The stretcher-above-pony-truck checks now use the plate height. Validate.ThreeCylinder: 103,263 checks; builds with 0 warnings. Not checked in game.

## 2 December 2026: three-cylinder gear chest lid hidden (3.1.0 source; committed; not built for release, installed, pushed or published)

James: the gear chest's lid stayed after the chest was hidden. It is a separate native mesh, `s282_toolbox_lid` (+`_LOD1`; 0.73 x 0.09 x 0.40 m, pivoted at its hinge, found with the bundled AssetStudioModCLI in resources.assets), not part of the LMS `s282a_toolbox`. `ThreeCylinderFrontSteps.HideLids` finds renderers by that mesh name under the car, its interior and the loaded (and dummy) external interactables, disables them, and disables enabled colliders under 1 m that overlap the lid (expanded 5 cm), excluding the body contact meshes; under the car body only the lid's own parent is searched. It runs again on every `ExternalInteractableLoaded` while the option is active and unsubscribes on restore. The lid's actual parent and whether it is a native control are not yet observed in game; the log line reports renderer and collider counts. Builds with 0 warnings; not checked in game.

## 2 December 2026: three-cylinder part winding fixed (3.1.0 source; committed; not built for release, installed, pushed or published)

James: pins and bolts on the conjugated gear were invisible from some angles. `ThreeCylinderParts.Lathe` wound its sides inward and its caps outward; `Outward()` then flipped whichever lost on area by signed volume, so flat washers, nuts and bosses showed their caps but not their sides, and long rods lost their end caps. Lathe now traces the profile towards +x (reversing a backward profile, as the rear-cover bolts pass) and winds the sides outward to match the caps. `PartsChecks.Valid` adds a per-edge check (every welded edge used once in each direction), which failed before the fix ("Reversed lathe: 64 unpaired") and now passes for every built part at both Mikado scales, plus a thin washer and a long rod.

Side plates: `ThreeCylinderBodyCut.PlateQuads` (pure) now builds the plate faces; normals use the inverse transpose (toCar transposed) for mesh space. The fixture checks every face is wound towards its normal and each normal points out of its plate under identity, mirrored (as the LMS split parts measure) and rotated-plus-mirrored frames; all pass. Validate.ThreeCylinder: 103,263 checks. Not checked in game.

## 1 December 2026 (night): three-cylinder gear chest hidden (3.1.0 source; committed; not built for release, installed, pushed or published)

James: hide the gear chest on the pilot deck on three-cylinder conversions. `ThreeCylinderFrontSteps` now disables the `s282a_toolbox` renderers (LOD0/1 split) and removes its contact island from the walkable and item colliders (one 38-triangle island in each, |x| <= .361, y 1.005..1.301, z 10.708..11.056 car; the only island inside those bounds). Restored with the rest of the front. Legacy ZCouplers `[old]` boxes for it are unidentified and left. Builds with 0 warnings; not checked in game.

## 1 December 2026 (night, latest): three-cylinder front contacts; high-speed Mikado boards hidden (3.1.0 source; committed; not built for release, installed, pushed or published)

Follows the steps checkpoint below. The walkable and item contacts now match the presentation:
- `ContactOverlay` layers an edit over a body contact MeshCollider. `BodyLengthPhysical` now reads and writes those meshes through `ContactOverlay.Read/Write` (prepare, plan read/write, restore, fallback, dispose, detach), so its bindings, restores and committed-surface asserts always see their own base mesh, and a base bound later is edited again. The shown copy keeps the base mesh's name for the native role checks and DV's cloned contacts. With no layer the calls pass through: BodyRestore (1,946) and BodyRecipes (926,520) pass on candidate core FE608F57.
- `ThreeCylinderFrontSteps` edits both contacts by island (car frame; contact z = car z - 4.88; classifier checked offline against the exported player/item colliders): 22 step pieces move by the step shift, 3 front grab rail pieces (two vertical rails, cross bar) are removed, and the board walk surface's front end stretches. Legacy ZCouplers `[old]/Exterior/front stairs` boxes move with the steps.
- **High-speed Mikado** (`IsHighSpeed`, James): the running boards, front steps and front grab rails are hidden (LOD0/1 renderers) and their contact islands removed, including the board support brackets (z >= .8; 18 walkable, 36 item). The legacy front stairs boxes are disabled. Not handled: the high-speed air tanks raised onto the board (`ApplyHighSpeedTanks`) now sit over nothing; the legacy `[old]` board boxes are unidentified and left; on the item contact the board's rear part (z .86..4.77) is merged into another island and remains.
- `Validate.BodyTransitionChecks` does not compile on HEAD (stale stubs: CaptureDynamo, MultiplayerSync members) and was not run.
No in-game check yet: climbing the moved steps, absence of the old steps/rails, and the high-speed boards are James's to confirm.

## 1 December 2026 (night, later): three-cylinder front steps, running board and grab rails (3.1.0 source; committed checkpoint; not built for release, installed, pushed or published)

James asked, on three-cylinder conversions, to move the front steps forward to his red line, stretch the running board to meet them, and remove the front vertical grab rails. `ThreeCylinderFrontSteps` (applied after the frame-box cut, restored with it):
- moves `s282a_steps_l/r` (LOD0 and LOD1 split) forward by the step's own depth, .484 m (z10.364..10.848; the new top lands over the old bottom, as drawn), or further to clear the 2:1 lever, capped where the step foot meets the buffer beam (z11.354 + .02);
- stretches the `s282a_running_boards` front-end vertices (|x| .75..1.22, y 2.10..2.30, z 10.30..10.52) forward by the same amount; the original returns only while the copy is shown;
- disables the `s282a_handrail_f` renderers.
Clearance at the 2:1 lever (step face measured 10.628 at y1.347, slope -.313): stock and 4-8-x .484 m, 377 mm; 0-8-x .484 m, 57 mm; high-speed .526 m (beam cap), about 4 mm overlap at the lever's outer boss.
**Gap:** presentation only. The walkable and item colliders still carry the native steps (x .84..1.17, treads y1.31/1.59/1.90, collider z = car z - 4.88) and the front grab rail; BodyLengthPhysical binds and asserts those meshes on committed bodies, so they are not swapped. Players can still stand on the old, now invisible, steps and touch the removed rails until a collider change is designed with the body-physical contact plan. No in-game check yet.

## 1 December 2026 (night): 2-2-2 headlight glass fallback; three-cylinder frame box opened (3.1.0 source; committed; not built for release, installed, pushed or published)

**2-2-2 headlight glass.** L-028's structural run refused 0->36: `ext headlights_glass_F` carried a 294-triangle `s282_headlight_glass` (a lamp kit under the native name; native 98), and `MeshFinder.ReadableBodyMesh` rejected the export. `StirlingPresentation.Attach` now leaves a non-native glass, its glares, beams and lights at native width and logs "2-2-2: headlight glass left at native width". Body contact exports remain strict.

**Three-cylinder frame box.** The inside cylinder sat inside a closed native box in `s282a_body` (LOD0 island, 88 triangles, x +/-.517, y .852..1.946, z1.82..10.505; measured from build/body-contact-3.0.5 lms-lod0). `ThreeCylinderBodyCut` (called from `ApplyThreeCylinder` after `HideFrontBoilerSupport`, restored with it) moves the island's vertices ahead of the inside piston-rod gland back onto that plane, and adds two .025 m plates in the body's own finish (sampled from the box side wall) at x +/-.492..517, y .86..1.91, from the cut to min(equal-lever swing, air pump rear z9.91 - .03). Cut z: stock and 4-8-x 8.68, high-speed 8.87, 0-8-x 9.00 (all inside the box). Restore only returns the original mesh while the cut copy is still on the filter. On LOD1 the box is merged with pilot geometry to z11.36 and is left unchanged. Builds with 0 warnings; Validate.ThreeCylinder and CatalogueContinuity pass. No in-game check yet: plate finish/facing, the view of the inside cylinder, and LOD switching are James's to confirm.

## 1 December 2026 (evening): ghost dynamo fixed (3.1.0 source; committed; rebuilt and installed; not pushed or published)

Cause, reproduced in James's 3.1.0 structural run (15:25, dynamoOnSuite):
- With the generator ON (hinge 90.6 deg), the first body conversion's hinge
  write (BodyLengthCab.RememberJoint: auto-configure off, connected anchor
  moved) re-captured the C_Dynamo hinge frame at the current deflection.
- The spring then drove the switch a further 90 deg to 180 deg, past its
  0..90 limits, where it reads off.
- Later conversions oscillated: value 0<->1, 38-77 deg within a second. That
  is the Nexus twitching and Alex's reversed handle.
- Off, the same mechanism only creeps about 0.003 deg per conversion.

Native reproduction: evidence/dynamo-joint-tests/GameSequenceProbe.cs
follows the game's order:
- separate interior and external roots;
- the switch turned by RotaryBase.AcceptSetValue's transform write;
- RememberJoint before ShiftRoot.

Without a fix: 90 -> 180 deg. A rigidbody-only at-rest turn does NOT fix it:
Unity derives the frame from the transform.

Fix: JointAnchorRestoration.TurnToRest wraps both hinge-write sites
(BodyLengthCab.RememberJoint, JointAnchorRestoration.Restore). It turns the
hinged body's transform AND rigidbody back to the hinge's zero angle, both
from the rigidbody pose, for the write, then returns both. It is a
struct-based, allocation-free scan path. Production now holds the switch at
90 deg (0.00 drift) on and off.

The 30 Nov "disproved" probe text is corrected. Validate.DynamoJoint.ps1 now
runs Probe, RecaptureProbe and GameSequenceProbe. GameSequenceProbe fails
if production drifts >0.5 deg, or if the unwrapped control stops
reproducing the fault.

Needs: James's structural rerun; dynamoOnSuite must report "switch stable".
In normal play, check the generator on through radio body conversions. The
wrapper also covers interior cab controls jointed to moved bodies.

## 1 December 2026: two-axle trailing bogie frame option for x-x-4 (3.1.0 source; committed; not built for release, installed, pushed or published)

James asked for an option to give an x-x-4's rear truck the 4-6-6-4 / 6-8-6
two-axle bogie. It follows the existing per-arrangement truck options:
Settings.trailingBogieFrameArrangements, a UMM checklist ("Four-wheel
trailing trucks â€” bogie frame options"), and the per-car multiplayer
profile (clone, validate, stock reset).

Offered on IDs 2, 5, 8, 11, 14, 17, 20, 23 and 26 (James excluded the 4-4-4-4,
4-14-4 and 4-0-4 the same day). The 4-6-6-4
is excluded because it already has the frame. Defaults off.

After all geometry passes, WheelRearranger.ApplyTrailingBogieFrame hides
secondRearAxleSupport and adds the Little Boy frame (the native tender
bogie frame scaled to the axle pair's wheelbase and radius, centred between
them) through AddLittleBoyTruckFrame. Presentation only: axles, wheels,
bogies and mass are unchanged. The frame is owned by inspectionOwned, so
every switch removes it. It is skipped (with a warning) when the truck is
removed or no four-wheel trailing truck is active.

Validated: Stage 3 core 0 warnings/errors; RandomLifecycle 1,566 (pins the
offered IDs, default off, unsupported entries ignored); RadioSettings 610;
Multiplayer 219 + 225; FleetFeatures 22,785 + 18.

Needs in game: the frame on each offered layout.
"Per loco" was implemented as per arrangement, like the other truck options.

## 1 December 2026: 2-8-8-2 Simple Simon added as ID55 (3.1.0 source; committed; not built for release, installed, pushed or published)

James asked for a 2-8-8-2 "Simple Simon" with non-compound engines. It is
a Big Mallet table entry (Front 4, Rear 4, both trucks), built like the
2-10-10-2:
- 1.2 m drivers (SimpleSimonDriverScale .8426) with the front cylinders at
  the stock face.
- Body Delta[55] = 4.278 m, which puts the cab front at the front of the
  trailing wheel. FleetRules measures 0.000 m from the cab and the same
  .405 m driver-cab gap as ID46.
- Simple engines: not in CompoundSteamCircuit.Supports or
  ChuffStageTuning.HasLowPressureFront, so it gets equal simple engines like
  the other simple duplexes (IsDuplexId includes 55).
- Powered tender eligible, like the 2-10-10-2. Extended body preset.
  Hidden-linkage repair enabled. A default-off random-spawn toggle.

Catalogue: 56 IDs; the structural matrix has 105 cases (56 ordinary, 49
powered). CatalogueContinuity's baseline is now 1c65795d (55 IDs).

Validated: Stage 3 core 0 warnings/errors; StructuralMatrix 5,961 (FleetRules
0 faults); CatalogueContinuity 449; RandomLifecycle 1,563; RadioSettings 610;
ArticulatedGeometry 4,003; ArticulatedSimulation 62; EqualEngines 101;
FleetFeatures 22,785 + 18; Multiplayer 219 + 225; CylinderCasings 697,522;
RearDriverFollowers 126; DriverLayouts 43,496; ChuffStageTuning 91;
CompoundGauges 22; StepClearance 10; BodyRecipes 926,520
(candidate core 650D4EAD, ID55 boiler 25,232 L).

Validate.BigEndOiling fails on a stale pre-3.0.3 point-layout assertion.
That failure is unrelated to this change.

Needs in game: spawn and convert to ID55 (geometry, rods, oil cups, steam
pipes, audio), a powered-tender case, and a structural run. The structural
run will also give ID55 linkage frames; add 55 to structural_layouts.py
ARTICULATED after it.

## 1 December 2026 (afternoon): ghost dynamo reproduced; generator-on structural build installed (not committed, pushed or published)

James reproduced the flicker himself (12:01 video, L-045: stock -> 2-10-2 ->
4-4-4-4 by radio). The handwheel angle changes frame to frame and the log has
no dynamo error. Log copy: build/release-3.0.4-indev/runs/.

The 11:50 structural report shows the switch's rest angle creeping about
0.003 deg per body conversion (0.04 -> 0.52 deg over 150). The hinge anchors
match the switch position in every case.

The at-rest wrapper was tried again and not shipped. The new native probe
evidence/dynamo-joint-tests/RecaptureProbe.cs (gravity, spring, 0..90
limits, switch turned 60 deg) shows that no joint write, connectedBody
assignment, SetActive cycle or root shift re-captures the frame: 13 operations, 0.000 deg.

Native RotaryBase (ILSpy) adds the Rigidbody, HingeJoint and
HingeJointAngleFix at runtime. The switch value comes from the
HingeJointAngleFix transform angle, measured from its Awake rotation. Its
OnDisable snaps the switch to its stock local pose and OnEnable restores the
disable-time pose. AcceptSetValue writes localRotation directly. These are the
current suspects, untested.

The new structural phase dynamoOnSuite sets the generator to its other end,
runs body conversions 27, 46, 9, 31 and back to the original, and samples
value, hinge and angle-fix for 50 physics steps after each. It is evidence
only, reported in the status line. The control value read is fixed (it now
matches ControlImplBase).

Package: release/3.0.4-indev/dynamo-on-20261201. Core E442AA1F; 0 warnings,
0 errors; installed and hash-verified; Settings.xml preserved.

Other issues in James's log:
- Stock -> 27/32 refused on a second loco: "unmeasured rotated body box
  crosses a length cut: GameObject" (3.0.3 [walkable]/[old] path; the object
  probably comes from another mod).
- A NullReferenceException in LMS ReloadAllGadgetMeshes via
  StirlingPresentation.Dispose when a loco is destroyed.

## 1 December 2026: 3.0.4-indev structural capture build (built and installed; not committed, pushed or published)

The version string reuses the 14 Nov 3.0.4-indev number at James's request. Its
package is in release/3.0.4-indev/structural-capture-20261201; the older
review-fixes folder there is untouched. Seeded from the 3.0.3 ZIP with new
core/bridge DLLs, both built with 0 warnings and 0 errors (Stage 3). ZIP SHA256
77271CA0...CC38ED; 42 files installed and hash-verified; Settings.xml
preserved. The previous 3.0.3 report is in
build/release-3.0.4-indev/pre-install-stage2-runtime-checks-3.0.3.json.

The structural test now records, as evidence only (never affects a case):
- `dynamoBaseline`, plus `dynamoBefore`/`dynamoAfter`/`dynamoComparison` and
  `dynamoRestored` per running-gear case, with the same per body-suite row. It
  captures the C_Dynamo hierarchy: local and car-frame rotations, rigidbody
  poses, hinge angle/anchors/spring/limits, ownership by BodyLengthCab and the
  DV control value. Lead from Alex052560 (Nexus): after conversion the switch is
  handle-down when off and turns the other way. The suspect is
  GeometryState restoring stale localRotation onto C_Dynamo parts
  (WheelRearranger.Conventional.cs ~513-527).
- `linkageFrames` per case (`linkageFramesStock` at stock): drive L/R
  body-frame pose, lubricator localPosition and the articulated pin.

The hidden-linkage fixtures (evidence/hidden-linkages/validate.ps1 and
Validate.LittleBoyLinkages.ps1) now read layouts from a structural report via
structural_layouts.py (-StructuralReport, default: the installed report), not
from layout_provenance.py, articulated_layouts.py or prepare_linkage_replay.py.
Those scripts are retained but unused. Program.cs uses each measured root
pose when present. Both fixtures FAIL until a 3.0.4-indev structural run
exists. A synthetic report smoke-test showed the fixture compiles and runs.

Needs: James's in-game structural run on 3.0.4-indev, then both fixtures
rerun against it.

## 29 November 2026: first-step cab collision follow-up

Checked the installed Assembly-CSharp.dll with ILSpy. On entry,
TrainPhysicsLod.OnPlayerCarChanged requests SetLod(-1, false). SetLod
returns before touching colliders if the highest LOD is locked or the
requested LOD already matches. On an actual transition, LOD -1 through 2
enables the walkable group and sets TrainCarInteriorPhysics.syncColliders
true. LOD 3 through 5 disables both. TrainCarInteriorPhysics.SyncPosition
copies the car pose to the interior transform and writes the rigidbody pose
only when syncColliders is true. Its LateUpdate is disabled while stationary.
These are native conditions shared with stock. Loady's log does not show
which branch ran or a pose mismatch. The existing contact fixture sets
activation explicitly and synchronizes transforms before sampling.

Decision: retain the cab-test stock rebind. No live contact evidence yet
justifies forcing an LOD refresh or changing the cab mesh. For a reporter
who reproduces it, a single same-locomotive stock / affected / stock capture
should compare actual walkable activation, direct floor/boiler hits, the
player-filtered floor hit, interior transform/rigidbody and player poses,
and the first movement delta/contact. Sample conversion end, teleport end
and the first move, before any diagnostic sync or refresh. Keep upward
ejection and downward fall separate pending those observations.

## DVStateProbe 0.1.4 installed for the S282 cab investigation

James authorized build and installation. Source, UMM ZIP, install receipt
and offline Unity smoke evidence are in B:\GitHub repo\DVStateProbe-0.1.4.
The tested and installed DLLs match. Five smoke checks verified hook
registration and cleanup, active and inactive collider ray reads, and
no collider changes during capture. Full gameplay and hotkey acceptance
remain with James. Existing DVStateProbe.log was preserved at installation.

James's 23:51 single-player run on L-021 validated the hotkey and complete
capture on installed 3.0.2. He did not reproduce the bug. Stock and
converted readings used the same enabled layer-11 collider with its mesh
swapped to the generated ID9 2-8-0 mesh. The cab and boiler rays hit after
conversion and at first movement. After teleport the LOD was -1 and the
underfoot ray hit. The first movement was (0.0037, -0.0020, -0.0082) m
with CollisionFlags.Below and contact on the same walkable collider.
Preserved control excerpt in B:\GitHub repo\DVStateProbe-0.1.4\validation\james-passing-cab-control-20261129.txt.
This confirms the probe works in game and provides a passing comparison
for a run from someone who gets the fault.

In non-VR, teleport into a stationary stock S282 and press left Ctrl +
left Shift + F10. Get out, change that same locomotive to 2-8-0, teleport
back in and tap W once. The capture records baseline, conversion,
teleport and first movement, then stops. The capture also times out
after two minutes. Read Mods/DVStateProbe/DVStateProbe.log before another
game restart. No Rearranged S282 production file was changed.

## 29 November 2026: James's non-reproduction on installed 3.0.2

James tested and reports no cab issue. The local Player.log written at
23:16:40 and UMM Log.txt written at 23:16:36 show 3.0.2, installed core
SHA256 B87F2520732C7B8CDBC08A26E64ED567DE1A4517BE5618EF52AE0EBADD689BD3.
This is the suspension revision. Cab Immersion Pack 1.0.6, LMS 1.1.9,
DV Car Changer 1.5.4 and S282 Model Tweaks 1.1.0 loaded. Rearranged S282
reports Multiplayer absent. PhysX Simulation Rework and Realistic Firing
are absent from this session's loaded list.

The log records L-064 restored from save as 4-14-4 at lines 7767–7775.
On L-021, it records stock → 2-8-0 → 0-8-4 and entry after each manual
change at 9019–9116. It contains no manual 4-6-6-4 or stock return in that
sequence. Neither log shows a Rearranged switch refusal, borrowed-source
error, collider teardown stack or Multiplayer HookControls exception.
The unrelated UMM warning concerns the saved coupler partner for L-064.
Other Unity exceptions inspected occur after quit.

This is a passing local control in James's mod stack and session. The logs
do not contain frame-level collider activation, ray hits or contact data,
and the setup differs from Loady's hosted run.

## 29 November 2026: 3.0.2 reports of falling through the converted S282

One Nexus report identifies the 4-6-6-4 Little Boy and 4-14-4 and says x-8-x
and x-10-x were unaffected. mredinius also reports those smaller arrangements.
They describe falling through the floor and walking through cab/boiler.
Their reports do not include logs, exact package revisions or session roles.
Do not equate the downward symptom with loady740's upward ejection.

Compared the 3.0.1 rebuild checkpoint 9a5ba779 to the original 3.0.2
checkpoint 9bd610c6. Body mesh generation, cab movement, collision recipe
and body deltas for arrangements 50 and 39 are unchanged. The physical
collider change affects the Stirling Single refinement. The LMS gadget
refresh change is gated to destruction. The later suspension revision
adds a mesh-island selector for Stirling suspension without changing Resize.

The original 3.0.2 and 3.0.1 rebuild package DLLs each passed the bounded
Unity fixture in `build/loady740-cab/long-contact-release-comparison`.
The walkable group was inactive during conversion and reactivated before
testing. Each package returned a boiler walkable ray hit at each of 10
states and produced identical results across 120 capsule movement samples
for stock, ID50 and ID39. The cab moved back 3.769 m or 3.770 m and capsule
movement differed from translated stock by less than 0.7 mm. No sample
fell through. The fixture sets activation explicitly and does not run
native game distance-LOD events or the session's complete player lifecycle.

In installed DV, TrainPhysicsLod.SetLod is the caller of ToggleWalkable.
PlayerManager.CarChanged requests the highest physics LOD on entry and
that path enables walkable colliders. Passing through both floor and
boiler points toward checking this shared live collider and its physics
shape before changing cab-specific offsets. On the first bad step,
record actual physics LOD, walkable hierarchy activation, MeshCollider
enabled/layer/mesh, and ray hits on the floor and boiler. No collider
regression or common cause across reporters has been established.

## 29 November 2026: loady740 — cab ejection persists on 3.0.2-cab-test

The follow-up log confirms 3.0.2-cab-test and a hosted DV Multiplayer
0.1.16 session. On L-000 the walkable stock rebind falls back successfully
at line 4410, and the radio switches stock → 2-8-0 → stock → 0-8-4 → stock
and repeats 2-8-0 with no refusal. Loady confirms stock restores cab access,
and both converted bodies still have the climb/teleport-and-move problem.
The log records multiple enter/exit pairs after conversion, with no player
pose or hit collider recorded on the frame of ejection.

The first-person capsule check used the exact packaged core, locally
extracted stock meshes, measured native walkable triggers/ladders and the
authored teleport destination. In a private Unity 2019.4 fixture, 120
short movement samples from teleport or the rear ladder lip covered stock,
2-8-0 and 0-8-4 at aligned and offset car/interior poses. On the converted
bodies the cab shifted +1.23 m or -0.18 m, and the measured movement differed
from the corresponding stock movement by at most 0.63 mm. Maximum rise
was 3.1 cm across stock and converted bodies. This check did not reproduce
roof ejection. It uses a Unity CharacterController at representative radii
and does not execute the DV input/reparent lifecycle or peer transport.
Raw results and the scratch fixture are in `build/loady740-cab/cab-motion`,
with the reported arrangements in `reported-arrangements/cab-motion.json`.

The log's later line 4516 exception matches the archived Multiplayer DLL
by MVID. It reads InteriorControlsManager.Initialized in the cab-control
hook, after the earlier 2-8-0 entry/exit episodes. It does not identify the
collider or cause of the ejection. The Realistic Firing log separately shows
the stoker manifold following the cab and the booster controls remaining
pinned to car-frame Z -0.24 m through all three configurations. This is
concrete evidence for the appliance report.

The live cab ejection remains unresolved. The next discriminating comparison
is a fresh stock → 2-8-0 in single-player with the same mods and test build.
If it also occurs there,
capture the first movement's player/interior poses and collision hit to
locate the divergence. No production code or package change followed this
log review, and gameplay testing remains James-owned.

PhysX Simulation Rework follow-up: the supplied MP 1.04.1 ZIP matches the
author's GitHub release byte-for-byte. The earlier ZIP is the single-player
edition. Static inspection of the MP DLL found no cab collider or player
movement writes. Its PlayerManager.set_Car postfix records consist/joint
state, and its other player transform read is an audio distance check.
The MP joint hooks can change break behavior under their specific
derailment/network conditions. Loady's log shows MP settings/packet setup
and no PhysX coupler or derailment event during the cab attempts. This
lowers confidence in a direct PhysX cause. A one-mod live comparison would
still test indirect interaction.

## 29 November 2026: loady740 — live stock restoration refusal on 3.0.2

The new Player.log matches the locally installed 3.0.2 suspension revision
(core MVID 3324b86c-03a6-447b-9ea4-03b780c0a423). L-076 changes from stock to
2-8-0 in the hosted multiplayer session at lines 4215–4226. The first return
fails in BodyLengthPhysical.Restore at lines 4345–4357. The live interior
`[walkable]/MeshCollider` still reports the generated ID 9 mesh. The following
attempts fail the committed Exterior check before conversion, and teardown
records the still-bound walkable mesh. The log identifies the failed bind
but cannot distinguish a lost stock source from a rejected reassignment.

The installed 3.0.2 binary and the existing offline Unity rig passed stock
and converted deck raycasts and stock restoration with a live GPU-only stock
source and the real installed asset export. A separate fault injection retired
the stock copy while the converted mesh was bound and reproduced the first
exception in the same native restore stack. In that baseline the getter
reported null after the attempted write. This does not identify the source's
state during loady740's run.

The candidate keeps the original stock rebind and, for an unreadable stock
source, tries the existing readable stock export if the original bind fails.
The export retains the original role name for a subsequent conversion.
Readback still validates the binding and the release guard retains a generated
mesh while a collider still uses it. The regression checks recovering the
stock deck, releasing the former mesh after restoration and repeating the
conversion on the same rig. Evidence is in `build/loady740-cab`.
The integrated core/bridge build passed with zero warnings and errors.
Candidate contact checks passed 5,558 and body restore passed 1,946. Both
reports identify core SHA256 C8BB6D3C01882819525D412AFBD802CD175AA0434DE9159DB757A620EA211D39.
The 41-entry `Rearranged S282 B99 Fork 3.0.2-cab-test.zip` in the same
folder uses the suspension revision ZIP and replaces both DLLs and the UMM
manifest. Verified archive SHA256
8BB75CB0A03BC911C5BC692303F65E6F52812CDCF25565CCC7D3D4A310187BF3.
It is a local test build awaiting installation and gameplay testing.
The full 7z archive in the same folder is 1,983,600 bytes. All 41 extracted
files passed SHA256 comparison with the ZIP. The strongest tested standard
Deflate ZIP was 2,888,498 bytes. The 7z file is the manual-extraction option.
Follow-up verification used the same packaged core and the native exporter
for the walkable collider on 2-8-0 and the item collider on 2-8-4 Berkshire.
Both recovered after fault-injected source retirement and supported a repeat
conversion. The expanded contact suite passed 5,562 checks in
`build/loady740-cab/contact-generalization`. The shared recovery covers
unavailable or unaccepted GPU-only originals with a known readable export.
Other types of collider failure and live gameplay remain outside that proof.

The first-conversion stall, roof ejection and floating Realistic Firing
appliances are still open. The offline deck rays are limited to the stock
and shifted deck and do not exercise the player controller or third-party
appliances. Live acceptance remains James-owned. On a fresh stationary
locomotive in the same multiplayer setup, check cab access immediately
after 2-8-0, then return to 2-8-2 and repeat without clearing the locomotive.

## 29 November 2026: loady740 — repeat switching and cab access on 3.0.1

The supplied Player.log identifies Rearranged S282 3.0.1, Locomotive Mesh
Splitter 1.1.9 and a hosted DV Multiplayer 0.1.16 session. Line 4840 records
stock 2-8-2 to 2-8-0. The log contains one conversion attempt and no recorded
radio refusal. At lines 4973–4982, L-047 is removed and presentation teardown
calls LMS mesh refresh after a collider has been destroyed. LMS also reports
two vertex/triangle warnings while splitting the S282 at startup. Their
relationship to the live symptoms is unknown. The attached log includes
Realistic Firing, and the reporter says the symptoms also occurred without it.

The teardown stack matches the existing native regression fixture under
`build/release-3.0.2-final/baseline-contact`. Commit 9bd610c6 already fixes it
in 3.0.2 by skipping LMS contact refresh during destruction. The original
3.0.2 ZIP core matches the hash in the passing 5,539-check contact fixture.
The later suspension revision retains the same body teardown code. Live
refresh still runs during arrangement changes. The initial stall, repeat
radio refusal and cab ejection remain unresolved.

Retest with 3.0.2 in the same session setup. On a freshly spawned stationary
S282, select 2-8-0, climb in and walk around, then select stock 2-8-2 and
2-8-0 again without respawning. If a step fails, capture the exact first radio
message and Player.log from that run before clearing the locomotive. The
no-Realistic-Firing log would help if the issue persists there. This review
used the supplied log, existing offline evidence and package hashes.

## 27 November 2026: 3.0.1 Triplex report — conversion settling tolerance fix (commit only)

James requested a fix-only commit. Player-prev.log from Downloads identifies core 3.0.1,
LMS 1.1.9 and repeated 43 -> 42 (Erie Triplex -> GT Northern) refusals at the independent
settling guard (lines 3862 onwards). It contains no borrowed-source restoration failure;
that earlier reported symptom remains unresolved. No incompatibility is established.

Confirmed code defect: IndependentDrive.Settled used 0.1 RPM irrespective of driver size,
while ConventionalRunningGearReady permits 0.01 m/s. On 1.01 m drivers, 0.009 m/s is
about 0.170 RPM: the native guard accepts it and the independent guard refuses it.
Settled now compares wheel peripheral speed with the same 0.01 m/s tolerance. Zero
native slip remains required. No delays, forced resets or bypass of running-gear guards.
The supplied log lacks group RPM/slip measurements, so this mechanism is reproduced
offline but is not proven to explain that user's particular refusal.

Validate.IndependentSettling.ps1 executes the production owner with existing API
substitutes: fails before the change at radius 0.505 / speed 0.009, passes 21 checks
afterwards (three radii, both signs, moving groups, NaN, slip, release). Existing
IndependentMultiplayer passes 32 port + 31 authority checks using the current working
fixtures, including pre-existing uncommitted DriveProbe changes, which are excluded
from this fix. Stage 3 core compiles with 0 warnings/errors into build/independent-settling/core.
No package, installation, push or gameplay test. James's check: stationary Hudson ->
Erie Triplex -> GT Northern with regulator closed, tender attached and rear clear;
repeat and check stock return. Actual gameplay acceptance and the original mesh error
remain unverified. This commit is on 3.X.X-dev; release integration is still required.

## CURRENT — 27 November 2026: 3.0.2-indev (4-2-2 Stirling Single) built, packaged and installed (not pushed or published)

Built at James's request from 3.X.X-dev 84f55d87, whose production source is the 3.0.1 release
(3.0.X-release 9a5ba779) plus the 4-2-2 commit only. Version passed as build properties
(3.0.2-indev); the repo's Info.json/csproj still say 3.0.9.9-indev. 0 warnings, 0 errors
(core 426DFA73…36DB, bridge 7BC43256…EF9F). Package = the shipped 3.0.1 ZIP layout (39 files)
with the DLLs and the text files naming the version/catalogue replaced (ZIP 22F9F407…7F0B):
release/3.0.2-indev-422, plus Desktop "REARRANGED S282 3.0.2-indev (4-2-2)". Receipt:
release/3.0.2-indev-422/build-receipt.json. This is NOT the historical 13 Nov 3.0.2-indev in
release/3.0.2-indev, which is untouched. On the packaged DLL: body restore 1,946, recipes 926,364,
transitions 6,242. Source-level suites: STIRLING_422_3_0_2.md. Installed 27 Nov 00:44 with the game closed: all 39 files verified,
Settings.xml preserved, 3.0.1 backed up (94 files) in build/release-3.0.2-indev-422/install-backups. In-game checks are with James (list in STIRLING_422_3_0_2.md).

## 24 November 2026: 3.0.9.9-indev built, validated and installed

Built from bd890e18 with zero warnings and errors. This build includes the
saved-tender seating fix (25ce4f45) and shared read-only asset opens (c10b3f6d).
3.0.9.8 was built and tested offline. The installed 3.0.9.7 structural run
failed on the 4-4-2 Atlantic with a powered tender when the Erie underframe
loader hit a sharing violation on `bogie2_LOD1.obj`.

The private Unity fixture reproduced that sharing violation with the 3.0.9.7
DLL while PowerShell held a shared read lock on the OBJ. The 3.0.9.9 candidate
imported 2,937 vertices and 1,858 triangles under the same lock. All 14 suites
in the scheduled validation set passed. This includes the connecting-rod
rerun (1,758,067 checks) after fingerprinting the reviewed file-open change.
The fingerprint update is test-only and the validated DLLs were reused.

Installed with Derail Valley closed. All 78 archive files were verified
against the installed files and Settings.xml was preserved. The archive and
receipts are in `release/3.0.9.9-indev/candidate` and validation evidence is
under `build/candidate-3.0.9.9`. ZIP SHA256 BE8B5507...F361. The existing
3.0.9.7 ZIP is the reinstall source. The powered-tender structural rerun and
saved-tender seating check await James.

## CURRENT — 24 November 2026: 3.0.9.7-indev built, validated and installed (not pushed or published)

3.0.9.7 = 3.0.9.6 + the gear-light bulb fix (eed33f88: the visible bulb `s282_valve_gear_light` now moves with the cab,
and the Super Single keeps its housing; see the 22 Nov section below for the measurements and the caveat that they
are Codex's) + the LP receiver dial housing (ec840fea),
identity 8540d7d6; notes CANDIDATE_3_0_9_7.txt. The Mallet reverser link rod (ae82ee90) is NOT new here: it has been in every build since 3.0.9.0, and the installed copy of these notes wrongly listed it as new. Only the bulb change and the LP dial differ from the 3.0.9.6 source. Built from 8540d7d6 with 0 warnings and 0 errors; core 01E3D31F...7469,
bridge 17AF3F37...6715, ZIP A797AB12...6D25 (release/3.0.9.7-indev/candidate, Desktop copy). The DLL contains the
bulb node name (UTF-16 literal) and the link-rod code. Pre-install validation: the 17 fast suites, PhysicsGate
(equal engines 101, fleet compound 22,785, fleet truck 18) and the new reverser-link fixture (4,035) all exit 0, with
counts equal to 3.0.9.6 where unchanged; logs in build/candidate-3.0.9.7/suites. These suites compile current source,
not the packaged DLLs. CORRECTION (24 Nov, later): BodyRestore and BodyRecipes did not fail because of a broken probe.
Both scripts default `-ProductionCore` to an old 3.0.3 DLL, and I ran them without it, so they tested that stale core and
threw an InvalidCastException (the 19 Nov log was the same mistake). Run against the 3.0.9.7 core they pass: restore 1,946 and
recipes 926,208 checks, equal to 3.0.9.6 (build/candidate-3.0.9.7/post-install). Both scripts now use the installed mod when
no core is given and refuse a core whose version differs from Info.json (`-AllowOtherVersion` for deliberate baselines).
Not re-run: transitions, contact frames, tender (5,140 passes via the default), the LO/MP suites and the driven-spring probe.
Installed at James's request (game closed) with a verified backup of 3.0.9.6 (131 files) at
build/candidate-3.0.9.7/install-backups/RearrangedS282 before 3.0.9.7-indev 20261124-112950; 76 package files
verified, installed DLL hashes equal the build, Settings.xml preserved. Game testing is pending with James.

## 24 November 2026: 3.0.9.6-indev built, validated and installed (superseded by 3.0.9.7; not pushed or published)

3.0.9.6 adds one native leaf spring to every driven axle (02516ef3). The audit found that only the
stock x-8-x, the 0-8-x, the Easy Rider and the articulateds had a spring centred on each driver.
Other layouts kept stock-size springs under resized or moved drivers, had no spring on drivers 5–7,
or (2-6-0/2-6-2) moved theirs twice. A final geometry pass (WheelRearranger.DrivenSprings) keeps
springs already on a driver at its scale, hides the rest, and re-places or copies a native spring
onto each remaining driver, scaled by driver radius / 0.712. The 2-2-2 keeps its own suspension.

Built from cc0a2652 with 0 warnings and 0 errors (core 0EF77D32…, ZIP 9FDF8C97…). Before install,
the 17 fast suites, PhysicsGate and the new native driven-spring probe (136 checks,
evidence/driven-spring-tests) passed on the candidate. After install, the full 26-suite set passed
with counts identical to 3.0.9.5 (recipes 926,208; transitions 6,220; contact frames 5,537; tender
5,140). Settings.xml was preserved and 3.0.9.5 is backed up under build/candidate-3.0.9.6/install-backups.
The probe reproduces each layout family's poses; full conversions have not been run in game. James
should check the arrangements listed in CANDIDATE_3_0_9_6.txt, especially spring tops near the
boiler on the 4-4-x.

## 24 November 2026: 3.0.9.5-indev built, validated and installed (superseded by 3.0.9.6)

3.0.9.4 removed the StirlingMotion error flood (none logged), but James's session still crashed with
"VirtualAlloc remapping failed" in BodyLengthMesh.Resize during a save reload; 3.0.9.3 had crashed the
same way on reload. For every island of a composite body mesh, Select cloned the whole mesh and
re-read all channels through ArticulatedFrameClipper.Clip. Object.Destroy deferred the frees to frame
end, while a save load restores every body in one frame. 998f65d2 reads each mesh once (IslandReader,
same output as the old path) and frees temporaries with DestroyImmediate.

3.0.9.5-indev was built from e44fb077 with 0 warnings and 0 errors (core 6904C853…). Before install,
the 17 fast suites, PhysicsGate and the four native body-mesh passes on the fix all passed. After
install the full 26-suite set passed. The native body passes kept their check counts and ran 2–3×
faster: recipes 140 s (was ~305), transitions 233 s (~600), contact frames 32 s (~75), tender
21 s (~45). The build snapshot matches the committed source. Another session's later uncommitted
edits (Conventional.cs, new WheelRearranger.DrivenSprings.cs, from 02:01) are not in this build.
Settings.xml was preserved and 3.0.9.4 is backed up. James should reload a long-body save several
times in one session.

## 24 November 2026: 3.0.9.4-indev built, validated and installed (superseded by 3.0.9.5)

James's 3.0.9.3 session crashed at 01:11 with "VirtualAlloc remapping failed". Mono could not grow
while BodyLengthLoad.RestoreEarly resized a long body during his third save load. From the structural
test onward, StirlingMotion.Evaluate had thrown a NullReferenceException on every LateUpdate (61,016
times; 750,000 log lines). The oil cups had been rebuilt, destroying the crosshead/rod
PositionSyncConsumer, and `crossConsumer?.Sync()` does not treat a destroyed Unity object as null.
3.0.9.2 logged none. 5c75f89c uses Unity's null check and drops the dead consumer.

3.0.9.4-indev was built from f13fd8db (otherwise identical to 3.0.9.3) with 0 warnings and 0 errors
(core 72C1AF4D…). The 17 fast suites, PhysicsGate and the full 26-suite set passed after install,
with the game closed (transitions 623 s). Settings.xml was preserved and 3.0.9.3 is backed up.
The destroyed-consumer case was not reproduced offline. James should check that Player.log shows no
StirlingMotion errors after the structural test and that repeated long-body save loads work.

## 24 November 2026: 3.0.9.3-indev built, validated and installed (superseded by 3.0.9.4)

Built from 7ca4ae30: the 2-2-2 polish commits 659d7dfe..04fae1f9 and the 62 cm lead wheels on the
4-4-4-4 (0bd858f7) and Northern (d30feeb8). The sim is unchanged. Build.BodyLength.ps1 now stages
the Stirling bundle build/stirling-fit/assets-polish-20261124d (EE3E41D2…), the only bundle whose
authoring validation matches the committed stirling_bodywork.json. The build had 0 warnings and
0 errors (core EB732508…). The 17 fast suites, PhysicsGate and the full 26-suite set passed after
install. The post-install run was stopped once after 4 suites; the remaining 5 were resumed and
passed (transitions 730 s while the game was running). The installed bundle hash was verified,
Settings.xml preserved and 3.0.9.2 backed up. The Stirling native-fit fixture is not part of the
release set and was not rerun here. In-game checks are with James (see CANDIDATE_3_0_9_3.txt).

## 23 November 2026: 3.0.9.2-indev built, validated and installed (superseded by 3.0.9.3)

Built from 994ef237: the layout refits c7ffa400..a2121c91 on top of 3.0.9.1. Sim unchanged.
Core 28D606A8…; 0 warnings and 0 errors. The 17 fast suites, PhysicsGate and the full 26-suite set
passed after install (transitions 594 s and 6,220 checks; matrix 5,877; body-length 67,701). The
scotch-glider and additional fixtures first failed to compile because the shared stub enum lacked s460
(used by 594ce7e4); fixed in 9e7c360b. Installed files are verified, Settings.xml is preserved and
3.0.9.1 is backed up. Not in this build: 659d7dfe (the 2-2-2 polish checkpoint), committed later by
another session. Structural and driving tests are pending with James.

## 23 November 2026: 3.0.9.1-indev built, validated, installed and structurally tested (not pushed or published)

James's 3.0.9.0 structural run failed on the 4-4-2 and 4-4-4, with and without tender: "Main
connecting-rod spacing does not match the selected setting". The rods were right but the test was
stale. be8dc9fb (in 3.0.8.9) centred those cylinders on their lead bogies, which correctly retargets
both main rods with no rearward driver move. 2f7c0a67 records the applied cylinder advance and makes
the test mirror production; replayed over the failed capture, that gave 0 mismatches in 103 cases.

3.0.9.1-indev was built from cd219899 (gameplay identical to 3.0.9.0) with 0 warnings and 0 errors:
core AD850CE4…, release/3.0.9.1-indev/candidate. The 17 fast suites and the physics gate passed before
install. After install, all 26 suites passed against the installed DLLs. Results are in
build/candidate-3.0.9.1/full-offline-validation.txt.

**James's structural test on 3.0.9.1 passed (19:01).** All 102 arrangement cases and 148 body
conversions passed, final stock, mechanical and attitude restoration held, and tender preferences
were unchanged. In game, equalisedEngines was 2 on 31, 32 and 50, 3 on 38, 40 and 47, and 0 elsewhere.
His following play session (Player.log, normal quit 21:37) logged no Rearranged errors.

Validation notes:
- `restore` took 4.4 h only because the PC slept mid-run; it passed.
- Validate.BodyRecipes' native time limits were too tight. Transitions ran ~3.5–5.5 s per step,
  and two runs timed out at 600 s after 153 and 113 of ~160 steps, with no errors. At James's
  direction the limits are now 1,200 s for transitions and 900 s for the other passes. Transitions
  then passed in 564 s with 6,220 checks.

Settings.xml was preserved, and 3.0.9.0 is backed up under build/candidate-3.0.9.1/install-backups.
Driving check (sim ledger item 5) is next.

## 23 November 2026: 3.0.9.0-indev built, validated and installed (superseded by 3.0.9.1)

Built from 3.X.X-dev at 8972562f. It contains the sim repair commits since the installed 3.0.8.9
(58a75a39): equal engines on the simple articulateds (2d1b8f68), live weight after a body change
(0aafbd3c), and casing-sized cylinders with the checkbox removed (119dd99f). It also carries the
physics gate and fixture repairs (0f4daf33, 072dcd59). See CANDIDATE_3_0_9_0.txt for the game
test notes. Arrangement geometry is unchanged from 3.0.8.9.

The Stage 3 build had 0 warnings and 0 errors (core 22BB3293…, bridge 3F2EB8EE…, ZIP 640269BA…;
release/3.0.9.0-indev/candidate, also on the Desktop). Before install, the 17 fast offline suites and
Validate.PhysicsGate passed on the candidate. Their check counts are identical to 3.0.8.9, and the
gate gave equal-engines 101, fleet-compound 22,785 and fleet-truck 18. After install, the full
26-suite set passed against the installed DLLs. Recipes rose to 926,208 checks (+13 from the
live-mass case); transitions 6,220, contact frames 5,537, tender 5,140, restore 1,946, mp-policy
219/225, mp-physical 103 and LO lifecycle 1,044 in both orders. Results are in
build/candidate-3.0.9.0/full-offline-validation.txt.

Validate.MultiplayerPhysical and Validate.LocoOwnershipLifecycle first failed under Windows
PowerShell 5.1 after their probes had passed. Their receipt step piped path strings to Get-FileHash,
which 5.1 cannot bind; PowerShell 7 is not installed. Both now pass the paths with -LiteralPath,
and their reruns passed.

All 69 installed package files match the ZIP. Settings.xml was preserved byte-for-byte; its leftover
`scaleCylinderCapacity` element is ignored on load. The 3.0.8.9 install is backed up under
build/candidate-3.0.9.0/install-backups. Game testing (sim ledger item 5) is pending with James.

## 23 November 2026: physics release gate (sim ledger item 2, source checkpoint)

From the next candidate, run `Validate.PhysicsGate.ps1` after the Stage 3 build alongside the 26-suite
offline set, and log its rows. It runs EqualEngines (101 checks), FleetFeatures native fleet/compound
(22,785) and the FleetFeatures truck fixture (18). The truck fixture had not compiled since 13 Nov; it now
has the BodyMassPhysics and GetComponent doubles and covers both stock-mass and body-mass cars. All three
pass on 119dd99f. Ledger items 0–3 are done; item 4 (Erie tender grip) and item 5 (James's driving check)
remain. Not packaged, installed or game-tested.

## 23 November 2026: normalised-cylinder option removed (sim ledger item 3, source checkpoint)

At James's direction, geometry-scaled cylinders are the only 3.x behaviour. The "Match working cylinder
capacity to cylinder size" UMM checkbox, its setting, the design-adhesion `CylinderCalibration.Apply`
path and the multiplayer fleet reapply that served it are removed. Old Settings.xml files still load.
The Erie tender's own reduction stays. The Stage 3 release, diagnostics and structural cores and the
MP bridge build with zero warnings or errors. Validate.Multiplayer passed: core 225 checks, bridge 219.
EqualEngines passed 101 checks and FleetFeatures native 22,785. Two October validators that tested only
the removed path are retired. Details and the README note for the next candidate are in the ledger.
Not packaged, installed or game-tested.

## 23 November 2026: sim repair ledger and live mass after conversion (source checkpoint)

Sim repairs are now tracked in [SIM_REPAIR_LEDGER_3x_2026_11_23.md](SIM_REPAIR_LEDGER_3x_2026_11_23.md).
Item 1 is done. Live mass, and so grip, previously counted the pre-conversion boiler water for up to
120 s; the boiler code now refreshes the game's mass after every resize, rollback and restore. The
recipes physics pass gained a native live-resource-mass case and passed 12,598 checks. The same
fixture fails on the 3.0.8.9 DLL (2-10-10-2: 11,061 kg counted against 19,712 kg aboard). Stage 3
core built with zero warnings or errors. Next: item 2 (validation gaps) and item 3 (James: remove the
normalised-cylinder option and its UMM checkbox; scaled cylinders are the only v3 behaviour).
Not packaged, installed or game-tested.

## 23 November 2026: equal engines on the simple articulateds (source checkpoint)

A read-only sim audit found that every articulated rear and middle engine had 48% of the
main engine's piston area, steam flow and chest volume (`RearCapacityFraction`, 424 mm
against 610 mm). Since independent slip gives each engine group equal grip per axle, the
front group slipped first, at about 1.6x its grip on the 4-4-4-4 against 0.8x for the rear.
It was about 6.7x on the single-axle triplexes in cylinder-size mode. That ratio suits
compounds, where the rear engine is the smaller HP engine, but not simple duplexes or triplexes.

The simple articulateds (31, 32, 38, 40, 47, 50) now share each layout's existing total
piston area, steam flow and chest volume equally. The duplexes and Little Boy run at 525 mm
per engine and the triplexes at 494 mm, before casing or adhesion scaling. The total reference
pull, steam demand and default adhesion area scale are unchanged. Compounds (37, 41, 42, 43,
45, 46, 52) keep their HP/LP sizes. A shrunk chest vents its excess at constant pressure and an
enlarged one keeps its mass, so no steam is created. Restore returns stock flow and chest too.
The preliminary-physics report gains `equalisedEngines`.

Stage 3 core built with zero warnings or errors. The new Validate.EqualEngines passed 107 native
checks against the installed engine class. Validate.FleetFeatures native fleet/compound passed
22,785. Its truck sub-fixture does not compile because it has been stale since 5f0d33ee
(13 Nov), when TruckOptions started using BodyMassPhysics. The change has not been packaged,
installed or game-tested.

Other audit findings, not acted on yet:
- No Franklin booster exists in source.
- Live mass misses the boiler-water change after a body conversion until the native 120 s
  resource refresh.
- The single-axle triplexes remain the most slip-prone layouts, at about 4.4x reference
  pull to grip in cylinder-size mode.

## CURRENT — 23 November 2026: 3.0.8.9-indev built, validated and installed (not pushed or published)

Built from 3.X.X-dev at 58a75a39: the commits since the installed 3.0.8.8 (797f781b),
including the nine-strip boiler stretch with the whistle following the barrel (6b4a8612),
lead-truck, cylinder and step refits, and the Stirling fender panel. See
CANDIDATE_3_0_8_9.txt for the game test notes.

Stage 3 build: 0 warnings, 0 errors. 17 fast offline suites passed on the candidate DLLs
before install; after install the full 26-suite set passed, including body-length 63,588,
recipes 926,195, transitions 6,220, contact frames 5,537, tender 5,140 and the Scotch suites.
Delta now passes from committed code (e0ec526b). Results are in
build/candidate-3.0.8.9/full-offline-validation.txt. All 68 installed package files match the
ZIP and Settings.xml was preserved; the 3.0.8.8 install is backed up under
build/candidate-3.0.8.9/install-backups. Game testing is pending with James.

## 23 November 2026 - Nine measured strips for lengthened boilers

The positive-length stretch width is 1.320 m across nine strips. The original
strip behind the smokebox joint widens toward the handrail standoff. Two new
strips sit forward of the whistle, and three sit between the rear dome and
dynamo. James's widened middle rear strip runs from car Z 2.500 to 2.790 m,
with about 40 mm of clearance to the boiler seam in both detailed LODs.
The nominal texture stretch at +6.883 m drops from 13.2x to 6.2x.

The free exterior whistle cord is stretched continuously from the cab to its
first guide in LOD0 and LOD1. The guide and whistle assembly follow the mapped
barrel, as do the whistle and safety valve steam and audio sources. Native
geometry exports at +6.883 m confirmed the cord placement in both LODs and
the rigid lower brackets within the widened span. The two shortening bays
continue to handle negative length changes.

The Stage 3 build passed without warnings. The focused map fixture passed
63,588 checks and native contact frames passed 5,537. Both sides of the
+6.883 m body are shown in the four-versus-nine Unity renders under
`build/boiler-slice-survey/full-length-render`. Some paint weathering still
elongates inside the strips. In-game appearance and whistle behaviour await
James's verification.

## 23 November 2026: 2-2-2 fenders sample the tender side panel

The fender faces and caps sample the inside of James's marked S282 tender
panel (U .622–.704, V .384–.718). The native tender atlas runs lengthwise in
V, so the mapping keeps its weathering vertical and recalculates tangents for
the normal map. The existing paint lease picks the matching material from
the locomotive's exterior theme, independent of tender coupling. Skins
without a matching tender material, and the exploded model, keep the earlier
locomotive atlas mapping. Other Stirling meshes retain their existing paint.

Stage 3 built cleanly and the private native Stirling validation passed with
the existing paint/recovery fixture. The stock albedo comparison is under
`build/stirling-tender-paint`. Live theme selection and in-game appearance
await James's verification.

## 23 November 2026: centred lead axle on the 2-2-2-2-2 Articulated Triplex

Arrangement 38 advances the single lead axle and both support LODs by
0.179 m, from car Z10.550 to Z10.729. At axle height, the installed Franklin
casing ends at Z10.262 and the native LOD0/1 cowcatcher starts at Z11.194/11.199.
The measured tyre flange leaves 0.081 m on the cylinder side and 0.078/0.083 m
on the cowcatcher side in straight side elevation. The compact 2-4-4-4-0 keeps
its own lead-axle offset and the truckless 0-2-2-2-0 still has no lead truck.

Stage 3 core built with zero warnings or errors. The structural fixture
reproduced the old overlap in side elevation and passed 5,871 checks after
the fix. CompactTriplex passed 19. In-game verification awaits James.

## 23 November 2026: precise boiler stretch strips (3.X.X-dev)

The 3.0.8.8 bands crossed the mapped smokebox joint rivets at car Z
8.809–8.861 m and the lower smokebox bolt at 9.185–9.223 m. The four
lengthening strips now follow James's annotated side render. From the front
they are 9.092–9.159 m (between the lower bolts), 8.390–8.610 m (behind the
joint), 5.928–6.096 m (steam header to bell), and 4.907–5.017 m (bell to
whistle). The boundaries were checked against the stock LOD0/1 normal map on
both sides and the native split-mesh fitting positions. Each strip takes a
share of the extension by width. The two shortening bays still apply to
negative Delta.

The focused fixture reproduced the old joint-rivet stretch at +0.15 m.
A private Unity comparison of the old and revised LOD0 at +3.77 m shows the
lower bolts and rivet rows keeping their shape on both sides. Some underlying
paint and weathering still elongates inside the four strips. Render evidence
is in `build/boiler-slice-precision`. Stage 3 core built with zero warnings
or errors. BodyLength passed 41,150 checks, native BodyRecipes passed 641,023
and native contact frames passed 5,537. In-game visual acceptance awaits James.

## CURRENT — 22 November 2026: 3.0.8.8-indev built, validated and installed (not pushed or published)

Built from 3.X.X-dev at 797f781b: the 26 commits since the installed 3.0.8.7 (a1770cfd),
including the four-slice boiler stretch for lengthened bodies (d959f658), the high-speed
tank setback, a dozen axle/cab/cylinder refits and the 2-2-2 smokebox clone and fender
paint fixes. See CANDIDATE_3_0_8_8.txt for the game test notes.

Stage 3 build: 0 warnings, 0 errors. 17 fast offline suites passed on the candidate DLLs
before install; after install the full 26-suite set passed, now including ScotchGlider
(240), ScotchRods (960), ScotchLinkages (189,412) and AdditionalArrangements (1,954), with
recipes 640,561, transitions 6,220, contact frames 5,537 and tender 5,140. Results are in
build/candidate-3.0.8.8/full-offline-validation.txt. Delta passes only with another
session's uncommitted fixture change in the working tree (unique S282s receive Delta since
84da737a). All 67 installed package files match the ZIP and Settings.xml was preserved; the
3.0.8.7 install is backed up under build/candidate-3.0.8.8/install-backups. Game testing
is pending with James.

## CURRENT — 22 November 2026: 3.0.8.7-indev rebuilt from 84a92aa3, staged and validated (not installed, pushed or published)

The rebuild adds b22c5455 (2-2-2 LocoMeshSplitter smokebox door and lamp clones narrowed) and
a2181b4d (high-speed 2-8-x tanks on the running board; drivers, cab and trailing truck back
1.75 m). Package: release/3.0.8.7-indev/candidate (ZIP SHA256 7B172F59…7D26), also on the Desktop.
Stage 3 build: 0 warnings, 0 errors. It is staged only; the game still has the a1770cfd build below.

The first full run failed recipes ("Approved fleet delta 12") and transitions ("Unexpected
rear-coupling change"): the body-length fixture still had the pre-a2181b4d 2-8-x deltas.
74d1a2ab updates it (DLLs unchanged), and the rerun passed. All 22 offline suites now pass on
this build: recipes 582,118, transitions 6,220, contact frames 5,537, tender 5,140. See
build/candidate-3.0.8.7/full-offline-validation.txt and the release validation-receipt.json.
Delta passes only with another session's uncommitted fixture hunk in the working tree.
The new LocoMeshSplitter clone branch is not exercised offline. Not game-tested.

## 22 November 2026: 3.0.8.7-indev (a1770cfd) built, validated and installed — the build currently in the game

Its build and release folders are now build/candidate-3.0.8.7-superseded-a1770cfd and
release/3.0.8.7-indev-superseded-a1770cfd; the paths under build/candidate-3.0.8.7 below
(validation log, 3.0.8.6 install backup) are in that superseded build folder.

Built from 3.X.X-dev at a1770cfd: every commit since 3.0.8.6 (14de50d2) up to and including the
6-8-6 Easy Rider (4e549298), plus a default-off Easy Rider random-spawn toggle (28b5d34e) and the
54-ID random-lifecycle fixture (8be5085d). See CANDIDATE_3_0_8_7.txt for the game test notes.
The first 3.0.8.7 build (869b2678, without the toggle) was never installed; it is set aside as
build/candidate-3.0.8.7-superseded-869b2678 and release/3.0.8.7-indev-superseded-869b2678.

Stage 3 build: 0 warnings, 0 errors. The 13 fast offline suites passed on the candidate DLLs
before install; after install all 22 offline release suites passed, including recipes (582,118
checks), transitions (6,220), contact frames (5,537) and tender (5,140). Results are in
build/candidate-3.0.8.7/full-offline-validation.txt. Delta passes only with another session's
uncommitted fixture hunk in the working tree. All 66 installed package files match the ZIP and
Settings.xml was preserved; the 3.0.8.6 install is backed up under
build/candidate-3.0.8.7/install-backups. Game testing is pending with James.

Not in this build: b22c5455 (2-2-2 smokebox door and lamp clones) and a2181b4d (high-speed tanks,
drivers, cab and trailing truck moved back 1.75 m), committed by other sessions after it.

## CURRENT — 22 November 2026: Mallet reverser link rod (source checkpoint) and the gear-light bulb (outstanding)

**Reverser link rod (source checkpoint; not built into a package, installed, pushed or published; not game-tested).**
James asked for a rod joining the two reversing gears on the Walschaerts Mallets, copied from the existing reach rod
and moving with them. `WheelRearranger.ReverserLink.cs` adds a second renderer under the front engine's native
`s282_mech_cutoff_rod` (so it inherits the arm's own animation), copies the rod's mesh and LOD0 membership, and binds it
through the existing `DriveRetarget` fixed-endpoint machinery with a new `AddLinkedEndpoint`: the near end is the front
arm pin, the far end follows the origin of the rear engine's own `s282_mech_cutoff_rod` transform, and
`RodRemesher` keeps the pin bosses rigid while the span changes. It applies to ids 37, 41, 42, 43, 45, 46 and 50 (the
layouts that keep the native reach rod, `HasHiddenNativeLinkages`), only while the front valve gear is shown, and is
unwound by `SuspendReverserLinks` straight after `SuspendHiddenNativeLinkages` at the three existing suspend sites in
`WheelRearranger.Conventional.cs`. LOD0 only, as for the cab rod on articulated engines. Franklin layouts (38, 40, 47)
are untouched. Visual only: no simulation, port, save or network state. Also adds `DriveRetarget.NativeMeshOf`.
Validation: new `Validate`-style fixture `evidence/reverser-link-tests/validate.ps1` passes (4,035 checks, 32 cases,
252 poses, worst end error 4 micrometres); `Validate.RodRemesher`, `Validate.ConnectingRods`, `Validate.DriverLayouts`,
`Validate.FourteenSpacing` and `Validate.PacificHudsonValveGear` pass; the full Stage 3 mod compiles with 0 errors in a
scratch output folder. `evidence/hidden-linkages/validate.ps1`, `Validate.LittleBoyLinkages.ps1` and
`Validate.ScotchLinkages.ps1` fail on their source-provenance checks (Scotch fragment / Mallet.cs differing from the
reviewed 46a9a72 / Scotch receipt); those fail the same way on a clean HEAD copy, so they predate this change.
To check in game: both arm pins seat the rod on every Walschaerts articulated engine through a full stroke and on a
curve. The one assumption the fixture cannot test: the rear clone's cab rod is inactive, and the far end reads its
transform; if Unity does not animate that inactive transform, the far end would sit at the rear arm's rest pose.

**Gear-light bulb (24 Nov 2026: source fix committed; not game-tested, not built into a package).** The earlier reading
was wrong about what floats. `[cab lights] - gearlights` holds only the Unity spotlight (it already follows the cab
through `BodyLengthCab`). The visible bulb is a separate renderer, `Static_LOD0/s282_valve_gear_light`, which the
body-length code never moved, so it stayed at its stock position while its housing (a small island in the body mesh,
LMS `s282a_body` LOD0 |X| 1.167..1.218, Y 1.140..1.245, Z .380..513) took the full cab shift `RearShift = -Delta`
under the small-island rule (it bypasses `FixedChassis`). Measured by Codex on the native Mikado in resources.assets
(spotlight child at (1.291, 1.083, .602); bulb drawn centre (1.192, 1.177, .574), Z .516..633) and brought in by
James; I did not re-measure. Fix: `BodyLengthPresentation.Finish` now moves `s282_valve_gear_light` (and an assumed
`_LOD1` twin; a missing node is skipped) by `layout.RearShift`, as for `s282_glass`. Expected bulb error that this
removes: Erie id 43 2.000 m, 4-14-4 id 39 3.770 m, 2-10-10-2 id 46 6.883 m, equal to |Delta|. Super Single (id 36):
shortening carries the housing to Z 2.38..2.52, where `StirlingContactGeometry.ObsoleteLowerBody` deleted it;
`GearLightHousing` now exempts those islands. Its bounds are the measured housing with small margins and may also
keep small rim/mount details; check the Super Single by eye. Validation: full Stage 3 compile 0 errors;
`Validate.BodyLength` and `Validate.BodyDimensions` pass. `Validate.BodyRestore` and `Validate.BodyRecipes` fail at
their native probe with an InvalidCastException in `BodyRestoreProbe.Invoke`; the same error is in a 19 Nov log
and a clean-HEAD run also fails, so it predates this change. No new fixture covers the bulb (the real code needs
a TrainCar and LMS); game check: bulb sits in its housing on the Erie, 4-14-4, 2-10-10-2 and Super Single, and no
stray housing pieces on the Super Single.

## CURRENT — 21 November 2026: 3.0.8.6-indev built, validated and installed

Built from 3.X.X-dev at 14de50d2 with the updates since f5ed369. The seven
wheel-arrangement fixes cover the Atlantic, Reading, Hudson, Prairie, Great
Northern, 4-14-4 and Mogul. The build also includes the Super Single fittings
and paint changes, the radio highlight and refusal messages, and the LOD1
guide-plate fix. See CANDIDATE_3_0_8_6.txt for the game test notes.

The integrated Stage 3 build passed with zero warnings and errors. The candidate
passed all nine targeted offline suites recorded in
build/candidate-3.0.8.6/validation/validation-receipt.json. The release ZIP is
in release/3.0.8.6-indev/candidate with the checksums and install receipt.
All 65 installed package files match the ZIP. Settings.xml and the other
local files were preserved. The existing 3.0.8.5 ZIP was verified against the
previous installation and is the rollback source. Game testing is pending
with James. This build remains local.

## CURRENT — 21 November 2026: 3.0.8.5-indev built, validated and installed (not pushed or published)

3.0.8.5 = 3.0.8.4 + layout session 76f0d21 (native cylinders and straddling lead axles on 4-6-2 / Scotch Glider / 4-6-4;
Hudson main rod on the last driven axle), 79dc005 (4-6-0 reverted), d09a6ed (hideGuidePlate option) + identity f5ed369;
notes CANDIDATE_3_0_8_5.txt. Core 2763842F...0008; package release/3.0.8.5-indev/candidate, SHA
05D4AFC0...5664, 64 files; Desktop copy. Validation (build/candidate-3.0.8.5/final-f5ed369-validation),
all first runs: steam pipes 1,570,599; matrix 5,697; FourteenSpacing 1,437; LittleBoy; connecting rods 1,183,315; ArticulatedGeometry
4,003; BodyLength 13,096; RadioSettings 610; RandomLifecycle 4,566; MP policy 229/219; MP physical 103; LO 1,044 both orders;
BodyRestore 1,946; BodyRecipes 586,560; transitions 6,154; contact frames 5,537; tender 5,140; GuidePlate 12.
Installed at James's request with a verified backup of 3.0.8.3 (113 files) at build/candidate-3.0.8.5/install-backups/
RearrangedS282 before 3.0.8.5-indev 20261121-115612; 64 package files verified; settings preserved; DLL hashes match.

## CURRENT — 21 November 2026: 3.0.8.4-indev built, validated and staged (not installed, pushed or published)

3.0.8.4 = 3.0.8.3 + 0d8e25e (structural test accepts the stock-body 2-10-10-2 frame without a rear slice; James's
3.0.8.3 structural run failed only there, 94/96 running gear, 142/142 body) + identity e5d0a29; notes
CANDIDATE_3_0_8_4.txt. The same session's 44 manual tender moves on Road 41 all passed (drift 0.4..3.6 cm); the morning's
straight-track refusals did not reproduce there. Logs: build/structural-3083-20261121-1052.
Core E23A87A1...2826, bridge B4F0383B...59EC; package release/3.0.8.4-indev/candidate,
SHA CD399D61...A215, 63 files; Desktop copy. Validation (build/candidate-3.0.8.4/final-e5d0a29-validation),
all first runs: steam pipes 1,570,599; matrix 5,696; FourteenSpacing 1,437; LittleBoy; connecting rods 1,183,315; ArticulatedGeometry
4,003; BodyLength 12,856; RadioSettings 610; RandomLifecycle 4,566; MP policy 229/219; MP physical 103; LO 1,044 both orders;
BodyRestore 1,946; BodyRecipes 586,560; transitions 6,154; contact frames 5,537; tender 5,140.
Staged only at James's request: installed mod is still 3.0.8.3. James has more layout tweaks coming.

## CURRENT — 21 November 2026: 3.0.8.3-indev built, validated and installed (not pushed or published)

3.0.8.3 = 3.0.8.2 + dc6d7ad (refusal reason on the radio; every tender refusal logs what it measured: bogie tracks
and positions, track piece length and shortfall, drift in loco axes with tender-rail yaw/pitch, blocking collider, failing
plan; successful moves log distance and drift) + 2e875f4 (another session: 4-8-4 Northern cab over its trailing axles,
Delta[17] 1.79 -> 1.29) + identity aa44dea; notes CANDIDATE_3_0_8_3.txt. Why: James's 3.0.8.2 session refused 11 radio
changes on straight, clear track (6 curve-too-tight at a steady ~5.6 cm/m drift, 3 insufficient clear track, 2 clear the
space); no check was relaxed. Logs: build/radio-refusals-20261121-0806.
Built in this checkout; core E09AB55E...FE70, bridge DC957CA3...C5A2; package
release/3.0.8.3-indev/candidate, SHA 8123CD4F...1BEA, 62 files; Desktop copy. Validation
(build/candidate-3.0.8.3/final-aa44dea-validation): steam pipes 1,570,599; matrix 5,687; FourteenSpacing 1,437; LittleBoy;
connecting rods 1,183,315; ArticulatedGeometry 4,003; BodyLength 12,856; RadioSettings 610; RandomLifecycle 4,566; MP policy
229/219; MP physical 103; LO 1,044 both orders; BodyRestore 1,946; BodyRecipes 586,560 and transitions 6,154 (after syncing the
probe's FleetDelta[17] to 2e875f4); contact frames 5,537; tender 5,140.
Installed with a verified backup of 3.0.8.2 (112 files) at build/candidate-3.0.8.3/install-backups/RearrangedS282 before
3.0.8.3-indev 20261121-100406; 62 package files verified; settings preserved; DLL hashes match the build.
Next: James's log from straight-track radio changes decides which tender check misjudges.

## CURRENT — 21 November 2026: 3.0.8.2-indev built, validated and installed (not pushed or published)

3.0.8.2 = 3.0.8.1 + 1d218ef (2-10-10-2 frame on the stock body) + 1a15e48 (boiler seam rigid) + a0b32d6 (high-speed
2-8-0/2-8-2/2-8-4 hidden on the radio; their UMM spawn options greyed out, kept but never spawned; saved locos and
reapply still load them) + identity 7b58368; notes CANDIDATE_3_0_8_2.txt. Built in this checkout (every build input clean;
other sessions' uncommitted files are validators/evidence not used by this set). Stage 3 0/0; core A0092278...50D5,
bridge 37382467...9DC2; package release/3.0.8.2-indev/candidate, SHA 455894ED...7FE2, 61 files; Desktop copy in
REARRANGED S282 3.0.8.2-indev (hash verified). Validation (build/candidate-3.0.8.2/final-7b58368-validation): steam pipes
1,570,599; structural matrix 5,687; FourteenSpacing 1,437; LittleBoy pass; connecting rods 1,183,315; ArticulatedGeometry
4,003; BodyLength 12,856; RadioSettings 579; RandomLifecycle 4,566; MP policy 229/219 (after the CoreStubs GUI fix);
MP physical 103; LO 1,044 both orders; BodyRestore 1,946; BodyRecipes 586,560; transitions 6,154; contact frames 5,537.
Installed at James's request with a verified backup of 3.0.8.1 (111 files) at build/candidate-3.0.8.2/install-backups/
RearrangedS282 before 3.0.8.2-indev 20261121-003227; 61 package files verified; settings preserved; installed DLL hashes
match the build. The validation receipt gained "passed": true for the installer. Needs in game: everything in
CANDIDATE_3_0_8_2.txt, and a structural run. The legacy AllStandard/Stage2 radio scripts still assume 31 layouts.

## CURRENT — 21 November 2026: boiler course seam kept rigid at every body length (committed; not built for release, installed, pushed or published)

James: the boiler seam and its normal-mapped rivet row just behind the sand dome stretched and squashed with body Delta.
Measured from the LMS body OBJ and LocoS282A_Body_01n: the barrel faces z 3.748..6.380 map u .519..0.3191; the seam
columns u .3262..0.3296 are car z 6.239..6.284, inside the old rear bay 5.65..6.40. It was 0.263 m wide on the 2-10-10-2
(native 0.045) and 0.014 m on the 2-2-2. New BoilerStretch (BodySectionResizer.cs) owns the cuts: band 6.20..6.32
rigid. Lengthening: rear bay 5.65..6.20 takes the dome's existing share, so the dome, its fittings and everything from 6.40
forward are unchanged. Shortening: 5.65..6.20 and 6.32..8.55 shrink in proportion; the sand dome moves up to 4.1 cm
(2-2-2). Every placement reads layout.MapZ, so fittings follow. Saved gadgets/holes in z 5.65..6.40 on an already
converted body may shift along the barrel on their next conversion. The other rivet row (z 4.33) is behind RearCut.
Validated on a Stage 3 core: BodyLength 12,856 (new seam checks across every fleet Delta; reproduction: old bay stretched
the 2-10-10-2 seam > 0.2 m); BodyRecipes full 586,560 (RecipeProbe's independent sand-dome mirror updated; it failed at
7.411/7.370 for id 36 before); transitions 6,154; contact frames 5,537 (first run stopped at the 4 GB fixture limit,
rerun passed); BodyRestore 1,946; Stage 3 0/0. Needs in game: the seam at long (2-10-10-2, 4-14-4) and short (2-2-2) bodies.

## CURRENT — 20 November 2026: 2-10-10-2 stock-body structural failure fixed (committed; not built for release, installed, pushed or published)

James's 3.0.8.1 structural run (22:53, subject L-015): 94/96 running gear, 142/142 body. Only failure: 2-10-10-2 (46),
both tender modes, running-gear stage on the stock body: "S282 frame does not span its measured articulation pin",
local pin z -2.231 against bar frame -1.670..6.477 (561 mm behind). Cause: 10bab5e removed the .6 m FrontExtra.
With a body conversion the frame spans the pin (passed 4 times in the body stage and by hand at 22:54).
Fix: ArticulatedFrameClipper.AllowedFrameEndGap(id) — 47 keeps .10 m, 46 gets .60 m; the front engine then owns the
whole bar frame and the firebox subframe stays boiler-fixed, as on the compact triplex. Other ids unchanged.
ArticulatedGeometry 4,003 (new reproduction: old .10 m rule refuses the reported pin); Stage 3 0/0; StructuralMatrix 5,687.
Needs in game: 2-10-10-2 without body conversion (curves: front bar-frame end swing) and a structural rerun.
Same session's manual refusals (23:22, 23:24) were track-position refusals in BodyLengthTender (tender across two
track pieces; insufficient room in its piece), not this fault; a fresh spawn on the same track refuses too. Not changed:
refusal messages do not name the track or shortfall; BodyLengthPresentation.OnDestroy threw NRE in
BodyLengthNativePlacement.Refresh when the converted loco was deleted (23:23). Logs: build/structural-failure-20261120-2325.

## CURRENT — 20 November 2026: 3.0.8.1-indev built, validated and installed (not pushed or published)

Built at James's request by the small-drivers session (not the usual build session). 3.0.8.1 = 3.0.8.0 + the small-driver
ledger commits 794753e..ebc5d84 (see HANDOVER_SMALL_DRIVERS.md: high-speed 2-8-x 1.82 m drivers; 1.2 m drivers on the
2-6-6-2, Little Boy, 2-6-8-0, 0-8-8-0 and 2-10-10-2 with new cab placements; 4-14-4 rework; 4-12-2 and 0-12-0 native cylinders;
4-10-x static cylinders back to native), the probe FleetDelta mirror (fe9d93e) and identity a91c4f5; notes CANDIDATE_3_0_8_1.txt.
Built from the snapshot worktree s282-3081 at a91c4f5 (Stage 3, 0 warnings, 0 errors); core ECCA7691...8EDE, bridge 1156635F...60DC; package
release/3.0.8.1-indev/final-a91c4f5, SHA A32CF37F...76C5, 60 files; Desktop copy in REARRANGED S282 3.0.8.1-indev. Validation
(build/candidate-3.0.8.1/final-a91c4f5-receipt.json): steam pipes 1,570,599 + actor 11,834; structural matrix 5,687; FourteenSpacing 1,437
and LittleBoy pass; connecting rods 1,183,315; MP policy 229/219; MP physical 103; LO 1,044 both orders (read from result.json: the
known Get-FileHash pipe exit); BodyRestore 1,946; BodyRecipes 547,662; transitions 6,154; contact frames 5,537. The snapshot needed
build/body-length-physical-0.3.0 copied in for the native probes (first runs failed on that, reruns passed). Not run: the 4-12-2
driver-size change (dropped).
Installed with a verified backup of 3.0.8.0 (110 files) at build/candidate-3.0.8.1/install-backups/RearrangedS282 before
3.0.8.1-indev 20261120-222535; 60 package files verified; settings preserved; installed DLL hashes match the build.
Needs in game: every arrangement in CANDIDATE_3_0_8_1.txt (rods, guides, pipes); the 4-14-4 main rod on axle 4 (valve gear still on axle 3);
the high-speed 2-8-x rods at ~3 m; a structural run.

## CURRENT — 20 November 2026: 3.0.8.0-indev built, validated and installed (not pushed or published)

3.0.8.0 = 3.0.7.9 + fleet repair session commits a0093cb..e3c462d (4-8-4
length; 4-10-x, 4-12-2, 4-8-2 Express and 4-14-4 cylinders drawn forward so
the lead bogie straddles them; Mallet rear statics re-mapped; 1.07 m drivers
and longer bodies for 4-14-4 / 0-8-8-0 / 2-10-10-2) + the coupler chain save
fix (bf0fee2). All sessions' work was already on 3.X.X-dev; no other branch
was ahead. Identity 7ff68d2; notes CANDIDATE_3_0_8_0.txt.
Built from the snapshot worktree at 7ff68d2; core 5C6DD65B...08DB; package
release/3.0.8.0-indev/final-7ff68d2, SHA 6F2CD361...E49B. Validation
(build/candidate-3.0.8.0/final-7ff68d2-receipt.json): steam pipes 1,570,599 +
actor 11,834; structural matrix 5,687; FourteenSpacing and LittleBoy pass;
connecting rods 1,183,315; MP policy 229/219; MP physical 103; LO 1,044 both
orders; BodyRestore 1,946; BodyRecipes 547,662; transitions 6,154; contact
frames 5,537. The first recipes/transitions runs failed on the stale probe
FleetDelta mirror (Delta 17/39/46); synced in the evidence commit after
7ff68d2, then both passed.
Installed with a verified backup of 3.0.7.9 (109 files) at
build/candidate-3.0.8.0/install-backups/RearrangedS282 before 3.0.8.0-indev
20261120-193023; 59 package files verified; settings preserved.
Needs in game: 0-8-0 drive away/back and save; the listed layouts and their
steam pipes; a full structural run.

## PREVIOUS — 20 November 2026: coupler chain reset blocked saving; fixed and committed (not built, installed, pushed or published)

James, on 3.0.7.9: after switching L-028 to 0-8-0 and driving a short way,
every save failed ("Committed native body surface/mount changed:
ChainCoupler"); a save at 10:54, right after the switch, had worked. Cause:
DV's ChainCouplerFixPositionBug restores a chain's Awake localPosition on
every OnEnable, and ChainCouplerVisibilityOptimizer cycles chains out of
view beyond 50 m. Any body-length or pilot-moved chain snapped back, and
SaveApplied's AssertCommitted threw, aborting the whole world save. 2.x has
no body checks, so it cannot block saving there, but its 0-x-x pilot chain
can snap back visually.
bf0fee2: NativeChainReset keeps DV's stored point on our mount positions;
pilot moves keep all four mounts while a body is committed; chain/hose
mounts are healed (logged) before save, conversion and contact regeneration;
saving logs instead of aborting on committed-geometry drift (payload is only
the recipe identity); identity mismatch still refuses.
b1f6ae6: -TransitionsOnly had been failing on every core (240 s limit,
stale LMS stub); now 600 s and the probe keeps inner stacks. Full mode never
ran transitions or contact frames; include -TransitionsOnly and
-ContactFramesOnly in future validation sets.
Validated on 5ac13f8 + these files (not on the large-drivers/lengths commits
since 5ac13f8): transitions 6,154 (3.0.7.9 core fails at 19), contact frames
5,537, BodyRecipes 547,662, BodyRestore 1,946, LO 1,044 both orders, MP
physical 103. Far-from-origin (50ab46d, 3.0.7.7) has not recurred in the
19-20 Nov logs. Next build must revalidate the combined head.

## PREVIOUS — 19 November 2026: 3.0.7.9-indev fixes the 3.0.7.8 structural failures; built, validated and installed (not pushed or published)

James's 3.0.7.8 structural run (subject L-028, Road 41, about 700 m radius)
failed:
- 8 running-gear cases (4-10-0/2/4 and 4-8-2 Express, plain and powered
  tender): "Measured steam route has no room for a round elbow". The 1.2 m
  set-back (e55dd47, 6780e38) takes the cylinders off the original pipe
  (z 9.34-9.65), onto the fallback branch cut at 1.72 m, with too little drop
  for two elbows. Fixed in 4c2925f: SteamPipePresentation.DirectCut tries cuts
  1.72/1.85/2.0/2.15/2.3 m and keeps the first that builds (1.72 first, so
  existing fits are unchanged). Validate.SteamPipes gains six strict
  set-back poses (chest 1.523/1.668 m at z 8.2); 3.0.7.8 code fails them with
  the in-game message.
- Body suite stopped at case 7, 2-2-2 -> 4-14-4: "This curve is too tight".
  The 4-14-4 Delta rose to 3.05 (faa0530), so the tender moves 5.05 m; the
  fixed 5 cm coupling-drift limit refused a near-straight curve. Fixed in
  2dc73be: BodyLengthTender.CouplingDriftLimit = max(5 cm, 2 cm/m), and the
  refusal reports drift, move and limit. TenderProbe curved-track cases with
  the pair on the arc: R700 5.05 m 7.5 cm (now converts), R700 3.05 m 4.1 cm,
  R2000 2.6 cm; R150 5.05 m (34.9 cm) and R150 1 m (5.6 cm) refuse.
Identity 5ac13f8; notes CANDIDATE_3_0_7_9.txt. Built from the snapshot
worktree at 5ac13f8; core 2F15283B...63A5, bridge 397924A5...2339; package
release/3.0.7.9-indev/final-5ac13f8, SHA EC23A155...7471. Validation
(build/candidate-3.0.7.9/final-5ac13f8-receipt.json): steam pipes 1,570,599 +
actor 11,834; structural matrix 5,687; BodyRecipes 547,662; BodyRestore 1,946;
LO lifecycle 1,044 both orders; MP physical 103; MP policy 229/219;
connecting rods 1,183,315.
Installed with a verified backup of 3.0.7.8 (108 files) at
build/candidate-3.0.7.9/install-backups/RearrangedS282 before 3.0.7.9-indev
20261119-214226; 58 package files verified; settings preserved.
Needs in game: full structural rerun (96 + 142) and a look at the steam pipe
on the four set-back arrangements (higher cut shows less original pipe).

## PREVIOUS — 19 November 2026: 3.0.7.8-indev built, validated and installed (not pushed or published)

3.0.7.8 combines the three fleet repair sessions on 3.0.7.7: 0.3.0-dev at
d142535 (lengths and small-driver commits, which shared this checkout) plus
branch large-drivers d8635b4, merged on branch fleet-repair-integration
(worktree ../rearranged-s282-integration) as 295d798. The two conflicts
(WheelRearranger.Conventional.cs, FleetRules.cs) were resolved by keeping both
sides. Identity b9a0cd2; tester notes CANDIDATE_3_0_7_8.txt.
Stage 3 0 warnings/0 errors; core 64F28797...2D88. Package
release/3.0.7.8-indev/final-b9a0cd2, SHA 0721FA5D...0E4D; Desktop copy in
REARRANGED S282 3.0.7.8-indev. Validation (build/candidate-3.0.7.8/
final-b9a0cd2-receipt.json): structural matrix 5,687; full BodyRecipes 547,648;
BodyRestore 1,946; LO lifecycle 1,044 in both orders; MP physical 103; MP
policy core 229 / bridge 219; connecting rods 1,183,315.
The native recipe probe's approved delta table (PhysicsProbe.FleetDelta) was
stale after the sessions' Delta changes (24-26, 30-32, 39, 48, 50) and refused
id 24; updated in 13f2214 (evidence only).
Installed with a verified backup of 3.0.7.7 (107 files) at
build/candidate-3.0.7.8/install-backups/RearrangedS282 before 3.0.7.8-indev
20261119-210203; 57 package files verified; settings preserved.
Branches are not yet merged back: 0.3.0-dev and large-drivers are unchanged;
fleet-repair-integration holds the combined line.
Needs in-game acceptance of the repaired arrangements listed in the notes.

## PREVIOUS — 19 November 2026: 3.0.7.7 review fixes to load seating (committed, not in a build)

A read-only review of 3.0.7.7 raised six points; each was checked against source:
1. Local collision-pose check assumes prefab [colliders] is identity: true for
   the measured native prefab ([colliders] and [collision] identity in
   native.json). RecipeProbe now asserts it. No production change.
2. BodyLengthLoadSeating near-track-end sign flip inverted a correct sign
   (clamped forward probe). Now probes backwards within 5 cm of the end and
   inverts. Previously masked by the overhang refusal.
3. Apply was not atomic. Seat now reverts every touched car and bogie (pose,
   rigidbody, SetTrack to the saved span) on any failure, then rethrows; the
   SeatAll log says the group was returned. New TenderProbe case injects a
   SetTrack failure on the second car: the 3.0.7.7 DLL fails it (tender left
   0.95 m off its saved span); the fixed core passes, and a retry seats.
4. Two partner candidates in range: accepted; skip-not-guess retained.
5. Seating needs a saved body payload: confirmed. CANDIDATE_3_0_7_7.txt now
   says saves from 3.0.3+ are re-seated, and a loco saved with no length change
   loads at stock length until converted again. (The installed 3.0.7.7 package
   carries the earlier wording.)
6. Coverage gaps remain in-game checks; no two-body-loco chain test yet.
Fixed core (Stage 3, 0 warnings/errors): full BodyRecipes 547,503 (run alone:
parallel probe runs collide on a shared .obj), BodyRestore 1,946, LO lifecycle
1,044. The seating cases run only in full BodyRecipes mode, not -TenderOnly.
Needs a 3.0.7.8 build to reach players.

## PREVIOUS — 18 November 2026: 3.0.7.7-indev built, validated and installed (not pushed or published)

Identity e044c14 (Info.json, both projects, Build.BodyLength.ps1,
CANDIDATE_3_0_7_7.txt) on 3.0.7.6 plus load-time tender seating (468e1d1) and
the far-from-origin collision check fix (50ab46d). Built from a clean detached
snapshot of e044c14: Stage 3 0 warnings, 0 errors; core 0531D182...C9F2.
Package release/3.0.7.7-indev/final-e044c14, SHA 46B6DE66...4D3E; Desktop copy
in REARRANGED S282 3.0.7.7-indev. Validation (final-e044c14-receipt.json):
LO lifecycle 1,044 both orders; MP physical 103; MP policy core 229 / bridge
219; structural matrix 5,687; connecting rods 1,183,315; full BodyRecipes
547,486; BodyRestore 1,946.
Installed with a verified backup of 3.0.7.6 (106 files) at
build/candidate-3.0.7.7/install-backups/RearrangedS282 before 3.0.7.7-indev
20261118-225352; 56 package files verified; settings preserved.
Needs in-game acceptance: full structural rerun (96 + 142), an older save with
lengthened locos (tender seating), and a conversion a few km from the origin.

## PREVIOUS — 18 November 2026: far-from-origin collision check fixed (committed, not in a build)

James's 3.0.7.6 structural run stopped at body case 104/142: 2-2-2-2-2 -> 2-6-6-2
and its rollback were refused with "Native collision transform differs from its
template: [colliders]/[collision]/front"; running gear 96/96 and body cases
1-103 passed at the fleet-rule lengths. No code moved the box.
BodyLengthRecipe.Validate compared the box pose through world space
(root.worldToLocal * box.localToWorld) with a .0001 tolerance; at the loco's
z~668 m the float round trip alone exceeds that. Measured in the Unity probe
with the 3.0.7.6 DLL: an untouched box refused at 11 cm from the recorded pose
(1.03e-4); untouched-box refusals 2/1,500 poses at ~0.7 km, 785/1,500 at
~2.8 km, 1,208/1,500 at ~5.6 km. The same check guards save restore and every
body conversion, so far-out players could see refused conversions/restores.
Fix: compose local TRS up to the root (world fallback only if not a
descendant); the error now reports the measured difference.
New RecipeProbe case (runs in every mode): 4,501 world poses incl. the
recorded one all validate; 1 mm moves, 0.1 deg rotation and a moved parent are
still refused. Fixed core (Stage 3, 0 warnings/errors, built from e53d2c4 +
this fix): full BodyRecipes 547,486; BodyRestore 1,946. Needs a 3.0.7.7 build
with the 468e1d1 tender seating fix, then a full in-game structural rerun.

## PREVIOUS — 18 November 2026: 3.0.7.6-indev installed; load-time tender seating committed (468e1d1, not in a build)

Installed 3.0.7.6-indev at James's request (22:11 UTC): verified backup of
105 files at build/candidate-3.0.7.6/install-backups/RearrangedS282 before
3.0.7.6-indev 20261118-221117; 55 package files verified; settings preserved;
core 76EEBD2C...9D5E. The first attempt was refused before any change because
the receipt JSON had an invalid escape; it was fixed and rerun.
Then 468e1d1 added load-time seating (BodyLengthLoadSeating). A save stores only the recipe
identity, so a recipe whose length changed restores at its new length while
the saved tender sits at its old place. Native reconnection (decompiled
Coupler) couples only within 1.5 m and does not resolve an overlap.
BodyLengthLoadSeating (in the RestoreCarConnections prefix, once, after
VerifyAll) moves each restored loco's saved-coupled rear group along its
track to the native 0.2/0.3 m joint distance. It never fails a load.
Validation: full BodyRecipes 542,978 (new seating cases: Mogul 0.75 m
overlap, Scotch 1.0 m overlap, 2-8-0 0.93 m gap, chain, no-op, unattached,
track end); BodyRestore 1,946; LO lifecycle 1,044; Stage 3 build 0 warnings,
0 errors. Not covered offline: the occupied-track refusal and a real stale-save
load. The installed 3.0.7.6 does NOT include this fix: James should use a
fresh save for structural testing until a 3.0.7.7 build is installed.

## PREVIOUS — 18 November 2026: 3.0.7.6-indev built and validated (not installed, pushed or published)

James asked to build 3.0.7.6. Identity f018fe5 (Info.json, both projects,
Build.BodyLength.ps1, CANDIDATE_3_0_7_6.txt) on top of the fleet-rule commits.
Built from this checkout: every Build.BodyLength.ps1 input was clean and
matched the commit; the 22 unrelated uncommitted files are not inputs.
Stage 3: 0 warnings, 0 errors. Core 76EEBD2C...9D5E, bridge 785AA34B...BC20.
ZIP release/3.0.7.6-indev/candidate/REARRANGED S282 B99 FORK 3.0.7.6-indev.zip,
AD6860A0...9B2A, 55 entries, no backslash entries, no nested archives; copied
to the Desktop 3.0.7.6-indev folder. Candidate validation: LO lifecycle 1,044
in both orders, MP physical 103, MP bridge 219, structural matrix 5,687 with
the fleet rules. On the same source: ConnectingRods 1,183,315, full
BodyRecipes 542,931. The LO and MP-physical scripts' final piped
Get-FileHash fails on Windows PowerShell 5.1, so their results were read
from each probe's result.json. Receipt:
build/candidate-3.0.7.6/final-f018fe5-receipt.json.
Installed is still 3.0.7.5 (core C93344D4...034C, verified unchanged). No
game launch. James decides on install; he tests in game.

## PREVIOUS — 18 November 2026: fleet appearance rules applied to all modelled arrangements (committed, not built/installed)

James reviewed the 29-shot 3.0.7.5 batch and set fleet rules: no drivers under
the cab, and drivers stop near the cab front; trailing trucks at least 40 cm
behind the drivers, at most half a single axle (no deeper than the stock
2-8-2, 0.30 m) or one axle of a pair under the cab, and reaching the cab
front; no leading truck behind the cylinders. He asked for one careful batch.
Commits: 9f0dbfe (FleetRules model), 4bca6d6 (conventional engines and
articulated bodies), b144009 (articulated trailing gaps; rules enforced).
- evidence/structural-matrix-tests/FleetRules.cs models every arrangement in
  car z. Conventional engines come from constants read back out of
  WheelRearranger*.cs; articulated ones from the 3.0.7.5 Player.log layouts,
  shifted by later source changes. Validate.StructuralMatrix.ps1 enforces
  the rules and writes fleet-rules.json. Not modelled: 2-4-4-2, 4-4-4-4,
  2-2-2, 2-6-2. Check those in game.
- What moved:
  - Trailing trucks moved back in five shared methods plus the Scotch
    Glider; the articulated trucks use the new MalletTrailingGap .41 and the
    4-14-4 trailing limit is -3.905.
  - Lead bogie: the rear axle comes forward on the 4-6-0/4-6-2/4-6-4/Scotch
    Glider (ApplyScaledLeadBogie).
  - Mogul main-rod spacing -0.30.
  - Body deltas changed for about 25 arrangements. No shipped body recipe
    was removed (new check), so old saves still load.
  - The 2-6-6-0's 10 cm cab overlap and the 0.31 m Reading/Pacific axle
    placements from earlier today were superseded by the rules.
- Validated: Stage 3 build 0 warnings, 0 errors; StructuralMatrix 5,687;
  ConnectingRods; DriverLayouts; ScotchGlider/Linkages/Rods;
  ExpressMountain; LittleBoy; CompactTriplex(+Pins); Fourteen spacing and
  renderer; FranklinOutlets; RearDriverFollowers; StructuralReadiness;
  RestoredFeatures; BodyRecipes physics 7,562; full BodyRecipes 542,931
  (its body and tender probes now read production deltas instead of a
  hard-coded table).
- Already failing or cannot run here: ScotchDispatch (MoveArrangementPilot
  stub missing since 5f0d33e), BodyTransitionChecks and RendererLifetime
  (removed members), AllStandard and FrontCouplingMounts (Add-Type C# 5 on
  Windows PowerShell 5.1), and the integration validators that need
  runtime-trial 1.4.4/1.13.0/1.22.4/1.23.0 DLLs.
- Also found in the 3.0.7.5 log, not fixed: "Attached-tender body conversion
  39 -> N refused: Required native body contact was destroyed" (9 times).
- Still open, not done: wheel-size increases instead of body changes;
  articulated engine-to-cylinder contact (MalletEngineGap 0.1 vs the
  accepted 2-6-6-2's 0.15); tall lifting arm on the 2-4-0/2-6-0/4-4-2.
- Next: build 3.0.7.6 when James decides; he tests in game. Not pushed.

## PREVIOUS — 18 November 2026: 3.0.7.5-indev built, validated and installed (not pushed or published)

Built from 3f75a9c (3.0.7.5 identity 0620d4e, the 13 arrangement commits
5b677dd..6f4dedf, and tester notes in CANDIDATE_3_0_7_5.txt) in a clean
detached snapshot worktree, because a concurrent session shares this folder.
Stage 3: 0 warnings, 0 errors. Core C93344D4...034C.
Package: release/3.0.7.5-indev/final-3f75a9c/REARRANGED S282 B99 FORK
3.0.7.5-indev.zip, 54 files, SHA 518E5574...D8BE; Desktop copy replaced the
earlier stage-0620d4e ZIP (that staged package remains in release/).
Validation (build/candidate-3.0.7.5/final-3f75a9c-receipt.json): LO lifecycle
1,044 in both orders; MP physical 103; MP policy core 229 / bridge 219;
structural matrix 5,611; connecting rods 1,183,315. The snapshot needs the
ignored evidence fixtures (39 files under evidence/) and the native-drive
player/bootstrap inputs copied in before these validators run.
Installed with a verified backup of 3.0.7.4 (97 files) at
build/candidate-3.0.7.5/install-backups/RearrangedS282 before 3.0.7.5-indev
20261118-140730; 54 package files verified, settings preserved.
Needs in-game acceptance: the full 142-case structural body run and a look at
each of the 13 changed arrangements, in particular crosshead/guide clearance
on the 2-4-0 and 4-4-0. The 2-2-2 smokebox front not narrowing with the
boiler is not a mod bug (James, 18 Nov 2026): it comes from the Cruz loco
smokebox appearance, and James will warn players about the visual mismatch.
No code change planned.

## PREVIOUS — 18 November 2026: 4-6-2 Pacific body +0.55 m, trailing truck just under the cab front (committed, not installed)

James's screenshot: move the Pacific's cab back so the trailing truck is just
under its front. Both truck options (For6Coupled / For6CoupledVanilla) put
the axle at rear bogie -3.1, car z0.10; at -0.5 m it was 1.36 m behind the
cab front. Fix: delta -0.5 -> +0.55 m, axle now 0.31 m behind the cab front
(as on the Reading, which James accepted). The StructuralMatrix check covers
both truck options: it failed before and passes after. Native physics probe:
7,127 checks passed, boiler 18,039 L. Stage 3 build: 0 warnings, 0 errors.
The Scotch Glider 4-6-2 (id 49, -0.5 m) was not changed. Needs in-game
acceptance.

## PREVIOUS — 18 November 2026: 4-4-4 Reading body +0.95 m, only the rear trailing axle under the cab front (committed, not installed)

James's screenshot: on the 4-4-4 he wants only the rear trailing axle just under
the front of the cab. The truck (ShowFourTrailingWheelsFor4Coupled: axles
z1.15/-0.30, radius .442) cannot move forward: it is 0.21 m from the rear
driver tyre (z1.798). Fix: body -0.5 -> +0.95 m (cab back by the 1.45 m
truck wheelbase). The rear axle is now 0.31 m behind the cab front, the
position the front axle had; the front wheel clears the cab. This is my
interpretation of the request; adjust the delta if James meant a different
spot.
The new StructuralMatrix check reads the truck positions from source. It
failed before (1.756 m) and passes after. Native physics probe: 7,127 checks
passed, boiler 18,811 L, after making its repair-fill comparison relative
(0.001 L absolute at about 14,000 L is one float step; it failed with
identical printed values). Stage 3 build: 0 warnings, 0 errors. Needs
in-game acceptance.

## PREVIOUS — 18 November 2026: 4-4-0 drivers 0.36 m forward; rear driver no longer clips the cab (committed, not installed)

James's screenshot: the 4-4-0's rear driver clipped the cab. It shares the
2-4-0's Show4Drivers layout (scale 1.42 at z-3.935), with no pitch and no
spacing: rear tyre at z1.798 against the -1 m cab front at z1.956 (0.16 m
overlap). Fix: the same mechanism as the 2-4-0, main-rod spacing 0 -> -0.36 m
(drivers forward, shorter main and radius rods; cylinders, guides, piston
and crosshead fixed). Body unchanged at -1 m; cab gap now 0.20 m. The front
driver tyre (z6.84) still clears the leading bogie's rear wheel (~z8.09).
Validation: ConnectingRods failed before (0 vs -0.36) and passes after with
1,183,315 checks (the 4-4-0 cases now exercise the retarget): main-pin YZ
0.36 mm, radius-hinge 0.32 mm, crosshead hold 0, no new LOD escape.
StructuralMatrix cab gap for id 0 passes, DriverLayouts 26,181, Stage 3 build
0 warnings, 0 errors. Needs in-game acceptance.

## PREVIOUS — 18 November 2026: 2-6-6-0 body +1.71 m, cab overlaps rear driver by 10 cm (committed, not installed)

James's screenshot: move the 2-6-6-0's cab back until it overlaps the
rearmost driver by only 10 cm. MeasureBigMallet places that tyre's rear edge
at z-0.855 (rear bogie 3.2 - 3.7 - .355; matches the logged layout: last
driver -0.22, 1.26 m drivers). At +0.5 m the cab front (z0.456) overlapped by
1.31 m. Fix: delta +0.5 -> +1.71 m, cab front z-0.754. The StructuralMatrix
cab check now allows negative (overlap) targets and covers id 45: it failed
before (-1.311) and passes after. Native physics probe: 7,127 checks passed,
boiler 20,277 L. Stage 3 build: 0 warnings, 0 errors. Rear overhang behind the
last driver grows to about 2.2 m. Needs in-game acceptance.

## PREVIOUS — 18 November 2026: 2-4-0 drivers 0.36 m forward with shortened motion; body back to -1 m (committed, not installed)

James chose the shorter motion over the -0.5 m body. Measured native motion
(drive-local): the crosshead node travels z8.489..9.157, its mesh reaches
z7.300 at back-stroke, and it runs outboard at x1.03..1.15 (the wheels and
crank bosses reach |x| <= 1.013). The expansion link (y1.6-1.9) moves with
the drivers, well above the crosshead (y0.47-0.95). Nothing therefore stops
the driver group moving forward relative to the fixed cylinders, guides,
piston, crosshead and valve spindle; DriveRetarget shortens the main and
radius rods.
Change: ClampDriverGroupRearwardMetres now allows -0.40..+0.25 m; the 2-4-0
spacing is -0.36 m (was +0.14 m), body delta back to -1 m. Rear driver tyre
at z2.158 against cab front z1.956: a 0.20 m gap. The Stage 2 runtime check
now expects rod retargets for any non-zero spacing (was > 0).
Validation: Validate.ConnectingRods.ps1 repaired separately (guard reviewed,
oil-cup type stubs). It failed with the new expectation on the old source
(0.14 vs -0.36) and passes after: 905,299 checks. Main-pin-to-crosshead YZ
error 0.36 mm, radius-hinge error 0.32 mm, crosshead hold error 0, no new
LOD escape, 373,248 rod faces not folded. StructuralMatrix cab gap passes;
DriverLayouts 26,181; native physics probe 7,127; Stage 3 build 0 warnings,
0 errors. Not checked: in-game look of the shorter rods and the front driver
tucked further under the guides. Needs in-game acceptance.

## PREVIOUS — 18 November 2026: 2-4-0 body -0.5 m, cab no longer clips the rear driver (superseded the same day by the entry above)

James's screenshot: the 2-4-0's cab clipped the rear driver; he asked for a
20 cm gap. Driver 3 (Show4Drivers 1.42 at z-3.935, then .14 m rearward
main-rod spacing) is at z2.669, radius 1.011; at -1 m the cab front (z1.956)
overlapped the tyre by 0.30 m. Fix: delta -1 -> -0.5 m, leaving a 0.20 m gap.
The cab-gap check now takes a target per arrangement and covers id 35: it
failed before (-0.298 m) and passes after. Native physics probe: 7,127 checks
passed, boiler 16,013 L. Stage 3 build: 0 warnings, 0 errors.
James also asked about shortening the crosshead, guide, piston and main rod
to bring the drivers forward. ApplyConnectingRodSpacing moves the driver
group and DriveRetarget re-lengthens the main and radius rods (it can also
shorten them), but the spacing is clamped to 0..0.25 m rearward. The guides,
cylinders and piston stay static. The screenshot shows the guide's rear
bracket already at the front tyre, so moving the drivers forward needs a
new shortened guide, crosshead and piston fitting. Not implemented; awaiting
James's decision. Needs in-game acceptance.

## PREVIOUS — 18 November 2026: 2-12-0 body +0.67 m, cab 30 cm behind rear driver (committed, not installed)

James's screenshot: give the 2-12-0 the same 30 cm cab-to-driver gap. Its
sixth driver (drive group .84 at z+1.1) is at z1.184, radius .598, so at +2 m
the cab front was 1.63 m behind the tyre. Fix: delta +2 -> +0.67 m, leaving
a 0.30 m gap. The low ashpan point clears the tyre by about 3 cm on the
native mesh, so watch for that in game. The cab-gap check now covers id 28:
it failed before and passes after. Native physics probe: 7,127 checks
passed, boiler 18,271 L. Stage 3 build: 0 warnings, 0 errors. Needs in-game
acceptance.

## PREVIOUS — 18 November 2026: 2-10-0 Decapod body +0.32 m, cab 30 cm behind rear driver (committed, not installed)

James's screenshot: move the Decapod's cab to 30 cm behind the rear driver.
The fifth driver is at z1.650, radius .712, so at +1 m the cab front was
0.98 m behind the tyre. Fix: delta +1 -> +0.32 m, leaving a 0.30 m gap. The
StructuralMatrix cab-gap check now covers id 21: it failed before and passes
after. Native physics probe: 7,127 checks passed, boiler 17,595 L. Stage 3
build: 0 warnings, 0 errors. Hidden-part overlap on the native mesh is no
worse than before. Needs in-game acceptance.

## PREVIOUS — 18 November 2026: high-speed 2-8-4 trailing truck 45 cm behind the drivers (committed, not installed)

James asked for the high-speed 2-8-4's trailing truck 45 cm behind the
drivers, tyre to tyre. It was 0.93 m: rear big driver tyre at z1.961; pony
axle radius .354 on the rear bogie at z3.2. ShowFourTrailingWheelsForBig8Coupled
(used only by s284Big) now places the axles at -2.04/-3.22 and the frame at
-0.02, all 0.48 m forward; wheelbase and frame offset are unchanged. Gap
0.448 m. The new StructuralMatrix check failed before and passes after.
Stage 3 build: 0 warnings, 0 errors. The optional Delta trailing-truck visuals
position themselves from the live axles. Needs in-game acceptance.

## PREVIOUS — 18 November 2026: high-speed 2-8-0 body shortened to -0.7 m (committed, not installed)

James's screenshot: the high-speed 2-8-0 needs the cab about 30 cm behind the
rear driver. Its big rear driver ends up at z2.752 (radius .790; 1.11
clearance scale with the front driver held), so at 0 m the cab front was
1.01 m behind the tyre. Fix: delta 0 -> -0.7 m, leaving a 0.31 m gap. This
arrangement now has a body recipe; before it had none. The StructuralMatrix
cab-gap check now covers it: it failed before and passes after. Native
physics probe: 7,127 checks passed, boiler 15,628 L. Stage 3 build: 0
warnings, 0 errors. Hidden-part overlap on the native mesh is no worse than
at stock length. Needs in-game acceptance.

## PREVIOUS — 18 November 2026: 0-8-0 body shortened to -1.25 m (committed, not installed)

James's screenshot: the 0-8-0 was a little long; he wants the cab just behind
the last driver. At -0.5 m the cab front was 1.03 m behind the rear tyre
(native: rear driver z3.200, radius .712, cab front z.956). Fix: 0-8-0 delta
-0.5 -> -1.25 m, leaving a 0.28 m gap. -1.5 m would push low firebox
geometry about 0.27 m into the tyre (native-mesh estimate; replacement parts
not separated). A new StructuralMatrix check (gap 0..0.3 m) failed before
and passes after. Native physics probe: 6,982 checks passed, boiler
14,566 L. Stage 3 build: 0 warnings, 0 errors. Needs in-game
acceptance. The 2-8-0, 4-8-0, 2-6-0 and 4-6-0 use the same rear driver,
with gaps of 0.5 to 1.5 m; they were left unchanged.

## PREVIOUS — 18 November 2026: 4-6-4 Hudson body stretched +1 m (committed, not installed)

James's screenshot: the 4-6-4 Hudson's trailing truck sat under the cab.
Cause: the Hudson's body delta was 0 m, but it uses the 4-8-4 Northern's
trailing truck (z -2.7/-3.7), and the Northern is stretched +1 m. Fix:
`BodyPhysicsProfile` Hudson delta 0 -> +1 m (boiler 18,907 L, coupling 14.56 m).
New `Validate.StructuralMatrix.ps1` check: failed before the fix (rear axle
-3.7 m) and passes after. Native physics probe (BodyRecipes -PhysicsOnly)
passed 6,982 checks. Stage 3 build: 0 warnings, 0 errors. Hudsons saved before this change
should keep the stock body until the 4-6-4 is reselected (not tested). Not installed or pushed; needs
in-game acceptance. The 4-4-4 Reading's truck (z -3.5, body -0.5 m) looks
like the same fault; it was not changed without a screenshot.

## PREVIOUS — 18 November 2026, 10:16 UTC: 3.0.7.4-indev installed

James authorized installing the 3.0.7.4-indev candidate. The installed mod is now
3.0.7.4-indev: core 6DF60000...AAD0, bridge C32C552D...40AC. All 53 package files
hash-verified; Settings.xml and 26 other non-package files unchanged (80 total).
Previous 2.1.2 install (65 files) backed up and verified:
`build/candidate-3.0.7.4/install-backups/RearrangedS282 before 3.0.7.4-indev 20261118-101603`.
The 2.1.2 (4-14-4 fix) ZIP is also a rollback. An earlier 10:15 backup folder
from a refused first attempt is an identical duplicate.
The first attempt was refused before any file changed: Build.BodyLength.ps1's
Compress-Archive under Windows PowerShell 5.1 wrote backslash entry names. The
ZIP was repacked from the same staging folder with forward slashes; all 53
member hashes are identical. New ZIP 7B0855DE...D38E (release + Desktop); receipts
updated with a zipRepack note. Build.BodyLength.ps1 still uses Compress-Archive:
fix it or repack before the next install.
Receipt: build/candidate-3.0.7.4/final-build/install-receipt.json (also beside
both ZIPs). No game launch, save use, push or publication. James to test using
CANDIDATE_3_0_7_4.txt and OWNERSHIP_STORAGE_MP_3_0_7_3.txt.

## PREVIOUS — 17 November 2026, 21:40 UTC: 3.0.7.4-indev candidate built

James asked for a 3.x candidate. 3.0.7.4-indev = HEAD 259e114 (3.0.7.3 plus the
16 Nov merged 2.x fixes) with only the version identity bumped in Info.json,
both csproj files and Build.BodyLength.ps1, plus tester notes
CANDIDATE_3_0_7_4.txt. These edits are uncommitted.
Build: Stage 3, 0 warnings/errors. Core 6DF60000...AAD0, bridge C32C552D...40AC.
ZIP `release/3.0.7.4-indev/merged-2x/REARRANGED S282 B99 FORK 3.0.7.4-indev.zip`
(first 8E3336BA...A55C; repacked 7B0855DE...D38E, see above), copied to the Desktop 3.0.7.4-indev folder; 53 files.
Fresh on candidate DLLs: LO lifecycle 1,044 in both orders, MP physical 103.
Fresh on source: MP policy core 229/bridge 219, Mountain 40, 4-14-4 renderer 312.
LO/MP-physical scripts pipe strings to Get-FileHash, which fails on Windows
PowerShell 5.1 (no pwsh here); they were run through a scratchpad shim.
Receipt: build/candidate-3.0.7.4/validation-receipt.json. The installed mod is
still 2.1.2 (verified unchanged during the build). Not installed, committed,
pushed or published; no game launch. Gameplay acceptance remains James's.

## CURRENT — 17 November 2026, 21:00 UTC: 2.1.2 with 4-14-4 fix installed

James asked to roll the 4-14-4 fix into 2.1.2 and install it. Only the core
changed: the verified 6e27129 candidate D03B0766...ECEB54 replaced 20CE75DA...
Bridge 7250E737..., Info.json and the other 36 package files are byte-identical
to the 2.1.2 ZIP (AA8467CD...). Fresh checks: 338-check renderer/seat regression
on 6e27129 source; compiled scope = 3 methods + one field, 1,415 unchanged.
Package `build/release-2.1.2-fourteen/REARRANGED S282 B99 FORK 2.1.2 (4-14-4 fix).zip`
(3D8951B3...35375, local/ignored). All 38 installed files hash-verified;
Settings.xml and 27 non-package files unchanged. Before install, the files
matched AA8467CD... exactly, so that ZIP is the rollback; no duplicate backup.
Receipt: `build/release-2.1.2-fourteen/install-receipt.json`. No game launch,
save use, push or publication. The Codex 2.x worktree was not touched; its
handover still says 6e27129 is uninstalled. Release copy/changelog not updated.
Game check: 4-14-4 -> 2-2-2 -> 4-14-4, rear cups present and no big-end error.

## Core-policy suite repaired (17 November 2026, later)

`Validate.Multiplayer.ps1` passes fresh against the current 0.3.0-dev source
(test-only change; no production edits). Bridge: 219/26, original assertions
unchanged, Bridge.Physical replaced by explicit no-ops. Core: 229/24. The core
compiles the real MultiplayerSync.Physical.cs with pass-through body, boiler and
mass doubles. Those doubles cover conventional cars only and refuse payloads.
Assertion changes, each commented in CoreProgram.cs:
- BeginHost revision 1 baseline: expected revisions shift by one.
- The second car has its own captured profile.
- Owned refusal must cite restoration.
- The fleet request is now checked; it was silently stale.
- Host states carry PhysicalJson. Hand-built invalid states carry a valid one
  and fail only on their target field. Eight physical-profile rejections added.
- Fixture Tick models native replica Materialize. New PhysicalReplicaGate
  (with that model off) covers: no apply without materialization, settings-only
  apply, waiting for rebuild, epoch/GUID/canonical refusal, and no host
  materialization.
Removing the production gate fails that case (mutation check).
Physical bodies, real transport and native spawning are not covered here.
Reports: `build/core-suite-20261117/{core,bridge}-validation.json`.

## PREVIOUS — 17 November 2026: 4-14-4 oilcup trigger traced

The 2.1.2 `CreateBigEndCup` "no visible coupling-rod bearing" error on s4144 is
the 4-14-4 -> 2-2-2 -> 4-14-4 renderer defect. The 2.1.2 prototype left the lazy
seven-axle rod hidden, and OilCupSeat skips disabled renderers. Offline, old
2.1.2 source reproduces "bearing rejected at -4.65". 2.x fixes it at `6e27129`
(not installed). 3.x is already covered: the merge fixture passes 312 checks,
including the seat check. No production change; gameplay confirmation remains.
See OILCUP_4144_TRIGGER_2026_11_17.md. Nothing built, installed or committed.

## PREVIOUS — 16 November 2026: recent 2.x fixes committed in 3.x

James requested merging recent 2.x fixes and describing them before committing.
Read MERGE_2X_FIXES_2026_11_16.md for the concrete scope and validation limits.
Source tip6e27129 was reviewed against target0.3.0-dev HEADbaea311. Imported:
Mountain alternate-small-wheel trailing axle; native-livery steam-pipe finish,
live paint and explosion recovery; LO cold-manager and nested-deletion safeguards.
Existing3.x general renderer ownership already covers the2.x4-14-4 renderer fix;
earlier audit/Franklin/fleet/ownership/oil-save fixes are also represented.

One independent reviewer checked scope and final five-file production diff.
One integrated Stage3 core/bridge build passes, zero warnings/errors. Offline:
Mountain40, steam geometry1,570,599/presentation10,046, renderer lifecycle312,
LO1,044 in each registration order, MP boundary103, all pass. Old3.x53EF...
negative control exposes the two LO safeguards; unchanged3.x renderer baseline
already passes. Receipts: build/merge-2x-20261116/validation-receipt.json.
The2.x reported4-14-4 CreateBigEndCup runtime trigger remains unresolved.

James reviewed the change list and approved this local commit on0.3.0-dev.
Only the reviewed fixes, regression sources and handover are included, with
no push, release/version bump or install. The validation receipt retains its
original pre-commit state and hashes; only these handover notes changed later.
Candidate retains3.0.7.3-indev identity for offline compilation only. James
performs gameplay. Existing unrelated dirty/untracked work is preserved.

CURRENT INSTALLED MOD:2.1.2, verified Info.json and core20CE75DA...C3B6D9BB.
The separate2.x task superseded the historical3.0.7.3 installation below.
This merge leaves installed files and the2.x worktree unchanged. No backup
copies were made; use existing matching-version release ZIPs when needed.

## HISTORICAL INSTALL — 15 November 2026, 23:08 UTC: 3.0.7.3-indev

James explicitly authorized installation and will perform the tests. Installed
the verified native-lifecycle ZIP from repair commit1f4d717 into the existing
Derail Valley Mods/RearrangedS282 folder. All52 packaged files hash-verified;
Info.json reports3.0.7.3-indev, core53EFBD...E6421 and bridge118153...5747F.
Settings.xml and every non-package file remain unchanged. Previous132 files
were copied and hash-verified before replacement. Backup:
`build/repair-3.0.7.3/install-backups/RearrangedS282 before 3.0.7.3-indev 20261115-230812/RearrangedS282`.
Installation receipt: `build/repair-3.0.7.3/final-package/install-receipt.json`,
also beside the release ZIP. No DV launch/control or user-save write.
Gameplay/real MP acceptance is awaiting James using OWNERSHIP_STORAGE_MP_3_0_7_3.txt.
This installation supersedes the not-installed state of the repair checkpoint below.

## REPAIR CHECKPOINT — 15 November 2026: 3.0.7.3-indev native lifecycle / MP candidate

This supersedes the code blockers in the earlier pinned reviews below. James
requested repairs, offline lifecycle reruns and one independent reviewer.
Gameplay acceptance remains James's. No new installation or DV control.

Final core: 53EFBD751977CA5A9E21AAF278E1FDF7D7A9BF590477E311B9E40F9D741E6421.
Final bridge: 118153243B833D0519A0C39AF75DB0FCF289E4EDCFA084EFFB8815792225747F.
Branch remains 0.3.0-dev. Before installation, build was3.0.7.2-indev (D308D2...4AD1E).
Read OWNERSHIP_STORAGE_MP_3_0_7_3.txt and build/repair-3.0.7.3/validation-receipt.json.

Implemented using existing DLLs/native APIs:
- LO snapshots BOTH live trackers and pending GUID/prices before its load hook.
  Rejected loads restore them while the old world survives; failed replacement
  clears new state without resurrecting destroyed old controllers. Both orders pass.
- Native BaseSpawn unique recall has a scoped, exact-identity early restore.
  Unknown profiles refuse before native consumption; failed restoration cleans
  only its claimed partial and restores cached JSON/reserved ID. Historical LO
  flags no longer block saved physical/mass state. New conversions retain S9 /
  loadingDone permission consistently across radio/body/boiler paths.
- LO Request retains its native track/coupling coroutine; calibrated 1.4 spacing
  gains OriginalRear-currentRear. Native SetTrack's Bounds.center terms cancel.
- Gauge Glass uses its native generated clone, or the observed successful native
  retirement of a valid inactive source when native creates no clone. No blanket
  optional contacts. Missing unexplained sources still refuse; player/item/camera
  surfaces stay strict. Repeated native generation restores/rebinds ownership.
- Fitted roots/holes use the body surface frame; mount chains stay rigid, slopes
  rotate with hole normals, local scale and native UIDs/links persist. Native
  prefab placement contacts work before interior load. Native Mount requires its
  GadgetBase on the SAME object: direct GetComponent handles inactive mounts;
  GetComponentInParent failed the sloped fixture and must not be reintroduced.
- Protocol3 sends actual body/boiler/mass selections. Hosting captures existing
  resized cars; native client spawn cohorts wait for exact profiles before native
  coupling. Host-only conversion/tender motion then native ordered replica rebuild;
  everyone steps off loco/tender first. Native customization relinks retained local
  objects; this does not add native MP's missing inventory replication.
- MP boiler state uses native GetSaveStateData/SetSaveStateData AFTER cache restore:
  WaterPressureVessel.volume is readonly, so caches alone left a stock-capacity
  vessel. Native reconstruction + pressure/water/crown readouts now match the host.
- Exact epoch/revision/ticket fences, verified-peer acknowledgments, compaction
  renewal, native deferred-destruction readiness, and complete-cohort cleanup.
  Automatic cylinder-capacity reapply stays same-ID running gear, not body consent.
- Joining lets the exact installed native MP Load_Prefix discard the old local
  saved world. Its actual Harmony registration is checked before any bypass;
  missing native replacement cannot enable unchecked physical loading.

Validation (all boundaries preserved in receipts; no gameplay claim):
- Final core: LO 925 assertions in each registration order, compatibilityPassed=true,
  findings empty. Actual native save/load/cache calls, synthetic rigs/recipes,
  four isolated disk roundtrips, controlled rail/economy/ID/partial-delete boundaries.
  lifecycle-release-installed-order and lifecycle-release-core-first under repair dir.
- Final core/bridge: native/reflection MP boundary 103 assertions incl real BogieData
  serialization, replay packet copy, authority/epoch/compaction and client-world-load
  contract; exact native hook registration/missing-hook control executed. mp-release-final.
- Contact/gadget/native-vessel suite 1019 assertions; actual Core.Materialize,
  native generation (inactive omission AND active clone), repeated regeneration,
  rigid/sloped mounts, native UID transfer/hole serialization, prefab cab contacts,
  actual native boiler volume/content/readouts. contact-vessel-final core289F7F...;
  final gadget/boiler implementations unchanged; later code only added native MP
  world-load ownership, separately covered by final103 and final LO925x2.
- Native world restoration 1946 assertions on core289F7F...; body-restore-vessel-final.
  Explicit constructed-world boundaries. Retained after the MP entry-only change.
- Managed restoration permission/save lifecycle 101 and Astra review repairs63;
  independent retained bridge policy219 (unchanged assertions, physical boundary shim).
  Old full CoreProgram suite is not a fresh pass: its immediate-host-snapshot
  revision assumptions need a fixture update. Do not hide that scope gap.
- Actual installed3.0.7.2 negative control reproduced the Gauge Glass refusal after
  native generation. Earlier fixture failures exposed inactive hierarchy lookup
  and duplicated mesh-work pressure; corrected cases pass. No passing assertion
  count establishes real peer transport, MP SpawnCars/Couple, rail physics, full
  startup/debt teardown, all gadget components or actual-game acceptance.

One agent, independent_check, reviewed the repairs/reasoning and ran the independent
LO/MP/bridge checks. Final additional native-boiler/client-load fixes were challenged
against exact native code; requested derived-readout and installed-hook guards added.
Reusable fixtures: evidence/loco-ownership-tests/LifecycleProbe.cs,
evidence/body-length-tests/ContactFrameProbe.cs, Validate.MultiplayerPhysical.ps1.
Source/DLL/fixture provenance stays explicit; prior receipts retain their own hashes.
No new DLL/service/database, third-party binary edit, user-save write, game launch,
installation, push or publication. Native MP reference is archived0.1.16.0 in Probes.

James's remaining checks are in OWNERSHIP_STORAGE_MP_3_0_7_3.txt: manual catalogue /
stock chain with control loco, fitted cab gadgets and holes, LO purchase/reload /
sale/rebuy/Request, completed demo storage/save/load/recall, and real MP hosting /
latejoin/conversion/reconnect. Keep owned-mod and native demo lifecycles distinct.

## HISTORICAL LOG REVIEW — 15 November 2026, 20:35 manual session

James could not manually apply any arrangement; he did not run structural tests.
Both Player and UMM logs show33 identical refusals on L-036, ID12 -> each ID10..42.
Stock and same-layout reselect fail too. Installed3.0.7.2 core D308D2...4AD1E.
BodyLengthPhysical.Preflight requires the missing source Gauge Glass MeshCollider
at `[colliders]/[items]/[drilling disablers]/Gauge Glass` (found0). It refuses
before boiler/tender/mass/arrangement mutation, so these are not tender movement
or regulator refusals. Prior automatic running-gear assignment to ID12 succeeded.

The native generation/source-deletion mismatch flagged in the earlier length
review is now a concrete manual-conversion blocker at that required path.
Exact live deletion/flag remains unobserved; native TryGenerateInteriorCols is a
source-supported leading cause. The offline contact fixture reconstructed the
pre-generation hierarchy and did not execute that native generation path.
Recognize supported native runtime contacts; do not bypass required contacts.

Read `MANUAL_REFUSAL_3_0_7_2_2026_11_15.txt`. Logs copied with hashes to
`build/manual-refusal-20261115-2036`. Existing structural report is old3.0.7.1,
14:43:19; do not report it as this test. No production changes, build/install,
user-save write or DV launch/control. Other pinned lifecycle requirements remain.

## CURRENT STUDY — 15 November 2026: shared 2.1.1 / 3.x rejected-load ownership defect

Read `OWNERSHIP_2X_3X_COMPARISON_2026_11_15.md`. James requested study only of
the owned/demo failures against public 2.1.1; no production repair was made.
Exact archived 2.1.1 core E8D025...9A2A4 and installed 3.0.7.2 D308D2...4AD1E,
with installed Cruzer LO 1.7.0, reproduce the same additional failure in both
registration orders: native Load rejects missing track hash, missing carsData
or a mismatched hash before deleting cars, but LO's prefix has cleared live
ownership 2 -> 0. Its next actual root-save prefix emits an empty ownership array.
Null-input control retains 2 -> 2. This originates in LO's nontransactional load
hook and affects the integration with both lines; changing mod order is no cure.

Normal purchase/two reloads/sale/unowned reload/rebuy, historical unique=true
legacy intent and four legacy/unknown/managed-stock native cache recalls pass
within the constructed native-world boundaries. Four version/order runs each
complete 542 assertions but FAIL compatibility on the three rejection cases.
Evidence: `build/ownership-2x3x-study-20261115/`. Not a gameplay/full-startup pass.

Do not transfer all 3.x blockers to 2.1.1: the physical body/mass/boiler batch
gates and offline body-conversion route do not exist there. Physical recall,
historical physical LO and completed-demo radio failures remain 3.x blockers;
changed-length LO Request risk is not a demonstrated 2.1.1 placement defect.
Prior pre-2.1 late-flag arrangement loss was addressed by 2.1 ownership work.
Public 2.1.1 needs failed-load ownership preservation; 3.x additionally needs the
physical lifecycle repairs below. No production build/install, user-save write,
DV launch/control, push or publication. James owns game acceptance.

## PINNED — 15 November 2026: ownership/storage compatibility FAILED

James clarified owned = installed Cruzer LocoOwnership1.7.0, and separately
requested native demonstrator/work-train storage/recall security. Keep these
lifecycles separate. Full multiplayer length and fitted-gadget support remain
pinned requirements; do not replace them with narrower checks or exclusions.
Read `OWNERSHIP_LIFECYCLE_3_0_7_2.txt` before further3.x work.

607 native lifecycle assertions +17logic-init +19teleport contract assertions
completed,643 total. This is NOT a compatibility pass. Normal LO loco+tender
purchase/two reloads/sale/unowned reload/rebuy pass for legacy, stock-mass,
short and long selections within explicit synthetic-world/economy boundaries.
Actual native stored-car capture and four isolated synthetic disk-save round
trips preserve payloads. Existing oil fixture separately passes1,071 checks.

Confirmed blockers against installed coreD308D2...4AD1E:
- LO-before-Rearranged (matches startup log): a rejected physical load leaves
  existing cars but clears ownership trackers2->0. Reverse order retains2->2.
- Actual native cached physical recall removes the cache/unreserves the ID,
  then3.x restoration refuses outside its world-load batch. Four profile cases
  throw; subsequent native cache serialization omits the record. Not safe refusal.
- Historical unique=true LO physical loads refuse before late ownership validation;
  ordinary new LO purchase remains unique=false and its tested cycles pass.
- LO Request teleports existing vehicles, not garage recall. Synthetic placement
  contracts expose changed-length pair alignment problems; native geometry and
  rail physics remain unverified. Preserve this evidence limit.

Detailed receipts: `build/loco-ownership-3.0.7.2/lifecycle-verified`,
`logic-init-contract`, `teleport-contract`, plus baseline/source/binary hashes.
One independent reviewer checked the coverage and order-dependent findings.
Complete game garage deletion/cache bootstrap/radio economy are not certified.
No user saves used; only synthetic fixture files written. No source/runtime
change, production rebuild, installation, DV launch/control, push or publication.
Installed build remains3.0.7.2; it is not cleared for valuable owned/demo saves.

Repair priority: preserve LO state on physical-load refusal; transactional native
unique cache recall and explicit single-car restore context; historical LO
identity handling; current-anchor/native trainset Request placement. Preserve
native GUIDs, ownership prices, restoration progress, cached JSON and ID/state.
Then finish fitted gadgets and the existing multiplayer bridge/profile ordering.
## CURRENT REVIEW — 15 November 2026: physical integration remains incomplete

Installed version remains 3.0.7.2-indev; installation details follow. James raised
multiplayer length, fitted cab gadgets and owned/demo safety as requirements.
Focused source/native-API review with one independent checker found concrete
remaining gaps. Read `LENGTH_SAFETY_REVIEW_3_0_7_2.txt` before more 3.x changes.

The bridge carries running gear/settings but no applied physical profile.
Active-session physical save loading is refused; beginning hosting with already
resized SP cars lacks an equivalent entry guard. Completed unique demonstrators
pass CanModify but offline radio now routes through IsNormal-only body conversion,
rejecting even stock selections. This is a confirmed behavior regression.

LMS placement mesh refresh is verified within its scope. Native fitted gadgets
and drilled holes are parented to the unchanged separate interior and are not
moved by the selected cab-root shifts. Native generated placement colliders also
sit outside the LMS dictionary. Native generation can delete source drilling
disablers, conflicting with the new mandatory Gauge Glass source path if that
prefab flag is enabled; its live S282 flag remains unverified. Do not call the
current fixture complete native customization coverage.

Normal purchased identity is not rejected just because it is owned. Physical
storage/recall and unique-car restoration remain unsupported/unverified and must
reuse native identity/restoration/garage state. Earlier 2.1 ownership evidence
covers running gear, not 3.x physical restoration.

Direction: restore existing demo running-gear behavior, finish gadget contacts
AND fitted mounts/holes, validate native owned/demo restore/recall, then extend
the existing bridge with the same applied recipe/physics state and restore order.
Prefer shared decisions/current native APIs over a rewrite or more parallel
systems. The previous 1,509 checks retain their scoped provenance. No production
change, rebuild, reinstallation or gameplay was performed for this review.
## CURRENT — 15 November 2026, 15:52 GMT: 3.0.7.2-indev installed

Installed the verified source/package from commit `b590f69` at James's explicit
request. The existing installer verified all 131 files in the full pre-install
backup and all 51 installed package files. Settings and unrelated installed
files are preserved. Installed core SHA256:
`D308D2FEBF9ADFDA8C9BB090CE3528C5383FBBF13B3668EEB0984F6C0154AD1E`.

Backup: `C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 before 3.0.7.2-indev 20261115-155237\RearrangedS282`.
Receipt: `release/3.0.7.2-indev/review-repairs/install-receipt.json`, also in the
build and delivery folders. No rebuild, DV launch/control, push or publication.
Awaiting James's normal two-new-S282s-with-tenders tests and manual catalogue
checks described below. Offline results remain distinct from gameplay acceptance.
## HISTORICAL — 15 November 2026: 3.0.7.2-indev review repairs built, not installed

James requested repairs from Astra's full 3.0.7.1 code review, with one agent
independently checking the work and reasoning. Work remains on `0.3.0-dev` in
`B:\GitHub repo\rearranged-s282-multiplayer`. Unrelated inherited dirty work is
preserved outside this repair. Read `REVIEW_REPAIRS_3_0_7_2.txt`.

The seven correctness findings are addressed using the existing modules/native
APIs: strict native contact roles and preflight before body/tender mutation;
physical mesh release protection; native driver-root counting plus arrangement
count invariant; LMS mesh and transform refresh on commit/restore and before
presentation disposal; shared failed-oilcup cleanup; invariant complete OBJ
number parsing; diagnostic runner cleanup and full catalogue-order body tests.
The old unused private selected-body runner was removed. Unprofiled performance
suggestions and dormant library cleanup remain deferred.

The original gameplay null collider and its destroyer remain UNIDENTIFIED.
The controlled optional-empty-collider case reproduces 3.0.7.1's exact error,
then passes the candidate. This does not establish that an optional collider
was James's live offender. Missing required roles remain strict refusals with
path/component/mesh identity; no collision guard was weakened or retry added.
Failed body restoration blocks further conversion. Physical owners retain
borrowed native meshes and refuse to destroy generated meshes still in use.

One integrated core/bridge production build: zero warnings/errors; all 161
production source/project fingerprints match the build snapshot. 51 package
members. Core SHA256 `D308D2FEBF9ADFDA8C9BB090CE3528C5383FBBF13B3668EEB0984F6C0154AD1E`.
Package: `release/3.0.7.2-indev/review-repairs/REARRANGED S282 B99 FORK 3.0.7.2-indev.zip`.

Fresh bounded checks: 938 native Unity contact/lifecycle/gadget/axle checks;
49 body-sequence checks covering 142 cases (retained 38 specials plus all 51
ascending and descending, with stock boundaries); 309 readiness checks;
150 curve-model checks; 63 independently authored managed parser/runner/oil
checks with seven old-source negative controls and the actual 42-point plan.
Total 1,509 checks. Native LMS binary matches the installed DLL. Its constructor
world lookup is replaced with an explicit fixture holder; the actual refresh
methods execute. Managed scheduler/control/oil boundaries are controlled stubs.
These results do not establish gameplay, native cup wiring, driving or visual
acceptance. Earlier broad physics/geometry evidence retains its own provenance.

Fixture corrections were separate from production: ID12 has zero length delta,
so release refusal is checked only when a generated mesh exists. On the inactive
Unity rig, assigning MeshCollider.sharedMesh=null retained its previous getter
value; the missing-role test now destroys an isolated borrowed clone across a
frame boundary. The first managed oil stub assumed historical 24 points and was
replaced with the actual 42-point plan. The legacy Validate.BigEndOiling.ps1 also
fails its pre-existing 24-point expectation; production BigEndOilingPlan is
unchanged. Do not treat that obsolete assertion as a production regression.
All failed attempts remain under `build/review-repairs-3.0.7.2`; final evidence
is `native-contacts-final`, `body`, `readiness`, `managed`, and `curve-model.log`.
The independent review is `build/review-repairs-3.0.7.2/independent-review.txt`.
No unchanged production rebuild followed any fixture/documentation correction.

Awaiting James's gameplay testing after separately authorized installation.
The installed mod remains 3.0.7.1-indev. Use the normal two-new-S282s-with-tenders
full test, then the known stock -> 11 -> 12 -> 13 manual chain/catalogue walk;
check contacts, body length, gadget placement after resize/restore, usable cups
and the unchanged control. Legitimate tender clearance refusals remain strict.
No DV launch/control, installation, push or publication occurred.
## HISTORICAL — 15 November 2026, 14:31 GMT: 3.0.7.1-indev installed

James explicitly requested the tender timing repair, commit, build and install
as 3.0.7.1-indev. Source commit `92db90a`. The four body-phase readiness waits
now advance their existing iterator in the parent coroutine. They yield the
actual fixed-update waits, without yielding a child coroutine and introducing
a scheduler handoff after its final ready check. Preflight, conversion,
postflight and restoration thus check readiness and proceed in the same step.
The three-second deadline, safety thresholds and all 38 transitions remain.

The 3.0.7 report at 14:25 passed 96 gear cases, six return cases and 24 body
cases including Super Single; stock-to-Pacific then refused at tender angular
speed 0.01326 rad/s. All final restoration checks passed. Evidence is preserved
in `build/structural-followup-3.0.7/20261115-142514`. The report did not establish
a three-second timeout or the cause of residual tender movement.

Controlled scheduler regression: modeled motion at the child/parent handoff
before Pacific fails old source; repaired source passes all 38 body cases.
47 body-sequence and 309 readiness checks pass (356 total), retaining persistent
motion, immediate/late tilt and restoration-failure coverage. These are managed
fixtures of production-extracted code, not direct Unity scheduler or gameplay
acceptance. Prior native geometry/tender evidence retains its own provenance.
One integrated build, zero warnings/errors, all 161 production source hashes
matched. No guard bypass, force-stop, conversion retry or physics alteration.

Installed 50 package files, verified all 125 backup files, preserved settings
and unrelated files. Backup: `C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 before 3.0.7.1-indev 20261115-143141\RearrangedS282`.
Core SHA256: `F7543E9451207A96C590F92D0EE9C0B0B58199DFF74D8C65EE9BE14935489ADD`.
Package/receipts: `release/3.0.7.1-indev/tender-timing`, also Desktop/Derail Valley
Mods/`REARRANGED S282 3.0.7.1-indev`. Read `TENDER_TIMING_3_0_7_1.txt`.
Awaiting James's normal full test with two new nearby S282 locomotives, each
with a tender. No pre-conversion or skipped phases. No DV launch/control,
push or publication.

## HISTORICAL — 15 November 2026, 09:50 GMT: 3.0.7-indev installed

Source commit `282de28`. James's 3.0.6 report and repeated manual selections
both refused ID36 Super Single at `Unmeasured unreadable body mesh:
s282_bell_hammer`. The existing reader's allowlist omitted unsplit native
fittings used by StirlingPresentation. Added exactly four measured names:
bell hammer, detailed LOD0/LOD1 smokebox doors and headlight glass. The existing
native exporter handles them; unknown names still refuse. No geometry, native
Read/Write settings or conversion safety thresholds changed.

The fitting fixture previously reconstructed these meshes as readable and
therefore missed this live failure. It now makes all four donors unreadable;
3.0.6 reproduces the exact hammer exception and 3.0.7 passes 47,077 native
fitting/restoration checks. Updated its missing ContactFrameProbe dependency
and removed calls to the retired mesh-volume Measure API/68-part mass ledger.
Current component-formula mass evidence stays with PhysicsProbe; no production
mass change. One production build, zero warnings/errors; fixture correction
required no rebuild. Earlier broader evidence retains its own provenance.

The 3.0.6 report also confirms that 4-4-0 now passes: tender angular speed
initially measured 0.01729 rad/s, then settled. All final restoration checks
passed after the ID36 refusal. Evidence: `build/structural-followup-3.0.6`;
negative control and candidate: `build/stirling-fit/unreadable-3.0.6-baseline`
and `build/stirling-fit/unreadable-3.0.7-verified`.

Installed 49 package files and verified all 119 pre-install backup files.
Settings/unrelated files preserved. Backup: `C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 before 3.0.7-indev 20261115-095026\RearrangedS282`.
Core SHA256: `F17218C25A77B94DDFAE658570DC98AD9FD3B15777E9B7E7A47F14D39BE3C61F`.
Package/receipts: `release/3.0.7-indev/single-mesh`, also Desktop/Derail Valley
Mods/`REARRANGED S282 3.0.7-indev`. Read `SINGLE_MESH_3_0_7.txt`.
Awaiting James's normal test: two new S282 locomotives, each with a tender,
close together, then the full tests. No manual pre-conversion or skipped phases.
No DV launch/control, push or publication; gameplay acceptance remains unconfirmed.

## HISTORICAL — 14 November 2026, 23:44 GMT: 3.0.6-indev installed

Installed source commit `2710659`. James's normal test procedure remains:
spawn two new S282 locomotives, each with a tender, close together, then run
the full tests. Do not prescribe manual pre-conversion or skipped phases.

The 3.0.5 report at 23:25 passed all 96 running-gear and six return cases,
Berkshire, its repeat and high-speed Berkshire. The 4-4-0 body change recorded
the expected -1 m length and completed its geometry/presentation checks; the
following test-only tender preflight refused with "Stop and repair...".
All final mechanical, attitude and arrangement restoration checks passed.
Preserved evidence: `build/structural-followup-3.0.5`, including `summary.json`.

Confirmed sequencing gap: the runner's bounded readiness wait omitted the
tender movement guard, including immediately after a body conversion. The old
report did not capture tender velocity/health, so the exact live condition and
whether it would settle remain unknown. Do not claim a measured tender impulse
or full-game fix. The controlled transient-motion regression fails the old
runner and passes the corrected runner; persistent movement still fails.

3.0.6 reuses the existing three-second wait with the unchanged tender readiness
limits, reports measured refusal values, and retains immediate and settled
rotation checks, all 38 transitions, preflight, isolation and restoration.
No geometry/physics configuration change or forced settling. One integrated
build: zero warnings/errors. Passed 616 native tender checks, 45 body-sequence
checks and 309 readiness checks (970 total). The stale readiness fixture's
source guard was corrected to recognize the existing rotation-abort branch.
Earlier full geometry/contact/restoration evidence retains its 3.0.5 provenance;
it was not rerun or relabeled as a 3.0.6 result.

Backup: `C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 before 3.0.6-indev 20261114-234445\RearrangedS282`.
All 118 backup files and 48 installed package files verified. Settings and
unrelated files preserved. Core SHA256:
`266FA764C23145533A1F3CEA56439DE1ADBFCE4DB22BECE06F925AAC3DD8E4AD`.
Package/receipts: `release/3.0.6-indev/tender-readiness`, also Desktop/Derail
Valley Mods/`REARRANGED S282 3.0.6-indev`. Read `TENDER_READINESS_3_0_6.txt`.
No DV launch/control, push or publication. Awaiting James's full gameplay test.

## HISTORICAL — 14 November 2026, 22:28 GMT: 3.0.5-indev installed

Installed source commit `c5d3688` after final native validation. Full 3.0.4 backup:
`C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 before 3.0.5-indev 20261114-222817\RearrangedS282`.
All 117 backup files and 47 installed package files hash-verified. Settings and
unrelated files preserved. Installed core matches `D49030AD...362654B` below.
Receipt: `release/3.0.5-indev/body-contact/install-receipt.json`, also beside the
desktop package. No DV launch, gameplay test, push or publication. Awaiting
James's normal two-fresh-S282 test described below.

## VALIDATION — 14 November 2026: 3.0.5-indev body contact repair

James's 21:43 report from 3.0.4 confirms 96/96 running-gear cases, all six
return-to-Erie cases and final mechanical/attitude restoration passed. Final
root roll change was about 0.0015 degrees. The body phase ran: stock ID10 passed,
then Berkshire ID11 (+0.5 m) refused at `[fall safety]`; later cases did not run.
Both body restoration checks passed. This explains the lack of visible length
changes and does not indicate that all structural checks failed.

Native DV reparents contact groups to a separately updated interior transform.
The report records about 0.0095 degrees of relative pitch at the failed case.
The measured-geometry native replay passes with aligned poses and reproduces
the exact exception on the installed 3.0.4 DLL with those recorded poses.
BodyLengthPhysical now measures contacts/mounts in their owning interior frame
(root frame for root-owned parts). True rotated-box rejection remains strict.
No collider removal, tolerance widening, rotation locking or recipe redesign.

James selected 3.0.5-indev. One integrated build, zero warnings/errors. Final
candidate passes 882 frame-regression checks, 541,786 detailed body/tender/
compatibility/profile checks and 1,946 native save-restoration checks. All 161
source fingerprints match; all 47 ZIP members verified. Existing fixtures were
reused; only the narrow recorded-pose regression was added. Source/fixture and
gameplay provenance remain separate. No DV launch or gameplay automation.

Core SHA256: `D49030ADFB68CD5A942E457682B835AF8E6D57B041DE3198EBB2F13BB362654B`.
Package/receipts: `release/3.0.5-indev/body-contact`, also Desktop/Derail Valley
Mods/`REARRANGED S282 3.0.5-indev`. Evidence: `build/structural-followup-3.0.4`.
See `BODY_CONTACT_FRAME_3_0_5.txt`. James clarified the normal test procedure:
spawn two new S282 locomotives, each with a tender, close together, then run
the tests. Use the normal full sequence from fresh stock. Codex's manual
Berkshire-first suggestion was incorrect advice and is withdrawn; do not
substitute pre-conversion or skipped phases for this acceptance procedure.
Full-game body scaling remains awaiting James's testing. The handover and
delivered package notes were corrected after installation; production binaries
and test behavior are unchanged, with no rebuild for this documentation fix.

## HISTORICAL — 14 November 2026: 3.0.4-indev installed

Installed the validated package from source commit `a9f27f1` at James's request.
Verified all 116 files in the full pre-install backup and all 46 package files
after installation. Settings and unrelated installed files are preserved.
Backup: `C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 before 3.0.4-indev 20261114-172439\RearrangedS282`.
Receipt: `release/3.0.4-indev/review-fixes/install-receipt.json` (also beside the
desktop package). Installed core matches `DD430DE6...D001EE3` below. No DV launch,
gameplay test, push or publication. Awaiting James's checks in the repair notes.

## VALIDATION — 14 November 2026: 3.0.4-indev review repairs

James authorized fixing the code-review findings, committing, rebuilding as
3.0.4-indev and installing. The final integrated core/bridge build passed with
zero warnings/errors. Source preserves the previously installed uncommitted
3.0.3 pilot/joint repair; its existing evidence retains its original provenance.
Unrelated inherited dirty work remains outside the release commit.

Automatic cylinder-capacity changes now use the existing same-arrangement
running-gear path, preserving legacy/committed body state without requesting a
manual tender/body/boiler transaction. Explicit radio requests still convert.
Inactive save decorators preserve unknown JTokens; active profile checks remain.
Crosshead originals use shared meshes. The header derives its version from the
assembly. Stage 3 excludes the inactive B98 patch/save classes while preserving
their historical sources. Three stale validators are repaired, including their
current dependency boundaries and Super Single name.

Fresh checks: multiplayer 413, random lifecycle 1,514, radio/settings 474,
renderer lifetime 48, actual-DLL native restoration 1,946 (including 16 new
unknown-payload assertions). Total 4,395 checks passed. Managed boundaries and
inactive native rigs are not gameplay or live transport acceptance. No DV launch.
No unchanged production rebuild was performed for fixture/receipt corrections.

Core SHA256: `DD430DE622E7465A79290E9AE5D1CF5C5881F6083CB7F3B36F215E9F2D001EE3`.
Package: `release/3.0.4-indev/review-fixes`, also Desktop/Derail Valley Mods/
`REARRANGED S282 3.0.4-indev`. Build, validation and installation receipts identify
the exact source, package and backup. Read `REVIEW_FIXES_3_0_4.txt` for changes and
James's checks. Full-game cumulative-roll behavior remains awaiting James.

## HISTORICAL — 14 November 2026, 13:23 GMT: pilot / joint repair installed

At James's explicit request, backed up the full installed simple-mass 3.0.3-indev
mod, hash-verified all 116 backup files, installed the validated pilot/roll
repair, and verified all 45 packaged files. Settings and unrelated files
(including prior structural reports) preserved. No DV launch or gameplay testing.

Backup: `C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 3.0.3 before pilot roll repair 20261114-132330\RearrangedS282`.
Installed core SHA256: `8095A8344E03FDE60385F3B9DA634C3A9CE381783EA0E0C070C922ECC3FACE92`.
Receipt: `release/3.0.3-indev/pilot-roll/install-receipt.json` (also beside desktop
package). Sources remain the validated uncommitted working-tree snapshot.

Awaiting James's DV test on fresh/reloaded disposable stock: coupled tender with
rear clear, stationary and regulator closed; repeat 0-10-2 -> 0-10-4 -> 0-10-4
-> 0-10-4 -> stock, then structural checks. Check the reported body phase and
rotation snapshots. Do not treat the native fixture's roll result as gameplay
acceptance. The staging/validation record below is historical.

## CURRENT — 14 November 2026: pilot reselect / joint repair validated and staged

Implemented the supplied Claude review as a bounded repair on `0.3.0-dev`.
No installation or DV testing this turn. Installed simple-mass core remains
D4415D0D...39CE2F; all 116 installed files hash-verified unchanged.

The actual preparation method plus native LMS MovePilot reproduced the old
19 -> 20 -> 20 front-anchor lockout. Legacy pilot undo now skips committed
bodies; guards name field/expected/actual; failed stock rollback faults the runner.
The final native fixture passes 47 transitions, including all seven pilot-offset
reselections and direct ID20 -> stock. No Escape causality or live recovery of an
already wedged object is claimed.

Claude's connectedAnchor-only hypothesis did NOT reproduce drift. Controlled
native Unity experiments instead isolated redundant autoConfigureConnectedAnchor
assignments. Conditional joint restoration avoids the reproduced drift without
rotation locks or changing native drives/limits. Full-game 18-degree roll is
still awaiting James's test; do not declare gameplay fixed from this fixture.

Structural reports now record suite selection/body-phase skips, retain mechanical
diagnostics after roll failure, stop the sweep at its first detected roll failure
and attempt restoration. Mechanical/attitude restoration are separate and both
required. Runtime body sequence expanded to 38 cases. Fresh stock still runs the
running-gear phase before boiler changes; converted subjects start body tests.

Validation: 38 structural control-flow; 130 native joint; 424 repeated-body;
1,930 restoration; 541,786 detailed geometry/tender/compatibility/fleet-physics
checks, all passed. Build zero warnings/errors. All 161 production source files
match the compiled snapshot; 45 package files verified. Sources remain uncommitted
with inherited unrelated dirty work preserved. No broad architecture/mass rewrite.

Staged: `release/3.0.3-indev/pilot-roll` and Desktop/Derail Valley Mods/
`Staged pilot and roll repair`. Core 8095A834...FACE92; ZIP D75CA4E5...EC8DEC.
[Repair evidence and limits](docs/history/PILOT_ROLL_REPAIR_3_0_3.md).
Receipt: `release/3.0.3-indev/pilot-roll/validation-receipt.json`.
James's next checks after separately authorized install: repeat 0-10-2 -> 0-10-4
-> 0-10-4 -> 0-10-4 -> stock, then structural suite with coupled tender/rear clear.
Keep failure report if roll returns. Simple mass, separate water/steam, Cruz
suspension and oilcup work remain intact.

## CURRENT — 14 November 2026, morning test: independent review brief

James requested a fresh Claude review after structural failure and manual ID20
lockout following reported Escape/resume. Read-only investigation and brief only;
no production edits, build, installation or DV control. Installed core still
matches D4415D0D...39CE2F. New report: 67/96 primary pass, 29 roll failures;
all six Erie returns fail; final restoration fails at 18.448 degrees, so the
manual body-length phase never starts. Manual lockout logs identify the combined
AssertCommitted dimension guard, including rollback; exact mismatched field and
Escape causality remain unknown. Evidence preserved in build/claude-review-20261114.
See [Claude review brief](docs/history/CLAUDE_REVIEW_BRIEF_2026_11_14.md) for linked evidence,
source entry points, constraints and the bounded independent-review request.

## CURRENT — 14 November 2026, 00:17 GMT: simple mass build installed

Installed source commit c34b3e9 as 3.0.3-indev after all five targeted offline
suites passed (8,982 checks total). Backed up and hash-verified all 115 previous
files, then verified all 45 package files after installation. Settings and
unrelated files preserved. No DV launch or gameplay testing.
Backup: C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 3.0.3 before simple mass 20261114-001703\RearrangedS282
Installed core SHA256: D4415D0DA8906611135C26086E37BF5ABBA1F442483AD5BD0FDC1ACE2039CE2F
Receipt: release/3.0.3-indev/simple-mass/install-receipt.json.
Desktop package: Staged simple mass. The previous native-mass experiment remains
superseded; do not install it. James should test radio stock -> Berkshire -> next,
short/long round trips, powered tender and the structural button. Rotation
inspection is retained, but the cumulative tilt remains unresolved and is not
claimed fixed. Existing exception reporting and Cruz suppression are retained.

## CURRENT — 14 November 2026: simpler mass formula validated and staged

James explicitly authorized implementation, targeted offline checks, committing,
and backup/installation of 3.0.3-indev, retaining the preceding fixes.
Runtime mesh weighing is removed. Fixed stock-based component allowances now
use effective wheel counts, actual driver radius, body length and analytic boiler
steel. Optional trailing trucks and separate powered-tender replacement are
covered. Native water/steam accounting, normalization and design-fill calibration
remain separate; native centre of mass and mass distribution are retained.
See SIMPLE_MASS_3_0_3.md for formula, coefficients and estimate limitations.

Cruz initialization/reapply suppression, full diagnostic exceptions/rollback,
23 repeated body changes and rotation inspection remain. Cosmetic meshes cannot
block mass capture. The observed cumulative rigidbody roll remains unresolved;
this build makes no claim to fix it. James owns all DV gameplay testing.

Final offline validation: 6,837 mass/boiler checks across 51 profiles; 48 Cruz
compatibility checks; 143 native repeated-body checks over 23 transitions;
1,930 restoration checks over 61 hook visits; 24 structural/error/rotation
control-flow checks. All passed against the final candidate. Physics run took
116.8 seconds and peaked at 2.34 GiB, below its 4 GiB cap. These are bounded
fixtures, not gameplay acceptance.

Candidate core D4415D0D...39CE2F; ZIP D44F1F34...9CC55B, staged at
release/3.0.3-indev/simple-mass and Desktop/Staged simple mass.
Build: zero warnings/errors; 45 package files, previous 115 installed files
verified unchanged during staging. Candidate-specific receipts record all final
validation and installation results. Source/fixture provenance is separate:
the first fixture compile needed reflection for native private wheelRadius;
production compiled once and was not rebuilt for that fixture correction.

## CURRENT — 13 November 2026: simplify mass model; mesh-ledger work stopped

James rejected further per-mesh mass complexity. Direction: use stock S282 dry
mass plus boiler-steel delta, wheel/rod-set delta, and carrying-axle/bogie/frame
allowances. Fixed documented coefficients; no runtime mesh traversal or cosmetic
mesh input. Native boiler water/steam calculation stays separate to avoid double
counting. This simplified model is not implemented yet. Do not resume the
provenance-registry approach merely because work was invested in it.

Logs from 23:37 confirm all radio selections, including Berkshire, refused on
mod_s282_bunny_ears in mass capture. The previous post-Berkshire failure was not
reached. Structural report L-015: 46/96 pass, 50 fail; all six Erie returns fail;
root rigidbody roll reaches 18.686 degrees while bogies stay level. Root CoM
unchanged. Final restoration fails, so manual body suite does not start. Rotation
cause remains unconfirmed. See NATIVE_MASS_3_0_3.md for evidence and superseded
experiment history. Trial source changes are archived and removed. Experimental
packages are marked DO NOT INSTALL. Installed core remains D35E7F58...F357CCB.
No installation or DV gameplay testing performed in this investigation.

## CURRENT — 13 November 2026, 23:20 GMT: body transition / rotation build installed

Installed source commit 4671a68 as 3.0.3-indev after all final offline checks.
Backed up and SHA-verified all 115 installed files, then verified all 44 package
files after overlay. Settings and unrelated files preserved; no DV launch.
Backup: C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 3.0.3 before body transition rotation 20261113-232027\RearrangedS282
Installed core SHA256: D35E7F58A6435DDAF90CF837A9465CFE3F77FD76C1125B9931F8A3B25F357CCB
Receipt: release/3.0.3-indev/body-transition-rotation/install-receipt.json.
Await James's test of manual Berkshire -> next and the structural button.
Confirmed Cruz initialization/reapply fixes are installed; exact historical
Berkshire failure and rotation cause remain unconfirmed. The new report includes
23 manual body transitions and signed incremental/cumulative roll diagnostics.

## CURRENT — 13 November 2026: body transition / rotation candidate validated

James authorized backup and installation after committing, explicitly resolving
the initial stage/install ambiguity. Candidate 3.0.3-indev is ready in
release/3.0.3-indev/body-transition-rotation and Desktop's Staged body transition
rotation folder. Core D35E7F58...F357CCB; installed core remains CEE8EF07...D08B
until the verified installation receipt is recorded below.

Cruz is suspended for native mass baseline initialization and its entire native
reapply routine is blocked on resized bodies. Full exceptions and rollback
failures are retained. Structural tests exercise 23 manual body transitions and
record root/bogie/interior poses and joints; >1 degree incremental/cumulative
root roll fails. No rotation physics changes. The historical blank Berkshire
refusal's exact cause remains unconfirmed; do not claim runtime recovery from
offline passes alone. See BODY_TRANSITION_REPAIR_3_0_3.md.

Final offline validation: 541,310 combined native assertions; 1,930 native load
restoration assertions; 143 native repeated-body/boiler/rotation/error checks;
5,562 matrix, 309 readiness and 24 coroutine/error/rotation regressions.
Build zero warnings/errors. No DV launched or automated; James owns game testing.

## CURRENT — 13 November 2026: post-install Berkshire refusal investigated

Read Player/UMM logs ending 22:40:26 and structural report at 22:32:45.
Installed core still matches CEE8EF07...D08B. Structural: 95/96 primary and
6/6 return-to-Erie passed; both 0-8-0 and 4-14-4 tender modes passed. Remaining
2-6-6-2 powered-tender case refused at 0.015 m/s versus 0.01 cutoff.
Fresh-spawn automatic conversion separately fails mass capture on Cruz's
unreadable mod_s282_belpaire mesh. Later manual Berkshire succeeds, then seven
switch attempts return false with a blank swallowed error; exact underlying
exception is not recoverable from these logs. Manual body conversion is not
covered by the legacy structural sweep. See BERKSHIRE_REFUSAL_3_0_3.md for
evidence, confirmed versus suspected causes and bounded next repair.
No production changes, new build, installation or DV testing in this check.
Rotation remains deferred; installed build remains the 22:20 conversion repair.

## CURRENT — 13 November 2026, 22:20 GMT: conversion repair installed

Installed James-authorized 3.0.3-indev conversion repair from source commit
458150e. Verified all 44 package files after backing up and hash-verifying all
113 files of the previous installed build. Settings and unrelated files preserved.
Backup: C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 3.0.3 before conversion repair 20261113-222000\RearrangedS282
Core SHA256: CEE8EF0720AD64C7A0A59802B9B14DA275432884ADFA8C0F69DC0C690844D08B
Receipts: release/3.0.3-indev/conversion-repair/install-receipt.json and the
Desktop Staged conversion repair folder. No new build or DV launch/testing.
Rotation remains deferred. Awaiting James's DV testing of repeat conversions,
4-14-4 -> Single -> 4-14-4 and 0-8-0 with both tender modes.

## CURRENT — 13 November: shared conversion repair staged, not installed

James deferred rotation and requested 0-8-0/4-14-4 repairs, then asked that the
shared code be robust across arrangements. Single renderer visibility now has
owned save/restore, fixing lazy 4-14-4 parts staying hidden after a Single visit
and covering other generated destination layouts. The structural sweep waits
up to three seconds on unchanged conversion safety gates; refusal diagnostics
name actual values, and stock restoration is checked once per case.

Build clean; 5,562 matrix, 309 readiness, 495 managed mesh/visibility and 350
actual-DLL private Unity assertions pass. These are bounded offline checks,
not full live conversion acceptance. Historical 0-8-0 failed predicate remains
unknown; persistent refusals will now be specific. Rotation untouched.
See [CONVERSION_REPAIR_3_0_3.md](docs/history/CONVERSION_REPAIR_3_0_3.md).
Staged in release/3.0.3-indev/conversion-repair and Desktop's Staged conversion
repair subfolder. Installed normalization DLL remains unchanged; no DV testing.

## Latest evidence — 13 November evening: rotation during structural matrix

James reports accumulating rotation while the matrix converts L-015. Latest
report has 93/96 passes: powered-tender 0-8-0 refused on an unspecified native
readiness predicate; both 4-14-4 cases failed oilcup bearing seating. All six
return-to-Erie cases pass. finalStockRestored does not compare physical poses;
root/bogie attitude drift is unmeasured. Body resizing/normalization was not
exercised by this matrix. Rotation cause remains unconfirmed. See
[ROTATION_3_0_3_INVESTIGATION.md](docs/history/ROTATION_3_0_3_INVESTIGATION.md) for preserved
evidence, narrow next diagnostics, and limits. Investigation only: the installed
normalization build below is unchanged. No DV test, rebuild or installation.

## CURRENT — 13 November 2026: settled tender and normalized boiler fix installed

James confirmed that manually rejected locomotives were stationary and settled.
Player.log from the 16:47 session records 19 attached-tender joint refusals and
7 boiler-content refusals; the 16:43 report passed the legacy 96-case gear
matrix, which bypasses the manual body/boiler/tender transaction. Actual joint
flags were not logged. Source and native fixture confirm the old Locked-only
assumption incorrectly rejected the game's ordinary Limited joint. Native
coupling adaptation completion does not itself change those motion flags.

Accept and preserve native Limited or strengthened Locked constraints. Keep
active-adaptation, stationary, connected-body/partner, hose, free tender rear,
track-end and swept-space checks. Do not recreate or force-lock the joint.
Manual boiler conversion scales total water/steam mass and total enthalpy by
new/current capacity; native pressure and water-fill percentage remain stable.
This deliberately changes inventory and stored heat during conversion, rather
than conserving absolute contents. Normal simulation and saved-content loading
are not normalized. Native mass/heat readouts update with the vessel. Closed
regulator/stationary requirements, unsafe pressure, overfill and target-grade
crown-sheet protection remain. Existing saves do not need migration.

Build zero warnings/errors. Actual-candidate native physics fixture: 6,357
assertions across all 51 profiles, hot resizing, native save reconstruction,
rollback, cold stock -> Super Single -> longest -> Single -> stock round trip,
and overfill/low-water refusal. 5,562 extracted structural assertions pass.
The combined native run completed the six detailed recipes, all twelve tender
cases (six arrangements in native Limited and strengthened Locked forms), and
Cruz compatibility before failing a strict float-equality heat-readout assertion.
The fixture now uses a relative float tolerance and private-field reflection;
only the affected physics section was rerun, against the same production DLL.
No claim that the whole combined run passed. Evidence is in
build/body-physics-3.0.3/normalization-validation and normalization-physics.
Physics rerun: 123.45 seconds, peak working set 3,261,542,400 bytes, below the
existing 4 GiB/240-second limits. No production rebuild for fixture changes.

The legacy runtime test explicitly reports manualBodyConversionVerified=false;
its success message no longer implies manual conversion acceptance. Selected
body checks remain snapshots after a deliberate manual conversion. No live DV
test, full radio transaction, or claim of exhaustive runtime coverage occurred.
James should retry stock -> Super Single -> long -> stock with connected tender,
rear clear, locomotive stopped and regulator closed, checking pressure/fill.

Installed 44 verified package files after a complete verified 113-file backup:
C:/Users/james/Desktop/Derail Valley Mods/Backups/RearrangedS282 3.0.3 before normalization fix 20261113-170939/RearrangedS282
Settings and unrelated files preserved; original 3.0.2 backup still intact.
Release, staging and installation receipts: release/3.0.3-indev/normalization.
Core SHA256: 57EA68095B55193B0254EBA73FBEFC06B178210E9F9C2089D019479DE71A9623
ZIP SHA256: 1352532D12F0C8216C63AB1D5AB6BC1F315E5F877FAE05542BD737BA9BC7948D
Installed with DV closed; awaiting James's gameplay testing. No publication.

## Previous installation record

## CURRENT — 13 November 2026: structural startup and door-bolt fixes installed

James reported clicking the structural button did not start it with two freshly
spawned stock S282s. Saved report showed2 eligible/loaded cars but no valid pair.
The log also records automatic spawn assignment to Santa Fe and a separate
conversion failure on unreadable s282_locomotive_smokebox_door_nuts. The old
report did not identify each rejected candidate, so the precise live pair is
not retrospectively established. Source review reproduced two selector defects:
requiring a stock arrangement for an unchanged control, and greedily choosing a
subject before finding a compatible distinct control. Both are corrected.
The control is left unchanged and compared with its own baseline. Its powered
tender must remain off; the subject still needs an attached regular tender.
Readiness failures now include candidate IDs, arrangements, tender presence,
powered-tender status and whether each role was found.

James explicitly approved disregarding the negligible smokebox-door bolts.
Only that normalized mesh name is excluded from measured components and retained
in the fixed stock residual. Other unknown unreadable components still refuse.
Native-only measurement did not locate that generated name; no guessed weight
or new catalogue measurements were shipped. The exploratory measurement output
under build is not current production catalogue provenance.

5,562 structural validator assertions pass, including exhaustive eligible-pair
patterns for0..4 candidates. Actual-DLL native mass fixture27 checks passes,
including unreadable bolts, unchanged ledger and refusal of other unknown meshes.
Build zero warnings/errors. These are offline fixtures, not a live button click
or full gameplay acceptance. James owns the retry; no DV launch/testing occurred.

Installed44 verified package files; complete previous3.0.3 backup113files:
`C:/Users/james/Desktop/Derail Valley Mods/Backups/RearrangedS282 3.0.3 before startup fix 20261113-133656/RearrangedS282`.
Settings and non-package files preserved; original3.0.2 backup remains intact.
Final package/install receipt: `release/3.0.3-indev/startup-bolts`.
Core SHA256 `81FFBD9FF6F89A2B0D26127C7AB73E9C739F3F02C0D7700F69F0EED93B1DA526`.
The earlier startup-selection candidate was superseded by the bolt fix before
installation. Older geometry/physics evidence retains its original DLL hashes.

## Previous installation record

## CURRENT — 13 November 2026: structural-check update installed

Selected-body3.0.3 checks now also validate quartering, axle/simulation counts,
steam connections, rear-driver followers and cylinder-cache consistency, reusing
existing reports. See [STRUCTURAL_3_0_3_REVIEW.md](docs/history/STRUCTURAL_3_0_3_REVIEW.md).
4,947 offline validator assertions pass across96 catalogue cases; build has
zero warnings/errors. This does not establish most/all runtime fault detection.
Body/physics/oilcup implementation is unchanged; earlier native evidence retains
its original hashes. No DV launch/testing was performed; James owns gameplay.

Installed and verified45 package files, preserving settings and non-package files.
Complete previous3.0.3 backup verified112files before overlay:
`C:/Users/james/Desktop/Derail Valley Mods/Backups/RearrangedS282 3.0.3 before structural update 20261113-124846/RearrangedS282`.
The earlier complete3.0.2 backup remains intact. Final package/install receipt:
`release/3.0.3-indev/structural-selected-validated`.
Core SHA256 `D5D9BEEBDD8B573051F0211D483B4B8E30C7AF3FD7BBC79A5DFC67917B1AD553`.
No push/publication. Run the structural button after each deliberate body selection;
the unconverted-stock matrix does not exercise all new body/boiler conversions.

## Previous installation record

## CURRENT — 13 November 2026: 3.0.3-indev installed for James's testing

James explicitly authorised backing up installed3.0.2 and installing the validated
3.0.3-indev Super Single package. Completed at 2026-11-13T12:35:38.7523103Z.
The complete106-file installed3.0.2 backup was hash-verified before overlay:
`C:/Users/james/Desktop/Derail Valley Mods/Backups/RearrangedS282 3.0.2 before 3.0.3-indev 20261113-123531/RearrangedS282`.
Its parent folder contains `backup-receipt.json` with the full original inventory.

Installed all44 package files and verified their hashes, including core, bridge
and original-only Single bundle. Settings.xml and all non-package files were
preserved. Installed core SHA256:
`9651E0A88287F3AA8D795ABF370FB56FE103FC42CC8E8CCF3E206C90D5271A98`.
ZIP SHA256: `624875338C20B9290B83D84A69614DBD950266C8AB0A179413216452B57CDFCE`;
source commit `e269c03`. Car Changer1.5.4 and LMS were already present.

Installation receipt: `release/3.0.3-indev/super-single-validated/install-receipt.json`,
also copied beside the Desktop ZIP. The build/staging receipts retain their
historical pre-install state. **No DV launch or testing was performed.** Gameplay
acceptance awaits James; no push or publication. Prior2.1.1 backups remain intact.

## Previous staging record

## CURRENT — 13 November 2026: Super Single3.0.3 staged; oilcup hold resolved

Integrated52cf1a3 +835e10d as2-2-2 Super Single at unchanged ID36. James selected
round fender reliefs; the0.637m axle-centred notches and native side-entry crosshead
cup seats now pass bounded offline clearance checks. Four total cups, always on.
No additional bracket/rail redesign. Read [SUPER_SINGLE_3_0_3.md](SUPER_SINGLE_3_0_3.md)
for exact code/model/test provenance, native-first seating correction and limits.

Final build: `build/body-physics-3.0.3/super-single-oilcup-final`, zero warnings/errors.
Final stage/receipt: `release/3.0.3-indev/super-single-validated`; Desktop folder
`C:/Users/james/Desktop/Derail Valley Mods/REARRANGED S282 3.0.3-indev`.
Core9651E0A88287F3AA8D795ABF370FB56FE103FC42CC8E8CCF3E206C90D5271A98.
Native affected fixture47,070 checks/5,760 cup-motion poses,33 contact checks,
15.68s/2.57GiB peak. Fender clearance10.48mm conservative; crosshead rail10.64mm.
Slider14,417 checks. Prior all51-body, structural, oil/save, settings and restoration
results are retained with explicit earlier provenance, not falsely labelled reruns.

STAGED ONLY. Installed3.0.2 remains unchanged (106file hashes verified).
No installation, DV launch/testing, push or publication. James owns gameplay
acceptance. The prior blocked Super Single and pre-Single3.0.3 artifacts remain
historical; the Desktop ZIP now identifies the completed offline Super Single build.

## Previous 3.0.3 body/physics checkpoint (before Super Single)

## CURRENT — 13 November 2026: 3.0.3-indev validated offline and staged only

James authorised all 51 body profiles and then explicitly authorised deriving
boiler/machinery weights from geometry and material density, superseding the
earlier hold for component reference weights. Implemented as a stock-anchored
engineering estimate; assumptions and limitations are documented in
[BODY_PHYSICS_3_0_3.md](BODY_PHYSICS_3_0_3.md). The complete approved plan is saved
in [BODY_PHYSICS_FLEET_PLAN.md](BODY_PHYSICS_FLEET_PLAN.md).

The combined-fixture blocker is resolved. Its synchronous conversion loops
prevented Unity's end-of-frame `Object.Destroy` from releasing temporary meshes.
Advancing real frames between resize phases/cases fixes that fixture lifecycle
error without changing or rebuilding production. Native allocation now returns
to about 82 MB between cases. Managed GC was enabled; it was not a mass-ledger
leak or an exception-formatting diagnosis.

Final staged package/receipt: `release/3.0.3-indev/validated-staged`.
Desktop copy: `C:\Users\james\Desktop\Derail Valley Mods\REARRANGED S282 3.0.3-indev`.
41-file ZIP SHA256:
`3418D2A6E6DB84B9973D358CCA329E072D00AFB777B071DE7E7E187456C8EFAE`.
The obsolete Desktop blocked marker is removed; current test instructions and
`VALIDATION_STATUS.txt` describe the passed offline validation and gameplay limits.
Stage only: NOT INSTALLED. No DV launch/testing, push or publication. James owns
gameplay acceptance after any separately authorised installation. All 106
installed mod files still match the pre-build hashes; installed version is 3.0.2.
Current core SHA256:
`8CC0045AE3D796897DAF014B5333A1601166998F1F57DAAAF02F42E005BBAEE8`;
bridge `6631C7ED0FC002C6AA57F52B3CDB8DE34C47015B47E861568598B81A1383BCFA`.
Build remains zero warnings/errors. Actual-DLL combined fixture passed 540,935
checks in 163.24 seconds, including all 51 body/boiler profiles and the six
detailed body/tender/Cruz cases. Sampled peak working set: 2.73 GiB, under the
unchanged 4 GiB guard. Native restoration remains 1,930 checks / 61 hook visits
against this same core. See `build/body-physics-3.0.3/memory-fix-validation` and
`restoration-fixture-corrected`. Most combined checks are individual vertices.
No complete animated fleet conversion or rail/gameplay acceptance is claimed.

Guarded failing reproductions are in `memory-isolation-01` and `-02`; the earlier
~20 GB failures remain under `confirmed-validation`, `corrected-validation` and
`physics-diagnostic`. The old blocked package and commit `5f0d33e` are preserved,
superseded by the validated staging above. Keep compact phase/memory traces and
native-run limits. Do not restore synchronous multi-case loops or rebuild an
unchanged DLL just because fixtures or documentation changed.

One existing review agent independently checked coding. Fixed findings include
zero-delta shared-mesh ownership, coherent boiler cleanup, separate tender mass
and its stock-ID shortcut, mass-save identity binding, and a frozen stock mass
moment. Native mass adds current resources once. Geometry filtering now counts
LMS frame sections despite their retained original mesh names, and includes the
tender's detail meshes named LOD0. The isolated geometry fixture estimates
42.45 t of identified components, with a 68.55 t stock residual and about
1.351 t/m barrel steel increment. These are estimates, not historic weights.

Implementation keeps arrangement running gear and bogies at existing geometry,
retains the seven legacy pilot offsets, conserves native water/steam mass and
enthalpy on boiler conversion, and refuses unsafe fills. New selections persist
explicitly; old 3.0.2 body-only saves retain legacy physics until deliberately
converted. Manual conversion still requires the fully attached loco/tender,
closed regulator and clear/free tender rear. No installation, DV testing,
push or publication occurred during this checkpoint.

## Installed baseline — 3.0.2-indev

James authorised the full 51-arrangement body/physics plan and requested the
next build be staged ONLY. Read [BODY_PHYSICS_FLEET_PLAN.md](BODY_PHYSICS_FLEET_PLAN.md).
Do not install the next candidate or launch DV. James is testing 3.0.2.

3.0.2-indev installation completed at 2026-11-13T02:37:30.0543558Z. Verified all
39 package files after overlay, preserved settings/non-package files, and
verified a full 105-file 3.0.1 backup at
`C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 3.0.1 before 3.0.2-indev\RearrangedS282`.
Receipt: `release/3.0.2-indev/final-reviewed/install-receipt.json`.
The earlier full 2.1.1 backup remains preserved. Installed core SHA256:
`EA6B684ED55EBFA90E19096A0420DAA780C612D4AF8E3EFF3ABAE0BB0C522AE4`.
Installation was not a DV test. No push or publication.

## 13 November 2026: 3.0.2-indev polish implementation and offline evidence

James tested 3.0.1: improved silhouettes; displaced windows, extended dome gaps,
short rear frame overhang, Cruz body conflict and attached-tender refusals.
Read [BODY_POLISH_3_0_2.md](BODY_POLISH_3_0_2.md). Test logs are preserved under
`build/body-polish-3.0.2/baseline`; the actual test rolled into Player-prev.log.
Two coupling-baseline conversion exceptions were also found (IDs 46/36).

Implemented/staged 3.0.2-indev on 0.3.0-dev, same six cases and unchanged gear /
bogie spacing. Fixes: existing/late cab joint anchors and child rigidbody poses;
two extension bays retaining the rigid dome opening; measured short rear frame
bars ending near the coupling with end caps; optional per-car Cruz firebox/window
suppression through native Car Changer reset/reapply with selections retained;
restore preparation / known 0.47 m legacy pilot movement before body validation.

James explicitly chose ONLY a fully attached normal loco+tender, regulator
closed, tender far end free and movement space clear. Manual conversion now
preflights the unit and moves the tender along its native track, retaining the
existing native joint / hose partners / chain and cock states. Between extreme
lengths this is 4 m. First supported placement stays wholly within one track
segment and refuses blocked space, ends/junction crossings and tight curves.
Saved-world restoration remains before native connections and never moves the
saved tender again. Do not revive the detached-tender-only manual rubric.

One agent reviewed the diff; four recovery/guard findings were fixed and
re-reviewed. Actual-DLL combined body/tender/Cruz fixture passed 534,837 checks
(mostly vertices), isolated installed Car Changer section 40, native early-load
restoration 1,915 / 60 hooks. The new window regression fails against 3.0.1 at
the reported old hinge anchor. Read the report for fixture boundaries, corrected
fixture assumptions, straight-track scope and exact gameplay limits.

Core SHA256: EA6B684ED55EBFA90E19096A0420DAA780C612D4AF8E3EFF3ABAE0BB0C522AE4.
Final package/receipts: `release/3.0.2-indev/final-reviewed`; current evidence is
`build/body-polish-3.0.2/confirmed-validation`, `confirmed-restoration` and
`final-build`. Final build corrects the settings-panel tender instruction and
passes the same full targeted checks. Earlier build/fixture directories are
historical provenance. Desktop folder:
`C:\Users\james\Desktop\Derail Valley Mods\REARRANGED S282 3.0.2-indev`.
The original polish pass staged only. The later authorised installation above
supersedes that deployment status. James performs DV testing.

Car Changer dependency was investigated against installed 1.5.4 and Cruz's working
bundle. It is promising for authored body/cab/window/wheel models, particularly
the Stirling Single, but its stock four driver slots are cosmetic and do not
replace Rearranged's axle/motion/length/physics ownership. No new required
dependency is added for polish. After James accepts polish, proceed to appropriate
fleet body recipes and boiler-dependent mass/steam capacity through measured
native simulation data. Keep current acceptance to these six; 2-2-2 rods remain
unfinished. Do not invent boiler/weight scale factors or start a fleet audit.

## HISTORICAL — 12 November 2026: rearward 3.0.1-indev installed

James corrected the body design: preserve each arrangement's existing running
gear geometry, wheel spacing/sizes and bogie positions. Hold the front fixed;
resize the barrel rearward and move cab/firebox plus rear coupling, allowing
extended cabs to overhang the existing trailing gear. Future wheelbase changes
must move whole groups/bogies, not add body-length-driven running-gear scaling.
This supersedes all front-moving/raised-reservoir entries below. Read
[BODY_LENGTH_REAR_3_0_1.md](BODY_LENGTH_REAR_3_0_1.md).

Built and installed **3.0.1-indev** on **0.3.0-dev**, as explicitly requested.
Same six cases: 36 -2 m; 0/34 -1 m; 10 exact stock; 39/46 +2 m. Removed the
extra small/large-engine length adjustments, giant driver shift, and reservoir
relocation. New `s282-b99-rear-ID` recipe keys avoid reinterpreting old metadata.
Front controls/coupling mounts and the separate native interior parent stay
fixed; selective cab roots, reloadable controls and coherent audio roots follow
the cab. Native deletion restores pooled audio child poses.

One integrated build passed with no warnings/errors. Actual-DLL targeted native
geometry/lifecycle fixture passed 512,964 assertions (mostly vertex checks),
and restoration/load fixture passed 1,915 assertions / 60 hook visits. Two
coarse-envelope fixture assumptions were corrected without rebuilding unchanged
production. One independent agent reviewed the coding; its three cab/audio
findings were fixed and re-reviewed. Evidence/limits are in the report and
`build/body-length-rear-3.0.1`. These are private native fixtures, not DV tests.

Installed all 39 verified package files, preserving settings and unrelated cache
files, after verifying the complete 102-file 2.1.1 backup at:
`C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 2.1.1 before 3.0.1-indev\RearrangedS282`.
Package/receipts: `release/3.0.1-indev`; Desktop: `REARRANGED S282 3.0.1-indev`.
Core SHA256: B97AB8C440D49876A1EB825C9D91A9F88E882BA6E8B2D56C40C60FF8E99149F6.

James owns DV testing; no DV launch, push or publication. Test only the six
layouts. Select from OUTSIDE the cab with BOTH chains/hoses detached, including
tender end. No player teleportation; 2-2-2 mechanism remains unfinished. Physical
multiplayer and unique recall remain unsupported. Appearance/motion, cab access,
tender/curve clearance and actual DV save/reload acceptance await James.

## HISTORICAL — 12 November 2026: reservoir blocker resolved offline

James chose to retain -1 m for 4-4-0 / 2-6-0 and relocate reservoirs/pipes. This
is implemented and built as 0.3.0-indev on 0.3.0-dev. Read
[BODY_LENGTH_RELOCATION_0_3_0.md](BODY_LENGTH_RELOCATION_0_3_0.md). This entry
supersedes the earlier pending/blocked entries below.

Final mount is 0.40 m outward, 0.75 m up, 0.10 m rearward from true stock in
both LMS LODs. Native straps become lower saddles. New rounded feeds use measured
sockets and cross ahead of the smokebox. Real body/contact/LOD surfaces follow;
short recipes are revision 2, others unchanged. All six agreed body deltas remain.

Actual-DLL six-case geometry/dimension/lifecycle fixture passed, with assembled
4-4-0 / 2-6-0 checks in both detailed LODs including the existing cylinder lifts,
guide poses and compressor offsets. No unintended tank/pipe intersections in the
tested assembly; intended sockets and saddle/board contacts are explicit. Vessel
board gap >=111.9 mm; full driver sweep gap >=276.4/470.4 mm. Coarse models and
contact meshes carry the raised pair. See the exact fixture limits in the report.

Final package: release/0.3.0-indev/reservoir-relocation/final/REARRANGED S282 B99
FORK 0.3.0-indev.zip. Desktop: REARRANGED S282 0.3.0-indev Reservoir Relocation
Final. Evidence/receipts: build/body-length-relocation-0.3.0/final. The first
relocation build was superseded after correcting a 50 mm bracket clash; retained
old blocked artifacts are historical evidence, not the current handoff.

No installation or DV testing. Keep testing targeted to the six arrangements.
Gameplay/appearance/full animation/save/curve acceptance belongs to James. No
push or publication. Do not infer multiplayer or unique-recall physical support.

## 12 November 2026 — reservoir relocation authorized, implementation in progress

James chose to keep -1 m for 4-4-0 / 2-6-0 and design reservoir/pipe relocation.
This supersedes the previous pause instruction below. Work remains on 0.3.0-dev,
label 0.3.0-indev. Read BODY_LENGTH_RELOCATION_0_3_0.md for the measured saddle
mount and feed route. Native assembled-clearance validation is pending; do not
claim the earlier shape-only fixture establishes that acceptance. No installation
or DV testing. Other four arrangements retain their existing body recipes.

## CURRENT STOP — 12 November 2026: blocked short-layout clearance

PAUSED as James requested for blockers. The 0.3.0-indev candidate builds but is
NOT accepted for installation. The -1 m 4-4-0 and 2-6-0 layouts introduce cylinder /
reservoir intersections on both sides. Existing cylinder lifts (+0.30/+0.21 m)
and reservoir offset (-0.10 m) must be included. Corrected native triangle checks
find 191/163 surface crossing points per side; existing stock-length layouts have
none. The first check incorrectly used stock cylinder height. Do not repeat that
assumption or mistake the per-vertex shape fixture for full assembled clearance.

See [blocker and pending choice](docs/history/BODY_LENGTH_BLOCKER_0_3_0.md). James has been asked
whether to retain -1 m and design a reservoir/pipe relocation (recommended), or
reduce the short preset to retain the mounts. Do not choose either, continue
geometry work or rebuild until he answers. The other implementation and native
restore evidence are preserved. No installation, DV testing, push or publication.
The unaccepted candidate still enables both short recipes; it is a blocked source /
build checkpoint, not a test-ready handoff. The entry below describes implemented
work and is superseded by this stop status where it implies acceptance.

## 12 November 2026 — measured body recipes enabled, 0.3.0-indev

Current work is on `0.3.0-dev` in this checkout. The attached early-restoration
brief is complete and the next measured recipe phase is implemented. This entry
supersedes the earlier inactive-feature entries below. Read
[BODY_LENGTH_RECIPES_0_3_0.md](BODY_LENGTH_RECIPES_0_3_0.md) for dimensions,
implementation, evidence and limits.

The six-layout matrix is 36 2-2-2 (-2 m), 0 4-4-0 and 34 2-6-0 (-1 m),
10 stock 2-8-2 (zero/exact originals), 39 4-14-4 and 46 2-10-10-2 (+2 m).
Stock anchors are z12.225/-1.335: 13.56 m coupling distance. Resized distances
are 11.56/12.56/15.56 m. Plain barrel cuts are z5.65/8.55 in car coordinates.
Cab/firebox/rear stay fixed; fittings, physical contact surfaces, all body LODs,
leading gear and the extended engine solvers consume the measured recipes.
The giant-driver rig still has hidden unfinished rods/guides; this is not a
finished 2-2-2 mechanism. Its driver shifts 0.25 m rearward for cylinder clearance.

Manual offline radio selection opts normal S282s into a recipe. Legacy saves and
automatic/random selections retain prior length. Both chains and hoses, including
the tender end, must be detached for length changes/restoring stock. No automatic
disconnection. Applied key/revision saves; native world loads restore dimensions
before all saved connections and defer presentation without moving those anchors.
Unique-car recall and multiplayer physical recipes are not enabled.

Native parenting was measured: collision reparents directly to the car; walkable,
item and camera groups plus chain/hose mounts move to the separate interior.
Resolve both prefab/live locations, protect physical ownership in snapshots and
reuse native BoundsUtil AABBs on live boxes. Do not restore the old prefab-path-only
publication assumption. Existing local exporter supplies unreadable body/contact
meshes; no game Read/Write changes or new dependency/DLL.

Six measured native-geometry cases and native export fallback passed in the private
Unity/Mono fixture. Part envelopes, stream retention, small-gear translations, large
fit solvers, dimensions, applied metadata and repeat/stock/pool restore are checked.
Native early-load checks passed 1,915 assertions/60 hook visits. Synthetic geometry
2,781 and legacy ownership 101 passed. Final reviewed candidate receipts and
fixture provenance live under `build/body-length-real-0.3.0/reviewed`; read their
scope, not just counts. No full sim/animation or actual DV save/gameplay acceptance.

Handoff package: `release/0.3.0-indev/measured-recipes/reviewed/REARRANGED S282 B99
FORK 0.3.0-indev.zip`, with Desktop copy under `REARRANGED S282 0.3.0-indev Measured
Prototype`. Build validation receipt is finalized alongside it. Older measured
recipe packages are superseded. Runtime-label correction required the last build;
subsequent fixture/docs updates do not rebuild identical production.

No installation, DV launch/testing, push or publication. Installed 2.1.1 remains
untouched. James owns six-layout appearance/motion, coupling/hoses, save/reload,
walkability and curve tests. Preserve current inherited source/history; do not
switch to the older b99 checkout or treat a build as gameplay acceptance.

## 12 November 2026 — two-stage saved-length restoration demonstrated; live resizing inactive

Completed James's attached build-session brief on `0.3.0-dev`, label
`0.3.0-indev`. The coupled save-load ordering blocker below is resolved at the
brief's bounded stopping point. No measured production recipes are registered;
live body resizing remains inactive. Current detailed report:
`BODY_LENGTH_RESTORE_0_3_0.md`; exact brief retained in
`build/body-length-restore-0.3.0/session-brief.txt`.

Native source confirms Awake prepares couplers/collision, and SpawnLoadedCar
creates the logic identity and places bogies before RestoreCarState. A baseline
private native-hook fixture verified required objects with sim/ECS/LMS absent.
No early bogie move was added: current descriptors only cover measured-to-be
authored anchor/collision-box edits. Real recipes needing pre-initialization
bogie placement need separate evidence, not copied fixture coordinates.

Implemented synchronous physical restore in the existing LoadingCarState postfix;
validated versioned key/revision metadata; template/identity preflight BEFORE
native deletion; an all-required-cars readiness barrier BEFORE the first saved
connection (including neighbour-first ordering); deferred idempotent presentation
completion without republishing length; separate stock physical ownership from
wheel snapshots; applied-only saving, unknown-data preservation, legacy defaults,
uncoupled stock restoration and pool/new-identity reset. The original dimension
transaction and guards are unchanged. No new DLL/dependency or car replacement.

Failure policy is concrete and tested: unsupported/incompatible recipes return
false before old cars are deleted. If early restoration fails after deletion,
no connection or post-load continuation runs; the Load finalizer invokes native
cleanup of the failed new world and returns false. It leaves the original save
untouched and does not recreate the already-deleted old world. Native cleanup
failure propagates as a fatal aggregate error. Do not silently load stock length,
bypass the uncoupled guard, or assume a restore-postfix exception is sufficient.
Physical payloads outside validated native world-load batches and multiplayer
physical connection restoration are explicitly unsupported pending evidence.

Baselines once: original compiled bridge 221 checks; actual native restore-hook
availability 31 checks; managed legacy spawn/save ownership 101 checks. One
integrated Release build passed with zero warnings/errors. Final actual candidate
DLL/private Unity-Mono restoration fixture: **1,915 assertions / 60 hook visits**;
dimension fixture 221; legacy ownership 101. Exactly IDs 36/0/34/10/39/46.
Native joint constructors/hose connections, both orderings/endpoints, old and
prepared snapshots, persistence, preflight rejection, failed commit/missing
readiness/runtime baseline, failed-new-world cleanup, repeated load, pooling/new identity,
stock reset and deferred failure are covered. World/rail/prefab spawn, proximity
target discovery, deletion internals and post-load stress settling are explicit
fixture boundaries; this is not a live game save/load or gameplay test. Earlier
unchanged geometry 3,987 / synthetic section 2,781 retain original limits.

Candidate/receipts/reports: `build/body-length-restore-0.3.0/`.
ZIP: `release/0.3.0-indev/early-restore/REARRANGED S282 B99 FORK 0.3.0-indev.zip`.
Desktop: `C:/Users/james/Desktop/Derail Valley Mods/REARRANGED S282 0.3.0-indev Early Restore/`.
ZIP SHA256 `5A5A3E351310D05721A43792D024E919E3439DCBB9BC85397FB86D63BD6A0E80`.
Core SHA256 `76A191E1D996D1B9FF5DF7F3162A1D9494FE56163F2F1442FA09CDDFA307EFFD`.
Both DLLs 0.3.0.0 / 0.3.0-indev; 39 package files, 33 protected seed files unchanged.
Earlier candidates and inherited uncommitted work are preserved. No production
rebuild after validation/documentation; fixture/docs provenance is separate.
No install, DV launch, profile/save creation, game automation, push/publication
or multiplayer acceptance. James owns later gameplay testing. Next authoring
scope is actual body/collider/fitting/LOD/running-gear recipes, not another
investigation of the already-demonstrated early-restore ordering.

## 12 November 2026 — uncoupled physical bridge built; paused at coupled save-load ordering

James authorized proceeding with the uncoupled-only physical prototype inside
the existing DLL, keeping six arrangements and `0.3.0-indev`, pausing for further
blockers. Branch remains `0.3.0-dev`; inherited dirty 2.1.1 work preserved.

Implemented `BodyLengthDimensions`: per-car snapshot of original native logic
identity, anchors, coupler-distance/bounds caches and readonly logic length;
guards for both chains/hoses, residual joints/adaptation; fixed rear and front
height/alignment; coordinated length/cache/bounds publish; geometry/commit
failure rollback; previous resized-state preservation; exact original restoration
including lazy-cache sentinels; pooled/replaced-identity and inconsistent-baseline
rejection. No new DLL, dependency, global patch or identity replacement.

The existing private Unity/Mono player verified 221 assertions across exactly
IDs 36/0/34/10/39/46, first with production source and then the **actual compiled
candidate DLL**, using the ORIGINAL installed game assembly. Native dimension
state, track occupancy and identity are exercised on detached inactive component
rigs/unregistered logic objects. Deltas are fixture stimuli, not S282 body recipes.
No live car/gameplay/visual, curve, save/reload or multiplayer acceptance claimed.
Earlier unchanged synthetic section 2,781 / cutter 3,987 checks remain applicable
with their original limits; no broad regression matrix was rerun.

**Further blocker, paused for discussion:** installed `CarsSaveManager.Load`
restores every car and then its couplings/hoses synchronously. Rearranged's
existing `ConventionalSpawn.ApplyWhenReady` yields a frame before applying
arrangements. A saved resized car would therefore reach this path with its
coupling joints already created. Refusing then leaves stock dimensions during
saved connection reconstruction; bypassing the guard moves connected anchors.
A versioned physical-length restore before native connections is required,
with failure resolved before coupling. Do not replace logic-car identity,
silently defer mismatched dimensions, or bypass the uncoupled guard. Exact
evidence/next boundary: `BODY_LENGTH_PHYSICAL_0_3_0.md` and retained actual
`build/body-length-physical-0.3.0/CarsSaveManager.cs`.

**Live resizing remains inactive, with no gameplay call sites or authored body
recipes.** The transaction/guard prototype is implemented, but the six actual
locomotive bodies, fitting/running-gear/LOD/collision coordination and save/network
recipe integration are not yet implemented. Do not call this a playable length
prototype or ask James to accept new body lengths in DV yet.

One integrated Release build: zero warnings/errors, both DLLs version 0.3.0.0 /
0.3.0-indev. Candidate and receipt: `build/body-length-physical-0.3.0/`.
ZIP: `release/0.3.0-indev/physical-bridge/REARRANGED S282 B99 FORK 0.3.0-indev.zip`.
Desktop copy: `C:/Users/james/Desktop/Derail Valley Mods/REARRANGED S282 0.3.0-indev Physical Bridge/`.
SHA256 `B1247D49C15C6B2A881A6181F52946A7D23F1E6A49D89EB52C8FEDECB1C5E640`.
39 package files; 33 protected seed members byte-identical; all 102 installed
mod files verified unchanged. The original foundation package is preserved.
Native result/hash: `build/body-length-physical-0.3.0/actual-core-validation/validation.json`.
Native-body bounds inspection used triangle-referenced vertices after correcting
unused vertices in subframes. Fixture Harmony loading/default-content corrections
did not trigger production rebuilds; actual-DLL probe explicitly preloads Harmony
as UMM does. Final fixture/docs are retained separately from production hashes.
No install, DV launch, profile/save creation, game automation, push or publication.

## 12 November 2026 — 0.3.0-indev body-length foundation; paused at physical integration

James requested exact branch `0.3.0-dev`, build label `0.3.0-indev`, and a bounded
initial matrix: very short 2-2-2; short 4-4-0/2-6-0; stock 2-8-2; extended
4-14-4/2-10-10-2. Read the attached feasibility report and current installed/source
guidance first. The report's suggested 3.0.0 is superseded by James's version.
Existing dirty 2.1.1 work was preserved; baseline inventory/source hashes and
HEAD `644f316` are in `build/body-length-0.3.0/baseline/`. No commit or push made.

Implemented exact six-case preset mapping and an independent section-resizing
helper reusing `ArticulatedFrameClipper`, preserving material/vertex channels,
rigid end sections, exact original for zero change, non-mutating source ownership
and disposal. **Live resizing is inactive; no production cuts/deltas, fitting,
collision, wheelbase, LOD, save or network recipe changes are wired in.** This
is not a completed six-locomotive visual or physical prototype.

James chose to investigate physical-length integration when the blocker arose.
Bounded installed-code review confirmed constructor-only readonly `Car.length`,
private TrainCar coupler-distance/bounds caches and coupling-time joint anchors.
Track occupancy reads `Car.length` directly. LMS MovePilot does not refresh these.
No supported native live-length refresh was found. Do not replace car identities
or silently accept stale dimensions. Implementation is paused for discussion
before an existing-DLL integration to update those dimensions; recommended first
scope is uncoupled-only length transitions including restoration. See
`BODY_LENGTH_0_3_0.md` for exact evidence, limits and next integration requirements.
No extra DLL/dependency or visual-only fallback was added.

One integrated Release build produced core and bridge with **0 warnings/errors**,
assembly version 0.3.0.0 / informational version 0.3.0-indev, and matching UMM
manifest/header. Archive: `release/0.3.0-indev/REARRANGED S282 B99 FORK 0.3.0-indev.zip`.
Desktop copy: `C:/Users/james/Desktop/Derail Valley Mods/REARRANGED S282 0.3.0-indev/`.
The package/readme/UMM clearly label body resizing inactive. Seed package members
outside the explicit DLL/metadata/readme/changelog changes retain byte identity.
Receipt, final production source snapshot, source/native DLL hashes and build log:
`build/body-length-0.3.0/`. Stable 2.1.1 archive/install remain unchanged.

Baseline reused clipper: 3,987 assertions / 206 partitions; new targeted helper
and mapping: 2,781 assertions / six cases, **synthetic geometry only**, including
UV seams, winding, rigid-end mapping, normals/tangents, restoration by original
reuse, repeatability, disposal and input rejection. Fixture deltas are not authored
S282 dimensions. No native Mono hook proof, native-body visual test, gameplay,
collision/curve/coupling, save/reload or multiplayer acceptance claimed. No DV
launch, install, save/profile creation, publication or game automation. James
owns later DV testing; this foundation has no new body-length gameplay to accept.

## 12 November 2026 — final 2.1.1 installed

James authorized installation. Installed the checksum-verified final release with DV closed; all 38 package files verified. All 64 other installed files, including personal settings, remain byte-identical. Full pre-install backup: `B:\GitHub repo\rearranged-s282-multiplayer\build\release-2.1.1\install-fdde4ece1b9c47b6951fceb65c0a4af7\backup`. Receipt: `release/2.1.1/install-receipt.json`. No DV launch or gameplay testing.

## 11 November 2026 — Nexus-ready 2.1.1 package

Requested release package: `release/2.1.1/REARRANGED S282 B99 FORK 2.1.1.zip`.
Desktop copy: `C:/Users/james/Desktop/Derail Valley Mods/REARRANGED S282 B99 FORK 2.1.1 Nexus/`.
UMM manifest, runtime/bridge informational versions and UMM header now label 2.1.1.
Before relabelling, all 131 runtime source snapshot hashes matched the audited
checkpoint. One offline Release build passed with zero warnings/errors; comparison
of 2,438 method bodies, locals and handlers against the audited binaries passed,
normalizing only the UMM header. Player docs are in `release-copy/2.1.1`.
The ZIP uses the patched 2.1 seed's unchanged assets, exporter and licences, with
new DLLs/metadata and concise README, options, catalogue, credits and changelog.
No testing guide, build receipt, personal settings, logs, source or caches included.
Nexus description/file copy and package receipts stay outside the ZIP.
Validation: `build/release-2.1.1/identity-report.json`, `release/2.1.1/release-manifest.json`.
No installation, upload, publication or DV launch. Installed build remains the
previous audited 2.1.1-beta.1; settings are untouched. Gameplay testing stays with James.
## 11 November 2026 — fixed 2.1.1-beta.1 installed with settings preserved

James explicitly authorized installation of the audited/fixed candidate. Installed
the exact core and bridge from checkpoint `0ab7f2a2c10c395293ebf11aee25906e905ff821`
into the normal `Mods/RearrangedS282`, with DV closed. Both installed DLL hashes
match `build/audit-fixes-2.1.1/build-receipt.json`; all 102 installed files were
verified, with only those two DLLs replaced. Personal `Settings.xml` and every
other file remain byte-identical to the immediate pre-install state.

Previous DLLs and settings are backed up and hash-verified at
`build/audit-fixes-2.1.1/install-backups/20261111-201051-90ee06a6/`.
Full installation receipt: `build/audit-fixes-2.1.1/install-receipt.json`.
Runtime version remains `2.1.1-beta.1`; display family remains
`REARRANGED S282 B99 FORK 2.1`. Existing ZIPs were not repackaged/replaced.
No rebuild, DV launch, gameplay automation, push or publication. Awaiting James's
DV checks: compound save/reload and repair preservation; cylinder-only automatic
reapply versus explicit truck/tender changes; stale radio hover; repeated reapply;
moving/LOD linkage appearance, independent traction, Erie front/tender exhaust;
host/guest consistency if used (both peers need the same fixed build).

## 11 November 2026 — bounded 2.1.1 audit fixes built; NOT installed at this checkpoint

James authorized the audited bug fixes and low-risk performance improvements,
preserving function, offline validation only, and explicitly **no installation**.
Candidate remains `2.1.1-beta.1`: `build/audit-fixes-2.1.1/candidate/`.
The installed feature build documented below and all release ZIPs are unchanged.

- Pending compound saves retain cylinder temperature, water, water-damage meter
  and phase for main/HP/tender engines until the matching arrangement restores.
  Native repairs while pending stay repaired. Explicit arrangement replacement
  and new flows retire pending stages. No save schema, IDs or calibration changed.
- Automatic cylinder sizing changes only that option in each car's installed
  profile. Other preferences require explicit reapply. Background attempts share
  the native running-gear guard and silently await closed regulator, settled
  force, slip/slide and independent groups.
- Radio hover clears when aiming onto an ineligible vehicle.
- Rod exports are reused within the current MeshFinder/game session; first use
  refreshes native resources, deleted exports regenerate, and each caller still
  owns its normalized editable mesh. Existing tender/pin disk-cache policy stays.
- Traction contact maps and buffers are allocated at binding with unchanged
  arithmetic and authority rules. Retarget meshes skip uploads/normals/tangents
  only for exactly unchanged geometry inputs. Transform, renderer, LOD and oil
  updates continue; no approximate threshold, culling or ECS-sync change.

Affected suites passed baseline before edits. Final offline checks: native
fleet/compound 22,785 + truck 7; actual candidate in private Unity player 770;
multiplayer core 190 / bridge 219; radio/settings 474; independent authority 31
plus existing port tests; articulated native 72 / graph 62; renderer lifetime
seven modes; linkage geometry 1,250,440 checks, 576 poses, 1,776 integration poses,
74 cases. Five original-source negative controls fail on the expected save,
radio, fleet-wait, redundant-upload and export-cache regressions. Final checks pass.

Fixture measurements: 10,000 force-routing calls allocate 0 bytes with buffers
versus 320,000 with the allocating API; 576 repeated poses cause no additional
mesh upload; repeated rod requests launch one exporter rather than two. These
are offline counts, not DV FPS measurements. Final core/bridge build has zero
warnings/errors. One concrete pending-repair correction required a second build.
Fixture-only corrections (test variable collision and omitted `.dll` in the
private-player argument) did not cause production rebuilds. Earlier graph/lifetime
results remain applicable to unchanged paths; final native/actual-DLL checks
cover the save correction. Evidence, hashes and local checkpoint receipt:
`build/audit-fixes-2.1.1/`.

All 102 installed mod files hash-verified unchanged. No DV launch, game/profile
automation, install, packaging, push or publication. **Awaiting James's testing**:
pending save/reload and repair; cylinder-only auto reapply versus explicit truck/
tender changes; valid-to-invalid radio aiming; cold/warm reapply; moving linkage,
LOD, explosion/repair appearance; independent traction and host/guest settings.
Do not install without separate authorization. Keep metadata/build-system
refactoring, ECS synchronization changes and physics retuning out of this task.

## 11 November 2026 — 2.1.1-beta.1 feature test built and installed

James authorized both fleet options, compound physics, build and installation,
then specified LP tender exhaust/chuffs and a working funnel. Completed on the
latest texture/changelog-patched 2.1 baseline. UMM family label remains exactly
`REARRANGED S282 B99 FORK 2.1`; runtime version is **2.1.1-beta.1**. Stable 2.1
ZIPs remain unchanged. This private physics feature build is not a new accepted
stable release and has not been published.

- Per-arrangement removal hides locomotive trailing trucks AND removes physical
  unpowered axles, updating native axle count/adhesion. Default: no removals.
  Tender axles are excluded. Explicit managed stock ownership persists on saves;
  untouched stock is never opted in by the preference alone.
- Fleet-wide working cylinder capacity checkbox defaults off. Native bore/area/
  volume follow final authored barrel height with native stroke retained. Safe
  reapply affects managed cars only; optional tender sizing is unchanged.
- IDs 37/41/42/43/45/46 now use finite rear HP -> receiver -> front LP. Erie43
  also supplies tender LP; front LP exhaust/chuffs feed the funnel and tender LP
  feeds its own outlet/readers. HP transfer is internal, without atmospheric
  chuffs. Detached tender takes no receiver mass. Simple layouts retain native
  simple expansion. The model is fixed-gamma ideal vapour, not two-phase/IF97;
  receiver sizing is gameplay calibration, not historically certified balance.
- Versioned compound save extension, native damage/oiling/repair integration,
  host authority, pending-load preservation and pooled-flow cleanup are covered.

Both DLLs built with zero warnings/errors. Offline production-native feature
checks: 22,690; shipping cycle comparison: 102,027; actual candidate in private
Unity player: 745; native-boundary truck checks: 7. Existing settings, ownership,
multiplayer, articulated lifecycle, matrix, lifetime and effects checks pass.
Package validation: 80 checks; all unchanged seed assets/exporter/licenses retain
byte identity. Fixture scopes/limits and exact reports are documented in
`FEATURES_2_1_1_IMPLEMENTATION.md` and `build/features-2.1.1/build-receipt.json`.
No DV launch or game automation; driving/audio/live multiplayer acceptance remains
with James. Targeted checks: `FEATURE_TEST_2_1_1.txt` (also installed).

Installed to the normal `Mods/RearrangedS282`; 40 package files verified,
101 previous files backed up and verified. Settings and all non-package files
are unchanged. Backup: `build/install-backups/2.1.0-before-2.1.1-beta.1-20261111-e8490e33/RearrangedS282`.
Receipt: `build/features-2.1.1/install-receipt.json`.
Core SHA256: `E47C133CA97E55390662073F0F1CDDC2F5B3DFF58807384EA84FA793841DE40D`.
Bridge SHA256: `98ECE56C36A200CA41DD127E92D17920F4760F65ECA7BAF5985279B49EA14CF1`.
Private ZIP SHA256: `FCF515A3B7D638273F4D8E7A51178BA0606D8885B4D53C1DE99032ACC8C28B31`.
Package/desktop paths are in `release/2.1.1-beta.1/release-manifest.json`.
No push, Nexus upload or publication.

## 11 November 2026 — 2.1 changelog clarification installed

At James's request, corrected three documentation points: the validation text now
distinguishes the texture-corrected core from the earlier identity comparison;
older 20/24-point oil saves must be saved through the corrected version before
mod removal for native-compatible projection; and affected Franklin wheels
temporarily use native appearance when Model Tweaks is present. The release
changelog and embedded Nexus copy were updated together.

Both authoritative 2.1 ZIPs and the installed changelog are updated. ZIP SHA256
`8E639815D735152F8EC7E75871B0411F82D374F4896DD7A81B808EB654769AED`;
core remains `B6D422127E15F90BC95B0D12C60EA8CBE548A09101F7AB1BC1EA07075FEBB8E8`.
Only CHANGELOG.txt changed within the 39-member archive; all 38 other members
are byte-identical. All 39 installed package files match; every other installed
file, including Settings.xml, is unchanged. Package validation passed 80 checks.
No rebuild, game launch, gameplay acceptance, push or publication occurred.
The previous archive, documentation and installed changelog are backed up in
`build/changelog-correction-20261111/prior-package-and-installed/`; receipt and
package report are in `build/changelog-correction-20261111/`. The runtime build
fingerprint remains the same as the texture-corrected core: its fingerprint
includes the two DLLs and runtime assets, not the changelog.

## 11 November 2026 — 2.1 texture correction installed

James reported atlas artwork across the new Franklin rod/crank and the steam
header end. The Franklin generated meshes had 0–1 UVs on the native rod atlas;
the generated header cap used a rectangle spanning several collar UV islands.
Franklin parts now use a small patch inside the measured native broad rod face,
including the gearbox bearing collar, with the native rod material. The cap
uses a small region of the original pipe shaft island. Geometry, original source
materials and explosion registration remain in place. Actual in-game appearance,
paint and explosion/repair appearance await James's testing.

The corrected 2.1.0 core and changelog are installed; all 39 package members
match, and the other installed files and settings were hash-verified unchanged.
Both authoritative 2.1 ZIPs were replaced with the revised package; previous
ZIP and replaced files are preserved under `build/texture-fix-20261111/before-texture-fix/`.
New ZIP SHA256 `BBFCCFBB34332427260105BBC53A23815328437353E2B48BE6E52442170FDA21`;
core SHA256 `B6D422127E15F90BC95B0D12C60EA8CBE548A09101F7AB1BC1EA07075FEBB8E8`.
Release version remains 2.1.0; multiplayer peers must use the same revised ZIP,
because build fingerprints include the core DLL. No game launch or publication.

Offline validation: baseline steam duct 112,498 checks, corrected 112,618 with
new cap-island assertions; Franklin UV patch checked inside the largest measured
native rod-face triangle; actual-DLL Unity mechanism fixture 16,252 checks for
five Franklin layouts/26 sides/24 phases, zero unexpected contacts; renderer
lifecycle modes passed; core build zero warnings/errors; package 80 checks.
The Unity fixture is headless and does not validate final materials or gameplay.
Receipt and reports are in `build/texture-fix-20261111/`.

## 11 November 2026 — stable 2.1 installed at James's request

Derail Valley was closed. Installed the exact39-file stable ZIP labelled
**REARRANGED S282 B99 FORK 2.1**, version2.1.0. All39 installed package files
match the release manifest. Seven existing files changed and ARRANGEMENTS.txt
was added; all62 non-package files, including Settings.xml, remain byte-identical.
The existing2.1 bridge was already the packaged build and remains unchanged.

All100 previous files backed up and individually hash-verified under
`build/install-backups/2.1.0-before-stable-2.1-20261111-4d61af08/RearrangedS282/`.
Receipt: `build/stable-2.1-20261111/install-receipt.json`, also beside both ZIPs.
Core SHA256`854EEB1DC01D8E35B69FA2C4427EA39D7E283C2C1B47EE68DD1AD935BFE53DD8`;
settings SHA256`9645E3727F1E176709345887C609235A2CD6C7D26F2ED5B7A755FA3E33D516C2`.
Both stable release ZIPs remain unchanged. No game launch, save edit or publication.
James owns gameplay/structural and multiplayer acceptance. This entry supersedes
the packaging-only installation status below.

## 11 November 2026 — first stable 2.1 UMM/Nexus package prepared

James explicitly requested first-stable packaging with all implemented features
and fixes and exact label **REARRANGED S282 B99 FORK 2.1**. Version is2.1.0
in manifest and informational metadata,2.1.0.0 in both assemblies. Core title,
product and UMM header carry the exact label. See `STABLE_2_1_RELEASE.md`.

Authoritative new ZIP: `release/2.1-stable/REARRANGED S282 B99 FORK 2.1.zip`;
desktop copy in `Derail Valley Mods/REARRANGED S282 B99 FORK 2.1 Nexus/`.
SHA256`7A9EF0836F19D6EF5D449EDABA588FAF0DB8CDAABC7FAE6A7A8DA19DD0951FBD`.
39 files,80 package checks pass. Complete player README/options/catalogue,
cumulative changelog since original/B99 development, credits and plain Nexus
copy are under `release-copy/2.1/` and beside the ZIP. Assets/exporter/licences
retain protected byte identity. No personal settings, API, logs or PDBs bundled.

Stable core SHA256`854EEB1DC01D8E35B69FA2C4427EA39D7E283C2C1B47EE68DD1AD935BFE53DD8`.
All432 types/2,259 methods match the validated pin-repair core except its one
UMM title literal; locals/handlers also compared. Assembly metadata is stable.
Previously validated2.1 bridge reused unchanged. Final core build zero warnings/
errors; one additional build corrected the concrete AssemblyTitle property.
Evidence/receipts: `build/stable-2.1-20261111/`, manifest beside each ZIP.
Local source checkpoint is recorded there; active branch/index left unchanged.

Older `S282 REARRANGED B99 FORK 2.1.zip` copies are preserved and superseded;
they predate owned-locomotive/final pin fixes. Installed trace DLL/settings are
unchanged. No installation, DV launch, push or publication. Stable is James's
release designation; latest gameplay and multiplayer acceptance remain with him.

## 11 November 2026 — Franklin pin visibility repaired, offline only

See `FRANKLIN_PIN_REPAIR_20261111.md`. Installed S282ModelTweaks1.1.0 owns
the disabled native wheel renderers and visible child wheel replacements;
the paintable child includes its own pin. Franklin was splitting the hidden
native mesh and copying its disabled state, leaving that child pin drawn.
The reversible pin lease now uses native wheel bodies/pins on affected Franklin
wheels and temporarily hides the exact known replacement root. Switching away
or failed binding restores its prior activity and native renderer state.
Model Tweaks paintable wheel appearance is consequently replaced by native
appearance while Franklin is active, then restored outside Franklin.

The previous trace DLL fails the new regression. Repaired actual-DLL Unity
fixture:16,252 checks, all five layouts/26 sides/24 phases, including exact
installed replacement geometry, duplicate suppression, rollback and rebind.
Native control:13,624 checks includingID10; eight recorded failures pass the
validator with fixture rod/pin observations. Quartering1,917+310, structural
matrix2,758/96 and all seven renderer-lifetime modes pass. One clean core build;
candidate/evidence under `build/franklin-pin-repair-20261111/`. Quartering stub
was missing GetInstanceID from the preceding trace change; fixed the fixture.
The original live89/96 +5/6 remains historical, not a fresh gameplay pass.

No installation, package replacement, publication or DV launch. James owns
the game rerun; installation requires separate authorization. The installed
trace DLL/settings and prepared2.1 archives remain untouched. Local source
checkpoint details and hashes are in the repair receipt.

## 10 November 2026 — owned S282 2.1 test build installed

James explicitly authorized installation for his testing, preserving settings and
leaving the 2.1 release ZIP alone. Confirmed Derail Valley closed. Installed the
validated private core and optional bridge plus a test-labelled Info.json only:
version2.1.0, display `S282 REARRANGED B99 FORK 2.1 (owned-locomotive test)`.
Core SHA256: `D62193779E6BB06CBB676B40429DB66419C3272A332D1493EFF319DEAB2B2E16`.
Bridge SHA256: `B111C55690C2BB5A4F0F2B49DD3A5A35BBD2A1E182479CB930F2D492959ADA13`.

All100 previous2.0.9.9.2 files backed up and individually hash-verified under
`build/install-backups/2.0.9.9.2-before-owned-2.1-20261110-4031dc4e/RearrangedS282/`.
Only three files replaced; the other97 files, including Settings.xml, remain
byte-identical. Settings SHA256 remains
`9645E3727F1E176709345887C609235A2CD6C7D26F2ED5B7A755FA3E33D516C2`.
Receipt: `build/owned-2.1/install-receipt.json`.

Both desktop and repository 2.1 release ZIP copies remain unchanged, SHA256
`7AA964257933E1C4D7EF1A1D991392BA22110B3286D469EF4454CC34C4B606EC`; neither
contains the owned/save feature yet. No rebuild, ZIP replacement, publication,
game launch or save/profile edit. Gameplay acceptance remains with James; see
`OWNED_LOCO_2_1_IMPLEMENTATION.md`. This supersedes the installation status below.

## 10 November 2026 — owned S282 and oil-save compatibility implemented, offline only

James authorized implementation for 2.1 and offline checks, explicitly excluding
installation and replacement of the prepared release ZIP. See
`OWNED_LOCO_2_1_IMPLEMENTATION.md` for the behavior, format, exact evidence and
remaining James-owned game acceptance. Native identity owns graph/oil preparation,
arrangement save/load and cleanup; manual conversion is separately gated by the
matching native restoration controller's completed loading and S9/S10 state.
Unknown unique cars retain data but cannot convert. Unique new spawns stay stock.
Late LocoOwnership validation no longer loses the previously unread arrangement.

Owned oiling saves project six native records plus a versioned 18-point extension;
old 6/20/24-point inputs remain readable, future/unknown extensions are retained,
and startup ticks/interim saves do not lose pending extra oil state. Actual native
flow/Harmony removal on .NET Framework 4.8 passes, including a second unpatched
native save/load. No GUID/livery/type/ownership/restoration/tender reference changes,
shared-prefab edits, dependency or separate persistence service were introduced.

Final offline checks: spawn96, native oil696, actual Harmony removal4, articulated
native72 + graph61, radio468, bridge219 + core174, Delta134. Integrated 2.1 core and
bridge build: zero warnings/errors, private `build/owned-2.1/candidate/` only.
Baseline checks passed before edits (spawn75, oil655). Fixture corrections and the
new decimal-comma validation fix are explained in the implementation note.
All100 installed files and both existing ZIP copies are hash-unchanged.
The installed version remains2.0.9.9.2; the existing2.1 ZIP does NOT contain this
feature. No game launch, save/profile mutation, install, package replacement or
publication. Game/garage/purchase-sale/removal/multiplayer acceptance awaits James.

Local checkpoint `37fa2bc0782ffa4c820a299177d3545154465d2c` on
`codex/owned-s282-2.1-offline-20261110` preserves the current runtime source
(including the pre-existing Franklin/2.1 changes), feature fixtures and notes.
It was created with an isolated index; the active `codex/s282-multiplayer` branch
and normal index remain untouched. It is not pushed. The private build receipt
records both this snapshot and the original dirty-base provenance. Final runtime
source hashes match that receipt; all102 protected installed/ZIP files rechecked.

## 8 November 2026 — Franklin mechanical drive clarification

An offline 2-4-4-2 (ID31) rigid-crank/input concept has been modelled and swept
at 720 phases on four sides; see `experiments/franklin-input-prototype/README.md`.
Its own rods clear in the straight sampled fixture, but the actual main pin
intersects the arm eye in 447–632 of 720 poses per side; a wheel-relative fit
lower bound exceeds the eye slack. The simple rigid eye is not viable as-is.
Input stub stops 0.724 mm before a solid gearbox cover and is not a real input.
Static inspection OBJs and evidence are retained. No production or install change.

Follow-up 2.0.9.9 measurement is in `FRANKLIN_2099_DETAIL_MEASUREMENTS.md`:
fitted native wheel rim centres, solid gearbox-cover centre, 24-phase selected
rod/box distances and actual shaft-joint/rotation observations across all five
layouts. The existing shafts sample at two turns per wheel-animation cycle;
their joint surfaces overlap in sampled straight poses. This is not a candidate
crank-clearance or gameplay pass. Private fixture controls pass; exact source
and result hashes and geometry limits are recorded. No production changes.

James selected 2.0.9.9 beta as the baseline moving toward 2.1 stable. Initial
offline 4-phase measurements of wheel-origin, actual presented pin and box
origin across all five layouts are in `FRANKLIN_2099_MEASUREMENTS.md`, with
104 pose records under `evidence/franklin-measurement-2099/`. The measured
box transform origin is not a confirmed input shaft axis, and wheel transform
origin is provisional; measure both before committing crank geometry. New
private fixture passed after regenerating stale generated configuration; no
production rebuild, game launch or installation occurred.

Patent first sheet has now been visually inspected; the labelled, unmodified
linework is `FRANKLIN_PATENT_ANNOTATED.png` (editable overlay SVG alongside).
`FRANKLIN_POST_2_1_PLAN.md` now contains the candidate part inventory and the
important existing 13.5 mm rod/wheel orbit discrepancy: prove both crank
endpoints before selecting constraints or new runtime motion. Gearbox reuse,
clearance, shaft phase/ratio and final 2.1 baseline remain unproven. This is
research/design, not an implemented or validated repair.

The post-2.1 roadmap entry is in `TODO.md`; the linked plan now includes the
Franklin US2441199A Figure 1/1a reference and numbered crank-to-cambox parts.
The patent text describes a wheel-axis-centred return-crank eye and flexible,
sliding input to a fixed gearbox; visually inspect the actual drawing before
choosing geometry. Research only; the 2.1 baseline remains to be identified.

Follow-up comparison and proposed post-2.1 work are in
`FRANKLIN_POST_2_1_PLAN.md`. Upstream `origin/main` explicitly enabled the
native crank on its duplex setup, and its Franklin shafts and crank had
separate clip tracks; the original TODO described Type B as incomplete.
The current bundle, prefab variants and clips match upstream. The plan maps
all five current layouts and preserves independent phase and articulation;
it does not claim a fresh original or current in-game comparison. Research and
planning only; no implementation, build, installation or DV launch.

James reports that players miss the crank and asks whether Franklin needs it.
The T1 Trust describes Franklin Type B driven by a return crank on the main
driver crankpin, gearbox and jointed driveshafts to the cam gear:
https://prrt1steamlocomotivetrust.com/faq/ . A timed mechanical input is needed;
the absence of a Walschaerts rod train does not mean there is no drive. Other
arrangements may drive the camshaft differently. Do not claim the hidden arm was
mechanically unnecessary in a real locomotive merely because it was disconnected
in this model.

The 6 November evidence establishes the narrower software result: the hidden
native Walschaerts arm had no modeled Franklin joint, and its renderer did not
drive the separately animated shafts or simulation. The recorded solid-cover
intersection remains an overlap, not proof that the arm was a valid connection.
Hiding it removed a visible crank-like feature and does not provide a plausible
replacement drive path. Original upstream TODO also says the rest of the Franklin
Type B gear needs modelling. The exact intended original drive path and extent of
the current visual gap remain unverified; compare original assets and in-game
poses before designing a replacement. A coherent Franklin drive is a possible
post-2.1 project, not an established need to rebuild the entire system. Preserve
the existing physics, phase and articulation unless evidence requires changes.
No code, build or installation was changed for this clarification.

## 6 November 2026 — 2.0.9.9 Franklin renderer correction built and installed

James authorized implementation, affected checks, a corrected beta build and
installation with backup/settings preservation. Installed version is **2.0.9.9**.
Only the native Walschaerts return-crank detail/coarse renderers are suppressed
on Franklin31/32/38/40/47. Source bones stay active; real native pins, main/coupling
rods, Franklin shafts, controllers and cylinder geometry remain. Stock, Mallets,
Erie and Little Boy keep their Walschaerts gear. No physics/network/save policy
changed. Runtime source inventory differs from2.0.9.8 in exactly four files:
Articulated/Triplex setup and Quartering/Stage2RuntimeChecks diagnostics.

The updated diagnostic distinguishes `unusedEccentric` from `driverPins`. It
requires hidden unused detail/coarse/connecting-rod presentation, retained source
bone/mesh, visible meshed main rods and actual native driver pins in detail LODs.
Expected actual pin counts are8 for31/32,6 for38/40 and12 for47. The old
`compactTriplexCrankPins` field counted the unwanted arm and has been removed.
Catalogue/matrix remain51arrangements and96 main structural cases.

Affected validation passed:

- Compact setup:1,139 checks /96 repeated cases.
- Quartering:1,917 checks +290 linkage checks /96 cases /163 engine pairs.
- StructuralMatrix:2,758 assertions /96 cases; StructuralReadiness:21 checks.
- RendererLifetime:all seven modes; FranklinOutlets:10,740 checks /1,512 cases.
- New-core native Unity sweep:720 phases,two patterns,straight support, all five
  Franklin layouts plus nativeWals10:8,640 layout poses,250,596 checks,zero
  unexpected contacts. All37,440 Franklin engine-side samples hide the arm;
  native control hidden samples=0. Actual pin seating and remaining pairs pass.
- One integrated Release core+bridge build:zero warnings/errors. Package:80 checks.

Evidence/receipts: `build/franklin-fix-2.0.9.9/`; compact setup at
`build/franklin-crank-fix-2099/compact-setup/`; diagnostic fixtures at
`build/franklin-hide-diag-20261106/`. Earlier differential evidence remains scoped
to its recorded pre-implementation candidate. Geometry/phase fixtures and managed
structural tests do not establish full TrainCar/gameplay or live multiplayer acceptance.

Test ZIP:
`C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-2.0.9.9-beta-Test\RearrangedS282-B99-2.0.9.9-beta.zip`.
Repository copy: `release/2.0.9.9-beta/RearrangedS282-B99-2.0.9.9-beta.zip`.
38files,32 protected2.0.9.8 package members byte-identical; six intended runtime/
manifest/tester-document members updated. Plain README/changelog/credits retained.

SHA256:

- ZIP: `CFBA4E3B84DE1ECD08278D44D3C8B510827D2E7AF5CF420D2748D0A5F3D38BBB`.
- Core: `F177C78ED795A7503B6A030783B870AF819A23668809D4636A1E47DC68BE9A92`.
- Bridge: `6881DB0BEED88D75A680517D88DABC371752082A35FA3E6910A59646D6CD8466`.

Complete previous2.0.9.8 installation backup,100 files individually verified:
`B:\GitHub repo\rearranged-s282-multiplayer\build\install-backups\2.0.9.8-before-2.0.9.9-20261106-120359\RearrangedS282`.
Installed38 packaged files by verified overlay. All other existing files preserved.
Settings.xml SHA256 remains
`9645E3727F1E176709345887C609235A2CD6C7D26F2ED5B7A755FA3E33D516C2`.
`install-receipt.json` records the backup and installed hashes. No DV launch.

This is an uncommitted local test build from checkpoint644f316 plus the recorded
source hashes; dirty provenance is explicit. No commit,push,Nexus upload or GitHub
release performed. The2.0.9.8 final release archive is unchanged.

Awaiting James's2.0.9.9 testing: rerun structural sweep; inspect both sides of all
five Franklin layouts through a revolution,near/far views,reapply; switch to stock
and Walschaerts (including Little Boy),then back. Check pooling and explosion/
repair. Old2.0.9.8 structural captures remain historical,not a2.0.9.9 pass.

## 6 November 2026 — pre-implementation Franklin crank investigation

Read the latest `FRANKLIN_CRANK_ROLE_INVESTIGATION_2026_11_06.md` before repair.
The crank mounts on the wheel crankpin, but its free stud penetrates a SOLID
Franklin cover: no modeled aperture/socket/bearing or drive joint was found there.
Earlier claims that the intersection established a necessary Franklin connection
are withdrawn, as is the earlier main-rod-bearing claim. Actual rod bearings use
separate native wheel pins.

The private renderer-only candidate passes the corrected720-phase comparison
across Franklin31/32/38/40/47:26engine-sides,37,440detail/coarse-hide samples,
4,075,200transform comparisons,51,840dynamic-retarget mesh comparisons. Other
renderer states and actual pin seating are preserved. Native WalsID10 stays visible.
Follow-up24-phase checks pass15 baseline/candidate renderer restoration cycles.
Smallest tested change: hide only native cutoff-base detail/coarse renderers in
the two Franklin setup methods; retain source bone, rods, pins, shafts and casing
geometry. Keep stock/Walschaerts/Mallet/LittleBoy out of scope. Implementation
must also correct diagnostics demanding a visible crank/bearing.

James owns gameplay: full TrainCar switching/pooling and production LOD binding
remain outside this offline proof. Production code, installation/settings and ZIP
are unchanged; no production build, install, commit or push. Only private evidence
and these notes changed. The previous synthetic bend contact does not reproduce
James's straight-track clipping and must not justify cylinder changes.

## 5 November 2026 — final package record and GitHub source push

James requested pushing the 2.0.9.8 final-beta source and updated docs to his
GitHub fork, and specified no BBCode. Source target is remote `james`,
`https://github.com/james-taplin/dv-rearranged-S282.git`, branch
`codex/s282-multiplayer`. This source publication does not upload a Nexus file
or create a GitHub binary release.

The source/docs push completed successfully through commit
`ed094c293e45c175b91cd7246429127b29cc0632`, advancing the remote branch from
163d081. This handover confirmation is committed and pushed afterwards. No force
push, upstream/origin update, GitHub binary release or Nexus upload was performed.

Authoritative final Nexus upload ZIP:
`C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-2.0.9.8-beta-Nexus\RearrangedS282-B99-2.0.9.8-beta.zip`.
Repository artifact copy: `release/2.0.9.8-beta/RearrangedS282-B99-2.0.9.8-beta.zip`.
SHA-256: `4D6286CEE5FD7A72EA8D607AC7F233D9ACD136084407B54999C3009DE570664C`.
38 files, 80 package checks passed; tested/installed DLLs and native cups remain
unchanged. Do not substitute the older Multiplayer-Test ZIP for this final copy.

Current release text uses **plain text**, with Markdown for repository guides.
`release-copy/2.0.9.8-beta/NEXUS_DESCRIPTION.txt` contains the complete description,
full changelog since 2.0.9.3-beta and credits. DESCRIPTION.txt is description only;
CHANGELOG.txt is the complete standalone changelog. Updated NEXUS_RELEASE_COPY.txt
points to the plain-text files. Removed this release's three BBCode companion
files from source and both artifact folders; historical release directories are
unchanged. The upload ZIP was already free of BBCode, so no repack/rebuild was
needed and its hash is unchanged. The packager now exports the plain complete
description when present. Earlier BBCode preparation notes below are historical.

Source checkpoint defddeb and the following handover/package record remain in
the branch history; this push includes all later plain-text documentation changes.
Original build provenance and verified-source checkpoint are still distinguished
in the release manifest/receipts. Runtime source inventory still matches the
tested 2.0.9.8 build. Structural acceptance remains 96/96 plus six return cases;
remaining visual/driving and live multiplayer feedback is for the final beta.

## 5 November 2026 — 2.0.9.8 Nexus final beta READY, not uploaded

Completed James's requested final-beta packaging, full changelog since
2.0.9.3-beta and release docs. Native cups are retained as James confirmed.
Upload this archive (not the earlier Multiplayer-Test ZIP):
`C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-2.0.9.8-beta-Nexus\RearrangedS282-B99-2.0.9.8-beta.zip`.
Repository copy: `release/2.0.9.8-beta/RearrangedS282-B99-2.0.9.8-beta.zip`.
ZIP SHA-256: `4D6286CEE5FD7A72EA8D607AC7F233D9ACD136084407B54999C3009DE570664C`.
Runtime/manifest version remains 2.0.9.8; archive/file copy labels it final beta
before 2.1 stable. The installed mod is unchanged.

Package validator: **80 checks passed**. Archive has 38 files. A complete entry
comparison against the tested 2.0.9.8 ZIP confirms **33 byte-identical entries**;
only README, CHANGELOG, CREDITS, MULTIPLAYER_TESTING and UMM_OPTIONS changed.
Core remains `F5AF66BC78111AA35B402B23BCFDCD162E3D8A0A21AD11486B923AEF9E20C400`;
bridge remains `C1D5BB2AF7F0EC4E0AE3DCA244AB0969A123A9B535730B5D8F1A3970C99E0DA4`.
Both match the installed DLLs. Assets/exporter/licences and manifest are unchanged.
No settings, API, PDB, captures, caches or logs are bundled in the upload ZIP.
No runtime rebuild was performed for release copy.

All release text is in `release-copy/2.0.9.8-beta/` and copied beside the desktop
archive. CHANGELOG.txt covers the complete development sequence since 2.0.9.3-beta,
including restored linkages, Franklin pins/triplex clearance, both renderer
retirement fixes, multiplayer wreck/tender state, OBJ import, new layouts,
offline fixture repairs, arrangement count and structural identity/readiness.
README.txt is plain text; UMM_OPTIONS.md is current; credits/attributions retained.
NEXUS_DESCRIPTION_BBCODE.txt contains description + full changelog + credits;
DESCRIPTION_BBCODE.txt is description alone. BBCode balance and plain README
format were checked. FILE_INFO.txt and NEXUS_RELEASE_COPY.txt provide upload copy.

Clean local source checkpoint: `defddeb22021884b1024197a81e9e63a2116832d`.
All 120 runtime source files/inventory match the original build receipt. Separate
`build/nexus-2.0.9.8-verified-source/build-receipt.json` explicitly records
receiptKind=verified-source-repackage, the later clean checkpoint and the
original build's 47e8ac7/dirty provenance; original build receipt is preserved.
It does not claim that the original build was made from a clean tree. The normal
packager's clean-source checks passed against this verified checkpoint receipt.
Release manifest carries both provenance records. CHECKSUMS.txt, receipts,
package-validation.json (80 checks) and package-identity-check.json are beside the
desktop ZIP. Evidence is also in `build/nexus-2.0.9.8-validation/` and
`build/nexus-2.0.9.8-identity.json`.

Gameplay evidence remains James's **96/96 stationary structural cases + six
return checks**, with stock/preferences restored. The successful session had
Multiplayer absent; moving clearances, sustained driving/performance and live
host/guest acceptance are not certified by that result. Release wording retains
these beta limits and does not promise error-free/perfect performance.
No game launch, installation, push or upload during preparation. James owns
Nexus uploading and final beta feedback before 2.1 stable.

## 5 November 2026 — Nexus final beta preparation authorized

James confirmed retaining the native cups and requested a Nexus-ready 2.0.9.8
final beta ZIP, current release notes/docs and the complete changelog since
2.0.9.3-beta. Player copy is under `release-copy/2.0.9.8-beta/`, including plain
README/changelog, options, preserved credits, file information and full Nexus
BBCode description with changelog and credits. Runtime version stays 2.0.9.8;
release archive naming is 2.0.9.8-beta to distinguish the player-facing final beta
from the earlier Multiplayer-Test ZIP. No native cups or gameplay code changed.

Preserve the installed/tested core and bridge byte-for-byte; do not rebuild for
these documentation changes. The existing build was made from checkpoint
47e8ac7 plus uncommitted changes. For release packaging, save a clean local source
checkpoint, verify its entire runtime source inventory against the original
build receipt, and create a separate verified-source-repackage receipt carrying
both the new checkpoint and original dirty-build provenance. The original build
receipt remains untouched. Package.Nexus.ps1 retains its clean-source checks and
now carries those provenance fields into the release manifest. No push/upload
is authorized or performed by this preparation task.

The successful stationary structural run is 96/96 plus all six return cases,
with stock/preferences restored. Current gameplay/clearance and real host/guest
acceptance remain beta feedback; Multiplayer was absent in that run. Full
changelog distinguishes new changes from retained 2.0.9.3-beta tender/Mallet fixes
and does not claim universal clearance, zero errors or profiled performance.

## 5 November 2026 — 2.0.9.8 live structural sweep PASSED; guide cup reviewed

James completed the installed 2.0.9.8 sweep: **96/96 main cases and all six
return-sequence cases passed**, with finalStockRestored=true and
tenderPreferencesUnchanged=true. Subject L-033, control L-093. The report timestamp
is 22:39 and the matching log confirms all 96 stationary cases passed. Preserved
report, log, summary and supplied screenshot under
`build/structural-results-2.0.9.8-20261105/`. This supersedes the earlier failed
readiness run as current structural evidence. Motion/clearance remain explicitly
unverified by the test, and Multiplayer was absent in this session.

James reported too many/front misplaced cups on Little Boy and other layouts.
He clarified: **preserve native cups; fix only extra/misplaced cups**, then
identified the cup on top of the crosshead guide as the suspect. Native baseline
and current binding source distinguish three native providers per side:
Oiling0 on the fixed guide, Oiling1 on the moving crosshead, Oiling2 on the main
rod big end. See native provider paths in
`evidence/pacific-hudson-valve-gear/native-animation.json`, B99Oilcups.cs and
WheelRearranger.OilCupMounts.cs; this agrees with prior on-disk native inspection.
The original guide cup is retained, not a newly added crosshead cup. Do not delete
it as a duplicate or remove legitimate crank-pin coverage to reduce the count.

Little Boy and Mallet both report 16 active cups: 12 crank-pin cups (two native,
ten added), plus the four native guide/crosshead cups. Prairie and Scotch each
report ten (six crank-pin plus those four); stock retains six native cups. Little
Boy has no duplicated refill ports, no mount pairs within the diagnostic's 10 mm
overlap threshold, complete coverage, and micron-scale provider/seat gaps.
These counts and checks are against the current allocation plan; they do not
independently establish that every visible cup is physically correct. The saved
report does not include per-cup positions/paths for exact screenshot matching.
No new duplicate or misplaced added cup was demonstrated by this review. A cup
visibly floating off its legitimate guide would still warrant a targeted mount
correction; the user's reported visual concern must not be dismissed merely
because the structural test passes.

No S282 exception stack or failed cup-creation message found in the preserved
log. It records optional Multiplayer absent and later native shop/Bolt and
DoubleTrack shutdown exceptions; those inspected stacks do not identify an S282
failure. No performance or multiplayer acceptance inferred. No runtime edits,
build, installation or game control was performed during this results review.
Installed version/package remain 2.0.9.8. Visual/driving and live multiplayer
checks remain the next acceptance work before Nexus or 2.1 stable.

## 5 November 2026 — 2.0.9.8 readiness repair built and installed

At James's request, fixed structural test readiness, reran affected offline
checks, built a fresh beta ZIP and installed it with a complete verified backup
and settings preserved. Installed version is now **2.0.9.8**. All earlier runtime
fixes and both new arrangements are retained; the behavioral change from 2.0.9.7
is confined to the structural diagnostic. No geometry, simulation or network
policy changed. No DV launch or Nexus publication was performed.

Begin now selects subject and control only from eligible stationary stock S282s
whose native loadedExternalInteractables is present. It refuses before starting
if two suitable loaded cars (including the subject's regular tender) are not
available, reports loadedEligibleCars, and identifies both selected IDs in status.
Baseline and both sweep loops check readiness before conversion and after waits.
If either car unloads, progress is preserved, the sweep stops explicitly with
aborted=true / abortReason=exterior-interactions-unloaded, remaining return cases
are skipped and the final stock-restoration attempt remains. Aborted runs cannot
pass. Strict oilcup assertions and the existing 96-case matrix are unchanged.

New Validate.StructuralReadiness.ps1 executes extracted production Begin,
HasTestTender, StructuralReadinessError and AbortForReadiness using narrow managed
car/coroutine boundaries: **21 checks pass**. Covers the lower-ID unloaded subject
regression, missing loaded subject/control or regular tender, concurrent start,
existing moving/wreck/powered-control exclusions, selected IDs and mid-run
subject/control unavailability with retained progress. Source routing guards
check both loops, baseline protection, skip-on-abort and final restoration order.
It does not execute the complete Unity sweep coroutine or native loading system.
An initial fixture-only name-resolution compile error was corrected; final run
passes. StructuralMatrix passes **2,529 assertions / 96 cases**; all **seven
RendererLifetime modes** pass. Logs/receipts: `build/readiness-2.0.9.8/`.
Use `Validate.<Name>.ps1 -OutputDirectory <absolute output path>`.

One integrated Release build via Build.Multiplayer.ps1 passed for core and bridge
with **zero warnings/errors**. All 109 core and two bridge PDB source documents
match current production sources; both assembly versions are 2.0.9.8. Runtime
source hashes also match the build receipt. Source provenance remains checkpoint
47e8ac7 plus current uncommitted fixes/version changes, not a new clean commit.

Final test ZIP:
`C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-2.0.9.8-Multiplayer-Test.zip`.
ZIP SHA-256: `945A2FBD87850B6E83A9044B8AFA7162A77CB822D8455998BFBFE33691E2F570`.
Core SHA-256: `F5AF66BC78111AA35B402B23BCFDCD162E3D8A0A21AD11486B923AEF9E20C400`.
Bridge SHA-256: `C1D5BB2AF7F0EC4E0AE3DCA244AB0969A123A9B535730B5D8F1A3970C99E0DA4`.
Final package uses the verified 2.0.9.7 asset/licence base, fresh DLLs/manifest and
updated plain-text tester copy. Package validator passes **80 checks**. Final
receipt: `build/readiness-2.0.9.8/test-package-receipt.json`; original build
receipt is in `candidate/` (its raw-package ZIP is an intermediate artifact).

Backed up all 100 files of the previous 2.0.9.7 installation, verified every
backup hash before installation:
`build/install-backups/2.0.9.7-before-2.0.9.8-20261105-220225/RearrangedS282/`.
Adjacent file-manifest.json records all backed-up hashes. All 38 final package
files match their installed copies. Settings.xml is byte-for-byte preserved,
SHA-256 `9645E3727F1E176709345887C609235A2CD6C7D26F2ED5B7A755FA3E33D516C2`.
Existing non-package files/captures/caches were preserved and hash-checked.
Install receipt: `build/readiness-2.0.9.8/install-receipt.json`.

James's next check: place two stationary stock S282s close together, one with a
regular tender coupled behind it; keep the control unpowered, close regulators
and stay near both until exterior interactions load. Start the structural test,
note selected IDs and close UMM so simulation ticks. Remain nearby. A readiness
refusal/abort now explains what to load before rerunning. A valid full run still
requires 96 main cases plus six return cases. The last actual game result remains
the preserved 2.0.9.7 readiness failure below; no passing game result is inferred
from this repair. Visual/driving and live multiplayer acceptance remain pending
before Nexus publication or 2.1 stable.

## 5 November 2026 — 2.0.9.7 game structural result: unloaded test subject

James completed the next sweep. Preserved the report (21:37) and matching
Player.log under `build/structural-results-2.0.9.7-20261105/`, with summary.json.
**The run failed: 0/96 main cases passed.** Every case has the same oilcup
initialization error and `oilcupPresentation: { externalLoaded: false }`.
The selected subject L-033 already had external interactables unloaded in the
before snapshot; control L-093 had them loaded. Do not treat these as 96 distinct
arrangement failures or count the run as structural acceptance.

Source explains the common failure: Begin chooses eligible world cars sorted by
ID without requiring loadedExternalInteractables. CaptureOilCupPresentation
returns only externalLoaded=false when that object is absent; the validator then
rejects missing ready=true. The sweep continued through all configurations even
though the shared oilcup prerequisite never became available. Why L-033's
interactables were unloaded is not established by these files; player distance
is a possibility, not an observed fact.

Little Boy's ID37 frame lookup correction is confirmed by the new report:
ID50 now has two front and two rear pieces and two active engines. All six
return-sequence cases passed; final stock restored and tender preferences
unchanged. Those returns do not establish oilcup acceptance.

The log contains AI Traffic startup registration errors, repeated DVSignals
reservation warnings and later native/DoubleTrack shutdown exceptions. Inspected
exception stacks do not identify an S282 runtime exception; the S282 log records
the failed structural result. No profiler/performance or live multiplayer
conclusion follows from this check.

Next correction should remain in diagnostic selection/readiness: select an
eligible subject with loaded exterior interactables and reject an unavailable
prerequisite before a full sweep; handle unloading explicitly. Retain strict
oilcup assertions, then James reruns with exterior interactions available. No
production code, package or installation was changed during this results review.
Nexus/stable acceptance remains pending a valid structural run and James's
remaining gameplay/multiplayer tests.

## 5 November 2026 — 2.0.9.7 installed for James

At James's request, installed the verified 2.0.9.7 desktop test ZIP. All 38
package files match the installed copies, including the core/bridge hashes below.
The complete previous 2.0.9.6 installation (100 files) was backed up and every
backup hash verified before installation:
`build/install-backups/2.0.9.6-before-2.0.9.7-20261105-210229/RearrangedS282/`.
The adjacent file-manifest.json records all backed-up file hashes.

Current Settings.xml was preserved byte-for-byte, SHA-256
`9645E3727F1E176709345887C609235A2CD6C7D26F2ED5B7A755FA3E33D516C2`.
Every existing file outside the package, including captures/caches, was preserved
and hash-checked. Receipt:
`build/structural-failure-20261105/install-2.0.9.7-receipt.json`.
No game launch or publication. James should rerun the structural sweep; current
game evidence remains the 2.0.9.6 95/96 result until he supplies the new run.
Earlier installed-version statements below are historical.

## 5 November 2026 — Little Boy structural diagnostic corrected in 2.0.9.7

James reported the structural sweep failed. Preserved his 2.0.9.6 report and
Player.log under `build/structural-failure-20261105/` before changing anything.
Actual game result: **95/96 main cases passed**, all six return-to-Erie sequence
cases passed, final stock restored and tender preferences unchanged. Scotch
passed both tender modes. Only ID50 Little Boy failed, with zero counted front/
rear frame pieces; its selected ID, two engines, independent-drive readiness,
animation ownership and all four driver-pitch entries were recorded correctly.

Cause: Little Boy calls the unchanged ApplyMalletGeometry, which configures and
caches frames under ID37. CapturePresentation looked for frame names containing
selected ID50. This is a shared-geometry tag lookup mismatch; the source and
successful ID37 cases explain the missing diagnostic counts. No change to layout
geometry or simulation was warranted. Added FramePiecePrefix to map only ID50's
frame tag to ID37. Selected arrangement validation still requires ID50, and
active/nonempty meshes and the required frame-piece counts remain enforced.

The earlier offline matrix used synthetic presentation rows and missed this
capture lookup. Its fixture now extracts the production prefix helper and guards
its use by the real capture method. Checks cover all 51 IDs/three labels and the
specific Little Boy shared cache. StructuralMatrix passes 2,529 assertions across
96 cases, and LittleBoy's native wrapper/spacing fixture passes. These offline
checks do not convert the failed game result into a live pass; James must rerun.

One integrated 2.0.9.7 Release core/bridge build passed with zero warnings/errors.
Runtime source hashes match the build receipt; the only behavioral change since
2.0.9.6 is the diagnostic lookup. Version identifiers changed to distinguish the
new build. Final test package uses the verified 2.0.9.6 asset/licence base and
fresh DLLs, manifest and tester documents:
`C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-2.0.9.7-Multiplayer-Test.zip`.
ZIP SHA-256: `73E6B759BFCBAC50D4CC4AA9C593D6B815758E5B8F9C59F239869D6447DEE69F`.
Core: `F56CD293B0FA330198D25F303FA2ADFC1A5DAB6DE16B75BC06AFEE12BE97BDF3`.
Bridge: `54FF831187E93F3BAF59F61DDFAF3C34462482F6314224028491759BA3FC8BFC`.
Final package receipt: `build/structural-failure-20261105/test-package-2.0.9.7-receipt.json`.
Validate.MultiplayerPackage.ps1 passed all 80 checks against this desktop ZIP;
receipt/logs are in `build/structural-failure-20261105/PackageValidation/` and
`PackageValidation.log`.
Source is checkpoint 47e8ac7 plus current uncommitted changes. No clean commit
or gameplay acceptance is claimed. Original 2.0.9.6 failure evidence is preserved.

Installed version remains 2.0.9.6; no game launch, installation or publication
was performed during this investigation. Install the corrected candidate when
authorized, then James reruns the structural sweep (expect 96/96 plus six return
cases). Visual/motion/clearance and live multiplayer acceptance remain separate.

## 4 November 2026 — 2.0.9.6 installed for James

At James's request, installed the verified 2.0.9.6 test ZIP into the existing
RearrangedS282 mod folder. All 38 packaged files match their installed copies,
including core/bridge hashes recorded below. A complete verified 78-file backup
of the previous 2.0.9.5 installation is under
`build/install-backups/2.0.9.5-before-2.0.9.6-20261104-235503/RearrangedS282/`;
the adjacent file-manifest.json records every backed-up file hash.

Settings.xml is byte-for-byte preserved (SHA-256
`930A5B0B02EE50DD28DCF0E7A74832F2C1071E0C7A9DC42654783D48D8D678F4`).
Existing files outside the package, including captures/caches, were preserved
and hash-checked. Install receipt: `build/repair-2.0.9.6/install-receipt.json`.
No game launch or publication; gameplay acceptance awaits James. Earlier
statements that 2.0.9.5 remains installed are historical.

## 4 November 2026 — 2.0.9.6 renderer repair beta ready for James

At James's request, repaired the two 2.0.9.5 audit findings and built a new
multiplayer beta ZIP for his testing:
`C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-2.0.9.6-Multiplayer-Test.zip`.
Final ZIP SHA-256:
`598DEA11E65E04E931A9B01A4D8D17610E0D62A5B99960AA624F46E91DC1533D`.
This supersedes the defective 2.0.9.5 test ZIP. James's gameplay and live
multiplayer acceptance remain pending before Nexus publication or 2.1 stable.

Each DriveRetarget owner now receives the existing explosion-cache retirement
callback before its proxies are registered. Its actual Restore body invokes
retirement before deferred proxy destruction. B99ExplosionMaterials removes
them from all native material-swap caches and excludes them from same-frame
include-inactive refresh. This covers already-registered owners retired through
stock restoration, reapply, hidden linkage/rod/articulated suspension and pool
return. The options header now derives its count from SupportedCount (51).
No geometry, catalogue identities, driving physics or networking policy changed.

The existing RendererLifetime fixture now also extracts actual retarget Restore.
All seven modes pass: three Franklin modes plus retarget fresh cache, populated
cache, pool return and reapply. The retarget modes check one retirement before
deferred destruction, same-frame inactive refresh, successful later native
explosion/repair and replacement-renderer burn/repair. Stock and pool use the
extracted production outer routes with a narrow retarget suspension adapter;
the full Unity switch transaction remains James's gameplay check.

Fresh affected checks under `build/repair-2.0.9.6/`: ConnectingRods 905,299;
FourteenSpacing 1,452; PrairieMotion 92,237; PacificHudsonValveGear 15,717;
RestoredFeatures 286 assertions/28 transitions/11 explosions; multiplayer
bridge/core 219/170; IndependentMultiplayer 32 native-port/27 authority checks;
StructuralMatrix 2,374 assertions/96 cases; RadioSettings 468; ScotchDispatch 22.
RestoredFeatures requires an absolute OutputDirectory; the initial relative-path
invocation failed fixture compilation and the absolute-path rerun passed.
Commands otherwise use `Validate.<Name>.ps1 -OutputDirectory <absolute output>`.
Older unchanged-layout, physics and native geometry evidence remains applicable
with the coverage limits in the 2.0.9.5 audit; no new gameplay acceptance inferred.

One integrated Release build via Build.Multiplayer.ps1 succeeded for core and
bridge with zero warnings/errors. Outputs and original build receipt:
`build/repair-2.0.9.6/candidate/`. Final package receipt:
`build/repair-2.0.9.6/test-package-receipt.json` (use this receipt's desktop ZIP,
not the intermediate raw-package ZIP). Core SHA-256:
`8AB70048875D5FFFC27704F40FFE8D95AD74ED373C30E68F1D43CB86A2D03E11`;
bridge SHA-256:
`BFB18490FCACB59752D52F7ED6942B7AD8C8B660E10763FAA31C2C46D0F75940`.
Both assembly versions are 2.0.9.6. All 109 core and two bridge PDB source
documents match current production sources; compiled options IL uses 51.
Source provenance is checkpoint 47e8ac7 plus the current uncommitted repair and
version changes, not a new clean source commit. Earlier local doc edits preserved.

Final ZIP uses the verified complete 2.0.9.5 asset/licence base with fresh DLLs,
2.0.9.6 manifest and current plain-text tester README/checklist/changelog.
Validate.MultiplayerPackage.ps1 passed 80 checks against the desktop ZIP: safe
UMM root, expected identities/dependencies, preserved assets/licences, optional
Multiplayer and no bundled API/personal settings/logs. Package version distinguishes
the repair from 2.0.9.5; all peers need the exact same new package.

James should install the new ZIP, repeat retargeted-layout -> stock ->
explosion/repair both before and after an earlier explosion/repair, then check
Scotch/Little Boy motion, brakes/trucks/rods/curves/LODs and save/reload. Repeat
host/guest selection, wreck late join/repair and stock tender preference without
reapply; Scotch optional powered tender and Little Boy ordinary tender. The full
checklist is MULTIPLAYER_TESTING.txt. The existing manual structural sweep has
51 ordinary +45 powered cases if James chooses to run it. No DV launch,
installation or publication was performed; the last installed DLLs remain 2.0.9.5.

## 4 November 2026 — pre-publication audit: repair required (2.0.9.5 historical)

Audited source `47e8ac7`, integrated/installed 2.0.9.5 DLLs and desktop test ZIP.
**Hold Nexus publication:** `DriveRetarget.Restore` destroys proxy renderers
without retiring them from explosion material lists. Switching/reapplying a
retargeted layout before a later explosion can throw on a destroyed renderer.
Reproduced offline with the actual production cleanup and native B99 explosion
handler, both before and after native cache population. The earlier Franklin
retirement fix passes but does not cover this owner. Repair using the existing
`B99ExplosionMaterials.Forget` lifecycle before deferred destruction; test both
cache states and same-frame refresh. Also correct the stale 49-arrangement UI
header during that integrated repair build. No production fix was made here.

See [2.0.9.5 audit](VERSION_AUDIT_2_0_9_5.md) for exact evidence, hashes, commands,
coverage limits and James's final beta checks. Build/install/archive DLLs match;
all 111 PDB source documents match current runtime sources. Package validation
passed 80 checks. Multiplayer, ownership, new-layout, all eight repaired fixture
families, articulated and oiling checks passed freshly. StructuralMatrix initially
failed stale 49-ID counts; its fixture is now corrected and passes 2,374 assertions
across 51 ordinary and 45 supported powered-tender cases. No runtime rebuild was
needed for that test-only change. Receipts: `build/audit-2.0.9.5/`.

Updated current README/checklist/TODO status, preserving earlier local edits and
historical records. No game launch, install, production rebuild or publication.
The installed/test ZIP candidate still contains the reported defect. After its
repair and bounded offline/package checks, James performs final gameplay and
live multiplayer acceptance before Nexus or 2.1 stable.

## 4 November 2026 — 2.0.9.5 multiplayer test ZIP

At James's request, packaged the previously built 2.0.9.5 candidate for UMM
multiplayer testing at `C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-2.0.9.5-Multiplayer-Test.zip`.
SHA-256 `3B966115536A471215066930002963CA9A9AD0B13D4943DDB8D7301693AFF2E8`.
The 38-file archive uses the complete 2.0.9.3-beta package as its asset/licence
base with the verified 2.0.9.5 DLLs, manifest and updated tester instructions.
Archive integrity, UMM root layout, required assets, optional Multiplayer
manifest and candidate DLL hashes were checked. It contains no user settings,
game captures or MultiplayerAPI.dll. No build, game launch or publication;
gameplay and multiplayer acceptance remain outstanding.

## 4 November 2026 — 2.0.9.5 installed for James

At James's request, installed the 2.0.9.5 candidate core, optional bridge and
manifest into the existing RearrangedS282 mod folder. Both installed DLL hashes
match the candidate hashes below; Settings.xml and the remaining mod files were
preserved. Previous 2.0.9.3 binaries and manifest are backed up under
`build/install-backups/2.0.9.3-before-2.0.9.5-20261104-231458/`.
No game launch, package, push or publication. The new layouts still await
James's gameplay testing; older installation statements below are historical.

## 4 November 2026 — 2.0.9.5 candidate: Scotch Glider and Little Boy

James confirmed acceptance of the post-fix baseline (individual prior gameplay
results were not supplied) and chose a large-driver express Pacific and a
two-engine Little Boy with an ordinary unpowered tender. Both arrangements are
implemented as appended IDs: **49** `4-6-2 Scotch Glider` and **50** `4-6-6-4
Little Boy`; IDs 0–48 retain their values. Both new random-spawn options default
off. Scotch can use the normal optional powered tender; Little Boy cannot.

One integrated Release build succeeded with zero warnings/errors:
`build/candidate-2.0.9.5/integrated/` contains the core and optional bridge,
version 2.0.9.5. Source/test checkpoint `47e8ac7` contains the candidate;
the separately pre-existing local documentation edits remain uncommitted.
Core SHA-256
`CEFA5185C91C084ABA5574573F46CFA4ACC1DC506DD1B9660727D0CC83F330D1`;
bridge SHA-256
`2E59C916427C64AF908689FEC5F08F2FBC5293AB97F02BC1F834663A5A286F86`.
These are build outputs, not an installable package or a gameplay acceptance.

Post-change checks: radio/catalogue 468; direct source comparison against the
previous committed catalogue 399, including existing tender policies
(`pwsh -File .\Validate.CatalogueContinuity.ps1`);
save/spawn ownership 75; random spawn defaults, opt-in and settings serialization
1,514; multiplayer
bridge/core 219/170; native-engine physics 9,602 checks, 3,400 ticks; compiled
physics wiring 11; Express Mountain dispatch 28. Repaired rod, driver,
remeshing, additional-family, Pacific/Hudson, Prairie, stock restoration,
articulated simulation and independent multiplayer checks passed; logs and
receipts are under `build/candidate-integration-20261104/`,
`build/candidate-affected-20261104/` and `build/candidate-2.0.9.5/`. Relevant
pre-change evidence is under `build/preimplementation-baselines-20261104/`.
The old ArticulatedIntegration script could not run: its historical comparison
DLL is missing and it assumes 47 IDs; it is not counted as a pass.
An independent compiled IL/metadata review confirms the new dispatch hooks,
ID50 rear-engine route and core/bridge API identities; its report is
`build/candidate-2.0.9.5/integrated/independent-cecil-review.md`.

Scotch: source-measured nominal radius 0.95052 m, native reservoir-LOD gap
137.43 mm and conservative sampled truck envelope at least 207.76 mm. Its
extracted dispatcher passed 22 checks with leaf stand-ins; native sampled rod
and pin checks passed 960/96 poses, with maximum 5.84 mm absolute legacy-related
bore/pin mismatch and 0.0132 mm added normalized error versus Pacific. Hidden
linkage replay passed 188,836 checks. Receipts: `build/scotch-glider-20261104/final/`,
`build/scotch-dispatch-20261104/run1/`, `build/scotch-rods-20261104/final/`,
and `build/scotch-linkages-20261104/run3/`. Native brake/caliper/shoe seating,
cylinder/body/main-rod collisions, complete switch transaction and live
suspension are not established by these fixtures.

Little Boy reuses ID37's native Mallet engines and has six driven plus four
carrying axles, radius 0.534 m. Extracted actual dispatcher/wrapper and native
straight-track tyre-spacing checks passed; native engine setup and simulation
owner are stand-ins there. A source-guarded replay of the unchanged ID37 front
engine map passed 247,782 hidden-linkage checks; historical ID37 rod/cylinder
phase evidence applies by measured method reuse, not a new full ID50 sweep.
Receipts: `build/little-boy-20261104/dispatch-01/` and `linkage-03/`; shared
hidden-linkage rerun `hidden-standalone-02/`. Full TrainCar transaction, both
engines under live articulation, track/coupler clearance and gameplay remain
unverified.

Physics uses retained 2.0.9.3 gameplay-captured radii for unchanged IDs 0–48;
IDs 49/50 use separately recorded source-hash-checked offline geometry receipts,
not gameplay captures. Run `Validate.PreliminaryPhysics.ps1` with explicit
`-ScotchGeometryReceipt` and `-LittleBoyGeometryReceipt` paths; it rejects
missing or stale inputs. Refresh measurements when affected geometry changes.

James performs DV testing: check both new layouts and their existing Pacific
and 2-6-6-2 relatives; switch each to the other and stock; save/reload; check
host/guest selection and late join; inspect gears, pin/rod/brake/cylinder
clearance, trucks, curves and tender. The earlier Franklin-to-stock
explosion/repair, exploded guest late join/repair and stock tender reapply
remain useful regression checks. Installation and publication require separate
instructions. No game was launched, no mod installed and no package published.

## 4 November 2026 — new arrangement work in progress (historical)

James confirmed that the post-fix baseline is accepted and requested a large-driver
express 4-6-2 Scotch Glider and a 4-6-6-4 Little Boy with two powered driver
groups and a normal unpowered tender. His acceptance is recorded as stated;
individual gameplay-check results were not supplied. The previous three priority
scenarios remain useful regression checks. Installation and publication are
separate decisions, and James performs gameplay testing.

Pre-implementation offline baselines are preserved under
`build/preimplementation-baselines-20261104/`. The runnable physics, rod,
geometry, articulated, multiplayer, oiling and renderer checks passed. The
old `Validate.ArticulatedIntegration.ps1` could not run: its hardcoded historical
comparison DLL is missing, and it expects the obsolete 47-ID catalogue. Its
failure is retained, not counted as a pass. See individual receipts for scope.

At that point implementation was in progress; see the candidate status above.

## 4 November 2026 — remaining offline fixtures repaired

The eight fixtures reported failing below now pass on the existing post-fix
source. Run the commands from the repository root. They execute production
methods against captured native data and managed stand-ins; these are offline
results, not Unity rendering, driving or multiplayer gameplay acceptance.
Default outputs now go under `build/offline-validation/`; specify a fresh
`-OutputDirectory` to preserve each new run's receipt.

| Command | Observed result | Scope / when to run |
| --- | --- | --- |
| `.\Validate.ConnectingRods.ps1` | PASS 905,299 checks; 16 cases. | Fixed-pitch rod motion, oil, LOD and rollback; run after those systems change. |
| `.\Validate.DriverLayouts.ps1` | PASS 26,181 checks; 16 cases. | Fixed-pitch driver geometry, switching, native sampled poses and rollback. A wrong-pitch negative control failed as expected. Run after driver geometry changes. |
| `.\Validate.AdditionalArrangements.ps1` | PASS 1,954 checks. | Giant-wheel presentation, axle mapping and ownership; run after additional-family changes. |
| `.\Validate.FourteenSpacing.ps1` | PASS 1,452 checks; 96 poses. | 4-14-4 spacing and native sampled motion; requires historical reference commit `f31e01f59bfdd8eab179a00c03111269eb59e04f`. Run after ID 39 spacing or linkage changes. |
| `.\Validate.PacificHudsonValveGear.ps1` | PASS 15,717 checks; 48 unique poses. | Shared valve-gear method, sampled native pipe vertices and stand-in mesh channels. Does **not** test IDs 4/5 dispatch or a nonzero retarget; run after shared gear or pipe changes. |
| `.\Validate.PrairieCylinders.ps1` | PASS 369,143 checks; 1,536 poses. | Rigid casing geometry, fittings, stock bypass and 49-ID full-casing classification. ID 48's distinct geometry and articulated assembly are not exercised. Run after casing/fitting changes. |
| `.\Validate.PrairieMotion.ps1` | PASS 92,235 checks; 768 poses and 2,304 cup samples. | Prairie motion, retarget, oil and 49-ID reservoir-clearance classification, with ID 48 exercised in the shared eight-driver rig. Its bogies/full layout and articulated assembly are not covered. Run after Prairie motion or clearance changes. |
| `.\Validate.PreliminaryPhysics.ps1` | PASS 8,334 checks; 267 layout-mass cases and 2,800 native ticks. | Native engine calibration and restoration, not measured driving performance. The measured radii come from a historical **2.0.9.3-beta** capture, not 2.0.9.4 gameplay; refresh the capture when layout geometry or catalogue changes. The native definition is hash-pinned, but its original extraction provenance remains unverified. |

Results: rod receipts `build/tooling-repair-20261104/`; Additional, Fourteen
and Physics receipts `build/fixture-repair-20261104/`; Pacific and Prairie
receipts `build/tool-tidy-20261104/`. Physics rejects incomplete captures;
the relevant radius-producing source was compared between 2.0.9.3 checkpoint
`6f850b2` and post-fix HEAD. The independent family review confirmed the
Pacific/Hudson caller-dispatch and stand-in boundaries above. No production
defect was established. Historic failing receipts and classifications below
are retained as historical evidence.

No production source, DLL, installed mod or save was changed; no game was
launched. James performs gameplay acceptance on a separately authorized build.

## 4 November 2026 — offline validation tool dispositions

Tooling-only pass on post-fix HEAD `46a9a72`; the existing integrated core DLL
remains SHA-256 `40DD503FFC9409CFF9E608EDB3C8165BD8F884B7F6160B9ACB66277666F47CE2`.
No production source or DLL was rebuilt or changed. Run the commands below from
`B:\GitHub repo\rearranged-s282-multiplayer`. Passing fixture checks use native
algorithms and/or managed stand-ins as documented; they are not gameplay acceptance.

| Tool or command | Disposition / replacement | Observed result and when to run |
| --- | --- | --- |
| `.\Validate.RestoredFeatures.ps1` | Retained; updated stale multiplayer boundary. | **PASS 286**, 28 stock/traction transitions and 11 explosion cycles. Run for stock physics, brake/axle restoration, no-driver and material changes. |
| `.\Validate.RendererLifetime.ps1` | Retained and extended; complements RestoredFeatures. | **PASS 27**. Actual extracted stock restoration/pool-return methods and Franklin lease plus installed native explosion/repair methods; articulated suspension is a checked source link with a stand-in. Run for pin ownership, switching/pooling or material-cache changes. |
| `.\Validate.RodRemesher.ps1` | Retained; shared extractor now guards the rod recipe, ranges and importer dependencies. | **PASS 452,776**, 180 native topology cases. Run for rod recipe, pin/boss mapping or remeshing changes. Guard mutation checks pass; original source/importer LOD0/LOD1 topology matches installed native assets. |
| `.\Validate.ConnectingRods.ps1` | Retained; no fully equivalent replacement. | **FAIL after extraction/compile**: obsolete adjustable-pitch expectation, `0.18 vs 0.01`; later checks did not run. Repair fixture for current fixed per-family pitch/rearward values, then run for rod motion, LOD, oil and switch isolation. |
| `.\Validate.DriverLayouts.ps1` | Retained; no fully equivalent replacement. | **FAIL after extraction/compile**: obsolete adjustable-pitch expectation, `0.18 vs 0`; later checks did not run. Repair fixed-pitch/rearward expectations, then run for driver spacing, native pin/rod, LOD and stock restoration. |
| `.\Validate.BigEndOilingOwnership.ps1` | Retained and expanded; replaces MultiplayerOiling. | **PASS 655** on native oiling/save code. Guest oil/lids/refill and refill-flow stay unchanged before and after mask assignment, assistance off/on; host/migration checks pass. Run for oil ownership, masks, save migration or authority. |
| `Validate.MultiplayerOiling.ps1` | **Removed**; use `.\Validate.BigEndOilingOwnership.ps1`. | Old extracted fixture failed compilation on stale stubs; the replacement's missing-guest-gate negative control fails as expected. Historical audit references remain historical. |
| `.\Validate.AdditionalArrangements.ps1` | Retain; ExpressMountain is partial, not equivalent. | **FAIL compile**: stale `s440` enum; update stubs and obsolete adjustable giant diameter to fixed 2.8 m. Run after giant/additional wheel, axle or clone-lifetime changes. |
| `.\Validate.FourteenSpacing.ps1` | Retain; hidden-linkage checks are historical and partial. | **FAIL compile**: stale quaternion/math stubs; replace false HEAD-as-pre-0.25-m baseline with verified historical datum. Run after 4-14-4 spacing, linkage, LOD or cup changes. |
| `.\Validate.PacificHudsonValveGear.ps1` | Retain; cylinder shape/hidden-linkage checks are partial. | **FAIL compile**: missing current Dummiesman dependency. Restore importer boundary and native clip/restoration assertions; run after Pacific/Hudson gear, motion or dry-pipe changes. |
| `.\Validate.PrairieCylinders.ps1` | Retain; cylinder shape tests are partial. | **FAIL compile**: missing Dummiesman dependency. Repair importer/owner stubs and catalogue mapping; run after Prairie casings, fittings, particles or LOD changes. |
| `.\Validate.PrairieMotion.ps1` | Retain; hidden-linkage checks are historical and partial. | **FAIL compile**: stale math, enum and owner fields. Repair stubs and extend obsolete 47-ID clearance sweep to current 49 IDs; run after Prairie motion, retarget, oil sync or large-driver clearance changes. |
| `.\Validate.PreliminaryPhysics.ps1` | Retain; articulated-engine tests are partial. | **FAIL compile**: missing multiplayer authority stub. Repair boundary and verify captured calibration-input provenance; run after cylinder, mass, adhesion, radius or tender-physics changes. |

Detailed family behavior, partial historical receipts, exact repair notes and run
triggers: `FAMILY_VALIDATION_GUIDE_2026_11_04.md`. Family baselines and logs:
`build/tooling-classification-20261104/`; rod before/after/failure logs:
`build/tooling-tidy-rods/`; native oiling evidence and negative control:
`build/tool-tidy-20261104/`; restored/renderer results:
`build/offline-tools-20261104/` and `build/offline-tools-renderer-routes.log`.
The two rod runtime assertion failures reflect obsolete fixture assumptions;
no production defect was established, and unexecuted assertions are not passes.

Gameplay remains James's responsibility on a separately authorized build.
Installed mod and saves were not changed; no production build, package, push or
publication was performed. The pre-existing audit/document edits are preserved.

## 4 November 2026 — audited baseline corrections, awaiting James's testing

The 2.0.9.4 audit's renderer-lifetime, exploded guest late-join, stock tender
snapshot and mesh-only importer findings were reproduced and corrected. No new
arrangements were added and the 49 existing IDs remain stable. See
BASELINE_FIXES_2026_11_04.md for exact before/after evidence and limits; it
supersedes the hold-for-corrections status immediately below but not the
requirement for James's gameplay acceptance before requesting new layouts.

One integrated Stage 3 Release build compiled core and optional adapter with
zero warnings/errors. Core SHA256 is
40DD503FFC9409CFF9E608EDB3C8165BD8F884B7F6160B9ACB66277666F47CE2;
bridge SHA256 is A0F5F75D471D4E95D8C5A60F7228D2D4C521CB3866A77CAFB0E301E20DD30EF1.
Focused renderer, importer, multiplayer, radio and independent-drive checks
pass. Historical Franklin geometry sweeps used the earlier core hash; their
provenance and the remaining audit fixture gaps are preserved in the report.

No DV launch, save change, installation, release package, push or publication.
Installed remains 2.0.9.3-beta. Gameplay acceptance is James's responsibility
on a separately authorized build: Franklin -> stock -> explosion/repair;
exploded non-stock late join -> repair; stock tender before/after reapply.
Only after acceptance, ask James for the exact arrangement list and append IDs.

## 4 November 2026 — whole-version audit of 2.0.9.4 at `7a6aa1d`

Hold new arrangement implementation pending the explosion-renderer and multiplayer corrections in [the audit and next-session brief](docs/history/VERSION_AUDIT_2_0_9_4.md). The exact Franklin core hash below was verified. The optional bridge compiled against that DLL and API 1.1. The regular managed handshake, authority, settings and independent-drive tests passed. A separate focused probe reproduced an untouched stock host advertising a powered tender to its guest. The audit also traces a guest disconnect on joining an exploded, modified S282 and identifies importer and per-frame costs.

Installed version verified from the game manifest: 2.0.9.3-beta. The audit changed project documentation only. James owns the gameplay checks, including a two-peer check after the fixes. Historical test receipts below retain their original scope.

## Franklin pin and triplex repair for 2.0.9.4 — 4 November 2026

James subsequently authorised the smallest native production repair, agents and
offline verification. This supersedes the diagnostic-only restriction below.
No DV launch, installation, package, push, publication or save mutation.
Installed remains 2.0.9.3-beta; owned/demonstrator eligibility is unchanged.

Franklin IDs31/32/38/40/47 now separate native pin triangles into owned meshes;
main driver uses the stock long driver-3 pin. Built-in Y/Z PositionConstraint
follows the native coupling animation; RotationConstraint retains wheel spin.
X stays native and independent of prior phase. No custom clock/controller,
dependency, wheel-transform, simulation or network change. Native unreadable
wheels use the existing normalized exporter/OBJ cache. Lease cleanup restores
wheel meshes, LODs and bounds before existing geometry/retarget restoration.

Only middle Franklin casings on IDs38/47 use the existing nose-shaping method
with 0.20 m native shortening, transition Z9.49–9.85. Rear piston face, mounts,
bore axes, engine spacing and articulation remain fixed. Middle outlets follow
the same scaled correction; existing steam socket seating reads the corrected
mesh. ID32's older rear correction, Walschaerts and the 2-2-2 are unchanged.

One integrated core build: version 2.0.9.4, zero warnings/errors. Native final
720-phase sweeps passed 25,920 layout poses across native10/Franklin31/32/38/40/47,
both sides, phase patterns and relevant stresses, zero unexpected contacts.
Pin bore/axial engagement, actual unreadable OBJ path, source restoration and
synthetic LOD membership gates passed. Main bearing full engagement, zero axial
gap; worst coupling-eye centre error 0.423 mm, native short-pin engagement >=71.28%.
Old-nose negative control restores 228 contacts. Headless empty material slots
were a fixture omission, corrected without production changes; all six native
renderers have one material slot matching their one submesh.

See FRANKLIN_REPAIR_2_0_9_4.md for exact coverage and James's in-game checks.
Evidence: build/franklin-repair-2094 and build/triplex-repair-20261104.
Core SHA256 C4AF2E44428DCD74F29E20C80300F8CDDBB473A9A33A822C7C1F3E23482CB07E.
Actual camera/LOD behaviour, whole-TrainCar switching, save/reload, host/guest and
reporter acceptance still await James. No additional production rebuild is
needed for documentation/fixture changes. Installation/packaging/push/publication
require separate authorisation.
All 38 installed package members still match the installation receipt.

## Earlier triplex diagnostic correction — 4 November 2026

James authorised fixture correction/investigation with agents only. Production
geometry remains unchanged; no DV launch, installation, package, push or new
commit. Source remains c9c5d88 / version 2.0.9.4; installed remains 2.0.9.3-beta.
Do not call the pictured missing pin fixed: enabling the main/cutoff renderers
did not prove driver-pin/bearing seating. Full referenced wheel/coupling extents
in inspected Franklin ID31/47 stacks end at least 32.83 mm before the main eye's
inner face; auxiliary parts do not bridge it. Native stock driver 3 has a longer
pin that spans its bearing. Measured radial error also exceeds native control.
Exact pictured eye/close-up ID remain uncertain. This is inherited geometry,
not established as a new regression.

Corrected triplex fixture uses exact extracted production native Position/Aim
methods, 0.4 support / 0.6 rest middle sources and a front hinge carried by the
middle root. Axle_F (0,0,8) was measured from the native prefab with matrices,
path IDs and resource hash.
Triplex yaws now mean synthetic support arcs, not assigned engine angles.
Old triplex fixed-hinge articulation clearances are superseded; do not invalidate
the separately scoped two-engine/Wals evidence or claim gameplay reproduction.

Diagnostic-only build: 0 warnings/errors; reused the existing production DLL.
The native 720-phase, two-pattern, -30/0/+30 support sweep completed 331
assertions but clearance FAILED: 1,052 pair/pose contacts. ID47 crank 380 + main
rod 296 against the following cylinder; ID38 crank 376. ID40 zero only in the
original crank pairs (other parts unmeasured). ID47 actual front/middle yaw was
21.5286/2.5940 degrees, front hinge travel 170.077 mm. All added ID47 following-
casing shaft/UJ/transmission/mount/coupling pairs were clear. A 120-phase onset
check was clear through 17.7199 degrees front yaw, with contact at 21.5286;
the actual live curve envelope is unknown.
Native ID10 / Franklin ID31/32 controls completed 720 phases without unexpected
casing contacts; these passes do not override measured attachment deficiencies.

See TRIPLEX_CONSTRAINT_AND_PIN_AUDIT_2026_11_04.md for exact scope, limits and
James's in-game checks. Evidence: build/triplex-constraints-audit-20261104.
All 38 installed package members still match the installation receipt.
No production rebuild is needed for these fixture/docs changes. Driver-pin seating
and following-cylinder clearance are separate measured repair targets. Prefer
existing native long-pin/mesh facilities for a measured candidate; no custom
motion system or speculative casing change. Current authorisation leaves
production geometry untouched. Actual DV acceptance remains James's testing.

## Demonstrator / owned S282 save audit — 4 November 2026

James requested investigation of save stability if those locomotives are enabled
in 2.0.9.4. Audited c9c5d88 with three focused agents, current installed native
code/assets and LocoOwnership 1.7.0. No production changes or enabling, build,
installation, packaging, push, game launch or save mutation. This audit is
documented in OWNED_DEMONSTRATOR_SAVE_AUDIT_2026_11_04.md; evidence is private
under build/owned-save-audit-20261104 and build/unique-save-audit.

Confirmed demonstrator uses exactly the canonical LocoS282A livery/prefab, with
native unique/restoration/paint state. LMS already supports that prefab; no new
livery or geometry system is needed. Native save/garage cache retains original
type, ID and GUID; restoration separately depends on loco/tender GUIDs. Existing
shared scope guard also controls pre-init graph/oiling, save/load and cleanup,
so do not lift only the radio/unique restriction. Proposed path: prepare native
unique S282 before initialization, admit manual conversion after native service
completion, retain stock/random policy separation and existing-owner save rights.

Normal LocoOwnership purchase preserves unique flag, livery, GUID and simulation:
canonical non-unique purchased S282s already pass current eligibility. However,
LO clears historical owned cars' unique flag only after world loading. Actual
production save hooks reproduced skipped arrangement 34 becoming stock 10 on
the next fresh output after this late clear (managed lifecycle fixture). A
read-only historical Oct17 career JSON snapshot contains one LO-owned S282 with
unique=true; this is relevant input, not proof of past/current game data loss.

Baselines: 65 spawn/ownership and 1,495 selection/save-policy checks pass; narrow
late-flag reproduction passes 68 (65 plus three problem assertions). No whole-
save corruption established; live stability remains unverified. Without mod,
active arrangement siblings are lost at next native save; dormant unique cache
can retain them. Native 24-to-six oil-array load skips mismatched state, so
disabling is not an exact arrangement/oil round trip. See report for bounded
implementation and James-run acceptance gates. Installed mod is still 2.0.9.3-beta.

## Hidden linkage repair committed as 2.0.9.4 — 4 November 2026

James requested committing the completed repair as exactly 2.0.9.4, without a
beta suffix. Info.json, both project version defaults and build/package/checker
defaults now agree. The multiplayer builder accepts the numeric version.
The local commit includes the repair, focused fixture sources and documentation.

The 2 November build and offline evidence below remain the validation provenance;
those private DLLs are still 2.0.9.3-beta and have not been relabelled or rebuilt.
This commit changes version metadata after that validation. Version metadata,
script parsing and the final diff were checked. No installation, packaging,
push, publication or gameplay testing is authorized by this commit request.
Installed version remains 2.0.9.3-beta; James's gameplay acceptance is pending.

## Hidden native linkages repaired offline — 2 November 2026

James requested agents and a bounded repair, excluding the 2-2-2. Read this
handover from line 1 first. Clean baseline 6f850b2 and installed 2.0.9.3-beta DLL
hashes matched the 3540e61 installation receipt. At this validation the repair was uncommitted,
uninstalled source plus private DLLs, still version 2.0.9.3-beta. No packaging,
push/publication or DV launch/gameplay automation. James performs game testing.

See HIDDEN_LINKAGE_REPAIR_2026_11_02.md for measurements, affected IDs, limits
and James's checks. Native tip trajectories prove simply enabling 4-14-4 rods
would miss the cab by 2.45–2.58 m and oiler by .53–.55 m. Extended DriveRetarget
with captured cab/oiler endpoint frames and shaft-only presentation; native
animated transforms/scale, crank clocks, simulation and ratchet source retained.
Per-LOD measured datums, native visibility policies, dynamic LOD bounds and
reverse teardown preserved; existing main/radius retarget shares the owner.

Applied to 18 affected conventional layouts using their own source-derived frames
and original front drives of Walschaerts IDs 37/41/42/43/45/46 using provenance-
checked native maps/hinges. Rear/tender copies have no demonstrated cab/oiler
anchors and stay hidden. Franklin 31/32/38/40/47 replacement gear is untouched.
Native rear reach tips enter the cab; no modeled rear bearing is invented.
Incompatible fixed mid-shaft guide remains hidden; no new pedestal fabricated.

Baseline lubrication fixture passed; old fourteen-spacing HEAD comparison and
Pacific/Hudson missing-importer stub failed before repair. New fixture corrected
its own ID39 native-wheel datum before acceptance; no production geometry changed
for these fixture defects. Final managed check passes 1,220,391 assertions,
576 direct + 1,728 integration poses, 72 visibility/yaw cases, 25 excluded IDs;
endpoint error ≤7.731 µm, retained native lubricator contact bound 2.600 mm.
These are scoped geometry results, not live Animator/ratchet/TrainCar or
gameplay acceptance.

Actual exporter smoke exposed reflected-X OBJ geometry missed by mocked fallback.
Normalize only six new linkage imports, including per-submesh winding; old paths
unchanged. This authoring correction justified second integrated build; final
core + adapter: 0 warnings/errors. Actual compiled importer in isolated Unity 2019.4
player matches all six native meshes/oriented triangles, error ≤.477 µm. No game used.
Evidence/code: evidence/hidden-linkages; private receipts under build/hidden-linkages.
Final core SHA256: 79FEDF9F34EDCD1E193BE84DDDDE23168974258F0D2898F185E7E69850DD58FA.
No rebuild is needed for subsequent documentation/fixture-only changes.
All 38 installed package members still match the installation receipt.
Installation/packaging/push/publication require
separate authorization. Visual/camera/switch/gameplay acceptance awaits James.

## Tender and Walschaerts Mallet repair validated - 31 October 2026

James authorised repair, agents, proper native wheelslip/gear tests, then a new
complete test build and installation. He explicitly included Walschaerts plexes.
Prior read-only restriction is superseded. No push/publication is authorised.

2.0.9.3-beta source: exact new tender mirror configured before activation,
tender's own signed native RPM, safe inactive/unbound-clock stop. Native clone
chain reproduces old freeze (phase delta0) and corrected run passes276 checks,
all4wheels/bothsides/reclones/stop-restart/opposed directions. Native joined
steam/slip/finite-boiler/production-force-method fixture passes30 assertions.

Walschaerts ID37 2-6-6-2 front crank/main rod entered following cylinder at
strong yaw stresses. Dedicated engine gap .150m replaces .100m only in its rear
cylinder separation: rear engine/trailing axle back50mm, hinge back25mm, native
scale/parts/internal motion retained. Common BigMallet/trailing gaps unchanged.
Final actual-source native sweep PASSED112320poses/547checks across stockcontrol
and all11articulated layouts, cutoff/yaw/phase grids, no override or unexpected
contacts. Minimum ID37 surface-separation bound42.308mm. Oldgap1200 and oldID32
nose648 contacts remain effective negative controls. NewFranklinreport not
reproduced in covered meshes; existing ID32fix retained. No new casing surgery.

See TENDER_AND_LINKAGE_REPAIR_2026_10_31.md and evidence fixture READMEs for exact
scope and source hashes. Installed LMS exported actual cylinder/guide meshes;
older guide replay fidelity gap is recorded, not treated as a gameplay cause.

Managed gates passed:1871quartering+190linkage,2305structural,126rear-driver,
1421source/40switches,2402cleanup,2553audio,72nativeengine+56graph,32port+27authority,
219MPbridge+135core. After gap change:3987frame,5349pitch,4067coupling checks pass.
No force-calculation or multiplayer transport change; no incompatible visual
settings combination established. Preserve Settings.xml/captures/saves.

Built, packaged and installed 2.0.9.3-beta from source checkpoint 3540e61.
Both DLL builds: zero warnings/errors. Portable package: 80 checks; all 38
members hash-match installed files. All 39 local files, including Settings.xml,
caches and captures, were preserved; obsolete trial notes and DLL cache removed.
Game closed for install; no full installation backup, push or upload performed.
Desktop ZIP: C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-2.0.9.3-beta-Nexus/RearrangedS282-B99-2.0.9.3-beta.zip
SHA256: 1498085A0A13584860B35C98192F1288A9ABF55AB563582AFD0900B80D5C095F
Receipt: build/repair-2.0.9.3-beta/installation-receipt.json
Live coupled car forces, save/reload, camera visibility and actual host/guest
acceptance remain unverified. Native fixture passes are not reporter acceptance.
Private native assets/player payloads stay ignored underbuild, never distributed.
The old Unity project-version dialog is avoided by reusing the preserved2019.4
standalone fixture; no real project/game save opened for these regressions.

## Read-only gameplay audit; structural diagnostics improved — 31 October 2026

James reports the tender freeze persists in 2.0.9.2-beta and multiplex crank/
piston clipping also persists (believed Franklin; arrangement/curve unknown).
The preceding candidate is NOT accepted as a successful live repair. Its
synthetic speed-writer reproduction did not cover the actual template clone
chain. Do not present its pass counts as reporter acceptance.

James requested read-only gameplay diagnosis and a repair plan, then authorised
structural-test improvements and agents. Three agents reviewed tender/settings,
Franklin and slip integration. See DIAGNOSTIC_REPAIR_PLAN_2026_10_31.md for the
evidence, confidence, settings analysis and ordered repair/acceptance gates.
No gameplay fix was applied during this audit; no install, package, push or
publication. Installed local mod/log still2.0.8-slip-test, not reporter2.0.9.2.

Likely surviving tender cause: deferred destruction leaves inherited mirrors
alongside the new mirror when attachment's GetComponent sets CopySpeed=false.
It can configure the retiring instance, leaving the active one copying zero.
The delivered ZIP contains this exact sequence. A real clone-chain regression
is required before the smallest explicit-new-mirror-reference repair. Tender
frequency and direction also come from different engines; repair remains planned.
No incompatible supported UMM visual combination is established; preserve
settings and record effective profiles/reapply history. No evidence blames MP.
The earlier ID32 rear-casting nose correction remains present but never certified
all Franklin crank/piston/crosshead contacts. Actual S282/Franklin independent
motion, finite-boiler behaviour and lifecycle were still unverified when slip
became broadly active. Do not add another casing edit without exact contact.

Implemented diagnostics only: lease-aware quartering/Franklin inventory; actual
active tender mirrors and bound clocks; native speed/phase ownership; no empty
wheel-pair passes; independent activation/readiness required so native fallback
cannot masquerade as independent validation. Local/effective settings captured;
motionVerified and clearanceVerified explicitly false for stationary checks.
No writer is enabled/restored by these read-only diagnostic queries.

Regression fails old inventory logic; corrected managed fixtures pass1519
quartering/ownership,190 Franklin-report and2305 structural-validator checks
across93 fixture cases. Native-reference Stage3 build:0 warnings/errors.
No game structural coroutine, actual moving hierarchy, full settings matrix or
host/guest game run performed. Evidence: build/diagnostic-audit-20261031.

## Powered tender wheel regression: 2.0.9.2-beta test - 31 October 2026

James reported stationary powered tender wheels in 2.0.9.1-beta; session role
and arrangement were not specified. The tender-related source and native DV
assemblies were compared with the 2.0.7-beta binary and subsequent changes.
IndependentDrive sets the locomotive Animator speed parameter to zero while
its native phase reader owns the pose. The tender mirror writes that zero in
Update, before animation evaluation; the tender clock writes its correct speed
in LateUpdate, too late to prevent the next mirror update from overwriting it.
The original 2.0.7 binary has both writers but lacks that independent owner.

Actual production mirror behavior reproduced the stationary tender in a real
Unity 2019.4.40f1 standalone player using a synthetic controller and a simulated
LateUpdate tender clock. The fix lets the tender clones opt out of copying only
host speed; their existing tender clock owns speed and the mirror retains other
parameters. The same player passes forward/reverse and ordinary mirror checks.
The exact reported game session has not been reproduced and live vehicle,
coupling, save/reload, both sides, host and guest acceptance remain outstanding.

Native compilation: zero warnings/errors; actual native steam engine 72 checks,
graph/lifecycle 56, native player animation 16, slip port/authority 32/27,
multiplayer bridge/core 219/135, tender cleanup 2402, audio 2553, clone/follower
126 pass. Fixture stand-ins and native-player limitations remain; see
TENDER_WHEEL_REGRESSION_2026_10_31.md. Compiled comparison with 2.0.9.1-beta:
2074 same-name methods unchanged; only attachment, mirror Update and its
constructor differ, with three mirror compiler-generated methods renamed.

Portable 40-file test archive (not installed, pushed or published):
C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-2.0.9.2-beta-Tender-Test/RearrangedS282-B99-2.0.9.2-beta-Tender-Test.zip
SHA256 DD61D4EE0161DC08FF789E76162D3D5F2B3B67244C5EB80F66C135942161C28E.
Both DLL hashes and all 40 entries match staged files. Build receipt records
parent 163d081 plus dirty source hashes because package preceded checkpoint.
The archive is a test candidate; all multiplayer peers need the same build.

The fresh Unity fixture startup displayed a version-mismatch dialog and timed
out. Its generated ProjectVersion.txt had PowerShell 5's UTF-8 BOM and lacked
the revision; the runner now writes Unity's full format as ASCII. This likely
addresses that prompt but a fresh editor launch has not yet verified it. The
dialog has closed. Reused the previously built isolated player for the actual
before/after motion checks; no real Unity project or game save was touched.

## Current package: 2.0.9.1-beta - 31 October 2026

James explicitly corrected the release name: 2.0.9.1-beta, not 2.0.9-beta.1.
All previous arrangement/slip fixes remain included. Four-part assembly version
must be 2.0.9.1 and informational/UMM version must be 2.0.9.1-beta. Builders and
archive validator now support that numeric version. Earlier archives retained.

Investigated the report quoting 'use the complete matching test package'. Its
only source is optional adapter startup after 15 failed attempts, NOT the peer
identity handshake. The tester's Player.log was not supplied and local current
logs do not contain that failure, so a specific original cause is unconfirmed.
New UI distinguishes missing adapter, missing native API, API readiness and
underlying load exceptions; complete stack remains in Player.log. Do not blame
a mismatched ZIP or remove online fail-closed protection without evidence.

A related initialization defect was reproduced: setting initialized=true before
startup succeeded meant a failed attempt could make the retry return a false
success. Initialization now marks success last, detaches failed callbacks and
destroys its failed runner. Core reasserts the startup lock after failed session
cleanup. Managed regression failed old source and passes the correction.
See MULTIPLAYER_STARTUP_REPORT_2026_10_31.md and ignored loader-report evidence.

Source remains on codex/s282-multiplayer. No owned-locomotive policy, main branch,
installed mod or game save changes. Repair appearance report remains separate.
Build/package receipts record the final source commit and archive hashes; no
Nexus upload is performed.

## Current hotfix: 2.0.9-beta.1 - 31 October 2026

Supersedes the current-version label below, retaining the complete selected base.
See BUGS_2026_10_31.md for exact reported symptoms, reproduced causes and evidence.
The late-loaded custom ECS Ownership component caused independent-slip setup to
throw and arrangement conversion to restore stock. Removed that unnecessary tag;
private wrappers/versioned native entities continue to own helper lifetimes.
Also replaced connect-once RPM calls with scoped reference leases/restoration.

The isolated release-player fixture now initializes the native game ECS registry
before loading the mod. The old source reproduces the reported exception; the
fixed source passes 46 native checks and 13 animation checks. A faithful native
RPM boundary fails old source and passes the fixed 27 ownership checks (plus 32
port checks). Relevant graph, engine, bridge, core, radio and oiling tests pass.
Those checks are not a live locomotive or multi-peer acceptance run.

Owned-locomotive restrictions are expected, explicitly confirmed by James, and
unchanged. Do not remove unique/owned-car safeguards while revisiting this work.
The repair tubes/rust report remains separate and open; prioritize arrangement
rollback as James instructed. The reporter already resolved the visual-settings
freeze; do not claim this hotfix fixes it or blame another mod without evidence.

Build.Multiplayer.ps1 and Package.Nexus.ps1 default to 2.0.9-beta.1. Nexus copy
is plain text in release-copy/2.0.9-beta.1/DESCRIPTION.txt. Run the package checker
with -Version 2.0.9-beta.1. The original 2.0.9-beta archive remains unchanged.
Final receipts record the actual clean commit/hashes; no installation or Nexus
upload is performed. Keep updates on codex/s282-multiplayer; main/b99-port and
other checkouts remain outside this hotfix.

## Current release: multiplayer 2.0.9-beta - 29 October 2026

This section supersedes the older 2.0.8-alpha baseline below. James explicitly
selected 2.0.8-slip-test, including experimental independent wheelslip, and
then specified the public version 2.0.9-beta. Do not restart from e65a3da's old
2.0-beta gameplay code. Selected immutable source:
31389e811d0b99fb68b238174fd59b9264f389ef.
Its inherited Info/default project version says 2.0.7-beta; the verified trial
was built as 2.0.8-slip-test. The selected ZIP SHA256 is
B3677FC1D8D42F9423E702C044DB75B84E0E31C5C9EDB71CD62AD56C4D35B94D.

Work remains in B:\GitHub repo\rearranged-s282-multiplayer, branch
codex/s282-multiplayer. The normal b99-port and independent-slip checkouts and
indices are untouched. Prior explicit authorization to push this MP branch to
remote james persists. No main/b99-port push, install, merge, GitHub release or
Nexus upload is authorized by this task. Source commits are reviewed checkpoints;
package receipts and final chat distinguish actual packaging and push outcomes.

The complete selected runtime and its regression sources were restored before
reapplying multiplayer hooks. Includes 49 arrangements/Express48, 44 powered-
tender choices, owned 24-point oiling and six/20 save migrations, exact normal
S282 scope, quartering, lubrication/cup mounts, pipe/tender/LOD teardown,
Franklin renderer/nose/outlets and experimental locomotive-group wheelslip.

Native-first integration: use supported MPAPI custom packets for arrangements
and native readonly flow ports for 3 groups' RPM/slip/phase/force presentation.
Native MP continues to own transport/train motion. Only authority runs native
slip ECS, force, steam-engine ticks, cracked-state repair and oiling writes.
Guests never create independent slip ECS or rewrite engine RPM inputs. Stable
ports are appended before native graph initialization. Exact GUID/epoch/revision channels
reject old layout samples; host phase offsets bind the existing native readers.

Every player's radio is independent. Host requests remain stationary/safe;
UMM can allow all guests or block individuals. Lock checks are enforced on host
packet handling. Protocol 2 uses epochs/revisions, bounded tombstones and
request/snapshot limits. Native ready-stage handshake, stale instance callbacks,
ID reuse, permission notices and fatal replica timeouts have explicit fixtures.
Identity includes both loaded DLLs and all four runtime assets, once cached.
Newer/future tender preferences cannot invalidate a compatible car profile.

Absent/inactive MP and native internal single-player retain ordinary controls,
with no multiplayer UI/status. Main DLL has no MPAPI assembly dependency. Only
the optional adapter references API1.1. The supplied 0.1.16.0-beta archive/API
was checked against official release/source; native source and references stay
under ignored build/, and neither MP nor its API is installed or distributed.

Build with Build.Multiplayer.ps1 -Version 2.0.9-beta, then Package.Nexus.ps1
from the recorded clean commit. Validate.MultiplayerPackage.ps1 checks final ZIP
layout, metadata, optional references and byte-identical seed assets/exporter/
licences. Release copy is release-copy/2.0.9-beta; final UMM archive is
release/2.0.9-beta/RearrangedS282-B99-2.0.9-beta.zip and copied to
Desktop/Derail Valley Mods/RearrangedS282-B99-2.0.9-beta-Nexus/.

Validation details: MULTIPLAYER_2_0_9_VALIDATION.md and ignored build receipts.
Native/managed fixtures are stronger than compilation but are not a live
multi-PC playtest. External group acceptance remains pending. Powered-tender
independent slip is still absent; global slip/curve policy is still pooled,
true compound expansion is not modeled, and native failure/derailment falls
back to the earlier shared traction path (reapply after rerailing). Do not
silently widen scope or claim those limitations were solved by networking.

The user's lowercase drafting preference was for an email. Normal capitalization
and Markdown in chat were explicitly restored. No tester email is sent here.

## Nexus-facing multiplayer 2.0.8-alpha - 29 October 2026

James explicitly authorised pushing this branch to his GitHub fork, while
keeping it separate from the main version, and preparing a Nexus-facing
2.0.8-alpha build. Work remains in this isolated checkout on
codex/s282-multiplayer. Push only that branch to remote james:
https://github.com/james-taplin/dv-rearranged-S282
The default branch b99-port and branch main must not move. Before this work,
their remote heads were respectively 14b112841a53ab53e4162e52ec8df06b14ae6948
and 24e24d5a4e859e8c792de35d6df420c6177c6803.

2.0.8-alpha retains the gameplay implementation from 2acef90 and its 2.0-beta
arrangement baseline. This is a version/documentation/package change; later
single-player fixes and independent-wheelslip development are not merged.
The normal release remains a separate line. Both packages use RearrangedS282
as their mod ID/folder; this is an alternative build, not a side-by-side mod.

Version metadata is 2.0.8-alpha in Info.json and both project defaults. The
multiplayer builder accepts this public alpha identity. Package.Nexus.ps1 now
reads the multiplayer candidate receipt, checks both DLLs, preserves the
MultiplayerCompatibility All and optional single-player fallback, and emits
checksums, source/build receipt and a release manifest alongside the ZIP.
No gameplay C# or meshes are changed. Native game/API references are build-only.

release-copy/2.0.8-alpha contains the plain player README, compressed changelog,
file information, UMM options, complete credits and BBCode Nexus description.
Offer it as an optional experimental multiplayer file; keep the normal file as
the main download. Requirements, identical peer packages, host permissions,
failed-sync disconnection and live-testing limits are stated. The original
credits/licences are retained and AMacro/DV Multiplayer contributors credited.

Build: Build.Multiplayer.ps1, then Package.Nexus.ps1. Outputs:
release/2.0.8-alpha/RearrangedS282-B99-2.0.8-alpha.zip
Desktop/Derail Valley Mods/RearrangedS282-B99-2.0.8-alpha-Nexus/
The final release manifest records source commit and both DLL/ZIP hashes.
This task authorises a branch push, not a GitHub release, Nexus upload, merge
or installation. Live multiplayer acceptance remains pending; do not present
offline checks as a successful live session. The previous alpha evidence and
known limits below still apply. Package/build receipts record fresh validation.
Fresh 29 October checks: 182 bridge/codec, 78 core and 287 radio/settings
assertions pass. Plain README, BBCode balance, script parsing, unchanged C#
source and no newly introduced binary/raw-log Git history were checked.

## Multiplayer development branch - 23 October 2026

James requested a new development branch for shared radios, optional per-player
arrangement lockout, and synchronized physics/visuals. Multiplayer is not installed
on this PC; external players will test the first package. No local Multiplayer
installation is required or authorized by this development task.

Work in B:\GitHub repo\rearranged-s282-multiplayer on codex/s282-multiplayer.
It is an isolated native Git worktree of the canonical S282 repository, based on
30c2a80 (the current source and latest handover). All 213 source/config/model
entries checked against that checkpoint matched the live source before branching.
The original b99-port checkout and its index were not switched or staged. The
Codex worktree attachment tool cannot attach this externally created worktree.

Initial package version: 2.0.1-mp.alpha.1. This is a multiplayer alpha, not a
replacement public 2.0-beta release. Build.Multiplayer.ps1 preserves the assets
and licences from the verified 2.0-beta ZIP, builds the main mod plus its optional
MPAPI adapter, and creates the external tester ZIP/checklist/hash receipt.

Native-first decision: inspected the current source/handover, installed S282,
Dad's Decals multiplayer adapter, and AMacro/dv-multiplayer primary source before
implementing. Use the supported serializable custom-packet API, stable CarGUID,
and existing MP host-only native simulation/port replication. Do not add another
transport, custom train movement replication, server, or replacement radio API.
The small optional adapter assembly isolates MPAPI from single-player loading.
MultiplayerAPI.dll remains a build-only reference and is not shipped.
The compiled main assembly has no Multiplayer/MPAPI assembly reference. With
Multiplayer absent or inactive, Initialize/Tick never load the adapter; ordinary
single-player radios, automatic selection and native forces keep their authority.

Confirmed target: DV Multiplayer 0.1.16.0, MPAPI 1.1.0.0. Primary beta source
inspected at 1a5aeae20c66c88c10f38a531daabab656afac41; release tag points to
d142f90519b53e8b1af4eba4b85a2873b5c4da65. Important upstream references:
https://github.com/AMacro/dv-multiplayer/tree/beta/MultiplayerAPI
https://github.com/AMacro/dv-multiplayer/blob/beta/MultiplayerAPI%20Tests/TestComponents/ServerTest.cs
https://github.com/AMacro/dv-multiplayer/blob/beta/MultiplayerAPI%20Tests/Packets/SimplePacketWithNetId.cs

Host validates operating conditions and request revision. Each accepted change
includes a per-car copy of host settings (including powered tender and gear
presentation). Clients never save these settings over their own preferences.
Host settings edits affect that car on reapply. Client random/saved local choices
are deferred to host state. Revisions handle reliable unordered packets; queued
GUID snapshots cover late car creation and joining an already-moving train.
Only validated replica replay bypasses the stationary/regulator operation check.
Native readiness and geometry guards remain. Custom auxiliary steam ticks and
extra curve/tender forces execute only on the simulation authority; native
mirrored ports continue to drive guest animation/effects/audio.

Per-radio ownership replaces the static radio-controller source. The host can
allow all guests or lock individual guests in UMM. Locks are session scoped and
cleared on disconnect because native player byte IDs are reused. MP's native
compatibility metadata checks mod IDs, so the adapter additionally requires exact
protocol and main/adapter DLL hashes; mismatching or non-handshaking guests are
removed. Never offer a local-only gameplay fallback in an incompatible session.

The native MP port stream can precede custom arrangement state and contain a
non-four powered-axle count. The replica baseline fix accepts the untouched
per-car four-axle definition only when the independent physical baseline remains
six total/four powered axles. Other inconsistent baselines are rejected with
actual values logged. This source evidence does not retrospectively establish
the cause of the historical tester failures below.

Guest setup also preserves already-received crank/steam/chuff/oiling ports;
native dirty-only updates may otherwise never resend those stationary values.
Confirmed conversion rollback broadcasts actual stock with its tender disabled.
A failed guest conversion reports the error and disconnects that guest instead
of leaving a known inconsistent replica in play.

Validation: both net48 projects compile with zero warnings/errors. Offline
checks passed: 182 bridge/packet checks in 16 cases; 287 radio/settings checks in
20 cases; 78 core policy/profile/revision/queue/fallback checks in 10 cases, in
build/multiplayer-validation/core-validation.json; 92 native-engine checks,
58 graph/lifecycle checks, 305 physics assertions and 42 oiling checks. The
explicit absent/disabled-Multiplayer test uses a missing adapter file and still
allows offline changes. The real main DLL's assembly references contain no
Multiplayer/MPAPI dependency. Fixtures clearly label their managed boundaries.
Oversized-packet testing caught an uncaught InvalidDataException; the explicit
decoder catch is now covered by the passing codec tests.

External ZIP and build-receipt.json are under Desktop/Derail Valley Mods/
RearrangedS282-B99-2.0.1-mp.alpha.1-Test. Build.Multiplayer.ps1 verifies all
32 protected seed-package members byte-for-byte and excludes MPAPI from the
runtime payload. The receipt records the exact source commit, source hashes,
two DLL hashes and final ZIP hash. Source/docs/tests are committed locally on
this branch before the final package build. Nothing is installed, pushed or
published. Original b99-port remains the active branch of its own checkout.

Live host/client, ownership changes, latency, late joins, audio/effects and saves
remain external acceptance tests in MULTIPLAYER_TESTING.txt. Do not infer live
multiplayer readiness from compilation or offline harnesses.

## Historical tester log review - 23 October 2026

Reviewed three supplied Player logs from Downloads; captured session reports
20October/Rearranged metadata1.9.2/RF1.13.8/Multiplayer0.1.16/Utilities1.1.2.
These are cumulative EXACT byte prefixes: Rearranged2606lines -> ON6696lines ->
OFF18838lines. All load RF; no independent RF-free or cylinder-toggle A/B control.
128 shared MissingField isEligibleForSleep errors point to Utilities.Update
(already documented16Oct). Ten shared Rearranged B99PhysicsState baseline-guard
conversion failures are genuine; current2.0 retains this safety guard. Which
axle/port value failed is not logged; multiplayer/client lifecycle is a lead,
not a confirmed cause. Distinct from the corrected extra-Franklin-source bug.
Three unowned Animator.GotoState/invalid-layer warnings also worth tracking.
RF logs boiler/flow/firebox changes but no RF exception or measured runaway
power/resource trace; do not claim these files prove RF caused all symptoms.
Review/line refs/hashes: evidence/tester-logs-20261020/REVIEW.txt. No raw log
copies, code fixes, release changes, install, launch, push or publication.

## Compressed changelog since 1.22.2 - 23 October 2026

James requested the changelog again with related entries merged, proper names
capitalised, and light commas/semicolons/hyphens/colons allowed. Updated current
release-copy/2.0-beta/CHANGELOG.txt and the changelog in the full BBCode Nexus
copy; old1.23.2-Beta link remains retired. Eight change entries plus retained
physics note, covering the same release scope. Repo/Desktop copies and packaged
CHANGELOG.txt refreshed. Exact comparison: only CHANGELOG.txt changed in ZIP;
plain README, DLL, assets and licences unchanged. Existing213 package checks pass.
ZIP SHA256 48A4C061CE75423B6DE0760AE76DC652521940B93520111856E585580E4760C0.
Desktop filename remains Rearranged S282 B99 Fork 2.0-beta.zip. Evidence:
build/release-2.0-beta/changelog-audit.json. No rebuild/install/push/upload.

## Packaged README is plain text - 23 October 2026

James requires the ZIP's README to have no special formatting. The actual
RearrangedS282/README.txt is now plain ASCII text with Windows line breaks,
wrapped paragraphs, ordinary headings and plain URLs. No Markdown, BBCode,
table syntax, styling markers or bullets. Source release-copy/2.0-beta/README.txt
updated; repository README.md remains unchanged in Markdown. Nexus copy remains
BBCode. Package.Nexus.ps1 rejects formatted READMEs and includes a standalone
plain README alongside the Desktop release copy.

Repackaged 2.0-beta without rebuilding or installing. Exact archive inventory
comparison: README.txt is the ONLY changed member; DLL/assets/licences and all
other members unchanged. Archive CRC and all213 existing package checks pass.
New ZIP SHA256 B9CBF22338F1889350E4B6E5B9E1678C361FABD8CDE735A657DF57E53FAE6DD7.
DLL remains4B9437879C31C9677DE69C373B66C78ABF8D6A0250A1B1556F77428482E5D46B.
Repo archive: release/2.0-beta/RearrangedS282-B99-2.0-beta.zip.
Preserved James's renamed Desktop filename: Derail Valley Mods/
RearrangedS282-B99-2.0-beta-Nexus/Rearranged S282 B99 Fork 2.0-beta.zip.
Desktop checksum uses that filename; manifests refreshed. No duplicate/stale
Desktop ZIP, backups, install, push or publication. Evidence in
build/release-2.0-beta/plain-readme-audit.json. Local checkpoint followsbf05dce.

## Nexus copy converted to BBCode - 23 October 2026

James requires Nexus copy in BBCode. Current release-copy/2.0-beta now contains
DESCRIPTION_BBCODE.txt, CREDITS_BBCODE.txt and NEXUS_DESCRIPTION_BBCODE.txt (full
description plus complete credits, ready for one paste into the Nexus BBCode
editor). NEXUS_RELEASE_COPY.txt now uses BBCode too, retaining the separate
summary/file info/changelog sections. Markdown tables became labelled family
paragraphs; headings/bold/italics/lists/links use standard BBCode, with no Markdown
backticks or escaped line breaks. Link targets preserved; balanced tags checked.

All four files copied to the repo release folder and Desktop Nexus folder.
Package.Nexus.ps1 carries these BBCode files alongside other release copy on
future packaging. Root README and Markdown source docs stay Markdown. Runtime
ZIP remains byte-identical (SHA256 4B83637FD4BBF44A6907261A45C4AE5DCCC64A4CA143B7438A368F5FCF0198FE);
no rebuild/install/push/upload. Evidence: build/release-2.0-beta/bbcode-audit.json.
Local documentation checkpoint follows3f22270; active checkout/index preserved.

## Corrected release identity: 2.0-beta - 23 October 2026

James corrected the public release/version to exactly 2.0-beta. This supersedes
the mistakenly named 1.23.2-Beta public package described below; do not upload it.
The prior numeric versions remain valid internal build/test history only.

Root Info.json, Stage3 project default, Build.RuntimeTrial/Package.Nexus defaults,
README, all full Nexus copy, credits/options references, file info and changelog
now use 2.0-beta. Changelog consolidates all changes since public 1.22.2 under
one release heading. Current public docs: release-copy/2.0-beta.

Installed UMM's actual ParseVersion accepts 2.0-beta as 2.0 and orders it above
1.22.2. Standard CLR/file version is 2.0.0.0; informational version is exactly
2.0-beta. Main's display and structural report read the informational version.
No stale checkout hash is appended to this release's informational metadata.
Clean net48 build: 0warnings/0errors. Full method comparison against 1.23.2:
1720 methods identical after normalizing compiler-generated Main ordinals;
only UMM display and structural report version calls differ, with one version
getter added. All gameplay/geometry/physics methods unchanged.

Final ZIP: release/2.0-beta/RearrangedS282-B99-2.0-beta.zip, also in Desktop
Derail Valley Mods/RearrangedS282-B99-2.0-beta-Nexus with full copy and checksums.
SHA256 4B83637FD4BBF44A6907261A45C4AE5DCCC64A4CA143B7438A368F5FCF0198FE.
DLL SHA256 4B9437879C31C9677DE69C373B66C78ABF8D6A0250A1B1556F77428482E5D46B.
Package audit 210checks/36files; old runtime assets/exporter/licences identical,
no old release numbers in current public copy. Remove only superseded generated
public package folders after confirming Desktop files match the old repo copy;
retain internal test archives, diagnostic captures and historical handover text.
Evidence: build/release-2.0-beta/{audit.json,version-il-check.json}; final inventory
release/2.0-beta/release-manifest.json. Installed mod remains 1.23.2 test; this
request did not install, launch the game, push or publish. No new runtime pass
claimed. Local checkpoint follows 795eabe with active branch/index preserved.

## 1.23.2 Beta release copy and Nexus package prepared - 23 October 2026

James requested a full new Nexus description, credits, file information and a
compressed versioned changelog since public 1.22.2, plus a human-facing repository
README. These are now in release-copy/1.23.2-Beta; NEXUS_RELEASE_COPY.txt combines
the complete draft. Root README.md and canonical release-copy/CREDITS.txt updated.
Catalogue: 48 choices; 43 compatible optional powered-tender choices. Document the
unfinished giant 2-2-2, unpowered 4-0-4, parallel rather than series compounds,
simplified tender grip, unsupported Realistic Firing and unverified MP/VR plainly.
No runtime source or driving physics changed for this packaging task.

Package.Nexus.ps1 reuses the exact installed 1.23.2 DLL and runtime-trial payload,
replacing test-only instructions with player documentation. Original LICENSE,
THIRD_PARTY_NOTICES.txt, all eleven library licence files and original mod assets
remain byte-identical. Package audit: 167 checks pass, 36 files, safe archive
paths, no user settings/recordings/dev tools; installed DLL matches exactly.
No rebuild, reinstall, full backup or rollback copy. Latest live structural run
is still the failed 1.23.1 capture; James expresses confidence in 1.23.2, but no
new full game result was inspected and runtime acceptance is not claimed.

Nexus ZIP: release/1.23.2-Beta/RearrangedS282-B99-1.23.2-Beta.zip
Desktop copy: C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.23.2-Beta-Nexus
ZIP SHA256 8C60B3139CEC090AB39FD34D39164192C4B3A0DD272FC6663FB82BB6CA3FCE1A.
DLL SHA256 C4C216972DE6687E2F4A2C3FF5862AACFAFEDC5852CC22636EFA278C77D73A1A.
Receipt/inventory: release/1.23.2-Beta/release-manifest.json and
build/release-1.23.2/audit.json. Local release documentation checkpoint follows
13c5976 using an isolated Git index; active b99-port branch/index left alone.
Prepared and packaged locally; not pushed, uploaded or published by Codex.

## 1.23.2 installed: fix active Franklin copies in rear/tender templates - 23 October 2026

James reported the1.23.1 structural run failed. Actual JSON version1.23.1.0:
85/91main cases pass. IDs41/42/43 (Angus/Great Northern/Erie), both tender modes,
fail conversion with8cylinders found/4expected. Three Erie return checks fail
for same cause; other3returns pass. New ID47 passes with6cylinder sockets,
3active engines and intended4bar-frame pieces. Final stock restoration and
saved tender preference preservation pass. This is a real conversion error,
not permission to loosen the4cylinder expectation. Logs confirm8casing meshes.
Focused findings/hash under build/runtime-trial-1.23.2/previous-run-findings.json;
original capture left untouched in mod folder.

Cause: EnsurePoweredTenderSource calls EnsureArticulatedAssets, which creates
both Franklin variants active under each native drive. It cloned the shared
8-coupled rear drives before hiding those source assets. Four active Franklin
cylinders were inherited by the copies, outside the original assets list. These
rear drives break the3four-axle-rear Mallets, and also contaminate powered tender
visuals despite their previous binding checks passing. Corrected only ordering:
hide optional articulated assets before rear/tender cloning. Native Walschaerts,
accepted pipe geometry and all force/boiler/adhesion calculations unchanged.
Added tender report unexpectedFranklinAssemblies, requiring0during structural
powered cases. Existing strict cylinder counts retained.

Regression fixture now models both live source variants and deep clone active
states. Actual1.23.1 source fails new assertion before fix; corrected source
passes853checks including40cache-regeneration cycles. Structural validator1081
checks/91cases pass. Clean net48 game-reference build0warnings/errors; compiled
preservation286checks/124protected methods plus force/tick/layout checks unchanged
against1.23.1. No geometry or driving-physics redesign.

Installed exact1.23.2-Test ZIP after process check:36files byte/hash verified,
settings/current captures retained; no backup copies/push/publication. Structural
button retains91main cases and6direct Erie returns. Ask James to repeat full run;
1.23.2 live acceptance pending. DLL C4C216972DE6687E2F4A2C3FF5862AACFAFEDC5852CC22636EFA278C77D73A1A.

## 1.23.2 installed for James - 23 October 2026

Installed the exact previously audited test ZIP after verifying DerailValley was closed. All36 packaged files match the archive byte-for-byte; DLL SHA256 C4C216972DE6687E2F4A2C3FF5862AACFAFEDC5852CC22636EFA278C77D73A1A. Settings.xml and previous diagnostic captures preserved. Removed only retired shipped diagnostic/export instructions and Tools/TractiveTable.ps1. No backups or rollback copies. Build/delivery/installation receipts updated under build/runtime-trial-1.23.2. Runtime acceptance remains pending; not published.

## 1.23.1 compact pipes, conversion fixes and structural matrix - 23 October 2026

Installed exact final test ZIP after game-closed check; all36files verified,
settings and existing captures unchanged; no backups, push or publication.
DLL7886B6403837907503EF715EC1EBB278438E42A1DA341F980420A4ACF9EDE302.
ZIP77CE46B934CFBCFD1327850B9BE9E0184FDCA31BA49F611E501B70F81704E67E.
Receipts under build/runtime-trial-1.23.1; Desktop1.23.1-Test holds the archive.

James reported excessive outboard pipe ends, new2-4-4-4-0 falling back to Mikado,
and Erie tender remaining ordinary after other layouts. Player.log confirms
frame split failures at18525/18573/18602: second pin localZ-1.721 while main bar
ends-1.670. Only ID47's final rear slice may be empty when the frame ends within
.10m ahead of the measured hinge. No hinge/driver relocation; no fabricated frame
extension or global exception suppression. Native pin/aim articulation retained.

Erie attaches at18289 then fails18909 with dictionary KeyNotFoundException on
return. Shared Mallet static parts can be rebuilt; tender poses were keyed by
disposable transforms. Tender now owns one inactive template root with independent
drive/static copies and frozen native matrices. Attachment no longer reads the
shared static cache. Partial source construction cleans up before retry.

Pipe headerX1.45->1.30m, compact side entries with35mm buried socket overlap,
shorter riser-to-header turn and single diagonal rear manifold connection. James
explicitly accepts small local fitting overlap; avoid long visibly buried runs.
Original profile/collars/UV/materials and minimum bore retained. No physics edit.

James then requested ONLY structural diagnostics restored and the full powered-
tender matrix. Default EnableStructuralDiagnostics=true is separate from disabled
EnableDiagnostics/full-power recording. One UMM structural button; no power tick,
recorder, exporters or sizing UI. Stage2+read-only TractiveDiagnostics compiled;
JSON only, no structural CSV exporter call. Runtime force/handling unchanged.

Run uses two stationary stock S282s, subject with ordinary supported S282 tender
coupled behind; control has no powered tender active. Per-subject temporary
TrySwitchStructural override never writes saved preferences or saves.91main cases:
48ordinary +43powered, excluding33/36 novelty/prototype and38/40/47 locomotive
triplexes from powered mode. Frame count/actual ID/active engine count, private
source cache, tender geometry/exhaust/particle/audio bindings, native tender
bogie active-state restoration and control isolation checked. Restores ordinary
stock after every case, including stock+powered mode. Six direct switches
43on->46off->47off->43on->0off->43on reproduce return-to-Erie. Final stock,
tender/control restoration and unchanged UMM preference array required for pass.
Power/resize controls remain absent. Close UMM during test. New run not yet done.

Validation: clean game-reference net48 build0warnings/errors; frame3987 checks,
tender source846/40regeneration cycles; compact layout19; structural matrix1038
checks/91cases; pipe validator12; UMM/radio274checks/18cases. Compiled integration
286checks,124protected methods unchanged vs1.23.0, plus existing tender force,
tick and layout calculations unchanged. Pipe pure/lifecycle suites pass;44neutral
recorded layouts and76neutral/imposed poses generate without errors, neutral and
+/-6degree static checks have no crossings.12imposed +/-12degree poses show contacts
across8layouts; these are synthetic, not game curve measurements. New ID47 lacks
a recorded geometry capture; no full in-game visual/audio/constraint acceptance
claimed. Test all91cases then look/listen on curves; clipping polish remains manual.

## 1.23.1 installed for James - 23 October 2026

Installed the exact previously audited test ZIP after verifying DerailValley was closed. All36 packaged files match the archive byte-for-byte; DLL SHA256 7886B6403837907503EF715EC1EBB278438E42A1DA341F980420A4ACF9EDE302. Settings.xml and previous diagnostic captures preserved. Removed only retired shipped diagnostic/export instructions and Tools/TractiveTable.ps1. No backups or rollback copies. Build/delivery/installation receipts updated under build/runtime-trial-1.23.1. Runtime acceptance remains pending; not published.

## 1.23.0 installed for James - 23 October 2026

Installed the exact previously audited test ZIP after verifying DerailValley was closed. All36 packaged files match the archive byte-for-byte; DLL SHA256 EA18CEFE3EC13664C708CDA3BA66CAD0A71EC3FB2FB9CB0EBEBD8B9DD7E852DE. Settings.xml and previous diagnostic captures preserved. Removed only retired shipped diagnostic/export instructions and Tools/TractiveTable.ps1. No backups or rollback copies. Build/delivery/installation receipts updated under build/runtime-trial-1.23.0. Runtime acceptance remains pending; not published.

## 1.23.0 triplex and optional powered tender test - 23 October 2026

James requested a more usable articulated 2-4-4-4-0 with all engines on the loco,
plus optional Erie powered tenders on other arrangements, explicitly including
rigids. He then requested diagnostics and resizing options be removed from this
build. Game was running at request; build/package only, no installation.

Appended save/catalogue ID47 (48 entries), default random spawn OFF. Reuses the
native pin/aim articulation and Franklin two-axle engine/short coupling rod in
three groups. Six native powered axles, one leading axle, no trailing truck and
no powered tender. Same existing three native engines, per-arrangement reduction-
only calibration and shared locomotive traction/slip architecture. Added first-
axle brakes/springs, all six sparks, existing oil cups/steam/casing/LOD handling.
Exact prepared wheel positions retained for the new layout. Shorten only0.10m
native cylinder reach versus0.45m on single-driver triplexes: avoids crowding
first driver by casing. Measured layout radius~0.596m, diameter~1.19m.

UMM Powered tender - arrangement options (test):43 compatible rigid/two-engine
layouts. Only Erie enabled by default; Erie can also be unchecked. Global policy
per arrangement; applies on spawn/reload or explicit safe REAPPLY on highlighted
loco. Already-loaded neighbours do not all change immediately. Three-engine loco
triplexes38/40/47 cannot add a fourth engine;33 novelty and36 prototype excluded.
Regular S282 tender only, ordinary rear coupling. No new radio mode. Selection
stored as XML array: test caught prepopulated List append re-enabling Erie on
reload, fixed with replacement-array serialization and empty round-trip check.

Tender source measured/cached from prepared native pose independently of host;
Franklin source parts explicitly hidden on rigid hosts. Freeze original static
maps/cylinder-front datum against later host movements. Reuse existing Erie
geometry, exhaust/cocks/drips, weight-limited force and native boiler intake sum.
Third native engine owns tender torque/exhaust separately, private input adapter
scales only its RPM by host/tender wheel-radius ratio during native Tick (restores
reference in finally), never writes shared host RPM. Native engine checks compare
same torque/intake/phase/frequency at four ratios against B99 engine calculation.
No new grip/weather/sanding/independent-slip model. Powered tender adds steam use
and pull, no boiler capacity. Existing host calibration/handling remains intact.
Stock is exact with its tender option OFF; opting in explicitly adds tender power.

Added missing native Mechanism_Layered/CHUFF_FREQUENCY clanks at tender driver
centre, alongside1.22.4 tender chuffs/loops/cock audio. Uses existing native audio
reader lifecycle. Tender animation owns speed from tender frequency; reuses native
AnimatorPortReader for Cutoff with original authored reverser.REVERSER settings,
so a Franklin host without native Cutoff parameter does not freeze tender gear.
Detach/stock restore/pooling release the other car's engine and native readers.

Accepted fixed pitch/rearward values: Mogul0.18/0.12m,2-4-0 0.20/0.14m,
Prairie0.22/0.12m,American0/0m. Accepted cylinder normalization always enabled;
prototype diameter fixed2.8m. Old tuning fields XML-ignored and no longer consulted
by runtime geometry. No slider attributes or cylinder resize toggle remain.
Valve gear/trucks/curving/oiling/random spawning retained. Default project excludes
Stage2RuntimeChecks,PowerDiagnostics/PowerDiagnosticsTick,TractiveDiagnostics and
all recorder registration/UI. Developer diagnostics can be compiled explicitly
with EnableDiagnostics=true. CurveDiagnostics.SampledCurvature still supports
unchanged curve handling. Package excludes recorder/export tools and dev reports;
normal game/error logging retained. Manual acceptance only, no structural button.

Validation: clean .NET48 game-reference build,0warnings/errors;68 real native
engine checks;54 managed graph/lifecycle checks;19 extracted compact-layout checks;
2553 extracted tender seating/selection/reset checks;9014 audio discovery checks;
1484 settings/catalogue/identity/XML checks;271 radio/GUI checks;4142 existing
calibration checks/1400 native ticks (47 old layouts, NOT new live evidence).
Compiled integration:124 protected calibration/adhesion/curving/rod/oil methods
unchanged from1.22.4,278 assertions including absent recorders and native cleanup.
Compact fixture native force-radius replay within0.1mm after distinguishing
native0.712 force datum from wheel-transform height0.7121296. This is longitudinal
clearance/math only, not complete3D clipping proof or Unity constraint execution.
No listening or in-game1.23 tests. New layout/switching/LOD/oil/refill/uncouple/
save/reload and unsupported tender behaviour need manual testing. No true series
compound enabled. RUNTIME_TRIAL_TESTING.txt is the player/manual guide.

Desktop test ZIP prepared under RearrangedS282-B99-1.23.0-Test; build receipt is
canonical final DLL/ZIP hash. Installed1.22.3 remains untouched. No backup copies,
push, Nexus publication or S060 edits. Local source checkpoint recorded separately.

## Erie tender mechanical clanks audit - 22 Oct 2026

James asked specifically about driving-gear clanks. Confirmed gap:1.22.4 adds
chuffs/cocks but does not clone native ValveGearMechanism/Mechanism_Layered to
tender. Its native LayeredAudioPortReader uses steamEngine.CHUFF_FREQUENCY;
normal tender rolling/joint audio does not supply this. Existing audioEffects
boolean checks chuffs/cocks only. Next reuse that native subtree at tender
running gear, bind MiddleEngine frequency and existing cleanup; no physics
change needed. Do not blindly copy damaged/low-oil readers. Static audit only,
no runtime listening, source/build/package/install change. See evidence/erie-
tender-mechanism-audit-2026-10-22.md. Installed1.22.3;1.22.4 candidate unchanged.

## Presentation-first1.22.4 test - 22 Oct 2026

James prioritised audio/visuals/steam and requested existing driving physics be
preserved, or unavoidable realistic differences explained. Implemented an Erie
presentation gap: tender was omitted from extra chuff/cock audio while particles
already included it. Now one shared active stage list includes the tender once,
with own native ports. Chuff individual sources/loops are seated at tender rear
exhaust with original mixer/clips/curves/distances; LP profile reused. Cock audio
uses existing tender cylinder mapping. Coupling changes remove old audio before
refresh. Existing audio clone/reader cleanup retained. Tender diagnostic now
has audioEffects under measurements.tender (structural)/tractive.tender (power).

No driving/boiler/consumption code changed. All734 protected compiled simulation,
calibration and WheelRearranger methods except TenderEngineReport unchanged from
installed1.22.3. Existing105-method/279assertion check also passes. Native gates40
and graph/lifecycle48 checks confirm current PARALLEL fresh-steam aggregation,
including tender intake; tender torque/exhaust stay out of loco output sums.
No true compound physics enabled. Changing only boiler draw toHP while keeping
existing parallel torque would invent efficiency and is explicitly rejected.
AUDIO_STEAM_TEST_STATUS.txt explains starting pull, receiver buildup, steam use,
boiler recovery and blast changes unavoidable in a proper compound calculation;
adhesion/mass/curving/sanding/brakes are outside that future change.

IMPORTANT ROLE CORRECTION: MainEngine/native steamEngine is FRONT (LP position
on Mallets/Erie); added RearEngine is REAR (HP). MiddleEngine is Erie tender LP.
Earlier prototype README inverted the native names; corrected before integration.
Original physical LP/HP area ratio~2.066, preserved by common area reductions;
tender calibration separate. Existing accepted cylinders were not rescaled.
Prototype still offline, not part of shipping project. Simple31/32 and fictional
38/40 remain parallel; no implicit conversion based only on multiple engines.

Validation:2551 actual extracted seating/selection/reset checks,9014 discovery/
identity,91 profile checks,1483 compiled wiring/preservation assertions. Native
serialized S282 prefab: all3individual emitter parents and10loop refs are inside
owned SteamChuff subtree, full2424byte read; evidence under build/stage-audio-
inspection (no native data ships). Managed tests do not run Unity clone semantics,
audio playback, native Init/Deinit scene lifecycle or live coupler/LOD behaviour.
Tender clock remains loco-linked; independent slip RPM/handling unchanged.

Clean1.22.4 build0warnings/errors. DLL E196238C81145893FEAE29898DF1C64D3D784BFFEDF9EF936F04E1CE4245B147.
Desktop1.22.4-Test ZIP prepared; final hash in build receipt. NOT installed or
published. Installed1.22.3 DLL stillD48E09D26260626444CB7EEDA8C8A35840FF9A85A1FEE49FC858302F1E0AF4E1.
No backups, source/audio assets untouched, no new dependency. Next: game Erie
chuffs/loops/cocks, coupling and switching test; subsequent compound calibration
and native lifecycle integration only with explicit performance comparison.

## Compound work started - 22 Oct 2026

James asked to start from the compound study handoff. First implementation slice
is OFFLINE in experiments/compound, not compiled into runtime. Uses existing
S060 receiver model as read-only reference; no changes to S060 or installedS282.
See experiments/compound/README.md for current roles, native gap and next work.
Prototype adds independent HP/LP speeds, shared receiver supply for Erie's two LP
consumers, no priority by iteration, fresh-steam budget and conservation ledgers.
Validate.CompoundPrototype.ps1:102027 arithmetic/conservation/pressure checks;
4000legacy-reference steps. Initial blocked-LP pressure overshoot16.03871bar was
found and corrected by bounding transferred parcels, not deleting energy. Default
bounded mode now reaches15.999862bar on16bar supply; all transfers checked for
pressure-gradient reversal. Legacy-reference mode disables only that correction
to verify provenance; never propose it as a gameplay setting. readyForRuntime=false
until native binding/calibration/lifecycle/performance work. Parameters are S060 test
values, not arrangement calibration; reduction-only cylinder limits retained.
Confirmed native torque subtracts fixed1bar; no backpressure input. Rewiring alone
is insufficient; owned native stage subclass is the existing local precedent.
No game build/install/release or change to1.22.3. No backups. User did not request
agents for this new compound slice; none spawned.

## 1.22.3 test installed at James's request - 22 Oct 2026

User confirmed game closed; process check also found no DerailValley process.
Installed the exact previously audited TEST ZIP, without rebuilding or changing
source. All43package files hash-verified against archive. All40non-package files
(including settings, existing diagnostics and cache) hash-verified unchanged.
No backups/rollbacks created. No game launch/runtime acceptance claimed.

Installed1.22.3 DLL D48E09D26260626444CB7EEDA8C8A35840FF9A85A1FEE49FC858302F1E0AF4E1.
Source ZIP SHA256 65ADB18E1030DF8EABAC28D2D14FD6342F435546C41AD7D50FD4F5D8260C2ABD.
Install timestampUTC 2026-10-22T21:31:07.402235+00:00.
Receipts: build/runtime-trial-1.22.3/installation-receipt.json and build-receipt.json;
desktop build receipt updated too. Current1.22.3 TEST supersedes installed1.22.2.
Still needs visual/curve testing, especially Prairie adapter finish/profile and
articulated front pipe joints. Run structural diagnostic normally. Prior offline
coverage/limits below remain applicable; installation is not new runtime proof.

Earlier build and source notes follow:

## Source-derived steam duct extensions - 22 Oct 2026

Local source checkpoint: codex/steam-duct-polish-20261022, child of reviewed
ec68558. Separate index; active b99-port branch/index unchanged. No push.

Current candidate is still1.22.3 TEST, replacing the earlier uninstalled guide-only
candidate. Installed1.22.2 remains untouched. No game launch, installation,
publication, full backup or rollback copy performed. Clean rebuild0warnings/
0errors. DLL D48E09D26260626444CB7EEDA8C8A35840FF9A85A1FEE49FC858302F1E0AF4E1.
Desktop test ZIP is in RearrangedS282-B99-1.22.3-Test; its build-receipt.json gives
final ZIP hash. GEOMETRY_TEST_STATUS.txt included in package.

Scope correction: extend the original set with matching pieces rather than
replace everything from scratch. Three agents implemented/audited original
profiles, native/casing fit and actual production surface/lifecycle coverage.
Original steam_transfer and steam_manifold OBJ exports byte-identical. New kit
uses original13-sided shaft and complete collars/topology/UVs/materials.
SteamDuctMesh adds analytic round elbows, lengths, reducers and a compact Prairie
cast offset retaining the actual35-corner native cut. Its new skin uses ONLY the
transfer shaft atlas island; cross-island UV blending was caught and corrected.
Native prefix UVs retained. No new assembly/dependency or physics system.

Native rigid branches now seat the complete sampled cut boundary in the actual
normalized casing, rather than checking centres alone. On3/4/5/34, compact only
the lower-collar outer annulus from~.144m to~.108m radius in private copies. Shaft,
upper flare and topology unchanged. Actual air-output contacts13LOD0/7LOD1 become
zero. Prairie adapter uses.22m outward bow, both ends fixed. It is a compact cast
transition, not a constant-bore swept elbow: its finish/profile need game review.
Articulated front/middle branches mount to measured outboard casing faces, with
round elbows outside steps/board. Original rear manifolds retained; headers stay
horizontal. New transfer shafts have a minimum.8native width; original boiler
castings retain their authored varying profile. Erie tender supply remains
internal; accepted exhaust/effects and stage sound unchanged.

Final evidence:
- build/steam-duct-candidate-4:44real generated-pipe arrangements strict success.
  Native body/tanks/steps/compressor LOD0+LOD1 have zero neutral surface crossings.
  All76neutral/stress poses generate; all +/-6degree poses clear. +/-12degree
  synthetic poses have front-engine/body contacts:8uniqueLOD0/7LOD1. Reconstructed
  pivots/stress are not measurements of real game curves.
- clearance-neutral.json:2040actual native cylinder-side clip queries in neutral
  frames,zero contacts. Custom Franklin and stretched main rods excluded.
- source-receipt.json binds stable before/after source hashes; compiled IL confirms
  final.22adapter bow. Earliercandidate3 read an in-flight.12edit; superseded.
- SteamDuctMesh113958checks. Native fit/collar3140checks, both sides/nativeLODs.
- build/steam-duct-actor-validation:8488checks,39reachable synthetic primary,
  33rigid stress,22explicit unsupported geometric rejections with cleanup, and
  two simultaneous live instance stand-ins. Maximum endpoint gap.0308mm.
- build/steam-duct-protected:279checks/105protected compiled methods unchanged
  against installed1.22.2. Compiled steam ownership19checks; retained Erie66.

Remaining: game materials, Prairie side profile, near/far and tight curves;
continuous/native Franklin/main-rod solid inspection. Surface checks do not
establish coplanar/nested overlap or minimum gap. No whole-locomotive all-clear.
Native mesh/capture evidence stays local/ignored, never in test ZIP.

A documentation-only UTF-8 write error truncated this handover during update.
Saved history below was recovered from source commit ec68558; the intervening
uninstalled guide-only audit is summarized next and remains in GEOMETRY_AUDIT.md.
No runtime source or package was affected. This note prevents treating recovered
historical investigation wording as the current implementation.

## Intervening guide-only1.22.3 audit (superseded candidate)

Existing common-frame helper applied to4-coupled, remaining6-coupled and12-coupled
rigids, including hidden gear; authored crosshead scale restored. Ten-wheeler/
Mogul/12-driver full casing treatment follows actual piston/valve axes. Wheels
and physics not moved. Credit corrected to discorddraconequus. Earlier DLL
13B18CEF0EC7EEF03A8D6ED1FCCA97B1AB6C3826EB7CD0B57C9324D95B3C1526 was built but
not installed; it had NO pipe runtime changes and is superseded by current test.

Prior build/geometry-audit evidence: guide170517checks/384addedposes+96old;
casing369141checks/1536poses; connecting30cases/2880poses/.364mm main joint,
.318mm radius joint; coupling180cases;4-14-4 96poses/.0342mm endpoint delta;
Prairie672poses/2016cups; old pipe1570599shapechecks/2208actorchecks (endpoint
only, not a clearance result); compiled catalogue152;105protected unchanged;
rod timing6720poses. Initial actual-body/air audits then found pipe contacts
requiring this new duct pass. Original initial audit/detail remains in
GEOMETRY_AUDIT.md. No previous live1.22.3 acceptance was claimed.

---

Recovered saved history follows (older entries are historical):

## Twelve-driver valve report investigated - 22 Oct 2026

User requested latest logs/diagnostics review and supplied dark screenshot of
short valve rod and guide/support overlap on twelve wheel sets. Investigation
only; no runtime source, installed build or release ZIP changed. Installed1.22.2
is published on Nexus per James. Credit spelling correction from James:
discorddraconequus (packaged credit still needs correcting in next build).

Latest Player/Player-prev load1.22.2; no exception stack references S282. Other
exceptions: AI Traffic radio registration, native HUD coupling/deletion during
unload, native shop/Bolt destruction, DoubleTrack saving. No evidence tying these
to the reported rod defect. Latest structuralJSON1.22.0 all47pass including4
x-12-x and oilcup counts; file22Oct01:08BST. No newer power files than21Oct.

Shared Show12SmallDrivers: driveYZ.84,Z+1.1; static guides onlyY-.1;
cylinders movedY-.11 without corresponding Y/Z frame normalization. Existing
Pacific/Hudson/Prairie common-frame fitting alignment not applied here. Native
mesh/clip samples show valve axis approx.1055m below native casing valve bore;
spindle forward tip approx.178-.202m behind unchanged rear-face datum8.84 at
sampled extremes. Static guide differs from drive map by -.077..+.154m Y and
+.031..+.327m Z over its mesh. This supports the image mechanically; no live
reproduction or continuous-motion clearance validation yet. Four shared cases:
0-12-0,2-12-0,2-12-2,4-12-2. Do not hide gear or blindly stretch whole rods.
Use existing fitting affine/retarget tools for targeted presentation fix; maintain
physics/driver layout and test both sides, LODs, cutoff/reverse/rotation plus
restore/isolation. BUG-12-GEAR recorded in TODO.md. Native-data findings saved
build/twelve-driver-valve-review/findings.json.

---
## Stage sound tuning 1.22.2 installed and Nexus Beta prepared - 22 Oct 2026

James explicitly confirmed Erie visuals in game, then requested stage sound tuning
for this release; defer other Verde/compound work. Correct acceptance notes: Erie
visuals/placement accepted; new audio has offline checks, not a listening run.

ChuffStageTuning applies a modest .85 above-atmosphere pressure-span transform to
front primary reader thresholds and individual-chuff volume curve for IDs37,41,
42,43,45,46 (Mallets/Erie). Authored sample values/weights/wraps retained; tangent
slopes adjusted. Rear native HP-style profile unchanged; simple duplexes and
fictional triplexes untouched. Original front thresholds/curve reference restored
in ChuffBinding.Remove on arrangement change/deinit. Uses authored prefab curve,
so no cumulative transformations. No chuff indexing, event clock, cylinder count,
native high-speed-loop, steam/traction or other physics changes. No new UI.
Erie tender audio remains on existing path; this is not true series compounding.

Credit reaconequus for Verde stage-sound reference in release-copy/CREDITS.txt;
Build.RuntimeTrial now copies current credits to packages. No Verde assets/code
bundled. Read-only Verde evidence build/verde-inspection: four native engines
HP4/MP4/LP8 cylinders plus booster2; pressure incorrectly linked to quality in
supplied graph, downstream pressure feeds and boiler ENGINE demand absent; no
runtime verdict. Reuse stage concepts, do not transplant graph. Native receiver/
flow/backpressure limits, final-stage blast and bounded feedwater heating deferred.

Release build0warnings/errors;91 actual profile helper checks with managed curve
metadata stand-ins;9014 audio-discovery assertions;152 compiled articulation;
279 protected checks/105 physics-retarget methods unchanged from1.22.1.
Installed with game closed;42 package files hash verified, no backups.
DLL224CB62AD0583B406EC2DA452D1FD3BE5C6A6E8F10F92CC027A9E3B9F3751D90.
Nexus ZIP Desktop/Derail Valley Mods/RearrangedS282-B99-1.22.2-Beta/
RearrangedS282-B99-1.22.2-Beta.zip SHA256:
0F4B9F3FC99DDDBB0FB567D32F54BB125E1125592E576D8CA1A71653B075696E.
44 files; archived runtime matches installed/test; licence/notices retained and
technique credit added. Clean docs release-copy/1.22.2-Beta record confirmation
and new sound-listening caveat. No settings/diagnostic captures/PDB or new
arrangements. Not published. Old release ZIPs remain unchanged.

---
## Nexus-ready 1.22.1 Beta ZIP prepared - 22 Oct 2026
User requested release ZIP. Desktop/Derail Valley Mods/RearrangedS282-B99-1.22.1-Beta/
RearrangedS282-B99-1.22.1-Beta.zip. 44 files; archived DLL matches installed/test
7DB617848F714D67B88B36B71509E18CC93E290E18390F37C9A2B30420920311.
ZIP SHA256 A66A46C4246DDFAFD7D149EE24CA3812319C4A15D2AF35E997DE6E56A8206221.
Clean release docs include new Erie visuals and explicit unconfirmed live1.22.1
acceptance; licences/credits/notices retained. Info display name B99 Beta only;
version1.22.1/ID/dependencies unchanged. No settings/diagnostic captures/PDB.
Docs and receipt release-copy/1.22.1-Beta. No publishing or installed-file changes.

---
## Erie clearance correction 1.22.1 installed - 22 Oct 2026

User asked to check coal/hatch clearance and, if needed, relocate exhaust to rear
side wall with bands and lower elbow. Native geometry showed old deck position
crossed upper rear ladder/rung area. Relocated x-1.72/z-6.95 outside rear left tank
wall, forward of ladder. Upright y2.65..4.05, inlet starts inside tank x-1.05/y1.8.
Broad lower elbow uses existing sweep and fold-radius rejection. Two original
transfer-pipe collar sections at y2.85/3.4 act as mounting bands. Original mesh,
UV and native shared material reused, all pieces combined into one owned mesh/
renderer retaining tender LOD cleanup. Outlet/white plume follows new mouth.
No simulation, audio, other layouts or existing effect-reader changes this turn.

Native mesh evidence now explicitly includes coal5 (full pile), tender body and
water hatch transformed through authored prefab hierarchy. Conservative checks:
coal rearward separation1.813m; pipe AABB clear of whole hatch rotation sphere
by.310m; rear ladder forward-rail gap.216m with5cm rail thickness allowance.
Intended lower inlet penetration and mounting band/tank contact are excluded.
Local evidence: build/runtime-trial-1.22.1/erie-validation/native-clearance.json,
clearance-preview.png and exhaust-mesh.json; extraction script under
 evidence/steam-pipe-tests/inspect_erie_clearance.py. Native mesh data not shipped.

Validation:66 presentation geometry/ownership checks/5cleanup cycles; production
Release build0warnings0errors;279 protected checks/105physics-retarget compiled
methods unchanged from1.22.0. Offline only; game appearance still pending.
Installed with game closed;42 package files verified, settings/diagnostics retained,
no backups. DLL7DB617848F714D67B88B36B71509E18CC93E290E18390F37C9A2B30420920311.
TestZIP Desktop/Derail Valley Mods/RearrangedS282-B99-1.22.1-Test/
RearrangedS282-B99-1.22.1-Test.zip
SHA2566BDA141A479A6B194EA97EB40A46CB33260264F4B4150FEB2732635011878A2E.
Build/install receipts under build/runtime-trial-1.22.1. Not published.

---
## Erie visuals 1.22.0 installed - 22 Oct 2026

James prioritized tender visual effects; keep current physics/audio and temporary
proportion controls. Added ErieTenderPresentation: rear-left .32 m shaft uses the
original steam_transfer mesh/profile/UV and native steam-pipe shared material.
Measured native S282B geometry (local evidence build/erie-native-geometry.txt):
body x +/-1.56, rear z -8.09, max y3.52; pipe x-.95/z-7.45, y2.25..4.05.
Native tender LOD entries retain their settings/foreign renderers during cleanup.

ArticulatedEffects now adds tender only to particle secondaries (existing audio
path unchanged). Native cylinder-cock reader and water/crack particle readers use
middle-engine ports and mapped tender cylinder positions/orientation. Separate
native SteamSmokeParticlePortReader drives white SteamSafetyRelease/SteamExhaust
particles at pipe mouth from middle engine chuff/pressure. Empty ember parent;
normal-zero broken-boiler state also used for native fire gate to prevent idle
coal smoke without adding or changing simulation ports. No tender pulses sent
to loco chimney. Pressure remains native; tender exhaust mass flow still excluded
from locomotive blast as before. Water drips are conditional, not decorative.

Attach/detach resets native particle readers; tender disable/delete callbacks
remove event subscriptions before leaves vanish. Re-enable is detected by existing
half-second effect refresh. Fixed destroyed-tender wrapper vs real-null transition.
Owned mesh/LOD cleanup idempotent; no per-frame geometry generation.

Validation: Release build zero warnings/errors; 56 actual presentation geometry/
ownership checks across five cycles using existing managed fixture and original
mesh; 9014 existing audio discovery checks; 152 compiled articulation integration;
279 protected integration checks confirm105 compiled physics/retarget methods
unchanged from1.21.2. Unity native Init/rendering/particle behaviour not executed.
Live placement, plume strength, cylinder cocks/drips, near/far, uncouple/reconnect,
save/reload still need James. Slip sparks/brake heat and grip/sanding deferred.
Tender tractive/curve report now has exhaustOutlet and visualEffects readiness.

Installed while game closed;42 package files hash verified,40 non-package files
preserved; no backups. DLL SHA256:
C7AB065425BEC4E7491CC44B127370D34D79A7DF18343715FBCB7DF1876C9B66
Test ZIP Desktop/Derail Valley Mods/RearrangedS282-B99-1.22.0-Test/
RearrangedS282-B99-1.22.0-Test.zip SHA256:
C27FA48A18F2990C9941BC5D9D55A41EE10D9890196B637CA17F46C2A0E66EF8
Receipts/manifests build/runtime-trial-1.22.0. Previous Nexus-ready1.21.2 Beta
archive remains unchanged;1.22 is a test build, not published. No new arrangements.

---
## Nexus-ready 1.21.2 Beta archive prepared - 22 Oct 2026

User requested Nexus-ready ZIP and feature/arrangement summary. Created Desktop/
Derail Valley Mods/RearrangedS282-B99-1.21.2-Beta/RearrangedS282-B99-1.21.2-Beta.zip.
SHA256 AA65DB7014E7D060B6ADB49C93C80D7097696A069B47169E5CBFD5779A030ED3.
44files;32runtime/assets/licence/credit files verified byte-identical to testZIP.
DLL matches installed1.21.2 exactly. Info DisplayName changed toB99 Beta only;
version/ID/requirements/loadorder retained. No settings/diagnostics/PDB/source.
Clean release README/manual/status/UMM options/changelog/physics notes replace
historical trial-note stacks. Older FOA_REFINEMENT/PHYSICS_BASELINE reports omitted
from release archive; current FOA_BALANCE retained. Original licence/notices/credits
untouched. Documentation/receipt copies release-copy/1.21.2-Beta.

No new arrangements since1.13.6: still47. New capabilities: temporary rod pitch/
reach tuning, UMM reapply/reset, expanded power/TE diagnostics. Other changes are
pipe polish, rear fifth-driver fix, grip/cylinder/FoA balancing and structuraltest
correction. Missing frontcrank still unconfirmed; independent tenderfeature absent.
Latest balance offline validated only; current liveall47 evidence1.20. Package is
Beta, not newly proven in game. No publishing or installedfile change this turn.

---

## 1.21.2 BALANCE CORRECTION INSTALLED - 22 Oct 2026

User challenged graph showing every calibrated FoA above stock, then explicitly
requested new balancing pass with2-2-2 kept on special measures. Corrected code:
remove stockRatio clamp from CylinderCalibration.Apply, not just change labels.
Original-cylinder reduction-only maximum remains. Existing smooth target changed
base4.2->3.9, driven-axle term .1*(n-4)[-.2,.3] -> .2*(n-4)[-.4,.6], total bounds
3.85-4.55 ->3.3-4.65. Diameter/load/cylinder allowances unchanged. No per-ID tier.
Actual calibrated outcomes8locomotive layouts below stock,36above. Stock3.668
unchanged.4-4-0 actual3.427/108.8kN;4-6-0 3.657/160.9kN;2-12-2 4.297/206.7kN.
2-2-2 dimensions, non-colliding prototype and calibration bypass untouched;
exclude it from balance success/usability, not the sole slippery example.

Existing native tests4142checks/132layoutmasscases/1400nativeTicks pass, now
including assertions that calibrated results exist on BOTH sides of stock.
Compiled279checks confirm105protectedmethodsunchanged; physics wiring11pass;
production build0warnings/errors. No boiler/flow/adhesion/sand/brake/curve/wheel/
geometry changes. Scope remains small calibration correction, no valve-gear fix
or independent tender feature. FOA_BALANCE.md and build/runtime-trial-1.21.2/
foa-comparison.csv/json have all47 plus tender, stock deltas and change flags.

Installed while game closed,42packagefiles verified,14settings/diagnostic files
unchanged, no backup. ActualDLL1.21.2.0. InstalledUTC2026-10-21T23:16:10.160403
(local22Oct). Receipt build/runtime-trial-1.21.2/installation-receipt.json;
package-files.json beside it. DLL:
2E0C783E38BF2DC773C37B1D67AC4A55D5B01D343701EDC51909D18E94D6BEA5
ZIP91558E920F7EEC7C76ED4CF700574FF4BD4D4FE7C4177054DF15702B5B76266B
Desktop/Derail Valley Mods/RearrangedS282-B99-1.21.2-Test. No publish/push/commit.
No live1.21.2 claim; originalcandidate documents inside ZIP are build-time notes.

---

## 1.21.1 INSTALLED at user request - 21 Oct 2026

User explicitly requested installation and changelog since public1.13.6.
Game process absent before copying. Installed exact prepared1.21.1 ZIP, no rebuild
or backup. All41 packaged files hash-verified;14 existing settings/diagnostic files
preserved exactly. Actual installed assembly1.21.1.0. Receipt:
build/runtime-trial-1.21.1/installation-receipt.json and package-files.json.
Installed UTC2026-10-21T22:57:00.235003+00:00.
DLL2BA2572DAF4687C9A78D8FB874424712D06E7E3F5D2DC04B156E234CAAEC3573
ZIP8FE309719D7FCB64CA0857CBF79EB581B11085698F4150D7595921DD2059F17A
ZIP Desktop/Derail Valley Mods/RearrangedS282-B99-1.21.1-Test.
No live1.21.1 claim; current all47/power acceptance is1.20. Original candidate
reports inside immutable ZIP are build-time records, superseded by this receipt.

Prepared laconic unpunctuated changelog:
release-copy/1.21.1-Test/CHANGELOG.txt and beside desktopZIP. Since1.13.6 only:
rod/spacing tuning+reapply, pipes, rear Mallet follower, calculated grip/cylinders,
FoA individuality, tender cylinder sizing and diagnostics/test correction.
Does NOT claim missing front crank fixed, independent powered tenders implemented,
new arrangements since1.13.6 or new chuff support. Those features either remain
pending or were already in1.13.6. No publish/push/release made.

---

## 1.21.1 TARGETED FoA REFINEMENT - BUILT, NOT INSTALLED

Latest request explicitly limits scope to modest machinery-sensitive FoA
variation. Do not pursue unrelated crank/tender-feature/geometry work here.
Universal4.4 replaced with pure bounded rule in existing TractiveEffortModel:
4.2 + .1*(poweredAxles-4) bounded[-.2,.3]
 - .15*(diameter/1.424-1) bounded[-.1,.1]
 + .1*(effectiveAxleLoad/20000-1) bounded[-.05,.05]
 + .025*(cylinders-2) bounded[0,.1], result bounded[3.85,4.55].
These are explicit modest design allowances, not historical measurements or
performance tiers. No per-arrangement bonus/ID table. Multiple cylinders retain
shared phase/slip, with no assumed smoothing advantage. Ceiling only; naturally
weaker original engines stay weak. Reduction-only original dimensions retained.
Stock bypass completely unchanged. 124t shares and every boiler/flow/geometry/
curving/adhesion/sand/brake system unchanged. Erie tender uses same rule with its
own four driven axles/two cylinders/40t adhesive mass; clamp untouched.

4-4-0 actual FoA4.40->3.927, nominal84.7->94.9kN(+12%). 2-12-2 FoA4.397,
201.8->202.0kN(+.1%). Mogul+8.4%,4-14-4-2.3%,larger Mallet/Erie bodies-3.3%.
Tender4.4->4.194,89.2->93.6kN(+4.9%). Actual calibrated FoA range3.927-5.502;
upper actual values are unboosted original capacity, not forced targets.
Only4-4-0/4-4-2/4-4-4/2-4-0 exceed10% change; flagged. No conventional layout
below40% stock nominal TE in simple usability screen; NOT tonnage guarantee.
Prototype and unpowered novelty remain explicitly excluded from usability claims.

FOA_REFINEMENT.md has concise all47 plus tender before/after table, formulas,
flags and limitations. CSV/JSON under build/runtime-trial-1.21.1. Prior1.21.0
validation/table preserved as comparison input. No new extensive tooling/graphs.
Existing native fixture reused:4140checks/132layoutmasscases/1400nativeTicks pass;
build0warnings/errors; compiled279checks/105protectedmethodsunchanged vs1.21.0;
physics wiring11pass. Stock/resource independence/restore/isolation remain tested.
DLL2BA2572DAF4687C9A78D8FB874424712D06E7E3F5D2DC04B156E234CAAEC3573
No installation, no publishing, no backups. Installed1.20 remains untouched.

---

## Public 1.13.6 reports and options documentation - 21 Oct 2026

Latest user wants missing front duplex valve-gear crank investigated, asks whether
UMM settings explain it, will obtain screenshot, and requests mod-page options
section. No arrangement/screenshot supplied. Do NOT mark the crank fixed without
reproduction. No production changes for these reports yet. 1.21 candidate remains
built but uninstalled, 1.20 installed.

Settings are confirmed from compiled 1.13.6 metadata, not merely current labels.
Rigid x-4-x and x-6-x visibility defaults off; polished Pacific/Hudson override
on; x-8/10/12 on; high-speed option off. High-speed label says2-8-2 but affects all
three high-speed2-8-x layouts. Prairie uses polishing switch. These are appearance
settings, not power toggles. Articulated methods do not read these family flags;
ResetToFourCoupled explicitly shows native gear, Franklin config enables its
return-crank base. This does not prove correct visual placement/rendering. Shared
ConfigureEngineDrive, ApplyArticulatedGeometry, ConfigureLongEngine and reset
compiled identical between1.13.6 and1.21; cannot claim later builds fixed report.

Prepared release-copy/1.13.6-Beta/UMM_OPTIONS_FOR_NEXUS.md for page. Distinguishes
public controls from later private tuning/reapply buttons. No page publication,
archive replacement, install or code workaround. Need reporter layout/side/near-
far/switch history and screenshot before specific missing-crank cause/fix.

Second report is feature request, not defect: independent powered tender with
2-6-6-0 host is feasible using third existing engine. Current gating/geometry is
Erie-only. Requires host-independent tender mesh construction/activation, saved
choice, calibration and cleanup; three-engine locomotive triplexes have no spare
engine. Not implemented; no new option promised as already available. TODO entries
BUG-CRANK and FEATURE-TENDER record scope.

---

## 1.21.0 CALCULATED PHYSICS CANDIDATE - NOT INSTALLED

James requested a stronger deterministic/historical-informed physics pass now,
without requiring further game tests first, followed by TE metric comparison.
Implemented and built 1.21.0; installed mod remains 1.20.0. No backups/publish/push.
No agents requested for this physics turn; none spawned.

Current adhesion weights reviewed and retained as explicit effective-load
assumptions (not reconstructed historical axle weights). Selection now evaluates
shares at fixed 124 t working design mass, so water at selection cannot alter
rated shares/cylinder dimensions. Native actual mass, slip/weather/sanding remain.
New reduction-only cylinder ceiling: nominal TE at .85 of14bar gauge pressure,
minimum nominal factor of adhesion4.4. Convert to actual B99 reference mean force
at15bar absolute/.75cutoff/300C (~1.133 nominal-to-mean ratio), giving dry pull/grip
reference ceiling~1.073 rather than old stock1.287. Stock unchanged. Original
cylinder capacities are upper bounds; no boost, no forced speed cap, no flow/
chest/boiler/mass/geometry changes. Exact instance restore retained.
Erie tender cylinders calibrated independently at50t/.8 driven share; nominal TE
150.9 ->89.2kN. Existing tender force clamp remains. It ALREADY reads TotalMass;
prior wording implying resource mass was wholly absent was too broad. Need future
rail/sand consistency and mass-refresh checks, not a duplicate mass system.

Most ceiling-limited arrangements reduce nominal cylinder TE16.6%; nine nonstock
arrangements change less than5%. These are cylinder nominal figures, not a claim
usable drawbar force drops the same amount. One boiler means extra cylinders do
not create extra sustained power. Historical-style FA4.4 is a stated design
choice, not unique truth derived from Whyte notation. Short layouts on124t body
still use virtual adhesive weight; cannot claim realistic physical spring loads.

Evidence: PHYSICS_BASELINE.md includes source citations and explicit assumptions.
Native fixture4140checks,132layout/masscases,1400nativeTicks; independent nominal
formula, resource-independent dimensions, tender calibration, isolation and exact
restore pass. Build0warnings/errors. Protected integration279checks/105methods
unchanged vs1.20; articulated152, pipe19, steamvalidator12, tractive74, physics11.
Source changed only calibration, rated-share selection, diagnostic/structural
reference comparison and report tooling/docs. New legacy stockReferenceRatioCeiling
field aliases designReferencePullGripCeiling; referenceGripN now at ratedmass,
not currentmass. Structural compares measured reference force to rated designgrip.

Comparison generator Tools/PhysicsBaseline.py consumes actual native validation
and1.20 structural input. build/runtime-trial-1.21.0/baseline contains all47 plus
separateErie tender row in CSV/JSON/Markdown and all/selected PNGplots. Giant
prototype excluded from plots. Uses Pillow fallback because matplotlib absent;
workspace-only pip attempt failed DNS, no dependency installed. Plot inspected.
Nominal/mean/drygrip explicitly separated; not speed curves or sustained ratings.

Candidate DLL01556EEBC037201FB45AB7BAA403B977653B9B7C36C7B59583F25F313AAA4135
ZIP on Desktop/Derail Valley Mods/RearrangedS282-B99-1.21.0-Test.
ZIP SHA256 08416BB3C5D74645AD1A6DEE3DEE8BB45DF61A07F6804B5B312B121CDACA0C4F
Package 40 files verified; package-verification.json beside build receipt. Build receipt
beside ZIP and build/runtime-trial-1.21.0. NOT installed. Next install when requested;
no need another power-test round to generate the calculated baseline. Later normal
smoke/balance verification remains distinct from deterministic calculation.

---

## 1.20.0 LIVE REVIEW - 21 Oct 2026, after power tests

Latest structural report: actual 1.20.0.0, L-022/control L-063, all 47 PASS.
Oilcup counts/calibration consistent; pipe maximum gap .0354 mm. Rear Mallet
followers bound on both sides with zero structural rotation gap. Five new power
files contain 9,698 rows, actual 1.20; powered stock/Prairie/Mallet/4-14-4/Erie.
No simulation faults or wheel/crank RPM discrepancy. Both Mallet engines and all
three Erie engines contribute, Erie tender classified separately and applies up
to its 96 kN clamp. Background derailed L-050 is not tested Erie L-023. Sanding
explains increased native grip; do not rebalance using instantaneous peaks.
Captures are 66-92 seconds, powered spans 36-60 seconds, not sustained-load ratings.
No powered 2-4-0 capture found. No S282 error entries or rolling-audio exception
flood in current log; S060 saved selection/AI Traffic/scene errors separate.

James accepts visible wheels/layouts, rods/reversers, oilcups and almost-perfect
pipes. Record visual acceptance without claiming explicit LOD/refill/pool/save
coverage. TODO updated. Full review and machine summaries:
build/runtime-review-1.20.0/REVIEW.md, power-summary.json, powered-detail.json.
Next substantive work: Erie presentation/resource/grip consistency; bake accepted
positions/remove granular tuning; sustained loaded/high-speed balance and targeted
lifecycle checks. Curve derail risk and giant prototype remain deferred.
No runtime code/install changed during review. Existing 1.20 remains installed.

---

## 1.20.0 INSTALLED - pipe polish and structural test correction, 21 Oct 2026

Request: review short 4-14-4 power/logs; smooth pipes, compact two-cylinder routes,
minimum width, internal Erie tender LP supply. Accepted wheels/layouts retained.
Three agents used as explicitly requested. No publishing, push, commit or backups.

Install: game absent at install guard. All 39 packaged files match installed;
six existing settings/diagnostic files unchanged. Actual assembly 1.20.0.0.
Receipt: build/runtime-trial-1.20.0/installation-receipt.json; package-files.json.
DLL F2C3F7633ADEFED810F72EE6BED1DA45DD5BF9FC47A7565D39A3052DBB78040D
ZIP EF11D30CE8B37D7CE4D47304F4A22B49423877B1303025657DC60A677D4DF2CB
ZIP: Desktop/Derail Valley Mods/RearrangedS282-B99-1.20.0-Test.
Installed UTC 2026-10-21T20:09:25.3215317Z. Live 1.20 NOT yet tested.

Pipe cause: original transfer shaft had four rings. Bending its long triangles
produced angular wedges; extra sweep samples alone cannot fix that. New 193-ring
shaft retains original 13-sided profile, source seam/UV island/collars. Radius-aware
bend rejection prevents inner folds. Compact rigid routes replace long-header
fallback. Original inclined boiler fittings retained exactly, lower neck clipped
and capped with measured joint. Safe curve or plain sleeve in cramped space.
Articulated feed retains same fitting. Last manifold faces forward; header ends
at its inlet, front bore capped. Width >= widest side manifold, floor .8 native
(shaft 162.56 mm, transfer flange 223.52 mm). Erie exterior routing locomotive-only;
tender LP internal. Native articulation/LOD retained. Owned meshes released,
original sources/LOD arrays restored. Zero new colliders. No accepted wheel,
layout, cylinder position or physics changes. Original MIT meshes/materials reused.

Diagnostics: actual latest session 1.18.0.0, although disk had 1.19 installed.
Reason unconfirmed. UMM now shows actual RUNNING version; restart and confirm 1.20.
Latest structural all 47 stopped at false pipe-error predicate: Newtonsoft typed
string null has Type.String although it serializes null. Fixed actual value test
and explicit null emission. Real errors, counts/colliders/nonfinite/negative/>3 mm
still rejected. Existing socket counts/gaps consistent; stock restore matched.
Later checks did NOT run; do not claim all-47 or PHYS acceptance. Regression with
actual Newtonsoft: 12 checks pass.

Power: power-20261021-190721-749.jsonl, 239 samples/31.305 s, L-074 4-14-4 on 1.18.
Powered 82 samples, 3.08-14.49 s, 46.84-63.16 km/h, peak 101.609 kN. Wheel/crank RPM
agree, slip 0, no steam simulation fault, nonzero consumption and water mass decrease.
Derail 20.70 s at 64.93 km/h; later 84.29 km/h excluded. Useful brief RPM/consumption
evidence, NOT sustained rating or 1.19 calibration validation.
Separate unresolved fault: 17,703 rolling-audio IndexOutOfRange exceptions in
patched CarRollingAudioModule. First after S060/Meyer entry before first S282
structural conversion. Native cache and existing S282 refresh reviewed. Fault car
and index absent; S282 cause not proven. No speculative global patch.
Review: build/steam-pipes-1.20.0/runtime-review.json.

Validation: net48 build 0 warnings/errors. Geometry 1,570,599 checks, 152 safe
sweeps, 20 unsafe bends rejected. Actor 2,208 checks including 54 rigid and 60
articulated family/height/size cases, yaw +/-12, exact fitting, closure, LOD restore
and failure cleanup. Maximum gap .03076 mm. Compiled 279 checks: 105 protected
motion/physics methods unchanged versus 1.19. Articulated 152, pipe wiring 19,
physics wiring 11, rear followers 126 pass. Retained native physics: 3,917 checks,
132 layout/mass cases and 1,400 native ticks pass. Mesh-only preview rendered and
inspected: build/steam-pipes-1.20.0/pipe-preview.png. Not whole-body/texture
clearance or actual Unity lifecycle/articulation timing validation.

Next: restart, confirm Running 1.20, structural all 47 plus restore, near/far pipe
inspection, Mallet/Triplex yaw and Erie coupling; sustained loaded power/slip/steam
captures. Then ledger: bake accepted positions/remove granular UI and remaining
Erie presentation. No hard curve-risk implementation yet. Historical entries below.

---

## 1.19.0 INSTALLED - rear-driver regression + preliminary B/C physics, 21 Oct 2026

USER AUTHORIZATION: Fix 2-10-10-2 rear drivers not spinning, apply preliminary
physics for new structural/power tests, then resume remaining ledger work.
No external publishing/push/release authorized by this request. An older pasted
plan's "every build GitHub prerelease" is document content, not current authority.
No agents requested for this turn; no agents spawned. No backups/rollbacks made.

INSTALL: Game verified closed. Prepared ZIP installed; all39 files hash-verified;
Settings.xml and existing diagnostic JSON left exact. Installation receipt:
build/runtime-trial-1.19.0/installation-receipt.json; package-files.json beside it.
DLL SHA256 2E6FD5F5CA32BFD7C829092F00F75F04C02816DE3B4037F180333F1BA970A7F5
ZIP SHA256 43F9882791CD1C21D65B5ADC13C4E0E9A449E6EEEC71D23E9546200FECB52FDE
ZIP C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.19.0-Test\RearrangedS282-B99-1.19.0-Test.zip
Installed UTC 2026-10-21T18:57:42.736100+00:00
Current stored structural capture is STILL 1.17.0 (all47 passed). Do not claim
1.18 pipes or 1.19 physics have passed a live test yet.

REAR DRIVER BUG: CloneEngineDrive destroyed every MonoBehaviour, including
PoweredWheelRotater (needed by added fifth/sixth wheels beyond native Animator
wheels1-4). Preserve those components, rebind to each clone's own fourth driver,
enable them. Keep stripping native oil/port readers. Native Animator/controller
and native phase binding retained. Confirmed pre-fix missing-followers regression
in managed clone fixture; corrected phases pass. It explains the frozen added
rear fifth wheel; reporter's wider wording is not proof every rear wheel froze.
Live native Animator acceptance pending. Structural rearDriverFollowers checks
both rear fifth-wheel bindings and quaternion gaps on id46; live power captures
also include this report.

PRELIMINARY PHYSICS DECISIONS: Reduction-only DV-feel first pass, not historical
bore design, speed cap or final balancing. Stock S282 exact; 4-0-4 remains zero
traction; giant2-2-2 stays a prototype. No actual mass/CoM/brake/coupler change.
B: Existing native friction conversion receives family-driven share target:
no trailing .85 short/.88 larger, 4-6-0 .75; one trailing axle .73; two .63;
0-x-0 1; articulated axle-count share. Short-group caps18/19/20t and larger32t
absolute override targets. Use TotalMass, not CarMass, at selection. Selected
fraction follows native resource-mass changes afterwards (caps not continuously
recomputed). Physical axle load distribution stays DV-native. Curve driver-load
input matches effective driven-load assumption; stock comparison unchanged.

C: CylinderCalibration owns only per-car native engine snapshots. Common ref
15bar absolute/.75cutoff/300C, target stock pull/grip ratio from native baseline
radius/coefficient/dimensions at same mass. Scale active LOCOMOTIVE engine area
by min(1,target pull/current pull), preserve aux/main capacity ratios and stroke/
count. Main bore updated with cached pistonArea and cylinderVolume (native litres)
using two narrowly scoped FieldInfos for private readonly caches. Main/aux original
bore/area/volume restore exactly before each conversion, stock, failure rollback,
pool and destroy. Shared definitions, native graph/ports, chest state/volume,
throttle limits, event counters, min/max cutoff not rewritten. No universal0.40m
minimum: id46 main~.426m/aux~.297m preserves original ratio. Erie TENDER engine
not included/recalibrated; its previous separate grip/force clamp remains.
No boosting capacity where original pull already below stock reference ratio.
Actual smaller cylinder volume changes consumption natively; sustained economy,
maximum usable speed and actual drawbar performance require loaded captures.

NATIVE ADHESION FINDING: Installed B99 AdhesionControllerSystem queries BOTH
Copy_TrainCar_Data and Calculate_Adhesion only for moving, wheel-sliding or
wheelslipping tags. Resting stationary structural live grip can therefore retain
previous arrangement output, not just numerical mismatch. TractiveDiagnostics
adds adhesionEcsEligible using actual tag presence. Do NOT force native tags,
step physics manually or synthesize observed grip to hide stale samples.

TEST CHANGES: Stage2 converted snapshot permits only owned bore changes, still
checks stroke/count/cutoff/shared type/base mass, per-car cached consistency,
stock-reference force ceiling, second-car isolation. Snapshot now includes engine
cached area/volume so exact restored comparison catches cache leakage. Separate
physicsCalibration/rearDriverFollowers blocks added to structural; observational
live tractive samples include same metadata. Existing power diagnostic behavior
retained; no native state changes in observer/model.

OFFLINE VALIDATION:
- Production Stage3 net48 build0 warnings/errors.
- Validate.RearDriverFollowers:126 managed checks; actual cloning/follower code;
  pre-fix variant fails with destroyed followers as expected. Not Unity playback.
- Validate.PreliminaryPhysics:3917 checks,132 eligible layout/mass cases at
  111000/124079/135000kg,1400 actual native engine Tick smoke steps; exact cached
  restore, aux ratio, no capacity boost, per-car isolation, cap bounds passed.
- Validate.PreliminaryPhysicsIntegration:11 ownership/wiring checks.
- Validate.CylinderCasingIntegration -AllowPreliminaryPhysics against1.18:
 275 checks,103 EXISTING protected methods unchanged. New pure target-share
 method and original-friction getter allowed explicitly. Kept native methods,
 ArticulatedSimulation and DriveRetarget IL comparisons. Getter appended to
 B99PhysicsState so compiler-generated lambda names remain stable.
- Articulated integration152, steam pipe wiring19, curve model150, tractive
 observer/table74 checks. PowerDiagnostics harness passes (116 including new
 stationary/eligible ECS annotation checks; source capture unchanged).
- Baseline table generated from actual1.17 capture at
 build/runtime-trial-1.17.0/tractive-before-physics.{md,bbcode.txt}.
- Predicted1.19 table (not new live measurements) in native validation.json table.

NEXT: James runs1.19 all-standard structural first, then power/load/slip/endurance
captures and checks id46 rear wheels forward/reverse/slip. Pipes/manifolds from
1.18 still need game appearance/clearance/LOD/Erie tender lifecycle acceptance.
Power comparison: repaired stock vs4-4-0, Prairie,4-14-4, Angus,id46 using same
train/rail/weather/resources; START POWER DIAGNOSTICS, close UMM, stop after.
No infinite steam/unsupported cylinder mods for a usable native comparison.
Once evidence reviewed, next ledger presentation item is ERIE-01 tender exhaust/
cocks/sparks/LOD. Temporary tuning UI removal/baking proportions waits on final
geometry acceptance (American values still pending). Hard curve derailment risk
is a separate future feature; don't fold it into this power-test candidate.
TODO ledger updated. Installed1.19 is test-only; no publication/commit/push.

Previous history follows:

## 1.18.0 INSTALLED and previous 1.17.0 run reviewed - 21 Oct 2026

James explicitly requested installation and review of the previous run.
Verified game closed, installed prepared/hash-checked 1.18 ZIP, verified all39
package files. DLL DC18E4F639DE34F1654B3E36B62C679519E2170F8F62CC342D9DBD43FDCAD224.
Settings.xml and stage2-runtime-checks.json hashes unchanged. No backups made.
Receipt: build/runtime-trial-1.18.0/installation-receipt.json.
1.18 pipe appearance/live structural validation still pending.

Previous diagnostics version1.17.0.0: all47 passed, subjectL-007/controlL-011.
All oilcup counts matched; zero duplicate ports/overlap pairs, maximum provider
and guide gaps both0. Accepted tuning recorded exactly: Mogul .18/.12,
2-4-0 .20/.14, Prairie .22/.12. Tractive CSV error null.
Review: build/runtime-trial-1.17.0/runtime-review-20261021.json.
Player.log confirms all47 passed. Startup AItraffic WorkerRadio registration
error; shutdown CouplerInterfacer, CargoReactionToDamage, Bolt.SceneVariables,
GlobalShopController exceptions and SetActive-during-destroy warnings observed.
No Rearranged structural failure shown; shutdown stack traces do not establish
causation or absolve mod interactions. Manual driving/visual/unload still needed.

Historical candidate notes below (the not-installed statements are superseded):

## 1.18.0 steam-pipe candidate BUILT, NOT INSTALLED � 21 Oct 2026

ACTIVE USER REQUEST: While James runs the installed 1.17 structural test, start
repairing missing/odd steam pipes and manifolds. Installed files deliberately
untouched; game may still be running. Do not describe the current structural
run as testing these new pipes. Do not install until the test is finished and
James wants the new candidate. No backups/rollback copies created.

IMPLEMENTED: WheelRearranger.SteamConnections caches native boiler fittings and
barycentric surface sockets on actual casing triangles, including normalized
meshes. Modified rigids reshape native pipes only between rigid end collars.
Insufficient short-pipe room uses a routed manifold branch. Articulated engine
chests (including Erie tender engine) use the original MIT rear Franklin inlet
manifold and flanged long pipe meshes, with adaptive branches to a side header.
Source manifold is an L, not a tee: do not assume original prefab alone can chain
triplex engines. Native articulation/tender poses remain authoritative. Stable
native lateral axes determine sides; visual updates run at order 30000.

SteamPipeShape pure geometry and SteamPipePresentation per-car visual owner.
No custom joints/physics, and no compound/exhaust steam-routing implementation.
Stock S282, novelty 4-0-4 and giant 2-2-2 retain existing pipe presentation.
Per-car owned pipe meshes only; original authored meshes shared immutable.
Native LOD membership/fades/cull level retained and exact arrays/bounds restored
before casing/retarget cleanup. Owned renderers removed from explosion list.
Late failure hides stale pipes, restores previous source renderer states and
retains an error for diagnostics. Erie attach/detach rebuilds connections.
Structural JSON steamConnections validates counts, gap <=3mm, zero colliders,
and no presentation errors. Full body/gear clearance is NOT established by it.

ASSETS: models/steam_manifold.obj + steam_transfer.obj are original MIT bundle
geometry exports, no native game mesh shipped. Build script verifies their
hashes. Original bundle/credits/licence unchanged. Reproducible source/fixture
check: evidence/steam-pipe-tests/extract_original.py (UnityPy).

VALIDATION:
- net48 Stage3 production build: 0 warnings/errors.
- Validate.SteamPipes.ps1: 102056 actual-source pure geometry checks, 172 sweeps,
  28 native cases plus 4 routed-fallback cases; max endpoint gap 0.0000011m.
- Managed production actor fixture: 153 lifecycle/pose/LOD/ownership checks;
  max gap 0.000031m. Includes tender yaw and failed-source hiding. It uses
  managed scene/mesh stand-ins, not a live Unity player.
- Validate.SteamPipeIntegration.ps1: 19 compiled wiring checks passed.
- Validate.CylinderCasingIntegration.ps1 against installed 1.17: 275 checks,
  103 protected compiled simulation/motion methods unchanged.
- Articulated integration 152 checks; oilcup lifecycle wiring 21 checks passed.
- ZIP39 entries: both authored pipe assets, legal notices retained, no native
  fixture meshes shipped. Installed 1.17 DLL SHA verified unchanged.

REMAINING: actual in-game structural run on 1.18, all layout appearance/clearance,
LOD distance, reapply/stock restore, Erie coupling/uncoupling, tight curves,
multiple loco isolation and save/reload/delete. Side header branch routing is
an intake supply visual, not historical compound plumbing. Do not claim all
screenshots fixed or native rendering verified before James checks it.

Candidate ZIP: C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.18.0-Test\RearrangedS282-B99-1.18.0-Test.zip
DLL SHA256: DC18E4F639DE34F1654B3E36B62C679519E2170F8F62CC342D9DBD43FDCAD224
ZIP SHA256: B37D09B1B02073E59A451E7604D6200796746CF40C1766A81D3A189583DAEB9F
Receipts: build/runtime-trial-1.18.0/build-receipt.json
Evidence: build/steam-pipes-1.18.0/{geometry-validation,physics-validation}

Previous installed baseline follows:

## 1.17.0 requested proportions + PHYS-A BUILT AND INSTALLED, 21 Oct 2026

ACTIVE USER REQUEST: Resume ledger while James tests. Selected PHYS-A measurement
work, independent of geometry acceptance. During that work James supplied preferred
pitch/rearward metres: Mogul 2-6-0 .18/.12, 2-4-0 .20/.14, Prairie 2-6-2 .22/.12.
Asked explicitly about Prairie .22 exceeding existing .20 cap; James confirmed
"I want 0.22 m — extend the range and test it". Treat first two as accepted
preferences, Prairie .22 as requested next in-game check. American still pending.
Granular controls remain TEMPORARY; fixed layout definitions/remove tuning UI
still required after positions accepted. Steam pipes follow AFTER positions,
using original Franklin meshes first. PHYS-B/C decisions remain deferred.

GEOMETRY: Prairie-only pitch maximum .22 m (DriverLayout.ClampExtraPitch now
accepts layout ID; Create and structural check both use it). Other pitch caps
remain .20. Settings defaults updated to the three exact pairs, plus installed
Settings.xml six matching fields; all other XML setting elements verified intact.
No backup created. Existing stored positions .13/.15 were older; explicit user
values .12/.14 are authoritative. American independent controls retained.

PHYS-A IMPLEMENTATION: new pure TractiveEffortModel.cs and observational
TractiveDiagnostics.cs. Existing structural RunAll writes result.measurements
SEPARATE from immutable converted/restored snapshots, plus
stage2-tractive-measurements.csv during progress. Capture exact native TotalMass,
CarMass/CargoMass/ResourcesMass, native resource quantities, boiler pressure/water,
ECS live grip per axle/total, separate controller slip-drop limit, read-back friction,
engine IDs/activation/bore/stroke/cached area/volume/cutoff/pressures/controls/RPM.
Dormant aux engines disclosed but excluded; zero drivers have zero loco pull;
Erie tender engine/reference force/actual demand-limit-applied figures separate.
TenderEngineReport only gains observed radius, no tender traction changes.
Existing live PowerDiagnostics JSONL schema3 also includes tractive and reference
metadata. Original engine exceptions, rate/size/time limits and recording-off
behavior retained. Helper failures stay diagnostic-only, missing/nonfinite=null.
No new hook, port writes, simulation ticks or gameplay calibration.

REFERENCE METHOD: same explicit 15 bar ABS / .75 cutoff / 300 C for every active
engine. Mirror native MeanEffectivePressureRatio including condensation and
cutoff, cached piston area, stroke/cylinders/radius. Not instantaneous starting
pull, delivered power or a steam-supply simulation. Sampled-steam mean is a
magnitude before smoothing/drivetrain health; neutral=zero, cock/crack losses
included. Dry reference grip=read-back coefficient*captured TotalMass/axles*9.81
*powered. Native live grip differs with rail/sand and may be stale while stopped.
Tools/TractiveTable.ps1 outputs Markdown/BBCode from a NEW structural capture.
Stock force index=100*min(reference pull,dry grip)/same stock2-8-2 value.
No fabricated 1000t scaling / 2% grade claims. Invalid rows/missing stock stay n/a;
experimental 2-2-2 flagged, Erie tender not silently summed. Synthetic preview
under build/ is TEST DATA ONLY; no real performance table published.
TRACTIVE_DIAGNOSTICS.txt and Tools script are packaged in the mod folder.

NATIVE EVIDENCE: current installed DV.Simulation.dll/Assembly-CSharp native types
inspected via Cecil/ilspy (SimComponent.id, TrainMassController mass/resource and
weight-per-axle accessors, Boiler/ResourceContainer ports). Existing B99 native
engine and ECS source inspections verify the mean-torque/condensation and grip
formula. Existing PowerDiagnostics/CurveDiagnostics/native adapters were reused;
shared vehicle definitions and sim state remain untouched.

VALIDATION: Release/net48 build 0 warnings/errors. Geometry 83,747 coupling checks
(52 cases, includes Prairie .22), 1,801,664 connecting checks (30 cases, includes
all three requested pairs, 2,880 quartered native poses). Native main/crosshead
error <.365mm; no added LOD escape vs native reference. New/retained capture suite
114 checks incl faults, no-write samples, dormant/tender separation, missing ECS,
CSV quoting/culture. Table/compiled observer/wiring/default checks65. Existing
compiled integration275 confirms103 unchanged protected methods vs1.16 (native
steam/traction/articulated simulation/DriveRetarget); articulated152; oil lifecycle21.
All use managed or compiled fixtures: live visuals, ECS timing, structural capture
and loaded pull remain with James. Latest confirmed all47 live structural pass
remains1.14, not this candidate. No claims of live1.17 acceptance.

INSTALL: 2026-10-21T16:55:24Z, game checked CLOSED.37 installed package files hash
verified; no backup/rollback copies. Six explicit geometry settings updated;
remaining XML elements verified unchanged. Installed1.17.0.
DLL SHA256:173CA0393BC2BF92330A276294AC99B0736EB50C1A0BD516FC3509A125373965
ZIP SHA256:5A0EEB3BD47E7513A602F97F7620A6B3AF12C60785F60DA2156FA422EC029542
Desktop ZIP:Derail Valley Mods/RearrangedS282-B99-1.17.0-Test/
RearrangedS282-B99-1.17.0-Test.zip
Receipts:build/runtime-trial-1.17.0/{build-receipt,installation-receipt,package-files}.json
Tests:build/physics-a-1.17.0/{connecting-validation,pitch-validation,capture-validation,
table-validation,physics-validation,articulated-integration.json}.
No commit/push/publication or game/save writes performed.

NEXT: James finishes geometry and American; bake accepted layout dimensions and
remove trial controls for release. When ready run the existing structural test
for real PHYS-A JSON/CSV; use packaged Tools/TractiveTable.ps1 on that new capture.
Then measured current table informs B cap/share choices and C calibration.
Do not invent a report from older captures or begin B/C without those decisions.

## 1.16.0 Prairie / American tuning trial BUILT AND INSTALLED, 21 Oct 2026

REQUEST: Extend the same temporary tuning controls to Prairie Express 2-6-2
(ID44) and American 4-4-0 (ID0), build/install. Granular controls remain temporary:
accepted values must become fixed layout proportions, with trial UI removed for
release. Steam pipes are the NEXT phase AFTER layout positions are accepted:
cover Triplex/Erie, Mallets and long rigid layouts; inspect/reuse original Franklin
style meshes first. No steam-pipe implementation or new physics in this build.

IMPLEMENTATION: shared DriverLayout now supports 34,35,44,0 only. Three-driver
and two-driver topology reuse existing measured rod pin data and presentation
owners. New Prairie/American pitch controls 0..0.20 m extra per gap and rearward
controls 0..0.25 m group displacement default ZERO; Mogul/2-4-0 settings retained.
New settings are independent. Accepted Prairie wheel diameter/cylinder positions
retained. Prairie first applies existing clearance/base group shift WITHOUT
binding its former retarget, then pitch, then ONE precision retarget combining
base cylinder-side offset with rearward adjustment. Valve polish runs afterward
and reads that final CylinderDriveFrame. Original optional default Prairie binder
remains for retained fixture coverage; production explicitly passes false.
American physical axles now follow the same presented-wheel resolver as 2-4-0.
Brakes/springs/sparks, oil ownership, reverse-order LOD and translation cleanup
reuse existing implementation. Structural expectations extended to all four.
No new dependencies, native extracted assets shipped, game/save edits or publish.

VALIDATION: Release/net48 build 0 warnings/errors. Connecting integration:
1,357,928 checks /24 cases /2,304 native poses /6,912 cup samples; all four layouts,
0/.15/.25 m rearward, .15 pitch, rotated/shared LOD variants; independent settings
binding and zero defaults. Actual production Prairie clearance/base preparation
and cylinder frame compiled; optional Prairie fitting list is a stand-in in that
harness, not full in-game static geometry validation. Coupling fixture 76,139
checks /48 cases covers all four layouts at 0/.15/.20 pitch, repeated lifecycle,
initial native phase mismatch, switching, cache disposal and another-car isolation.
No added LOD escape vs native baseline; main/crosshead <0.365 mm, radius <0.319 mm.
275 compiled integration checks /103 unchanged methods vs installed 1.15.0,
including steam/traction/articulated simulation and DriveRetarget. Articulated
metadata 152, oil lifecycle wiring 21. Stand-ins do not prove live renderer,
physics registration, visual clearance or save/pool behavior. James tests those.

INSTALL: game confirmed closed, 21 Oct 2026 14:38:56 UTC (15:38 London).
35 installed files verified against audited ZIP/candidate. Settings preserved
byte-for-byte. No backup or rollback copy created, as requested.
DLL SHA256: 770A445E12467E4328FF53F4A7B3C0DFF8E186BD4CFDFF04C91A0B8A7CD5B1DB
ZIP SHA256: 9F0DFA789C980BD4AAF416E4D644242146B3A41D7EF5CCCB62472235BEBE5BE5
Desktop ZIP: Derail Valley Mods/RearrangedS282-B99-1.16.0-Test/
RearrangedS282-B99-1.16.0-Test.zip
Receipts: build/runtime-trial-1.16.0/{build-receipt,package-audit,installation-receipt}.json
Live 1.16.0 acceptance pending. Latest confirmed full structural47 pass is1.14.0.

USE: highlight/select with radio -> UMM named arrangement pitch/rearward sliders ->
REAPPLY CURRENT ARRANGEMENT; inspect success/refusal/target. Re-select if cleared.
Stop/repair, regulator closed, force/slip settled. Report layout + BOTH values
and preferably side-on screenshot; can read saved Settings.xml after tuning.
Test whole rotations/reverse/slip, both sides/LODs, oil cups, brakes, switching,
second-car isolation and save/reload. No new slider applies to Pacific/Hudson etc.

## 1.15.0 main connecting rod trial INSTALLED, 21 Oct 2026

RELEASE INTENT, clarified by James: granular geometry sliders are temporary
development/tuning tools, not intended release features. Goal is realistic fixed
proportions for every arrangement. Record accepted values per named layout,
then bake those values into layout definitions and remove these trial controls
from the release UI. Sharing driver count does not imply sharing geometry:
current precision/pitch controls affect only 2-6-0 and 2-4-0, not Prairie,
Pacific, Hudson, American or other x-4-x/x-6-x layouts. Extend deliberately using
per-layout geometry; do not automatically propagate offsets by wheel count.

James explicitly requested no further full backups and deletion of this project's
backup/rollback copies. Cleanup removed 37 folders (1,520,790,759 bytes), with no
remaining matching backup/rollback paths in this repository. Other projects were
outside this cleanup. Build.RuntimeTrial.ps1 no longer creates install backups.
Historical receipts and handover entries describe backups that have now been deleted.
Do not recreate those copies or run historical backup-making installation scripts.

Installed 1.15.0 DLL SHA256:
C6FB69301FE8527A0961E40AD3AF125B5591D67DE72000E9AFB8FE920BF8C936
Desktop ZIP: Derail Valley Mods/RearrangedS282-B99-1.15.0-Test/
RearrangedS282-B99-1.15.0-Test.zip
Installation receipt: build/runtime-trial-1.15.0/installation-receipt.json
Settings preserved. No game acceptance of 1.15.0 yet; no publication or commit.

Main connecting rod controls are scoped to Mogul 2-6-0 (34) and 2-4-0 (35):
0..0.25 m driver group rearward, default 0.15 m, with fixed cylinders/guides.
Existing coupling-pitch controls remain. Precision native-clock mesh deformation
preserves bearing bosses and stretches shafts through the existing motion cycle;
this is visual retargeting, not a physically rigid new slider-crank simulation.
Native unreadable LOD0 rods use the existing local mesh exporter/OBJ fallback;
no extracted game meshes ship. Shared LOD ownership restores in reverse order.
Retain original native LOD envelope plus translated geometry, exact restore.

UMM now has direct REAPPLY CURRENT ARRANGEMENT for the highlighted/selected S282
and RESET WHEEL-ARRANGER RADIO SELECTION, plus menu-open input guards. Reapply
uses existing safety checks and persists only on success. Original reported radio
cycling failure remains unconfirmed: Player-prev.log had no mod radio/conversion
exceptions. Native hotbar/screenspace-mouse gating is a hypothesis, not a finding.

Validation: Release/net48 build zero warnings/errors; connecting native motion
609,473 assertions; actual radio/Main callbacks 267 checks; rod remesher 452,776;
retained Prairie motion 81,873; 4-14-4 1,452; coupling integration 38,230;
physics integration 216 checks/74 compiled physics methods unchanged;
articulated metadata 152; oil lifecycle 21. Max main/crosshead error 0.365 mm,
radius/hinge 0.319 mm; no added LOD envelope escape vs native baseline.
Latest live structural pass is all 47 on 1.14.0, not 1.15.0.
Manual acceptance: both sides/LODs, full cycles/cutoff/reverse/slip, repeated
slider reapply/reset and arrangement switching, oil cups, pooling/save/reload,
second-car isolation. Other 45 layouts retain prior geometry/retarget behavior.

## 1.14.0 coupling-rod pitch trial BUILT AND INSTALLED, 21 Oct 2026

CURRENT REQUEST / DECISION
James wants rod control before the deferred physics ledger: safest, smallest
first step with useful positional freedom, with agents and native checks.
Selected coupling rods first, initially 2-6-0 (34) and 2-4-0 (35). This is not
the main connecting-rod/piston/guide stage. Other 45 layouts retain 1.13.6 geometry;
no new wheel enlargement, cylinder resizing or power rebalance in this trial.
No commit, push, Nexus/GitHub publication or game/save editing performed.

IMPLEMENTATION
- New RodRemesher.cs changes Z only. Rigid 0.14 m axial boss windows preserve
  bearings/joints; interpolate between window edges to avoid discontinuities.
  Owned cloned meshes preserve index/submesh/UV/material data; shaft texture
  density stretches with shaft length. Never mutate MeshFinder shared sources.
- New DriverLayout.cs and WheelRearranger.DriverLayouts.cs support only 34/35.
  UMM Coupled driver spacing trial: mogulExtraCoupledPitchMetres and
  twoFortyExtraCoupledPitchMetres default 0.15 m, clamp 0..0.20 m, 0.01 m steps.
  Reapply after changing. Main driver3 stays fixed; driver2 moves forward and
  Mogul driver4 rearward. Each adjacent gap gains the chosen WORLD pitch.
- Native clips bind wheel position/scale. Keep original transforms/components
  alive and clear only their mesh filters (both LODs). Renderer-only siblings
  use existing PoweredWheelRotater.LateUpdate, copying completed native rotation.
  Native main connecting rod, return crank and oil-provider hierarchy untouched.
- Two/three-axle short meshes use independently measured bore centres, with
  separate front/rear segment mapping to correct original rounded seating.
  Original short transforms retained. Cache at most three owned mesh slots;
  phase-related projection tolerance 1 micrometre, with explicit phase tests.
- Real native wheel meshes at both LODs, correct flanged coarse mesh from native
  wheel1, correct short rods shared across both native LOD levels through far
  cull. Restore exact prior LOD arrays/order/fades/reference point/size.
- Brake shoes/calipers, detail springs and sparks follow matching drivers.
  LMS has no separate coarse suspension splits; do not claim coarse spring
  remeshing. Inactive detail springs hidden; preserve authored height/size.
- Physical powered axles, big-end oil planning and driver-group/curve diagnostics
  resolve presentation centres. Curve cache invalidates on apply/suspend; existing
  curve calculations consequently see the new wheelbase. No new steam/traction
  equations, radius, mass, cylinder bore/stroke or independent slip changes.
- Cache after SetupDrivers, apply after legacy geometry before axle alignment;
  suspend before stock/prepared snapshots and dispose on deletion. Scope errors
  restore stock without blocking unrelated layouts. Structural JSON records
  driverPitchPresentations and extraCoupledPitchM and verifies expected values.

NATIVE AUDIT / IMPORTANT CORRECTIONS TO THE STARTING PROPOSAL
- Coupling rod is not perfectly translation-only: authored rock up to 0.034491
  degrees remains. Native wheel position/scale streams are bit-identical constants
  across low/medium/high, but the main-rod CHILD translation is slightly animated.
- A late audit caught live main-pin capture causing left/right cache rejection
  when first converted at differing phases. Reproduced old failure in the fixture
  BEFORE installation. Final code reads the UNANIMATED carLivery.prefab main pin
  using the same native prefab API already used by ArticulatedEffects. Do not
  revert to sampling live main.localPosition or rounded legacy -1.55 setters.
- Actual prefab L/R datums bit-identical except drive-root X reflection; main
  local Z -1.5533394813537598. Live High main Z varies about 0.287 mm; even normal
  quartering exceeds a 1 micrometre mesh-cache tolerance. Fixture now phases the
  live L/R hierarchy BEFORE initial cache and supplies a separate stable prefab.
- Both native drivetrain Animators AlwaysAnimate, so cleared source meshes do
  not visibility-cull the clock. PoweredWheel is data-only: redirecting its visual
  adds no rotation clock. Sharing renderer references across LODs is native B99
  practice (203 of 776 inspected groups), so no duplicate-rod workaround needed.
- Preserve intended legacy wheel-centre basis before Animator resets it: native
  reset rounds Mogul wheel2 to Z6.3/Y0.71 and wheel4 Z3.2/Y0.71; 2-4-0 wheel2 is
  Z6.62/Y0.71. Main3 retains native centre. The fixture mirrors these actual setters.

VALIDATION (OFFLINE, NOT GAME ACCEPTANCE)
- Final Release/net48 Stage3 1.14.0: zero warnings/errors.
- Pure real-topology remesher: 452,776 assertions, 180 cases, 57,600 triangle
  checks, 56,880 boss samples, 34 invalid cases; max added translation error
  1.19e-7 m, no reversed/collapsed triangles. build/rod-remesher-validation.
- Actual owner/descriptor/remesher/rotation copier/Additional consumer with
  managed Unity stand-ins and native clips/wheel/rod data: 38,230 assertions,
  24 layouts/orientations/LOD-owner/pitch combinations, 576 sampled native poses,
  72 repeat cycles, 96 phase reapplications, 152 initial-cache/later phased
  applications, six cross-layout switches, three rollback cases. Includes cache
  cap/disposal, source immutability, matching fittings, physical axle resolution,
  LOD restoration, second-car isolation and missing-prefab scoped failure.
  Receipt build/driver-layout-validation/validation.json. BeforeCanonical.cs and
  reproduced failure retained privately under build; never installed/shipped.
- Actual bearing longitudinal seating max 0.274658 mm. Added boss distortion 0;
  added vertical drift 0.121593 mm, within native rocking/span bound plus float
  precision. Existing combined YZ mismatch remains up to 5.257 mm (old short rods
  5.851 mm): legacy wheel-height rounding/native motion, NOT perfect 3D alignment.
- Retained production Prairie/high-speed motion: 81,873 assertions, 672 native
  poses, 2,016 oil samples. Additional/prototype baseline: 1,934 checks.
- Final compiled casing/native integration 269 checks; 100 physics/retarget
  methods unchanged against 1.13.6. Articulated/native metadata 152 checks;
  oil lifecycle wiring 21. Reports build/coupled-spacing-1.14.0.
- Native reservoir sweep at +0.15 m pitch: Mogul approx 85 mm and 2-4-0 approx
  374 mm minimum sampled gap. At max +0.20 m: approx 50/331 mm. Frame clearance,
  actual Unity culling/upload/scheduling, oil interaction and live lifecycle need
  in-game inspection; conservative native frame data already overlaps internally
  before this change, so no clean-frame claim from that data.

FINAL PACKAGE / INSTALLATION (GAME CLOSED)
- Version 1.14.0, DLL SHA256
  64F20173DB360F3572DEB7CA933EF49BDEE95D83EC7D875457AB00E7E7D0FD8F
- Desktop ZIP C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.14.0-Test\RearrangedS282-B99-1.14.0-Test.zip
- ZIP SHA256 07E675133472EBD1FE11DE96F56DB5CE89869EFEE01F69834BDA08AB55AB2259
- 35 packaged/installed files verified; 27 seed files and all 14 legal/credit
  notices unchanged. Original authored bundle and Franklin OBJ unchanged. All
  production source hashes agree with build receipt. No Settings/logs/saves/native
  fixtures/PDBs in package. Prior exploratory 1.14.0 candidate overwritten before
  any installation; only final canonical-prefab version was installed.
- Full previous 1.13.6 folder backup, all 66 files hash-verified:
  build/runtime-trial-1.14.0/installed-backup-20261021-120444
- Installed B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282
  at 12:04 UTC. Settings byte-identical:
  57D796625848A9F41DBDD4770593EA537D389DB65646C7A59B3FA5A93DE0D7BB
- Build/package/install receipts build/runtime-trial-1.14.0 and beside Desktop ZIP.

NEXT
James tests both layouts at 0/0.15/0.20 m, both sides/near/far, full rotations,
reverse/cutoff/slip/braking, cups, repeated switching/stock/other layouts, second
car, save/reload, pooling/deletion and explosion/repair. UMM RUN STRUCTURAL TEST
requires TWO stationary S282s BOTH set to STOCK 2-8-2. Latest stored all-47 game
structural pass is 1.13.5, not evidence of 1.14.0 game acceptance. Full checklist
installed and beside ZIP. Main connecting rods, piston/guides and wider rollout
remain later geometry stages; physics ledger deferred.

---

## 1.13.6 Beta changelog corrected since 1.9.2

Updated the public changelog and Nexus copy to cover changes since 1.9.2, including the shipped duplex/triplex stale-part cleanup ordering fix recorded in 1.11.1. Verified that installed and packaged DLLs contain early DriveRetarget.Unbind before LOD restoration and the triplex suspension path; no claim of a dedicated in-game back-and-forth visual test. Documentation-only ZIP update; all other 35 entries unchanged and checked against the prior manifest. Updated both Desktop and repo ZIPs, manifests and checksums. New ZIP SHA256 2864600D6EB876024CBFAC8892BF58735EFECABD8653178B141859766E7E240E; runtime DLL unchanged.

---

## 1.13.6 Beta NEXUS RELEASE PACKAGE PREPARED, 21 Oct 2026

James requested a Nexus-ready archive and release details. Prepared from the
verified 1.13.6 trial ZIP, WITHOUT rebuilding or changing the installed runtime.
No Nexus upload, GitHub release, commit or remote push was performed.

PUBLIC DELIVERABLES
- Desktop ZIP: C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.6-Beta\RearrangedS282-B99-1.13.6-Beta.zip
- ZIP SHA256 698327D08B4023B2868C2346A1A10BA57AB56B03A6B5C7D03792D56B8D1F50EB
- Runtime DLL matches installed/test version exactly:
  87752D9DE63E4567F601ED6D4DAB713F91E49F089C95BFDA9DE5DB4EA0C575EF
- Paste-ready NEXUS_RELEASE_COPY.txt beside ZIP includes file title/version,
  description, declared requirements, current-version laconic changelog,
  separate recent-series highlights and requested styled credits.
- CHECKSUMS.txt, TEST_STATUS.txt and release-manifest.json also beside ZIP.
- Identical ZIP and receipts in repo release/1.13.6-Beta; editable public prose
  in release-copy/1.13.6-Beta. Both destinations were created fresh.

PACKAGE AUDIT
- 36 files under canonical RearrangedS282/ folder. Info.json retains ID/version,
  entry point and dependencies; public DisplayName is Rearranged S282 - B99.
- Runtime DLL, exporter binaries/config, original bundle, Franklin OBJ and all
  original licence/dependency notices byte-identical (29 protected files checked).
- CREDITS updated from earlier 1.9.2 release text: original author/source/MIT
  attribution retained, JimTaplin, Claude/Codex, optional integrations and other
  bundled contributors credited. Original LICENSE is untouched.
- Replaced trial/history README and checklist with concise public instructions;
  removed ARTICULATED_TEST_STATUS/RUNTIME_TRIAL_TESTING history files from this
  PUBLIC archive only. Added README.txt, CHANGELOG.txt and TEST_STATUS.txt.
- ZIP integrity/path/hash audit passes. No Settings.xml, save/log/diagnostic data,
  native geometry fixtures, development caches or PDBs included.
- Installed mod files are unchanged by packaging; display-name/docs changes apply
  only to the release ZIP. No extra installation requested or necessary.

UPDATED RUNTIME EVIDENCE (supersedes prior stale latest-report notes)
The game's current structural report is version 1.13.5.0, all 47 arrangements
passed, subject L-006/control L-047, last write 21 Oct 2026 11:13 UTC. Snapshot
saved privately to build/release-validation-1.13.6/structural-1.13.5-passed.json,
with checksum audit. Do not ship that game diagnostic snapshot publicly.
This advances the previously observed 1.13.3 baseline. It does NOT establish
1.13.6's final 0.70 m Prairie rearward placement as tested in game. Public notes
state prior 47-layout structural pass and latest offline validation separately.

RELEASE DETAILS / LIMITS
File title Rearranged S282 B99 - 1.13.6 Beta, version 1.13.6, author JimTaplin.
Requirements from Info/native installed evidence: Windows, DV B99, UMM >=0.27.3,
Locomotive Mesh Splitter (1.1.9 tested, Nexus mod 867). Optional Model Tweaks /
Car Changer integration is not a required dependency. Realistic Firing remains
unsupported for this beta, without claiming compatibility is impossible forever.
VR/multiplayer unverified. Giant 2-2-2 and Erie tender remain experimental;
unfinished Erie effects/slip/LOD work is disclosed. No new power/grip rebalance.
Next: James reviews/publishes ZIP as desired; inspect any new testing feedback.

---

## 1.13.6 complete Prairie assembly rearward BUILT AND INSTALLED, 21 Oct 2026

James accepted the smaller Prairie wheels but requested cylinders, running gear
and drivers move back together to improve the overall proportions. Scope is
Prairie only, retaining 1.13.5 wheel size/rod geometry and fixed carrying trucks.

IMPLEMENTATION
- Smallest native solution: PrairieDriverForward 1.50 -> 0.80 m and
  PrairieCylinderForward 0.60 -> -0.10 m. Both change by -0.70 m, translating
  the complete mechanism without changing the relative driver/cylinder span.
  Their difference remains -0.90 m. Existing scale/anchor compensation,
  retarget, casing/fitting mapping, spark placement, native oil bindings and
  physical powered-axle alignment apply the existing geometry at the new pose.
- Cylinders/guides/static calipers/springs/shoes/cups/cock outlets follow the
  mechanism. Branch-pipe boiler sockets remain fixed, existing blend reseats the
  cylinder ends. No change to wheel diameter (~1.576 m), pitch, crank throw,
  simulation radius/RPM, mass, traction or steam settings from 1.13.5.
- High-speed and all other layouts retain 1.13.5 geometry. No physics-ledger work.
- Initial 0.60 m rearward candidate reduced sampled strap gap to 10.4 mm, failing
  the existing >=18 mm geometry criterion. Sweeping positions showed nonmonotonic
  strap clearance. 0.70 m rearward clears it by 29.35 mm, so used that instead;
  James was told why. The 0.60 m candidate was NOT installed.
- Measurement now reads PrairieDriverForward from actual source instead of a
  duplicated hard-coded offset, preventing stale clearance results on retuning.

VALIDATION
- Release/net48 B99 build: zero warnings/errors.
- Actual production motion/casing/oil partial fixture: 81,873 assertions, 672
  native pose scenarios, 2,016 cup samples passed. Expected casing/driver/spark
  placement updated to -0.70 m from 1.13.5; sizes, source geometry/native animation,
  guide mounting and restoration remain checked. Three high-speed cases retained.
- Native mesh swept-envelope check: 707,381 reservoir samples, both reservoir and
  wheel LODs: Prairie minimum 0.0293496 m, high-speed unchanged 0.0217008 m. This
  is native-data sampled geometry, not game rendering/suspension acceptance.
- Compiled casing/native integration: 269 checks passed, 100 prior physics and
  DriveRetarget family methods unchanged against 1.13.5. No further broad test
  rerun needed for the two placement constants; relevant fixture re-executed.
- Audit: 35 packaged files, 27 unchanged seed files, all 14 legal/credit notices
  identical, original authored drivetrain bundle/Franklin OBJ unchanged.
- Game testing remains with James. No game launch, save edits, push or publication.

INSTALLATION, GAME CLOSED
- Version 1.13.6; DLL SHA256 87752D9DE63E4567F601ED6D4DAB713F91E49F089C95BFDA9DE5DB4EA0C575EF
- ZIP C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.6-Test\RearrangedS282-B99-1.13.6-Test.zip
- ZIP SHA256 7AF950602051C2E4AEF74DC62782856A6A10801E26D941604B1BFD5CE3726617
- Full previous 1.13.5 folder backup: build/runtime-trial-1.13.6/installed-backup-20261021-112213
  All 66 original files hash verified; all 35 installed package files verified.
- Settings preserved byte-identical SHA256 57D796625848A9F41DBDD4770593EA537D389DB65646C7A59B3FA5A93DE0D7BB.
- Build/package-audit/installation receipts in build/runtime-trial-1.13.6;
  build/installation receipts also beside ZIP. Work still uncommitted.
- Geometry/motion receipts in build/prairie-rearward-1.13.6.

NEXT: James reapply Prairie; assess overall placement, both sides/LODs, branch-pipe
sockets, cylinder/leading-truck surroundings and rear-driver/trailing-truck gap.
Full revolutions/reverse/cutoff/slip/braking, shoes/sparks, oil-can lids/refill,
external unload/reload, save/reload, structural test and second-car isolation.
Keep wheel size as accepted; do not alter other layouts without request.
Updated active/deferred ledger is TODO.md. Latest existing all-47 runtime report
still belongs to 1.13.3 and cannot validate this version.

---

## 1.13.5 reservoir-clear large drivers BUILT AND INSTALLED, 21 Oct 2026

James requested the previous feasibility/outstanding-work report be written into
an active to-do ledger, then focus ONLY on shrinking high-speed versions and the
new Prairie enough to clear the info-board air reservoir while retaining large
wheel character. TODO.md now contains prioritized current/deferred items and
acceptance criteria, with original upstream TODO preserved as historical notes.
Physics A/B/C are recorded, NOT implemented. No publication or remote push.

INSTALLED, GAME CLOSED
- DLL SHA256 3FEBE4F4FADA33C8A7DE0C6FF55582AD521F45845197B2A5B74EEC71F3F9AC4C
- ZIP C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.5-Test\RearrangedS282-B99-1.13.5-Test.zip
- ZIP SHA256 0067EFBD41F8CE5564A690BC05D37A5D763051D4DFE0AA50002D2EFFFC817B83
- Previous 1.13.4 full backup: build/runtime-trial-1.13.5/installed-backup-20261021-095133
  All 66 files hash verified. All 35 package files verified after install.
- Settings byte-identical SHA256 57D796625848A9F41DBDD4770593EA537D389DB65646C7A59B3FA5A93DE0D7BB.
- Build/package-audit/installation receipts in build/runtime-trial-1.13.5;
  build/installation receipts also beside Desktop ZIP. No game launch/save edits.

MEASUREMENT / IMPLEMENTATION
- Scope exactly IDs 12/13/14 (high-speed 2-8-0/2-8-2/2-8-4) and 44 (Prairie).
  Other layouts retain wheel size/spacing. Pacific/Hudson are not reduced.
- Actual LMS air tank includes mounting straps. Native flange radius exceeds
  tread radius, so sizing from tread alone still clips. Resources wheel meshes
  and installed LMS body OBJ/split selections were used, both native LODs.
- Native tank samples against full rotating wheel envelopes reproduce penetration
  about 0.108 m on high-speed and 0.240 m on the forward-shifted Prairie. These
  are conservative swept-surface geometry distances, not measured game collisions.
- New drive Y/Z scale 1.11 gives sampled minimum gap 0.02170 m on both cases;
  approximately 707,381 reservoir surface samples, 12 mm subdivision, conservative
  1 mm wheel X-profile bins. Native data stays ignored/local, never ships.
- Nominal/sim diameter: high-speed 1.57679 m (old 1.7018, down 7.35%); Prairie
  1.57618 m (old 1.8288, down 13.81%). Still about 11% larger than stock 1.424 m.
  Prairie needs more reduction because its relocated front driver sits directly
  beneath the reservoir. Do not claim a 2-3% reduction solves the measured envelope.
- New LargeDriverClearance partial uses existing native scaling, with front active
  driver as longitudinal anchor. Driver pitch contracts uniformly with mechanism;
  front driver remains at accepted position, carrying trucks/reservoir unchanged.
  No new clock, component, hook, DLL or motion solver. Do not shrink wheels alone:
  that would detach crank pins or leave tyres off the rail.
- Same relative change applied to simulation radius via existing setWheelRadius;
  B99PhysicsState refreshes native RPM/circumference. High-speed physical powered
  axle anchors now align to their actual resized wheel centres via existing helper.
- Static calipers/springs use existing captured native drive-frame mapping. Shoes
  already live under the drive; sparks follow the frame change. Prairie retains
  accepted +1.50 m front-driver position and +0.60 m casing-rear datum: existing
  retarget shift includes the scale/anchor compensation, not a fixed -0.90 m now.
- Existing full cylinder normalization extends to high-speed IDs, so pipes/cocks/
  casing bores seat on the resized native motion while keeping native casting
  length. Full treatment now covers ten IDs 0/1/2/4/5/12/13/14/35/44. All other
  casing treatment retained; broad walk/item shells remain existing approximation.
- Cylinder bore/stroke, steam model, mass and adhesive-weight allocation unchanged.
  Smaller wheels naturally change wheel-rim force and road-speed/RPM relationship;
  this is matching native radius, not the deferred power/grip rebalance.
- 47-choice startup log now uses actual SupportedCount; bundled notes updated.

VALIDATION
- Release/net48 against installed B99: 0 warnings/errors.
- Native swept geometry measurement: PASS, both wheel/reservoir LODs, both cases.
  Source scripts evidence/wheel-clearance-tests, result build/large-driver-clearance-1.13.5/geometry.json.
- Actual source clearance/Prairie/retarget/casing/oil partial fixture: 81,873
  assertions across 672 native pose scenarios, 2,016 cup samples. Selected ID scope,
  matched radius, front anchor/casing datum, immutable animated transforms,
  source geometry, native casing length, guide seating and restoration pass.
- Whole-casing fixture expanded to ten selected IDs: 244,459 checks / 960 native
  poses passed. Pacific/Hudson logic unchanged. No new casing shape function.
- Additional-arrangement native-anchor fixture: 1,934 checks passed, including
  all four selected IDs across rotated bogies and untouched unselected axles.
  First run could not compile its old stub enum (missing existing high-speed IDs);
  enum inventory corrected, cases extended, rerun passed. Production build passed
  independently before that fixture correction.
- Compiled casing/native integration: 269 checks, 100 baseline compiled methods
  unchanged across physics and DriveRetarget families compared with 1.13.4.
- Compiled articulated integration: 152 passed. Original drivetrain bundle and
  Franklin OBJ unchanged. ZIP audit: 35 files, 27 seed files unchanged, all 14
  legal/credit/notice files unchanged, only 4 expected seed replacements.
- Whole-working-tree diff check still reports a pre-existing extra EOF blank line
  in Stage2RuntimeChecks.cs from 1.13.4; not a functional failure or this fix.
- Managed/native-data fixtures do NOT execute live Unity rendering, suspension,
  actual native oil-can interaction or full game lifecycle. Latest stored all-47
  structural report is still 1.13.3, not evidence of 1.13.5 game acceptance.

NEXT: James reapply all three high-speed variants and Prairie; both sides near/far,
reservoir strap/flange clearance, full revolutions/reverse/cutoffs/slip, shoe and
spark placement, pipe/cock seating and cups. Switch stock/Pacific/Hudson/4144/
articulated to ensure original sizes restore. Run structural test, save/reload,
external unload/reload, explosion/repair and second-car isolation. Read diagnostics
and Player.log after feedback. Deferred physics and other work are in TODO.md;
do not start them until requested.

---

## 1.13.4 Prairie forward spacing + oil-cup mounting/cleanup BUILT AND INSTALLED, 21 Oct 2026

Latest request: cups may rescale, but no extra regular-sized floating cups or
excess count. Previous screenshot showed 5 cups/side on Prairie. Five is valid:
3 crank-pin cups plus native fixed-guide and crosshead cups. Preserve actual
bearing coverage; do not delete legitimate points just to make the count three.
James accepts the 1.13.3 casing reduction; retain it. This build adjusts Prairie
only for spacing, applies cup mounting/lifecycle fixes across layouts.

Installed with game closed, no game launch/save edit/publication/commit/push.
- Version 1.13.4; DLL F728972BDFB53ECB51CEC866972576F5CAAE42C2640448C221A7F0779DC2E139
- ZIP C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.4-Test\RearrangedS282-B99-1.13.4-Test.zip
- ZIP SHA256 000EBC10C1E0B4DE1A72067E4D6BB649A188D80915BAC06CF5106291F31DCE79
- Full previous 1.13.3 folder backup: build/runtime-trial-1.13.4/installed-backup-20261021-090419
  All 66 original files hash verified; all 35 package files verified after copy.
  Settings.xml byte-identical, SHA 57D796625848A9F41DBDD4770593EA537D389DB65646C7A59B3FA5A93DE0D7BB.
- Build, installation and package audit receipts in build/runtime-trial-1.13.4;
  build/installation receipts also beside Desktop ZIP. Working tree remains
  uncommitted with prior sessions' changes. No ownership handoff to another agent.

IMPLEMENTATION / EVIDENCE
- New PrairieSpacing partial: actual native drivetrain group forward 1.50 m;
  cylinder/crosshead/guide side forward 0.60 m via existing DriveRetarget;
  connecting/radius rod span reduced 0.90 m. Driver diameter and pitch, trucks,
  native clocks/curves, traction, steam and mass centre unchanged. Visual/static
  calipers, springs and spark positions follow drivers. Hidden first native
  suspension stays hidden. CylinderDriveFrame exposes the rendered cylinder
  frame to existing casing and Walschaerts helpers; accepted casing vertices
  retain shape, translate +0.60 only. Other arrangements' spacing unchanged.
- Walschaerts static cylinder-side fittings follow cylinder frame; lifting-arm
  supports follow drivers. Dry pipe mesh rebuilt from immutable source per apply
  (reuses owned clone); otherwise repeated layouts would retain prior mapping.
  Prairie maps statics even if polish visibility is disabled.
- New OilCupMounts: caches native provider poses. Fixed guide cups follow actual
  guide mesh frame instead of mismatched scaled drive. Native LMS L/R guide mesh
  naming is physically reversed; reflected articulated guides can swap sides.
  Select nearest actual mesh centre and account for mesh handedness, tested.
- DriveRetarget binds native crosshead/main-rod oil providers to rendered proxy
  children. Same LateUpdate explicitly calls existing native consumer.Sync after
  positioning providers, preventing script-order lag. Unbind restores original
  local provider positions. No second animation system or new per-frame component.
- Native PositionSyncConsumer.Sync only copies position, not scale. Real prefab
  native cup heads share same cap mesh/scale; some OilCup03 bodies have longer
  stems. No blanket stem resizing needed or done. Added cups clone native prefab,
  not an already scaled live assembly. Keep native fittings, lids and refill ports.
- ClearBigEndCups now runs on external unload, pool reset and destruction as well
  as switching. Removes tracked and owned-prefix leftover cups/markers, deinitializes
  readers/feeders, removes owned controller entries and immediately hides before
  deferred destruction. Cancels stale generations. This closes a demonstrated
  missing cleanup path; duplicate/orphan cups in James's screenshot are not proven.
- Rod-free 4-0-4 and giant 2-2-2 clearance prototype hide unsupported six native
  cups, hold unused points full/closed. Other layouts restore visibility. B99's
  Unity version lacks GetComponentInParent(includeInactive): direct ancestor walk
  in B99Oilcups.ConsumerFor restores hidden cups without reactivating early.
- New OilCupDiagnostics captures expected/active counts, unique refill ports,
  overlapping mounts, guide/provider gaps and cap dimensions. Structural runner
  waits up to 120 frames for delayed extra-cup creation before capture; failures
  report count mismatch, >2 mm provider gap or >35 mm guide-bounds gap. Native-six
  stable identity/port checks remain. Global all-layout live results still pending.

VALIDATION (this compiled candidate)
- Release/net48 installed B99 references: 0 warnings, 0 errors.
- Validate.PrairieMotion: 41,833 assertions, 288 native pose scenarios and 864 cup
  samples: real native clip/rod/casing/pipe/guide data, actual production partials
  and retarget with managed Unity stand-ins. Accepted casing shape +0.60 only,
  shortened rod pin endpoints, animated transforms/source meshes unchanged,
  reflected guides, positive native and negative Franklin retarget cup sync,
  provider restoration, source ownership, contact sparks, pipe/cock triangles.
- Surface orientation test initially compared old/new normals; forward pipe bend
  legitimately rotates some >90 degrees. Replaced that invalid inversion proxy
  with positive finite-difference mapping Jacobians and triangle normals compared
  to transported local tangent normals; passed. No pipe distortion fix needed.
- Prior whole-casing fixture 195,601 checks/672 native poses passed.
- Pacific/Hudson fixture 29,973/96 poses passed; Fourteen spacing 1,452/96 passed;
  original FourteenCoupled source unchanged E4E28C87FD719B0A4B478E21A088CE26C992B04B6274B637D6DEDC7767D7BD88.
- Compiled casing/integration 262 checks and 95 prior compiled methods unchanged
  across ConventionalPhysics/B99PhysicsState/ArticulatedSimulation/DriveRetarget.
  Deliberate retarget exceptions ctor/LateUpdate/Restore add cup state, sync and
  cleanup. Existing retarget mesh, role selection and animation math unchanged.
  Added record/field declared at end to preserve baseline compiler closure names.
- Compiled articulated integration 152 passed. New OilCupLifecycle compiled wiring
  inspection 21 passed. BigEndOilingPlan allocation/save fitting 18 passed.
- ZIP: 35 files, 27 seed files identical, all 14 legal/credit files identical;
  only expected 4 seed changes (Info, DLL and two checklists). Authored bundle and
  Franklin OBJ unchanged; every production source hash matches build receipt.
- Tests do NOT execute live Unity controller dispatch, oil-can refilling, pool
  unload, actual rendering, powered running or complete all-layout game tests.
  Do not claim all floating cup issues are proven absent until James tests.

NEXT: James reapply Prairie; full rotations both directions/cutoffs, inspect
front truck and wheel/guide/cylinder clearances, near/far LOD, cocks/particles,
open/fill/close every cup. Switch stock/Prairie/4144/Pacific/articulated/novelty
repeatedly, external unload/reload, save/reload and second-car isolation. Run
UMM RUN STRUCTURAL TEST — two stationary S282s, inspect latest JSON and Player.log.
Keep accepted casing proportions; do not extend forward spacing to more layouts
without request or evidence. Updated manual checklist is shipped in test ZIP.

---

## 1.13.3 full casing expansion BUILT AND INSTALLED, 21 Oct 2026

James requested the same normalization for 4-6-2/4-6-4 and rigid x-4-x while
retaining motion/physics, then explicitly confirmed installation when done.
Installed from the audited 1.13.3 ZIP with the game closed. No game launch, save
edit, commit, push or publication. Work remains uncommitted on b99-port.

Full treatment now covers exactly seven IDs: 0/1/2 (4-4-0/4-4-2/4-4-4), 4/5
(4-6-2/4-6-4), 35 (2-4-0) and 44 (2-6-2). Articulated multi-engine arrangements
are outside this expansion; other layouts keep their prior casing treatment.
All 47 arrangement IDs and the 4-14-4 spacing change are retained.

Native-first comparison confirmed Show4Drivers uses scale 1.42 / Z offset
-3.935, but only translates its static cylinders up 0.30. Show6Drivers uses
1.2879 / -2.1; polished supports map the casting with the drive. Four-coupled
casings were already native-sized, but the valve bore did not follow the enlarged
valve spindle axis. They must not simply receive another inverse-scale shrink.
The full casing path now reads the CURRENT NATIVE DRIVE frame and maps only
the static mesh vertices into it, independent of the old static-casting frame.
This places both existing animated bore axes correctly. Full selected layouts
also work with polished Pacific/Hudson gear disabled. No animation transforms,
clips, wheel size/spacing, crank motion, RPM, power or steam calculations changed.
Existing valve-gear visibility choices and static guide poses are retained.

Reuses the 1.13.2 NormalizePrairie helper (historical name, now shared), per-car
mesh ownership and fitting/outlet restoration. No new component, hook, DLL or
motion framework. Native width and length retained; overall height includes the
extra distance between the existing bores: about 1.60 m on six-coupled and 1.68 m
on four-coupled, native 1.42 m. Four-coupled casings thus gain a taller inter-bore
web rather than shrinking below their previously native barrel size. This was
explained to James. Do not claim exact stock overall dimensions. Dry pipes,
cocks/plumbing and 12 native particle systems follow each casing; boiler pipe
ends, emitter sizes/directions, source meshes and broad collision shells retained.

VALIDATION:
- Release/net48 against installed B99: 0 warnings, 0 errors.
- Shape fixture: 690,269 repetitive numerical assertions across 96 native/
  Franklin mesh cases, adding full-casing scale 1.42. No sampled non-positive
  Jacobian or tested collapsed/reversed casting triangles.
- Actual casing/Walschaerts partial fixture: 195,601 checks and 672 native
  High/Med/Low cutoff/side poses across all seven arrangements, both LODs,
  actual cocks and dry-pipe triangles, 12 actual native particle systems,
  stock/setting bypass, polished option off, repeated restore/disposal, rotated/
  scaled car, source immutability and second-car isolation. All passed.
- Actual dry-pipe/cock triangles additionally tested for collapse and >90-degree
  normal changes, including the 1.42 four-coupled bend. No failures.
- Compiled casing integration: 265 checks passed; 98 physics/motion method
  bodies match compiled 1.13.2. Compiled arrangement integration: 152 checks.
- Existing Pacific/Hudson support fixture: 29,973 checks / 96 native poses pass.
- FourteenCoupled.cs and DriveRetarget.cs hashes still match the previously
  passed 1,452-check / 96-pose spacing fixture. No broader rerun needed.
- Four-coupled actual-mesh preview inspected:
  build/full-casing-shape-1.13.3/four-coupled-preview.png.
- These are managed/native-data fixtures and compilation, NOT game tests.
  In-game guide/boiler clearance, fitting seating, LOD transitions, oil access,
  explosion/repair, driving and save/reload remain James's test. Priority list
  is at the top of packaged RUNTIME_TRIAL_TESTING.txt.
- Three deliberate unused-field CS0649 warnings remain in managed tender/
  Franklin stubs; actual mod compile has zero warnings.

PACKAGE / INSTALL:
ZIP: C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.3-Test\RearrangedS282-B99-1.13.3-Test.zip
ZIP SHA256 0FE13738D3F7DCEA343CF644CB00CDCB838AE4E898095D8FBEE7494966637453.
DLL SHA256 10DD988D9960D63D72939FBD8F1ED9DFCCFECCEAE58C560612D7DB57F00213A8.
35 installed/package files verified. 27 original seed entries byte-identical,
including all 14 legal/credit/notice files; original bundle and Franklin OBJ
unchanged. All production source hashes match the build receipt.
Full prior 1.13.2 folder backed up and all 66 files verified:
build/runtime-trial-1.13.3/installed-backup-20261021-002757.
Settings preserved byte-for-byte, SHA256
57D796625848A9F41DBDD4770593EA537D389DB65646C7A59B3FA5A93DE0D7BB.
Near-vanilla cylinder option is true. Installed Info.json is 1.13.3 and DLL
matches ZIP. Receipts/audit at build/runtime-trial-1.13.3 and installation receipt
also beside Desktop ZIP. Shape/integration detail at build/full-casing-shape-1.13.3
and build/full-casing-integration-1.13.3. Old diagnostics preserved as history.
New extract_full_fittings.py replays native LMS dry-pipe selections for tests;
native JSON/meshes/references stay local/ignored and are not shipped.

## 1.13.2 Prairie complete-casing trial BUILT AND INSTALLED, 21 Oct 2026

James authorised proper Prairie cylinder normalization with existing motion and
physics intact, plus the already-built 4-14-4 spacing change, and installation of
the combined test. Installed 1.13.2 from the audited local test ZIP while the game
was closed. No game launched, saves edited, commit, push or release performed.
Work remains uncommitted on b99-port, including previous 1.13.0/1.13.1 changes.

CONFIRMED CAUSE / NATIVE COMPARISON: Atlantic/other legacy four-coupled layouts
use Show4Drivers (drive Y/Z scale 1.42) but MoveCylinders only translates their
static casings. Prairie uses Show6Drivers (1.2879) plus the polished native
Walschaerts support map, shared with Pacific/Hudson. That map scales the complete
casings to match moving joints. Thus the oversized casting is geometry-path
dependent, not a Prairie-specific physics failure. The 1.13.0 barrel-only pass
was too limited. Pacific/Hudson can show the same enlarged silhouette but retain
their existing treatment in this specifically requested Prairie fix.

IMPLEMENTATION: CylinderCasingShape.NormalizePrairie resizes the entire casing
length from its rear face, and both barrel/cap regions around the two existing
piston/valve bore axes. A monotone C1 Y map retains the greater separation of
those axes in the inter-bore web; no separately pinned surface patches or local
dents. Native length is restored (about 1.417 m at LOD0). Overall casing height
is about 1.601 m versus native 1.418 m, because retaining the animated axes needs
the taller web. Do not claim the whole casting has exactly stock dimensions.
Both native LODs and both sides are handled. No moving transforms, clips,
crank throw, wheel spacing/diameter, RPM, simulation ports or power code changed
for Prairie. Uses the existing mesh-clone/restore owner, no new component/DLL.

WheelRearranger.CylinderCasings.cs caches the original native cocks/dry-pipe
meshes and the 12 native steam/drip/crack ParticleSystem transforms. Cocks and
their plumbing follow the same map as the casing; dry-pipe cylinder ends follow
while boiler ends remain native with the existing smooth bend approach. Native
fittings are used, not earlier Pacific/Hudson bent meshes. Per-car meshes restore
before retarget/geometry teardown; particle local positions restore in reverse.
Native particle hierarchy and zero shape-origin offsets were verified directly
in installed resources.assets. Emitter orientation/size, ports and controllers
are unchanged. Broad walk/item cylinder collision shells remain at their prior
shape; no rigidbody or vehicle-physics edit. The existing casing option controls
this treatment. James's installed option and polished gear option are true.

Includes 1.13.1's additional 0.25 m rearward 4-14-4 driver shift, existing rod
retarget and crosshead oil-cup alignment. Its geometry source and DriveRetarget
hashes still match the previously passed 1,452-check / 96-pose spacing report.
No new motion framework. Other 46 arrangement IDs/behaviour retained.

VALIDATION:
- Release/net48 compile against installed B99: 0 warnings, 0 errors.
- Shape fixture: 659,721 repetitive numerical checks across 90 actual native/
  Franklin mesh cases (84 previous cases + 6 Prairie/cocks LOD/side cases).
  No tested collapsed/reversed triangles or non-positive sampled Jacobians.
- Actual casing/Walschaerts production partials with managed Unity stand-ins:
  44,043 checks, 96 sampled native cutoff/side poses, both LODs, all 12 actual
  native particle systems, rotated/scaled car, repeated restoration/disposal,
  shared-source immutability, two-car isolation, setting off and stock bypass.
- Existing Pacific/Hudson fixture: 29,973 checks / 96 native poses passed.
- Compiled casing integration: 263 checks; 98 physics/motion methods match
  compiled 1.13.0. Validator now permits only cached particle position writes
  in fitting apply/restore; actual animated transforms checked by the fixture.
- Compiled arrangement integration: 152 checks. Rod timing: 6,720 simulated
  rendered poses match, callback still LateUpdate. No in-game driving performed.
- Full mesh preview inspected: build/prairie-casing-validation/prairie-preview.png.
  Reference vs installed 1.13.0 treatment vs new full casing, not a game render.
- Managed stubs emit three CS0649 warnings for deliberately unused tender/
  Franklin fields; the actual mod build has zero warnings.
- Visual quality/clearance in Unity, pipe seating, oil interactions, native LOD
  transitions, explosion/repair, save/reload and driving remain James's tests.
  Follow the 1.13.2 checklist at the top of RUNTIME_TRIAL_TESTING.txt.

PACKAGE / INSTALL:
ZIP: C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.2-Test\RearrangedS282-B99-1.13.2-Test.zip
ZIP SHA256 2075E67C35DBE998897F22C47A63F7312D2DDAC025F94329E104979A967A268A.
DLL SHA256 9B378AA32B391350B3F5053F32849B367D5E0CEE506EE69702FF64C690D93B89.
35 packaged/installed files hash verified. 27 original seed entries byte-identical
including all 14 legal/credit/notice entries; original bundle/Franklin OBJ hashes
unchanged. All production source hashes match the build receipt.
Full prior 1.13.0 folder backed up and all 66 files verified:
build/runtime-trial-1.13.2/installed-backup-20261021-001602.
Settings.xml preserved byte-for-byte, SHA256
57D796625848A9F41DBDD4770593EA537D389DB65646C7A59B3FA5A93DE0D7BB.
Installed Info.json is 1.13.2, DLL matches the ZIP. Old diagnostics are preserved
and are historical until James runs the new test. Build/install receipts are in
build/runtime-trial-1.13.2 and beside the Desktop ZIP. Detailed numerical reports
are in build/prairie-casing-validation and build/prairie-casing-integration.
Native game geometry, native particle fixtures and decompiled references remain
local/ignored, never runtime/source assets. Extraction scripts/harnesses are kept.

## 1.13.1 4-14-4 spacing test BUILT, NOT INSTALLED OR PUBLISHED, 21 Oct 2026

James authorised moving the 4-14-4 drivers farther back while holding cylinders
and both carrying bogies fixed, retaining physics/animation and building a test.
1.13.0 remains installed (Info.json and DLL hash rechecked). No game launch, save
edit, install, commit, push or release performed. Working tree includes the
uncommitted 1.13.0 casing work as well as this spacing change.

Smallest existing solution: FourteenDriverShift changes from 0.25 to 0.50 m,
an additional 0.25 m rearward. The existing DriveRetarget and native animation
remain unchanged. Cylinder map, carrying-axle coordinates, driver pitch/diameter,
wheel radius and power parameters are retained; existing AlignAdditionalAxle
keeps native physical axle anchors with the moved rendered drivers. Main/radius
rods bridge the new distance using the existing retarget. Added a 4-14-4-only
crosshead oil-cup provider offset because retargeted renderers move independently
of their non-animated Oiling1 child. Prepared geometry restores it on switching.
Native measurements give nominal front/rear tyre gaps of 0.55/0.20 m, previously
0.30/0.45 m. No broader rod framework or new dependency was introduced.

Validation:
- Release/net48 against installed B99 assemblies: 0 warnings, 0 errors.
- Validate.FourteenSpacing.ps1: 1,452 assertions across 96 sampled native
  High/Med/Low cutoff poses, both sides. Actual production layout and unchanged
  DriveRetarget exercised with managed Unity stand-ins and local native fixtures.
  Covers fixed trucks/cylinders, driver shift, gap guard, rendered endpoints,
  cup placement, mirrored/transformed frames, LOD restoration and repeated binds.
  Maximum sampled endpoint difference versus old cylinder-side endpoints:
  0.034 mm; inherited retarget length-scale variation about 0.196%.
- Compiled articulated integration: 152 checks passed.
- Compiled casing integration: 259 checks passed; 98 physics/motion methods
  byte-equivalent to 1.13.0. This does not prove unchanged whole-game physics.
- Rod timing regression: 6,720 simulated rendered poses match source quaternions;
  compiled callback remains LateUpdate. No game/runtime reproduction claimed.
- Package audit: 35 files, 27 seed files byte-identical including all 14 legal,
  credit and notice entries. Original bundle and Franklin asset hashes preserved.
- In-game frame/shoe clearance, rolling appearance, real LOD transitions and
  carrying-truck behaviour on curves remain for James to test. Checklist at the
  top of RUNTIME_TRIAL_TESTING.txt is packaged with the test.

ZIP: C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.1-Test\RearrangedS282-B99-1.13.1-Test.zip
ZIP SHA256 A0B8F94136E9F296AB319974710A566BD21CA2C204CB48DF4626B94D4B84A7D7.
DLL SHA256 415E4D7D056F964CCF4E090337DF5C56712BA1C8922F5D67646CF42877E67C50.
Reports: build/fourteen-spacing-validation/validation.json and
build/runtime-trial-1.13.1 (build receipt, package audit, compiled integration,
casing-integration and rod-timing reports). Native geometry fixtures remain local
and ignored; only extraction code and managed harness sources are intended for Git.

PRAIRIE FEEDBACK, OPEN: James's L-090 screenshot shows the overall cylinder
assembly still oversized. Player.log confirms four casing meshes were reshaped
for 2-6-2 Prairie (e.g. lines 8278/8280 in the inspected log), so it was not
omitted from dispatch. The 1.13.0 pass was too limited to meet the requested
overall near-vanilla appearance: upper chest, rear socket band and longitudinal
length remain at the enlarged drivetrain scale. Numerical safety checks were
not visual acceptance. Acknowledge that limitation; do not claim normalization
succeeded or that 1.13.1 fixes Prairie. Decoupling casing placement/size from
wheel layout and the moving linkage is the relevant next investigation, using
existing retarget facilities first. No further casing rewrite was implemented
in this spacing task. Do not revive blind whole-mesh deformation.

## 1.13.0 test INSTALLED on James's explicit request, 21 Oct 2026

Game process was absent before installation. Installed directly from the audited
local 1.13.0 test ZIP; no rebuild, publication, release or save edits performed.
Verified all 35 installed package files against the extracted ZIP. Installed
Info.json is 1.13.0 and DLL SHA256 is
F650F21A2718F87727F03452AC989CF2265CCB60F81622B6EE9BC2D8ED6ABE5C.
Existing Settings.xml was preserved byte-for-byte, SHA256
C8669F86CE3B2233A11FE9DAFB92ACCB14EFF554CDB9D48EE3839606838DA4BE.
Complete previous 1.12.0 mod folder backed up to
build/runtime-trial-1.13.0/installed-backup-20261020-234042.
Installation receipt: build/runtime-trial-1.13.0/installation-receipt.json, also
copied beside the Desktop test ZIP. Both build-receipt copies now record the
installation. In-game testing remains outstanding. Casing option defaults on;
toggle and reapply the arrangement for comparison. No game launched by Codex.

## 1.13.0 cylinder barrel casing trial (Codex), BUILT LOCALLY, NOT INSTALLED OR PUBLISHED AT BUILD TIME, 21 Oct 2026

James authorised casing work and a test build: roughly vanilla size, adjusted as
needed, retaining existing motion/physics where possible. Baseline was clean
b99-port at 14b1128, with 1.12.0 installed. This work remains uncommitted. No push,
GitHub release, Nexus upload, game launch, installation or save edits performed.
Future remote changes must still target james, never origin. Installation requires
James's explicit go-ahead, game closed, verified released ZIP and existing backup/
Settings preservation workflow.

Native-first decision: simple inverse-scaling of the whole casting cannot retain
both piston and valve axes. Native body-frame Y values are 0.712937 and 1.347092;
the drive scales their separation. Current engine maps scale Y/Z, not X. We keep
all animated transforms, timing, wheels, crank throw and native simulation intact.

IMPLEMENTED: optional per-car mesh treatment of MAIN CYLINDER BARREL HEIGHT/BULK.
This is deliberately not a full vanilla-sized cylinder assembly. Upper valve
chests, casing length, rear socket bands, drain/cock mounts and steam-pipe contact
remain at the previous geometry. Existing native walk/item collision shells also
remain unchanged and may not exactly match the revised outer surface. No new
mesh colliders, rigidbodies, physics patches, ports or animation proxies added.

Initial combined Y/Z correction produced local folds near pinned pipe sockets.
Removing Z correction prevented that but the actual-mesh preview still showed
upper-chest dents. Final correction therefore preserves the whole upper chest
(native Y >= 1.30, blending from 1.02; Franklin bridge >= 1.12, from 0.85), with
conservative 0.85 strength. Small-engine enlargement is capped at 1.35 target
gain and rail clearance 0.08 m, hence at most 29.75% applied barrel enlargement.
Larger main barrels approach native height. Do not claim the upper chests or full
outer bounds are now vanilla-sized, or that this is a complete linkage retarget.

Files: CylinderCasingShape.cs contains deterministic geometry; the
WheelRearranger.CylinderCasings.cs partial captures native mesh frames, handles
native LOD0/LOD1 plus lazily cached rear engines and visible retarget proxies, and
owns/restores temporary meshes. Original meshes/materials stay immutable.
Franklin's original bundled casing is CPU-unreadable; models/franklin_casing.obj
is a readable export of ONLY that original MIT mod asset, preserving positions,
UVs, normals and winding. Build.RuntimeTrial.ps1 packages it in assets/. The
unchanged original drivetrain bundle remains intact. Native game mesh data and
decompiled references are LOCAL fixture evidence only, not runtime/source assets.

Integration: CacheCylinderCasings after SetupDrivers; ApplyCylinderCasings after
layout geometry; restore before articulated/retarget teardown and geometry
snapshots. Tender statics inherit the corrected source mesh; detach the tender
before restoring/freeing it. OnDestroy additionally disposes readable fallback
sources. Native stock ID10 bypasses the treatment. Settings field
nearVanillaCylinderCasings defaults true; UMM label is "Near-vanilla cylinder
casings (trial, reapply)". Toggle and reapply to compare/restore old presentation.
Structural capture adds cylinderCasingMeshes; counts do not prove appearance.

VALIDATION:
- Release net48 build against installed B99 assemblies: 0 errors, 0 warnings.
- Actual production shape helper: 629,173 numerical assertions across 84 actual
  native LOD0/LOD1/Franklin mesh cases, scales 0.4 through 1.42, offsets and
  anisotropic scale. All passed. No sampled non-positive Jacobians and no tested
  triangle normals turning >90 degrees. These are repetitive vertex checks,
  NOT 629,173 game scenarios. Final preview inspected before packaging.
- Original Franklin export: 5,642 attribute/index round-trip checks passed.
- Compiled casing integration: 259 checks, including stock bypass and cleanup
  order; 98 physics/motion method bodies unchanged from compiled 1.12.0 across
  ConventionalPhysics, B99PhysicsState, ArticulatedSimulation and DriveRetarget.
- Existing suites passed: catalogue/save policy 1,421; compiled articulated
  integration 152; additional arrangements 1,891; frame geometry 3,947; effects
  9,014; big-end oiling 18; curve drag 150; Pacific/Hudson valve-gear fixture.
- No Unity/game runtime exercised. In-game appearance, articulation/body clearance,
  near/far transitions, oiling/cocks, explosion/repair, tender attach/detach and
  repeated switching/save/reload are still for James to test. Updated checklist is
  at the TOP of RUNTIME_TRIAL_TESTING.txt; lower notes are historical.

Package: C:\Users\james\Desktop\Derail Valley Mods\RearrangedS282-B99-1.13.0-Test\RearrangedS282-B99-1.13.0-Test.zip
ZIP SHA256 B03F99070564480CC3C8F39053EC23853531E08D7BB4E7B4BD5C8785F978E292.
DLL SHA256 F650F21A2718F87727F03452AC989CF2265CCB60F81622B6EE9BC2D8ED6ABE5C.
Franklin OBJ SHA256 33F38E9F278FFF97EDED891830119227767D2027845D5574A8A9C59ECCC79739.
35 packaged files; 27 seed entries byte-identical, including all 14 legal/credit/
notice files. Only expected DLL/Info/test-document seed entries changed.
Receipts/audit/logs: build/runtime-trial-1.13.0; geometry report/preview:
build/cylinder-casing-validation; compiled comparison: build/cylinder-casing-integration.
Final source helper SHA256 A62A758B6E059A56A1AC8D843E1AC27016D3D4FE7FBC8A4E91A0C43119D4A0C7.
Installed version remains 1.12.0, DLL SHA256
3D6094AE837DC0687684E33DFEA5ECC15D74798BFCF263CD0B68076D0B28F7FC (rechecked).

NEXT after casing trial feedback: the previously requested larger drivers AND
wider driver pitch on 2-6-0/2-4-0, not implemented here. Other Claude handover
items (switching report, big-end cups, Erie later stages, curving derail stress)
remain as previously documented. Do not revive the discarded casing deformation.

## 1.12.0 Prairie, 2-6-6-0, 2-10-10-2 (Claude), RELEASED pre-release v1.12.0 (tag 7d11e81), INSTALLED, 20 Oct 2026

Installed from the released ZIP (380AA5B2...4755; DLL 3D6094AE...F7FC from the final rebuild, Info.json 1.12.0).
1.11.0 backup: build/runtime-trial-1.12.0/installed-backup-20261020-212334 (1.11.1 was never installed). Settings kept.

James's requests on 20 Oct: space out and enlarge the 2-6-0/2-4-0 (his answer:
"both", wider pitch and bigger drivers; NOT DONE YET, next build), a 2-6-2 Prairie
with Pacific-size drivers, a 2-10-10-2 with ~0.85 m drivers, and a 2-6-6-0
Mallet. Includes 1.11.1.
- s262 = 44 "2-6-2 Prairie", on the legacy path: ShowTwoLeadingWheels,
  Show6Drivers (1.83 m drivers as 4-6-x) and the 4-6-2's x62 trailing truck.
  It also gets the polished Pacific/Hudson valve gear and 2-6-0-style axle
  alignment, and is in the default random pool.
- WheelRearranger.BigMallet.cs is now table-driven (SpecFor): engines of 3, 4
  or 5 coupled drivers, optional leading/trailing trucks, FrontExtra, and a
  solved scale. 3-coupled rears use malletRearL/R; 4 use bigMalletRearL/R
  (the Erie tender engine source); 5 use tenCoupledRearL/R (ConfigureLongEngine
  re-enables the five-axle rod segment by sibling index; the fifth caliper sits
  at -3.08 as in Show10Drivers). Extra powered axles are now lists (up to 2
  front, 2 rear).
  - s2660 = 45 "2-6-6-0 Articulated Mallet": 3+3, leading truck; estimate
    s about 0.89, 1.26 m drivers (UNVERIFIED).
  - s210102 = 46 "2-10-10-2 Articulated Mallet": 5+5, both trucks,
    FrontExtra 0.6; estimate s about 0.58, 0.83 m drivers (UNVERIFIED).
- Tests: catalogue 1,421 (47 IDs, default pool 31), integration 152 (legacy
  switch tables now 0-44), additional 1,891; the rest pass.
- ZIP SHA256 380aa5b24f7f759368b564819539d2fe723077efe388273653cd1dd949174755.

## 1.11.1 hotfix (Claude), RELEASED pre-release v1.11.1 (tag bad2503), NOT installed (game running), 20 Oct 2026

James's 1.11.0 structural test failed: 41 of 44 failed with "Native six-cup
oiling setup is missing" (Stage2RuntimeChecks.CaptureOilcups required exactly six
OilingPointsPortController entries). The 3 that passed had no big-end cups. The
cups themselves were created on every layout (57 log lines).
Player.log also showed 18,638 NullReferenceExceptions from SimController.Update,
starting just after an external-interactables reload (repeated "Big-end oiling"
lines with no switch in between). Cause: the cups were appended to the native
controllers before those controllers ran Start/Awake, so the controllers
initialised them again (double port subscription). Clearing them unsubscribed
once, and the leftover IndicatorPortReader/OilingPointPortFeederReader handlers
pointed at destroyed cups, firing on every sim tick.
Fixes:
- Cups are built in BuildBigEndCupsLater: 3 frames later, after
  InteractablePortFeedersController finishes; cancelled by a generation counter.
- Every Init is preceded by Deinit.
- The self-test checks only the native six.
- Triplex cleanup order: DriveRetarget is unbound first in
  SuspendArticulatedGeometry.
Tests: all suites pass (big-end 18, catalogue 1,399, integration 144).
ZIP SHA256 97152bb0d2589d99e9a263dea906ffd644f2e12ae563bad10573098fe8a68d45.

## 1.11.0 oil cups on every driven big end (Claude), RELEASED pre-release v1.11.0 (tag d18e386), INSTALLED, 20 Oct 2026

Installed from the released ZIP (715B9260...333E; DLL 2697A630...12A2 == build, Info.json 1.11.0).
1.10.1 backup: build/runtime-trial-1.11.0/installed-backup-20261020-203020. Settings kept.

James asked for an oiling point on every driven big end. He chose live cups
that drain and can cause damage, build only.
- Native layout per side (resources.assets): Oiling0 fixed on the drivetrain
  (z 7.80), Oiling1 on the crosshead, Oiling2 on the main-rod big end. The
  native ManualOilingPoints component ticks every point; any point at or below
  5% causes damage. Its save loads only if the point count matches exactly.
- BigEndOiling.cs (Harmony):
  - SimController.Initialize prefix: on S282s, the ManualOilingPointsDefinition
    grows from 6 to 20 points (indices 6-12 left, 13-19 right). Port IDs are
    point 0's plus "_RSBIG<i>".
  - ManualOilingPoints.Tick postfix: points that aren't active for this flow
    are held full and closed.
  - SimulationFlow.SetSaveStateData prefix: the saved array is fitted to the
    point count (native six kept, the rest start full).
- BigEndOilingPlan.cs (pure): Allocate fills slots front to back per side,
  skipping big ends with a native cup. ActivePoints, FitSavedPoints.
- WheelRearranger.BigEndOiling.cs, run after both B99Oilcups.Bind calls:
  - Sites = every active driving wheel on every engine animator under
    MovingParts_LOD0. The crank is that engine's main rod position minus its
    main wheel. The front engine's main wheel keeps the native cup.
  - Each extra cup has a marker (PositionSyncProvider) on that engine's
    coupling rod, 0.14 m above the pin.
  - Cups are instantiated from the externalInteractablesPrefab (exploded
    prefab when exploded), using the side's native Oiling2 cup path. Port-ID
    strings are rewritten; the cups are appended to the PositionSyncConsumer,
    OilingPointsPort and IndicatorPortReaders controllers and initialised.
    InteractablePortFeeder (the lid) is initialised two frames later, as the
    native code does.
  - Cleared on every refresh.
  - Stock 2-8-2, 4-0-4 and 2-2-2 keep the native cups only.
  - New setting bigEndOiling (default on).
  - B99Oilcups ignores our cups.
- Not covered: the Erie tender engine (another car).
- UNVERIFIED in game: lid and oil-can interaction on the cloned cups, the
  oil-level indicator, the refill audio, cup placement on the pins, and cups
  rebuilt after unload/reload.
- Tests: Validate.BigEndOiling.ps1 has 18 checks; the other suites pass
  (catalogue 1,399, integration 144). ZIP SHA256 715b9260ec1994985e58e89b64e07ea9b2c2d66ca5bb961902b71649e401333e, DLL 2697A630...12A2.

## 1.10.1 = 1.10.0 + merged release-1.9.2 (Claude), RELEASED pre-release v1.10.1 (tag 6bbf45b), INSTALLED, 19 Oct 2026

Installed from the released ZIP (5516FF23...7A83; DLL 9EFF86FB...DBDC9E == build, Info.json 1.10.1).
1.10.0 backup: build/runtime-trial-1.10.1/installed-backup-20261019-221632. Settings kept: on first load
the one-time migration unticks the high-speed 2-8-x variants in the saved Settings.xml.

James asked to merge the 1.9.2 spawn defaults and Nexus packaging into b99-port,
then install. Conflicts resolved: Build version 1.10.1; Main UI label kept as
the 1.10 text; both handover histories kept. The 44-ID tests were already updated
for the Erie triplex (spawn28882 is opt-in). Catalogue 1,399, integration 144;
the other suites pass. ZIP SHA256 5516ff237033ec096e2c52d7771c62502e4f8caae99f77b22cdf1109f5af7a83, DLL 9EFF86FB...DBDC9E.

## Note: 1.9.2 Nexus release lives on branch release-1.9.2 (Claude), 19 Oct 2026

Built from v1.9.1 in worktree B:\GitHub repo\rearranged-s282-b99-1.9.2. The
high-speed 2-8-x variants left the default spawn pool (once-only migration via
spawnPoolRevision), and Package.Nexus.ps1 plus release-copy/1.9.2 docs were added.
Released as GitHub pre-release v1.9.2; Nexus ZIP at Desktop\Derail Valley Mods\
RearrangedS282-B99-1.9.2-Nexus. NOT yet merged into b99-port: 1.10.x still has the
old spawn defaults. Merge release-1.9.2 before the next 1.10 release.

## 1.10.0 Erie triplex 2-8-8-8-2, tender engine stage 1 (Claude), RELEASED pre-release v1.10.0 (tag bb6b06c), INSTALLED, 19 Oct 2026

Installed from the released ZIP (51317DF4...EDA8; DLL 5946EEEC...9B70 == build, Info.json 1.10.0).
1.9.1 backup: build/runtime-trial-1.10.0/installed-backup-20261019-220538. Settings kept.

James asked for the faithful option: the tender engine drawn on the tender car,
with its pull applied to the tender's bogies and its grip taken from the
tender's own weight.
- Catalogue: s28882 = 43, "2-8-8-8-2 Erie Triplex". WheelArrangement.LocomotiveWheels
  returns "2-8-8-0" for it (used by the Conventional and Stage2RuntimeChecks axle
  checks). The loco half is the BigMallet path with an eight-coupled front and a
  leading truck (scale about 0.71, UNVERIFIED).
- Simulation: the middle engine (ArticulatedRearEngine) has TenderMode. After
  each tick its torque and exhaust are moved into TenderTorque/TenderExhaust and
  its ports are zeroed, so the loco's traction and blast sums exclude it; the
  previous values are restored before the next tick, keeping the native smoothing.
  Its intake (steam demand) stays in the sum. Apply(43) sets TenderMode;
  SetTenderEngine(bool) activates or disables it. Restore clears it.
- WheelRearranger.TenderEngine.cs, polled from FixedUpdate (TickTenderEngine):
  - Wanted = this layout + loco not derailed + rear coupler on a car with
    CarTypes.IsTender && TrainCarType.Tender, not derailed.
  - Attach builds visuals: clones of the eight-coupled rear drives and static
    clones on "[Rearranged tender engine]" under the tender, with the cylinder
    front at tender z -0.35. It hides the tender bogie frames, brakes and
    wheelsets except the rearmost (the trailing truck), and adds the tender
    animators to the loco's wheel animation.
  - Force: TenderTorque / (0.712 s), clamped to 0.24 x tender TotalMass x g x 0.8,
    split over the tender bogies along the loco's direction. The tender is
    woken if it's asleep.
  - Detach on uncouple, derail, switch (SuspendMalletGeometry) and loco
    OnDestroy; dead animators are filtered out.
  - Diagnostics: "tenderEngine" block.
  - ArticulatedEffects skips the middle engine in tender mode.
- Not done (later stages): tender exhaust stack, chuff and smoke; tender cylinder
  cocks; tender slip visuals and sparks (it only clamps); tender brake heat;
  tender LODs; non-S282 tenders (the engine just stays off).
- NOT seen in game: tender/body frame alignment, clearance under the tender
  tank, force sign with a reversed tender.
- Tests: GraphProbe adds 7 tender-engine checks; catalogue 1,397 (44 IDs),
  integration 144; the other suites pass. ZIP SHA256 51317df4615d58c7fa3994bfe28437231e6784dd757e53323cb4a47de6f5eda8.

TODO (James, 19 Oct): the next Nexus release must restrict random spawning to
the useful, non-meme arrangements. List to be agreed.

## 1.9.1 0-8-8-0 Angus + 2-6-8-0 Gt. Northern (Claude), RELEASED pre-release v1.9.1 (tag ecc6f39), INSTALLED, 19 Oct 2026

Installed from the released ZIP (518EE44E...41F6; DLL A8955B6F...C724A == build, Info.json 1.9.1).
1.9.0 backup: build/runtime-trial-1.9.1/installed-backup-20261019-214054. Settings kept.
## 1.9.2 Nexus release (Claude), branch release-1.9.2 from v1.9.1, 19 Oct 2026

James asked for a Nexus-ready ZIP of the latest version before 1.10, plus a
changelog and a feature list. Spawn pool decision (his): "conventional only,
minus memes". All conventional layouts stay in the default random pool except
the high-speed 2-8-0/2-8-2/2-8-4 (now off), the 2-2-2, 4-14-4 and 4-0-4; all
articulated layouts stay opt-in. Built as 1.9.2 from the 1.9.1 code (his choice);
no 1.10 tender-engine code.
- Settings: spawn280Big/282Big/284Big now default false. spawnPoolRevision plus
  MigrateSpawnPool() unticks those three once for older settings, and Main saves
  the result. Later choices stand.
- Main UI: "43 ARRANGEMENTS — B99 BETA".
- Package.Nexus.ps1 repackages build\runtime-trial-1.9.2: test notes replaced
  with release-copy\1.9.2 README/CHANGELOG/CREDITS; DisplayName "Rearranged
  S282 - B99"; forward-slash ZIP entries. Output goes to release\1.9.2 and
  Desktop\Derail Valley Mods\RearrangedS282-B99-1.9.2-Nexus; the
  NEXUS_RELEASE_COPY.txt upload text is not in the ZIP. Nothing was uploaded to Nexus.
- Tests: catalogue 1,391 (pool policy and migration), integration 142; the
  other suites pass.
## 1.9.1 0-8-8-0 Angus + 2-6-8-0 Gt. Northern (Claude), RELEASED pre-release, NOT installed, 19 Oct 2026

James asked for both to go into 1.9.0, then a release and reinstall. Released
as 1.9.1 instead, to keep the 1.9.0 release (memory: keep every version's release).
- New WheelRearranger.BigMallet.cs:
  - 0-8-8-0 (ID 41) and 2-6-8-0 (ID 42) use the Mallet method: each engine is a
    scaled native drivetrain plus its static cylinder assembly, and the rear
    engine is a native four-axle clone (ConfigureEightCoupledDrive).
  - 0-8-8-0: native four-axle front engine; cylinders +0.6 m; no trucks.
  - 2-6-8-0: the 2-6-6-2's three-axle front (ConfigureMalletDrive and
    PreShift) over its leading truck; no trailing truck.
  - Last driver's rear edge = the 2-2-2-2-2's trailing wheel rear edge
    (rear-bogie local -3.7 minus 0.355).
  - Scale is solved per layout. Hand estimates (UNVERIFIED): 0-8-8-0 about
    0.75 (1.06 m drivers), 2-6-8-0 about 0.79 (1.12 m).
- Extra powered axles: "[axle] drive mallet front" (a clone of driveAxle2 in
  the front bogie, 0-8-8-0 only) and "[axle] drive mallet rear" (driveAxle4
  clone in the rear bogie). They are added to the powered list through
  BigMalletExtraAxles and deactivated in SuspendBigMalletGeometry, which
  SuspendMalletGeometry calls. No wheelslip sparks for those two axles.
- The rear static clones are kept per layout and rebuilt if the scale changes.
  GeneratedPresentationRoots includes them. IsDuplexId includes 41 and 42.
  DescribeDriverGroups covers both. Settings spawn08880 / spawn2680 (off).
- Tests: catalogue 1,389 (43 IDs), integration 142; the other suites pass.
- ZIP SHA256 518ee44ead60d4d3cc7ed0c6078827e3ceb4bd5356c14f6b6e8713ddcc4d41f6, DLL A8955B6F...C724A.

## 1.9.0 0-2-2-2-0 triplex added (Claude), RELEASED pre-release v1.9.0 (tag 2692287), INSTALLED, 19 Oct 2026

Installed from the released ZIP (9D6AA0EF...4BEF; DLL 5BAD585B...6F5A == build, Info.json 1.9.0).
1.8.1 backup: build/runtime-trial-1.9.0/installed-backup-20261019-213413. Settings kept.

James asked for a "less meme" triplex: 0-2-2-2-0, with the first cylinder
further forward, the engines spaced further apart and bigger drivers. It is a
new layout (his choice, ID 40); the 2-2-2-2-2 is unchanged. He also asked to
keep the Franklin setup.
- Catalogue: s02220 = 40, "0-2-2-2-0 Articulated Triplex", 0 carrying wheels,
  articulated, SupportedCount 41; spawn02220 setting (off).
- ArticulatedSimulation: TrucklessTriplexId 40; IsTriplexId(38|40) runs the
  middle engine; IsDuplexId includes it. The frame split also uses IsTriplexId.
- Triplex.cs: ApplyTriplexGeometry(trucks) / MeasureTriplex(trucks).
  - No trucks: front = Franklin front + 0.6 m, gaps 0.25 m, last driver's rear
    edge at the 1.8.1 trailing wheel's rear edge (rear-bogie local -3.7 minus 0.355).
  - Hand estimate (UNVERIFIED): scale about 0.91, drivers about 1.30 m.
  - The middle and rear static clones (guides, calipers, springs) are now
    rebuilt when the layout scale changes (triplexAssetsScale), because they
    were mapped only once. Assumes the sources are back in the prepared pose
    at that point, as the original code already did.
- Tests: catalogue 1,374 (41 IDs), integration 138, GraphProbe checks the
  triplex IDs; the other suites pass. Validate.FrontCouplingMounts.ps1 does
  not compile under Windows PowerShell 5 (C# 6 syntax in WheelArrangement.cs,
  needs pwsh 7, which isn't installed). That was already the case before this change.
- Walschaerts on the triplex: answered James's question; no change made.
- ZIP SHA256 9d6aa0ef1d067f6a5b944a2f9b820387e2eda1d0403a11ad1c180ab9fb1b4bef, DLL 5BAD585B...6F5A.

## 1.8.1 triplex bigger drivers, 4-14-4 spacing (Claude), RELEASED pre-release v1.8.1 (tag f31e01f), INSTALLED, 19 Oct 2026

Installed from the released ZIP (C859CEFA...24482; DLL 1EE31FE8...DE54 == build, Info.json 1.8.1).
Backup of the previous install (1.7.4; 1.8.0 was never installed): build/runtime-trial-1.8.1/installed-backup-20261019-211820. Settings kept.

James asked for:
- Triplex: bigger drivers (about the size of his yellow circles, ~1.3 m), by
  shortening the pistons and guides, moving the engines forward and moving the
  trailing truck back.
- 4-14-4: trailing truck back, drivers back and cylinders fixed. He chose
  "cylinders stay, stretch rods" over moving the cylinders as well.

New: RearrangedS282/DriveRetarget.cs
- Draws the drive's renderers through proxy children (the original
  MeshFilter.sharedMesh is set to null, and LODGroups are pointed at the proxies)
  so the native and Franklin clips keep animating untouched.
  - Shift role: the cylinder side, drawn Shift further along drive z.
  - Stretch role: rods. The far-end vertices beyond half the pin length are moved
    by Shift; if the mesh isn't readable, an AssetStudio export in assets/ is used
    instead; if neither exists, the proxy scales z. Each LateUpdate re-aims the
    rod from its pivot at native far pin + Shift.
- Roles:
  - Native Walschaerts (resources.assets dump):
    - Shift: push_rod (crosshead), push_rod_to_cutoff_base (union link),
      cutoff_rod_hinge, push_rod_to_cutoff_rod (combination lever),
      cylinder_rod (valve spindle)
    - Stretch: push_rod_to_connect (main rod), cutoff_to_cylinder_rod (radius rod)
  - Franklin (bundle dump):
    - Shift: cylinder/*, driveshaft_m_mount/*, driveshaft_m/u_joint_f/*, crosshead
    - Stretch: main rod, driveshaft_m/default
- 4-14-4:
  - drive is 0.25 m further back (DriveOffset); calipers, springs and lifting
    arm supports use DriveMap
  - cylinders, cocks, guides, colliders and jets keep Map
  - Bind(drive, +0.25/s)
  - leading truck uses the unshifted driver 1
  - trailing truck at rear-bogie local -3.7 (2-10-4/4-10-4 position, was -3.1)
  - expected gaps: front +0.25 m, rear +0.35 m (UNVERIFIED in game)
- Triplex:
  - TriplexShortenNative 0.45 (crank-boss clearance limit, hand estimate), front
    cylinders +0.25 m, own trailing limit -3.7
  - expected scale about 0.835, drivers about 1.19 m (was 0.99)
  - guides, colliders and outlet maps use Cylinders(e); Bind(drive, -0.45) on
    all six drives
- Unbound in Suspend4144Geometry and SuspendTriplexGeometry (before the
  articulated LOD restore).
- NOT seen in game. Risks: rod pin alignment, crosshead against the crank
  boss, front cylinders against the pilot, LOD proxies, and the radius rod if
  it falls back to scaling.
- Validation: integration 136, additional 1,891, catalogue 1,366, geometry
  3,947, effects 9,014, simulation, power diagnostics and curve drag 150 all
  passed. ZIP SHA256 c859cefa6a5b5630891bd97548b58741b80d110e9623b6c378d52cfdebf24482.

## 1.8.0 curving Stage 2: curve drag + squeal (Claude), RELEASED pre-release v1.8.0 (tag cffd00c), NOT installed, 19 Oct 2026

James approved Stage 2 (drag), then squeal, with derail risk after the flange
term and the triplex measurement are fixed. Next: "fix some of the arrangements".
- 1.7.4 capture (power-20261019-182301-729.jsonl, capture limit hit at 789 s
  with 4 locos) covered the 2-2-2, 2-6-6-2, 4-14-4 and triplex down to about
  35 m radius. The stock 2-8-2s did not move. 2-2-2 full-regulator start:
  slipped in 13 of 14 samples, so the 1.7.3 cap is working.
- The diagnostics' sampled fit is noisy, and the triplex was wrong: single-axle
  pivot fits gave 4.8 deg on straight track, the middle driver sat about 2 cm
  off the centre line, and the rear engine was unmeasured. Stage 2 therefore
  uses an analytic steady-curve model instead (RearrangedS282/CurveDragModel.cs):
  - each group self-aligns (least squares) with its own drivers
  - scrub = W*mu*(angle-0.1deg)
  - flange: only with 3 or more flanged drivers in a group, fitted to the flanged
    axles, with the excess over play ramped over 20 mm at 0.05 W per flanged axle
  - single-axle groups and the 2-2-2 give zero
  - extra = max(0, model - stock 2-8-2 model)
  - the half-gauge slip term was dropped, because it scaled with driver weight
    rather than wheelbase and cancels across layouts
- Hand-checked numbers (Validate.CurveDrag.ps1, 150 checks):
  - 4-14-4: +1.7 kN at 100 m, +3.7 kN at 80 m, +9.5 kN at 50 m. Rockl for the
    whole car at those radii is 7.8 / 10.9 / 27 kN.
  - Mallet, 2-4-4-2, triplex and stock: 0.
- Runtime (WheelRearranger.Curving.cs FixedUpdate):
  - groups come from DescribeDriverGroups, which is no longer gated on the
    articulated frames (conventional layouts use the car frame)
  - curvature is the mean |sampled| over the bogies, every 0.1 s, smoothed over 0.3 s
  - force is split over the bogies, opposes velocity, ramps to 0 below
    0.1 m/s, and is skipped while wheelslipping, kinematic or asleep
  - squeal: a CarRollingAudioModule.UpdateModule postfix sets
    max(native slowBuildUpStress, ours) on every bogie layer
  - level = extra/weight*12, gated by speed between 0.5 and 2 m/s
  - settings curveDrag and curveSqueal both default to true
  - log line "Curve drag <layout>: ... R100 x kN, R50 y kN"
  - diagnostics "drag" block
- NOT tested in game. Unverified:
  - the force sign
  - per-layout flanged counts for the legacy 10- and 12-coupled layouts
  - whether the squeal level is audible
- Validation: integration 136, additional 1,891, catalogue 1,366, articulated
  simulation, power diagnostics and curve drag 150 all passed.
  ZIP SHA256 06950a6874eb4c7487abc4ba0b46d68c64738fe9ac63c4034d1c1e389461c341, DLL 58A79C3A...05729.

## 1.7.4 curve diagnostics fixes (Claude), RELEASED pre-release v1.7.4 (tag 6c3eaa2), INSTALLED, 19 Oct 2026

Installed from the released ZIP (DLL DB903797...87C93 == release, Info.json 1.7.4).
1.7.3 backup: build/runtime-trial-1.7.4/installed-backup-20261019-175717. Settings kept.

Diagnostics only; driving is unchanged from 1.7.3. James asked for this as the gate before Stage 2.
- Duplicate drivers: DescribeDriverGroups now skips names containing "LOD".
  The 1.7.2 4-14-4 capture listed 11 drivers for 7. The extra four were
  `..._LOD1` siblings, with a mesh other than the flanged one. That cause is
  inferred from the names and Articulated.cs:194, not verified in game.
- Scrub model: the old formula saturated at mu * W per axle once the angle
  reached 0.005 rad. That gave about 16 kN at about 2.5 km radius, and would
  give over 100 kN on tight curves.
  - New per-axle term: mu * W * (max(0, angle - 0.1 deg) in rad + 0.7175 * |curvature|),
    which is the along-track part of the sliding friction.
  - Hand estimates (UNVERIFIED): 4-14-4 at R=150 m gives about 2 kN; straight
    track gives about 50 N.
- New "reference" block per sample: mean bogie radius and the Rockl whole-car
  curve resistance (650/(R-55) N/kN for R >= 300 m, 500/(R-30) N/kN below),
  for calibrating against. At 150 m that is about 4.5 kN for 111 t.
- Session assumptions now log angleDeadbandDeg, halfGaugeM, rocklReference
  and the drivers source.
- Calibration capture still needed. Use the same track and speed for each run:
  straight, broad, tight and S-curve, on the 4-14-4 or 2-12-2, the 2-8-2, the
  2-6-6-2 and the triplex.
- James's clip of bogie knocking: I couldn't identify the cyan overlay. The
  motion looks like the native bogie (track-placed) against the body
  (on joints). Not changed.
- Validation: integration 136, additional 1,891, catalogue 1,366, articulated
  simulation and power diagnostics passed. ZIP SHA256
  59bc28ce11d8ccdb9f8766fc1c3f369d4c00273a5bdd0c5bd2b01cfbc77356e4, DLL DB903797...87C93.

## 1.7.3 driver-weight cap (Claude), RELEASED pre-release v1.7.3 (tag 6d43064), INSTALLED, 19 Oct 2026

Installed from the released ZIP (DLL 0B742F4B...F275E4 == release, Info.json 1.7.3).
1.7.2 backup: build/runtime-trial-1.7.3/installed-backup-20261019-175014. Settings kept.

James approved option A with these targets after the 1.7.2 runs.
- 1.7.2 results: the structural test passed all 40 layouts
  (Mods/RearrangedS282/stage2-runtime-checks.json, version 1.7.2.0, subject
  L-050). Power capture power-20261019-163827-276.jsonl has only the 4-14-4
  (216 s, low regulator, no full-regulator start). Player.log has no
  RearrangedS282 errors; its exceptions come from GlobalShopController.OnDestroy
  and DoubleTrack OnSaveGUI at quit.
- Curve diagnostics findings (diagnostics only, UNFIXED):
  - The 4-14-4 rigid group lists 11 driver entries for 7 drivers. The first
    four z positions appear twice, flanged in one copy and blind in the other.
    Likely cause: LOD1 meshes also match "s282_wheels_driving_" (unverified).
  - proposedScrubN is about 15.9 kN at about 2,500 m radius, from an angle of
    attack of only 0.05 deg against SaturationAngleRad .005 (CurveDiagnostics.cs:20,136).
  - Stage 2 needs a deadband or a curvature-scaled term before any force is
    applied.
- Cause of the grip: DV gives each axle TotalMass / NumberOfAxles
  (TrainMassController.cs:32). Mass stays at 111 t, so short layouts carried
  28-37 t per driven axle. The 2-4-0 and 2-6-0 had a starting pull / grip ratio
  of about 1.03.
- Change: ConventionalPhysics.MaxDrivenAxleLoadKg caps the load per coupled
  group at 18 t (single), 19 t (four-coupled) and 20 t (six-coupled); larger
  groups are uncapped. DriverWeightFraction = min(equal share, cap / CarMass).
  Articulated layouts are capped per engine. The cap only ever lowers the
  fraction. WheelRearranger.Conventional.cs feeds it to the existing
  FrictionForDriverWeight; mass is unchanged.
  - Results: 2-2-2 18 t, 2-4-0 / 4-4-0 / 4-4-2 38 t, 2-6-0 / 4-6-0 60 t,
    triplex 54 t; everything else unchanged.
  - New log line "Driver weight: X t on N driven axles (equal share Y t of 111 t)".
- Validation: integration 136 (1.7.3 DLL), additional 1,891, catalogue
  1,366, articulated simulation and power diagnostics passed. The new cap
  cases are in Validate.Stage2.ps1, but that script needs pwsh 7, which is
  not installed. They were run instead in a net8 harness (scratchpad
  capcheck), and all 16 cases plus the rejects passed.
- ZIP SHA256 3fe6302d35d40157f3ae418618792c005064c308afb3a5f80f97dc2727fd0cf4,
  DLL 0B742F4B...F275E4.

## 1.7.2 fixes + curve diagnostics Stage 1 (Claude), INSTALLED 19 Oct 2026

Installed from the released ZIP (DLL 1A18CC94...6D352 == release). 1.7.1 backup:
build/runtime-trial-1.7.2/installed-backup-20261019-151609. Settings kept.

RELEASED as GitHub PRE-release v1.7.2 (tag on 54b8690), ZIP SHA256
02f33c477d4d5a71ee6c7007d933a39d48cd18fb894afc43ed3dbc832be96550. Install from that ZIP.

James's 1.7.1 run: triplex had no visible cylinders, he wanted trailing trucks
back and bigger wheels; 4-14-4 cylinder-cock jets far forward. Also approved
curve-dynamics Stage 1 (diagnostics only). Feasibility report (read-only, local
only): evidence/curve-dynamics-feasibility-20261019/FEASIBILITY.md.
- Player.log render reports: Franklin cylinder enabled=False lodGroups=0 after
  the Mallet had been used (fine before). BindArticulatedLods now: native coarse
  = LOD1+ renderers not drawn as detail by ANY group and not under generated
  roots (GeneratedPresentationRoots); recorded once; restored in reverse. Franklin
  renderers (front pairs, rear Franklin/branches/reverse, triplex clone copies)
  are force-enabled when shown (EnableGeneratedRenderers).
- Triplex back to s22222 "2-2-2-2-2" with trailing axle at the 12-coupled
  position (1.7.1 log: scale .755 with no truck; expected ~.70 now).
- Jets: PacificHudsonAffine.EmitterCentreLocal (mean of leaf descendants).
  4-14-4 holders, Pacific/Hudson position-only holders and articulated
  ParticleBinding leaves now move so the emitter centre maps, not the origin
  (CylCockSteam/WaterDrip origins are at the car origin; LMS MoveCylinders).
  Pacific fixture holders are childless, so it does not exercise this path.
- CurveDiagnostics.cs (Stage 1): PowerDiagnostics.CurveSampler/CurveSessionInfo
  hooks (null in the PowerDiagnostics fixture). Per sample: bogie track/span/
  yaw/sampled curvature, inter-bogie curvature, native stress/slowBuildUp/
  derailBuildUp/threshold/rolling N/wheelslip, groups from
  WheelRearranger.DescribeDriverGroups (visible left drivers; flanged = mesh):
  rigid fit, pivot fit (+-6 deg, 25 steps), effective-wheelbase estimate,
  proposed (unapplied) scrub/flange N. No offline fixture for the geometry
  (native Bogie/PointSet); validate with a capture.
Validation: all suites pass (integration 136, catalogue 1,366). No game run.

## 1.7.1 triplex rework (Claude), INSTALLED 19 Oct 2026

Installed from the released ZIP itself (no rebuild): installed DLL equals the
release DLL 4595C66A...EB354. 1.6.1 backup (DLL 4D787B79...):
build/runtime-trial-1.7.1/installed-backup-20261019-124612. Settings kept.

RELEASED as GitHub PRE-release v1.7.1 (tag on e4e9c3a):
https://github.com/james-taplin/dv-rearranged-S282/releases/tag/v1.7.1
ZIP SHA256 610549780e9e69d90a8516b73761e64acea083ed6830ec8d596bcc97fb353dd4,
DLL 4595C66ADA6445EBAA9D9F701C8A28B1378751B1B543B213EFC9F70A364EB354.
Install from this exact ZIP (not a rebuild) so installed == released.

James saw the 1.6.1 triplex in game (0.53 scale: tiny wheels, very long rods)
and chose "2-2-2-2-0, short rods". ID 38 renamed s22220 "2-2-2-2-0 Articulated
Triplex" (toggle spawn22220; NumOfNondriven 2). Engines now reuse the 2-4-4-2
Franklin engine (EnsureArticulatedAssets first; frontFranklin on the front drive,
cloned franklin_type_b(Clone) on middle/rear clones, FranklinBAnimCtrl, duplex
short main rod, two-axle rod hidden) showing only driver 2. LMS cylinders/lifting
supports hidden; static parts per engine = duplex guides (0.065, articulated
guide meshes), caliper 2, spring 2. MeasureTriplex uses the Franklin cylinder
front (FranklinCylinderFront, ~10.64 drive z) to driver 2, rear limit = rear edge
of the 12-coupled trailing wheel, no trailing truck; expected scale ~0.70.
Front AnimatorPortReaders paused like the 2-4-4-2. MalletAnimatorMirror now
copies only parameters both controllers declare. Atlantic-size (2.07 m) drivers
were explained as impossible for three engines in the S282 frame.
Validation: all suites pass (catalogue 1,366, integration 136). No game run.
1.7.0 (4-14-4) was NOT installed: the game was still running.

## 1.7.0 4-14-4 built (Claude), NOT installed, 19 Oct 2026

RELEASED as GitHub PRE-release v1.7.0 (tag on e5b976b):
https://github.com/james-taplin/dv-rearranged-S282/releases/tag/v1.7.0
ZIP SHA256 9b0639d086f3a44af5a6993ab8853796bfa197615c3a0de6124f1de6bace979f,
DLL 1D49A40919F31862947800F584DE7AE70EE27002CAA869D0B50E6C17791B22BC. Not installed.

New ID 39 = s4144 "4-14-4", CONVENTIONAL (IsConventionalId includes 39; random
default off). WheelRearranger.FourteenCoupled.cs: Measure4144 scales the native
drive + LMS cylinder assembly (MapMalletPart, front cylinder face kept) so seven
drivers (native z plus z7 = z6 - pitch) fit ahead of a two-axle trailing truck
ending at the 12-coupled trailing position; leading axles placed just ahead of
driver 1. Expected scale ~0.68. Seventh driver wheels/axle ("[axle] drive 4" in
rear bogie)/rod (12-coupled six rod copied one pitch back)/caliper/shoe/sparks
are created lazily (Ensure4144Assets) and hidden by Suspend4144Geometry, called
in TrySwitchConventional and RestoreConventionalStock before GeometryState
restore (not inside Additional.cs: its fixture compiles that file alone).
Spark/brake-heat arrays re-added per apply (prepared restore resets them).
All 7 physical axles aligned to the visible right wheels. Particle holders
position-mapped only. Powered list now includes driveAxle7.
Validation: catalogue 1,366, integration 136, all suites pass. No game run.

## 1.6.1 duplex rear guide fix (Claude), INSTALLED 19 Oct 2026

RELEASED on James's request as GitHub PRE-release v1.6.1 on the fork:
https://github.com/james-taplin/dv-rearranged-S282/releases/tag/v1.6.1
(annotated tag on a7d9aeb; asset RearrangedS282-B99-1.6.1-Test.zip, SHA256
432a4c0ea0225f6f28a7310778be51e7d1f9c219cc3028fb4655f3437af35b00, contains the
installed DLL 4D787B79...). Marked pre-release: no in-game acceptance yet.

Installed on James's go-ahead; install rebuild of the same clean source gave DLL
4D787B79806A99FC1B306E4936EEFCC8CC7BFFC2058023DCBFD063B24B7F1D76 (integration
checks rerun on it). 1.5.1 backup: build/runtime-trial-1.6.1/installed-backup-20261019-114824.

James's 1.5.1 run: 0 LODGroup warnings and both duplexes show front cylinders,
so the LOD fix is confirmed in game. Black structure behind the cab remained.
Render report only flagged rear spring clones because LMS meshes keep the whole
body vertex buffer (renderer bounds span the loco); report now measures drawn
triangles of renderers under the articulated roots. Root cause found in code:
ApplyArticulatedGeometry set rearGuideL/R.localPosition = (0,0,-4.58), an
upstream value authored for clones parented to splitLoco (upstream line:
lrCrossheadBracket = Instantiate(lfCrossheadBracket.gameObject, splitLoco)); the
port's clones live under articulatedRearRoot, ~4.88 m offset. Now
SplitBodyOffsetInRearRoot() + (0,0,-4.58). Rear brake clone height had the same
mix-up (y=0 in the wrong frame). Includes all 1.6.0 triplex work.
DLL ADC24E9F1074A6030EA3503A7642A5AC9493E17C2B859E2E80A053D82D1FAB90; suites pass
(graph 40, catalogue 1,358, integration 130). Not verified in game.

## 1.6.0 2-2-2-2-2 triplex built (Claude), NOT installed, 19 Oct 2026

Built while James tests 1.5.1 (installed); do not install over his test.
James also had the CR-style smoke deflectors mod moved to the Recycle Bin.
New ID 38 = s22222 "2-2-2-2-2 Articulated Triplex" (NEW_LAYOUTS_PLAN Phase 2).
Simulation: every S282 graph now has a dormant third engine
rearrangedMiddleSteamEngine (copy of the rear aux definition), sums take
MAIN/REAR/MIDDLE, damage/health IDs appended, LoadLegacyState adds empty
rear AND middle state when missing. Apply(38) activates rear+middle; other
articulated IDs activate rear only. IsDuplexId literal 31/32/37/38.
Effects: bindings now hold one copy per secondary engine (rear, plus middle
when active); outlets via TryMapArticulatedOutlet(world, engineIndex 0/1/2).
Geometry (WheelRearranger.Triplex.cs): MeasureTriplex picks the largest scale
fitting 3 engines (cylinder front -> main driver d3 = 5.48 m native) between the
front cylinders advanced 0.5 m and the 12-coupled trailing-axle position;
~0.53 expected. Single-driver engines show d3 only (no coupling rods). Front =
native drive; middle/rear = cloned drives + LMS static clones. Middle frame has
its own Position/Aim constraints (aim = 0.4 Axle_F + 0.6 rest point);
articulatedPin is reparented under the middle root so the front hinge follows.
Frame split is now N-way (pins list). Powered axles: driveAxle1 front, 2 middle
(both front bogie), 3 rear; 5 axles total. Powered-count formula generalised to
sum of middle Whyte entries (TrySwitchConventional and Stage2RuntimeChecks).
Validation: GraphProbe updated (40 checks), RandomLifecycle 1,358,
ArticulatedIntegration 130, all other suites pass. No game run.
DLL 9DD5FAEF86F4E83BA9EC9AA4B56CC3EE444CD6773ED13F9D013BF3E4799E9DBD.

## 1.5.1 articulated LOD fix + render report built (Claude), INSTALLED 19 Oct 2026

Installed on James's go-ahead; install rebuild of the same clean source gave DLL
C74CE6E714E322F3726D5ECE3DC1B76DC8D2909C643B95C816AB8BC0B1066A43 (125 integration
checks rerun on it, pass). 1.5.0 backup: build/runtime-trial-1.5.1/installed-backup-20261019-110514.

James's 1.5.0 run: Mallet renders and works well. 2-4-4-2/4-4-4-4 show a large
black structure jutting out behind the cab, and the 4-4-4-4 front cylinders are
missing (his 2-4-4-2 screenshot still shows a front block). Player.log after every
articulated switch: ~555x "Renderer ... registered with more than one LODGroup"
pairs. Old BindArticulatedLods put EVERY front/rear-root renderer into EVERY
LODGroup under the body, including each drivetrain's own group and the (inactive)
rear drivetrain clones' groups, and also promoted active native LOD1 proxies to
detail. Fixed: one owner per renderer (native membership, else nearest enclosing
group, else body group); native coarse proxies excluded. Bundle check (UnityPy on
assets/s282_drivetrain): franklin_type_b and _4444 both contain an active
"cylinder" at drive (1.09,.71,9.49); _4444 root at z .35. So the asset is fine;
duplicate LOD culling is the leading (unconfirmed) cause. Jutting structure NOT
identified: not in franklin/branch/reverse prefabs (all drive-frame z 4.9..9.8,
y > 1.4). New LogArticulatedRenderReport logs every visible renderer reaching
>0.5 m behind the subframe's rear end, plus front Franklin cylinder state.
Offline suites pass (none exercise LOD binding). DLL CA2823AA...87808D0.

## 1.5.0 2-6-6-2 Mallet built (Claude), INSTALLED 19 October 2026

Installed on James's go-ahead (game closed). Install rebuild recompiled the same
committed source (git clean) to DLL 824D3FDA396AA96D76ADEBD09C1B110BACE5A2224508F4DD0A0827EEA77447E2
(earlier candidate hash 2316F171... differed only by recompilation); the 125
compiled integration checks were rerun against the installed DLL and pass.
1.4.5 backup (DLL 3ADA1658...): build/runtime-trial-1.5.0/installed-backup-20261019-100918.
No game run yet.

James's 1.4.5 structural run: 37/37 pass, no Pacific/Hudson "moved only" log line,
so the 1.4.4 shear came from a particle holder (now position-only). Everything
rendered right. Open: 2-2-2 did not slip at full regulator/cutoff. By native
WheelslipControllerSystem/AdhesionControllerSystem it compares force per powered
axle with mu*weightPerAxle; 2.8 m halves force but 1 of 3 axles doubles weight per
driver vs stock 4 of 6, so threshold ~= stock. No power capture of that drive yet.
Real singles carried 15-20 t on the driver; offered a lighter 2-2-2 driver load.

New ID 37 = s2662 "2-6-6-2 Articulated Mallet" (plan: NEW_LAYOUTS_PLAN.md, Phase 1).
WheelRearranger.Mallet.cs:
- Each engine = native drivetrain + LMS static cylinder assembly (cylinders,
  cocks, guides, lifting supports, calipers 1-3, springs 1-3, cylinder collider
  shells) under ONE body-frame map: Y/Z scale 0.75 about rail-level origin, then a
  Z offset. Front offset keeps the native cylinder front face; rear cylinders sit
  0.1 m behind the front last driver. All measured at runtime (MeasureMallet).
- Drivers 1-3 per engine; d1 moved to equal pitch so the existing three-axle rods
  (6-coupled d2-d4 pieces) are shifted forward one pitch. Main rod = native d3.
- Rear engine: lazily cloned drivetrain (behaviours stripped) + static clones under
  articulatedRearRoot, tracked in malletAssets (separate from articulatedAssets).
  MalletAnimatorMirror copies the front animator's parameters (cutoff/reverser).
- Physical axles: driveAxle1/2/6 front bogie, 3/4/5 rear; leading = native, one
  small trailing axle placed behind rear d3. 8 axles, 6 powered.
- Pin = midway between front d3 and rear cylinder front; same constraints.
- ArticulatedEffects outlets go through WheelRearranger.TryMapArticulatedOutlet;
  legacy 2-4-4-2/4-4-4-4 offsets unchanged when the Mallet is not active.
- ArticulatedSimulation.IsDuplexId now 31/32/37 (literal: graph probe compiles alone).
Unverified in game: rod shift direction, rear valve gear following cutoff, rear
crosshead/guide alignment, trailing wheel clearance to cab, effects positions.

Validation: native build 0/0. RandomLifecycle PORTED from Windows PowerShell
Add-Type (needed PS7 $PSHOME\ref paths; failed here even on HEAD) to a dotnet
project; 1,350 checks incl. ID 37. ArticulatedIntegration updated: 125 checks.
ArticulatedSimulation 40+31, ArticulatedEffects 9,014, geometry 3,947,
Pacific/Hudson 29,973, Additional 1,891, RestoredFeatures 286, RollingAudio 198,
PowerDiagnostics 81, Delta 129 all PASS. Validate.FrontCouplingMounts.ps1 still
uses Add-Type and cannot compile the catalogue under Windows PowerShell 5.1
(fails on HEAD too); not run. Build.RuntimeTrial default version 1.5.0.

## 1.4.5 candidate built (Claude), NOT installed, 19 October 2026

Claude took over from Codex. James approved both fixes, build only, no install.

Articulated IDs31/32 ROOT CAUSE (confirmed from LocoMeshSplitter 1.1.9 decompiled
S282ALOD0MeshSplitter): s282a_subframe_left/right is only the firebox section,
vertex z -4.287..-1.596 (body space). The main bar frame is s282a_frame_left/right,
z -1.67..6.48. The pin (~midway between front driver2 and rear-engine driver1) lies
ahead of the whole subframe, so the front clip was empty. Fix:
WheelRearranger.Articulated.cs now clips/hides ArticulatedSplitFrames =
s282a_frame_left/right; subframe stays boiler-fixed and visible. The error message
now includes the local pin and mesh bounds. s282a_frame_box_front still boiler-fixed.

Pacific/Hudson IDs4/5: the six-driver (1,s,s) stretch skews any part rotated off the
drive X axis. Offending part was not logged in 1.4.4 (still unknown). Fix in
WheelRearranger.Walschaerts.cs: particle holders (CylCockSteam/WaterDrip/CylinderCrack)
are position-only (pivot mapped, native rotation/scale), matching LMS translate-only.
Any other part that would shear falls back to position-only and logs
"Pacific/Hudson: <path> cannot be stretched without shear; moved only." once per
car. Decompose still throws on shear; new TryDecompose returns false instead.
Check Player.log for that line to learn which part sheared.

Missing trailing wheels: NOT fixed. Structural report shows both generated trailing
axles active and physical on every x-x-4. Pattern: every flagged layout puts one
trailing axle at rear bogie_car z -3.5/-3.7 (4-4-4 line ~2685, x-10-4 ~2717,
284Big ~2706). Estimated to land ~1m behind the loco frame end, under the tender.
That estimate ASSUMES Axle_R sits near driver 4 (not measured). Asked James to
check a 4-4-4 with the tender uncoupled.

Validation: native-reference build 0 warnings/errors. Pacific/Hudson fixture PASS
29,973 checks (outlet assertion changed to pivot-only; new TryDecompose checks;
fixture Stubs.cs gained a Main.Logger stub). Articulated clipper fixture PASS 3,947
(unchanged clipper; it never used real frame coordinates). Integration/IL fixtures
not rerun. No game run. Packaged docs (RUNTIME_TRIAL_TESTING/ARTICULATED_TEST_STATUS)
unchanged and still describe 1.4.4.
DLL SHA256 3ADA165826D113278C5E76E69EC897D2BB8B13DB610887E28C14F4D489D15C42.
ZIP: C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.4.5-Test/
RearrangedS282-B99-1.4.5-Test.zip. Candidate: build/runtime-trial-1.4.5/.
INSTALLED 19 Oct 2026 on James's go-ahead (game closed). Installed DLL hash matches
above; Info.json 1.4.5; Settings.xml kept. 1.4.4 backup (DLL F0729132...)
at build/runtime-trial-1.4.5/installed-backup-20261019-082743. No game run yet.

GIT: work committed as 7bb0fbf on branch b99-port and pushed to James's PUBLIC
fork https://github.com/james-taplin/dv-rearranged-S282 (remote "james"; origin
is still upstream pjschinske). Fork default branch is still upstream main.
evidence/ is gitignored except the offline test fixtures and the two files the
scripts read; logs, tester material and video stay local. Commit new work on
b99-port and push to james. Do not push to origin.

## 1.4.4 runtime structural acceptance FAILED, 19 October 2026

James ran the expanded structural trial. Installed/report version1.4.4 (assembly
1.4.4.0), installed DLL SHA256 F072913235E6C500B81044218F312D6B3AE926FFE263CD731757C156A969AEBE.
Latest report: subject L-026, control L-062, 33/37 passed. Failures:
- IDs4/5 Pacific/Hudson: PacificHudsonAffine.Decompose rejects the native support
  transform with "Pacific/Hudson native support cannot be mapped without shear."
  This is the new polish mapping, not evidence that native Walschaerts cannot work.
  Offending part/matrix is not recorded, so precise numeric/transform cause is unknown.
- IDs31/32 articulated: BindSplitArticulatedFrame rejects s282a_subframe_left with
  "S282 frame does not span its measured articulation pin" (empty clipped half).
  Inspect actual source mesh coordinates versus measured pin before changing the
  guard; this does not establish a gap in native articulation/traction support.

Both errors repeat in Player.log, including outside the automated run. Failed
conversions restore their captured stock state exactly. IDs34/35/36 (2-6-0,
2-4-0, giant222) pass structural checks; giant222 reports2.8m diameter and0 driver
colliders. These are stationary checks, not driving/geometry acceptance.

James also saw missing trailing wheels on unspecified layouts. Existing axle counts
are correct on passing entries, but the test does not capture mesh visibility/LOD.
Do NOT dismiss the observation as a false alarm from passing counts. Rear small
axles clone the front axle and explicitly disable axleF_modelLOD1; inspect actual
LOD0/LOD1 renderer states and a working native wheel before claiming a cause/fix.
James clarified that several x-x-4 layouts appeared to have only one trailing axle,
especially layouts he recalled as x-12-x/x-14-x, plus the entry immediately before
4-6-0. The latter is confirmed from the current name table as4-4-4 Reading (ID2),
which should have two trailing axles. Current build has no14-driver choices; its
2-12-2/4-12-2 correctly have one trailing axle by design. Preserve this distinction:
do not treat all one-axle observations as missing geometry or invent extra layouts.
Distance/LOD not specified. ID2 and the other x-x-4 paths explicitly activate both
secondRearAxle and thirdRearAxle at distinct positions; this rules out a simple
missing SetActive call in those helpers but not later state/renderer/LOD defects.
Active settings use small_wheels for x82/x102. Visual failure remains unresolved.

The extra power capture contains52 stationary samples over2.9s, stock Mikado only,
no escaping simulation-update faults; it provides no driving/articulated evidence.
Raw report, both Player logs and power capture preserved with SHA256 manifest in
evidence/structural-1.4.4-20261019. Other mods log unrelated startup/cleanup errors;
none explains the four explicit RearrangedS282 conversion failures. No production
code edits, build or reinstall performed during this inspection. Prior offline
passes below do not supersede the failed runtime acceptance.

## 1.4.4 expanded trial installed, 18 October 2026

CURRENT USER SCOPE COMPLETED IN SOURCE/TEST PACKAGE: polish Walschaerts on4-6-2
and4-6-4 first; add2-6-0 and2-4-0 together; add a deliberately unfinished2-2-2
with massive non-colliding drivers to explore geometry; install a test build.
1.4.4 is installed. No game acceptance claimed. No triplex/4-14-4/new steam model.
All older features and original IDs0-33 retained; other previously disclosed parity
differences (custom stock appearance, old derail-threshold transpiler) remain.

Native-first gear decision: inspected native High/Med/Low cutoff clips and LMS
geometry. All three clips bind crosshead/linkage scale, so the old Show6Drivers
crosshead scale edit is overwritten by the Animator. The scaled animated mechanism
is internally coherent; its static cylinders/guides/supports were not receiving
the same mapping. New WheelRearranger.Walschaerts.cs captures authored part frames
relative to the native drivetrain before preparedGeometry. Apply maps existing LMS
LOD0/LOD1 cylinders/chests, cocks, guides, lifting bearings, particle holders and
native walk/item cylinder shells to the same six-driver Y/Z1.2879/Z-2.1 mapping.
Four per-car cloned LMS dry-pipe meshes blend the cylinder mapping toward the fixed
boiler end. Shared source meshes remain immutable; native animation controllers,
ports, cutoff, phase and physics/cylinder parameters are unchanged. Long cab reach
rods and mechanical lubricator linkage remain hidden, including unused support at
both LODs. This is first geometry polish, not a new complete custom linkage retarget.
Pipe tests pin highest/lowest-Y endpoint extrema; they do NOT prove every vertex
of an angled socket ring remains rigid. Final pipe seating needs game inspection.
Setup catches optional preparation failures; only requested polish rejects if not
ready. Geometry snapshots restore poses/meshes on switching/pooling; per-car meshes
dispose on deletion. Local geometry disposal now precedes OnDestroy's Unity-null
TrainCar guard so separately allocated meshes are still freed after car destruction.

Settings.polishedPacificHudsonValveGear=true enables polish for IDs4/5, independently
of the saved old show6CoupledValveGear=false. Disabling the new setting and reapplying
restores old behaviour; other six-coupled layouts keep the old global show6 toggle.
No unselected stock car/prefab/shared material is edited by this new geometry path.

New stable appended IDs34=s260(2-6-0 Mogul),35=s240(2-4-0),36=s222(2-2-2 Giant-driver
clearance prototype); SupportedCount37. Original ID0 remains s440; do not activate
the old commented s240=0 line. Existing original standard helper remains0-30 for
historical tools; IsConventionalId includes the new IDs, active save/radio paths use
IsSupportedId. New260/240 reuse Show6/Show4Drivers plus one leading axle/no trailers.
Their retained native physical axles/PoweredWheel anchors align to the visible
right-side driver transforms before native axle-array/physics commit. New normal
choices default true in the random pool; total default ordinary pool33. Random
spawning still defaults off; giant222/articulated/404 choices remain separate opt-in.

WheelRearranger.Additional.cs giant222: default2.8m tread diameter, normal UMM slider
2.1-3.6m, finite/clamp enforcement on apply. Reapply after adjustment. It creates
only two GameObjects/MeshFilters/MeshRenderers plus the unchanged LateUpdate rotation
follower, using shared native flanged-wheel mesh/material. No Collider/Rigidbody/
PoweredWheel clone or enlarged native body collider. Parent drive frames retain
unit magnitude/mirrored X; radial renderer scaling preserves gauge width and moves
the tread centre by radius delta to retain rail height. Source third-wheel animation
drives angle; prototype centres are independent, so resizing does not cause orbit.
Original drivetrain meshes/unfinished rods/calipers are hidden, while Transform
hierarchy/Animators and all six oilcup providers remain active. Only native axle3
is powered, reindexed0; spark1 is moved to its contact and other spark pairs hidden.
Single leading/trailing small axles give total3. Native force/radius/RPM/adhesion
adapter is reused, with unchanged boiler/cylinder calibration and mass. This is a
clearance prototype, not calibrated final handling or rigging. Giant visual wheels
can visibly intersect body/equipment without generating wheel collision forces;
native body collision still exists. Flange outer diameter exceeds selected tread
diameter. No giant LOD/rod redesign or native body cutouts added. Diameter is a
global reapply setting; saved data retains arrangement identity, not per-car diameter.
SuspendAdditionalGeometry precedes every prepared/stock snapshot restore; Dispose
destroys only owned visuals, never shared native meshes/materials. Native wheel
Transform references restore through the existing GeometryState.

Stage2RuntimeChecks now covers37 entries. Prototype fields report configured tread
diameter, native radius consistency and zero descendant colliders; they are not a
measurement of outer mesh diameter or triangle clearance. Normal selection needs
no structural button. Test runner still requires two stationary STOCK S282s.

Validation, all passing (managed geometry tests are not Unity/game acceptance):
- Native B99-reference1.4.4 Release build:0 warnings/errors.
- Pacific/Hudson actual-source fixture:29,970 assertions across96 native cutoff-clip
  poses and1,344 native dry-pipe vertices, including both LOD supports, signed affine
  mapping, endpoint extrema, source immutability, reuse/restoration/disposal and
  optional failure paths. build/pacific-hudson-valve-gear-validation/validation.json;
  evidence/pacific-hudson-valve-gear/native-animation.json contains native samples.
- Additional actual partial + native rotation-follower fixture:1,891 assertions,
  including resize2.1/3.6/2.8/2.1, rail-centre pose, rotated bogie alignment, native
  providers/animators, no component cloning, dense sparks, restoration/disposal and
  second-car isolation. Many are repeated transform assertions, not independent
  game scenarios. build/additional-arrangements-validation/run-20261018-210421-901/.
- Actual catalogue/settings/save-policy fixture:1,340 checks with37 ID roundtrips.
- Compiled integration:120 checks, original0-33 IDs stable, appended routes34-36,
  optional gear wiring, minimal new visual components/no extra simulation, matching
  native targets, unchanged ConventionalPhysics/PoweredWheelRotater IL.
- Native-algorithm physics/explosion fixture:286 checks/28 transitions/11 explosions;
  extended to one powered axle. Actual adapter source unchanged from1.4.3.
- Rolling/brake audio:198 assertions/33 axle transitions incl total3,10 old-cache
  failures reproduced; coupling:608 assertions incl four37-entry sweeps.
- Final source hash receipt, package/root/license/backup/settings/native integrity
  audit pass. No source changed after the tested candidate was built.

Installed/candidate/ZIP DLL SHA256:
F072913235E6C500B81044218F312D6B3AE926FFE263CD731757C156A969AEBE
ZIP: C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.4.4-Test/
RearrangedS282-B99-1.4.4-Test.zip
ZIP SHA256:49F6FC104F0D0BFF607901A12016859852B74FD2494CC5718E069F02A0CE83A8
34 packaged files/56 source hashes;14 original credit/license/notice files match
the audited1.3.3 package byte-for-byte. Original drivetrain bundle unchanged.
Build receipt and package-audit.json: build/runtime-trial-1.4.4/.
Previous installed1.4.3 preserved at installed-backup-20261018-211147, DLL SHA
5F6D61E2968A07E5CC60D49395DCE2C876D4E662BBFB7F78189F04DC6230331E.
Existing Settings.xml and installed native Assembly-CSharp preserved, as are the
protected1.3.3/1.3.6 baselines. No game launched, saves/other mods edited or upload.

James tests live Unity rendering, cutoff/reverse, pipe socket seating, near/far
appearance, actual oilcup interactions, driving/braking and save/reload. For222,
try2.1/2.4/2.8/3.2/3.6m tread diameters, reapply stopped/regulator closed and record
the first body/frame/equipment overlap. Test stock/new/articulated transitions and
second-car isolation. RUNTIME_TRIAL_TESTING.txt has the ordered current checklist.

## Historical 1.4.3 restoration trial installed, 18 October 2026

CURRENT: James requested restoration of added-axle exploded-model/material treatment
and the original 4-0-4 Drivers not found. Both are implemented, packaged and installed
as 1.4.3. All original enum IDs 0-33 are now selectable. This does NOT certify game
acceptance or restore the two other disclosed parity differences (custom stock
appearance and the old derail-threshold transpiler). No new locomotive designs.

Native-first evidence: installed B99 ExplosionModelHandler source and the actual
resources.assets LocoS282A serialized configuration were inspected, plus Car Changer's
existing explosion integrations. B99 replaces only an exploded boiler-tubes
placeholder; the S282 body/running gear uses materialSwaps. There is no replacement
stock drivetrain/body prefab to recreate. Do NOT revive Spawner.ExplodeDriveAxles or
the obsolete FixExplodedModel/index1/static guard. Native source and targeted binary
asset probe/results: build/b99-inspection/ExplosionModelHandler.cs,
inspect_explosion.py, native-s282-explosion.txt. The initial broad typetree attempt
could not deserialize stripped custom MonoBehaviour fields; the final probe checks
the exact MonoScript class and parses the 316-byte handler payload completely.

New B99ExplosionMaterials is one plain per-car registration owner, no MonoBehaviour
or Harmony hooks. It finds the existing body's material-swap entry by renderer
ancestry, copies the per-car array and appends one initialized native material-swap
entry. Existing entries and their lazy caches are untouched. It seeds inactive
original body gear and registers generated MeshRenderers (including inactive LODs)
after successful arrangement commits, excluding owned Delta/effects presentation.
New articulated parts are discovered after their lazy creation; repeated conversion
does not duplicate entries. Native HandleExplosionModelChange and repair restore
exact material references; no shared Material properties or prefabs are mutated.
Seeding inactive original drivers matters if first exploded as a 4-0-4: native lazy
discovery otherwise misses all original drivers for later powered arrangements.
The native geometry/constraints remain in place during explosions. No new wreck
mesh authoring, separate physics/animation controller or exploded-body clones.
Manual switching now requires a repaired locomotive, matching the pre-existing
automatic-load condition. Already-exploded saved choices remain pending until
native repair and other safe-switch conditions permit conversion.

4-0-4: catalogue count34, stable ID33/name retained, leading/trailing geometry reused,
ShowNoDrivers now called by the active geometry branch with B98 sim writes excluded.
Four carrying axles, no powered wheels. B99PhysicsState supports the explicit zero
case without weakening the positive-driver friction formula's guards. It preserves
slide friction and rolling/mass allocation, disables only the native DrivingForce
component, clears its stale force and zeroes native powered-axle inputs. The optional
engine-braking reader is detached while unpowered to avoid native force/0; its exact
Port reference and original DrivingForce.enabled are restored on powered selection,
stock, rollback and pooling. Native boiler/auxiliary/brake simulation is retained;
no cylinder dimension/cutoff change or custom force solver. Shared type data unchanged.
Existing native PoweredWheelsManager empty-array iteration/save/repair was inspected.
Settings adds spawn404=false; manual selections/save metadata accept33; random
defaults remain the31 conventional choices. Stage2RuntimeChecks now runs34 entries,
captures native traction enable/engine-braking reader state, checks the zero-driver
state and material registration. It does not explode locos or prove game visuals.

Validation, all passing:
- B99 native-reference Release build: 0 warnings/errors.
- Validate.RestoredFeatures.ps1:257 assertions,24 transitions,11 explosion/repair
  cycles. Executes actual B99PhysicsState, B99ExplosionMaterials, ShowNoDrivers and
  installed native ExplosionModelHandler/DrivingForce algorithms plus wheelslip
  properties/reset, with visibility changes only. Covers extreme torque/no traction,
  zero-driver engine-braking safety, exact stock references/coefficients/restoration,
  second-car isolation, hidden drivers, inactive LODs, late rear parts, repeated repair
  and pre-existing native caches. Managed Unity/entity/dispatch stand-ins, not Unity
  scene/rigidbody integration or rendering. Evidence: evidence/restored-features-tests,
  build/restored-features-validation/validation.json.
- Random/catalogue/save actual-source fixture:1239 checks incl ID33 roundtrip/opt-in.
- Compiled/native integration:42 checks. B99PhysicsState is deliberately changed;
  its old byte-for-byte comparison is replaced by executed transition tests, while
  existing conventional conversion-math/rod methods still match the earlier binary.
- Coupling:560 assertions including four34-layout sweeps; rolling/brake audio:136
  assertions/22 transitions. Those source helpers are unchanged.
No game launched, saves modified, RF work performed, other mod edited or upload made.

Installed/candidate/ZIP DLL SHA256:
5F6D61E2968A07E5CC60D49395DCE2C876D4E662BBFB7F78189F04DC6230331E
ZIP: C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.4.3-Test/
RearrangedS282-B99-1.4.3-Test.zip
ZIP SHA256: A1EADD85C59BBD5902321DE22DA767B054733C7AFF4B8A050C452DCD66E7A6E4
34 packaged files,54 source hashes, original drivetrain bundle and licenses/credits
retained; no settings/log/diagnostic/PDB files. Final build/install receipt and package
audit: build/runtime-trial-1.4.3/. The REAL previous1.4.2 backup is
installed-backup-20261018-203755, SHA C8B7BD5C10C205402188562FEA8D1D4E922F2506D348C3C79485CE528C00D2D4.
The later203826 backup contains intermediate1.4.3 before a UI label correction.
Protected1.3.3 DLL/ZIP and1.3.6 ZIP retain their documented hashes. Assembly-CSharp
SHA remains CF00E7C8CECB1A30BA93AD8DEC926090FFC9CB876365027020F8C3BC64F1D0B4.

User test: restart; 4-0-4 selection/no propulsion/towing/brakes, saved identity,
stock/powered recovery; explode4-0-4 FIRST, repair, select2-12-2, explode/repair,
then lazily create both articulated layouts and repeat. Inspect near/far burned
parts, normal material restoration, active wheel counts and second-car isolation.
RUNTIME_TRIAL_TESTING.txt contains the ordered disposable-sandbox checklist. Game
acceptance is outstanding; neither older structural passes nor managed tests prove it.

## Historical feature-parity clarification before new designs, 18 October 2026

James asked whether EVERY original feature is now ported before starting new
features. Read-only comparison against upstream HEAD README/source and current
active build paths: do not claim literal100percent parity. All33 original powered
arrangements are implemented (31 conventional plus2 original duplexes deliberately
changed to articulated), along with random choices, native per-car persistence,
style/valve-gear settings and the listed B99 fixes. Runtime acceptance of the new
articulated/audio work remains outstanding; implementation is not a game pass.

Explicit remaining legacy differences/gaps:
- ID33 zero-driver4-0-4 novelty remains unavailable.
- Selecting stock2-8-2 restores the native snapshot; upstream's customised stock
  Mikado appearance/settings path is not reinstated for that stock selection.
- Original ChangeDerailThreshold transpiler is not registered in the active B99
  Main branch. Native B99 handling/axle physics is used; calculating/logging
  derailModifier does not mean the legacy arrangement threshold is applied.
- Upstream FixExplodedModel() adds extra axle roots to explosion material swaps,
  but its only call is in the excluded legacy SwitchWheelArrangement branch.
  Custom exploded-model/material presentation parity is not complete/certified.
  Do not confuse this with disabling native damage or the new native rear engine's
  tested damage/save-state handling.

These are disclosed remaining parity items, not an invented prerequisite to new
design work. James has expressed interest in moving on; no new designs specified
or implemented by this audit. No source/build/install changes; installed1.4.2
remains the same. Own new designs/three-cylinder variants are still future work.

## 1.4.2 native brake-audio fix installed, 18 October 2026

James supplied a beta tester's two Player logs, brake video and F4 screenshot from
C:/Users/james/Downloads. They identify Rearranged1.3.6, RF1.13.4, B99build2702,
Utilities1.1.2. Player(1).log is an EXACT1,852,218-byte prefix of Player(2).log;
one cumulative session, not two tests. Larger log SHA256:
88EEFEE4FA132D1BE06CE87C2B5946246595B137C9FE4F4FE95D51364A3EF4BB.
Evidence notes: evidence/thomas-followup-20261018/BRAKE_LOG_FINDINGS.md,
F4_FINDINGS.md, OVERSPEED_LOG_FINDINGS.md; decoded video frames/overview in video/.
Frames establish multiple locos/states, not an independently heard missing hiss:
AAC is present, but this model runtime cannot listen to audio input. Do not claim
audio listening or a live game reproduction. Original downloads remain unchanged.

USER STEERING: James will recommend not using Realistic Firing and requested
continued fixes for unrelated issues. RF-specific compatibility/overspeed work is
set aside. Do not modify or investigate RF further without a renewed request.
The general passive failed-tick diagnostics already prepared remain useful and
are included. No RF code, settings or installation were changed; RF-disabled
testing is a recommendation, not an automatically applied local setting.

CONFIRMED native brake-audio defect: larger log contains3,247 rolling-module
IndexOutOfRangeExceptions. Reporter/native Assembly-CSharp MVID matches exactly;
offset0xc4 accesses lastJointStep[i][j]. Changing physical axle counts left this
cache at the old per-bogie sizes. The original mod's ResetJointSoundValues call
was in the old build-gated branch; the active B99 conversion missed it. Native
S282 audio updates Rolling before Brakes with no per-module catch, so this error
prevents brake-audio updates while physical brakes can still work. No-JointsSpan/
LOD gates explain intermittent indexing. This supersedes the old vague modstack
or geometry-snapshot audio hypothesis. Exceptions lack a car ID, so do not assert
which locomotive threw every instance or claim an audible runtime pass.

Small native fix: new WheelRearranger.Audio.cs refreshes exact-owner initialized
CarRollingAudioModules under car AND detached interior, deduplicated, via existing
ResetJointSoundValues. Calls follow final axle/physics commits in
TrySwitchConventional and stock/rollback/pool restoration. Native Initialize owns
late audio creation. No new audio controller, hook, clip or custom cache solver.
Actual helper plus native reset/update/dispatch fixture passed136 assertions across
22 transitions, reproducing6 original failures and verifying brake-update recovery.
Evidence: Validate.RollingAudio.ps1, build/rolling-audio-validation/validation.json.

F4 screenshot clarification: circled WATER/COAL boxes are boiler/firebox level
bars, whose numeric text is intentionally empty. Tender quantities30.0water and
10.0coal are visibly present on the right. Native prefab does include fill bars;
persistently missing fill remains a valid separate unresolved symptom. RF glass%
is not the same raw native boiler indicator range. No speculative HUD patch.
Check native bars with RF disabled before extending this investigation.

The later0-8-0 infinite-steam run has6,413 RFInjectorRig.StepOutlet nullrefs
escaping Boiler.Tick before engine refresh. Native physics can reuse old positive
torque independently. This is a source-supported HYPOTHESIS for that run, not a
confirmed overspeed cause; no speed/RPM/torque trace or exception car IDs provided.
RPM input may still update while crank phase/chuff/torque outputs freeze. Infinite
steam is explicitly reported for this new run only, not retroactively for400+km/h.
Utilities also has255 missing-field errors; no third-party workaround implemented.

General diagnostic gap corrected: original Update postfix missed failed ticks.
Same target now uses a finalizer which captures normal/fault completion and
returns the EXACT original exception. Schema2 gains simUpdateFailed and bounded
simUpdateFault(type/message),200/512 chars, retaining10Hz and off/no-I/O behaviour.
Diagnostic I/O/logger failures cannot mask the original fault. This changes no
physics/ports and suppresses no native errors. It samples faults, not an exhaustive
exception counter. Actual-source fixture passed81 checks (previously53), including
exception identity, normal/off/throttled paths and I/O+logger failure. Report:
build/power-diagnostics-fault-validation/run-20261018-192654-294/validation.json.
PowerDiagnostics source hashAB8E941F2EEB6E6896BE20E8C0CF30AC90F8C4F31296CCD124008DF169F7222E.

Installed1.4.2DLL SHA256:
C8B7BD5C10C205402188562FEA8D1D4E922F2506D348C3C79485CE528C00D2D4.
Desktop ZIP: C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.4.2-Test/
RearrangedS282-B99-1.4.2-Test.zip.
Final ZIP SHA256:71D6AEF23D54CF12316F044AB6AF3EF6F2158D2CB4994AE39DAD795D9FE93A37.
Receipt: build/runtime-trial-1.4.2/build-receipt.json, runtimeValidated=false.
Previous1.4.1 installation is in installed-backup-20261018-193023 in that folder.
Latest193225 backup is the intermediate1.4.2 before the native-only doc update.
Build.RuntimeTrial default1.4.2. Native reference build0warnings/errors;48 compiled/
native integration checks pass against final DLL (build/runtime-trial-1.4.2/
integration.json), including native reset calls, call order and finalizer hook.
Prior native physics/rod methods unchanged by IL comparison. Existing chain/hose,
rods, Delta, both articulated arrangements and save/random features retained.

Audit passed: installed/staged/archive DLL+bundle match, all53 C# source hashes
match receipt,34 files under one UMM root, all27 licence/credit/notice/exporter
files identical to seed. No captured user data/logs/media/settings/game DLLs.
Compiler CodeView debug paths remain embedded (generic B:/GitHub repo and vendor
C:/sources/cecil); no PDB is shipped. Do not claim literally zero absolute paths.
Final doc-only repack verified all4 installed/staged/archive manuals match and
recommend RF-disabled native testing. No further production changes after tests.
No game launch, save changes, external message, upload or Git commit. Runtime
brake listening, lack of new rolling errors and native HUD fill still need tests.

## 1.4.1 coupling/audio trial installed, 18 October 2026

James relayed3 issues from the large-stack/overspeed reporter: sometimes missing
F4 coal/water quantities, sometimes silent independent/train brake release, and
front chain/hose pushed into the frame on converted S282s. Version and whether
this starts on spawn or after switching are explicitly UNKNOWN. No new reporter
log/clip/reproduction. Do not treat James's old local logs as reporter evidence.
Detailed native traces, hypotheses, validation and next observations:
evidence/beta-reporter-three-issues-20261018/FINDINGS.md.

CONFIRMED published1.3.3/current code defect: car snapshot excludes DV's detached
interior. Native VisualCouplerInit.chain/hoses mount roots live there. Each
no-leading MovePilot(-.47m) affects them, but prepared/stock geometry restore
resets only the physical pilot/anchor. currentWA is reset to stock, so the old
positive offset undo is skipped. Seven choices accumulate3.29m rearward drift.
GeometryState now additionally captures/restores ONLY native front chain/hose
mount localPositions. Keep native MovePilot, IK, coupling state, rotation,
activity and parenting unchanged. Structural JSON captures mount positions too.
Native chain visibility re-enable can reset its cached mount; check walk-away/
return manually before extending into any new coupling/visibility workaround.

Separate1.4.0 defect corrected: ArticulatedEffects discovery now scans both car
and detached interior roots, deduplicates controllers and requires exact ready
car/SimulationFlow ownership. This fixes missed already-initialized articulated
rear audio readers. It is not a diagnosis of the standard brake-audio report.
Native brake sounds read actual exhaust/charge flow beneath separate interior,
not wheel RPM/chuff ports. F4 uses separate interior native Indicators; no
confirmed Rearranged cause for either intermittent report. No speculative fixes.

Validation: actual mount helper + native movement model reproduces old drift,
passes544 checks including four33-layout sweeps/stock/pool-style restoration and
unchanged IK/parent/activity/rotation; actual audio discovery/ownership methods
pass9014 assertions/303 scenarios with component-tree stand-ins. Native-reference
build0warnings/0errors;40 compiled/native integration checks pass. These are
OFFLINE checks, not a reporter reproduction or actual game/audio/IK pass.
Reports: build/front-coupling-validation/validation.json;
build/articulated-effects-validation/validation.json;
build/runtime-trial-1.4.1/integration.json. Prior engine/geometry/rod fixtures
remain applicable to unchanged source; no repeat gameplay validation is claimed.

Installed1.4.1DLL SHA256:
40A0FA7BD3684DD9F14BB1CC6011FA0C39783ED5C7CBFC6B9CBA51B945AD1483.
ZIP: C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.4.1-Test/
RearrangedS282-B99-1.4.1-Test.zip.
ZIP SHA256:F824E515DC4BDA7F335D1E84671E3AC56986D629D6AF6CF36C39E807F908FF39.
Receipt: build/runtime-trial-1.4.1/build-receipt.json; runtimeValidated=false.
Previous1.4.0 installation backup: build/runtime-trial-1.4.1/
installed-backup-20261018-092932 (DLL793DEF2A...730D0E).
All31 conventional + both articulated choices retained; runtime instructions/
test-status docs updated. Restart and retest coupling swaps/stock/walk-away and
both articulated engine sounds. Other mods, saves and public ZIPs untouched.
No game launch, Git commit, upload or external message. Build.RuntimeTrial default
is now1.4.1. Earlier entries below describe historical state and archives.

## 1.4.0 combined articulated trial installed, 18 October 2026

James requested BOTH original two-driver-group arrangements together for his
in-game test, overriding the earlier one-at-a-time prototype plan. Implemented
31=2-4-4-2 Articulated and 32=4-4-4-4 Articulated alongside conventional IDs0-30.
No rigid intermediate, new own designs or zero-driver novelty in this trial.
New designs follow after James tests these two. The research/estimates below are
historical and must not be mistaken for outstanding implementation work.

Native-first decision: inspected/reused L74ArticulationPolish.cs from the tested
Heavy Mallet. Native DV bogies retain all four PoweredWheel components as direct
bogie children. Their presentation anchors follow the engine frames. A native
PositionConstraint holds the rear pin; a native AimConstraint follows Axle_F.
No new Rigidbody, custom curve solver, ECS traction/slip group or compound receiver.
Both groups use accepted native shared traction/RPM/slip. Split only the existing
continuous rendered subframes at the measured pin; preserve UVs/material groups.
Whole front gear, cylinders, suspension, brake fittings, oil lines, sparks and
named cylinder walk/item shells move together. Rear frame stays boiler-fixed.

ArticulatedSimulation prepares a per-car native graph before SimController builds
its one flow/save owner. The unchanged main engine plus gated native rear engine
feed typed native torque/intake/exhaust sums; both steam demands reach the boiler.
Dormant rear adds no steam/torque/wear and retains damage/save state; native repair
is observed while dormant. Old saves receive an empty rear state, never a false
native cylCracked key (presence itself means cracked). S282 body/type guard leaves
L74 and other CCL vehicle graphs alone. Rear capacity is a conservative
source-informed native equivalent, not an exact B98 or historical compound claim.

ArticulatedEffects owns rear native chuff/cock readers and authored particle
copies, uses actual rear ports, and restores/deinitializes ownership on switching,
controller unload, pool and deletion. Both water drips and cylinder-crack outlets
follow their engine; the rear crack outlet uses its actual rear crack-flow port.
Shared chimney pulses keep native main pressure response with rear-pressure gate.
No separate chuff plugin changes/install: MultiCylinderChuffFix remains its prior
installed version. Existing six native oilcup circuits/providers stay functional;
rear shares native lubrication, with no separate rear refill circuits added.

Saved arrangement/native radio selection supports both; optional random toggles
for them default off. Diagnostics schema2 adds engines[] with per-engine crank,
chuff, torque and steam flow while preserving old top-level main metrics. Optional
structural test covers all33; James does not need to run it to try both manually.
Prior conventional physics and LateUpdate rod methods remain byte-equivalent IL.

Build/package/install: Build.RuntimeTrial.ps1 -Version 1.4.0 -CandidateDirectory
build/articulated-candidate -Install. Final DLL1.4.0.0 SHA256:
793DEF2A35DF90F344AA7649DA00253F27CFB71D088324267239642B6E730D0E.
Installed into B:/SteamLibrary/steamapps/common/Derail Valley/Mods/RearrangedS282.
Desktop ZIP: C:/Users/james/Desktop/Derail Valley Mods/
RearrangedS282-B99-1.4.0-Test/RearrangedS282-B99-1.4.0-Test.zip.
ZIP SHA256: 192BBBE213B6F63F801EBE7A91340C87B87C11CF270EB93CCFFB2412D7EFDBEE.
34 files under one RearrangedS282 root, including original assets/s282_drivetrain
(SHA256 44A1B9EAE0DDA58BE97B9AEDF3877522FBFFAEC060FE02A8385158E095BDB22D).
Original MIT, credits, notices, 11 licences and 13 exporter tools byte-match the
audited1.3.3 seed. No settings/logs/OBJ/game DLLs/private paths in the ZIP.
Receipt: build/articulated-candidate/build-receipt.json; runtimeValidated=false.
Original1.3.6 installation backup: installed-backup-20261018-021652 in that folder
(DLL89F99281247B67B1EB806465AE6C681F73620BE9CF93ED237CBA0D581FCDC538).
Final rebuild backup021945 contains the intermediate1.4.0 trial, not1.3.6.
Protected1.3.3 DLL/ZIP and1.3.6 Beta2 ZIP hashes rechecked unchanged.

Validation: native-reference build0warnings/0errors;40 actual native engine
constructor/Tick/port/save checks;31 actual-source graph/lifecycle adapter checks;
3,947 actual-clipper assertions/205 partitions with Unity mesh/vector stand-ins;
53 diagnostic checks;1,233 catalogue/random/save policy checks;40 compiled/native
metadata integration checks;6,720 simulated rod poses plus compiled IL inspection.
The final integration and rod reports match the installed final DLL hash.
Evidence: build/articulated-simulation-validation/native-run-20261018-021247-745/;
build/articulated-geometry-validation/validation.json; build/articulated-validation/;
build/random-lifecycle-validation/validation.json. Independent native init/save
and final package audits found no material blocker. This is OFFLINE validation,
not actual Harmony dispatch, native constraints evaluation or a game driving pass.

Runtime acceptance belongs to James's combined test: curves/reverse/clearance,
gear/outlet alignment, sound balance, stock switching, save/reload, pooling/deletion,
oilcup interaction and second-car isolation. Fused native boiler/body collision
hull remains fixed; only named cylinder shells move. Frame split is uncapped.
Realistic Firing overspeed remains unresolved; no claim of an overspeed fix here.
RUNTIME_TRIAL_TESTING.txt and ARTICULATED_TEST_STATUS.txt ship in the mod folder/ZIP.
No game launch, save changes, commits, uploads or modifications to other mods.

## Revised requirement: every two-driver-group layout articulated, 18 October 2026

James explicitly changed the plan: he does not want the original duplexes restored
as rigid engines. ALL arrangements with two driver groups must be articulated,
including 2-4-4-2 and 4-4-4-4, from the first prototype. Use the tested L74 method.
Historical descriptions of the original rigid implementation below are evidence
about the asset donor only; they are not the target or an intermediate milestone.
Also add our own multicylinder variants in rigid and articulated forms. Rigid
variants can have one coupled driver group with three/four cylinders; articulated
variants have two engine groups. State cylinders per engine and per locomotive.

Updated evidence/full-arrangements-research-20261018/FEASIBILITY_AND_PLAN.txt in
place. First milestone is articulated2-4-4-2, provisionally3-5developmentdays.
Both original two-group layouts articulated/fullcataloguebeta approximately
8-15days total plus gameplay iterations. The old1-3/5-10day rigid-first estimates
are superseded. A new2-6-6-2 family follows on the shared articulated foundation.
Ownsix-cylinderarticulatedoption may use2nativeN=3engines (3+3) after native3cy
mesh/phase/audio is proven; no generic one-engineN=6 assumption. Actual variant
selection/details remain planning, not implemented work.

Concrete extra work: whole engine assembly follows measured hinge/aim, including
cylinders/gear/rods/visual anchors/oil/drain outlets and moving collision; joints
for pipes crossing frames. Preserve native bogie contact-axle ownership/discovery.
CurrentGeometryState does not snapshotparent/siblingownership, so articulated
switch/rollback/stock/pool restoration must add explicit hierarchy and owned
constraint cleanup. Curve/reversecurve/points/clearance checks are acceptance
criteria for every two-group layout. Existingacceptednative traction/slip method
remains the base; no new independentgroup/ECS orcompoundreceiver prerequisite.

Documentation update only. No implementation, build, install, game launch or
changes to L74/Derailroader/chuff source or installed1.3.6 in this turn.

## Full catalogue and multicylinder research, 18 October 2026

James requested research into all original arrangements including duplexes,
Mallet/articulated additions, new multicylinder/chest meshes and integration with
his chuff fix. Research report:
evidence/full-arrangements-research-20261018/FEASIBILITY_AND_PLAN.txt.
No new runtime implementation, build, installation or game launch in this pass.

IMPORTANT CORRECTED DECISION: James explicitly confirmed that he tested the Heavy
Mallet in game and its slip, adhesion, power and articulation worked very well.
Use that accepted implementation as the native reference for the base port.
Codex initially elevated independent driver-group slip into a prerequisite James
had not set. This assumption was withdrawn. Although native source shows one
traction/slip group, that is not evidence the tested behaviour is unacceptable.
Do not repeat this tangent by requiring custom ECS physics or a true compound
receiver before restoring the arrangements. Further detail is optional and needs
a demonstrated problem or explicit requirement. Reuse L74's native graph,
typed torque/intake/exhaust sums, existing adhesion and constraint articulation.

Confirmed catalogue: IDs 0-30 conventional, 31=2-4-4-2 rigid duplex,
32=4-4-4-4 rigid duplex, 33=4-0-4 zero-driver novelty; all 34 were selectable.
2-6-6-2/2-6-8-0/4-6-6-4 were commented ideas, not finished original Mallets.
Current zero-powered path rejects an empty set; restore novelty deliberately.
Original compiled drivetrain bundle, CAD/Blender/prefabs/animations are retained.
Its editable Unity mesh/GUID/material dependencies are incomplete: test existing
bundle first; existing runtime OBJ importer may suffice for new static chests.

Native B99 explicitly supports three cylinders with 120-degree lead/six events,
making a distinct three-cylinder 4-12-2 a useful first new profile. Constructor
caches arrays, area, volume, phase and chuff count: do not just mutate public
numCylinders/bore/stroke after construction. Safe per-car native definition and
activation/switching is the first technical spike, preserving stock snapshots.

Chuff source/candidate0.2.0 found at C:/Users/james/Desktop/Derail Valley Mods/
Leader/plugin/MultiCylinderChuffFix. Installed remains0.1.0. Candidate matches
exact native event-port ownership, uses matched native Hz/count and adapts running
loops;106fixture cases/1560loop checks recorded, actual Unity audio unverified.
It does not create/register readers, phase maps, particles or drain outlets.
Our future integration must own/deinit secondary readers once per audio instance
and use actual per-engine events, not summed integer CHUFF_EVENT counters.
Do not install/change the separate chuff project during source research.

Suggested delivery: original2-4-4-2 prototype1-3development days; bothduplexes/full
originalcatalogue beta5-10days total plus gameplay iterations. Actual3cyprototype
another2-4days plus art/polish; firstL74-style articulated familyanother3-7days
after commonfoundation plus curve/clearance tests. These are provisional effort
estimates, not elapsed guarantees. True compound receiver, independent slip
groups, custom4/6cyphasing or triplex are optional separate scope. RFoverspeed
remainsunresolved; RF first-engine-only superheat attachment is a multi-engine
compatibility check, not a diagnosed cause. Keep baseline/native and RF-on tests.

Installed1.3.6DLL andBeta2ZIPunchanged. No saves, L74, Derailroader, chuff code,
Git commits, external messages or uploads changed/sent by this research.
The Desktop ZIP was independently renamed to Rearranged S282 B99 Fork 1.3.6b.zip
in its existing Beta2 folder; hash still matches the canonical Beta2 ZIP above.
Research did not perform the rename. Use the actual filename for future links.

## 1.3.6 Beta 2 prepared for James's upload review, 18 October 2026

James requested an explanation of the tests and confidence plus a UMM/Nexus-ready
ZIP to consider uploading. Prepared locally; nothing uploaded or published.
Package.RuntimeBeta.ps1 repackages the existing hash-verified 1.3.6 trial ZIP,
without rebuilding or changing the installation. New player README, changelog,
test-status document, updated optional-mod credits and companion Nexus draft are
under release-copy/1.3.6-Beta2. The old 1.3.3 release copy and seed are unchanged.
UMM numeric version remains 1.3.6; Beta 2 is the release label. DisplayName now
says Conventional Beta, with original author and JimTaplin credit retained.

Canonical ZIP: release/1.3.6-Beta2/RearrangedS282-B99-1.3.6-Beta2.zip.
Desktop copy: C:/Users/james/Desktop/Derail Valley Mods/
RearrangedS282-B99-1.3.6-Beta2/RearrangedS282-B99-1.3.6-Beta2.zip.
ZIP SHA256: 0B2E1B36BA525D0BA38A7140E03F37893D163A972261CF7A4AD1656197847440.
DLL remains 89F99281247B67B1EB806465AE6C681F73620BE9CF93ED237CBA0D581FCDC538,
matching installed 1.3.6. Archive is 1,638,554 bytes with 34 files under the
single RearrangedS282 root. Original MIT, 13 exporter dependencies and 11 licence
files byte-match the audited 1.3.3 seed. No game assets, logs, settings, personal
paths, diagnostic output or Nexus draft inside the ZIP. Independent final audit
also passed. CHECKSUMS.txt, release-manifest.json, TEST_STATUS.txt and the Nexus
upload draft accompany the Desktop ZIP; upload only the ZIP as the mod file.
Explorer was launched with the ZIP selected; the Nexus text tab was queued.

This is packaging-ready for a clearly labelled testing beta. No new 1.3.6 game
validation is claimed. Explained 6,720 rod poses as 56 scenarios x120 frames,
actual source with Unity stand-ins plus installed IL inspection, rather than
6,720 in-game tests. Good technical confidence in correcting the phase lag, but
no defensible probability or visual confirmation of the original symptom yet.
Delta's 129 checks also use stand-ins; actual hooks/render/save/delete await game.
The earlier in-game structural pass belongs only to 1.3.3. Realistic Firing
overspeed remains unresolved, with diagnostics included. No steam-power fix,
speed cap, duplex support, new build, install or Git operation was performed.

## Installed 1.3.6 rod fix verified, 18 October 2026

James asked whether the first beta report (2-12-0 rods separating from the last
two axles at high speed) is addressed in this version. Inspected the actual
installed 1.3.6 DLL, SHA256
89F99281247B67B1EB806465AE6C681F73620BE9CF93ED237CBA0D581FCDC538.
The helper has LateUpdate, no Update, and copies localRotation as a quaternion.
Its compiled method matches the original 1.3.4 rod candidate. SetupDrivers binds
all four added wheels: fifth/sixth left follow fourth left, right follow right.
Independent source review found no competing added-wheel pose writer.

Validate.RodTiming.ps1 now accepts an assembly and report path. Against the
installed DLL it passed 6,720 source/stand-in frame-sequence checks at 20, 60,
100, 120, 200, 376 and 462 km/h, 20/30/60/144 fps, both directions. The old
Update helper lagged in all 6,720 moving poses; LateUpdate matched all poses.
Report: evidence/beta1-high-speed-rod-report/installed-1.3.6-validation.json.
These checks establish inclusion and frame-sequence logic; extreme speeds only
exercise synchronization mathematics. They do not prove actual Unity scheduling
or rendered rod attachment. No new 1.3.6 in-game visual retest is available;
latest inspected log loaded 1.3.5 and structural report predates this version.
James still needs to inspect both sides of a fast 2-12-0, ideally also 4-12-2,
under steady running and wheelslip. No DLL, package or installed file changed
during this verification, and no reinstall is needed.

## Delta compatibility1.3.6 installed for testing,18 October2026

James authorized fixing Delta trailing truck compatibility and reinstalling.
Implemented inside existing RearrangedDLL; optionalreflectionintegration with
S282ModelTweaks1.1.0/DVCarChanger1.5.4, no newharddependency, no thirdpartymod
DLL/bundle edits or shipped meshes. MainexplicitregistersDelta bridge. Package
LoadAfter includesGauge,DVCarChanger,S282ModelTweaks toensuretypesloadedfirst.

The bridge intercepts exactDeltaTrailingTruckAxles only. NativeCarChanger
baseapply/materials/Config/save/repaint/remove lifecycle retained. SMT's own
whole-bogie swap/reset bypassed, preventing6->5poweredregistration and5->6state
arraycopy failure. NativebodyHideTransforms suppressed onlyforDelta_body within
scopedbaseApplyprefix/finalizer, so hiddenpart restoration nevercontaminatesstock.
NewDeltaTrailingTruckVisuals render-onlycopies existingloadedDelta wheel/frame
ontoONEactiveunpoweredrearaxle; wheelinheritsnativeaxlespin,framefollowsAxle_R.
Sourcewheel.459m matchesnativeWRCradius byYZscaling, gaugeXpreserved. No axle,
poweredstate, physicsports/radius/RPM edits.0or2trailingaxles suppressDelta
presentation butretainCarChangerselection. Switchingbackresumesgraphics.
Clear/Suspendrestoreoriginalrendererenabledand4nativeLMSbodyactiveflags;
inactivecopiesdetachedbeforedelayedDestroy. Allownedbody/graphicsmarkedand
excludedfromGeometryState snapshots. RearrangerSuspendbeforeconversion and
Refreshfinally(success/rollback); poolclearsgraphicsbeforenativestockrestore.
ClearownerusesReferenceEquals sodeadoldowner cannotclearanewbinding. Cleanup
contained/idempotent duringearlydelete,remove,repaint,OnDestroy;explosionhide/
unexploderefresh included. NativeaudioearlyreturnfollowedbyoldDeltaexception
explainsreportedquietghost, thoughreporterstacktracewasnotavailable.

Files: DeltaTrailingTruckCompatibility.cs,DeltaTrailingTruckVisuals.cs;
Main.cs/WheelRearranger.Conventional.cs integration;Build.RuntimeTrial.ps1
versiondefault1.3.6+versionedoutputfolders/optionalLoadAfter;updatedtestchecklist.
Buildoutput:build/delta-compatibility-candidate/bin. DoNOToverwritebuild/stage3.

Installed89F99281247B67B1EB806465AE6C681F73620BE9CF93ED237CBA0D581FCDC538
(version1.3.6). Backup1.3.5previousfiles:
build/delta-compatibility-candidate/installed-backup-20261018-011009.
Desktopzip:C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.3.6-Test/
RearrangedS282-B99-1.3.6-Test.zip. InstalledDLL/packagehashverified.1.3.3published
baseline and1.3.5ZIPunchanged. No game launch/commits/publishing occurred.

Validation:native-referencebuild0warnings/errors;129actual-sourceDelta checks
withUnity/Harmonystand-ins;42diagnostic/1157savedrandompolicychecksremainPASS.
CompiledIL: B99PhysicsState,ConventionalPhysics,PowerDiagnostics,andarrangement
save-policybodiesunchanged;nooptionalassemblyreference/noDeltaPortwrites.
SeeValidate.DeltaCompatibility.ps1 andbuild/delta-compatibility-validation.
ActualHarmonyoutsidegameattemptfailedunderNET8host duringHarmonyinit
(MonoModReflectionHelper.MethodAccessException);noadapterpatchranthere. This
isnotagamevalidationpass. RealUnityrender/Harmony/save/repaint/delete/pool
runtimevalidationstillJames'stask. No furthertestingexpansionnecessarybeforehisrun.

Next:restartgame,fresh/disposablesandboxS282;4-12-2->Deltaapply/remove twice,
repeat2-12-2;reverseorderDeltafirstthenarrangement;save/reload&repaint;delete
Deltaengineandchecknohitbox/soundghost;secondcarisolation;stockrestore/oilcups.
UseRUNTIME_TRIAL_TESTING.txt packagedandinstalled,updatedREADME/checklisttoo.
Oldalreadybrokenin-memoryenginesarenotrepairtargets;restart/freshspawn.
RFoverspeedinvestigationremainsseparate,powerdiagnosticsstillavailable.

## New reporter evidence and Delta truck incompatibility, 18 October 2026

James reports original author is happy for port work to continue; no contact was
sent by Codex. Reporter mod list: Rearranged1.3.3, RF1.12.0, DVCarChanger1.5.4,
S282ModelTweaks1.1.0, CruzLocoTweaks1.2.2, Utilities1.1.2, others. Do not treat
that as the local installed configuration. Reporter says RF cylindersOFF stops
overspeed. ExactRF1.12 released source verified against1.11.2/1.13.2: cylinder
model/patch/adapter/testfiles identical. See new pinned source audit note in
evidence/beta1-overspeed-report/REALISTIC-FIRING-1.12-SOURCE-AUDIT.md.
Do not claim latestRF fixesoverspeed; actualRPM/sliptrace stillneeded.

James explicitly clarified Delta truck issue is SEPARATE fromoverspeed. Repro:
4-12-2or2-12-2 ->applyDelta ->geometrymessedup, cannotremoveDelta ->deletecar
leavesdrivablecollidablelocowithoutsound. In inspectedpackagesDeltaTrailingTruckAxles
is supplied by S282ModelTweaks1.1.0 (Nitro) throughDVCarChanger, notCruzer1.2.2.
Inspection-onlycopies underbuild/cruz-tweaks-inspection; no game/source/install
changes. Bogie changer uses stocksix-axle index5 as trailing and replaces entire
rear bogie. On12coupled replacement has2powered vs our3rear: currentpoweredmanager
becomes5; removalrestores6physicalpowered butcopiescurrentstatearraylength5 into
all6 ->predictedIndexOutOfRange on6thassignment. Removal is also hooked to native
car-destructionevent, so same failure caninterruptdeletion. Reporter log needed
toconfirm exactexception andwhy audio stops. Do not claim runtime reproduction
or that installed1.3.5 fixes this newlyidentifiedcollision. KeepDelta offconverted
12coupledenginespendingcompatibilitywork. Existing1.3.5 installhash unchanged.
User has NOT requested a Deltafix yet; investigation remainedreadonly.

## 1.3.5 runtime trial installed, 17 October 2026

James requested diagnostic capture plus restored random conventional arrangements,
then explicitly selected manual arrangement persistence across save/reload too.
Implemented and installed1.3.5 (no game launch). No duplexes or power fix/cap.
Native B99PhysicsState/ConventionalPhysics method bodies unchanged vs tested1.3.3.
Includes earlier1.3.4 LateUpdate rod candidate; runtime visual confirmation pending.

Installed DLL SHA25623B058D6A9653D02E0C5593A9CA6F1A2CFD2C6903A0E657EECE5B39BE7B35AB1.
Backup previous installed files: build/diagnostics-random-candidate/
installed-backup-20261017-211015. Settings/assets/old diagnostics retained.
Published1.3.3 ZIP and build/stage3 baseline hashes remain unchanged.
Desktop ZIP: C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.3.5-Test/
RearrangedS282-B99-1.3.5-Test.zip. Build.RuntimeTrial.ps1 builds/packages from
hash-locked audited1.3.3 seed, optional-Install; no publishing occurred.
Receipt: build/diagnostics-random-candidate/build-receipt.json.

PowerDiagnostics.cs explicitly registered SimController.Update postfix,10Hz per
activeS282 including native stock ones. Captures road-derived/wheel-port/crankRPM,
slip+slide, targetRPM (indicative timing), torque, force, controls/cutoff, chest/
admission pressure, steam mass/flow, active mod versions, frame/time. JSONL in
Mods/RearrangedS282/diagnostics. Start/stop buttons in UMM; one-second flush,
normal quit stop;30min/100krows/~64MiB limits. Structural tests mutually exclude.
No RF dependency; James will install latest RF himself. Normal0.2s RPM smoothing
and ECS sampling phase can cause transient mismatches. Do not infer opticalRPM.

Settings now load/save and have31 conventional random toggles with corrected
10-coupled IDs. Random opt-in defaultsOFF; onlynewspawnsrollonce, emptypoolstock.
Oldsavecarswithoutpayloadstock; savedmanual/randomchoicespreservedper-car.
ConventionalArrangementState stores namespaced versioned native simCarState key.
ConventionalSpawn hooks TrainCar Start/newlogic/pool and native saves/restore;
manual radio success cancels pendingautomaticchoice. Pendingrestorewaits until
stationary/regulatorclosed/settled; movingload temporarilystockuntilsafe. Unknown
future/corrupt payload retained until explicitmanualchoice. Structuraltest
transientconversions don't update durable selection. Poolprefix restores stock;
rare restorationfailure uses verifiednativeunpooled destruction path after
caller already began deletion. Hotunloadrefused; restartrequired.

Validation: native-reference build0warnings/errors;42 actual-source diagnostics
checks,1157 actual-source settings/identity/save-policy checks,2160 rod poses.
Compiled newDLL LateUpdate and explicitpatchregistrationchecked; noPatchAll.
Tests are managed stand-ins/static/native-API inspection, not game execution.
Runtime save/reload, deferredrestores, pooledreuse, UI, quitflush, RFdriving and
rod appearance still require James's tests. RUNTIME_TRIAL_TESTING.txt is packaged
and installed, also copied as updated readme/manualchecklist. No source commits.

Next: user Ctrl+F10 -> RearrangedS282 -> START POWER DIAGNOSTICS; close manager and
drive, STOP/SAVE afterwards. Separate stock/4-12-2 RFcylindersOFF/ON captures.
Forrandom: expand arrangement/random settings, enable spawn toggle and choosepool.
Forpersistence: disposable save, two distinctmanual/randomarrangements, save/reload.
Then stopcapture, two stockstationaryS282 -> structuraltest; nativeoilcups check.
Inspect resulting JSONL and Player.log, confirm reporter versions/options before
assigningoverspeedcause. Multiplayer sync remains outofscope/unvalidated.

## Realistic Firing read-only cylinder audit, 17 October 2026

See evidence/beta1-overspeed-report/REALISTIC-FIRING-CODE-AUDIT.md.
Found local Downloads ZIP1.11.2; decompiled inspection copies under build/.
Cylinder patch reads native crankRpm directly: no double radius conversion.
It replaces stock admission limit, retaining native capped steam-chest refill.
Offline actual-Core DLL probe plus relevant native chest/chuff logic (300 sampled
cases) gives no sustained positive torque at376/462 under tested assumptions.
Not a full-game reproduction or proof reporter uses this version/options.
Native slip interpolation toward600RPM can under-report crankRPM above that
road RPM; actual slip/RPM telemetry needed. F6 RF Engine page has mean pressure
and steam used, NOT RPM. No mod code/settings/install changed. Installed1.3.3
hash unchanged. Do not blame RF or implement speed cap on this evidence.

## Overspeed report: read-only power audit, 17 October 2026

Supplied66.7s MP4 inspected: evidence/beta1-overspeed-report/video/OBSERVATIONS.md.
Visible remote panel confirms274-282km/h, regulator14%, cutoff71->48->33%,
boiler14.0bar/chest10.9bar in sampled interval. Empty tender/firing stopped;
residual fire remains. No proof of unlimited resources or uphill propulsion.
ENGINE tab/RPM/torque not displayed;376/462/crash not verified from frames.
Onscreen lowRAM warning also appears; origin/crash relationship unknown.

See evidence/beta1-overspeed-report/FINDINGS.md and static-power-audit.json.
Conventional beta retains native steam torque; radius/RPM conversions agree.
No sustained stock-model steam torque at reported376/462 km/h if crank RPM
tracks road speed and stock flow/model remain active. This is an analytic
conditional bound, not an in-game reproduction or terminal-speed prediction.
Installed Utilities1.1.2 no-derail only raises derail stress threshold.
Important: Realistic Firing current1.5.0 includes a replacement cylinder model
on every steam loco, beyond automatic firing. Reporter version/toggle unknown;
do not assume native steam equations apply or blame that mod without A/B data.
Next compare stock/4-12-2 with realistic cylinders off/on; inspect actual RPM,
torque, flow, cutoff, slip and grade. No power fix/cap/build/install performed.
Existing rod timing candidate and tested beta remain unchanged.

## First public beta report: high-speed added-wheel phase lag; 1.3.4 candidate

Reporter: at least 2-12-0 coupling rods detach visually from the last two axles at
high speed. James confirmed no numerical speed or slip-condition details were
supplied. Do not invent a reproduction speed or claim this report reproduced in game.
Report/baseline helper saved at evidence/beta1-high-speed-rod-report/.

Source/native investigation confirms a frame-order defect: added fifth/sixth wheels
use PoweredWheelRotater.Update to copy fourth-wheel Euler angles; normal native
Animator evaluation happens later. Native rods/original wheels advance while added
wheels retain the pre-animation pose. This predicts a speed/frame-rate-dependent
one-frame phase error, matching the symptom. It also applies to ten-coupled layouts.
Native source PoweredWheelRotationViaAnimation updates Animator speed in Update;
Unity execution-order documentation places animation evaluation before LateUpdate.
No custom traction or new animation architecture is needed.

Small candidate change: PoweredWheelRotater.Update -> LateUpdate; copy localRotation
quaternion directly; use Unity != null to handle destroyed source objects correctly.
Compiled method comparison with published 1.3.3 finds ONLY removal of the old Update
callback and addition of LateUpdate changed. Physics, geometry and oilcup method
bodies are unchanged. Clean build, version 1.3.4.0 via command-line override:
dotnet build RearrangedS282/RearrangedS282.csproj -c Release -p:Stage=3 -p:Version=1.3.4
-o build/rod-sync-candidate/bin.

Validate.RodTiming.ps1 compiles actual before/after helper code with minimal Unity
stand-ins, simulates Update -> Animator pose -> LateUpdate, and inspects candidate
IL. 2160 poses pass across forward/reverse, 20/60/100 km/h-equivalent angular rates
and 30/60/144 FPS. Old helper lags on every moving sample; new helper equals current
source quaternion. This validates scheduling logic, NOT native runtime appearance.
No high-speed Unity/game test has been performed; cause remains a strongly supported
explanation of this particular reporter's symptom until an in-game retest.

Candidate test ZIP and instructions:
C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.3.4-RodSync-Test/.
Candidate DLL SHA256 9805D9013F30547F4D05540ACC1E7B7F18E4078FD524C327BE50AB9636847D40.
Includes the audited licence/exporter subset and explicit candidate notes that the
1.3.3 structural pass is not a 1.3.4 pass. No install, game launch or upload occurred.
Published 1.3.3 ZIP and installed DLL remain unchanged. Keep both as rollback.
Root csproj/Build.AllStandard still default to 1.3.3: do NOT rebuild that path over
baseline artifacts with this candidate source. Package.NexusBeta still hash-locks
the published 1.3.3 baseline correctly. Use the separate candidate build path above.

Next test: drive 2-12-0 fast, inspect both sides/final two drivers, forward/reverse,
steady/slipping; check another 10-coupled and all four 12-coupled variants. Rerun
stationary structural regression too. If it persists, obtain video/speed/frame-rate/
mod list; do not assume timing is the sole possible cause. Do not release as a
confirmed fix until visual/runtime retest. User has not requested installing this
new candidate yet.

## MIT fork / dependency-notice audit completed, 17 October 2026

James requested explicit MIT requirements and a complete credits review. Confirmed
upstream 24e24d5 LICENSE unchanged in release ZIP. JimTaplin remains credited for
B99 port; SatiricRug / Peter Schinske for original work; independent fork/no invented
endorsement; MIT-covered port and separately licensed dependencies distinguished.
MIT does not mandate public source/GitHub fork/notification/payment or separate
personal permission for the MIT-granted rights. Nexus/game-EULA requirements remain
separate. No blanket legal clearance was promised.

Corrected a release-packaging gap: retaining the full original 25-file exporter did
not itself establish all third-party notice obligations. Reduced Nexus package to
13 unchanged files actually needed for OBJ mesh export. Removed FMOD, FBX/native
texture libraries, SixLabors libraries and Cecil debug helpers. No runtime code
changed. Both rod OBJ outputs from the extracted final ZIP byte-match the original
full-exporter baseline. Mod DLL retains the exact structurally passed hash.
Full upstream licence texts now shipped in licenses/ with THIRD_PARTY_NOTICES.txt:
version-pinned AssetStudioMod 0.17.3 MIT, CSspv BSD-2, K4os MIT/LZ4 BSD-2,
Cecil MIT, Json.NET MIT, Brotli MIT, .NET MIT and supplementary notices. LZMA SDK
public-domain source identified. No missing licence was silently treated as MIT.

Nexus current official File Submission Guidelines (updated 29 September 2026)
require AI tagging/disclosure. Credits/release copy disclose Codex-assisted B99
code and JimTaplin testing. Publisher notes explain AI-Generated Content for the
substantial generated port code and AI Media if the generated page description is
used; do not imply MIT exempts platform rules or invent limited AI involvement.

Updated Desktop release folder now contains corrected ZIP, updated Nexus copy,
checksums/manifest, MIT_FORK_CHECKLIST.txt and standalone CREDITS.txt. Replaces prior
ZIP at same name. New SHA256:
4A8F1660AAFA1A03A2607B843AB20FB6DE7C625FFD08A94369767DBD8558FCBD.
Still 31 files total (13 exporter files plus licence/notices/docs/mod files).
No upload, installed-game change, commit or push. Package.NexusBeta.ps1 now uses
an allow-list and includes notices; developer trial packaging still keeps its old
full exporter and must not be substituted for the audited Nexus ZIP.

## Nexus beta files prepared for JimTaplin, 17 October 2026

James wants to upload a beta on Nexus and explicitly selected JimTaplin for the
B99 port credit. Prepared a local release only; nothing uploaded or published,
no messages sent, no commit/push, no installed game changes. Original SatiricRug /
Peter Schinske credit and LICENSE retained. Homepage/update-feed fields are omitted
from beta Info.json so a new upload does not direct updates to the old upstream page.
Mod ID stays RearrangedS282, numeric version 1.3.3, title B99 Conventional Beta.
Public release/file label is 1.3.3 Beta 1; no runtime code rebuild/change is needed.

Script Package.NexusBeta.ps1 packages only the exact runtime-tested DLL (SHA256
DA6184725FFB341D13BDAFCC04048F677B973937066144361B5DCF671DABC1DD), original LICENSE,
new README_BETA.txt, CREDITS.txt, blank manual checklist and the original release's
25-file Windows exporter. Validates original archive hash, passed runtime evidence,
31-file inventory, every exporter file against original, license hash and DLL hash.
241 existing offline checks also pass; independent stationary runtime pass remains
recorded separately. No logs/JSON diagnostics/game meshes/game assemblies/duplex
bundle/cache/save/internal handover are included in the playable download.

Nexus ZIP SHA256 C7959EE03068360582E0844267E8B047417ACB80E02D79EA39098CDC4AA897A3.
Project outputs: release/1.3.3-Beta1/.
Desktop upload folder:
C:/Users/james/Desktop/Derail Valley Mods/RearrangedS282-B99-1.3.3-Beta1/.
Files: RearrangedS282-B99-1.3.3-Beta1.zip, NEXUS_RELEASE_COPY.txt, CHECKSUMS.txt,
release-manifest.json. All four Desktop copies hash-verified.
NEXUS_RELEASE_COPY.txt supplies title/summary/description/requirements/installation,
file description/changelog/credits and publisher notes. Explicitly no duplexes,
no saved selections/random spawning, native equal-axle-load approximation, six
native oiling circuits, remaining driving/refill/lifecycle beta test limitations.
User's positive visual report is described only as initial positive feedback.
No new Nexus URL was invented. Original source link is explicitly upstream, not
represented as the unpublished port repository. Existing installed DLL still matches
the tested 1.3.3 hash. User uploads the ready ZIP; source publishing was not requested.

## Manual checklist installed, 17 October 2026

James requested a manual arrangement/oilcup checklist and installation. Added
MANUAL_TEST_CHECKLIST.txt to the repository, future package script, rebuilt ZIP and
installed mod folder. Includes V/M/O/T/D/R results for all 31 arrangements, six-cup
open/refill/close/motion/retention record, loaded slip/sanding, LOD/unload, isolation,
direct-switch stress checks and issue evidence instructions. Updated testing notes
to reflect the confirmed structural pass. Installed DLL is unchanged from the
structurally passed hash DA6184725FFB341D13BDAFCC04048F677B973937066144361B5DCF671DABC1DD.
All 30 packaged installed files verified. Prior passing JSON preserved. Only two
documents were installed/updated. No game launch. Receipt/previous notes/report in
B:\GitHub repo\rearranged-s282-b99\evidence\manual-checklist-install-20261017-010419.

## Confirmed all-standard structural pass: 1.3.3, 17 October 2026

James ran the installed 1.3.3 structural suite. JSON version 1.3.3.0, subject L-021,
control L-052, passed=true, all IDs 0–30 passing with no per-arrangement errors.
Installed DLL SHA256 remains DA6184725FFB341D13BDAFCC04048F677B973937066144361B5DCF671DABC1DD.
Player.log:8763 and UMM log both say All 31 structural checks passed. No RearrangedS282
error/exception line was found in this run.

Independent review of saved JSON: all 31 converted snapshots have expected physical,
entity, powered-manager and powered-port axle counts; all 31 restored snapshots
exactly equal the baseline. External interactables were loaded, and all six native
oilcups were captured. All 31 conversions preserved the cup/provider identities,
sync tags and refill/flow port IDs. Runner success also includes unchanged native
mass/engine/shared type and second-car isolation. Five driver-radius groups appear
as expected: 1.03376 (3 arrangements), .9144 (3), .8509 (3), .712 (18), .6096 (4).

This supersedes the earlier outstanding stationary structural validation. It does
not establish moving cup alignment, opening/refilling/oil consumption, rod/LOD visuals,
loaded pulling/wheelslip/sanding, audio/particles, external unload/reload or repair/
explosion behaviour. Those remain manual/lifecycle tests; persistence is still off.
No source/build/install changes made in this review.

Preserved JSON, Player.log, UMM-Log.txt and review.json:
evidence/all-standard-1.3.3-passed-20261017-005225/.

## Current installed trial: 1.3.3 — drivetrain hierarchy and native oilcups, 17 October 2026

James reported 1.3.2 still failed and added B99 oilcup support to the ongoing fix and
reinstall request. Latest report: version 1.3.2.0, subject L-009, control L-052;
first conversion failed in SetupDrivers at IL 0x004c, remaining 30 cases blocked by
initialization. Player.log:8928–8932 confirms this. The previous external-control
fix got past its old failure. The new stack maps to dereferencing driveL after the
old DriveMechanism L path lookup. No arrangement had yet been exercised.
Failed-run mod backup/report/logs: evidence/all-standard-1.3.2-failed-20261017-003720/.

Native-first audit: extracted the full installed S282 transform/component hierarchy
with the original AssetStudio library; decompiled installed LMS S282AMeshLoader.
Both use LocoS282A_Drivetrain L/R rather than DriveMechanism L/R. Updated all four
absolute root/side-rod lookups. Native roots have Animator and AnimatorPortReader.
Audited all literal driveL/driveR child lookups against actual native data; LMS
creates the extra brake-shoe child (confirmed in its installed loader).
The old static-body s282_handle_lubricator is also absent: removed its field, lookup
and position writes. Current external lubricator pivot already handles that control.

B99 oilcup requirement: native S282 has six circuits, three points per side:
Oiling0 on drivetrain root, Oiling1 under crosshead s282_mech_push_rod, Oiling2 under
main rod s282_mech_wheels_connect/s282_mech_push_rod_to_connect. Native external cups
have PositionSyncConsumer and OilingPointPortFeederReader; PositionSyncConsumerController
pairs tags with the native PositionSyncProviderController and syncs positions late
in the frame. Native OilingPointsPortController initializes refill ports. Preserve
this system; do not add per-driver circuits or invent another oil simulation.

Added B99Oilcups.Bind: uses existing controller entries, requires six native oiling
points, validates refill/normalized-flow ports and exactly one provider per cup tag,
rebinds via native SetProviderTransform and Sync. Runs on external load and arrangement
switches. The original provider entries remain authoritative; cloned rod fragments
do not register extra providers. Existing oil quantities/ports and refill control
behaviour are untouched. Runtime report captures cup/provider identities, tags and
port IDs, verifies preservation on conversion/restoration when external controls
are loaded. Actual refill/consumption and moving alignment still need user tests.

Installed 1.3.3 with game closed; no launch or save modification. All 29 package files
verified. DLL SHA256 DA6184725FFB341D13BDAFCC04048F677B973937066144361B5DCF671DABC1DD.
Clean compile; 241 offline checks pass, including native drivetrain child paths and
all six provider/consumer locations. This is not an in-game pass.
Backup, evidence and install receipt: evidence/drivetrain-oilcups-fix-20261017-004016/.
Old JSON renamed stage2-runtime-checks.failed-1.3.2-20261017-004016.json. Next test makes
a fresh stage2-runtime-checks.json. Rerun two-stock-S282 structural test, then manually
open/refill/close all six cups, check retained oil after switching and cup alignment
while moving and after external unload/reload. Geometry/driving remain experimental.

## Current installed trial: 1.3.2 — B99 external controls fix, 17 October 2026

James authorized fixing and reinstalling the failed all-standard trial. Completed
with the game closed; no game launch or save modification. All 29 installed package
files match the rebuilt ZIP. Version 1.3.2 installed DLL SHA256:
B811908DDE8A5CC0BC5A0BF620C40BA24FD6B22F8FC5941F699DA8A1E801EA2C.

Native-first evidence: read the installed resources.assets using the original
AssetStudio library in a build-only probe. The current native S282 hierarchy has
Interactables/lubricator pivot/C_Lubricator, whose components include Button,
ButtonUseKeyboardInput, InteractablePortFeeder and RotatorPortReader. Its parent has
LubricatorRatchet. The compressor remains Interactables/C_BrakeCompressor, with
Rotary, ValveHandSnapper, ToggleValueKeyboardInput and InteractablePortFeeder.
Neither control has a HingeJoint. Both normal and exploded prefab trees show this.
The 1.3.1 failure was therefore both an obsolete path and an obsolete joint model.

Fix: replace legacy joint binding with the native lubricator pivot and compressor
Transform; capture native positions for those controls, labels and gauges. Apply
body offsets once from captured baselines after geometry changes; restore exact
captured positions for stock. Rebind on external-interactable reload. Remove the
five legacy blocks that accumulated label/anchor offsets and hardcoded joint anchors.
Missing required paths now produce descriptive exceptions before partial binding.
No new DLL, hook, dependency or alternate control implementation was added.
Runner report now includes assembly version and the actual conversion exception;
subsequent cases blocked by failed initialization are labelled as blocked instead
of producing 31 generic conversion failures.

Verification: 0 build warnings/errors, 196 offline checks passed, including actual
native hierarchy matches, absent legacy hinges/path and baseline-based placement
in the compiled binary. These do not establish in-game success. Rerun the same
all-standard structural suite on two stationary stock S282s, regulators closed,
then inspect driving/visuals manually. Controls should also be manually checked
on a small-driver arrangement and after returning to stock.

Backup, native hierarchy evidence, probe, failed report/logs, validation and receipt:
evidence/b99-controls-fix-20261017-000553/.
The old installed JSON was renamed stage2-runtime-checks.failed-1.3.1-20261017-000553.json.
The next test creates a fresh stage2-runtime-checks.json. The all-standard ZIP under
build now contains 1.3.2; previous 1.3.1 mod files are in the backup above.

## All-standard runtime review: initial setup blocked, 16 October 2026

The user ran the all-standard structural test on installed 1.3.1, verified DLL hash
53785A1EE3FC507263DFD4DC4AC7AD932E0BA4C3A2FDE41D5B3596C54007EF21.
Report subject L-017, control L-091: passed=false, 31 failed entries, zero converted
snapshots. This is one shared initialization failure, not 31 independently observed
arrangement defects. Player.log:7513–7517 and UMM-Log.txt:3645–3646 record the failure.

Confirmed: LoadExternalInteractables throws NullReferenceException at IL 0x006f.
Inspection of the exact installed binary maps this to GetComponent<HingeJoint>()
immediately following Find("Interactables/C_Lubricator"). Thus that transform lookup
returned null in the supplied loaded-external-interactables object. The current
replacement path/type and whether the supplied root differs remain unknown; do not
invent a B99 rename or blame another mod. Setup aborts before SetupFrontBogie,
SetupRearBogie or SetupDrivers, and conventionalFault refuses subsequent switches,
including stock ID 10. This explains every generic conversion-refused JSON entry.

All 31 recorded restored configuration snapshots equal the initial subject snapshot.
No separate stock-restoration exception was found. This does not establish full
visual geometry restoration or validate the arrangements. The earlier two-arrangement
stage 2 pass remains valid for its narrower path, which did not bind these controls.

Evidence preserved at evidence/all-standard-user-run-20261016-235152/:
stage2-runtime-checks.json, Player.log, UMM-Log.txt and review.json.
This turn reviewed evidence only; no source/build/install changes were made.
Next implementation work: inspect the native current S282 external controls and a
working comparable binding before updating the legacy control lookup; improve the
runner to report initialization-blocked subsequent cases clearly, then rerun.

## Installation and previous structural test confirmed, 16 October 2026

James explicitly authorized installation of the all-standard trial. The game was
closed. Version 1.3.1 is now installed at the game's Mods/RearrangedS282 folder;
all 29 packaged files match the verified ZIP. Installed DLL SHA256:
53785A1EE3FC507263DFD4DC4AC7AD932E0BA4C3A2FDE41D5B3596C54007EF21.
The game was not launched. Earlier statements that no installation occurred describe
preparation before this explicit authorization and are superseded by this section.

The newly supplied previous-stage report PASSED: subject L-006, control L-085.
The report confirms Berkshire 7/7 total and 4/4 powered axles, exact stock restoration
and unchanged control configuration; the previous runner's passed result includes
ten repeated round trips. Player.log and UMM Log.txt both record structural success.
This validates the previous two-arrangement stage 2 path, not the expanded geometry.
The all-standard suite and manual driving/visual tests remain outstanding.

Complete pre-install mod backup, previous diagnostics, logs and installation receipt:
evidence/stage2-passed-before-all-standard-20261016-231402/.
The old report was also renamed in the installed mod to
stage2-runtime-checks.previous-trial-20261016-231402.json, so it cannot be confused
with a new all-standard result. The next run creates stage2-runtime-checks.json.

# Rearranged S282 B99 port — all-standard development trial

## Current state: all 31 conventional arrangements exposed for testing

James explicitly requested expanding the trial to the remaining non-duplex
arrangements so he can test all of them, and asked where the structural button is.
The earlier instruction remains: prepare the build; James runs the game tests.
No game installation, launch, save selection or save modification was performed.

`Build.AllStandard.ps1` builds `B99_ALL_STANDARD` (Stage=3), version 1.3.1, and creates
`build/RearrangedS282-B99-all-standard-trial.zip`. It reuses the original 1.2.9
conventional geometry and rod exporter, with the existing per-car B99 physics adapter.
All IDs 0–30 are selectable; duplex IDs 31/32 and diagnostic ID 33 remain excluded.
The original archive's exporter is packaged verbatim; game meshes, assemblies and
the old duplex drivetrain bundle are excluded. Derailroader remains read-only and
the separate chuff patcher is unchanged. No new traction implementation was added.

The selected car is initialized lazily, snapshots stock and prepared geometry,
rebuilds active physical bogie axles and powered wheel registration, checks counts
against the selected arrangement and updates native radius/RPM/circumference/entity
data. Stock restores captured state; failed conversions attempt rollback. An
incomplete geometry setup is not retried over partially generated objects.
Old mass/cylinder reset constants are removed from the active geometry path.
The explicit equal-load approximation remains; these are not calibrated prototypes.
Only the radio patch is registered. Spawn/save/repair/stress/global-bogie hooks remain
inactive. External interactable unload/reload, explosion/repair, gadgets and broad
compatibility are unverified and must not be described as complete.

The button is **Ctrl+F10 → Rearranged S282 → settings → RUN STRUCTURAL TEST — two
stationary S282s**. This is separate from manual radio operation. Put both engines
in stock 2-8-2, stopped, railed, regulators closed, then start and close UMM so native
ticks run. The runner cycles one subject through all 31 arrangements, returning to
stock each time and checking configuration and second-car isolation. It retains the
filename `stage2-runtime-checks.json`, writes each arrangement's progress, and writes
a failure report when insufficient eligible engines prevent starting. The old trial
did not run automatically; the previous instructions did not make the button clear.
See `ALL_STANDARD_TESTING.md` for installation and test instructions.

Offline verification: Stage 3 compiles with 0 warnings/errors; 184 checks cover
catalogue/radio cycles, numerical conversions, reachable binary paths and packaging.
The original exporter was actually run against the installed B99 resources in a
build-only probe: rod OBJ has 508 vertices and 524 faces. This confirms extraction
and source topology size, not the resulting in-game appearance or Unity importer.
Only the earlier Stage 2 manual Berkshire conversion below has runtime evidence.
All-standard geometry, restoration/isolation, driving and visuals await James's run.

Native-first decision: reuse original supported geometry and existing B99 per-car
adapter; do not introduce a custom force model, global hook or new runtime dependency.
The previous stage 2 ZIP remains available separately.

---

Date: 16 October 2026. Scope authorized: stages 1 and 2 of the conventional-only port.
No duplexes. No game installation, save modification, or game launch was performed.

## Latest state: stage 2

### User runtime review, 16 October 2026, after the first trial

James chose to run the game tests himself. He installed the exact trial DLL (SHA256
`3052623DF331B53BC99CBDE979598E60304CB5CE896BE4C9865CA5D22ADB3AA6`). Current
Player.log and UMM Log.txt confirm successful mod activation and one manual conversion:
L-024 → s284, car/entity axles 7/7, powered manager/port 4/4, driver radius 0.712 m,
friction coefficient 0.240000024, base mass 111000 kg. His screenshot shows the two
small trailing axles and four driver axles. No RearrangedS282 exception was found.

`stage2-runtime-checks.json` was absent from the mod folder and the searched game/
Altfuture locations. Neither log records the automated runner's completion/failure,
return to stock, or repeated round trips. Therefore stock restoration, second-car
isolation and repeated switching are **not yet confirmed**. Do not report the full
structural suite as passed. The runner currently returns without a report when fewer
than two fresh eligible S282s exist; that is a possible explanation, not an observed
cause. A manually converted car is excluded from the runner's fresh-car search.

The repeated `TrainCar.isEligibleForSleep` MissingFieldExceptions are attributed by
their stack traces to `UtilitiesMod.UtilitiesMod.Update`, not this port. Other errors
include CCL missing liveries, a DE6 Mesh Splitter warning, AI Traffic despawning and
shutdown errors. No causal relationship to the S282 conversion was established.

Evidence copies: `evidence/stage2-user-run-20261016/Player.log`, `UMM-Log.txt`,
`review.json`. Review only; no mod/source fix or game changes were made in this review.
Next runtime check: two newly spawned, stationary native S282s, before manually
converting either, then use the UMM structural-check button. Loaded performance,
actual slip onset and moving/distance visual validation also remain outstanding.

Stage 2 source and build are implemented, with native runtime validation still pending.
The game was closed. James was asked whether to use a disposable sandbox or prepare
the test build for him to run; no answer had arrived at the time of this handover.
Do not treat that unanswered choice as permission to select a career save.

- `Build.Stage2.ps1` produces a B99_STAGE2 DLL and a development trial ZIP under `build`.
- Stage 2 compiles with 0 warnings / 0 errors. Its 73 offline checks pass.
- The stage 1 build and its 146 checks remain available independently.
- `Main.Load` registers **only** `CommsRadio_Awake_Patch`. No PatchAll, spawn, save,
  repair, stress or global bogie patch is registered. No custom traction DLL or CCL
  dependency was added.
- Only stock ID 10 and Berkshire ID 11 are exposed by the stage 2 radio.
- `WheelRearranger` now has a partial stage 2 implementation. Initialization is lazy
  on selected-car conversion; its automatic Start is empty in stage 2.
- Stage 2 bypasses the old broad geometry/mesh-extraction path. It reuses the original
  two small trailing-axle positions by cloning the native leading axle twice, and
  uses that axle's native unpowered rotation component. The original trailing axle
  and native array references are restored when returning to stock.
- `B99PhysicsState` captures per-car entity friction/axle data, driver registration,
  live powered axle port, force radius, feeder conversions and driver animation
  circumference. Apply/restore writes the selected car's instance data only.
- Native ECS `StaticSharedAdhesionCalculationData.numOfAxles` is updated along with
  car/bogie caches; stale slip/slide output is reset. Native weather, sanding and
  braking continue to run. Driver radius and four powered axles remain unchanged for
  Berkshire; generic conversions are present for later radius/driver-count work,
  which is not yet runtime validated.
- No mass/cylinder/reset constants are applied in the active path. Native mass,
  cylinders, cutoff and shared car type are left alone.
- `ConventionalPhysics` reuses Derailroader G29/C21 driver-weight compensation and
  native RPM conversion. Tests execute those profile examples. Equal axle loading
  is the explicit prototype assumption here: four driven axles out of seven,
  versus stock four out of six, yields 6/7 adhesive allocation at unchanged mass.
  No suspension loading measurements or loaded performance tuning are claimed.
- Radio confirmation now reflects success/refusal; it owns a cloned highlight
  object instead of moving the vanilla deleter's object. Materials/highlighter are
  cleaned up with the mode.
- Motion, derailment, open regulator, substantial residual force, wheel slip and
  incomplete initialization refuse the conversion. Failures attempt captured-stock
  rollback; the transition lock releases in finally.
- `Stage2RuntimeChecks` is an explicitly invoked test in the mod manager. It runs on
  two fresh native S282s, waits for native ticks, compares snapshots, repeats ten
  round trips and writes `stage2-runtime-checks.json`. This test has **not run**.
  Its successful result would establish structural restoration/isolation, not visual
  correctness, loaded pull, steam consumption or actual slip onset.

Read `STAGE2_TESTING.md` for the disposable sandbox procedure. Do not mark stage 2
fully validated until the native test and representative driving/visual checks pass.
Do not enable the other arrangements as part of this trial.

## Source and environment

- Project: `B:\GitHub repo\rearranged-s282-b99`
- Branch: `codex/b99-standard-stage1`
- Upstream: `https://github.com/pjschinske/dv-rearranged-S282`, commit `24e24d5`.
- Upstream Info.json identifies version 1.2.9, matching the supplied release metadata.
  This is not a claim of byte-for-byte reproduction of the original DLL.
- Supplied archive: `C:\Users\james\Desktop\new mods\Rearranged S282-752-1-2-9-1710020512.zip`
- Archive SHA256: `18B2CA6B73EBFECE33401DB924DDFECDACFEBCFDF193E69707CB436AB56E778C`.
- Game reference installation: `B:\SteamLibrary\steamapps\common\Derail Valley`.
- Prior game log identifies `99-build2702`, Unity 2019.4.40f1.
- Installed Loco Mesh Splitter: 1.1.9. Its B99 gadget collision APIs already exist;
  do not introduce a replacement framework.

## Stage 1 implementation retained as a separate build

The conventional controller is compiled against actual B99 references. Duplex simulation
classes, duplex Harmony patches, the unused cylinder-count patch, and the duplex asset
loader are excluded by the project. Duplex creation, rear drivetrain setup, cloned
Franklin gear, particles, and duplex mesh generation have been removed from the
conventional controller/mesh loader. Original excluded source and model files remain
in the checkout as upstream history; they are not active support.

All original enum values 0–33 and name-table positions remain stable. Conventional IDs
are 0–30. IDs 31/32 are retired duplex entries, 33 is the old no-drivers diagnostic.
Radio traversal excludes retired IDs; unsupported IDs normalize to stock ID 10.
Random settings contain no duplex choices and default random spawning is off.
Empty random selection falls back to stock. These paths are not activated in stage 1.

The stage 1 entry point is gated by the project's `B99_STAGE1` define: it only registers a
status label and logs the baseline state. It applies **no Harmony patches**, does
not load arrangement settings, does not initialize meshes, and does not read/write
arrangement save data. This preserves a stock baseline by construction, not by an
in-game test. Do not claim the arrangements work in B99 yet.

The B99 rename `SimulationFlow.orderedSimComps` → `OrderedSimComps` is updated. Old
AdhesionController friction writes have been removed; the per-car B99 replacement
is stage 2 work. Do not enable the runtime paths before completing that work.

The original Publicizer 2.2.1 dependency is retained. It publicizes **local build copies**
of game references, never the installed assemblies. Harmony, Unity Mod Manager and
Mesh Splitter references point to the installed game; no new runtime dependency or
CCL conversion was added. The old automatic packaging/post-build actions are absent
from the updated project. Upstream auto-update metadata was removed from this port.

## Reproduce and validate

Run PowerShell in the project directory:

```powershell
.\Build.Stage1.ps1
.\Validate.Stage1.ps1
```

Both accept `-GamePath`. Build output is `build\stage1\RearrangedS282.dll`, with
`build.log` and `build-receipt.json`. Offline validation records `validation.json`.
The scripts do not install into Mods, invoke AssetStudio, or launch the game.
Do not use the upstream `package.ps1` for this development baseline.

Validation covers original ID stability, conventional radio traversal in both
directions, retired/invalid ID fallback, compiled absence of duplex simulation and
asset loader, entry-point isolation, and existence of prospective B99 Harmony targets.
Latest run: Release build succeeded with **0 warnings and 0 errors**; **146 offline
checks passed**, 0 failed. Final method-inventory review confirms only duplex-specific
controller methods and the duplex timing helper were removed; conventional methods remain.
Method existence does not prove Harmony signature matching or transpiler correctness.
In-game UMM loading, Console behavior and stock driving are not runtime validated.

## Stage 2: existing reference implementation first

Derailroader was inspected read-only and must remain unchanged:

- `B:\GitHub repo\dads-derailroader-exp\tooling\builder\tools\unity\CclLocoBuild.cs`:
  driven axle registration, powered animation radius, unpowered truck rotation,
  mass/radius/friction configuration, sparks.
- `tooling\locos\g29\profile\G29Config.cs` and `tooling\locos\c21\profile\C21Config.cs`:
  friction compensation for driver weight versus DV axle allocation.
- `tooling\builder\tools\audit_new_loco.py`: agreement between powered-wheel count,
  simulation poweredAxles and animation radius.
- `src\rr2dv\record.py`, `enginemetrics.py`: unit handling and TE calculations.
  The driver-weight UI estimate itself does not update runtime axle loads.

Keep the existing S282 runtime rearrangement design. Reuse those conventions without
importing the full converter or converting the mod to CCL. The remaining gap is how
to refresh already initialized per-car B99 entity/cached state safely. Never change
shared S282 type data to update just one locomotive.

Prove stock ↔ 2-8-4 first, then 4-6-2 and 2-12-2. Verify a second S282 is unaffected.
James is developing a separate chuff patcher; do not replace or expand it here.

## Known outstanding audit findings before enabling patches

- Runtime switching needs per-car driver radius, powered-wheel registration, axle
  caches and B99 entity adhesion updates using the existing native simulation.
- Reset values are B98 constants (mass/bore/stroke/cutoff). Capture and restore the
  current B99 per-car baseline rather than assuming these are correct.
- Upstream ten-coupled random flags incorrectly map to eight-coupled IDs in Settings.
- The sixth-axle sparks definition currently points at driveAxle5. Correct alongside
  powered-wheel registration and verify the resulting effects.
- BogieAxlesPatch currently affects all bogies; narrow it to rearranged S282s.
- Repair restoration currently has no S282 guard; narrow it before activation.
- Check every Harmony signature/initialization order and the TrainStress transpiler
  against B99 before registering patches.
- Persistence load retains a static map across loads; validate/reset it at the right
  boundary before enabling save writes. Keep enum numbers and the legacy misspelled
  save keys stable. Do not erase saved choices merely to test the stock baseline.
- Current radio mode shares a vanilla highlighter; audit ownership before activation.
- Inspect object paths/mesh vertex ranges, LODs and gadget collision refreshes.

No change to Derailroader, the user's chuff patcher, installed mods or saves was made.
The only ZIP is a local stage 2 development trial. No release, commit, push or
publication was performed.





# Franklin native wheel-driven fit — 8 November 2026

An offline 2.0.9.9 ID31 exploration used native PositionConstraint and
RotationConstraint on duplicate presentation parts. Across 720 sampled phases
on four engine sides, measured coupling-eye offsets fit nominal bore allowances,
but the front eye's remaining estimated radial margin is only 0.026 mm, close to
the 0.020 mm circle-fit tolerance. This is not exact concentricity. Main-rod
crosshead seating, corrected-part collisions, articulation and in-game behaviour
remain unverified. The existing presentation instead positions pins from the
coupling rod animation and rotates them with their wheels. No production or
installed mod was changed for this experiment. See
`experiments/franklin-native-fit/README.md` for results, hashes, reproduction and
limits, and `FRANKLIN_POST_2_1_PLAN.md` for the next decision points. James owns
DV testing; no DV test was run.

# Franklin crosshead connection investigation — 8 November 2026

The 2.0.9.9 ID31 native crosshead has a candidate circular linkage boss near
the cutoff-link pivot; the shortened main rod has a closed tapered end, not a
resolved far-end circular bearing. Offline, the wheel-driven pin-to-candidate-
boss distance varied 76.2 mm front / 76.7 mm rear over 720 phases on all four
sides. A rigid rod cannot span both centres throughout that motion by rotation
alone. The exact main-rod joint axis remains to be independently confirmed;
the probe did not test a new crosshead trajectory or a native AimConstraint.
Plan new main-rod bearing geometry and the missing crank/gearbox connection,
and test native wheel-phased crosshead motion before assuming a custom solver.
See `experiments/franklin-crosshead-fit/README.md` and the post-2.1 plan for
full evidence, mesh choices and limitations. No production/installed changes
or DV testing.

# Franklin wheel-phased crosshead experiment — 8 November 2026

The native crosshead boss is a confirmed linkage pivot; the intended main-rod
bearing axis is still not independently established, and the shortened rod
has no resolved small-end eye. A private test used a newly baked Unity clip,
sampled from the native wheel phase, PositionConstraints and AimConstraint to
move a crosshead mesh proxy and aim a 1.600 m trial rod. At 1,440 phases in
both seek orders, worst centre errors were 0.535 mm front / 0.263 mm rear; the
unchanged-track negative control missed by 45.54 / 48.16 mm. The new slider
deviates from the original by up to 48.18 mm. This is a marker fit with two
frames of constraint settling, not proven bearing clearance, production phase
integration, real-time behaviour, piston/guide fit, collision or gameplay
acceptance. See `experiments/franklin-slider-fit/README.md` and the post-2.1
plan. No production or installed changes; James owns DV testing.

# Franklin guide clearance and aim follow-up — 8 November 2026

In the ID31 offline 720-phase fixture, an AimConstraint with a 15-degree
local-axis bias and a matching trial rod axis reduced the prior near-horizontal
error to at most 0.00110 mm; the cause inside Unity remains unconfirmed. The
native altered guide reconstruction had zero crosshead surface intersections
at all sampled poses on four sides, and about 1.327 mm closest surface distance
at four quarter poses. Piston-rod/casing surfaces intersected in all poses for
both native and candidate; the initial witness is at the expected entry and
does not prove hidden bore clearance. The circular crosshead boss is a native
linkage pivot but not a confirmed original main-rod bearing; its rod eye is
absent. See `experiments/franklin-guide-clearance/README.md`, including source,
hashes, limits and the schematic cycle GIF. Straight fixture only; no DV test,
production change or installed change.

# Franklin piston and articulated follow-up — 8 November 2026

The exact original casing has a triangle at drive Z 8.9312 m covering the
visible piston shaft centre. Both the current and proposed crosshead shafts
intersect this closed entry face; sampled interior sections do not establish
continuous bore or piston-head clearance. The candidate crosshead boss is a
well-supported linkage axis for a new design, not a provable original main-rod
bearing: the existing shortened rod has no resolved eye. The private duplex
native-constraint fixture ran 360 phases at three synthetic support angles and
two engine phase patterns. On all four sides the candidate crosshead had zero
detected surface crossings against its guide, coupling proxy, 18 Franklin
auxiliary meshes or the other engine casing, subject to fixture limitations.
Oiling1 remains on the original crosshead and would need integration with the
new motion (up to 48.22 mm difference in the probe). Details, source, geometry
snapshot and limitations: `experiments/franklin-piston-articulation/README.md`.
No production/installed change or DV test; James owns gameplay acceptance.

# Franklin cylinder clarification — 8 November 2026

James correctly observed that the existing piston rod already enters the
cylinder. The entry-face overlap measured above exists in the native baseline
and the candidate; it is not by itself a proven defect or a reason to model a
port or hidden piston head. Retain the existing casing unless a visible problem
or specific integration need is demonstrated. The crosshead and crank work
remains subject to its separately documented attachment and motion checks.

# Franklin integrated motion prototype — 8 November 2026

The private 2.0.9.9 ID31 fixture now exercises a wheel-fixed crank mesh, a
procedural 1.600 m main rod with eyes, the wheel-phased crosshead and constrained
Oiling1/Oiling2 using native PositionSyncProvider/Consumer types together. At
360 straight-cycle poses per side the rod-to-proposed-boss centre error was at
most 0.00105 mm and both manually synced provider/consumer positions coincided
at recorded precision. Selected crank mesh pairs had no detected crossings.
Trial rod/crosshead and rod/guide overlaps remain: the original rod also
overlaps both, and all trial guide-hit poses had baseline guide hits, but this
does not prove equivalent contact location or appearance. A coarser synthetic
articulation/phase-offset stress retained alignment. The proposed small-end
axis, real oil controller and phase integration, mesh clearances and gearbox
input connection remain open. See `experiments/franklin-integrated-prototype/README.md`.
No production or installed changes or DV test.

# Franklin gearbox collar and small-end prototype — 8 November 2026

Private ID31 geometry adds a hub sleeve, shaft-facing collar mounted to the
existing solid gearbox cover, and an outboard small eye and crosshead pin.
At 360 straight sampled phases per side, no selected rod/crank, rod/crosshead,
eye/pin or collar/shaft surface crossings occurred; their respective sampled
distance lower bounds were 17.499, 1.224, 1.941 and 3.078 mm. Rod/guide
crossings remain, with no candidate-only hit pose against the native baseline;
contact locations and visibility have not been established. An earlier
offset crossed the crank in 21/360 poses before revision. The wheel shaft passes
through the solid cover as an intentional visual overlap, like the existing
piston; no actual internal gearbox gear engagement is proved. Preserve native
cylinder presentation. See
`experiments/franklin-gearbox-bearing/README.md` for source, six static OBJ
trial parts, negative control, coarse articulation stress and all limits.
No production/installed change or DV testing.

# Franklin locomotive-context Unity render and rod normals — 8 November 2026

The private Unity player captured the experimental ID31 mechanism on a
straight, reconstructed complete engine using the actual cached LMS static
body, both engine groups, native smokebox and leading/trailing wheelsets.
The tender and live TrainCar are absent, unpowered-wheel spin is illustrative,
and the right-hand close-ups hide body/guides. The 60-frame GIF and provenance
are in `experiments/franklin-unity-full-locomotive/`. Unity's actual trial rod
has normal discontinuities at eight coincident web vertex pairs, up to 46.917
degrees; geometric creases and diagnostic materials must be considered, but
the current procedural mesh is not final-quality shading. Production work must
author deliberate normals/tangents and inspect both sides. No DV test, install
or production change.

# Franklin gearbox-visible Unity render — 8 November 2026

A further private Unity player capture shows the experimental ID31 front-right
gearbox in all three camera views throughout 60 wheel phases. The main view
includes the existing output shafts and Franklin cylinder; the input detail
hides the wheel and rod, not the box. The GIF is
`experiments/franklin-unity-gearbox-view/franklin-gearbox-visible.gif`; source,
provenance and scope are in the adjacent README. This is an isolated diagnostic
render, not gameplay or evidence of internal gearbox simulation. No production
or installed changes and no DV test.

# Franklin Unity prototype render — 8 November 2026

The experimental ID31 front-right crank, gearbox collar, rod and small end were
rendered in the private Unity 2019.4 Direct3D11 player over 60 phases. The GIF
uses three Unity camera views with diagnostic materials; the gearbox is hidden
in the crank-input inset only. It is an isolated prototype visual, not a DV
recording or clearance acceptance. See
`experiments/franklin-unity-render/README.md` and
`experiments/franklin-unity-render/franklin-unity-prototype.gif`. No production
or installed changes, and no DV test.


### 8 November 2026 — Franklin 2.0.9.9.1 requested; not yet installed

James authorized a completed Franklin crank, gearbox and corrected rod for every Franklin arrangement and installation for his testing. The existing ID31 mechanism remains a private manually sampled fixture; its real animation, oiling and lifecycle have not been integrated, and it has not been fitted to IDs 32, 38, 40 and 47. Do not package this fixture as an all-arrangement production build. The installed 2.0.9.9 core still has SHA256 `F177C78ED795A7503B6A030783B870AF819A23668809D4636A1E47DC68BE9A92` and was not modified.

A separate ID31 rod shading study in `experiments/franklin-rod-normal-study/README.md` adds deliberate smooth bearing normals, hard web edges and tangents, and passes its triangle-winding audit. Its Unity private-player 360-phase geometry run had no sampled rod/crank, rod/crosshead or rod/coupling crossings on all four ID31 sides; the existing rod/guide overlap limitation remains. It is not a watertight production mesh or live integration. Follow the study README for exact remaining fitting, animation/oiling, lifecycle, packaging and validation work. The user-approved install remains outstanding. Unity Mod Manager's version parser ignores the fifth numeric component, so `2.0.9.9.1` compares equal to `2.0.9.9`; the assembly version and visible package label need separate handling. James owns DV testing; do not launch the game.

### 8 November 2026 — Franklin repeatable-unit preparation

James clarified that the Franklin units are repeatable and requested preparation to adapt the work across all arrangements. Inspection confirms that 38/40/47 clone the standard 2-4-4-2 Franklin drivetrain; 32 uses a 4444 front variant and standard rear. Treat scale, retarget, engine phase and mounting differences as fit parameters, not separate-gear redesigns or assumed blockers. `FRANKLIN_ALL_ARRANGEMENTS_IMPLEMENTATION.md` records the ready-to-pick-up path. `experiments/franklin-rod-normal-study/prepare-fit-inventory.ps1` regenerated an inventory from existing 2.0.9.9 evidence after checking seven source hashes, baseline/native/bundle provenance and per-side datum consistency: 5 arrangements, 26 engine sides, four sampled straight-support phases. It is preparation, not production integration, a fresh clearance test or installation. User authorization to build and install remains; James performs DV testing.

### 8 November 2026 — 2.0.9.9.1 Franklin test installed

Supersedes the earlier preparation-only entries. James authorized the implementation and installation. The repeatable wheel-driven crank, gearbox input, closed connecting rod with authored normals/tangents and small-end pin are integrated for Franklin IDs 31/32/38/40/47. `FRANKLIN_20991_TEST_INSTALL.md` contains implementation scope, exact test evidence and remaining visual/gameplay limits. The final core SHA256 is `63FEA125BAE296D6B23508B9F9694F0EB4306A127B69EE2F1F12C8DB4AB70340`; [install receipt](build/franklin-20991-final/install-receipt.json). All 100 files in the prior installation were backed up and hash verified under `build/install-backups/2.0.9.9-before-2.0.9.9.1-20261108/RearrangedS282`; settings and the other 96 files were preserved; the README and changelog were updated along with core and Info. The final package changes those same four files versus the 2.0.9.9 beta. The requested five-component label is UMM Info and CLR informational version; CLR assembly version remains 2.0.9.9 and UMM compares only the first four components. Multiplayer build identity uses the full informational version and fingerprint.

The compiled production candidate passed 360 straight-cycle phases across 26 sides, and a reverse 36-phase 0/±15° articulation/independent-pattern fixture; final labelled assembly has identical method bodies and passed its own 12-phase all-layout smoke, including stale-X and dispose/rebind. Guide triangles still overlap candidate and native rods in some sampled poses, with no candidate-only overlap poses; actual locations/appearance remain for James to judge. Fixture consumers and guides are reconstructed and the gearbox cover entry is intentional. James owns game testing; no DV session was launched.

### 9 November 2026 — structural false failure in 2.0.9.9.1; fix prepared

James's saved `stage2-runtime-checks.json` reported seven Franklin arrangement failures and one ID47 return failure, all the same rod visibility assertion; stock restoration succeeded. The diagnostic still inspected the intentionally unmeshed old main-rod source rather than `FranklinUnitPresentation`'s actual owned rod. The installed compiled DLL reproduces that failure for all five Franklin IDs in the private Unity fixture. `STRUCTURAL_20992_FIX.md` records the saved evidence, focused reporter fix, actual Unity negative controls, eight saved-case validator replays, matrix and quartering tests, and limits. A tested 2.0.9.9.2 candidate is packaged under `release/2.0.9.9.2-structural-test/` but **not installed**; installation needs James's separate authorization. The installed 2.0.9.9.1 core remains SHA256 `63FEA125BAE296D6B23508B9F9694F0EB4306A127B69EE2F1F12C8DB4AB70340`. James owns the actual DV retest.

### 9 November 2026 — structural fix installed for retest

James explicitly authorized installation. The tested 2.0.9.9.2 structural-report fix is now installed; core SHA256 `8CE83B07854E46ABA7F7327355B65996E1E02645923F7DBA6F4C167146272E34`, with a hash-verified 100-file backup of 2.0.9.9.1 at `build/install-backups/2.0.9.9.1-before-2.0.9.9.2-20261109/RearrangedS282/`. Settings and unrelated files are unchanged. See `STRUCTURAL_20992_FIX.md` and `build/structural-failure-20261109/install-receipt.json`. James's in-game structural rerun remains pending; do not launch DV.

### 9 November 2026 — 2.1 UMM Nexus archive prepared

At James's request, prepared the pure UMM download `C:\Users\james\Desktop\Derail Valley Mods\S282 REARRANGED B99 FORK 2.1.zip` (repository copy `release/2.1/S282 REARRANGED B99 FORK 2.1.zip`), SHA256 `7AA964257933E1C4D7EF1A1D991392BA22110B3286D469EF4454CC34C4B606EC`. It contains exactly one `RearrangedS282/` mod root with manifest, 2.1 core and optional bridge, four required assets, the 13 runtime exporter files, and required licence/notice files: 33 files total, no personal settings, logs, test documents or development artifacts. Manifest ID remains `RearrangedS282`; Info version is 2.1.0 and display title is `S282 REARRANGED B99 FORK 2.1`. Both assemblies have 2.1.0.0 assembly version and 2.1.0 informational version. The retained runtime/legal assets match the 2.0.9.9.2 package; 2.1 core and bridge method bodies match that candidate exactly. Build came from the recorded dirty worktree, commit 644f316 plus source hashes at `build/nexus-2.1/source-hashes.json`; provenance and archive validation are in `build/nexus-2.1/` outside the ZIP.

Checks: clean core and bridge build; 2.1 compiled Unity report fixture passed all five Franklin layouts and the eight saved structural-case replays; 219 bridge and 170 core multiplayer boundary checks passed; the packaged 13-file exporter successfully exported native wheel OBJ geometry into a private scratch folder. This is prepackaged, not installed or uploaded. The current installation remains 2.0.9.9.2. James's live structural rerun, gameplay and live multiplayer acceptance remain outstanding; previous 2.0.9.9.1 live structural report failed for the stale rod diagnostic, now fixed in 2.0.9.9.2 and included here.

## 11 November 2026 — Franklin structural pin visibility investigation

The saved 2.1 runtime report records disabled native driver-pin renderers for Franklin IDs 31, 32, 38, 40 and 47; their replacement main rods pass, and the pins have meshes and detail-LOD membership. Preserved report: `build/franklin-pin-visibility-20261111/reported-runtime-checks.json` (SHA256 `613024C0D07B452CD3B5861E7F9B1850992A48E96DFFC4D9CF4F6923C4151507`). The installed core inspected was the owned-locomotive test build identified above; do not assume this report establishes the state of the separate public ZIP.

Confirmed in installed code and source: `FranklinPinPresentation.BindWithRetirement` copies each native wheel renderer's `enabled` value to the new pin once, at creation; it does not continuously synchronize that value. A disabled source at that moment could produce these symptoms, but the saved report and log do not capture the source-wheel state then or rule out later changes. Root cause remains unconfirmed. Next investigation should capture wheel and pin enabled states at binding and at the diagnostic snapshot, and trace any intervening writer. No production fix, build, installation or game test was performed for this investigation.

## 11 November 2026 — Franklin wheel/pin trace prepared

Using the preserved owned-test 2.1 core (SHA256 `D62193779E6BB06CBB676B40429DB66419C3272A332D1493EFF319DEAB2B2E16`), a controlled offline Unity fixture demonstrated across all five Franklin IDs that forcing a wheel renderer disabled at binding creates a disabled pin and re-enabling the wheel later does not update that pin. This confirms the mechanism, not its occurrence in the saved game run. The previous compact fixture started with enabled native wheel renderers, so did not cover this scenario.

Prepared a diagnostics-only trace in `FranklinPinPresentation.cs` and `WheelRearranger.Quartering.cs`: while the structural test is running, log wheel/pin enabled and active states at bind keyed by drive instance ID, and add corresponding wheel/pin state fields to the diagnostic snapshot. No pin behavior was changed and no structural failure was suppressed. Built candidate `build/franklin-pin-visibility-20261111/trace-bin/RearrangedS282.dll`, SHA256 `CEF1C4EFA265EFB7E6DEF75818F514533AF6934475A8C293DFF735A65C09F056`. Compared to recorded owned-test source hashes, only the two trace files changed. The offline Unity fixture passed all five layouts and positive/negative trace-state controls; results are under `build/franklin-pin-visibility-20261111/trace-fixture-negative/`. Offline fixture is not a live structural rerun.

James restored the owned-test mod folder; its installed core hash matches `D621...E16`. Trace candidate is not installed. James owns Derail Valley testing; separate installation authorization and his structural rerun are needed to learn actual binding and snapshot states before choosing a production fix. Preserve `stage2-runtime-checks.json` and Player.log from that run. Do not claim the saved run's root cause or a fix until the trace establishes it.

### 11 November 2026 — trace build installed at James's request

James reports the arrangements looked visually correct during manual changes despite the structural failure. He authorized the diagnostic trace build installation and will run the structural check. With DV closed, replaced only `RearrangedS282.dll`; verified installed trace SHA256 `CEF1C4EFA265EFB7E6DEF75818F514533AF6934475A8C293DFF735A65C09F056`, preserved the previous owned-test core at `build/franklin-pin-visibility-20261111/pre-trace-install/`, and verified Settings.xml unchanged (SHA256 `9645E3727F1E176709345887C609235A2CD6C7D26F2ED5B7A755FA3E33D516C2`). Receipt: `build/franklin-pin-visibility-20261111/install-receipt.json`. This is instrumentation, not a repair; inspect the new structural report and Player.log together after James tests, comparing bind and snapshot instance IDs before concluding cause. No DV gameplay was performed by Codex.

### 11 November 2026 — live structural trace results

James ran the trace build and reported that normal manual arrangement changes looked visually fine. Preserved the latest report and Player.log under `build/franklin-pin-visibility-20261111/live-trace/`; report SHA256 `48A80AE568248C413EF84421DC8130C238C68DF453EC75F74713067D57AE3DCB`, log SHA256 `0B1A7F58DEA6D113650B992573907979F088812E089AA55A519C913C2D16A29C`. Results remain 89/96 main, 5/6 return, stock restored. All 68 logged pin bindings copied `wheelRendererEnabled=False` to `pinRendererEnabled=False`; all pin observations in the eight failing cases show both still disabled at the snapshot. Main rods pass. This confirms the immediate failure mechanism in the live test; what disabled the source renderer is not yet identified.

Crucial additional evidence: the existing articulated render log enumerates active, enabled wheel-renderer children such as `s282_wheels_driving_1/s282_wheels_driving_1(Clone)` for the triplex rear. FranklinPinPresentation currently splits and copies the parent wheel MeshFilter/MeshRenderer, not this child. The visual appearance James reports can therefore coexist with disabled parent renderers; do not blindly force the detached pin on or weaken the test, as that may duplicate the native pin in a visible child or leave the wrong geometry driving. Identify the presentation ownership and split/restore/LOD/material behavior of those children first; the cause of child creation is not confirmed. The earlier fixture reconstructed parent-only native wheels and did not represent this live hierarchy. No repair is installed yet.
