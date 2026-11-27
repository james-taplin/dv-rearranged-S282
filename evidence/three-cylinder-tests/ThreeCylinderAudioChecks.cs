// Three-cylinder layouts, step 2 fixture: chuff audio banks and loop pitch curves.
// Uses the game's real ChuffClipsSimReader type (constructed without Unity's
// MonoBehaviour constructor) and the real UnityEngine.Keyframe struct. The real
// AnimationCurve needs the engine runtime, so loop curves are checked through the
// production keyframe helper; listening in game is still required.
using System;
using System.Linq;
using System.Runtime.Serialization;
using DV.ModularAudioCar;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
using RearrangedS282;
using UnityEngine;

internal static class ThreeCylinderAudioChecks
{
    private static ChuffClipsSimReader.OrderedChuffClips[] Bank(int n) =>
        Enumerable.Range(0, n).Select(_ => new ChuffClipsSimReader.OrderedChuffClips { chuffVariations = new AudioClip[0] }).ToArray();

    private static ChuffClipsSimReader Reader(int entries)
    {
        var r = (ChuffClipsSimReader)FormatterServices.GetUninitializedObject(typeof(ChuffClipsSimReader));
        r.lowPressureClips = Bank(entries); r.mediumPressureClips = Bank(entries); r.highPressureClips = Bank(entries);
        return r;
    }

    // Same lookup as native OnChuff: bank[RoundToInt(index)].chuffVariations.
    private static object Lookup(ChuffClipsSimReader.OrderedChuffClips[] bank, float index) => bank[Mathf.RoundToInt(index)].chuffVariations;

    private static Keyframe Key(float t, float slope) => new Keyframe(t, t * slope, slope, slope);
    // Linear pitch curve clamped at its end keys, as Unity evaluates the stock two-key lines.
    private static float Pitch(Keyframe[] k, float hz) => k[0].value + (Math.Min(Math.Max(hz, k[0].time), k[1].time) - k[0].time) * (k[1].value - k[0].value) / (k[1].time - k[0].time);

    internal static void Run(JObject saved, System.Collections.Generic.List<string> report)
    {
        var C = (Action<bool, string>)ThreeCylinderChecks.Check;

        // 1. The crash is real: native S282 banks hold four entries, the converted engine publishes 0..5.
        var engine = new ReciprocatingSteamEngine(ThreeCylinderChecks.Definition(saved, 2, 1f));
        var conversion = new ThreeCylinderEngine(engine); conversion.Apply();
        var stock = Reader(4);
        bool threw = false; try { Lookup(stock.lowPressureClips, 4f); } catch (IndexOutOfRangeException) { threw = true; }
        C(threw, "Four-entry stock bank cannot take beat index 4 (the native failure)");

        // 2. Expanded banks serve every native beat from the real converted engine.
        var reader = Reader(4);
        var originals = new[] { reader.lowPressureClips, reader.mediumPressureClips, reader.highPressureClips };
        var audio = ThreeCylinderAudio.Apply(reader, 6, 4);
        var banks = new[] { reader.lowPressureClips, reader.mediumPressureClips, reader.highPressureClips };
        for (int b = 0; b < 3; b++)
        {
            C(banks[b].Length == 6 && !ReferenceEquals(banks[b], originals[b]), $"Bank {b} expanded to six");
            for (int i = 0; i < 6; i++) C(ReferenceEquals(banks[b][i], originals[b][i % 4]), $"Bank {b} slot {i} reuses stock entry {i % 4}");
            C(originals[b].Length == 4, $"Bank {b} stock array untouched");
        }
        int events = 0; var seen = new System.Collections.Generic.HashSet<int>();
        Action<float> onChuff = v => { foreach (var bank in banks) C(Lookup(bank, v) != null, "Native beat index resolves in every bank"); events++; seen.Add(Mathf.RoundToInt(v)); };
        engine.chuffEventReadOut.ValueUpdatedInternally += onChuff;
        foreach (float rpm in new[] { 60f, -60f, 300f })
        {
            ThreeCylinderChecks.Setup(engine, rpm, .6f);
            for (int i = 0; i < 2400 * 2; i++) engine.Tick(60f / Math.Abs(rpm) / 2400);
        }
        engine.chuffEventReadOut.ValueUpdatedInternally -= onChuff;
        C(seen.SetEquals(Enumerable.Range(0, 6)) && events >= 36, $"Every beat 0-5 from the converted engine played without error ({events} events)");

        // 3. Restore puts back the authored arrays; a second restore is harmless.
        audio.Restore();
        C(ReferenceEquals(reader.lowPressureClips, originals[0]) && ReferenceEquals(reader.mediumPressureClips, originals[1]) &&
          ReferenceEquals(reader.highPressureClips, originals[2]), "Restore returns the authored banks");
        audio.Restore(); C(ReferenceEquals(reader.lowPressureClips, originals[0]), "Restore is idempotent");

        // 4. Restore leaves a bank another mod replaced after us.
        var other = Reader(4); var mine = ThreeCylinderAudio.Apply(other, 6, 4);
        var foreign = Bank(6); other.mediumPressureClips = foreign; mine.Restore();
        C(ReferenceEquals(other.mediumPressureClips, foreign) && other.lowPressureClips.Length == 4, "Restore keeps a bank another mod replaced");

        // 5. Banks that already fit (Leader MultiCylinderChuffFix, custom sound packs) are not expanded again.
        var full = Reader(6); var fullLow = full.lowPressureClips; var fullState = ThreeCylinderAudio.Apply(full, 6, 4);
        C(ReferenceEquals(full.lowPressureClips, fullLow), "Already six-entry bank kept as is");
        fullState.Restore(); C(ReferenceEquals(full.lowPressureClips, fullLow), "Restore of a kept bank is a no-op");
        var empty = Reader(0); ThreeCylinderAudio.Apply(empty, 6, 4); C(empty.lowPressureClips.Length == 0, "Empty bank left empty (no invented sound)");
        var none = Reader(4); none.highPressureClips = null; ThreeCylinderAudio.Apply(none, 6, 4); C(none.highPressureClips == null, "Missing bank left missing");
        var same = Reader(4); var sameLow = same.lowPressureClips;
        C(ThreeCylinderAudio.Apply(same, 4, 4).ExtendedLoopCurves == 0 && ReferenceEquals(same.lowPressureClips, sameLow), "Stock beat count changes nothing");
        bool refused = false; try { ThreeCylinderAudio.Apply(Reader(4), 3, 4); } catch (ArgumentOutOfRangeException) { refused = true; }
        C(refused, "Fewer beats than stock refused");
        var noLoops = Reader(4); C(ThreeCylinderAudio.Apply(noLoops, 6, 4).ExtendedLoopCurves == 0, "Reader without loops: banks only");

        // 6. Loop pitch curves: stock straight lines through zero (slopes and ends from the
        // Leader audit of the stock clips) end at the same road speed as on two cylinders.
        report.Add("");
        report.Add("loop slope  stock end Hz  3-cyl end Hz  stock limit rev/s  3-cyl limit before/after  1.82 m driver km/h before/after");
        foreach (var (slope, first, last) in new[] { (.5f, -16f, 16f), (.375f, -16f, 16f), (.25f, -16f, 16f), (.1875f, -16f, 16f), (.125f, -16f, 16f),
            (.09375f, -16f, 16f), (.0625f, -16f, 32f), (.25f, -32f, 32f), (.0625f, -32f, 32f) })
        {
            var keys = new[] { Key(first, slope), Key(last, slope) };
            C(ThreeCylinderCurves.TryExtendLinear(keys, 1.5f, out var ext), $"Stock line slope {slope} end {last} recognised");
            C(keys[1].time == last, "Source keys not modified");
            C(ext[0].time == first && ext[0].value == keys[0].value && ext[0].inTangent == slope, "First key kept");
            ThreeCylinderChecks.Near(ext[1].time, last * 1.5f, "Last key moved out by 3/2");
            ThreeCylinderChecks.Near(ext[1].value, last * 1.5f * slope, "Last key stays on the line");
            C(ext[1].inTangent == slope && ext[1].outTangent == slope, "Tangents kept");
            for (float hz = 0; hz <= last; hz += .5f) ThreeCylinderChecks.Near(Pitch(ext, hz), Pitch(keys, hz), $"Pitch unchanged inside the stock range at {hz} Hz");
            // Road-speed parity: two cylinders beat 4x per rev, three 6x.
            for (float rps = .25f; rps <= 12f; rps += .25f)
                ThreeCylinderChecks.Near(Pitch(ext, 6f * rps) / Pitch(keys, 4f * rps), 1.5f, $"Three-cylinder loop pitch stays 3/2 of stock at {rps} rev/s", 1e-4f);
            float before = last / 6f, after = ext[1].time / 6f, stockLimit = last / 4f;
            ThreeCylinderChecks.Near(after, stockLimit, "Three-cylinder pitch limit at the stock road speed");
            float kmh(float rps) => rps * (float)Math.PI * 1.82f * 3.6f;
            report.Add($"{slope,10} {last,13} {ext[1].time,13} {stockLimit,18:F2} {before,12:F2}/{after:F2} {kmh(before),19:F0}/{kmh(after):F0}");
        }
        Keyframe[] _;
        C(!ThreeCylinderCurves.TryExtendLinear(new[] { Key(-16, .25f), Key(0, .25f), Key(16, .25f) }, 1.5f, out _), "Three-key curve treated as custom");
        C(!ThreeCylinderCurves.TryExtendLinear(new[] { new Keyframe(0, 1, .25f, .25f), new Keyframe(16, 5, .25f, .25f) }, 1.5f, out _), "Line not through zero treated as custom");
        C(!ThreeCylinderCurves.TryExtendLinear(new[] { new Keyframe(0, 0, 0, 0), new Keyframe(16, 4, 0, 0) }, 1.5f, out _), "Flat-tangent curve treated as custom");
        var weighted = new[] { Key(-16, .25f), Key(16, .25f) }; weighted[1].weightedMode = WeightedMode.Both;
        C(!ThreeCylinderCurves.TryExtendLinear(weighted, 1.5f, out _), "Weighted curve treated as custom");
        C(!ThreeCylinderCurves.TryExtendLinear(new[] { Key(-16, -.25f), Key(16, -.25f) }, 1.5f, out _), "Falling curve treated as custom");
        C(!ThreeCylinderCurves.TryExtendLinear(new[] { Key(-16, .25f), Key(16, .25f) }, 1f, out _), "No extension at the stock beat count");
        C(!ThreeCylinderCurves.TryExtendLinear(null, 1.5f, out _), "Missing curve ignored");
        conversion.Restore();
    }
}
