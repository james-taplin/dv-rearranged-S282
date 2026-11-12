"""Check the actual candidate's exported assembled short layouts, offline."""
import argparse
import json
from pathlib import Path
import numpy as np
from measure_clearance import intersections

def components(mesh):
    v=np.asarray(mesh['vertices']);tri=np.asarray(mesh['triangles']).reshape(-1,3)
    parent=list(range(len(v)));weld={}
    def root(i):
        while parent[i]!=i:
            parent[i]=parent[parent[i]];i=parent[i]
        return i
    def join(a,b):parent[root(a)]=root(b)
    for i,p in enumerate(v):
        key=tuple(np.rint(p*100000).astype(int))
        if key in weld:join(i,weld[key])
        else:weld[key]=i
    for a,b,c in tri:join(a,b);join(a,c)
    groups={}
    for i,t in enumerate(tri):groups.setdefault(root(t[0]),[]).append(i)
    return [v[tri[ids]] for ids in groups.values()]

def bounds(t):return t.reshape(-1,3).min(0),t.reshape(-1,3).max(0)

def validate(run):
    report=dict(passed=False,scope='Actual DLL meshes after recorded legacy cylinder lifts/guide and compressor offsets, then the production short gear/fitting methods. Static triangles and conservative full driver rotation envelope; no DV gameplay/full conversion acceptance.',cases=[])
    source_file=Path(__file__).resolve().parents[2]/'build/body-length-real-0.3.0/measurement/native.json'
    source=json.loads(source_file.read_text())
    radius=max(np.linalg.norm(np.asarray(m['vertices'])[:,1:],axis=1).max() for m in source['meshes'].values() if m['name'] in ('s282_wheels_driving_1','s282_wheels_driving_2','s282_wheels_driving_3'))
    for arrangement,scale in ((0,1.42),(34,1.2879)):
        data=json.loads((run/f'arranged-{arrangement}.json').read_text())
        meshes={(m['lod'],m['part']):m for m in data['meshes']}
        case=dict(id=arrangement,lods=[])
        for lod in (0,1):
            row=dict(lod=lod,clearancesM={},networkCrossings={},saddleContacts=[])
            network=meshes[lod,'s282a_air_pump_output_pipe'];nv=np.asarray(network['vertices']);nt=nv[np.asarray(network['triangles']).reshape(-1,3)]
            driver_top=scale*(.71+radius)
            board=meshes[lod,'s282a_running_boards'];bv=np.asarray(board['vertices']);bt=bv[np.asarray(board['triangles']).reshape(-1,3)]
            for side in ('l','r'):
                tank=meshes[lod,'s282a_air_tank_'+side];pieces=components(tank);saddles=[];vessel=[]
                for piece in pieces:
                    lo,hi=bounds(piece)
                    (saddles if lo[1]<2.30 and hi[1]<2.45 and hi[2]-lo[2]<.12 else vessel).append(piece)
                assert len(saddles)==2,(arrangement,lod,side,'two retained saddle supports')
                vessel=np.concatenate(vessel);lo,hi=bounds(vessel)
                row['clearancesM'][side+' driver sweep']=float(lo[1]-driver_top)
                row['clearancesM'][side+' board to vessel']=float(lo[1]-bv[:,1].max())
                assert lo[1]-driver_top>.25,(arrangement,lod,side,'driver envelope')
                assert lo[1]-bv[:,1].max()>.10,(arrangement,lod,side,'running board gap')
                for saddle in saddles:
                    hits=intersections(saddle,bt);row['saddleContacts'].append(len(hits))
                    assert hits,(arrangement,lod,side,'saddle must meet board surface')
                for (other_lod,name),other in meshes.items():
                    if other_lod!=lod or not other['active'] or name.startswith('s282a_air_tank_') or name in ('s282a_running_boards','s282a_air_pump_output_pipe'):continue
                    ov=np.asarray(other['vertices']);ot=ov[np.asarray(other['triangles']).reshape(-1,3)]
                    hits=intersections(vessel,ot)
                    assert not hits,(arrangement,lod,side,name,'vessel collision',hits[:2])
            for (other_lod,name),other in meshes.items():
                if other_lod!=lod or not other['active'] or name=='s282a_air_pump_output_pipe':continue
                ov=np.asarray(other['vertices']);ot=ov[np.asarray(other['triangles']).reshape(-1,3)]
                hits=np.asarray(intersections(nt,ot));row['networkCrossings'][name]=len(hits)
                if not len(hits):continue
                z_offset=.005 if lod else 0
                if name=='s282a_air_pump':socket=np.array([.568429,1.175120,9.072635+z_offset])
                elif name.startswith('s282a_air_tank_'):socket=np.array([(-1 if name.endswith('_l') else 1)*1.195546,2.578966,8.828748+z_offset])
                else:raise AssertionError((arrangement,lod,name,'pipe collision',hits[:2].tolist()))
                assert np.linalg.norm(hits-socket,axis=1).max()<.06,(arrangement,lod,name,'crossing away from intended socket')
            case['lods'].append(row)
        # Raised tank silhouettes must exist at both coarse distances, and
        # native player/item/camera contacts must not retain stock tank bodies.
        for lod,name in ((2,'s282_locomotive_body_LOD2'),(3,'s282_locomotive_body_LOD3'),(-1,'[walkable]'),(-1,'[items]'),(-1,'[camera dampening]')):
            tanks=[]
            for piece in components(meshes[lod,name]):
                lo,hi=bounds(piece)
                if lo[1]>2.30 and hi[1]<2.90 and hi[2]-lo[2]>1.8 and hi[2]-lo[2]<2.1 and min(abs(lo[0]),abs(hi[0]))>.88:
                    tanks.append(piece)
                assert not (lo[1]>1.60 and hi[1]<2.10 and hi[2]-lo[2]>1.8 and hi[2]-lo[2]<2.1 and .55<min(abs(lo[0]),abs(hi[0]))<.65),'old reservoir contact/silhouette left behind'
            assert len(tanks)==2,(arrangement,lod,name,'raised pair in native coarse/contact mesh',len(tanks))
        report['cases'].append(case)
    report['passed']=True
    return report

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('run',type=Path);args=parser.parse_args()
    report=validate(args.run)
    (args.run/'reservoir-clearance.json').write_text(json.dumps(report,indent=2))
    print(json.dumps(report,indent=2))
