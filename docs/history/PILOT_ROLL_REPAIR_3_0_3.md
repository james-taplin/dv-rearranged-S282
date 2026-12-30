# 3.0.3-indev pilot reselect and joint restoration repair

14 November 2026. Branch `0.3.0-dev`. Installed at 13:23 GMT after James authorized
a full backup and installation. All 116 backup files and 45 installed package
files verified; settings preserved. James owns DV testing. Installation receipt:
`release/3.0.3-indev/pilot-roll/install-receipt.json`.
This follows Claude's independent review of the preserved morning test.

## Confirmed failure and repair

The unchanged preparation logic, extracted into `PrepareRequestedBody`, failed
in native Unity on the second ID20 in `19,20,20`. The fixture invoked the real
production preparation method and native LMS `MovePilot`; it replaced loader
construction/customization setup with measured fixture bindings. The failure
matched the manual log: the legacy pilot undo moved a committed front anchor
and `AssertCommitted` rejected both the conversion and rollback.

The legacy undo now runs only when no body is committed. All seven pilot-offset
arrangements have immediate reselections in the runtime body suite. Individual
dimension guards report field, expected and actual values. A failed stock
rollback marks the runner faulted instead of allowing more partial conversions.
This prevents the demonstrated path; it does not repair an already wedged live
object. Escape was not demonstrated to cause it.

Implementation: [preparation and geometry restoration](../../RearrangedS282/WheelRearranger.Conventional.cs),
[dimension guards](../../RearrangedS282/BodyLengthRestoration.cs),
[native transition fixture](../../evidence/body-length-tests/TenderProbe.cs).
Negative-control evidence: `build/pilot-roll-3.0.3/pilot-negative`.

## Joint experiment: correction to the original hypothesis

Rewriting the same `connectedAnchor` alone did **not** reproduce drift.
Repeating the old three-setter restore did. Isolating the redundant
`autoConfigureConnectedAnchor=false` assignment reproduced the same drift.
With native bogie joint settings, fixed rail bodies, explicit inertia and a
0.05-degree starting roll, the old sequence reached approximately 0.15646 degrees
after 60 cycles; untouched, connected-anchor-only and the production repair
settled approximately level. These are fixture results, not a reproduction of
the complete game's 18.448-degree tilt or its precise growth factor.

[JointAnchorRestoration](../../RearrangedS282/JointAnchorRestoration.cs) writes anchors
and the auto-configuration flag only when needed. Geometry, cab and tender
restores use it; cab/tender placement also avoids redundant flag writes. Changed
anchors and automatic mode are still restored. Native joint limits, drives and
body rotations are not overridden.

Run [Validate.JointRestoration.ps1](../../Validate.JointRestoration.ps1) with
`-ProductionCore build/pilot-roll-3.0.3/final-build/candidate/RearrangedS282.dll`.
It checks the actual candidate helper, retains both negative controls and tests
changed-anchor/automatic-mode restoration. Source:
[Probe.cs](../../evidence/joint-rest-pose-tests/Probe.cs).

## Structural reporting

[Stage2RuntimeChecks](../../RearrangedS282/Stage2RuntimeChecks.cs) records suite selection
and a `bodySuite` execution/skip explanation. A fresh stock subject still runs
the running-gear matrix first. Its boiler changes only in the subsequent body
phase, which requires verified restoration. An already converted subject starts
the body phase directly. That phase now has 38 ordered transitions.

Rotation failure retains a separate full exception and lets the case's mechanical
diagnostics run. The suite stops before the next case and attempts restoration.
Mechanical and attitude restoration have separate results; both are required.
A failure to capture the final pre-restoration pose no longer prevents the
restoration attempt. The body suite remains blocked after a rotation stop.

[The managed control-flow fixture](../../evidence/structural-body-tests/Program.cs)
uses the source-extracted body coroutine and phase/rotation helpers, with
controlled conversion/readiness boundaries. It does not execute the entire
running-gear matrix or establish gameplay acceptance.

## Final validation and package

All final checks passed against the staged candidate (build: zero warnings/errors):

| Check | Result |
| --- | --- |
| Structural/error/rotation control flow | 38 checks; 38-case runtime body sequence |
| Native joint controls and actual repair | 130 checks; old restore reproduces drift, repair stays level |
| Native body transitions | 424 checks over 47 transitions; anchors, mounts, tender and boiler normalization |
| Native save/load restoration | 1,930 checks over 61 hook visits |
| Detailed recipes/tender rollback/compatibility/fleet physics | 541,786 checks; six detailed geometry cases and 51 profiles |

The body fixture stayed below its 4 GiB cap. These counts are bounded assertions,
not proof against every runtime failure. All 161 production source files match
the compiled snapshot; all 45 ZIP members match staging and the desktop ZIP.
All 116 installed files were hash-verified unchanged.
Candidate-specific results, fixture hashes and process metrics are recorded in
`release/3.0.3-indev/pilot-roll/validation-receipt.json`.

Core SHA256: `8095A8344E03FDE60385F3B9DA634C3A9CE381783EA0E0C070C922ECC3FACE92`.
ZIP SHA256: `D75CA4E515F0BAE19CB5BC86EC2DC6901082DFA6D00B53C6B2F4D5E9B9EC8DEC`.
The build is `release/3.0.3-indev/pilot-roll/REARRANGED S282 B99 FORK 3.0.3-indev.zip`;
the desktop copy is in `Derail Valley Mods/Staged pilot and roll repair`.
The prior simple-mass build is preserved in the installation backup. The simpler dry-mass formula,
separate native water/steam normalization, Cruz suppression and oilcups remain.

For the installed repair, James should use fresh/reloaded disposable coupled
loco/tender with the rear clear, regulator closed and locomotive stationary:
repeat `0-10-2 -> 0-10-4 -> 0-10-4 -> 0-10-4 -> stock`, then run structural tests.
Keep any failed report, especially its rotation snapshots and body phase status.
Full-game roll resolution remains unconfirmed until that test.
