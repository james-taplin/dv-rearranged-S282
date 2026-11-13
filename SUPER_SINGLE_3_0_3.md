# 3.0.3-indev Super Single integration — staged offline build

13 November 2026, branch `0.3.0-dev`. Integrated `52cf1a3` and prerequisite
`835e10d` into the newer 3.0.3 physics line as **2-2-2 Super Single**, retaining
arrangement/save ID36. All 51 approved body profiles and attached-tender operating
rules remain. **Staged only: no installation, DV testing, push or publication.**
Installed 3.0.2 remains unchanged. James owns gameplay acceptance.

## Completed oilcup fitting

James selected a round fender cutout following the oilcup's swept arc, resolving
the previous design hold. Each fender panel and lower bead now has a central
open-edge circular relief, radius0.637m about driver Y1.629873927/Z5.526031733.
The crown, outer trim and fasteners remain; decorative apertures remain removed.
The native contact generator imports the same authored fender mesh, and the
contact fixture confirms the opening on all three player/item/camera meshes.

Native cups remain upright: `PositionSyncConsumer.Sync` copies position only.
The native lid snaps between closed and -90deg open; clearance includes the
entire intervening arc conservatively. Authoring triangle checks give11.20mm
minimum fender clearance after a0.18mm sampling allowance. The actual compiled
motion fixture gives10.48mm after its coarser0.9mm allowance across5,760 poses.

Crosshead cups move105mm outboard and70mm up relative to their bearing centres.
Their native angled stems enter the existing bearing side at Y-40.12..-27.72mm,
Z approximately±5mm; the stem tip remains inside. This preserves the native cup
size, handed body meshes, controls, rails and crosshead geometry. Minimum rail
clearances are10.64mm for the full lid envelope and25.96mm at the lower stem;
forward guide-bracket clearance is95.62mm. No new shelf or dependency was added.
The earlier whole-envelope crosshead rejection was corrected by checking the
actual angled stem's contact with the bearing, rather than assuming the cup
body centre itself had to be above the bearing.

Derived measurements, exact native IDs/hash and method provenance are in
[Stirling/Authoring/oilcup-clearance.json](Stirling/Authoring/oilcup-clearance.json).
The original-only preview is [Stirling/previews/stirling_oilcup_relief.png](Stirling/previews/stirling_oilcup_relief.png);
its surrounding boiler/cab and materials are modelling context, not a DV capture.

## Included behavior

- Stage3 enables the authored Single on deliberate body conversion. Legacy
  stock-length222 retains its prior mechanism until converted. Car Changer1.5.4
  is required alongside LMS; dependency DLLs are not packaged.
- Slim1.3m boiler diameter and6.8m native length give about7,671.93L capacity.
  Native water/steam mass and enthalpy are conserved, unsafe fills refused, and
  diameter/capacity restored on rollback or pooling. This uses the game's
  uniform-cylinder vessel approximation, not a separate firebox vessel.
- Dry mass includes all68 authored fixed-kit pieces and procedural motion before
  adhesion estimation. The revised kit contributes8,905.539kg from visual-mesh
  volume and steel density,42.775kg less than before the relief. These remain
  documented stock-anchored engineering estimates, not historical weighings.
- The UMM oilcup toggle is removed. Cups are always enabled: one per driven
  crank-pin bearing and crosshead on both sides, including additional engines
  and powered tender. The Super Single has **four total**, stock Mikado ten.
  Fixed-guide cups are inactive. Native front circuits remain bound to native
  controls; appended circuits preserve shipped indices and native6/20/24-point
  saves plus old14/18-record extension prefixes. Only needed cups are created.
- The structural button checks the selected converted3.0.3 body/boiler/mass,
  Single motion and oilcup coverage beside a stock control. Repeat after each
  manual selection. It does not alter water to force every boiler capacity
  through one batch. An unconverted stock subject retains the96-case legacy
  running-gear matrix. Missing/nonfinite required evidence fails the check.

## Final build and affected validation

Production build: `build/body-physics-3.0.3/super-single-oilcup-final`, zero warnings
and errors. No production rebuild was performed for subsequent fixture or doc fixes.

- Core SHA256 `9651E0A88287F3AA8D795ABF370FB56FE103FC42CC8E8CCF3E206C90D5271A98`.
- Bridge SHA256 `A22BB6D14403DF860428AA7F602B6F2666B541AD94C9B87A4605404859A33C78`.
- Original mesh bundle SHA256 `837C3DBE29F3CBEED511E67CB51566F5A60B0F673393B94BC11095BEB1244E91`.

`build/stirling-fit/3.0.3-oilcup-final-proof/run-b9ba06fa5db046d583fdb94ff354c16f`
passed47,070 actual-DLL assertions, including native position-sync binding,
provider restoration and5,760 full-cycle poses. Contact checks cover33 rays/
capsule checks including the three notch openings. Native material/livery checks
remain included. All68 kit pieces enter the mass ledger. Runtime15.68s; sampled
peak2,758,086,656bytes (2.57GiB), below the4GiB guard. Slider tests independently
pass14,417 assertions over2,880 quartered poses. Model topology/UV/triangle
clearance and Unity2019.4 bundle reopen/source-hash validation also pass.

The first new oil fixture failed because its test consumer tags were unassigned;
matching native tags fixed the fixture. A subsequent fixture correction retained
identity consumer roots on both sides: only the native right body mesh is
rotated180deg. Neither correction changed production or required a DLL rebuild.
The independent reviewer checked measured seating, mount and relief changes.

## Retained earlier evidence and limits

These unaffected checks retain explicit earlier provenance; they are not claimed
as fresh runs against the final DLL. Since the reviewed integration build, the
only production-code change is the Single crosshead cup offset/constants; the
original fixed-kit asset adds the fender relief. Affected motion, contact, mass
inventory and bundle checks were rerun above.

- Review-fix core `1C3D1B4FCDB8BDA1E67715D0BB9C35909CC50962A618770A433934BF784C1231`:
  `super-single-recipes-final` passed541,019 checks across51 body/boiler profiles,
  six detailed body/tender/Cruz cases and mass arithmetic.158.44s/3.27GiB peak.
  The fixture's deferred-destruction memory correction remains unchanged.
- `super-single-structural`:4,131 production matrix/validator/planner checks,
  all51 ordinary and45 powered-tender cases.
- `super-single-oiling-migration`:1,071 native oil/save checks with explicit
  identity boundaries; `super-single-oiling-harmony`:4 actual Harmony/native
  SimulationFlow save/load/removal dispatch checks.
- `super-single-bearing-seats`:168 existing native-rod triangle seat checks.
- `super-single-settings-final`:219 bridge/packet and192 settings/policy checks,
  including discarding an old false oilcup preference; managed world boundaries.
- `super-single-restore`:1,930 checks/61 native load-hook visits on first integration
  core `0221533E1D0523CCD62BEF6D655EBBDACA4C29CD4D486E0D596F1C7DCAD7D4A9`.
  Restoration implementation is unchanged by later mass/activation/mount fixes.

Final package/receipt: `release/3.0.3-indev/super-single-validated`.
Desktop stage: `C:/Users/james/Desktop/Derail Valley Mods/REARRANGED S282 3.0.3-indev`.
`staging-receipt.json` identifies the exact ZIP and current document/test hashes;
the original build receipt/source snapshot remains immutable.

Native fixtures use inactive reconstructed hierarchies and explicit boundaries;
most fleet checks are individual vertices. They do not establish full animated
fleet conversion, refill interaction, multiplayer transport or rail acceptance.
James still checks motion/slip, lid/refill access, paint/burn/repair, save/reload
and curves in DV. No claim of exhaustive bug elimination is made.
