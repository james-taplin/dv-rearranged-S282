from pathlib import Path
import json
import UnityPy

base = Path('../stirling-fit/native-materials').resolve()
catalog = json.loads((base/'native-materials.json').read_text())
for tex in catalog['textures'].values():
    if tex.get('file'):
        tex['file'] = str(base/tex['file'])
env = UnityPy.load('B:/SteamLibrary/steamapps/common/Derail Valley/DerailValley_Data/resources.assets')
for obj in env.objects:
    if obj.path_id not in (359, 367, 7) or not obj.assets_file.name.endswith('resources.assets'):
        continue
    m = obj.read()
    textures = {}
    for key, prop in m.m_SavedProperties.m_TexEnvs:
        if key in ('_MainTex', '_MetallicGlossMap'):
            tid = str(prop.m_Texture.path_id)
            prop.m_Texture.read().image.save(tid+'.png')
            textures[key] = dict(texture=tid)
            catalog['textures'][tid] = dict(file=tid+'.png')
    catalog['materials'][str(obj.path_id)] = dict(name=m.m_Name, raw={}, textures=textures)
Path('materials.json').write_text(json.dumps(catalog))
