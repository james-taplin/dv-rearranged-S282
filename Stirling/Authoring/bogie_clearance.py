"""4-2-2 Stirling Single lead bogie clearance against the authored Stirling kit.

James, 26 Nov 2026: the 4-2-2 is the 2-2-2 Super Single with its front carrying axle
replaced by a four-wheel lead bogie. On 27 Nov James moved only its second axle
back 1.1 m (Z8.55), retaining the front at Z10.75. This measures every vertex of the
committed stirling_bodywork.json against each bogie wheel's conservative envelope
(full flange radius across the whole wheel width) and each axle shaft, so the
bogie can be fitted without re-authoring the bundle.

    python -I Stirling/Authoring/bogie_clearance.py

Writes Stirling/Authoring/bogie-clearance.json. Geometry only: no native S282
parts, no bogie swing on curves and no game rendering are modelled.
"""
import hashlib, json, math, os

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.join(HERE, '..', 'models', 'stirling_bodywork.json')
OUT = os.path.join(HERE, 'bogie-clearance.json')

# StirlingLayout.cs
FRONT_CARRYING_Z = 10.20
HALF_WHEELBASE = .55
RADIUS = .529 * .8                    # FrontCarryingRadius
FLANGE = RADIUS * .38681 / .355       # FlangeRatio
AXLE_Y = RADIUS                       # FrontCarryingY
WHEEL_X = (.6886, .8065)              # StirlingContactGeometry wheel profile, inner flange face to outer tread
AXLE_RADIUS = .09                     # conservative shaft allowance
AXLES = (FRONT_CARRYING_Z + HALF_WHEELBASE, FRONT_CARRYING_Z - HALF_WHEELBASE - 1.1)


def main():
    raw = open(SOURCE, 'rb').read()
    meshes = json.loads(raw.decode('utf-8-sig'))['meshes']
    wheel, shaft = [], []
    for mesh in meshes:
        best_wheel = best_shaft = None
        for x, y, z in mesh['vertices']:
            ax = abs(x)
            for az in AXLES:
                r = math.hypot(y - AXLE_Y, z - az)
                dx = 0. if WHEEL_X[0] <= ax <= WHEEL_X[1] else min(abs(ax - WHEEL_X[0]), abs(ax - WHEEL_X[1]))
                gap = math.hypot(dx, max(0., r - FLANGE))
                if best_wheel is None or gap < best_wheel[0]:
                    best_wheel = (gap, [round(x, 4), round(y, 4), round(z, 4)], az)
                if ax < WHEEL_X[0]:
                    g = r - AXLE_RADIUS
                    if best_shaft is None or g < best_shaft[0]:
                        best_shaft = (g, [round(x, 4), round(y, 4), round(z, 4)], az)
        wheel.append({'mesh': mesh['name'], 'gapM': round(best_wheel[0], 4), 'vertex': best_wheel[1], 'axleZ': best_wheel[2]})
        if best_shaft:
            shaft.append({'mesh': mesh['name'], 'gapM': round(best_shaft[0], 4), 'vertex': best_shaft[1], 'axleZ': best_shaft[2]})
    wheel.sort(key=lambda r: r['gapM']); shaft.sort(key=lambda r: r['gapM'])
    result = {
        'sourceSha256': hashlib.sha256(raw).hexdigest().upper(),
        'axlesZ': [round(a, 3) for a in AXLES], 'treadRadiusM': round(RADIUS, 4), 'flangeRadiusM': round(FLANGE, 4),
        'passed': wheel[0]['gapM'] > .02 and shaft[0]['gapM'] > .05,
        'closestToWheels': wheel[:6], 'closestToAxles': shaft[:4],
        'limits': 'Authored kit vertices only (no edge/face distance, no native S282 parts, no bogie swing on curves). '
                  'Wheel envelope conservatively uses the flange radius across the whole wheel width.',
    }
    with open(OUT, 'w', encoding='utf-8', newline='\n') as f:
        json.dump(result, f, indent=2)
        f.write('\n')
    print(json.dumps({k: result[k] for k in ('passed', 'axlesZ')}), wheel[0], shaft[0])
    return 0 if result['passed'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
