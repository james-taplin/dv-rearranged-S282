# 0.3.0 body length development — 12 November 2026

Branch: `0.3.0-dev` (exact name requested by James).
Build label: `0.3.0-indev` (also explicitly requested; do not change to the
report's suggested 3.0.0 or infer a 2.x successor).

## Current state

The latest build demonstrates the two-stage restore path and failure policy in
`BODY_LENGTH_RESTORE_0_3_0.md`. The access and load-order blockers described below
are resolved at that bounded stopping point. Live body resizing stays inactive
until real body/physical/presentation recipes are measured and registered.
The following records the preceding foundation/bridge stages for provenance.

James subsequently authorized the uncoupled-only physical prototype in the
existing DLL. `BodyLengthDimensions` is now implemented and proven against the
original installed game assembly under the existing private Unity/Mono player.
It changes the native dimension state on a detached fixture rig, with guards,
transaction rollback and exact restoration. This resolves the initial readonly
field/cache access question without a new dependency or car identity.

**Live arrangement resizing remains inactive at a further integration blocker:**
saved couplings are reconstructed before the current delayed arrangement restore
runs. A saved resized car must regain its body dimensions before that coupling
phase. No production cut coordinates or length deltas have been authored or
wired into live cars. The new dimension helper has no gameplay call sites.
No installation or DV launch is authorized by the build request. James owns DV
testing. See `BODY_LENGTH_PHYSICAL_0_3_0.md`; the original foundation evidence
and its old build remain preserved.

The attached feasibility report was read in full. Its current-source reference
was verified against this checkout's current handover, installed 2.1.1, installed
LocoMeshSplitter 1.1.9 and installed game code. This checkout had substantial
uncommitted 2.1.1 work before branching; all of it was preserved. The original
HEAD, working tree inventory and source hashes are under
`build/body-length-0.3.0/baseline/`. No pre-existing edits were committed or reset.

## Requested initial matrix

| Arrangement | Existing ID | Preset intent |
| --- | --- | --- |
| 2-2-2 | 36 | Very short |
| 4-4-0 | 0 | Short |
| 2-6-0 | 34 | Short |
| Native 2-8-2 | 10 | Exact stock baseline |
| 4-14-4 | 39 | Extended |
| 2-10-10-2 | 46 | Extended |

`BodyLengthPresets` records exactly these six cases. Unsupported test cases
return false; they are not silently opted into resizing. The 2-2-2 remains the
existing giant-driver clearance prototype with unfinished hidden rods; selecting
it for this test does not complete that mechanism. The two extended arrangements
need separate running-gear recipes even if they eventually share body geometry.

## Implemented independent geometry foundation

`BodySectionResizer` reuses the existing `ArticulatedFrameClipper`. It clips
triangles at both ends of a specified plain local-Z span, keeps the rear rigid,
stretches/compresses the middle and translates the front by the total difference.
This is the selective stretching part of the report's hybrid approach. It is
not yet an arbitrary removable slice, contour bridge, welded join or end cap.

The three owned meshes retain material slots, eight UV channels, colors,
normals and tangents. The middle uses the appropriate normal inverse transpose
and tangent transform. Zero change borrows the exact original mesh without even
reading its CPU data. Results have explicit, idempotent disposal; the source is
never changed. Callers must always start from the retained original, keep each
section's source transform, and release results when restoring or disposing.

Arbitrary cut positions are intentionally absent. This method does not by
itself establish a clean S282 boiler seam, texture appearance, caps on exposed
frame ends, fittings, LOD membership or collision. Actual part recipes must come
from the local native geometry. No production Read/Write settings changed.

## Physical-length investigation and discussion point

James chose **investigate physical-length integration**, rather than a visual-only
prototype, after the initial blocker was reported. The bounded investigation
decompiled the actual installed game and Mesh Splitter assemblies. Evidence is
in `build/body-length-0.3.0/native/`, with assembly hashes in the build receipt.

Confirmed findings:

- `TrainCar.InterCouplerDistance` lazily fills private `_interCouplerDistance`.
  `TrainCar.Bounds` similarly fills `_bounds`, using collision boxes and the
  coupler anchors. Neither property has a setter or public refresh method.
- Both `InitializeNewLogicCar` and `InitializeExistingLogicCar` construct a new
  `DV.Logic.Job.Car` using the current `InterCouplerDistance`.
- `Car.length` is a public **readonly instance field**, written only by its two
  constructors. No native resize method exists on that type. Recreating the
  logic car would also touch identity registration and subscribed state; it is
  not an acceptable casual refresh operation for a saved locomotive.
- `Track.OccupiedLength` sums current `Car.length` values on every access. There
  is no separate occupied-length cache on that type to invalidate, but an old
  logic-car length would give incorrect occupancy after moving the coupler.
- `Coupler.CreateRigidJoint` captures the joint anchors when coupling. Moving
  a connected front anchor alone would not update the connected joint safely.
- `S282AMeshLoader.MovePilot` translates the pilot, front frame pieces, buffers,
  front coupler and chain/hose mounts, then reloads gadget transforms. It does
  not update the above dimension fields or resize the full collision envelope.
  Existing Rearranged geometry snapshots already restore chain/hose mounts.
- The inspected `TrainCar` entity-conversion initialization does not put a
  vehicle length into its adhesion or position-monitor data. This is bounded
  evidence, not a claim that every native or third-party length consumer has
  been audited.

**No supported native live-length refresh was found.** Physical resizing will
need a small explicit integration in the existing Rearranged DLL to update
the constructor-only logic-car length and native caches transactionally.
The current Harmony/publicizer dependencies already provide access tools; no
new DLL, library, vehicle identity or general mesh framework is justified.
This initial access blocker is now resolved by the per-car dimension transaction
described below; it has been proven under the native Mono runtime.

James approved the recommended uncoupled-only first physical prototype (both
locomotive couplers detached for length-changing transitions, including
restoration), retaining the same logic-car identity and restoring all dimensions
on failure. Whether to permit a tender on the unchanged rear anchor can be
considered later; it is not an initial requirement. A saved car
and its synchronized peers also need the same versioned recipe, with old saves
remaining stock length until deliberately converted. Do not silently shorten
every old saved 2-2-2/4-4-0/2-6-0, or extend old saved large arrangements.

Before activating a body recipe, the coherent change must include collision,
all body LODs, front fittings/effects, coordinated running gear/physical axles,
exact restoration and save/sync ownership. A visible helper result alone is not
a physically resized locomotive. Native boiler capacity and mass stay outside
this initial feature.

## Bounded validation

The unchanged plane cutter baseline passed 3,987 assertions / 206 partitions
before this implementation. The new section helper passed 2,781 assertions
across the six requested arrangement mappings using a synthetic two-material
tube. It covers front/rear datums, positive span, both seams including UVs,
winding, attributes, repeated derivation, exact stock, disposal and invalid input.
The tube's test deltas are **fixture values, not S282 length recipes**.

Commands:

```powershell
.\Validate.ArticulatedGeometry.ps1 -OutputDirectory build/body-length-0.3.0/baseline/clipper
.\Validate.BodyLength.ps1
.\Build.BodyLength.ps1
.\Validate.BodyDimensions.ps1
```

Reports: `build/body-length-0.3.0/baseline/clipper/validation.json` and
`build/body-length-0.3.0/validation/validation.json`. Original foundation compilation/package
evidence is in `build/body-length-0.3.0/build-receipt.json`.

No Unity Editor or game runtime claim follows from these mesh stand-ins or DLL
compilation. Gameplay appearance, coupling, curves, collision and live multiplayer
remain untested. There is no useful new DV body-length acceptance test yet because
live resizing is inactive. Do not install this foundation over the stable build
without James's separate authorization.
