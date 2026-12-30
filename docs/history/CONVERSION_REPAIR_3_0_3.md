## CURRENT — 13 November 2026, 22:20 GMT: conversion repair installed

Installed James-authorized 3.0.3-indev conversion repair from source commit
458150e. Verified all 44 package files after backing up and hash-verifying all
113 files of the previous installed build. Settings and unrelated files preserved.
Backup: C:\Users\james\Desktop\Derail Valley Mods\Backups\RearrangedS282 3.0.3 before conversion repair 20261113-222000\RearrangedS282
Core SHA256: CEE8EF0720AD64C7A0A59802B9B14DA275432884ADFA8C0F69DC0C690844D08B
Receipts: release/3.0.3-indev/conversion-repair/install-receipt.json and the
Desktop Staged conversion repair folder. No new build or DV launch/testing.
Rotation remains deferred. Awaiting James's DV testing of repeat conversions,
4-14-4 -> Single -> 4-14-4 and 0-8-0 with both tender modes.

## Original staging record

# Conversion repair — 3.0.3-indev, staged 13 November 2026

Scope: repair the 0-8-0 structural refusal and repeat-selection 4-14-4 oilcups,
then validate the shared mechanisms across the fleet as James requested.
Rotation investigation and physical pose changes are explicitly excluded.

## Changes

The first structural sweep in the evening Player.log successfully created 12
extra 4-14-4 cups (22 with powered tender). Both later appearances failed.
The Single's blanket renderer disable includes lazily created seventh-driver,
rod and brake renderers absent from preparedGeometry. Returning to 4-14-4 only
reactivated the objects; those renderers remained disabled, so OilCupSeat
correctly rejected the hidden coupling bearing. A measured-mesh fixture
reproduces that sequence.

Repair ownership at the Single, not at a single destination arrangement:
HideSingleSourceRenderers saves each source renderer's enabled state, including
inactive/generated parts. SuspendAdditionalGeometry restores those exact
states on selection changes, stock restoration, failure cleanup and disposal.
Repeated hide/restore is idempotent; Unity-destroyed renderers are skipped.
No blanket enable of hidden LODs, no weaker bearing validation, no cup-count
or geometry changes. This covers other generated layouts affected by the same
Single entry/exit path.

The 0-8-0 refusal logged the combined native-readiness gate, without the failed
value. The exact historical predicate is still unknown. The structural matrix
previously attempted each switch immediately, and attempted stock restoration
twice per case. It now waits up to three real-time seconds for the existing
CanAutomaticallyReapply gate before each baseline, case, return and restoration.
It yields fixed ticks, rechecks exterior availability after waiting, and never
relaxes speed/regulator/force/slip/slide/damage gates. Persistent unsafe states
still fail. Stock restoration happens once and its boolean result is checked.
All conversion-readiness refusals now carry actual values into LastConventionalError
and the log; unsupported, busy, faulted and unsettled independent engines have
explicit reasons instead of stale/generic errors. Manual conversion still refuses
immediately when unsafe; it does not queue a later surprising conversion.

## Evidence and limits

- Production build: zero warnings/errors, one core/bridge build.
- 5,562 structural validator assertions across 96 cases (51 ordinary, 45 powered).
- 309 readiness/selection/wait assertions using extracted actual source, controlled
  car/clock/coroutine boundaries. Transient and persistent native gates, force
  diagnostics, independent-engine settling, concurrency and timeout are covered.
- 495 managed native-triangle/visibility assertions. Includes reproduction of the
  old hidden seventh-bearing failure, repeated returns on both sides at three
  scales, intentionally hidden/inactive parts, and all 51 catalogue driver counts.
- 350 checks against the staged DLL in private Unity/Mono. Actual native renderer
  state restoration over all 51 catalogue cardinalities, repeated transitions,
  destroyed-object null handling and every 4-14-4 bearing seat on both sides.
  Constructed hierarchies; no full radio/physics/Animator transaction acceptance.
  Private fixture: 3.61 seconds, peak working set 82,432,000 bytes.

Evidence: build/conversion-repair-3.0.3/{matrix,readiness-final,cups,native-visibility}.
Older boiler/mass/geometry tests retain earlier DLL provenance; those systems
were not changed or unnecessarily rebuilt/retested. Do not describe this as
proof that every runtime conversion is fault-free. The historical 0-8-0 gate
must be confirmed on James's retry; if persistent, the report now names it.

## Artifact and retry

Stage only; no installation or DV testing. Existing installed core remains
57EA68095B55193B0254EBA73FBEFC06B178210E9F9C2089D019479DE71A9623.
Staged core: CEE8EF0720AD64C7A0A59802B9B14DA275432884ADFA8C0F69DC0C690844D08B.
Staged ZIP: 46C780FA188357EC038366DE62126C60BC4E4DA8B866FB30AC214DBB20633326.
Repo package: release/3.0.3-indev/conversion-repair.
Desktop package: REARRANGED S282 3.0.3-indev/Staged conversion repair.

After an authorized installation, James should run the structural matrix twice,
then manually try 4-14-4 -> Super Single -> 4-14-4 and 0-8-0 with ordinary and
powered tender. Observe cups and any exact refusal message. Rotation remains
known and deliberately unresolved; this repair makes no rotation acceptance claim.
