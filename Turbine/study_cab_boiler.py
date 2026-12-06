"""Build a local cab and boiler fit study from the existing B99 LMS exports."""

import argparse
import json
import math
import re
import sys
from collections import Counter
from pathlib import Path

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_drive import DRIVER_CENTRES, DRIVER_Y, block, collection, material, mesh, point_at, revolved
from build_exterior_finish import hood
from build_front_services import make_front_services
from build_leading_truck import islands, read_obj
from build_long_body import BODY_DELTA, BUILD, extension_spans, transform_faces
from build_reservoir_mounts import fit_tank, mount


WINDOW_SHIFT = .100
WINDOW_RIM = (
    (.89728, 2.56013), (.97235, 2.44332), (1.07490, 2.40056),
    (1.17745, 2.44332), (1.25253, 2.56013), (1.28001, 2.71971),
    (1.25253, 2.87928), (1.17745, 2.99610), (1.07490, 3.03885),
    (.97235, 2.99610), (.89728, 2.87928), (.86980, 2.71971),
)


def wide_boiler_profile():
    source = (Path(__file__).resolve().parents[1] / 'RearrangedS282' / 'WideBoilerBarrel.cs').read_text()
    constants = {name: float(value) for name, value in
                 re.findall(r'internal const float (\w+) = ([\d.]+)f;', source)}
    stations = re.search(r'TaperStations\s*=\s*\{([^}]+)\}', source).group(1).split(',')
    taper = tuple(constants[name] if name in constants else float(name.removesuffix('f'))
                  for name in map(str.strip, stations))
    return constants['AxisY'], constants['RadialGrowth'], taper


BOILER_AXIS_Y, RADIAL_GROWTH, TAPER_STATIONS = wide_boiler_profile()
REAR_JOIN_Z, FULL_RADIUS_Z = TAPER_STATIONS[0], TAPER_STATIONS[-1]


def load_lod(directory, lod):
    parts = json.loads((directory / f'lms-lod{lod}.json').read_text(encoding='utf-8-sig'))
    return {part['part']: (part['carVertices'], list(zip(*[iter(part['triangles'])] * 3)))
            for part in parts}


def window_vertex(x, y, z):
    return .830 < z < .852 and any(
        abs(abs(x) - px) < .0001 and abs(y - py) < .0001 for px, py in WINDOW_RIM)


def move_window(points, shift):
    moved = [index for index, point in enumerate(points) if window_vertex(*point)]
    assert len({tuple(points[index]) for index in moved}) == 2 * len(WINDOW_RIM)
    return [(x + math.copysign(shift, x), y, z) if window_vertex(x, y, z) else (x, y, z)
            for x, y, z in points]


def grow_shell(x, y, z, growth):
    # Keep the native firebox/cab seam and blend into the full barrel diameter.
    t = min(1.0, max(0.0, (z - REAR_JOIN_Z) / (FULL_RADIUS_Z - REAR_JOIN_Z)))
    radius = math.hypot(x, y - BOILER_AXIS_Y)
    scale = 1 + growth * t * t * (3 - 2 * t) / radius if radius else 1
    return x * scale, BOILER_AXIS_Y + (y - BOILER_AXIS_Y) * scale, z


def donor_shell(body):
    candidates = [(v, f) for v, f, lo, hi in islands(*body)
                  if lo[0] < -.8 and hi[0] > .8 and 1.7 < lo[1] < 1.8
                  and hi[1] > 3.9 and lo[2] < .9 and hi[2] > 10.5]
    assert len(candidates) == 1, len(candidates)
    return candidates[0]


def stretch(geometry, delta, growth=0, advance=0):
    spans = [(a, b, factor * delta / BODY_DELTA) for a, b, factor in extension_spans()]

    def position(x, y, z):
        fitted_z = z + advance - delta + sum(max(0.0, min(z, b) - a) * factor for a, b, factor in spans)
        x, y, _ = grow_shell(x, y, z, growth)
        return Vector((x, y, fitted_z))

    if growth:
        # Add rings through the rear taper even where the donor has long spans.
        spans += [(z, z, 0) for z in TAPER_STATIONS]
    points, faces = [], []
    for polygon in transform_faces(*geometry, spans, position):
        faces.append(tuple(range(len(points), len(points) + len(polygon))))
        points.extend(polygon)
    return points, faces


def bvh(geometry):
    return BVHTree.FromPolygons(*geometry)


def object_bvh(obj, offset=0):
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    points = [evaluated.matrix_world @ v.co for v in evaluated.data.vertices]
    return bvh(([(-p.y + math.copysign(offset, -p.y), p.z, p.x) for p in points],
                [tuple(face.vertices) for face in evaluated.data.polygons]))


def verify_cab(cab, lod):
    points, faces = cab
    candidate = move_window(points, WINDOW_SHIFT)
    original_tree, candidate_tree = bvh(cab), bvh((candidate, faces))
    welded = [tuple(round(value, 5) for value in point) for point in points]
    edges = Counter(tuple(sorted((welded[a], welded[b])))
                    for face in faces for a, b in zip(face, (*face[1:], face[0])))
    perimeter = [(a, b) for (a, b), count in edges.items()
                 if count == 1 and window_vertex(*a) and window_vertex(*b)]
    assert len(perimeter) == 2 * len(WINDOW_RIM), (lod, len(perimeter))
    for side in (-1, 1):
        for original, fitted, y, expected in ((1.0749, 1.1749, 2.79, (False, False)),
                                               (1.0749, 1.1749, 2.42, (False, False)),
                                               (.925, .925, 2.64, (False, True)),
                                               (1.315, 1.315, 2.64, (True, False))):
            before = original_tree.ray_cast((side * original, y, 1.05), (0, 0, -1), .25)[0]
            after = candidate_tree.ray_cast((side * fitted, y, 1.05), (0, 0, -1), .25)[0]
            assert (before is not None, after is not None) == expected, (lod, side, original)
    print(f'LOD{lod} cab: full 12-edge aperture and four front-wall rays per side verified.')


def verify_turbine(parts, steam, brackets, door, lod):
    shell = donor_shell(parts['s282a_body'])
    native, wider = [bvh(stretch(shell, BODY_DELTA, growth)) for growth in (0, RADIAL_GROWTH)]
    references = {'smokebox door': bvh(door)}
    for name in ('s282a_handrail_l', 's282a_handrail_r', 's282a_running_boards'):
        references[name] = bvh(stretch(parts[name], BODY_DELTA))
    for side in ('l', 'r'):
        for index, (v, f, low, high) in enumerate(islands(*parts['s282a_air_tank_' + side])):
            kind = 'stand-off' if low[1] >= 1.998 and high[1] > 2.18 else 'barrel/hardware'
            references[f'tank {side} {kind} {index}'] = bvh(([fit_tank(*p) for p in v], f))
    for obj in (*steam.objects, *brackets.objects):
        references[obj.name] = object_bvh(obj)
    for label, part in references.items():
        counts = (len(native.overlap(part)), len(wider.overlap(part)))
        if any(counts):
            print(f'LOD{lod} shell contact {label}: {counts[0]} -> {counts[1]} triangle pairs')
    for y in (2.4155, 2.575, 2.74):
        hits = [shape.ray_cast((1.2, y, 9.48), (-1, 0, 0), .6)[0] for shape in (native, wider)]
        assert all(hit is not None for hit in hits)
        print(f'LOD{lod} riser station Y={y:.4f}: stock X={hits[0].x:.4f}, wider X={hits[1].x:.4f}')
    for offset in (.03, .04, .05, .06):
        barrels = stand_offs = 0
        for side in ('l', 'r'):
            for verts, faces, low, high in islands(*parts['s282a_air_tank_' + side]):
                fitted = [fit_tank(*pt) for pt in verts]
                shifted = [(x + math.copysign(offset, x), y, z) for x, y, z in fitted]
                contacts = wider.overlap(bvh((shifted, faces)))
                if contacts:
                    if low[1] >= 1.998 and high[1] > 2.18:
                        stand_offs += 1
                    else:
                        barrels += 1
                        if offset == .05:
                            z_values = [shifted[i][2] for _, face in contacts for i in faces[face]]
                            print(f'LOD{lod} {side} 50 mm offset residual contact '
                                  f'Z={min(z_values):.3f}–{max(z_values):.3f}')
        bands = sum(bool(wider.overlap(object_bvh(obj, offset)))
                    for obj in brackets.objects if 'retaining band' in obj.name)
        # Compare the outer foot edge with the narrowest native outer deck edge.
        deck_reserve = 1.1638 - (1.000 + .092 + .022 + offset)
        print(f'LOD{lod} reservoir shift {offset * 1000:.0f} mm: {barrels} barrel, '
              f'{bands} band intersections, {stand_offs}/4 stand-offs seated, '
              f'{deck_reserve * 1000:.0f} mm nominal deck edge reserve')


def make_cab(cab, delta, window_shift, group, paint, trim):
    vertices, faces = cab
    fitted = [(x, y, z - delta) for x, y, z in move_window(vertices, window_shift)]
    mesh('Native exterior cab with moved openings' if window_shift else 'Baseline exterior cab',
         fitted, faces, paint, group)
    # The LMS exterior exports contain the apertures. Use a thin bezel as a
    # placement reference for the independently loaded glazing and frames.
    for side in (-1, 1):
        rim = [(side * (x + window_shift), y, .842 - delta) for x, y in WINDOW_RIM]
        cx, cy = side * (1.07490 + window_shift), 2.799
        out = [(cx + (x - cx) * 1.045, cy + (y - cy) * 1.045, z) for x, y, z in rim]
        points = rim + out
        count = len(rim)
        faces = [(i, (i + 1) % count, count + (i + 1) % count, count + i) for i in range(count)]
        mesh(f'Window frame placement reference {side:+}', points, faces, trim, group)


def fat_layout(parts):
    source = Path(__file__).resolve().parents[1] / 'RearrangedS282'
    profile = (source / 'BodyPhysicsProfile.cs').read_text()
    body_advance = float(re.search(r'FatFellowBodyAdvanceM = ([\d.]+)f', profile).group(1))
    pilot_advance = float(re.search(r'FatFellowPilotAdvanceM = ([\d.]+)f', profile).group(1))
    runtime_delta = float(re.search(r'FatFellowBodyDeltaM = ([\d.]+)f', profile).group(1))
    big_mallet = (source / 'WheelRearranger.BigMallet.cs').read_text()
    scale = float(re.search(r'SimpleSimonDriverScale = ([\d.]+)f', big_mallet).group(1))
    radius = DRIVER_Y * scale
    cylinder_front = max(p[2] for p in parts['s282a_cylinder_l'][0])
    engine_advance = float(re.search(r'FatFellowEngineAdvanceM = ([\d.]+)f', profile).group(1))
    front_offset = cylinder_front * (1 - scale) + engine_advance
    cylinder_lead = float(re.search(r'FatFellowCylinderLeadM = ([\d.]+)f', profile).group(1))
    front_cylinder_offset = front_offset + cylinder_lead
    donor = DRIVER_CENTRES
    front = tuple(front_offset + scale * z for z in donor)
    rear_face = front[-1] - radius - .10
    rear_offset = rear_face - scale * cylinder_front
    rear = tuple(rear_offset + scale * z for z in donor)
    pin = (front[-1] + rear_face) * .5
    trailing = rear[-1] - radius - .355 - .41
    cab_front = trailing - .50
    lead_setback = float(re.search(r'FatFellowLeadingBogieSetbackM = ([.\d]+)f', big_mallet).group(1))
    leading = (10.75 + pilot_advance - lead_setback, 9.45 + pilot_advance - lead_setback)
    assert abs(runtime_delta - (.84021 + body_advance - cab_front)) < .002
    print(f'Fat Fellow car Z in metres, front to rear. Leading {leading}; '
          f'front {front}; hinge {pin:.3f}; rear {rear}; trailing {trailing:.3f}, {trailing - 1:.3f}.')
    coupler_distance = 13.56 + runtime_delta - body_advance + pilot_advance
    print(f'Fat Fellow cab front {cab_front:.3f}; boiler stretch {runtime_delta:.3f}; couplers {coupler_distance:.3f}.')
    angles = tuple(map(math.radians, (-8, -6, -3, 0, 3, 6, 8)))
    lead_pivot = 8.0
    rear_limit = min(lead_pivot + (leading[-1] - .38 - lead_pivot) * math.cos(yaw) - .82 * abs(math.sin(yaw))
                     for yaw in angles)
    cylinder_limit = max(pin + (z * scale + front_cylinder_offset - pin) * math.cos(yaw) - x * math.sin(yaw)
                         for side in ('l', 'r') for x, y, z in parts['s282a_cylinder_' + side][0]
                         for yaw in angles)
    print(f'Fat Fellow sampled lead wheel and cylinder longitudinal margin: {rear_limit - cylinder_limit:.3f} m.')
    return radius, front, rear, pin, leading, trailing, runtime_delta, body_advance, pilot_advance, (front_cylinder_offset, rear_offset)


def wheel_envelope(name, z, radius, group, steel):
    for side in (-1, 1):
        revolved(name + f' {side:+}', (0, radius, z), 0,
                 [(side * .70, radius), (side * .82, radius)], steel, group, sides=48)


def add_sand_dome(parts, delta, growth, group, paint, advance=0):
    station = 7.1785125
    delta_z = -delta + sum(max(0.0, min(station, b) - a) * factor * delta / BODY_DELTA
                           for a, b, factor in extension_spans())
    v, f = parts['s282a_sand_dome']
    mesh('Sand dome fit datum', [(x, y + growth, z + delta_z + advance) for x, y, z in v], f, paint, group)


def make_fat_fellow(parts, door, group, paint, steel, trim):
    radius, front, rear, pin, leading, trailing, delta, advance, pilot_advance, offsets = fat_layout(parts)
    mesh('Widened S282 boiler', *stretch(donor_shell(parts['s282a_body']), delta, RADIAL_GROWTH, advance), paint, group)
    v, f = door
    mesh('Native smokebox door datum', [(x, y, z + advance) for x, y, z in v], f, steel, group)
    mesh('Extended running boards', *stretch(parts['s282a_running_boards'], delta, advance=advance), steel, group)
    add_sand_dome(parts, delta, RADIAL_GROWTH, group, paint, advance)
    pilot_rear, pilot_front = 10.70, 11.35
    extension = pilot_advance - advance
    for name in ('s282a_pilot_frame', 's282a_pilot_tubes'):
        def pilot_position(x, y, z):
            progress = min(1, max(0, (z - pilot_rear) / (pilot_front - pilot_rear)))
            return Vector((x, y, z + advance + progress * extension))

        points, faces = [], []
        for polygon in transform_faces(*parts[name], [(pilot_rear, pilot_front, 0)], pilot_position):
            faces.append(tuple(range(len(points), len(points) + len(polygon))))
            points.extend(polygon)
        mesh(name, points, faces, steel, group)
    v, f = parts['s282a_stack']
    mesh('Native stack fit datum', [(x, y + RADIAL_GROWTH, z + advance) for x, y, z in v], f, paint, group)
    make_cab(parts['s282a_cab'], delta - advance, WINDOW_SHIFT, group, paint, trim)
    for label, bank, offset in zip(('Front engine', 'Rear engine'), (front, rear), offsets):
        for index, z in enumerate(bank, 1):
            vertices, faces = read_obj(BUILD / 'native' / f's282_wheels_driving_{index}.obj')
            for side in (-1, 1):
                mesh(f'{label} driver {index} {side:+}',
                     [(side * abs(x), radius + y * .8426, z + wz * .8426) for x, y, wz in vertices],
                     faces, steel, group)
        for side in ('l', 'r'):
            vertices, faces = parts['s282a_cylinder_' + side]
            mesh(f'{label} cylinders {side}', [(x, y * .8426, z * .8426 + offset)
                                                for x, y, z in vertices], faces, paint, group)
        block(f'{label} frame envelope', (-.47, .47), (.72, 1.12),
              (bank[-1] - .39, bank[0] + 1.24), steel, group)
        for side in (-1, 1):
            block(f'{label} coupling rod line {side:+}', sorted((side * .82, side * .87)),
                  (radius - .065, radius + .065), (bank[-1], bank[0]), trim, group)
    revolved('Articulation datum', (0, 0, pin), 1, [(1.10, .21), (1.64, .21)], trim, group)
    for z in (*leading, trailing, trailing - 1):
        wheel_envelope('Carrying wheel envelope', z, .36, group, steel)
    for z in (sum(leading) * .5, trailing - .50):
        block('Two-axle truck frame envelope', (-.68, .68), (.58, .86), (z - .83, z + .83), steel, group)


def render(group, output, location, target, scale, size):
    scene = bpy.context.scene
    for other in scene.collection.children:
        other.hide_render = other != group
    camera = bpy.data.objects.new(output.stem, bpy.data.cameras.new(output.stem))
    scene.collection.objects.link(camera)
    camera.location = location
    point_at(camera, target)
    camera.data.type, camera.data.ortho_scale = 'ORTHO', scale
    scene.camera = camera
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(output)
    bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('exports', type=Path)
    parser.add_argument('output', type=Path)
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
    args.output = args.output.resolve()
    args.output.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)
    paint = material('S282 study paint', (.20, .31, .33), .45, .42)
    steel = material('Dark steel', (.105, .13, .14), .60, .42)
    trim = material('Placement datums', (.60, .35, .115), .55, .40)
    steam, air, brackets = [collection(name) for name in ('Turbine steam', 'Turbine air', 'Reservoir mounts')]
    make_front_services(steam, air, steel, trim, trim)
    for side in (-1, 1):
        mount(brackets, steel, trim, side)
    verts, faces = read_obj(BUILD / 'native' / 's282_locomotive_smokebox_door.obj')
    door = ([(x, y, z + 4.88) for x, y, z in verts], faces)
    for lod in (0, 1):
        parts = load_lod(args.exports, lod)
        verify_cab(parts['s282a_cab'], lod)
        verify_turbine(parts, steam, brackets, door, lod)
    parts = load_lod(args.exports, 0)
    baseline_cab, candidate_cab, baseline_turbine, candidate_turbine, fat = [
        collection(name) for name in ('Cab baseline', 'Cab study', 'Turbine baseline', 'Turbine widened', 'Fat Fellow 4-8-8-4')]
    make_cab(parts['s282a_cab'], BODY_DELTA, 0, baseline_cab, paint, trim)
    make_cab(parts['s282a_cab'], BODY_DELTA, WINDOW_SHIFT, candidate_cab, paint, trim)
    for group, growth, window in ((baseline_turbine, 0, 0), (candidate_turbine, RADIAL_GROWTH, WINDOW_SHIFT)):
        mesh('Turbine boiler shell', *stretch(donor_shell(parts['s282a_body']), BODY_DELTA, growth), paint, group)
        mesh('Native smokebox door datum', *door, steel, group)
        mesh('Running boards datum', *stretch(parts['s282a_running_boards'], BODY_DELTA), steel, group)
        for side in ('l', 'r'):
            mesh(f'Turbine boiler handrail {side}', *stretch(parts['s282a_handrail_' + side], BODY_DELTA), steel, group)
        add_sand_dome(parts, BODY_DELTA, growth, group, paint)
        hood(group, paint, steel)
        make_cab(parts['s282a_cab'], BODY_DELTA, window, group, paint, trim)
        for side in ('l', 'r'):
            v, f = parts['s282a_air_tank_' + side]
            mesh(f'Raised reservoir {side}', [fit_tank(*p) for p in v], f, steel, group)
        for obj in (*steam.objects, *brackets.objects):
            group.objects.link(obj)
    make_fat_fellow(parts, door, fat, paint, steel, trim)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    shading = scene.display.shading
    shading.color_type = 'MATERIAL'
    shading.light = 'STUDIO'
    shading.show_cavity = True
    shading.background_type = 'WORLD'
    scene.world.color = (.19, .21, .23)
    for group, name in ((baseline_cab, 'cab-stock'), (candidate_cab, 'cab-outboard')):
        render(group, args.output / f'{name}.png', (9, 0, 3.04), (-1.56, 0, 3.04), 3.65, (860, 420))
    for group, name in ((baseline_turbine, 'turbine-stock'), (candidate_turbine, 'turbine-wider')):
        render(group, args.output / f'{name}.png', (16, -21, 8), (3.6, 0, 2.65), 14.8, (1180, 420))
    render(fat, args.output / 'fat-fellow.png', (3.8, -28, 3.6), (3.8, 0, 1.9), 23, (1460, 440))
    for group in scene.collection.children:
        group.hide_render = group != fat
        group.hide_viewport = group != fat
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(args.output / 'cab-boiler-study.blend'))


if __name__ == '__main__':
    main()
