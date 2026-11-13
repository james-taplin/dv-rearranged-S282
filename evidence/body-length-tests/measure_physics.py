"""Read exact installed S282 simulation definitions; never edit native assets."""
import hashlib
import json
import struct
from pathlib import Path
import UnityPy

source = Path(r'B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\resources.assets')
out = Path('build/body-physics-3.0.3/measurement')
out.mkdir(parents=True, exist_ok=True)
env = UnityPy.load(str(source))
roots = []
for obj in env.objects:
    if obj.type.name != 'GameObject':
        continue
    go = obj.read()
    if go.m_Name != 'LocoS282A':
        continue
    transform = next(c.component.deref().read() for c in go.m_Component
                     if c.component.deref().type.name == 'Transform')
    if not transform.m_Father.m_PathID:
        roots.append(transform)
assert len(roots) == 1, len(roots)

components = []
def visit(transform, path):
    go = transform.m_GameObject.deref().read()
    for component in go.m_Component:
        obj = component.component.deref()
        if obj.type.name != 'MonoBehaviour':
            continue
        # Release assets strip custom type trees; read only the native header,
        # then decode the verified definition's fixed serialized prefix.
        raw = obj.read(check_read=False)
        script = raw.m_Script.deref().read()
        if script.m_ClassName in ('BoilerDefinition', 'FireboxDefinition',
                'ResourceContainerDefinition', 'ReciprocatingSteamEngineDefinition',
                'TrainCar', 'SimConnectionDefinition'):
            data = obj.read_typetree(check_read=False)
            blob = obj.get_raw_data()
            if script.m_ClassName in ('BoilerDefinition', 'FireboxDefinition'):
                offset = 28
                name_len = struct.unpack_from('<i', blob, offset)[0]
                offset = (offset + 4 + name_len + 3) & ~3
                id_len = struct.unpack_from('<i', blob, offset)[0]
                data['ID'] = blob[offset+4:offset+4+id_len].decode('utf-8')
                offset = (offset + 4 + id_len + 3) & ~3
                names = (['diameter', 'length', 'capacityMultiplier', 'thermalInsulance',
                          'maxInjectorRate', 'defaultFeedwaterTemperature', 'waterConsumptionMultiplier',
                          'maxBlowdownRate', 'safetyValveOpeningPressure', 'safetyValveClosingPressure',
                          'safetyValveSlop', 'maxSafetyValveVentRate', 'spawnPressure', 'spawnWaterLevel',
                          'crownSheetNormalizedWaterLevel', 'crownSheetTempSmoothTime',
                          'crownSheetOverheatTemp', 'minimumExplosionPressure']
                         if script.m_ClassName == 'BoilerDefinition' else
                         ['maxCoalCapacity', 'coalDumpRate', 'burnTime', 'efficiencyAtMaxCombustion',
                          'combustionRateSmoothTime', 'temperatureSmoothTime', 'startupMaxPressure'])
                data.update(zip(names, struct.unpack_from('<' + 'f'*len(names), blob, offset)))
                data['decodedPrefixEnd'] = offset + 4*len(names)
            components.append(dict(path=path, pathID=obj.path_id,
                                   type=script.m_ClassName, byteSize=len(blob), data=data))
    for child in transform.m_Children:
        child = child.deref().read()
        visit(child, path + '/' + child.m_GameObject.deref().read().m_Name)
visit(roots[0], 'LocoS282A')
result = dict(source=str(source), sourceSHA256=hashlib.file_digest(source.open('rb'), 'sha256').hexdigest().upper(), components=components)
(out / 'native-physics.json').write_text(json.dumps(result, indent=2))
for component in components:
    if component['type'] in ('BoilerDefinition', 'FireboxDefinition'):
        print(json.dumps(component, indent=2))
print('Captured component count:', len(components))
