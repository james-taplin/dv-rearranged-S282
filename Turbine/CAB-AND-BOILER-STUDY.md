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

The mock-up uses **75 mm of radial growth** on the main boiler and smokebox.
The radius blends back to native through car Z 2.680–0.950 m to keep the
firebox/cab seam seated. The existing 2.40 m longitudinal stretch supplies the
body length. The mock-up measures exterior geometry only.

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

The concept combines Simple Simon's two four-coupled engines and nominal
1.20 m drivers with Little Boy's two two-axle carrying trucks and 1.20 m
engine setback. Both concepts use the same trial cab aperture and profile.
Fat Fellow retains a conventional stack and omits the turbine fittings.
The carrying wheels, frame rails and rods are layout envelopes.

The sketch puts the hinge at car Z 2.752 m and the cab face midway between
the trailing axles. That gives a provisional 6.222 m extension and 19.782 m
inter-coupler length. The conservative ±6° leading-truck bound reaches
10 mm past the front cylinder face. A swept mesh fit is needed to establish
clearance before the wheel and cab positions are fixed.

## Reproduce

Run the study with Blender 5.3 and the existing local B99 exports plus the
door and wheel OBJ inputs under `build/turbine-long-body/native`.

```powershell
blender --background --factory-startup --python-exit-code 1 --python Turbine/study_cab_boiler.py -- build/body-contact-3.0.5/contact-frames/native-player-cde406be59f040e6bc2f7162ea2f1b49 build/cab-boiler-study
```

The output contains an editable local Blender study and five matched or
orthographic previews. The source checkpoint contains the generator and
measurements. Runtime integration, packaging, installation and gameplay
testing are pending.
