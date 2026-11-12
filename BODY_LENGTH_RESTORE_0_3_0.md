# Saved-length restoration prototype — 12 November 2026

Branch `0.3.0-dev`; label `0.3.0-indev`. This implements the attached build-session
brief's bounded stopping point: early physical restoration, deferred completion,
snapshot ownership, applied-recipe persistence and a demonstrated failure policy.
Live resizing remains inactive. The production recipe catalogue is deliberately
empty until actual body/collider/fitting/LOD/running-gear recipes are measured.
Fixture descriptors are installed only into the private process by reflection;
their deltas and primitive geometry are not shipping recipes.

## Native availability and order

Installed `CarSpawner.SpawnLoadedCar` instantiates the native prefab, creates the
existing logic identity and places both bogies before returning to
`CarsSaveManager.RestoreCarState`. `TrainCar.Awake` prepares collision and
couplers before that. Original source is retained under
`build/body-length-restore-0.3.0/native/`. A baseline probe invoked the actual
RestoreCarState hook six times with native inactive physical rigs: logic identity,
both couplers, anchors and collision box were present while sim, entity conversion
and Mesh Splitter were absent. That is fixture-boundary availability backed by
native source ordering, not a full game-prefab spawn/playthrough claim.

The early stage uses only those synchronous physical objects. Current descriptors
can edit specified native collision boxes and the front anchor; rear anchor and
front height/alignment remain fixed. No bogie is repositioned at this stage.
Real recipes needing physical bogie placement before native track initialization
will need their own measured evidence and, if necessary, an earlier scoped hook.

## Two stages and ownership

`BodyLengthRecipe` identifies an exact arrangement/key/revision and template
baseline. Its saved member inside `RearrangedS282` is:

```json
"bodyLength": { "version": 1, "recipe": "authored-key", "revision": 1 }
```

Schema, key, revision, supported arrangement and native template geometry are
validated before native Load can delete existing cars. The early step runs in
the existing LoadingCarState postfix, before scheduling the old coroutine. It
checks the actual car baseline again, retains the same logic identity, applies
anchor/collision edits through `BodyLengthDimensions`, and records readiness only
after a successful commit. It does not wait for sim, ECS, LMS or a frame.

`BodyLengthRestoration` retains the true stock physical snapshot independently
from stock/prepared wheel geometry snapshots. Those snapshots dynamically defer
owned anchors/collision transforms and active coupling joints to this owner,
including snapshots captured before early restoration. Ordinary cars without a
physical owner retain their previous snapshot behavior.

The delayed coroutine completes the matching presentation only after normal
dependencies are ready. Completion checks the committed identity, anchors,
collision and dimensions before/after its recipe callback, never publishes the
length again, and is idempotent. No real presentation callback is shipped yet.
Stock restoration is a separate uncoupled transaction. Pooling restores the true
baseline and clears recipe/identity state, while retaining transform ownership
needed by already-created snapshots on the reused GameObject.

Saving uses the successfully applied descriptor, not preferences, pending future
changes or a failed attempt. Stock restoration removes retired physical metadata.
Missing data leaves legacy dimensions unchanged. Unknown data round-trips through
arrangement-state preservation and is explicitly refused by physical preflight;
the input JSON is never rewritten during validation.

## Failure policy and both endpoints

A load-wide batch knows every expected physical car before native loading starts.
The first RestoreCarConnections call verifies **all** required commits, regardless
of whether that call belongs to a locomotive or neighbour. Both ends must still
be detached at that first barrier. Later connection passes verify committed
geometry without requiring already-connected cars to become detached again.

Malformed/unknown/incompatible recipes return native load failure before any old
cars are deleted. A runtime early-stage failure is recorded; subsequent spawning
or the first connection raises a scoped load-abort exception. The Load finalizer
then invokes native cleanup of the failed new world and returns false. No saved
connection or post-load brake/settling continuation is allowed on that path.
The save file is untouched. The already-deleted old world is not recreated;
this is an explicit failed load, not a partially successful load. If native
cleanup itself fails, an aggregate fatal error propagates instead of success.
Unrelated native exceptions remain exceptions after cleanup. This policy relies
on tested native Load control flow and a finalizer, not an assumption that an
exception thrown from a restore postfix is sufficient.

Physical payloads outside a validated native world-load batch are explicitly
unsupported. Multiplayer physical-load restoration is refused pending separate
connection-order evidence. No automatic equipment disconnection, new DLL,
replacement logic identity, arbitrary slider or weakening of the guard.

## Validation and artifacts

Baselines ran once: native dimension bridge 221 checks, actual restore-hook
availability 31 checks, and existing managed spawn/save ownership 101 checks.
Final actual-DLL native-load results are recorded under
`build/body-length-restore-0.3.0/actual-core-validation/validation.json`.
The fixture uses the original installed native Load/RestoreCarState/connection
control flow, native joint construction and hose connection. World singleton,
rail/prefab spawning, deletion and post-load settling are explicit fixture
boundaries with inactive native component rigs. It is not a real game load.
All arrangement cases use only IDs 36, 0, 34, 10, 39 and 46.

Commands:

```powershell
.\Build.BodyLength.ps1
.\Validate.BodyRestore.ps1
```

One integrated core/bridge Release build passed with zero warnings/errors.
Actual candidate checks passed: **1,915 native restoration assertions**, 221
dimension assertions and 101 legacy ownership assertions. The restoration fixture
made 60 actual RestoreCarState hook visits. It covered both car orderings for
every requested ID, native joint anchors and both hoses, stock/prepared snapshots,
applied persistence, unknown/template preflight rejection, injected commit failure,
missing readiness, mismatched runtime baseline, failed-new-world cleanup, legacy
loads, repeated loading, pooling/new identity and deferred presentation failure.
The tests ran against core SHA256
`76A191E1D996D1B9FF5DF7F3162A1D9494FE56163F2F1442FA09CDDFA307EFFD`.
No additional production build was needed. Earlier unchanged 3,987 cutter / 2,781
synthetic section checks retain their original provenance and limits.
Output: `build/body-length-restore-0.3.0/`,
`release/0.3.0-indev/early-restore/`, and desktop folder
`REARRANGED S282 0.3.0-indev Early Restore`. Earlier candidates are preserved.
No install, DV launch, game save/profile creation, gameplay automation, publication
or multiplayer acceptance. James owns later DV testing.

All requested acceptance rows passed within these fixture boundaries. Real rail
placement, native full-prefab spawning, proximity-based coupler discovery, complete
native deletion internals and post-load stress/settling were not exercised. Joint
creation and hose connection themselves used native code; target discovery and
world infrastructure were supplied by the private fixture. These limits remain
separate from measured body geometry and James's eventual gameplay acceptance.
