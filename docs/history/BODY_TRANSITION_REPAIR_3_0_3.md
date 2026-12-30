# 3.0.3-indev — Cruz initialization, body transitions and rotation inspection

Installed at 23:20 GMT from source commit 4671a68. All 115 previous installed
files backed up and hash-verified; all 44 package files verified after install.
Settings/unrelated files preserved. Backup:
`C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 3.0.3 before body transition rotation 20261113-232027\RearrangedS282`.
Receipt: `release/3.0.3-indev/body-transition-rotation/install-receipt.json`.
No DV launch/testing or publication. Runtime acceptance awaits James.

13 November 2026. James authorized backing up and installing after offline
validation and committing. DV testing remains James's task.

## What changed

All conversion setup now temporarily suspends the four conflicting Cruz body
configs before native mass baseline capture or measurement. Previously the
automatic stock-body setup left Cruz active and failed on unreadable
`mod_s282_belpaire`. The native baseline is measured; no guessed firebox mass
or broad skip of unknown meshes was added. Selected Cruz changes resume on
stock-length bodies and remain suspended while a physical recipe is committed.

Suspension now also blocks Car Changer's whole ApplyChangeRoutine. Blocking
only its inner ApplyS282730A allowed reset, callbacks and prefab reload steps to
run while supposedly suspended. A test against the previous installed DLL
reproduces this escape; the candidate blocks the complete routine. Configs and
Car Changer's native resumption lifecycle are retained.

The manual conversion failure boundary logs the original exception with source
and destination IDs. Restoration and recipe lookup log full exceptions instead
of retaining only Message. Empty messages have a type-based radio fallback.
Independent rollback attempts retain both the initiating and cleanup errors in
an AggregateException; failed rollback blocks further conversion until reload.
Keep this rule for future conversion changes: report the original exception
object, never silently reduce it to Message/false; test empty messages and
rollback failure as well as success. Diagnostics run on failure, not per frame.

The structural button now executes 23 ordered manual body conversions after
the fresh-stock 96-case running-gear matrix, or directly on a body-converted
subject. The sequence includes Berkshire -> Berkshire, every approved length
band, Super Single, both pilot positions, extended Mallet and repeated stock
returns. It invokes the actual manual boiler/body/tender transaction using a
local ordinary-tender override, checks geometry/boiler/mass/mechanics/oilcups,
retains the untouched control baseline and restores the starting arrangement
and tender mode. No settings or saves are written. It normalizes resources
during conversion; elapsed simulation and absolute water inventory are not
rewound. Stock body diagnostics no longer assert that an inactive recipe owner
must be committed.

## Rotation evidence

Both suites record pre/post root, body, bogie and interior orientation, velocity,
angular velocity, mass, centre of mass and joint anchors/motion settings.
The root roll is compared with both the test-start orientation and preceding
conversion. More than one degree fails, including a rigid held tilt at zero
angular velocity. Using the initial quaternion avoids treating existing track
cant or heading as zero. The final restoration is also checked against the
initial pose. The original rotation physics has not been changed.

## Confirmed versus unresolved

The Cruz initialization failure and enclosing-coroutine escape are confirmed.
The historical post-Berkshire blank error cannot be reconstructed from its
discarded exception. The earlier DLL passes a simpler offline repeated-body
sequence too. Closing the Cruz gaps addresses confirmed interference paths,
but it does not prove they caused that exact runtime refusal. Do not label the
Berkshire problem resolved until James repeats it with this candidate. Any
remaining refusal now records the missing original exception and destination.

The rotation cause is likewise unresolved. Inspection was explicitly requested
for this build; the report should identify the first bad transition and whether
the body/bogies/interior diverge or remain locked at a changed pose.

## Build and bounded validation

Final source build: zero warnings/errors. The two earlier candidates in this
session are superseded: exception handling was explicitly expanded, then James
requested rotation inspection. Fixture-only corrections did not rebuild the DLL.

Final core: D35E7F58A6435DDAF90CF837A9465CFE3F77FD76C1125B9931F8A3B25F357CCB.
Bridge: 4812369A80CB28A26E01455749BD67BE4C053A5755A277996B03CF54085E5E28.
ZIP: 5196B8B5FCB824113C0095B783D5AC2A9C14CC001A7486635E1DD644557947CE.
Unchanged Super Single bundle: 837C3DBE29F3CBEED511E67CB51566F5A60B0F673393B94BC11095BEB1244E91.

Evidence root: `build/body-transition-repair-3.0.3`.

- `matrix-final`: 5,562 assertions / 96 catalogue cases; extracted production validators.
- `readiness-rotation`: 309 selector/readiness/wait assertions; controlled car/clock boundaries.
- `structural-final`: 24 checks exercising the production repeated-body coroutine,
  actual manual failure/rollback handler, quaternion roll calculations, missing
  prerequisites, refusal, corrupted state, changed control, held and accumulating
  tilt, blank exceptions and failed rollback with controlled dependencies.
- `restore-final`: 1,930 assertions / 61 native save restoration hook visits on
  the actual final DLL in private Unity/Mono; constructed world boundaries.
- `native-transitions-verified`: 143 assertions / all 23 ordered body changes,
  native attached-tender joints, boiler pressure/fill normalization, actual
  rotation capture and an injected blank restoration exception with full stack
  verified in player.log. About 60.5 seconds, peak working set 3.13 GiB under
  a 4 GiB limit. This fixture reconstructs measured geometry and follows the
  body lifecycle ordering; it does not run the complete game/Animator radio path.
- `cruz-baseline-verified`: previous DLL fails the exact whole-routine-suspended
  assertion. The earlier baseline attempt lacked Car Changer's logger setup;
  that fixture boundary was corrected before relying on the reproduction.
- `combined-final`: 541,310 assertions, six detailed recipes, 51 body/boiler
  profiles plus component-mass ledger, native tender and Cruz lifecycle cases
  passed on the final DLL. 167.1 seconds; peak working set 3.14 GiB, below the
  4 GiB limit. This includes fixture export/JSON overhead and is not an estimate
  of DV memory consumption. The first expanded transition run had a fixture expectation
  omitting ID20's existing -0.47 m pilot offset; corrected to the approved pilot
  catalogue. Production geometry was not changed to satisfy that test.

These checks are offline evidence, not full runtime acceptance or a guarantee
that every conversion is fault-free. James should use fresh disposable locos,
keep the test locomotive front and tender rear free with connected air hoses,
close the regulator, then run the structural button and retry manual Berkshire
-> next arrangement. Preserve the new report and both logs if it refuses/tilts.

Package: `release/3.0.3-indev/body-transition-rotation` and Desktop's
`REARRANGED S282 3.0.3-indev/Staged body transition rotation` folder.
