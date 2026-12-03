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
    ('s282_turbine_steam_route', ('01 Live feeds and exhaust runs', '02 Smokebox headers and four-nozzle insert', '03 Flanges and clamps'), 0, 0),
    ('s282_turbine_front_saddle', ('Original front frame and smokebox saddle',), 0, 0),
    ('s282_turbine_long_body', ('Original long frame and body transitions',), 0, 0),
    ('s282_turbine_auxiliaries', ('Original turbine service fittings',), 0, 0),
)
ORIGINAL_MESH_COUNT = 208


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
        graph = bpy.context.evaluated_depsgraph_get()
        for group in imported.collections:
            for part in group.objects:
                if part.type != 'MESH':
                    continue
                mesh_count += 1
                evaluated = part.evaluated_get(graph)
                data = evaluated.to_mesh()
                data.calc_loop_triangles()
                color = tuple(min(0.36, max(0.10, (c * 0.82 + 0.04)**0.71)) for c in part.data.materials[0].diffuse_color[:3])
                color = tuple(round(c, 1) for c in color)
                vertices, indices = batches[owner, color]
                start = len(vertices)
                for v in data.vertices:
                    p = evaluated.matrix_world @ v.co
                    vertices.append((-p.y, p.z, p.x + shift))
                for triangle in data.loop_triangles:
                    indices.extend(start + i for i in reversed(triangle.vertices))
                evaluated.to_mesh_clear()
    assert mesh_count == ORIGINAL_MESH_COUNT, mesh_count
    return batches


def main():
    output = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
    batches = collect()
    assert {owner for owner, _ in batches} == {0, 1, 2}
    assert 0 < len(batches) <= 32
    output.parent.mkdir(parents=True, exist_ok=True)
    with output.open('wb') as stream:
        stream.write(struct.pack('<ii', 0x31543253, len(batches)))
        for (owner, rgb), (vertices, indices) in sorted(batches.items()):
            stream.write(struct.pack('<i3fii', owner, *rgb, len(vertices), len(indices)))
            for v in vertices:
                stream.write(struct.pack('<3f', *v))
            stream.write(struct.pack(f'<{len(indices)}i', *indices))
    print(f'Staged {len(batches)} original mesh batches, {sum(len(i)//3 for _, i in batches.values())} triangles.')


if __name__ == '__main__':
    main()
