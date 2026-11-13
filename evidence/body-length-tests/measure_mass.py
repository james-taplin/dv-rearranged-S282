"""Derived mesh metrics, not a weighing record. Native payload remains private."""
import json, hashlib, re
from pathlib import Path
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler

native_path=Path('build/body-length-real-0.3.0/measurement/native.json')
lms_path=next(Path('build/body-polish-3.0.2/confirmed-validation').glob('native-player-*/lms-lod0.json'))
native=json.loads(native_path.read_text())
meshes=[(m['name'],m['vertices'],np.array(m['triangles']).reshape(-1,3)) for m in native['meshes'].values()]
meshes += [(m['part'],m['vertices'],np.array(m['triangles']).reshape(-1,3)) for m in json.loads(lms_path.read_text())]
# The powered Erie tender removes native wheelsets on a separate car. Record
# its mesh metrics separately rather than charging them to the locomotive.
env=UnityPy.load(r'B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\resources.assets')
seen_tender=set()
def tender_tree(transform):
    go=transform.m_GameObject.deref().read()
    for part in go.m_Component:
        obj=part.component.deref()
        if obj.type.name!='MeshFilter':continue
        ptr=obj.read().m_Mesh
        if not ptr.m_PathID or ptr.m_PathID in seen_tender:continue
        seen_tender.add(ptr.m_PathID);mesh=ptr.deref().read()
        helper=MeshHandler(mesh);helper.process()
        meshes.append((mesh.m_Name,[p[:3] for p in helper.m_Vertices],np.array([t for group in helper.get_triangles() for t in group]).reshape(-1,3)))
    for child in transform.m_Children:tender_tree(child.deref().read())
for obj in env.objects:
    if obj.type.name!='GameObject':continue
    go=obj.read()
    if go.m_Name!='LocoS282B':continue
    transform=next(p.component.deref().read() for p in go.m_Component if p.component.deref().type.name=='Transform')
    if not transform.m_Father.m_PathID:tender_tree(transform)
for obj in env.objects:
    if obj.type.name!='Mesh': continue
    mesh=obj.read()
    if not mesh.m_Name.startswith('s282') or 'tender' not in mesh.m_Name.lower(): continue
    helper=MeshHandler(mesh);helper.process()
    triangles=[t for group in helper.get_triangles() for t in group]
    meshes.append((mesh.m_Name,[p[:3] for p in helper.m_Vertices],np.array(triangles).reshape(-1,3)))
result={}
for name,vertices,tri in meshes:
    if re.search(r'LOD[1-9]',name,re.I) or 'collider' in name: continue
    points=np.array(vertices,dtype=float); used=points[np.unique(tri)]
    center=(used.min(axis=0)+used.max(axis=0))*.5
    a,b,c=(points[tri[:,i]]-center for i in range(3))
    signed=np.einsum('ij,ij->i',a,np.cross(b,c))/6
    volume=abs(signed.sum())
    centroid=center+np.sum((a+b+c)*(signed[:,None]/4),axis=0)/signed.sum() if volume>1e-7 else center
    if np.linalg.norm(centroid-center)>np.linalg.norm(used.max(axis=0)-used.min(axis=0)):centroid=center
    area=np.linalg.norm(np.cross(b-a,c-a),axis=1).sum()*.5
    # Weld coincident hard-edge vertices for a geometric boundary audit.
    _,indices=np.unique(np.round(points,5),axis=0,return_inverse=True)
    faces=indices[tri]; edges=np.sort(np.concatenate([faces[:,[0,1]],faces[:,[1,2]],faces[:,[2,0]]]),axis=1)
    edges=edges[edges[:,0]!=edges[:,1]]
    _,counts=np.unique(edges,axis=0,return_counts=True)
    result[name]=dict(volumeM3=float(volume),areaM2=float(area),center=centroid.tolist(),size=(used.max(axis=0)-used.min(axis=0)).tolist(),
                      boundaryEdges=int(np.count_nonzero(counts==1)),nonmanifoldEdges=int(np.count_nonzero(counts>2)))
out=Path('build/body-physics-3.0.3/measurement');out.mkdir(parents=True,exist_ok=True)
(out/'mesh-metrics.json').write_text(json.dumps(dict(sources=[dict(path=str(p),sha256=hashlib.file_digest(p.open('rb'),'sha256').hexdigest()) for p in (native_path,lms_path)],meshes=result),indent=2))
for name,m in result.items():
    print(f"{name}: volume={m['volumeM3']:.5f} area={m['areaM2']:.3f} boundary={m['boundaryEdges']} size={np.round(m['size'],3)}")
