"""Author a below-board live-steam fit without altering the shipped trial."""

import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import collection, material, revolved
from build_front_saddle import verify_meshes
from build_steam_route import flange, rounded, sockets, tube

RIGHT_RUN = (
    (1.095, 1.930, 5.44), (1.095, 1.930, 8.68),
)
RIGHT_RADIUS = .165
LEFT_RUN = (
    (-1.095, 1.930, 5.44), (-1.095, 1.930, 8.68),
)
LEFT_RADIUS = .165


def blend_casting(casting, parts, smoothing):
    for part in parts:
        with bpy.context.temp_override(object=casting):
            union = casting.modifiers.new('Join full-bore casting', 'BOOLEAN')
            union.operation, union.object = 'UNION', part
            bpy.ops.object.modifier_apply(modifier=union.name)
        bpy.data.objects.remove(part, do_unlink=True)
    with bpy.context.temp_override(object=casting):
        blend = casting.modifiers.new('Blend manifold shoulders', 'REMESH')
        blend.mode, blend.voxel_size, blend.use_smooth_shade = 'VOXEL', .010, True
        bpy.ops.object.modifier_apply(modifier=blend.name)
        smooth = casting.modifiers.new('Round the junction', 'SMOOTH')
        smooth.factor, smooth.iterations = 1.0, smoothing
        bpy.ops.object.modifier_apply(modifier=smooth.name)


def make_forward_manifold(group, ports, steel):
    # Each full-bore collector extends back over both native inlet faces.
    branches = (
        ((1, 3), ((.752, 1.959, 4.343), (.752, 1.959, 4.55), (.735, 1.996, 4.82),
                  (.870, 2.015, 5.04), (1.070, 2.001, 5.30))),
        ((2, 4), ((.966, 1.922, 4.343), (.966, 1.922, 4.55), (.955, 1.950, 4.82),
                  (1.045, 1.843, 5.045), (1.105, 1.865, 5.30))),
    )

    # Blend the branch bodies into the start of the main pipe. This small
    # solid junction is cosmetic. The long run keeps its original tube walls.
    x, y, z = RIGHT_RUN[0]
    merge = revolved('Forward blended manifold junction', (x, y, z), 2,
                     [(-.320, .105), (-.260, .125), (-.200, .152),
                      (-.130, .164), (-.070, RIGHT_RADIUS), (.036, RIGHT_RADIUS)],
                     steel, group, sides=48)
    parts = []
    for numbers, path in branches:
        parts.append(tube(f'Inlet trunk {numbers[0]}', rounded(path, .16), .090, None, group, steel, sides=40))
        for number in numbers:
            face, _ = ports[f'Forward steam inlet {number}']
            # Bias the tubular socket toward the collector to clear the barrel.
            face.x += .023
            parts.append(revolved(f'Round turbine socket {number}', face, 1,
                                  [(-.012, .049), (.005, .057), (.037, .069), (.112, .073)],
                                  steel, group, sides=36))
    blend_casting(merge, parts, 18)


def make_live_routes(group, steel, joint):
    ports = sockets()
    make_forward_manifold(group, ports, steel)

    start, axis = ports['Reverse steam inlet']
    assert axis.dot(Vector((0, 1, 0))) > .999
    lx, ly, lz = LEFT_RUN[0]
    # A full-bore swept casting sits on a broad round saddle over the
    # original inlet. The native socket is enclosed inside the saddle.
    left = [(-.895, 1.890, start.z-.099), (-.91, 1.907, start.z+.126),
            (lx, ly, 5.195), (lx, ly, lz+.021)]
    manifold = tube('Reverse full-bore turbine manifold', rounded(left, .175), LEFT_RADIUS, None,
                    group, steel, sides=48)
    saddle = revolved('Reverse manifold turbine saddle', (start.x-.017, start.y, start.z), 1,
                      [(-.018, .111), (-.004, .122), (.025, .131), (.085, .144), (.145, .145)],
                      steel, group, sides=48)
    blend_casting(manifold, [saddle], 10)
    tube('Lagged reverse feed below deck', tuple(map(Vector, LEFT_RUN)), LEFT_RADIUS, .010,
         group, steel, sides=32)
    tube('Lagged forward feed below deck', rounded(RIGHT_RUN, .13), RIGHT_RADIUS, .010, group, steel, sides=32)
    for side, x, y, radius in (('Forward', *RIGHT_RUN[-1][:2], RIGHT_RADIUS), ('Reverse', lx, ly, LEFT_RADIUS)):
        for z in (5.43, 6.55, 7.61):
            flange(f'{side} lagging band at {z:.2f}', (x, y, z), 2, radius+.005, .012, .029, group, joint)
        flange(f'{side} lagging collar at the front takeoff', (x, y, 8.648), 2,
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
