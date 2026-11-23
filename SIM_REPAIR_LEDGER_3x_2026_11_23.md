# 3.x Sim Repair Ledger (started 23 November 2026)

**Source:** the read-only 3.x sim audit of 23 November 2026, its review, and James's decisions.
The audit used the installed 3.0.8.8 runtime capture (`Mods/RearrangedS282/stage2-runtime-checks.json`).
Physics code was unchanged from that build to 3.0.8.9.

**Status:** **DONE** = committed with offline validation. **NEXT** = agreed, not started.
**LATER** = waits on driving evidence. **OUT** = deliberately out of scope.
"Committed" never means packaged, installed or game-tested; those are recorded separately.

## Ledger

| # | Item | Decision | Status | Commit | Validation |
|---|------|----------|--------|--------|------------|
| 0 | **Equal engines on simple articulateds** (31, 32, 38, 40, 47, 50). Each rear/middle engine had 48% of the front engine's area, flow and chest, so the front group slipped first. | Split the layout's existing total equally between engines. Compounds keep their smaller HP rear engine. | **DONE** | 2d1b8f68 | Validate.EqualEngines: 107 native checks. FleetFeatures native fleet/compound: 22,785. |
| 1 | **Live mass after a body conversion.** The boiler resize ran after the mass refresh, so the native 120 s resource timer kept the old water weight in grip. | Refresh the game's mass after every boiler resize, rollback and restore, through the native bogie-ready call. | **DONE** | 0aafbd3c | Recipes physics pass: 12,598 native checks with the fix. The same fixture fails on the 3.0.8.9 DLL (2-10-10-2: 11,061 kg counted against 19,712 kg aboard). |
| 2 | **Validation gaps.** No physics suite is in the 26-suite release gate. The FleetFeatures truck sub-fixture has not compiled since 5f0d33ee (13 Nov). | Repair the truck fixture. Add Validate.EqualEngines and the FleetFeatures native check to the gate. | **DONE** | this checkpoint | New Validate.PhysicsGate: equal-engines 101, fleet-compound 22,785 and fleet-truck 18, all passed in 13 s. The truck fixture gains BodyMassPhysics/GetComponent doubles and now covers stock-mass and body-mass cars. |
| 3 | **Remove the normalised (design-adhesion) cylinder option.** | James, 23 Nov: geometry-scaled cylinders are the only v3 behaviour. Remove the "Match working cylinder capacity to cylinder size" UMM checkbox and the reduction-only adhesion calibration path. | **DONE** | this checkpoint | Stage 3 release, diagnostics and structural cores plus the MP bridge build with zero warnings or errors. Validate.Multiplayer core: 225 checks, 24 cases, including legacy Settings.xml load and no automatic reapply. Bridge: 219. EqualEngines: 101. FleetFeatures native: 22,785. |
| 4 | **Erie tender engine grip.** A fixed 0.24 × tender weight × 0.8 clamp: no sand, weather or slip spin-up. | Bring it into the per-group native slip model. | **LATER** | | |
| 5 | **Driving check.** In game, does the 4-4-4-4 front still break away early, and does a single-axle triplex (38 or 40) start under control? About 4.4× reference pull to grip in cylinder-size mode. | James drives a candidate containing 0–3. The result decides any triplex power change. | **READY** — 3.0.9.1-indev installed with items 0–3 | | 26-suite set + PhysicsGate passed; James's in-game structural test passed (102 + 148 cases, equal engines confirmed on 31/32/50 and 38/40/47); driving check pending |
| – | Franklin booster | Not a repair: no booster exists in source. "Franklin" is the Type B valve-gear presentation. Would be a new feature. | **OUT** | | |
| – | Stock centre of mass; stock-mass fallback for random spawns and pre-3.0.3 saves | Leave alone until a handling or persistence symptom points at either. | **OUT** | | |

## Release validation set (from item 2)

No committed runner exists for the 26-suite offline release set; it is run per candidate and logged in
`build/candidate-*/full-offline-validation.txt`. From the next candidate onwards, also run
`Validate.PhysicsGate.ps1` after the Stage 3 build and record its three rows in that log and in the
validation receipt. Coverage is split as follows:

- **Validate.PhysicsGate:** casing-scaled cylinder sizing, equal simple-articulated engines, compound HP/LP
  sizing and ledgers, the tender reduction, and the truck override with stock and body mass.
- **`recipes` (already in the 26):** boiler conversion and the native live-resource-mass case from item 1.
- **`mp-policy` / Validate.Multiplayer (already in the 26):** legacy Settings.xml and no automatic reapply (item 3).

`Validate.FleetFeatures.ps1` and `evidence/fleet-feature-tests/NativeChecks.cs` had been untracked on this branch
(preserved only on checkpoint e1dac99f) and are now committed so the gate runs from a clean checkout. One
local prerequisite stays out of git as extracted game data:
`build/b99-power-inspection/ReciprocatingSteamEngineDefinition.json`, the native S282 engine definition. It
is shared with the older native validators, and the gate fails loudly if it is missing.

Still uncovered offline: live TrainCar slip per engine group and driving feel. Those wait for the in-game
structural capture (diagnostics build) and James's item 5 driving check.

## Item 3 as done

- `Settings.scaleCylinderCapacity` and its UMM checkbox are gone. Every powered layout sizes each working bore from
  its visible casing at native stroke. The stock 2-8-2 and the 2-2-2 still keep stock cylinders, as before.
- `CylinderCalibration.Apply` (design FoA, reduction-only) and its report fields are removed: area scale, reference
  pull before/after, reference grip, ratio ceilings, nominal pressure fraction and minimum design FoA.
  `ApplyGeometry`, equal-engine bases, `ApplyTender` (Erie tender reduction, kept) and `Restore` remain.
- Multiplayer: the automatic same-arrangement fleet reapply existed only for this option and is removed. Changing a
  preference now affects a car only when it is next applied by hand. The network settings profile is parsed strictly,
  so a 3.0.8.9 peer is refused by a newer host. Identical packages were already required.
- An old Settings.xml that still has `<scaleCylinderCapacity>` loads normally; XmlSerializer ignores the element.
  This is proven in the multiplayer core fixture.
- The structural in-game test (diagnostics builds) now asserts equal-engine sizing on exactly the simple articulateds,
  in place of the removed design ceiling.
- Validate.PreliminaryPhysics and Validate.PreliminaryPhysicsIntegration only tested the removed path. They now stop
  with a retirement message. Neither was in the release gate.
- **For the next candidate build:** the packaged README still says "Optional mesh-based working cylinder capacity".
  Rewrite that paragraph when Build.Multiplayer.ps1 generates README.txt and CHANGELOG.txt.

## Original notes for item 3

- Old item 3 was "compound pull in default mode". It is superseded: with the design-adhesion path removed,
  no layout uses the parallel-pressure comparison any more.
- Remove `scaleCylinderCapacity` from Settings and its UMM draw. Old Settings.xml files carry the element;
  XmlSerializer ignores unknown elements, so check that a 3.0.8.9 Settings.xml still loads.
- Check whether the multiplayer settings profile (host/guest compatibility) includes this field.
  If so, update the profile schema and validator rather than leaving a dead member.
- `CylinderCalibration.Apply` (design FoA) can then go. `ApplyGeometry`, `ApplyTender`, equal-engine bases and
  `Restore` stay. `TractiveEffortModel` design-FoA helpers stay only if diagnostics or the tender still use them.
- The tender engine's calibration (`ApplyTender`) is a separate reduction and is not part of this removal unless James decides so.
- Update the preliminary-physics report fields and limitation text, the Stage2RuntimeChecks capture, README and CHANGELOG.

## Item 1 detail

`BodyBoilerPhysics.PublishContents` runs after every `Write`: conversion, rollback, save restore and pool reset.
It also runs on multiplayer replica restore. It now calls `TrainCar.UpdateMassRatioWhenBogiesInitialized()` once the
car has a mass controller and a resource container controller. That native method does nothing until every bogie body
exists, so an early save load cannot set a half-initialised mass. The native timer remains for ordinary water use.
Found while writing the fixture: the game's own `Boiler.SetSaveStateData` likewise leaves the water-mass readout stale
until the boiler's next tick (one frame). That is native behaviour and needs no change.
