"""Run with Blender -b -P check_runtime.py -- <ID59 native-fit.json> ..."""
import json
import sys
from mathutils.bvhtree import BVHTree


def tree(mesh):
    faces = [sub[i:i+3] for sub in mesh['submeshes'] for i in range(0, len(sub), 3)]
    assert faces, mesh['name']
    return BVHTree.FromPolygons(mesh['vertices'], faces, all_triangles=True)


def check(path):
    with open(path, encoding='utf-8-sig') as data:
        meshes = json.load(data)['meshes']
    parts = {m['name']: m for m in meshes}
    for name in ('264T platework', '264T bunker', 'Water hatch L', 'Water hatch R'):
        assert parts[name]['materials'] == parts['s282a_body']['materials'] == ['native:380'], name
    guides = [m for m in meshes if 'crosshead_guide' in m['name']]
    drivers = [m for m in meshes if 'pitched wheel' in m['name']]
    assert len(guides) == 2 and len(drivers) == 6
    for part in guides + [parts['264T platework']]:
        surface = tree(part)
        for wheel in drivers:
            assert not surface.overlap(tree(wheel)), (part['name'], wheel['name'])
    print(path, 'S282 materials and static driver clearance passed')


paths = sys.argv[sys.argv.index('--')+1:]
assert paths
for path in paths:
    check(path)
