import UnityPy,time,json,pickle,sys
import numpy as np
D="B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/"
env=UnityPy.load(D+"resources.assets")
F=env.file if hasattr(env,'file') else list(env.files.values())[0]
objs={o.path_id:o for o in env.objects if o.assets_file.name.endswith('resources.assets')}
def tr(q,p,s):
    x,y,z,w=q.x,q.y,q.z,q.w
    R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    M=np.eye(4);M[:3,:3]=R*np.array([s.x,s.y,s.z]);M[:3,3]=[p.x,p.y,p.z];return M
from UnityPy.helpers.MeshHelper import MeshHandler
meshes={};mats={};out=[]
def mesh(pid):
    if pid not in meshes:
        m=objs[pid].read();h=MeshHandler(m);h.process()
        meshes[pid]=(m.m_Name,np.array(h.m_Vertices,float)[:,:3],np.array(h.m_Normals,float)[:,:3] if h.m_Normals else None,np.array(h.m_UV0,float)[:,:2] if h.m_UV0 else None,[np.array(t) for t in h.get_triangles()])
    return meshes[pid]
def walk(tpid,M,path,act,d,label,lines):
    t=objs[tpid].read();go=t.m_GameObject.read();M=M@tr(t.m_LocalRotation,t.m_LocalPosition,t.m_LocalScale)
    path=path+"/"+go.m_Name;act=act and bool(go.m_IsActive);info=[]
    mf=None;mr=None
    for c in go.m_Component:
        p=c.component if hasattr(c,'component') else c[1]
        o=objs.get(p.path_id)
        if o is None:continue
        n=o.type.name
        if n=="MeshFilter":
            q=o.read().m_Mesh;mf=q.path_id if q.m_FileID==0 else None
        elif n=="MeshRenderer":
            r=o.read();mr=[x.path_id for x in r.m_Materials];info.append("mat"+str(mr)+("" if r.m_Enabled else "OFF"))
        elif n=="BoxCollider":
            b=o.read();c0=np.array([b.m_Center.x,b.m_Center.y,b.m_Center.z]);h=np.array([b.m_Size.x,b.m_Size.y,b.m_Size.z])/2
            P=np.array([[*(c0+h*[i,j,k]),1] for i in(-1,1) for j in(-1,1) for k in(-1,1)])@M.T
            info.append("BOX %s..%s%s"%(P[:,:3].min(0).round(2),P[:,:3].max(0).round(2)," trig" if b.m_IsTrigger else ""))
        elif n in("MeshCollider","CapsuleCollider","SphereCollider","Light","LODGroup"):info.append(n)
        elif n=="MonoBehaviour":
            try:info.append(o.read(check_read=False).m_Script.read().m_ClassName)
            except Exception as e:info.append("MB")
    if mf and mf in objs:
        nme,v,nn,uv,tri=mesh(mf)
        w=(np.c_[v,np.ones(len(v))]@M.T)[:,:3]
        used=np.unique(np.concatenate([x.ravel() for x in tri])) if tri else []
        info.append("MESH %s v%d t%d %s..%s"%(nme,len(v),sum(len(x) for x in tri),w[used].min(0).round(3),w[used].max(0).round(3)))
        out.append(dict(root=label,path=path,active=act,mats=mr,M=M,mesh=mf))
    p0=M[:3,3].round(3)
    lines.append("%s%s%s @%s %s"%("  "*d,"" if act else "(-)",go.m_Name,p0," | ".join(info)))
    for c in t.m_Children:walk(c.path_id,M,path,act,d+1,label,lines)
for name in sys.argv[1:]:
    cand=[o for o in env.objects if o.type.name=="GameObject" and o.peek_name()==name]
    for g in cand:
        gg=g.read();tp=[(c.component if hasattr(c,'component') else c[1]).path_id for c in gg.m_Component][0]
        t=objs[tp].read()
        if t.m_Father.path_id:continue
        lines=[];walk(tp,np.eye(4),"",True,0,name,lines)
        open(name+".txt","w",encoding="utf8").write("\n".join(lines));print(name,g.path_id,len(lines))
pickle.dump((out,meshes),open("native.pkl","wb"))
