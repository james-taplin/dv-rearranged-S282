# Owned/demo save lifecycle comparison — 15 November 2026

Study only, requested by James against the 2.1.1 public-release package and the
installed 3.0.7.2 development build. **A shared failed-load ownership defect is
confirmed. The three physical-profile failures in the 3.x report must not all
be attributed to 2.1.1.** No production repair was made.

## Version-specific conclusion

| Failure or behavior | Exact 2.1.1 release core | Installed 3.0.7.2 core |
|---|---|---|
| Non-null native load rejected before deleting existing cars, but LO clears live ownership | **Reproduced**, missing track hash, missing car list and different track hash; both registration orders | **Reproduced**, same three controls and both orders; additional physical-preflight rejection already reproduced in the earlier study |
| Physical unique-car recall consumes cache, then Rearranged refuses outside world-load batch | The physical-profile implementation/gate is absent. Native legacy recall succeeds in this study | Earlier actual-native reproduction remains a blocker for body-only, body/boiler/mass, stock-mass and future-body payloads |
| Historical unique=true LO physical/mass save refuses before late LO flag clearing | No physical/mass restore gate. Historical legacy LO record loads and keeps arrangement intent | Earlier physical reproduction remains a blocker; historical legacy control also passes |
| Completed demonstrator selectable, then refused by offline body-conversion route | Route absent: 2.1.1 calls the running-gear switch after CanModify | Existing source-confirmed 3.x regression; see LENGTH_SAFETY_REVIEW_3_0_7_2.txt |
| LO Request placement for changed physical length/pilot | Changed body/coupler-length feature absent. No corresponding 2.1.1 placement defect established | Existing synthetic placement failures remain a risk; actual native geometry/rail placement is unverified |

The exact-runtime evidence here applies to **2.1.1**, not every historical 2.x
release. Preserved 2.1 source has the same relevant legacy restore architecture.
The older pre-2.1 late-unique-flag arrangement-loss defect was addressed by the
2.1 ownership work; do not present that older defect as newly confirmed in 2.1.1.

## Confirmed shared defect: LO commits ownership reset before load acceptance

Mechanism originates in installed **Cruzer LocoOwnership 1.7.0**:

1. `LocoOwnership.Patches.LoadOwnedCars.Prefix` returns early only for null
   `savedData`. For every non-null input it calls `ClearTracker()` and stages
   the incoming root `MOD_LOCOOWNERSHIP` records in the temporary dictionary.
2. Native `CarsSaveManager.Load` subsequently rejects a missing `trackHash`,
   missing `carsData`, or track-hash mismatch, returning false **before**
   `DeleteAllExistingCars`.
3. Both original car objects remain, with their LO components, but LO's live
   tracking list has changed **2 -> 0**. No rollback restores its manager state.
4. The next actual `SaveOwnedCars.Prefix` calls `OnGameSaved()`, which enumerates
   that now-empty list and writes `ownedLocosTrackerObject: []`.

The null-input negative control retains **2 -> 2**. Switching mod registration
order does not cure these native rejection cases: LO still runs before the
original native validation in either order. This is broader than 3.x's additional
order-sensitive physical-preflight failure. It does not establish that ordinary
valid 2.1.1 saves fail, or that disk data changes at the moment of refusal.

Native `StartGameData_FromSaveGame.LoadingNonBlockingCoro` logs a false car-load
result and continues startup; its explicit exception branch deletes cars and
removes car/job data instead. Thus a false result is not itself an automatic
whole-startup abort. Full startup, late ownership validation/refunds, autosave
and UI behavior were source-traced where stated, **not executed** by this study.
No claim of observed user-save corruption is made.

## Passing controls and their limits

The existing isolated Unity/Mono native lifecycle rig was adapted once to omit
3.x physical recipes and use exact configured DLLs. In each version/order run:

- IDs 31, 10, 36 and 39 are **legacy running-gear selections with stock-length
  constructed geometry**, not 3.x short/long physical profiles.
- Actual LO manager/controller and root-save prefix, real Harmony, native
  `CarsSaveManager.Load`, `RestoreCarState`, `SimCarStateSave` and native boiler
  execute. Each selection covers purchase of loco+tender, two reload generations,
  sale, unowned reload and repurchase of the same GUID pair. Native identity,
  purchase values, pending arrangement payload and native boiler pressure survive.
- Native stored-car capture/cache projection and four fresh synthetic
  `SaveGameData.SaveToFile/LoadFromFile` round trips preserve captured data.
- A historical `unique=true` legacy LO record loads, then actual LO validation
  clears its flag without dropping arrangement intent.
- Actual native `BaseSpawn` recall succeeds for legacy selection, unknown schema,
  malformed arrangement token and managed-stock selection. The same ID/GUID and
  arrangement token survive. Cache consumption on these **successful** recalls
  is expected: the car is returned, and the cached JSON is unchanged.

The constructed cars are inactive. Automatic conversion is deferred; these
checks prove native boundaries and saved intent, not final running gear or body
fit. Exact livery eligibility is a controlled canonical-reference boundary.
World prefab spawning, rails, placement, full native graph preparation, CCL
lookup, Awake scheduling, prices and debt/economy are explicit fixture boundaries.
Actual garage deletion, scene bootstrap, all 51 arrangements, full restoration
gameplay, multiplayer and live LO radio transactions are not certified. Earlier
2.1 oil/graph/restoration evidence retains its own provenance; it was not rerun
or relabeled as whole-game acceptance here. James performs DV testing.

## Reproduction receipts

Private local evidence: `build/ownership-2x3x-study-20261115/`.
`prepare.py` extracts the exact archived DLL and adapts the existing fixture;
`Run.Study.ps1` builds only that fixture and invokes the existing isolated native
player. Each `validation.json` preserves cases, failures, binary and fixture hashes.

| Core / registration order | Harness assertions completed | Compatibility result |
|---|---:|---|
| 2.1.1 / LO first | 542 | Failed: three native rejection cases |
| 2.1.1 / core first | 542 | Failed: same three cases |
| 3.0.7.2 / LO first | 542 | Failed: same three cases |
| 3.0.7.2 / core first | 542 | Failed: same three cases |

These are four runs of the same bounded fixture (2,168 assertions total), not
2,168 independent gameplay scenarios or passing compatibility assertions.
All four fixture builds completed with zero warnings/errors. Production was not
rebuilt. The shell's unavailable Python launcher was bypassed using the existing
Python 3.12 executable; no production/fixture behavior correction was needed.

Exact inputs:

- Release ZIP: `release/2.1.1/REARRANGED S282 B99 FORK 2.1.1.zip`,
  SHA256 `D0CAB5F3B762E23BE32EA2A37BB6EE82D5B63B44780B50A48B912B7309C100F4`.
- Extracted 2.1.1 core:
  `E8D0250CFCA98BE3ABEB78939BEB50DAD4892FB728F2924C390EDEE57B09A2A4`.
  Existing release identity report maps behavior to audited source checkpoint
  `0ab7f2a2c10c395293ebf11aee25906e905ff821` except version/header labeling;
  the relevant shipped type was also decompiled and inspected directly.
- Installed 3.0.7.2 core:
  `D308D2FEBF9ADFDA8C9BB090CE3528C5383FBBF13B3668EEB0984F6C0154AD1E`.
- Installed LO:
  `2C859361286CF51D863BF1077FDB2A7E8B67A15305C315D916CE4AC31DC449C0`.
- Native Assembly-CSharp:
  `CF00E7C8CECB1A30BA93AD8DEC926090FFC9CB876365027020F8C3BC64F1D0B4`.

Prior 3.x physical failure evidence stays in
`build/loco-ownership-3.0.7.2/lifecycle-verified/validation.json` and
`OWNERSHIP_LIFECYCLE_3_0_7_2.txt`; it was not rerun for this comparison.
LO Request's fixed bounds-centre/1.4m formula was source-checked, not newly
geometry-tested. Stable 2.1.1 source has no corresponding coupler/bounds-length
rewriting code; the earlier synthetic stock calibration is not a measured 2.1.1
gameplay pass.

## Required repair scope, no implementation authorized by this study

The public 2.1.1 integration needs **failed-load ownership preservation**. Fix
the LO/native load transaction boundary, preferably in LO's existing load hook:
validate before replacing live manager state, or preserve and restore the live
trackers plus pending ownership dictionary when loading refuses before world
replacement. Changing mod order alone is insufficient. Successful loading,
purchase values, native identities and normal late LO validation must remain.
If a Rearranged compatibility hook is needed instead, establish that native/LO
gap first and keep it optional; there is no evidence justifying a new DLL,
ownership database or custom storage service.

3.x additionally retains its physical recall transaction, historical physical
LO restoration and completed-demo conversion blockers. Repair those at existing
native boundaries; do not backport the 3.x body architecture into 2.1.1 as a fix.
Request/teleport changed-length alignment still needs actual endpoint geometry
validation before claiming repair or extending the finding to 2.1.1.

No production source/binary, installed package, release archive, settings or
user saves were changed. No DV launch/control, push or publication occurred.
Only fixture output and this study/handover documentation were written.
