# S282 6-8-6 turbine conversion

[Exterior tweaks ledger](EXTERIOR-LEDGER.md)

The 3.2 development conversion uses the S282 as the donor and the PRR S2 as the machinery reference. Aim for the visible detail of a high-quality model locomotive. Use closed casings, clear shapes and visible assembly details, with simplified interiors. The leading and trailing trucks each have three unpowered axles. The central gearbox represents drive to the middle two axles, with side rods coupling all four drivers.

## Make

| Item | Assembly | Parts and fit checks | Status |
| --- | --- | --- | --- |
| 1 | Turbine drive | Central reduction gearbox, middle-axle drive housings, larger right-hand forward turbine, smaller left-hand reverse turbine, mounting cradle, crossmembers, feet, covers and connection flanges. Establish the axle centres and steam port faces. | First fit model authored |
| 2 | Leading truck | Reuse the S282 small wheelsets and brake shoes, and the S282B axleboxes, springs and pivot ring. Make the side frames, bolster, shafts and brackets for the three-axle layout. | First fit model authored |
| 3 | Trailing truck | Reuse the native S282 spoked trailing wheels and brake shoes, plus the S282B axleboxes, springs and pivot ring. Fit a deeper three-axle frame and establish the swept envelope for the firebox and cab. | First fit model authored |
| 4 | Steam feeds and exhaust | Smokebox valve header, four forward feeds, one reverse feed, asymmetric exhaust ducts, collector, supports and a four-nozzle insert beneath the S282 stack. | First fit model authored |
| 5 | Front frame and saddle | Open replacement rails in the cylinder bay, smokebox saddle, crossmembers, leading-truck bearing and pilot tie plates. | First fit model authored |
| 6 | Long body sections | Use the native body stretch for the boiler and boards. Fit open mid and rear frame rails, rear truck and drawgear crossmembers, cab-floor transitions, board openings and ashpan relief. | First fit model authored |
| 7 | Auxiliary fittings | Gearbox oil service pot, mount, unions, drain and feed/return lines. Retain the native air equipment and lubricator, with local frame relief to suit. | First fit model authored |

## Adapt

| Item | Donor assembly | Changes and fit checks | Status |
| --- | --- | --- | --- |
| 8 | Drivers and rods | Keep the native driver bank and animated coupling rods at stock pitch. Shorten the third-driver crankpin and retire the reciprocating motion and its oil cups. | Source ready. Full rod sweep under load pending |
| 9 | Cab, smokebox front and pilot | Fit the pilot ribs around the leading truck and the aft crossmember under the cab. Retain the native steps, lamps, door, and coupling mounts. | Source ready. Coupled curve and light checks pending |
| 10 | Contacts and LODs | Align the board apertures and contacts, use the native LOD and paint owners, and register the turbine parts for explosion recovery. | Source ready. In-game checks pending |

## Fit order

Start with the turbine drive. Fit both trucks and the main exhaust on the same car-space datum before locking the body length. Fit the smaller pipes and auxiliary details after checking truck swing and the full rod sweep. The existing body recipe, per-car ownership and restoration paths are the integration route. Preserve the legacy arrangement IDs, including Easy Rider at 53. James owns Derail Valley testing.

## Item 1 checkpoint · 2 December 2026

[Editable Blender model](models/s282_turbine_drive.blend) · [Authoring source](build_drive.py)

- The assembly origin is midway between stock drivers 2 and 3 at car Z 5.52605 m. The axle centrelines are 1.5531 m apart at Y 0.7121 m. Blender axes are forward, left and up. The four wireframe axle datums are in their own reference collection.
- The model carries the two different turbine casings on a single high-speed shaft line through the gearbox. It has a pair of final-drive housings with open axle passages, bolted covers, three mounting feet on crossmembers, a sump, five inlet sockets and two exhaust sockets. Socket faces and directions are on the mesh objects in S282 car coordinates. The casing proportions, mounting dimensions and socket poses are fit choices for this conversion.
- Blender checked 50 closed mesh objects, 12,572 evaluated triangles, seven socket faces and the nominal board limits. The closest mesh surface to the middle axle lines within the inboard region was 0.125 m against a provisional 0.106 m axle envelope. This measures the standalone mesh at the stock datums. The assembled donor wheel and rod sweep, native frame opening, appliance clearance, final paint and LODs are open fit tasks.
- The gearbox sits in the volume of the current boxed S282 frame. Fit its mountings and the local frame opening together before integrating it. Use the stored socket faces to begin the pipe layout. Final placement follows the measured driver bank and fit of both trucks.

Rebuild in Blender 5.3 with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_drive.py`. Add `-- --preview` for the two inspection renders in `build/turbine-drive`.

## Item 2 checkpoint · 2 December 2026

[Editable leading-truck structure](models/s282_turbine_leading_truck.blend) · [Authoring and local fit source](build_leading_truck.py)

- Three native small wheelsets at **750 mm tread diameter** after radial scaling. Axle centres are at car Z **10.62, 9.51 and 8.40 m** at a provisional **1.11 m pitch**. The middle axle aligns with the native rail-follower pivot datum at Z 9.51 m. The visible bolster ring is at Y 0.913 m. The suspension and native joints will be fitted around these datums during integration.
- The native small wheels keep their lateral dimensions. Reuse the S282 driver brake-shoe geometry fitted to the smaller tread, plus the S282B tender’s axlebox, spring and pivot-ring mesh sections. Both native wheel and tender LODs were checked. The stock tender side frame has two end journals and centre spring work where the third axle goes. The native `diesel_bogie_frame` export is about 2.97 m wide and 6.39 m long. Keeping the S282 donor details with a compact new three-axle frame fits this conversion’s envelope.
- The original meshes are the side frames, pivot bolster and ties, journal shafts, and brake hangers and pins. Blender checked **22 closed authored parts** and fitted **28 reused meshes** per LOD. The full truck has at least **116 mm** to the measured low pilot beam plane over a conservative ±6° yaw envelope. Its rear envelope reaches car Z **7.919 m**. Allowing 100 mm to the stock leading driver flange gives a first-driver centre no farther forward than **Z 7.060 m**, roughly **0.94 m aft of stock**, as a layout input. Final rod, body, brake and track fit awaits the full chassis.
- The committed Blend contains the original pieces and native locating datums. The full local assembly and render live under `build/turbine-leading-truck`, with donor exports kept in the ignored build area. Runtime integration can use the native materials and LOD owners when it binds the reused meshes.

Rebuild the original pieces with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_leading_truck.py`. To assemble both native LOD fits and render the detailed one, add `-- --fit build/turbine-leading-truck/native`. That folder takes local AssetStudio OBJ exports `s282_wheels_front.obj` (path ID 3276), `s282_wheels_front_LOD1.obj` (3089), `s282_brake_shoes.obj` (3173), `bogie2_LOD0.obj` and `bogie2_LOD1.obj`. The checked resource file SHA-256 is `3e1ef2e596a76c7ab9f7d1b9ee3aafa52bc1565d506095e99ac910da3a35b5cf`.

## Item 3 checkpoint · 2 December 2026

[Editable trailing-truck structure](models/s282_turbine_trailing_truck.blend) · [Authoring and local fit source](build_trailing_truck.py)

- Three unpowered native S282 spoked wheelsets use **880 mm tread diameter** with their native lateral dimensions. Provisional axle centres are car Z **0.62, −0.68 and −1.98 m** at **1.30 m pitch**. The rail follower is centred on the middle axle. The visible bearing face is at Y **1.075 m**. Reuse the same brake shoes, tender journals, springs and pivot ring as the leading truck. The original meshes are the deeper side frames, raised bolster, ties, shafts and brake hangers and pins.
- Blender checked **22 closed original parts** and **28 reused meshes** in each LOD. The conservative swept envelope through ±6° of yaw is car Z **−2.523 to +1.179 m**. With a trial 1.00 m driver setback and +2.40 m rearward body extension, that gives **259 mm** to the last driver’s flange envelope and **1.212 m** to the rear coupling plane. These are planning dimensions for the chassis layout.
- Allowing **50 mm** of upward travel makes the upper swept limit **Y 1.125 m**. Against the native LMS cab lower bound of Y 1.252 m, the trial leaves **127 mm**. Shape the ashpan to a provisional underside of **Y 1.150 m** in the swept area, giving **25 mm** to that target. Existing S282 measurements show a much lower inboard ashpan section. Its final shape, local firebox contacts, body-to-truck mount and game tracking need the integrated fit in item 6.
- The committed Blend contains the original structure and five locating datums. The full fit and render under `build/turbine-trailing-truck` use local donor exports. Rebuild with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_trailing_truck.py`. Add `-- --fit build/turbine-trailing-truck/native` to use the same three brake and tender files as item 2 with `s282_wheels_rear.obj` and `s282_wheels_rear_LOD1.obj` (path IDs 5080 and 3415). The checked resource SHA-256 is the same as item 2.

## Item 4 checkpoint · 2 December 2026

[Editable steam route](models/s282_turbine_steam_route.blend) · [Authoring source](build_steam_route.py)

- Reads all seven socket faces and axes from the committed item 1 drive model and applies the **1.00 m trial driver setback** from item 3. The four right-hand live feeds run in two staggered tiers, and the single reverse feed runs along the left. Exhaust rises from each turbine, runs inboard of the reservoirs and turns up into a common smokebox collector. The wider right-hand exhaust follows the ahead turbine. The four-nozzle insert sits beneath the native stack footprint.
- Blender checked **46 closed original meshes** and seven aligned socket faces. The sampled route had **25 mm** remaining to the closest measured appliance bounds after a 10 mm sampling allowance, **13 mm** between the closest live-feed tubes, and **29 mm** from the checked exhaust meshes to the trial driver envelopes. The driver check uses the fitted stock radii from meshes `s282_wheels_driving_1` through `_3`, with the larger flange radius reserved for the two outer drivers. Appliance screening uses the LMS LOD0 car-space bounds in source.
- The fit assumes local openings for the live-feed risers through the boards and an inboard exhaust corridor through the native frame box. Include those in the S2 saddle and frame fit. The exact native saddle and stack bore, the clamp mounting faces, and the full rod and truck sweeps need the combined chassis. The stack insert is an authored fit choice within the stock exterior footprint.
- Rebuild with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_steam_route.py`. Add `-- --preview` for a local render with the turbine drive in `build/turbine-steam-route`.

## Item 5 checkpoint · 2 December 2026

[Editable frame and saddle](models/s282_turbine_front_saddle.blend) · [Authoring and fit source](build_front_saddle.py)

- The original mesh kit replaces the front of the boxed cylinder bay with two open rails, fishplates, a rear transverse brace, a smokebox saddle and pilot tie plates. The saddle feet sit at the measured native shoulder stations, and the crossmember carries a bearing receiver and centring spigot on the leading-truck axis at car Z **9.51 m**. The native pilot and its forward frame extension remain the donor join at Z **10.505 m**. The inboard ducts and both exhaust risers have a clear open route through the new parts.
- Blender checked **20 closed original meshes**. Exact surface intersections against the saved steam route and the fitted leading-truck LOD0 mesh passed at **65 poses**, covering ±6° yaw in 1° steps and ±50 mm vertical travel at five heights. The frame has a **26 mm** vertical margin above that swept truck top outside the central spigot, which was checked against the detailed truck surfaces. The model checks surfaces and placement on this trial, with physical pivot loads, stock mesh retirement, LODs and gameplay pending.
- Item 6 still needs the longitudinal exhaust opening behind the replacement rail boundary at Z **7.88 m** and the board cutouts near the turbine. The local frame swap must remove the conflicting boxed stock geometry and obsolete cylinder mounts for this arrangement and preserve the working pilot and appliances.
- Rebuild with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_front_saddle.py`. Add `-- --fit` to load the saved item 2 local native-fit file and item 4 steam model, verify their fit, and render to `build/turbine-front-saddle`. The committed Blend contains the original meshes and five locating datums.

## Item 6 checkpoint · 2 December 2026

[Editable long-frame and body transition kit](models/s282_turbine_long_body.blend) · [Authoring and local fit source](build_long_body.py)

- The trial adds **2.40 m rearward** with the front coupling fixed, giving a **15.960 m inter-coupler distance**. The fit reads the nine existing S282 boiler stretch slices and applies their piecewise map to the native shell and boards, preserving the boiler courses and avoiding a separate barrel model. The native cab moves back 2.40 m, with the smokebox door and pilot at their stock datums. The integrated preview uses the four native driver pairs at the trial 1.00 m setback.
- The kit has **32 closed original meshes** for the open frame rails, their join to the item 5 saddle, rear pivot and drawgear crossmembers, cab-floor transitions and five board coamings. The trial retires one identified native frame-box island per LMS LOD. The open frame clears the saved turbines and steam geometry. The five board cuts are derived from the actual feed meshes across the measured deck height, and neither cut LMS board LOD intersected the saved steam routes.
- Both native LOD exports identify the same low ashpan island. The trial raises its lower face from about **Y 0.152 m** to **Y 1.150 m** while retaining the upper edge. That gives **25 mm** over the fitted rear truck with 50 mm of upward travel. The new aft frame parts clear all **65 sampled LOD0 truck poses** across ±6° yaw and ±50 mm vertical travel.
- This is an offline assembly fit. Its donor shell edits are in the authoring source and the local assembly, with only the original kit and locating datums in the committed Blend. Production still needs the arrangement-specific physical recipe, stock part retirement and restoration, contacts, cab and coupler integration, rods and clearance on the full track envelope. The local shell preview shows the expected body shape and trial locations.

Rebuild the original kit with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_long_body.py`. Add `-- --fit PATH_TO_LMS_EXPORTS` for the local assembly, supplying the existing `lms-lod0.json` and `lms-lod1.json` from the native body-contact fixture, the saved local truck fits, and local AssetStudio exports of `s282_locomotive_smokebox_door.obj` (path ID 3478) and `s282_wheels_driving_1.obj` through `_4.obj` in `build/turbine-long-body/native`.

## Item 7 checkpoint · 2 December 2026

[Editable auxiliary fittings](models/s282_turbine_auxiliaries.blend) · [Authoring and local fit source](build_auxiliaries.py)

- The item 5 right-hand front rail and pilot tie initially intersected the original compressor and the low air outlet. The revised turbine saddle tapers its crossmember on the right and jogs the forward rail inboard to meet the pilot extension. This retains the original pump, air pipes, reservoirs and lubricator positions, including their native control datums. The dynamo follows the existing cab shift. The frame update is in the item 5 Blender model and source.
- The new **14-piece** oil kit adds a right-side service pot and fill cap, hanger and bands, three oil lines, case unions and a sump drain. It replaces the original cylinder-delivery visual runs with a lubricator-to-pot run and separate gearbox pressure and return runs. The eight markers record the proposed service and routing datums.
- Both native auxiliary LODs cleared the revised saddle, new long frame and steam meshes. The new oil hardware cleared those same assemblies and the retained air equipment. Its three lines cleared the cut deck and trial native driver surfaces at the preview pose. The revised saddle also passed the existing **65 leading-truck poses** and exact steam-mesh overlap check. Oil simulation, operational controls, crank and truck sweeps against the complete finished locomotive, and actual service access remain for integration.
- Rebuild the original kit with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_auxiliaries.py`. Add `-- --fit PATH_TO_LMS_EXPORTS` to fit the local item 6 assembly with the updated saddle and both native auxiliary LODs. The preview and local assembly are under `build/turbine-auxiliaries`.

## Experimental drive checkpoint · 3 December 2026

[Installation and first-run checks](TURBINE-TRIAL.txt)

The opt-in Stage 3 build adds ID 56 and loads the original meshes from items 1–7. It moves the two native bogie pivots and uses six small carrying wheels on each truck. The coupled driver bank moves back 1.00 m and the body extends 2.40 m rearward through the existing physical-body recipe. The running-board cuts from the Blender fit still need runtime integration.

The first calibration limits native demanded force to 180 kN and 2.4 MW forward, and 125 kN and 650 kW in reverse. Reverse force tapers from 36 to 43.2 km/h when already moving backwards. The game still calculates adhesion, wheel slip, braking and steam demand. These are trial settings for a first drive. Ride quality, clearances on track, low-speed control, sound, steam demand calibration, and save/reload remain gameplay checks.

The original 3.2.0.1 ZIP used the 3.1.0 asset package as its base, replaced the manifest and DLLs, and added `assets/Turbine/trial.mesh`. Only the experimental build exposes this arrangement. James owns the in-game tests. For the next build, regenerate the two-level `trial.mesh` with `blender --background --factory-startup --python-exit-code 1 --python Turbine/export_trial.py -- build/turbine-trial/trial.mesh` and stage it with the matching trial DLLs. The original ZIP contains the earlier single-level format.

## Item 8 source checkpoint · 3 December 2026

- Retain the four native driver pairs, both coupling rod LODs, the native quartered animation and the existing 1.00 m setback. The full 3.2.0.1 structural run exercised all four turbine transitions in the body suite, including stock restoration. That evidence covers the earlier trial build. [Runtime handover](../CURRENT_HANDOVER.md)
- The third driver's close mesh carried a long main-rod pin. Its local X tip was **1.19170 m**. The turbine shortens the extension beyond the **0.921 m** shoulder to end at **1.01269 m**, matching the three native short pins. The wheel, counterweight, shoulder and Y/Z crank path use the donor geometry. The coarse donor ends at **0.90138 m** and needs no pin edit.
- The offline comparison used the existing local B99 wheel exports and native rod fixture. On the third driver, **71 of 1,614** vertices moved axially. All **80** affected triangles retained their orientation and area above zero, and the Y/Z path matched at **360** sampled phases. The native rod fixture's recorded maximum wheel-to-bearing mismatch is **1.07 mm**. These checks cover the pin edit and retained donor geometry. Clearance to the fitted machinery through a full revolution under load still needs James's drive test.
- Hide the remaining piston linkage and cylinder particle renderers and retire the old motion oil cups for this arrangement. Keep the native lubricator ratchet and oil-circuit bindings. The existing conversion snapshots restore the wear surfaces and renderer state on exit, and the oil-cup bindings refresh on a rollback to stock. The installed trial ZIP predates this source checkpoint. Build and game validation are pending.

## Item 9 source checkpoint · 3 December 2026

- The forward wheelset and bolster clipped the two inner pilot ribs. The source shortens their rear ends to car **Z 11.00 m** while keeping their front seats on the beam. It reshapes the native split pilot at LOD0 and LOD1 within the existing body presentation transaction. The pilot face, steps, handrails and smokebox door retain their native positions. The stack and nozzle insert cleared in the checked assembly.
- With the exact native exports and saved leading-truck fit, pilot intersections fell from **43 to 0** sampled poses at LOD0 and **37 to 0** at LOD1. Each check covered **65 poses** across ±6° yaw and ±50 mm vertical travel. The relief added no intersections against the retained steps, front handrails, compressor or low air outlet.
- The aft draft crossmember now tops out at **Y 1.240 m**, 12 mm below the lowest measured LOD0 cab surface. The edited Blender source clears both shifted cab meshes and meets the two rear drawgear ties. The cab shell, glazed windows, cab lights and dynamo follow the established rearward body move.
- The native front coupling anchor stays at **Z 12.225 m**. The rear anchor and its chain and hose mounts use the native length transaction's **2.40 m** rearward shift, giving **15.960 m** between the anchors. In James's earlier structural run the static front chain and hose mounts matched restored stock on both conversions to the turbine. Coupled hose travel on curves, lighting and in-game clearances still need checking after a future build. The fused far LODs and player/item contacts belong to item 10.

## Item 10 source checkpoint · 3 December 2026

- All five apertures use the measured coaming openings. The cut follows the native stretch in both visible boards, and only the identified board islands are cut in the player, item and camera meshes. The rest of the native cab, step and boiler contacts stay with their existing physical recipe. The trial also removes measured obsolete cylinder and subframe islands and disables the legacy cylinder contacts while using this layout.
- Against the saved authored risers, the exact native exports had **264 to 0** board contact pairs at each split LOD, **317 to 0** on the player board assembly, **264 to 0** on the item board assembly, and **252 to 0** on the LOD2 camera/body board assembly. These Blender checks cover the specified aperture slab and selected board surfaces.
- The two-level export evaluated **93,048 close triangles** and **30,246 distant triangles** in memory. Close and distant turbine parts and all six carrying wheelsets register with the existing car LODs. The last visible level uses the corrected native LOD2 shell in place of the fused stock LOD3 shell, with native culling and transitions. The LOD memberships are restored when the trial is removed.
- The painted castings use the existing S282 steam-pipe chassis atlas patch. Machined and copper finishes keep their authored colours. The turbine renderers inherit the native probe settings and use the existing explosion material cache, including updates when paint changes. These paths were reviewed in source. Live paint changes, reflections, explosion and repair, contact feel and LOD switching still need James's acceptance after the next build.

## Firebox and under-boiler correction · 3 December 2026

- James's screenshots show the gap behind the turbine and exposed firebox geometry above the trailing truck. The trial's outer ashpan was raised to **Y 1.150 m**, while the separate native cab-interior firebox still reached down to **Y 0.155 m**. Moving the cab and its firebox rearward together preserved this vertical mismatch.
- The source moves the lower chamber floor to **Y 1.205 m**, preserves the chamber above **Y 1.420 m**, and adjusts the native animated coal bed's travel to the raised grate. The native door, shovel and ignition targets, particles and combustion remain in service. The interior lease restores the stock chamber and coal travel when switching away and reapplies the fit after a cab reload.
- Seven original meshes form the raised ashpan casing and the under-boiler support webs behind the gearbox. Blender checked all **65** sampled rear-truck poses and both rear driver pairs through full sampled revolutions against the new parts. The gearbox and steam meshes cleared, and the new casing blocked all **112** lateral sample rays to the lower interior chamber. The revised two-level exporter evaluated **94,716** close and **30,778** distant triangles in memory.
- The corrections are in source. The next trial still needs fresh DLLs and a matching mesh export. In-game acceptance includes viewing both sides with the fire hot, checking the coal bed and fire through the open cab door, and taking a turnout slowly with the rear truck loaded.

## References

- [Westinghouse Engineer, March 1945, propulsion layout and photos](https://www.worldradiohistory.com/Archive-Company-Publications/Westinghouse-Engineer/40s/Westinghouse-Engineer-1945-03.pdf#page=7)
- [PRR Form 109-J, wheel arrangement and dimensions](https://jbritton.pennsyrr.com/downloads/Form%20109%20-%20Classification%20and%20Description%20of%20Locomotives%20and%20Tenders/form_109j.pdf#page=17)
- [Measured S282 wheel and cab datums](../HANDOVER_LENGTHS.md)
- [Stirling authoring and mesh ownership precedent](../Stirling/Authoring/README.md)
