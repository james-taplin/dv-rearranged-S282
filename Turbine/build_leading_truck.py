"""Author the leading truck structure and optionally fit it with local DV exports."""

import math
import sys
from collections import defaultdict
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from build_drive import (blender_point, block, collection, extrusion, material,
                         mesh, point_at, revolved)


RADIUS = 0.375
PITCH = 1.11
PIVOT_Z = 9.51
AXLES = (PITCH, 0.0, -PITCH)
PILOT_BEAM_Z = 11.23
# 7 Dec 2026 (James): a broad top cover on both trucks. The flat plate's half length is also the
# radius of the body's pivot drum, so the drum meets both edges where the slopes start.
PIVOT_DRUM_RADIUS = .36
COVER_REACH = .72  # where the sloped plates land on the side frames
DONOR_REAR_JOURNAL_Z = -0.995
DONOR_TENDER_AXLE_Y = 0.456
BUILD = ROOT.parent / 'build' / 'turbine-leading-truck'


def marker(group, name, point, pivot_z=PIVOT_Z):
    obj = bpy.data.objects.new(name, None)
    group.objects.link(obj)
    obj.empty_display_type = 'PLAIN_AXES'
    obj.empty_display_size = 0.12
    obj.location = blender_point(point)
    obj['S282 car coordinates'] = (*point[:2], point[2] + pivot_z)
    return obj


def structure(group, guides, cast, steel):
    # The native journal and springs sit on the outside of the wheelsets.
    # Draw the side casting down to those seats between its tapered ends.
    outline = [(0.53, -1.34), (0.50, -1.24), (0.50, -0.98), (0.55, -0.83),
               (0.59, -0.33), (0.50, -0.16), (0.50, 0.16), (0.59, 0.33),
               (0.55, 0.83), (0.50, 0.98), (0.50, 1.24), (0.53, 1.34),
               (0.64, 1.37), (0.72, 1.19), (0.75, 0.43), (0.77, 0.19),
               (0.77, -0.19), (0.75, -0.43), (0.72, -1.19), (0.64, -1.37)]
    for side, label in ((-1, 'Left'), (1, 'Right')):
        extrusion(f'{label} three-axle side frame', outline, *sorted((0.897 * side, 1.122 * side)),
                  cast, group, 0.022)
        block(f'{label} bolster riser', tuple(sorted((0.897 * side, 1.122 * side))),
              (0.72, 0.847), (-0.21, 0.21), cast, group)

    pivot_bolster(group, cast, steel, 1.072, .80, .875, .235, .925)
    top_cover(group, cast, 1.122, .878, .928, .730, .790)
    marker(guides, 'Native leading bogie pivot datum', (0, 0, 0))
    marker(guides, 'Bolster bearing face', (0, 0.925, 0))
    for label, z in (('Forward', 0.56), ('Rear', -0.56)):
        block(f'{label} transverse frame tie', (-1.057, 1.057), (0.557, 0.666),
              (z - 0.048, z + 0.048), cast, group)
    for index, z in enumerate(AXLES, 1):
        axle = marker(guides, f'Native wheelset {index} datum', (0, RADIUS, z))
        shaft = revolved(f'Wheelset {index} journal shaft', (0, RADIUS, z), 0,
                         [(-0.994, 0.066), (-0.961, 0.079), (-0.761, 0.079),
                          (-0.722, 0.066), (0.722, 0.066), (0.761, 0.079),
                          (0.961, 0.079), (0.994, 0.066)], steel, group, sides=20)
        # Keep an axle-local origin so this shaft can turn with its native wheels.
        for vertex in shaft.data.vertices:
            vertex.co -= axle.location
        shaft.parent = axle


def pivot_bolster(group, cast, steel, width, bottom, top, depth, rim):
    # Split the crossbeam around a bored cup. A body-mounted pin remains
    # engaged under vertical travel without touching either side of the bore.
    for sign, label in ((-1, 'Left'), (1, 'Right')):
        block(label + ' pivot bolster arm', sorted((sign*.158, sign*width)),
              (bottom, top), (-depth, depth), cast, group, .019)
    revolved('Bored bolster centre bearing', (0, 0, 0), 1,
             [(bottom-.024, .174), (bottom-.004, .214), (top-.012, .214),
              (top+.008, .190), (rim-.012, .180), (rim, .174),
              (rim, .134), (bottom-.024, .134)], steel, group, sides=40, bore=True)


def top_cover(group, cast, width, bottom, top, seat_bottom, seat_top):
    """Flat plate across the bolster, bored for the pivot pin, with a slope down to each end."""
    flat, bore = PIVOT_DRUM_RADIUS, .14
    angles = sorted({math.tau*i/64 for i in range(64)} |
                    {math.atan2(z, x) % math.tau for x in (-width, width) for z in (-flat, flat)})
    points = []
    for angle in angles:
        c, s = math.cos(angle), math.sin(angle)
        edge = min(width/max(abs(c), 1e-9), flat/max(abs(s), 1e-9))
        for reach, y in ((bore, bottom), (edge, bottom), (edge, top), (bore, top)):
            points.append((reach*c, y, reach*s))
    faces = []
    for i in range(len(angles)):
        a, b = 4*i, 4*((i+1) % len(angles))
        faces.extend(((a+3, b+3, b+2, a+2), (a, a+1, b+1, b), (a+1, a+2, b+2, b+1), (a, b, b+3, a+3)))
    mesh('Bogie top cover plate', points, faces, cast, group)
    for sign, label in ((1, 'Forward'), (-1, 'Rear')):
        slope = [(bottom, sign*(flat-.012)), (top, sign*(flat-.012)),
                 (seat_top, sign*COVER_REACH), (seat_bottom, sign*COVER_REACH)]
        extrusion(f'{label} bogie cover slope', slope, -width, width, cast, group, .012)


def read_obj(path):
    vertices, faces = [], []
    with path.open(encoding='utf-8-sig') as input_file:
        for line in input_file:
            if line.startswith('v '):
                x, y, z = map(float, line.split()[1:4])
                vertices.append((-x, y, z))  # AssetStudio reflects X.
            elif line.startswith('f '):
                faces.append(tuple(int(token.split('/')[0]) - 1 for token in line.split()[1:])[::-1])
    if not vertices or not faces:
        raise ValueError(f'No geometry in {path}')
    return vertices, faces


def islands(vertices, faces):
    """Join position-coincident OBJ seam vertices for component selection only."""
    parent = list(range(len(vertices)))

    def find(index):
        while parent[index] != index:
            index, parent[index] = parent[index], parent[parent[index]]
        return index

    placed = {}
    for index, point in enumerate(vertices):
        key = tuple(round(value, 4) for value in point)
        parent[index] = find(placed.setdefault(key, index))
    for first, *rest in faces:
        for index in rest:
            parent[find(index)] = find(first)
    groups = defaultdict(list)
    for face in faces:
        groups[find(face[0])].append(face)
    for group in groups.values():
        indices = sorted(set(index for face in group for index in face))
        index_map = {old: new for new, old in enumerate(indices)}
        points = [vertices[i] for i in indices]
        low, high = [tuple(fn(axis) for axis in zip(*points)) for fn in (min, max)]
        yield points, [tuple(index_map[i] for i in face) for face in group], low, high


def native_part(group, name, donor, transform, finish):
    points, faces = donor[:2]
    return mesh(name, [transform(*p) for p in points], faces, finish, group)


def fit_native(group, guides, native, lod, cast, wheels, steel, *, axles=AXLES, radius=RADIUS,
               wheel_name='s282_wheels_front', native_radius=0.355, seat_shift=0.221, spring_shift=0.205):
    suffix = '_LOD1' if lod == 1 else ''
    wheel = read_obj(native / f'{wheel_name}{suffix}.obj')
    wheel_scale = radius / native_radius
    flange = max(math.hypot(y, z) for _, y, z in wheel[0]) * wheel_scale
    assert radius < flange < radius + 0.05
    donor_frame = list(islands(*read_obj(native / f'bogie2_LOD{lod}.obj')))
    journals = [p for p in donor_frame if p[3][2] < -0.81 and min(abs(p[2][0]), abs(p[3][0])) > 0.90]
    springs = [p for p in donor_frame if abs(p[3][2] - p[2][2] - 0.16) < 0.02
               and p[3][1] - p[2][1] > 0.25 and min(abs(p[2][0]), abs(p[3][0])) > 1.0]
    seats = [p for p in donor_frame if p[2][1] > 0.64 and p[3][1] < 0.70 and p[3][0] < 0.24]
    shoes = [p for p in islands(*read_obj(native / 's282_brake_shoes.obj')) if 0.36 < p[2][2] < 0.37]
    if (len(journals), len(springs), len(seats), len(shoes)) != (2, 4, 1, 2):
        raise ValueError(f'LOD{lod}: native axlebox, spring, pivot or brake inventory differs')

    native_part(group, 'Native tender pivot ring', seats[0], lambda x, y, z: (x, y + seat_shift, z), steel)
    for index, z in enumerate(axles, 1):
        axle = guides.objects[f'Native wheelset {index} datum']
        wheelset = native_part(group, f'Native S282 wheelset {index}', wheel,
                               lambda x, y, local_z: (x, y * wheel_scale, local_z * wheel_scale), wheels)
        wheelset.parent = axle
        for j, donor in enumerate(journals, 1):
            native_part(group, f'Native axlebox {index}.{j}', donor,
                        lambda x, y, local_z: (x, y + radius - DONOR_TENDER_AXLE_Y,
                                               z + local_z - DONOR_REAR_JOURNAL_Z), cast)
        for j, donor in enumerate(springs, 1):
            native_part(group, f'Native spring {index}.{j}', donor,
                        lambda x, y, local_z: (x, y + spring_shift, z + local_z), steel)
        for j, donor in enumerate(shoes, 1):
            # The donor is the original driver-3 shoe. Its driver axis is at
            # z = 4.7495 - 4.88 in the body mesh, and y = 0.7121.
            native_part(group, f'Native brake shoe {index}.{j}', donor,
                        lambda x, y, local_z: (x, radius + (y - 0.7121) * radius / 0.7121,
                                               z + (local_z + 0.1305) * radius / 0.7121), cast)
    return flange


def checked_mesh_points(group, native_group):
    graph = bpy.context.evaluated_depsgraph_get()
    points = []
    triangles = 0
    for part in (*group.objects, *native_group.objects):
        evaluated = part.evaluated_get(graph)
        data = evaluated.to_mesh()
        data.calc_loop_triangles()
        if part in group.objects.values():
            editable = bmesh.new()
            editable.from_mesh(data)
            assert all(edge.is_manifold for edge in editable.edges), part.name
            assert editable.calc_volume(signed=True) > 0, part.name
            editable.free()
            triangles += len(data.loop_triangles)
        for vertex in data.vertices:
            point = evaluated.matrix_world @ vertex.co
            points.append((-point.y, point.z, point.x))
        evaluated.to_mesh_clear()
    assert len([part for part in native_group.objects if part.name.startswith('Native S282 wheelset')]) == 3
    return points, triangles


def measure(group, native_group, flange):
    points, triangles = checked_mesh_points(group, native_group)
    assert PITCH - 2 * flange > 0.25
    assert min(0.80 - (RADIUS + flange), 0.897 - 0.807) > 0.01
    yaw = math.radians(6)
    # Conservative upper bound over all triangles and all yaw angles in ±6°.
    # cos(yaw) is between cos(6°) and one, and |sin| never exceeds sin(6°).
    front = max(max(z, z * math.cos(yaw)) + abs(x) * math.sin(yaw) for x, _, z in points)
    rear = min(min(z, z * math.cos(yaw)) - abs(x) * math.sin(yaw) for x, _, z in points)
    clear = PILOT_BEAM_Z - (PIVOT_Z + front)
    assert clear > 0.10, clear
    print(f'{len(group.objects)} closed authored parts, {triangles} authored triangles. '
          f'{len(native_group.objects)} reused meshes. Native flange radius {flange:.4f} m.')
    print(f'Conservative ±6° pilot margin {clear:.3f} m. Rear envelope car z ≥ {PIVOT_Z + rear:.3f} m.')


def preview(output, *, scale=4.15):
    scene = bpy.context.scene
    setup = collection('Preview lighting and camera')
    scene.world = bpy.data.worlds.new('Studio world')
    scene.world.color = (0.25, 0.25, 0.25)
    for name, location, watts in (('Key', (1.8, -2.8, 4.5), 500), ('Fill', (-1.3, 2.7, 3.4), 390),
                                  ('Rim', (-3.5, -0.6, 2.4), 250)):
        lamp = bpy.data.lights.new(name, 'AREA')
        lamp.energy, lamp.shape, lamp.size = watts, 'DISK', 3.5
        obj = bpy.data.objects.new(name, lamp)
        setup.objects.link(obj)
        obj.location = location
        point_at(obj, (0, 0, 0.42))
    lens = bpy.data.cameras.new('Truck fit')
    lens.type, lens.ortho_scale = 'ORTHO', scale
    camera = bpy.data.objects.new('Truck fit', lens)
    setup.objects.link(camera)
    camera.location = (3.1, -5.3, 2.6)
    point_at(camera, (0, 0, 0.43))
    scene.camera = camera
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1100, 720
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(output)
    bpy.ops.render.render(write_still=True)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene['S282 car-space origin z (m)'] = PIVOT_Z
    scene['Reuse'] = 'Native S282 front wheelsets and brake shoes, S282B axleboxes, springs and pivot ring'
    group = collection('Authored three-axle structure')
    guides = collection('Native mounting and axle datums')
    cast = material('Painted cast steel', (0.071, 0.087, 0.091), 0.4, 0.41)
    steel = material('Dark machined steel', (0.124, 0.139, 0.146), 0.60, 0.36)
    structure(group, guides, cast, steel)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                space = area.spaces.active
                space.region_3d.view_location = (0, 0, 0.43)
                space.region_3d.view_distance = 4.3
                space.region_3d.view_rotation = Vector((-3.1, 5.3, -2.17)).to_track_quat('-Z', 'Y')
                space.overlay.show_floor = False
    bpy.context.preferences.filepaths.save_version = 0
    output = ROOT / 'models' / 's282_turbine_leading_truck.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(output), compress=True)
    if '--fit' in sys.argv:
        index = sys.argv.index('--fit')
        native = Path(sys.argv[index + 1]).resolve()
        wheels = material('Native wheel and tread preview', (0.16, 0.176, 0.181), 0.7, 0.36)
        for lod in (0, 1):
            fitted = collection(f'Local native S282 fit LOD{lod}')
            flange = fit_native(fitted, guides, native, lod, cast, wheels, steel)
            measure(group, fitted, flange)
            if lod == 0:
                preview(BUILD / 'leading-truck.png')
                bpy.ops.wm.save_as_mainfile(filepath=str(BUILD / 'leading-truck-native-fit.blend'), compress=True)
            for obj in list(fitted.objects):
                bpy.data.objects.remove(obj, do_unlink=True)
            bpy.data.collections.remove(fitted)


if __name__ == '__main__':
    main()
