# Stirling original mesh authoring

`build_model.py` authors the editable Blender model, the fixed bodywork JSON,
the driver JSON and previews. `StirlingCarChangerAuthoring.cs` imports those
original JSON meshes into a Unity 2019.4.40f1 asset bundle.

The isolated local Unity project is under
`build/stirling-single/authoring-project`. Its `Assets/Editor` contains a copy
of the authoring C# script. Its private `Assets/Plugins` references the installed
Car Changer 1.5.4 `CarChanger.Common.dll`, `DVLangHelper.Data.dll` and the locally
available Newtonsoft.Json 13 assembly. These dependencies are not source assets
and must not be committed or packaged with the mod. The project uses only built-in
animation, assetbundle, audio, imageconversion, jsonserialize and physics modules.

Run Unity in batch mode against that project with execute method
`StirlingCarChangerAuthoring.RunBatch`. Set these environment variables first:

- `STIRLING_MESH_KIT`: absolute path to `Stirling/models/stirling_bodywork.json`.
- `STIRLING_MOTION_KIT`: absolute path to `Stirling/models/stirling_motion.json`.
- `STIRLING_BODYWORK_OUTPUT`: absolute output directory, normally
  `build/stirling-fit/assets-oilcup-relief` for this exact-validated revision.

The output `stirling_bodywork` bundle contains the active fixed visual prefab at
`assets/stirling/stirling_bodywork.prefab`, the separately owned driver mesh at
`assets/stirling/stirling_driver_right.asset` and a texture-free placeholder
material. The runtime bundle location is `assets/Stirling/stirling_bodywork`
inside the staged mod. The runtime is enabled only with `B99_STIRLING_SINGLE`.

Fixed mesh coordinates are in car space. The right driver mesh is at its axle
pivot; Rearranged supplies its transform, phase and mirroring. Fixed mesh export
uses one material per renderer because native DV explosion material swaps affect
the first material. The driver also has one submesh: its authored role-specific
UVs all sample the same native S282 Body atlas. The new wheel renderer is
registered with the existing native running-gear explosion handler. The fixed prefab
contains no animator, collider, rigidbody or donor-hiding components.

The native fitting revision uses `UseDefaultMaterial.Body` and
`SwapMaterialOnExplosion.BodyExploded`. `StirlingBodywork.Attach` watches the
retained original S282 body renderer, uses its current shared material, and
reads the affecting native root explosion swap for its exploded material.
Paint callbacks and source-material changes refresh the native Car Changer
lease. Its explicitly bound wheel and motion renderers follow that same source
while healthy, and their existing native explosion recovery entries receive the
current paint material. The native handler remains their sole explosion owner;
the binding adds no second handler or global paint hook. Native `TrainCarPaint`
has serialized renderer sets, so copying a material at mesh creation alone does
not make newly created renderers follow repainting. No radio option or save
authority is added.

The measured UV regions are recorded in `Stirling/models/native_uv_contract.json`:
boiler skin for body paint, frame faces for underframe paint, and the measured
native wheel tyre strip for metal. The older Franklin patch at
`u=.775..785, v=.8374..8380` is a painted red rod face in the native DVRTNew atlas;
do not reuse its old "steel" label. Stirling metal instead uses
`u=.155..195, v=.917..919`, verified against mesh 4875 and actual base/new/damage
texture samples. Names such as `green` and `brass` are retained
modelling roles, not forced colours. In particular, decorative trim follows
native metal instead of a fixed gold palette. No native geometry, textures or
audio are inputs to the bundle. Private atlas evidence is under ignored
`build/stirling-fit/native-materials` and must not be packaged or committed.

The authoring run reopens the bundle and checks addresses, mesh inventory,
markers and visual-only ownership, recording source and bundle SHA256 values in
`authoring-validation.json`. `StirlingCarChangerAuthoring.ValidateExistingBatch`
uses the same environment variables to check an existing bundle without
rebuilding. It compares vertex attributes and per-material triangle indices
against the original JSON. Prefab mesh references supplement `LoadAllAssets<Mesh>`
because Unity does not enumerate non-addressable dependencies there.
These authoring checks do not execute the runtime Car Changer lease, the game's
startup or save/reload. The lease follows the inspected native 1.5.4 lifecycle
and the previous S060 implementation. Actual native fixture evidence for this
revision is recorded separately; earlier S060 validation is reference evidence,
not acceptance of this new model. James owns DV testing.

The 3.0.3 oilcup revision cuts an axle-centred circular relief of radius 0.637 m
through each fender panel and lower bead. The crown and outer trim are retained.
`validate_model.py` measures triangle interiors against the swept native cup and
full lid-opening envelope, including a phase-sampling allowance; it does not
substitute vertex-only bounds for clearance. The production contact generator
uses this same authored fender mesh. `oilcup-clearance.json` records the native
measurement provenance.
