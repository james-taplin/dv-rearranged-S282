# S282 turbine exterior tweaks

Keep the 6-8-6 as an S282 conversion. Use the 1944 Baldwin photograph for the pipe layout, fittings and silhouette. Target the visible detail of a high-quality model locomotive.

| Item | Work | Status |
| --- | --- | --- |
| 1 | Move the visible native air reservoir above the running board. Make its seats, straps and new air pipe ends. Route the long steam conduits below the deck on both sides and reconcile the old board openings. | Integrated in arrangement 56 source. Offline fit checked. Awaiting a build and James’s in-game check. |
| 2 | Fit the grille-faced front housing, sloping steps, grab irons, compact sheet-steel pilot and plate on the donor smokebox door. Retain the working lamp, buffers, chain and hoses. Leave off the smoke deflectors. | Integrated in arrangement 56 source. Offline fit checked and rendered. Awaiting a build and James’s in-game check. |
| 3 | Add formed truck bearing surrounds, equalizer and brake detail. Give the native coupling rods a more pronounced waist and bearing bosses while keeping their motion and centres. | Integrated in arrangement 56 source. Offline fit checked and rendered. Awaiting a build and James’s in-game check. |
| 4 | Finish the ashpan service cover, step and visible seams. Compare the tall donor stack with a low cover for the four-nozzle insert. Retain the S282 cab and tender. | Integrated in arrangement 56 source. Offline fit checked and rendered. Awaiting a build and James’s in-game check. |

## Item 1 reservoir checkpoint

A full-size native tank shifted up and outboard still intersects the boiler. This fit retains the native reservoir's length and reduces its visual cross-section to 70% to seat it on the available deck. The fitted upper-deck centreline is car X 1.000 m. The native reference X .795 m and Y 1.612 m map to X 1.000 m and Y 2.260 m, with Z unchanged. The main visible barrel sits on two cradles at Z 7.30 and 8.30 m. Brake circuit capacity remains a separate native value.

[Editable reservoir mounts](models/s282_turbine_reservoir_mounts.blend) · [Authoring and fit source](build_reservoir_mounts.py)

Blender verified eight closed original meshes. At both split-body LODs the fitted donor tank clears the measured stretched boiler, deck and handrail. All four mounting feet contact the deck. Run the authoring script with `-- --fit PATH_TO_LMS_EXPORTS` to repeat those checks with the local `lms-lod0.json` and `lms-lod1.json` exports.

The reservoir source contains original mounting meshes. The native tank remains a runtime donor.

## Item 1 steam-route checkpoint

The right side now has one large lagged live-steam run and two short galleries feeding the four original forward inlet sockets. The narrower reverse run fits outboard of the existing left reservoir, which can stay in place. Both runs reach a front takeoff at car Z 8.48 m. That is the join for the next fit to the smokebox header.

Blender verified **21 closed original meshes**. The candidate had zero surface intersections with the measured boiler, running boards, compressor and pipes, lubricator, retained left reservoir or relocated right reservoir at either split-body LOD. It also cleared the checked oil fittings, lines and both existing exhaust ducts. These checks cover the below-board assembly through its two front takeoffs.

[Editable steam routes](models/s282_turbine_underboard_steam.blend) · [Authoring source](build_underboard_steam.py)

## Item 1 front services checkpoint

Two front steam branches carry the below-board feeds around the deck edge and meet the ends of the retained common smokebox header. The right pump discharge has a sleeve spanning the difference between its two native LOD end faces, a formed line up to the raised tank, and a separate drain at the tank's rear. The working air circuit and the left reservoir keep their existing configuration.

Blender checked **eight closed original meshes**. The steam branches cleared the checked native boiler, boards, compressor, lubricator, steps, handrail and reservoir meshes in both split-body LODs, and the checked oil and exhaust fittings. The sleeve seats over the original pump outlet. The new air line clears the boards with one local opening at car X **0.97153–1.02798 m** and Z **8.98560–9.04398 m**. The aperture is recorded on the pipe object. Neither steam branch intersects the new air fittings.

[Editable front fittings](models/s282_turbine_front_services.blend) · [Authoring source](build_front_services.py)

## Item 1 integration checkpoint

Arrangement 56 now selects the new steam runs, front fittings and reservoir mounts. The original header, exhaust ducts and four-nozzle insert are retained. The recipe fits the right tank and its number plate using the existing reversible body presentation and matches the right tank islands in the coarse body and player/item contact meshes. The native drilling exclusion box spans both reservoirs, so it retains its original coverage. The split boards use one local opening for the air line. The inspected coarse body and player/item mesh exports have no faces crossing the aperture.

Blender checked 202 original meshes in 20 in-memory batches across two detail levels. The 37 new meshes cleared 65 sampled poses per truck across ±6° yaw and ±50 mm vertical travel. The lowest new mesh is above the full native driver rotation envelope and the conservative coupling-rod envelope. Both detailed decks cleared the air line after the local cut.

Once a trial is built, check the raised tank, plate and pipe joints from both sides, watch a tight curve through the detail transitions, then switch back to the stock 2-8-2 and check the original tank, plates and boards. This checkpoint is source-only.

## Item 2 front exterior checkpoint

The 6-8-6 has a recessed louvred grille, sloping plate stair stringers and grab irons, and a folded pilot with an opening around the drawhook and hoses. The steps follow the native footholds. A blank plate seats on the donor smokebox door while the side plates carry the locomotive identity. Smoke deflectors are omitted. The native lamp, buffers, drawhook, hoses and contact geometry retain their existing bindings.

[Editable front kit](models/s282_turbine_front_exterior.blend) · [Authoring source](build_front_exterior.py)

All 42 original meshes passed Blender's manifold and volume checks. They cleared the new steam and reservoir fittings, original front saddle and 65 sampled leading-truck poses across ±6° yaw and ±50 mm vertical travel. The plate mount seats into the donor door and the stair fittings meet the running boards. The offline renders use local native shell and wheel geometry with stand-ins for the animated coupling hardware and lamp lens. The first in-game check should cover step access, contact at the pilot, coupling and hose movement, and the switch back to the stock pilot.

## Item 3 truck and rod checkpoint

Both trucks gain open bearing surrounds, pedestal ears, equalizers and visible brake links on their original three-axle frames. The native S282 wheelsets keep their geometry and their existing rotation. The visible brake links are cosmetic. S282B bearing, spring and shoe donors were used as local fitting references, and the trial export contains the original detail meshes only.

[Editable truck details](models/s282_turbine_truck_details.blend) · [Authoring source](build_truck_details.py)

The rod web is 61% of its native height at its shoulders. Both original LODs retain their four bearing bosses, pin seats, thickness and animator bindings. The trial owns the two modified mesh copies and restores the original filters when changing arrangement. The production profile changed 48 web vertices in each local native LOD export, with no triangle winding reversals.

Blender checked 100 closed new meshes and 344 total original meshes in the trial selection. The new truck details cleared the full lateral wheel profiles, reference shoe surfaces and fixed authored chassis in 65 sampled poses per truck across ±6° of yaw and ±50 mm of vertical travel. After a build, check rod motion and finish across LOD transitions, both trucks on a tight curve, and stock rod restoration on switching back.

## Item 4 ashpan and stack checkpoint

The raised ashpan now has bolted side covers, pull handles, folded seams and service footholds. The covers and steps sit ahead of the original cab-side fittings. The steps are visual, with the native cab ladder and its contacts retained.

Arrangement 56 uses the low hood shown in the matched renders. Four open throats align with the existing nozzle grid. The hood seats on the locally shortened native collar and tops out about 460 mm below the donor stack. The existing smoke holder follows the hood height and retains its particle bindings. The cab and tender keep their existing configuration.

[Editable ashpan and hood kit](models/s282_turbine_exterior_finish.blend) · [Authoring source](build_exterior_finish.py)

Blender checked 39 closed new meshes and 383 original meshes in the full exporter selection. The ashpan fittings cleared the measured cab, decks and 65 trailing-truck poses. The upper seams meet the donor shell. The hood seats on both split LODs and the fused LOD2 collar, and the detailed and distant exports both retain four clear openings. The ledger is complete at source level. After a trial build, check smoke starts at the hood, inspect the ashpan on tight curves and confirm the tall stack and original smoke height return on switching back.

## Exterior refit after render review

The hood now has a circular skirt around the four open outlets. The raised right reservoir turns a quarter rotation around its existing longitudinal axis so the two native stand-offs seat into the boiler. The right information board keeps its original orientation and longitudinal position and sits at the outboard centreline height of the reservoir. The cradle feet and air-line opening retain their fit.

The native lubricator, support and gauge move 825 mm rearward and 255 mm down. The existing external control placement follows that shift. An added bracket connects the moved support to the frame. The right live-steam run grows from 156 mm to 200 mm outside diameter, stays straight below the board to the front takeoff, then rises to a tapered connection at the original header. The oil carrier and its pressure line sit below the larger conduit.

Both split LODs passed the barrel and bracket fit and the revised steam and air clearance checks. The hood keeps four clear bores in both detail exports. The next exterior checkpoint is the integrated trial build and James’s in-game check of the info board, lubricator controls, steam and smoke presentation, and stock restoration.

## Running gear polish after in-game review

The front and rear body pins now extend into bored centre bearings with solid bolster arms. The journal housings cover the shaft ends and seat in the bearing surrounds. Each brake hanger seats in the sideframe, carries a curved shoe and backing, and shares a transverse clevis pin with the shoe. The forward shoe on each truck faces inward for clearance.

Two supported body-side runs replace the exposed rod and bar fragments above the trailing truck. Each run turns into the drawgear and a forward frame anchor, with four clamps tied to the frame along the way. The native front boiler bracket is visible again.

The left reverse-steam conduit now has the same 200 mm outside diameter as the right. It runs below the info board and rises in one sweep ahead of it, with a tapered union at the header.

Offline checks confirmed the housing and brake joints, eight rear rigging clamps, 65 swept poses per truck, and clearance from the restored front bracket. Both split body LODs cleared the revised pipe route after the existing air-line aperture was applied. The full trial selection passed its in-memory export check with 414 original meshes.

## Driving-axle supports above the leading truck

The angular pieces below the front frame splice in the 3.2.0.4 screenshots match the native inboard driving-axle suspension. The split body retained those supports at the stock axle positions while the turbine moved the drivers and separate suspension back 1.00 m. The turbine body recipe now moves the embedded supports by the same setback, keeping their mirrored orientation. It also removes the two orphaned right-side linkage tabs above the truck. This uses the existing chassis and truck meshes.

The Stage 3 turbine build passed with zero warnings. The exact local split-body exports matched 10 suspension islands at LOD0 and 24 at LOD1, plus two retired tabs per LOD. Both levels cleared 65 sampled leading-truck poses. The relocated supports meet fixed final-drive and crossmember surfaces in the offline fixture. Close-up renders from both sides matched the reported shape and show the gap above the truck clear after the change. The inspected distant mesh has no matching islands. James’s in-game check is pending. Look beside the rear axle of the leading truck from both sides and check the supports against the drivers through the detail transition.

## Pilot toolbox and hinged lid

The turbine hides the native toolbox at both split detail levels and removes its island from the distant body and player and item contacts. It reuses the three-cylinder lid suppression for the separate hinged lid and its local colliders, including when external interactables reload. Returning to stock restores the native parts.

The existing exports contain one matching chest island in each of the distant body, player contact and item contact meshes. Source-only checkpoint at James’s request. Build and in-game confirmation are on hold.

## Front equipment housing and pilot mount

The grille housing now rises 129 mm higher and projects about 90 mm farther forward. Its width and rear lower edge keep their original fit between the grab rails. The two tapered feet have broad soles seated on the native pilot plate at car Y 1.0387 m.

The editable Blender asset passed its 42-part solid-mesh check. Both feet meet the housing and the pilot deck at all three sampled native detail levels, including the coarse foot meshes. The revised housing and feet cleared the existing 65-pose leading-truck fixture. The local preview uses stand-ins for the buffers, drawhook and hose. The mod build and in-game check remain on hold.

## Rear driver suspension clearance

Above the two rear driving axles, the authored frame rails tuck in 40 mm per side and sit below the leaf springs. The rails neck in farther at the vertical hangers. The tapered support webs sit 20 mm farther inboard and clear the spring ends. The rail ends still seat against their existing front and rear mounts.

Offline surface checks confirmed clearance from the rear spring packs and hangers using the native split and distant exports. The edited parts also cleared the gearbox, steam runs and the 65 sampled poses per truck. The existing front spring overlaps are outside this rear fit. The editable asset passed its 59-part solid-mesh check. The mod build and James’s in-game check remain on hold.

## Smokebox saddle seating

The two front saddle pads were set to the low shoulders on the retired stock cylinder box. Tapered webs now carry contoured shoes up to the retained smokebox shell, with bolted feet seated on the front crossmember.

The local split-body and distant exports showed continuous seating across both shoes at the sampled points. The mounts clear the checked steam and compressor pipes and all 65 sampled leading-truck poses. The editable saddle passed its 22-part solid-mesh check. The mod build and in-game check remain on hold.

## Right steam manifold and service fittings

Two 180 mm branches seat directly on the forward turbine inlet chests and blend into a 330 mm manifold. The front sweep rises through the running-board gap and tapers onto the existing smokebox header. The exhaust keeps its separate route. Both running boards have the same gap from car Z 8.76 to 9.86 m. The right gap also clears the existing reservoir air line.

The service pot now hangs below the main pipe at Z 6.09 m. The native oiler and its control move to the right frame fishplate, with a brass double bend from the service takeoff. The turbine body drops the leftover right-hand cylinder linkage islands above the leading truck.

Offline sections showed two separate branches at the turbine and a single closed section at the start of the main run. The local split, distant and player/item contact exports confirmed pipe clearance at the board gaps. The saved model selection evaluated 405 original meshes across both detail levels in memory. The existing inboard gearcase-line overlaps carry through the original final approaches. The mod build and in-game check remain on hold.

## Tubular forward turbine connections

The 180 mm branches now extend back as round collectors with short tubular sockets over all four turbine inlet faces. The junction is blended into the existing 330 mm manifold. Offline sections show two separate branches at the turbine and one after the merge. All four socket joints seated and the revised shape cleared the checked split-body geometry. The saved source passed the 403-mesh in-memory export check. The mod build and in-game check remain on hold.

## Left reservoir and full-bore reverse steam pipe

The left reservoir now uses the mirrored right-hand fit. Its original stand-offs turn into the boiler, its plate moves to the outward face with its original orientation, and the crossover and drain connect at the raised position. The split and distant bodies use the same fit.

A 330 mm reverse live-steam pipe runs under the left board, through the existing gap and into the common smokebox header. At the turbine, the full-bore pipe blends into a round casting seated on the original inlet. The exhaust route remains separate.

Both measured split levels showed the left stand-offs and mounting feet seated. Offline checks confirmed the reverse inlet, manifold, riser and collar joints and clearance through the paired gaps in the split, distant, player and item mesh exports. The source models are ready for the next mod build. The build and in-game check remain on hold.

## Triangular reverse turbine manifold

A bevelled triangular casting replaces the swept terminal above the left turbine. The 330 mm pipe enters the casting from the front and ends inside it. The casting seats on the existing turbine inlet, and its closed rear wall has no projecting pipe. The offline model verified both joints and clearance from adjacent geometry. The mod build remains on hold.

The lower lip now overlaps the turbine cover crown and closes the visible gap. The offline fit confirmed the pipe and inlet joints remain seated.

## Full-bore smokebox connections

Both 330 mm steam risers now continue through the native smokebox shell at full diameter. The original cross header sits inside the visible pipe ends, and a matching collar seats each entry against the shell. The offline fit confirmed both pipe diameters and seating in the split body exports, and both tips extend past the measured distant shell surface. The mod build remains on hold.

## Cab windows and wider boiler study

The 3.2.x [fit for the Turbine and 4-8-8-4 Fat Fellow](CAB-AND-BOILER-STUDY.md)
now uses a shared 150 mm wider boiler profile in the arrangement 56 source
and the Fat Fellow runtime arrangement (ID 57). Fat Fellow also uses the
wider diameter in its native boiler and mass profile. The 100 mm outboard cab windows remain an offline
study. The turbine reservoirs and smokebox collars still need refitting.
James requested holding the build at this source checkpoint.

## Straight smokebox risers

Both 330 mm steam pipes now turn straight up through the existing board cuts
and bend inward to the smokebox. Each centreline stays at or inboard of its
below-board run. The collars span the wider shell. The right reservoir air
line rises inboard of the steam pipe and crosses above it within the existing
board opening.

Offline Blender checks confirmed the pipe and collar joints, board aperture
fit, and clearance from the raised reservoirs and air fittings at both
export detail levels. The trial exporter verified 28 batches and 276,630
triangles. The installed mod awaits a new trial build.

## S2 Turbine Conversion

Arrangement 56 is included in the normal Stage 3 build and appears as
“6-8-6 S2 Turbine Conversion” on the radio. The single-player physical
conversion binds turbine drive, gearbox sound and exhaust sound automatically.
The optional toggle and former piston-force fallback are retired.

James's 3.2.0.7 report passed 106 running-gear cases and 156 body conversions,
including two selections each of arrangements 56 and 57. That run predates
the straight risers and automatic turbine drive and sound.

### Multiplayer limitation

Arrangement 56 currently refuses selection in a multiplayer session, including
on the host, and its drive runs only in single player. These guards are in the
Turbine code. The bridge already synchronizes arrangement selection, body
geometry, mass and boiler state for other conversions.

The turbine sound reads rotor RPM, direction, exhaust flow and load from
the local drive and plays only when that drive owns torque. Multiplayer
would need host-authoritative drive and separate guest sound playback based
on synchronized values. Check which values the bridge or native game already
provides before adding any new messages. Multiplayer behavior for arrangement
56 remains unverified.

## Exhaust ducts below the barrel

The two inboard exhaust ducts ran at x ±.33, y 1.72, inside the widened barrel. They now run at x ±.20, y 1.56, with a shallow bend from the turbine outlets, and turn up into the smokebox further forward (right z 8.98, left z 9.15, ahead of the native air crossover). The collector and nozzle plenum moved with them. Blender checks pass: 46 closed meshes, driver flange margin 10 mm, nearest appliance 15 mm, barrel 14 mm (right) and 54 mm (left), and the only mesh contacts are the joints at the outlets and collector. The right duct still touches the native spring parts by up to 43 mm, hidden behind the leaves. In-game check pending.

## Truck top covers and pivot drums

Both trucks carry a flat cover plate 720 mm long across the bolster (leading half width 1.122 m, trailing 1.143 m), bored for the pin, with one sloped plate fore and one aft landing on the side frames at z ±.72. A 720 mm drum on the body side (`Truck pivot drum`, `Rear truck pivot drum`) fills the gap from the plate to the crossmember and meets both plate edges where the slopes start. `PIVOT_DRUM_RADIUS` sets the plate's half length and the drum radius together.

The drum does not turn or lift with the truck, so the pose checks omit it as they do the spigot: the truck slides up into it on vertical travel. The rear drum also tucks about 17 mm into the raised ash pan floor. The new parts are closed solids, and the cover plates clear the body across 65 poses (±6° yaw, ±50 mm). In-game check pending.
