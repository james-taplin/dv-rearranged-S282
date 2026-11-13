# Stirling 2-2-2 authoring checkpoint

Original meshes, created 13 November 2026. No extracted game geometry or textures
are included. `stirling_single.blend` is editable; `../Authoring/build_model.py`
reconstructs the kit in Blender 5.2. Exported JSON uses Unity metres: X across,
Y up, Z forward. Each fixed renderer has one native body material so Car
Changer's existing paint and explosion lifecycle covers every face. The role
names in JSON identify deliberate UV islands from the installed S282 body
atlas. The old `brass` role now uses native metal, without forcing a gold colour.
`native_uv_contract.json` records the measured source faces and exact bounds;
UVs stay within those islands instead of repeating the entire atlas. The
editable Blender file has the same UV layer but retains plain preview materials
because native textures are not included in this original mesh source.
The metal island comes from the actual native wheel tyre and stays neutral in
both base and DVRTNew textures. The inherited Franklin rod-face patch was
checked and rejected for this role because that livery paints it red.

- `stirling_bodywork.json`: solid top-third guards, curved caps and beads,
  rivets, interrupted running boards and sideframes with raised axlebox openings.
- `stirling_motion.json`: one right-hand 24-spoke driver, at axle-local origin;
  left side mirrors the existing drivetrain. The runtime owns quartering, crank,
  connecting rod, crosshead, piston rod, cylinder and guide motion/geometry.
- `dimensions.json`: measured source datums and the chosen first-pass proportions.

The initial decorative apertures remain removed. The 3.0.3 revision adds one
functional circular notch at the middle of each lower edge, following the native
oilcup's swept path. Its axle-centred radius is0.637m and the crown, outer trim
and fasteners remain. `../previews/stirling_oilcup_relief.png` shows that revision;
older solid-fender pictures retain their historical meaning.
The context carrying wheels now use the measured inward placements: rear Z3.10,
front Z10.20, both centre Y0.36 and native effective tread radius 0.355 m.

The native boiler shell ring at Z6.41022 has Y1.77341..3.445827, giving an axis
near Y2.6096185. Reducing its design radius to 0.65 m gives a crown at Y3.2596185.
The tread radius is 1.629744573 m about Y1.629873927, retaining the existing native
rail datum Y0.000129354 and aligning tread crown with boiler crown. The 28 mm
flange naturally rises beyond the tread. The guard cap clears that flange by
37 mm, before any unverified native suspension/game movement.

The current 222's shortened length is retained. The barrel reference starts at
the original rear transition Z2.68204 plus the existing 2 m rearward-map offset,
and ends at the fixed front transition Z8.88292. Driver Z5.526031733 is the
existing prototype's average of native second and third driver positions.

The first-checkpoint full-context PNGs/GIF in `build/stirling-single/previews`
are historical authoring studies. The new `stirling_solid_guard_detail.png`
shows the requested solid-fender correction. The boiler, cab and fittings are original
approximate context only, excluded from runtime exports. They are **not** native
donor-fit evidence. The runtime continues reshaping the existing donor body.
The 24-pose GIF uses exact 0.34 m crank throw, 2.65 m projected rod length and
90-degree left/right phase separation; it is an authoring study, not a capture
of the runtime component or DV gameplay.

Run `../Authoring/validate_model.py` for bounded topology and clearance evidence;
run Blender with `../Authoring/preview_motion.py` to reproduce the GIF. Native
body fitting, material/livery acceptance and game testing remain separate.
