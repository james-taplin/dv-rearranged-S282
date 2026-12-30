# 4-14-4 `CreateBigEndCup` runtime trigger — 17 November 2026

## Finding

The unresolved 2.1.2 error "Oilcup has no visible coupling-rod bearing beneath it on s4144"
is caused by the same 4-14-4 renderer defect repaired in 2.x commit `6e27129`.
It is not a separate oilcup or seat-geometry fault.

## Evidence

**Log sequence.** The reviewed session is `Player-prev.log` (SHA256 `69CE956D…AD2E09EF`,
matching `build/log-review-2.1.2-20261116/review.json` in the 2.x worktree).
- The automatic structural run created the 4-14-4 lazy parts (seventh driver and
  `[Rearranged seven-axle rod]`) after s2662 → s22222. Both cases built 12 extra cups.
- The manual sweep then visited `s222`, logged as "2-2-2 clearance prototype".
  In 2.1.2 this disables every MeshRenderer under both drives, lazy 4-14-4 parts included.
- Then came s2662 → s22222 → s4144. The 4-14-4 failed only on this return, when its
  lazy parts came from before the prototype visit.

**Mechanism.** Returning to an arrangement restores renderers from the prepared-geometry
snapshot, and 2.1.2's snapshot leaves out lazy parts, so the seven-axle rod renderer
stays disabled. `OilCupSeat.TryCouplingTop` skips any rod segment whose MeshRenderer is
disabled. The rear big ends then have no seat, so `CreateBigEndCup` throws and
`FailBigEndCups` falls back to native cups.

**Offline reproduction** (`build/oilcup-4144-trigger-20261117/probe`, local/ignored):
- Inputs: the 2.x fixture `evidence/fourteen-renderer-tests/Program.cs` at `6e27129`,
  run on the old 2.1.2 production extract (`fourteen-renderers-2.1.2/baseline`,
  without `fourteenRendererStates`).
- One change: the renderer assertion was turned into an observation, so the
  production `OilCupSeat` check can run.
- Result: "after 2-2-2: seventh part renderer disabled" for the wheel and the
  seven-axle rod, followed by `after 2-2-2: bearing rejected at -4.65`.
- The 2.x fix passes the same fixture without modification (338 checks; 2.x receipt).

## Status by line

- **2.x:** fixed in source at `6e27129` (candidate `D03B0766…ECEB54`). Not packaged or
  installed; installed core is still 2.1.2 `20CE75DA…C3B6D9BB`.
- **3.x (`0.3.0-dev`):** already covered. The general prototype renderer owner
  (`HideSingleSourceRenderers`/`RestoreSingleSourceRenderers`) records and restores
  lazy parts. The adapted fixture, which includes the production `OilCupSeat` seat
  check, passes 312 checks before and after the 2.x merge
  (`build/merge-2x-20261116/{baseline,final}/fourteen`).
- **No production source change was needed.**

## Remaining gap

Gameplay confirmation is James's. To confirm, install a build containing the fix, then
create a 4-14-4, switch to 2-2-2, return to 4-14-4 and check that no
`Big-end oil cups could not be created` error is logged and the rear cups are present.
The managed fixture does not exercise Unity animation, live cup construction or lids.
