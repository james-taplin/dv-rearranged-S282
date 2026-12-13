# 3.2.2 repair ledger · 13 December 2026

## 1. Two-axle carrying trucks · implemented in 3.2.2, awaiting James's curve test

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
