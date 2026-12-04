"""Author and verify the above-board reservoir mounts for the S282 trial."""

import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import block, collection, material, mesh, revolved
from build_front_saddle import verify_meshes
from build_leading_truck import islands
from build_long_body import extension_spans, map_z, transform_faces

TANK_SCALE = .70
BARREL_X, BARREL_Y = 1.000, 2.4155
BARREL_RADIUS = .143
SEAT_Z = (7.30, 8.30)


def fit_tank(x, y, z):
    side = -1 if x < 0 else 1
    fitted_x = BARREL_X + (abs(x) - .795) * TANK_SCALE
    fitted_y = 2.260 + (y - 1.612) * TANK_SCALE
    # A quarter turn about the fixed barrel axis points the native brackets inward.
    return (side * (BARREL_X - (fitted_y - BARREL_Y)), BARREL_Y + (fitted_x - BARREL_X), z)


def mount(group, finish, straps, side=1):
    for z in SEAT_Z:
        name = f'{"Left" if side < 0 else "Right"} reservoir at {z:.2f} m'
        # The transverse saddle follows the cylindrical barrel. Two short
        # feet under it land on the crown of the native running board.
        seat = [(BARREL_X - .118, 2.245), (BARREL_X + .118, 2.245)]
        seat += [(BARREL_X + x, BARREL_Y - math.sqrt(BARREL_RADIUS**2 - x*x))
                 for x in (.118, .100, .075, .050, .025, 0, -.025, -.050, -.075, -.100, -.118)]
        n = len(seat)
        sides = [(i, (i+1)%n, (i+1)%n+n, i+n) for i in range(n)]
        saddle = mesh(name + ' saddle', [(side*x, y, end) for end in (z-.048, z+.048) for x,y in seat],
                      [tuple(range(n)), tuple(range(n, 2*n)), *sides], finish, group)
        bevel = saddle.modifiers.new('Rounded casting edges', 'BEVEL')
        bevel.width, bevel.segments = .004, 3
        for offset in (-1, 1):
            x = side * (BARREL_X + offset * .092)
            block(f'{name} foot {offset:+}', (x-.022, x+.022), (2.220, 2.246),
                  (z-.060, z+.060), finish, group, .004)
        revolved(name + ' retaining band', (side*BARREL_X, BARREL_Y, 0), 2,
                 [(z-.017, .143), (z-.017, .149), (z+.017, .149), (z+.017, .143)],
                 straps, group, sides=48, bore=True)


def verify_fit(exports, group, side):
    spans = extension_spans()
    for lod in (0, 1):
        data = {part['part']: part for part in json.loads((exports / f'lms-lod{lod}.json').read_text(encoding='utf-8-sig'))}

        def native(name):
            part = data[name]
            ids = part['triangles']
            return part['carVertices'], list(zip(ids[::3], ids[1::3], ids[2::3]))

        def stretched(name):
            verts, faces = [], []
            for polygon in transform_faces(*native(name), spans, lambda x, y, z: Vector((x, y, map_z(z, spans)))):
                start = len(verts)
                verts.extend(polygon)
                faces.append(tuple(range(start, len(verts))))
            return BVHTree.FromPolygons(verts, faces)

        suffix = 'l' if side < 0 else 'r'
        verts, faces = native('s282a_air_tank_' + suffix)
        fitted = [fit_tank(*p) for p in verts]
        assert max(abs(fitted[i][0]) for face in faces for i in face) < 1.173
        tank = BVHTree.FromPolygons(fitted, faces)
        shell, deck, rail = [stretched(name) for name in ('s282a_body', 's282a_running_boards', 's282a_handrail_' + suffix)]
        brackets = 0
        for points, polys, lo, hi in islands(verts, faces):
            part = BVHTree.FromPolygons([fit_tank(*p) for p in points], polys)
            if lo[1] >= 1.998 and hi[1] > 2.18:
                assert part.overlap(shell), f'Inward bracket misses the boiler at LOD{lod}'
                brackets += 1
            else:
                assert not part.overlap(shell), f'Barrel touches boiler at LOD{lod}'
        assert brackets == 2
        assert not any(tank.overlap(tree) for tree in (deck, rail)), f'Tank interference at LOD{lod}'
        for part in group.objects:
            if not part.name.startswith('Left' if side < 0 else 'Right'):
                continue
            evaluated = part.evaluated_get(bpy.context.evaluated_depsgraph_get())
            points = [evaluated.matrix_world @ v.co for v in evaluated.data.vertices]
            hardware = BVHTree.FromPolygons([(-v.y, v.z, v.x) for v in points],
                                           [tuple(face.vertices) for face in evaluated.data.polygons])
            assert not (hardware.overlap(shell) or hardware.overlap(rail)), (lod, part.name)
            if 'foot' in part.name:
                assert hardware.overlap(deck), (lod, part.name, 'foot not seated')
        print(f'LOD{lod} stand-offs seat into the boiler. Barrel clears boiler, deck and handrail. All four feet seat on deck.')


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    group = collection('Above-board reservoir mounts')
    finish = material('S282 frame preview', (.058, .075, .083), .48, .38)
    straps = material('Dark machined steel', (.124, .139, .181), .6, .36)
    mount(group, finish, straps)
    mount(group, finish, straps, -1)
    verify_meshes(group)
    if '--fit' in sys.argv:
        for side in (-1, 1):
            verify_fit(Path(sys.argv[sys.argv.index('--fit') + 1]).resolve(), group, side)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models' / 's282_turbine_reservoir_mounts.blend'), compress=True)


if __name__ == '__main__':
    main()
