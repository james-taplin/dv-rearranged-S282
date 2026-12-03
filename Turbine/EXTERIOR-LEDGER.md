# S282 turbine exterior tweaks

Keep the 6-8-6 as an S282 conversion. Use the 1944 Baldwin photograph for the pipe layout, fittings and silhouette. Target the visible detail of a high-quality model locomotive.

| Item | Work | Status |
| --- | --- | --- |
| 1 | Move the visible native air reservoir above the running board. Make its seats, straps and new air pipe ends. Route the long steam conduits below the deck on both sides and reconcile the old board openings. | Reservoir, steam runs and front fittings authored. Complete moving fit and runtime integration open. |
| 2 | Build the grille-faced front housing, sloping steps and grab irons. Try a compact sheet-steel pilot and a donor smokebox numberplate, with the working lamp, buffers, chain and hoses retained. Review the front without the tall deflectors against the 1944 photo. | Planned |
| 3 | Add formed truck bearing surrounds, equalizer and brake detail. Give the native coupling rods a more pronounced waist and bearing bosses while keeping their motion and centres. | Planned |
| 4 | Finish the ashpan service cover, step and visible seams. Compare the tall donor stack with a low cover for the four-nozzle insert. Retain the S282 cab and tender. | Planned |

## Item 1 reservoir checkpoint

A full-size native tank shifted up and outboard still intersects the boiler. This fit retains the native reservoir's length and reduces its visual cross-section to 70% to seat it on the available deck. The fitted upper-deck centreline is car X 1.000 m. The native reference X .795 m and Y 1.612 m map to X 1.000 m and Y 2.260 m, with Z unchanged. The main visible barrel sits on two cradles at Z 7.30 and 8.30 m. Brake circuit capacity remains a separate native value.

[Editable reservoir mounts](models/s282_turbine_reservoir_mounts.blend) · [Authoring and fit source](build_reservoir_mounts.py)

Blender verified eight closed original meshes. At both split-body LODs the fitted donor tank clears the measured stretched boiler, deck and handrail. All four mounting feet contact the deck. Run the authoring script with `-- --fit PATH_TO_LMS_EXPORTS` to repeat those checks with the local `lms-lod0.json` and `lms-lod1.json` exports.

The new source is an offline fit and exports only original mounting meshes. The current above-deck steam runs occupy the new tank lane. Finish and check the below-board routes before binding these mounts or relocating the tank on a live locomotive. The next fit must include the left-side equipment, compressor discharge and tank drain, the oil lines, the board and contact openings, and both native rendering levels. Keep the fixture version outside the current trial export until that combined fit is ready.

## Item 1 steam-route checkpoint

The right side now has one large lagged live-steam run and two short galleries feeding the four original forward inlet sockets. The narrower reverse run fits outboard of the existing left reservoir, which can stay in place. Both runs reach a front takeoff at car Z 8.48 m. That is the join for the next fit to the smokebox header.

Blender verified **21 closed original meshes**. The candidate had zero surface intersections with the measured boiler, running boards, compressor and pipes, lubricator, retained left reservoir or relocated right reservoir at either split-body LOD. It also cleared the checked oil fittings, lines and both existing exhaust ducts. These checks cover the below-board assembly through its two front takeoffs.

[Editable steam routes](models/s282_turbine_underboard_steam.blend) · [Authoring source](build_underboard_steam.py)

Finish the front header and visible air connections, check the moving envelopes, and reconcile the board apertures when fitting the complete assembly. The runtime exporter still uses the earlier steam assembly.

## Item 1 front services checkpoint

Two front steam branches carry the below-board feeds around the deck edge and meet the ends of the retained common smokebox header. The right pump discharge has a sleeve spanning the difference between its two native LOD end faces, a formed line up to the raised tank, and a separate drain at the tank's rear. The working air circuit and the left reservoir keep their existing configuration.

Blender checked **eight closed original meshes**. The steam branches cleared the checked native boiler, boards, compressor, lubricator, steps, handrail and reservoir meshes in both split-body LODs, and the checked oil and exhaust fittings. The sleeve seats over the original pump outlet. The new air line clears the boards with one local opening at car X **0.97153–1.02798 m** and Z **8.98560–9.04398 m**. The aperture is recorded on the pipe object. Neither steam branch intersects the new air fittings.

[Editable front fittings](models/s282_turbine_front_services.blend) · [Authoring source](build_front_services.py)

Next, fit the full assembly and check the front bends and joints against the truck, rod and access envelopes. Replace the five obsolete turbine riser openings with the one air-line opening in the board and contact sources, bind the original meshes to arrangement 56 and check stock restoration. No runtime asset or DLL was built for this checkpoint.
