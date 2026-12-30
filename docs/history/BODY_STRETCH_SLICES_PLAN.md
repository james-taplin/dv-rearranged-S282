# Original four-slice boiler stretch design

The widths below describe the 22 November design shipped in 3.0.8.8. See
`CURRENT_HANDOVER.md` for the revised strips measured against the native normal map.

Agreed with James on 22 November 2026 from read-only research. No source code
has changed. Car z is metres in the native car frame, front = higher z (front
end fixed). Measurements come from the LOD0 and LOD1 split-body dumps of the
native recipe probe (3.0.8.7 rebuild at 84a92aa3), counting only drawn vertices.

## Decision

- **Lengthened bodies (delta > 0):** replace the two bays in
  `BoilerStretch.Maps` with four slices. Each slice takes a share of delta
  proportional to its width, so every slice has the same scale,
  `1 + delta / 1.29`.
- **Shortened bodies (delta < 0):** unchanged. Every shortened arrangement keeps
  today's two-bay squash, including the 2-6-0 Mogul (-2.276) and the 2-2-2
  Super Single (-2, whose narrowed body is built on that geometry).
  Rejected alternatives, both on 22 Nov 2026: cutting plain-barrel slabs out
  instead of squashing, and three narrow squash zones (they total 1.08 m, too
  short for the -1 to -1.618 shrinks).

## Why

Both current bays cross a handrail standoff pair. The handrails
(`s282a_handrail_l/r`) are stretched as whole meshes and the boiler shell is one
connected island (z 0.83-10.57), so a standoff inside a bay is stretched:

| Current bay | Range | Standoff inside |
|---|---|---|
| Rear | 5.65-6.20 | 5.75-5.79 |
| Front (extension) | 7.96-8.55 | 8.14-8.17 |

Handrail standoffs (LOD0 and LOD1): 0.99-1.11, 3.42-3.45, 5.75-5.79,
8.14-8.17, 10.34-10.46.

## Slices

| Slice | Range | Width | Bounded by |
|---|---|---|---|
| S1 smokebox | 9.09-9.30 | 0.21 | smokebox ring 9.08 (LOD1 9.080); running-board step and dry-pipe sockets 9.31 |
| S2 | 8.18-8.87 | 0.69 | standoff 8.17; smokebox joint ring 8.88 |
| S3 dome to bell | 5.88-6.11 | 0.23 | pipe-bracket rings 5.87 and 6.12; standoff 5.79; boiler seam 6.24 (held rigid) |
| S4 bell to whistle | 4.88-5.04 | 0.16 | running-board fitting 4.87; bell air-line clamp 5.05; whistle ends 4.60 |

Non-stretched parts inside S2 (lubricator, air tanks, oil lines, air-pump
input pipe) are not squashed or stretched; they only shift relative to the
running board. Not yet checked: the normal-map bolts. Placing S1 exactly between
the two lower smokebox bolts needs a UV/normal-map check, as was done for the
seam rivets.

Texture scale compared with today:

| delta | Today (rear / front bay) | Four slices |
|---|---|---|
| +0.5 | 1.48x / 1.40x | 1.39x |
| +3.669 | 4.51x / 3.94x | 3.84x |
| +6.883 | 7.59x / 6.52x | 6.34x |

A fifth clear band at 5.36-5.57 (bell base to pipe brackets) would bring
+3.669 down to 3.45x if wanted later.

## Implementation notes (lengthened bodies only)

- `BoilerStretch.Maps` (BodySectionResizer.cs): delta > 0 returns four maps,
  each offset by the shares of the slices applied before it. The delta <= 0
  branch stays exactly as it is.
- `MapZ` consumers follow automatically: sand dome, small islands such as pipe
  brackets, colliders, gadgets and drilled holes, native placement.
- **Bell:** it sits between S3 and S4, so for extensions it moves by
  `MapZ(bell) - bell`, not the full delta. Affects `BodyLengthLayout.BellShift`
  (delta > 0 only), the bell island and part in BodyLengthMesh, the bell
  hammer (BodyLengthPresentation) and bell sounds (BodyLengthCab). The bell
  air line's own map (0.824-5.356) should use the standard slices for
  extensions.
- BodyLengthPhysical skips colliders with `min.z >= FrontCut`; for extensions
  that becomes the front of S1 (9.30).
- New risk to check in game: with S1, the strip 8.87-9.09 (smokebox joint
  ring and running board under it) moves back by S1's share (about 0.6 m at
  +3.669), while the lubricator, air-pump pipe and oil lines stay fixed.
- Unchanged: whistle, cab, dynamo, mud ring, blowdown, ladders and rear chain
  (all behind S4); tender, cab placement and boiler physics (total delta is
  the same).
- Fixtures: evidence/body-length-tests RecipeProbe.cs and Program.cs hard-code
  the current cuts and bell rule; recipe, transition and contact-frame
  expectations change for lengthened arrangements.
