"""Offline 0-6-6-0 front casing witnesses. Run from repo root with NumPy."""
import json
from pathlib import Path
import numpy as np
import sys

scale = .8426*1.07

def smooth(lo,hi,x):
    t = np.clip((x-lo)/(hi-lo),0,1)
    return t*t*(3-2*t)

def casing(a):
    # CylinderCasingShape.TransformVertex, compact LMS, targetY=1.
    x,y,z = a.transpose(2,0,1)
    rear = z.min()+.16
    weight = smooth(rear,rear+.2,z)*(1-smooth(1.02,1.30,y))
    weight *= 1-(1-smooth(.16,.21,abs(abs(x)-1.09)))*(1-smooth(.48,.64,y))
    y += (y-.712937)*(1/scale-1)*weight*.85
    y *= scale
    z[:] = 11.08+(z-z.max())*scale
    return a

def crossings(a, b):
    # Proper segment/triangle crossings only. Coplanar touches are not evidence.
    start = a.reshape(-1, 3)
    d = np.roll(a, -1, axis=1).reshape(-1, 3) - start
    base, p, q = b.repeat(3, axis=0).transpose(1, 0, 2)
    e, f = p-base, q-base
    h = np.cross(d, f)
    dot = lambda x, y: np.einsum('ij,ij->i', x, y)
    det = dot(e, h)
    det[abs(det) < 1e-13] = np.nan
    s = start-base
    r = np.cross(s, e)
    u, v, t = dot(s,h)/det, dot(d,r)/det, dot(f,r)/det
    ok = (u>0) & (v>0) & (u+v<1) & (t>0) & (t<1)
    return start[ok] + d[ok]*t[ok,None]

def witness(a, b):
    lo, hi = a.min(1), a.max(1)
    b = b[((b.max(1)>=lo.min(0)) & (b.min(1)<=hi.max(0))).all(1)]
    if not len(b):
        return
    i,j = np.where(((hi[:,None]>=b.min(1)) & (lo[:,None]<=b.max(1))).all(2))
    pts = np.concatenate([crossings(a[i],b[j]),crossings(b[j],a[i])])
    if len(pts):
        return np.round([pts.min(0),pts.max(0)],4).tolist()

def at(row,z):
    return row[6]+np.sin(np.deg2rad(row[8]))*z

runs = json.loads(Path('build/3.2.2-coal/poses.json').read_text())['52']['runs']
poses = {'straight':[0]*9}
for track in (663,817):
    for sign in (-1,1):
        poses[f'{track}/{sign}'] = max((r for r in runs if r[0]==track),key=lambda r:sign*at(r,11.08))
source = next(Path('build/body-contact-3.0.5/contact-frames').glob('native*/lms-lod0.json'))
mesh = {m['part'][6:]: np.array(m['carVertices'],float)[np.array(m['triangles'],int).reshape(-1,3)]
        for m in json.loads(source.read_text())}
for side in 'lr':
    mesh['steps_'+side][:,:,2] += .484

if '--pump-fit' in sys.argv:
    root = Path('build/3.2.2-0660-pump')
    for lod in (0,1):
        def read(part,ext):
            return np.fromfile(root/f'{lod}s282a_air_pump{part}.{ext}',dtype='f').reshape(-1,3,3)
        pump,inlet,outlet = (read(k,'out') for k in ('','_input_pipe','_output_pipe'))
        native = read('_input_pipe','bin')
        assert np.array_equal(native[native[:,:,1]>2],inlet[native[:,:,1]>2])
        for ext in ('bin','out'):
            end = read('_output_pipe',ext).reshape(-1,3)
            end = np.unique(end[end[:,2]<9.08],axis=0)
            if ext=='bin': original=end
            else: assert np.array_equal(original,end)
        for pipe in (inlet,outlet):
            hit = witness(pump,pipe)
            print('LOD',lod,'pump port',hit)
            assert hit
        for row in poses.values():
            c,s = np.cos(np.deg2rad(row[8])),np.sin(np.deg2rad(row[8]))
            right = casing(mesh['cylinder_r'].copy()) @ [[c,0,-s],[0,1,0],[s,0,c]] + [row[6],0,row[7]]
            for part in (pump,inlet,outlet):
                assert not witness(right,part)
        if lod==0:
            mesh.update(air_pump=pump,air_pump_input_pipe=inlet,air_pump_output_pipe=outlet)

if '--girder' in sys.argv:
    sys.argv.extend(['--installed-fit','--nose-fit'])

if '--installed-fit' in sys.argv:
    root = Path('build/3.2.2-0660-pump')
    def exported(key,ext='out'):
        if '--girder' in sys.argv and key.endswith('support'):
            ext = 'girder'
        return np.fromfile(root/f'{key}.{ext}',dtype='f').reshape(-1,3,3).astype(float)
    if '--girder' in sys.argv:
        girder = exported('nose0support')
        for k in ['nose1support','s282_body_player_collider','s282_body_item_collider','s282_locomotive_body_LOD2']:
            assert np.array_equal(girder,exported(k,'girder'))
        for lod in (0,1):
            for pipe in ['input','output']:
                assert not witness(girder,exported(f'{lod}s282a_air_pump_{pipe}_pipe'))
            mount = witness(girder,exported(f'{lod}s282a_air_pump'))
            assert mount and mount[0][2]>=10.48 and mount[1][0]<=.231
    wheels = json.loads(Path('evidence/wheel-clearance-tests/native-clearance.json').read_text())['wheels']
    for lod in (0,1):
        # FixedChassis leaves this fitting at native z. Test the entire wheel
        # face plane, independent of crank angle, excluding only the axle.
        key = f'nose{lod}body'
        before,after = exported(key,'bin'),exported(key)
        b = after[(before!=after).any((1,2))]
        w = next(w for w in wheels if w['axle']==1 and w['lod']==lod)
        t = np.array(w['vertices'])[w['triangles']]
        inner = t[t[:,:,0].min(1)>.6,:,0].min()
        gaps = []
        for r in [poses['straight'],*runs]:
            c,s = np.cos(np.deg2rad(r[8])),np.sin(np.deg2rad(r[8]))
            gaps.append((inner-(b[:,:,0]-r[6])*c+(b[:,:,2]-r[7])*s).min())
        assert min(gaps)>0
        print(lod,'minimum stud clearance mm',min(gaps)*1000)
        targets = [exported(f'nose{lod}pilot'),exported(f'nose{lod}support')]
        targets += [exported(f'{lod}s282a_air_pump{suffix}') for suffix in ('','_input_pipe','_output_pipe')]
        for j in range(5):
            pipes = json.loads(Path(f'build/3.2.2-0660-nose/steam.json{j}').read_text())
            assert len(pipes)==10
            for m in pipes:
                a = np.array(m['vertices'])[np.array(m['triangles'],int).reshape(-1,3)]
                for target in targets:
                    nearby = a[((a.max(1)>=target.min((0,1)))&(a.min(1)<=target.max((0,1)))).all(1)]
                    if len(nearby):
                        assert not witness(nearby,target),(lod,j,m['name'])
        print(lod,'five steam poses passed')
    if '--girder' not in sys.argv:
        sys.exit(0)

if '--nose-fit' in sys.argv:
    # Outputs from the isolated Unity Fit0660Nose fixture. No trial transforms.
    root = Path('build/3.2.2-0660-pump')
    def fitted(key, ext='out'):
        return np.fromfile(root/f'{key}.{ext}', dtype='f').reshape(-1,3,3).astype(float)
    def normal(t):
        return np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    for key in ('nose0pilot','nose1pilot','nose0support','nose1support',
                's282_body_player_collider','s282_body_item_collider','s282_locomotive_body_LOD2'):
        if '--girder' in sys.argv and not key.endswith('pilot'):
            continue  # Replacement topology is checked against the girder export above.
        original, changed = fitted(key,'bin'), fitted(key)
        assert original.shape == changed.shape and np.any(original != changed)
        n = normal(original)
        assert not (((n*normal(changed)).sum(1)<=0)&(np.linalg.norm(n,axis=1)>1e-7)).any(), key
        fixed = original[:,:,2]>=11.22
        assert np.array_equal(original[fixed],changed[fixed]), key
    for lod in (0,1):
        parts = {p['part'][6:]:np.array(p['carVertices'])[np.array(p['triangles'],int).reshape(-1,3)]
                 for p in json.loads((source.parent/f'lms-lod{lod}.json').read_text())}
        pilot, support = fitted(f'nose{lod}pilot'), fitted(f'nose{lod}support')
        if '--girder' in sys.argv:
            support = girder
        assert witness(support,fitted(f'{lod}s282a_air_pump'))
        for side in 'lr':
            assert witness(pilot,parts['steps_'+side]+[0,0,.484])
            t = casing(parts['cylinder_'+side].copy())
            for r in [poses['straight'],*runs]:
                c,s = np.cos(np.deg2rad(r[8])),np.sin(np.deg2rad(r[8]))
                posed = t @ [[c,0,-s],[0,1,0],[s,0,c]] + [r[6],0,r[7]]
                for target in (pilot,support):
                    assert not witness(posed,target), (lod,side,r[:3])
            print('Passed LOD',lod,side,'straight and',len(runs),'curve poses',flush=True)
    sys.exit(0)

if '--trial' in sys.argv:
    # Clearance envelope only. Do not publish this as finished geometry.
    x,y,z = mesh['pilot_frame'].transpose(2,0,1)
    mask = (abs(x)>.42)&(z<11.354)
    z[mask] = np.interp(z[mask],[9.80,10.70,11.10,11.354],[11.135,11.162,11.24,11.354])
    b = mesh['front_boiler_support']
    b[:,:,0] *= np.interp(b[:,:,1],[1.4,1.80],[.76,1.])
    # Aft only hit the driver. Test raised location against the board too.
    if '--pump-fit' not in sys.argv:
        mesh['air_pump'] += [0,.23,-.96]
    print('pump vs native board',witness(mesh['air_pump'],mesh['running_boards']))

for name,row in poses.items():
    theta = np.deg2rad(row[8])
    c,s = np.cos(theta),np.sin(theta)
    print(name, 'face offset mm',round(at(row,11.08)*1000,1))
    for side in 'lr':
        a = casing(mesh['cylinder_'+side].copy())
        def posed(v):
            return v @ [[c,0,-s],[0,1,0],[s,0,c]] + [row[6],0,row[7]]
        a = posed(a)
        for part in ('pilot_frame','steps_l','steps_r','toolbox','air_pump','air_pump_input_pipe',
                     'air_pump_output_pipe','front_boiler_support','frame_left','frame_right','frame_box_front'):
            # BindSplitArticulatedFrame already carries the front bar sections.
            # Their cut at z5.52 is well behind the cylinder region tested here.
            target = posed(mesh[part]) if part in ('frame_left','frame_right') else mesh[part]
            hit = witness(a, target)
            if hit:
                print(side,part,hit)

# Small transverse fastener assembly on the right side. These faces
# are between the 8.610 and 9.092 extension cuts and translate rigidly.
body = mesh['body']
bolt = body[((body.min(1)>[.219,1.087,8.722]) &
             (body.max(1)<[.709,1.134,8.775])).all(1)].copy()
assert len(bolt)==72
if '--trial' in sys.argv:
    # Shorten the shank only. Keep both ends and the head at full size.
    bolt[:,:,0] -= np.clip((bolt[:,:,0]-.27)/.32,0,1)*.13
bolt[:,:,2] -= 1.572*(.067+.040)/sum([.140,.290,.055,.110,.060,.168,.390,.067,.040])
print('fitting bounds',bolt.min((0,1)),bolt.max((0,1)))
drivers = json.loads(Path('evidence/wheel-clearance-tests/native-clearance.json').read_text())['wheels']
for i,z in enumerate([8.683700761,7.28579787,5.887894979],1):
    w = next(w for w in drivers if w['axle']==i and not w['lod'])
    wheel = np.array(w['vertices'])[w['triangles']]
    wheel = wheel[wheel[:,:,0].min(1)>.6]  # exclude axle
    print('driver',i,'bar gap mm',round((wheel[:,:,0].min()-mesh['frame_right'][:,:,0].max())*1000,1))
    if i!=1:
        continue
    for name,row in poses.items():
        c,s = np.cos(np.deg2rad(row[8])),np.sin(np.deg2rad(row[8]))
        hits = dict(fitting=0, pump=0)
        for phase in np.arange(12)*np.pi/6:
            u,v = np.cos(phase),np.sin(phase)
            t = wheel @ [[1,0,0],[0,u*scale,v*scale],[0,-v*scale,u*scale]]
            t += [0,w['position'][1]*scale,z]
            t = t @ [[c,0,-s],[0,1,0],[s,0,c]] + [row[6],0,row[7]]
            hits['fitting'] += witness(t,bolt) is not None
            hits['pump'] += witness(t,mesh['air_pump']) is not None
        print(name,hits)
