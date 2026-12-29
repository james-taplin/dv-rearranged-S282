# 2-6-4T runtime

## 29 December 2026 - 3.3.4 dev on 264t-tank-engine

ID59 is now 2-6-4T Tank Engine on the Wheel Rearranger, with the per-layout three-cylinder option.
ID58 remains the tender Adriatic. James approved the balanced stance. Single player only for ID59.
Installed and SHA256-verified build/tank/pannier-fit/RearrangedS282.dll on 29 December 2026.
F5A84DC05702B5197A358D5B790FABF99F6EFCBCB14DB5AF5A0AE51A1CA0CF94
12,000 L water and 3,500 kg coal. Settings untouched. Awaiting James's gameplay testing.
See evidence/tank-engine-trial/README.md and build/tank/final-views. Release ZIP predates ID59.

Stop on clear track with regulator closed, stock tender attached and its rear clear. Step off tender.
Conversion transfers available supplies up to capacity and parks the tender handbraked. Pull forward.
Check firing, both water targets, coal refill, save/reload and both cylinder choices. Free both ends
and hoses before changing away from ID59, then return to the tender manually.

TankBody uses the approved stance with a .75 m datum offset. New platework, bunker and lids use
the live S282 body material and atlas. Rear panniers replace the donor footboards and baked shadows.
Cab ladders remain. The lids are static. The cab doors are the S060's own native door controls wearing
S282 platework (TankDoors), and the handbrake wheel is the S060's (TankHandbrake). TankSupplies binds native containers to the S282
broadcast ports. The auto-couple guard keeps the tender separate. Stored amounts remain absolute.

Run probe_inputs.py in ignored build/tank with local native.pkl. Never commit native inputs or exports.
Run arrangement-fit for 59 at crank frame 12 with and without ThreeCylinder, then check_runtime.py
on both native-fit.json exports. Stage 3 compiled cleanly. build/arrangement-fit/pannier-two/fit-two
and fit-three each passed nine checks including consumption, refill, save/rebind and shovel activation.
Detached fixture with substitute targets, no live tender transaction. The original minimum slide length
left guide webs through the leading tyres. Clipping inboard at |x|=.93 m with ArticulatedFrameClipper
cleared all six drivers in both exports. Guide and platework clearance and S282 materials checked at
one pose. Other frame and brake contacts and platework overlaps with bell line and rear truck frame
remain to inspect in game. Latest game log shows mod loading only, no confirmed conversion.

## Historical trial

Original review in build/tank/balanced, views side, nose, three_quarter and rear_quarter.
James requested a 0.50 m front setback, then discretion to refine using the BR Standard 4 tank.
The exact 0.50 m comparison is in build/tank/compact. The earlier long stance is in build/tank/stance.
Study only at this stage.

- Selected 0.75 m setback from stance. A 1.00 m trial hit the left crosshead guide with the
  connecting rod at key 12. At 0.75 m the rod clears in that pose and there is .387 m
  longitudinal separation from the leading driver mesh to the casing.
- Private compile substitutes ID58 body delta .30 for 1.05 and main driver z 5.25 for 5.60.
  The normal four-slice stretch and split-link methods work in front-fixed coordinates.
  Rebase by -.75 in trial.py to keep the cab fixed, retaining independently set truck/springs.
  Main and eccentric z spans are .349 m longer than original ID58. Pilot, cylinders, chimney,
  lead wheel and support all move -.75. Tanks shortened with strap spacing redistributed.
- Axles 9.975 / 6.75 / 4.50 / 2.25 / .45 / -2.25. Driver to truck tread gap .513 m.
  Wheelbase 12.225 m vs Standard 4 tank 11.23 m. Coupled span 4.50 vs 4.67 and same
  68 inch drivers. Pilot axle to leading driver 3.225 vs 2.743 m. Long rear bogie retained
  to support the bunker. Buffer faces at 11.525 and -4.657 (16.182 m overall, 1.10 m
  shorter than stance). References https://www.loco-info.com/view.aspx?id=10987 and
  https://3mmsociety.org.uk/wp-content/uploads/2025/05/Locomotive_kits_inclusive.pdf#page=20
- To clear the relocated truck the preview shifts the trailing springs, raises the ashpan
  bottom and trims the transverse apron. Inset static doors above the ladders, roof extension
  .18 m, contoured rear wall, sills, skirts and bearers close the openings. Closed rear wall
  restricts rear sightlines. No interactive doors or claim about access in the live cab.
- NativeSlipWorld fixture ran 15 poses, exporting one. Static triangle checks on that pose
  cover the trial truck and additions against the base, with cab, apron, foot and deck joins
  reported as mounts. No effect quad, internal truck joints or added-to-added contacts.
  Main and eccentric rods clear static parts 0-60 there. This is not full motion validation.
  Drivers still intersect inner body/frame or subframe and some caliper meshes. The original
  ID58 export also has driver/frame and caliper contacts. Rear subframe fit needs review
  before production. No pivot, curve, loading, door or fuel simulation demonstrated.
- Full coal footprint 2.44 x 1.92 m, lower 2.80 x 1.87 m. James wants much more usable coal.
  No kg value agreed. Preserve both the larger bunker and water hatches. Trial S060 atlas
  tiling, stretched details, omitted duplicate cab LODs and removed tender tongue are visual only.

## Reproduce

From repo root run evidence/tank-engine-trial/Motion.ps1 with the local private probe inputs
and build/adriatic/stage present. The calibration player and bootstrap for this run came from
the 3.2-from-3.1.2 worktree. The DLL in build/tank/balanced-bin is fixture-only, never install it.
Then run from ignored build/tank with base-two.json (original key 12), native.pkl and the
Stirling material catalogue. Keep all extracted assets and generated JSON local.

    python3.14 ../../evidence/tank-engine-trial/materials.py
    python3.14 ../../evidence/tank-engine-trial/trial.py
    blender -b --factory-startup --python-exit-code 1 -P ../../evidence/tank-engine-trial/check.py
    blender -b -t 10 --factory-startup --python-exit-code 1 -P ../../Stirling/Validation/render_native_fit.py -- --input trial.json --materials materials.json --output balanced --views side,nose,three_quarter,rear_quarter --width 1800 --samples 16 --label "Rearranged S282    /    3.3.4    +    2-6-4T     /     Standard 4 study    /    0.75 m setback" --caption "Offline design trial    /    ID58 fixture with proposed bodywork and truck position    /    Static pose only"

## Original survey
`python dump_native.py LocoS060 LocoS060_ExternalInteractables LocoS060_Interior LocoS282A ...`
(needs UnityPy, numpy; run inside ignored build/tank) writes one hierarchy text file per prefab and
native.pkl (extracted game meshes: never commit).

## Measured (car space, metres; S060 rear is -z)

- s060_body (mesh 3441, material 359) is one mesh: body, cab shell, tanks and bunker together.
- Bunker: z -4.2 to the cab rear wall at -3.5. Outer sides x +-1.28, inner upper sides +-.71, top y 3.69.
  Coal pieces: full width (+-1.27) up to y 2.38, only +-.72 above that, to 3.77. The rear cab windows
  (x .75..1.20, y 2.51..3.28, z -3.48) look out beside the narrow upper part.
- Lowest part .55 at z -3.6/-3.7, .79 at -3.8/-3.9. Largest flat rear panel z -4.17.
- Cut: z -3.9 to -3.6 crosses fewest triangles (118 to 180, against 200 to 360 through the cab).
- Separate objects: buffer stems (to z -4.52), Buffer_RR/RL (x +-.853, y 1.014, z -4.58),
  HookPlate_R, rear coupler z -4.57 y 1.05, coal1..coal7, water hatches (x +-.845, y 2.83, z .02).
- Game's own tank-engine setup, for the later gameplay step: water, coal and coalDumpControl containers
  are in the loco's [sim]; LocoS060_ExternalInteractables holds CoalRefillTarget (LocoResourceReceiver),
  WaterRefillTargetL/R, and "coal pile trigger" (ShovelCoalPile, box x +-.5, y 1.87..2.32, z -4.07..-3.52).
- 2-6-4 Adriatic as drawn: cab x +-1.59, y 1.25..3.80, z -2.16..-.10 (roof back edge -2.1, side back
  edge about -1.6); body parts reach z -3.31; trailing axles 1.66/-.09; running boards x +-1.17,
  y 1.91..2.25, z -.19..10.50; reservoirs x .57..1.16, y 2.10..2.55, z 6.94..8.95;
  handrails x .58...73, y 3.16..3.31; lubricator x to 1.21, y 2.10..2.43, z 8.77..9.05;
  reach rods x .82...84, y 1.82..2.31, z -.62..7.07; lifting arm support x to 1.28, y 1.70..2.06, z 5.33..7.30.
