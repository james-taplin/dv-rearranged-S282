# Extracts per-layout engine inputs from an in-game structural capture (stage2-runtime-checks.json)
# into layouts.csv for PhysicsTable. Read-only on the capture.
import csv, json, sys
capture, out = sys.argv[1], sys.argv[2]
d = json.load(open(capture, encoding='utf-8-sig'))
rows = []
for a in d['arrangements']:
    m = a['measurements']; c = a.get('physicsCalibration') or {}
    tender = bool(a.get('poweredTender'))
    engines = [e for e in m.get('engines', []) if e.get('active')]
    def eng(i):
        return engines[i] if i < len(engines) else None
    tr = (m.get('tender') or {}).get('driverRadiusM')
    rows.append(dict(id=a['id'], name=a['name'], tender=int(tender), compound=int(bool(c.get('compound'))),
        equalised=c.get('equalisedEngines') or 0, radius=m['driverRadiusM'], tenderRadius=tr or 0,
        powered=m['poweredAxles'], total=m['totalAxles'], massKg=m['totalMassKg'],
        gripPerAxle=m.get('liveGripPerAxleN') or 0, refForce=m.get('referenceMeanForceN') or 0,
        engines=';'.join(f"{e['id']}:{e['cylinders']}:{e['boreM']}:{e['strokeM']}:{int(bool(e.get('includedInLocomotivePull')))}" for e in engines)))
with open(out, 'w', newline='', encoding='utf-8') as f:
    w = csv.DictWriter(f, fieldnames=list(rows[0].keys())); w.writeheader(); w.writerows(rows)
print(len(rows), 'rows')
