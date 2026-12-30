# Collab brief for Codex: the gear-light bulb floats away from its housing

Written 24 November 2026 for the `rosy-seal` bridge conversation. Repo: `B:\GitHub repo\rearranged-s282-multiplayer`, branch `3.X.X-dev`.
Rearranged S282 is a Derail Valley UMM mod that converts the stock S282 2-8-2 into many wheel arrangements and
re-lengths the body. James does all in-game testing. **Do not edit, build, commit, stash, switch branches or
launch the game; other sessions are working in this folder.** Read-only analysis and offline scripts only, with
results written outside the repo (or as a note James asks for).

## The problem (from James's screenshots)

On the **2-8-8-8-2 Erie Triplex** (id 43) the small bulb (a lamp with a shiny glass dome, circled red) sits on the
frame near the driver tyres, well away from where it belongs. James marked where he thinks it should be with
yellow Xs: on the cab's front face, in the little dark housing at the cab front / firebox end. Earlier
screenshots on the 4-14-4 (id 39) and the Super Single (id 36) show the same bulb floating: on the 4-14-4 it sits
about 3.5 m from its housing, on the Super Single at the tender's front corner.

James's requirement: **the bulb returns to the native cab-front position and stays there even while the loco
scales / is re-lengthened.** His hypothesis: the bulb does not scale with the loco. That is a hypothesis, not
verified.

## What is established in the code (read-only, already committed in the notes)

- The bulb is the native object `[cab lights] - gearlights` on the car root. The only code that moves it is
  `RearrangedS282/BodyLengthCab.cs`, `Scan()` line 77, through `Move(...)`. It is moved along car z by the full
  cab shift, `RearShift = -Delta` (`BodyLengthLayout.cs`), whenever Delta is not 0. `BodyLengthCab.Set` returns
  early and never creates the owner when the shift is 0, so only Delta-0 layouts (stock 2-8-2 id 10, 4-0-4 id 33)
  leave it alone.
- The housing is not a separate object. It is geometry in the body mesh, which `BodyLengthMesh.Resize`
  (`BodyLengthMesh.cs` lines 20-45) re-shapes island by island:
  - an island matching `FixedChassis` (line 82; low, near the frame) shifts by 0;
  - an island with z-size under 0.25 m shifts by `layout.MapZ(centre) - centre`;
  - others are stretched by `layout.StretchMaps` and then translated by `RearShift`.
  If the housing island lands in a branch that does not move it by exactly the bulb's shift, the bulb ends up off
  by up to |Delta| metres. Which branch the housing island lands in is **unknown**.
- Deltas (`BodyPhysicsProfile.cs`, metres): Erie id 43 is 2.0 (cab front z = 0.9558 - 2.0 = -1.044), 4-14-4 id 39
  is 3.77, Super Single id 36 is -2.0. Boiler stretch uses z 5.65..8.55 (`BoilerStretch`); the cab area is
  behind that, so `MapZ(z) - z` equals `-Delta` there.
- The Stirling kit (id 36) hides or replaces the native frame parts (`StirlingPresentation.cs` ~line 89, the
  `Replaced(...)` list), so the Super Single may have no native housing at all. Check it separately.
- A body-length change can also arrive through other code that moves the cab fittings (`BodyLengthNativePlacement`,
  `BodyLengthPresentation`); only `BodyLengthCab.cs:77` names the bulb.

## What is NOT known and needs real data

The repo has no native coordinates for the bulb or its housing. James wants the **native Mikado** (stock 2-8-2)
meshes checked, not guessed. Please find, from the game's own data:

1. The native local position, rotation and scale of `[cab lights] - gearlights` in the S282 car prefab (car root
   frame, z positive forward), and what it is made of (mesh, light component, children).
2. Where the housing sits in the native body mesh: its vertex bounds in car coordinates (x, y, z), which mesh and
   LOD it belongs to (`s282a_body`, `body_LOD*`, collider meshes), and its triangle island's bounds. Compare the
   housing centre with the bulb's native position: they should coincide.
3. Whether the housing island, with its bounds, satisfies `FixedChassis` (`BodyLengthMesh.cs:82-87`), the
   `size.z < .25` rule, or neither. This decides which shift the housing receives for each Delta.
4. Whether the bulb or the housing is scaled or shifted by anything else (the Pacific/Hudson mapping, the
   Prairie spacing, driver scaling, the Stirling kit).
5. The correct target: the bulb's offset that keeps it in its housing for every arrangement. If the housing
   island moves by `s(Delta)` and the bulb by `-Delta`, the correction is `s(Delta) + Delta`. Tabulate it for every
   id with a non-zero Delta (`BodyPhysicsProfile.deltas`, ids 0..50).

## Where the native data can come from

The repo's offline fixtures read the game's own files with UnityPy:
`evidence/connecting-rod-tests/extract_native.py` and `evidence/pacific-hudson-valve-gear/Inspect.NativeAnimation.py`
load `B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\resources.assets`. The native exported
meshes also exist as OBJs under `build/**/assets` (for example `s282_wheels_driving_*.obj` in the 3.0.7.4 install
backup). Keep any extracted native geometry under ignored `build/`; never package it. Existing body measurements:
`evidence/body-length-tests` (`NativeDimensions.cs`, `InspectNative.cs`) and `Validate.BodyLength.ps1`.

## What James wants back

- The numbers above (native bulb position and housing bounds), with the file and object they came from.
- A per-Delta table of the offset between the bulb and its housing for every affected arrangement.
- A recommendation: move the bulb with the island it sits in (add its own shift rule beside `BodyLengthCab`
  line 77), or move the island with the bulb (a `BodyLengthMesh` rule), or restore a fixed native cab-front position.
  Prefer the smallest, native-first change that needs no new workaround.
- Anything that makes my reading wrong, especially the Super Single case.

Nothing here has been fixed or changed. The notes live in `CURRENT_HANDOVER.md` under "Gear-light bulb
(OUTSTANDING)", committed as ae82ee90.
