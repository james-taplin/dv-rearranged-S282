"""Local evidence: front-step clearance of every 0-x-x arrangement's front cylinders.

James, 22 Nov 2026: at least 5 cm absolute clearance between the closest points of
the cylinders and the front steps on all 0-x-x arrangements.

Reads the installed LocoMeshSplitter body OBJ (native S282 geometry, never packaged)
and the native/Franklin casing triangles in evidence/cylinder-casing-tests/
native-casings.json (written by that folder's extract_native.py). Placements are
read from the production source, so the check fails when a constant moves a
cylinder or the pilot back into the steps.

Steps: the LMS pilot (pilotLimit1/2/3 boxes, body z + 4.88) less the casing
vertices, outboard of the frame rails (|x| > .74; the rails run inside the
cylinders 4 cm away on the stock S282 and no layout here moves them). Clearance
per (x, y) column on a 1 cm grid: the rear-most step point against the front-most
cylinder point within 6 cm laterally; 3D distance when the step is ahead,
negative penetration depth otherwise.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "RearrangedS282"
REQUIRED = .05
NATIVE_CYLINDER_FRONT = 10.22    # LMS native casing front face (native-casings.json bounds)
NATIVE_CYLINDER_REAR = 8.803
FRANKLIN_FRONT = 10.086          # franklin-type-b cylinder front, native drive frame
TRIPLEX_LOGGED_SCALE = .65 / .7121  # 0-2-2-2-0 driver radius logged by the game (FleetRules case 40)
GRID, REACH = .01, 6


def text(name):
    return (SOURCE / name).read_text(encoding="utf-8-sig")


def const(src, name):
    m = re.search(name + r"\s*=\s*(-?[0-9.]+)f", src)
    if not m:
        raise SystemExit("Constant not found in source: " + name)
    return float(m.group(1))


def spec_float(src, kind, field):
    m = re.search(r"WheelArrangementType\." + kind + r": return new MalletSpec \{([^}]*)\}", src)
    if not m:
        raise SystemExit("Mallet spec not found: " + kind)
    f = re.search(field + r"\s*=\s*([A-Za-z0-9_.]+?)f?\s*[,}]", m.group(1) + "}")
    if not f:
        return 0.0
    v = f.group(1)
    return float(v) if re.fullmatch(r"-?[0-9.]+", v) else const(src, v)


def pilot_offset(profile, wheel_id):
    m = re.search(r"internal static float PilotOffset\(int id\)\s*=>([^;]*);", profile)
    body = m.group(1)
    if re.fullmatch(r"\s*0f\s*", body):
        return 0.0
    ids = [int(i) for i in re.findall(r"id==(\d+)", body)]
    val = float(re.search(r"\?\s*(-?[0-9.]+)f", body).group(1))
    return val if wheel_id in ids else 0.0


def sample(tris, h=.01):
    out = []
    for a, b, c in tris:
        n = max(1, int(max(math.dist(a, b), math.dist(b, c), math.dist(a, c)) / h))
        for i in range(n + 1):
            for j in range(n + 1 - i):
                u, v = i / n, j / n
                w = 1 - u - v
                out.append(tuple(w * a[k] + u * b[k] + v * c[k] for k in range(3)))
    return out


def part_tris(part):
    vs, t = part["vertices"], part["triangles"]
    idx = [t[i:i + 3] for i in range(0, len(t), 3)] if t and isinstance(t[0], int) else t
    return [[tuple(vs[i]) for i in tri] for tri in idx]


def load(game, casings):
    cas = json.loads(casings.read_text(encoding="utf-8"))
    native = cas["sources"][0]["parts"]
    excluded = set()
    for p in native:
        excluded |= set(p["sourceVertexIds"])
    obj = Path(game) / "Mods" / "LocoMeshSplitter" / "assets" / "s282_locomotive_body.obj"
    V, F = [], []
    for line in obj.read_text(encoding="utf-8-sig").splitlines():
        b = line.split()
        if not b:
            continue
        if b[0] == "v":
            V.append(tuple(map(float, b[1:4])))
        elif b[0] == "f":
            F.append([int(x.split("/")[0]) - 1 for x in b[1:]])
    boxes = [((-1.2, -.4), (0, 1.04), (4.9, 8)), ((.4, 1.2), (0, 1.04), (4.9, 8)), ((-1.2, 1.2), (0, 1.2), (6.2, 8))]
    inside = lambda p, bx: all(bx[a][0] <= p[a] <= bx[a][1] for a in range(3))
    steps = [[(V[i][0], V[i][1], V[i][2] + 4.88) for i in f] for f in F
             if not any(i in excluded for i in f) and any(all(inside(V[i], bx) for i in f) for bx in boxes)]
    step_pts = [p for p in sample(steps) if abs(p[0]) > .74]
    lms = [tri for p in native if p["name"] in ("native-lod0-left", "native-lod0-right") for tri in part_tris(p)]
    franklin = [p for s in cas["sources"] for p in s["parts"] if p["name"].startswith("franklin")][0]
    fr = sample(part_tris(franklin))
    fr += [(-x, y, z) for x, y, z in fr]
    return step_pts, sample(lms), fr


def columns(points, rear):
    g = {}
    for p in points:
        k = (round(p[0] / GRID), round(p[1] / GRID))
        if k not in g or (p[2] < g[k][2] if rear else p[2] > g[k][2]):
            g[k] = p
    return g


def clearance(step_cols, cyl_pts, pilot_dz, mapping):
    cyl = columns([mapping(p) for p in cyl_pts], rear=False)
    best = (9.0, None, None)
    for (i, j), p in step_cols.items():
        pz = p[2] + pilot_dz
        for di in range(-REACH, REACH + 1):
            for dj in range(-REACH, REACH + 1):
                c = cyl.get((i + di, j + dj))
                if not c:
                    continue
                lat = math.hypot(p[0] - c[0], p[1] - c[1])
                e = math.hypot(lat, pz - c[2]) if pz > c[2] else -lat - (c[2] - pz)
                if e < best[0]:
                    best = (e, (p[0], p[1], pz), c)
    return best


def engine_map(face, scale, native_front, dy=0.0):
    # Mallet EngineMap: x kept, y and z scaled about the engine origin.
    return lambda p: (p[0], scale * p[1] + dy, face - scale * native_front + scale * p[2])


def cases():
    profile, setback = text("BodyPhysicsProfile.cs"), text("WheelRearranger.ExpressSetback.cs")
    big, triplex = text("WheelRearranger.BigMallet.cs"), text("WheelRearranger.Triplex.cs")
    advance = const(profile, "ZeroLeadingAdvanceM")
    for wid, name in ((6, "0-8-0"), (7, "0-8-2"), (8, "0-8-4"), (18, "0-10-0"), (19, "0-10-2"), (20, "0-10-4")):
        yield wid, name, "lms", pilot_offset(profile, wid), (lambda a: lambda p: (p[0], p[1], p[2] + a))(advance)
    # 0-12-0: 12-small casing (Show12SmallDrivers 1.1 + .84 z, -.11 y) moved forward by the shared
    # advance plus ZeroTwelveForwardM; modelled as the native casing mapped like an engine.
    twelve = 1.1 + .84 * NATIVE_CYLINDER_FRONT + advance + const(setback, "ZeroTwelveForwardM")
    yield 27, "0-12-0", "lms", pilot_offset(profile, 27), engine_map(twelve, .84, NATIVE_CYLINDER_FRONT, -.11)
    angus = const(big, "AngusDriverScale")
    for wid, kind, name, scale in ((41, "s08880", "0-8-8-0", angus),
                                   (52, "s0660", "0-6-6-0", angus * const(big, "TrucklessMalletDriverSizeFactor"))):
        face = NATIVE_CYLINDER_FRONT + spec_float(big, kind, "FrontExtra") - spec_float(big, kind, "FrontCylinderSetback")
        yield wid, name, "lms", 0.0, engine_map(face, scale, NATIVE_CYLINDER_FRONT)
    m = re.search(r"TrucklessFrontCylinderSetbackM\s*=\s*([0-9.]+)f", triplex)
    face = FRANKLIN_FRONT + const(triplex, "TrucklessFrontExtra") - (float(m.group(1)) if m else 0.0)
    yield 40, "0-2-2-2-0", "franklin", 0.0, engine_map(face, TRIPLEX_LOGGED_SCALE, FRANKLIN_FRONT)


def main():
    global SOURCE
    ap = argparse.ArgumentParser()
    ap.add_argument("--game", default=r"B:\SteamLibrary\steamapps\common\Derail Valley")
    ap.add_argument("--casings", type=Path, default=ROOT / "evidence/cylinder-casing-tests/native-casings.json")
    ap.add_argument("--output", type=Path, required=True)
    ap.add_argument("--source", type=Path, default=SOURCE, help="RearrangedS282 source folder to read placements from")
    a = ap.parse_args()
    SOURCE = a.source
    steps, lms, franklin = load(a.game, a.casings)
    step_cols = columns(steps, rear=True)
    rows, failed = [], []
    for wid, name, mesh, pilot, mapping in cases():
        r, sp, cp = clearance(step_cols, franklin if mesh == "franklin" else lms, pilot, mapping)
        row = {"id": wid, "name": name, "pilotOffsetM": pilot, "clearanceM": round(r, 3),
               "stepPoint": [round(x, 3) for x in sp] if sp else None, "cylinderPoint": [round(x, 3) for x in cp] if cp else None}
        rows.append(row)
        print(f"{wid:>2} {name:<10} pilot {pilot:+.2f}  clearance {r:+.3f} m")
        if r < REQUIRED - 1e-4:
            failed.append(f"{name}: front cylinders {r:+.3f} m from the front steps (needs {REQUIRED})")
    result = {"passed": not failed, "checks": len(rows), "requiredM": REQUIRED, "rows": rows, "failures": failed,
              "scope": "Native LMS pilot/step and casing triangles with source placements; 0-12-0 casing and 0-2-2-2-0 "
                       "scale modelled (see script). No in-game rendering."}
    a.output.parent.mkdir(parents=True, exist_ok=True)
    a.output.write_text(json.dumps(result, indent=2), encoding="utf-8")
    for f in failed:
        print("FAIL " + f)
    sys.exit(0 if not failed else 1)


if __name__ == "__main__":
    main()
