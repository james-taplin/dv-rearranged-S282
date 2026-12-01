# Bounded 2.1.1 audit-fix regression evidence

Run the existing `Validate.FleetFeatures.ps1`, `Validate.Multiplayer.ps1`,
`Validate.RadioSettings.ps1`, `Validate.IndependentMultiplayer.ps1`,
`Validate.ArticulatedSimulation.ps1`, `Validate.RendererLifetime.ps1`, and
`evidence/hidden-linkages/validate.ps1` with isolated output directories.
`Validate.ExportCache.ps1` here extracts the actual MeshFinder export/cache method
and tests it with file, process and OBJ-import boundary doubles. It verifies
session refresh, repeat reuse, deleted-cache recovery, import failure, source-name
normalization and separate caller-owned meshes. Exact normalization/geometry is
covered by the existing hidden-linkage fixture, not the importer double.

The multiplayer fixture now extracts the actual running-gear readiness predicate;
conversion and transport remain boundary doubles. Save tests use the native engine
implementation. The existing private Unity player loads the actual candidate
through `UnitySmoke.cs` (runner assembly argument `UnityFeatures.dll`). It is not DV.

Original-source snapshots and five expected-failure controls are retained under
`build/audit-fixes-2.1.1/`, alongside baseline/final reports and the candidate DLLs.
The force-routing fixture measures managed allocations; linkage tests count mesh
uploads. Neither claims actual game performance or gameplay acceptance.
