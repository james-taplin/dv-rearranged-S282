"""Read the installed S282 prefab. Native payload stays in ignored build evidence."""
import hashlib,json
from pathlib import Path
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

source=Path(r'B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\resources.assets')
out=Path('build/body-length-real-0.3.0/measurement');out.mkdir(parents=True,exist_ok=True)
env=UnityPy.load(str(source))
roots=[]
for o in env.objects:
    if o.type.name!='GameObject':continue
    g=o.read()
    if g.m_Name!='LocoS282A':continue
    t=next(c.component.deref().read() for c in g.m_Component if c.component.deref().type.name=='Transform')
    if not t.m_Father.m_PathID:roots.append(t)
assert len(roots)==1,len(roots)

def xyz(v):return [float(getattr(v,k)) for k in 'xyz']
def matrix(t):
    p,s=xyz(t.m_LocalPosition),xyz(t.m_LocalScale);q=t.m_LocalRotation
    x,y,z,w=q.x,q.y,q.z,q.w
    m=np.eye(4);m[:3,:3]=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],
        [2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],
        [2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])@np.diag(s)
    m[:3,3]=p;return m
meshes={};nodes=[];colliders=[]
def mesh_data(ptr):
    m=ptr.deref().read();key=str(ptr.m_PathID)
    if key not in meshes:
        h=MeshHandler(m);h.process()
        v=np.array([list(p[:3]) for p in h.m_Vertices]);tri=[list(t) for group in h.get_triangles() for t in group]
        ids=sorted({i for t in tri for i in t});used=v[ids]
        meshes[key]=dict(name=m.m_Name,readable=bool(m.m_IsReadable),vertices=v.tolist(),triangles=tri,
            vertexCount=len(v),usedVertexCount=len(ids),min=used.min(axis=0).tolist(),max=used.max(axis=0).tolist())
    return key
def traverse(t,path,parent,parent_active=True):
    g=t.m_GameObject.deref().read();m=parent@matrix(t);parts=[];active=parent_active and bool(g.m_IsActive)
    for c in g.m_Component:
        r=c.component.deref();kind=r.type.name
        if kind in ('MeshFilter','MeshCollider'):
            d=r.read()
            if d.m_Mesh.m_PathID:
                key=mesh_data(d.m_Mesh);parts.append(dict(type=kind,mesh=key))
                if kind=='MeshCollider':colliders.append(dict(path=path,type=kind,mesh=key,matrix=m.tolist(),convex=bool(d.m_Convex),enabled=bool(d.m_Enabled),active=active))
        elif kind=='BoxCollider':
            d=r.read();center=np.array(xyz(d.m_Center));size=np.array(xyz(d.m_Size))
            corners=np.array([(m@np.r_[center+size*.5*np.array([x,y,z]),1])[:3] for x in(-1,1) for y in(-1,1) for z in(-1,1)])
            colliders.append(dict(path=path,type=kind,center=center.tolist(),size=size.tolist(),matrix=m.tolist(),min=corners.min(axis=0).tolist(),max=corners.max(axis=0).tolist(),enabled=bool(d.m_Enabled),active=active))
        elif kind.endswith('Collider'):
            d=r.read();colliders.append(dict(path=path,type=kind,matrix=m.tolist(),center=xyz(d.m_Center) if hasattr(d,'m_Center') else None,
                radius=float(d.m_Radius) if hasattr(d,'m_Radius') else None,height=float(d.m_Height) if hasattr(d,'m_Height') else None,
                direction=int(d.m_Direction) if hasattr(d,'m_Direction') else None,active=active,enabled=bool(d.m_Enabled)))
    nodes.append(dict(path=path,active=active,position=xyz(t.m_LocalPosition),rotation=[float(getattr(t.m_LocalRotation,k)) for k in'xyzw'],scale=xyz(t.m_LocalScale),matrix=m.tolist(),parts=parts))
    for child in t.m_Children:
        x=child.deref().read();traverse(x,path+'/'+x.m_GameObject.deref().read().m_Name,m,active)
root=roots[0]
for child in root.m_Children:
    t=child.deref().read();traverse(t,t.m_GameObject.deref().read().m_Name,np.eye(4))
result=dict(source=str(source),sourceSHA256=hashlib.file_digest(source.open('rb'),'sha256').hexdigest().upper(),nodes=nodes,colliders=colliders,meshes=meshes)
(out/'native.json').write_text(json.dumps(result,separators=(',',':')))
summary=dict(nodeCount=len(nodes),meshCount=len(meshes),colliders=[dict(c,meshName=meshes[c['mesh']]['name'] if 'mesh'in c else None) for c in colliders],
    anchors=[n for n in nodes if n['path'] in('[coupler front]','[coupler rear]','Axle_F','Axle_R')],
    static=[dict(path=n['path'],meshes=[meshes[p['mesh']]['name'] for p in n['parts']]) for n in nodes if n['parts'] and ('Static_LOD' in n['path'] or n['path'].startswith('LocoS282A_Particles'))])
(out/'summary.json').write_text(json.dumps(summary,indent=2))
print(json.dumps(dict(nodeCount=len(nodes),meshCount=len(meshes),colliderCount=len(colliders),anchors=[dict(path=n['path'],position=n['position']) for n in summary['anchors']],
    collision=[dict(path=c['path'],type=c['type'],mesh=meshes[c['mesh']]['name'] if 'mesh'in c else None,convex=c.get('convex'),min=c.get('min'),max=c.get('max')) for c in colliders]),indent=2))
