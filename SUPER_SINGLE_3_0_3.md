# 3.0.3-indev Super Single integration — oilcup clearance hold

13 November 2026, branch `0.3.0-dev`. Integrated `52cf1a3` and its prerequisite
`835e10d` into the newer3.0.3 physics line. The public name is **2-2-2 Super Single**,
with arrangement/save ID36 unchanged. Existing3.0.3 fixes,51 approved body profiles,
tender operating rubric and frame-aware fixture cleanup are retained.

## Current boundary

**Checkpoint only; not an accepted test build.** James explicitly asked to pause
if oilcup fitting is incompatible. The proposed Super Single big-end-top mount
fails the available clearance envelope. His design decision is pending. The
current candidate must not be described as all bugs fixed or oilcup-clearance
validated. No installation, DV testing, push or publication occurred.

The native closed lid reaches47.1968mm above its mount, whereas the source fitting
report provides13mm vertical rod-top/bead clearance: a34.1968mm vertical-envelope
shortfall. Native cup body X[-26.294,26.294], Y[-17.515,43.513], Z[-32.197,26.294]mm;
closed lid X[-29.358,29.358], Y[42.450,47.197], Z[-32.522,35.851]mm.
Source: installed `DerailValley_Data/resources.assets`, SHA256
`3E1EF2E596A76C7AB9F7D1B9EE3AAFA52BC1565D506095E99AC910DA3A35B5CF`;
`LocoS282A_ExternalInteractables/ManualOilingPoints/OilingPoint2/C_OilingPoint/model/OilCup_LOD0`
(mesh `OilCup01_LOD0`) and sibling `rotator/OilCupCap_LOD0`.
The reviewer transformed used vertices into the OilingPoint root frame; Unity
path IDs were not recorded. This is an envelope comparison, not a full-cycle
cup/fender collision test. The authored right lower bead spans X0.969..1.021,
Y2.1581221..2.188122m; the current mount is at X1.05m. The closed lid therefore
has only about0.36mm lateral overlap at that X bound. A small outboard seating
change may suffice, but both closed/open lids and crosshead/slidebar clearance
need verification before choosing a mount. Do not assume the fenders must change.

Pending choices supplied to James: outboard cup mounts preserving fenders;
revise fenders; or explicitly defer Super Single cups. Required count is now
unambiguous: **one per driven crank-pin bearing plus one per crosshead on each
side; four total for the Super Single**. Oilcup placement work is paused.

## Implemented integration

- Default Stage3 enables the authored Single, retaining legacy stock-length222
  behavior until deliberate body conversion. Car Changer 1.5.4 is required alongside
  LMS; dependency DLLs are not packaged. Original-only bundle SHA256:
  `3559D7792B03E43D75FDBA5E23316201368C47BFF1A0232DD2A9199C71D17F7D`.
- The1.3 m slim boiler diameter and6.8 m native length yield approximately7671.93L
  capacity. Native vessel mass/enthalpy conservation, safety limits, repair-fill
  fraction, rollback and pooled-stock diameter restoration use that radial profile.
  Boiler shape remains the native uniform-cylinder approximation; the blended
  shoulder/firebox is not a separate thermodynamic vessel.
- Dry steel mass compares old/new diameter and length, includes all 68 authored
  fixed-kit pieces plus procedural motion, and preserves the stock residual.
  Native fixture identifies8,948.314kg of authored fixed-kit steel using closed
  visual-mesh volumes and steel density; independent original-JSON signed-volume
  arithmetic gives8,948.314883kg. This is a geometry-based engineering estimate,
  not a real-world weighing or certified physical reconstruction.
- Super Single presentation finishes before mass/adhesion estimation. Shared
  source mesh ownership and the existing pilot/coupler-cache fixes are preserved.
  Stirling outlet offsets restore synchronously before native audio pooling.
- Oilcup toggle removed. Native front crosshead/main-bearing ports retained;
  fixed-guide cups and circuits inactive. Extra crank/crosshead sites include
  powered-tender engines using host-owned circuits; delayed followers synchronize
  after mechanism motion. Tender detach cancels/clears pending cups.
  Port capacity42 preserves shipped indices0..23 and appends extra bearing and
  crosshead slots. Only needed cups are instantiated; unused ports remain full/
  closed under the existing ownership rules. Native6/20/24-point saves and old
  V1 extension14/18-record prefixes preserve values. This oiling implementation
  remains a checkpoint until mount fitting is resolved.
- Structural button validates the deliberately selected3.0.3 body/boiler/mass/
  Single/oiling state beside a stock control. It does not manipulate water to
  force incompatible boiler volumes through one batch. Repeat after each manual
  selection. The96-case legacy running-gear matrix remains available on an
  unconverted stock subject. Missing/nonfinite new evidence fails validation.

## Offline evidence

Current core `1C3D1B4FCDB8BDA1E67715D0BB9C35909CC50962A618770A433934BF784C1231`; bridge `74881AA7AD370A16FDE61AFA3BBDAE555C77D983D97ECADDA595DCE3CC764709`.
Build: `build/body-physics-3.0.3/super-single-review-fixes`, zero warnings/errors.
Source snapshot and exact dependency/bundle hashes are in its build receipt.

- `super-single-recipes-final`:541,019 checks against current core,51 body/boiler
  profiles plus six detailed body/tender/Cruz cases and native mass checks.
  158.44s,3,514,605,568-byte sampled peak (3.27GiB),4GiB guard,240s deadline.
  Earlier180s run stopped at profile45 with2.75GiB peak; no memory blowout.
- `build/stirling-fit/3.0.3-integration`:982 actual-DLL native fitting/material/
  restoration assertions,30 contact rays/capsule checks, all 68 authored kit parts
  positively counted.15.55s,2.37GiB peak. No full animated conversion or oilcup
  clearance acceptance is established by this fixture.
- `super-single-structural`:4,131 production matrix/validator/planner assertions,
  all 51 ordinary and45 powered-tender cases; exact per-side oilcup allocation.
- `super-single-oiling-migration`:1,071 native oiling/save tests with explicit
  identity boundaries; `super-single-oiling-harmony`:4 actual installed Harmony
  and native SimulationFlow save/load/removal dispatch checks.
- `super-single-bearing-seats`:168 existing native-rod-triangle seating checks.
- `super-single-settings-final`:219 bridge/packet +192 settings/policy checks.
  Old false oilcup preference is discarded. These use managed world boundaries,
  not live multiplayer transport or physical body conversion acceptance.
- Production slider formula:14,417 assertions across2,880 quartered poses.
- `super-single-restore`:1,930 checks/61 actual native load-hook visits on first
  integration core `0221533E1D0523CCD62BEF6D655EBBDACA4C29CD4D486E0D596F1C7DCAD7D4A9`.
  The subsequent fixes are authored-kit mass ownership and oilcup activation;
  restoration code is unchanged. Retained evidence has this explicit provenance.

Most combined checks are per-vertex. Native fixtures use inactive reconstructed
hierarchies and explicit world boundaries. James owns DV motion/slip, walking,
lid/refill interaction, paint/burn/repair, save/reload and curve acceptance.
No claim of exhaustive bug elimination is justified.

The inherited dirty tree was preserved. Relevant existing structural, oiling and
settings fixture corrections were retained alongside this version's tests; no
unrelated feature/source changes are intentionally included in this checkpoint.
