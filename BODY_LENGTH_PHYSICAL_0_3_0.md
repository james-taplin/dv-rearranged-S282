# Physical bridge continuation — 12 November 2026

Subsequent build-session work resolved the pre-coupling restoration blocker in
the bounded native fixture. Current state and evidence: `BODY_LENGTH_RESTORE_0_3_0.md`.
This earlier bridge report is retained for provenance.

James approved the uncoupled-only physical prototype in the existing DLL, keeping
the six arrangements, `0.3.0-dev` branch and `0.3.0-indev` label. This resolves the
readonly/cache access question from `BODY_LENGTH_0_3_0.md`; a further native
save-order integration blocker is documented below.

`BodyLengthDimensions` captures the same native logic-car instance/GUID, original
anchor positions, coupling-distance cache, collision-bounds cache and logic
length. It rejects an inconsistent baseline or replaced/pooled identity. The
rear anchor and front coupling height/alignment are fixed. Before any geometry
callback, both couplers must be detached, both hoses disconnected, and coupling
joints/adaptation inactive. It never disconnects the player's equipment.

After its caller edits geometry, the transaction validates anchor separation,
derives bounds from edited native collision boxes plus anchors, and updates
`Car.length`, `_interCouplerDistance` and `_bounds`. The original instance readonly
field is explicitly written by reflection under Unity Mono; the logic car is
never replaced. Native track occupancy reads the new length on that same object.
Callback or commit failure rolls back geometry and dimensions, including an
already-resized previous state. If the geometry rollback itself fails, both
failures are surfaced and the caller must fault that car. Restoration requires
the original anchors and restores exact raw cache values, including zero/default
lazy-cache sentinels. No new dependency, global patch or shared definition edit.

The private native fixture uses inactive TrainCar/Coupler/BoxCollider components
and unregistered Car/Track objects, never a live locomotive or gameplay session.
Its IDs are exactly 36, 0, 34, 10, 39 and 46. Native-boundary tests pass **221
assertions**, including chain/hose/joint refusal, early refusal before geometry,
fixed rear/height, occupancy/bounds, identity, failed-edit rollback, failed-commit
rollback, repetition, previous resized-state retention and exact restoration.
Its deltas are test stimuli, not authored S282 recipes. The same test runs against
the built DLL through `Validate.BodyDimensions.ps1`; final hash/report:
`build/body-length-physical-0.3.0/actual-core-validation/validation.json`.
Earlier 2,781 synthetic section / 3,987 cutter checks remain applicable to
unchanged sources; neither is promoted into native-body appearance evidence.

Installed LMS was also inspected using copied local exports in the private
Unity player. The initial bounds inspection included unused subframe vertices;
this was corrected before authoring any coordinates. Each firebox subframe
references 241 of 31,491 stored vertices, actually spanning z -4.286843..-1.596902
before the loader offset. Corrected evidence:
`build/body-length-physical-0.3.0/inspect-referenced/`. No Read/Write settings changed
and no native mesh payload is packaged. Fixture-only corrections supplied Harmony
to its probe directory and disabled default content discovery that was resolving
duplicate System assemblies from nested private players. These did not require
production rebuilds. The first actual-DLL probe also needed explicit Harmony
preloading from its probe directory, reproducing UMM's normal preload; its initial
failure and successful corrected run are retained. Production was built once.

## Further blocker: coupled save restoration

The installed `CarsSaveManager.Load` first instantiates/restores every car, then
calls `RestoreCarConnections` for every car. That second pass invokes both
couplers' `InitFromSave` and reconnects hoses. Current Rearranged
`ConventionalSpawn.LoadingCarState` only schedules `ApplyWhenReady`, which first
yields a frame and then waits for sim, ECS/bogies and LMS readiness. Its body
restore would therefore occur after saved coupling joints already exist.

Keeping the uncoupled guard would leave resized saved cars at stock dimensions
during connection restoration; bypassing it would move connected anchors.
Neither is an acceptable silent fallback. The confirmed source is retained at
`build/body-length-physical-0.3.0/CarsSaveManager.cs`; the delayed mod lifecycle
is `RearrangedS282/ConventionalSpawn.cs`. This is a native load-order issue, not
a request for gameplay control or a failure of the dimension transaction.

**Paused here for discussion before enabling live arrangement resizing.** The
next coherent implementation needs a versioned recipe restore before native
connections, with failure resolved before joints are created, plus measured
body/collider/fitting/running-gear recipes. Old saves must retain stock length.
Do not bypass the guard, replace identities, silently defer mismatched dimensions,
or add another DLL/loader framework. The current ordinary delayed arrangement
coroutine cannot by itself restore physical length.

New output: `build/body-length-physical-0.3.0/` and
`release/0.3.0-indev/physical-bridge/`. Desktop folder:
`C:/Users/james/Desktop/Derail Valley Mods/REARRANGED S282 0.3.0-indev Physical Bridge/`.
The original foundation archive remains preserved. All labels state live resizing
inactive. The new bridge has no gameplay call sites, and no production body,
fitting, running-gear, LOD, collision, save-schema or network recipe is active yet.
No install, DV launch, save/profile creation, game automation or publication.
