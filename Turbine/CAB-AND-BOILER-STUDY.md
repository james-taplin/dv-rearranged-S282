# Cab and boiler study for 3.2.x

This is the offline first fit for arrangement 56 and the theoretical 4-8-8-4
Fat Fellow. It uses the B99 LMS LOD0/LOD1 car-space exports from
`build/body-contact-3.0.5/contact-frames` and the current 3.2.x authoring sources.
The current installed manifest at the start of the study was 3.2.0.5 Turbine Trial.

## Cab windows

The first mock-up moves each complete opening **100 mm outboard**. The 12-edge
apertures retain their shape in both split exterior LODs. The outer opening
edge moves from X ±1.280 m to ±1.380 m, leaving about 118 mm to the adjacent
front-panel corner break. Four front-wall ray samples per side at both LODs
confirmed the new opening and that the wall covers the retired edges.

The bronze rims in the render are placement guides. Production fitting still
needs the cab-view wall, native frames and panes, and the distant and contact
meshes where applicable. The existing per-car `BodyLengthPresentation` and
late-loading `BodyLengthCab` are the integration points for an accepted fit.

## 6-8-6 Turbine boiler

The shared source profile uses **75 mm of radial growth** on the main boiler and smokebox.
The radius blends back to native through car Z 2.680–0.950 m to keep the
firebox/cab seam seated. The existing 2.40 m longitudinal stretch supplies the
body length. Arrangement 56 now applies this profile in its existing mesh
conversion to the two split bodies, fused LOD2, and the player/item body
contact meshes. The save recipe and boiler simulation diameter are unchanged.
James requested holding the build after committing the shape.
The offline export check found one matching shell in each of the five inputs
and verified the unchanged rear join and the full 75 mm radial increase.

- The new shell intersects both raised reservoir barrels and their retaining
  bands in both split LODs. Moving the tank assemblies 50 mm outboard clears
  the bands and LOD1 barrels. LOD0 still intersects both barrels at 60 mm,
  by which point the stock outer deck edge lies 10 mm inside the outer foot
  edge. A simple outboard translation therefore needs a local reservoir or
  deck-mount refit.
- At the centre of the smokebox riser the shell moves from about |X| 0.838 m
  to |X| 0.914 m. The current 330 mm branches continue into the shell, but
  the existing collars end at |X| 0.875 m and need a new seating profile.
- The measured handrails, running boards and smokebox door already contact
  the native shell at their joins. The wider shell changes those overlaps.
  Check seating and exposure during the local refit. The preview raises the
  sand dome as a placement reference.

## 4-8-8-4 Fat Fellow

ID 57 is selectable via the rearranger radio in the 3.2.x trial source. It
uses Simple Simon's two four-coupled simple engines and nominal 1.20 m
drivers, with Little Boy's four-wheel leading and trailing trucks. The
physical body recipe is required. Random spawning and powered tenders are
outside this arrangement's first pass.

The 6 December fit advances both driver banks, the body and the trailing
truck 0.28 m from 3.2.0.16. The front cylinders move another 0.40 m relative
to the drivers, using the existing Walschaerts motion retargeting. Their
native mesh face maps to car Z 11.250 m. The hinge is at Z 4.582 m. The
reshaped native boiler support follows the cylinders under the smokebox in
both split LODs. The front buffers, coupling and lead truck move 0.45 m
forward to retain clearance. The pilot footplate gains 0.52 m over stock.
The cab face remains midway between the trailing axles, and the 6.422 m
boiler stretch gives a 20.502 m inter-coupler length. The measured LOD0/LOD1
geometry for 3.2.0.17 left at least 0.12 m of longitudinal lead-wheel
clearance at 0°, ±3°, ±6° and ±8° yaw. The later 0.30 m setback of the
leading bogie reduces that margin. The resulting curve clearance awaits
gameplay checking. The cab-window move is still a study.

The shared wide shell applies to the split render and the body contact
meshes. Articulated presentation keeps the split render through the far-cull
threshold. The native boiler and mass profiles use 1.85 m diameter and
15.222 m length, giving about 34,780 L of modeled volume (29,368 L with the
same length and stock diameter). The extra diameter adds about 2,394 kg of
dry boiler steel in the existing mass formula. The native vessel also
accounts for the larger water and steam inventory at the same fill fraction.
This calculation does not establish sustained evaporation under load.

## Reproduce

Run the study with Blender 5.3 and the existing local B99 exports plus the
door and wheel OBJ inputs under `build/turbine-long-body/native`.

```powershell
blender --background --factory-startup --python-exit-code 1 --python Turbine/study_cab_boiler.py -- build/body-contact-3.0.5/contact-frames/native-player-cde406be59f040e6bc2f7162ea2f1b49 build/cab-boiler-study
```

The output contains an editable local Blender study and five matched or
orthographic previews. The source checkpoints contain the shared profile,
generator and measurements.

## 3.2.0.6 trial installed · 5 December 2026

Built commit `dc2f4d3d` on `3.2.x-indev` with Stage 3 and the turbine trial
flag. Both DLLs compiled with zero warnings and errors. The current Blender
source exported 28 mesh batches across all six owner/LOD pairs. The verified
ZIP and install receipt are in `build/release-3.2.0.6-fat-fellow-trial`.
Five installed files match the ZIP and `Settings.xml` was preserved.
The existing Desktop 3.2.0.5 trial ZIP matches the replaced files and is the
rollback source. Nothing was pushed or published.

James owns the gameplay check. On Fat Fellow, verify all axle groups,
boiler fill and pressure after conversion, curves, save/reload and the stock
return. On the Turbine, enable the drive and sound setting and reapply the
arrangement. The raised reservoirs and smokebox collars still need a fit pass.
