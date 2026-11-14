# Stock-based mass formula — 3.0.3-indev, 14 November 2026

Dry mass = captured native stock dry mass + boiler steel delta + running
equipment delta + 700 kg per metre of body-length change. The stock S282 remains
exactly at its native dry mass (111,000 kg in the reference). No runtime mesh
inspection, readability requirement, cosmetic-name filter or geometry registry.

Running equipment uses these fixed rounded allowances:

| Component | Allowance |
| --- | ---: |
| Driving wheelset | 2,300 kg × (driver radius / 0.712 m)² |
| Coupling rods per driving axle | 200 kg |
| Carrying axle | 1,100 kg |
| Front/rear carrying truck frame, when present | 1,200 kg |
| Cylinder pair, main rods and guides per engine group | 6,500 kg |
| Longitudinal frame change | 700 kg/m |

The stock running-equipment subtotal is 21,100 kg. Only the difference from
that subtotal is added to stock dry mass; unchanged equipment is already in the
stock baseline. Actual configured native driver radius and effective wheel
arrangement (including removed trailing trucks) supply the inputs. The Erie's
host uses its two locomotive engine groups; the third is counted on its tender.

The coefficients are engineering allowances derived once from the existing
native measurements in NativeMassMetrics.json, not measured finished-machine
weights. Two native driver halves give approximately 2,300 kg; the stock pair
of coupling rods is about 688 kg across four axles, rounded to 200 kg/axle.
Front/rear carrying wheelsets measure about 737/1,409 kg, rounded to a common
1,100 kg allowance. The front support measures about 1,218 kg. Two cylinder
shell estimates (~4,658 kg at the existing 40 mm assumption), guides (~1,264 kg)
and main rods (~442 kg) motivate the rounded 6,500 kg engine allowance.
Two 2,813 kg frame plates over 8.15 m motivate 700 kg/m. Radius-squared scaling
holds wheel/axle width approximately constant; rods retain a fixed allowance.
These deliberate simplifications also cover authored replacement parts.

A powered tender replaces its own four 1,200 kg axle allowances and two 4,900 kg
bogie allowances with four drivers, one trailing axle/truck and one engine group.
Its actual configured engine radius is passed explicitly. Tender baseline and
restoration remain independent of the locomotive and body length. With small
drivers the replacement may be lighter than the heavy native bogies.

Boiler dry steel retains the existing analytic shell/tube calculation from
diameter and length. Water and steam are excluded from CarMass and are accounted
for by the native boiler/resources. The existing fixed *design* fill adjustment
remains in RatedMass only for cylinder calibration; changing current fill cannot
change dry mass or recalibrate cylinders. Stock native centre of mass and native
body/bogie mass distribution are retained. No new geometry-derived mass moment.

The existing bodyMass save selection is retained: on load the selected layout
is recalculated using this formula, rather than persisting an obsolete numeric
mesh estimate. No save identifier or body/capacity recipe changes.

Cruz initialization/reapply suppression, detailed exceptions, rollback handling,
23 repeated body transitions and signed rotation inspection are retained.
The mass blocker from mod_s282_bunny_ears is removed by removing all mesh weighing.
The separate cumulative roll reported in the last game test remains unresolved;
preserving native CoM is not a claim to have fixed that defect.

Validation receipts accompany the staged package. Offline fixtures cover formula
arithmetic, all 51 profiles, cosmetics, water separation, repeated application,
native mass routing, tender replacement and restoration; gameplay remains James's.
