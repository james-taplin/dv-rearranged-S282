# S282 6-8-6 turbine conversion

The 3.2 development conversion uses the S282 as the donor and the PRR S2 as the machinery reference. Aim for the visible detail of a high-quality model locomotive. Use closed casings, clear shapes and visible assembly details, with simplified interiors. The leading and trailing trucks each have three unpowered axles. The central gearbox represents drive to the middle two axles, with side rods coupling all four drivers.

## Make

| Item | Assembly | Parts and fit checks | Status |
| --- | --- | --- | --- |
| 1 | Turbine drive | Central reduction gearbox, middle-axle drive housings, larger right-hand forward turbine, smaller left-hand reverse turbine, mounting cradle, crossmembers, feet, covers and connection flanges. Establish the axle centres and steam port faces. | First fit model authored |
| 2 | Leading truck | Three-axle frame, bolster, axleboxes, springing and brake gear. Start the fit at about 750 mm tread diameter. Check donor wheels before authoring replacements. | Planned |
| 3 | Trailing truck | Deeper three-axle frame, bolster, axleboxes, springing and brake gear. Start the fit at about 880 mm tread diameter. Check firebox and cab clearance through swing and travel. | Planned |
| 4 | Steam feeds and exhaust | Smokebox valve header, four forward feeds, one reverse feed, the larger exhaust ducting, collector, elbows, flanges and supports. Assess the four-outlet stack insert against the S282 smokebox. | Planned |
| 5 | Front frame and saddle | Rebuilt cylinder bay with a smokebox saddle and crossmember, and defined support above the leading truck. | Planned |
| 6 | Long body sections | Frame and boiler barrel inserts, seams, boards and brackets, rear frame and cab-floor transition. Shape the lower firebox and ashpan to the trailing truck envelope. | Planned |
| 7 | Auxiliary fittings | Gearbox oil service points and external lines, plus any relocated compressor, reservoir and lubricator brackets, pipes and associated control fittings. | Planned |

## Adapt

| Item | Donor assembly | Changes and fit checks | Status |
| --- | --- | --- | --- |
| 8 | Drivers and rods | Start with four S282 driver pairs. Match coupling rods and crankpin hardware to final centres. Retire the piston rods, crossheads and valve motion on this arrangement. | Planned |
| 9 | Cab, smokebox front and pilot | Retain the S282 identity. Fit the body joins, steps, lights and service fittings to the extended shell and verify the coupling and hose geometry. | Planned |
| 10 | Contacts and LODs | Make simplified player and item contacts for changed boards, steps and cab access. Match near and far meshes and verify paint, reflections and explosion recovery. | Planned |

## Fit order

Start with the turbine drive. Fit both trucks and the main exhaust on the same car-space datum before locking the body length. Fit the smaller pipes and auxiliary details after checking truck swing and the full rod sweep. The existing body recipe, per-car ownership and restoration paths are the integration route. Preserve the legacy arrangement IDs, including Easy Rider at 53. James owns Derail Valley testing.

## Item 1 checkpoint · 2 December 2026

[Editable Blender model](models/s282_turbine_drive.blend) · [Authoring source](build_drive.py)

- The assembly origin is midway between stock drivers 2 and 3 at car Z 5.52605 m. The axle centrelines are 1.5531 m apart at Y 0.7121 m. Blender axes are forward, left and up. The four wireframe axle datums are in their own reference collection.
- The model carries the two different turbine casings on a single high-speed shaft line through the gearbox. It has a pair of final-drive housings with open axle passages, bolted covers, three mounting feet on crossmembers, a sump, five inlet sockets and two exhaust sockets. Socket faces and directions are on the mesh objects in S282 car coordinates. The casing proportions, mounting dimensions and socket poses are fit choices for this conversion.
- Blender checked 50 closed mesh objects, 12,572 evaluated triangles, seven socket faces and the nominal board limits. The closest mesh surface to the middle axle lines within the inboard region was 0.125 m against a provisional 0.106 m axle envelope. This measures the standalone mesh at the stock datums. The assembled donor wheel and rod sweep, native frame opening, appliance clearance, final paint and LODs are open fit tasks.
- The gearbox sits in the volume of the current boxed S282 frame. Fit its mountings and the local frame opening together before integrating it. Use the stored socket faces to begin the pipe layout. Final placement follows the measured driver bank and fit of both trucks.

Rebuild in Blender 5.3 with `blender --background --factory-startup --python-exit-code 1 --python Turbine/build_drive.py`. Add `-- --preview` for the two inspection renders in `build/turbine-drive`.

## References

- [Westinghouse Engineer, March 1945, propulsion layout and photos](https://www.worldradiohistory.com/Archive-Company-Publications/Westinghouse-Engineer/40s/Westinghouse-Engineer-1945-03.pdf#page=7)
- [PRR Form 109-J, wheel arrangement and dimensions](https://jbritton.pennsyrr.com/downloads/Form%20109%20-%20Classification%20and%20Description%20of%20Locomotives%20and%20Tenders/form_109j.pdf#page=17)
- [Measured S282 wheel and cab datums](../HANDOVER_LENGTHS.md)
- [Stirling authoring and mesh ownership precedent](../Stirling/Authoring/README.md)
