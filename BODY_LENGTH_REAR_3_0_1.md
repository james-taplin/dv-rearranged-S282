# Rearward body rework — 3.0.1-indev

James corrected the design on 12 November 2026: preserve each arrangement's
existing running gear and bogies, extend the body rearward so the trailing axles
support the firebox and the cab overhangs. This supersedes the front-moving
0.3.0 recipes and reservoir relocation. The branch remains `0.3.0-dev`; James
explicitly requested the new build label `3.0.1-indev` and installation after
backing up the installed `2.1.1`. One agent independently reviews the coding.

| ID | Arrangement | Body delta | Rear anchor z | Coupling distance |
|---|---|---:|---:|---:|
| 36 | 2-2-2 | -2 m | 0.665 m | 11.56 m |
| 0 | 4-4-0 | -1 m | -0.335 m | 12.56 m |
| 34 | 2-6-0 | -1 m | -0.335 m | 12.56 m |
| 10 | 2-8-2 | exact stock | -1.335 m | 13.56 m |
| 39 | 4-14-4 | +2 m | -3.335 m | 15.56 m |
| 46 | 2-10-10-2 | +2 m | -3.335 m | 15.56 m |

The native front anchor stays z12.225 m. The existing measured plain barrel
cuts stay z5.65/8.55; the rearward map is the old sectional map minus the body
delta. Front geometry stays fixed, rear body translates by minus delta, and
the middle spans the difference. Detailed/coarse body models and native
player/item/camera surfaces share that map. Mechanical islands in composite
meshes retain measured chassis poses. Broad collision, cached bounds and native
logic length follow the rear anchor without replacing the logic car.

Removed length-driven short-engine compression/translations, extra giant-driver
shift, and extra 4-14-4/BigMallet solver targets. Their pre-body-length wheel
geometry remains. Original native reservoirs/pipes retain the existing
arrangement-specific poses; no raised tanks or new feed pipes remain.

The cab, whistle, dynamo, mud ring, blowdown, rear ladders and related effects
follow the rear body. Selective native cab/interior/access/control/audio roots
move together, including later interior and real/dummy control reloads. The
separate ECS-owned interior parent stays fixed because it also owns front
controls and coupling mounts. Native deletion restores audio child poses even
if the audio root has already returned to its pool. Front buffers/chain/hoses
stay fixed; canonical S282 has no rear visual coupling rig, so only the rear
anchor is required and rear visual mounts are optional.

Both chains/hoses must be detached for manual changes. Saved dimensions still
restore before saved connections through the existing all-car barrier. New keys
`s282-b99-rear-ID`, revision 1, prevent old front-moving recipes from silently
changing meaning. Legacy saves without physical metadata keep their old length.
Select from outside the cab: this prototype does not teleport an occupant.

## Evidence and limits

One integrated core/bridge build succeeded with zero warnings and zero errors.
The actual candidate DLL passed the six-case native geometry/lifecycle fixture
(512,964 assertions, mostly finite-vertex checks) and native restoration fixture
(1,915 assertions / 60 hook visits). The first covers measured body envelopes,
streams, fixed native bogie/drive transforms, unchanged engine-solver results,
unchanged front fittings, cab overhang, interior/dummy reloads, audio ownership,
stock/pool restoration and saved recipe identity. The second covers early native
connection ordering, rollback/failure policy and legacy handling on constructed
rigs. These use a private Unity/Mono player, not Derail Valley gameplay.

The geometry fixture initially assumed the coarse mesh was entirely deformable.
Its fixed low rear suspension sets the whole-mesh rear bound after shortening.
Body extent now uses the roof/barrel band above y2.5 m, while width and height
use the whole mesh (new cut vertices can change a height-filtered minimum).
Those were fixture corrections; the production DLL was built once and did not
change. Preserve the two failed runs as provenance. The build-time snapshot
retains the earlier fixture; final fixture sources/hashes are saved separately
under `build/body-length-rear-3.0.1/validated-fixture-source`.

One independent agent reviewed the runtime diff. Its three findings were fixed
before the build: real/dummy external objects are native properties, layered
audio must move by coherent parents, and native deletion must restore audio
children even after their root returns to its pool. Narrow re-review found no
further actionable issues. This is code review, not gameplay acceptance.

Installed 3.0.1-indev after re-verifying the full 2.1.1 backup and unchanged live
baseline. All 39 package files match after installation. Personal settings and
all unrelated/cached files remain unchanged. Receipts are under
`build/body-length-rear-3.0.1`, `release/3.0.1-indev`, and the Desktop package
folder. The build receipt records its earlier uninstalled build-time state;
`install-receipt.json` records the subsequent successful installation.

- Core SHA256: `B97AB8C440D49876A1EB825C9D91A9F88E882BA6E8B2D56C40C60FF8E99149F6`
- Bridge SHA256: `536882EB1A25A6F2C6D6CB19C3717257C46D3AEAC0D4405D000223C5B4EBA275`
- ZIP SHA256: `B99564DBB8B43F346E1DCF5FA6624609E2160DCD19DB00DF5A773B234F49D33B`

Historical 0.3.0 fixture counts do not establish acceptance of the rearward
design. Validation remains bounded to the six arrangements; no full conversion/
animator, gameplay, save-in-DV or curve-clearance acceptance is claimed. No DV
launch, push or publication. James performs DV testing. The unfinished 2-2-2
mechanism remains a known limitation. Use the radio from outside the cab.

The complete installed 2.1.1 was backed up before installation to:
`C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 2.1.1 before 3.0.1-indev\RearrangedS282`.
All 102 files matched SHA256 in the adjacent `backup-receipt.json`.
