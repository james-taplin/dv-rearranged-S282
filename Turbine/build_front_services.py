"""Fit visible air connections and the front ends of the below-board steam runs."""

import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import collection, material, revolved
from build_front_saddle import verify_meshes
from build_long_body import separate
from build_reservoir_mounts import fit_tank
from build_steam_route import flange, rounded, tube
from build_underboard_steam import LEFT_RADIUS, LEFT_RUN, RIGHT_RADIUS, RIGHT_RUN

# Native end faces measured in the B99 LMS LOD0 fixture.
PUMP_DISCHARGE = (.79555, 1.82897, 8.92875)
TANK_INLET = fit_tank(.795, 1.830, 8.9483)
TANK_DRAIN = fit_tank(.795, 1.830, 6.9353)


def make_front_services(steam, air, steel, joint, copper):
    for label, run, edge, header, radius, bend in (
        ('Forward', RIGHT_RUN, 1.286, 1.140, RIGHT_RADIUS, 8.96),
        ('Reverse', LEFT_RUN, -1.286, -1.080, LEFT_RADIUS, 8.96),
    ):
        end = Vector(run[-1])
        tangent = (end - Vector(run[-2])).normalized()
        side = 1 if edge > 0 else -1
        end_x = header + side*.190
        turn = [end, end + tangent * .085, (edge, end.y+.028, bend),
                (side*1.435, 2.575, 9.48), (end_x, 2.575, 9.48)]
        tube(f'{label} smokebox header branch', rounded(turn, .22), radius, .010,
             steam, steel, sides=32)
        revolved(f'{label} tapered connection at header', (0, 2.575, 9.48), 0,
                 [(header-side*.012, .076), (header+side*.006, .076), (end_x, .165),
                  (end_x+side*.014, .165), (end_x+side*.014, .154), (end_x, .154),
                  (header+side*.006, .063), (header-side*.012, .063)], joint, steam, bore=True)

    discharge = [PUMP_DISCHARGE, (.79555, 1.82897, 8.898), (.972, 1.940, 8.89),
                 (1.000, 2.155, 9.016), (1.000, 2.365, 9.016),
                 (*TANK_INLET[:2], 8.981), TANK_INLET]
    extension = tube('Right reservoir discharge extension', rounded(discharge, .040), .020,
                     .004, air, copper, sides=16)
    # The coarse split's native pipe ends 5 mm farther forward.
    flange('Native pump discharge sleeve', (.79555, 1.82897, 8.917), 2,
           .025, .006, .031, air, joint)
    points = [Vector((-v.co.y, v.co.z, v.co.x)) for v in extension.data.vertices]
    crossing = []
    for face in extension.data.polygons:
        _, slab = separate([points[i] for i in face.vertices], 1, 2.170)
        slab, _ = separate(slab, 1, 2.250)
        crossing.extend(slab)
    clearance = .008
    aperture = (min(p.x for p in crossing) - clearance, max(p.x for p in crossing) + clearance,
                min(p.z for p in crossing) - clearance, max(p.z for p in crossing) + clearance)
    extension['Board aperture (Xmin Xmax Zmin Zmax)'] = aperture
    print('Right reservoir air-line aperture:', tuple(round(x, 5) for x in aperture))
    drain = [TANK_DRAIN, (*TANK_DRAIN[:2], 6.90),
             (1.000, 2.350, 6.877), (1.000, 2.285, 6.877)]
    tube('Right reservoir drain and cock', rounded(drain, .021), .013,
         .003, air, copper, sides=16)
    flange('Right reservoir drain collar', (1.0, 2.301, 6.877), 1,
           .020, .008, .019, air, joint)

    # Keep the native cross-pipe and extend its outlet through the left gap.
    inlet = fit_tank(-.795, 1.830, 8.9483)
    tube('Left reservoir discharge extension', rounded(
        [(-.794, 1.83, 8.944), (-.851, 1.83, 8.969), (-.870, 1.948, 8.934),
         (-.870, 2.305, 8.99), (-.970, 2.416, 9.019), (*inlet[:2], 9.011), inlet],
        .065), .020, .004, air, copper, sides=16)
    flange('Native left crossover sleeve', (-.794, 1.83, 8.929), 2,
           .025, .006, .032, air, joint)
    drain = fit_tank(-.795, 1.830, 6.9353)
    tube('Left reservoir drain and cock', rounded(
        [drain, (*drain[:2], 6.90), (-1.000, 2.350, 6.877), (-1.000, 2.285, 6.877)],
        .021), .013, .003, air, copper, sides=16)
    flange('Left reservoir drain collar', (-1.0, 2.301, 6.877), 1, .020, .008, .019, air, joint)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    steam = collection('Front live-steam branches')
    air = collection('Raised reservoir air fittings')
    steel = material('Dark pipe steel', (.071, .091, .101), .56, .34)
    joint = material('Machined fittings', (.16, .172, .176), .58, .34)
    copper = material('Dark copper oil line', (.123, .094, .063), .64, .36)
    make_front_services(steam, air, steel, joint, copper)
    for group in (steam, air):
        verify_meshes(group)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models' / 's282_turbine_front_services.blend'), compress=True)


if __name__ == '__main__':
    main()
