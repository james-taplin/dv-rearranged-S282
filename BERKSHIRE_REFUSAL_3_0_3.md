# 13 November 2026 — installed conversion repair investigation

James reported a fresh spawn, stock reapply, successful longer Berkshire, then
refusals on subsequent manual selections. This investigation reads existing DV
evidence only. No production change, build, installation or game launch.

## Evidence

Private snapshots: `build/berkshire-refusal-3.0.3/{Player.log,UMM.log,structural.json}`.
Both logs last written 22:40:26; structural report 22:32:45. Installed core SHA256
matches the 22:20 installation:
`CEE8EF0720AD64C7A0A59802B9B14DA275432884ADFA8C0F69DC0C690844D08B`.

The structural report covers L-015 against L-083: 95/96 primary cases passed,
all six return-to-Erie cases passed, final stock restoration reported true.
Both ordinary and powered-tender 0-8-0 and 4-14-4 passed this run.
The only failed primary case is ID 37, 2-6-6-2 Mallet with powered tender:
speed 0.01500 m/s exceeds 0.01; regulator 0, driving force 0, no slip/slide,
not derailed/exploded, simulation ready. Player line 9326 and UMM line 4329
agree. This establishes the rejecting predicate, not whether the tiny speed was
actual travel, physics settling or a stale native reading. Do not diagnose or
relax that guard without further evidence. Rotation remains deferred.

At Player lines 9892–9897 / UMM 4883–4884, fresh-spawn automatic conversion
for L-008 fails in BodyMassPhysics.Measure/Capture on unreadable mesh
`mod_s282_belpaire`. This is a separate confirmed compatibility failure. Mass
baseline capture runs even for non-body automatic arrangements, where Cruz body
suspension is not requested. Existing mass catalogue cannot measure this mesh.
Do not silently omit a substantive firebox or invent its mass.

At Player lines 12337–12343, stock -> s284 logs successful Berkshire running
gear and oilcup setup. Seven later attempts (12347–12373; UMM 4980–4993) log
`Attached-tender body conversion refused` with a blank InvalidOperationException.
Installed DLL IL was inspected and saved privately as `wheel.il`: the reported
TrySwitchBodyLength offset 0x00f8 lies in its false-result handling after
TrySwitchStage2. Thus boiler Prepare and tender Begin had returned; the switch
returned false with an empty LastConventionalError. The null-only fallback
does not replace an empty string, and wrapping loses the original exception.

The exact underlying exception and requested destination are absent. The body
restoration gate is a leading source-level suspect: BeforeArrangement catches
all exceptions and retains only ex.Message; the other ordinary readiness
refusals have explicit nonempty messages. Do not claim a confirmed physical
restoration cause from this alone. A full exception must be retained/logged at
that boundary before diagnosing which saved surface, mount or reference failed.

## Validation gap and bounded next work

The report explicitly says `manualBodyConversionVerified=false`. Its fleet
sweep exercises running-gear conversions, not the attached-tender body/boiler
transaction. Passing it cannot establish repeated manual conversion reliability.
Existing body recipe fixtures also suspend presentation before restoring stock,
so review their ordering against the actual BeforeArrangement path.

Next repair should preserve the original restoration exception (including stack
and inner exception), add a nonempty radio fallback, and exercise stock -> body
recipe -> another body recipe -> stock through the actual manual ordering.
Resolve Cruz mass-baseline ownership using its existing suspension/native
baseline lifecycle or measured geometry; do not add arbitrary mass estimates.
Keep tiny-speed diagnosis separate from the masked manual refusal and from the
deferred rotation investigation. James owns all further DV testing.
