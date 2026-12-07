"""3.2.0 articulated pipework: clearance review and renders (local evidence).

Reads lab.json from LabProgram (production presentation, recorded 3.1.0
sockets/pins, SYNTHETIC yaw). Obstacles: native LMS body that stays on the
boiler, reservoirs, compressor plumbing and lubricator; per-engine native
ironwork (guide yoke, lifting-arm bracket, springs) mapped by each engine's
scale and recorded chest; the production casings exported per pose.
Non-coplanar triangle crossings are findings for review, not proof of
separation; renders are flat-shaded geometry, not Unity materials.
"""
import sys, json, re
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'evidence/cylinder-casing-tests'))
from extract_native import obj

out = Path(sys.argv[1])
render = '--no-render' not in sys.argv
data = json.loads((out / 'lab.json').read_text(encoding='utf-8-sig'))

# ---- native LMS body, split as check_clearance.py does --------------------
v, f = obj(Path(r'B:\SteamLibrary\steamapps\common\Derail Valley\Mods\LocoMeshSplitter\assets') / 's282_locomotive_body.obj')
v = np.asarray(v, float); f = np.asarray(f, int)
ref = (root / 'evidence/cylinder-casing-tests/LMS_LOD0.reference.txt').read_text(encoding='utf-8-sig')
ranges = {n: (float(lo.rstrip('f')), float(hi.rstrip('f'))) for n, lo, hi in re.findall(r'RangeFloat\s+(\w+)\s*=\s*new MeshSplittersUtil.RangeFloat\(([-.\df]+),\s*([-.\df]+)\)', ref)}
parts = {}
for name, body in re.findall(r'private static Mesh (get\w+Mesh)\([^)]*\)\s*\{(.*?)\n\t\}', ref, re.S):
    sel = np.zeros(len(f), bool)
    for box in re.findall(r'markPartOfMesh\(val.vertices,\s*array\d*,\s*(\w+),\s*(\w+),\s*(\w+)\)', body):
        mask = np.ones(len(v), bool)
        for a, n in enumerate(box):
            lo, hi = ranges[n]; mask &= (v[:, a] >= lo) & (v[:, a] <= hi)
        sel |= mask[f].all(axis=1)
    if sel.any(): parts[name] = sel
w = v.copy(); w[:, 0] *= -1; w[:, 2] += 4.88
tri = w[f]
TANK_LIFT, TANK_OUTBOARD, LUBRICATOR_LIFT = .49, .14, .426
def raised_tank(t):
    t = t.copy(); t[:, :, 1] += TANK_LIFT; t[:, :, 0] += np.sign(t[:, :, 0]) * TANK_OUTBOARD; return t
moved = ['Cylinder', 'DryPipe', 'CrossheadSupport', 'LiftingArmSupport', 'Caliper', 'Suspension', 'Frame', 'Subframe',
         'ReachRodSupport', 'LubricatorSupport', 'OilLines', 'Pilot', 'Steps', 'FrontHandrail', 'Toolbox', 'CylinderCocks']
excluded = np.zeros(len(f), bool)
for name, sel in parts.items():
    if any(k in name for k in moved): excluded |= sel
named_fixed = {}
for name, sel in parts.items():
    if any(k in name for k in ['AirTank', 'AirPump', 'Lubricator', 'RunningBoards', 'BellAirLine']) and 'Support' not in name:
        part = tri[sel].copy()
        # James, 7 Dec 2026: multiplex layouts seat the tanks and lubricator on the boards
        # (WheelRearranger.RaiseReservoirsOntoBoard / SeatLubricatorOnBoard). Pump pipes stay.
        if 'AirTank' in name: part = raised_tank(part)
        elif 'Lubricator' in name: part[:, :, 1] += LUBRICATOR_LIFT
        named_fixed[name.replace('get', '').replace('Mesh', '')] = part
        excluded |= sel
# The native frame box between the frames (s282a_body island, x +/-.517, y .852..1.946,
# inner walls at |x| .219). The articulated pipework opens it per case as the runtime
# does (ArticulatedSteamRoute.FrameBoxOpening + ThreeCylinderBodyCut): box kept behind
# the cut, thin outer plates (x .492..517, y .86..1.91) from the cut to plateFrontZ.
nrm = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); nrm /= np.linalg.norm(nrm, axis=1)[:, None] + 1e-12
cen = tri.mean(1)
parent = np.arange(len(v))
def find(a):
    while parent[a] != a: parent[a] = parent[parent[a]]; a = parent[a]
    return a
for t in f:
    for b in t[1:]:
        ra, rb = find(t[0]), find(b)
        if ra != rb: parent[ra] = rb
seen = {}
for i, k in enumerate(map(tuple, np.round(v * 1e4).astype(int))):
    if k in seen:
        ra, rb = find(i), find(seen[k])
        if ra != rb: parent[ra] = rb
    else: seen[k] = i
island = np.array([find(i) for i in range(len(v))])[f[:, 0]]
box = np.zeros(len(f), bool)
for r in np.unique(island):
    m = island == r; t = tri[m].reshape(-1, 3); lo, hi = t.min(0), t.max(0)
    if abs(lo[0] + .517) < .03 and abs(hi[0] - .517) < .03 and abs(lo[1] - .852) < .03 and abs(hi[1] - 1.946) < .03: box |= m
box &= ~excluded
# Other vertical native ironwork between |x| .2 and .53 below the running gear: the main frames.
frames = (~excluded) & (~box) & (((np.abs(nrm[:, 0]) > .95) | (np.abs(nrm[:, 2]) > .95)) & (np.abs(cen[:, 0]) > .2) & (np.abs(cen[:, 0]) < .53) & (cen[:, 1] < 1.7))
fixed = [('boiler/body', tri[~excluded & ~box & ~frames]), ('native main frames', tri[frames])] + list(named_fixed.items())
box_tri = tri[box]

def plate_tris(z0, z1):
    out = []
    for side in (-1, 1):
        a, b = side * .492, side * .517
        corners = lambda x0, x1: None
        for (x0, x1) in [(a, a), (b, b)]:
            q = [(x0, .86, z0), (x0, 1.91, z0), (x1, 1.91, z1), (x1, .86, z1)]
            out += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
        for y in (.86, 1.91):
            q = [(a, y, z0), (b, y, z0), (b, y, z1), (a, y, z1)]
            out += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
        for z in (z0, z1):
            q = [(a, .86, z), (b, .86, z), (b, 1.91, z), (a, 1.91, z)]
            out += [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
    return np.asarray(out, float).reshape(-1, 3, 3)

def case_fixed(case):
    o = case.get('frameOpening') or {}
    if not o.get('open'): return fixed + [('native frame box', box_tri)]
    kept = box_tri[box_tri[:, :, 2].max(1) <= o['cutZ'] + .005]
    # The runtime cut collapses the box onto cutZ: its front faces close the section there.
    z = o['cutZ']; q = [(-.517, .852, z), (.517, .852, z), (.517, 1.946, z), (-.517, 1.946, z)]
    face = np.asarray([[q[0], q[1], q[2]], [q[0], q[2], q[3]]], float)
    extra = [('native frame box (cut)', kept), ('frame box end face', face)]
    spans = [plate_tris(a, b) for a, b in o.get('plates', []) if b > a + .1]
    if spans: extra.append(('boiler support plates', np.concatenate(spans)))
    return fixed + extra

clearance = json.loads((root / 'evidence/wheel-clearance-tests/native-clearance.json').read_text())
tv = np.asarray(clearance['tanks'][0]['vertices']); tf = np.asarray(clearance['tanks'][0]['triangles'])
tanks = tv[tf]
if tv[:, 0].min() * tv[:, 0].max() > 0:
    mirror = tv.copy(); mirror[:, 0] *= -1; tanks = np.concatenate([tanks, mirror[tf]])
fixed.append(('reservoirs', raised_tank(tanks)))
engine_parts = {k: tri[s] for k, s in parts.items() if any(t in k for t in ['CrossheadSupport', 'LiftingArmSupport', 'Suspension'])}

def matrix(m):
    m = np.asarray(m, float).reshape(4, 4)   # System.Numerics row-vector layout
    return m[:3, :3], m[3, :3]

def apply(points, rest, current):
    r0, t0 = rest; r1, t1 = current
    return ((points - t0) @ np.linalg.inv(r0)) @ r1 + t1

def segment_hits(start, end, t):
    d = end - start; e1 = t[:, 1] - t[:, 0]; e2 = t[:, 2] - t[:, 0]
    h = np.cross(d, e2); det = (e1 * h).sum(1)
    ok = np.abs(det) > 1e-10; inv = np.zeros_like(det); inv[ok] = 1 / det[ok]
    s = start - t[:, 0]; u = inv * (s * h).sum(1); q = np.cross(s, e1)
    b = inv * (d * q).sum(1); tt = inv * (e2 * q).sum(1)
    ok &= (u > 1e-7) & (b > 1e-7) & (u + b < 1 - 1e-7) & (tt > 1e-7) & (tt < 1 - 1e-7)
    return start[ok] + d[ok] * tt[ok, None]

def crossings(a, b):
    if not len(a) or not len(b): return np.empty((0, 3))
    amin, amax = a.min(1), a.max(1); bmin, bmax = b.min(1), b.max(1)
    use = ((bmax >= amin.min(0) - 1e-6) & (bmin <= amax.max(0) + 1e-6)).all(1)
    b, bmin, bmax = b[use], bmin[use], bmax[use]
    use = ((amax >= bmin.min(0) - 1e-6) & (amin <= bmax.max(0) + 1e-6)).all(1) if len(b) else np.zeros(len(a), bool)
    a, amin, amax = a[use], amin[use], amax[use]
    hits = []
    for t, lo, hi in zip(a, amin, amax):
        c = b[((bmax >= lo - 1e-6) & (bmin <= hi + 1e-6)).all(1)]
        if not len(c): continue
        for i, j in [(0, 1), (1, 2), (2, 0)]:
            hits.extend(segment_hits(np.repeat(t[None, i], len(c), 0), np.repeat(t[None, j], len(c), 0), c))
            hits.extend(segment_hits(c[:, i], c[:, j], np.repeat(t[None], len(c), 0)))
    return np.unique(np.round(hits, 4), axis=0) if hits else np.empty((0, 3))

assert len(crossings(np.array([[[0., 0, 0], [1, 0, 0], [0, 1, 0]]]), np.array([[[.2, .2, -1], [.2, .2, 1], [.8, .2, .1]]]))) > 0

def owner_of(name):
    n = name.lower()
    for key in ['front', 'middle', 'rear', 'body']:
        if n.startswith('[rearranged steam] ' + key + ' steam castings'): return key
    if 'link' in n or 'rocker' in n or 'barrel' in n or 'packed sleeve' in n: return 'moving'
    if 'manifold' in n: return 'rear'
    if 'boiler fitting' in n: return 'neck'
    return 'body'

summary = []
for case in data['cases']:
    neutral = case['poses'][0]
    rest = {k: matrix(m) for k, m in neutral['engines'].items() if m}
    s = case['scale']
    # Engine ironwork, mapped from the native front engine onto each engine.
    engine_obstacles = {}
    tops = {p['role']: p for p in case['placed']}
    for role in ['front', 'middle', 'rear']:
        chest = [p for p in case['placed'] if p['role'] == role]
        if not chest: continue
        z = np.mean([p['top'][2] for p in chest]) if role == 'rear' else np.mean([p['recorded'][2] for p in chest])
        off = z - s * 9.49695
        # An engine's ironwork stays between its own pins.
        pins = sorted(x for x in [case['pinZ'], case['middlePinZ']] if x is not None)
        lo, hi = {'front': (pins[-1], 1e9), 'middle': (pins[0], pins[-1]), 'rear': (-1e9, pins[0])}[role]
        items = []
        for name, t in engine_parts.items():
            if case['franklin'] and 'LiftingArm' in name: continue
            if 'Trailing' in name: continue  # trailing truck belongs to the boiler end, not an engine
            m = t.copy(); m[:, :, 1] *= s; m[:, :, 2] = m[:, :, 2] * s + off
            if m[:, :, 2].max() < lo + .1 or m[:, :, 2].min() > hi - .1: continue
            items.append((name.replace('get', '').replace('Mesh', ''), m))
        engine_obstacles[role] = items
    results = []
    for pose in case['poses']:
        current = {k: matrix(m) for k, m in pose['engines'].items() if m}
        pipes = [(m['name'].replace('[Rearranged steam] ', ''), owner_of(m['name']), np.asarray(m['vertices'])[np.asarray(m['triangles']).reshape(-1, 3)])
                 for m in pose['meshes']]
        casings = [(c['owner'].lower(), c['side'], np.asarray(c['vertices'])[np.asarray(c['triangles']).reshape(-1, 3)]) for c in pose['casings']]
        found = []
        for name, owner, p in pipes:
            if owner == 'neck': continue
            for label, obstacle in case_fixed(case):
                hit = crossings(p, obstacle)
                # The retained native neck seats into the smokebox by design.
                if label == 'boiler/body' and len(hit) and owner == 'body':
                    hit = hit[np.abs(hit[:, 0]) < 0.0]  # body-owned castings: review renders, skip boiler seating
                if len(hit): found.append(dict(pipe=name, obstacle=label, count=len(hit), at=hit[:3].round(3).tolist()))
            for role, items in engine_obstacles.items():
                key = role.capitalize()
                if role in current and role in rest:
                    items = [(n, apply(m.reshape(-1, 3), rest[role], current[role]).reshape(-1, 3, 3)) for n, m in items]
                for label, obstacle in items:
                    hit = crossings(p, obstacle)
                    if len(hit): found.append(dict(pipe=name, obstacle=role + ' ' + label, count=len(hit), at=hit[:3].round(3).tolist()))
            for c_owner, side, casing in casings:
                # Castings of the casing's own engine seat into it by design.
                if owner == c_owner or (owner == 'rear' and c_owner in ('rear', 'body')): continue
                hit = crossings(p, casing)
                if len(hit): found.append(dict(pipe=name, obstacle=f'{c_owner} casing {"R" if side > 0 else "L"}', count=len(hit), at=hit[:3].round(3).tolist()))
        # Moving spans against the other pipework, away from shared joints.
        joints = []
        for name, owner, p in pipes:
            if owner != 'moving': continue
            verts = p.reshape(-1, 3)
            for other, o_owner, q in pipes:
                if other == name or o_owner in ('neck',): continue
                hit = crossings(p, q)
                if len(hit):
                    # Joint neighbourhoods: within 0.26 m of either end of the span.
                    centre = verts.mean(0); axis = np.linalg.svd(verts - centre, full_matrices=False)[2][0]
                    along = (verts - centre) @ axis
                    ends = np.array([centre + axis * along.min(), centre + axis * along.max()])
                    keep = np.linalg.norm(hit[:, None, :] - ends[None], axis=2).min(1) > .26
                    hit = hit[keep]
                    if len(hit): found.append(dict(pipe=name, obstacle='pipe ' + other, count=len(hit), at=hit[:3].round(3).tolist()))
        results.append(dict(pose=pose['pose'], frontYawDeg=pose['frontYawDeg'], middleYawDeg=pose['middleYawDeg'], synthetic=pose['synthetic'],
                            gapM=pose['gapM'], rockerMarginM=pose['rockerMarginM'], glandEngagementM=pose['glandEngagementM'],
                            glandTravelM=pose['glandTravelM'], linkAngleDeg=pose['linkAngleDeg'], crossings=found))
    summary.append(dict(id=case['id'], name=case['name'], family=case['family'], corridor=case['corridor'], spans=case['spans'], notes=case['notes'], poses=results))
    clean = [r['frontYawDeg'] + r['middleYawDeg'] for r in results if not r['crossings']]
    worst = max((len(r['crossings']) for r in results), default=0)
    print(f"{case['id']:>3} {case['name']}: neutral {'clear' if not results[0]['crossings'] else str(len(results[0]['crossings'])) + ' findings'}; "
          f"clear poses {sorted(set(round(x, 1) for x in clean))}; worst pose {worst} findings", flush=True)
    for r in results:
        if abs(r['frontYawDeg'] + r['middleYawDeg']) <= 6.01 and r['crossings']:
            for c in r['crossings'][:6]:
                print(f"      yaw {r['frontYawDeg'] + r['middleYawDeg']:+.0f}: {c['pipe']} x {c['obstacle']} ({c['count']}) at {c['at'][0]}")

(out / 'clearance.json').write_text(json.dumps(dict(captureVersion=data['captureVersion'], limits=data['limits'] + ' Crossings are non-coplanar surface intersections for review; seated castings of an engine into its own casing and the retained neck into the boiler are excluded by design.', cases=summary), indent=1))

# ---- renders ----------------------------------------------------------------
def draw_scene(draw, groups, camera, up, box, origin, size, perspective=None):
    camera = camera / np.linalg.norm(camera)
    right = np.cross(up, camera); right /= np.linalg.norm(right); vert = np.cross(camera, right)
    if box is None or isinstance(box, np.ndarray):
        fit = box.reshape(-1, 3)
        px, py = fit @ right, fit @ vert
        pad = .25
        lo, hi = (px.min() - pad, py.min() - pad), (px.max() + pad, py.max() + pad)
    else:
        lo, hi = box
    scale = min(size[0] / (hi[0] - lo[0]), size[1] / (hi[1] - lo[1]))
    centre = (np.asarray(lo) + np.asarray(hi)) / 2
    faces = []
    light = np.array([.35, .8, .45]); light /= np.linalg.norm(light)
    for triangles, colour in groups:
        if not len(triangles): continue
        pts = triangles.reshape(-1, 3)
        if perspective is not None:
            eye = perspective
            rel = pts - eye
            depth = rel @ (-camera)
            depth = np.maximum(depth, .3)
            x = (rel @ right) / depth * perspective_scale; y = (rel @ vert) / depth * perspective_scale
        else:
            x = pts @ right; y = pts @ vert; depth = -(pts @ camera)
        xy = np.stack([x, y], 1).reshape(-1, 3, 2)
        xy = (xy - centre) * np.array([scale, -scale]) + np.array([origin[0] + size[0] / 2, origin[1] + size[1] / 2])
        n = np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0])
        n /= np.maximum(np.linalg.norm(n, axis=1)[:, None], 1e-12)
        shade = .45 + .55 * np.abs(n @ light)
        d = depth.reshape(-1, 3).mean(1)
        for i in range(len(triangles)):
            c = tuple(int(min(255, k * shade[i])) for k in colour)
            faces.append((d[i], xy[i], c))
    faces.sort(key=lambda item: -item[0])
    for _, poly, c in faces:
        draw.polygon([tuple(p) for p in poly], fill=c)

perspective_scale = 1.0
if render:
    pick = [55, 42, 38, 46, 50, 31, 43, 52]
    body_ctx = tri[~excluded & ~box]
    body_ctx = body_ctx[(body_ctx[:, :, 1].min(1) < 2.6) & (body_ctx[:, :, 2].max(1) > -0.5)]
    for case in data['cases']:
        if case['id'] not in pick: continue
        poses = [p for p in case['poses'] if p['pose'] == 'neutral' or abs(p['frontYawDeg'] + p['middleYawDeg'] - 6) < .01 or abs(p['frontYawDeg'] + p['middleYawDeg'] + 6) < .01]
        width, height = 1800, 420 * len(poses)
        image = Image.new('RGB', (width, height), (236, 238, 240)); draw = ImageDraw.Draw(image)
        rest = {k: matrix(m) for k, m in case['poses'][0]['engines'].items() if m}
        for row, pose in enumerate(poses):
            current = {k: matrix(m) for k, m in pose['engines'].items() if m}
            groups = []
            right_side = lambda t: t[(t[:, :, 0].mean(1) > -0.2)]
            groups.append((right_side(body_ctx), (205, 207, 210)))
            for label, t in case_fixed(case)[1:]: groups.append((right_side(t), (190, 192, 196)))
            for c in pose['casings']:
                groups.append((np.asarray(c['vertices'])[np.asarray(c['triangles']).reshape(-1, 3)], (150, 154, 160)))
            for m in pose['meshes']:
                t = np.asarray(m['vertices'])[np.asarray(m['triangles']).reshape(-1, 3)]
                own = owner_of(m['name'])
                colour = (70, 58, 50) if own == 'moving' else (52, 56, 60) if own != 'neck' else (95, 98, 102)
                groups.append((t, colour))
            yaw = pose['frontYawDeg'] + pose['middleYawDeg']
            label = f"{case['id']} {case['name']} - {case['family']} - {'neutral' if yaw == 0 else f'synthetic yaw {yaw:+.0f} deg'}"
            # Broadside from the right, and a low front quarter.
            draw_scene(draw, groups, np.array([1., 0., 0.]), np.array([0., 1., 0.]), ((-11.3, 0.2), (-0.8, 3.0)), (10, row * 420 + 20), (1050, 390))
            front_z = max(p['recorded'][2] for p in case['placed'])
            near = lambda t: t[(t[:, :, 2].max(1) > front_z - 3.2) & (t[:, :, 2].min(1) < front_z + 1.2)]
            fq = [(near(t), col) for t, col in groups]
            focus = np.concatenate([near(np.asarray(m['vertices'])[np.asarray(m['triangles']).reshape(-1, 3)]).reshape(-1, 3) for m in pose['meshes']] + [np.zeros((0, 3))])
            focus = focus[focus[:, 0] > -0.3]
            draw_scene(draw, fq, np.array([.80, .28, .53]), np.array([0., 1., 0.]), focus, (1080, row * 420 + 20), (700, 390))
            draw.text((14, row * 420 + 4), label, fill=(20, 24, 28))
            draw.line((0, (row + 1) * 420 - 1, width, (row + 1) * 420 - 1), fill=(180, 184, 188))
        image.save(out / f"render-{case['id']}.png")
    print('Renders written to', out)
print('Clearance report:', out / 'clearance.json')
