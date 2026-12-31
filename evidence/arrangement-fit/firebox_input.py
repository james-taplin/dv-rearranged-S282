"""Private input for the 58/59 firebox check: the native inner firebox in cab-interior space.
Reads the ignored build/tank/native.pkl and writes build/tank/firebox.json. Never commit either."""
import json,pickle
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parents[2]
objects,native=pickle.load(open(root/'build/tank/native.pkl','rb'))
item=next(o for o in objects if o['root']=='LocoS282A_Interior' and o['path'].endswith('/I_FireboxCoal/Firebox'))
_,v,n,uv,tri=native[item['mesh']];m=np.array(item['M'])
v=(np.c_[v,np.ones(len(v))]@m.T)[:,:3]
json.dump(dict(vertices=v.tolist(),triangles=np.concatenate([np.array(t).reshape(-1) for t in tri]).tolist()),open(root/'build/tank/firebox.json','w'))
