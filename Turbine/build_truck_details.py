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


def detail(group, axles, radius, seat, outer, brake, paint, steel):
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
            for end in (-1, 1):
                leg = tuple(sorted((z+end*.125, z+end*.183)))
                block(name + f' pedestal ear {end:+}', across(outer-.062, outer+.021),
                      (radius-.094, seat+.080), leg, paint, group, .012)
                revolved(name + f' cover fastener {end:+}', (side*(outer+.021), radius+.015, z+end*.151), 0,
                         [(0, .021), (side*.010, .021), (side*.016, .016)], steel, group, sides=6)

            # Extend the existing hanging brake linkage out to its visible
            # clevis. The native tread-side contact envelope stays inboard.
            strut = [(radius-.108, z+brake-.009), (radius-.108, z+brake+.022),
                     (seat+.096, z+brake-.045), (seat+.096, z+brake-.081)]
            extrusion(name + ' brake pull link', strut, *across(.927, .969), steel, group, .005)
            revolved(name + ' brake clevis pin', (side*.966, radius-.092, z+brake+.005), 0,
                     [(0, .020), (side*.012, .020), (side*.017, .016)], paint, group, sides=8)

        for index, (front, rear) in enumerate(zip(axles, axles[1:]), 1):
            mid = (front+rear)*.5
            beam = [(seat+.013, rear+.127), (seat+.003, mid-.195), (seat+.036, mid-.056),
                    (seat+.036, mid+.056), (seat+.003, mid+.195), (seat+.013, front-.127),
                    (seat+.085, front-.127), (seat+.092, mid+.22), (seat+.134, mid+.055),
                    (seat+.134, mid-.055), (seat+.092, mid-.22), (seat+.085, rear+.127)]
            extrusion(f'{label} equalizer {index}', beam, *across(outer-.029, outer+.016), paint, group, .009)
            revolved(f'{label} equalizer pivot {index}', (side*(outer+.013), seat+.089, mid), 0,
                     [(0, .054), (side*.017, .054), (side*.023, .044)], steel, group, sides=16)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    paint = material('Painted cast steel', (.071, .087, .091), .44, .39)
    steel = material('Dark machined steel', (.122, .136, .148), .59, .40)
    front = collection(LEADING_GROUP)
    rear = collection(TRAILING_GROUP)
    detail(front, leading.AXLES, leading.RADIUS, .50, 1.122, .374, paint, steel)
    detail(rear, trailing.AXLES, trailing.RADIUS, .568, 1.143, .438, paint, steel)
    for group in (front, rear):
        verify_meshes(group)
    # Both groups use their own truck's pivot as origin.
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models/s282_turbine_truck_details.blend'), compress=True)


if __name__ == '__main__':
    main()
