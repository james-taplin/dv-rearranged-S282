"""Fit visible air connections and the front ends of the below-board steam runs."""

import math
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
HEADER_Y, HEADER_Z = 2.575, 9.48


def smokebox_riser(end, side):
    # Both bends are inboard of, or on, the below-board run's centreline.
    # The first turns from forward to vertical, the second from vertical
    # to transverse. The straight riser crosses the existing board gap.
    bend = .190
    angles = [math.pi * i / 24 for i in range(13)]
    lift = [(end[0], end[1] + bend * (1 - math.cos(a)), HEADER_Z - bend + bend * math.sin(a))
            for a in angles]
    inlet = [(end[0] - side * bend * (1 - math.cos(a)), HEADER_Y - bend + bend * math.sin(a), HEADER_Z)
             for a in angles]
    return [end, *lift, *inlet, (side * .760, HEADER_Y, HEADER_Z)]


def make_front_services(steam, air, steel, joint, copper):
    for label, run, side, radius in (
        ('Forward', RIGHT_RUN, 1, RIGHT_RADIUS),
        ('Reverse', LEFT_RUN, -1, LEFT_RADIUS),
    ):
        # Continue at full bore through the curved smokebox skin. The
        # original narrow cross header sits inside the visible pipe ends.
        path = [Vector(point) for point in smokebox_riser(run[-1], side)]
        tube(f'{label} smokebox header branch', path, radius, .010, steam, steel, sides=32)
        # Span the wider shell's curved entry, about X .896–.914 m.
        revolved(f'{label} full-bore smokebox collar', (0, HEADER_Y, HEADER_Z), 0,
                 [(side*x, r) for x, r in ((.865, radius+.014), (.922, radius+.014),
                  (.935, radius+.006), (.935, radius-.003), (.865, radius-.003))],
                 joint, steam, bore=True)

    # Rise inboard of the straight live-steam run, then cross above it.
    discharge = [PUMP_DISCHARGE, (.79555, 1.82897, 8.898), (.870, 1.940, 8.89),
                 (.870, 2.140, 9.016), (.925, 2.325, 9.016), (1.000, 2.365, 9.016),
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
