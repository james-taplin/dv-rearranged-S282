# 2-6-4T tank engine trial - survey only, 29 December 2026

UNFINISHED CHECKPOINT. No tank or bunker geometry exists yet, no renders, no mod code changed,
nothing seen in game. Work stopped at a usage limit after step 2 of the brief (survey).
Branch 264t-tank-engine, from 75c6061b.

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

## Ideas to try next (untested)

- Bunker width scale about 1.59/1.40 = 1.14; lengthen z (native is only .7 m deep).
- Tanks from the cab front (z -.10) forward, stopping behind the reservoirs (z 6.94), standing on the
  running board; the reach rods and lifting arm support rise to y 2.31 and 2.06 there.
- With a bunker behind the cab the truck at 1.66/-.09 looks likely to need moving back. BR Standard 4
  figures from memory, not looked up: bogie wheelbase 6 ft 6 in, total 36 ft 8 in.

## Resuming

build/ (ignored) already holds the copied probe inputs, and build/tank/base-two.json is the drawn
two-cylinder 2-6-4 export, to which trial meshes can be added for render_native_fit.py. That renderer
has no front or rear view yet. Then: trial geometry, clearances, four renders, James's decision.
