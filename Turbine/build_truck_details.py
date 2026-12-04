"""Dress the two turbine truck sideframes without replacing their native wheels."""

import math
import sys
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import block, collection, extrusion, material, revolved
from build_front_saddle import verify_meshes
import build_leading_truck as leading
import build_trailing_truck as trailing

LEADING_GROUP = 'Leading truck outside details'
TRAILING_GROUP = 'Trailing truck outside details'


def detail(group, axles, radius, seat, outer, flange_radius, wheel_outer, paint, steel):
    for side, label in ((-1, 'Left'), (1, 'Right')):
        def across(low, high):
            return sorted((side*low, side*high))

        for index, z in enumerate(axles, 1):
            name = f'{label} journal {index}'
            # An open-bottom cast yoke keeps the axle end and the wheel's
            # rotating centre visible. Its ears overlap the original frame.
            angles = [math.radians(-38 + step*256/20) for step in range(21)]
            yz = lambda r, a: (radius+r*math.sin(a), z+r*math.cos(a))
            outline = [yz(.178, a) for a in angles] + [yz(.122, a) for a in reversed(angles)]
            extrusion(name + ' bearing surround', outline, *across(outer-.065, outer+.012), paint, group, .008)
            # Close the axial gap between the shaft end and the side-frame
            # surround. The inboard bore slips over the retained journal.
            revolved(name + ' capped journal housing', (0, radius, z), 0,
                     [(side*x, r) for x, r in ((.922, .094), (.941, .111), (outer-.060, .138),
                       (outer+.017, .138), (outer+.029, .122), (outer+.029, .025),
                       (outer-.020, .025), (outer-.020, .089), (.922, .089))],
                     steel, group, sides=32, bore=True)
            for end in (-1, 1):
                leg = tuple(sorted((z+end*.125, z+end*.183)))
                block(name + f' pedestal ear {end:+}', across(outer-.062, outer+.021),
                      (radius-.094, seat+.080), leg, paint, group, .012)
                revolved(name + f' cover fastener {end:+}', (side*(outer+.014), radius+.015, z+end*.151), 0,
                         [(0, .021), (side*.010, .021), (side*.016, .016)], steel, group, sides=6)

            # Hanger sweeps forward from a full-depth seat in the side frame,
            # including on the end axle. The shoe follows the flange envelope.
            shoe_inner = flange_radius + .014
            shoe_outer = shoe_inner + .066
            sign_z = -1 if index == 1 else 1
            def brake_z(distance):
                return z + sign_z*distance

            pin, pin_y = shoe_outer - .014, radius-.070
            strut = [(pin_y-.043, pin-.036), (pin_y-.036, pin+.048),
                     (radius+.095, pin+.044), (seat+.151, .125),
                     (seat+.143, .034), (radius+.100, pin-.046)]
            extrusion(name + ' forged brake hanger', [(y, brake_z(p)) for y, p in strut],
                      *across(wheel_outer+.023, outer-.022),
                      paint, group, .011)
            shoe_angles = [math.radians(a) for a in range(-28, 25, 4)]
            shoe = [(radius+r*math.sin(a), brake_z(r*math.cos(a)))
                    for r, angles in ((shoe_outer, shoe_angles), (shoe_inner, reversed(shoe_angles))) for a in angles]
            extrusion(name + ' curved brake shoe and backing', shoe, *across(.679, wheel_outer+.112),
                      steel, group, .006)
            revolved(name + ' transverse brake clevis pin', (side*(wheel_outer+.075), pin_y, brake_z(pin)), 0,
                     [(0, .037), (side*(outer-wheel_outer-.104), .037),
                      (side*(outer-wheel_outer-.092), .028)], steel, group, sides=12)

        for index, (front, rear) in enumerate(zip(axles, axles[1:]), 1):
            mid = (front+rear)*.5
            beam = [(seat+.013, rear+.127), (seat+.003, mid-.195), (seat+.036, mid-.056),
                    (seat+.036, mid+.056), (seat+.003, mid+.195), (seat+.013, front-.127),
                    (seat+.085, front-.127), (seat+.092, mid+.22), (seat+.134, mid+.055),
                    (seat+.134, mid-.055), (seat+.092, mid-.22), (seat+.085, rear+.127)]
            extrusion(f'{label} equalizer {index}', beam, *across(outer-.029, outer+.016), paint, group, .009)
            revolved(f'{label} equalizer pivot {index}', (side*(outer-.012), seat+.089, mid), 0,
                     [(0, .054), (side*.042, .054), (side*.048, .044)], steel, group, sides=16)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    paint = material('Painted cast steel', (.071, .087, .091), .44, .39)
    steel = material('Dark machined steel', (.122, .136, .148), .59, .40)
    front = collection(LEADING_GROUP)
    rear = collection(TRAILING_GROUP)
    detail(front, leading.AXLES, leading.RADIUS, .50, 1.122, .409, .807, paint, steel)
    detail(rear, trailing.AXLES, trailing.RADIUS, .568, 1.143, .475, .830, paint, steel)
    for group in (front, rear):
        verify_meshes(group)
    # Both groups use their own truck's pivot as origin.
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models/s282_turbine_truck_details.blend'), compress=True)


if __name__ == '__main__':
    main()
