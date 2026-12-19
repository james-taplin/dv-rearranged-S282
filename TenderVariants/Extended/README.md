# S282 Extended Tender

This is the first independently spawnable S282 tender variant. The CCL pack
and its single canonical variant use the stable ID
`RearrangedS282_ExtendedTender`. The pack requires `DVCustomCarLoader` and
uses the standard Car Spawner.

The marked red region corresponds to 1.23 m in the stock orthographic view.
The deck strip between the coal bunker and the water hatch is stretched.
The stock hatch and its opening move together with the aft deck. The rear
sheet, ladder, steps, buffer stems and lamp move with the back of the tank. CCL's
S282B rear buffer and coupler hardware follows the relocated rig. The front
coupler anchor remains approximately Z -0.005 m and the rear moves from
Z -8.423 m to Z -9.653 m. Both bogies use the S2 Turbine's trailing truck
frame and 880 mm spoked wheelsets at 1.30 m spacing. Their pivots are at
Z -1.76 and -7.44 m.

The 1.0.3 export uses the stock handbrake and brake-release positions.
The truck and spoked wheelset UVs use the stock tender's `bogie2` atlas,
which CCL resolves against the installed game materials.

Water capacity is 36,000 L, an increase of 6,000 L over the stock 30,000 L.
This uses an estimated 4.88 m² net water section over the 1.23 m addition,
allowing for the structure and headspace. The CCL S282 tender simulation
keeps the 10,000 kg coal capacity and uses the stock coupled resource
broadcasts. The wizard's native rolling gear still supplies the rail
followers and axle rotation through CCL's custom bogie setup.

Both 1.0.5 variants reuse the stock hinged water hatch, five coal load
meshes and water mesh. The Short coal meshes fit the shortened bunker,
and the Long water mesh spans the extended tank. The stock indicator
types read the tender's own resource levels.

In 1.0.7 both tenders use the two stock shovel triggers at the cab-facing
coal opening. The physical trigger uses layer 12 and its coincident child
uses layer 22 for desktop aiming. Both belong to the same item-use target.
The body cuts are behind that opening.

In 1.0.8 the collision box of both tenders carries CCL's `ServiceCollider`.
Service stations cannot detect the tender without it. Run
`check_service.py <long ccl_bundle> <short ccl_bundle>` on every export.

## Local authoring and export

1. Use an isolated Unity 2019.4.40f1 project with CCL Car Creator 3.1.9, the
   built-in renderer and linear color space.
2. Run `prepare.py` with an installed Derail Valley `resources.assets`, the
   S2 Turbine `trial.mesh` from the normal Stage 3 mod, and an output directory
   outside the Unity project's Assets folder. Python needs UnityPy and NumPy.
3. Put `ExtendedTenderBuild.cs` under the project's `Assets/Editor` folder.
   Set `S282_TENDER_INPUT` to the directory from step 2 and
   `S282_TENDER_OUTPUT` to a fresh export directory. Run Unity in batch mode with
   `-executeMethod ExtendedTenderBuild.Run`. With graphics enabled it also
   writes `side.png`.
4. The CCL mod folder needs the exported `Info.json` and `ccl_bundle`.
   Extracted native textures are local preview inputs. The bundle requests
   the installed materials by name through CCL. The manifest lists CCL in
   `LoadAfter` so UMM can leave the data folder in place without CCL.

Derail Valley acceptance is James's. Check separate spawning, coupling and
brake behavior with the intended S282, six-axle rotation through points and
curves, the rear light, and filling, drawing and saving water at 36,000 L.

## Offline verification

Run `check_shovel.py <resources.assets> <long ccl_bundle> <short ccl_bundle>`
to compare both exported shovel triggers with the stock tender.

Unity exported the CCL bundle. A separate read of the exported bundle
confirmed the single variant, six axles, 36,000 L maximum and initial water,
the S282 water and coal broadcast tags, and the rear lamp control port.
The side render includes the relocated stock buffer pads and chain for
placement reference. The CCL importer creates those live parts from the
S282B rig at spawn.
