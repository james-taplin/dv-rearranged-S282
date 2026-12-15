"""3.2.3 articulated curve lab: clearance review and renders (local evidence).

Setup and crossing tests copied from articulated-pipework-tests/lab.py. Reads
lab.json from CurveLabProgram (rail-fitted poses on R35-R50 straight-to-arc
track; meshes exported once with a transform per pose).

Original notes:

Reads lab.json from LabProgram (production presentation, recorded
sockets/pins, SYNTHETIC yaw). Obstacles: native LMS body that stays on the
boiler, reservoirs, compressor plumbing and lubricator; per-engine native
ironwork (guide yoke, lifting-arm bracket, springs) mapped by each engine's
scale and recorded chest; the production casings exported per pose.
Non-coplanar triangle crossings are findings for review, not proof of
separation; renders are flat-shaded geometry, not Unity materials.
"""
import os, sys, json, re
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'evidence/cylinder-casing-tests'))
from extract_native import obj

out = Path(sys.argv[1]) if len(sys.argv) > 1 else None
render = '--no-render' not in sys.argv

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

# James, 15 Dec 2026: articulated layouts hang the compressor under the smokebox on the centreline,
# turned a quarter turn and compressed to y1.10..1.675 (AirLineJoiner.FitArticulatedPump), with
# both delivery runs cut at z9.12 and re-led (AirLineRoute.MovePumpDelivery) and the steam inlet
# re-run (AirLineRoute.MovePumpInlet). Car space here equals the lab frame (stock pump at +x).
# Lab approximations: welded-position islands, triangles crossing the cut are dropped rather
# than split, and tubes are straight-segment polylines without the production bend rounding.
PUMP_DRUM_X, PUMP_DRUM_Z, PUMP_CENTRE_Z, PUMP_TOP, PUMP_BOTTOM, PUMP_FOOT_X = .569, 10.175, 10.25, 1.675, 1.10, .30
DELIVERY_CUT, RUN_Y, LOW_RUN_X, UPPER_RUN_X, RISE_X = 9.12, 1.745, .41, .458, .30
INLET_RUN_Y, INLET_RUN_Z, INLET_DROP_X = 1.80, 10.42, .26
def rotation_to(d):
    d = d / np.linalg.norm(d); z = np.array([0., 0, 1]); v = np.cross(z, d); c = z @ d
    if np.linalg.norm(v) < 1e-9: return np.eye(3)
    k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k / (1 + c)
def tube(points, radius, sides=10):
    out = []
    for a, b in zip(points[:-1], points[1:]):
        a, b = np.asarray(a, float), np.asarray(b, float)
        R = rotation_to(b - a)
        ring = [R @ np.array([np.cos(k), np.sin(k), 0.]) * radius for k in np.linspace(0, 2 * np.pi, sides, endpoint=False)]
        for k in range(sides):
            p0, p1 = ring[k], ring[(k + 1) % sides]
            out += [[a + p0, b + p0, b + p1], [a + p0, b + p1, a + p1]]
    return np.asarray(out, float)
def soup_islands(t):
    keys = np.round(t.reshape(-1, 3), 4); _, inv = np.unique(keys, axis=0, return_inverse=True); inv = inv.reshape(-1, 3)
    parent = list(range(inv.max() + 1))
    def fd(a):
        while parent[a] != a: parent[a] = parent[parent[a]]; a = parent[a]
        return a
    for a, b, c in inv: parent[fd(b)] = fd(a); parent[fd(c)] = fd(a)
    return np.array([fd(a) for a in inv[:, 0]])
_pump_kept = None
def pump_place(p):
    p = np.asarray(p, float); top, bottom = _pump_span
    q = np.empty_like(p)
    q[..., 0] = -(p[..., 2] - PUMP_DRUM_Z); q[..., 2] = PUMP_CENTRE_Z + (p[..., 0] - PUMP_DRUM_X)
    q[..., 1] = PUMP_TOP - (top - p[..., 1]) * (PUMP_TOP - PUMP_BOTTOM) / (top - bottom)
    return q
def forward_pump(t):
    global _pump_span
    isl = soup_islands(t)
    feet = np.isin(isl, np.unique(isl[(t[:, :, 0] < PUMP_FOOT_X).any(1)]))
    kept = t[~feet]; _pump_span = (kept[:, :, 1].max(), kept[:, :, 1].min())
    return pump_place(kept)
def forward_delivery(t):
    kept = t[t[:, :, 2].max(1) <= DELIVERY_CUT]
    pts = []
    for tr in t:
        for a, b in ((0, 1), (1, 2), (2, 0)):
            za, zb = tr[a, 2], tr[b, 2]
            if (za - DELIVERY_CUT) * (zb - DELIVERY_CUT) < 0: pts.append(tr[a] + (tr[b] - tr[a]) * (DELIVERY_CUT - za) / (zb - za))
    pts = np.array(pts)
    def run(upper):
        r = pts[(pts[:, 1] >= 1.35) == upper]; lo, hi = r.min(0), r.max(0)
        return (lo + hi) / 2, float(np.clip(max(hi[0] - lo[0], hi[1] - lo[1]) / 2, .012, .024))
    (low, lr), (up, ur) = run(False), run(True)
    lp, upp = pump_place([.581, 1.176, 10.001]), pump_place([.656, 1.602, 10.003])
    x = np.array([1., 0, 0]); z = np.array([0., 0, 1])
    a = [low - z * .012, [low[0], low[1], 9.22], [LOW_RUN_X, RUN_Y, 9.22], [LOW_RUN_X, RUN_Y, lp[2]], [RISE_X, RUN_Y, lp[2]], [RISE_X, lp[1], lp[2]], lp - x * .012]
    b = [up - z * .012, [up[0], up[1], 9.16], [UPPER_RUN_X, RUN_Y, 9.16], [UPPER_RUN_X, RUN_Y, upp[2]], [RISE_X, RUN_Y, upp[2]], [RISE_X, upp[1], upp[2]], upp - x * .012]
    return np.concatenate([kept, tube(a, lr * 1.03), tube(b, ur * 1.03)])
def forward_inlet(t):
    # The LMS copy has no ring at the production cut (y2.06): its vertical feed runs
    # unbroken from y1.99 to a ring at y2.166, so the lab cuts there.
    feed = (t[:, :, 2].min(1) > 9.69) & (t[:, :, 1].min(1) < 2.10)
    v = t[feed].reshape(-1, 3)
    low = v[v[:, 1] < 1.80]
    x = low[:, 0].min(); ring = low[low[:, 0] < x + .001]
    port = pump_place((ring.min(0) + ring.max(0)) / 2)
    cut = t.reshape(-1, 3); cut = cut[(np.abs(cut[:, 1] - 2.166) < .004) & (cut[:, 2] > 9.95)]  # the feed above the pump, not the 9.73 ring
    start = np.array([cut[:, 0].mean(), cut[:, 1].mean(), cut[:, 2].mean()])
    radius = 1.03 * np.median(np.hypot(cut[:, 0] - start[0], cut[:, 2] - start[2]))
    line = [start, [start[0], INLET_RUN_Y, start[2]], [start[0], INLET_RUN_Y, INLET_RUN_Z], [INLET_DROP_X, INLET_RUN_Y, INLET_RUN_Z],
            [INLET_DROP_X, port[1], INLET_RUN_Z], [port[0], port[1], INLET_RUN_Z], port - [0, 0, .012]]
    return np.concatenate([t[~feed], tube(line, radius)])
native_pump = {k: named_fixed[k] for k in ['AirPump', 'AirPumpOutputPipe', 'AirPumpInputPipe']}
named_fixed['AirPump'] = forward_pump(named_fixed['AirPump'])
named_fixed['AirPumpOutputPipe'] = forward_delivery(named_fixed['AirPumpOutputPipe'])
named_fixed['AirPumpInputPipe'] = forward_inlet(named_fixed['AirPumpInputPipe'])
NATIVE_PUMP_IDS = set()  # WheelArrangement.UsesArticulatedGirder: every captured layout (Fat Fellow is not captured)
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
# The bar frames themselves (s282a_frame_left/right: one island each, |x| .17..45, z2.5..8.7). In game
# they are the rails split between the engines; count them whole as frames, not boiler/body.
for r in np.unique(island):
    m = island == r; t = tri[m].reshape(-1, 3); lo, hi = t.min(0), t.max(0)
    if hi[2] - lo[2] > 5 and min(abs(lo[0]), abs(hi[0])) > .15 and max(abs(lo[0]), abs(hi[0])) < .47 and lo[0] * hi[0] > 0 and hi[1] < 2: frames |= m & ~excluded & ~box
fixed_forward = [('boiler/body', tri[~excluded & ~box & ~frames]), ('native main frames', tri[frames])] + list(named_fixed.items())
box_tri = tri[box]

# ---- manual body mode: the stretched body (BodyLengthPresentation / BodyLengthMesh.Resize) -----
# CurveLabProgram exports each case's production BoilerStretch maps and BodyPhysicsProfile.Delta.
# The running gear keeps its place; the body stretches backwards from the fixed smokebox. Per part:
# the spans stretch through the maps, the cab group takes RearShift, the domes, bell and whistle
# their own shifts, and every other split fitting (pump, tanks, lubricator, stack, pilot, steps)
# stays. The split body (the LMS remainder) is ruled per island as Resize does. Vertices are
# mapped without Resize's plane subdivision, so a triangle across a strip edge is stretched linearly.
part_of = np.full(len(f), 'body', dtype=object)
for name, sel in reversed(list(parts.items())):   # first LMS part wins where boxes overlap
    part_of[sel] = name.replace('get', '').replace('Mesh', '')
STRETCH_SPANS = {'RunningBoards', 'FrameL', 'FrameR', 'FrameBoxFront', 'SubframeL', 'SubframeR', 'HandrailL', 'HandrailR', 'BellAirLine'}
CAB_GROUP = {'Cab', 'Dynamo', 'DynamoBracket'}
SAND_CENTRE, BELL_CENTRE, WHISTLE_CENTRE = 7.1785125, 5.39, 4.49
body_tris = np.flatnonzero(part_of == 'body')
bparent = {}
def bfind(a):
    while bparent[a] != a: bparent[a] = bparent[bparent[a]]; a = bparent[a]
    return a
for k in map(tuple, np.round(tri[body_tris].reshape(-1, 3) * 1e4).astype(int)): bparent.setdefault(k, k)
for t in np.round(tri[body_tris] * 1e4).astype(int):
    a, b, c = (bfind(tuple(p)) for p in t)
    if a != b: bparent[a] = b
    b = bfind(b); c = bfind(c)
    if b != c: bparent[b] = c
body_island = np.array([hash(bfind(tuple(p))) for p in np.round(tri[body_tris, 0] * 1e4).astype(int)])
body_bounds = {}
for r in np.unique(body_island):
    p = tri[body_tris[body_island == r]].reshape(-1, 3); body_bounds[r] = (p.min(0), p.max(0))

def map_z(case, z):
    """BodyLengthLayout.MapZ (no pilot stretch or body advance off the Fat Fellow)."""
    z = np.asarray(z, float).copy()
    for m in case.get('stretchMaps', []):
        rear, front, dz = m['rear'], m['front'], m['delta']
        z = np.where(z <= rear, z, np.where(z >= front, z + dz, rear + (z - rear) * (front - rear + dz) / (front - rear)))
    return z - case.get('bodyDelta', 0.)

def island_rule(case, lo, hi):
    """BodyLengthMesh.Resize on one split-body island: None to drop it, ('shift', dz), ('scale', s, dz) or 'stretch'."""
    d = case['bodyDelta']; c = (lo + hi) / 2; size = hi - lo
    mz = lambda z: float(map_z(case, z))
    inner, outer = min(abs(lo[0]), abs(hi[0])), max(abs(lo[0]), abs(hi[0])); one_side = lo[0] * hi[0] > 0
    if case['id'] in GIRDER_IDS:
        web = inner > .167 and inner < .170 and outer > .449 and outer < .451 and .508 < lo[1] < .512 and 1.926 < hi[1] < 1.930 and size[2] > 6.23
        seat = .353 < inner < .356 and .378 < outer < .382 and .532 < lo[1] < .536 and .600 < hi[1] < .604
        rail = one_side and .64 < lo[1] < .66 and .90 < hi[1] < .93 and 3.20 < lo[2] < 3.23 and 11.35 < hi[2] < 11.38 and .20 < size[0] < .22
        if one_side and lo[2] >= 2.47 and hi[2] <= 8.74 and (web or seat) or rail: return None   # IsInboardDriverSuspension, IsBakedFrameRail
    rear_underframe = (hi[2] < 2.40 and hi[1] < 1.71 and lo[1] < 1.40 and one_side and outer < .85 and inner > .18 and size[2] < 2.5) or \
        (hi[2] < 2.40 and lo[2] > .5 and lo[1] > 1.20 and hi[1] < 1.60 and lo[0] < -.5 and hi[0] > .5 and max(-lo[0], hi[0]) < .85)
    if rear_underframe: return ('shift', mz(c[2]) - c[2])
    fixed_chassis = (hi[1] < 1.71 and lo[1] < 1.40 and lo[2] > 2.40) or \
        (hi[1] < 1.71 and lo[1] < 1.40 and one_side and outer < .85 and inner > .18 and size[2] < 2.5) or \
        (one_side and lo[1] < .60 and hi[1] < 1.95 and lo[2] > 2.40 and hi[2] < 8.80 and size[2] > 6)
    sand = mz(SAND_CENTRE) - SAND_CENTRE
    bell = mz(BELL_CENTRE) - BELL_CENTRE if d > 0 else -d + (-.3 if d < -1.5 else 0)
    if fixed_chassis: return ('shift', 0.)
    if lo[2] > 6.3 and hi[2] < 8.1 and lo[1] > 3: return ('shift', sand)
    if lo[2] > 5.2 and hi[2] < 5.56 and lo[1] > 3.4: return ('shift', bell)
    if lo[2] > 6.45 and hi[2] < 7.9 and lo[1] > 1.5 and hi[1] < 3.07: return ('shift', sand)
    if lo[2] > 6.9 and hi[2] < 9 and lo[1] > 1.6 and hi[1] < 2.21: return ('shift', 0.)
    if size[2] < .25: return ('shift', mz(c[2]) - c[2])
    if d > 0 and .78 < lo[2] < .83 and 3.45 < hi[2] < 3.49 and lo[1] > 3.38 and hi[1] < 4 and lo[0] > .18 and hi[0] < .79:
        rs, fs = mz(lo[2]) - lo[2], mz(hi[2]) - hi[2]; s = 1 + (fs - rs) / size[2]   # IsCabWhistleCord
        return ('scale', s, rs + lo[2] * (1 - s))
    return 'stretch'

_bodies = {}
def case_body(case):
    """(triangles, kept mask, rule counts) of the whole LMS body for this case's body recipe."""
    if case['id'] in _bodies: return _bodies[case['id']]
    d = case.get('bodyDelta', 0.)
    if not d:
        _bodies[case['id']] = (tri, np.ones(len(f), bool), {}); return _bodies[case['id']]
    t = tri.copy(); keep = np.ones(len(f), bool); counts = {}
    mz = lambda z: float(map_z(case, z))
    shifts = {'Cab': -d, 'Dynamo': -d, 'DynamoBracket': -d, 'SandDome': mz(SAND_CENTRE) - SAND_CENTRE,
              'Bell': mz(BELL_CENTRE) - BELL_CENTRE if d > 0 else -d + (-.3 if d < -1.5 else 0),
              'Whistle': mz(WHISTLE_CENTRE) - WHISTLE_CENTRE if d > 0 else -d}
    for name, dz in shifts.items(): t[part_of == name, :, 2] += dz
    span = np.isin(part_of, list(STRETCH_SPANS))
    t[span, :, 2] = map_z(case, tri[span, :, 2])
    for r, (lo, hi) in body_bounds.items():
        rows = body_tris[body_island == r]; rule = island_rule(case, lo, hi)
        key = 'dropped' if rule is None else rule if isinstance(rule, str) else rule[0]
        counts[key] = counts.get(key, 0) + len(rows)
        if rule is None: keep[rows] = False
        elif rule == 'stretch': t[rows, :, 2] = map_z(case, tri[rows, :, 2])
        elif rule[0] == 'shift': t[rows, :, 2] += rule[1]
        else: t[rows, :, 2] = tri[rows, :, 2] * rule[1] + rule[2]
    _bodies[case['id']] = (t, keep, counts); return _bodies[case['id']]

def case_fixed_body(case):
    """The fixed obstacle list and frame box of this case's (stretched) body."""
    t, keep, _ = case_body(case)
    out = [('boiler/body', t[keep & ~excluded & ~box & ~frames]), ('native main frames', t[keep & frames])]
    for name, part in named_fixed.items():
        if name in STRETCH_SPANS: part = t[parts['get' + name + 'Mesh'] & keep]   # boards and bell air line stretch
        out.append((name, part))
    return out, t[keep & box]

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
    o = dict(case.get('frameOpening') or {})
    if case['id'] in GIRDER_IDS and o.get('open'):
        # 4d28280a: keep the box behind the rearmost locomotive pin, no support plates.
        o['cutZ'] = min(o['cutZ'], min(girder_pins(case)) - .34); o['plates'] = []
    body, box_now = case_fixed_body(case)
    body = body + [('reservoirs', reservoirs)]
    fixed = body if case['id'] not in NATIVE_PUMP_IDS and '--native-pump' not in sys.argv else [(n, native_pump.get(n, t)) for n, t in body]
    fixed = fixed + slab_tris(case)
    if not o.get('open'): return fixed + [('native frame box', box_now)]
    kept = box_now[box_now[:, :, 2].max(1) <= o['cutZ'] + .005]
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
reservoirs = raised_tank(tanks)   # not a body span: stays with the smokebox end
fixed_forward.append(('reservoirs', reservoirs))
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


# ---- curve lab ---------------------------------------------------------------
GAUGE = 1.435

def tris(vertices, triangles, m=None):
    v = np.asarray(vertices, float)
    if m is not None:
        r, t = matrix(m); v = v @ r + t
    return v[np.asarray(triangles, int).reshape(-1, 3)]

def track_point(t, radius, sign, entry):
    curved = t > 0 if entry else t < 0
    if not curved: return np.array([0., t])
    a = t / radius
    return np.array([-sign * radius * (1 - np.cos(a)), radius * np.sin(a)])

def rail_lines(pose):
    """Track centreline and both rails in the body frame (x, z), as CurveLabProgram."""
    if pose['radius'] == 0:
        z = np.linspace(-9, 14, 40); return [np.stack([np.full_like(z, o), z], 1) for o in (0, -GAUGE / 2, GAUGE / 2)]
    R, sg, entry, c = pose['radius'], pose['sign'], pose['where'] != 'exit', pose['c']
    a, b = track_point(c + 2.4, R, sg, entry), track_point(c - 2.4, R, sg, entry)
    f = (a - b) / np.linalg.norm(a - b); x = np.array([f[1], -f[0]]); o = (a + b) / 2 - f * 5.6
    lines = []
    for off in (0, -GAUGE / 2, GAUGE / 2):
        pts = []
        for z in np.linspace(-9, 14, 60):
            p = track_point(c + z - 5.6, R, sg, entry)
            d = track_point(c + z - 5.6 + .01, R, sg, entry) - track_point(c + z - 5.6 - .01, R, sg, entry)
            n = np.array([d[1], -d[0]]) / np.linalg.norm(d)
            q = p + n * off; rel = q - o
            pts.append([rel @ x, rel @ f])
        lines.append(np.asarray(pts))
    return lines

def owner_of_curve(name):
    return owner_of(name)

# ---- 4d28280a girder hardware (ArticulatedFrameClipper.FitJoints, ThreeCylinderBodyCut.SlabQuads)
GIRDER_IDS = {31, 32, 37, 38, 40, 41, 42, 43, 45, 46, 47, 50, 52, 55}   # UsesArticulatedGirder (all captured layouts)
LOW_PIN_IDS = {31, 32}
SLAB_BOTTOM, SLAB_TOP, SLAB_REAR_BOTTOM, SLAB_REAR_TOP, SLAB_FRONT, SLAB_SLOPE, SLAB_HALF = 1.70, 1.92, 2.50, 2.62, 9.05, .28, .519

def box_tris(x, y, z, w, h, d):
    lo, hi = np.array([x - w / 2, y - h / 2, z - d / 2]), np.array([x + w / 2, y + h / 2, z + d / 2])
    c = np.array([[lo[0] if i & 1 == 0 else hi[0], lo[1] if i & 2 == 0 else hi[1], lo[2] if i & 4 == 0 else hi[2]] for i in range(8)])
    quads = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return np.array([[c[a], c[b], c[e]] for a, b, e, f in quads] + [[c[a], c[e], c[f]] for a, b, e, f in quads])

def boss_tris(y, z, radius, height, sides=16):
    out = []
    ring = [np.array([np.cos(a) * radius, 0, np.sin(a) * radius]) for a in np.linspace(0, 2 * np.pi, sides, endpoint=False)]
    lo, hi = np.array([0, y - height / 2, z]), np.array([0, y + height / 2, z])
    for k in range(sides):
        a, b = ring[k], ring[(k + 1) % sides]
        out += [[lo + a, hi + a, hi + b], [lo + a, hi + b, lo + b], [hi, hi + a, hi + b], [lo, lo + b, lo + a]]
    return np.array(out)

def front_bearing_z(case):
    """WheelRearranger.FrontBearingZ: between the middle front drivers, or 390 mm ahead of a single driver."""
    last = len(case['railNodes']) - 2
    pins = [z for z in [case['pinZ'], case['middlePinZ']] if z is not None]
    axles = sorted(z for z, e in zip(case['samples'], case['engineOf']) if e == last and all(abs(z - p) > 1e-3 for p in pins))
    gap = len(axles) // 2
    return axles[0] + .39 if gap == 0 else (axles[gap - 1] + axles[gap]) / 2

def girder_pins(case):
    return sorted([z for z in [case['pinZ'], case['middlePinZ']] if z is not None], reverse=True)   # front to rear

def girder_hardware(case):
    """Per engine role: (label, triangles) in the straight car frame. Pieces run front to rear;
    each piece carries the tongue of the pin behind it and the fork of the pin ahead."""
    if case['id'] not in GIRDER_IDS: return {}
    pins = girder_pins(case); low = case['id'] in LOW_PIN_IDS
    roles = ['front', 'middle', 'rear'] if case['triplex'] else ['front', 'rear']
    out = {r: [] for r in roles}
    def hinge(z, fork, k):
        sign = -1 if fork else 1; y = .475 if low else .78; seat = z + sign * .145
        parts = [box_tris(0, y, seat, 1.035, .218, .08)]
        parts += [box_tris(side, .644 if low else .782, seat, .217, .56 if low else .278, .084) for side in (-.506, .506)]
        def lug(level): return [box_tris(0, level, z + sign * .071, .184, .062, .144), boss_tris(level, z, .092, .060)]
        if fork: parts += lug(y - .074) + lug(y + .074)
        else: parts += lug(y) + [boss_tris(y, z, .052, .235)] + [boss_tris(y + dy, z, .079, .036) for dy in (-.128, .128)]
        return (f"girder {'fork' if fork else 'tongue'} pin{k + 1}", np.concatenate(parts))
    for piece, role in enumerate(roles):
        if piece > 0: out[role].append(hinge(pins[piece - 1], True, piece - 1))
        if piece < len(pins): out[role].append(hinge(pins[piece], False, piece))
    bz = front_bearing_z(case)
    parts = [box_tris(0, .94, bz, .99, .14, .23)]
    for x in (-.32, .32):
        parts += [box_tris(x, 1.305, bz, .12, .61, .16), box_tris(x, 1.04, bz, .15, .08, .19), box_tris(x, 1.57, bz, .14, .07, .18)]
    out['front'].append(('girder bearing post', np.concatenate(parts)))
    out['front'].append(('girder bearing shoes', np.concatenate([box_tris(x, 1.63, bz, .14, .06, .19) for x in (-.32, .32)])))
    return out

def slab_tris(case):
    """Boiler slab on every articulated, and the girder wear plate (its underside at y1.66)."""
    # ApplySteamConnections passes the slab stations through the body map.
    w = SLAB_HALF; rear, rt, front = (float(map_z(case, z)) for z in (SLAB_REAR_BOTTOM, SLAB_REAR_TOP, SLAB_FRONT)); toe = front - SLAB_SLOPE
    P = lambda x, y, z: np.array([x, y, z], float)
    quads = [[P(sd * w, SLAB_BOTTOM, rear), P(sd * w, SLAB_TOP, rt), P(sd * w, SLAB_TOP, front), P(sd * w, SLAB_BOTTOM, toe)] for sd in (-1, 1)]
    quads += [[P(-w, SLAB_BOTTOM, rear), P(w, SLAB_BOTTOM, rear), P(w, SLAB_BOTTOM, toe), P(-w, SLAB_BOTTOM, toe)],
              [P(-w, SLAB_TOP, rt), P(w, SLAB_TOP, rt), P(w, SLAB_TOP, front), P(-w, SLAB_TOP, front)],
              [P(-w, SLAB_BOTTOM, rear), P(w, SLAB_BOTTOM, rear), P(w, SLAB_TOP, rt), P(-w, SLAB_TOP, rt)],
              [P(-w, SLAB_BOTTOM, toe), P(w, SLAB_BOTTOM, toe), P(w, SLAB_TOP, front), P(-w, SLAB_TOP, front)]]
    q = lambda qs: np.array([[a, b, c] for a, b, c, d in qs] + [[a, c, d] for a, b, c, d in qs])
    out = [('boiler slab', q(quads))]
    if case['id'] in GIRDER_IDS:
        bz = front_bearing_z(case); a, b = bz - .36, bz + .36
        out.append(('wear plate', box_tris(0, (1.66 + SLAB_BOTTOM) / 2, bz, 1.02, SLAB_BOTTOM - 1.66, .72)))
        out.append(('girder tines', girder_tines()))
    return out

def tine_profile(lip):
    """BodyLengthMesh.BuildTrucklessGirder Sweep: (z, y) of the front profile, sole to crown."""
    pts = [(11.195, 1.045), (11.195, 1.062), (11.169, 1.083), (11.095 + lip, 1.114), (11.066 + lip, 1.132)]
    for i in range(1, 17):
        a = i * np.pi / 32
        pts.append((11.066 + lip - .364 * np.sin(a), 1.566 - .434 * np.cos(a)))
    return pts + [(10.62 + lip, 1.660), (10.552, 1.719), (10.540, 1.815)]

def sweep_tris(left, right, lip, rear=10.52):
    """Solid between the rear face (z=rear) and the profile, extruded from x=left to x=right."""
    prof = [(rear, 1.045)] + tine_profile(lip) + [(rear, 1.815)]
    P = lambda x, zy: np.array([x, zy[1], zy[0]], float)
    out = []
    for k in range(len(prof)):
        p, q = prof[k], prof[(k + 1) % len(prof)]
        out += [[P(left, p), P(right, p), P(right, q)], [P(left, p), P(right, q), P(left, q)]]
    hub = (rear, 1.43)
    for x in (left, right):
        out += [[P(x, hub), P(x, prof[k]), P(x, prof[k + 1])] for k in range(len(prof) - 1)]
    return np.array(out)

def girder_tines():
    """Two tines (web and two proud cheeks each), the crosshead under the smokebox and the rear gussets."""
    parts = []
    for s in (-1, 1):
        lo, cheek, web, hi = TINE_INNER, TINE_INNER + TINE_CHEEK, TINE_OUTER - TINE_CHEEK, TINE_OUTER
        for a, b, lip in ((cheek, web, 0.), (lo, cheek, .035), (web, hi, .035)):
            parts.append(sweep_tris(min(s * a, s * b), max(s * a, s * b), lip))
        parts.append(box_tris(s * (cheek + web) / 2, 1.68, 10.4875, web - cheek - .02, .36, .065))   # gusset (as its box)
    parts.append(box_tris(0, 1.81, 10.53, 2 * TINE_OUTER, .10, .06))   # crosshead
    return np.concatenate(parts)

# ---- James, 15 Dec 2026: the swinging pilot's steps, rails and nose bearing ---------------------
# Mirrors WheelRearranger.ArticulatedPilot. The front steps split at a tread: the bottom tread and
# stringer feet ride the engine, the upper treads hang from the fixed running board. The front rail
# splits into pilot posts (with the crossbar) on the engine and a smokebox rail on the boiler, its
# rear hook mirrored at the front (not on 40/41/52, which lose the front rails). Girder layouts add a
# second, smaller copy of the 4d28280a bearing: a fixed plate under the smokebox support and two
# shoes on the pilot centre box. The girder nose itself is not modelled: its sole is a box here.
STEP_LOWER_TOP, STEP_UPPER_BOTTOM, STEP_SPLIT_Y = 1.265, 1.265, 1.10   # 15 Dec: the whole step hangs from the board, stringers end under the lowest tread
POST_TOP, SMOKEBOX_HOOK_Z = 2.13, 10.455
NOSE_SHOE_X, NOSE_SHOE_Z, NOSE_SHOE_W, NOSE_SHOE_D, NOSE_SHOE_BOTTOM, NOSE_SHOE_TOP = .12, 10.60, .14, .16, 1.026, 1.041
NOSE_PLATE_X, NOSE_PLATE_REAR, NOSE_PLATE_FRONT, NOSE_PLATE_BOTTOM, NOSE_PLATE_TOP = .42, 10.33, 10.77, 1.045, 1.065
TINE_INNER, TINE_OUTER, TINE_CHEEK = .20, .345, .03
TRUCKLESS_IDS, STEP_SHIFT = {40, 41, 52}, .484
_door_v, _door_f = obj(Path(r'B:\SteamLibrary\steamapps\common\Derail Valley\Mods\RearrangedS282\assets') / 's282_locomotive_smokebox_door.obj')
_door = np.asarray(_door_v, float); _door[:, 0] *= -1; _door[:, 2] += 4.88
door_tris = _door[np.asarray(_door_f, int)]

def split_steps(t):
    """(lower, upper) of the LMS step soup: stringers shortened along their own axis, treads by height."""
    isl = soup_islands(t); low, up = [], []
    for r in np.unique(isl):
        s = t[isl == r]; p = s.reshape(-1, 3); y0, y1 = p[:, 1].min(), p[:, 1].max()
        if y1 - y0 < .5:
            (low if (y0 + y1) / 2 < STEP_SPLIT_Y else up).append(s); continue
        # Slice: every vertex beyond the cut slides along the stringer onto it.
        mid = (y0 + y1) / 2
        d = p[p[:, 1] > mid].mean(0) - p[p[:, 1] <= mid].mean(0)
        slide = lambda q, y: q + d * ((y - q[..., 1]) / d[1])[..., None]
        a = s.copy(); m = a[..., 1] > STEP_LOWER_TOP; a[m] = slide(a[m], STEP_LOWER_TOP); low.append(a)
        b = s.copy(); m = b[..., 1] < STEP_UPPER_BOTTOM; b[m] = slide(b[m], STEP_UPPER_BOTTOM); up.append(b)
    return np.concatenate(low), np.concatenate(up)

def split_front_rail(t):
    """(pilot posts with crossbar and beam fittings, smokebox rails) of the LMS front rail soup."""
    isl = soup_islands(t); posts, rails = [], []
    for r in np.unique(isl):
        s = t[isl == r]; p = s.reshape(-1, 3)
        if p[:, 1].max() - p[:, 1].min() < 1:
            # Keep the crossbar; the small beam fittings stay hidden as before.
            if p[:, 1].min() > 2.04 and p[:, 1].max() < 2.11: posts.append(s)
            continue
        up = s[((s[:, :, 2] > 10.93) & (s[:, :, 1] < 2.40)).all(1)].copy()
        up[..., 1] = np.where(up[..., 1] > 2.0, POST_TOP, up[..., 1]); posts.append(up)
        run = s[((s[:, :, 1] > 2.55) & (s[:, :, 2] < 10.78)).all(1)].copy()
        zc = (p[:, 2].min() + SMOKEBOX_HOOK_Z) / 2
        run[..., 2] = np.where(run[..., 2] > 10.5, zc, run[..., 2])
        mirror = run[:, ::-1].copy(); mirror[..., 2] = 2 * zc - mirror[..., 2]
        rails += [run, mirror]
    return np.concatenate(posts), np.concatenate(rails)

_lower_steps, _upper_steps = split_steps(np.concatenate([tri[parts['getStepsLMesh']], tri[parts['getStepsRMesh']]]))
_posts, _smokebox_rails = split_front_rail(tri[parts['getFrontHandrailMesh']])
_pilot_deck = tri[parts['getPilotMesh']]
_pilot_box = tri[parts['getFrameBoxFrontMesh']].copy()
_pilot_box[..., 1] = np.where(_pilot_box[..., 1] > 1, 1 + (_pilot_box[..., 1] - 1) * .25, _pilot_box[..., 1])   # PilotBox
_native_support = tri[parts['getFrontBoilerSupportMesh']]

def pilot_parts(case):
    """(engine parts, fixed parts) as (label, triangles) in the straight car frame."""
    shift = np.array([0, 0, STEP_SHIFT if case['id'] in TRUCKLESS_IDS else 0.])
    girder = case['id'] in GIRDER_IDS
    engine = [('pilot deck', _pilot_deck), ('pilot centre box', _pilot_box)]
    fixed = [('upper front steps', _upper_steps + shift), ('smokebox door', door_tris)]
    if case['id'] not in TRUCKLESS_IDS: engine.append(('pilot rail posts', _posts)); fixed.append(('smokebox rails', _smokebox_rails))
    if girder:
        engine.append(('nose shoes', np.concatenate([box_tris(x, (NOSE_SHOE_BOTTOM + NOSE_SHOE_TOP) / 2, NOSE_SHOE_Z, NOSE_SHOE_W, NOSE_SHOE_TOP - NOSE_SHOE_BOTTOM, NOSE_SHOE_D) for x in (-NOSE_SHOE_X, NOSE_SHOE_X)])))
        fixed.append(('nose wear plate', box_tris(0, (NOSE_PLATE_BOTTOM + NOSE_PLATE_TOP) / 2, (NOSE_PLATE_REAR + NOSE_PLATE_FRONT) / 2, 2 * NOSE_PLATE_X, NOSE_PLATE_TOP - NOSE_PLATE_BOTTOM, NOSE_PLATE_FRONT - NOSE_PLATE_REAR)))
        # Two tines (BodyLengthMesh.TineInner/TineOuter), each sole and lower radius.
        fixed.append(('girder tine soles (approx.)', np.concatenate([box_tris(s * (TINE_INNER + TINE_OUTER) / 2, 1.0885, 10.8575, TINE_OUTER - TINE_INNER, .087, .675) for s in (-1, 1)])))
    else: fixed.append(('native front boiler support', _native_support))
    return engine, fixed

def sample(t, step=.015):
    """Points over each triangle at about step spacing (vertices included)."""
    t = np.asarray(t, float).reshape(-1, 3, 3)
    if not len(t): return np.empty((0, 3))
    n = np.clip(np.ceil(np.linalg.norm(t - np.roll(t, 1, axis=1), axis=2).max(1) / step).astype(int), 1, 40)
    out = []
    for k in np.unique(n):
        g = [(i / k, j / k) for i in range(k + 1) for j in range(k + 1 - i)]
        u = np.array(g); s = t[n == k]
        out.append((s[:, None, 0] * (1 - u[:, 0] - u[:, 1])[None, :, None] + s[:, None, 1] * u[None, :, 0, None] + s[:, None, 2] * u[None, :, 1, None]).reshape(-1, 3))
    return np.concatenate(out)

def _near(t, other, reach):
    lo, hi = other.reshape(-1, 3).min(0) - reach, other.reshape(-1, 3).max(0) + reach
    return t[((t.max(1) >= lo) & (t.min(1) <= hi)).all(1)]

def _min_dist(p, q):
    best = np.full(len(p), np.inf)
    for k in range(0, len(q), 1500):
        best = np.minimum(best, ((p[:, None] - q[None, k:k + 1500]) ** 2).sum(2).min(1))
    return np.sqrt(best)

def _close_triangles(t, pts, keep):
    """Triangles that may come within keep of pts: corner or centroid distance less the longest edge."""
    probe = np.concatenate([t, t.mean(1, keepdims=True)], 1).reshape(-1, 3)
    d = _min_dist(probe, pts).reshape(len(t), 4).min(1)
    edge = np.linalg.norm(t - np.roll(t, 1, axis=1), axis=2).max(1)
    return t[d - edge <= keep]

def least_gap(a, b, reach=.25):
    """Least distance (m) between sampled surfaces (about 1 cm), or None when further apart than reach.
    Coarse 4 cm samples pick the triangles near the closest approach, which are then sampled finely."""
    b = _near(b, a, reach)
    if not len(b): return None
    a = _near(a, b, reach)
    if not len(a) or not len(b): return None
    ca, cb = sample(a, .04), sample(b, .04)
    coarse = float(_min_dist(ca, cb).min())
    if coarse > reach + .06: return None
    keep = coarse + .06
    fa, fb = sample(_close_triangles(a, cb, keep), .015), sample(_close_triangles(b, ca, keep), .015)
    if not len(fa) or not len(fb): return coarse if coarse <= reach else None
    best = float(_min_dist(fa, fb).min())
    return best if best <= reach else None

def pilot_report(case, pose, engine_obstacles):
    """Per pair: least gap (m) and crossings, the new pilot parts against each other and their surroundings."""
    rest, cur = matrix(case['poses'][0]['engines']['front']), matrix(pose['engines']['front'])
    engine, fixed = pilot_parts(case)
    engine = [(n, apply(t.reshape(-1, 3), rest, cur).reshape(-1, 3, 3)) for n, t in engine]
    pipes, casings, iron = posed_scene(case, pose, engine_obstacles)
    others = []
    for l, o in case_fixed(case):
        if l == 'native main frames': continue   # engine parts in game (split rails)
        if l == 'boiler/body':
            # The native support island is in the body; the girder nose replaces it, and the
            # pilot report lists it separately on the other layouts.
            o = o[~((np.abs(o[:, :, 0]) < .89) & (o[:, :, 1] > 1.02) & (o[:, :, 1] < 1.93) & (o[:, :, 2] > 10.47) & (o[:, :, 2] < 10.56)).all(1)]
            # The gear chest's base plate (ThreeCylinderFrontSteps.IsToolboxIsland): removed on the
            # girder layouts; on Little Boy it lies inside the deck plate, which covers it as it swings.
            o = o[~((np.abs(o[:, :, 0]) <= .37) & (o[:, :, 1] >= .99) & (o[:, :, 1] <= 1.31) & (o[:, :, 2] >= 10.69) & (o[:, :, 2] <= 11.07)).all(1)]
        others.append((l, o))
    out = {}
    def note(a, b, x, y):
        hit = crossings(x, y); gap = least_gap(x, y)
        if len(hit) or gap is not None: out[f'{a} | {b}'] = dict(gap=0. if len(hit) else gap, crossings=int(len(hit)), at=hit[:6].round(3).tolist())
    for en, e in engine:
        for fn, f in fixed + others: note(en, fn, e, f)
    for fn, f in fixed:
        for c_owner, side, c in casings:
            if c_owner != 'body': note(f'{c_owner} casing {"R" if side > 0 else "L"}', fn, c, f)
        for role, label, m in iron: note(f'{role} {label}', fn, m, f)
        for name, owner, p in pipes:
            if owner not in ('body', 'neck'): note(name, fn, p, f)
    return out

PILOT_REF = np.array([[1.0, 1.3, 10.7], [-1.0, 1.3, 10.7], [.9, 2.1, 11.0], [-.9, 2.1, 11.0], [0, 1.04, 10.6]])
def pilot_poses(case, extra=8):
    """Straight and the poses that move the nose furthest from its straight place (pilot report)."""
    rest = matrix(case['poses'][0]['engines']['front'])
    move = [float(np.linalg.norm(apply(PILOT_REF, rest, matrix(p['engines']['front'])) - PILOT_REF, axis=1).max()) for p in case['poses']]
    return {0} | set(int(i) for i in np.argsort(move)[::-1][:extra])

def nose_shoe_margin(case, pose):
    """Least distance (m) of a posed nose shoe corner inside the nose plate edge."""
    if case['id'] not in GIRDER_IDS: return None
    rest, cur = matrix(case['poses'][0]['engines']['front']), matrix(pose['engines']['front'])
    pads = np.concatenate([box_tris(x, NOSE_SHOE_TOP, NOSE_SHOE_Z, NOSE_SHOE_W, .001, NOSE_SHOE_D) for x in (-NOSE_SHOE_X, NOSE_SHOE_X)]).reshape(-1, 3)
    p = apply(pads, rest, cur)
    return float(min((NOSE_PLATE_X - np.abs(p[:, 0])).min(), (p[:, 2] - NOSE_PLATE_REAR).min(), (NOSE_PLATE_FRONT - p[:, 2]).min()))

def shoe_margin(case, pose):
    """Least distance (m) of a posed shoe pad corner inside the wear plate edge; negative = off the plate."""
    if case['id'] not in GIRDER_IDS: return None
    rest = matrix(case['poses'][0]['engines']['front']); cur = matrix(pose['engines']['front'])
    bz = front_bearing_z(case)
    pads = np.concatenate([box_tris(x, 1.63, bz, .14, .06, .19) for x in (-.32, .32)]).reshape(-1, 3)
    p = apply(pads, rest, cur)
    return float(min((.51 - np.abs(p[:, 0])).min(), (.36 - np.abs(p[:, 2] - bz)).min()))

def case_obstacles(case):
    s = case['scale']; engine_obstacles = {}
    pins = sorted(x for x in [case['pinZ'], case['middlePinZ']] if x is not None)
    for role in ['front', 'middle', 'rear']:
        chest = [p for p in case['placed'] if p['role'] == role]
        if not chest: continue
        z = np.mean([p['top'][2] for p in chest]) if role == 'rear' else np.mean([p['recorded'][2] for p in chest])
        off = z - s * 9.49695
        lo, hi = {'front': (pins[-1], 1e9), 'middle': (pins[0], pins[-1]), 'rear': (-1e9, pins[0])}[role]
        items = []
        for name, t in engine_parts.items():
            if case['franklin'] and 'LiftingArm' in name: continue
            if 'Trailing' in name: continue
            m = t.copy(); m[:, :, 1] *= s; m[:, :, 2] = m[:, :, 2] * s + off
            if m[:, :, 2].max() < lo + .1 or m[:, :, 2].min() > hi - .1: continue
            items.append((name.replace('get', '').replace('Mesh', ''), m))
        engine_obstacles[role] = items
    for role, items in girder_hardware(case).items():
        engine_obstacles.setdefault(role, []).extend(items)
    return engine_obstacles

def posed_scene(case, pose, engine_obstacles):
    rest = {k: matrix(m) for k, m in case['poses'][0]['engines'].items() if m}
    current = {k: matrix(m) for k, m in pose['engines'].items() if m}
    rebuilt = {r['mesh']: r['vertices'] for r in pose.get('rebuilt', [])}
    pipes = []
    for i, m in enumerate(case['meshes']):
        pipes.append((m['name'].replace('[Rearranged steam] ', ''), owner_of_curve(m['name']), tris(rebuilt.get(i, m['vertices']), m['triangles'], pose['meshMatrices'][i])))
    casings = [(c['owner'].lower(), c['side'], tris(c['vertices'], c['triangles'], pose['casingMatrices'][i])) for i, c in enumerate(case['casings'])]
    iron = []
    for role, items in engine_obstacles.items():
        for n, m in items:
            if role in current and role in rest: m = apply(m.reshape(-1, 3), rest[role], current[role]).reshape(-1, 3, 3)
            iron.append((role, n, m))
    return pipes, casings, iron

def route_elements(case, pose):
    """Route centrelines posed with their owner, to name which run/joint/casting a hit is on."""
    rest = {k: matrix(m) for k, m in case['poses'][0]['engines'].items() if m}
    current = {k: matrix(m) for k, m in pose['engines'].items() if m}
    def posed(owner, pts):
        pts = np.asarray(pts, float).reshape(-1, 3); o = owner.lower()
        return apply(pts, rest[o], current[o]) if o in current and o in rest else pts
    els = []
    for r in case['route']['runs']: els.append((r['owner'].lower(), r['name'], posed(r['owner'], r['points'])))
    for j in case['route']['joints'] + case['route']['castings']: els.append((j['owner'].lower(), j['name'], posed(j['owner'], [j['centre']])))
    return els

def seg_distance(p, pts):
    if len(pts) == 1: return np.linalg.norm(p - pts[0], axis=1)
    best = np.full(len(p), np.inf)
    for a, b in zip(pts[:-1], pts[1:]):
        d = b - a; t = np.clip(((p - a) @ d) / max(d @ d, 1e-12), 0, 1)
        best = np.minimum(best, np.linalg.norm(p - (a + t[:, None] * d), axis=1))
    return best

def split_owner_hits(found, case, pose):
    """'<owner> steam castings and runs' is one mesh per engine: attribute hits to route elements."""
    els = None; out = []
    for f in found:
        m = re.match(r'(front|middle|rear|body) steam castings and runs$', f['part'])
        if not m: out.append(f); continue
        if els is None: els = route_elements(case, pose)
        mine = [e for e in els if e[0] == m.group(1)]
        at = np.asarray(f['at'])
        if not mine: out.append(f); continue
        idx = np.argmin(np.stack([seg_distance(at, e[2]) for e in mine]), axis=0)
        for k in np.unique(idx):
            sel = at[idx == k]
            out.append(dict(part=f"{m.group(1)}: {mine[k][1]}", obstacle=f['obstacle'], count=len(sel), at=sel.tolist()))
    return out

def analyse_pose(case, pose, engine_obstacles):
    pipes, casings, iron = posed_scene(case, pose, engine_obstacles)
    found = []
    for name, owner, p in pipes:
        if owner == 'neck': continue
        for label, obstacle in case_fixed(case):
            hit = crossings(p, obstacle)
            if label == 'boiler/body' and len(hit) and owner == 'body': hit = hit[:0]
            if len(hit): found.append(dict(part=name, obstacle=label, count=len(hit), at=hit[:40].round(3).tolist()))
        for role, label, obstacle in iron:
            hit = crossings(p, obstacle)
            if len(hit): found.append(dict(part=name, obstacle=role + ' ' + label, count=len(hit), at=hit[:40].round(3).tolist()))
        for c_owner, side, casing in casings:
            if owner == c_owner or (owner == 'rear' and c_owner in ('rear', 'body')): continue
            hit = crossings(p, casing)
            if len(hit): found.append(dict(part=name, obstacle=f'{c_owner} casing {"R" if side > 0 else "L"}', count=len(hit), at=hit[:40].round(3).tolist()))
    for name, owner, p in pipes:
        if owner != 'moving': continue
        verts = p.reshape(-1, 3)
        for other, o_owner, q in pipes:
            if other == name or o_owner == 'neck': continue
            hit = crossings(p, q)
            if len(hit):
                centre = verts.mean(0); axis = np.linalg.svd(verts - centre, full_matrices=False)[2][0]
                along = (verts - centre) @ axis
                ends = np.array([centre + axis * along.min(), centre + axis * along.max()])
                hit = hit[np.linalg.norm(hit[:, None, :] - ends[None], axis=2).min(1) > .26]
                if len(hit): found.append(dict(part=name, obstacle='pipe ' + other, count=len(hit), at=hit[:40].round(3).tolist()))
    # Casings against the other engines' casings and ironwork (engine against engine).
    for i, (a_owner, a_side, a) in enumerate(casings):
        for b_owner, b_side, b in casings[i + 1:]:
            if a_owner == b_owner: continue
            hit = crossings(a, b)
            if len(hit): found.append(dict(part=f'{a_owner} casing {"R" if a_side > 0 else "L"}', obstacle=f'{b_owner} casing {"R" if b_side > 0 else "L"}', count=len(hit), at=hit[:40].round(3).tolist()))
        for role, label, obstacle in iron:
            if role == a_owner: continue
            hit = crossings(a, obstacle)
            if len(hit): found.append(dict(part=f'{a_owner} casing {"R" if a_side > 0 else "L"}', obstacle=role + ' ' + label, count=len(hit), at=hit[:40].round(3).tolist()))
        for label, obstacle in case_fixed(case):
            if label in ('boiler/body',) and a_owner in ('body', 'rear'): continue
            hit = crossings(a, obstacle)
            if len(hit): found.append(dict(part=f'{a_owner} casing {"R" if a_side > 0 else "L"}', obstacle=label, count=len(hit), at=hit[:40].round(3).tolist()))
    # 4d28280a girder hardware against the fixed body and the other engines' parts. The
    # rails it is baked into are the native main frames here; fork and tongue of one pin
    # interlock; the shoes run on the wear plate (see shoe margin).
    for role, label, m in iron:
        if not label.startswith('girder'): continue
        for flabel, obstacle in case_fixed(case):
            if flabel in ('native main frames',) or (flabel == 'wear plate' and 'shoes' in label): continue
            hit = crossings(m, obstacle)
            if len(hit): found.append(dict(part=f'{role} {label}', obstacle=flabel, count=len(hit), at=hit[:40].round(3).tolist()))
        for orole, olabel, om in iron:
            if orole == role or (olabel.startswith('girder') and olabel.split()[-1] == label.split()[-1] and 'bearing' not in label + olabel): continue
            if olabel.startswith('girder') and (orole, olabel) < (role, label): continue
            hit = crossings(m, om)
            if len(hit): found.append(dict(part=f'{role} {label}', obstacle=f'{orole} {olabel}', count=len(hit), at=hit[:40].round(3).tolist()))
    return split_owner_hits(found, case, pose)

COLOURS = {'body': (205, 207, 210), 'fixed': (184, 187, 192), 'iron': (128, 120, 108), 'casing': (150, 154, 160),
           'moving': (122, 70, 44), 'pipe': (52, 56, 60), 'neck': (95, 98, 102)}

def font(size):
    from PIL import ImageFont
    try: return ImageFont.truetype('arial.ttf', size)
    except OSError: return ImageFont.load_default()

def render_case(case, results, engine_obstacles, outdir):
    """One image per selected pose: four full-width strips (both sides, plan
    from above with the boiler removed, view from below), every lab part,
    track gauge in the plan views, numbered markers keyed to the pair list."""
    poses = case['poses']
    def worst(prefix):
        cands = [i for i, p in enumerate(poses) if p['pose'].startswith(prefix)]
        return max(cands, key=lambda i: (sum(c['count'] for c in results[i]), i)) if cands else None
    picks = [('straight', 0)]
    for tag, prefix in [('R35-left-steady', 'R35 left steady'), ('R35-right-steady', 'R35 right steady'), ('R35-worst', 'R35'), ('R45-worst', 'R45'), ('R50-worst', 'R50')]:
        i = worst(prefix)
        if i is not None and i not in [k for _, k in picks]: picks.append((tag, i))
    t_body, keep_body, _ = case_body(case)
    body_ctx = t_body[keep_body & ~excluded & ~box]
    body_ctx = body_ctx[(body_ctx[:, :, 1].min(1) < 2.9) & (body_ctx[:, :, 2].max(1) > -15)]
    zlo = min(min(case['railNodes']) - 3.0, -2.0 - max(case.get('bodyDelta', 0.), 0.)); zhi = 13.2
    big, small = font(30), font(22)
    written = []
    for tag, pi in picks:
        pose = poses[pi]; found = results[pi]
        pipes, casings, iron = posed_scene(case, pose, engine_obstacles)
        fixed_now = case_fixed(case)[1:]
        groups = [(body_ctx, COLOURS['body'])] + [(t, COLOURS['fixed']) for _, t in fixed_now]
        slab_ids = {id(t) for n, t in fixed_now if n == 'boiler slab'}
        groups += [(m, COLOURS['iron']) for _, _, m in iron] + [(c, COLOURS['casing']) for _, _, c in casings]
        groups += [(p, COLOURS['moving'] if o == 'moving' else COLOURS['neck'] if o == 'neck' else COLOURS['pipe']) for _, o, p in pipes]
        pairs = sorted({(f['part'], f['obstacle']) for f in found})
        marks = [(k + 1, np.concatenate([np.asarray(f['at']) for f in found if (f['part'], f['obstacle']) == pr])) for k, pr in enumerate(pairs)]
        W = 3000; side_h, plan_h = 520, 640
        strips = [('LEFT SIDE (front to the right)', np.array([-1., 0, 0]), np.array([0., 1, 0]), lambda t: t[t[:, :, 0].mean(1) < .25], np.array([[-2.5, .1, zlo], [2.5, 3.3, zhi]]), side_h),
                  ('RIGHT SIDE (front to the left)', np.array([1., 0, 0]), np.array([0., 1, 0]), lambda t: t[t[:, :, 0].mean(1) > -.25], np.array([[-2.5, .1, zlo], [2.5, 3.3, zhi]]), side_h),
                  ('PLAN FROM ABOVE, boiler removed (front to the right, right side up)', np.array([0., 1, 0]), np.array([1., 0, 0]), lambda t: t[t[:, :, 1].min(1) < 1.95], np.array([[-2.6, 0, zlo], [2.6, 3, zhi]]), plan_h),
                  ('FROM BELOW (front to the right, left side up)', np.array([0., -1, 0]), np.array([-1., 0, 0]), lambda t: t, np.array([[-2.6, 0, zlo], [2.6, 3, zhi]]), plan_h)]
        legend_h = 60 + 34 * ((len(pairs) + 1) // 2)
        H = 70 + sum(h + 40 for *_, h in strips) + legend_h
        image = Image.new('RGB', (W, H), (236, 238, 240)); draw = ImageDraw.Draw(image)
        yaws = ' '.join(f'{v:+.1f}' for v in pose['engineYawDeg'])
        draw.text((16, 14), f"{case['id']} {case['name']} | {pose['pose']} | engine yaw rear to front [{yaws}] deg | rail misfit {pose['railErrorMm']:.0f} mm | {len(pairs)} contact pairs", font=big, fill=(20, 24, 28))
        y = 70
        for label, cam, up, keep, fit, h in strips:
            draw.text((16, y), label, font=small, fill=(40, 44, 48))
            rails = rail_lines(pose) if abs(cam[1]) > .5 else []
            plan_above = cam[1] > .5
            draw_view(draw, [(keep(t), c) for t, c in groups if not (plan_above and id(t) in slab_ids)], cam, up, fit, (10, y + 30), (W - 20, h), marks, rails, small)
            y += h + 40
        for k, (a, b) in enumerate(pairs):
            draw.text((16 + (k % 2) * 1480, y + 10 + (k // 2) * 34), f"{k + 1}. {a}  x  {b}", font=small, fill=(170, 20, 20))
        path = Path(outdir) / f"curve-{case['id']}-{tag}.png"
        image.save(path); written.append(path.name)
    return written

def draw_view(draw, groups, camera, up, fit, origin, size, marks, rails, label_font):
    camera = camera / np.linalg.norm(camera)
    right = np.cross(up, camera); right /= np.linalg.norm(right); vert = np.cross(camera, right)
    corners = np.array([[a, b, c] for a in fit[:, 0] for b in fit[:, 1] for c in fit[:, 2]])
    px, py = corners @ right, corners @ vert
    lo, hi = (px.min(), py.min()), (px.max(), py.max())
    scale = min(size[0] / (hi[0] - lo[0]), size[1] / (hi[1] - lo[1]))
    centre = (np.asarray(lo) + np.asarray(hi)) / 2
    def screen(pts):
        xy = np.stack([pts @ right, pts @ vert], -1)
        return (xy - centre) * np.array([scale, -scale]) + np.array([origin[0] + size[0] / 2, origin[1] + size[1] / 2])
    light = np.array([.35, .8, .45]); light /= np.linalg.norm(light)
    faces = []
    for triangles, colour in groups:
        if not len(triangles): continue
        xy = screen(triangles.reshape(-1, 3)).reshape(-1, 3, 2)
        n = np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0])
        n /= np.maximum(np.linalg.norm(n, axis=1)[:, None], 1e-12)
        shade = .45 + .55 * np.abs(n @ light)
        depth = (triangles.reshape(-1, 3) @ camera).reshape(-1, 3).mean(1)
        for i in range(len(triangles)):
            faces.append((depth[i], xy[i], tuple(int(min(255, k * shade[i])) for k in colour)))
    faces.sort(key=lambda item: item[0])
    for _, poly, c in faces: draw.polygon([tuple(p) for p in poly], fill=c)
    for line in rails:
        pts = np.stack([line[:, 0], np.full(len(line), .02), line[:, 1]], 1)
        inside = (np.abs(pts[:, 0]) <= fit[1, 0]) & (pts[:, 2] >= fit[0, 2]) & (pts[:, 2] <= fit[1, 2])
        # Draw each run of points inside this strip's box only.
        for run in np.split(np.arange(len(pts)), np.where(~inside)[0]):
            run = run[inside[run]]
            if len(run) > 1: draw.line([tuple(p) for p in screen(pts[run])], fill=(40, 120, 60), width=2)
    for number, pts in marks:
        xy = screen(pts)
        for p in xy: draw.ellipse((p[0] - 5, p[1] - 5, p[0] + 5, p[1] + 5), outline=(220, 0, 0), width=2)
        c = xy.mean(0); draw.text((c[0] + 8, c[1] - 30), str(number), font=label_font, fill=(200, 0, 0))

def run_case(args):
    index, outdir, do_render = args
    data = json.loads((Path(outdir) / 'lab.json').read_text(encoding='utf-8-sig'))
    case = data['cases'][index]
    engine_obstacles = case_obstacles(case)
    results = [analyse_pose(case, pose, engine_obstacles) for pose in case['poses']]
    if do_render: render_case(case, results, engine_obstacles, outdir)
    rules = case_body(case)[2]
    chosen = pilot_poses(case)
    body = dict(delta=case.get('bodyDelta', 0.), cabZ=float(map_z(case, 0.)), rules=rules)
    return case['id'], case['name'], body, [dict(pose=p['pose'], radius=p['radius'], where=p['where'], engineYawDeg=p['engineYawDeg'], railErrorMm=p['railErrorMm'],
                                           slips=p['slips'], shoeMarginM=shoe_margin(case, p), noseShoeMarginM=nose_shoe_margin(case, p),
                                           pilot=pilot_report(case, p, engine_obstacles) if k in chosen else {}, contacts=r) for k, (p, r) in enumerate(zip(case['poses'], results))]

def band(radius):
    return 'straight' if radius == 0 else f'R{radius:.0f}'

if __name__ == '__main__':
    from multiprocessing import Pool
    data = json.loads((out / 'lab.json').read_text(encoding='utf-8-sig'))
    jobs = [(i, str(out), render) for i in range(len(data['cases']))]
    # Each worker holds a full case (about 2 GB); 14 at once filled a 32 GB machine (15 Dec 2026).
    workers = int(os.environ.get("CURVE_LAB_WORKERS") or 4)
    with Pool(min(len(jobs), workers)) as pool: cases = pool.map(run_case, jobs)
    stock = data.get('stockBody')
    lines = [f"# Articulated curve clearance (3.2.3 source, {data['captureVersion']} capture, {'stock-length bodies' if stock else 'bodies stretched as the manual body mode'})", '',
             'Rail-fitted poses on straight-to-arc track, no easement. Each row is a part pair that crosses in at least one pose; '
             'columns give the most crossing segments at each radius (a proxy for depth). Body stretch: production BoilerStretch maps and '
             'BodyPhysicsProfile.Delta, with BodyLengthMesh.Resize island rules on the LMS body (vertices mapped, no strip subdivision).', '']
    for f in data.get('failures', []):
        lines += [f"**{f['id']} {f['name']}: the production steam route fails on this body, so it has no poses.** " + f['error'].splitlines()[0], '']
    for cid, name, body, poses in cases:
        pairs = {}
        for p in poses:
            for c in p['contacts']:
                k = (c['part'], c['obstacle']); e = pairs.setdefault(k, dict(radii=set(), poses=0, worst=0, worstPose=''))
                e['radii'].add(p['radius']); e['poses'] += 1
                if c['count'] > e['worst']: e['worst'], e['worstPose'] = c['count'], p['pose']
        lines += [f'## {cid} {name}', '']
        if body['delta']:
            lines += [f"Body {body['delta']:+.3f} m (cab front z{body['cabZ']:.2f}); split-body triangles: " + ', '.join(f'{k} {v}' for k, v in sorted(body['rules'].items())) + '.', '']
        margins = [(p['shoeMarginM'], p['pose']) for p in poses if p.get('shoeMarginM') is not None]
        if margins:
            m, where = min(margins)
            lines += [f'Bearing shoes: least margin inside the wear plate edge {m * 1000:.0f} mm ({where}).', '']
        nose = [(p['noseShoeMarginM'], p['pose']) for p in poses if p.get('noseShoeMarginM') is not None]
        if nose:
            m, where = min(nose)
            lines += [f'Nose shoes: least margin inside the nose plate edge {m * 1000:.0f} mm ({where}).', '']
        gaps = {}
        for p in poses:
            for k, g in p['pilot'].items():
                e = gaps.setdefault(k, {}); r = p['radius']
                if r not in e or g['gap'] < e[r][0] or g['crossings'] > e[r][1]: e[r] = (min(g['gap'], e.get(r, (9, 0))[0]), max(g['crossings'], e.get(r, (9, 0))[1]), p['pose'])
        if gaps:
            radii = sorted({p['radius'] for p in poses}, key=lambda r: (r != 0, -r))
            lines += ['Pilot split, straight and the 8 poses that move the nose furthest (least gap in mm within 250 mm; X = crossing, with segment count):', '',
                      '| Part | Against | ' + ' | '.join(band(r) for r in radii) + ' |', '|---|---|' + '---|' * len(radii)]
            def cell(e, r):
                if r not in e: return '-'
                g, c, _ = e[r]; return f'X{c}' if c else f'{g * 1000:.0f}'
            for k in sorted(gaps, key=lambda k: min(v[0] - v[1] for v in gaps[k].values())):
                a, b = k.split(' | ')
                lines.append(f'| {a} | {b} | ' + ' | '.join(cell(gaps[k], r) for r in radii) + ' |')
            lines.append('')
        if not pairs: lines += ['No crossings in any pose.', '']; continue
        radii = sorted({p['radius'] for p in poses}, key=lambda r: (r != 0, -r))
        lines += ['| Part | Against | ' + ' | '.join(band(r) for r in radii) + ' | Worst pose |', '|---|---|' + '---|' * len(radii) + '---|']
        def peak(k, r): return max((c['count'] for p in poses if p['radius'] == r for c in p['contacts'] if (c['part'], c['obstacle']) == k), default=0)
        rows = sorted(((([peak(k, r) for r in radii]), k, e) for k, e in pairs.items()), key=lambda x: [-(c > 0) for c in x[0]])
        for counts, (a, b), e in rows:
            lines.append(f"| {a} | {b} | " + ' | '.join(str(c) if c else '-' for c in counts) + f" | {e['worstPose']} |")
        lines.append('')
    (out / 'clearance.md').write_text('\n'.join(lines), encoding='utf-8')
    (out / 'clearance.json').write_text(json.dumps(dict(limits=data['limits'], cases=[dict(id=i, name=n, body=b, poses=p) for i, n, b, p in cases], failures=data.get('failures', [])), indent=1))
    for cid, name, _, poses in cases:
        n = {band(r): sum(1 for p in poses if p['radius'] == r and p['contacts']) for r in sorted({p['radius'] for p in poses})}
        print(f"{cid:>3} {name}: poses with contacts {n}", flush=True)
    print('Report:', out / 'clearance.md')
