"""Fit the S282 turbine oil service hardware around the stock air appliances."""

import json
import sys
from pathlib import Path

import bpy
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import block, blender_point, collection, material, mesh, point_at, revolved
from build_front_saddle import load_collections, surface, verify_meshes
from build_leading_truck import marker
from build_steam_route import rounded, tube
from build_trailing_truck import BODY_DELTA

BUILD = ROOT.parent / 'build/turbine-auxiliaries'
MODELS = ROOT / 'models'
ASSET = MODELS / 's282_turbine_auxiliaries.blend'
FILTER_X, FILTER_Z, FILTER_DROP = 1.095, 6.09, .285
LUBRICATOR_SHIFT = (-.340, -.645, -.650)
AIR_PARTS = ('s282a_air_pump', 's282a_air_pump_input_pipe', 's282a_air_pump_output_pipe',
             's282a_air_pump_to_air_tank_l_pipe', 's282a_air_tank_l', 's282a_air_tank_r',
             's282a_lubricator', 's282a_lubricator_support')


def fitting(name, x, y, z, axis, radius, group, steel):
    return revolved(name, (x, y, z), axis, [(0, radius*0.90), (0.016, radius),
                    (0.032, radius), (0.046, radius*0.78)], steel, group, sides=12)


def make(group, datums, cast, steel, line_finish, brass):
    # The service pot hangs directly below the new manifold.
    def pot_profile(profile):
        return [(y-FILTER_DROP, radius) for y, radius in profile]

    revolved('Oil service strainer and fill pot', (FILTER_X, 0, FILTER_Z), 1,
             pot_profile([(1.545, 0.050), (1.562, 0.064), (1.589, 0.068), (1.747, 0.068),
                          (1.775, 0.071), (1.801, 0.062), (1.817, 0.047)]), cast, group)
    revolved('Square-grip oil fill cap', (FILTER_X, 0, FILTER_Z), 1,
             pot_profile([(1.812, 0.034), (1.824, 0.042), (1.842, 0.042), (1.849, 0.034)]),
             steel, group, sides=8)
    block('Oil pot carrier below live-steam run', (1.023, 1.151), (1.745, 1.790),
          (FILTER_Z-.093, FILTER_Z+.088), cast, group, 0.007)
    for label, z in (('front', FILTER_Z+.072), ('rear', FILTER_Z-.074)):
        block(f'Oil pot {label} hanger', (1.038, 1.146), (1.645-FILTER_DROP, 1.763),
              (z-.017, z+.017), cast, group, 0.006)
    for y in (1.594, 1.735):
        revolved(f'Oil pot band {y:.3f}', (FILTER_X, 0, FILTER_Z), 1,
                 pot_profile([(y, 0.073), (y+0.026, 0.073), (y+0.026, 0.066), (y, 0.066)]),
                 steel, group, sides=28, bore=True)

    supply = (0.373, 1.175, 5.306)
    return_port = (0.373, 1.058, 5.353)
    oil_x, oil_y, oil_z = (native + shift for native, shift in zip((1.100, 1.805, 8.732), LUBRICATOR_SHIFT))
    line_specs = (
        ('Brass auxiliary steam line', [(1.116, 1.735-FILTER_DROP, FILTER_Z+.056),
          (1.127, 1.454, 6.31), (1.127, 1.395, 6.54), (1.127, 1.414, 7.36),
          (1.127, 1.415, 7.64), (1.102, 1.365, 7.80), (.857, oil_y, oil_z),
          (oil_x+.036, oil_y, oil_z)], .012, brass, .19),
        ('Gearbox pressure line', [(1.078, 1.777-FILTER_DROP, FILTER_Z-.058),
          (1.078, 1.651, 5.965), (.835, 1.695, 6.05), (.795, 1.840, 6.14),
          (.465, 1.840, 6.14), (.465, 1.840, 5.58),
          (.465, 1.175, 5.306), supply], .011, line_finish, .10),
        ('Gearbox return line', [(1.056, 1.618-FILTER_DROP, FILTER_Z+.038),
          (1.052, 1.419, 6.28), (.835, 1.620, 6.34), (.785, 1.852, 6.29),
          (.430, 1.852, 6.29), (.430, 1.852, 5.72), (.430, 1.058, 5.353), return_port],
          .010, line_finish, .10),
    )
    for name, points, radius, finish, bend in line_specs:
        tube(name, rounded(points, bend), radius, .004, group, finish, sides=16)
        for label, point in (('Source', points[0]), ('Destination', points[-1])):
            marker(datums, f'{name} {label.lower()}', point, 0)
    for label, p in (('pressure', supply), ('return', return_port)):
        fitting(f'Gearcase {label} union', *p, 0, 0.024, group, steel)
    fitting('Native lubricator steam union', oil_x, oil_y, oil_z, 0, .022, group, brass)
    # Bolt the relocated native support to the grey right-hand fishplate.
    block('Lubricator fishplate attachment', (.582, .673), (1.059, 1.192),
          (8.002, 8.248), cast, group, .012)
    block('Lubricator support crosspiece', (.653, .775), (1.028, 1.123),
          (8.073, 8.207), cast, group, .009)
    revolved('Gearbox sump drain plug', (0.102, 0, 4.248), 1,
             [(0.608, 0.026), (0.623, 0.034), (0.651, 0.034), (0.677, 0.023)],
             steel, group, sides=6)
    marker(datums, 'Retained native air compressor pose', (0.5, 1.48, 10.18), 0)
    marker(datums, 'Right-side oil fill service', (FILTER_X, 1.849-FILTER_DROP, FILTER_Z), 0)


def tree(groups):
    return BVHTree.FromPolygons(*surface(groups))


def exact_native(path, group, finish):
    count = 0
    for part in json.loads(path.read_text(encoding='utf-8-sig')):
        name = part['part']
        if name not in (*AIR_PARTS, 's282a_dynamo', 's282a_dynamo_bracket'):
            continue
        ids = part['triangles']
        shift = -BODY_DELTA if name.startswith('s282a_dynamo') else 0
        points = [(x, y, z+shift) for x, y, z in part['carVertices']]
        mesh(name, points, list(zip(ids[::3], ids[1::3], ids[2::3])), finish, group)
        count += 1
    # The left crossover is merged elsewhere by the coarse split.
    assert count == (10 if 'lod0' in path.stem else 9), (path.name, count)


def verify(kit, context, saddle, native):
    steam = [bpy.data.collections[name] for name in ('01 Live feeds and exhaust runs',
             '02 Smokebox headers and four-nozzle insert', '03 Flanges and clamps')]
    frame = bpy.data.collections['Original long frame and body transitions']
    for obj in native.objects:
        source = BVHTree.FromPolygons([v.co for v in obj.data.vertices], [list(p.vertices) for p in obj.data.polygons])
        for group in (saddle, frame, *steam):
            if source.overlap(tree([group])):
                hits = [p.name for p in group.objects if p.type == 'MESH' and source.overlap(
                    BVHTree.FromPolygons([v.co for v in p.data.vertices], [list(f.vertices) for f in p.data.polygons]))]
                raise ValueError(f'{obj.name} intersects {group.name}: {hits}')
    oil = tree([kit])
    assert not oil.overlap(tree([saddle, frame, *steam])), 'Oil service hardware touches frame or steam'
    native_obstacles = [obj for obj in native.objects if 'lubricator' not in obj.name]
    for obj in native_obstacles:
        part = BVHTree.FromPolygons([v.co for v in obj.data.vertices], [list(p.vertices) for p in obj.data.polygons])
        assert not oil.overlap(part), obj.name
    # Bracket is deliberately seated at the underside of the board. Keep lines
    # independently clear of the actual board and driver triangles in the fit.
    board = bpy.data.objects['Lengthened native boards with riser openings']
    wheels = [o for o in context.objects if o.name.startswith('Native driver ')]
    for obj in (o for o in kit.objects if o.name.endswith('line')):
        source = BVHTree.FromPolygons([v.co for v in obj.data.vertices], [list(p.vertices) for p in obj.data.polygons])
        for obstacle in [board, *wheels]:
            obstacle_tree = BVHTree.FromPolygons([v.co for v in obstacle.data.vertices],
                                                 [list(p.vertices) for p in obstacle.data.polygons])
            assert not source.overlap(obstacle_tree), (obj.name, obstacle.name)
    print(f'{native.name}: original compressor, air lines, reservoirs, lubricator and cab-shifted dynamo clear the fitted hardware.')


def preview():
    scene = bpy.context.scene
    camera = scene.camera
    camera.location = (10.3, -14, 4.95)
    camera.data.ortho_scale = 10.35
    point_at(camera, (7.65, 0, 1.78))
    scene.render.resolution_x, scene.render.resolution_y = 1280, 700
    BUILD.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(BUILD / 'auxiliaries.png')
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = 'METRIC'
    bpy.context.scene['Native auxiliary placement'] = 'Right fishplate lubricator; stock compressor and valves; cab-shifted dynamo'
    group = collection('Original turbine service fittings')
    datums = collection('Oil service and native compressor datums')
    cast = material('Oil service painted casting', (0.082, 0.099, 0.101), 0.45, 0.39)
    steel = material('Machined oil hardware', (0.17, 0.16, 0.124), 0.57, 0.34)
    line_finish = material('Dark copper oil line', (0.123, 0.094, 0.063), 0.64, 0.36)
    brass = material('Brass auxiliary pipe', (.39, .258, .090), .65, .34)
    make(group, datums, cast, steel, line_finish, brass)
    verify_meshes(group)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ASSET), compress=True)
    if '--fit' not in sys.argv:
        return
    native_path = Path(sys.argv[sys.argv.index('--fit')+1]).resolve()
    bpy.ops.wm.open_mainfile(filepath=str(ROOT.parent / 'build/turbine-long-body/long-body-local-fit.blend'))
    context = bpy.data.collections['Local turbine fit context']
    old = bpy.data.collections['Original front frame and smokebox saddle']
    for part in list(old.objects):
        bpy.data.objects.remove(part, do_unlink=True)
    bpy.data.collections.remove(old)
    saddle = load_collections(MODELS / 's282_turbine_front_saddle.blend',
                              ['Original front frame and smokebox saddle'], context)[0]
    kit = load_collections(ASSET, ['Original turbine service fittings'], context)[0]
    native_finish = material('Native air equipment preview', (0.076, 0.103, 0.102), 0.38, 0.42)
    for lod in (1, 0):
        fitted = collection(f'Local native auxiliaries LOD{lod}')
        exact_native(native_path / f'lms-lod{lod}.json', fitted, native_finish)
        verify(kit, context, saddle, fitted)
        if lod == 1:
            for obj in list(fitted.objects):
                bpy.data.objects.remove(obj, do_unlink=True)
            bpy.data.collections.remove(fitted)
    preview()
    bpy.ops.wm.save_as_mainfile(filepath=str(BUILD / 'auxiliaries-local-fit.blend'), compress=True)


if __name__ == '__main__':
    main()
