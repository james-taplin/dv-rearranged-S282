"""Author the cylinder-bay frame and saddle around the measured S282 datums."""

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import block, blender_point, collection, extrusion, material, mesh, point_at, revolved
from build_leading_truck import PIVOT_DRUM_RADIUS, marker

BUILD = ROOT.parent / 'build' / 'turbine-front-saddle'
TRUCK = ROOT.parent / 'build/turbine-leading-truck/leading-truck-native-fit.blend'
STEAM = ROOT / 'models/s282_turbine_steam_route.blend'
PIVOT = 9.51
SADDLE_REAR = 9.33
SADDLE_FRONT = 9.66


def across(sign, low, high):
    return sorted((sign * low, sign * high))


def smokebox_shoe(label, sign, cast, group):
    # Crown follows the retained smokebox across both sides. The original
    # low shoulders were part of the donor cylinder box that the turbine retires.
    crown = [(sign*x, y) for x, y in ((.245, 1.816), (.320, 1.833), (.372, 1.866), (.422, 1.905))]
    outline = crown + [(x, y-.062) for x, y in reversed(crown)]
    count = len(outline)
    points = [(x, y, z) for z in (SADDLE_REAR, SADDLE_FRONT) for x, y in outline]
    faces = [tuple(range(count)), tuple(range(count, 2*count))]
    faces.extend((i, (i+1) % count, (i+1) % count + count, i+count) for i in range(count))
    mesh(f'{label} smokebox saddle shoe', points, faces, cast, group)


def make(group, guides, cast, joint):
    # The native box is replaced locally by twin open rails. Keep the low
    # exhaust corridor between them and return to the retained pilot extension.
    for sign, label in ((-1, 'Left'), (1, 'Right')):
        rail = [(1.005, 7.88), (1.005, 10.43), (1.055, 10.54), (1.245, 10.40),
                (1.33, 9.89), (1.33, 8.03), (1.28, 7.88)]
        if sign < 0:
            extrusion(f'{label} frame rail', rail, *across(sign, 0.492, 0.570), cast, group, 0.012)
        else:
            # Native compressor and outlet keep their mounts. The bespoke rail
            # jogs inward ahead of the saddle, leaving their existing corridor.
            profile = [(1.005, 7.88), (1.005, 9.73), (1.33, 9.73), (1.33, 8.03), (1.28, 7.88)]
            extrusion('Right frame rail', profile, 0.475, 0.531, cast, group, 0.010)
            outline = [(0.475, 9.71), (0.531, 9.71), (0.203, 9.93), (0.147, 9.93)]
            mesh('Right compressor clearance jog', [(x, y, z) for y in (1.008, 1.278) for x, z in outline],
                 [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
                  (2, 3, 7, 6), (3, 0, 4, 7)], cast, group)
            extrusion('Right inboard forward rail', [(1.008, 9.91), (1.008, 10.43), (1.055, 10.54),
                      (1.225, 10.40), (1.278, 9.91)], 0.147, 0.203, cast, group, 0.010)
        block(f'{label} rear fishplate', across(sign, 0.560, 0.603), (1.065, 1.245),
              (7.93, 8.36), joint, group, 0.008)
        tie_edge = 0.568 if sign < 0 else 0.250
        block(f'{label} forward pilot tie plate', across(sign, 0.181, tie_edge), (1.035, 1.148),
              (10.31, 10.60), cast, group, 0.015)
        # Carry the contoured shoe down to a bolted foot on the crossmember.
        web = [(1.16, 9.29), (1.16, 9.74), (1.45, 9.70), (1.797, 9.61),
               (1.797, 9.38), (1.45, 9.32)]
        extrusion(f'{label} saddle web', web, *across(sign, 0.248, 0.354), cast, group, 0.018)
        block(f'{label} saddle foot', across(sign, 0.21, 0.45), (1.172, 1.231),
              (9.295, 9.735), joint, group, 0.011)
        smokebox_shoe(label, sign, cast, group)
        for z in (9.37, 9.62):
            revolved(f'{label} saddle foot bolt {z:.2f}', (sign*0.398, 1.228, z), 1,
                     [(0, 0.021), (0.020, 0.021), (0.025, 0.017)], joint, group, sides=6)
    block('Rear transverse brace below the ducts', (-0.560, 0.560), (1.085, 1.255),
          (8.11, 8.25), cast, group, 0.018)
    block('Main saddle and truck pivot crossmember', (-0.549, 0.526), (1.025, 1.205),
          (9.31, 9.72), cast, group, 0.024)
    revolved('Truck pivot bearing receiver', (0, 0, PIVOT), 1,
             [(0.989, 0.205), (1.003, 0.235), (1.063, 0.235), (1.078, 0.198),
              (1.078, 0.126), (0.989, 0.126)], joint, group, bore=True)
    revolved('Truck pivot centring spigot', (0, 0, PIVOT), 1,
             [(0.850, 0.090), (0.873, 0.115), (1.058, 0.115), (1.073, 0.128)], joint, group)
    # Wide visible pivot from the truck's cover plate (y .928) to the crossmember. The truck slides
    # up into it on vertical travel, so the pose checks leave it out like the spigot.
    revolved('Truck pivot drum', (0, 0, PIVOT), 1,
             [(0.930, PIVOT_DRUM_RADIUS), (1.018, PIVOT_DRUM_RADIUS), (1.030, PIVOT_DRUM_RADIUS-.012)],
             cast, group, sides=64)
    marker(guides, 'Leading-truck pivot', (0, 0, PIVOT), 0)
    marker(guides, 'Front box replacement rear boundary', (0, 1.005, 7.88), 0)
    marker(guides, 'Native pilot extension join', (0, 1.104, 10.505), 0)
    for x, label in ((0.33, 'Right'), (-0.33, 'Left')):
        marker(guides, label + ' exhaust rise through open bay', (x, 1.72, 8.69), 0)


def load_collections(path, names, context):
    with bpy.data.libraries.load(str(path)) as (available, imported):
        assert all(name in available.collections for name in names), (path, names)
        imported.collections = names
    for group in imported.collections:
        context.children.link(group)
    return imported.collections


def surface(groups):
    points, polygons = [], []
    graph = bpy.context.evaluated_depsgraph_get()
    for group in groups:
        for obj in group.objects:
            if obj.type != 'MESH':
                continue
            fitted = obj.evaluated_get(graph)
            data = fitted.to_mesh()
            offset = len(points)
            points.extend(fitted.matrix_world @ vertex.co for vertex in data.vertices)
            polygons.extend([index+offset for index in face.vertices] for face in data.polygons)
            fitted.to_mesh_clear()
    return points, polygons


def verify_meshes(group):
    graph = bpy.context.evaluated_depsgraph_get()
    for obj in group.objects:
        fitted = obj.evaluated_get(graph)
        data = fitted.to_mesh()
        bm = bmesh.new()
        bm.from_mesh(data)
        assert all(edge.is_manifold for edge in bm.edges), obj.name
        assert bm.calc_volume(signed=True) > 0, obj.name
        bm.free()
        fitted.to_mesh_clear()
    print(f'{group.name}: {len(group.objects)} closed original meshes.')


def validate(group, pipes, truck):
    fixed_points, fixed_faces = surface([group])
    fixed = BVHTree.FromPolygons(fixed_points, fixed_faces)
    pipe_points, pipe_faces = surface(pipes)
    assert not fixed.overlap(BVHTree.FromPolygons(pipe_points, pipe_faces)), 'Saddle intersects the steam route'
    drum = group.objects['Truck pivot drum']
    group.objects.unlink(drum)
    fixed = BVHTree.FromPolygons(*surface([group]))
    group.objects.link(drum)
    truck_points, truck_faces = surface(truck)
    assert max(v.z for v in truck_points) > 0.9
    # Everything except the central spigot stays over the full 50 mm travel
    # envelope. The exact native ring and bolster are also checked below.
    truck_top = max(v.z for v in truck_points) + 0.05
    lowest_fixed = min(vertex.co.z for obj in group.objects if not obj.name.endswith(('spigot', 'drum'))
                       for vertex in obj.data.vertices)
    assert lowest_fixed > truck_top
    for degrees in range(-6, 7):
        a = math.radians(degrees)
        ca, sa = math.cos(a), math.sin(a)
        for height in (-0.05, -0.025, 0, 0.025, 0.05):
            moved = [(PIVOT + p.x*ca - p.y*sa, p.x*sa+p.y*ca, p.z+height) for p in truck_points]
            assert not fixed.overlap(BVHTree.FromPolygons(moved, truck_faces)), (degrees, height)
    print(f'65 detailed leading-truck poses pass, plus the saved steam route. '
          f'Frame-to-swept-top margin except centring spigot: {lowest_fixed-truck_top:.3f} m.')


def preview():
    scene = bpy.context.scene
    group = collection('Preview lighting and camera')
    scene.world = bpy.data.worlds.new('Studio world')
    scene.world.color = (0.28, 0.28, 0.28)
    for name, xyz, watts in (('Key', (11, -3.5, 5.2), 900), ('Fill', (8, 4, 4.7), 770),
                             ('Rim', (7, -1, 3.9), 420)):
        data = bpy.data.lights.new(name, 'AREA')
        data.energy, data.size = watts, 3.7
        light = bpy.data.objects.new(name, data)
        group.objects.link(light)
        light.location = xyz
        point_at(light, (9.45, 0, 1.10))
    lens = bpy.data.cameras.new('Front frame and leading truck')
    lens.type, lens.ortho_scale = 'ORTHO', 5.1
    camera = bpy.data.objects.new('Front frame and leading truck', lens)
    group.objects.link(camera)
    camera.location = (12.8, -6.4, 3.1)
    point_at(camera, (9.25, 0, 1.12))
    scene.camera = camera
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1160, 700
    scene.render.resolution_percentage = 100
    BUILD.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(BUILD / 'front-saddle.png')
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene['Coordinates'] = 'S282 car origin, Blender uses forward, left, up'
    group = collection('Original front frame and smokebox saddle')
    guides = collection('S282 frame fit datums')
    cast = material('S282 frame preview steel', (0.08, 0.093, 0.103), 0.57, 0.39)
    joint = material('Machined bearing and plates', (0.151, 0.17, 0.175), 0.64, 0.36)
    make(group, guides, cast, joint)
    verify_meshes(group)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                space = area.spaces.active
                space.region_3d.view_location = blender_point((0, 1.15, 9.37))
                space.region_3d.view_rotation = Vector((-3.5, 6.4, -2.0)).to_track_quat('-Z', 'Y')
                space.region_3d.view_distance = 5.5
                space.overlay.show_floor = False
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models' / 's282_turbine_front_saddle.blend'), compress=True)
    if '--fit' not in sys.argv:
        return
    context = collection('Local S282 fitting context')
    pipes = load_collections(STEAM, ['01 Live feeds and exhaust runs', '02 Smokebox headers and four-nozzle insert',
                                    '03 Flanges and clamps'], context)
    truck = load_collections(TRUCK, ['Authored three-axle structure', 'Native mounting and axle datums',
                                    'Local native S282 fit LOD0'], context)
    validate(group, pipes, truck)
    shift = bpy.data.objects.new('Native truck car-space placement', None)
    context.objects.link(shift)
    for part in [obj for coll in truck for obj in coll.objects if obj.parent is None]:
        part.parent = shift
    shift.location.x = PIVOT
    # Keep the inboard exhaust and collector in this framing view.
    for part in (*pipes[0].objects, *pipes[2].objects):
        if part.name.endswith('feed') or 'inlet' in part.name:
            part.hide_render = True
    for part in pipes[1].objects:
        part.hide_render = part.name != 'Smokebox exhaust collector'
    preview()
    bpy.ops.wm.save_as_mainfile(filepath=str(BUILD / 'front-saddle-fit.blend'), compress=True)


if __name__ == '__main__':
    main()
