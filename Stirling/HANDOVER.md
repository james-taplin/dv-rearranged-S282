# Native unreadable fitting repair - 15 November 2026

3.0.7-indev source `282de28` repairs Super Single selection failing on the native
bell hammer. MeshFinder's existing export route now supports the four measured
unsplit fitting meshes (hammer, two detailed smokebox doors, headlight glass).
NativeFitProbe makes these donors unreadable: the old DLL reproduces James's
exception and the repair passes 47,077 checks, including restoration. Readable
reconstructed fixtures had hidden this gap. The obsolete mesh-volume mass check
is removed; current component-formula mass is covered by PhysicsProbe. See the
root CURRENT_HANDOVER.md for package/install evidence and remaining game tests.

# Integrated 3.0.3 status - 13 November 2026

Integrated into 0.3.0-dev as 2-2-2 Super Single at ID36, with radial boiler/mass
physics and oilcup rework. Read [../SUPER_SINGLE_3_0_3.md](../SUPER_SINGLE_3_0_3.md)
for the current circular fender relief, native side-entry crosshead oil mounts,
artifacts and independent offline results. The prior clearance hold is resolved
by these measured changes; final acceptance remains offline only.
Older branch/build/hash evidence below retains its historical provenance.

# Stirling Single — native fitting checkpoint, 13 November 2026

Branch `codex/stirling-single`, based on `a281384`; initial checkpoint `835e10d`.
James requested **stage and commit only**, regular images, and **no install**.
The ordinary checkout and installed mod are not authoring targets. James owns DV
testing; do not launch the game or create a QA profile/session.

This remains an opt-in Stirling-inspired conversion of the existing shortened
2-2-2, with its existing arrangement/save identity. It is not a dimensional GNR
4-2-2 replica. The current 222 barrel length is retained exactly. Standard builds
and legacy stock-length 222s keep their previous behavior.

## Current fitting

- Solid top-third driver fenders: James removed the initial Victorian apertures.
  Curved crown, edging and rivets remain. Original JSON and editable Blender
  source contain no extracted native geometry or textures.
- Barrel radius 0.65 m about Y2.6096185. Driver tread diameter 3.2594888 m, centre
  Y1.6298739/Z5.5260317, crown Y3.2596185. Existing shortened barrel reference span
  Z4.68204..8.88292 is retained; radial fitting never changes its Z coordinates.
- Carrying wheels use the actual native small-wheel mesh/effective radius0.355.
  Front centre Z10.20 is just ahead of the cylinder; rear Z3.10 is beneath the
  shortened firebox. Both centreY0.36. Native axle transforms and supports move
  before the existing Bogie axle-array rebuild. Bogie pivots/couplers stay native.
- New fixed cylinders, slidebars, rigid rods/crossheads and cylinder-cock spigots.
  Both native wheel quaternions drive the motion, preserving quartering and slip;
  no independent animation clock. Stroke0.68 m, connecting-rod length2.65 m.
  James's follow-up enlarged the rod to a 120 mm shank, 350 mm big-end outside
  diameter and 150 mm small end, with 90/50 mm bearing section thicknesses.
  Bearing bores, centres and stroke are unchanged. Conservative static bounds
  retain13 mm below the guard bead and12.5 mm inside the slidebars.
- Actual donor smokebox door, glass/lamp effects, bell/hammer, whistle, dynamo,
  stack and handrails follow the slimmer barrel. Reservoirs fit Z7.45..8.65 and
  move down0.32 m, clear of the driver and beneath the new boards. Their forward
  pipes blend back to the retained compressor. Obsolete springs/calipers and
  measured disconnected chassis brackets are hidden/removed per owned mesh.
  The retained inboard ashpan is lifted above the rear carrying axle.
- Eleven native particle holders are relocated: four cylinder steam outlets,
  two water drips, cylinder crack, chimney smoke/embers, whistle, safety release
  and dynamo steam. Existing readers, timing, shapes and ports stay native.
  Available per-car cylinder-cock audio holders follow their new cylinder centres.
- Native player/item/camera mesh contacts are refined inside BodyLengthPhysical,
  before its existing apply/restore/assert plan captures them. Whole measured
  obsolete islands are removed; closed authored guard/board/frame surfaces and
  wheel/cylinder envelopes replace them. Spoke openings are conservatively filled
  for contact; moving rods have no contact mesh. Broad crash boxes remain native.
  Boiler drilling capsule retains the shortened7.5 m total length, with radius
  0.65 m and the new axis. Reservoir boxes and upper fitting disablers also fit.
- Car Changer's existing ChangeObject, UseDefaultMaterial.Body and native
  BodyExploded lifecycle own the fixed mesh kit. Measured native atlas UV islands
  provide body/frame/metal roles; the driver has one material section. The same
  lease explicitly binds the newly created wheel/motion renderers to the actual
  donor material and updates their existing native explosion recovery cache.
  No helper DLL, extra radio entry, paint authority or saved configuration exists.
- Disposal restores per-car meshes, effect/axle/support transforms and collider
  properties before body-length restoration. Generated motion and fixed-kit
  geometry have distinct existing owners; retired bodywork is excluded from
  Rearranged's separate explosion registration.

## Evidence and limits

The original simplified Blender context from the first checkpoint is historical.
Current fit images are **Blender renders of actual production-method mesh output**
from an inactive, detached native S282 hierarchy in a private Unity/Mono fixture.
They use extracted native albedo/material maps, with Blender lighting. They are
not DV screenshots, full native shader reproduction, or gameplay acceptance.
Extracted geometry/textures remain under ignored `build/stirling-fit`.

The established body-recipe fixture was baselined against the original checkpoint
before fitting changes. It reuses actual native hierarchy/mesh measurements,
installed LMS splits, the compiled candidate DLL and installed Car Changer1.5.4.
No TrainCar Awake, simulator, radio conversion, save or game session is started.
Particle position tests seed inert emitters at the 25 exact native emitter
transforms; they test fitting/restoration, not emission/readers in gameplay.
Native paint/explosion tests use distinct material identity stand-ins inside the
Unity host, and actual native textures separately in renders. Native event
subscription and native startup behavior still need James's game acceptance.

Source/layout checks cover2,880 quartered poses, 14,417 assertions, sub-micrometre
rod-length error and at least66 mm crosshead guide-end margin. Original-kit
closed topology, UV island bounds and flange/fender clearances are checked.
The corrected bundle reopens with68 fixed meshes plus1 single-material driver;
positions/normals/UVs/indices match source, with no native textures/audio bundled.
Bundle SHA256: `3559D7792B03E43D75FDBA5E23316201368C47BFF1A0232DD2A9199C71D17F7D`.
Final core/bridge build passed with zero warnings/errors. The unchanged final
core passed 980 native fixture checks (including 617 material lifecycle checks),
plus all 30 contact rays and the boiler capsule checks. Original native meshes,
collider fields and effect-holder transforms restore after disposal.
Read `Stirling/Validation/last-result.json` for the exact hashes and boundaries.
Final staged ZIP/receipts: `build/stirling-fit/rod-final-reviewed`.
Passed fixture: `build/stirling-fit/confirmed-fit/run-e759a36da66f48ed98453e82d3473da7`.
Final native renders: `build/stirling-fit/confirmed-fit/preview`.

The inactive fixture required explicit native ExplosionModelHandler.Awake
bookkeeping on Car Changer child handlers before native recovery. This corrects
the fixture's intentionally suppressed Awake; it is not a production workaround.
Its initial null-reference failure and prior stale-board failure remain preserved
in earlier ignored run directories. No unchanged production was rebuilt for
fixture/report corrections.

The first native material experiment exposed an inherited mislabeled steel UV:
Franklin's .775/.8374 region is red under DVRTNew. Stirling now uses the measured
native tyre strip .155..195/.917..919. Do not reintroduce the old label. Review
also caught unregistered new-renderer repaint ownership and identity-container
headlight beams; both were corrected within the existing lease/native objects.
Contact verification caught separate native board-support islands above the new
board. Preserve these fixture corrections and exact provenance on later work.

Remaining acceptance is specific: James tests forward/reverse/slip motion,
steam/drip positions, walking/item contacts, repaint/burn/repair, save/reload,
switch-away/pooling and curved track. Fitted moving brake/oiling visuals remain
unfinished (inherited222 limitation). Dedicated coarse Stirling meshes are not
authored; shaped native LOD1 is retained at distance. Performance is unmeasured.
Do not turn this checkpoint into a fleet audit or additional gameplay automation.

## Reproduce

1. Generate original models with `Stirling/Authoring/build_model.py`; validate
   using `validate_model.py`. See the authoring README for Unity2019.4 inputs.
2. Rebuild the original-only bundle only after a concrete model/UV correction.
   Current exact-validated bundle is `build/stirling-fit/assets-metal-corrected`.
3. Run `dotnet run --project Stirling/Tests/MotionTests.csproj -c Release` after
   relevant layout/motion changes; do not rerun unchanged for documentation.
4. `Stirling/Build.ps1` builds core/bridge together and stages a complete local
   checkpoint from the hash-verified3.0.2 seed. It never installs or publishes.
5. `Stirling/Validation/Run.NativeFit.ps1 -Core <dll> -Mod <staged mod> -Label <id>`
   runs the existing private native player; dependencies/references are local.
   `render_native_fit.py` renders its exact exported geometry with private native
   material data. Validation and render receipts carry their explicit limits.

Record final source/core/bundle hashes, commit and staged ZIP when handing over.
Never package private settings, native textures, dependency DLLs or test exports.
