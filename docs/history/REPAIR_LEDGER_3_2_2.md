# 3.2.2 repair ledger · 13 December 2026

## Current repair order · 13 December

### Staged follow-up to L-040 · awaiting James's test

The original bearing, web and shoe now move rigidly. A separate guide stays on the corresponding engine. Both detail levels use the same approach. Front exhaust glands have annular packing at both ends and capped inner tubes. Only the plain inner tube adjusts reach if nominal insertion would fall below 25 mm or extend past the opposite joint. Fixed receivers and stress calibration are unchanged.

Local build/3.2.2-slides Unity fixture passed 10,864 single poses with native vertices rigid and guide position checked, plus the original paired tests. The pipe lab checked rendered mesh ends and alignment across 11,640 reconstructed poses on 15 layouts, with an extra 1.1 m lateral displacement per layout. No live pose capture establishes exactly how much of the screenshot opening was clearance or lost insertion. Inspect the shoe against its guide and the angled exhaust lip on CP entry, apex and exit. Check Fat Fellow toolbox and exhaust after switching. Cab control investigation still queued.

### First instrumented CP test · 18:15–18:19 · b3d3fa7a

L-040 s210102 stopped without derailing. Player.log 8192–8254 and UMM through 5035 agree on 51 reads. Last read at 10.40 km/h, mean R48.0, weight 2.1930, raw 0.25855, weighted 0.56699, pre-increment buildup 0.08097/0.60000. Native TrainStress short-circuits below or at 10 km/h. No read at the reported R36 apex. Leave calibration alone.

1. Screenshot 181549 shows single carrier web shear. The previous endpoint test allowed this by design. Replace vertex stretching with a rigid bearing sliding in a fixed guide. Verify invariant mesh dimensions as well as rail and mount alignment. Preserve paired trucks.
2. Screenshot 181603 shows daylight at the front exhaust joint. Player 7144 pedestal note concerns HP exhaust elsewhere. No logged presentation failure. Check rendered barrel and gland transforms against both ball centres and inspect actual mesh coverage at tilt. Prior offline reach checks cannot certify visual closure. Fat Fellow changes do not address this 2-10-10-2 issue.
3. Keep Angus control follow-up queued. No installation after the test.

### Installed follow-up · check in game

Single carriers now slide across their own moving engine at a fixed longitudinal station. The B99 upper seat follows that engine and the bore follows the wheel without spin. Only the connecting web changes shape. Missing track or derailment centres the assembly on its engine. Switching restores native meshes and local poses. The original two-axle pivot path remains intact. If export fails look for “Carrying support will follow axle without seat correction”.

Local build/3.2.2-mounts/test.log, Unity 2019.4.40f1. 10,864 reconstructed single axle poses across four sampled curves in both directions passed. Maximum planar centre error below 0.001 mm and vertex error below 0.003 mm relative to intended anchors. Four paired-truck checks passed. Fixture uses native vertex data, simulated engine poses, sampled planar rails and edit-mode immediate mesh disposal. Verified bundled exporter separately at 208 and 46 triangles. The first fixture still expected the superseded offset and used runtime disposal in edit mode. Corrected fixture only. This does not measure actual frame contact, clearance, gradients or runtime stress.

Compare RigidStress armed/read/cleared in Player.log and Player-prev.log on the same curve at matched speeds. Read lines come from the native stress reads and include mean sampled curvature expressed as radius, raw stress, lateral x, weight, weighted result, gate and current buildup before increment. Logging samples once per second while moving and on threshold crossings. Registration alone cannot confirm weighting. No calibration change. James to verify front and rear through entry, apex, exit, reload and layout switch.

### L-040 2-10-10-2 · 17:17 derailment and reload

Player-prev.log 9169, 9172 and 9175 show stress buildup 0.6992302 at 10.19982 km/h and both bogies derailed together. Native TrainStress logs velocity magnitude times 3.6. The first two photos are after derailment, when SingleCarrier.Reset centres wheels relative to turned bogies and restores body supports independently. Do not use those poses as on-track measurements.

Player-prev.log 2526/8241, Player.log 2526/7091–7092 and UMM 2223/4117 confirm patch registration and the five-axle group in both sessions. The saved settings hash stayed 424A6496… with curveDrag enabled. Offline authority, curvature sampled every 0.1 s. Full weighting would multiply lateral stress by 2.22 at 10.2 and 1.63 at 18 km/h. Native buildup includes decay and a random check. Neither live weighting nor the forces were captured. Compare actual raw and weighted stress, curvature, buildup and speed at the same track span before attributing to reload or retuning.

The 17:35:43 stopped view is the on-rail reference. Saves on either side are consistent with CP A-03-L. The installed code moves the whole hanger with the axle, including its top. Local build/3.2.2-single/compare.py uses the earlier sampled curve and engine poses. At the 2-10-10-2 axle stations the maximum slide relative to a theoretical engine-mounted guide is 275 mm front and 399 mm rear. Current front longitudinal mismatch relative to that engine reaches 134 mm. These are model estimates. Measure the real mounting surfaces, anchor the upper seat to its actual frame and allow the lower carrier to swing or slide. Test upper attachment, lower axle fit and rail error together, including derail/reseat. Keep stress tuning separate.

James confirmed the two-axle boxes work on the curve and the pilot was fine on reload. Preserve the installed c381b77f baseline. See [measured curves](../../evidence/coal-curve-3.2.2/README.md).

1. Move each articulated single carrying axle's visible support and detail levels with its wheelset, excluding wheel spin.
2. Resolve the 400 mm travel limit on Simple Simon and the 2-10-10-2. Check both directions, transitions and return to straight track.
3. Give the 2-10-10-2 receiver enough compression travel for the CP loading loop while retaining engagement at extension.
4. Retain and regression test the working two-axle pivots. James owns game tests. Leave the animated cab control next in the queue.

### First implementation · installed for James's test

Installed after Steam and an unsandboxed process check confirmed shutdown. All 44 files verified against the single-axle build ZIP. Settings unchanged. Source uncommitted.

* The articulated single axles now project a lateral slide at their authored longitudinal station. The support and front LOD follow the axle centre and heading without wheel spin. Projection failure, derailment and arrangement teardown restore neutral poses. The native bogies and physical joints remain unchanged.
* Two tangent corrections replace the 400 mm clamp for these singles. Reject invalid projections outside 1.5 m or 20° yaw. Those are projection safeguards, not proven mechanical clearances. The largest fixture slide was 1.362 m. Inspect the support-to-chassis connection, both sides of the wheels and cylinder clearance in the game before accepting it.
* The 2-10-10-2 receiver now has a 280 mm sleeve with the original 110 mm neutral insertion. On CP A-03-L the compression reserve changed from −50.4 mm to +29.6 mm. On Road 24 the receiver itself retained 82.3 mm. The other slip joint limits combined reserve there to 60 mm.
* In build/3.2.2-single, Stage 3 compiled without warnings. The Unity 2019 fixture exercised the production steering source against sampled centrelines with synthetic bogies and support transforms. All 10,864 single-axle poses were within 1 mm on both rail and support alignment. The four paired-truck regression cases passed. The pipe lab reran 11,640 poses on 15 reconstructed layouts with positive sleeve reserves throughout. These checks exclude runtime track sampling, mesh contacts and physics. No install or gameplay test.

Next test after a separately authorised install with DV closed. James to run Simple Simon and the 2-10-10-2 through Road 24 and CP A-03-L, return to straight track and switch back to Fat Fellow. Confirm support attachment at the top as well as at the axle, receiver compression, no stale offsets and unchanged paired trucks. Retain the earlier powered driver errors as an open observation.

## 1. Two-axle carrying trucks · James confirmed on curve

AddLittleBoyTruckFrame now binds both Fat Fellow and Little Boy trucks and each optional framed trailing pair. Easy Rider already centres its frames on native pivots. CarryingTruck uses up to three projection corrections per frame with the existing 20° steering bound. The old independent 400 mm lateral clamp no longer affects paired axles. No new physical joints or save changes.

Unity 2019 offline fixture in build/3.2.2-pivots/test.log used the production steering source and synthetic rails for four axle pairs at ±50, ±71.38 and ±250 m and straight track. Maximum circle error was 0.060 mm and worst entry error 16.59 mm. Frame alignment, spin, failed projection, derailment and release passed. Measured native truck mesh top at 0.36 m wheel radius is 0.6485 m, close to the engine bar's nominal 0.649 m underside. This leaves little margin. Full moving mesh clearance, turnouts and the white bar's motion against the body remain gameplay checks. Stage 3 built cleanly. Verified 44 package entries, ZIP SHA256 943EB1FC… .

James's L-040, Mountain to Fat Fellow on the guide-plate build. The drivers, rods and pipes look good. The leading and trailing carrying wheels leave their axle boxes, the front side frames project beyond the pilot, and daylight is visible behind a buffer mount. See 20261213-1305-02.5494640.mp4 and the 13:15 screenshots. Track these as separate interfaces until each is verified.

James's 13:28:03 markup distinguishes the white engine bar, the black carrying truck frame and the yellow wheel line. In 20261213-1328-43.1619242.mp4 the separation grows through the bend, especially from 9 to 34 seconds. Changing pilot leaves it present. Keep the pilot and chain out of this repair.

### Why the assembly separates

The B99 tender's bogie2_LOD0 and axles share the native bogie pose. AddLittleBoyTruckFrame uses that frame, sized and centred once on bogie_car. SteerCarryingAxles subsequently translates and yaws each axle independently. The frame continues along the tangent at the distant native pivot. Its error grows approximately as distance squared divided by twice the radius. Yaw about a fixed axle-pair midpoint alone also misses the rail because the midpoint has to swing inwards.

### Rigid swing about one fixed pin

1. Register each frame and both axles together at AddLittleBoyTruckFrame. Return the clone from AddInspectionTruckFrame. Record the neutral bogie-local poses once. Begin with Fat Fellow and Little Boy at both ends and the same optional four-wheel trailing frame. Exclude registered axles from individual steering. Leave singles, Easy Rider, Turbine and powered engine steering alone.
2. Use signed longitudinal axle stations a and b measured from the native bogie pivot along its tangent. For a pair on the same side, set the virtual pin at p = a*b/(a+b) on that tangent. Reject degenerate or straddling pairs. The pin is fixed in bogie space. Both axles and the black frame rotate about it by one angle. Keep the native axle hierarchy, wheel spin, height, spacing and frame scale. Do not rotate the white engine frame with the truck or change saved spans and joints.
3. Geometry check. At yaw t, each axle at station z has lateral position (z-p) sin t and longitudinal position p+(z-p) cos t. Substituting these in the circle through the native pivot, tangent to its forward axis, makes both axles require the same radius exactly when (a-p)(b-p) = p². This gives the pin above without needing a radius estimate at runtime.
4. In LateUpdate, use EasyRiderBogiePlacement.Project on the same connected rail at both rotated axle centres. Solve one bounded yaw that minimises the larger absolute signed lateral error. Use neutral poses every time. On a transition the two errors can balance with opposite signs. Check the actual swept clearance to the white frame, cylinders and rear cradle before choosing travel limits. At a limit retain the rigid assembly and record the remaining rail error. Never slide an axle independently. Restore the whole assembly on projection failure, derailment or switch and clear bindings in SuspendEasyRiderGeometry.

### Offline checks and limits

Fat Fellow front stations +3.70/+5.00 m give p = +2.126 m. Rear approximately −6.24/−7.24 m give p = −3.351 m. Derive both from actual neutral transforms. On an ideal 71.38 m circle the respective yaw magnitudes are 3.49° and 5.41°, with midpoint swings of 135 and 319 mm. Both axle centres fit to numerical precision. This radius is an estimate from L-040 and C-846 at 13:15:56, not measured local curvature in the second clip.

In a planar straight-to-circle entry sweep with the native pivot still on the tangent, 151 entry locations per truck, peak axle-centre error was 9.3/11.6 mm front/rear at 71.38 m and 13.2/16.6 mm at 50 m, before clearance limits. See local build/3.2.2-curve-review/entry.py. These are analytical checks only.

Verify both curve directions, exit, reverse, S-bends, track boundaries, restore and repeated switches. Measure rigid axlebox alignment, rail error and frame clearance separately. James to check the same curve in motion. If the white engine bar still separates from the deck, evaluate its own articulation limits separately. A common truck pose alone cannot guarantee that joint.

## 2. Animated cab controls · after the curve work

Track the L-025 firebox door handle through Fat Fellow → Angus → Angus, then travel away and back. The tester's log shows abnormal door readings before travel (lines 37 and 123). Check the physical lever and colliders against the animated handle and doors, the connected hinge anchor and the door control value at conversion, after physics and on interior reload. Compare the throttle if it repeats. Check whether a common parent or shift is responsible before linking this to the trucks. Preserve current settings and leave gameplay to James.
