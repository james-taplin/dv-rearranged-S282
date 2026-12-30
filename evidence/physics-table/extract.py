# Builds layouts.csv for PhysicsTable from an in-game structural capture (stage2-runtime-checks.json). Read-only on the capture.
#   extract.py <capture> <layouts.csv> [<layouts.json from OptionsProbe>]
# Either kind of run will do: a full run's 'arrangements', or the 'bodyChanges' of a body-only run, which is what the
# button writes once the test locomotive already has a body. Grip is worked out from each layout's own slip coefficient and
# mass: the captures' liveGripPerAxleN still holds the stock 2-8-2's value for every layout (the game had not refreshed it).
# The tank engine is never in a capture, so OptionsProbe supplies it, with 58 as the control that both must agree on.
import csv, json, math, pathlib, re, sys
capture, out = sys.argv[1], sys.argv[2]
G, STROKE = 9.81, .711
d = json.load(open(capture, encoding='utf-8-sig'))
src = (pathlib.Path(__file__).resolve().parents[2] / 'RearrangedS282/WheelArrangement.cs').read_text(encoding='utf-8-sig')
names = re.findall(r'"([^"\n]+)"', re.search(r'WheelArrangementNames\s*=[^{]*\{(.*?)\};', src, re.S).group(1))
names = names[:max(int(n) for n in re.findall(r'SupportedCount = (\d+)', src))]

def reference_force(engines, radius):
    # TractiveEffortModel.MeanForceN at 15 bar absolute, 0.75 cutoff, 300 C.
    expansion = (573.15 / 380) ** 2.9999998; r = 1 / .75
    ratio = .75 * (1 + math.log(r)) if r <= expansion else .75 * (1 + .25 * math.log(expansion) + .75 * math.log(r))
    return sum((15 * ratio - 1) * 1e5 * math.pi / 4 * e['bore'] ** 2 * (2 / math.pi) * (e['stroke'] / 2) * e['cyl'] / radius for e in engines if e['pull'])

rows = []
def add(id, tender, compound, equalised, radius, tender_radius, powered, total, mass, slip, engines):
    if radius <= 0 or slip <= 0 or mass <= 0 or not engines: raise SystemExit(f'layout {id} has unusable values')
    rows.append(dict(id=id, name=names[id], tender=int(tender), compound=int(compound), equalised=equalised, radius=radius,
        tenderRadius=tender_radius, powered=powered, total=total, massKg=mass, gripPerAxle=slip * mass / total * G,
        refForce=reference_force(engines, radius),
        engines=';'.join(f"{e['id']}:{e['cyl']}:{e['bore']}:{e['stroke']}:{int(e['pull'])}" for e in engines)))

ORDER = ['steamEngine', 'rearrangedRearSteamEngine', 'rearrangedMiddleSteamEngine']
if d.get('arrangements'):
    for a in d['arrangements']:
        m = a['measurements']; c = a.get('physicsCalibration') or {}
        engines = [dict(id=e['id'], cyl=e['cylinders'], bore=e['boreM'], stroke=e['strokeM'], pull=bool(e.get('includedInLocomotivePull'))) for e in m.get('engines', []) if e.get('active')]
        add(a['id'], bool(a.get('poweredTender')), bool(c.get('compound')), c.get('equalisedEngines') or 0, m['driverRadiusM'],
            (m.get('tender') or {}).get('driverRadiusM') or 0, m['poweredAxles'], m['totalAxles'], m['totalMassKg'], m['slipFrictionCoefficient'], engines)
elif d.get('bodyChanges'):
    seen = set()
    for a in d['bodyChanges']:
        if a['id'] in seen: continue
        seen.add(a['id']); m = a['mechanics']; c = m['physicsCalibration']; equal = c.get('equalisedEngines') or 0
        # The capture lists all three native engine slots; a slot works only when the layout's own groups use it.
        working = 2 if c.get('compound') else max(1, equal)
        by = {e['eventPort'].split('.')[0]: e for e in m['engines']}
        engines = [dict(id=k, cyl=by[k]['cylinders'], bore=by[k]['bore'], stroke=by[k]['stroke'], pull=True) for k in ORDER[:working]]
        mass = a['rotationAfter']['root']['massKg'] * 2 # native: half the total rides on the car body
        if m['powered'] == 0: continue                  # 4-0-4: no drivers on the locomotive
        add(a['id'], False, bool(c.get('compound')), equal, m['forceRadius'], 0, m['powered'], m['axles'], mass, m['slipCoefficient'], engines)
else:
    raise SystemExit(f"{capture} has no layout measurements ({d.get('mode') or d.get('error')}). Run the structural test, or pass another capture.")
if len(sys.argv) > 3:
    for a in json.load(open(sys.argv[3], encoding='utf-8-sig')):
        if a['noTruck']: continue
        e = [dict(id='steamEngine', cyl=2, bore=a['boreM'], stroke=a['strokeM'], pull=True)]
        if a['id'] == 58:
            game = [r for r in rows if r['id'] == 58 and not r['tender']]
            grip = a['slipCoefficient'] * a['massKg'] / a['total'] * G
            if game and abs(game[0]['gripPerAxle'] / grip - 1) > .005: raise SystemExit('58 differs between the capture and the probe: one of them is from another build')
            if game: continue
        elif not a['full']: continue
        add(a['id'], False, False, 0, a['radius'], 0, a['powered'], a['total'], a['massKg'], a['slipCoefficient'], e)
missing = [i for i in range(len(names)) if i not in {r['id'] for r in rows} and names[i].split(' ')[0] != '4-0-4']
if missing: print('Not in this capture:', ', '.join(f'{i} {names[i]}' for i in missing))
with open(out, 'w', newline='', encoding='utf-8') as f:
    w = csv.DictWriter(f, fieldnames=list(rows[0].keys())); w.writeheader(); w.writerows(rows)
print(len(rows), 'rows from', d.get('version'), 'capture')
