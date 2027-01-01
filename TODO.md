# B99 to-do ledger

Only the open compatibility reports are current. Everything from "First stable 2.1 package" down is kept as history.

## Open compatibility reports

### COMPAT-RF-ARTICULATION — articulated layouts fall back to stock

**State:** Open. Reporter found two workarounds. Exact Rearranged S282 and Realistic Firing versions, the cause of the changed traction input, and reproduction on the current build are unverified.

**Reported 21 November 2026 by Foxgirl1806.** Selecting an articulated layout returned the locomotive to stock with the message “The S282's articulated native simulation is not ready. S282 traction input is already modified. reload the save or respawn this car before selecting an articulated arrangement”. Reloading and respawning both failed to clear it. The F10 test also failed on every layout the reporter tried with more than one set of cylinders.

| Settings tried | Reporter result |
|---|---|
| Set RF’s S282 booster to **Never fitted** | Failure persisted. |
| Disable RF’s **Realistic Cylinders** | Articulated selection worked. |
| Re-enable **Realistic Cylinders** and turn off Rearranged’s cylinder-size option | Articulated selection still worked. |

Kacper310510 asked whether changing the settings requires a full game restart. The supplied thread leaves that open. Jim suggested the booster check on 21 November and acknowledged the results on 22 November. [Nexus report and replies](https://www.nexusmods.com/derailvalley/mods/1777?tab=posts&jump_to_comment=180269793)

The [articulated simulation guard](RearrangedS282/ArticulatedSimulation.cs#L202) checks whether the traction wire still reads the main engine’s `TORQUE_OUT`. The two successful setting combinations suggest an interaction, but the report does not identify which component rewired traction. [3.x made geometry-scaled cylinders mandatory](SIM_REPAIR_LEDGER_3x_2026_11_23.md#item-3-as-done), so the Rearranged-side toggle only applies to builds that still expose it. A follow-up needs exact builds, the traction wire’s source at refusal, and whether the setting change takes effect after a fresh spawn or a game restart.

### COMPAT-RF-OVERSPEED — 4-12-2 Speed Boy runaway

**State:** Historical report, unresolved. The reporter found a workaround by switching off Realistic Firing’s **Realistic Cylinders**. Root cause and reproduction on a current build remain unverified.

**Reported 17 October 2026 by thomas404dk.** Thomas reported reaching **376 km/h** in the 4-12-2 and later **462 km/h** in the Speed Boy before the game crashed. After Jim asked for a retest with Realistic Cylinders off, Thomas reported that the runaway stopped. The follow-up identified Rearranged S282 **1.3.3**, Realistic Firing **1.12.0**, and DV Utilities with **no-derail** enabled. Other cheat settings were unknown. [Nexus report and retest](https://www.nexusmods.com/derailvalley/mods/1777?tab=posts&jump_to_comment=177692481) · [Reporter’s overspeed clip](https://medal.tv/games/derail-valley/clips/nKfXLPvSafnNb2ufW?invite=cr-MSw0S0YsNjk4MzczMDc2)

The recorded clip shows **274–282 km/h at 14% regulator**, with boiler pressure at 14.0 bar and steam-chest pressure at 10.9 bar in the sampled interval. The peak speeds and crash remain reporter observations. Infinite steam was reported for a later 0-8-0 run. A controlled check of this report needs separate stock and 4-12-2 runs with Realistic Cylinders enabled and disabled, recording road speed, crank RPM, slip and torque. [Historical power audit](CURRENT_HANDOVER.md#overspeed-report-read-only-power-audit-17-october-2026)

### COMPAT-DELTA-TRUCK — Delta fitment prevents clean removal and deletion

**State:** Compatibility fix included in **1.3.6 Beta 2** and checked offline. In-game acceptance of the original apply/remove/delete sequence remains unverified.

**Reported 17 October 2026 by thomas404dk in the same Nexus thread.** With Cruzer’s Loco Tweaks in the mod stack, applying **Delta Trailing Trucks** to a **4-12-2** or **2-12-2** broke the locomotive’s geometry and prevented removal of the Delta trucks. Attempting to delete the locomotive left a silent, drivable locomotive with collision still active. [Nexus follow-up](https://www.nexusmods.com/derailvalley/mods/1777?tab=posts&jump_to_comment=177701919) · [Reporter’s Delta clip](https://medal.tv/games/derail-valley/clips/nKiHanM8JMPmz-jY3?invite=cr-MSxqdmosNjk4MzczMDc2)

The compatibility fix targets the Delta bogie swap from S282 Model Tweaks with DV Car Changer. It applies Delta visuals to the existing unpowered trailing axle while preserving Rearranged’s axle registration. The historical fixture passed 129 checks. In-game acceptance calls for applying and removing Delta on both layouts, then deleting a Delta-equipped locomotive and confirming it disappears with its collision. [Fix and validation notes](CURRENT_HANDOVER.md#delta-compatibility136-installed-for-testing18-october2026) · [Beta 2 changelog](release-copy/1.3.6-Beta2/CHANGELOG.txt)

## First stable 2.1 package — 11 November 2026

Prepared at James's request as **REARRANGED S282 B99 FORK 2.1**, version2.1.0.
The complete UMM-ready ZIP includes all implemented original/B99 features and
fixes through owned-locomotive/oil-save support and the final Franklin pin repair.
See `STABLE_2_1_RELEASE.md` for the authoritative desktop ZIP and cumulative copy.
39 files,80 package checks,30 protected members byte-identical; compiled method
comparison permits only the requested UMM title literal. Local source checkpoint
and receipts preserved. No installation, upload or push. James owns gameplay and
live multiplayer acceptance; earlier version-specific evidence remains historical.

## Post-2.1 roadmap

| Work | State | Next step and acceptance |
|---|---|---|
| Franklin Type B visible drive | Implemented in2.0.9.9.1, retained in2.1 with structural-report and Model Tweaks pin repairs; see [implementation](FRANKLIN_20991_TEST_INSTALL.md) and [latest repair](FRANKLIN_PIN_REPAIR_20261111.md) | James's gameplay acceptance remains. The present shaft enters an existing solid cover; internal gears and a machined input are not modelled. Any broader historical-mechanism redesign remains separate future research under [the comparison plan](FRANKLIN_POST_2_1_PLAN.md), not an unfinished prerequisite for this package. Preserve phase, articulation and physics; do not revive the old clipping native arm. |

## 2.0.9.8 Nexus final beta preparation — 5 November 2026

Nexus final-beta ZIP and current release copy are complete, including the full
changelog since 2.0.9.3-beta. Native cups retained. Package passes 80 checks;
all runtime/asset/licence/manifest entries match the tested 2.0.9.8 package.
Structural acceptance is 96/96 plus six returns. James owns uploading and
remaining visual/driving/live multiplayer feedback before 2.1 stable. Exact
desktop artifact, hashes and source provenance are in CURRENT_HANDOVER.md.

## 2.0.9.8 readiness repair — 5 November 2026

Built, validated and installed with the complete previous version backed up and
settings preserved. Structural selection now requires loaded exterior interactions
on both cars and stops the sweep on readiness loss. Offline readiness 21 checks,
matrix 2,529 assertions and seven renderer-lifetime modes pass; build is clean and
package passes 80 checks. James's 2.0.9.8 in-game structural sweep now passes all
96 main cases and six return checks, with stock/preferences restored. Visual/
driving and live multiplayer acceptance remain pending. His suspect guide-top
cup corresponds to a retained native guide oiling point; preserve native cups
and investigate only demonstrated extra/misplaced presentation. See CURRENT_HANDOVER.md.

## 2.0.9.7 diagnostic correction — 5 November 2026 (historical)

James's 2.0.9.6 sweep passed 95/96 main cases and all six return-sequence cases.
Little Boy's frame diagnostic used selected ID50 instead of its reused ID37
geometry tag. Corrected the lookup and added production-prefix coverage (2,529
offline assertions). Fresh 2.0.9.7 beta ZIP prepared and installed with the previous
version backed up and settings preserved. James's corrected in-game sweep and gameplay/multiplayer acceptance
remain open. Exact evidence and hashes are in CURRENT_HANDOVER.md.

## 2.0.9.6 renderer repair — 4 November 2026

Retarget proxy retirement now uses the existing explosion-cache owner before deferred destruction, and the options header derives its count from the catalogue. The lifetime fixture covers actual retarget cleanup, populated/unpopulated caches, same-frame refresh, stock/reapply and pool routes. Exact 2.0.9.6 build/package evidence is in CURRENT_HANDOVER.md. James's gameplay and live multiplayer checks remain open before Nexus publication and 2.1 stable. [Historical defect report](VERSION_AUDIT_2_0_9_5.md)

The earlier Franklin-pin retirement, exploded-locomotive replica, stock tender snapshot and OBJ fixes are present and their focused checks pass. The StructuralMatrix fixture's stale catalogue counts were corrected in this audit (2,374 checks, 96 cases). Existing geometry/physics coverage limits remain recorded in the handover; no gameplay acceptance is inferred from fixture passes.

## Historical ledger from 23 October 2026

Installed1.23.2 TEST after game-closed check. Exact audited ZIP installed; all36 packaged files verified. Settings and previous diagnostic captures retained; obsolete shipped diagnostic tools/instructions removed. Latest structural capture is1.23.1(85/91main pass); subsequent runtime acceptance remains unrecorded. Public release corrected to2.0-beta at James's request; current full README/Nexus copy and ZIP use that version. Version-only rebuild verified; existing gameplay unchanged. Not installed/pushed/uploaded/published. CURRENT_HANDOVER.md records evidence/limits. No full backups/rollbacks.
Deferred entries do not authorize publication or unrelated implementation.

| ID | Priority / state | Work and acceptance |
|---|---|---|
| COMPAT-BASELINE | Historical multiplayer-client failure; current reproduction unconfirmed |20Oct tester log has10 B99PhysicsState baseline-guard conversion failures; current guard still requires consistent car/entity axles and4native powered wheels/port. Values not logged, so initialization/pooling/replication/other-mod cause unknown. Preserve safety check; if pursuing, test current solo2.0-beta without RF or faulting Utilities first, then capture actual baseline values. Not the fixed extra-Franklin-cylinder failure. evidence/tester-logs-20261020/REVIEW.txt. |
| ANIM-LEGACY | Historical warning; caller unknown |3 Animator.GotoState state-not-found/Invalid Layer Index -1 warnings shortly before L-020 derailment in20Oct client capture. No stack/controller identity; do not claim Rearranged or RF ownership. Check a current solo reproduction before changing motion code. Same review file. |
| BUG-1232 | Installed1.23.2; live rerun pending |1.23.1run85/91main pass; Angus/GtNorthern/Erie both modes fail actual8found/4expected cylinder conversion;3Erie returns same cause. Newly constructed Franklin source variants copied active into shared8-coupled rear drives before originals hidden. Hide originals before cloning. Regression fails old source and passes corrected853checks/40cycles. Tender structural checks additionally require0unexpected Franklin assemblies. New compact triplex passed live structural checks; final stock/preferences restored. Physics unchanged. |
| BUG-1231 | Fixed in installed1.23.1 test; manual acceptance pending | New triplex final bar slice may be empty within10cm of measured second pin; native hinges/drivers preserved. Tender private template copies survive shared Mallet cache regeneration. Compact header15cm inward, shorter side entries and rear diagonal. Game-reference build, focused managed regressions and protected physics checks pass; run updated structural matrix and inspect/listen. |
| DIAG-MATRIX | 1.23.1 run recorded;1.23.2 rerun unrecorded |91main cases:48ordinary +43powered, plus6direct switches including repeated Erie. One manual UMM button; temporary per-car mode override, saved preferences unchanged.1.23.1main85/91, conversion failures corrected in1.23.2; require0unexpected tender Franklin assemblies too. Check actual layout, frame pieces, active engines, tender geometry/cache/effect bindings, bogie restoration, isolation. Small fitting overlap and legitimate compact rear-frame absence allowed. No power recorder or resizing UI. |
| FEATURE-24440 | 1.23.0 test built; manual acceptance pending | New ID47 articulated2-4-4-4-0; three paired-driver locomotive engines, native constraints, one leading axle, ordinary tender. Six powered axles, approx1.19m drivers; original short rods/native animation,0.10m reach shortening. Math/longitudinal clearances checked; in-game geometry/motion/curves/LOD still to test. |
| PLAYER-UI | 1.23.1 installed | Manual structural-only button restored:91cases plus6Erie returns; power recorders/tick/exporters remain excluded. Accepted proportions baked; old saved slider values ignored. Valvegear/trucks/curving/oiling/spawning and powered tender options retained. Structural JSON restored; visual/audio/driving acceptance remains manual. |
| AUDIO-ERIE | Installed1.23.0 test; live acceptance pending | Tender chuffs/loops at rear exhaust and cock audio at cylinders now use own native ports, included once alongside particles. Audio cleanup/rebind on coupling and diagnostic audioEffects added.734 protected methods unchanged. Native boiler/fresh demand remains correct for current parallel model. Test audible playback/loops/coupling; no driving/handling change. AUDIO_STEAM_TEST_STATUS.txt. |
| AUDIO-ERIE-GEAR | 1.23.0 test built | Native normal Mechanism_Layered clanks at tender drivers, own engine frequency; preserves rolling sound. Native Cutoff reader retained on tender independently of host controller. Chuffs/cock loops and particle reuse retained. Need audible/visual coupling and switching tests. Damage/low-oil layers not blindly copied. |
| COMPOUND-01 | Offline prototype implemented; physical acceptance open | Reuse local S060 receiver model; native B99 fixed-atmosphere torque prevents wiring-only compounds. Independent HP/LP RPM, conserved shared receiver for one/two LP consumers and fresh-steam budget implemented outside shipping project.102027 checks pass. Initial blocked-LP overshoot corrected with energy-conserving pressure-bound transfers; now15.999862bar on16bar supply. Native binding/calibration/lifecycle/performance remain. No runtime integration or calibration change. Preserve simple layouts, stock and Erie tender ownership. experiments/compound/README.md. |
| BUG-CRANK | Investigating public 1.13.6 report; no confirmed fix | Unnamed duplex front valve-gear crank missing. Reporter supplied no arrangement/screenshot. Rigid gear settings can hide gear, but articulated setup restores its own gear; settings alone do not establish cause. Original duplex setup compiled unchanged between 1.13.6 and 1.21. Need named layout, side/engine, near/far and switch history; inspect native return-crank renderer/animation/LOD before edits. |
| FEATURE-TENDER | 1.23.0 test built; manual acceptance pending | UMM per-arrangement powered S282 tender policy for43 rigid/two-engine layouts; Erie default on and can be disabled; safe reapply/new spawn/reload. Native third engine, isolated RPM adaptation, boiler intake, existing simplified tender grip, source geometry cache and cleanup. Three-engine locomotive triplexes and novelty/prototype excluded. XML array persistence tested including empty choice. No separate radio mode. |
| FIX-03 | Live structural and powered follower checks pass on 1.20 | 2-10-10-2 rear fifth driver: preserve presentation rotation followers during clone script cleanup and explicitly rebind to that clone fourth wheel. Native Animator/clock unchanged. Managed pre-fix reproduction and post-fix phases; structural now checks both sides. |
| FIX-02 | Appearance accepted; 1.20 structural pass | Prairie only: move the complete 1.13.5 cylinders, running gear and driver assembly rearward together 0.70 m. Keep 1.58 m wheel size, rod span and carrying trucks; recheck reservoir clearance, motion, oil cups and restoration. |
| FIX-01 | Appearance accepted; 1.20 structural pass | High-speed 2-8-0, 2-8-2, 2-8-4 and new Prairie: reduce large driver diameter only enough to clear the air reservoir/info-board area. Retain large-wheel character, native motion, consistent visual/sim radius and accepted casing treatment. Measure actual geometry; test switching, both sides/LODs, oil cups and restoration. |
| TEST-01 | 1.20 all 47 structural pass; lifecycle coverage remains | Validate 1.17.0 requested Mogul .18/.12, 2-4-0 .20/.14 and Prairie .22/.12 pitch/rearward values plus American tuning and retained Prairie placement, wheel clearance and oil cups: full rotations/cutoffs/reverse, slips, refill/lids, near/far, unload/reload, repeated switching, second-car isolation, save/reload. Latest stored structural run is 1.20.0: all 47 pass including pipe sockets, oilcup counts, calibration consistency, stock restoration and control isolation. James reports visible rods/reversers/oilcups working and pipes almost perfect. Do not infer near/far, refill, save/reload or pooling coverage from general visual acceptance. |
| PHYS-A | Live 1.20 capture; calculated 1.21 comparison and TE plots ready | Extend existing diagnostics with live grip, current mass/resources, active engine identity/dimensions and pressure/cutoff; CSV and JSON-to-Markdown/BBCode tool. Record common-reference mean wheel-rim force separately from actual starting behaviour and live grip. Native low-RPM torque is instantaneous; include cutoff in mean-force calculation. Exclude dormant engines, zero-driver force zero, mark giant prototype experimental. Erie tender force/grip separate. Publish a relative starting-load index; sustained 2% tonnage needs loaded running tests. No gameplay change in A. |
| PHYS-B | 1.20 live; rated-mass selection stabilization in 1.21 candidate | Effective driven-load preferences .85/.88 for no trailing truck (.75 for 4-6-0), .73 one trailing axle, .63 two, 1.0 on 0-x-0; articulated axle share. Driven-group caps 18/19/20 t for 1/2/3 axles, 32 t larger. In 1.20 targets used current TotalMass at selection; 1.21 fixes the rated design mass at 124 t and retains native live resource-dependent grip. Native friction conversion only, actual mass/CoM/brakes unchanged. Selected share follows native resource-mass changes; curve drag uses matching driver load. Stock exact. Native tests and 1.20 moving stock/Prairie/4-14-4/Mallet/Erie captures pass without simulation faults; sand variation explains 1.5x grip ranges. Final comparable loaded/endurance testing remains. |
| PHYS-C | 1.21.2 installed; live acceptance pending | 1.21.2 removes the retained stock pull/grip restriction and recenters the machinery-sensitive ceiling (3.3-4.65), allowing actual calibrated FoA on both sides of stock, retaining naturally weaker original capacity. Nominal TE at85% of14bar gauge, correctly mapped to native 15 bar absolute/.75 cutoff/300 C mean force. Rated design mass 124 t makes cylinder dimensions independent of water state at selection; effective load assumptions retained. Reduction-only capacity. Separate Erie tender 50 t/.8-share cylinder sizing. See FOA_BALANCE.md for all47 before/after values, stock-relative deltas and flags; original1.21.0 baseline remains under build/runtime-trial-1.21.0/baseline. Stock untouched. Preserve stroke/count/auxiliary ratios and native throttle/chest limits/state; bore plus cached area/volume updated together per-car. No arbitrary .40 m auxiliary minimum; 1.20 2-10-10-2 was approx .426 main/.297 auxiliary; 1.21 recalculates smaller design bores in the native fixture. Erie tender cylinder design independent; giant prototype excluded. Exact stock/failure/pool/delete restore and 1400 native Tick smoke steps tested; 1.20 structural dimensions consistent across all 47; powered runs show consumption and expected engines contributing. Sustained steam economy, high-speed/load balance and save/reload remain pending. |
| GEO-01 | Appearance accepted; 1.20 structural pass | 2-6-0 and 2-4-0 extra pitch, main driver fixed, existing diameters/cylinders/steam physics retained. Default +0.15 m per gap; 0 to +0.20 m sliders. Measured short-rod bore seating, native prefab main-pin datum, renderer-only wheels and existing rotation follower. Match brakes, detail springs, sparks, axle anchors, oil sites and wheel/rod LODs. 38,230 managed integration checks plus native-mesh checks pass; live pooling/save/rendering remain manual. Enlargement is separate, not included in this spacing trial. |
| GEO-02 | Appearance accepted; 1.20 structural pass | Main-rod driver-group rearward control 0..0.25 m, default 0.15 m, fixed cylinders with native-clock shaft deformation. Other layouts and piston/guide adjustments deferred. Verify the actual native bindings and linkage constraints each time; do not assume the coupling rod only translates or that native wheel positions are unanimated. Apply to further arrangements only after acceptance of the first pair. |
| GEO-03 | Updated and installed 1.17.0 / appearance accepted21Oct; bake/remove UI still pending | Temporary pitch and driver-group rearward controls for Prairie 2-6-2 and American 4-4-0, 1.17 requested presets Mogul .18/.12, 2-4-0 .20/.14, Prairie .22/.12 m; Prairie-only pitch cap .22. American defaults zero. Retain wheel sizes, cylinder positions, native physics; combine Prairie span into one owner. Accepted defaults retained; James explicitly requested the temporary tuning controls remain available for now (22 Oct). |
| PIPE-01 | 1.20 structural pass; appearance almost perfect per James | Dense original-profile shafts and original collars/UV/material; exact retained boiler fittings; compact per-cylinder rigid routes instead of long-header fallback; independent minimum pipe/manifold width .8 native (162.56 mm shaft). Erie external plumbing limited to locomotive, tender LP supply internal. Accepted wheel/layout/cylinder transforms unchanged. Offline checks and live sockets/counts pass (maximum endpoint gap .0354 mm). General appearance accepted; no specific remaining pipe defect reported. Explicit near/far and tender lifecycle coverage remains unconfirmed. |
| ERIE-01 | Erie visuals confirmed by James; 1.22.2 stage sound installed | Side-wall rear exhaust pipe with lower elbow and two original-mesh mounting bands; native coal/hatch/ladder clearance checked; native material and tender LOD; white native steam pulsed by tender pressure/chuff event; native tender cylinder-cock jets, conditional drips and crack jets. Attachment/deletion/disable cleanup and particle rebinding added. No audio or physics change. Slip presentation/sparks and brake heat deferred. Live 1.20 tender is attached and produces force, reaching its 96 kN clamp with slip flagged. Current force uses separate simplified grip clamp; it already reads TotalMass; verify native resource-mass refresh and align weather/sanding consistency in future traction work. Validate attach/detach, reversed tender, clearances and unsupported tenders. |
| COMPOUND-01 | Deferred after Verde read-only review | Correct native HP-to-LP pressure/temperature routing, flow-limited receiver/storage and backpressure accounting, no recycled steam double-charge, final-stage blast and bounded feedwater recovery. Do not copy supplied Verde wiring directly. Stage chuff presentation only implemented in1.22.2; current engines remain boiler-fed in parallel. |
| BUG-12-GEAR | Corrected in uninstalled1.22.3 candidate; game acceptance open | Existing common-frame helper now aligns static guides/cylinders for IDs27-30 and other resized rigid families; near-native casing treatment follows actual piston/valve axes. Hidden-gear path also restores authored crosshead scale. Native mesh/clip tests cover both sides/LODs;105 protected methods unchanged from1.22.2. Matching new steam routes included and offline checked; game appearance still pending. See GEOMETRY_AUDIT.md. |
| GEOM-01 | Matching pipe extensions built; neutral offline checks clear; game test open | 1.22.3 retains original profile/collars/materials and seated rigid branches; compacts only interfering six-coupled flange annulus; Prairie offset casting; measured articulated side ports and horizontal headers. All44neutral layouts clear tested body/tank/air/steps at nativeLOD0/1;2040neutral native-motion queries clear;76poses generate and +/-6degree poses clear. +/-12degree synthetic contacts remain. Live curves/materials and continuous Franklin/main-rod solid clearance unproven. GEOMETRY_TEST_STATUS.txt. Installed for James to test; live acceptance pending. |
| GEOM-02 | Custom Franklin clearance still open | Source maps/guide/short-rod paths reviewed; inherited upstream TODO mentions end-of-stroke valve gaps/incomplete modelling, not proof of a current reproduction. Need actual custom clip/mesh full-cycle contacts, reverse/cutoff and curve movement checks before calling all rods/guides/pistons polished. Existing native-Walschaerts and spacing tests do not establish this. |
| CURVE-01 | Deferred / future feature | Additional rigid-wheelbase derailment stress/risk. Drag and squeal already implemented, with blind drivers/lateral play approximations. Native checks first; keep articulated group advantage without duplicating native stress or making spontaneous derailments. |
| PROTO-01 | Deferred / intentionally incomplete | Giant-driver 2-2-2 remains a collider-free clearance prototype, not a finished rod-equipped or calibrated locomotive. |
| DOC-01 | 2.0-beta Nexus archive and complete BBCode copy prepared; not published | Repository README remains Markdown; packaged README.txt now plain ASCII with no Markdown/BBCode. Only README changed in the repackaged ZIP; runtime assets/licences unchanged. Nexus full copy/description/credits use BBCode with balanced tags and preserved links. Full description plus credits in NEXUS_DESCRIPTION_BBCODE.txt. Full options/file info and compressed changes since1.22.2 under release-copy/2.0-beta. Clean version-only rebuild;1720 methods unchanged, only display/report version changed.213 package checks pass/36files. Wrongly named public1.23.2-Beta superseded. No install/push/upload or new game acceptance claim. |

Physics order: A baseline and preliminary B/C have 1.20 live evidence. James authorized a calculated pass without further game tests first: 1.21 candidate and complete comparison plots now built using actual native engine. Next: use installed 1.21.2 during normal testing; eventual smoke checks do not block the completed calculation. Erie grip/resource/sanding consistency remains separate from its new cylinder sizing. Bake accepted geometry/remove granular UI and then final endurance/high-speed refinement. No blind rebalance from instantaneous peak force; load and grade are not controlled in these captures. Hard curve derailment-risk work remains separate.
Whole A-C estimate: roughly 3-7 dev days plus game testing, not a fixed delivery date.
Native main-cylinder dimensions remain unchanged in 1.13.5; casing normalization
is visual. Existing native shared traction/slip is retained; independent slip and
compound expansion are separate work, not implied by this ledger.

## Retained baseline, do not restore again

47 selectable arrangements including originals/articulated additions; native B99
auxiliary engines; random spawning and saved choices; explosion materials and
4-0-4 novelty; Delta compatibility; 4-14-4 spacing; selected full casing treatment;
Prairie forward spacing; global native oil-cup mounting and owned-cup cleanup.
Implementation does not mean every feature has passed live game acceptance.

## Historical upstream TODO (preserved verbatim)

# TODO

- remove gap at end of stroke for duplex valve gear
- rename dry pipes to branch pipes
- model rest of Franklin type B valve gear
- fix cylinder to crosshead bracket interface
- add rear cylinder colliders

- move cylinder water drain thing with cylinders
- copy cylinder water drip animations
- show dry pipes in exploded model
- hide front dry pipe?
- remodel front dry pipe?
- texture dry pipe mesh
    - model should be 100% done for this
- make sure duplex wheels are clocked correctly
    - should be the same front-to-back
- make WA persist across saves
    - custom save file that matches locomotive number to wheel arrangement
- fix crosshead brackets on duplexes
- Either hide all LODs or make them actually LOD
- decrease the derail threshold with # of leading/trailing axles

## Bugs
- Error in log: "Mesh.vertices is too small. The supplied vertex array has less vertices than are referenced by the triangles array."

- Hidden axles don't get reskinned (bug in Skin Manager, fix incoming on their end)
- Fourth axle spring perch clips with 6th drive wheels (won't fix)
- Drivetrain animations are synced after explosion and deexplosion (might fix later)
- Scale front axle mounts don't get scaled properly (might fix later)
- Doesn't work on Linux due to extractor not running right
    - This sometimes happens on Windows too for some reason
    - can fix if I can release assets as prefabs

## Set aside for future updates
- Moving valve gear bracket
- make blind drivers wider. PRR I-1 had 5.25" wide tires on #1 and #5, 7.25" on blind #2 and #4, 8.25" on blind #3
- add LODs and make them functional
- raise most of S282 by 0.055m?
- make `Settings` a singleton?
- give 0-8-4 bigger rear wheels?
- make exploded drivetrain rotate
- add reload functionality? [https://wiki.nexusmods.com/index.php/How_to_reload_mod_at_runtime_(UMM)](https://wiki.nexusmods.com/index.php/How_to_reload_mod_at_runtime_(UMM))

I thought about adding a new \[axle\] to the PoweredWheelsManager in \[poweredWheels\] but it doesn't seem to be used on the steam locos so I don't think I need to bother.

## Changes since last update
- Added wheel arrangements with different sized drivers:
    - 2-4-4-2
    - 4-4-4-4
    - 2-6-6-2?
### Bug fixes





