# Independent review: S282 3.0.3-indev

Please review these failures with fresh eyes, read-only first. Identify the
failing state/ownership boundary and propose the smallest repair plus a targeted
regression test. Do not assume previous diagnoses or offline passes establish
runtime correctness.

**Checkout:** `B:\GitHub repo\rearranged-s282-multiplayer`, branch `0.3.0-dev`.
Installed code commit `c34b3e9`; HEAD `29b6f6a` adds installation documentation.
Installed core SHA256 verified: `D4415D0DA8906611135C26086E37BF5ABBA1F442483AD5BD0FDC1ACE2039CE2F`.
[Current handover](<B:/GitHub repo/rearranged-s282-multiplayer/CURRENT_HANDOVER.md>).

## 1. Structural test does not reach boiler/body resizing

James observed underframe changes but apparently no boiler-length changes.
The latest report confirms a running-gear sweep: **67/96 cases pass, 29 fail
with roll errors**. First failure: ordinary-tender 2-6-0 Mogul, case index 67,
1.103° cumulative roll. All six Erie-return checks fail; final stock restoration
fails at **18.448°**. There is **no bodyChanges section**.

On a fresh stock loco, the button chooses `RunAll`, whose initial sweep uses
`TrySwitchStructural`/`TrySwitchStage2`. The separate manual body-length suite
only runs after successful final restoration; rotation failure prevents it.
Thus the observation does not establish a broken boiler mesh recipe. Review both
the cumulative tilt and the test's phase reporting/coverage, without simply
removing its failed-restoration gate.

- [Structural entry and suite selection](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/Stage2RuntimeChecks.cs:37>), [body-phase gate](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/Stage2RuntimeChecks.cs:620>).
- [Two conversion entry paths](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/WheelRearranger.Conventional.cs:31>), [rotation snapshots/validation](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/Stage2RuntimeChecks.Rotation.cs>).

## 2. Manual 0-10-4 becomes impossible to change or restore

James reports successful manual selections through **ID20, 0-10-4**, then
accidentally pressing Escape. After resume the trailing truck looked wrong and
neither reset nor another arrangement worked. The Escape event itself is not
established by the logs. They do show a focus-return message, followed by:

`Committed saved body dimensions were changed by a later stage.`

The first stack reaches `AssertCommitted` through `RestoreEarly`; rollback then
hits the same guard through `RestoreStock`. Subsequent 20→19, 20→21 and 20→20
attempts refuse. The combined guard checks anchors, cached coupling distance,
logic length and bounds, but does **not identify which value differed**. That
missing expected/actual evidence is the first diagnostic gap. Trace native
pause/resume, optimization and cache ownership before proposing recovery. Nearby
DadsToolbox presentation messages are context, not proof of interference.

- [First failure and rollback stack](<B:/GitHub repo/rearranged-s282-multiplayer/build/claude-review-20261114/Player.log:14481>), [independent UMM record](<B:/GitHub repo/rearranged-s282-multiplayer/build/claude-review-20261114/UMM.log:6801>).
- [Ambiguous invariant guard](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/BodyLengthRestoration.cs:86>), [guarded stock recovery](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/BodyLengthRestoration.cs:139>), [dimension/cache ownership](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/BodyLengthDimensions.cs>), [manual transaction/rollback](<B:/GitHub repo/rearranged-s282-multiplayer/RearrangedS282/WheelRearranger.BodyLength.cs>).

## Evidence, validation limits and constraints

Preserved logs end around 11:14 GMT on 14 November; structural report is from
11:04. [Compact findings and hashes](<B:/GitHub repo/rearranged-s282-multiplayer/build/claude-review-20261114/summary.json>), [full structural report](<B:/GitHub repo/rearranged-s282-multiplayer/build/claude-review-20261114/structural.json>).
The evidence folder is local and Git-ignored; read it before another test overwrites live logs.

Previous five offline suites passed 8,982 checks but use constructed native
boundaries, not full gameplay. Review the [transition fixture](<B:/GitHub repo/rearranged-s282-multiplayer/evidence/body-length-tests/TenderProbe.cs>) and [validation receipt](<B:/GitHub repo/rearranged-s282-multiplayer/release/3.0.3-indev/simple-mass/validation-receipt.json>) for the missing lifecycle condition.

Retain the [simple mass formula](<B:/GitHub repo/rearranged-s282-multiplayer/SIMPLE_MASS_3_0_3.md>), separate native water/steam, existing Cruz suppression, full exception reporting and oilcup work. Do not revive runtime mesh weighing. Conversion requires a stationary, regulator-closed locomotive with its tender attached and the tender's far end clear. **James performs all DV testing; do not launch/control DV or install a review build.** Preserve unrelated dirty work. Return confirmed causes separately from hypotheses, with a bounded repair/test proposal; avoid a fleet audit or new framework.
