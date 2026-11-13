# Body polish / attached tender — 13 November 2026

James's 3.0.1 test confirmed better silhouettes and reported displaced windows,
gaps at the extended dome opening, excessive rear frame on short bodies, Cruz
body conflicts, and refusal with the tender attached. Same six-case scope.
Keep all existing wheel/gear/bogie spacing. James explicitly chose ONLY an
attached locomotive and tender, tender far end free and movement space clear.

Preserved both player logs under `build/body-polish-3.0.2/baseline`. The actual
00:37–00:50 test is in the copied `Player-prev.log`; the live `Player.log` had
already rolled into the next startup. Confirmed 3.0.1-indev loaded, Cruz 1.1.0
active then disabled, seven detach warnings, and two conversion exceptions for
rear recipe 46/36 (coupling-baseline mismatch). Legacy no-leading layouts move
the pilot/front anchor by -0.47 m; restore native preparation before the next
body validation and undo that known pilot offset if it remains owned by the
physical snapshot. No game/profile/session control is used.

Implemented and built as 3.0.2-indev:

- Rebase existing cab/control joints relative to the separate fixed interior
  rigidbody; move child rigidbody poses once. Joints created after loading an
  already-moved cab retain their correct anchor and acquire a stock undo pose.
- Extended body uses two bays around the measured rigid dome footprint
  z6.40–7.96. Dome and opening translate together. Short layouts retain their
  existing barrel map, with the dome covering the narrowed opening.
- Shorten only the two measured narrow rear frame bars (source z-2.264..0.867,
  x within +/-0.20, y0.734..0.846), ending near the rear coupling. Keep end caps,
  rear wheel/suspension islands, and all bogie/gear poses.
- Optional Car Changer compatibility suspends installed Cruz FireboxBelpaire,
  FireboxBoth, FireboxWide and SquareCabWindows per physical car. Native modifier
  undo and AppliedChange reset/reapply preserve config selections. Native undo
  lists are cleared after synchronous restoration so deferred destruction does
  not overwrite the resized car. Snapshot ownership protects touched originals.
- Manual-only attached-tender transaction preflights clear swept body space,
  established native locked joint, exact hose partners and available track.
  Move the tender with native SetTrack/Bogie.SetTrack and interpolated spans,
  retaining native joint identity/flags and chain/cock states. Early saved-world
  restoration remains detached and does not move the saved tender again.

The first supported placement is deliberately bounded to one existing track
segment with the whole tender envelope inside it; it does not cross junctions or
reposition wagons. Tight curves that would displace the native locked connection
by over 5 cm are refused. Upper-body swept solid checks exclude the rail bed
below y0.5; final gameplay clearance still belongs to James.

One independent agent reviewed the diff. It identified legacy-vs-physical
recovery, active-manual stock rollback, missing plan-key matching, and exact
hose partner guards; these were corrected. Re-review found no further concrete
blockers. Code review does not establish gameplay acceptance.

## Car Changer for future builds

Inspected installed DV Car Changer 1.5.4, Cruz's working change_bundle, and the
existing Model Tweaks integration before proposing a new architecture. Native
S282 configs already support body/interior/LOD/window/collision replacements,
four native driver model slots and front/rear wheel models, material/paint and
damage handling, config incompatibility and saved selections. It is a useful
candidate asset layer for an authored Stirling Single body/cab and driver model.
Its ChangeDriversS282730 replaces renderer children on the four stock driver
transforms; it does not implement a new 2-2-2 physical axle layout, rod motion,
wheelbase, physical length, boiler capacity or mass calibration. Those remain
owned by Rearranged's DLL. No new required dependency is added for this polish.

After James accepts polish, expand measured body recipes to appropriate fleet
layouts and implement boiler-dependent mass and steam capacity using native
simulation hooks and measured geometry. Do not invent per-layout scale factors
or expand the current acceptance pass into a fleet audit. The 2-2-2 mechanism
remains unfinished and needs authored geometry/motion, not just a body preset.

## Validation and delivery

The final integrated core/bridge build passed with zero warnings/errors.
An earlier compile attempt stopped on two shadowed local names; that authoring
error was corrected before the successful reviewed build. No compiled production
changes were made during fixture corrections. A final authoring correction
replaced the settings panel's obsolete detach instruction with the attached-
tender rubric; that required one final integrated build. The full targeted
fixture and restoration checks were then repeated against that exact final DLL.
Report/receipt updates do not rebuild unchanged DLLs.

Actual-candidate final native fixture passed **534,837 assertions** (mostly
finite-vertex/stream checks), on the original measured hierarchy/meshes and
constructed straight-track tender rigs. It covers all six body cases, unchanged
gear/bogie poses and solvers, rigid native dome-footprint vertices, shortened
frame-bar endpoints, existing and late-created cab joints, stock/pool cleanup,
all six attached-tender deltas, a +2 to -2 transition (4 m tender move), return
to stock, joint identity/anchors/native flags, chain/hose identity, free far-end,
wrong hose, unattached/unsettled and occupied-space refusals. It also runs the
installed Car Changer lifecycle for all four conflicting Cruz IDs. The isolated
Car Changer section passed 40 assertions before the final combined run.

The same new window test fails against the installed 3.0.1 DLL at the original
hinge anchor: 0.809 versus expected 2.809 m. That is a regression reproduction,
not a failure of the 3.0.2 candidate. Native early-load/restoration still passes
**1,915 assertions / 60 hook visits** against the same candidate hash.

Fixture corrections were bounded: measure the narrow rear frame bars separately
from retained rear suspension, load Car Changer's installed language-helper
assemblies, and supply native livery metadata required by its logging. No game
Read/Write settings, production native payloads or DLLs were altered to satisfy
those checks. Build-time fixture sources differ from final fixture sources;
preserve both snapshots and their provenance. Historical failed runs remain.

Evidence: `build/body-polish-3.0.2/final-validation`, `compatibility-validation`,
`window-regression-baseline`, `restore-validation`, and `reviewed`. Existing LMS
splitter warnings remain in the private player log. Native ECS wake-up and native
reapply scheduling are explicit fixture boundaries. Full simulation/converter,
animated/VR interaction, real curves/junctions, repaint/reload gameplay and
on-track clearance acceptance await James. No DV launch/testing, installation,
push or publication is performed in this polish pass. Installed 3.0.1 and the
verified complete 2.1.1 backup remain available.

Final current evidence is `confirmed-validation`, `confirmed-restoration` and
`final-build`; earlier directories are preserved authoring/fixture provenance.
Final ZIP: `release/3.0.2-indev/final-reviewed/REARRANGED S282 B99 FORK 3.0.2-indev.zip`.
ZIP SHA256: `D160A63D006CAED28FC388497224BFF890E839DA8CC36381C6E019B50C7E8472`.
Candidate core SHA256:
`EA6B684ED55EBFA90E19096A0420DAA780C612D4AF8E3EFF3ABAE0BB0C522AE4`.
Final package hash/path and validation/source/installation-state receipts are
recorded beside the staged package. See the test guide for exact supported scope.
