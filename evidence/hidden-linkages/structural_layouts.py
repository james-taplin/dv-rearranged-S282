"""Hidden-linkage fixture layouts read from an in-game structural test report.

Replaces the source projections (layout_provenance.py, articulated_layouts.py
and little-boy-tests/prepare_linkage_replay.py). Since 3.0.4-indev, each
structural running-gear case records where the applied arrangement actually
left both drivetrain roots, the lubricator and (articulated) the front pin, in
the drivetrain parent's body frame. This script only selects and checks those
measurements; it models nothing.
"""
import argparse
import hashlib
import json
import math
import re
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
# The same arrangements the retired source projections covered.
CONVENTIONAL = [0, 1, 2, 3, 4, 5, 12, 13, 14, 27, 28, 29, 30, 34, 35, 39, 44, 48, 's462Scotch']
ARTICULATED = [37, 41, 42, 43, 45, 46]


def enum_ids():
    text = (ROOT / 'RearrangedS282/WheelArrangement.cs').read_text(encoding='utf-8-sig')
    start = text.index('public enum WheelArrangementType')
    body = text[text.index('{', start):text.index('}', start)]
    body = re.sub(r'/\*.*?\*/|//[^\n]*', '', body, flags=re.S)
    ids, value = {}, 0
    for name, explicit in re.findall(r'\b(s\d+\w*)\s*(?:=\s*(\d+))?\s*[,\n}]', body + '\n'):
        value = int(explicit) if explicit else value
        ids[name] = value
        value += 1
    return ids


def fail(message):
    raise SystemExit('structural_layouts: ' + message)


def select(report):
    rows = {}
    for row in report.get('arrangements') or []:
        if row.get('poweredTender') or 'linkageFrames' not in row:
            continue
        if row.get('mechanicalPassed') is not True:
            continue
        rows[row['id']] = row
    return rows


def layout(row, articulated):
    frames = row['linkageFrames']
    if frames.get('error'):
        fail(f"ID{row['id']} capture error: {frames['error']}")
    left, right = frames.get('driveL'), frames.get('driveR')
    if not left or not right:
        fail(f"ID{row['id']} is missing a drivetrain root")
    for side, frame in (('L', left), ('R', right)):
        q = frame['rotation']
        angle = 2 * math.degrees(math.acos(min(1.0, abs(q[3]))))
        if angle > .05:
            fail(f"ID{row['id']} drive {side} is rotated {angle:.3f} deg in the body frame; the fixture expects a straight, at-rest root")
    if left['scale'][0] >= 0 or right['scale'][0] <= 0:
        fail(f"ID{row['id']} drivetrain roots are not mirrored left/right")
    for axis in (1, 2):
        if abs(left['position'][axis] - right['position'][axis]) > 1e-4 or abs(left['scale'][axis] - right['scale'][axis]) > 1e-5:
            fail(f"ID{row['id']} left and right roots disagree on axis {axis}")
    oiler = frames.get('lubricatorLocalPosition')
    if oiler is None:
        fail(f"ID{row['id']} has no lubricator position")
    item = dict(id=row['id'], name=row.get('name'), scale=right['scale'][2], driveOffset=right['position'][2],
                driveL=dict(position=left['position'], scale=left['scale']),
                driveR=dict(position=right['position'], scale=right['scale']),
                oilerOffset=oiler, methods=['structural report'])
    if articulated:
        pin = frames.get('pinBody')
        if pin is None:
            fail(f"ID{row['id']} articulated case has no front pin")
        item.update(pinZ=pin[2], yaws=[-15, 0, 15])
    return item


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--report', required=True, type=Path)
    parser.add_argument('--conventional', type=Path)
    parser.add_argument('--articulated', type=Path)
    parser.add_argument('--little-boy', type=Path)
    args = parser.parse_args()
    data = args.report.read_bytes()
    report = json.loads(data.decode('utf-8-sig'))
    rows = select(report)
    if not rows:
        fail('report has no structural cases with linkageFrames (needs a 3.0.4-indev or later structural run)')
    ids = enum_ids()
    provenance = dict(report=str(args.report), reportSHA256=hashlib.sha256(data).hexdigest().upper(),
                      reportVersion=report.get('version'), subject=report.get('subject'),
                      reportModifiedUtc=datetime.fromtimestamp(args.report.stat().st_mtime, timezone.utc).isoformat(),
                      reportPassed=report.get('passed'),
                      limits='Measured stationary straight-track poses from one in-game structural run. Articulated yaw '
                             'is applied by the fixture about the measured pin. No gameplay acceptance is implied.')

    def need(wanted, articulated):
        missing = [i for i in wanted if i not in rows]
        if missing:
            fail(f'report lacks passing ordinary-tender cases for IDs {missing}')
        return [layout(rows[i], articulated) for i in wanted]

    outputs = []
    if args.conventional:
        items = need(sorted(ids[n] if isinstance(n, str) else n for n in CONVENTIONAL), False)
        outputs.append((args.conventional, items))
    if args.articulated:
        outputs.append((args.articulated, need(ARTICULATED, True)))
    if args.little_boy:
        outputs.append((args.little_boy, need([ids['s4664LittleBoy']], True)))
    for path, items in outputs:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(dict(layouts=items, provenance=provenance), indent=2), encoding='utf-8')
    print(json.dumps(dict(provenance=provenance, written=[str(p) for p, _ in outputs],
                          layouts=sum(len(i) for _, i in outputs))))


if __name__ == '__main__':
    main()
