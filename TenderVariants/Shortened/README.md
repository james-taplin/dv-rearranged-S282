# S282 Shortened Tender

The second standalone CCL tender uses one canonical variant,
`RearrangedS282_ShortenedTender`. Its pack requires `DVCustomCarLoader`
and uses the standard Car Spawner.

The stock body and contact meshes lose the marked 2.01 m band between
car Z -3.18 m and -1.17 m. The original rear section, steps, ladder,
lamp, buffer and coupling move forward together. The front coupling
stays at -0.005 m and the rear coupling moves to -6.413 m.

In 1.0.3, CCL mounts the stock rear buffer heads on the shortened rig and
relocates the hook plate. The handbrake keeps the stock front-pillar pose.
The low brake-release lever moves forward with the rear section. The axle
boxes and wheelsets use the stock tender's `bogie2` atlas.

One S282 spoked trailing wheelset sits at each end at Z -1.05 m and
-4.95 m, a 3.90 m wheelbase. The wheelsets have a 450 mm tread radius
and compact axleboxes and leaf springs. The stock 575 mm radius
interferes with the tender underframe, so the wheel profiles are
scaled radially with the native lateral dimensions retained.
CCL registers each axle through a single-axle native rail support.
The provisional empty mass is 22 t.

The tender keeps 30,000 L of usable water and starts with that amount.
Coal capacity and initial load are 5,000 kg, half the stock figure.
The stock hatch, water mesh and water fill receiver move forward with
the rear tank deck. The five stock coal meshes fit the shortened
bunker and follow the tender's coal level.
The coal receiver fits within the shortened bunker. The CCL S282
tender simulation retains the stock coupled resource broadcasts.

## Local build

Follow the [extended tender authoring steps](../Extended/README.md).
Run the shared extractor without a turbine mesh input.

```text
python TenderVariants/Extended/prepare.py <resources.assets> <output-dir> --shortened
```

Build that geometry with the same `ExtendedTenderBuild.Run` editor
entry point. The shortened vehicle uses independent CCL and generated
asset identities, so both variants can be built in the same authoring
project and installed together. The build uses the native S282 donor
meshes and resolves the installed materials through CCL.

In-game acceptance awaits James. Check spawning, the fixed wheelbase
through points, brake behavior, coupling and rear illumination, and
fill, draw and reload at 30,000 L water and 5,000 kg coal.

## Offline verification

Unity exported the native CCL pack and orthographic preview. The exported
bundle contains one axle per support, the documented coupling and receiver
positions, and the 30,000 L / 5,000 kg capacities and initial loads.
Cross-sections of the final LOD0 donor wheel and tender shell at 2 mm
lateral intervals show a minimum sampled static gap of 48.9 mm.
Regenerating the extended variant produced identical binary mesh inputs.
