"""Offline only. Run in ignored build/tank with the two-cylinder ID58 fixture."""
import json
import pickle
import numpy as np

source = json.load(open('../arrangement-fit/tank-balanced/native-fit.json'))
base = source['meshes']
source['scope'] = 'ID58 trial with front shortened 0.75 m from long-motion trial, two-cylinder pose with experimental tank, bunker and truck edits'
parts = source['meshes'] = []
objects, meshes = pickle.load(open('native.pkl','rb'))


def emit(name, mat, v, tri, n, uv=None):
    parts.append(dict(name=name, materials=[mat], vertices=v.tolist(),
                      submeshes=[tri.flatten().tolist()], normals=n.tolist(),
                      uv=[] if uv is None else uv.tolist()))


def clip(rows, limit):
    """Keep z <= limit, interpolating split normals and UVs on cut edges."""
    out = []
    for a,b in zip(rows, np.roll(rows,-1,axis=0)):
        if a[2] <= limit:
            out.append(a)
        if (a[2] <= limit) != (b[2] <= limit):
            out.append(a + (b-a)*((limit-a[2])/(b[2]-a[2])))
    for i in range(2,len(out)):
        yield [out[0],out[i-1],out[i]]


def unit(n):
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-10)


for m in base:
    name = m['name']
    if name in ('s282_cab_LOD1','s282_cab_LOD2'):
        continue
    v = np.array(m['vertices'])
    # Native length recipes hold the front fixed. Rebase to the previous cab datum.
    # Rear carrying wheels and their frame are placed independently below.
    if not (name.startswith('s282a_trailing_suspension_') or ('spoked carrying wheel' in name and v[:,2].max()<3) or 'Easy Rider bogie frame' in name):
        v[:,2] -= .75
        m['vertices'] = v.tolist()
    if name == 's282a_cab':
        v[(v[:,2]<-2.0)&(v[:,1]>3.32),2] -= .18
        m['vertices'] = v.tolist()
    if name.startswith('s282a_trailing_suspension_'):
        v[:,2] -= 1.10
        m['vertices'] = v.tolist()
    if name == 's282a_body':
        # Shorten the rear apron and shallow the ashpan above the relocated axles.
        x,y,z = v.T
        apron = (z>=-2.056)&(z<=-2.000)&(y<1.2)&(abs(x)<1.15)
        y[apron] = .94 + (y[apron]-.40)*.30
        pan = (abs(x)<.48)&(z>-.6)&(z<1.25)&(y<.80)
        y[pan] = .64 + (y[pan]-.15)*.24
        m['vertices'] = v.tolist()
        # Remove central tender tongue, leave footplate and cab steps.
        t = np.array(m['submeshes'][0]).reshape(-1,3)
        m['submeshes'] = [t[v[t,2].min(1) >= -2.12].flatten().tolist()]
    if ('spoked carrying wheel' in name and v[:,2].max()<3) or 'Easy Rider bogie frame' in name:
        # Preserve the axle boxes while lengthening the centre of the frame.
        if 'Easy Rider' in name:
            # Retain the two side frames. Replace the integral transverse casting below.
            t = np.array(m['submeshes'][0]).reshape(-1,3)
            x = v[t,0]
            m['submeshes'] = [t[(x.min(1)>.81)|(x.max(1)<-.81)].flatten().tolist()]
            v[:,2] -= .11 + .95*np.clip((1.35-v[:,2])/1.13,0,1)
        else:
            v[:,2] -= .11 if v[:,2].mean()>1 else 1.06
        v[:,2] -= 1.10
        m['vertices'] = v.tolist()
    parts.append(m)

for obj in objects:
    path = obj['path']
    key = path.split('/')[-1]
    body = obj['mesh']==3441
    coal = key in ('LocoS060_coal1','LocoS060_coal5')
    hatch = 'WaterHatch' in path and key=='model'
    if not path.startswith('/LocoS060') or not (body or coal or hatch or key in
            ('Buffer_RR','Buffer_RL','HookPlate_R','s060_buffer_stems')):
        continue
    name,v,n,uv,subs = meshes[obj['mesh']]
    M = obj['M']
    v = v@M[:3,:3].T + M[:3,3]
    n = unit(n@np.linalg.inv(M[:3,:3]))
    t = np.vstack(subs).reshape(-1,3)
    if body or coal:
        # Stretch the middle of the box only. Keep lamp and buffer beam rigid.
        if body:
            cut = -3.57
            data = np.c_[v,n,uv]
            rows = np.vstack([face for tri in t[v[t,2].min(1)<cut]
                              for face in clip(data[tri],cut)])
            v,n,uv = rows[:,:3],rows[:,3:6],rows[:,6:]
            t = np.arange(len(v)).reshape(-1,3)
        v[:,0] *= 1.1
        n[:,0] /= 1.1
        # Flare the upper bin, retaining the lower body's full width.
        upper = v[:,1]>2.38
        x = np.abs(v[:,0])
        v[upper,0] = np.sign(v[upper,0])*np.interp(x[upper],[0,.79,1.40,1.6],[0,1.215,1.40,1.6])
        high = v[:,1]>2.48
        v[high,1] = 2.48 + .89*(v[high,1]-2.48)
        n[high,1] /= .89
        z = v[:,2].copy()
        v[:,2] += np.clip((z+3.96)/.39,0,1)*1.25
        n[(z>-3.96)&(z<-3.57),2] /= 1+1.25/.39
    elif hatch:
        v[:,0] += np.sign(v[:,0])*.16
        v[:,1] += 3.065-v[:,1].min()
        v[:,2] += 4.97
    else:
        t = t[v[t,2].max(1)<0]
        # The rear fittings now retain their original S060 z.
    idx, remap = np.unique(t.flatten(),return_inverse=True)
    emit('Trial '+key,'native:'+str(obj['mats'][0]),v[idx],remap,unit(n[idx]),uv[idx])


def box(name,x0,x1,y0,y1,z0,z1,mat='black'):
    corners = np.array([[x,y,z] for x in (x0,x1) for y in (y0,y1) for z in (z0,z1)])
    faces = [[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]]
    v = corners[faces].reshape(-1,3)
    n = np.repeat(np.vstack([-np.eye(3)[0],np.eye(3)[0],-np.eye(3)[1],
                              np.eye(3)[1],-np.eye(3)[2],np.eye(3)[2]]),4,axis=0)
    tri = np.arange(24).reshape(-1,4)[:,[0,1,2,0,2,3]]
    uv = None
    if mat=='cab':
        mat = 'native:380'
        uv = np.column_stack((.901-.067*(v[:,1]-1.26),.271+.044*(v[:,2]+2.32)))
    if mat=='green':
        # Plain green paint panel on the S060 atlas, tiled at the straps.
        mat = 'native:359'
        uv = np.column_stack(((213+19*(v[:,1]-y0)/(y1-y0))/384,
                               1-(146-37*(v[:,2]-z0)/(z1-z0))/384))
        ends = abs(n[:,2])>.5
        uv[ends,1] = 1-(142-20*(v[ends,0]-x0)/(x1-x0))/384
    emit('Trial '+name,mat,v,tri,n,uv)


box('bolster',-.93,.93,.245,.345,-1.48,-1.32)
box('deck',-1.4,1.4,1.17,1.265,-3.97,-2.06)
box('coal board',-1.405,1.405,1.26,2.47,-2.33,-2.28)
box('upper board',-1.22,1.22,2.46,3.56,-2.33,-2.28)
for side in (-1,1):
    def plate(name,a,b,*args):
        box(name,*sorted((side*a,side*b)),*args)
    # Inset closed entrance above the retained ladder. Door UVs use the cab side.
    plate('door',1.421,1.463,1.26,3.354,-2.275,-1.618,'cab')
    for z in (-2.305,-1.655):
        plate('jamb',1.41,1.497,1.25,3.36,z,z+.055)
    plate('threshold',1.30,1.498,1.174,1.281,-2.32,-1.61)
    plate('lintel',1.40,1.497,3.27,3.36,-2.31,-1.61)
    plate('door rail',1.46,1.478,2.304,2.337,-2.25,-1.655)
    for y in (1.47,2.93):
        plate('hinge',1.463,1.494,y,y+.065,-2.27,-2.165)
    plate('handle base',1.46,1.49,2.09,2.21,-1.773,-1.712)
    plate('handle',1.485,1.531,2.153,2.18,-1.884,-1.734,'steel')
    plate('return',1.03,1.445,1.255,3.36,-2.324,-2.25)
    plate('cab bearer',.92,1.035,.895,1.20,-2.002,-.46)
    plate('skirt',1.12,1.33,.945,1.19,-3.96,-2.02)
    plate('frame',.38,.47,.86,1.18,-3.97,-2.06)
    straps = np.linspace(.03,5.70,4)
    edges = [-.07,*(straps+.02),5.81]
    for start,end in zip(edges,edges[1:]):
        plate('tank',.98,1.39,2.29,3.05,start,end,'green')
    plate('lid',.97,1.405,3.045,3.075,-.085,5.825)
    plate('sill',.97,1.40,2.265,2.30,-.08,5.82)
    for z in straps:
        plate('strap',1.389,1.402,2.30,3.045,z,z+.045)
        plate('foot',.96,1.15,2.215,2.27,z-.04,z+.085)

# Follow the underside of the native roof, closing the back above the coal board.
for a,b,h0,h1 in ((0,.46,3.75,3.71),(.46,.835,3.71,3.63),(.835,1.015,3.63,3.565),
                   (1.015,1.46,3.565,3.375)):
    for side in (-1,1):
        box('rear wall',*sorted((a*side,b*side)),2.39,3.8,-2.268,-2.22)
        for pt in parts[-1]['vertices']:
            if pt[1]>3.7:
                pt[1] = h0+(h1-h0)*(abs(pt[0])-a)/(b-a)

json.dump(source,open('trial.json','w'),separators=(',',':'))
