"""Bounded topology, crown and visible clearance checks of the authored kit."""
import json, math, hashlib
from pathlib import Path
from collections import Counter

ROOT=Path(__file__).resolve().parents[2]
MODEL=ROOT/'Stirling/models'
d=json.loads((MODEL/'dimensions.json').read_text())
fixed=json.loads((MODEL/'stirling_bodywork.json').read_text())['meshes']
moving=json.loads((MODEL/'stirling_motion.json').read_text())['meshes']
uv_contract=json.loads((MODEL/'native_uv_contract.json').read_text())
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b):return sum(x*y for x,y in zip(a,b))
groups={}
for m in fixed+moving:
    for i in range(0,len(m['triangles']),3):
        role=m['materials'][m['triangleMaterials'][i//3]]
        u0,v0,u1,v1=uv_contract['roles'][role]['rect']
        for vi in m['triangles'][i:i+3]:
            u,v=m['uv'][vi]
            assert u0-1e-7<=u<=u1+1e-7 and v0-1e-7<=v<=v1+1e-7,(m['name'],'UV outside measured native role island',role,u,v)
    name=m['name'].replace('sideframe_left_steel','sideframe_left').replace('sideframe_right_steel','sideframe_right')
    groups.setdefault(name,[]).append(m)
checks=[]
for name,meshes in groups.items():
    points={};faces=[]
    for m in meshes:
        remap=[points.setdefault(tuple(round(x,6) for x in v),len(points)) for v in m['vertices']]
        for i in range(0,len(m['triangles']),3):
            inds=m['triangles'][i:i+3];a,b,c=[m['vertices'][j] for j in inds]
            normal=cross(sub(b,a),sub(c,a))
            assert dot(normal,normal)>1e-20,(name,'degenerate triangle')
            assert dot(normal,m['normals'][inds[0]])>0,(name,'reversed normal')
            faces.append(tuple(remap[j] for j in inds))
    edges=Counter(tuple(sorted((face[i],face[(i+1)%3]))) for face in faces for i in range(3))
    assert all(n==2 for n in edges.values()),(name,'nonmanifold welded edges')
    euler=len(points)-len(edges)+len(faces)
    if name.startswith('solid_guard_'):assert euler==2,(name,'solid fender has no through apertures')
    checks.append(dict(name=name,vertices=len(points),triangles=len(faces),euler=euler))
cy=d['driverCenterY'];cz=d['driverCenterZ'];radius=d['driverRadius']
def radial(v):return math.hypot(v[1]-cy,v[2]-cz)
cap=min(radial(v) for m in fixed if m['name'].startswith('guard_cap_') for v in m['vertices'])
board=min(radial(v) for m in fixed if m['name'].startswith('runningboard_') for v in m['vertices'])
flange=max(math.hypot(v[1],v[2]) for m in moving for v in m['vertices'])
assert cap-flange>.0369,(cap,flange)
assert board-flange>.04,(board,flange)
assert abs(cy+radius-d['barrelCrownY'])<1e-7
assert all(len(m['materials'])==1 for m in fixed),'CC fixed renderers must have one native-swapped material'
report=dict(scope='Authored render mesh topology and static numerical envelopes; excludes native donor fit, physics and gameplay',
    passed=True,fixedRenderMeshes=len(fixed),motionRenderMeshes=len(moving),
    treadCrownY=cy+radius,boilerCrownY=d['barrelCrownY'],guardToFlangeRadialGapM=cap-flange,
    boardVertexToFlangeRadialGapM=board-flange,guardAperturesPerSide=0,
    nativeMaterial=uv_contract['nativeMaterial'],allUVsWithinMeasuredNativeRoleIslands=True,
    inputSHA256={name:hashlib.sha256((MODEL/name).read_bytes()).hexdigest() for name in ('stirling_bodywork.json','stirling_motion.json')},meshes=checks)
out=ROOT/'build/stirling-single/model-validation.json';out.parent.mkdir(parents=True,exist_ok=True)
out.write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items() if k!='meshes'},indent=2))
