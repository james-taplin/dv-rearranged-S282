# Recent 2.x fixes adapted into 3.x — approved commit

James requested all recent 2.x fixes and a description before committing.
Target: `0.3.0-dev`, starting HEAD `baea311e48b851555eef42e6e140b30730137fdf`.
Source reviewed: `codex/fix-ownership-2.1.1` through
`6e271299dd0144183c0bcf51eed089708451012c`.
James approved committing this reviewed scope on 16 November 2026. This note
accompanies that local commit. No version bump, package, installation, backup,
push, gameplay automation or user-save edit was performed.

## Newly imported fixes

1. **Mountain 4-8-2 trailing axle** (`11d4a9d`): alternate small wheels now use
   the existing Mountain placement, retaining the trailing axle. The change is
   in the active 3.x `ApplyLegacyGeometry` dispatcher. The older duplicate
   switch is unchanged.
2. **Steam-pipe finish and repainting** (`6876448`): added pipes sample the
   measured native chassis atlas region and follow their locomotive's live
   livery material. Only owned pipe meshes are remapped; shared source assets
   remain untouched. Paint changes update native explosion-recovery material
   records, while exploded materials are excluded from healthy-state capture.
3. **Loco Ownership load safeguards** (remaining parts of `13595f3`): inspect
   the existing `_instance` without auto-creating an optional manager, and mark
   every active nested load state once native world deletion begins. Failed
   nested loads therefore cannot restore destroyed ownership controllers or
   old prices. The existing early Request patch registration is retained:
   LO can create its first manager later in the first new-world session, so
   moving registration behind the null-instance return would miss that session's
   changed-length recall spacing. Native Request placement/coupling is retained.

Production scope is five files: `WheelRearranger.cs`, `SteamPipePresentation.cs`,
`WheelRearranger.SteamConnections.cs`, `B99ExplosionMaterials.cs` and
`LocoOwnershipCompatibility.cs`. Existing 3.x body, boiler, gadget and MP logic
is retained.

## Fixes already present in 3.x

The 2.x 4-14-4 renderer fix (`6e27129`) is functionally covered by 3.x's existing
general prototype renderer owner. Actual hide/restore helpers and transition
order pass the adapted regression on the unchanged target HEAD as well as the
candidate. No second renderer-state list was added.

Earlier owned/oil-save, Franklin Model Tweaks pin visibility, atlas, fleet
truck/capacity and bounded audit fixes (`37fa2bc`, `77d48a6`, `35b9eb3`, `44146fa`,
`0ab7f2a`) were compared against current 3.x. Their functional fixes are already
represented; remaining differences are the existing 3.x physical/MP evolution.
Release metadata/install history from 2.x was not applied to the 3.x identity.

## Verification

One independent agent reviewed scope/reasoning and the final five-file diff.
It caught an initial Mountain edit in the obsolete switch; that edit was removed
and the active path corrected before the single integrated production build.

Evidence root: `build/merge-2x-20261116/`.

- Production Stage 3 core + bridge: build succeeds with zero warnings/errors.
- Mountain/Express: 40 assertions pass. The pre-fix target fails the new
  alternate-small-wheel trailing-axle assertion.
- Steam geometry: 1,570,599 assertions; presentation/material/recovery: 10,046.
  Both pass. Existing pre-import presentation baseline passed 8,488 checks.
  Managed fixture warnings about unassigned case fields are not production
  build warnings.
- 4-14-4 renderer lifecycle/seat: 312 assertions pass before and after the merge.
  The 2.x-specific creation-time state-capture fault is inapplicable to 3.x's
  existing general owner and is explicitly reported as such.
- Exact installed LO 1.7.0 methods with the candidate: 1,044 checks pass in EACH
  Harmony registration order; compatibility passes, findings empty. Includes
  existing purchase/sale/rebuy, native save/load and cached recall/failure paths,
  plus cold-manager and composed nested-load/native-deletion regressions.
- Native/reflection multiplayer boundary: 103 checks pass on candidate core
  and bridge, including physical profile serialization and world-load ownership.
- Old 3.x core `53EFBD...E6421` completes the expanded LO fixture with exactly
  five expected findings exposing the two imported safeguards. Receipt:
  `build/merge-2x-3x-20261116/independent/lo-old3x-negative/validation.json`.

Candidate core SHA256:
`BD480B2E4BE3582CBCF1D05040D6E7AB1703E584AD283B6A1321D0BB75858F93`.
Candidate bridge SHA256:
`394E5FE2EF310B4D2127EC17067066B841872DD1BB479145F719D55B00553D5A`.
Candidate directory: `build/merge-2x-20261116/candidate`.
Identity remains `3.0.7.3-indev` for this private compile; it is not a release
or installed package. Exact fixture/binary provenance is in the validation
receipts and `build/merge-2x-20261116/validation-receipt.json`.

Limits: managed hierarchy/mesh/LOD stand-ins and constructed native-world rigs
are offline checks. Nested LO hooks are composed around a real patched native
teardown with a controlled world, not a full recursive physical-world load.
Rail/economy/placement boundaries remain controlled. No assertion count proves
real peer transport, native multiplayer spawning/coupling, full game startup or
gameplay appearance. James performs DV testing.

The 2.x runtime report still has an unresolved `CreateBigEndCup` bearing-seat
error on 4-14-4. No proven fix for that trigger exists in the source tip, and
this merge does not claim to resolve it.

## Current installation and review boundary

The installed mod was independently checked: it is **2.1.2**, core SHA256
`20CE75DA1428D097A8BCD1E28FDEFAD5D38B8A60F399D9CB5242E689C3B6D9BB`.
It was installed by the separate 2.x work after the historical 3.0.7.3 install.
This task leaves that installation and the source worktree for 2.x unchanged.
No matching-version ZIP was duplicated into a backup.

Pre-existing dirty files and unrelated untracked work in the target checkout
remain untouched. The local commit contains only the five production changes,
focused regression sources and this handover update approved by James.
Installation would require a separate instruction. The validation receipt
preserves the original pre-commit file hashes and uncommitted validation state;
only this note and CURRENT_HANDOVER.md changed after that validation.
