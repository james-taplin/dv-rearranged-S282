"""Pack only original turbine meshes for the opt-in B99 runtime trial."""

import struct
import sys
from collections import defaultdict
from pathlib import Path

import bpy

ROOT = Path(__file__).resolve().parent
MODELS = ROOT / 'models'
SOURCES = (
    ('s282_turbine_drive', ('01 Gearbox and mounts', '02 Forward turbine - right', '03 Reverse turbine - left'), 0, 4.52605),
    ('s282_turbine_leading_truck', ('Authored three-axle structure', 'Native mounting and axle datums'), 1, 0),
    ('s282_turbine_trailing_truck', ('Authored three-axle trailing structure', 'Native mounting and axle datums'), 2, 0),
    ('s282_turbine_truck_details', ('Leading truck outside details',), 1, 0),
    ('s282_turbine_truck_details', ('Trailing truck outside details',), 2, 0),
    ('s282_turbine_steam_route', ('01 Live feeds and exhaust runs', '02 Smokebox headers and four-nozzle insert', '03 Flanges and clamps'), 0, 0),
    ('s282_turbine_underboard_steam', ('Below-board live steam fit',), 0, 0),
    ('s282_turbine_front_services', ('Front live-steam branches', 'Raised reservoir air fittings'), 0, 0),
    ('s282_turbine_reservoir_mounts', ('Above-board reservoir mounts',), 0, 0),
    ('s282_turbine_front_exterior', ('Original turbine front exterior',), 0, 0),
    ('s282_turbine_exterior_finish', ('Ashpan access and seams', 'Low four-outlet hood'), 0, 0),
    ('s282_turbine_front_saddle', ('Original front frame and smokebox saddle',), 0, 0),
    ('s282_turbine_long_body', ('Original long frame and body transitions',), 0, 0),
    ('s282_turbine_auxiliaries', ('Original turbine service fittings',), 0, 0),
)
ORIGINAL_MESH_COUNT = 421
PAINTED = {
    'Charcoal cast iron', 'S282 frame preview', 'S282 frame preview steel',
    'Painted cast steel', 'Dark pipe steel', 'Oil service painted casting',
}


def geometry(part, coarse):
    graph = bpy.context.evaluated_depsgraph_get()
    evaluated = part.evaluated_get(graph)
    data = evaluated.to_mesh()
    data.calc_loop_triangles()
    modifier = None
    if coarse and len(data.loop_triangles) >= 80:
        detail_min, detail_max = mesh_bounds(data)
        evaluated.to_mesh_clear()
        modifier = part.modifiers.new('Trial distant silhouette', 'DECIMATE')
        modifier.ratio = 0.32
        bpy.context.view_layer.update()
        evaluated = part.evaluated_get(graph)
        data = evaluated.to_mesh()
        data.calc_loop_triangles()
        reduced_min, reduced_max = mesh_bounds(data)
        if (not data.loop_triangles or
                max(abs(a-b) for a, b in zip(detail_min + detail_max, reduced_min + reduced_max)) > 0.025):
            evaluated.to_mesh_clear()
            part.modifiers.remove(modifier)
            return geometry(part, False)
    matrix = evaluated.matrix_world.copy()
    vertices = [matrix @ vertex.co for vertex in data.vertices]
    faces = [tuple(reversed(face.vertices)) for face in data.loop_triangles]
    evaluated.to_mesh_clear()
    if modifier is not None:
        part.modifiers.remove(modifier)
    return vertices, faces


def mesh_bounds(data):
    return tuple(tuple(f(v.co[axis] for v in data.vertices) for axis in range(3)) for f in (min, max))


def retained(asset, name):
    if asset == 's282_turbine_steam_route':
        return not name.startswith(('Forward steam inlet ', 'Reverse steam inlet '))
    if asset == 's282_turbine_long_body':
        return not name.endswith(' coaming')
    return True


def collect():
    batches = defaultdict(lambda: ([], []))
    mesh_count = 0
    for asset, groups, owner, shift in SOURCES:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        with bpy.data.libraries.load(str(MODELS / f'{asset}.blend')) as (available, imported):
            assert all(name in available.collections for name in groups), asset
            imported.collections = list(groups)
        for group in imported.collections:
            bpy.context.scene.collection.children.link(group)
        for group in imported.collections:
            for part in group.objects:
                if part.type != 'MESH' or not retained(asset, part.name):
                    continue
                mesh_count += 1
                finish = part.data.materials[0]
                painted = finish.name in PAINTED
                color = (0.2, 0.2, 0.2) if painted else tuple(
                    round(min(0.36, max(0.10, (c * 0.82 + 0.04)**0.71)), 1) for c in finish.diffuse_color[:3])
                for level in (0, 1):
                    points, faces = geometry(part, level == 1)
                    vertices, indices = batches[owner, level, painted, color]
                    start = len(vertices)
                    vertices.extend((-p.y, p.z, p.x + shift) for p in points)
                    indices.extend(start + i for face in faces for i in face)
    assert mesh_count == ORIGINAL_MESH_COUNT, mesh_count
    return batches


def main():
    output = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
    batches = collect()
    assert {(owner, level) for owner, level, _, _ in batches} == {(o, level) for o in range(3) for level in (0, 1)}
    assert 0 < len(batches) <= 48
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open('wb') as stream:
        stream.write(struct.pack('<ii', 0x32543253, len(batches)))
        for (owner, level, painted, rgb), (vertices, indices) in sorted(batches.items()):
            stream.write(struct.pack('<3i3fii', owner, level, painted, *rgb, len(vertices), len(indices)))
            for v in vertices:
                stream.write(struct.pack('<3f', *v))
            stream.write(struct.pack(f'<{len(indices)}i', *indices))
    print(f'Staged {len(batches)} original mesh batches, {sum(len(i)//3 for _, i in batches.values())} triangles.')


if __name__ == '__main__':
    main()
