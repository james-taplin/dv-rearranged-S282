"""Author the turbine feed and exhaust fit from the saved drive socket faces."""

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import (DRIVER_CENTRES, axle_clearance, block, blender_point, collection,
                         material, mesh, point_at, revolved)

DRIVER_SETBACK = 1.0  # trial offset shared with the trailing-truck checkpoint
# Maximum radii of the native wheel exports about their spindle axes. The
# outer pair uses the large flange, and the middle pair uses its own meshes.
DRIVER_ENVELOPES = (0.75858, 0.717884, 0.717560, 0.75858)
HEADER_Z = 9.21
# 7 Dec 2026 (James): run below the widened barrel (underside about y 1.74 on its centreline),
# rise less from the turbine outlets and enter the smokebox further forward. The left riser
# goes further still to pass ahead of the native air crossover (z 8.88..9.04).
EXHAUST_RUN_X, EXHAUST_RUN_Y = 0.20, 1.56  # inboard of the spring leaves
EXHAUST_RISER_Z = {1: 8.98, -1: 9.15}  # keyed by side, right then left
BUILD = ROOT.parent / 'build' / 'turbine-steam-route'

# S282 car-space bounds from the private B99 LMS LOD0 export. These are an
# intentionally conservative screen for the straight pipe runs and risers.
APPLIANCES = {
    'right reservoir': ((0.573, 1.612, 6.935), (1.017, 2.197, 8.948)),
    'left reservoir': ((-1.017, 1.612, 6.935), (-0.573, 2.197, 8.948)),
    'right lubricator': ((1.007, 1.603, 8.667), (1.177, 2.008, 8.946)),
    'pump inlet': ((0.518, 1.725, 8.499), (0.963, 2.434, 10.149)),
    'pump outlet': ((0.548, 1.155, 8.929), (0.816, 1.849, 10.003)),
    'left air crossover': ((-0.817, 1.742, 8.883), (-0.147, 1.889, 9.044)),
    'air pump': ((0.212, 1.042, 9.906), (0.762, 1.977, 10.478)),
}


def sockets():
    source = ROOT / 'models' / 's282_turbine_drive.blend'
    with bpy.data.libraries.load(str(source)) as (available, imported):
        imported.objects = [name for name in available.objects if name.startswith(('Forward ', 'Reverse '))
                            and ('inlet' in name or 'exhaust outlet' in name)]
    result = {}
    for obj in imported.objects:
        face = Vector(obj['Socket face (S282 car metres)'])
        face.z -= DRIVER_SETBACK
        result[obj.name] = (face, Vector(obj['Socket axis']))
        bpy.data.objects.remove(obj)
    for data in list(bpy.data.meshes):
        if data.users == 0:
            bpy.data.meshes.remove(data)
    assert len(result) == 7
    return result


def rounded(points, trim):
    points = [Vector(p) for p in points]
    result = [points[0]]
    for a, b, c in zip(points, points[1:], points[2:]):
        inset = min(trim, (a-b).length * 0.40, (c-b).length * 0.40)
        start = b + (a-b).normalized() * inset
        finish = b + (c-b).normalized() * inset
        result.extend((1 - t)**2 * start + 2*t*(1 - t)*b + t*t*finish
                      for t in (i/10 for i in range(11)))
    result.append(points[-1])
    return result


def tube(name, path, radius, wall, group, finish, *, sides=20):
    """Sweep a tube with a transported ring frame. A missing wall makes a solid."""
    rings = (radius,) if wall is None else (radius, radius - wall)
    step = len(rings)*sides
    verts = []
    normal = Vector((1, 0, 0))
    for i, centre in enumerate(path):
        tangent = (path[min(i+1, len(path)-1)] - path[max(i-1, 0)]).normalized()
        normal = (normal - tangent * normal.dot(tangent)).normalized()
        if normal.length < 0.9:
            normal = tangent.cross(Vector((0, 1, 0))).normalized()
        side = tangent.cross(normal)
        for r in rings:
            for s in range(sides):
                a = math.tau * s / sides
                verts.append(centre + r * (normal * math.cos(a) + side * math.sin(a)))
    faces = []
    for ring in range(len(path)-1):
        for shell in range(len(rings)):
            base = ring*step+shell*sides
            for s in range(sides):
                n = (s+1) % sides
                faces.append((base+s, base+n, base+n+step, base+s+step))
    shell_faces = len(faces)
    for base in (0, (len(path)-1)*step):
        if wall is None:
            faces.append(tuple(range(base, base+sides)))
        else:
            for s in range(sides):
                n = (s+1)%sides
                faces.append((base+s, base+n, base+n+sides, base+s+sides))
    obj = mesh(name, verts, faces, finish, group)
    for polygon in obj.data.polygons[:shell_faces]:
        polygon.use_smooth = True
    return obj


def station_samples(path):
    return [a.lerp(b, i/count) for a, b in zip(path, path[1:])
            for count in [max(1, math.ceil((b-a).length / 0.02))] for i in range(count)] + [path[-1]]


def distance_to_box(point, low, high):
    return math.sqrt(sum(max(0, a-x, x-b)**2 for x, a, b in zip(point, low, high)))


def feed_waypoints(start, name):
    if name.startswith('Reverse'):
        return [start, start + Vector((0, 0.23, 0)), (-0.96, 2.47, start.z+0.14),
                (-0.96, 2.51, start.z+0.54), (-0.96, 2.51, HEADER_Z)]
    index = int(name[-1])
    lane = 0.935 if index % 2 else 1.061
    tier = 2.64 if index < 3 else 2.51
    return [start, start + Vector((0, 0.21, 0)), (start.x, tier-0.095, start.z+0.025),
            (lane, tier, start.z+0.15), (lane, tier, start.z+0.48), (lane, tier, HEADER_Z)]


def exhaust_waypoints(start, right):
    side = 1 if right else -1
    x, y, riser = side*EXHAUST_RUN_X, EXHAUST_RUN_Y, EXHAUST_RISER_Z[side]
    return [start, (start.x, start.y, start.z+0.04), (start.x, y, start.z+0.26),
            (start.x, y, start.z+0.50), (x, y, 6.15), (x, y, 8.60), (x, y, riser),
            (x, 2.16, riser)]


def flange(name, p, axis, radius, wall, length, group, finish):
    return revolved(name, p, axis, [(0, radius), (length, radius), (length, radius-wall),
                                    (0, radius-wall)], finish, group, sides=28, bore=True)


def build(ports, lines, smoke, details, dark, joint):
    routes = {}
    for name, (start, direction) in sorted(ports.items()):
        live = 'inlet' in name
        right = name.startswith('Forward')
        radius = (0.041 if right else 0.045) if live else (0.120 if right else 0.080)
        path = rounded(feed_waypoints(start, name) if live else exhaust_waypoints(start, right),
                       0.105 if live else 0.20)
        assert (path[0] - start).length < 1e-6 and (path[1] - start).normalized().dot(direction) > 0.999
        obj = tube(name + (' feed' if live else ' duct'), path, radius, 0.008 if live else 0.012,
                   lines, dark, sides=20 if live else 32)
        obj['Upstream face (car metres)'] = tuple(path[0])
        obj['Downstream face (car metres)'] = tuple(path[-1])
        flange(name + ' flange', start, 1 if live else 2, radius + 0.011, 0.021, 0.020, details, joint)
        if live:
            x, y, z = path[-1]
            # One valve chest per outlet. The internal cross header feeds both banks.
            block(name + ' valve chest', (x-0.057, x+0.057), (y-0.05, y+0.05),
                  (z, z+0.14), joint, smoke)
            tube(name + ' header branch', [path[-1]+Vector((0, 0, 0.12)), Vector((x, y, 9.40)),
                                         Vector((x, 2.575, 9.48))], radius, 0.008, smoke, dark)
            for support_z in (5.66, 7.68):
                flange(name + f' strap at {support_z:.2f}', (x, y, support_z), 2, radius+0.009,
                       0.012, 0.034, details, joint)
        else:
            for z in (7.02, 8.02):
                flange(name + f' clamp at {z:.2f}',
                       (EXHAUST_RUN_X if right else -EXHAUST_RUN_X, EXHAUST_RUN_Y, z), 2,
                       radius+0.014, 0.016, 0.055, details, joint)
        routes[name] = (path, radius)
    revolved('Superheater cross header', (0, 2.575, 9.48), 0, [(-1.08, 0.056), (-1.04, 0.068),
             (1.10, 0.068), (1.14, 0.056)], dark, smoke)
    block('Smokebox exhaust collector', (-0.40, 0.40), (2.16, 2.38), (8.85, 9.26), dark, smoke, 0.037)
    tube('Collector to blast nozzle plenum', rounded([(0, 2.35, 9.04), (0, 2.55, 9.04),
         (0, 2.77, 9.75), (0, 2.99, 9.75)], 0.21), 0.159, 0.014, smoke, dark, sides=32)
    block('Four-nozzle insert for native stack', (-0.218, 0.218), (2.97, 3.075), (9.56, 9.94), dark, smoke)
    for x in (-0.106, 0.106):
        for z in (9.654, 9.846):
            flange(f'Blast nozzle {x:+.3f} {z:.3f}', (x, 3.072, z), 1, 0.068, 0.012, 0.13, smoke, joint)
    return routes


def validate(routes, groups):
    samples = {name: (station_samples(path), radius) for name, (path, radius) in routes.items()}
    margins = []
    for name, (points, r) in samples.items():
        for obstacle, (low, high) in APPLIANCES.items():
            margin = min(distance_to_box(p, low, high) for p in points) - r - 0.01
            margins.append((margin, name, obstacle))
    closest = min(margins)
    assert closest[0] > 0, closest
    live = [(name, points, r) for name, (points, r) in samples.items() if 'inlet' in name]
    gap = min((min((a-b).length for a in points for b in other_points)-r-other_r, name, other)
              for i, (name, points, r) in enumerate(live) for other, other_points, other_r in live[i+1:])
    assert gap[0] > 0.005, gap
    graph = bpy.context.evaluated_depsgraph_get()
    count = 0
    wheel_margin = float('inf')
    for group in groups:
        for obj in group.objects:
            final = obj.evaluated_get(graph)
            data = final.to_mesh()
            bm = bmesh.new()
            bm.from_mesh(data)
            assert all(e.is_manifold for e in bm.edges) and bm.calc_volume(signed=True) > 0, obj.name
            bm.free()
            if 'exhaust outlet' in obj.name and obj.name.endswith(('duct', 'flange')):
                data.calc_loop_triangles()
                vertices = [(-v.co.y, v.co.z, v.co.x) for v in data.vertices]
                for tri in data.loop_triangles:
                    face = [vertices[i] for i in tri.vertices]
                    x = [p[0] for p in face]
                    if any(min(x) <= high and max(x) >= low for low, high in ((-0.915, -0.700), (0.700, 0.915))):
                        wheel_margin = min(wheel_margin, *(axle_clearance(face, z - DRIVER_SETBACK) - radius
                                                          for z, radius in zip(DRIVER_CENTRES, DRIVER_ENVELOPES)))
            final.to_mesh_clear()
            count += 1
    assert wheel_margin > 0, f'Exhaust approaches provisional driver flange by {wheel_margin:.4f} m'
    print(f'{count} closed meshes; seven aligned source faces. Appliance margin {closest}; live feed gap {gap}.')
    print(f'Minimum exhaust clearance to provisional driver flange envelope: {wheel_margin:.4f} m.')


def preview():
    """Preview the pipes against the shifted original drive kit, locally."""
    context = collection('Local turbine drive context')
    with bpy.data.libraries.load(str(ROOT / 'models' / 's282_turbine_drive.blend')) as (available, imported):
        imported.collections = [name for name in available.collections if name[:2] in ('01','02','03')]
    for group in imported.collections:
        context.children.link(group)
        for obj in group.objects:
            obj.location.x += 5.52605 - DRIVER_SETBACK
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new('Studio world')
    scene.world.color = (0.29, 0.29, 0.29)
    for name, xyz, watts in (('Key', (7, -3, 6), 1300), ('Fill', (6, 4, 5), 900), ('Rim', (3, -1, 4), 600)):
        data = bpy.data.lights.new(name, 'AREA')
        data.energy, data.size = watts, 5
        light = bpy.data.objects.new(name, data)
        context.objects.link(light)
        light.location = xyz
        point_at(light, (6.8, 0, 1.95))
    data = bpy.data.cameras.new('Right steam route')
    data.type, data.ortho_scale = 'ORTHO', 7.35
    camera = bpy.data.objects.new('Right steam route', data)
    context.objects.link(camera)
    camera.location = (10.2, -9.5, 5.2)
    point_at(camera, (6.78, 0, 1.9))
    scene.camera = camera
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 18
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1240, 600
    scene.render.resolution_percentage = 100
    BUILD.mkdir(parents=True, exist_ok=True)
    scene.render.filepath = str(BUILD / 'steam-route.png')
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene['Coordinates'] = 'S282 car origin, Blender uses forward, left, up'
    scene['Trial driver setback (m)'] = DRIVER_SETBACK
    lines = collection('01 Live feeds and exhaust runs')
    smoke = collection('02 Smokebox headers and four-nozzle insert')
    details = collection('03 Flanges and clamps')
    dark = material('Dark pipe steel', (0.071, 0.091, 0.101), 0.56, 0.34)
    joint = material('Machined fittings', (0.16, 0.172, 0.176), 0.58, 0.34)
    routes = build(sockets(), lines, smoke, details, dark, joint)
    validate(routes, (lines, smoke, details))
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                space = area.spaces.active
                space.region_3d.view_location = blender_point((0, 2.1, 6.88))
                space.region_3d.view_rotation = Vector((-3.4, 9.5, -3.2)).to_track_quat('-Z', 'Y')
                space.region_3d.view_distance = 7.0
                space.overlay.show_floor = False
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'models' / 's282_turbine_steam_route.blend'), compress=True)
    if '--preview' in sys.argv:
        preview()


if __name__ == '__main__':
    main()
