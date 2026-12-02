"""Author the S282 turbine drive in Blender. The ledger documents the fit datum."""

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parent
DRIVER_CENTRES = (8.0019, 6.3026, 4.7495, 3.1960)
DRIVER_Y = 0.7121
CENTRE = (DRIVER_CENTRES[1] + DRIVER_CENTRES[2]) / 2
DRIVE_AXLES = tuple(z - CENTRE for z in DRIVER_CENTRES[1:3])
SHAFT_Y = 1.488
AXLE_ENVELOPE_R = 0.106


def blender_point(point):
    """Car (right, up, forward) to Blender (forward, left, up)."""
    x, y, z = point
    return z, -x, y


def collection(name):
    result = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(result)
    return result


def material(name, color, metal, roughness):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metal
    shader.inputs["Roughness"].default_value = roughness
    return result


def mesh(name, points, faces, finish, group):
    data = bpy.data.meshes.new(name)
    data.from_pydata([blender_point(p) for p in points], [], faces)
    editable = bmesh.new()
    editable.from_mesh(data)
    bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
    editable.to_mesh(data)
    editable.free()
    part = bpy.data.objects.new(name, data)
    group.objects.link(part)
    data.materials.append(finish)
    return part


def extrusion(name, outline, low_x, high_x, finish, group, edge):
    """Extrude a Y/Z outline across the frame and round the casting edges."""
    count = len(outline)
    points = [(x, y, z) for x in (low_x, high_x) for y, z in outline]
    faces = [tuple(range(count)), tuple(range(count, 2 * count))]
    faces += [(i, (i + 1) % count, (i + 1) % count + count, i + count)
              for i in range(count)]
    part = mesh(name, points, faces, finish, group)
    bevel = part.modifiers.new("Rounded casting edges", "BEVEL")
    bevel.width = edge
    bevel.segments = 3
    bevel.harden_normals = True
    normals = part.modifiers.new("Weighted casting normals", "WEIGHTED_NORMAL")
    normals.keep_sharp = True
    return part


def block(name, x, y, z, finish, group, edge=0.012):
    return extrusion(name, [(y[0], z[0]), (y[1], z[0]), (y[1], z[1]), (y[0], z[1])],
                     *x, finish, group, edge)


def revolved(name, origin, axis, profile, finish, group, sides=48, bore=False):
    """Revolve axial station and radius pairs. A closed profile leaves an open bore."""
    points = []
    for station, radius in profile:
        for i in range(sides):
            angle = math.tau * i / sides
            point = list(origin)
            point[axis] += station
            point[(axis + 1) % 3] += radius * math.cos(angle)
            point[(axis + 2) % 3] += radius * math.sin(angle)
            points.append(point)
    faces = []
    for ring in range(len(profile) if bore else len(profile) - 1):
        next_ring = (ring + 1) % len(profile)
        for i in range(sides):
            j = (i + 1) % sides
            faces.append((ring * sides + i, ring * sides + j,
                          next_ring * sides + j, next_ring * sides + i))
    if not bore:
        faces.extend([tuple(range(sides)), tuple(range(len(points) - sides, len(points)))])
    part = mesh(name, points, faces, finish, group)
    for face in part.data.polygons:
        face.use_smooth = sides > 6 and len(face.vertices) == 4 and (
            abs(profile[face.index // sides][0] - profile[(face.index // sides + 1) % len(profile)][0]) > 0.001
        )
    return part


def bolts(name, x, y, z, pitch_radius, size, direction, count, group, finish):
    for i in range(count):
        a = math.tau * (i + 0.5) / count
        revolved(f"{name} {i + 1:02}", (x, y + pitch_radius * math.cos(a), z + pitch_radius * math.sin(a)),
                 0, [(0, size), (direction * 0.018, size), (direction * 0.022, size * 0.82)],
                 finish, group, sides=6)


def port(name, origin, axis, inside, flare, length, group, finish):
    body = revolved(name, origin, axis, [(0, flare * 0.78), (length * 0.65, flare * 0.78),
                                         (length * 0.71, flare), (length, flare),
                                         (length, inside), (0, inside)],
                    finish, group, sides=32, bore=True)
    centre = list(origin)
    centre[axis] += length
    body['Socket face (S282 car metres)'] = (centre[0], centre[1], centre[2] + CENTRE)
    body['Socket axis'] = tuple(float(i == axis) for i in range(3))
    return body


def build_drive(gear, ahead, reverse, paint, edge, steel):
    lower = [(0.885, -0.91), (0.885, 0.91), (1.02, 0.99), (1.20, 0.96),
             (1.48, 0.37), (1.56, 0.22), (1.56, -0.22), (1.48, -0.37),
             (1.20, -0.96), (1.02, -0.99)]
    extrusion("Reduction gear main casing", lower, -0.374, 0.374, paint, gear, 0.044)
    upper = [(1.30, -0.42), (1.30, 0.42), (1.55, 0.31), (1.67, 0.18),
             (1.67, -0.18), (1.55, -0.31)]
    extrusion("High-speed gear cover", upper, -0.49, 0.49, paint, gear, 0.035)
    block("Upper cover joint strip", (-0.477, 0.477), (1.312, 1.343), (-0.43, 0.43), edge, gear)
    block("Gear oil sump", (-0.26, 0.26), (0.685, 0.91), (-0.40, 0.40), paint, gear, 0.04)
    block("Sump service cover", (-0.22, 0.22), (0.662, 0.69), (-0.32, 0.32), edge, gear)
    for z, name in zip(DRIVE_AXLES, ("Driver 2", "Driver 3")):
        revolved(f"{name} final-drive housing", (0, DRIVER_Y, z), 0,
                 [(-0.442, 0.176), (-0.413, 0.208), (-0.34, 0.208),
                  (-0.31, 0.236), (0.31, 0.236), (0.34, 0.208),
                  (0.413, 0.208), (0.442, 0.176), (0.442, 0.134), (-0.442, 0.134)],
                 paint, gear, bore=True)
        for side in (-1, 1):
            revolved(f"{name} {'right' if side > 0 else 'left'} cup cover", (0, DRIVER_Y, z), 0,
                     [(side * 0.425, 0.192), (side * 0.462, 0.192), (side * 0.485, 0.167),
                      (side * 0.485, 0.125), (side * 0.425, 0.125)], edge, gear, bore=True)
    for z, name in ((0.56, "Forward"), (-0.56, "Rear")):
        block(f"{name} frame crossmember", (-0.512, 0.512), (1.33, 1.44), (z - 0.065, z + 0.065),
              paint, gear, 0.014)
    for x, z, label in ((-0.34, 0.56, "Forward left"), (0.34, 0.56, "Forward right"),
                        (0, -0.56, "Rear centre")):
        block(f"{label} gearbox mounting foot", (x - 0.11, x + 0.11), (1.305, 1.38),
              (z - 0.12, z + 0.12), edge, gear)

    revolved("Forward turbine cast shell", (0, SHAFT_Y, 0), 0,
             [(0.445, 0.158), (0.525, 0.201), (0.555, 0.282), (0.605, 0.315), (0.665, 0.333),
              (0.915, 0.345), (0.985, 0.328), (1.015, 0.300)], paint, ahead)
    revolved("Forward turbine cover", (0, SHAFT_Y, 0), 0,
             [(0.986, 0.334), (1.018, 0.348), (1.059, 0.342), (1.086, 0.311),
              (1.109, 0.198), (1.118, 0.078)], paint, ahead)
    revolved("Forward casing seam", (0, SHAFT_Y, 0), 0,
             [(1.012, 0.346), (1.036, 0.351), (1.062, 0.347)], edge, ahead)
    bolts("Forward cover bolt", 1.063, SHAFT_Y, 0, 0.310, 0.015, 1, 12, ahead, steel)
    for x, z, name in ((0.69, -0.145, 1), (0.88, -0.145, 2),
                        (0.69, 0.145, 3), (0.88, 0.145, 4)):
        port(f"Forward steam inlet {name}", (x, 1.775, z), 1, 0.032, 0.055, 0.082, ahead, steel)
    port("Forward exhaust outlet", (0.84, 1.513, 0.288), 2, 0.111, 0.147, 0.135, ahead, edge)

    revolved("Reverse clutch housing", (0, SHAFT_Y, 0), 0,
             [(-0.448, 0.181), (-0.53, 0.198), (-0.63, 0.198), (-0.659, 0.184)], paint, reverse)
    revolved("Reverse turbine cast shell", (0, SHAFT_Y, 0), 0,
             [(-0.634, 0.186), (-0.687, 0.229), (-0.746, 0.249), (-0.896, 0.248),
              (-0.939, 0.228)], paint, reverse)
    revolved("Reverse turbine cover", (0, SHAFT_Y, 0), 0,
             [(-0.901, 0.248), (-0.934, 0.259), (-0.966, 0.256), (-0.993, 0.228),
              (-1.017, 0.151), (-1.023, 0.056)], paint, reverse)
    revolved("Reverse casing seam", (0, SHAFT_Y, 0), 0,
             [(-0.931, 0.259), (-0.951, 0.264), (-0.971, 0.258)], edge, reverse)
    bolts("Reverse cover bolt", -0.974, SHAFT_Y, 0, 0.229, 0.014, -1, 8, reverse, steel)
    port("Reverse steam inlet", (-0.806, 1.704, -0.074), 1, 0.036, 0.061, 0.081, reverse, steel)
    port("Reverse exhaust outlet", (-0.819, 1.50, 0.206), 2, 0.069, 0.106, 0.106, reverse, edge)


def validate(groups):
    graph = bpy.context.evaluated_depsgraph_get()
    parts = [part for group in groups for part in group.objects]
    vertices = []
    triangles = 0
    closest = float('inf')
    for part in parts:
        final = part.evaluated_get(graph)
        data = final.to_mesh()
        data.calc_loop_triangles()
        triangles += len(data.loop_triangles)
        editable = bmesh.new()
        editable.from_mesh(data)
        assert all(e.is_manifold for e in editable.edges), part.name
        assert editable.calc_volume(signed=True) > 1e-8, part.name
        assert all(f.calc_area() > 1e-9 for f in editable.faces), part.name
        car_points = [(-v.co.y, v.co.z, v.co.x) for v in data.vertices]
        vertices.extend(car_points)
        for triangle in data.loop_triangles:
            face = [car_points[i] for i in triangle.vertices]
            if min(x for x, _, _ in face) <= 0.513 and max(x for x, _, _ in face) >= -0.513:
                closest = min(closest, *(axle_clearance(face, z) for z in DRIVE_AXLES))
        editable.free()
        final.to_mesh_clear()
    assert len([part for part in parts if 'Socket face (S282 car metres)' in part]) == 7
    assert max(abs(x) for x, _, _ in vertices) < 1.17, "Running-board outer edge"
    assert max(y for _, y, _ in vertices) < 1.91, "Running-board underside"
    assert closest > AXLE_ENVELOPE_R + 0.01, "Middle axle passage"
    print(f"Validated {len(parts)} closed model parts, {triangles} evaluated triangles, 7 socket faces.")
    print(f"Minimum mesh radius at either fixed axle datum: {closest:.3f} m.")


def axle_clearance(face, axle_z):
    """Measure from the axle line to a triangle projected onto its Y/Z plane."""
    points = [Vector((y - DRIVER_Y, z - axle_z)) for _, y, z in face]
    edges = list(zip(points, points[1:] + points[:1]))
    crosses = [a.cross(b) for a, b in edges]
    if abs(sum(crosses)) > 1e-10 and (min(crosses) >= 0 or max(crosses) <= 0):
        return 0.0
    distances = []
    for a, b in edges:
        edge = b - a
        t = max(0.0, min(1.0, -a.dot(edge) / edge.length_squared)) if edge.length_squared else 0.0
        distances.append((a + t * edge).length)
    return min(distances)


def point_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat('-Z', 'Y').to_euler()


def presentation(group):
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new('Studio world')
    scene.world.color = (0.29, 0.29, 0.29)
    for name, location, watts, size in (("Softbox", (1.9, -3, 4), 550, 4.0),
                                        ("Fill", (0, 3, 3), 430, 3.2),
                                        ("Rim", (-3, 0.5, 2.8), 300, 2.7)):
        light = bpy.data.lights.new(name, 'AREA')
        light.energy, light.shape, light.size = watts, 'DISK', size
        obj = bpy.data.objects.new(name, light)
        group.objects.link(obj)
        obj.location = location
        point_at(obj, (0, 0, 1.1))
    for name, location in (("Forward turbine view", (3.6, -4.8, 3.5)),
                           ("Reverse turbine view", (-3.4, 4.7, 3.2))):
        camera = bpy.data.cameras.new(name)
        camera.type, camera.ortho_scale = 'ORTHO', 3.55
        obj = bpy.data.objects.new(name, camera)
        group.objects.link(obj)
        obj.location = location
        point_at(obj, (0, 0, 1.21))
    scene.camera = bpy.data.objects["Forward turbine view"]
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1060, 740
    scene.render.resolution_percentage = 100
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == 'VIEW_3D':
                region = area.spaces.active.region_3d
                region.view_location = (0, 0, 1.21)
                region.view_distance = 4.0
                region.view_rotation = scene.camera.rotation_euler.to_quaternion()
                area.spaces.active.overlay.show_floor = False
                area.spaces.active.shading.color_type = 'MATERIAL'


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = 'METRIC'
    scene['S282 car-space origin z (m)'] = CENTRE
    scene['Source'] = 'Original S282 conversion fit model from Westinghouse reference photographs'
    gear = collection("01 Gearbox and mounts")
    ahead = collection("02 Forward turbine - right")
    reverse = collection("03 Reverse turbine - left")
    guides = collection("Reference - stock axle datums")
    setup = collection("Preview lighting and cameras")
    paint = material("Charcoal cast iron", (0.075, 0.095, 0.103), 0.44, 0.36)
    edge = material("Machined joint and flange", (0.122, 0.139, 0.142), 0.64, 0.34)
    steel = material("Fasteners and collars", (0.243, 0.263, 0.255), 0.67, 0.31)
    ref = material("Axle datum guide", (0.08, 0.22, 0.34), 0.1, 0.54)
    build_drive(gear, ahead, reverse, paint, edge, steel)
    for index, position in enumerate(DRIVER_CENTRES, 1):
        guide = revolved(f"Stock driver {index} - centreline", (0, DRIVER_Y, position - CENTRE), 0,
                         [(-0.86, AXLE_ENVELOPE_R), (0.86, AXLE_ENVELOPE_R)], ref, guides, sides=24)
        guide.display_type = 'WIRE'
        guide.hide_render = True
    presentation(setup)
    validate((gear, ahead, reverse))
    output = ROOT / 'models' / 's282_turbine_drive.blend'
    output.parent.mkdir(parents=True, exist_ok=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(output), compress=True)
    if '--preview' in sys.argv:
        directory = ROOT.parent / 'build' / 'turbine-drive'
        directory.mkdir(parents=True, exist_ok=True)
        for view in ('Forward', 'Reverse'):
            scene.camera = bpy.data.objects[f'{view} turbine view']
            scene.render.filepath = str(directory / f'{view.lower()}.png')
            bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    main()
