"""Blender static triangle contacts for the changed parts against the ID58 fixture."""
import json
from mathutils.bvhtree import BVHTree

parts = json.load(open('trial.json'))['meshes']
def tree(m):
    faces = [sub[i:i+3] for sub in m['submeshes'] for i in range(0,len(sub),3)]
    return BVHTree.FromPolygons(m['vertices'],faces,all_triangles=True)
trees = list(map(tree,parts))
names = [m['name'] for m in parts]
wheels = [i for i,n in enumerate(names) if 'spoked carrying wheel' in n
          and max(v[2] for v in parts[i]['vertices'])<3]
frame = next(i for i,n in enumerate(names) if 'Easy Rider bogie frame' in n)
truck = wheels + [frame,names.index('Trial bolster')]
assert len(wheels)==2 and names.count('Trial tank')==10
errors = []
mounts = []
for i,n in enumerate(names):
    if i not in truck and not n.startswith('Trial '):
        continue
    for j,b in enumerate(names):
        if b=='Quad' or j==i:
            continue
        if i in truck and j in truck:
            continue
        if b.startswith('Trial ') and i not in truck:
            continue
        hits = trees[i].overlap(trees[j])
        if not hits:
            continue
        # Closed doors meet the native cab edges, floor and transverse apron.
        if ((b=='s282a_cab' and n in ('Trial door','Trial jamb','Trial threshold','Trial lintel'))
            or (b=='s282a_body' and n in ('Trial door','Trial jamb','Trial threshold','Trial skirt','Trial cab bearer'))):
            mounts.append((i,b))
            continue
        if (n,b) in {('Trial foot','s282a_running_boards'),('Trial deck','s282a_cab'),
                     ('Trial upper board','s282a_cab')}:
            mounts.append((i,b))
        else:
            errors.append((i,n,j,b,len(hits)))
print('Attachment contacts',mounts)
print('Unexpected static contacts',errors)
assert not errors
# The saved frame-12 pose is the datum before changing rod length.
import numpy as np
baseline = json.load(open('base-two.json'))['meshes']
assert all(parts[i]['name']==baseline[i]['name'] for i in range(152))
def vertices(m):
    return np.array(m['vertices'])[np.unique(np.concatenate(m['submeshes']).astype(int))]

drivers = [i for i,n in enumerate(names) if 'pitched wheel' in n and 'driving_' in n]
assert len(drivers)==6
for i in drivers+[1,2,7,8,21,22,25,52,53,148,149,150]:
    before,after = vertices(baseline[i]),vertices(parts[i])
    dz = -1.10 if i in drivers+[52,53] else {149:-1.21,150:-2.16}.get(i,-.75)
    assert np.allclose(after-before,[0,0,dz],rtol=0,atol=.0001), names[i]
for i,n in enumerate(names):
    if n.endswith(('mech_push_rod_to_connect','mech_connect_to_cutoff_rod')):
        old,new = vertices(baseline[i])[:,2],vertices(parts[i])[:,2]
        print(n,'change in longitudinal span',np.ptp(new)-np.ptp(old))
        assert abs(new.min()-old.min()+1.1)<.01 and abs(new.max()-old.max()+.75)<.01
        assert not any(trees[i].overlap(t) for t in trees[:61])
print('Axle, cylinder and rod checks passed')
for i in (158,161,162,152,7,140,148):
    v = vertices(parts[i])
    print(names[i], 'min',v.min(0).round(4),'max',v.max(0).round(4),'span',np.ptp(v,axis=0).round(4))
for i in drivers:
    assert not any(trees[i].overlap(trees[j]) for j in (7,8,52,53))
