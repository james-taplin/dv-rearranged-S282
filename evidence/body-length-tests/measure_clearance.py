"""Bounded triangle intersections of original LMS fittings; local evidence only."""
import json
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'build/body-length-real-0.3.0'
parts = {p['part']: p for p in json.loads((OUT / 'inspect-transformed/lms-lod0.json').read_text())}

def triangles(name, shift=(0, 0, 0), mirror=False):
    p = parts[name]
    # Includes the real splitter part transforms, including mirrored tanks.
    v = np.asarray(p['carVertices']) + shift
    if mirror:
        v[:, 0] *= -1
    return v[np.asarray(p['triangles']).reshape(-1, 3)]

def segments_hit_triangle(segments, tri):
    orig, end = segments[:, 0], segments[:, 1]
    direction = end - orig
    e1, e2 = tri[1] - tri[0], tri[2] - tri[0]
    h = np.cross(direction, e2)
    det = h @ e1
    good = np.abs(det) > 1e-10
    f = np.divide(1., det, out=np.zeros_like(det), where=good)
    s = orig - tri[0]
    u = f * np.einsum('ij,ij->i', s, h)
    q = np.cross(s, e1)
    v = f * np.einsum('ij,ij->i', direction, q)
    t = f * (q @ e2)
    hit = good & (u > 1e-7) & (v > 1e-7) & (u + v < 1-1e-7) & (t > 1e-7) & (t < 1-1e-7)
    return (orig[hit] + t[hit, None] * direction[hit]).tolist()

def intersections(a, b):
    blo, bhi = b.min(axis=1), b.max(axis=1)
    hits = []
    for tri in a:
        other = b[np.all(blo < tri.max(axis=0), axis=1) & np.all(bhi > tri.min(axis=0), axis=1)]
        if not len(other):
            continue
        edges = other[:, [[0, 1], [1, 2], [2, 0]]].reshape(-1, 2, 3)
        hits += segments_hit_triangle(edges, tri)
        for t in other:
            hits += segments_hit_triangle(tri[[[0, 1], [1, 2], [2, 0]]], t)
    return np.unique(np.round(hits, 5), axis=0).tolist() if hits else []

if __name__ == '__main__':
    result = []
    # Existing Show4Drivers/Show6Drivers lift cylinders and move reservoirs.
    # A stock-height check is insufficient for these arranged locomotives.
    for label, lift, delta, tank_shift in (
        ('222-very-short', 0., -2., 0.),
        ('440-short', .3, -1., -.1), ('260-short', .21, -1., -.1),
        ('440-existing-stock-length', .3, 0., -.1),
        ('260-existing-stock-length', .21, 0., -.1),
        ('282-stock-baseline', 0., 0., 0.)):
        pairs = []
        for side in ('l', 'r'):
            for tank in ('l', 'r'):
                points = intersections(triangles('s282a_cylinder_'+side, (0, lift, delta)),
                    triangles('s282a_air_tank_'+tank, (0, 0, tank_shift)))
                if points:
                    pairs.append(dict(cylinder=side, reservoir=tank, crossings=len(points), examples=points[:3]))
        result.append(dict(case=label, cylinderY=lift, frontShift=delta, reservoirZ=tank_shift,
            intersectingPairs=pairs, introducedClash=bool(pairs)))
    report=dict(scope='Actual LMS native triangles in car coordinates, including part transforms; existing arranged cylinder lifts/reservoir offset. Static surface intersections only, not game or rotating/curve acceptance.',cases=result)
    (OUT / 'measurement/arranged-clearance.json').write_text(json.dumps(report, indent=2))
    print(json.dumps(report, indent=2))
