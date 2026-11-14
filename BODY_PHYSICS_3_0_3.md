> Current mass model: see [SIMPLE_MASS_3_0_3.md](SIMPLE_MASS_3_0_3.md).
> The fixed stock-based formula supersedes all runtime mesh weighing and
> geometry-derived centre-of-mass statements below. Native boiler water/steam
> capacity and normalization remain unchanged. Earlier measurements are history.

> Super Single integration update: see [SUPER_SINGLE_3_0_3.md](SUPER_SINGLE_3_0_3.md).
> ID36 now uses the slim1.3m boiler profile and authored geometry mass; the
> earlier length-only Single measurements below are historical. The integrated
> oilcup-clearance hold is resolved by measured fender reliefs and native side-entry
> crosshead seats. The integrated build is staged with bounded offline validation.

# Fleet body and geometry-derived physics — 3.0.3-indev

Implemented on `0.3.0-dev`, with bounded offline validation complete.
3.0.3-indev is staged only; installed 3.0.2-indev remains unchanged. Gameplay
acceptance awaits James. See BODY_PHYSICS_FLEET_PLAN.md for the complete map.

James first requested waiting for component reference measurements, then clarified
that geometry and material density should supply an accurate-enough engineering
estimate for boiler, wheels, axles, rods, frames, boxes and gear in this build.
That later instruction supersedes the weight hold. Calculated weights are
explicitly estimates, not historical weighing records or measured wall gauges.

## Native measurements

Installed resources.assets SHA256:
`3E1EF2E596A76C7AB9F7D1B9EE3AAFA52BC1565D506095E99AC910DA3A35B5CF`.
The read-only definition prefix reader uses native serialized field order;
the release file strips custom MonoBehaviour type trees. Its initial generic
reader failure was a fixture limitation, not evidence of a malformed asset.
Final fixed-prefix extraction records offsets and sizes privately under
`build/body-physics-3.0.3/measurement/native-physics.json`.

S282: diameter 1.7 m, length 8.8 m, capacity multiplier .85, thermal insulance .04,
spawn water 13,000 litres, spawn pressure 1 bar absolute; safety valve opens at
15 bar absolute and closes at 14.8. Crown-sheet level .60. Native firebox: 150 kg
coal capacity, 120 s burn time, efficiency .5. These are simulation parameters,
not a claim of historical S282 dimensions or boiler design certification.

The native formula is `pi*(D/2)^2*L*.85*1000` litres. The selected body delta
changes L, not D or the coupling-distance ratio. Native factory-derived volume,
aspect ratio, exterior heat conductance and repair/spawn water are kept coherent.
Firebox output, operating/safety pressures, cylinder geometry and finite shared
steam supply stay under their existing native mechanisms.

## Mass derivation and assumptions

Mass is `volume * density`, using 7,850 kg/m3 as the steel modelling density.
Source native/LMS mesh vertices remain in private build evidence; the DLL embeds
only derived scalar metrics and centres for unreadable native meshes. Authored
or resized readable geometry is measured directly. No production Read/Write
flags or original game assets are changed.

At first preparation, capture the stock component ledger and native dry mass.
The difference between native dry mass and identified components is a fixed
residual for unmodelled machinery, fittings and internal construction. Each
conversion adds/subtracts the actual selected component differences. This keeps
the stock baseline exact without multiplying all steel densities to force a fit.
The residual is not silently removed from short engines. Consequently a compact
S282 derivative is not claimed to weigh the same as a historical small engine.
The measured native-geometry fixture identifies approximately 42.45 t of parts
and leaves 68.55 t in that stock residual; the estimated shell/tube increment is
1,351.3 kg per metre. These are fixture/model figures, not a weighing record for
every complete runtime configuration. Unmodelled internal equipment remains at
the stock residual's centre; the centre-of-mass result is consequently also an
estimate. Native operating water mass is added by the game's resource controller.

Only active detail geometry is counted; lower LODs, disabled source copies,
collision meshes, glass, coal presentation and the whole unsplit body are
excluded. Driving wheel geometry already includes visible axle sections; no
second generic axle allowance is added. Added tender machinery and removed
tender wheelsets are accounted on that tender's own mass controller.
The catalogue includes the tender's `axle_LOD0` and `bogie2_LOD0`; the LOD0
suffix is detail geometry, not a reason to omit it. LMS sections retain source
body mesh names, so the whole-body exclusion uses their object identity/name.

Solid components use oriented triangle volume, including actual scale and
mirroring; moments use volume centroids. Open mesh boundaries are recorded by
the offline audit. These meshes are render models, so their signed envelope
volumes are approximations where unseen surfaces are omitted. Thin/hollow parts
use surface area with explicit effective wall assumptions: cab/toolbox 3 mm,
reservoir/stack 6 mm, sand dome 4 mm, smokebox door 10 mm, pipes 3 mm, running
boards 6 mm, cylinder-casting equivalent wall 40 mm. These assumptions avoid
treating a cab, tank or cylinder housing as solid steel. Unreadable native thin
parts use an area scale approximation; their geometry is ordinarily unchanged.

The barrel model uses a 22.225 mm shell and a representative mixed-tube wall
ratio. The reference mix is 121 small tubes (57.15 mm OD, assumed 3.4 mm wall)
and 43 flues (133.35 mm OD, 3.96875 mm wall). It is scaled to the native excluded
volume budget `(1-capacityMultiplier)`; those counts are a reference ratio, not
an assertion that the S282 contains those tubes. Shell/tube-sheet ends and
firebox are not lengthened by this operation. The unmodelled fixed residual
includes equipment not reconstructed here; no arbitrary extra power accompanies
the added steel or capacity.

Reference sources: the [Sir Nigel Gresley Locomotive Trust boiler table](https://www.sirnigelgresley.org.uk/chime-archive/mob-abofb-09.shtml)
records shell and tube construction for a real comparator, not the S282.
The [National Board construction description](https://www.nationalboard.org/index.aspx?ID=218&pageID=164)
explains separate shell, water spaces, tubes and firebox. The [AISC research report](https://www.aisc.org/globalassets/aisc/research-library/milek-fellowship-final-report_thin-flooring-system-for-steel-structural-systems.pdf)
uses approximately 7,849 kg/m3 for steel. Rounded 7,850 is the explicit model
constant. None of these sources measures the fictional game's component masses.

## Native integration

Per-instance dry mass uses the installed controller's private CarMass setter and
public UpdateTrainCarMass. Shared vehicle types are never edited. Native resource
mass remains separate, so water weight is not added to dry mass. Manual conversion
now normalizes water/steam inventory and total enthalpy by new capacity / current
capacity, preserving native pressure and water-fill percentage. This deliberately
exchanges inventory and stored heat at conversion; it is not mass/energy
conservation or a free refill to a fixed level. Existing saves and normal
simulation do not normalize. Native water-mass and heat readouts update with the
vessel; the native resource controller remains responsible for operating mass.
Overfill, exposed crown sheet on the target grade, and unsafe pressure still
refuse before applying. The locomotive must remain stopped with regulator closed.
 The native half-body/half-bogie mass split stays; incremental mass
moments adjust the body centre while preserving bogie placement.
The stock whole-car moment is captured once. Current bogie positions are used
only to solve the new body's share of that moment, preventing an artificial
half-stock-mass displacement when an existing arrangement moves its bogies.

Rated design mass retains the established 124 t stock reference, adjusted by
component mass and the change in a fixed nominal fill. Current water use cannot
change cylinder sizing on a repeat selection. Static axle shares use equal
vertical stiffness and longitudinal force/moment equilibrium, with zero tensile
wheel loads and existing rated driver-load ceilings. This is a documented load
estimate, not a reconstructed spring rig. Native adhesion remains responsible
for actual rail/sand/weather/slip. The powered tender uses its own rated mass.

Manual boiler conversion computes native equilibrium at the new volume while
preserving mass and enthalpy, and rejects unsafe fill/pressure before geometry
changes. Current damage, firebed fuel and connected simulation ports survive.
On failure, restore prior parameters, body/gear and tender placement. Deletion
cleanup restores coherent stock parameters/vessel; native B99 currently excludes
locomotives/tenders from its pool, so that cleanup is defensive, not an observed
S282 reuse claim.

Boiler and mass selections are separate versioned save members. Old body-only
3.0.2 saves stay on legacy physics until an explicit conversion. Validate new
metadata before native world deletion; restore boiler capacity before native
water/pressure reconstruction. Rebuild selected component mass with delayed
geometry and refresh native rigidbody/joint masses. No saved consumables are
reconstructed from an old stock-capacity fraction.

## Validation and provenance

Core/bridge build: zero warnings/errors. Candidate core SHA256
`8CC0045AE3D796897DAF014B5333A1601166998F1F57DAAAF02F42E005BBAEE8`;
bridge `6631C7ED0FC002C6AA57F52B3CDB8DE34C47015B47E861568598B81A1383BCFA`.
Build/source receipt: `build/body-physics-3.0.3/corrected-build/build-receipt.json`.
The second production build corrects concrete mesh-filter/catalogue and frozen
moment errors. No production rebuild was made for subsequent fixture/doc edits.
Two stale source comments were corrected after compilation; executable code is
unchanged from the recorded source snapshot.

Native restoration: 1,930 checks / 61 actual hook visits, including old-body
saves, invalid new metadata before world deletion, mass-only selection,
connection ordering and failure cleanup. Evidence:
`build/body-physics-3.0.3/restoration-fixture-corrected/validation.json`.
Focused native mass fixture: 24 checks including actual moving gear/split frames,
removed driver/frame subtraction, known added steel volume, positive mirrored
mass, no accumulation, fixed stock moment, native rigidbody mass distribution,
restoration and force/moment-balanced axle shares. Evidence:
`build/body-physics-3.0.3/mass-confirmed/validation.json`.

Final combined candidate: **540,935 checks passed**, including the six detailed
body cases, attached-tender transaction, installed Cruz/Car Changer lifecycle,
all 51 native boiler/body profiles, conservation/refusal cases and the mass
section. Most checks are individual vertices, not distinct gameplay scenarios.
Evidence: `build/body-physics-3.0.3/memory-fix-validation/validation.json`.
The native run completed in 163.24 seconds with a sampled peak working set of
2,926,665,728 bytes (2.73 GiB), under the 4 GiB / 180-second fixture limits.
The core hash matches the build and earlier restoration evidence above. Logs
contain only the two inherited LMS vertex-array warnings seen in the baseline;
no new exceptions were found. The raw result's old phrase "No sim" means no
complete car/rail simulation: native boiler/vessel and mass-controller methods
are explicitly exercised by the added physics section.

Fixture corrections are distinct from production corrections. The old body rig
omitted moving meshes and was unsuitable as a complete mass baseline. Its
inactive bogie rigidbodies also had no live world-centre cache; standalone active
native rigidbodies now model that explicit boundary. Private-method Harmony
failure injection caused a native fast-fail; injection now targets the
transaction entry point. Those fixes did not explain the combined memory growth.

The combined-memory cause is now confirmed: `BodyLengthMesh.Resize` and section
disposal schedule temporary Unity meshes with `Object.Destroy`. The fixture
ran repeated conversions in one coroutine step, preventing end-of-frame native
destruction. Managed GC was enabled and could not release those pending native
objects. This was fixture lifecycle starvation, not a new mass-ledger leak.

The guarded reproductions (`memory-isolation-01` and `memory-isolation-02`)
exceeded 4 GiB during the first detailed case. The phase trace measured Unity
allocation rising from about 81 MB to 1.43 GB at physical resize. The fixture
now advances a real player frame between physical/presentation resizes and
after case cleanup, including tender and 51-profile loops. The same allocation
falls to about 86 MB after that frame and returns to about 82 MB between cases.
It uses no forced collection, production DestroyImmediate substitution,
assertion suppression or increased memory allowance. Compact progress and
memory/time guards remain to make recurrence bounded and diagnosable.

The previous 3.0.2 checks remain the original comparison baseline. The initial
3.0.3 candidate passed 540,932 combined checks (mostly individual vertices),
including all 51 capacity/body profiles. Its core was
`B9E6C9CAB68271FE5112467314E0B4448F6DDD8350B70A27FDBC79C194B4EB36`;
its incomplete mass baseline is superseded by the focused fixture above.
The earlier combined candidate run under
`build/body-physics-3.0.3/confirmed-validation` did NOT pass: no result JSON was
produced, memory reached about 20 GB, and its private player was stopped. Earlier
failed runs are preserved under `corrected-validation` and `physics-diagnostic`.
Those failures and the blocked checkpoint remain historical evidence. They are
superseded by `memory-fix-validation`; do not confuse the old directory named
`confirmed-validation` with the successful result. The final staged package is
under `release/3.0.3-indev/validated-staged`. No production rebuild was required
for this fixture-only correction; the existing binaries were revalidated and
repackaged with current documentation.

These fixtures use actual native boiler/vessel and mass implementations, measured
meshes and constructed car/bogie/service boundaries. They do not execute every
full arrangement conversion, animator, track force or gameplay state. Tender
mass ownership/catalogue was source-reviewed; complete powered-tender gameplay
and all intermediate visual clearances await James's tests. No installation,
DV launch/testing, push or publication was performed in this pass.
