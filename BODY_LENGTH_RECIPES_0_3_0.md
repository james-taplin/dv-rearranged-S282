Current continuation: the reservoir blocker is resolved offline. Read [the relocation report](BODY_LENGTH_RELOCATION_0_3_0.md). The following describes the superseded measured-recipes checkpoint.

# Measured six-arrangement prototype — 0.3.0-indev

**Current status: BLOCKED, not accepted for installation.** The assembled raised
cylinders intersect reservoirs on both short layouts. Read
[the blocker and pending decision](docs/history/BODY_LENGTH_BLOCKER_0_3_0.md). Native shape and
transaction checks below do not establish assembled fitting clearance.

Branch `0.3.0-dev`. Native measurements from installed B99 `resources.assets` and
LMS 1.1.9, reconstructed read-only in the private Unity/Mono fixture. Native
geometry remains ignored local evidence and is not distributed.

| ID | Arrangement | Delta | Coupling distance |
|---:|---|---:|---:|
| 36 | 2-2-2 | -2.00 m | 11.56 m |
| 0 | 4-4-0 | -1.00 m | 12.56 m |
| 34 | 2-6-0 | -1.00 m | 12.56 m |
| 10 | 2-8-2 baseline | 0 | 13.56 m |
| 39 | 4-14-4 | +2.00 m | 15.56 m |
| 46 | 2-10-10-2 | +2.00 m | 15.56 m |

Native anchors: front `(0,1.05,12.225)`, rear `(0,1.05,-1.335)`. Measured barrel
span: car z 5.65..8.55 m. Controlled stretching preserves continuous boundaries,
radial dimensions, UVs, normals/tangents and material slots. The existing clipper
subdivides triangles at both planes. Middle span remains 0.90/1.90/2.90/4.90 m for
very short/short/stock/extended. No whole-locomotive scaling.

Sand dome (native z 6.425..7.932) translates rigidly by the map of its centre
7.1785125; its separated sand-line islands follow. The very-short bell translates
0.30 m rearward and its feed retargets, leaving about 0.12 m longitudinal clearance
to the relocated dome. Whistle, steam dome, cab and firebox remain fixed.
Reservoirs retain their mounts in this blocked candidate. The first cylinder/tank
check omitted the existing short arrangements' cylinder lift; the corrected test
finds introduced intersections on 4-4-0 and 2-6-0. It does not establish rotating-wheel
or curve clearance for any arrangement. Very-short pump placement reverses its feed
route: the existing round-elbow builder uses measured end rings instead of a
collapsed/negative scale. This prototype route uses the original body material.

Body/frame/board/rail meshes derive from retained originals every time. Existing
MeshFilters/materials/LOD renderer ownership remain; native coarse silhouettes
also resize. Player/item/camera surfaces use the same map; unreadable meshes are
extracted locally with the existing bundled exporter. Production Read/Write flags
are unchanged. Modern boxes/capsules/spheres and front ladder triggers follow the
surfaces. Old inactive substitute colliders are excluded.

Native integration correction: Awake reparents `[collision]` under the car and
walkable/item/camera groups under its separate interior. The prefab-path bounds
helper cannot find that live root. Publication resolves it and reuses the native
`BoundsUtil.BoxColliderAABB` conversion. Early physical ownership protects the
separate chain/hose mounts, anchors and collision from later wheel snapshots.

Short cylinders/guides/dry pipes/effects and leading axles follow the front; existing
precision rod retargeting consumes that cylinder datum. The giant-driver mechanism
remains unfinished. Its driver moves 0.25 m rearward, leaving over 0.12 m ahead of
the wheel sweep to the relocated cylinder rear plane; unfinished guides/dry pipes
stay hidden with the rods. Extended seven-driver and Mallet solvers retain native source
measurements in their denominators and extend the target front datum by 2 m.
Articulated frame caches distinguish legacy and resized bodies.

Manual single-player radio selections enable recipes. Missing save metadata and
automatic legacy choices retain previous dimensions. Unique recall and multiplayer
physical recipes are unsupported. Stock restores exact original mesh references,
anchors, collision shapes and dimension-cache values. Boiler simulation is unchanged.

Six actual-DLL measured-recipe cases passed in private Unity/Mono: native part
envelopes, retained widths/heights, material/UV/normal streams, modern surfaces,
front mounts, dimensions, stock mesh identity, repeat/pool restore, applied saving,
short front axle/cylinder shifts, both extended solvers and all three unreadable
native exports. The 573,108 assertions mostly check individual mesh vertices;
this remains six arrangements, not that many independent scenarios.
Native load-order/failure checks passed 1,915 assertions/60 RestoreCarState hook
visits. Synthetic clipper/section checks passed 2,781; legacy spawn/save ownership
passed 101. The 221 dimension-transaction checks retain explicit earlier-candidate
provenance where source is unchanged. Final reviewed-build receipts identify
hashes and the exact fixture/source snapshots. The last runtime correction is
the UMM label, which previously still said resizing was inactive.

Build corrections were concrete: a missing DV namespace (compile failure), the
different LOD1 pilot/frame schema, nested LOD0 pilot children, and that stale UMM
label. Superseded artifacts are not the handoff build. Fixture/docs changes never
rebuild unchanged production. The native inspector also emits the existing LMS
mesh-array warning during splitting; it appears in the original read-only baseline
and is not a clean-Console or gameplay acceptance claim.

No installation or DV testing. Private fixture boundaries are explicit: constructed
inactive native rigs, original measured geometry and LMS splitting; world/rail
placement and full sim/animation are outside scope. James owns gameplay acceptance
for appearance, motion, coupling, save/reload and curves.
