"""Local evidence: the 2-2-2 fender's remapped paint patch (StirlingBodywork.GreenClean).

James, 21 Nov 2026: the authored "green" role (u.225..300 v.270..310) stretched across the
3.3 m fender showed diagonal grime bands and vertical streaks. 22 Nov 2026: the first
replacement patch was so small the fender became a featureless shaded slab.

Reads GreenClean from the source and the extracted native body albedos, and requires:
- inside the authored role, at least 2 texels above its vertical-streak band (v >= .2924)
  and clear of the diagonal grime bands at its sides (u .245..300 at the top);
- detail: per-livery luminance spread at least 1.5x the 21 Nov patch's on the weathered
  liveries (stock, Museum Abandoned).
Streak/ramp metrics are reported, not enforced: column/row-mean ratios do not separate the
streak band from clean patches in this block-compressed atlas (all ~.5), so the streak-free
choice was made by eye on enlarged crops of all four body liveries.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import re
import sys

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
TEXTURES = ROOT / "build/stirling-fit/native-materials"
WEATHERED = ["LocoS282A_Body_01d_2175.png", "LocoS282AMuseumAbandoned_Body_01d_1370.png"]
OLD = (.2627, .2983, .2744, .3032)
STREAKS = (.225, .272, .300, .2924)   # the role's lower band with the vertical streaks


def rect(src):
    m = re.search(r"GreenClean = Rect\.MinMaxRect\(([-.\d]+)f, ([-.\d]+)f, ([-.\d]+)f, ([-.\d]+)f\)", src)
    return tuple(float(v) for v in m.groups())


def lum(im, r):
    W, H = im.size
    box = (int(r[0] * W), int((1 - r[3]) * H), int(r[2] * W), int((1 - r[1]) * H))
    c = im.crop(box).convert("L")
    w, h = c.size
    px = list(c.get_flattened_data()) if hasattr(c, "get_flattened_data") else list(c.getdata())
    rows = [px[y * w:(y + 1) * w] for y in range(h)]
    cols = [[rows[y][x] for y in range(h)] for x in range(w)]
    mean = sum(px) / len(px)
    std = (sum((p - mean) ** 2 for p in px) / len(px)) ** .5
    colm = [sum(c) / len(c) for c in cols]
    rowm = [sum(r) / len(r) for r in rows]
    spread = lambda v: (sum((x - sum(v) / len(v)) ** 2 for x in v) / len(v)) ** .5
    return std, spread(colm), spread(rowm)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--output", type=Path, required=True)
    a = ap.parse_args()
    clean = rect((ROOT / "RearrangedS282/StirlingBodywork.cs").read_text(encoding="utf-8-sig"))
    faults, rows = [], []
    if not (clean[0] >= .245 and clean[2] <= .300 and clean[1] >= STREAKS[3] + 2 / 2048 and clean[3] <= .310):
        faults.append(f"patch {clean} is not inside the role, clear of the side bands and above the streak band")
    for name in WEATHERED:
        im = Image.open(TEXTURES / name)
        new, old, streak = lum(im, clean), lum(im, OLD), lum(im, STREAKS)
        rows.append({"texture": name, "detail": round(new[0], 2), "oldDetail": round(old[0], 2),
                     "columnSpread": round(new[1], 2), "streakColumnSpread": round(streak[1], 2),
                     "rowSpread": round(new[2], 2), "streakRowSpread": round(streak[2], 2)})
        if new[0] < 1.5 * old[0]: faults.append(f"{name}: detail {new[0]:.2f} not 1.5x the old patch's {old[0]:.2f}")
    result = {"passed": not faults, "patch": clean, "rows": rows, "failures": faults}
    a.output.parent.mkdir(parents=True, exist_ok=True)
    a.output.write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps(result, indent=2))
    sys.exit(0 if not faults else 1)


if __name__ == "__main__":
    main()
