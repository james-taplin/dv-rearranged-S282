"""Local evidence: front-step clearance of every 0-x-x arrangement's front cylinders.

James, 22 Nov 2026: at least 5 cm absolute clearance between the closest points of
the cylinders and the front steps on all 0-x-x arrangements.

Replays the installed LocoMeshSplitter selections for both separate step meshes
and the outboard pilot platform at both LODs. Maps the native cylinder triangles
into their arrangement frames and checks their sampled clearance.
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
CASING_EVIDENCE = ROOT / "evidence/cylinder-casing-tests"
sys.path.insert(0, str(CASING_EVIDENCE))
from extract_native import extract_lod

REQUIRED = .05
NATIVE_CYLINDER_FRONT = 10.22    # LMS native casing front face (native-casings.json bounds)
NATIVE_CYLINDER_REAR = 8.803
FRANKLIN_FRONT = 10.086          # franklin-type-b cylinder front, native drive frame
TRIPLEX_LOGGED_SCALE = .910  # 3.0.8.8 running gear log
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
    # The shipped build defines B99_TURBINE_TRIAL; that branch comes first and ends at the matched semicolon.
    body = m.group(1).replace("#if B99_TURBINE_TRIAL", "")
    if re.fullmatch(r"\s*0f\s*", body):
        return 0.0
    # Only the 4-8-8-4 Fat Fellow moves its pilot, and it is not one of the cases here.
    fat = re.fullmatch(r"\s*WheelArrangement\.IsFatFellow\(id\)\s*\?\s*(\w+)\s*:\s*0f\s*", body)
    if fat:
        named = re.search(r"IsFatFellow\(int id\)\s*=>\s*(?:#if B99_TURBINE_TRIAL\s*)?id\s*==\s*\(int\)WheelArrangementType\.(\w+)\s*;", text("WheelArrangement.cs"))
        number = re.search(r"\b" + named.group(1) + r"\s*=\s*(\d+)", text("WheelArrangement.cs")) if named else None
        if not number:
            raise SystemExit("Fat Fellow arrangement not found in source")
        return const(profile, fat.group(1)) if wheel_id == int(number.group(1)) else 0.0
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
    assets = Path(game) / "Mods" / "LocoMeshSplitter" / "assets"
    lods = []
    for lod in (0, 1):
        obj = assets / ("s282_locomotive_body" + ("_LOD1" if lod else "") + ".obj")
        parts = {p["name"].removeprefix(f"native-lod{lod}-"): part_tris(p) for p in
                 extract_lod(obj, CASING_EVIDENCE / f"LMS_LOD{lod}.reference.txt", lod, include_steps=True)["parts"]}
        steps = sample(parts["steps-left"] + parts["steps-right"])
        platform = [p for p in sample(parts["pilot"]) if abs(p[0]) > .74]
        lods.append((columns(steps, rear=True), columns(platform, rear=True), sample(parts["left"] + parts["right"])))
    franklin = [p for s in cas["sources"] for p in s["parts"] if p["name"].startswith("franklin")][0]
    fr = sample(part_tris(franklin))
    fr += [(-x, y, z) for x, y, z in fr]
    return lods, fr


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
                # A reversal in the same section column is a fore-aft overlap.
                # Across columns, measure distance without treating separated
                # lateral/vertical surfaces as a penetration.
                e = pz - c[2] if di == dj == 0 and pz <= c[2] else math.hypot(lat, pz - c[2])
                if e < best[0]:
                    best = (e, (p[0], p[1], pz), c)
    return best


def engine_map(face, scale, native_front, dy=0.0):
    # Mallet EngineMap: x kept, y and z scaled about the engine origin.
    return lambda p: (p[0], scale * p[1] + dy, face - scale * native_front + scale * p[2])


def normalized_twelve(offset, scale):
    shape = text("CylinderCasingShape.cs")
    piston, valve, rear = (const(shape, k) for k in ("NativePistonY", "NativeValveY", "NativeRearFaceZ"))

    def mapped(p):
        x, y, z = p
        if y <= piston:
            body_y = scale * piston + y - piston
        elif y >= valve:
            body_y = scale * valve + y - valve
        else:
            t = (y - piston) / (valve - piston)
            body_y = scale * piston + (valve - piston) * (t + (scale - 1) * t * t * (3 - 2 * t))
        return x, body_y, offset + scale * rear + z - rear

    return mapped


def cases():
    profile, setback = text("BodyPhysicsProfile.cs"), text("WheelRearranger.ExpressSetback.cs")
    big, triplex = text("WheelRearranger.BigMallet.cs"), text("WheelRearranger.Triplex.cs")
    advance = const(profile, "ZeroLeadingAdvanceM")
    cylinder_advance = advance - const(setback, "ZeroLeadingCylinderSetbackM")
    # James, 3 Dec 2026 (3.1.2): the conventional 0-x-x cylinders go a further Zero*CylinderForwardM forward.
    eight = const(profile, "ZeroEightCylinderForwardM")
    for wid, name in ((6, "0-8-0"), (7, "0-8-2"), (8, "0-8-4"), (18, "0-10-0"), (19, "0-10-2"), (20, "0-10-4")):
        yield wid, name, "lms", pilot_offset(profile, wid), (lambda p, d=cylinder_advance + eight: (p[0], p[1], p[2] + d))
    # ApplyCylinderCasings normalizes the full casting around its rear face in the drive frame.
    twelve = 1.1 + advance + const(setback, "ZeroTwelveForwardM") - const(setback, "ZeroTwelveCylinderSetbackM") + const(profile, "ZeroTwelveCylinderForwardM")
    yield 27, "0-12-0", "lms", pilot_offset(profile, 27), normalized_twelve(twelve, .84)
    angus = const(big, "AngusDriverScale")
    # James, 3 Dec 2026 (3.1.2): the articulated 0-x-x-x front cylinders also go ArticulatedZeroCylinderForwardM forward.
    articulated = const(profile, "ArticulatedZeroCylinderForwardM")
    for wid, kind, name, setback, scale in ((41, "s08880", "0-8-8-0", "AngusFrontCylinderSetbackM", angus),
                                            (52, "s0660", "0-6-6-0", "TrucklessMalletFrontCylinderSetbackM",
                                             angus * const(big, "TrucklessMalletDriverSizeFactor"))):
        face = NATIVE_CYLINDER_FRONT + spec_float(big, kind, "FrontExtra") - const(big, setback) + articulated
        yield wid, name, "lms", 0.0, engine_map(face, scale, NATIVE_CYLINDER_FRONT)
    m = re.search(r"TrucklessFrontCylinderSetbackM\s*=\s*([0-9.]+)f", triplex)
    face = FRANKLIN_FRONT + const(triplex, "TrucklessFrontExtra") - (float(m.group(1)) if m else 0.0) + articulated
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
    lods, franklin = load(a.game, a.casings)
    fs = text("ThreeCylinderFrontSteps.cs")
    step_shift = const(fs, "StepBottomZ") - const(fs, "StepTopZ")
    rows, failed = [], []
    for wid, name, mesh, pilot, mapping in cases():
        measurements = []
        for lod, (steps, platform, lms) in enumerate(lods):
            cylinder = franklin if mesh == "franklin" else lms
            # James, 3 Dec 2026 (3.1.2): every layout without a leading truck has its steps moved forward
            # by StepShiftM (WheelRearranger.ApplyNoLeadingTruckFront); the pilot platform stays.
            for label, points, offset in (("steps", steps, step_shift), ("pilot platform", platform, pilot)):
                measurements.append((clearance(points, cylinder, offset, mapping), lod, label))
        # James, 3 Dec 2026 (3.1.2): "clip for now" - the 0-x-x and 0-x-x-x front cylinders go to the marked place and may
        # clip the outboard pilot platform; only the moved steps are held to the 5 cm rule there.
        platform_exempt = wid in (6, 7, 8, 18, 19, 20, 27, 40, 41, 52)
        platform = min((m for m in measurements if m[2] == "pilot platform"), key=lambda m: m[0][0])
        if platform_exempt:
            measurements = [m for m in measurements if m[2] == "steps"]
        (r, sp, cp), lod, part = min(measurements, key=lambda m: m[0][0])
        row = {"id": wid, "name": name, "pilotOffsetM": pilot, "clearanceM": round(r, 3),
               "lod": lod, "part": part, "pilotPlatformClearanceM": round(platform[0][0], 3), "pilotPlatformExempt": platform_exempt,
               "stepPoint": [round(x, 3) for x in sp] if sp else None, "cylinderPoint": [round(x, 3) for x in cp] if cp else None}
        rows.append(row)
        print(f"{wid:>2} {name:<10} LOD{lod} {part:<14} clearance {r:+.3f} m" + (f" (pilot platform {platform[0][0]:+.3f} m, allowed to clip)" if platform_exempt else ""))
        if r < REQUIRED - 1e-4:
            failed.append(f"{name}: front cylinders {r:+.3f} m from the front steps (needs {REQUIRED})")
    result = {"passed": not failed, "checks": len(rows), "requiredM": REQUIRED, "rows": rows, "failures": failed,
              "scope": "Sampled native LMS split step, pilot and casing triangles at both LODs with source placements. "
                       "0-2-2-2-0 scale from the running gear log. No in-game rendering."}
    a.output.parent.mkdir(parents=True, exist_ok=True)
    a.output.write_text(json.dumps(result, indent=2), encoding="utf-8")
    for f in failed:
        print("FAIL " + f)
    sys.exit(0 if not failed else 1)


if __name__ == "__main__":
    main()
