# SUPERSEDED INVESTIGATION - not an accepted implementation

James rejected this per-mesh approach in favour of a simple stock-anchored component formula. The draft below records the attempted design and log findings, not the current implementation. The first candidate failed the stock component budget check because native LMS exports use the exact names s282_locomotive_body_0 and s282_locomotive_body_LOD1_0. The correction compiled, but packaging stopped because the experimental ZIP already existed; no validation or installation followed. Draft code/tests are archived in build/native-mass-3.0.3/superseded-native-ledger.patch and removed from the working tree.

# Native-only mass inclusion and post-test findings — 13 November 2026

James requested native meshes only after the radio test failed. This revision
uses the existing measured native mesh catalogue and explicitly tracked edits
of those meshes. Broad `s282`/`rearranged`/`franklin`/`stirling` name matching and
the blanket Super Single bodywork-parent exemption are removed.

## Scope of the estimate

Native wheels, rods, frames, casings and body fittings still contribute, including
our resized/clipped/retargeted derivatives. Derivatives acquire eligibility only
from a known native source at their creation sites; weak references avoid
retaining retired meshes. Original native names use the exact catalogue keys,
with Unity clone suffixes removed. This is not an asset authentication mechanism
against a mod deliberately reusing a native mesh name.

Other mods' cosmetics and separately authored geometry are excluded whether
CPU-readable or GPU-only. This includes our custom Super Single bodywork/driver,
procedural crossheads, Franklin gear and new pipe meshes. Excluded replacements
are not assigned invented substitute mass. Consequently the result is a partial,
stock-anchored engineering estimate, especially for custom arrangements.
The fixed stock residual, analytical boiler shell/tube estimate and native
water/steam capacity calculations are unchanged. Native-derived geometry that
loses its readable data still refuses, instead of substituting stock dimensions.

## Existing game evidence

Snapshots: `build/post-rotation-test-3.0.3/{Player.log,UMM.log,structural.json}`.
Player ends at 23:37:47, UMM at 23:37:40, structural report at 23:35:10.
Installed core was D35E7F58A6435DDAF90CF837A9465CFE3F77FD76C1125B9931F8A3B25F357CCB.

Player line 12259 records automatic conversion failing on
`Unmeasured unreadable mass mesh: mod_s282_bunny_ears`; line 12264 identifies
L-044. Lines 12432–12564 show manual selections 10 -> 11 through 10 -> 22
refusing for the same reason. UMM independently records the same failures
(automatic around line 4976, manual around 5037 onwards).
**Berkshire never applied in this session.** A conversion after Berkshire was
therefore not reached; the older post-Berkshire failure remains unconfirmed.

Structural subject L-015/control L-083: 46/96 primary cases passed, 50 failed.
The first roll threshold failure was case index 46, ordinary-tender 2-10-4 Texas,
at 1.098 degrees from the starting pose. Roll grows cumulatively from earlier
small deviations to approximately 18.7 degrees. All six return-to-Erie checks
fail roll; final stock restoration fails at 18.686 degrees. The manual body
transition suite correctly did not start after this failed restoration.

The root transform and real rigidbody roll together; the bogies remain level
relative to the initial pose. Interior generally follows, with some lag. Root
local centre of mass is identical across all 96 snapshots. Sampled joint anchors,
axes and target rotations are stable after the initial setup. Some tilted states
have zero angular velocity. This rules out a purely cosmetic mesh tilt but
does not prove a specific solver/joint defect. It occurs during the running-gear
sweep, before the manual body/capacity sequence. No rotation fix is claimed or
included here; follow-up should isolate suspension/joint behavior during that
existing sweep, without attributing it to boiler normalization without evidence.

## Offline validation and staging

The updated mass regression was first run against the installed-source D35E...
candidate. It failed on `mod_s282_bunny_ears`, reproducing the actual exception
before any new registry API was used. Evidence:
`build/native-mass-3.0.3/baseline/native-player-c5fed8026a4e4edcbdf94fe30ba21f9c`.

The integrated core/bridge build has zero warnings/errors. Candidate core:
C41AA13A0923EE83F2B72BDB7F2C6B5293F1BFB755AA1AE76F076A2D16072236.
ZIP: 783556845FB1A2F41BA672C028E245A31A2778A604F748009D422DF6C341941D.
Package: `release/3.0.3-indev/native-mass` and Desktop's `Staged native mass`.
Build verified all 115 installed files unchanged. Final fixture results are
recorded in the validation receipt alongside the package. No installation,
DV launch or gameplay testing; James owns gameplay acceptance.
