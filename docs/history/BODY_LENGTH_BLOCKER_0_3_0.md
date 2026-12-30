Historical blocker: James chose reservoir/pipe relocation; see BODY_LENGTH_RELOCATION_0_3_0.md for its completed offline validation. The candidate described below is superseded.

# Paused: shortened cylinders intersect reservoirs

The `0.3.0-indev` candidate builds, but is **not accepted for installation**.
James requested a pause for blockers. No installation or DV testing occurred.

Measured static intersections use the installed LMS triangles in car coordinates,
including the actual mirrored part transforms. The existing arrangement changes
must also be included: Show4Drivers lifts cylinders 0.30 m, Show6Drivers 0.21 m;
both move reservoirs 0.10 m rearward. The new short recipe then moves cylinders
1.00 m rearward while retaining those reservoir mounts.

| Case | Cylinder Y | Added cylinder Z | Reservoir Z | Surface crossings per side |
|---|---:|---:|---:|---:|
| 4-4-0 short | +0.30 m | -1.00 m | -0.10 m | 191 |
| 2-6-0 short | +0.21 m | -1.00 m | -0.10 m | 163 |
| Existing 4-4-0, stock body length | +0.30 m | 0 | -0.10 m | 0 |
| Existing 2-6-0, stock body length | +0.21 m | 0 | -0.10 m | 0 |
| 2-2-2 very short, this pair only | 0 | -2.00 m | 0 | 0 |
| Native 2-8-2 baseline | 0 | 0 | 0 | 0 |

These are distinct triangle surface-crossing points, not penetration depth or
clearance margins. Positive crossings prove introduced intersections. Zero counts
do not establish rotating-wheel, curve or complete fitting acceptance.

The earlier cylinder/reservoir check used stock cylinder height and omitted the
arrangements' existing lift. Its no-intersection conclusion does not apply to
the two short layouts. The six-case native shape/dimension fixtures still pass,
but exercise short-gear translation independently, not the full legacy conversion.
Their large per-vertex assertion count did not establish assembled clearance.

Evidence: `build/body-length-real-0.3.0/measurement/arranged-clearance.json`.
Reproducer: `evidence/body-length-tests/measure_clearance.py`, using original LMS
part transforms from the private `inspect-transformed/lms-lod0.json` export.
The original mesh-array warning in LMS splitting also appears in the initial
read-only baseline; this is not a clean-Console or gameplay acceptance claim.

Pending design choice, already asked of James:

1. Keep the 1 m short body and design a measured reservoir/pipe relocation
   (recommended). Check the relevant driver sweep, boards and contact surfaces
   before authoring the relocation.
2. Reduce the short preset to retain the present reservoir mounts. Its smaller
   shortening must be measured against the assembled geometry first.

No relocation, smaller replacement delta, broad clearance sweep or new build has
been started after finding this blocker. The existing candidate is preserved as a
blocked checkpoint. Its two short layouts remain enabled in that unaccepted DLL;
do not treat it as a gameplay-ready package.

Candidate core SHA-256:
`839EEC61FD237FA3EDD4B285C761BC2C696930B394854888949BBC26EA42A6E8`.
Archive SHA-256:
`3E82F2C058C0A9E8CA146C1E123D544EC60BFC7B37CAE374EDA708C2DD7C69D3`.

Independent completed work: real measured body recipes, modern contact surfaces,
front mounts/caches, LODs/fittings, manual single-player dispatch, persistence and
native early-restore failure barrier. Final candidate native shape/transaction
fixture: 573,108 mostly per-vertex assertions, six arrangements. Native load-order
fixture: 1,915 assertions/60 restore-hook visits. Existing synthetic section checks
2,781; ownership 101. Retained 221 dimension checks have explicit prior-candidate
source provenance. No full simulation/animation, gameplay or multiplayer acceptance.
