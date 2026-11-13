## 13 November follow-up: manual conversion is a separate boundary

The reported 96-case pass did not exercise the radio's attached-tender and
boiler transaction. Logs showed 19 joint-constraint refusals and 7 conserved-fill
refusals. James confirmed the locomotives were settled and stationary. Native
Coupler.CreateRigidJoint uses Limited XYZ motion; adaptation completion does not
itself lock those axes. The old guard and its fixture wrongly required Locked.
Both native Limited and strengthened Locked forms are now accepted and preserved;
active adaptation, missing/free joints, wrong partners and occupied space refuse.
The legacy report explicitly sets manualBodyConversionVerified=false and its
success message states that manual body/boiler/tender conversion was not tested.
This does not add a live full-conversion test or claim gameplay acceptance.

# Structural checks — 3.0.3-indev review, 13 November 2026

The selected-body route omitted existing legacy checks for axle counts, quartering,
rear-driver followers, steam connections and cylinder-cache consistency. It now
captures and validates those reports alongside body/boiler/mass and presentation.
The unpowered novelty must also have traction and engine-braking readers disabled.
No locomotive geometry, physics calibration or oilcup placement was changed.

Offline validator regression:4,947 assertions across51 ordinary and45 powered
cases; includes missing, incorrect and explicitly failed selected-mechanics
reports. Production build:zero warnings/errors. These tests exercise extracted
production pass/fail validators, not the live Unity coroutine or full DV session.
Prior native motion/clearance, boiler, restoration and mass evidence remains
applicable to unchanged implementation, with its original DLL provenance in
SUPER_SINGLE_3_0_3.md. It was not rerun and is not claimed against this new hash.

The runtime button checks a deliberately converted3.0.3 subject in place. Run it
after each manual arrangement selection, with a second stationary eligible S282 as
control and exterior interactions loaded. Close regulators, keep its tender
attached with rear clear, and close UMM so native simulation can tick. The status
identifies the selected subject. An unconverted stock subject instead runs the
legacy96-case running-gear matrix; that does not cycle every body/boiler volume.

Checks cover committed couplers/length/bounds/contact geometry; boiler dimensions
and capacity; component-ledger mass; Super Single motion ownership; engine/frame/
Franklin/tender inventory; animation ownership; independent-drive readiness;
oilcup coverage/count/unique ports/control bindings/provider and bearing seating;
and now the missing mechanical checks above. A pass is a structural snapshot.

Not covered exhaustively: all-angle collision/visual clearance, player access to
every lid/refill point, actual refilling, loaded power/steam economy, wheelslip,
audio quality, curves/derailment behavior, live multiplayer, or gameplay save/load.
No measured detection rate supports saying it catches most or all runtime bugs.
James owns DV testing; no game launch or gameplay automation was performed.

Final artifact:release/3.0.3-indev/structural-selected-validated. See its staging
and installation receipts for exact hashes and backup path. Previous3.0.3 evidence
and the complete installed3.0.2 backup remain preserved.
