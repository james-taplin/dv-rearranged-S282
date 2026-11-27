# 4-2-2 Stirling Single — source checkpoint for 3.0.2 (26 Nov 2026)

Branch `3.X.X-dev`. **Update 27 Nov: built and packaged as 3.0.2-indev** (see the top of
CURRENT_HANDOVER.md and `release/3.0.2-indev-422/build-receipt.json`); **not installed, not
pushed, not published.** James owns all in-game
testing. `3.0.X-release`, `release/3.0.1` and the installed 3.0.1 are untouched.

## What it is

James's design: the 2-2-2 Super Single (ID36) with its front carrying axle
replaced by a four-wheel lead bogie — the classic Stirling Single shape. Appended
as **ID54 `s422`, "4-2-2 Stirling Single"** (never inserted; 55 IDs). It shares
everything else with the Super Single: the Stirling body recipe (delta -2 m),
slim 1.3 m boiler, fitted kit, single giant driver, Stirling motion and reverser,
spoked trailing axle, oilcups, contact meshes and refusal of a powered tender.

`WheelArrangement.IsSingleDriver(id)` (36 or 54) replaces the per-site `s222`
checks that the 4-2-2 shares: driver-weight fraction, no working-bore
calibration, no driven springs, lubricator/oilcup/big-end rules, curving,
steam connections, tractive diagnostics, structural checks, Mallet driver
groups, powered-tender policy, boiler diameter and contact geometry.

## Bogie geometry (no new assets)

`ShowProper4LeadingWheels()` activates the native second lead axle; then
`StirlingCarryingGeometry.Apply` (new 10-argument overload) moves both native
lead axles to Z10.75 and Z9.65 — ±0.55 m about the 2-2-2's front axle Z10.20 —
dresses both with the 80% native spoked wheel (tread radius 0.423 m) and moves
each native support with its own axle. The front bogie capsule stays at Z10.20,
the bogie centre. Bogie pivots and couplers stay native (like the 4-x-x).

Clearances (`Stirling/Authoring/bogie_clearance.py` → `bogie-clearance.json`,
plus the structural-matrix fleet row):

- Every authored kit vertex is outside each bogie wheel's conservative envelope.
  The closest is the front spring hanger, 23.6 mm inboard of the front wheel —
  the same lateral margin the 2-2-2's own front wheel has. Axle shafts clear by
  ≥122 mm.
- The authored front spring/axlebox (Z9.77–10.63, x≤0.665) sits between the two
  axles as the bogie centre. **It is retained, not hidden or re-authored.** It is
  inboard of the wheel faces (x≥0.6886), so it only shows between the wheels.
- Wheel tops (y0.884) are 0.5 m below the outside cylinders (bottom y1.39).
- Front flange at the pilot frame's lowest height (y0.3) is at Z11.194, 36 mm
  behind the pilot frame (Z11.23); flanges are 0.179 m apart; the rear bogie
  flange is ~2 m ahead of the driver.

Not modelled: bogie swing on curves against native parts, native S282 parts
other than the authored kit, and how the retained front spring reads in game.
If James wants the front spring/axlebox gone, the options are (a) a runtime
island trim of the joined `chassis_suspension_*` mesh (no asset change; the
front equaliser would then end at nothing), or (b) re-authoring the bundle.

An unconverted stock-length 4-2-2 (the structural running-gear matrix's stock
subject) uses the legacy 2.8 m prototype driver with the native 4-x-x bogie
positions, as the 2-2-2 does.

## Validation (offline; current source)

Scratch compile of this source: 0 warnings, 0 errors (core SHA256 843B4B35…575B,
version string 3.0.9.9-indev as Info.json). Native-fixture suites ran it inside a
scratch copy of the installed mod folder (same Stirling bundle EE3E41D2…). It is
not a release candidate and was not installed.

| Suite | Result | Before |
|---|---|---|
| Structural matrix | pass, 5,903 checks, 103 cases | 5,877, 102 |
| Radio settings | pass, 544 | 534 |
| Random lifecycle | pass, 1,553 | 1,543 |
| Catalogue continuity (rewritten, baseline d73d618c) | pass, 441 | broken (pwsh-only, 51 IDs) |
| PhysicsGate | pass, 101 / 22,785 / 18 | same |
| Body restore | pass, 1,946 | same |
| Body recipes (incl. fleet physics/mass) | pass, 926,364 | 926,208 |
| Body transitions | pass, 6,242 | 6,220 |
| Multiplayer | pass, 219 + 225 | — |
| Stirling motion tests | pass, 2,880 poses | — |
| AdditionalArrangements, DriverLayouts, ScotchGlider, ScotchRods, ExpressMountain, FourteenRendererState, FourteenSpacing, FranklinOutlets, LittleBoy, RearDriverFollowers, StructuralReadiness, SteamCheck, Quartering, BodyLength, BodyDimensions | pass | — |

Already failing at clean HEAD d73d618c with the same errors, untouched here:
BodyTransitionChecks (MultiplayerSync stub members), LubricationPolish
(`carLivery`), ScotchDispatch, ReviewRepairs, PrairieCylinders, PrairieMotion,
FrontCouplingMounts, RendererLifetime, PowerDiagnostics; PreliminaryPhysics
still expects 51 IDs. Stubs that compile the edited files gained `s422` and an
`IsSingleDriver` mirror so this change adds no new error to them.

## James to check in game

Select 4-2-2 from stock and from the 2-2-2; bogie on straight and curved track
(wheel/rail alignment, swing against frames and pilot), forward/reverse/slip,
save/reload, switch away and back, multiplayer join, and whether the retained
front spring between the bogie wheels looks right. The structural run grows to
103 cases.
