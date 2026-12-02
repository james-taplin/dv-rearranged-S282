# Articulated steam pipework — 3.2.0 implementation plan (2 December 2026)

Source brief: `Articulated steam pipework - 3.1.0 design.pdf` (James, 2 Dec 2026).
Branch `3.2.x-indev`, version 3.2.0. Visual presentation only; no physics,
hinge, collider or steam-simulation change.

## What the 3.1.0 route does (measured)

`SteamPipePresentation` cuts each native boiler neck at body Y 1.72 and runs
both sides to a capped header at |X| 1.30, Y 2.05, then drops a branch to every
chest. The whole header and all branches are re-swept as one mesh on every pose
change. Captured on the installed 3.1.0 structural run (L-021):

| | front port | rear socket | pin Z | front port ahead of pin |
|---|---|---|---|---|
| 55 Simple Simon | (1.414, 1.218, 9.611) | (0.987, 1.377, 2.992) | 3.952 | 5.659 m |
| 42 Gt. Northern | (1.414, 1.217, 9.611) | (0.987, 1.377, 4.301) | 5.261 | 4.350 m |

Native ironwork that sets the corridor (body frame, LMS LOD0): running board
underside Y 1.91, edge |X| 1.17; air reservoirs |X| 0.57–1.02, Y 1.61–2.20,
Z 6.94–8.95; right lubricator |X| 1.02–1.17, Y 1.80–2.01, Z 8.67–8.95.
Engine parts scale by the engine's driver scale s in Y/Z: chest top boss and
lifting-arm bracket reach Y ≈ 1.70 s.

## Design decisions

1. **Ownership.** Every piece has one owner: body (boiler and fixed rear
   engine), middle engine (triplex) or front engine. Owners are discovered from
   the incoming layout's engine roots, not a Z sort. Owner poses are read after
   native articulation resolves (execution order 30000).
2. **Geometry once, pose every frame.** Rigid pieces are meshed once in their
   owner's frame. Moving spans (links, rockers, receiver barrel, slip sleeves)
   are fixed-length meshes posed by transform. No mesh rebuild after setup.
3. **Joints.** A ball joint is a sphere (orientation-free, so it always looks
   seated) inside a socket housing bolted to its owner, with the retaining lip
   and part of the ball visible. Flanges reuse the original transfer collar.
4. **Simple layouts (31, 32, 50, 55; triplex 38, 40, 47).** Per side: retained
   native neck, prompt turn under the board into a fixed run tucked outboard of
   the reservoir, aft to the rear chest (original manifold where it seats).
   A body ball set back from the swinging chest carries a long link forward to a
   knuckle, and a short rocker drops to a flanged ball on the chest's outboard
   face: three ball centres, two fixed lengths, rocker folded on straight track
   and kept on its side by a fold direction carried by the chest. Triplex: feed
   the middle engine across its pin, branch on the middle engine and cross to
   the front engine with its own link and rocker.
5. **Compound layouts (37, 41, 42, 45, 46, 52; 43).** Narrow fixed live pipe
   per side to the rear HP chest. A larger single receiver (1.3× live) between
   the frames: ball on the pin's vertical axis, barrel forward with a packed
   sleeve near its front end, Y casting at the front saddle into both LP chests.
   LP exhaust: short collector on the front saddle, ball, slip, ball at a flanged
   boss on the smokebox underside. Erie (43) keeps its existing tender bridge;
   no second LP stage elsewhere.
6. **Never detach, never throw on a pose.** Out-of-reach poses clamp and are
   reported as travel/endpoint findings rather than stopping the presentation.
7. Conventional (non-articulated) path, legacy masking, shared material,
   explosion recovery, LOD bounds, failure cleanup and stock restore unchanged.

## Work

1. `ArticulatedSteamRoute.cs`: pure geometry (corridor fit from measured
   sockets and engine scale, rocker IK, slip travel, ownership), compiled
   offline with the existing stubs.
2. `SteamDuctMesh.Builder.Revolve` for ball, housing, gland and Y-casting body
   on the original 13-sided profile.
3. `SteamPipePresentation` articulated branch rewritten on (1)/(2).
4. `WheelRearranger.SteamConnections` passes id, circuit, engine roots and pins
   from the incoming layout; report gains route family, owners, span lengths,
   rocker margin, gland travel and the largest observed engine yaw.
5. Offline checks: existing steam validators; a new fit lab exporting the
   production meshes for 14 arrangements at neutral and synthetic yaw (labelled
   synthetic) against native body, reservoir, lubricator and mapped engine
   ironwork; endpoint ≤ 3 mm, fixed lengths, gland engagement, zero colliders;
   broadside and front-quarter renders.

## As built (checkpoint, 2 December 2026)

Changes from the plan after the fit lab measured the native ironwork:

- **Between the front cylinders the boiler keeps native frame faces.** The
  inward-facing plates at |x| .219 run from z1.8 to z10.5, with a floor at
  y.852. A taller panel under the smokebox has its lower edge falling from
  (z9.31, y1.466) to (z10.505, y.852). The air-pump delivery pipe runs aft at
  x.57 y1.155–1.197 for z9.05–9.95. Frame stays and the right bracket end at
  z8.85. So there is no single Y casting at the chest level.
- **Front saddle casting.** One front-owned cross casting runs between the
  front chests: low (y ≈ frame top + .02 + its radius, under the air-pump
  pipe), with z clamped to 8.95–9.70. It carries the exhaust on every layout
  and the LP steam on compounds. It straddles the native frame plates, as a
  real saddle straddles frames. The lab reports those crossings separately as
  "native frame plates".
- **Compound receiver.** The ball sits on the pin axis as planned. The packed
  sleeve ends .32 m behind the saddle, and a short neck drops forward into the
  casting.
- **Front exhaust.** A riser from the casting (leaning .10 m forward on
  compounds, clear of the receiver neck) goes to a ball, then a slip, then a
  ball under a flange on the smokebox saddle underside (y1.818). The exhaust
  is live-pipe size (1.0×): at 1.3× it had no rise.
- **Rocker.** The chest ball and the knuckle sit in slim cups whose rims stay
  below the ball's equator. The rocker stands .06 m outboard and trails aft
  (.25 × rise), so link and rocker meet at an open angle and the tubes do not
  overlap outside the ball. Its reach is 6.7–7.5° of the 8° design yaw.

Fit lab (Validate.ArticulatedPipework.ps1), all 14 layouts:

- **Checks.** 350 pass: endpoints within 3 mm through ±6° synthetic yaw,
  fixed span lengths, and no colliders.
- **Neutral pose.** Every layout is clear apart from the intended saddle and
  HP-fork straddles of the native frame plates. The lab reports those as
  "native frame plates", including the plates' narrow end caps.
- **±3° synthetic yaw.** Every layout is clear (apart from those straddles).
  At ±6° the swinging front end reaches the air-pump delivery pipe (x.55),
  and on some layouts the fixed feed reaches the front crosshead supports.
  The front cylinders themselves would meet the same pipe at that angle.
- Clipping fixes in this pass:
  - **Exhaust ball sunk into the saddle.** The front exhaust's lower ball
    housing now sits in the saddle casting, so the swinging lower end stays
    under the boiler saddle shoulders (|x| .22–.32 from y1.47). On compounds
    the ball sits .20 m forward on a nozzle, clear of the receiver neck.
  - **Receiver gland aft of the shoulders.** The gland's front stays at or
    behind z9.14, and the saddle window ends at z9.66, clear of the air-pump
    drop at z9.8.
  - **Little Boy (50).** Its chests are more than .35 m behind the window, so
    the saddle stays at the chests, behind the right-hand bracket and the
    air-pump pipe, straddling the frame plates.
  - **2-10-10-2 (46).** Under the firebox the HP fork stays below the
    firebox-side brackets and outboard of the ash pan, rises once clear and
    turns in before the front engine's springs (from z3.70). The original
    rear intake casting reached the native injector pipes, so the feed now
    drops straight onto a boss on each chest top instead.
  - **Gland bore.** It has 10% clearance, so the faceted barrel never cuts
    the sleeve.
- Yaw angles are synthetic; the real in-game yaw is not measured offline.

Other validators: SteamDuctMeshes, SteamPipes, DuctPresentation and
PipeClearance pass. The old multi-engine synthetic header cases in
ActorProgram/ClearanceProgram are retired, since articulated presentation
needs the real roots and pins. Stage 3 builds with 0 warnings.

## Articulated-only structural test

The mod settings show a second button: **RUN STRUCTURAL TEST — articulated
layouts only**. It runs the same suites with the same checks:
- running gear and powered tenders;
- manual body conversions (stock returns kept);
- generator-on conversions;
- the Erie/2-10-10-2 tender sequence.

It restricts every catalogue list to the 14 articulated layouts. The report
goes to `stage2-runtime-checks-articulated.json` and carries
`articulatedOnly: true`, so the full report and the 3.1.0 capture are
not overwritten.

## Still needs James in game

Broadside and low front-quarter views on straight track and left/right bends,
near/far LOD finish, Erie coupling, arrangement switch and return to stock,
structural run with the new steam report fields.
