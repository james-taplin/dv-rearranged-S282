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
