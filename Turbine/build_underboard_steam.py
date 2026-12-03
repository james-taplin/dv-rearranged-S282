"""Author a below-board live-steam fit without altering the shipped trial."""

import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import block, collection, material, revolved
from build_front_saddle import verify_meshes
from build_steam_route import flange, rounded, sockets, tube

RIGHT_RUN = (
    (.930, 1.992, 4.97), (1.025, 1.990, 5.19), (1.025, 1.990, 8.48),
)
RIGHT_RADIUS = .100
LEFT_RUN = (
    (-1.145, 1.805, 5.34), (-1.145, 1.805, 8.48),
)
LEFT_RADIUS = .100


def make_live_routes(group, steel, joint):
    ports = sockets()
    # Split the right hand delivery at the drive end. The two short
    # galleries sit over the two pairs of turbine inlet faces.
    for x, numbers in ((.690, (1, 3)), (.880, (2, 4))):
        entries = [ports[f'Forward steam inlet {number}'] for number in numbers]
        for number, (start, axis) in zip(numbers, entries):
            assert axis.dot(Vector((0, 1, 0))) > .999
            end = start + axis * (1.973 - start.y)
            tube(f'Forward inlet {number} vertical branch', (start, end), .029, .006, group, steel)
            flange(f'Forward inlet {number} union', start, 1, .036, .014, .017, group, joint)
        block(f'Forward turbine inlet gallery {x:.3f}', (x-.049, x+.049), (1.956, 2.029),
              (entries[0][0].z-.048, 4.87), steel, group, .012)
        tube(f'Forward gallery transfer {x:.3f}', rounded(
            [(x, 1.992, 4.855), (x, 1.992, 4.925), RIGHT_RUN[0]], .033),
            .029, .006, group, steel)

    start, axis = ports['Reverse steam inlet']
    assert axis.dot(Vector((0, 1, 0))) > .999
    lx, ly, lz = LEFT_RUN[0]
    left = [start, (start.x, 1.976, start.z), (-.99, 1.970, 4.82),
            (lx, ly, 5.11), (lx, ly, lz-.085)]
    tube('Reverse turbine inlet neck', rounded(left, .12), .046, .008, group, steel)
    revolved('Reverse feed diffuser', (lx, ly, lz), 2,
             [(-.093, .048), (-.081, .048), (-.005, .101), (.010, .101),
              (.010, .090), (-.005, .090), (-.081, .038), (-.093, .038)],
             joint, group, sides=32, bore=True)
    tube('Lagged reverse feed below deck', tuple(map(Vector, LEFT_RUN)), LEFT_RADIUS, .010,
         group, steel, sides=32)
    flange('Reverse inlet union', start, 1, .053, .018, .021, group, joint)
    tube('Lagged forward feed below deck', rounded(RIGHT_RUN, .13), RIGHT_RADIUS, .010, group, steel, sides=32)
    for side, x, y, radius in (('Forward', 1.025, 1.990, RIGHT_RADIUS), ('Reverse', lx, ly, LEFT_RADIUS)):
        for z in (5.43, 6.55, 7.61):
            flange(f'{side} lagging band at {z:.2f}', (x, y, z), 2, radius+.005, .012, .029, group, joint)
        flange(f'{side} lagging collar at the front takeoff', (x, y, 8.448), 2,
               radius+.008, .014, .059, group, joint)
    assert max(v.co.z for obj in group.objects for v in obj.data.vertices) < 2.12


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    group = collection('Below-board live steam fit')
    steel = material('Dark pipe steel', (.071, .091, .101), .56, .34)
    joint = material('Machined fittings', (.16, .172, .176), .58, .34)
    make_live_routes(group, steel, joint)
    verify_meshes(group)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models' / 's282_turbine_underboard_steam.blend'), compress=True)


if __name__ == '__main__':
    main()
