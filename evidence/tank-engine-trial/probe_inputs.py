"""Write ONLY into ignored build/tank. Supply the private player with local S060 visual inputs."""
import pickle
import struct
import numpy as np

objects,meshes=pickle.load(open('native.pkl','rb'))
with open('s060-fit.bin','wb') as f:
    for obj in objects:
        path=obj['path']
        if not path.startswith('/LocoS060'):continue
        name=path.split('/')[-1]
        if not (name in ('s060_body','s060_buffer_stems','Buffer_RL','Buffer_RR','HookPlate_R','LocoS060_coal1','LocoS060_coal5') or
                (name=='model' and 'WaterHatch' in path) or
                path.startswith('/LocoS060_Interior/Back/Handbrake/') and name=='HandWheel_02'):continue
        rel=path.split('/',2)[2].encode()
        assert len(rel)<128
        f.write(bytes([len(rel)])+rel)
        n,v,normals,uv,tri=meshes[obj['mesh']]
        t=np.concatenate(tri).reshape(-1)
        f.write(struct.pack('<iii',obj['mats'][0],len(v),len(t)))
        f.write(np.array(obj['M'][:3,:],dtype='<f4').tobytes())
        f.write(np.array(np.c_[v,normals,uv],dtype='<f4').tobytes())
        f.write(np.array(t,dtype='<i4').tobytes())
