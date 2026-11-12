# Short-body reservoir relocation — 0.3.0-indev

James chose to retain the -1 m 4-4-0 / 2-6-0 bodies and design reservoir/pipe
relocation. This authorizes continuation from the previous blocked checkpoint
84da737. No installation or DV testing is included.

Measured candidate mount: each vessel moves 0.40 m outward, 0.75 m upward,
0.10 m rearward from true stock, consistently in both LMS LODs. The existing
16-vertex mounting straps rotate 180 degrees about the vessel axis to form
lower saddles. Their feet reach y2.221 m and seat into the native board surface
around y2.231 m. Vessel bottom y2.362 clears the highest board by 112 mm and the
conservative full rotating-driver envelope by at least 276 mm on 4-4-0, 470 mm
on 2-6-0. The cylinder lifts +0.30/+0.21 m are included in validation.

Native port rings measure radius 0.0212466 m. New feeds use radius 0.02125 m,
50 mm rounded elbows, and the existing SteamDuctMesh builder. The main crossfeed
passes x+/-1.35 m, z9.65 m, y1.50 m ahead of cylinders, compressor and boiler.
The compressor branch leaves its native socket rearward then passes below it
at y1.0 m. Exact geometry and intended socket intersections are checked after
production fitting methods run, rather than relying on broad box overlap.

The two short recipes become revision 2. Revision 1 was never installed or game
tested in this session and is rejected explicitly. Other recipe revisions and
body deltas remain unchanged. There is no new save schema or dependency.

Physical contact surfaces move measured reservoir islands, invert their saddles,
retire original feeds and include new feed geometry. The drilling box follows.
The native body collision box widens from 2.35 to 2.90 m to enclose this layout;
the native 3 m cabin remains wider. Coarse LOD2 tanks move; native LOD3 omitted
tanks entirely, so its mesh receives the original low-detail LOD2 reservoir pair.
Native mesh/material/renderer ownership and exact stock restoration are retained.

Final offline validation passed on the actual 0.3.0-indev DLL. The native fixture
covers exactly IDs 36, 0, 34, 10, 39, 46: geometry/streams, dimensions, applied
revision, invalid revision rejection, repeat/pool restoration, fitting poses and
extended engine fit. Its 573,284 assertions are mostly per-vertex checks, not
that many independent scenarios.

The assembled clearance probe uses exported candidate meshes after the existing
+0.30/+0.21 m cylinder lifts, guide positions and compressor offsets, followed by
the production short-gear and fitting methods. Both sides in LOD0/1 pass:
- No vessel intersections with the tested body, cylinders, guides or fittings.
- No unintended pipe intersections with those parts, boards, frames or handrails.
- Intended socket insertion is confined within 60 mm of measured ports.
- Every native inverted saddle intersects the running-board surface as intended.
- Vessel/board gaps are at least 111.9 mm; conservative full-rotation driver gaps
  are 276.4 mm (4-4-0) and 470.4 mm (2-6-0), larger in LOD1.
- Raised pairs exist in coarse LOD2/3 and player/item/camera contact meshes;
  original underslung tank bodies are absent there.

The initial 0.35 m outward proposal touched native boiler-pipe brackets. The
corrected 0.40 m mount clears their envelope by about 25 mm. This concrete
correction justified the second integrated build. No unchanged production was
rebuilt for fixture or documentation edits. Native load-order/failure checks
passed 1,915 assertions/60 restore-hook visits on the first relocation DLL;
BodyLengthLoad/Restoration/Dimensions sources are unchanged in the final build.
The final actual-DLL native recipe fixture separately exercises its real early
physical geometry, saving and restoration. Earlier 2,781 synthetic geometry,
221 dimension-transaction and 101 ownership checks retain their explicit source
provenance; they were not rerun as unrelated broad tests.

Final core SHA256: 72492EF229CD36527E97EE04CA695BC8410916FDF20F739C86B11855408F6035
Final ZIP SHA256: 63C12FA3C56D5552229DA2D188AB39B9DCCABEACBA0E7FBBF6EE249E07A4B113
Package: release/0.3.0-indev/reservoir-relocation/final/
Build/evidence: build/body-length-relocation-0.3.0/final/
Desktop folder: REARRANGED S282 0.3.0-indev Reservoir Relocation Final

This is an offline-validated prototype. The fixture reconstructs the recorded
legacy geometry and calls production fitting methods; it does not run a full
conversion, simulation/Animator scene or DV gameplay. The existing LMS split
mesh-array warning remains in the private fixture as in its original baseline.
Appearance/material acceptance, full motion, coupling, real-save reload and
curves remain James-owned. No installation, DV testing, push or publication.
