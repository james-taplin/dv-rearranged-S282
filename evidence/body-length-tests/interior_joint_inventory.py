"""James, 16 Dec 2026: rule out any S282 interior-side part, other than the loaded cab interior, that
still relies on BodyLengthCab's at-rest joint edits. Reads the installed assets (resources.assets plus
globalgamemanagers.assets for script names) and lists the scripts on every root BodyLengthCab still moves,
the cab interior's scripts, and the audio [sim] Engine. Run: python evidence/body-length-tests/interior_joint_inventory.py > build/<dir>/inventory.json"""
import sys,json,struct,collections,os
import UnityPy
D=r'B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data'
env=UnityPy.load(os.path.join(D,'resources.assets'))
res=next(iter(env.files.values()))
ext=res.externals[0].name if hasattr(res.externals[0],'name') else str(res.externals[0])
print('external[0]:',ext,file=sys.stderr)
genv=UnityPy.load(os.path.join(D,os.path.basename(ext.replace('\\','/'))))
scripts={}
for o in genv.objects:
    if o.type.name=='MonoScript':
        s=o.read();scripts[o.path_id]=(s.m_Namespace+'.' if s.m_Namespace else '')+s.m_ClassName
print('scripts',len(scripts),file=sys.stderr)
def name(r):
    raw=r.get_raw_data();fid,pid=struct.unpack_from('<iq',raw,16)
    if fid==1:return scripts.get(pid,'?%d'%pid)
    try:return r.read().m_Script.deref().read().m_ClassName
    except Exception:return '?%d:%d'%(fid,pid)
def comps(g):return [('MB:'+name(c.component.deref())) if c.component.deref().type.name=='MonoBehaviour' else c.component.deref().type.name for c in g.m_Component]
def root(n):
    for o in env.objects:
        if o.type.name!='GameObject':continue
        g=o.read()
        if g.m_Name!=n:continue
        t=next(c.component.deref().read() for c in g.m_Component if c.component.deref().type.name=='Transform')
        if not t.m_Father.m_PathID:return t
def walk(t,path,fn):
    g=t.m_GameObject.deref().read();fn(path,comps(g))
    for c in t.m_Children:
        x=c.deref().read();walk(x,path+'/'+x.m_GameObject.deref().read().m_Name,fn)
SKIP={'Transform','MeshFilter','MeshRenderer','BoxCollider','MeshCollider','CapsuleCollider','SphereCollider','LODGroup','Light','SortingGroup'}
rep={}
cnt=collections.Counter();walk(root('LocoS282A_Interior'),'I',lambda p,cs:cnt.update(c for c in cs if c.startswith('MB:')))
rep['interiorScripts']=cnt.most_common(50)
car=root('LocoS282A');moved={}
for t in [c.deref().read() for c in car.m_Children]:
    n=t.m_GameObject.deref().read().m_Name
    if n in ('[cab]','[internal area]','[grabpass hack]','[interior LOD]','[cab lights] - gearlights','StuffThatCanBeDisabledWhenNotClose','[persistent interior]'):
        nodes=[];walk(t,n,lambda p,cs:nodes.append((p,[c for c in cs if c not in SKIP])));moved[n]=[x for x in nodes if x[1]]
rep['carMovedRoots']=moved
au=root('LocoS282A_Audio');eng=None
for c in au.m_Children:
    x=c.deref().read()
    if x.m_GameObject.deref().read().m_Name=='[sim] Engine':eng=x
nodes=[];walk(eng,'[sim] Engine',lambda p,cs:nodes.append((p,[c for c in cs if c not in SKIP and c!='AudioSource'])))
rep['audioEngine']=[x for x in nodes if x[1] and x[0].count('/')<=2]
json.dump(rep,sys.stdout,indent=1)
