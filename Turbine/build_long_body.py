"""Fit the 2.40 m turbine body trial to the saved S282 chassis assemblies."""

import json
import math
import re
import sys
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import (DRIVER_CENTRES, DRIVER_Y, block, blender_point, collection, extrusion,
                         material, mesh, point_at, revolved)
from build_front_saddle import load_collections, surface, verify_meshes
from build_leading_truck import PIVOT_DRUM_RADIUS, islands, marker, read_obj
from build_steam_route import DRIVER_SETBACK, rounded, tube, flange
from build_trailing_truck import ASH_PAN_TARGET, BODY_DELTA, PIVOT_Z, TRAVEL

BUILD = ROOT.parent / 'build' / 'turbine-long-body'
MODELS = ROOT / 'models'
FRAME_JOIN = 7.88
CAB_BOTTOM = 1.252
ASH_PAN_LID = 2.0849
REAR_COUPLER = -1.335 - BODY_DELTA
BOARDS = 's282a_running_boards'
PILOT_RIB_REAR = 11.00  # car Z, matched by BodyLengthMesh


def extension_spans():
    source = (ROOT.parent / 'RearrangedS282' / 'BodySectionResizer.cs').read_text(encoding='utf-8-sig')
    spans = source.split('ExtensionSlices =', 1)[1].split('};', 1)[0]
    pairs = [tuple(map(float, pair)) for pair in re.findall(r'\(([\d.]+)f,\s*([\d.]+)f\)', spans)]
    assert len(pairs) == 9
    factor = BODY_DELTA / sum(b-a for a, b in pairs)
    return [(a, b, factor) for a, b in pairs]


def map_z(z, spans):
    return z - BODY_DELTA + sum(max(0.0, min(z, b)-a) * factor for a, b, factor in spans)


def separate(poly, axis, plane):
    below, above = [], []
    for a, b in zip(poly, poly[1:] + poly[:1]):
        v, w = a[axis]-plane, b[axis]-plane
        if v <= 0:
            below.append(a)
        if v >= 0:
            above.append(a)
        if v*w < 0:
            crossing = a.lerp(b, v/(v-w))
            below.append(crossing)
            above.append(crossing)
    return below, above


def transform_faces(vertices, faces, spans, mapping):
    cuts = [cut for a, b, _ in spans for cut in (a, b)]
    for face in faces:
        parts = [[Vector(vertices[i]) for i in face]]
        for limit in cuts:
            divided = []
            for poly in parts:
                if min(v.z for v in poly) < limit < max(v.z for v in poly):
                    divided.extend(p for p in separate(poly, 2, limit) if len(p) >= 3)
                else:
                    divided.append(poly)
            parts = divided
        yield from ([mapping(*point) for point in poly] for poly in parts)


def subtract_opening(poly, opening):
    x0, x1, z0, z1 = opening
    inside = poly
    for axis, limit, keep_high in ((0, x0, True), (0, x1, False), (2, z0, True), (2, z1, False)):
        if len(inside) < 3:
            return
        low, high = separate(inside, axis, limit)
        outside, inside = (low, high) if keep_high else (high, low)
        if len(outside) >= 3:
            yield outside


def make_polygons(name, polygons, finish, group):
    points, faces, cache = [], [], {}
    for poly in polygons:
        ids = []
        for point in poly:
            key = tuple(round(v, 6) for v in point)
            if key not in cache:
                cache[key] = len(points)
                points.append(point)
            index = cache[key]
            if index not in ids:
                ids.append(index)
        if len(ids) > 2:
            faces.append(ids)
    return mesh(name, points, faces, finish, group)


def fit_pilot(vertices, faces):
    """Shorten only the inner ribs while retaining their native beam seats."""
    relieved = 0
    for points, group, low, high in islands(vertices, faces):
        inner, outer = sorted((abs(low[0]), abs(high[0])))
        if (low[0] * high[0] > 0 and .59 < inner < .61 and 1.00 < outer < 1.02 and
                low[1] < .10 and 1.02 < high[1] < 1.05 and 9.80 < low[2] < 9.82 and
                11.35 < high[2] < 11.38):
            scale = (high[2] - PILOT_RIB_REAR) / (high[2] - low[2])
            points = [(x, y, high[2] + (z - high[2]) * scale) for x, y, z in points]
            relieved += 1
        yield from ([points[index] for index in face] for face in group)
    assert relieved == 2, relieved


def pipe_openings(pipes):
    """Bound the actual riser mesh across the height of the native deck."""
    result = {}
    for obj in pipes.objects:
        if not obj.name.endswith('feed'):
            continue
        points = [Vector((-v.co.y, v.co.z, v.co.x)) for v in obj.data.vertices]
        crossing = []
        for face in obj.data.polygons:
            poly = [points[i] for i in face.vertices]
            _, poly = separate(poly, 1, 1.904)
            poly, _ = separate(poly, 1, 2.255)
            crossing.extend(poly)
        assert crossing, obj.name
        result[obj.name] = (min(v.x for v in crossing)-0.012, max(v.x for v in crossing)+0.012,
                            min(v.z for v in crossing)-0.012, max(v.z for v in crossing)+0.012)
    assert len(result) == 5
    return result


def long_frame_rail(group, cast, sign, label):
    # Lower the rail top below the two rear drivers' spring packs. Tuck in
    # more deeply at each vertical hanger, then return to the existing joints.
    # Stations are car Z, bottom Y, top Y and the rail's outboard X.
    stations = [
        (-2.94, 1.165, 1.430, .590), (1.22, 1.165, 1.430, .590),
        (1.32, 1.123, 1.430, .590), (1.46, 1.064, 1.209, .550),
        (1.99, 1.045, 1.209, .550), (2.12, 1.013, 1.140, .450),
        (2.28, 1.013, 1.140, .450), (2.42, 1.036, 1.209, .550),
        (3.54, 1.013, 1.209, .550), (3.67, 1.013, 1.140, .450),
        (3.83, 1.013, 1.140, .450), (3.97, 1.013, 1.209, .550),
        (4.50, 1.013, 1.170, .550), (4.65, 1.013, 1.170, .590),
        (5.14, 1.013, 1.170, .590), (5.62, 1.013, 1.290, .590),
        (7.95, 1.013, 1.290, .590),
    ]
    points = [(sign*x, y, z) for z, bottom, top, outer in stations
              for x, y in ((outer-.069, bottom), (outer, bottom), (outer, top), (outer-.069, top))]
    end = len(points) - 4
    faces = [(0, 3, 2, 1), (end, end+1, end+2, end+3)]
    for start in range(0, end, 4):
        for corner in range(4):
            a, b = start + corner, start + (corner+1) % 4
            faces.append((a, b, b+4, a+4))
    rail = mesh(f'{label} long open frame rail', points, faces, cast, group)
    bevel = rail.modifiers.new('Rounded casting edges', 'BEVEL')
    bevel.width, bevel.segments, bevel.harden_normals = .012, 3, True
    normals = rail.modifiers.new('Weighted casting normals', 'WEIGHTED_NORMAL')
    normals.keep_sharp = True


def make_structure(group, guides, openings, cast, trim):
    for sign, label in ((-1, 'Left'), (1, 'Right')):
        long_frame_rail(group, cast, sign, label)
        block(f'{label} rail splice to donor pilot section', sorted((sign*0.564, sign*0.607)),
              (1.08, 1.22), (7.69, 7.95), trim, group, 0.006)
        block(f'{label} rear drawgear tie', sorted((sign*0.21, sign*0.57)), (1.13, 1.29),
              (-3.69, -2.84), cast, group, 0.019)
        gusset = [(1.40, -2.90), (1.40, -1.74), (1.505, -1.68), (1.505, -2.90)]
        extrusion(f'{label} cab-floor transition', gusset, *sorted((sign*0.541, sign*0.831)),
                  cast, group, 0.013)
    block('Rear truck pivot crossmember', (-0.554, 0.554), (1.162, 1.319),
          (PIVOT_Z-0.235, PIVOT_Z+0.235), cast, group, 0.021)
    revolved('Rear truck bearing receiver', (0, 0, PIVOT_Z), 1,
             [(1.147, 0.207), (1.157, 0.233), (1.219, 0.233), (1.232, 0.20),
              (1.232, 0.125), (1.147, 0.125)], trim, group, bore=True)
    revolved('Rear truck centring spigot', (0, 0, PIVOT_Z), 1,
             [(1.010, 0.092), (1.033, 0.113), (1.207, 0.113), (1.225, 0.120)], trim, group)
    # Matches the front pivot drum: truck cover plate (y 1.088) up to the crossmember.
    revolved('Rear truck pivot drum', (0, 0, PIVOT_Z), 1,
             [(1.090, PIVOT_DRUM_RADIUS), (1.155, PIVOT_DRUM_RADIUS), (1.167, PIVOT_DRUM_RADIUS-.012)],
             cast, group, sides=64)
    # The native cab sill passes over the draft crossmember. Keep its top
    # below the sill and in the existing height of the two rear drawgear ties.
    block('Aft draft crossmember', (-0.573, 0.573), (1.13, 1.24), (-3.58, -3.39), cast, group, 0.021)
    make_firebox_support(group, cast)
    fit_rear_rigging(group, cast, trim)
    marker(guides, 'Long body rear coupling datum', (0, 1.05, REAR_COUPLER), 0)
    marker(guides, 'Rear rail follower datum', (0, 0, PIVOT_Z), 0)
    marker(guides, 'Raised ashpan underside', (0, ASH_PAN_TARGET, 0), 0)
    marker(guides, 'Front rail joint', (0, 1.005, FRAME_JOIN), 0)
    for name, (x0, x1, z0, z1) in openings.items():
        label = name.removesuffix(' feed')
        for side, x in (('inner', x0), ('outer', x1)):
            block(f'{label} {side} coaming', (x-0.009, x+0.009), (2.087, 2.124),
                  (z0-0.011, z1+0.011), trim, group, 0.004)
        for end, z in (('rear', z0), ('front', z1)):
            block(f'{label} {end} coaming', (x0, x1), (2.087, 2.124),
                  (z-0.009, z+0.009), trim, group, 0.004)


def fit_rear_rigging(group, cast, trim):
    # Keep the rigid runs on the body above the full trailing-truck sweep.
    # The ends turn into frame attachments instead of pointing at a wheel.
    for sign, label in ((-1, 'Left'), (1, 'Right')):
        x, y = sign*.638, 1.227
        tube(label + ' supported rear rigging run', rounded(
            [(sign*.480, y, -3.18), (x, y, -2.89), (x, y, -2.63),
             (x, y, .75), (x, y, 1.05), (sign*.542, y+.105, 1.26)], .105),
             .023, .005, group, trim, sides=20)
        for z in (-2.64, -1.51, -.17, .72):
            block(f'{label} rear rigging hanger {z:.2f}', sorted((sign*.56, sign*.636)),
                  (1.205, 1.278), (z-.030, z+.031), cast, group, .008)
            flange(f'{label} rear rigging clamp {z:.2f}', (x, y, z-.018), 2, .032, .011, .036, group, cast)
        block(label + ' rear rigging forward anchor', sorted((sign*.517, sign*.561)),
              (1.268, 1.351), (1.19, 1.31), cast, group, .010)


def make_firebox_support(group, cast):
    """Close the raised ashpan and carry the barrel down to the new frame."""
    for sign, label in ((-1, 'Left'), (1, 'Right')):
        side = sorted((sign * .545, sign * .590))
        skin = [(1.15, -2.24), (1.15, .91), (1.24, 1.08), (1.86, 1.08),
                (1.96, .78), (1.96, -2.24)]
        extrusion(f'{label} firebox ashpan sheet', skin, *side, cast, group, .013)
        # Keep the ashpan seat and lift the taper over the spring end fittings.
        web = [(1.39, .84), (1.39, 1.23), (1.650, 1.43), (1.650, 2.72),
               (1.705, 2.72), (1.87, 2.18), (1.98, 1.74), (1.98, .84)]
        extrusion(f'{label} under-boiler support web', web, *sorted((sign * .481, sign * .553)),
                  cast, group, .014)
    block('Raised ashpan floor', (-.575, .575), (1.15, 1.18), (-2.24, .96), cast, group, .012)
    block('Ashpan front closure', (-.575, .575), (1.15, 1.86), (.93, 1.02), cast, group, .015)
    block('Ashpan backhead closure', (-.575, .575), (1.15, 1.70), (-2.25, -2.18), cast, group, .015)


def native_fit(path, group, spans, openings, body_finish, trim):
    """Private visual fit from the exact LMS car-space export in each LOD."""
    source = {entry['part']: entry for entry in json.loads(path.read_text(encoding='utf-8-sig'))}

    def data(name):
        entry = source[name]
        ids = entry['triangles']
        return entry['carVertices'], list(zip(ids[::3], ids[1::3], ids[2::3]))

    shell = []
    ash = box = 0
    for points, faces, low, high in islands(*data('s282a_body')):
        x0, y0, z0 = low
        x1, y1, z1 = high
        if -.525 < x0 < -.51 and .51 < x1 < .525 and .84 < y0 < .86 and 1.80 < z0 < 1.84 and z1 > 10.49:
            box += 1
            continue
        if -.55 < x0 < -.52 and .52 < x1 < .55 and .14 < y0 < .17 and 0.20 < z0 < .27 and 2.7 < z1 < 2.85:
            ash += 1

            def rise(x, y, z):
                adjusted_y = ASH_PAN_TARGET + (y-y0)*(ASH_PAN_LID-ASH_PAN_TARGET)/(y1-y0)
                return Vector((x, adjusted_y, map_z(z, spans)))

            shaped_pan = make_polygons('Donor ashpan with trailing truck relief', transform_faces(points, faces, spans, rise),
                                       trim, group)
            continue
        # Keep the pilot-end ironwork while fitting the visible shell. Existing
        # low driver and cylinder details await their own motion conversion.
        if y1 < 1.71 and y0 < 1.4 and ((z0 > 2.4 and z1 < 9.5) or z0 < 0.9):
            continue
        if z1-z0 < 0.25:
            shift = map_z((z0+z1)/2, spans)-(z0+z1)/2
            shell.extend(transform_faces(points, faces, [], lambda x, y, z: Vector((x, y, z+shift))))
        else:
            shell.extend(transform_faces(points, faces, spans, lambda x, y, z: Vector((x, y, map_z(z, spans)))))
    assert (ash, box) == (1, 1), (path.name, ash, box)
    make_polygons('Stretched native S282 shell', shell, body_finish, group)
    boards = list(transform_faces(*data(BOARDS), spans, lambda x, y, z: Vector((x, y, map_z(z, spans)))))
    for opening in openings.values():
        boards = [remainder for face in boards for remainder in subtract_opening(face, opening)]
    cut_boards = make_polygons('Lengthened native boards with riser openings', boards, trim, group)
    for name in ('s282a_cab', 's282a_pilot_frame', 's282a_pilot', 's282a_stack', 's282a_steps_l',
                 's282a_steps_r', 's282a_sand_dome', 's282a_handrail_l', 's282a_handrail_r'):
        if name in source:
            if name in ('s282a_pilot_frame', 's282a_pilot'):
                make_polygons('Native ' + name, fit_pilot(*data(name)), body_finish, group)
                continue
            if name == 's282a_sand_dome':
                shift = map_z(7.1785125, spans) - 7.1785125
            else:
                shift = -BODY_DELTA if name == 's282a_cab' else 0
            part_spans = spans if 'handrail' in name else []
            mapping = (lambda x, y, z: Vector((x, y, map_z(z, spans)))) if part_spans else (
                lambda x, y, z: Vector((x, y, z+shift)))
            make_polygons('Native ' + name, transform_faces(*data(name), part_spans, mapping),
                          body_finish, group)
    return shaped_pan, cut_boards


def verify(group, pipes, truck, pan, boards, gearbox, saddle):
    points, faces = surface([group])
    fixed = BVHTree.FromPolygons(points, faces)
    pipe = BVHTree.FromPolygons(*surface(pipes))
    assert not fixed.overlap(pipe), 'Original body hardware intersects steam route'
    board_points = [v.co for v in boards.data.vertices]
    board_faces = [list(poly.vertices) for poly in boards.data.polygons]
    assert not pipe.overlap(BVHTree.FromPolygons(board_points, board_faces)), 'Cut deck touches a steam run'
    assert not fixed.overlap(BVHTree.FromPolygons(*surface(gearbox))), 'New rails touch trial gearbox'
    # The rail join deliberately overlaps the item 5 fishplate behind the saddle.
    assert saddle.objects.get('Left frame rail') is not None
    truck_points, truck_faces = surface(truck)
    upper = max(p.z for p in truck_points) + TRAVEL
    assert upper < ASH_PAN_TARGET and upper < CAB_BOTTOM
    # Actual aft truck pose surfaces, including the separate native pivot ring. The truck slides up
    # into the pivot drum on vertical travel, so leave the drum out of these poses.
    drum = group.objects['Rear truck pivot drum']
    group.objects.unlink(drum)
    fixed = BVHTree.FromPolygons(*surface([group]))
    group.objects.link(drum)
    for deg in range(-6, 7):
        a = math.radians(deg)
        for height in (-TRAVEL, -TRAVEL/2, 0, TRAVEL/2, TRAVEL):
            moved = [(PIVOT_Z+p.x*math.cos(a)-p.y*math.sin(a), p.x*math.sin(a)+p.y*math.cos(a), p.z+height)
                     for p in truck_points]
            assert not fixed.overlap(BVHTree.FromPolygons(moved, truck_faces)), (deg, height)
    assert abs(min(v.co.z for v in pan.data.vertices)-ASH_PAN_TARGET) < 1e-5
    print(f'Cut deck clears the steam route. 65 rear-truck poses clear the new hardware; pan floor {ASH_PAN_TARGET:.3f} m, '
          f'{ASH_PAN_TARGET-upper:.3f} m over the swept truck.')


def native_detail(group, body_finish, wheel_finish):
    """Add the measured door and native wheels for the local assembly view."""
    sources = BUILD / 'native'
    vertices, faces = read_obj(sources / 's282_locomotive_smokebox_door.obj')
    mesh('Native S282 smokebox door', [(x, y, z+4.88) for x, y, z in vertices], faces, body_finish, group)
    for number, centre in enumerate(DRIVER_CENTRES, 1):
        vertices, faces = read_obj(sources / f's282_wheels_driving_{number}.obj')
        for side in (-1, 1):
            part = mesh(f'Native driver {number} {side:+}', [(side*abs(x), y+DRIVER_Y, z+centre-DRIVER_SETBACK)
                         for x, y, z in vertices], faces, wheel_finish, group)
            for face in part.data.polygons:
                face.use_smooth = True


def move_collection_objects(groups, context, name, z):
    root = bpy.data.objects.new(name, None)
    context.objects.link(root)
    for obj in (obj for group in groups for obj in group.objects if obj.parent is None):
        obj.parent = root
    root.location.x = z
    bpy.context.view_layer.update()


def preview(context):
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new('Studio world')
    scene.world.color = (0.31, 0.31, 0.31)
    for name, xyz, watts in (('Key', (5, -6, 9), 2300), ('Fill', (2, 6, 9), 2000), ('Rim', (12, -2, 6), 1150)):
        lamp = bpy.data.lights.new(name, 'AREA')
        lamp.energy, lamp.size = watts, 8
        obj = bpy.data.objects.new(name, lamp)
        context.objects.link(obj)
        obj.location = xyz
        point_at(obj, (4, 0, 1.85))
    lens = bpy.data.cameras.new('Long S282 body trial')
    lens.type, lens.ortho_scale = 'ORTHO', 16.65
    camera = bpy.data.objects.new('Long S282 body trial', lens)
    context.objects.link(camera)
    camera.location = (9.8, -16, 6.5)
    point_at(camera, (3.9, 0, 1.85))
    scene.camera = camera
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 18
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1480, 700
    scene.render.resolution_percentage = 100
    BUILD.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(BUILD / 'long-body.png')
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene['Provisional rearward body delta (m)'] = BODY_DELTA
    scene['Trial inter-coupler distance (m)'] = 12.225 - REAR_COUPLER
    cast = material('S282 frame preview', (0.058, 0.075, 0.083), 0.48, 0.38)
    trim = material('Machined and board finish', (0.12, 0.132, 0.14), 0.55, 0.41)
    donor_material = material('Local painted donor', (0.085, 0.15, 0.146), 0.27, 0.35)
    group = collection('Original long frame and body transitions')
    guides = collection('Long body locating datums')
    steam_model = MODELS / 's282_turbine_steam_route.blend'
    context = collection('Temporary riser measurement')
    risers = load_collections(steam_model, ['01 Live feeds and exhaust runs'], context)[0]
    openings = pipe_openings(risers)
    for obj in list(risers.objects):
        source_mesh = obj.data
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(source_mesh)
    bpy.data.collections.remove(risers)
    bpy.data.collections.remove(context)
    make_structure(group, guides, openings, cast, trim)
    verify_meshes(group)
    # Save only the original kit and its datums. Fit exports stay under build.
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(MODELS / 's282_turbine_long_body.blend'), compress=True)
    if '--fit' not in sys.argv:
        return
    context = collection('Local turbine fit context')
    pipes = load_collections(steam_model, ['01 Live feeds and exhaust runs', '02 Smokebox headers and four-nozzle insert',
                                          '03 Flanges and clamps'], context)
    native_path = Path(sys.argv[sys.argv.index('--fit')+1]).resolve()
    saddle = load_collections(MODELS / 's282_turbine_front_saddle.blend',
                             ['Original front frame and smokebox saddle'], context)[0]
    gear = load_collections(MODELS / 's282_turbine_drive.blend',
                            ['01 Gearbox and mounts', '02 Forward turbine - right', '03 Reverse turbine - left'], context)
    move_collection_objects(gear, context, 'Trial gearbox position', 5.52605-DRIVER_SETBACK)
    truck = load_collections(ROOT.parent / 'build/turbine-trailing-truck/trailing-truck-native-fit.blend',
                             ['Authored three-axle trailing structure', 'Native mounting and axle datums',
                              'Local native S282 fit LOD0'], context)
    spans = extension_spans()
    for lod in (1, 0):
        donor = collection(f'Local LMS donor LOD{lod}')
        pan, boards = native_fit(native_path / f'lms-lod{lod}.json', donor, spans, openings, donor_material, trim)
        verify(group, pipes, truck, pan, boards, gear, saddle)
        if lod == 1:
            for obj in list(donor.objects):
                bpy.data.objects.remove(obj, do_unlink=True)
            bpy.data.collections.remove(donor)
    move_collection_objects(truck, context, 'Trial trailing truck position', PIVOT_Z)
    lead_context = collection('Local leading truck context')
    lead = load_collections(ROOT.parent / 'build/turbine-leading-truck/leading-truck-native-fit.blend',
                            ['Authored three-axle structure', 'Native mounting and axle datums',
                             'Local native S282 fit LOD0'], lead_context)
    move_collection_objects(lead, lead_context, 'Trial leading truck position', 9.51)
    native_detail(context, donor_material, cast)
    preview(context)
    bpy.ops.wm.save_as_mainfile(filepath=str(BUILD / 'long-body-local-fit.blend'), compress=True)


if __name__ == '__main__':
    main()
