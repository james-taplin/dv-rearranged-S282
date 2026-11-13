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
    if name.startswith('solid_guard_'):assert euler==2,(name,'functional open-edge relief must retain one closed fender solid')
    if name.startswith('guard_lower_bead_'):assert euler==4,(name,'relief must split lower bead into two closed ends')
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
# Measure triangles, not only vertices: a face crossing the clearance circle
# would otherwise pass even with all three vertices outside it.
def segment_radius(a,b):
    delta=sub(b,a);t=max(0,min(1,-dot(a,delta)/max(dot(delta,delta),1e-30)))
    return math.hypot(a[0]+t*delta[0],a[1]+t*delta[1])
def triangle_radius(points):
    a,b,c=points
    def side(p,q):return p[0]*q[1]-p[1]*q[0]
    signs=[side(a,b),side(b,c),side(c,a)]
    if abs(side(sub(b,a),sub(c,a)))>1e-14 and (min(signs)>=0 or max(signs)<=0):return 0
    return min(segment_radius(a,b),segment_radius(b,c),segment_radius(c,a))
relief=d['oilcupRelief']
minimum=float('inf')
for m in fixed:
    if not m['name'].startswith(('solid_guard_','guard_lower_bead_')):continue
    for start in range(0,len(m['triangles']),3):
        vertices=[m['vertices'][j] for j in m['triangles'][start:start+3]]
        minimum=min(minimum,triangle_radius([(v[1]-cy,v[2]-cz) for v in vertices]))
expected=relief['radius']*math.cos(math.pi/relief['segments'])
assert minimum>=expected-2e-6,('fender face intrudes into swept cup relief',minimum,expected)
# Conservative full-opening native OilCup01 + cap AABB in its upright root.
# Measured resources.assets SHA is recorded in oilcup-clearance.json.
max_sweep=0
for step in range(14400):
    angle=2*math.pi*step/14400
    dy=.34*math.cos(angle);dz=math.sqrt(2.65**2-dy*dy)
    rock=math.atan2(-dy,dz)
    y=-dy+.175*math.cos(rock);z=-.34*math.sin(angle)+.175*math.sin(rock)
    for yy in (-.017515149,.106039167):
        for zz in (-.036608906,.035851353):max_sweep=max(max_sweep,math.hypot(y+yy,z+zz))
# Lipschitz sampling allowance: crank+rock mount path advances <.00018m/step.
sampling_allowance=.00018
clearance=minimum-max_sweep-sampling_allowance
assert clearance>=relief['minimumRunningClearance'],('full native lid travel clearance',clearance)
report=dict(scope='Authored render mesh topology and static numerical envelopes; excludes native donor fit, physics and gameplay',
    passed=True,fixedRenderMeshes=len(fixed),motionRenderMeshes=len(moving),
    treadCrownY=cy+radius,boilerCrownY=d['barrelCrownY'],guardToFlangeRadialGapM=cap-flange,
    boardVertexToFlangeRadialGapM=board-flange,guardDecorativeAperturesPerSide=0,
    oilcupFunctionalNotchesPerSide=1,oilcupReliefMinimumTriangleRadiusM=minimum,
    oilcupConservativeSweptRadiusM=max_sweep,oilcupSamplingAllowanceM=sampling_allowance,
    oilcupMinimumClearanceM=clearance,
    nativeMaterial=uv_contract['nativeMaterial'],allUVsWithinMeasuredNativeRoleIslands=True,
    inputSHA256={name:hashlib.sha256((MODEL/name).read_bytes()).hexdigest() for name in ('stirling_bodywork.json','stirling_motion.json')},meshes=checks)
out=ROOT/'build/stirling-single/model-validation.json';out.parent.mkdir(parents=True,exist_ok=True)
out.write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items() if k!='meshes'},indent=2))
